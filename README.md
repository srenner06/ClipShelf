# ClipShelf

A Windows app for organizing game recordings: sort new clips into projects, without breaking the links in your video editor.

Everything stays on your PC: no account, no cloud, no tracking.

Website: [English](https://srenner06.github.io/ClipShelf/) · [Deutsch](https://srenner06.github.io/ClipShelf/de/)

[![Watch ClipShelf in 30 seconds](docs/demo/en.jpg)](https://srenner06.github.io/ClipShelf/)

**[Watch the demo on the website](https://srenner06.github.io/ClipShelf/)** (30 seconds, no sound)

- **Inbox:** watch new recordings, mark good moments and sort several clips at once, with undo. Long recordings show a strip of pictures, so you find the right spot quickly.
- **Drag and drop:** drop recordings into the inbox, or footage and finished videos into a project.
- **Works with plain OBS:** no script needed. If a file name contains the game, ClipShelf fills it in.
- **Projects:** see what is still to do, as a list or as a board by status.
- **DaVinci Resolve:** create a project with its footage and frame rate. This also works in the free edition.
- **Covers:** find a picture for a game on Steam, use a frame from your video for a project, or choose your own.
- **Storage:** see how much space each game and project uses.
- **One recording, several projects:** make a full playthrough and a boss video from the same recording. It is only stored once.
- **Archive:** move the footage of finished projects to another drive, and bring it back when you need it.
- **Unused clips:** clips you didn't use stay visible on the game's page, so you can still watch, use or delete them.
- **Plain folders:** your files stay normal files in normal folders, also without ClipShelf.

## Install

Download [ClipShelf-win-Setup.exe](https://github.com/srenner06/ClipShelf/releases/latest/download/ClipShelf-win-Setup.exe) and run it. It works on 64-bit Windows 10 and 11 and needs no admin rights.

**"Windows protected your PC":** the installer isn't signed, so Windows may warn you. Click **More info > Run anyway** if you downloaded it from this page.

**Ransomware protection:** if Controlled folder access is on, Windows stops ClipShelf from changing files in folders such as `Videos`. Click **Allow ClipShelf** in the message, or allow it yourself under Windows Security > Virus & threat protection > Manage ransomware protection.

ClipShelf looks for updates when it starts and installs them when you say so. You can turn that off in the settings.

To uninstall it, open **Settings > Uninstall** in ClipShelf, or the installed apps in Windows. Your recordings, projects and settings stay.

**Themes:** Light, dark or the same as Windows. You can choose on the setup screen or later in the settings.

**Zoom:** Hold `Ctrl` and turn the mouse wheel, or press `Ctrl` with `+`, `-` or `0`. ClipShelf remembers the size.

**Languages:** ClipShelf is available in English and German. It starts in your Windows language, and you can choose another one on the setup screen or later in the settings.

## Pictures

| | |
|---|---|
| <picture><source media="(prefers-color-scheme: light)" srcset="docs/screenshots/en/home-light.png"><img src="docs/screenshots/en/home-dark.png" alt="Home page with clips to sort, projects to edit and videos to upload"></picture> | <picture><source media="(prefers-color-scheme: light)" srcset="docs/screenshots/en/board-light.png"><img src="docs/screenshots/en/board-dark.png" alt="Board with projects by status"></picture> |
| <picture><source media="(prefers-color-scheme: light)" srcset="docs/screenshots/en/project-light.png"><img src="docs/screenshots/en/project-dark.png" alt="Project page with videos, footage, tags and notes"></picture> | <picture><source media="(prefers-color-scheme: light)" srcset="docs/screenshots/en/storage-light.png"><img src="docs/screenshots/en/storage-dark.png" alt="Storage page with the space each game uses"></picture> |
| <picture><source media="(prefers-color-scheme: light)" srcset="docs/screenshots/en/inbox-light.png"><img src="docs/screenshots/en/inbox-dark.png" alt="The inbox with a clip, its strip of pictures and marked moments"></picture> | <picture><source media="(prefers-color-scheme: light)" srcset="docs/screenshots/en/game-light.png"><img src="docs/screenshots/en/game-dark.png" alt="A game's page with its projects and unused clips"></picture> |

The games in these pictures are invented. The boss fight in the demo is from Hollow Knight by Team Cherry.

## How it works

Looking for a quick answer? See the [questions and answers](https://srenner06.github.io/ClipShelf/faq.html).

Choose the folder OBS saves to as your main folder. ClipShelf keeps one folder per game in it and sorts new recordings into projects:

```
OBS Captures\
└─ Saltwick\
   ├─ cover.jpg                     picture of the game, optional
   ├─ moments.json                  moments you marked in its recordings
   ├─ Raw\                          new recordings, optional
   ├─ Unused\                       clips you don't need for a project
   └─ Projects\
      └─ The Lamplighter\
         ├─ cover.jpg               picture of the project, optional
         ├─ Footage\                recordings used in this project
         │  └─ 2026-12-23 21-14-02.mp4
         ├─ Full fight.mp4          video exported from your editor
         ├─ Full fight.jpg          its thumbnail, with the same name
         └─ project.json            tags, notes, video details and archived recordings
```

New recordings appear in the inbox from three places:

| Where the recording is | What you do |
|---|---|
| In a game's `Raw` folder | Pick a project |
| Directly in a game's folder | Pick a project |
| Directly in the main folder | Pick a game, then a project |

If the file name contains the game, such as `Saltwick 2026-12-26 20-00-00.mp4`, ClipShelf fills it in and you only confirm it. Many recorders name their files this way.

`Raw` can have another name, which you set in the settings. Videos in other subfolders are left alone. Finished videos lying directly in one of these folders also show up as new recordings, so keep them in a project or a folder of their own.

If a recording is in the wrong game, choose **Other game** when you sort it.

Sort a recording before importing it into your video editor. It stays in `Footage` from then on, so the editor's links keep working.

ClipShelf never overwrites a recording or video, and it leaves recordings alone that are still being written. Undo works until you close the app. Pages update on their own when files change.

### Drag and drop

Drop videos or whole folders into the inbox, or onto **Footage** or **Videos** in a project. ClipShelf asks each time whether to copy or move them. A copy needs the space again, and undoing it only removes the copy.

Files that are already there are left out. If a recording seems to be in ClipShelf already, for example in another project, it tells you where before you choose. It compares the size, the name and the date, not the content.

### Keyboard shortcuts

| Keys | What they do |
|---|---|
| `Shift` + `←` or `→` | One frame back or forward. Hold them for slow motion |
| `F2` | Rename the open recording |
| `Del` | Delete the open video, or the selected clips |
| `Ctrl` + `Z` | Undo |

The keyboard button at the top of the sidebar shows all shortcuts. In a project, **Use frame as cover** turns the picture you see into the project's cover.

### Several recording folders

You can keep recordings apart from your projects, or record with several programs. Choose a main folder for your games and projects, then add the folders your programs save to under **Settings > Other recording folders**, or right on the setup screen.

- **One inbox:** clips from all folders appear together, sorted by date. When you sort one, it moves to your main folder.
- **Games:** a folder in a recording folder counts as a game. `HollowKnight` is recognized as your game `Hollow Knight`, and clips in folders such as `Desktop` or `Replays` wait for you to pick a game.
- **Another drive:** ClipShelf copies the clip in the background, checks the copy and only then removes the original.
- **Not connected:** if a folder can't be reached, the rest keeps working.

ClipShelf only shows projects in the main folder. If you choose a new main folder, move your existing game folders there yourself.

### Recording with OBS

ClipShelf works with plain OBS: choose the folder set under **Settings > Output > Recording Path** as your main folder or add it as another recording folder, and pick the game when you sort a recording.

To skip that step, let OBS sort by game. This is the setup ClipShelf was made with. It uses the free script [Smart Replay Mover](https://github.com/SlonickLab/Smart-Replay-Mover), which detects the game you are playing:

1. Download the script from its [releases](https://github.com/SlonickLab/Smart-Replay-Mover/releases), extract it and move the `.lua` file to a folder where it can stay.
2. In OBS, open **Tools > Scripts**, click **+** and select the file.
3. Set **Folder template** to `{game}/Raw`. The default `{game}` works too, but `Raw` keeps new recordings apart from everything else.
4. Tick **Organize recordings**, unless you only use the replay buffer.
5. In ClipShelf, choose the folder OBS saves to, not the folder of a single game.

If the script doesn't recognize a game, the recording goes to its fallback folder, `Desktop` by default, and ClipShelf shows that as a game. You can teach the script the game's name under **Custom Names**.

The script isn't part of ClipShelf. These steps are for version 2.21.

Other recorders work as well if they save to one folder, or to one folder per game.

### Status

A project can have several videos, and ClipShelf works out the status from the files:

| Status | Meaning |
|---|---|
| To do | Nothing has been exported yet |
| Editing | You are working on it, or some of its videos are exported |
| To upload | Everything is exported, and a video is still meant for YouTube |
| Done | Everything is exported, and nothing is left to upload |
| On hold | You paused it |

A video counts as exported once a file with its name is in the project folder. Switch on **Upload to YouTube** for a finished video if the project should wait for its link. Once you paste the link, ClipShelf shows the title and description from YouTube.

### One recording in several projects

**Use in or move to another project** on a clip in a project's footage does one of two things: it moves the clip to another project of the same game, or adds it there while it stays in this one. If you add it, both folders contain the real file, but Windows stores it only once (a hard link). You can rename, archive or delete one without affecting the other. This needs a drive formatted with NTFS. Explorer counts the file in both folders, while ClipShelf's storage page counts it once per game.

If you archive both projects, the archive keeps one copy. The space on your PC is freed once every project that uses the recording is archived.

### Unused clips and the archive

You can choose an archive in the settings, for example a folder on another drive. It gets one folder per game. It has to be outside the main folder, or it would show up as a game. When a recording goes to another drive, ClipShelf copies it, checks the copy and only then removes the original.

**Not using it** in the inbox puts a clip into the archive or into a folder in the game, or deletes it. You choose which in the settings. The game's page lists the clips you didn't use under **Unused clips**, where you can watch them, bring them back to the inbox or delete them. If you only want to see those in the game's folder, hide the archive in the settings.

When a project is finished, **Archive** moves its footage to the archive too and remembers where it is. **Link archived** adds recordings you moved there yourself, without touching them.

### Deleting

You can delete recordings, exported videos and whole projects: open one and click **Delete**. Files go to the Recycle Bin, or are deleted permanently if you choose that in the settings. ClipShelf asks first. For clips in the inbox that go to the Recycle Bin, you can turn the question off.

Network drives and most USB sticks have no Recycle Bin, so ClipShelf asks there whether to delete permanently.

### DaVinci Resolve

**Create in DaVinci** copies a command that you paste into the Lua console (Workspace > Console). It creates the project in a folder named after the game and adds the footage, with your marked moments as markers. DaVinci doesn't let scripts set the playback frame rate, so you change it yourself in the project settings. ClipShelf shows you where, until you hide that tip. You can choose another video editor in the settings, but this button only works with DaVinci Resolve.

### Privacy

ClipShelf never uploads your recordings, and it sends nothing about you or your usage by itself. It only goes online for these things:

- **Updates:** it asks GitHub for a new version when it starts. You can turn that off in the settings.
- **Covers:** when you use **Find cover**, the name you search for goes to Steam.
- **Questions and answers:** the button in the settings opens the website in your browser and adds your version of ClipShelf to the address. The page then asks GitHub whether there is a newer one.
- **YouTube:** when you add a link to a video, ClipShelf reads its title and description from YouTube.
- **Error reports:** only when you click **Send report** after an error. The report goes to a server run by the developer and contains the error details, the ClipShelf, Windows and .NET versions, what you write about it and whether you can still use ClipShelf. The server also stores a shortened IP address. Error details can contain names of files and folders, but not the path to your Windows user folder. **Report on GitHub** opens GitHub with the same details filled in, and they are public once you submit them.

### Where ClipShelf keeps its data

- **Next to your recordings:** `project.json` holds tags, notes, video details and archived recordings, and only appears when you add some. `moments.json` finds clips by their file name, so rename recordings in ClipShelf: open one and click the pencil next to its name, or press `F2`. If you rename a file in Explorer, its moments are lost until it has its old name again. For recordings without a game, it is in the folder they were recorded to until you sort them.
- **In `%APPDATA%\ClipShelf`:** your settings, pins and the window's size. If ClipShelf can't read `settings.json`, it keeps a copy as `settings.damaged.json` and asks again. Errors are saved in `errors.log`. It is never sent by itself, and you find it under **Settings > Problems**.

## Development

You need the .NET 11 SDK and the WebView2 runtime, which is included with Windows 11.

```powershell
dotnet run --project src/ClipShelf.App
```

Run the tests with `dotnet test` from the `src` folder.

Debug builds have a **Developer** page in the sidebar. It opens screens that are hard to reach, such as the first start, errors and updates, without touching your settings. It can also send a real test report.

| Project | Purpose |
|---|---|
| `ClipShelf.Core` | Settings and file handling, no interface |
| `ClipShelf.Core.Tests` | Automated tests for `ClipShelf.Core` |
| `ClipShelf.UI` | The interface: Blazor components, no Windows-specific code |
| `ClipShelf.App` | The Windows window that hosts the interface |

Inside each project, files are grouped into folders by topic, and the tests use the same folders as `ClipShelf.Core`.

### Adding a language

1. Copy each `Texts.resx` in `ClipShelf.Core`, `ClipShelf.UI` and `ClipShelf.App` to `Texts.<language>.resx`, for example `Texts.fr.resx`, and translate the values.
2. Add the language to `AppLanguage.Available` and to `SatelliteResourceLanguages` in `ClipShelf.App.csproj`.

A test then checks that no text or placeholder is missing.

### Releasing

1. Add the new version to `CHANGELOG.md` and push it to `main`. Start each line with `New:` or `Fixed:`. For changes worth reading, use `Highlight: **Title.** Text` at the top.
2. Push a tag with the same version:

```powershell
git tag v1.2.0 -m "ClipShelf 1.2.0"
git push origin v1.2.0
```

GitHub then tests, builds and publishes the release. The version comes from the tag, so there is nothing else to change. Without a changelog entry, or without the address for error reports in the secret `CLIPSHELF_REPORT_DSN`, the release stops before anything is published.

If the tag doesn't start the release, open **Actions > Release > Run workflow** on GitHub and choose the tag there.

`pack.ps1` builds the same installer on your PC, for the newest version in the changelog.

## License

[MIT](LICENSE)
