# AudioSwitch – Übergabe (HANDOFF)

Stand: Version 15, 11.12.2026

Diese Datei enthält alles, was ein neuer Chat braucht, um AudioSwitch weiterzuentwickeln. Bitte vollständig lesen.

## 1. Was ist AudioSwitch?

Ein kleines Tray-Programm für Windows 10/11. Es wechselt das Audio-Ausgabegerät (Windows-Standardgerät) per **fester Tastenkombination pro Gerät** und sorgt dafür, dass **jedes Gerät seinen eigenen Equalizer** hat. Den Klang macht **Equalizer APO** (separat installiert, GPL, wird nicht mitgeliefert). AudioSwitch schreibt nur die Zuordnung Gerät → EQ-Datei in die `config.txt` von Equalizer APO.

Entstehung: Der Benutzer hatte FxSound (virtuelles Gerät, muss Standardgerät sein) zusammen mit SoundSwitch (stellt das Standardgerät um) – das hat sich gegenseitig gestört. AudioSwitch ersetzt beide: kein virtuelles Gerät, der EQ hängt fest am echten Gerät.

Vorstellungsvideo (YouTube, DE/EN-Beschreibung, 65 s): https://www.youtube.com/watch?v=2sIMjVIqtJ8 – im README oben verlinkt.

## 2. Funktionsumfang (alles umgesetzt)

**Umschalten**
- Geräteliste mit Name, Gerät (Windows-Endpunkt-ID), Symbol, Tastenkombination, EQ an/aus, EQ-Datei.
- Feste Tastenkombination pro Gerät (`RegisterHotKey`, `MOD_NOREPEAT`), zusätzlich optional Taste «Nächstes Gerät» (Hotkey-ID 1000).
- Linksklick auf das Symbol: nächstes angeschlossenes Gerät (oder Menü, einstellbar).
- Umschalten setzt das Standardgerät für die Rollen Console und Multimedia, optional auch Communications (`IPolicyConfig.SetDefaultEndpoint`).
- Kurze Meldung (Balloon) beim Umschalten, abschaltbar. Meldung, wenn das Gerät nicht angeschlossen ist.

**Equalizer APO**
- `config.txt`: AudioSwitch verwaltet einen markierten Block am Ende (`# >>> AudioSwitch …` bis `# <<< AudioSwitch`), pro Gerät `Device: {GUID}` + `Include: AudioSwitch\Name.txt`, am Schluss `Device: all`. Alles ausserhalb bleibt unverändert. Geschrieben wird nur, wenn sich der Inhalt ändert (jedes Schreiben lädt den EQ neu). Abschaltbar.
- Pro Gerät eine EQ-Datei im config-Ordner (`AudioSwitch\<Name>.txt`, Umlaute umgeschrieben, nur einfache Zeichen). Wird angelegt, wenn sie fehlt (neutraler GraphicEQ), **nie überschrieben**. Der Dateiname wird beim Anlegen eines Eintrags festgehalten (`EqFile`), damit ein späteres Umbenennen die Zuordnung nicht ändert.
- «Equalizer bearbeiten» öffnet die EQ-Datei im `Editor.exe` von Equalizer APO (sonst Notepad). «Geräte auswählen…» öffnet `DeviceSelector.exe` (früher `Configurator.exe`).
- config-Ordner: Einstellung, sonst Registry `HKLM\SOFTWARE\EqualizerAPO\ConfigPath` (64- und 32-Bit-Ansicht), sonst `%ProgramW6432%\EqualizerAPO\config`.
- Gleiches Gerät zweimal in der Liste: nur der erste Eintrag bekommt den EQ (Warnung im Fenster).
- Ohne Equalizer APO: Umschalten funktioniert; ist «Verwalten» an und kein config-Ordner zu finden, wird nichts geschrieben und pro Fenster-Sitzung nur einmal ein Hinweis gezeigt (kein Fehler).

