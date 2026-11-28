<div align="center">

# Clipo

**A fast, lightweight clipboard history for Windows — right on Win+V.**

Search, pin, save to a folder, resize, recolor. English, Русский, 中文.

<img src="docs/panel-dark.png" width="300" alt="Clipo clipboard panel, dark theme">
&nbsp;&nbsp;
<img src="docs/panel-light.png" width="300" alt="Clipo clipboard panel, light theme">

</div>

## Features

- **Win+V** opens your history next to the text cursor. Drag the window anywhere and it remembers the spot.
- Keeps **text, images and files**: up to 300 items, 60 of them images. **Pinned** items are never removed and don't count toward the limit.
- **Instant search** and tabs: All / Text / Images / Pinned.
- Shows which app each item came from and when. Links are highlighted and HEX colors get a swatch.
- **Save to folder**: a global hotkey (Ctrl+Alt+S by default) saves the latest item. Inside the window use Ctrl+S or the button on a card. Text is saved as `.txt`, images as `.png`, and files are copied.
- **Scale** from 80% to 200%, with a slider or by dragging the window's bottom corners.
- **Appearance**: a full color wheel with brightness, HEX input, dark and light modes, and presets. The whole theme is derived from one color, so backgrounds stay calm and text stays readable.
- **Languages**: English, Russian and Chinese (Simplified). Clipo follows your Windows language until you pick one in Settings.
- History is stored locally and survives reboots. Clipo never goes online.
- Skips items that password managers mark as "don't keep in history".

<div align="center">
<img src="docs/settings.png" width="380" alt="Clipo settings: language, save folder, hotkey, scale and color wheel">
&nbsp;&nbsp;
<img src="docs/panel-zh.png" width="300" alt="Clipo in Chinese">
</div>

## Keyboard

| Keys | Action |
|---|---|
| Win+V | open / close |
| ↑ ↓, Enter | choose and paste |
| Shift+Enter | copy only, don't paste |
| Ctrl+1…9 | paste item by number |
| Ctrl+S | save item to the folder |
| Ctrl+P | pin / unpin |
| Del | delete item |
| Tab | next tab |
| Esc | clear search / close |
| Ctrl+Alt+S | save the latest item (works anywhere, configurable) |

## Install

Download **ClipoSetup.exe** from [Releases](../../releases) and run it. No admin rights needed: Clipo installs to `%LOCALAPPDATA%\Programs\Clipo`. The installer can enable autostart and take Win+V over from the built-in Windows clipboard history. Explorer restarts for a couple of seconds when it does. To uninstall, use Settings → Apps.

Prefer a portable app? Download **Clipo.exe** from Releases and run it as is.

> The executables are not code-signed, so Windows SmartScreen may show a warning. Click **More info → Run anyway**.

Requirements: Windows 10 or 11 (.NET Framework 4.8 is built in).

## Build from source

Nothing to install: the build uses the C# compiler that ships with every copy of Windows.

```bat
build.bat
```

Output: `bin\Clipo.exe` and `bin\ClipoSetup.exe`. Silent install: `ClipoSetup.exe /S`.

## Data

Everything lives in `%APPDATA%\Clipo`: `history.json` (history), `img\` (images) and `settings.json` (settings). The history is stored unencrypted, on this computer only. Set the `CLIPO_HOME` environment variable to keep the data somewhere else, for example on a USB stick.

## License

[MIT](LICENSE): free to use, modify and share.
