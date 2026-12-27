using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ClipShelf.Core.Files;

internal static partial class HardLink
{
    public static void Create(string path, string existingPath)
    {
        if (!CreateHardLink(path, existingPath, IntPtr.Zero))
            throw ToException(Marshal.GetLastPInvokeError());

        if (IsSameFile(path, existingPath))
            return;

        FileMover.TryDelete(path);
        throw new NotSupportedException(Texts.LinkNotSupported);
    }

    public static bool IsSameFile(string firstPath, string secondPath) =>
        FindSharedId(firstPath) is { } id && id == FindSharedId(secondPath);

    public static FileId? FindSharedId(string path)
    {
        try
        {
            using var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return GetFileInformationByHandle(handle, out var information) && information.LinkCount > 1
                ? new FileId(information.VolumeSerialNumber, information.FileIndexHigh, information.FileIndexLow)
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static Exception ToException(int error)
    {
        const int invalidFunction = 1;
        const int notSameDevice = 17;
        const int notSupported = 50;
        if (error is invalidFunction or notSameDevice or notSupported)
            return new NotSupportedException(Texts.LinkNotSupported);

        return Marshal.GetExceptionForHR(unchecked((int)0x80070000) | error) switch
        {
            UnauthorizedAccessException ex => ex,
            IOException ex => ex,
            { } ex => new IOException(ex.Message, ex.HResult),
            null => new IOException(),
        };
    }

    [LibraryImport("kernel32.dll", EntryPoint = "CreateHardLinkW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateHardLink(string path, string existingPath, IntPtr securityAttributes);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetFileInformationByHandle(SafeFileHandle file, out FileInformation information);

    internal readonly record struct FileId(uint Volume, uint IndexHigh, uint IndexLow);

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct FileInformation
    {
        public uint FileAttributes;
        public long CreationTime;
        public long LastAccessTime;
        public long LastWriteTime;
        public uint VolumeSerialNumber;
        public uint FileSizeHigh;
        public uint FileSizeLow;
        public uint LinkCount;
        public uint FileIndexHigh;
        public uint FileIndexLow;
    }
}
