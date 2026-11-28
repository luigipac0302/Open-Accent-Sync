# OpenRGB Accent Sync

Make your RGB lighting follow your Windows accent color. Change your wallpaper, Windows picks a new accent color, and the LEDs on your setup (keyboard, mouse, motherboard, RAM, strips...) change with it, using [OpenRGB](https://openrgb.org).

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-blue) ![License](https://img.shields.io/badge/license-MIT-green) ![Version](https://img.shields.io/badge/version-1.0-orange)

## Features

- **Automatic sync**: watches the Windows accent color and applies it to all your OpenRGB devices.
- **Effects**: Static, Wave and Breathing, with adjustable speed.
- **Smooth color transition** when the accent color changes, with adjustable duration (0 to 5 s).
- **Native app**: a small `.exe` written in C# (no PowerShell running behind it, no runtime to install).
- **Modern dark UI** that follows the accent color and shows the current color.
- **System tray icon** that shows the current color. Left click opens the window; right click gives you Open, Sync now, Pause/Resume, Effect and Exit.
- **Start with Windows**, optionally minimized to the tray.
- **Multilingual**: follows your Windows display language (English, Portuguese and Spanish; other languages fall back to English).

## Requirements

- Windows 10 or 11 (64-bit) with .NET Framework 4.x (already included in Windows).
- [OpenRGB](https://openrgb.org) (the installer can download the official portable version for you).
- An internet connection only if OpenRGB needs to be downloaded.

## Installation

1. Download the latest zip from the [Releases](../../releases) page and extract it.
2. Run **`Instalar.bat`**.
3. The installer will:
   - find your OpenRGB installation, or offer to download the official portable version;
   - compile the program on your machine with the C# compiler that ships with Windows (nothing extra to install);
   - install it to `%LOCALAPPDATA%\OpenRGBAccentSync` and create Desktop and Start Menu shortcuts.
4. Open the app, check that the OpenRGB path is correct, and pick your effect.

Updating is the same: extract the new zip and run `Instalar.bat` again. Your settings are kept.

### Only build the `.exe`

Run **`Gerar-EXE.bat`**. It creates `OpenRGB-Accent-Sync.exe` in the same folder, and you can run it from there. If compilation fails, the compiler output is shown on screen.

### Windows SmartScreen / antivirus warning

The `.exe` is not digitally signed, so Windows SmartScreen may warn you the first time ("More info" -> "Run anyway"). That is why the full source code is included and the installer compiles it locally, so you can read exactly what you are running.

## How it works

1. The app reads the Windows accent color from the registry (`HKCU\Software\Microsoft\Windows\DWM\AccentColor`) every 1.5 seconds.
2. When it changes, the app talks to OpenRGB through its command line:
   - **Static**: `OpenRGB.exe --mode static --color RRGGBB` for all devices.
   - **Wave / Breathing**: the app reads each device's modes with `--list-devices` and uses the hardware's native wave or breathing mode with the accent color. Devices without that mode stay in static with the same color.
   - **Transition**: intermediate colors are sent in static mode, so the smoothness depends on how fast OpenRGB responds.
3. If OpenRGB is not running, the app starts it minimized.

## Configuration

Settings are stored in `%LOCALAPPDATA%\OpenRGBAccentSync\config.json` and are normally changed from the app window.

| Key | Values | Description |
| --- | --- | --- |
| `OpenRGBPath` | path | Location of `OpenRGB.exe` |
| `SyncEnabled` | `true` / `false` | Automatic sync on or off |
| `TrayStart` | `true` / `false` | Start minimized to the tray when launched with Windows |
| `Effect` | `Static` / `Wave` / `Breathing` | Lighting effect |
| `Speed` | `1` - `100` | Speed of Wave and Breathing |
| `TransitionMs` | `0` - `5000` | Color transition duration in milliseconds |
| `Language` | `auto` / `pt` / `en` / `es` | UI language (`auto` follows Windows) |

## Files and logs

All in `%LOCALAPPDATA%\OpenRGBAccentSync`:

- `OpenRGB-Accent-Sync.exe` - the program
- `config.json` - your settings
- `sync.log` - what the app did (detected devices and modes, commands sent, errors). Use the **Open log** button in the app.
- `install.log` - installer log

## Troubleshooting

- **Nothing changes on my devices**: open `sync.log`. Make sure OpenRGB detects your devices and that the path in the app points to the right `OpenRGB.exe`.
- **Wave or Breathing does nothing on a device**: not every device has these modes. Those devices stay in static with the accent color.
- **Compilation error during install**: copy the message shown on screen and open an [issue](../../issues).

## Uninstall

Run **`Desinstalar.bat`**. It removes the program, shortcuts and the Windows startup entry. OpenRGB itself is not uninstalled.

## Security and privacy

- The portable OpenRGB is downloaded only from `codeberg.org`, from the official release linked by openrgb.org, and its SHA-256 is verified when the release provides it.
- No external installer is executed.
- The app does not collect or send any data. It only reads the accent color from the registry and runs the local `OpenRGB.exe`.

## Languages

- English: this file
- Portugu&ecirc;s (Brasil): [docs/README.pt-BR.md](docs/README.pt-BR.md)
- Espa&ntilde;ol: [docs/README.es.md](docs/README.es.md)

The installer scripts also follow the Windows language.

## Project layout

| File | Purpose |
| --- | --- |
| `OpenRGB-Accent-Sync.cs` | Full source code of the app (single file, C# 5) |
| `OpenRGB-Accent-Sync.ico` | App icon |
| `Instalar.bat` / `Instalar.ps1` | Installer |
| `Gerar-EXE.bat` / `Compilar.ps1` | Build the `.exe` only |
| `Strings.ps1` | Installer texts (pt, en, es) |
| `Desinstalar.bat` / `Desinstalar.ps1` | Uninstaller |

## Credits and license

- Built on top of [OpenRGB](https://openrgb.org), an open-source RGB lighting control project. This app only calls its command line and is not affiliated with the OpenRGB project.
- Released under the [MIT License](LICENSE).
