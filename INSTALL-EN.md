# AudioSwitch – Installation and usage

AudioSwitch switches the audio output device with a hotkey. Every device has its own equalizer. The sound is shaped by **Equalizer APO**, a driver add-on without its own window or tray icon. AudioSwitch switches the device and tells Equalizer APO which EQ belongs to which device. Because every EQ is tied to its device, the right one is active automatically after switching.

## Two ways

- **Ready-built version (easy):** under **Releases**, download `AudioSwitch-<version>-Windows.zip`, extract it and start `AudioSwitch.exe`. Nothing has to be installed; AudioSwitch only needs .NET Framework 4.8, which ships with Windows 10 and 11.
- **From source:** on the GitHub page choose **Code → Download ZIP**, extract it and double-click `build.bat`. `build.bat` uses the C# compiler that ships with Windows, builds into the `App` folder and starts AudioSwitch right away.

Either way, extract to a fixed place where you can write, e.g. `C:\Tools\AudioSwitch` – not under `C:\Program Files`, because by default the settings are stored next to the EXE.

## Update

- **Ready-built version:** close AudioSwitch (right-click → Exit), extract the new ZIP into the same folder and let it overwrite files.
- **Source:** extract the new ZIP over the project folder and double-click `build.bat`. It closes AudioSwitch, rebuilds it and starts it again.

Settings (`AudioSwitch.ini`), backups (`Backups`), the log file and the EQ files are not in the ZIP and are kept.

## Usage

The tray icon shows the active device (headphones, speakers, headset, monitor). Semi-transparent means: a device is active that is not in the list.

- **A device’s hotkey**: makes this device the default device
- **Left-click** on the icon: switches to the next connected device of the list (or opens the menu, adjustable)
- **“Next device” hotkey**: optionally a hotkey of its own that steps through the devices like a left-click (Settings → Behaviour)
- **Right-click**: menu with all devices and their hotkeys, Next device, Edit equalizer, Equalizer APO: select devices, Windows sound settings, Settings, Autostart, Backup, App folder, Log file, About AudioSwitch, Exit
- **Starting AudioSwitch again** (e.g. double-click on the EXE) opens the settings of the running instance

## New version

Right-click → **Check for a new version…** (also in the About window). AudioSwitch asks GitHub for the latest version. If there is a new one, it shows what is new and opens the download page in the browser on request; nothing is ever downloaded automatically. Under *Behaviour* you can let AudioSwitch check quietly at startup (off by default); each new version is then reported only once. Install it as described under “Update”.

## Without Equalizer APO

AudioSwitch also works without Equalizer APO, as a pure switcher with fixed hotkeys, silence warning and backup. In the settings, under *Equalizer APO*, untick “Write device assignment to config.txt” and untick “Use its own equalizer” for every device. If you leave them ticked, AudioSwitch tells you once that Equalizer APO is missing.

## Tray icon

In the *Tray icon* section (right after the device list):
- **Icon style:** “Plain” shows only the symbol (white on a dark, black on a light taskbar). “Tile” shows a white symbol on a coloured area. Set the **colour** per device in the device list; the preview next to it shows the result. Default colours: headphones blue, speakers green, headset violet, monitor orange.
- **Icon size:** “Automatic” fits the normal taskbar. If the tray icons are enlarged with Windhawk, choose a larger number (with `Width=30`, e.g. 48 pixels) so the icon stays sharp.

## Setup

1. **Close other switching and sound tools** (e.g. SoundSwitch, FxSound). Otherwise they keep changing the default device or put a virtual device in between.
2. **Install Equalizer APO:** <https://sourceforge.net/projects/equalizerapo/>. At the end of the installation the *Device Selector* appears: tick every playback device that should get its own EQ (e.g. headphones and speakers). Then **restart Windows**.
3. **Get AudioSwitch** – extract the ready-built version or build from source (see above) – and start `AudioSwitch.exe`. On first start the settings window opens and suggests all connected devices:
   - Remove devices you don’t need (e.g. an HDMI monitor) with **Remove**.
   - Click each device, click into the **Hotkey** field and press the keys you want.
   - Done: everything is saved immediately. AudioSwitch creates one EQ file per device and adds the assignment to Equalizer APO’s `config.txt`.
4. Turn on **Start with Windows (autostart)** in the menu or in the settings.

## Settings window

Every change takes effect immediately and is saved automatically, so there is no “Save”, only “Close”. The bottom of the window shows whether everything was applied or what is wrong (e.g. two devices with the same hotkey).

Drag the window edge to resize it; AudioSwitch remembers size and position. Moved to a monitor with different scaling, it rebuilds itself there when you let go. Language and font size take effect immediately; the window is rebuilt briefly.

While you are in a «Hotkey» field, AudioSwitch’s hotkeys are switched off – otherwise you could not enter them there.

## Adjusting the equalizer

Right-click → **Edit equalizer** → choose a device. This opens the device’s EQ file in the Equalizer APO configuration editor. Move the sliders or add filters; every change can be heard immediately. Save with Ctrl+S.

