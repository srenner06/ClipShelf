# ClipShelf

A Windows desktop app for organizing game recordings: sort new clips from an inbox into one folder per video, without breaking the links in your video editor.

> Early development. The inbox works: preview new recordings and sort them, with undo. The videos page is still empty.

## Run from source

Requires Windows 10 or 11, the .NET 11 SDK and the WebView2 runtime (included with Windows 11).

```powershell
dotnet run --project src/ClipShelf.App
```

Run the tests with `dotnet test` from the `src` folder.

## Folder layout

Choose the folder that contains one folder per game. New recordings are expected in each game's `Raw` folder, and ClipShelf sorts them into the others:

```
OBS Captures\
└─ Elden Ring\
   ├─ Raw\                          new recordings
   ├─ Keep\                         worth keeping, no video planned
   └─ Videos\
      └─ Messmer\
         └─ Footage\                recordings used in this video
            └─ 2026-09-13 18-59-43.mp4
```

Sort a recording before importing it into your video editor. It stays in `Footage` from then on, so the editor's links keep working.

ClipShelf never overwrites a file, and it leaves recordings alone that are still being written. Undo works until you close the app.

Settings are stored in `%LOCALAPPDATA%\ClipShelf\settings.json`. The folder names can be changed there too.

## Projects

| Project | Purpose |
|---|---|
| `ClipShelf.Core` | Settings and file handling, no interface |
| `ClipShelf.Core.Tests` | Automated tests for `ClipShelf.Core` |
| `ClipShelf.UI` | The interface: Blazor components, no Windows-specific code |
| `ClipShelf.App` | The Windows window that hosts the interface |
