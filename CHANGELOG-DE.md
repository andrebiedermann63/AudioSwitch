# AudioSwitch – Versionshistorie

Neueste Version zuoberst. Stand: 11.12.2026

## Version 15
- Die **Warnung bei stummen Programmen** ist entfernt. Windows gibt die Lautstärke fremder Programme nicht auf jedem PC heraus, so dass sie nie zuverlässig funktionieren konnte. Die Einstellung dazu ist weg; ein alter Eintrag in der INI stört nicht.

## Version 14
- Dritter Anlauf für die **Warnung bei stummen Programmen**: Windows gibt die normale Lautstärke-Abfrage für fremde Programme auf diesem PC nicht heraus. AudioSwitch liest jetzt ersatzweise die Lautstärke der einzelnen Kanäle. Auf diesem Weg erkennt es «Lautstärke 0», aber nicht «stummgeschaltet».

## Version 13
- Zweiter Anlauf (wirkungslos) für die **Warnung bei stummen Programmen**: Version 12 konnte die Lautstärke der Programme immer noch nicht lesen. AudioSwitch fragt sie jetzt auf anderem Weg direkt bei Windows ab.

## Version 12
- Korrektur (wirkungslos, siehe Version 13): Die **Warnung bei stummen Programmen** hat nie ausgelöst. AudioSwitch konnte die Lautstärke der einzelnen Programme nicht lesen. Jetzt fragt es sie so ab, wie Windows es verlangt, und die Warnung erscheint, wenn ein Programm im Lautstärkemixer auf 0 steht oder stummgeschaltet ist.

## Version 11
- Fehlersuche Warnung bei stummen Programmen: Mit `Debug=1` in der INI schreibt AudioSwitch ins Log, welche Programme es auf dem aktiven Gerät findet und wie laut sie stehen. Fehler bei dieser Prüfung kommen jetzt immer ins Log (je Fehler einmal).

## Version 10
- Das Einstellungsfenster ist etwas breiter, der kleine waagrechte Rollbalken ist weg. Eine früher gemerkte, zu schmale Fensterbreite wird automatisch verbreitert.
- Die kleinen Fenster (Info, Nach neuer Version suchen, Wiederherstellen) sind mindestens so breit, dass ihr Titel ganz sichtbar ist.
- **Sprachdateien bei Updates nachgeführt:** Neue und geänderte Texte einer neuen Version kommen jetzt auch in den vorhandenen Sprachdateien an. Texte, die du selbst angepasst hast, bleiben erhalten. Die mitgelieferten Dateien liegen neu in `Languages\Default`, die Datei merkt sich die eingebauten Texte im Abschnitt `[Original]`.
- Das Menü beim Tray-Symbol passt seine Schrift an die Vergrösserung des Bildschirms an, auf dem es aufgeht.

## Version 09
- Korrektur: Version 08 liess sich nicht bauen (doppelter Name im Einstellungsfenster). Inhaltlich gleich wie Version 08.

## Version 08
- Neue Einstellung **Grösse der Dialogfenster** (Faktor, z. B. 1.5 = 150 %): vergrössert Schrift, Abstände und Knöpfe im Einstellungsfenster, im Info-Fenster und beim Wiederherstellen.
- **Nach neuer Version suchen…** im Menü und im Info-Fenster: AudioSwitch fragt auf GitHub nach der neuesten Version und zeigt, was neu ist, mit Knopf zur Download-Seite. Es wird nie etwas automatisch heruntergeladen. Wahlweise prüft AudioSwitch beim Start still im Hintergrund (standardmässig aus) und meldet jede neue Version nur einmal.
- Die kurze Meldung beim Umschalten erscheint jetzt als **Hinweis beim Mauszeiger**, der nach 1,5 Sekunden von selbst verschwindet (statt als Windows-Meldung in der Mitteilungszentrale). Ebenso beim Sichern und Wiederherstellen.
- Das schlichte Tray-Symbol wechselt **sofort zwischen Weiss und Schwarz**, wenn du den Windows-Farbmodus (hell/dunkel) änderst.
- Einstellungsfenster aufgeräumt: Symbolstil und Symbolgrösse stehen jetzt in einem eigenen Abschnitt «Tray-Symbol» direkt nach der Geräteliste (bei den Farben); Hinweistexte stehen eingerückt unter ihren Feldern mit mehr Abstand.

## Version 07
- Einstellungsfenster: Die Zeile «Farbe» mit der Vorschau hat jetzt genug Platz und überlappt nicht mehr; der Knopf «Standard» steht auf gleicher Höhe.
- Die Farbe ist ausgegraut, solange der Symbolstil «Schlicht» gewählt ist (sie wirkt nur beim Stil «Kachel»).

