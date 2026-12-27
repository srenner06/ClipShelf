using System.Text.Json;
using System.Text.Json.Serialization;
using ClipShelf.Core.Clips;

namespace ClipShelf.Core.Covers;

public sealed class CoverSearch
{
    private const string ImageFolder = "https://shared.akamai.steamstatic.com/store_item_assets/";
    private const int GameType = 0;

    private readonly HttpClient _client;

    public CoverSearch(HttpClient client)
    {
        _client = client;
    }

    public Task<IReadOnlyList<GameCover>> SearchAsync(string gameName, CancellationToken cancellationToken = default) =>
        RunAsync<IReadOnlyList<GameCover>>(async () =>
        {
            var searchUrl = $"https://store.steampowered.com/api/storesearch/?term={Uri.EscapeDataString(gameName.Trim())}&l=english&cc=US";
            var results = await _client.GetFromJsonAsync<SearchResults>(searchUrl, cancellationToken);
            var ids = results?.Items?.Select(i => i.Id).ToArray() ?? [];
            if (ids.Length == 0)
                return [];

            var query = JsonSerializer.Serialize(new
            {
                ids = ids.Select(id => new { appid = id }),
                context = new { language = "english", country_code = "US" },
                data_request = new { include_assets = true },
            });
            var detailsUrl = $"https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json={Uri.EscapeDataString(query)}";
            var details = await _client.GetFromJsonAsync<Details>(detailsUrl, cancellationToken);
            var games = (details?.Response?.Games ?? []).Where(g => g.Type == GameType).OrderBy(g => Array.IndexOf(ids, g.Id));
            var covers = await Task.WhenAll(games.Select(g => GetCoversAsync(g, cancellationToken)));
            return covers.SelectMany(c => c).ToArray();
        }, cancellationToken);

    public Task<byte[]> DownloadAsync(GameCover cover, CancellationToken cancellationToken = default) =>
        RunAsync(() => _client.GetByteArrayAsync(cover.ImageUri, cancellationToken), cancellationToken);

    private static async Task<T> RunAsync<T>(Func<Task<T>> request, CancellationToken cancellationToken)
    {
        try
        {
            return await request();
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new SortException(Texts.SteamNotReached, ex);
        }
    }

    private async Task<IReadOnlyList<GameCover>> GetCoversAsync(Game game, CancellationToken cancellationToken)
    {
        if (ToCover(game) is not { } cover)
            return [];

        return await FindOlderCoverAsync(game.Id, cover, cancellationToken) is { } olderCover ? [cover, olderCover] : [cover];
    }

    private async Task<GameCover?> FindOlderCoverAsync(int gameId, GameCover currentCover, CancellationToken cancellationToken)
    {
        var previewUri = new Uri($"{ImageFolder}steam/apps/{gameId}/library_600x900.jpg");
        if (currentCover.PreviewUri.AbsolutePath == previewUri.AbsolutePath)
            return null;

        try
        {
            var images = await Task.WhenAll(
                _client.GetByteArrayAsync(previewUri, cancellationToken),
                _client.GetByteArrayAsync(currentCover.PreviewUri, cancellationToken));
            if (images.First().SequenceEqual(images.Last()))
                return null;

            var imageUri = new Uri($"{ImageFolder}steam/apps/{gameId}/library_600x900_2x.jpg");
            using var request = new HttpRequestMessage(HttpMethod.Head, imageUri);
            using var response = await _client.SendAsync(request, cancellationToken);
            return new GameCover(currentCover.GameName, previewUri, response.IsSuccessStatusCode ? imageUri : previewUri, IsOlder: true);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return null;
        }
    }

    private static GameCover? ToCover(Game game)
    {
        if (game is not { Name: { Length: > 0 } name, Assets: { UrlFormat: { } urlFormat, Cover: { } cover } assets })
            return null;

        return GetImageUri(urlFormat, cover) is { } previewUri && GetImageUri(urlFormat, assets.LargeCover ?? cover) is { } imageUri
            ? new GameCover(name, previewUri, imageUri)
            : null;
    }

    private static Uri? GetImageUri(string urlFormat, string fileName)
    {
        var uri = new Uri(ImageFolder + urlFormat.Replace("${FILENAME}", fileName));
        return uri.AbsoluteUri.StartsWith(ImageFolder, StringComparison.Ordinal) ? uri : null;
    }

    private sealed record SearchResults(IReadOnlyList<SearchResult>? Items);

    private sealed record SearchResult(int Id);

    private sealed record Details(DetailsResponse? Response);

    private sealed record DetailsResponse([property: JsonPropertyName("store_items")] IReadOnlyList<Game>? Games);

    private sealed record Game([property: JsonPropertyName("appid")] int Id, string? Name, int Type, Assets? Assets);

    private sealed record Assets(
        [property: JsonPropertyName("asset_url_format")] string? UrlFormat,
        [property: JsonPropertyName("library_capsule")] string? Cover,
        [property: JsonPropertyName("library_capsule_2x")] string? LargeCover);
}
