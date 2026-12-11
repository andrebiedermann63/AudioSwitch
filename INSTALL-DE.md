# AudioSwitch – Installation und Bedienung

AudioSwitch wechselt das Audio-Ausgabegerät per Tastenkombination. Jedes Gerät hat seinen eigenen Equalizer. Den Klang macht **Equalizer APO**, ein Treiber-Zusatz ohne eigenes Fenster und ohne Tray-Symbol. AudioSwitch schaltet das Gerät um und sagt Equalizer APO, welcher EQ zu welchem Gerät gehört. Weil jeder EQ fest an seinem Gerät hängt, ist nach dem Umschalten automatisch der richtige aktiv.

## Zwei Wege

- **Fertige Version (einfach):** Unter **Releases** die Datei `AudioSwitch-<Version>-Windows.zip` herunterladen, entpacken und `AudioSwitch.exe` starten. Es muss nichts installiert werden, AudioSwitch braucht nur das .NET Framework 4.8, das bei Windows 10 und 11 dabei ist.
- **Aus dem Quellcode:** Auf der GitHub-Seite **Code → Download ZIP**, entpacken und `build.bat` doppelklicken. `build.bat` benutzt den C#-Compiler, der bei Windows dabei ist, baut in den Ordner `App` und startet AudioSwitch gleich.

In beiden Fällen an einen festen Ort entpacken, an dem du schreiben darfst, z.B. `C:\Tools\AudioSwitch` – nicht unter `C:\Programme`, denn die Einstellungen liegen standardmässig neben der EXE.

## Update

- **Fertige Version:** AudioSwitch beenden (Rechtsklick → Beenden), die neue ZIP in denselben Ordner entpacken und Dateien überschreiben lassen.
- **Quellcode:** die neue ZIP über den Projektordner entpacken und `build.bat` doppelklicken. `build.bat` beendet AudioSwitch, baut neu und startet es wieder.

Einstellungen (`AudioSwitch.ini`), Sicherungen (`Backups`), die Log-Datei und die EQ-Dateien sind nicht in der ZIP und bleiben erhalten.

## Bedienung

Das Symbol im Infobereich zeigt das aktive Gerät (Kopfhörer, Lautsprecher, Headset, Monitor). Halb durchsichtig heisst: Ein Gerät ist aktiv, das nicht in der Liste steht.

- **Tastenkombination eines Geräts**: macht dieses Gerät zum Standardgerät
- **Linksklick** auf das Symbol: zum nächsten angeschlossenen Gerät der Liste (oder Menü öffnen, einstellbar)
- **Taste «Nächstes Gerät»**: wahlweise eine eigene Tastenkombination, die wie der Linksklick durch die Geräte schaltet (Einstellungen → Verhalten)
- **Rechtsklick**: Menü mit allen Geräten samt Tastenkombination, Nächstes Gerät, Equalizer bearbeiten, Equalizer APO: Geräte auswählen, Windows-Soundeinstellungen, Einstellungen, Autostart, Sicherung, App-Ordner, Log-Datei, Über AudioSwitch, Beenden
- **AudioSwitch nochmals starten** (z.B. Doppelklick auf die EXE) öffnet die Einstellungen der laufenden Instanz

## Neue Version

Rechtsklick → **Nach neuer Version suchen…** (auch im Info-Fenster). AudioSwitch fragt auf GitHub nach der neuesten Version. Gibt es eine neue, zeigt es, was neu ist, und öffnet auf Wunsch die Download-Seite im Browser; heruntergeladen wird nie etwas automatisch. Unter *Verhalten* lässt sich einschalten, dass AudioSwitch beim Start still prüft (standardmässig aus); jede neue Version wird dann nur einmal gemeldet. Installiert wird wie unter «Update» beschrieben.

## Ohne Equalizer APO

AudioSwitch funktioniert auch ohne Equalizer APO, als reiner Umschalter mit festen Tasten, Stumm-Warnung und Sicherung. Dann in den Einstellungen unter *Equalizer APO* das Häkchen «Gerätezuordnung in die config.txt schreiben» entfernen und bei jedem Gerät «Eigenen Equalizer verwenden» abwählen. Lässt du die Häkchen, weist AudioSwitch einmal darauf hin, dass Equalizer APO fehlt.