## Version 06
- Das Tray-Symbol ist grösser und besser erkennbar: Das Zeichen wird vermessen und füllt die Fläche jetzt fast ganz aus.
- Neuer **Symbolstil «Kachel»** (Einstellungen → Sprache und Darstellung): weisses Zeichen auf einer farbigen, abgerundeten Fläche, wie bei vielen anderen Tray-Symbolen. Die **Farbe stellst du pro Gerät ein** (z. B. blau für Kopfhörer, grün für Lautsprecher), so erkennst du das aktive Gerät schon an der Farbe. Mit Vorschau im Einstellungsfenster. «Schlicht» zeigt wie bisher nur das Zeichen.
- AudioSwitch funktioniert auch **ohne Equalizer APO**: Fehlt es, kommt nur noch einmal ein Hinweis statt bei jeder Änderung eine Fehlermeldung.

## Version 05
- Neue Einstellung **Symbolgrösse in der Taskleiste** (unter «Sprache und Darstellung»): Automatisch, 24, 32, 48 oder 64 Pixel. Werden die Tray-Symbole z. B. mit Windhawk vergrössert, bleibt das Symbol von AudioSwitch so scharf. Ab 32 Pixel wird es etwas kräftiger gezeichnet.
- Neues **Info-Fenster** mit Version, Lizenz, Knopf zur GitHub-Seite, Knopf für die Log-Datei und den wichtigsten Pfaden.
- AudioSwitch ist bereit für GitHub: zweisprachige Startseite, Installationsanleitungen auf Deutsch und Englisch, Lizenz, fertige Release-ZIP mit `make_release.bat` und Produktblätter als PDF.

## Version 04
- **Warnung bei stummen Programmen:** Ist ein laufendes Programm auf dem aktiven Gerät stumm geschaltet oder auf Lautstärke 0, zeigt AudioSwitch eine Meldung. Ein Klick darauf öffnet den Lautstärkemixer. Windows merkt sich die Lautstärke jedes Programms pro Gerät – so findet man ein Programm, das nur auf einem Gerät keinen Ton hat, sofort.
- Neue **Taste «Nächstes Gerät»**: schaltet der Reihe nach durch die angeschlossenen Geräte, wie ein Linksklick auf das Symbol. Auch im Menü als «Nächstes Gerät».
- **Sicherung:** Einstellungen und EQ-Dateien aller Geräte mit einem Klick sichern und wiederherstellen. Jede Sicherung ist ein Ordner mit Datum im Namen; vor dem Wiederherstellen wird der jetzige Stand automatisch gesichert. Sicherungsordner wählbar.

## Version 03
- Einstellungen wirken **sofort** und werden automatisch gespeichert, es gibt nur noch «Schliessen». Unten im Fenster steht, ob alles geklappt hat oder was nicht stimmt.
- Das Einstellungsfenster ist nicht mehr dauernd im Vordergrund, lässt sich in der Grösse ändern und merkt sich Grösse und Position. Auf einem Bildschirm mit anderer Skalierung baut es sich passend neu auf.
- Autostart lässt sich auch in den Einstellungen ein- und ausschalten.
- Ein zweiter Start von AudioSwitch öffnet die Einstellungen der laufenden Instanz.
- Neue **Log-Datei** `AudioSwitch.log` für Fehler und Hänger (über 5 Sekunden), ausführlich mit `Debug=1` in der INI.
- Die `config.txt` von Equalizer APO wird nur noch geschrieben, wenn sich wirklich etwas ändert.
- `build.bat` meldet auf Deutsch oder Englisch, warnt bei falschem Ablageort und startet AudioSwitch nach dem Bauen.

## Version 02
- Weniger Anlass für Fehlalarme von Windows Defender: Die Tastatur wird nicht mehr abgefragt, das Menü öffnet sich auf dem normalen Weg, und die EXE hat ein Manifest.
- `build.bat` meldet, wenn Windows Defender die neue EXE gleich wieder entfernt hat.

## Version 01
- Erste Version: feste Tastenkombination pro Ausgabegerät, eigener Equalizer pro Gerät über Equalizer APO, Tray-Symbol zeigt das aktive Gerät, Linksklick wechselt zum nächsten Gerät.
- Einstellungsfenster mit Geräteliste, Tastenkombinationen, EQ-Dateien, Equalizer-APO-Ordner, Sprache (Deutsch/Englisch) und Schriftgrösse. Einstellungen in einer INI mit wählbarem Speicherort. Autostart.
