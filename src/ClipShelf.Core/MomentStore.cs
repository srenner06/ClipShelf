namespace ClipShelf.Core;

public static class MomentStore
{
    public const string FileName = "moments.json";

    private static readonly Lock UpdateLock = new();

    public static IReadOnlyList<Moment> Load(string gameFolder, string clipName) => Find(Load(gameFolder), clipName);

    public static void Add(string gameFolder, string clipName, Moment moment) =>
        Update(gameFolder, clipName, moments => moments
            .Where(m => m.At != moment.At)
            .Append(moment with { Text = moment.Text.Trim() })
            .OrderBy(m => m.At)
            .ToArray());

    public static void Remove(string gameFolder, string clipName, Moment moment) =>
        Update(gameFolder, clipName, moments => moments.Where(m => m != moment).ToArray());

    private static MomentData Load(string gameFolder)
    {
        var file = Path.Combine(gameFolder, FileName);
        var data = JsonFile.Load<MomentData>(file) ?? new MomentData();
        if (data.Clips.Values.Any(moments => moments is null || moments.Contains(null!)))
            throw JsonFile.Damaged(file);

        return data.Version > MomentData.CurrentVersion ? throw JsonFile.Newer(file) : data;
    }

    private static IReadOnlyList<Moment> Find(MomentData data, string clipName) => data.Clips.GetValueOrDefault(clipName, []);

    private static void Update(string gameFolder, string clipName, Func<IReadOnlyList<Moment>, IReadOnlyList<Moment>> change)
    {
        lock (UpdateLock)
        {
            var data = Load(gameFolder);
            var clips = data.Clips.ToDictionary();
            clips[clipName] = change(Find(data, clipName));
            if (clips[clipName].Count == 0)
                clips.Remove(clipName);

            JsonFile.Save(Path.Combine(gameFolder, FileName), data with { Clips = clips }, "The moment could not be saved");
        }
    }
}