## Tray-Symbol

Im Abschnitt *Tray-Symbol* (direkt nach der Geräteliste):
- **Symbolstil:** «Schlicht» zeigt nur das Zeichen (weiss auf dunkler, schwarz auf heller Taskleiste). «Kachel» zeigt ein weisses Zeichen auf einer farbigen Fläche. Die **Farbe** stellst du pro Gerät in der Geräteliste ein; die Vorschau daneben zeigt das Ergebnis. Standardfarben: Kopfhörer blau, Lautsprecher grün, Headset violett, Monitor orange.
- **Symbolgrösse:** «Automatisch» passt zur normalen Taskleiste. Werden die Tray-Symbole mit Windhawk vergrössert, eine grössere Zahl wählen (bei `Width=30` z.B. 48 Pixel), damit das Symbol scharf bleibt.

## Einrichten

1. **Andere Umschalt- und Klangprogramme beenden** (z.B. SoundSwitch, FxSound). Sie stellen sonst weiterhin das Standardgerät um oder schieben ein virtuelles Gerät dazwischen.
2. **Equalizer APO installieren:** <https://sourceforge.net/projects/equalizerapo/>. Am Ende der Installation erscheint der *Device Selector*: Dort bei allen Wiedergabegeräten, die einen eigenen EQ bekommen sollen, ein Häkchen setzen (z.B. Kopfhörer und Lautsprecher). Danach **Windows neu starten**.
3. **AudioSwitch holen** – fertige Version entpacken oder aus dem Quellcode bauen (siehe oben) – und `AudioSwitch.exe` starten. Beim ersten Start öffnet sich das Einstellungsfenster und schlägt alle angeschlossenen Geräte vor:
   - Überflüssige Geräte (z.B. HDMI-Monitor) mit **Entfernen** löschen.
   - Jedes Gerät anklicken, ins Feld **Tastenkombination** klicken und die gewünschten Tasten drücken.
   - Fertig: Alles wird sofort gespeichert. AudioSwitch legt pro Gerät eine EQ-Datei an und trägt die Zuordnung in die `config.txt` von Equalizer APO ein.
4. Im Menü oder in den Einstellungen **Mit Windows starten (Autostart)** einschalten.

## Einstellungsfenster

Jede Änderung wirkt sofort und wird automatisch gespeichert. Es gibt deshalb kein «Speichern», nur «Schliessen». Unten im Fenster steht, ob alles übernommen wurde oder was nicht stimmt (z.B. zwei Geräte mit derselben Tastenkombination).

Das Fenster lässt sich am Rand grösser oder kleiner ziehen, AudioSwitch merkt sich Grösse und Position. Wird es auf einen Bildschirm mit anderer Skalierung geschoben, baut es sich dort beim Loslassen passend neu auf. Sprache und Schriftgrösse wirken sofort, das Fenster wird dafür kurz neu aufgebaut.

Solange du im Feld «Tastenkombination» bist, sind die Tastenkombinationen von AudioSwitch ausgeschaltet. Sonst könntest du sie dort nicht eingeben.

## Equalizer einstellen

Rechtsklick → **Equalizer bearbeiten** → Gerät wählen. Das öffnet die EQ-Datei des Geräts im Konfigurations-Editor von Equalizer APO. Dort kannst du die Regler verschieben oder Filter hinzufügen, und jede Änderung ist sofort zu hören. Speichern mit Strg+S.