**Tray-Symbol**
- Glyphe aus «Segoe Fluent Icons» bzw. «Segoe MDL2 Assets» (Kopfhörer E7F6, Lautsprecher E7F5, Headset E95B, Monitor E7F4, Allgemein E767); weiss auf dunkler, schwarz auf heller Taskleiste. Unbekanntes Gerät = halb durchsichtig.
- Die Glyphe wird als `GraphicsPath` vermessen und auf 94 % (schlicht) bzw. 64 % (Kachel) der Fläche skaliert; ab 32 px wird der Umriss zusätzlich nachgezogen (kräftiger).
- Symbolstil «schlicht» oder «kachel» (weisses Zeichen auf abgerundeter Farbfläche). Farbe pro Gerät (`Farbe=#RRGGBB`, leer = Standardfarbe des Symbols: Kopfhörer blau, Lautsprecher grün, Headset violett, Monitor orange, Allgemein grau). Unbekanntes Gerät: graue Kachel bzw. halb durchsichtig. Vorschau im Einstellungsfenster (eigene TableLayoutPanel-Zeile mit Abstand, alles senkrecht zentriert); Farbknopf und «Standard» sind beim Stil «schlicht» ausgegraut.
- Symbolgrösse einstellbar (0 = Windows-Standard, 24/32/48/64). Grund: Benutzer vergrössert die Tray-Symbole mit Windhawk (`Width/Height=30`) und nutzt 48 px.
- Standardgerät wird alle 1,5 s abgefragt, damit das Symbol auch bei Umschalten über Windows stimmt.

**Warnung bei stummen Programmen – in Version 15 entfernt**
- Gab es von v04 bis v14 (Audio-Sessions des aktiven Geräts alle 3 s). Hat beim Benutzer nie ausgelöst: Windows gibt ISimpleAudioVolume für fremde Sitzungen dort nicht heraus (E_NOINTERFACE, siehe Stolperstein 24), IChannelAudioVolume zeigt den Mixer-Regler nicht. Weil es keinen sicheren Weg für alle PCs gibt, auf Wunsch des Benutzers ganz entfernt (Einstellung, Code, Texte). Ein alter Eintrag `WarnungStumm` in der INI wird einfach ignoriert.

**Einstellungsfenster**
- Nicht modal, **Live-Übernahme**: jede Änderung wird nach 500 ms Ruhe übernommen (Tray, Hotkeys, INI, config.txt). Nur «Schliessen». Statuszeile unten zeigt Probleme (doppelte Tasten/Geräte, belegte Tasten, Schreibfehler).
- Grösse veränderbar (Inhalt in scrollbarem Panel), Position/Grösse in der INI. Nicht `TopMost`.
- DPI pro Bildschirm: Manifest `PerMonitorV2`. Das Fenster rechnet die Schrift selbst mit dem Faktor Bildschirm-DPI / System-DPI hoch und baut sich bei `WM_DPICHANGED` neu auf (beim Verschieben erst nach dem Loslassen).
- Sprache oder Schriftgrösse geändert → Fenster wird neu aufgebaut (`ReopenSettings`).
- Während ein Tastenfeld den Fokus hat, sind die globalen Hotkeys abgemeldet (sonst fängt Windows die Kombination ab).
- Abschnitte: Geräte, Equalizer APO, Verhalten (Linksklick, Taste «Nächstes Gerät», Kommunikationsgerät, Meldung, Autostart), Sprache und Darstellung (Sprache, Schriftgrösse, Symbolgrösse), Einstellungsdatei, Sicherung.
- Beim ersten Start (keine Geräte): alle aktiven Geräte vorschlagen, Name und Symbol erraten.

