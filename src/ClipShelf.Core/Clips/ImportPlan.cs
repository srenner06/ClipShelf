namespace ClipShelf.Core.Clips;

public sealed record ImportPlan(IReadOnlyList<Recording> Videos, IReadOnlyList<string> Problems, IReadOnlyList<string> KnownVideos, string? MoveProblem);
