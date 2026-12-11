# AudioSwitch – Version history

Newest version first. As of 11.12.2026

## Version 15
- The **warning for silent programs** has been removed. Windows does not hand out the volume of other programs on every PC, so it could never work reliably. Its setting is gone; an old entry in the INI does no harm.

## Version 14
- Third attempt at the **warning for silent programs**: on this PC, Windows does not hand out the normal volume query for other programs. AudioSwitch now reads the volume of the individual channels instead. This way it detects “volume 0”, but not “muted”.

## Version 13
- Second attempt (no effect) at the **warning for silent programs**: version 12 still could not read the programs' volume. AudioSwitch now queries it from Windows directly in a different way.

## Version 12
- Fix (had no effect, see version 13): the **warning for silent programs** never triggered. AudioSwitch could not read the volume of individual programs. It now queries them the way Windows requires, and the warning appears when a program is at 0 or muted in the volume mixer.

## Version 11
- Troubleshooting the warning for silent programs: with `Debug=1` in the INI, AudioSwitch logs which programs it finds on the active device and their volume. Errors during this check are now always logged (once per error).

## Version 10
- The settings window is a little wider, so the small horizontal scrollbar is gone. A previously saved window width that is too narrow is widened automatically.
- The small windows (About, Check for new version, Restore) are at least wide enough to show their whole title.
- **Language files updated on upgrades:** new and changed texts of a new version now also reach existing language files. Texts you customised yourself are kept. The shipped files are now in `Languages\Default`; the file remembers the built-in texts in the `[Original]` section.
- The tray icon menu adapts its font to the scaling of the screen it opens on.

## Version 09
- Fix: version 08 could not be built (duplicate name in the settings window). Same content as version 08.

## Version 08
- New setting **Size of dialog windows** (factor, e.g. 1.5 = 150 %): enlarges text, spacing and buttons in the settings window, the About window and the restore window.
- **Check for a new version…** in the menu and the About window: AudioSwitch asks GitHub for the latest version and shows what is new, with a button to the download page. Nothing is ever downloaded automatically. Optionally AudioSwitch checks quietly at startup (off by default) and reports each new version only once.
- The short notice when switching now appears as a **hint at the mouse pointer** that disappears after 1.5 seconds by itself (instead of a Windows notification in the notification center). The same for backup and restore.
- The plain tray icon switches **immediately between white and black** when you change the Windows colour mode (light/dark).
- Settings window tidied up: icon style and icon size are now in a section “Tray icon” of their own right after the device list (next to the colours); hint texts are indented below their fields with more spacing.

## Version 07
- Settings window: the “Colour” row with the preview now has enough room and no longer overlaps; the “Default” button is aligned.
- The colour is greyed out while the “Plain” icon style is selected (it only applies to the “Tile” style).

## Version 06
- The tray icon is larger and easier to recognise: the symbol is measured and now fills almost the whole area.
- New **“Tile” icon style** (Settings → Language and display): white symbol on a coloured, rounded area, like many other tray icons. **Set the colour per device** (e.g. blue for headphones, green for speakers) to recognise the active device by its colour. With a preview in the settings window. “Plain” shows only the symbol, as before.
- AudioSwitch also works **without Equalizer APO**: if it is missing, there is just one hint instead of an error message after every change.

## Version 05
- New setting **Taskbar icon size** (under “Language and display”): automatic, 24, 32, 48 or 64 pixels. If the tray icons are enlarged, e.g. with Windhawk, the AudioSwitch icon stays sharp. From 32 pixels it is drawn a little bolder.
- New **About window** with version, license, a button for the GitHub page, a button for the log file and the most important paths.
- AudioSwitch is ready for GitHub: bilingual front page, installation guides in German and English, license, ready-built release ZIP via `make_release.bat`, and product sheets as PDF.

## Version 04
- **Warning for silent programs:** if a running program is muted or at volume 0 on the active device, AudioSwitch shows a notification. Clicking it opens the volume mixer. Windows remembers each program’s volume per device – this way you immediately find a program that has no sound on only one device.
- New **“Next device” hotkey**: steps through the connected devices like a left-click on the icon. Also in the menu as “Next device”.
- **Backup:** back up and restore the settings and the EQ files of all devices with one click. Each backup is a folder with the date in its name; before restoring, the current state is backed up automatically. Backup folder can be chosen.

## Version 03
- Settings take effect **immediately** and are saved automatically; there is only “Close” now. The bottom of the window shows whether everything worked or what is wrong.
- The settings window no longer stays on top, can be resized and remembers size and position. On a monitor with different scaling it rebuilds itself to fit.
- Autostart can also be switched on and off in the settings.
- Starting AudioSwitch a second time opens the settings of the running instance.
- New **log file** `AudioSwitch.log` for errors and hangs (over 5 seconds), detailed with `Debug=1` in the INI.
- Equalizer APO’s `config.txt` is only written when something really changes.
- `build.bat` reports in German or English, warns about a wrong location and starts AudioSwitch after building.

## Version 02
- Fewer reasons for Windows Defender false positives: the keyboard is no longer polled, the menu opens the normal way, and the EXE has a manifest.
- `build.bat` reports when Windows Defender has removed the new EXE right away.

## Version 01
- First version: fixed hotkey per output device, own equalizer per device via Equalizer APO, tray icon shows the active device, left-click switches to the next device.
- Settings window with device list, hotkeys, EQ files, Equalizer APO folder, language (German/English) and font size. Settings in an INI file with selectable location. Autostart.