**Weitere Grundfunktionen**
- Portabel, INI neben der EXE; Speicherort wählbar (`%Variablen%`, relativ); neben der EXE dann nur `[Speicherort] Pfad=`.
- Nur eine Instanz (Mutex). Zweiter Start setzt das Event `Local\AudioSwitch_ShowSettings` → laufende Instanz öffnet die Einstellungen (`AllowSetForegroundWindow(ASFW_ANY)` vorher).
- Autostart: Verknüpfung im Autostart-Ordner über `IShellLink` (Menü und Einstellungen).
- Sicherung: Ordner `AudioSwitch_JJJJMMTTa` mit INI + `EQ\…`; Wiederherstellen-Dialog, vorher automatische Sicherung. Ablageort wählbar (Standard `Backups` neben der EXE).
- Log `AudioSwitch.log` (neben der EXE, sonst `%LOCALAPPDATA%\AudioSwitch`): Fehler, Warnungen, Hänger > 5 s (Watchdog-Thread + Heartbeat-Timer, `Log.CurrentOp`), ab 1 MB → `.old.log`. `Debug=1` für ausführliche Einträge.
- Info-Fenster mit Version, Lizenz, GitHub-Knopf, Knopf «Nach neuer Version suchen…», Log-Knopf, Pfaden.
- Update-Prüfung (`Update.cs`): `GET https://api.github.com/repos/<Besitzer>/<Repo>/releases/latest` (aus `AppInfo.GitHubUrl`), Tag `vNN` → Zahl, Vergleich mit `AppInfo.Version`. Im Hintergrund (ThreadPool), Timeout 10 s, TLS 1.2 eingeschaltet, JSON mit `JavaScriptSerializer` (Referenz System.Web.Extensions). Ergebnisfenster `UpdateForm` (neueste / verfügbar mit Release-Text + «Download-Seite öffnen» / nicht erreichbar). Optional beim Start nach 20 s still (`[Update] BeimStart`, Standard aus), meldet jede Version nur einmal (`ZuletztGemeldet`). Lädt nie etwas herunter.
- Hinweis beim Mauszeiger (`CursorHint.Popup`): randloses Fenster ohne Aktivierung (WS_EX_NOACTIVATE/TOOLWINDOW/TOPMOST), schliesst nach 1,5 s. Für Umschalten (falls «Meldung» an), Sichern, Wiederherstellen, «Suche nach neuer Version». Stumm-Warnung und neue Version beim Start bleiben Balloons (brauchen einen Klick).
- Windows-Farbmodus: `SystemEvents.UserPreferenceChanged` → Tray-Symbol und Vorschau neu zeichnen (beim Beenden bzw. Schliessen wieder abmelden).
- Dialoggrösse (`DialogScale`, 1.0–3.0): `Settings.DialogFont()` = Schriftgrösse × Faktor für Einstellungs-, Info-, Update- und Wiederherstellen-Fenster sowie den Mauszeiger-Hinweis; das Menü nutzt weiter `UiFont()`.
- Sprachen Deutsch/Englisch, weitere über eigene `.ini` in `Languages`.
- Sprachdateien nachführen (`Lang.SyncDefaults`, beim Start vor `Lang.Load`): Mitgeliefert wird nach `Languages\Default\` (build.bat, make_release.bat, Workflow). Für jede Datei dort wird `Languages\<name>.ini` neu geschrieben: Schlüssel und Reihenfolge aus Default; der eigene Text bleibt nur, wenn er vom `[Original]`-Wert abweicht (= von Hand angepasst); `[Original]` wird auf den eingebauten Text gesetzt. Datei ohne `[Original]` (alte Version) gilt als unverändert. Geschrieben wird nur bei Änderung; Fehler landen im Log. Eigene Sprachen ohne Default-Gegenstück bleiben unberührt. `Lang.Available` listet beide Ordner, `Lang.Load` fällt auf Default zurück.

## 3. Projektstruktur

```
AudioSwitch/
  build.bat            Bauen in App\ (csc.exe des .NET Framework), Meldungen DE/EN, startet die App
  make_release.bat     Release-ZIP in Release\ (sauberer Ordner ohne Benutzerdaten)
  RELEASE-NOTES.md     Text des nächsten GitHub-Releases (erste Zeile = Freigabe, siehe unten)
  .github/workflows/release.yml  Release-Automatik auf GitHub
  README.md            GitHub-Startseite EN/DE
  INSTALL-DE.md / -EN  Installation, Bedienung, Hinweise, Windows Defender
  CHANGELOG-DE.md / -EN
  HANDOFF.md, PROMPT.md
  LICENSE              PolyForm Noncommercial 1.0.0 mit Required Notice
  LIESMICH-README.txt  kommt in die Release-ZIP
  .gitignore, .gitattributes
  Icons/               AudioSwitch.ico (16–256), .svg, .png
  Languages/           deutsch.ini (aus dem Code erzeugt), english.ini → im App-Ordner unter Languages\Default\
  tools/check_lang.py  Sprachschlüssel prüfen, deutsch.ini neu erzeugen
  docs/make_sheets.py  Produktblätter DE/EN (PDF), Version aus src/AppInfo.cs
  docs/assets/         icon256.png (+ optional screenshot.png)
  src/
    AppInfo.cs         Version (einzige Stelle!), GitHub-URL, Lizenzname
    AssemblyInfo.cs    Versionsangaben der EXE (aus AppInfo)
    app.manifest       asInvoker, Windows 10/11, PerMonitorV2 (Version darin bleibt fix 1.0.0.0)
    Program.cs         Start, Mutex, zweiter Start, Fehler-Handler, Watchdog
    TrayApp.cs         Tray, Menü, Umschalten, Hotkeys, Sicherung, ISettingsHost
    SettingsForm.cs    Einstellungsfenster (Live), Dpi-Hilfsklasse
    Settings.cs        Profile + Settings, INI lesen/schreiben
    IniFile.cs         einfache INI-Klasse (von MailCheck)
    AudioDevices.cs    Core Audio: Geräte, Standardgerät, IPolicyConfig, App-Lautstärken
    Hotkeys.cs         Hotkey (Parse/Anzeige), HotkeyManager (RegisterHotKey), HotkeyBox (Eingabefeld)
    EqApo.cs           Equalizer APO: Pfade, config.txt-Block, EQ-Dateien, Editor/DeviceSelector
    IconFactory.cs     Tray-Symbol aus Symbolschrift
    Backup.cs          Sichern/Wiederherstellen + RestoreForm
    About.cs           Info-Fenster
    Log.cs             Log-Datei, Hänger-Erkennung
    Lang.cs            Sprachdateien laden (von MailCheck)
    Autostart.cs       Autostart-Verknüpfung (von MailCheck)
