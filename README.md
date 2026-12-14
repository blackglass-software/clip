# Blackglass Clip

A small clipboard tool for Windows that lives in the notification area: a history of what you copied, one click away, with the clean-up jobs that copied text so often needs.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/clip-menu-dark.png">
  <img alt="The Blackglass Clip menu open above the taskbar, with six earlier copies above the clean-up actions" src="docs/images/clip-menu-light.png">
</picture>

> **Status: pre-release.** The app works and is tested, but there is no published release yet and the builds are not yet code signed.

## What it does

- **Clipboard history in the tray.** Click the icon to see your last copies, text and pictures, newest first. Click one to put it back on the clipboard. Copying something again moves it to the top, not into the list twice.
- **Make plain text.** Strips fonts, colours and links from what you copied, so it pastes as plain text anywhere. From the menu, or with a hotkey you choose, which can paste in the same press.
- **Change case.** lower case, UPPER CASE or Proper Case.
- **Clean up links.** Turn a SharePoint or Teams sharing link into the plain address of the file, and unwrap an Outlook Safe Links address back to the real one.
- **Dashes to hyphens.** Replace en dashes, em dashes and the other look-alikes with the hyphen on your keyboard.
- **Trim spaces.** Remove the stray space or line break picked up at the start or end of what you copied.
- **Snippets.** Keep your own pieces of text, such as an address, a sign-off or a command, and put any of them on the clipboard from the menu. They are kept as plain text in the settings file, so they are not for passwords.
- **Type the clipboard.** Sends the text as key presses, for virtual machine consoles and remote sessions that refuse a paste. Press `Esc` to stop it.

## Why not just Win+V?

Windows has its own clipboard history, and it is good. Clip is for what it does not do: a history that is one click from the tray, plain text on a hotkey, the clean-up actions, and typing into windows that will not accept a paste. The two work side by side.

## What it does with your copies

- **The history is kept in memory only.** Nothing you copy is written to disk, and it is gone when the app closes.
- **Password managers are respected.** A copy that a program marks as not for clipboard histories, as password managers do, is never recorded.
- **You can overrule that for programs you name.** Some programs mark everything they copy that way, such as a remote desktop client passing on what you copied in the remote session. List a program in Settings under "Always keep copies from these programs" and its copies are kept, and logged if you have that switched on. The list is empty unless you add to it.
- **The log records events, not content, unless you ask for more.** Out of the box it says that the app started or that a hotkey was taken, never what was copied.
- **Logging what you copy is your choice.** Switch it on in Settings and the text of each copy is added to the log, with the program it came from, so you can find something you copied last week. It is off by default and asks before it turns on, because the log is a plain text file: a password copied from a program that does not mark it as private would be written there. You can list programs whose copies are never logged, and log files are deleted after 30 days, or a number you choose.
- **Pause** from the menu whenever you want nothing recorded or logged.
- **The log opens in [Blackglass Trace](https://github.com/blackglass-software/trace)** or any CMTrace-format viewer. Filter on the component `Copy` to see only what was copied.
- **No telemetry.** The app does not use the network at all.

## Using it

| To | Do this |
| --- | --- |
| Open the menu | Click the icon in the notification area, with either mouse button. |
| Put an earlier copy back | Click it in the menu. |
| Set hotkeys | Settings, click a hotkey box and press the keys. There are none until you choose them, so Clip never takes a key another program uses. |
| Type into a console | Choose "Type the clipboard", click where the text should go, and wait three seconds. Or give it a hotkey. |
| Start with Windows | Tick "Start Blackglass Clip when I sign in" in Settings. |

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/clip-settings-dark.png">
  <img alt="The Blackglass Clip settings window" src="docs/images/clip-settings-light.png">
</picture>

## Installing

Windows 10 or Windows 11, x64. Nothing else needs installing first: the .NET runtime is built in.

### MSI

The installer is per-machine and has no prompts, so it suits Intune, Configuration Manager and similar tools as it is.

```
msiexec /i BlackglassClip-<version>-x64.msi /qn
msiexec /x BlackglassClip-<version>-x64.msi /qn
```

It installs to `C:\Program Files\Blackglass\Clip` and adds a Start menu shortcut. Run silently, it does not start the app or set it to start with Windows: each user starts it from the Start menu and can tick "Start Blackglass Clip when I sign in" in Settings.

Run by double-clicking, it asks no questions and ends on a screen that says it has finished, with a tick box to start Blackglass Clip.

Installing a newer version replaces the older one, with no restart. The app is closed if it is running, and is started again from the Start menu or at the next sign-in.

### Portable

Unzip the portable zip anywhere and run `BlackglassClip.exe`. It makes no changes outside its own folder apart from its settings and its log.

### Settings and log

Each user's settings are in `%LocalAppData%\Blackglass\Clip\settings.json`, and the log is in the `Logs` folder beside it. Deleting the settings file resets them.

## Building

Needs the .NET 10 SDK on Windows.

```
dotnet build Clip.slnx
dotnet test Clip.slnx
```

`build\build-release.ps1` makes the MSI and the portable zip in `artifacts\release`.

The tests in `Blackglass.Clip.Tests` use the real clipboard of the session they run in, and put back the text that was on it.

## Licence

MIT. See [LICENSE](LICENSE).
