using ClipShelf.Core.Clips;
using ClipShelf.Core.Covers;
using ClipShelf.Core.YouTube;

namespace ClipShelf.Core.Projects;

public sealed record ProjectVideo(VideoData Data, Recording? File, ImageFile? Thumbnail, bool IsExporting)
{
    public string Name => Data.Name;

    public Uri? YouTubeUri => YouTubeLink.Parse(Data.YouTubeUrl);

    public VideoStatus Status
    {
        get
        {
            if (YouTubeUri is not null)
                return VideoStatus.Uploaded;

            if (File is null)
                return VideoStatus.Planned;

            return Data.UploadToYouTube ? VideoStatus.ToUpload : VideoStatus.Exported;
        }
    }
}