```

## 4. INI-Format (AudioSwitch.ini)

```
[Allgemein]
Sprache=deutsch            ; Dateiname in Languages ohne .ini
Schriftgroesse=0           ; pt, 0 = Windows-Standard
Symbolgroesse=0            ; Tray-Symbol in px, 0 = Windows-Standard
Symbolstil=schlicht        ; schlicht | kachel
Dialoggroesse=1.0          ; Faktor 1.0–3.0, Punkt oder Komma
Debug=0                    ; 1 = ausführliches Log

[Fenster]
X= Y= Breite= Hoehe=       ; Einstellungsfenster, 0 = automatisch

[Verhalten]
AuchKommunikation=1        ; auch Rolle Communications setzen
Meldung=1                  ; Balloon beim Umschalten
Linksklick=next            ; next | menu
TasteNaechstes=            ; z.B. Ctrl+Alt+N

[Update]
BeimStart=0                ; beim Start still auf neue Version prüfen
ZuletztGemeldet=           ; zuletzt gemeldete Version (Zahl)

[Sicherung]
Ordner=Backups             ; relativ zur EXE oder %Variablen%

[EqualizerAPO]
Verwalten=1                ; Block in config.txt schreiben
ConfigOrdner=              ; leer = automatisch

[Geraete]
Anzahl=2

