# ClipShelf

A Windows desktop app for organizing game recordings: sort new clips from an inbox into projects, without breaking the links in your video editor.

> Early development. You can sort new recordings into projects, with undo, browse your games and projects, and see what still needs to be done.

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
   ├─ cover.jpg                     picture of the game, optional
   ├─ moments.json                  moments you marked in its recordings
   ├─ Raw\                          new recordings
   ├─ Unused\                       clips you don't need for a project
   └─ Projects\
      └─ Messmer\
         ├─ cover.jpg               picture of the project, optional
         ├─ Footage\                recordings used in this project
         │  └─ 2026-09-13 18-59-43.mp4
         ├─ Full fight.mov          video exported from your editor
         ├─ Full fight.jpg          its thumbnail, with the same name
         └─ project.json            tags, notes, video details and archived recordings
```

Sort a recording before importing it into your video editor. It stays in `Footage` from then on, so the editor's links keep working.

A project can have several videos. ClipShelf works out the status from what is there: a video is planned until its export is in the project folder, and uploaded once you enter its YouTube link. `project.json` only appears when you add such details, and a project works without it.

ClipShelf never overwrites a recording or video, and it leaves recordings alone that are still being written. Undo works until you close the app.

New recordings appear in the inbox on their own once they are finished. Select several clips to sort them together, and one undo puts them all back. The keyboard button in the inbox lists the shortcuts.

Mark good moments while you watch a clip, and click them later to jump back. They stay with the clip when you sort it. `moments.json` finds clips by their file name, so renaming a recording yourself loses its moments.

Unused clips can also go to the Recycle Bin or to another folder or drive, with one folder per game. When a clip goes to another drive, ClipShelf copies it, checks the copy and only then removes the original.

When a project is finished, **Archive** moves its recordings to another folder or drive in the same careful way. ClipShelf keeps their new location in `project.json`, shows them on the project page and can bring them back. **Link archived** adds recordings you moved there yourself, without touching them.

The home page shows what needs you next: clips to sort, projects to edit, videos to upload, and any problems with your folders.

The library shows your games and their projects. Sort them by last use or name, and filter them by what is still to do. The board shows the projects of all games by status.

The start button on a project page opens DaVinci Resolve if it is installed. You can choose another video editor in the settings.

With DaVinci Resolve, **Create in DaVinci** copies a command for its Lua console (Workspace > Console). It creates the project in a folder named after the game and adds the footage, with the frame rate of your recordings. This also works in the free edition, which other programs can't control directly.

Settings are stored in `%LOCALAPPDATA%\ClipShelf\settings.json`. You can change them on the settings page.

## Projects

| Project | Purpose |
|---|---|
| `ClipShelf.Core` | Settings and file handling, no interface |
| `ClipShelf.Core.Tests` | Automated tests for `ClipShelf.Core` |
| `ClipShelf.UI` | The interface: Blazor components, no Windows-specific code |
| `ClipShelf.App` | The Windows window that hosts the interface |
