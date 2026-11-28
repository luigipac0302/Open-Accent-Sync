# OpenRGB Accent Sync 1.0

First stable release.

Make your RGB lighting follow your Windows accent color: change the wallpaper and your OpenRGB devices change with it.

## Highlights

- Automatic sync with the Windows accent color
- Effects: Static, Wave and Breathing, with adjustable speed
- Smooth color transition with adjustable duration
- Modern dark UI and a system tray icon that shows the current color
- Start with Windows, optionally minimized to the tray
- Follows your Windows language (English, Portuguese, Spanish)

## Download

- **`OpenRGB-Accent-Sync-Desktop-v1_0.zip`** (recommended): extract and run `Instalar.bat`. It finds or downloads OpenRGB, builds the app on your PC and creates the shortcuts.
- **`OpenRGB-Accent-Sync.exe`**: the standalone app. Run it and set the path to `OpenRGB.exe` with the **Change** button.

## Notes

- Requires Windows 10/11 (64-bit) and [OpenRGB](https://openrgb.org).
- The `.exe` is not digitally signed, so Windows SmartScreen may show a warning the first time ("More info" -> "Run anyway"). The full source code is in the repository, and the installer builds it locally.
- Wave and Breathing use each device's native modes; devices without them stay in static with the accent color.