Die Dateien liegen im config-Ordner von Equalizer APO unter `AudioSwitch\<Name>.txt` (Umlaute umgeschrieben, z.B. `Kopfhoerer.txt`), normalerweise unter `C:\Program Files\EqualizerAPO\config\AudioSwitch\`. AudioSwitch legt sie nur an, wenn sie fehlen, und überschreibt sie nie. Am Anfang ist der EQ neutral (alle Regler auf 0).

## Was in der config.txt passiert

AudioSwitch hängt am Ende der `config.txt` einen markierten Block an und ersetzt ihn, wenn sich an den Geräten etwas ändert:

```
# >>> AudioSwitch (automatisch geschrieben, bitte nicht von Hand ändern)
# Kopfhörer – Kopfhörer (Realtek(R) Audio)
Device: {b3f8fa53-0004-438e-9003-51a46e139bfc}
Include: AudioSwitch\Kopfhoerer.txt
# Lautsprecher – Lautsprecher (Realtek(R) Audio)
Device: {0b3ad5e9-...}
Include: AudioSwitch\Lautsprecher.txt
Device: all
# <<< AudioSwitch
```

Alles ausserhalb des Blocks bleibt unverändert. Achtung: Steht oberhalb schon ein EQ ohne `Device:`-Zeile (z.B. vom Beispiel bei der Installation oder von Peace), wirkt er zusätzlich auf **alle** Geräte. Am einfachsten öffnest du dafür einmal den Editor von Equalizer APO, entfernst diese Einträge aus der `config.txt` und speicherst.

Wer die config.txt lieber selbst pflegt, schaltet in den Einstellungen «Gerätezuordnung in die config.txt schreiben» aus. AudioSwitch schreibt die Datei nur, wenn sich am Block wirklich etwas ändert.

## Programm ohne Ton (Warnung)

Windows merkt sich die Lautstärke **jedes Programms getrennt für jedes Gerät** (Windows-Lautstärkemixer). Steht z.B. Visual Pinball auf der digitalen Ausgabe auf 0, bleibt es dort stumm, obwohl der Windows-Testton und alle anderen Programme tönen. Auf einem anderen Gerät kann dasselbe Programm normal laut sein.

AudioSwitch prüft deshalb alle paar Sekunden, ob ein laufendes Programm auf dem aktiven Gerät stumm geschaltet ist oder auf 0 steht, und zeigt dann eine Meldung. Ein Klick darauf öffnet den Lautstärkemixer. Jedes Programm wird nur einmal gemeldet; erst wenn es wieder lauter war und erneut auf 0 geht, kommt die Meldung nochmals. Ausschalten: Einstellungen → Verhalten.

## Sicherung

Rechtsklick → **Sicherung → Jetzt sichern** (oder im Einstellungsfenster). Jede Sicherung ist ein eigener Ordner `AudioSwitch_JJJJMMTTa` (Datum, dahinter ein Buchstabe für mehrere Sicherungen am selben Tag) mit:
- `AudioSwitch.ini` – den Einstellungen
- `EQ\...` – den EQ-Dateien aller Geräte

**Wiederherstellen…** zeigt alle Sicherungen, die neueste zuoberst. Vor dem Zurückholen sichert AudioSwitch automatisch den jetzigen Stand, es geht also nichts verloren. Der Sicherungsordner ist in den Einstellungen wählbar (Standard: `Backups` neben der EXE, auch `%Variablen%` möglich).

## Einstellungsdatei (INI)

- Standard: `AudioSwitch.ini` neben der EXE.
- Unter **INI-Datei** kannst du einen anderen Ort wählen, z.B. `%APPDATA%\AudioSwitch\AudioSwitch.ini`. In der `AudioSwitch.ini` neben der EXE steht dann nur noch der Verweis.
- Die Geräte werden über ihre Windows-ID erkannt. Diese gilt nur auf diesem PC. Wird ein Gerät neu installiert (z.B. nach einem Treiber-Update), bekommt es manchmal eine neue ID. Dann erscheint es als «nicht angeschlossen» und muss in den Einstellungen neu gewählt werden.
- Tastenkombinationen stehen sprachneutral in der INI, z.B. `Taste=Ctrl+Alt+K`.

## Hinweise

- **Tastenkombination belegt:** Benutzt schon ein anderes Programm dieselbe Kombination, meldet AudioSwitch das beim Start. Dann eine andere wählen. Kombinationen mit **Strg+Alt** oder **Win+Umschalt** sind meistens frei.
- **Kommunikationsgerät:** Standardmässig stellt AudioSwitch auch das Gerät für Teams, Zoom, Discord usw. um. Das lässt sich in den Einstellungen abschalten.
- **Nach einem grossen Windows-Update** kann es sein, dass Equalizer APO nicht mehr greift (der EQ ist nicht mehr zu hören). Dann im Menü **Equalizer APO: Geräte auswählen…** öffnen, mit OK bestätigen und neu starten. Hilft das nicht, Equalizer APO einfach nochmals darüber installieren.
- **Schreibrechte:** Equalizer APO gibt seinen config-Ordner normalerweise für alle Benutzer frei. Meldet AudioSwitch unten im Einstellungsfenster, dass die config.txt nicht geschrieben werden kann, AudioSwitch einmal als Administrator starten und eine Einstellung ändern.
- **Grössere Tray-Symbole:** Windows 11 kann die Symbole im Infobereich selbst nicht vergrössern. Mit dem kostenlosen Windhawk und dem Mod «Windows 11 Taskbar Styler» geht es (Ziel `SystemTray.ImageIconContent > Grid#ContainerGrid > Image`, Stile `Width=30` und `Height=30`). Stell dann in AudioSwitch unter *Sprache und Darstellung* die **Symbolgrösse** passend ein (z.B. 48 Pixel), damit das Symbol scharf bleibt.
- **Symbol immer sichtbar:** Windows 11 versteckt neue Tray-Symbole. Unter *Einstellungen → Personalisierung → Taskleiste → Andere Symbole der Taskleiste* «AudioSwitch» einschalten.
- **Grössere Fenster:** Unter *Sprache und Darstellung* vergrössert «Grösse der Dialogfenster» (z.B. 1.5 = 150 %) Schrift, Abstände und Knöpfe aller AudioSwitch-Fenster; die «Schriftgrösse» wirkt zusätzlich aufs Menü.
- **Log-Datei:** `AudioSwitch.log` neben der EXE (Menü «Log-Datei öffnen»). Dort stehen Fehler und Hänger der Oberfläche (über 5 Sekunden). Für eine ausführliche Diagnose in der INI unter `[Allgemein]` die Zeile `Debug=1` setzen und AudioSwitch neu starten. Ab 1 MB wird die Datei in `AudioSwitch.old.log` umbenannt.
- **Version:** steht im Titel des Einstellungsfensters und im Fenster «Über AudioSwitch…».

