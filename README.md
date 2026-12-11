<p align="center"><img src="docs/assets/icon256.png" width="96" alt="AudioSwitch icon"></p>

<h1 align="center">AudioSwitch</h1>

<p align="center"><b>Switch your audio output with a hotkey – with its own equalizer for every device.</b><br>
<b>Audioausgabe per Tastenkombination wechseln – mit eigenem Equalizer für jedes Gerät.</b></p>

<p align="center"><a href="https://www.youtube.com/watch?v=2sIMjVIqtJ8"><img src="https://img.youtube.com/vi/2sIMjVIqtJ8/hqdefault.jpg" width="480" alt="AudioSwitch video on YouTube"></a><br>
▶️ <a href="https://www.youtube.com/watch?v=2sIMjVIqtJ8">Video on YouTube (1 min)</a> · <a href="https://www.youtube.com/watch?v=2sIMjVIqtJ8">Video auf YouTube (1 Min.)</a></p>

[English](#english) · [Deutsch](#deutsch) · [Install / Installation](#install--installation) · [License / Lizenz](#license--lizenz) · [▶️ Video](https://www.youtube.com/watch?v=2sIMjVIqtJ8) · [Download (Releases)](https://github.com/andrebiedermann63/AudioSwitch/releases)

---

## English

AudioSwitch is a small tray tool for Windows 11. One hotkey per device, e.g. **Ctrl+Alt+K** for headphones and **Ctrl+Alt+L** for speakers, makes that device the Windows default output. Every device keeps its own equalizer: the sound is shaped by the free **Equalizer APO**, and AudioSwitch tells it which EQ belongs to which device. After switching, the right EQ is active automatically – there is no virtual sound device in between that could get in the way.

▶️ **See it in action:** [1-minute video on YouTube](https://www.youtube.com/watch?v=2sIMjVIqtJ8)

### Features

- **Fixed hotkey per device** and optionally one **“Next device” hotkey** that steps through the list (like a left-click on the tray icon).
- **One equalizer per device** via Equalizer APO. AudioSwitch creates a neutral EQ file per device and opens it in the Equalizer APO editor. Its entries in `config.txt` live in a marked block; everything else stays untouched.
- **Tray icon shows the active device** (headphones, speakers, headset, monitor), plain or as a coloured tile with a colour per device. Icon size is adjustable, so it stays sharp when tray icons are enlarged (e.g. with Windhawk).
- **Works without Equalizer APO too** – then simply as a hotkey switcher.
- **Settings take effect immediately** and are saved automatically. The window remembers size and position and adapts to monitors with different scaling.
- **Backups** of settings and EQ files, restore with one click (the current state is backed up first).
- **Portable:** one folder, settings in an INI file whose location you can choose. Autostart on request.
- **German and English**, more languages via your own `.ini` file in `Languages`.
- **Update check** against GitHub releases (manual, or quietly at startup if you want) – it only opens the download page, never downloads by itself.
- **Log file** for errors and hangs; detailed diagnostics with `Debug=1`.
- Built with the C# compiler that ships with Windows – **no SDK and no runtime to install**.

### Quick start

1. Install [Equalizer APO](https://sourceforge.net/projects/equalizerapo/). In its *Device Selector*, tick every output that should get its own EQ, then restart Windows.
2. Download AudioSwitch (see [Install](#install--installation)) and start `AudioSwitch.exe`.
3. On first start the settings window suggests all connected devices. Remove the ones you don’t need, click into **Hotkey** for each device and press the keys you want. Done – everything is saved immediately.
4. Right-click the tray icon → **Edit equalizer** → choose a device.

Details: [INSTALL-EN.md](INSTALL-EN.md) · Version history: [CHANGELOG-EN.md](CHANGELOG-EN.md)

---

## Deutsch

AudioSwitch ist ein kleines Tray-Programm für Windows 11. Eine Tastenkombination pro Gerät, z. B. **Strg+Alt+K** für die Kopfhörer und **Strg+Alt+L** für die Lautsprecher, macht dieses Gerät zum Windows-Standardgerät. Jedes Gerät behält seinen eigenen Equalizer: Den Klang macht das kostenlose **Equalizer APO**, und AudioSwitch sagt ihm, welcher EQ zu welchem Gerät gehört. Nach dem Umschalten ist automatisch der richtige EQ aktiv – ohne virtuelles Soundgerät dazwischen, das sich in die Quere kommen könnte.

▶️ **So sieht es aus:** [1-Minuten-Video auf YouTube](https://www.youtube.com/watch?v=2sIMjVIqtJ8)

### Funktionen

- **Feste Tastenkombination pro Gerät** und wahlweise eine **Taste «Nächstes Gerät»**, die durch die Liste schaltet (wie ein Linksklick auf das Tray-Symbol).
- **Ein Equalizer pro Gerät** über Equalizer APO. AudioSwitch legt pro Gerät eine neutrale EQ-Datei an und öffnet sie im Editor von Equalizer APO. Seine Einträge in der `config.txt` stehen in einem markierten Block, alles andere bleibt unverändert.
- **Tray-Symbol zeigt das aktive Gerät** (Kopfhörer, Lautsprecher, Headset, Monitor), schlicht oder als farbige Kachel mit eigener Farbe pro Gerät. Die Symbolgrösse ist einstellbar, damit es scharf bleibt, wenn die Tray-Symbole vergrössert werden (z. B. mit Windhawk).
- **Geht auch ohne Equalizer APO** – dann einfach als Umschalter per Taste.
- **Einstellungen wirken sofort** und werden automatisch gespeichert. Das Fenster merkt sich Grösse und Position und passt sich an Bildschirme mit anderer Skalierung an.
- **Sicherungen** von Einstellungen und EQ-Dateien, Wiederherstellen mit einem Klick (der jetzige Stand wird vorher gesichert).
- **Portabel:** ein Ordner, Einstellungen in einer INI-Datei mit wählbarem Speicherort. Autostart auf Wunsch.
- **Deutsch und Englisch**, weitere Sprachen über eine eigene `.ini`-Datei im Ordner `Languages`.
- **Prüfung auf neue Versionen** über GitHub (von Hand oder auf Wunsch still beim Start) – öffnet nur die Download-Seite, lädt nie selbst etwas herunter.
- **Log-Datei** für Fehler und Hänger; ausführliche Diagnose mit `Debug=1`.
- Gebaut mit dem C#-Compiler, der bei Windows dabei ist – **kein SDK und keine Laufzeitumgebung nötig**.

### Schnellstart

1. [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) installieren. Im *Device Selector* alle Ausgabegeräte anhaken, die einen eigenen EQ bekommen sollen, danach Windows neu starten.
2. AudioSwitch herunterladen (siehe [Installation](#install--installation)) und `AudioSwitch.exe` starten.
3. Beim ersten Start schlägt das Einstellungsfenster alle angeschlossenen Geräte vor. Nicht benötigte entfernen, bei jedem Gerät ins Feld **Tastenkombination** klicken und die gewünschten Tasten drücken. Fertig – alles wird sofort gespeichert.
4. Rechtsklick auf das Tray-Symbol → **Equalizer bearbeiten** → Gerät wählen.

Details: [INSTALL-DE.md](INSTALL-DE.md) · Versionshistorie: [CHANGELOG-DE.md](CHANGELOG-DE.md)

---

## Install / Installation

**Ready-built / Fertige Version:** [Releases](https://github.com/andrebiedermann63/AudioSwitch/releases) → `AudioSwitch-NN-Windows.zip`, extract, start `AudioSwitch.exe`. Nothing else to install. / Entpacken, `AudioSwitch.exe` starten. Sonst ist nichts zu installieren.

**From source / Aus dem Quellcode:** **Code → Download ZIP**, extract, double-click `build.bat`. / Entpacken, `build.bat` doppelklicken.

Windows Defender sometimes flags new, unsigned programs by mistake (e.g. `Trojan:Win32/Bearfoos.A!ml`). See [INSTALL-EN.md](INSTALL-EN.md#windows-defender). / Windows Defender meldet neue, unsignierte Programme manchmal fälschlich als Bedrohung. Siehe [INSTALL-DE.md](INSTALL-DE.md#windows-defender).

## License / Lizenz

Free for personal and other noncommercial use under the [PolyForm Noncommercial License 1.0.0](LICENSE). Selling it, or using it in a paid product or service, needs separate permission from the author.

Frei für die private und andere nicht-kommerzielle Nutzung unter der [PolyForm Noncommercial License 1.0.0](LICENSE). Verkauf oder Nutzung in einem kostenpflichtigen Produkt oder Dienst nur mit Erlaubnis des Autors.

AudioSwitch uses but does not include [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) (GPL). / AudioSwitch nutzt Equalizer APO, liefert es aber nicht mit.
