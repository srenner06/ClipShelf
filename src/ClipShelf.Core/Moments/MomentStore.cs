using ClipShelf.Core.Files;

namespace ClipShelf.Core.Moments;

public static class MomentStore
{
    public const string FileName = "moments.json";

    private static readonly Lock UpdateLock = new();

    public static IReadOnlyList<Moment> Load(string gameFolder, string clipName) => Find(Load(gameFolder), clipName);

    public static void Add(string gameFolder, string clipName, Moment moment) =>
        Update(gameFolder, clipName, moments => moments
            .Where(m => m.At != moment.At)
            .Append(moment with { Text = moment.Text.Trim() })
            .OrderBy(m => m.At)
            .ToArray());

    public static void Remove(string gameFolder, string clipName, Moment moment) =>
        Update(gameFolder, clipName, moments => moments.Where(m => m != moment).ToArray());

    internal static void Move(string sourceFolder, string targetFolder, string clipName)
    {
        var moments = Load(sourceFolder, clipName);
        if (moments.Count == 0)
            return;

        Merge(targetFolder, clipName, moments);
        Update(sourceFolder, clipName, _ => []);
    }

    internal static void Rename(string gameFolder, string oldName, string newName, bool keepsOldName)
    {
        var moments = Load(gameFolder, oldName);
        if (moments.Count == 0)
            return;

        Merge(gameFolder, newName, moments);
        if (!keepsOldName)
            Update(gameFolder, oldName, _ => []);
    }

    private static void Merge(string gameFolder, string clipName, IReadOnlyList<Moment> moments) =>
        Update(gameFolder, clipName, existing => existing.Concat(moments).DistinctBy(m => m.At).OrderBy(m => m.At).ToArray());

    private static MomentData Load(string gameFolder)
    {
        var path = Path.Combine(gameFolder, FileName);
        var data = JsonFile.Load<MomentData>(path) ?? new MomentData();
        if (data.Clips.Values.Any(moments => moments is null || moments.Contains(null!)))
            throw JsonFile.Damaged(path);

        return data.Version > MomentData.CurrentVersion ? throw JsonFile.Newer(path) : data;
    }

    private static IReadOnlyList<Moment> Find(MomentData data, string clipName) => data.Clips.GetValueOrDefault(clipName, []);

    private static void Update(string gameFolder, string clipName, Func<IReadOnlyList<Moment>, IReadOnlyList<Moment>> change)
    {
        lock (UpdateLock)
        {
            var data = Load(gameFolder);
            var clips = data.Clips.ToDictionary();
            clips[clipName] = change(Find(data, clipName));
            if (clips[clipName].Count == 0)
                clips.Remove(clipName);

            var path = Path.Combine(gameFolder, FileName);
            if (clips.Count == 0 && data.Other is null)
                JsonFile.Delete(path, Texts.MomentNotSaved);
            else
                JsonFile.Save(path, data with { Clips = clips }, Texts.MomentNotSaved);
        }
    }
}
