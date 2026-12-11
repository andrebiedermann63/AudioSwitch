<!-- AudioSwitch 15 -->
## Neu seit Version 10

- **Warnung bei stummen Programmen entfernt:** Windows gibt die Lautstärke fremder Programme nicht auf jedem PC heraus, deshalb konnte die Warnung nicht zuverlässig funktionieren. Die Einstellung dazu ist weg; ein alter Eintrag in der INI stört nicht. Hat ein Programm auf einem Gerät keinen Ton, im Windows-Lautstärkemixer nachsehen, ob es dort auf 0 steht.
- **Sprachdateien bleiben aktuell, jetzt auch im Download:** Die mitgelieferten Sprachdateien liegen in `Languages\Default`. Neue und geänderte Texte kommen bei Updates in den vorhandenen Sprachdateien an, selbst angepasste Texte bleiben erhalten.
- Ausführlichere Fehlersuche im Log mit `Debug=1`.

---

## New since version 10

- **Warning for silent programs removed:** Windows does not hand out the volume of other programs on every PC, so the warning could not work reliably. Its setting is gone; an old entry in the INI does no harm. If a program has no sound on one device, check in the Windows volume mixer whether it is at 0 there.
- **Language files stay up to date, now in the download too:** the shipped language files are in `Languages\Default`. New and changed texts reach existing language files on updates; texts you customised yourself are kept.
- More detailed troubleshooting in the log with `Debug=1`.

**Download:** AudioSwitch-15-Windows.zip below, unzip to a folder of your choice (e.g. `C:\Tools\AudioSwitch`) and start AudioSwitch.exe. Needs only the .NET Framework 4.8 that comes with Windows 10/11. Update: unzip over the old folder, settings are kept. If Windows Defender reports a threat by mistake, see [INSTALL-EN.md](https://github.com/andrebiedermann63/AudioSwitch/blob/main/INSTALL-EN.md#windows-defender).
