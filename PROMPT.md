# Start-Prompt für einen neuen Chat

Den folgenden Text zusammen mit der aktuellen **AudioSwitch-ZIP** (und bei Bedarf der eigenen `AudioSwitch.ini`, der `AudioSwitch.log` oder Screenshots) in einen neuen Chat kopieren:

---

Ich entwickle mit dir die Windows-App **AudioSwitch** weiter: ein Tray-Programm, das das Audio-Ausgabegerät per Tastenkombination wechselt und jedem Gerät über Equalizer APO einen eigenen Equalizer gibt. Geschrieben in C# mit WinForms auf dem .NET Framework 4.8, gebaut mit dem csc.exe, der bei Windows dabei ist. Im Anhang ist der aktuelle Projektstand als ZIP.

Bitte so vorgehen:
1. Entpacke die ZIP und lies zuerst **`HANDOFF.md`** vollständig. Dort stehen Funktionsumfang, Projektstruktur, INI-Format, Konventionen und bekannte Stolpersteine.
2. Halte dich an die Konventionen aus HANDOFF.md, insbesondere:
   - Antworten auf Deutsch in Schweizer Schreibweise (ss statt ß), verständlich, ohne unnötigen Fachjargon.
   - Neue Ideen zuerst als Angebot, erst nach meinem OK umsetzen.
   - Nur **C# 5** (der Windows-eigene Compiler kann nicht mehr): keine `$"…"`, kein `?.`, kein `=>` bei Methoden, kein `nameof`, kein `out var`.
   - Versionen nur als ganze Zahlen (01, 02, …). Bei jeder Auslieferung `Version` und `AssemblyVersion` in `src/AppInfo.cs` erhöhen.
   - Keine festen UI-Texte im Code: `Lang.T("Schlüssel", "Deutscher Text")`. Vor der Auslieferung `python3 tools/check_lang.py` laufen lassen und fehlende englische Texte in `Languages/english.ini` ergänzen.
   - Meine INI muss rückwärtskompatibel bleiben.
3. In deiner Umgebung gibt es kein Windows/.NET. Prüfe den Code deshalb sorgfältig (Klammerbilanz, C#-5-Syntax, Sprachschlüssel). Ich baue mit `build.bat` und melde Fehler zurück. Bei Fehlern zuerst ins Log schauen, nicht raten.
4. Liefere nach jeder Änderung die **ganze ZIP** und führe dabei immer nach:
   - `HANDOFF.md` (Stand, Versionsverlauf, neue Stolpersteine, Backlog),
   - `CHANGELOG-DE.md` und `CHANGELOG-EN.md` (neuer Eintrag oben, in Benutzersprache),
   - `PROMPT.md` (falls nötig),
   - `README.md` und `INSTALL-DE.md`/`INSTALL-EN.md` (falls sich die Bedienung oder Installation ändert),
   - die Produktblätter in `docs/` mit `python3 docs/make_sheets.py`, wenn sich Funktionen oder die Version ändern.

Mein nächstes Anliegen:
**[hier den Wunsch eintragen]**