[Geraet1]
Name=Kopfhörer
GeraeteId={0.0.0.00000000}.{GUID}
GeraeteName=Kopfhörer (…)  ; gemerkter Windows-Name für die Anzeige
Taste=Ctrl+Alt+Shift+D9    ; sprachneutral: Ctrl, Alt, Shift, Win + Keys-Name
Symbol=Kopfhoerer          ; Kopfhoerer | Lautsprecher | Headset | Monitor | Allgemein
Equalizer=1
EqDatei=AudioSwitch\Kopfhoerer.txt   ; relativ zum config-Ordner oder absolut
Farbe=                     ; Kachelfarbe #RRGGBB, leer = Standardfarbe des Symbols
```

Neben der EXE bei anderem Speicherort nur: `[Speicherort] Pfad=…`. Alle Werte haben Standardwerte; alte INIs laufen weiter.

## 5. Konventionen (wichtig!)

**Zusammenarbeit**
- Antworten auf Deutsch, Schweizer Schreibweise (**ss statt ß**), verständlich, ohne unnötigen Fachjargon. Der Benutzer ist kein Programmierer.
- Neue Ideen zuerst als Angebot besprechen, erst nach OK umsetzen.
- Originaldateien des Benutzers nie verändern; Löschen/Ändern auf seinem PC nur nach Rückfrage.
- Gemeldete Fehler: zuerst `AudioSwitch.log` ansehen und die Ursache erklären, nicht raten. Bei Defender-Meldungen zuerst den genauen Bedrohungsnamen erfragen.

**Technik**
- **WinForms auf .NET Framework 4.8**, gebaut mit `csc.exe` aus `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319` (mit Benutzer so abgesprochen: kein SDK nötig). Dieser Compiler kann nur **C# 5**: keine `$"…"`, kein `?.`, kein `=>` bei Methoden/Properties, kein `nameof`, kein `out var`, keine Property-Initialisierer. Anonyme Methoden (`delegate { }`) sind die Regel.
- Referenzen in build.bat/make_release.bat: System, System.Core (HashSet), System.Drawing, System.Windows.Forms, System.Web.Extensions (JSON für die Update-Prüfung). Neue Abhängigkeiten dort ergänzen.
- Keine NuGet-Pakete.

**Versionen**
- Ganze Zahlen (01, 02, …). Bei jeder Auslieferung **nur** `Version` und `AssemblyVersion` in `src/AppInfo.cs` erhöhen. Die Version im Manifest bleibt 1.0.0.0.

**Texte**
- Keine festen UI-Texte: immer `Lang.T("Schlüssel", "Deutscher Text")` bzw. `Lang.F(…)`. Der deutsche Text im Code ist zugleich die Quelle für `deutsch.ini`.
- Vor jeder Auslieferung `python3 tools/check_lang.py`: erzeugt `deutsch.ini`, prüft `english.ini` (fehlende/doppelte Schlüssel). Fehlende englische Texte von Hand ergänzen, dann erneut laufen lassen.
- Log-Einträge sind technisch und bleiben deutsch (keine Sprachtabelle).

**Prüfen ohne Compiler**
- Im Claude-Arbeitsbereich gibt es kein Windows/.NET. Vor der Auslieferung: Klammerbilanz je Datei, C#-5-Syntax, Sprachschlüssel (Skript). Der Benutzer baut mit `build.bat` und meldet Fehler.

**Auslieferung**
- Immer die ganze ZIP des Projekts. Geänderte Dateien zusätzlich direkt in den Projekt- bzw. GitHub-Repository-Ordner des Benutzers schreiben (vorher die aktuelle Fassung lesen, damit nichts überschrieben wird, was der Benutzer geändert hat).
- Bei jeder Version nachführen: HANDOFF.md (Stand, Verlauf, Stolpersteine), CHANGELOG-DE/EN (oben, in Benutzersprache), PROMPT.md (falls nötig), README.md und INSTALL-DE/EN (falls Bedienung/Installation betroffen), Produktblätter (`python3 docs/make_sheets.py`, Version kommt automatisch aus `AppInfo.cs`).
- Ablauf GitHub: Claude schreibt die Dateien in G:\Port\AudioSwitch (= lokales Repository) → Benutzer testet → Commit und Push in GitHub Desktop → GitHub baut und veröffentlicht den Release selbst (siehe «Release-Automatik»). `make_release.bat` bleibt für eine lokale ZIP.
- **Release-Automatik:** `.github/workflows/release.yml` läuft bei jedem Push auf `main`, der `src/AppInfo.cs`, `RELEASE-NOTES.md` oder die Ablaufdatei ändert (oder von Hand unter Actions → Release → Run workflow). Auf `windows-latest` baut es mit dem `csc.exe` des .NET Framework (gleiche Befehlszeile wie `make_release.bat`), packt `AudioSwitch-NN-Windows.zip` (EXE, Languages, LIESMICH-README.txt, LICENSE.txt, Changelogs) und veröffentlicht `vNN` mit dem Text aus `RELEASE-NOTES.md`. **Freigabe:** Die erste Zeile von `RELEASE-NOTES.md` muss `<!-- AudioSwitch NN -->` lauten; passt sie nicht zur Version in `AppInfo.cs`, wird still übersprungen (Version hochgeladen, aber nicht veröffentlicht). Gibt es `vNN` schon, passiert nichts. Bei jeder Version, die veröffentlicht werden soll: `RELEASE-NOTES.md` neu schreiben (DE und EN, «Neu seit Version …», Download-Hinweis), sonst die alte Freigabezeile stehen lassen.
- Schreibzugriff für Claude auf GitHub gibt es noch nicht (GitHub-Konto in Claude nicht verbunden); Commit und Push macht der Benutzer in GitHub Desktop.
- Keine persönlichen Daten (Rechnernamen, Benutzerpfade, Geräte-IDs) in Code, Kommentaren und Doku.

## 6. Stolpersteine, die schon einmal Probleme gemacht haben

1. **Windows Defender** hat die frisch gebaute EXE als `Trojan:Win32/Bearfoos.A!ml` entfernt (Erkennung durch maschinelles Lernen, Fehlalarm). Code-Änderungen helfen nur bedingt; zuverlässig hilft ein Ausschluss des Ordners. Vermeiden: Tastaturzustand abfragen (`GetKeyState`/`GetAsyncKeyState`), Reflection auf interne Framework-Methoden, Skripte/PowerShell. Version 02 hat `GetKeyState` (Win-Taste im HotkeyBox) und den Reflection-Aufruf `NotifyIcon.ShowContextMenu` entfernt. Die EXE braucht Versionsangaben und Manifest.
2. **HotkeyBox und globale Hotkeys:** Solange eine Kombination global registriert ist, kommt sie im Eingabefeld nie an. Deshalb `SuspendHotkeys(true)` bei Fokus im Feld (Enter/Activated) und zurück bei Leave/Deactivate.
3. **HotkeyBox** muss `ProcessCmdKey` überschreiben, sonst schluckt das Fenster Alt-Kombinationen. Tab, Esc und Enter ohne Zusatztaste werden durchgelassen (Esc schliesst das Fenster). Die Win-Taste wird über KeyDown/KeyUp von LWin/RWin mitgezählt.
4. **Einstellungsfenster neu aufbauen:** `CloseForReopen` muss `reopening = true` **vor** `ApplyNow()` setzen, sonst löst ApplyNow (Sprache ≠ aufgebaute Sprache) gleich wieder ein Neuaufbauen aus → Schleife.
5. **Wiederherstellen** bei offenem Einstellungsfenster: das Fenster mit `CloseWithoutSaving` schliessen, sonst schreibt es beim Schliessen seine alten Werte über die wiederhergestellten.
6. **IPolicyConfig** ist undokumentiert; nur `SetDefaultEndpoint` wird benutzt, die übrigen Methoden stehen nur für die Reihenfolge der vtable. Strings als `LPWStr`, nicht BSTR.
7. **PROPVARIANT** auf 64 Bit: `ushort vt` + 3×`ushort` + 2×`IntPtr` (24 Byte). Kein `Pack=4`.
8. **Audio-Sessions:** `GetSession` als `object` holen und dann auf `IAudioSessionControl2` bzw. `ISimpleAudioVolume` casten (QueryInterface). `Process.HasExited` wirft bei erhöhten Prozessen „Zugriff verweigert“ – nicht benutzen; `GetProcessById` wirft, wenn der Prozess weg ist.
9. **Visual Pinball (DirectSound)** öffnet das Standardgerät beim Start; Umschalten während es läuft wirkt erst nach Neustart von VPX. Kein Ton nur auf einem Gerät = meist App-Lautstärke 0 im Windows-Mixer für genau dieses Gerät (im Mixer lauter stellen; die automatische Warnung dafür wurde in v15 entfernt).
10. **Batch-Dateien:** müssen CRLF haben (`.gitattributes`: `*.bat eol=crlf`). Innerhalb von `if (…)`-Blöcken keine runden Klammern in `echo`-Texten.
11. **config.txt von Equalizer APO** liegt unter `C:\Program Files`. Equalizer APO gibt den Ordner normalerweise für Benutzer frei; sonst einmal als Administrator. Die Markierungszeilen des Blocks sind feste Texte (nicht übersetzen!), sonst findet AudioSwitch seinen Block nicht mehr.
12. **EQ-Dateinamen** nur mit einfachen Zeichen (Umlaute werden umgeschrieben), damit `Include:` sicher funktioniert.
13. **DPI:** Mit `PerMonitorV2` im Manifest skaliert WinForms 4.8 nichts selbst. Schrift im Einstellungsfenster = Grösse × (Monitor-DPI / System-DPI), System-DPI über `Graphics.FromHwnd(IntPtr.Zero).DpiX`, Monitor-DPI über `GetDpiForMonitor`. `SetProcessDPIAware` nicht mehr aufrufen.
14. **Tray-Symbole grösser (Windhawk):** Benutzer nutzt den Mod «Windows 11 Taskbar Styler»: Ziel `SystemTray.ImageIconContent > Grid#ContainerGrid > Image`, Stile `Width=30` **und** `Height=30` (nur Width macht nur den Abstand grösser); Systemsymbole über `…TextBlock#InnerTextBlock`, `FontSize=30`. Darum die Einstellung «Symbolgrösse» in AudioSwitch.
15. **Glyphen der Symbolschrift** haben viel Leerraum in ihrem Zeichenkasten (früher füllte das Lautsprecher-Zeichen nur ~2/3 der Fläche und wirkte neben farbigen Symbolen klein und blass). Deshalb als Pfad vermessen und auf die Fläche skalieren (`IconFactory.Render`). Die Zeichen stehen im Code als `\uE7F6`-Escapes.
16. **Feldname `Profile.Color`** (string) heisst gleich wie `System.Drawing.Color`. In Settings.cs gibt es kein `using System.Drawing`, darum kein Konflikt; dort nicht hinzufügen.
17. **Layout im TableLayoutPanel:** Elemente ohne `Anchor = Left` sitzen oben in der Zelle statt senkrecht zentriert. Höhere Elemente (z. B. Vorschaubild) in eine eigene Zeile mit Margin oben/unten setzen, sonst stossen sie an die Nachbarzeilen.
18. **Update-Prüfung:** Ohne `ServicePointManager.SecurityProtocol |= Tls12` (3072) scheitert die Verbindung zu GitHub je nach Windows-Einstellung. GitHub verlangt einen `User-Agent`. Ein privates oder noch nicht veröffentlichtes Repository liefert 404 → «nicht erreichbar».
19. **Prüfskript für Klammern:** Zuerst Texte in Anführungszeichen entfernen, dann Kommentare – sonst gilt `https://` in einem Text als Kommentar und die Klammerbilanz stimmt scheinbar nicht.
20. **Doppelte Namen im Konstruktor von SettingsForm:** Der Konstruktor ist lang und hat schon Variablen wie `pref`, `client`, `outer`, `work`, `screen`, `saved`. Neue lokale Variablen dort eindeutig benennen (Version 08 scheiterte an `pref`, CS0128). Vor der Auslieferung neue Namen im selben Methodenblock suchen.
21. **Commit auf den Benutzer-PC:** Dateien, die der Chat nicht vorher gelesen hat, werden vom Übertragungswerkzeug abgelehnt. Erst lesen (stagen), vergleichen, dann mit der gelesenen Änderungszeit schreiben.
22. **Waagrechter Rollbalken im Einstellungsfenster:** Startbreite = bevorzugte Breite + Innenabstand + senkrechter Rollbalken + `Px(24)` Reserve. Eine gemerkte `WinWidth` wird nie schmaler als diese Breite übernommen (alte INI hatte zu schmale Werte).
23. **Abgeschnittene Fenstertitel:** kleine Fenster mit AutoSize schrumpfen auf den Inhalt. `FormUtil.FitTitle(form)` setzt eine Mindestbreite aus Titeltext (CaptionFont) + Symbol + Schliessen-Knopf.
24. **ISimpleAudioVolume der fremden Audio-Sitzungen:** `ctlObj as ISimpleAudioVolume` über die .NET-Hülle (RCW) lieferte immer null, auch in einem MTA-Thread (v12), IAudioSessionControl2 ging. Ab v13 Roh-Zeiger aus `GetSession`, `Marshal.QueryInterface` auf genau diesem Zeiger und Aufruf über die Methodentabelle. v13 zeigte: auch die direkte QI liefert E_NOINTERFACE – Windows gibt die Schnittstelle bei fremden Sitzungen hier nicht heraus. Ab v14 Ersatz über IChannelAudioVolume (ohne Stumm-Status). Fiel seit v04 nicht auf, weil `catch {}`/`continue` nichts loggten – Diagnose bei Debug=1 bleibt drin.

