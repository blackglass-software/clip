# Changelog

All notable changes to Blackglass Clip are recorded here. Versions follow [Semantic Versioning](https://semver.org/).

## Unreleased

- Trim spaces, in the Clean up menu: removes spaces, tabs and line breaks from the start and end of the text on the clipboard.
- Snippets: your own pieces of text, listed in Settings and put on the clipboard from the menu.
- A list in Settings of programs whose copies are always kept, even when the program asks for them to be left out. Useful for a remote desktop client, which marks everything copied in the remote session that way.
- The installer now ends on a screen that says it has finished, with a tick box to start Blackglass Clip. A silent install shows nothing and does not start the app.
- When a copy is left out and Windows does not say which program made it, the log now names the program that was in front and the kinds of content the copy held.
- Installing over, or removing, a running copy no longer pauses for a minute or more on "Validating install" on PCs where Restart Manager is switched off by policy.
- The menu now opens above the taskbar instead of over it.
- When a copy is left out of the history because its program asked for that, the log now names the program.

## 0.1.0

The first release.

### Clipboard history

- A history of the last copies, text and pictures, in a menu on the notification area icon. Clicking one puts it back on the clipboard.
- Copying something again moves it to the top instead of adding it twice.
- The history is kept in memory only and is gone when the app closes.
- Copies that a program marks as not for clipboard histories, as password managers do, are never recorded.
- Pause, for when nothing should be recorded.

### Working on what was copied

- Make plain text, from the menu or with a hotkey, which can paste in the same press.
- Change case: lower case, UPPER CASE and Proper Case.
- Turn a SharePoint or Teams sharing link into the plain address of the file, and unwrap an Outlook Safe Links address.
- Replace en dashes, em dashes and their look-alikes with hyphens.
- Type the clipboard as key presses, for consoles and remote sessions that refuse a paste.

### Settings and the log

- No hotkeys are taken until they are chosen in Settings.
- A CMTrace-format log of what the app does, which opens in Blackglass Trace.
- Logging the text of each copy is an option that is off by default and warns before it turns on, with a list of programs whose copies are never logged and a limit on how long log files are kept.

### Installing

- A per-machine MSI with no prompts, suitable for Intune and Configuration Manager. A newer version replaces an older one while the app is running, with no restart.
- A portable zip that needs no installation.
- The .NET runtime is built in, so nothing else needs installing first.

### Known limitations

- The release files are not yet code signed. Windows may show a SmartScreen prompt for a downloaded file, and a PC with Smart App Control switched on will refuse to run it.
- x64 only.