The files are in Equalizer APO’s config folder under `AudioSwitch\<name>.txt` (umlauts rewritten, e.g. `Kopfhoerer.txt`), usually `C:\Program Files\EqualizerAPO\config\AudioSwitch\`. AudioSwitch only creates them if they are missing and never overwrites them. At first the EQ is neutral (all sliders at 0).

## What happens in config.txt

AudioSwitch appends a marked block at the end of `config.txt` and replaces it when something about the devices changes:

```
# >>> AudioSwitch (automatisch geschrieben, bitte nicht von Hand ändern)
# Headphones – Headphones (Realtek(R) Audio)
Device: {b3f8fa53-0004-438e-9003-51a46e139bfc}
Include: AudioSwitch\Headphones.txt
# Speakers – Speakers (Realtek(R) Audio)
Device: {0b3ad5e9-...}
Include: AudioSwitch\Speakers.txt
Device: all
# <<< AudioSwitch
```

Everything outside the block stays unchanged. Note: if there is already an EQ above it without a `Device:` line (e.g. the example from the installation, or from Peace), it applies to **all** devices in addition. The easiest fix is to open the Equalizer APO editor once, remove those entries from `config.txt` and save.

If you prefer to maintain config.txt yourself, turn off “Write device assignment to config.txt” in the settings. AudioSwitch only writes the file when the block really changes.

## Program without sound (warning)

Windows remembers the volume of **each program separately for each device** (Windows volume mixer). If, say, Visual Pinball is at 0 on the digital output, it stays silent there although the Windows test sound and all other programs play. On another device the same program can be at normal volume.

That is why AudioSwitch checks every few seconds whether a running program is muted or at 0 on the active device and then shows a notification. Clicking it opens the volume mixer. Each program is reported only once; only after it was louder again and drops to 0 again does the notification come back. Turn it off: Settings → Behaviour.

## Backup

Right-click → **Backup → Back up now** (or in the settings window). Every backup is a folder of its own, `AudioSwitch_YYYYMMDDa` (date, followed by a letter for several backups on the same day), with:
- `AudioSwitch.ini` – the settings
- `EQ\...` – the EQ files of all devices

**Restore…** lists all backups, newest first. Before restoring, AudioSwitch automatically backs up the current state, so nothing is lost. The backup folder can be chosen in the settings (default: `Backups` next to the EXE, `%variables%` allowed).

## Settings file (INI)

- Default: `AudioSwitch.ini` next to the EXE.
- Under **INI file** you can choose another location, e.g. `%APPDATA%\AudioSwitch\AudioSwitch.ini`. The `AudioSwitch.ini` next to the EXE then only contains the reference.
- Devices are identified by their Windows ID, which only applies to this PC. If a device is reinstalled (e.g. after a driver update), it sometimes gets a new ID. It then shows as “not connected” and has to be chosen again in the settings.
- Hotkeys are stored language-neutral in the INI, e.g. `Taste=Ctrl+Alt+K`.

## Notes

- **Hotkey in use:** if another program already uses the same combination, AudioSwitch reports it. Choose another one; combinations with **Ctrl+Alt** or **Win+Shift** are usually free.
- **Communication device:** by default AudioSwitch also switches the device for Teams, Zoom, Discord etc. This can be turned off in the settings.
- **After a major Windows update** Equalizer APO may stop working (the EQ can no longer be heard). Open **Equalizer APO: select devices…** in the menu, confirm with OK and restart. If that doesn’t help, simply install Equalizer APO again over the existing installation.
- **Write permissions:** Equalizer APO normally lets all users write to its config folder. If AudioSwitch reports at the bottom of the settings window that config.txt cannot be written, start AudioSwitch once as administrator and change a setting.
- **Larger tray icons:** Windows 11 cannot enlarge the notification-area icons by itself. The free Windhawk with the “Windows 11 Taskbar Styler” mod can (target `SystemTray.ImageIconContent > Grid#ContainerGrid > Image`, styles `Width=30` and `Height=30`). Then set the **icon size** in AudioSwitch under *Language and display* accordingly (e.g. 48 pixels) so the icon stays sharp.
- **Always show the icon:** Windows 11 hides new tray icons. Turn on “AudioSwitch” under *Settings → Personalization → Taskbar → Other system tray icons*.
- **Larger windows:** under *Language and display*, “Size of dialog windows” (e.g. 1.5 = 150 %) enlarges text, spacing and buttons of all AudioSwitch windows; the “font size” also applies to the menu.
- **Log file:** `AudioSwitch.log` next to the EXE (menu “Open log file”). It lists errors and UI hangs (over 5 seconds). For detailed diagnostics set `Debug=1` under `[Allgemein]` in the INI and restart AudioSwitch. At 1 MB the file is renamed to `AudioSwitch.old.log`.
- **Version:** shown in the title of the settings window and in “About AudioSwitch…”.

## Windows Defender

Self-compiled, unsigned programs are sometimes flagged as a threat by mistake, usually as “Wacatac” or “Bearfoos” with “!ml” at the end. That is a detection by machine learning: the EXE is new, unsigned and hardly anyone else has it.

AudioSwitch avoids the typical triggers:
- Hotkeys only via the official Windows function `RegisterHotKey`. The keyboard state is never read – that would look like a keylogger.
- No scripts, no PowerShell, no downloads, no access to hidden program parts.
- Version information and a manifest (normal user rights) are embedded in the EXE.

If it happens anyway:
1. *Windows Security → Virus & threat protection → Protection history*: open the entry and note the **threat name**, e.g. `Trojan:Win32/Bearfoos.A!ml`.
2. *Actions → Allow* (or *Restore* if the EXE is already in quarantine).
3. Optional: add the AudioSwitch folder under *Manage settings → Exclusions*. Then newly built versions are no longer scanned either.
4. Report the EXE to Microsoft as a false positive: <https://www.microsoft.com/wdsi/filesubmission> (“Incorrectly detected as malware”). After review the detection is usually removed within a few days.

`build.bat` reports it when the EXE is missing right after the build.

For a downloaded ZIP it helps to tick *right-click → Properties → Unblock* before extracting.
