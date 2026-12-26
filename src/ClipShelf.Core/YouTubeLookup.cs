using System.Text;
using System.Text.Json;

namespace ClipShelf.Core;

public sealed class YouTubeLookup
{
    private readonly HttpClient _client;

    public YouTubeLookup(HttpClient client)
    {
        _client = client;
    }

    public async Task<YouTubeDetails?> FindAsync(Uri link, CancellationToken cancellationToken = default)
    {
        if (YouTubeLink.GetVideoId(link) is not { } videoId)
            throw new SortException("This link doesn't lead to a single video.");

        var videoUrl = $"https://www.youtube.com/watch?v={videoId}";
        try
        {
            var embedText = GetTextAsync($"https://www.youtube.com/oembed?format=json&url={Uri.EscapeDataString(videoUrl)}", cancellationToken);
            var pageText = GetTextAsync(videoUrl, cancellationToken);
            await Task.WhenAll(embedText, pageText);

            var page = ReadPage(await pageText ?? "", videoId);
            var title = ReadEmbedTitle(await embedText) ?? page?.Title;
            return string.IsNullOrWhiteSpace(title) ? null : new YouTubeDetails(title, page?.Description);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new SortException("YouTube can't be reached. Check your internet connection and try again.", ex);
        }
    }

    private async Task<string?> GetTextAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await _client.GetAsync(url, cancellationToken);
        return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync(cancellationToken) : null;
    }

    private static string? ReadEmbedTitle(string? json)
    {
        if (json is null)
            return null;

        try
        {
            using var document = JsonDocument.Parse(json);
            return GetText(document.RootElement, "title");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static YouTubeDetails? ReadPage(string html, string videoId)
    {
        const string marker = "\"videoDetails\":";
        for (var index = html.IndexOf(marker, StringComparison.Ordinal); index >= 0; index = html.IndexOf(marker, index + marker.Length, StringComparison.Ordinal))
        {
            if (ReadObject(html.Substring(index + marker.Length)) is { } details && GetText(details, "videoId") == videoId)
                return new YouTubeDetails(GetText(details, "title") ?? "", GetText(details, "shortDescription"));
        }

        return null;
    }

    private static JsonElement? ReadObject(string text)
    {
        try
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(text));
            using var document = JsonDocument.ParseValue(ref reader);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? GetText(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
