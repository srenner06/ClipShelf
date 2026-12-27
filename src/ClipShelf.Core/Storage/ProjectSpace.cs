using ClipShelf.Core.Projects;

namespace ClipShelf.Core.Storage;

public sealed record ProjectSpace(Project Project, long Footage, long SharedFootage, long Videos, long Total);
