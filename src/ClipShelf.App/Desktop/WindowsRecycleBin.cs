using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using ClipShelf.Core.Files;

namespace ClipShelf.App.Desktop;

internal sealed class WindowsRecycleBin : IRecycleBin
{
    private const uint NoUserInterface = 0x0614;
    private const uint AllowUndo = 0x0040;
    private const uint RecycleOnDelete = 0x00080000;
    private const int ShellAccessDenied = unchecked((int)0x80270021);
    private const int ShellFileInUse = unchecked((int)0x80270027);
    private const int ShellFolderInUse = unchecked((int)0x80270028);
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int FirstRecycleError = unchecked((int)0x80270035);
    private const int LastRecycleError = unchecked((int)0x8027003A);

    public string Recycle(string path)
    {
        string? recycledPath = null;
        Exception? error = null;

        var thread = new Thread(() =>
        {
            try
            {
                recycledPath = RecycleWithShell(path);
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error is IOException || (error is not null && FileError.IsBlocked(error)))
            ExceptionDispatchInfo.Throw(error);

        return recycledPath ?? throw new RecycleBinRefusedException(path, error);
    }

    public void Restore(string recycledPath, string originalPath)
    {
        File.Move(recycledPath, originalPath);

        var name = Path.GetFileName(recycledPath);
        if (name.StartsWith("$R", StringComparison.OrdinalIgnoreCase))
            File.Delete(Path.Combine(Path.GetDirectoryName(recycledPath)!, string.Concat("$I", name.AsSpan(2))));
    }

    private static string? RecycleWithShell(string path)
    {
        var itemId = typeof(IShellItem).GUID;
        SHCreateItemFromParsingName(path, IntPtr.Zero, ref itemId, out var item);

        var operation = (IFileOperation)new FileOperation();
        var sink = new RecycleSink();

        operation.SetOperationFlags(NoUserInterface | AllowUndo | RecycleOnDelete);
        operation.DeleteItem(item, sink);
        operation.PerformOperations();
        if (sink.Result == ShellAccessDenied)
            throw new UnauthorizedAccessException();

        if (sink.Result is ShellFileInUse or ShellFolderInUse)
            throw new IOException(null, SharingViolation);

        if (sink.IsRefused || sink.Result is >= FirstRecycleError and <= LastRecycleError)
            return null;

        if (sink.Result < 0)
            throw new IOException(Marshal.GetExceptionForHR(sink.Result)?.Message, sink.Result);

        return sink.RecycledPath;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(string path, IntPtr bindContext, ref Guid interfaceId, out IShellItem item);

    private sealed class RecycleSink : IFileOperationProgressSink
    {
        private const uint RecycleIfPossible = 0x80;
        private const uint FileSystemPath = 0x80058000;
        private const int Ok = 0;
        private const int Abort = unchecked((int)0x80004004);

        public string? RecycledPath { get; private set; }

        public int Result { get; private set; }

        public bool IsRefused { get; private set; }

        // Without this flag Windows would delete the file permanently.
        public int PreDeleteItem(uint flags, IShellItem item)
        {
            IsRefused = (flags & RecycleIfPossible) == 0;
            return IsRefused ? Abort : Ok;
        }

        public int PostDeleteItem(uint flags, IShellItem item, int result, IShellItem? recycledItem)
        {
            Result = result;
            if (result >= 0 && recycledItem is not null)
            {
                recycledItem.GetDisplayName(FileSystemPath, out var path);
                RecycledPath = path;
            }

            return Ok;
        }

        public int StartOperations() => Ok;
        public int FinishOperations(int result) => Ok;
        public int PreRenameItem(uint flags, IShellItem item, string? newName) => Ok;
        public int PostRenameItem(uint flags, IShellItem item, string? newName, int result, IShellItem? newItem) => Ok;
        public int PreMoveItem(uint flags, IShellItem item, IShellItem folder, string? newName) => Ok;
        public int PostMoveItem(uint flags, IShellItem item, IShellItem folder, string? newName, int result, IShellItem? newItem) => Ok;
        public int PreCopyItem(uint flags, IShellItem item, IShellItem folder, string? newName) => Ok;
        public int PostCopyItem(uint flags, IShellItem item, IShellItem folder, string? newName, int result, IShellItem? newItem) => Ok;
        public int PreNewItem(uint flags, IShellItem folder, string? newName) => Ok;
        public int PostNewItem(uint flags, IShellItem folder, string? newName, string? template, uint attributes, int result, IShellItem? newItem) => Ok;
        public int UpdateProgress(uint total, uint done) => Ok;
        public int ResetTimer() => Ok;
        public int PauseTimer() => Ok;
        public int ResumeTimer() => Ok;
    }

    [ComImport]
    [Guid("3ad05575-8857-4850-9277-11b85bdb8e09")]
    private class FileOperation;

    [ComImport]
    [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr bindContext, ref Guid handlerId, ref Guid interfaceId, out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint format, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        void GetAttributes(uint mask, out uint attributes);
        void Compare(IShellItem other, uint hint, out int order);
    }

    [ComImport]
    [Guid("947aab5f-0a5c-4c13-b4d6-4bf7836fc9f8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOperation
    {
        void Advise(IFileOperationProgressSink sink, out uint cookie);
        void Unadvise(uint cookie);
        void SetOperationFlags(uint flags);
        void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string message);
        void SetProgressDialog(IntPtr dialog);
        void SetProperties(IntPtr properties);
        void SetOwnerWindow(IntPtr window);
        void ApplyPropertiesToItem(IShellItem item);
        void ApplyPropertiesToItems(IntPtr items);
        void RenameItem(IShellItem item, [MarshalAs(UnmanagedType.LPWStr)] string newName, IFileOperationProgressSink? sink);
        void RenameItems(IntPtr items, [MarshalAs(UnmanagedType.LPWStr)] string newName);
        void MoveItem(IShellItem item, IShellItem folder, [MarshalAs(UnmanagedType.LPWStr)] string? newName, IFileOperationProgressSink? sink);
        void MoveItems(IntPtr items, IShellItem folder);
        void CopyItem(IShellItem item, IShellItem folder, [MarshalAs(UnmanagedType.LPWStr)] string? newName, IFileOperationProgressSink? sink);
        void CopyItems(IntPtr items, IShellItem folder);
        void DeleteItem(IShellItem item, IFileOperationProgressSink? sink);
        void DeleteItems(IntPtr items);
        void NewItem(IShellItem folder, uint attributes, [MarshalAs(UnmanagedType.LPWStr)] string name, [MarshalAs(UnmanagedType.LPWStr)] string? template, IFileOperationProgressSink? sink);
        void PerformOperations();
        void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
    }

    [ComImport]
    [Guid("04b0f1a7-9490-44bc-96e1-4296a31252e2")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOperationProgressSink
    {
        [PreserveSig] int StartOperations();
        [PreserveSig] int FinishOperations(int result);
        [PreserveSig] int PreRenameItem(uint flags, IShellItem item, [MarshalAs(UnmanagedType.LPWStr)] string? newName);
        [PreserveSig] int PostRenameItem(uint flags, IShellItem item, [MarshalAs(UnmanagedType.LPWStr)] string? newName, int result, IShellItem? newItem);
        [PreserveSig] int PreMoveItem(uint flags, IShellItem item, IShellItem folder, [MarshalAs(UnmanagedType.LPWStr)] string? newName);
        [PreserveSig] int PostMoveItem(uint flags, IShellItem item, IShellItem folder, [MarshalAs(UnmanagedType.LPWStr)] string? newName, int result, IShellItem? newItem);
        [PreserveSig] int PreCopyItem(uint flags, IShellItem item, IShellItem folder, [MarshalAs(UnmanagedType.LPWStr)] string? newName);
        [PreserveSig] int PostCopyItem(uint flags, IShellItem item, IShellItem folder, [MarshalAs(UnmanagedType.LPWStr)] string? newName, int result, IShellItem? newItem);
        [PreserveSig] int PreDeleteItem(uint flags, IShellItem item);
        [PreserveSig] int PostDeleteItem(uint flags, IShellItem item, int result, IShellItem? recycledItem);
        [PreserveSig] int PreNewItem(uint flags, IShellItem folder, [MarshalAs(UnmanagedType.LPWStr)] string? newName);
        [PreserveSig] int PostNewItem(uint flags, IShellItem folder, [MarshalAs(UnmanagedType.LPWStr)] string? newName, [MarshalAs(UnmanagedType.LPWStr)] string? template, uint attributes, int result, IShellItem? newItem);
        [PreserveSig] int UpdateProgress(uint total, uint done);
        [PreserveSig] int ResetTimer();
        [PreserveSig] int PauseTimer();
        [PreserveSig] int ResumeTimer();
    }
}
