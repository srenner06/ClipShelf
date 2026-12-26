# ClipShelf

A Windows desktop app for organizing game recordings: sort new clips from an inbox into projects, without breaking the links in your video editor.

> Early development. You can set up games, preview new recordings and sort them, with undo. The projects page is still empty.

## Run from source

Requires Windows 10 or 11, the .NET 11 SDK and the WebView2 runtime (included with Windows 11).

If Windows ransomware protection (Controlled folder access) is on, it stops ClipShelf from changing files in folders such as `Videos`. When that happens, click **Allow ClipShelf** in the message, or allow `ClipShelf.exe` yourself under Windows Security > Virus & threat protection > Manage ransomware protection.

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
   ├─ Unused\                       clips you don't need for a project
   └─ Projects\
      └─ Messmer\
         └─ Footage\                recordings used in this project
            └─ 2026-09-13 18-59-43.mp4
```

Sort a recording before importing it into your video editor. It stays in `Footage` from then on, so the editor's links keep working.

ClipShelf never overwrites a file, and it leaves recordings alone that are still being written. Undo works until you close the app.

Unused clips can also go to the Recycle Bin or to another folder or drive, with one folder per game. When a clip goes to another drive, ClipShelf copies it, checks the copy and only then removes the original.

Settings are stored in `%LOCALAPPDATA%\ClipShelf\settings.json`. You can change them on the settings page.

## Projects

| Project | Purpose |
|---|---|
| `ClipShelf.Core` | Settings and file handling, no interface |
| `ClipShelf.Core.Tests` | Automated tests for `ClipShelf.Core` |
| `ClipShelf.UI` | The interface: Blazor components, no Windows-specific code |
| `ClipShelf.App` | The Windows window that hosts the interface |
