using System.Runtime.InteropServices;
using ClipShelf.UI.Desktop;

namespace ClipShelf.App.Desktop;

internal sealed class WindowsVideoInfo : IVideoInfo
{
    public double? GetFrameRate(string path)
    {
        var itemId = typeof(IShellItem2).GUID;
        if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref itemId, out var item) < 0 || item is null)
            return null;

        var frameRate = new PropertyKey(new Guid("64440491-4c8b-11d1-8b70-080036b11a03"), 6);
        return item.GetUInt32(ref frameRate, out var framesPerThousandSeconds) >= 0 && framesPerThousandSeconds > 0
            ? framesPerThousandSeconds / 1000d
            : null;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr bindContext, ref Guid interfaceId, out IShellItem2? item);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct PropertyKey(Guid Format, uint Id);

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
    }
}
