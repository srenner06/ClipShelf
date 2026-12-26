# ClipShelf

A Windows desktop app for organizing game recordings: sort new clips from an inbox into one folder per video, without breaking the links in your video editor.

> Early development. The app lists and previews new recordings, but does not move any files yet.

## Run from source

Requires Windows 10 or 11, the .NET 11 SDK and the WebView2 runtime (included with Windows 11).

```powershell
dotnet run --project src/ClipShelf.App
```

Run the tests with `dotnet test` from the `src` folder.

## Folder layout

Choose the folder that contains one folder per game. New recordings are expected in each game's `Raw` folder:

```
OBS Captures\
└─ Elden Ring\
   └─ Raw\
      └─ 2026-09-13 18-59-43.mp4
```

Settings are stored in `%LOCALAPPDATA%\ClipShelf\settings.json`. To use a different name than `Raw`, change `InboxFolderName` there.

## Projects

| Project | Purpose |
|---|---|
| `ClipShelf.Core` | Settings and file handling, no interface |
| `ClipShelf.Core.Tests` | Automated tests for `ClipShelf.Core` |
| `ClipShelf.UI` | The interface: Blazor components, no Windows-specific code |
| `ClipShelf.App` | The Windows window that hosts the interface |
