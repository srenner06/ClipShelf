# Changelog

## 1.8.0

- Highlight: **Unused clips are no longer out of sight.** A game's page now lists the clips you didn't use, in the game's folder and in your archive. Watch them, bring them back to the inbox or delete them, one or several at once. If you only want to see those in the game's folder, hide the archive in the settings
- Highlight: **Drop videos into ClipShelf.** Drag recordings into the inbox, or footage and finished videos into a project. ClipShelf asks each time whether to copy or move them, leaves out files that are already there, and tells you if a recording is already used somewhere else. Undo with Ctrl+Z
- New: Move a recording directly to another project. The button that shares it with another project now offers both
- New: Press Del to delete the open video, or the selected clips
- New: The inbox now asks before it deletes clips. If you don't need that, choose "Don't ask again" there. You can turn it back on in the settings
- Fixed: Closing a video with a quick second click didn't work in the inbox
- Fixed: Shift+click in the inbox could select more clips than you wanted, because it started at an older one
- Fixed: Pressing a key after a click could show a frame around the clip. It now only appears when you move with the Tab key
- Fixed: The progress line of an update no longer touches the text below it

## 1.7.0

- New: Step through a video frame by frame with Shift and the arrow keys, or with the two arrows below it. Hold the keys to move in slow motion
- New: Use the frame you see as the cover of a project. Open a recording or video there and click "Use frame as cover"
- New: Delete a project with everything in it. ClipShelf first shows what's inside
- New: Choose in the settings what deleting means: move to the Recycle Bin, as before, or delete permanently
- New: If a file can't go to the Recycle Bin, for example on a network drive, ClipShelf offers to delete it permanently
- New: The button is now simply called "Delete". Yellow means Recycle Bin, red means permanently
- Fixed: A file that is open in another program was reported as if there were no Recycle Bin

## 1.6.0

- Highlight: **Find the right moment in long recordings.** Recordings of 10 minutes or more show a strip of pictures below the video. Point at it to see that moment larger, and click to jump there. Your marked moments show up on it too
- New: "Create in DaVinci" adds your marked moments as markers
- New: You can rename recordings in the inbox and in projects, and their marked moments are kept. Open one and click the pencil or press F2
- New: "Show in Explorer" opens the folder of a recording with the file selected, in the inbox, in projects and for archived recordings
- New: You can move recordings and exported videos from a project to the Recycle Bin. Open one and click "Move to Recycle Bin"
- New: Answers to common questions, which you can open from the settings
- Fixed: After "Create in DaVinci", videos could play too slowly in DaVinci. ClipShelf now shows which setting to change
- Fixed: If a drive has no Recycle Bin, ClipShelf now says clearly that nothing was deleted

## 1.5.0

- New: The sidebar shows how many clips are waiting in the inbox
- Fixed: The inbox no longer scrolls by a few pixels while a clip is open

## 1.4.0

- Highlight: **All your recordings in one inbox.** Record with several programs, or keep recordings apart from your projects: add as many recording folders as you like in the settings. Clips move to your main folder when you sort them
- Highlight: **See your clips before you open them.** The inbox shows a picture and the length of each clip
- New: Sort a clip into another game than the one of its folder
- New: Open the pages with Ctrl+1 to Ctrl+5, and press ? on any page to see all keyboard shortcuts
- New: Close a clip in the inbox by clicking it again or pressing Esc
- New: Jump 5 seconds back or forward in a video with the left and right arrow keys
- New: Suggest an idea from the settings
- New: The settings are tidier, and important changes stand out in What's new
- Fixed: Clips in folders such as unknown or Desktop no longer count as a game of that name
- Fixed: The space key plays or pauses even after you clicked another button in the video

## 1.3.0

- New: Light theme. Choose light, dark or the same as Windows in the settings or on the setup screen
- New: ClipShelf remembers the zoom and shows it in the sidebar, where you can also go back to 100%. Zoom with Ctrl and the mouse wheel or with Ctrl and + or -
- New: If something goes wrong, ClipShelf keeps running and saves the details on your PC
- New: You decide whether to ignore an error, report it on GitHub or send a report without an account
- Fixed: The preview in the inbox stays large enough in small windows
- Fixed: Long game names no longer push project cards out of line

## 1.2.1

- Fixed: The inbox no longer scrolls by a few pixels while a clip is open

## 1.2.0

- New: Choose the language right on the setup screen

## 1.1.0

- New: ClipShelf works without an OBS script. Recordings without a game appear in the inbox, and you choose the game when you sort them
- New: Recordings directly in a game's folder appear in the inbox too, not only those in `Raw`
- New: If a recording's file name contains the game, the inbox fills it in for you

## 1.0.0

- New: ClipShelf is available in German. It follows your Windows language, and you can change it in the settings
- New: See how much space each game and project uses, under Games > Storage
- New: Use one recording in several projects without storing it twice
- New: Find a cover for a game on Steam, from its picture menu

## 0.9.1

- New: Videos show the title and description from YouTube once you add their link
- New: Video details open without the player
- New: The settings use the full width of the window
- Fixed: Removing a YouTube link no longer turns off the upload
- Fixed: What's new has a way back to the settings

## 0.9.0

The first version of ClipShelf.

- New: Sort new recordings from an inbox into projects, with undo
- New: See your projects as a list or as a board by status
- New: Create DaVinci Resolve projects with their footage and frame rate
- New: Keep notes, tags and YouTube details with each project
- New: Archive the footage of finished projects on another drive
- New: Pin games and projects to the sidebar
- New: Install updates from within the app
