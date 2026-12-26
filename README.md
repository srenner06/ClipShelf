# ClipShelf

A Windows desktop app for organizing game recordings: sort new clips from an inbox into one folder per video, without breaking the links in your video editor.

> Early development. The app opens, but does not read or move any files yet.

## Run from source

Requires Windows 10 or 11, the .NET 11 SDK and the WebView2 runtime (included with Windows 11).

```powershell
dotnet run --project src/ClipShelf.App
```

## Projects

| Project | Purpose |
|---|---|
| `ClipShelf.UI` | The interface: Blazor components, no Windows-specific code |
| `ClipShelf.App` | The Windows window that hosts the interface |
