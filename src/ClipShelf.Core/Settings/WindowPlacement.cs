namespace ClipShelf.Core.Settings;

public sealed record WindowPlacement(int X, int Y, int Width, int Height, bool IsMaximized, int Zoom = 100);
