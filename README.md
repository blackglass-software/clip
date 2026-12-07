# Blackglass Clip

A small clipboard tool for Windows that lives in the notification area: a history of what you copied, one click away, with the clean-up jobs that copied text so often needs.

> **Status: pre-release.** The app works and is tested, but there is no published release or installer yet and the builds are not yet code signed.

## What it does

- **Clipboard history in the tray.** Click the icon to see your last copies, text and pictures, newest first. Click one to put it back on the clipboard. Copying something again moves it to the top, not into the list twice.
- **Make plain text.** Strips fonts, colours and links from what you copied, so it pastes as plain text anywhere. From the menu, or with a hotkey you choose, which can paste in the same press.
- **Change case.** lower case, UPPER CASE or Proper Case.
- **Clean up links.** Turn a SharePoint or Teams sharing link into the plain address of the file, and unwrap an Outlook Safe Links address back to the real one.
- **Dashes to hyphens.** Replace en dashes, em dashes and the other look-alikes with the hyphen on your keyboard.
- **Type the clipboard.** Sends the text as key presses, for virtual machine consoles and remote sessions that refuse a paste. Press `Esc` to stop it.

## Why not just Win+V?

Windows has its own clipboard history, and it is good. Clip is for what it does not do: a history that is one click from the tray, plain text on a hotkey, the clean-up actions, and typing into windows that will not accept a paste. The two work side by side.

## What it does with your copies

- **The history is kept in memory only.** Nothing you copy is written to disk, and it is gone when the app closes.
- **Password managers are respected.** A copy that a program marks as not for clipboard histories, as password managers do, is never recorded.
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

## Building

Needs the .NET 10 SDK on Windows.

```
dotnet build Clip.slnx
dotnet test Clip.slnx
```

The tests in `Blackglass.Clip.Tests` use the real clipboard of the session they run in, and put back the text that was on it.

## Licence

MIT. See [LICENSE](LICENSE).
