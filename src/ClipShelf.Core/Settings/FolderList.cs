using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClipShelf.Core.Settings;

[JsonConverter(typeof(JsonFormat))]
public sealed class FolderList : IReadOnlyList<string>, IEquatable<FolderList>
{
    private readonly string[] _folders;

    public FolderList(params IEnumerable<string> folders)
    {
        _folders = folders.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public int Count => _folders.Length;

    public string this[int index] => _folders[index];

    public FolderList Add(string folder) => new(_folders.Append(folder));

    public FolderList Remove(string folder) => new(_folders.Where(f => f != folder));

    public IEnumerator<string> GetEnumerator() => _folders.AsEnumerable().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Equals(FolderList? other) => other is not null && _folders.SequenceEqual(other._folders);

    public override bool Equals(object? obj) => Equals(obj as FolderList);

    public override int GetHashCode() => _folders.Aggregate(0, HashCode.Combine);

    private sealed class JsonFormat : JsonConverter<FolderList>
    {
        public override FolderList Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            new((JsonSerializer.Deserialize<string?[]>(ref reader, options) ?? []).OfType<string>());

        public override void Write(Utf8JsonWriter writer, FolderList value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value._folders, options);
    }
}
