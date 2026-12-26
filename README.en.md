<p align="center"><img src="assets/logo.png" width="76" alt="Shitie logo"></p>
<h1 align="center">Shitie</h1>
<p align="center">Local-first clipboard history for Windows.</p>
<p align="center"><a href="https://github.com/lidongsheng123456/shitie/releases/latest"><strong>Download for Windows</strong></a> · <a href="README.md">中文</a> · <a href="LICENSE">MIT</a></p>

![UI overview with controlled demo data](docs/images/interaction-demo.gif)

Shitie saves clipboard history on your computer. Organize snippets with groups and multiple tags, inspect images, and copy saved content back when you need it. No account or subscription is required. **The current interface is in Simplified Chinese.**

## Highlights

- Search text, links, image entries and file names; pin frequently used items.
- Assign a group and multiple tags. Click a tag or search for `#tag`.
- Click an image for full-resolution viewing, wheel zoom, panning and PNG export.
- Keep independent copies of real files and folders, so moving the originals does not break saved copies.
- Edit organization in an anchored popover without leaving the preview. Status feedback stays below the content.
- WPF virtualized list; clipboard reading, copying and image decoding run in the background.

## Get started

1. Download `Shitie-version-windows.zip` from [Releases](https://github.com/lidongsheng123456/shitie/releases/latest).
2. Extract it and run `Shitie.exe`.
3. Copy something, then press **Ctrl+Shift+V**. Select to preview, double-click or press Enter to copy, then paste with Ctrl+V.

Windows 10/11 and .NET Framework 4.8 are required. The .NET SDK is not required. Closing the window keeps the tray app running. Exit from the tray menu or settings. Optional desktop installation:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/install.ps1
```

## Privacy and boundaries

History stays at `%LOCALAPPDATA%\Programs\Shitie\data\history` and is retained until you delete it. There is no application-level encryption: passwords and other sensitive clipboard content may be recorded. Pause recording when appropriate. Never upload your history folder to an issue.

Plain text, HTML/RTF, images and real file drops are supported. App-specific objects, virtual attachments and private handles cannot always be preserved or restored. Capturing begins when the app runs; it cannot recover content already replaced before startup. Releases are currently unsigned and include a SHA-256 checksum file.

## Build and contribute

```powershell
./scripts/build.ps1
./build/Shitie.Tests.exe
```

An interactive Windows desktop is needed for `--clipboard` tests; they temporarily replace the clipboard and attempt to restore it afterward. Quit the running app before testing.

Contributions to display scaling, multiple monitors, accessibility, format compatibility and translation are welcome. See [CONTRIBUTING](CONTRIBUTING.md). If Shitie helps you, a Star makes it easier to find again.
