using System.Globalization;
using ClipShelf.Core.Moments;

namespace ClipShelf.Core.Projects;

public static class DaVinciCommand
{
    public const string DefaultPlaybackFrameRate = "24";

    private static readonly double[] FrameRates = [16, 18, 23.976, 24, 25, 29.97, 30, 47.952, 48, 50, 59.94, 60, 72, 95.904, 96, 100, 119.88, 120];

    public static IReadOnlyList<DaVinciClip> LoadClips(Project project, string gameFolder) =>
        project.Footage
            .OrderBy(c => c.RecordedAt)
            .Select(c => new DaVinciClip(c.FullPath, MomentStore.Load(gameFolder, c.FileName)))
            .ToArray();

    public static string? FindSupportedFrameRate(double? clipFrameRate)
    {
        if (clipFrameRate is not { } rate)
            return null;

        var closestRate = FrameRates.MinBy(r => Math.Abs(r - rate));
        return Math.Abs(closestRate - rate) < 0.01 ? closestRate.ToString(CultureInfo.InvariantCulture) : null;
    }

    public static string Create(Project project, IReadOnlyList<DaVinciClip> clips, string? frameRate)
    {
        string[] parts =
        [
            "do local pm = (resolve or Resolve()):GetProjectManager();",
            $"local game, name, clips = {Quote(project.Game)}, {Quote(project.Name)}, {{{string.Join(", ", clips.Select(Describe))}}};",
            $"local rate = {(frameRate is null ? "nil" : Quote(frameRate))};",
            "local function say(text, values) print(\"ClipShelf: \" .. (text:gsub(\"{(%w+)}\", values or {}))) end;",
            "local open = pm:GetCurrentProject();",
            "local root = open and open:GetMediaPool():GetRootFolder();",
            "local used = open and (open:GetTimelineCount() > 0 or #(root:GetClipList() or {}) > 0 or #(root:GetSubFolderList() or {}) > 0);",
            $"if used and not pm:SaveProject() then say({Quote(Texts.DaVinciSaveFirst)})",
            "else pm:GotoRootFolder(); pm:CreateFolder(game);",
            $"if not pm:OpenFolder(game) or pm:GetCurrentFolder() ~= game then say({Quote(Texts.DaVinciFolderNotOpened)}, {{game = game}})",
            "else local new = pm:CreateProject(name);",
            $"if not new then say({Quote(Texts.DaVinciExists)}, {{name = name, game = game}})",
            "else if rate then new:SetSetting(\"timelineFrameRate\", rate) end;",
            "local actual = tonumber(new:GetSetting(\"timelineFrameRate\")) or 0;",
            "local added, moments, markers = 0, 0, 0;",
            "for _, clip in ipairs(clips) do local item = (new:GetMediaPool():ImportMedia({clip.path}) or {})[1]; moments = moments + #clip.moments;",
            "if item then added = added + 1; local fps = tonumber(item:GetClipProperty(\"FPS\")) or actual;",
            "for _, moment in ipairs(clip.moments) do if item:AddMarker(math.floor(moment.at * fps + 0.5), \"Yellow\", moment.text, \"\", 1) then markers = markers + 1 end end end end;",
            "pm:SaveProject();",
            $"say({Quote(Texts.DaVinciCreated)}, {{name = name, game = game, added = added, clips = #clips, rate = actual}});",
            $"if added < #clips then say({Quote(Texts.DaVinciClipsMissing)}) end;",
            $"if moments > 0 then say({Quote(Texts.DaVinciMarkers)}, {{markers = markers, moments = moments}}) end;",
            $"if rate and math.abs(actual - tonumber(rate)) > 0.01 then say({Quote(Texts.DaVinciOtherFrameRate)}, {{rate = rate}}) end;",
            "local playback = tonumber(new:GetSetting(\"timelinePlaybackFrameRate\"));",
            $"if playback and math.abs(playback - actual) > 0.01 then say({Quote(Texts.DaVinciPlaybackFrameRate)}, {{playback = playback, rate = actual}}) end",
            "end end end end",
        ];
        return string.Join(" ", parts);
    }

    private static string Describe(DaVinciClip clip)
    {
        var moments = clip.Moments.Select(m => $"{{at = {m.At.TotalSeconds.ToString(CultureInfo.InvariantCulture)}, text = {Quote(m.Text)}}}");
        return $"{{path = {Quote(clip.Path)}, moments = {{{string.Join(", ", moments)}}}}}";
    }

    private static string Quote(string text) => $"\"{text.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";
}
