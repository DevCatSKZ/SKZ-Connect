<p align="center"><img src="https://raw.githubusercontent.com/DevCatSKZ/SKZ-Connect/main/installer/art/SKZ-Connect-glyph.png" width="96" alt="SKZ Connect"></p>

# SKZ Connect

**Controller verbinden. Belegung anpassen. Spielen.**

SKZ Connect bringt Nintendo-, PlayStation- und weitere Controller als Xbox- oder DualShock-4-Controller in Windows-Spiele und Emulatoren. Dazu gibt es eine Android-App, ein Kodi-/LibreELEC-Add-on und einen Linux-Dienst für SteamOS.

[Deutsch](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/README.md) · [English](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/README.en.md) · [Website](https://devcatskz.github.io/SKZ-Connect/)

![SKZ Connect – demo](https://devcatskz.github.io/SKZ-Connect/screenshots/uebersicht.png?v=1.0.29)

## Download

| Plattform | Version | Download |
|---|---|---|
| Windows 10 (2004+) / 11, x64 | 1.0.29 | [Setup / Portable](https://github.com/DevCatSKZ/SKZ-Connect/releases/latest) |
| Android 8+, arm64 / x86_64 | 0.9.6 Beta | [APK](https://github.com/DevCatSKZ/SKZ-Connect/releases/download/v1.0.29/SKZ-Connect-Android-0.9.6.apk) |
| Kodi / LibreELEC | 0.4.12 | [DevCatSKZ Repository](https://github.com/DevCatSKZ/kodi-repo) |
| Linux / SteamOS, x86_64 | 0.4.12 | [tar.gz](https://github.com/DevCatSKZ/SKZ-Connect/releases/download/v1.0.29/SKZ-Connect-Linux-0.4.12-x86_64.tar.gz) |

## Funktionen

- Bis zu acht Controller unter Windows, Joy-Con einzeln oder als Paar.
- Tastenbelegung, Tastatur und Maus, Turbo, Makros und Profile je Spiel.
- Gyro als Stick oder Maus, Flick-Stick und DSU für Emulatoren.
- 28 Modellbilder, umschaltbare reine Tastenansicht und 14 Farbschemata.
- Android: Switch-2-Controller über Bluetooth LE; virtuelle Ausgabe per Shizuku oder Root, alternativ Touch-Steuerung. Mit Shizuku oder Root gelten Belegung und Profile auch für PlayStation-, Xbox-, Wii- und viele andere Controller.
- Linux / SteamOS: Switch-2-Controller über BlueZ und uinput, mit systemd-Dienst und Installationsskript. Auf echter SteamOS-Hardware noch ungeprüft.
- Kodi: Switch-2-, PlayStation-, Xbox-, Wii- und viele andere Controller für Kodi und RetroArch; Akkuanzeige, Modellbilder und Skin-Widgets. Pakete für x86_64, ARM64 und ARM.

## Controller und Voraussetzungen

Windows unterstützt Switch 1/2 und NSO, Wii/Wii U, DualShock 4 und DualSense, ausgewählte PlayStation-Controller anderer Hersteller (u. a. HORI, Razer, Nacon), Kabel-Pads für die Switch und viele weitere Gamepads (u. a. 8BitDo, Stadia, Logitech). Xbox-Controller nutzen die native Windows-Unterstützung; auf Wunsch wirken Tastenbelegung und Profile auch dort im Spiel (braucht HidHide). Der Geräteumfang unterscheidet sich je Plattform: [Controller und Einrichtung](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/anleitung/windows.md).

Unter Android und in Kodi (LibreELEC) binden die Systemtreiber PlayStation-, Xbox-, Wii- und andere Controller an; SKZ Connect übernimmt sie dort und ergänzt Belegung und Profile. Diese Erweiterungen sind noch nicht mit echten Controllern geprüft.

Das Windows-Setup installiert ViGEmBus und HidHide. App und Setup sind nicht code-signiert; Windows kann beim ersten Start eine SmartScreen-Warnung anzeigen. Windows ist die Hauptplattform, Android eine Beta. Nicht alle Controller und Geräte sind mit echter Hardware geprüft. Die neuen Android-/Kodi-Ansichten wurden bislang beim Build und automatisiert geprüft.

## Dokumentation und Datenschutz

[Windows](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/anleitung/windows.md) · [Android](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/anleitung/android.md) · [Kodi](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/anleitung/kodi.md) · [SteamOS/Linux](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/anleitung/steamos.md) · [Problemlösung](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/anleitung/hilfe.md) · [Entwicklerdokumentation](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/README.md) · [Bauen und testen](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/docs/BUILDING.md)

Kein Konto, keine Werbung, keine Telemetrie. Controllerbetrieb funktioniert offline; die Windows-App kann GitHub auf Updates prüfen. Fehler bitte als [Issue](https://github.com/DevCatSKZ/SKZ-Connect/issues) melden. Diagnoseberichte vor dem Teilen auf persönliche Angaben prüfen.

## Lizenz

[MIT](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/LICENSE), © 2026 devcatskz. [Komponenten Dritter](https://github.com/DevCatSKZ/SKZ-Connect/blob/main/THIRD-PARTY-NOTICES.md).

Inoffizielles Projekt ohne Verbindung zu Nintendo, Sony oder Microsoft. Marken gehören ihren jeweiligen Inhabern.
