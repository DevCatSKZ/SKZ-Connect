# SKZ Connect for Windows

[Deutsch](../anleitung/windows.md) · **English** · As of version 1.0.30

SKZ Connect connects Nintendo, PlayStation and Xbox controllers to Windows and passes them on to games, Steam and
emulators as a virtual Xbox 360 or DualShock 4 controller. Problems and solutions:
[Troubleshooting](troubleshooting.md).

## Requirements

- Windows 10 version 2004 (build 19041) or later, or Windows 11; 64-bit (x64).
- For Switch 2 controllers, a Bluetooth adapter with Bluetooth LE (4.0 or later). Pro Controller 2 and GameCube
  controller also work via USB cable. Switch 1, Wii and PlayStation controllers use classic Bluetooth.
- No .NET installation is needed; the app ships with its own runtime.

## Installation

1. Download `SKZ-Connect-Setup-<version>.exe` from the
   [release page](https://github.com/DevCatSKZ/SKZ-Connect/releases/latest) and run it.
2. Setup and app are not code-signed, so Windows SmartScreen shows “Windows protected your PC”: “More info” ›
   “Run anyway”.
3. If the drivers are missing, setup installs their official, signed installers:
   [ViGEmBus](https://github.com/nefarius/ViGEmBus) 1.22.0 creates the virtual controllers,
   [HidHide](https://github.com/nefarius/HidHide) 1.5.230.0 hides the original controllers from games. After installing
   HidHide, setup asks for a restart.
4. SKZ Connect starts in the notification area of the taskbar (system tray). Click the icon to open the window.

Setup also creates the scheduled task “SKZ Connect HidHide” so that hiding works without a prompt (see
[Duplicate controllers](#avoiding-duplicate-controllers)). Uninstalling removes the task, the autostart entry and the
HidHide permission and makes the controllers hidden by SKZ Connect visible again; ViGEmBus and HidHide themselves stay installed because other programs may use them.

Without installing: [portable version](troubleshooting.md#portable-version).

## Connecting controllers

| Controller | How to |
|---|---|
| Switch 2: Pro Controller 2, Joy-Con 2, GameCube controller | Briefly press the small SYNC button. After a few seconds the controller vibrates. Pro Controller 2 and GameCube controller also work via USB cable. |
| Switch 1: Pro Controller, Joy-Con, NES, SNES, N64, Mega Drive | Press the SYNC button until the lights run, then click the notification “New controller found”. |
| Wii Remote | Open the battery compartment and press the red SYNC button. |
| Wii U Pro Controller | Press the SYNC button on the bottom. |
| DualShock 4, DualSense | Hold PS + Share or PS + Create until the light bar blinks quickly, then click the notification “New controller found”. Alternatively via USB cable or the Windows Bluetooth settings. |
| Xbox | As usual via USB, Bluetooth or the Xbox Wireless Adapter. Over Bluetooth, “Pair controller …” can also pair the controller (hold the pairing button on top). |
| PlayStation controllers by other brands (e.g. HORI, Razer, Nacon) | Plug in the USB cable or wireless receiver; set the switch on the controller to PS4 or PS5, if there is one. |
| Wired Switch controllers (HORI, PowerA, PDP, Turtle Beach) | Plug in the USB cable. |
| Other gamepads (e.g. 8BitDo, Google Stadia, Logitech) | Connect via USB or in the Windows Bluetooth settings. SKZ Connect recognizes models from a bundled list. Rumble with Stadia, many 8BitDo models and Logitech F510/F710; gyro and battery level with many 8BitDo models. Can be turned off under *Use other gamepads*. |
| Bluetooth controllers by PowerA and others (“Lic Pro Controller”) | Hold the SYNC button; pairing and use like a Switch Pro Controller – but no NFC and usually no rumble. |

After that, a single button press is enough next time. Up to 8 controllers work at the same time.

- Do not pair Switch 2 controllers via “Bluetooth › Add device”. Such a Windows pairing disturbs the connection;
  SKZ Connect removes it itself.
- A Switch 2 controller remembers exactly one device. To use it on the Switch 2 again, pair it there once with SYNC;
  afterwards press SYNC on the PC again.
- SKZ Connect searches in the background, but not while someone is playing. It pairs known controllers by itself after
  SYNC and reports new ones – clicking the message opens pairing. For a targeted search, use
  “Search for controllers …” on the Controllers page or “Pair controller …” in the notification area menu (for one
  minute).
- PlayStation and Xbox controllers via Bluetooth, Joy-Con in the charging grip, wired controllers and other gamepads have not yet been
  tested with real hardware. Please send feedback as an [issue](https://github.com/DevCatSKZ/SKZ-Connect/issues).

## Window and notification area

- **Controllers page:** one card per player with live graphic, battery and connection. Buttons: *Vibrate* (which one
  is which?), *Disconnect* and *Settings* with the tabs Buttons, Fine-tuning, Gyro, Joy-Con, Extras, Details and Test.
  View *Large* or *Compact*.
- **Player order:** With two or more players, the bar above the cards swaps their slots. Player 1 is the first
  controller for Windows, Steam and games. Clicking the card title lets you choose the slot or rename the controller.
- **Notification area:** Right-click opens the menu with *Vibrate*, *Player slot*, *Appears as* and *Disconnect* for
  each player, plus *Output as*, the profile, *Quick guide* and *Open log*.

## Output: Xbox 360 or DualShock 4

- *General › Output › Controller appears as*: **Xbox 360** (default, works with almost all games and Steam) or
  **DualShock 4** (with motion data for Steam and emulators). Per controller: card › Settings › Buttons ›
  *Appears as*.
- *A/B/X/Y layout*: Xbox (by position, the bottom button is A) or Nintendo (by label).
- Controllers that Steam supports itself can also stay as they are: see [What do games see?](#what-do-games-see).
- Games normally see Xbox controllers directly. SKZ Connect shows battery and player slot and adds keyboard, mouse and
  macro mappings.
- **Mapping for Xbox controllers in games** (off by default): games then see a virtual controller instead of the original –
  with your button mapping and profiles. Requires HidHide, because the original has to be hidden, and works for at most two
  Xbox controllers at a time. If the original cannot be hidden, everything stays as before.

## Buttons and profiles

- *Button layout* page: Every button can trigger a controller button, a keyboard shortcut, a mouse button, turbo or a
  macro, including ready-made presets such as screenshot, Xbox Game Bar, volume or microphone mute. The keyboard icon
  next to a button assigns it by pressing a key.
- **Short, long, double:** A button can have up to three actions: short press, long press (from 0.4 seconds) and double
  tap. If “Double tap” is assigned, the short action comes a moment later.
- **Shift layer:** While a button set to “Shift layer” is held, the other buttons have a second mapping.
- **Per-game profiles:** A profile applies automatically while one of its programs is in the foreground. Profiles can
  be exported and imported as files.
- **Profile values:** Your own profile can also define what games see (original, Xbox 360 or DualShock 4), gyro as a stick
  and values for sticks, triggers and vibration. Anything not set stays as usual.

## Sticks, triggers, vibration

- *Sticks & vibration* page: dead zone, response curve, trigger thresholds, vibration and strength, turbo
  speed; separate values per controller type are possible.
- **Calibrate sticks:** card › Settings › Fine-tuning › *Calibrate …*. It measures center and edge; the values are
  stored only in SKZ Connect, the controller itself stays unchanged.
- **Test page:** the card's *Test* tab – sticks with roundness display, triggers, motion sensors, buttons, report rate
  and rumble test.

## Motion controls

- *Gyro & mouse* page: gyro as right stick (always, only while aiming, or via a button), gyro mouse, gyro acceleration
  and flick stick. Set it up with a preview: card › Settings › Gyro › *Set up …*.
- **Gyro for emulators (DSU):** *General › Advanced* (on by default). In the emulator, such as Cemu or Dolphin, enter
  `127.0.0.1` and port `26760` as the DSU/Cemuhook source; players 1 to 4 take the slots. A change takes effect after
  restarting SKZ-Connect. If another program already uses the port (such as DS4Windows), SKZ Connect runs without DSU.

## Joy-Con and Wii

- A left and a right Joy-Con automatically become one controller. To use one on its own: hold it sideways and press SL
  or SR. To rejoin: press L on the left and R on the right Joy-Con at the same time.
- Single Joy-Con held sideways or upright (switchable per Joy-Con).
- **Joy-Con 2 as a mouse:** lay it on its rail edge and slide it like a mouse.
- **Switch 1:** read amiibo (Pro Controller, right Joy-Con; saved as `.bin`), Ring-Con and IR camera (right Joy-Con),
  each under card › Settings › Extras.
- **Wii:** Nunchuk, Classic Controller and MotionPlus are detected; the pointer can control the mouse (sensor bar
  required).
- **PlayStation touchpad as a mouse** (*Joy-Con, Wii & PlayStation* page, off by default): one finger moves the pointer, two fingers scroll,
  click = left click, click with two fingers = right click. When off, the touchpad goes to the game if the controller appears
  there as a DualShock 4.
- **Pairing data** (*Joy-Con, Wii & PlayStation* page): take over pairings from a Switch via Bluepick_RCM/hekate or export them for
  another PC, optionally with a password.

## What do games see?

The *What do games see?* page lists the controllers a game currently finds and marks duplicates. *Fix* hides the surplus
originals.

- **Original or virtual:**
  - *Automatic* (default for new installations): Controllers that Steam supports itself (for example Switch 1 controllers,
    DualShock 4 and DualSense) stay as they are. SKZ Connect does not hide them or create a virtual controller, but still
    shows battery, connection and player slot. Switch 2 and Wii controllers get the virtual controller, as do all
    controllers with a custom mapping or custom values, and all controllers if Steam is not installed.
  - *Virtual controller*: always the virtual controller (default after updating from an older version).
  - *Original*: always the original, where Windows provides it as a gamepad. Custom mappings then have no effect in games.
  - Per controller: card › Settings › Buttons › *Appears as*.
- Games without Steam often do not see originals. For those, choose *Virtual controller* or create a profile with its own
  output.
- **Connect automatically:** choose for each controller whether it connects by itself when Windows and SKZ Connect start and
  on a button press. Controllers that are turned off wait for *Connect now*; Switch 2 controllers also connect with the
  SYNC button. Xbox controllers are connected by Windows itself.
- **Similar programs:** If DS4Windows, BetterJoy, reWASD or a similar program runs alongside SKZ Connect, a message appears
  (can be turned off).

## Avoiding duplicate controllers

Steam and many games support Switch 1, NSO and USB controllers, PlayStation controllers and wired pads themselves and
would otherwise see them twice.

- *General › Output › Hide original controllers* (on by default) hides them with HidHide. With the setup version this
  works without a prompt via the scheduled task; in the portable version Windows asks once for administrator rights.
- With the setup version, SKZ Connect hides the original before the virtual controller is created and re-announces it so
  that a running Steam releases it too. Restart Steam once only if a message asks you to.
- Controllers that stay original are not hidden.
- Turning it off makes the controllers hidden by SKZ Connect visible again. They stay hidden when you exit the program.
- To release a single controller: *card › Settings › Extras › Make visible again*.
- To do this later for one controller: card › Settings › Extras › *Shown twice?*.
- Virtual controllers are never hidden, Xbox controllers only with *Mapping for Xbox controllers in games*.
- *General › Advanced › Keep HidHide up to date* reports new HidHide versions; it only installs one after you confirm.

## Desktop mode and widget

- **Desktop mode** (*General*, off by default): When no game is running, the controller controls Windows – left stick
  mouse, right stick scrolling, A click, B right-click, X task view, Y on-screen keyboard, D-pad arrow keys, LB/RB
  back/forward, Start Enter, Back Esc, HOME Start menu, hold RT for a precise pointer. Hold Back + Start for one
  second to pause it; it is off in full-screen games and in programs with their own profile.
- **Desktop widget** (*General*, off by default): small card on the desktop with controllers, battery and connection.
  Right-click for options, double-click opens SKZ-Connect.

## Kodi on this PC

*General › Kodi › Set up the DevCatSKZ Repository in Kodi* places the repository directly in Kodi. Then in Kodi:
Add-ons › My add-ons › Add-on repository › DevCatSKZ Repository › Enable, then install SKZ Connect from it.
Kodi sees the controllers as Xbox controllers even without the add-on; the add-on additionally shows status and widget
(companion mode). *Download repository* saves the ZIP for another device. More: [Kodi](kodi.md).

## App and files

- **Updates:** At startup, SKZ Connect checks GitHub for a new version (can be turned off under *General › Advanced ›
  Check for updates*). After you confirm, it downloads the update from GitHub only, checks its size and – if GitHub
  provides it – the SHA-256 checksum, and installs it.
- **Appearance and language:** Dark, Light or Like Windows, 14 color schemes, 12 languages (“Automatic (like
  Windows)” follows the Windows display language).
- **Start with Windows** (*General › Connecting*, on after the first start).
- **Files:** settings `%APPDATA%\SKZ-Connect\settings.json`, log `%LOCALAPPDATA%\SKZ-Connect\bridge.log`;
  in the portable version in the `data` folder next to the EXE.
- **Third-party licences:** *General › Advanced* opens `THIRD-PARTY-NOTICES.md` from the program folder.
- **Drivers:** ViGEmBus has been archived since 2023 and no longer receives fixes; existing installations keep
  working. The startup log and the diagnostics list the installed versions of ViGEmBus and HidHide.

All features with their exact values (developer documentation, German): [FUNKTIONEN.md](../FUNKTIONEN.md).
