using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ClipShelf.Core;
using ClipShelf.UI;

namespace ClipShelf.App;

internal sealed class WindowsImagePicker : IImagePicker
{
    public async Task<byte[]?> PickFileAsync()
    {
        var file = await NativeDialog.ShowAsync(owner =>
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Choose a picture",
                Filter = "Pictures (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp",
            };

            return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
        });

        return file is null ? null : await Task.Run(() => Read(file));
    }

    public byte[]? GetFromClipboard()
    {
        try
        {
            if (Clipboard.ContainsFileDropList())
                return Clipboard.GetFileDropList() is { Count: > 0 } files && files[0] is { } file ? Read(file) : null;

            using var image = Clipboard.GetImage();
            if (image is null)
                return null;

            using var stream = new MemoryStream();
            image.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }
        catch (ExternalException ex)
        {
            throw new SortException("The clipboard is in use by another program. Try again.", ex);
        }
    }

    private static byte[] Read(string path)
    {
        try
        {
            if (new FileInfo(path).Length > CoverStore.MaxSizeInBytes)
                throw new SortException(CoverStore.TooLargeMessage);

            return File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new SortException($"The picture could not be opened: {ex.Message}", ex);
        }
    }
}