## Windows Defender

Selbst kompilierte, unsignierte Programme werden manchmal fälschlich als Bedrohung erkannt, meist als «Wacatac» oder «Bearfoos» mit «!ml» am Ende. Das ist eine Erkennung durch maschinelles Lernen: Die EXE ist neu, hat keine Signatur und kaum jemand sonst hat sie.

AudioSwitch vermeidet die typischen Auslöser:
- Tastenkombinationen nur über die offizielle Windows-Funktion `RegisterHotKey`. Der Tastaturzustand wird nie abgefragt, das sähe nach Keylogger aus.
- Keine Skripte, keine PowerShell, keine Downloads, kein Zugriff auf versteckte Programmteile.
- Versionsangaben und ein Manifest (normale Benutzerrechte) stecken in der EXE.

Falls es trotzdem passiert:
1. *Windows-Sicherheit → Viren- & Bedrohungsschutz → Schutzverlauf*: Eintrag öffnen. Den **Namen der Bedrohung** notieren, z.B. `Trojan:Win32/Bearfoos.A!ml`.
2. *Aktionen → Zulassen* (oder *Wiederherstellen*, falls die EXE schon in Quarantäne ist).
3. Optional: den AudioSwitch-Ordner unter *Einstellungen verwalten → Ausschlüsse* hinzufügen. Dann wird auch jede neu gebaute Version nicht mehr geprüft.
4. Die EXE als Fehlalarm an Microsoft melden: <https://www.microsoft.com/wdsi/filesubmission> («Incorrectly detected as malware»). Nach der Prüfung wird die Erkennung meist innert ein paar Tagen entfernt.

`build.bat` meldet es, wenn die EXE nach dem Bauen gleich wieder fehlt.

Bei einer heruntergeladenen ZIP hilft es, vor dem Entpacken *Rechtsklick → Eigenschaften → Zulassen* anzuhaken.
