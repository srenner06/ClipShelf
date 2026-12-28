using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Projects;

public sealed class VideoRecycler
{
    private readonly IRecycleBin _recycleBin;
    private readonly TransferQueue _transfers;

    public VideoRecycler(IRecycleBin recycleBin, TransferQueue transfers)
    {
        _recycleBin = recycleBin;
        _transfers = transfers;
    }

    public void Recycle(Project project, ProjectVideo video)
    {
        if (video.File is not { } export)
            return;

        ProjectStore.Load(project.Folder);
        _transfers.EnsureCanMove(export.FullPath);

        var isOnlyExport = ProjectEditor.GetFiles(project.Folder, video.Name).Count(MediaFiles.IsVideo) == 1;
        var recycled = new List<(string OriginalPath, string RecycledPath)>();
        try
        {
            recycled.Add((export.FullPath, _recycleBin.Recycle(export.FullPath)));
            if (isOnlyExport && video.Thumbnail is { } thumbnail)
                recycled.Add((thumbnail.FullPath, _recycleBin.Recycle(thumbnail.FullPath)));

            if (isOnlyExport && video.YouTubeUri is null)
                ProjectEditor.RemoveData(project, video);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SortException)
        {
            foreach (var (originalPath, recycledPath) in recycled)
                _recycleBin.Restore(recycledPath, originalPath);

            throw ex as SortException ?? FileError.ToSortException(Texts.VideoNotRecycled, ex);
        }
    }
}
