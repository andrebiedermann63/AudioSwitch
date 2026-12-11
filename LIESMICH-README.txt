AudioSwitch - fertig gebaute Version / ready-built version
=========================================================

DEUTSCH

AudioSwitch wechselt das Audio-Ausgabegeraet per Tastenkombination, mit eigenem
Equalizer pro Geraet (ueber das kostenlose Equalizer APO).

Voraussetzung: Windows 10 oder 11 (das noetige .NET Framework 4.8 ist dabei).
Fuer die Equalizer: Equalizer APO, https://sourceforge.net/projects/equalizerapo/
  Im "Device Selector" die gewuenschten Geraete anhaken, danach Windows neu starten.

Installation:
  1. Vor dem Entpacken: Rechtsklick auf die ZIP -> Eigenschaften -> "Zulassen" anhaken -> OK.
  2. Den Ordner AudioSwitch an einen festen Ort entpacken, z. B. C:\Tools\AudioSwitch
     (nicht unter C:\Programme - die Einstellungen werden im selben Ordner gespeichert).
  3. AudioSwitch.exe starten. Das Einstellungsfenster schlaegt alle Geraete vor:
     pro Geraet ins Feld "Tastenkombination" klicken und die Tasten druecken.
  4. Im Menue (Rechtsklick auf das Symbol unten rechts) "Mit Windows starten" einschalten.

Update:
  AudioSwitch beenden, die neue ZIP in denselben Ordner entpacken und Dateien ueberschreiben lassen.
  Einstellungen (AudioSwitch.ini), Sicherungen und die EQ-Dateien bleiben erhalten.

Meldet Windows Defender eine Bedrohung (z. B. "Bearfoos.A!ml"), ist das meist ein Fehlalarm
bei neuen, unsignierten Programmen: Schutzverlauf -> Eintrag -> Zulassen.

Lizenz: frei fuer nicht-kommerzielle Nutzung (PolyForm Noncommercial 1.0.0, siehe LICENSE.txt).
Quellcode, Anleitung und neue Versionen: https://github.com/andrebiedermann63/AudioSwitch


ENGLISH

AudioSwitch switches the audio output device with a hotkey, with its own
equalizer per device (via the free Equalizer APO).

Requirement: Windows 10 or 11 (the required .NET Framework 4.8 is included).
For the equalizers: Equalizer APO, https://sourceforge.net/projects/equalizerapo/
  Tick the devices you want in its "Device Selector", then restart Windows.

Installation:
  1. Before extracting: right-click the ZIP -> Properties -> tick "Unblock" -> OK.
  2. Extract the AudioSwitch folder to a fixed place, e.g. C:\Tools\AudioSwitch
     (not under C:\Program Files - settings are stored in the same folder).
  3. Start AudioSwitch.exe. The settings window suggests all devices:
     for each device click into the "Hotkey" field and press the keys.
  4. In the menu (right-click the icon at the bottom right) turn on "Start with Windows".

Update:
  Close AudioSwitch, extract the new ZIP into the same folder and let it overwrite files.
  Settings (AudioSwitch.ini), backups and the EQ files are kept.

If Windows Defender reports a threat (e.g. "Bearfoos.A!ml"), it is usually a false positive
for new, unsigned programs: Protection history -> entry -> Allow.

License: free for non-commercial use (PolyForm Noncommercial 1.0.0, see LICENSE.txt).
Source code, instructions and new versions: https://github.com/andrebiedermann63/AudioSwitch
