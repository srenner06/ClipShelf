using ClipShelf.Core.Moments;

namespace ClipShelf.Core.Projects;

public sealed record DaVinciClip(string Path, IReadOnlyList<Moment> Moments);
