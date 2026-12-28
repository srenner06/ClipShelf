using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Projects;

public sealed class ProjectDeleter
{
    private readonly IRecycleBin _recycleBin;
    private readonly TransferQueue _transfers;

    public ProjectDeleter(IRecycleBin recycleBin, TransferQueue transfers)
    {
        _recycleBin = recycleBin;
        _transfers = transfers;
    }

    public void Delete(Project project, bool isPermanent)
    {
        if (!Directory.Exists(project.Folder))
            throw new SortException(Texts.ItemGone.With(project.Name));

        if (_transfers.Active.Any(t => FootageArchive.IsPartOf(t, project)))
            throw new SortException(Texts.AlreadyMoving.With(project.Name));

        try
        {
            foreach (var file in Directory.EnumerateFiles(project.Folder, "*", SearchOption.AllDirectories))
                _transfers.EnsureCanMove(file);

            if (isPermanent)
                DeleteFolder(project.Folder);
            else
                _recycleBin.Recycle(project.Folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(Texts.ProjectNotDeleted, ex);
        }
    }

    private static void DeleteFolder(string folder)
    {
        // Renaming fails while any file inside is open, so nothing is half deleted.
        var renamedFolder = folder + ".deleting";
        Directory.Move(folder, renamedFolder);
        try
        {
            foreach (var file in new DirectoryInfo(renamedFolder).EnumerateFiles("*", SearchOption.AllDirectories).Where(f => f.IsReadOnly))
                file.IsReadOnly = false;

            Directory.Delete(renamedFolder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (Directory.Exists(renamedFolder))
                Directory.Move(renamedFolder, folder);

            throw;
        }
    }
}
