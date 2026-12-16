# Warp

![Warp](Warp.png)

Someone sends a Google Drive link and you want the folder in Explorer, not a browser tab. Warp does that.

- Copy a Drive link and a card pops up with the folder. Click **Open in Explorer**. Files open with the file selected.
- **Ctrl+Alt+G** opens the Drive link on the clipboard.
- Works with folders, files, Docs and Sheets, in My Drive and shared drives.
- It reads the index Google Drive for desktop already keeps on your PC, so it's instant and works offline. It sends nothing anywhere.

## Install

With [Loadout](https://github.com/mickeyperry/loadout): install Warp.

By hand: download `Warp.exe` from [Releases](../../releases/latest) and double-click it. No admin needed. It sits in the tray and starts with Windows; you can turn that off in the tray menu.

Windows may say "Windows protected your PC", because the app isn't code-signed. Click **More info > Run anyway**.

Needs Google Drive for desktop, signed in. Things that are only shared with you have no folder on your PC. In Drive, use **Organize > Add shortcut** first.

## Build

`build.ps1` makes `dist\Warp.exe` with the C# compiler that comes with Windows.

## Uninstall

Remove it in Loadout, in Settings > Apps, or from the tray menu.

---

Made by [Mickey Perry](https://mickeyperry.github.io). More tools in [Loadout](https://github.com/mickeyperry/loadout).
