using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ClipShelf.UI.Desktop;

namespace ClipShelf.App.Desktop;

internal sealed class WindowsVideoInfo : IVideoInfo
{
    private const int ThumbnailOnly = 0x8;

    public double? GetFrameRate(string path)
    {
        var frameRate = new PropertyKey(new Guid("64440491-4c8b-11d1-8b70-080036b11a03"), 6);
        return Read<IShellItem2, double?>(path, item =>
            item.GetUInt32(ref frameRate, out var framesPerThousandSeconds) >= 0 && framesPerThousandSeconds > 0
                ? framesPerThousandSeconds / 1000d
                : null);
    }

    public TimeSpan? GetLength(string path)
    {
        var duration = new PropertyKey(new Guid("64440490-4c8b-11d1-8b70-080036b11a03"), 3);
        return Read<IShellItem2, TimeSpan?>(path, item =>
            item.GetUInt64(ref duration, out var ticks) >= 0 && ticks > 0
                ? TimeSpan.FromTicks((long)ticks)
                : null);
    }

    public byte[]? GetPicture(string path, int width, int height) =>
        Read<IShellItemImageFactory, byte[]?>(path, item =>
        {
            if (item.GetImage(new ImageSize(width, height), ThumbnailOnly, out var bitmap) < 0)
                return null;

            try
            {
                using var image = Image.FromHbitmap(bitmap);
                using var output = new MemoryStream();
                image.Save(output, ImageFormat.Jpeg);
                return output.ToArray();
            }
            catch (ExternalException)
            {
                return null;
            }
            finally
            {
                DeleteObject(bitmap);
            }
        });

    private static TResult? Read<TItem, TResult>(string path, Func<TItem, TResult?> read) where TItem : class
    {
        var itemId = typeof(TItem).GUID;
        if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref itemId, out var item) < 0 || item is null)
            return default;

        try
        {
            return read((TItem)item);
        }
        finally
        {
            Marshal.ReleaseComObject(item);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr bindContext, ref Guid interfaceId, [MarshalAs(UnmanagedType.IUnknown)] out object? item);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr handle);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct PropertyKey(Guid Format, uint Id);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct ImageSize(int Width, int Height);

    [ComImport]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(ImageSize size, int flags, out IntPtr bitmap);
    }

    [ComImport]
    [Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem2
    {
        void BindToHandler(IntPtr bindContext, ref Guid handlerId, ref Guid interfaceId, out IntPtr result);
        void GetParent(out IntPtr parent);
        void GetDisplayName(uint format, out IntPtr name);
        void GetAttributes(uint mask, out uint attributes);
        void Compare(IntPtr other, uint hint, out int order);
        void GetPropertyStore(uint flags, ref Guid interfaceId, out IntPtr store);
        void GetPropertyStoreWithCreateObject(uint flags, IntPtr createObject, ref Guid interfaceId, out IntPtr store);
        void GetPropertyStoreForKeys(IntPtr keys, uint count, uint flags, ref Guid interfaceId, out IntPtr store);
        void GetPropertyDescriptionList(ref PropertyKey key, ref Guid interfaceId, out IntPtr list);
        void Update(IntPtr bindContext);
        void GetProperty(ref PropertyKey key, IntPtr value);
        void GetCLSID(ref PropertyKey key, out Guid value);
        void GetFileTime(ref PropertyKey key, out long value);
        void GetInt32(ref PropertyKey key, out int value);
        void GetString(ref PropertyKey key, out IntPtr value);
        [PreserveSig] int GetUInt32(ref PropertyKey key, out uint value);
        [PreserveSig] int GetUInt64(ref PropertyKey key, out ulong value);
    }
}
