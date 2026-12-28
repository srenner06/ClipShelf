using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Projects;

public sealed class VideoDeleter
{
    private readonly IRecycleBin _recycleBin;
    private readonly TransferQueue _transfers;

    public VideoDeleter(IRecycleBin recycleBin, TransferQueue transfers)
    {
        _recycleBin = recycleBin;
        _transfers = transfers;
    }

    public void Delete(Project project, ProjectVideo video, bool isPermanent)
    {
        if (video.File is not { } export)
            return;

        ProjectStore.Load(project.Folder);
        _transfers.EnsureCanMove(export.FullPath);

        var isOnlyExport = ProjectEditor.GetFiles(project.Folder, video.Name).Count(MediaFiles.IsVideo) == 1;
        var files = new List<string> { export.FullPath };
        if (isOnlyExport && video.Thumbnail is { } thumbnail)
            files.Add(thumbnail.FullPath);

        var recycled = new List<(string OriginalPath, string RecycledPath)>();
        try
        {
            foreach (var file in files)
            {
                if (isPermanent)
                    File.Delete(file);
                else
                    recycled.Add((file, _recycleBin.Recycle(file)));
            }

            if (isOnlyExport && video.YouTubeUri is null)
                ProjectEditor.RemoveData(project, video);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SortException)
        {
            foreach (var (originalPath, recycledPath) in recycled)
                _recycleBin.Restore(recycledPath, originalPath);

            throw ex as SortException ?? FileError.ToSortException(Texts.VideoNotDeleted, ex);
        }
    }
}