## 7. Versionsverlauf

| Version | Inhalt (technisch) |
| --- | --- |
| 01 | Erste Version: WinForms-Tray, Profile mit Hotkeys (RegisterHotKey), IPolicyConfig, Equalizer-APO-Block in config.txt, EQ-Dateien, IconFactory (Segoe-Glyphen), modales Einstellungsfenster (TopMost), INI mit Speicherort, Sprachen, Autostart |
| 02 | Defender: GetKeyState und Reflection entfernt, app.manifest (asInvoker), build.bat prüft, ob die EXE nach dem Bauen fehlt |
| 03 | Live-Übernahme (ISettingsHost, applyTimer 500 ms), nicht modal/TopMost, Fenster veränderbar + gemerkt, PerMonitorV2 + Neuaufbau bei WM_DPICHANGED, Autostart in Einstellungen, zweiter Start → Event, Log + Watchdog + Debug=1, config.txt nur bei Änderung, build.bat DE/EN + Ortsprüfung + Start |
| 04 | Stumm-Warnung (IAudioSessionManager2, alle 3 s), Hotkey «Nächstes Gerät» (ID 1000), Sicherung/Wiederherstellen (Backup.cs, RestoreForm), Settings.LoadFromFile, System.Core-Referenz |
| 05 | Symbolgrösse (TrayIconSize, kräftiger ab 32 px), Info-Fenster (About.cs), AppInfo.GitHubUrl/License, Doku und GitHub-Dateien (README, INSTALL, CHANGELOG, LICENSE, make_release.bat, .gitignore/.gitattributes), tools/check_lang.py, Produktblätter, Icon als SVG/PNG |
| 06 | IconFactory neu: Glyphe als GraphicsPath vermessen und skaliert, Stil schlicht/kachel, Farbe pro Gerät (ColorDialog) mit Vorschau; fehlendes Equalizer APO nur einmal als Hinweis (ShowStatus mit hints), Wiederherstellen schreibt config.txt nur, wenn APO gefunden |
| 07 | Farbzeile im Einstellungsfenster als eigene TableLayoutPanel-Zeile (Anchor Left = senkrecht zentriert, Margin oben/unten), Vorschau 36 px; Farbe ausgegraut bei Stil schlicht |
| 08 | DialogScale + DialogFont, Update.cs (GitHub-API, UpdateForm, beim Start optional), CursorHint.cs, SystemEvents für hell/dunkel, Abschnitt «Tray-Symbol» nach der Geräteliste, Hinweise in Feldspalte (AddFull ab Spalte 1), System.Web.Extensions-Referenz |
| 09 | Korrektur Build-Fehler CS0128: Variable `pref` im SettingsForm-Konstruktor in `themeChanged` umbenannt. Erste Veröffentlichung auf GitHub: Release-Automatik (`.github/workflows/release.yml`, `RELEASE-NOTES.md`), Produktblätter aktualisiert (Code unverändert) |
| 10 | Einstellungsfenster breiter (kein waagrechter Rollbalken, zu schmale gemerkte Breite wird korrigiert); `FormUtil.FitTitle` für kleine Fenster; Sprachdateien nachführen mit `[Original]` und `Languages\Default` (`IniFile.Keys/HasSection/ToText`); Menüschrift nach Bildschirm-DPI beim Öffnen |
| 11 | Diagnose Stumm-Warnung: `AudioDevices.LastSessionDiag` (HRESULTs, je Sitzung PID/Status/System/Lautstärke/stumm), bei Debug=1 ins Log wenn geändert; Fehler in `CheckMutedApps` immer ins Log (je Meldung einmal). Anlass: Benutzer stellte Firefox im Mixer auf 0, keine Warnung und keine Logzeile. Log zeigte: alle Sitzungen «Schnittstelle fehlt Volume» |
| 12 | Korrektur Stumm-Warnung: `GetAppVolumes` läuft in eigenem MTA-Thread mit eigenem Enumerator (Join 2 s); Vermutung STA-Proxy – **half nicht**, Log weiterhin «Schnittstelle fehlt Volume» |
| 13 | `IAudioSessionEnumerator.GetSession` liefert `IntPtr`; ISimpleAudioVolume per `Marshal.QueryInterface` direkt auf dem IAudioSessionControl-Zeiger, Aufruf über Methodentabelle (`SimpleVolume.Get`, Slots 4 und 6); HRESULT der QI kommt ins Diagnose-Log. MTA-Thread bleibt |
| 14 | v13-Log: `Marshal.QueryInterface` für ISimpleAudioVolume = 0x80004002 (E_NOINTERFACE) bei allen 5 Sitzungen. Ersatzweg IChannelAudioVolume (IID 1C158861-B533-4B30-B1CF-E853E51C59B8, Slots 3 GetChannelCount, 5 GetChannelVolume), höchster Kanal = Lautstärke; Stumm ist so nicht lesbar. Diagnose zeigt «Simple»/«Kanal» bzw. beide QI-Codes |
| 15 | v14-Log: Kanal-Lautstärke bleibt 100 %, auch wenn der Mixer-Regler auf 0 steht (eigener Regler). Stumm-Warnung komplett entfernt: `CheckMutedApps`, `AppName`, `OpenVolumeMixer`, `Settings.WarnMuted`, Häkchen, `AudioDevices.GetAppVolumes`/`AppVolume`/`SimpleVolume`, Session-Schnittstellen, Sprachschlüssel. Docs und Produktblätter angepasst |

## 8. Offene Ideen / Backlog (nicht beauftragt, nur angeboten)

- Mehrere EQ-Varianten pro Gerät (z.B. «Musik» / «Film»), per Taste umschaltbar.
- Auch Eingabegeräte (Mikrofon) mit umschalten.
- Screenshot des Einstellungsfensters für die Produktblätter (`docs/assets/screenshot.png`).
