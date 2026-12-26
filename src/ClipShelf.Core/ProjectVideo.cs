namespace ClipShelf.Core;

public sealed record ProjectVideo(VideoData Data, Recording? File, ImageFile? Thumbnail, bool IsExporting)
{
    public string Name => Data.Name;

    public VideoStatus Status => YouTubeLink.Parse(Data.YouTubeUrl) is not null
        ? VideoStatus.Uploaded
        : File is not null ? VideoStatus.Exported : VideoStatus.Planned;
}
