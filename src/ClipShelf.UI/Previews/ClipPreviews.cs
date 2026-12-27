using System.Collections.Concurrent;
using ClipShelf.Core.Clips;
using ClipShelf.UI.Desktop;

namespace ClipShelf.UI.Previews;

public sealed class ClipPreviews
{
    private const int PictureWidth = 240;
    private const int PictureHeight = 135;

    private static readonly TimeSpan LongestPause = TimeSpan.FromSeconds(5);

    private readonly IVideoInfo _videoInfo;
    private readonly ConcurrentDictionary<(string Path, long Size), ClipPreview> _previews = [];
    private readonly SemaphoreSlim _queue = new(1);
    private readonly SemaphoreSlim _fileAccess = new(1);

    public ClipPreviews(IVideoInfo videoInfo)
    {
        _videoInfo = videoInfo;
    }

    public ClipPreview? Find(Recording recording) => _previews.GetValueOrDefault(GetKey(recording));

    public async Task<ClipPreview> LoadAsync(Recording recording, CancellationToken cancellationToken)
    {
        await _queue.WaitAsync(cancellationToken);
        try
        {
            await _fileAccess.WaitAsync(cancellationToken);
            try
            {
                return await Task.Run(() => _previews.GetOrAdd(GetKey(recording), key => Read(key.Path)), cancellationToken);
            }
            finally
            {
                _fileAccess.Release();
            }
        }
        finally
        {
            _queue.Release();
        }
    }

    public async Task<T> PauseWhileAsync<T>(Func<Task<T>> moveFiles)
    {
        var isPaused = await _fileAccess.WaitAsync(LongestPause);
        try
        {
            return await moveFiles();
        }
        finally
        {
            if (isPaused)
                _fileAccess.Release();
        }
    }

    private static (string Path, long Size) GetKey(Recording recording) => (recording.FullPath, recording.SizeInBytes);

    private ClipPreview Read(string path)
    {
        var picture = _videoInfo.GetPicture(path, PictureWidth, PictureHeight);
        return new ClipPreview(
            picture is null ? null : $"data:image/jpeg;base64,{Convert.ToBase64String(picture)}",
            _videoInfo.GetLength(path));
    }
}
