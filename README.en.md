<p align="center"><img src="https://raw.githubusercontent.com/DevCatSKZ/SKZ-Connect/main/installer/art/SKZ-Connect-glyph.png" width="96" alt="SKZ Connect"></p>

# SKZ Connect

**Connect controllers. Customize inputs. Play.**

SKZ Connect brings Nintendo, PlayStation and other controllers to Windows games and emulators as Xbox or DualShock 4 controllers. An Android app, a Kodi/LibreELEC add-on and a Linux service for SteamOS are also available.

[Deutsch](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/README.md) · [English](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/README.en.md) · [Website](https://devcatskz.github.io/SKZ-Connect/)

![SKZ Connect – demo](https://devcatskz.github.io/SKZ-Connect/screenshots/uebersicht.png?v=1.0.29)

## Download

| Platform | Version | Download |
|---|---|---|
| Windows 10 (2004+) / 11, x64 | 1.0.29 | [Setup / Portable](https://github.com/DevCatSKZ/SKZ-Connect/releases/latest) |
| Android 8+, arm64 / x86_64 | 0.9.6 Beta | [APK](https://github.com/DevCatSKZ/SKZ-Connect/releases/download/v1.0.29/SKZ-Connect-Android-0.9.6.apk) |
| Kodi / LibreELEC | 0.4.12 | [DevCatSKZ Repository](https://github.com/DevCatSKZ/kodi-repo) |
| Linux / SteamOS, x86_64 | 0.4.12 | [tar.gz](https://github.com/DevCatSKZ/SKZ-Connect/releases/download/v1.0.29/SKZ-Connect-Linux-0.4.12-x86_64.tar.gz) |

## Features

- Up to eight controllers on Windows, with individual or paired Joy-Con.
- Remapping, keyboard and mouse, turbo, macros and per-game profiles.
- Gyro as stick or mouse, flick stick and DSU for emulators.
- 28 model images, an optional buttons-only view and 14 color schemes.
- Android: Switch 2 controllers over Bluetooth LE; virtual output via Shizuku or root, or touch controls. With Shizuku or root, remapping and profiles also apply to PlayStation, Xbox, Wii and many other controllers.
- Linux / SteamOS: Switch 2 controllers via BlueZ and uinput, with a systemd service and installer script. Not yet tested on real SteamOS hardware.
- Kodi: Switch 2, PlayStation, Xbox, Wii and many other controllers for Kodi and RetroArch; battery display, model images and skin widgets. Packages for x86_64, ARM64 and ARM.

## Controllers and requirements

Windows supports Switch 1/2 and NSO, Wii/Wii U, DualShock 4 and DualSense, selected PlayStation controllers by other brands (including HORI, Razer, Nacon), wired Switch pads and many other gamepads (including 8BitDo, Stadia, Logitech). Xbox controllers use native Windows support; optionally, remapping and profiles also work in games there (requires HidHide). Device support differs by platform: [controllers and setup](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/guide/windows.md).

On Android and in Kodi (LibreELEC), the system drivers handle PlayStation, Xbox, Wii and other controllers; SKZ Connect takes them over there and adds remapping and profiles. These additions have not yet been tested with real controllers.

The Windows setup installs ViGEmBus and HidHide. App and setup are not code-signed; Windows may display a SmartScreen warning on first launch. Windows is the main platform; Android is in beta. Not all controllers and devices have been tested with real hardware. The new Android/Kodi views have undergone build and automated checks so far.

## Documentation and privacy

[Windows](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/guide/windows.md) · [Android](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/guide/android.md) · [Kodi](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/guide/kodi.md) · [SteamOS/Linux](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/guide/steamos.md) · [Troubleshooting](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/guide/troubleshooting.md) · [Technical documentation](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/README.md) · [Build and test](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/BUILDING.md)

No account, ads or telemetry. Controllers work offline; the Windows app can check GitHub for updates. Report bugs as an [issue](https://github.com/DevCatSKZ/SKZ-Connect/issues). Review diagnostics for personal information before sharing them.

## License

[MIT](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/LICENSE), © 2026 devcatskz. [Third-party notices](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/THIRD-PARTY-NOTICES.md).

Unofficial project, not affiliated with Nintendo, Sony or Microsoft. Trademarks belong to their respective owners.
