from reportlab.lib.pagesizes import A4
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor, white
from reportlab.platypus import Paragraph, Table, TableStyle
from reportlab.lib.styles import ParagraphStyle
import os, re
from PIL import Image

# Erzeugt docs/AudioSwitch-Produktblatt-DE.pdf und docs/AudioSwitch-Product-Sheet-EN.pdf
# Aufruf: python3 docs/make_sheets.py   (benötigt reportlab, Pillow und die Schrift Fira Sans)
# Liegt docs/assets/screenshot.png vor, kommt er auf Seite 1; sonst eine Übersichtsgrafik.
HERE = os.path.dirname(os.path.abspath(__file__))

F = os.environ.get("FIRA_DIR", "/usr/share/fonts/truetype/google-fonts/ofl/firasans") + "/FiraSans-"
for name, file in [("Fira", "Regular"), ("FiraLight", "Light"), ("FiraMed", "Medium"),
                   ("FiraSemi", "SemiBold"), ("FiraBold", "Bold"), ("FiraItalic", "Italic")]:
    pdfmetrics.registerFont(TTFont(name, F + file + ".ttf"))
pdfmetrics.registerFontFamily("Fira", normal="Fira", bold="FiraSemi", italic="FiraItalic", boldItalic="FiraSemi")

RED, DARKRED, GOLD = HexColor("#2563EB"), HexColor("#1E3A8A"), HexColor("#FFD60A")   # Blau wie das Programm-Icon
INK, MUTED, PANEL, LINE, DARK = HexColor("#1B1F27"), HexColor("#5E6570"), HexColor("#F3F6FB"), HexColor("#DCE3EE"), HexColor("#0E1628")
W, H = A4
M = 40
ICON = os.path.join(HERE, "assets", "icon256.png")
SHOT = os.path.join(HERE, "assets", "screenshot.png")      # neuer Screenshot: einfach diese Datei hinlegen bzw. ersetzen
HAS_SHOT = os.path.exists(SHOT)
if HAS_SHOT:
    SHOT_W, SHOT_H = Image.open(SHOT).size
# Version direkt aus dem Quellcode lesen (src/AppInfo.cs: Version = "NN")
VERSION = re.search(r'Version = "(\d+)"', open(os.path.join(HERE, "..", "src", "AppInfo.cs"), encoding="utf-8").read()).group(1)

lead = ParagraphStyle("lead", fontName="FiraLight", fontSize=11.8, leading=16.5, textColor=INK)
body = ParagraphStyle("body", fontName="Fira", fontSize=9.2, leading=12.8, textColor=INK)
cell = ParagraphStyle("cell", fontName="Fira", fontSize=9.3, leading=12.4, textColor=INK)
cellb = ParagraphStyle("cellb", parent=cell, fontName="FiraSemi")
tip = ParagraphStyle("tip", parent=body, textColor=HexColor("#E6ECF5"), fontSize=9, leading=12.4)

TEXT = {
    "de": dict(
        file="AudioSwitch-Produktblatt-DE.pdf",
        doc_title="AudioSwitch – Produktblatt",
        tagline="Audioausgabe per Tastendruck – mit eigenem EQ pro Gerät",
        sub="Kopfhörer, Lautsprecher, Headset: eine Taste, und alles klingt, wie es soll.",
        lead="Wer zwischen Kopfhörer und Lautsprechern wechselt, kennt das: Das Gerät umstellen geht noch, "
             "aber jedes Gerät braucht einen anderen Klang. Equalizer-Programme mit eigenem virtuellen Soundgerät "
             "vertragen sich schlecht mit Umschalt-Tools. <b>AudioSwitch</b> löst beides: Eine feste Tastenkombination "
             "pro Gerät macht es zum Standardgerät, und über das kostenlose Equalizer APO hängt an jedem Gerät "
             "sein eigener Equalizer – ganz ohne virtuelles Gerät dazwischen.",
        caption="So funktioniert es: Jede Taste wählt ein Gerät, und jedes Gerät bringt seinen eigenen Equalizer mit.",
        diag=[("Strg+Alt+K", "Kopfhörer", "EQ Kopfhörer"), ("Strg+Alt+L", "Lautsprecher", "EQ Lautsprecher"),
              ("Strg+Alt+H", "Headset", "EQ Headset")],
        diag_head=("Taste", "Windows-Standardgerät", "Equalizer APO"),
        h_features="Was AudioSwitch kann",
        features=[
            ("Eine Taste pro Gerät", "Feste Tastenkombination für jedes Ausgabegerät, dazu wahlweise eine Taste "
                                     "«Nächstes Gerät». Auch per Klick auf das Symbol oder über das Menü."),
            ("Eigener Equalizer pro Gerät", "Über Equalizer APO: AudioSwitch legt pro Gerät eine EQ-Datei an und "
                                            "trägt die Zuordnung ein. Nach dem Umschalten ist der richtige EQ aktiv."),
            ("Symbol zeigt das Gerät", "Kopfhörer, Lautsprecher, Headset oder Monitor – schlicht oder als farbige "
                                       "Kachel mit eigener Farbe pro Gerät. Grösse einstellbar, bleibt scharf."),
            ("Warnt bei stummen Programmen", "Windows merkt sich die Lautstärke jedes Programms pro Gerät. Steht eines "
                                             "auf 0, meldet AudioSwitch das – ein Klick öffnet den Mixer."),
            ("Sofort wirksam", "Jede Einstellung gilt sofort und wird gespeichert. Schrift und Fenstergrösse "
                               "einstellbar, passt sich an jede Bildschirm-Skalierung an."),
            ("Sicherung mit einem Klick", "Einstellungen und alle EQ-Dateien sichern und wiederherstellen; vor dem "
                                          "Zurückholen wird der jetzige Stand automatisch gesichert."),
            ("Portabel und schlank", "Ein Ordner, Einstellungen in einer INI-Datei mit wählbarem Ort. Keine "
                                     "Installation, keine Laufzeitumgebung, Autostart auf Wunsch."),
            ("Zweisprachig und offen", "Deutsch und Englisch, erweiterbar. Quelloffen auf GitHub, frei für "
                                       "nicht-kommerzielle Nutzung, mit Prüfung auf neue Versionen."),
        ],
        h_usage="Bedienung auf einen Blick",
        usage=[
            ("Gerät wechseln", "Die Tastenkombination des Geräts drücken – oder Linksklick auf das Symbol für das nächste Gerät."),
            ("Menü", "Rechtsklick auf das Symbol: alle Geräte mit ihren Tasten, Equalizer, Einstellungen, Sicherung."),
            ("Equalizer einstellen", "Menü → Equalizer bearbeiten → Gerät. Öffnet den Editor von Equalizer APO; Änderungen sind sofort hörbar."),
            ("Taste festlegen", "Einstellungen → Gerät wählen → ins Feld Tastenkombination klicken und die Tasten drücken."),
            ("Geräte ordnen", "Neu, Entfernen und die Pfeile neben der Liste. Die Reihenfolge gilt auch für «Nächstes Gerät»."),
            ("Kein Ton?", "Erscheint die Warnung, im Lautstärkemixer das Programm für dieses Gerät wieder lauter stellen."),
            ("Sichern", "Menü → Sicherung → Jetzt sichern. Wiederherstellen zeigt alle Sicherungen, die neueste oben."),
            ("Einstellungen öffnen", "Menü → Einstellungen, oder AudioSwitch einfach nochmals starten."),
        ],
        h_spec="Technische Daten",
        spec=[
            ("System", "Windows 10 oder 11"),
            ("Voraussetzung", ".NET Framework 4.8 (bei Windows dabei); für die Equalizer: Equalizer APO"),
            ("Bauweise", "C# / WinForms, eine EXE, portabel"),
            ("Einstellungen", "AudioSwitch.ini, Ort wählbar"),
            ("Sprachen", "Deutsch, Englisch, erweiterbar"),
            ("Updates", "Prüfung über GitHub-Releases, lädt nie selbst herunter"),
            ("Lizenz", "PolyForm Noncommercial 1.0.0"),
            ("Quellcode", "github.com/andrebiedermann63/AudioSwitch"),
        ],
        h_install="Installation",
        steps=[
            ("Equalizer APO installieren", "Im Device Selector die gewünschten Geräte anhaken, Windows neu starten."),
            ("AudioSwitch entpacken", "Release-ZIP von GitHub an einen festen Ort entpacken, AudioSwitch.exe starten."),
            ("Tasten festlegen", "Das Fenster schlägt alle Geräte vor: pro Gerät eine Taste drücken – fertig."),
        ],
        tip_title="Tipp",
        tip="Hat ein Programm nur auf einem Gerät keinen Ton, steht es meist im Windows-Lautstärkemixer "
            "für genau dieses Gerät auf 0. AudioSwitch meldet das von selbst.",
        end_title="AudioSwitch – das richtige Gerät, der richtige Klang.",
        end_sub="Eine Taste pro Gerät, ein Equalizer pro Gerät, kein virtuelles Soundgerät dazwischen.",
        foot="AudioSwitch · Version " + VERSION + " · Audioausgabe und Equalizer für Windows",
        page="Seite {0} von 2",
        col1=140, spec_col=92,
    ),
    "en": dict(
        file="AudioSwitch-Product-Sheet-EN.pdf",
        doc_title="AudioSwitch – Product sheet",
        tagline="Switch audio output with a hotkey – with its own EQ per device",
        sub="Headphones, speakers, headset: one key, and everything sounds the way it should.",
        lead="Anyone switching between headphones and speakers knows the problem: changing the device is easy, "
             "but every device needs a different sound. Equalizer apps with their own virtual sound device don’t "
             "get along well with switching tools. <b>AudioSwitch</b> solves both: a fixed hotkey per device makes it "
             "the default device, and through the free Equalizer APO every device carries its own equalizer – "
             "without any virtual device in between.",
        caption="How it works: each key selects a device, and each device brings its own equalizer.",
        diag=[("Ctrl+Alt+K", "Headphones", "EQ headphones"), ("Ctrl+Alt+L", "Speakers", "EQ speakers"),
              ("Ctrl+Alt+H", "Headset", "EQ headset")],
        diag_head=("Hotkey", "Windows default device", "Equalizer APO"),
        h_features="What AudioSwitch does",
        features=[
            ("One key per device", "A fixed hotkey for every output device, plus an optional “Next device” key. "
                                   "Also by clicking the tray icon or via the menu."),
            ("Own equalizer per device", "Via Equalizer APO: AudioSwitch creates an EQ file per device and sets up "
                                         "the assignment. After switching, the right EQ is active."),
            ("Icon shows the device", "Headphones, speakers, headset or monitor – plain or as a coloured tile "
                                      "with a colour per device. Size adjustable, stays sharp."),
            ("Warns about silent programs", "Windows remembers each program’s volume per device. If one is at 0, "
                                            "AudioSwitch tells you – one click opens the mixer."),
            ("Effective immediately", "Every setting applies at once and is saved. Font and window size "
                                      "adjustable, adapts to any display scaling."),
            ("One-click backup", "Back up and restore the settings and all EQ files; before restoring, the current "
                                 "state is backed up automatically."),
            ("Portable and lean", "One folder, settings in an INI file at a location of your choice. No installation, "
                                  "no runtime, autostart on request."),
            ("Bilingual and open", "German and English, extendable. Open source on GitHub, free for "
                                   "noncommercial use, with a check for new versions."),
        ],
        h_usage="Usage at a glance",
        usage=[
            ("Switch device", "Press the device’s hotkey – or left-click the icon for the next device."),
            ("Menu", "Right-click the icon: all devices with their keys, equalizer, settings, backup."),
            ("Adjust the equalizer", "Menu → Edit equalizer → device. Opens the Equalizer APO editor; changes are audible at once."),
            ("Set a hotkey", "Settings → choose the device → click into the Hotkey field and press the keys."),
            ("Arrange devices", "New, Remove and the arrows next to the list. The order also applies to “Next device”."),
            ("No sound?", "When the warning appears, turn the program up again in the volume mixer for this device."),
            ("Back up", "Menu → Backup → Back up now. Restore lists all backups, newest first."),
            ("Open settings", "Menu → Settings, or simply start AudioSwitch again."),
        ],
        h_spec="Technical data",
        spec=[
            ("System", "Windows 10 or 11"),
            ("Requires", ".NET Framework 4.8 (included in Windows); for the equalizers: Equalizer APO"),
            ("Built with", "C# / WinForms, one EXE, portable"),
            ("Settings", "AudioSwitch.ini, location selectable"),
            ("Languages", "German, English, extendable"),
            ("Updates", "Check via GitHub releases, never downloads by itself"),
            ("License", "PolyForm Noncommercial 1.0.0"),
            ("Source", "github.com/andrebiedermann63/AudioSwitch"),
        ],
        h_install="Installation",
        steps=[
            ("Install Equalizer APO", "Tick the devices you want in the Device Selector, restart Windows."),
            ("Extract AudioSwitch", "Extract the release ZIP from GitHub to a fixed place, start AudioSwitch.exe."),
            ("Set the hotkeys", "The window suggests all devices: press one key per device – done."),
        ],
        tip_title="Tip",
        tip="If a program has no sound on only one device, it is usually set to 0 in the Windows volume mixer "
            "for exactly that device. AudioSwitch reports this by itself.",
        end_title="AudioSwitch – the right device, the right sound.",
        end_sub="One key per device, one equalizer per device, no virtual sound device in between.",
        foot="AudioSwitch · Version " + VERSION + " · Audio output and equalizer for Windows",
        page="Page {0} of 2",
        col1=140, spec_col=86,
    ),
}


def diagram(c, t, x, y_top, width):
    """Übersichtsgrafik (statt Screenshot): Taste → Gerät → Equalizer, je eine Zeile pro Beispielgerät."""
    rows = t["diag"]
    row_h, gap, head_h = 36, 6, 22
    total = head_h + len(rows) * (row_h + gap) + 14
    c.setFillColor(DARK)
    c.roundRect(x, y_top - total, width, total, 8, stroke=0, fill=1)
    col_w = [width * 0.26, width * 0.37, width * 0.37]
    pad = 16
    xs = [x + pad, x + pad + col_w[0], x + pad + col_w[0] + col_w[1]]
    c.setFont("FiraMed", 8.5)
    c.setFillColor(HexColor("#9FB3D1"))
    for i, h in enumerate(t["diag_head"]):
        c.drawString(xs[i], y_top - 16, h.upper())
    y = y_top - head_h - 6
    for key, dev, eq in rows:
        # Taste
        kw = col_w[0] - 30
        c.setFillColor(HexColor("#1F2A44"))
        c.setStrokeColor(HexColor("#3B4C70"))
        c.roundRect(xs[0], y - row_h + 6, kw, row_h - 12, 6, stroke=1, fill=1)
        c.setFillColor(white)
        c.setFont("FiraSemi", 11)
        c.drawCentredString(xs[0] + kw / 2, y - row_h / 2 - 4, key)
        # Pfeil
        def arrow(x1, x2, yy):
            c.setStrokeColor(GOLD)
            c.setLineWidth(1.6)
            c.line(x1, yy, x2 - 6, yy)
            c.setFillColor(GOLD)
            p = c.beginPath()
            p.moveTo(x2, yy); p.lineTo(x2 - 8, yy + 4.5); p.lineTo(x2 - 8, yy - 4.5); p.close()
            c.drawPath(p, stroke=0, fill=1)
        arrow(xs[0] + kw + 4, xs[1] - 6, y - row_h / 2)
        # Gerät
        dw = col_w[1] - 34
        c.setFillColor(RED)
        c.roundRect(xs[1], y - row_h + 6, dw, row_h - 12, 6, stroke=0, fill=1)
        c.setFillColor(white)
        c.setFont("FiraSemi", 11.5)
        c.drawCentredString(xs[1] + dw / 2, y - row_h / 2 - 4, dev)
        arrow(xs[1] + dw + 4, xs[2] - 6, y - row_h / 2)
        # EQ mit Balken
        ew = col_w[2] - 2 * pad + 6
        c.setFillColor(HexColor("#1F2A44"))
        c.setStrokeColor(HexColor("#3B4C70"))
        c.roundRect(xs[2], y - row_h + 6, ew, row_h - 12, 6, stroke=1, fill=1)
        seed = sum(ord(ch) for ch in eq)
        bx = xs[2] + 12
        c.setFillColor(GOLD)
        for b in range(7):
            hgt = 6 + ((seed * (b + 3)) % 17)
            c.rect(bx + b * 7, y - row_h + 12, 4, hgt, stroke=0, fill=1)
        c.setFillColor(white)
        c.setFont("Fira", 10.5)
        c.drawString(bx + 58, y - row_h / 2 - 4, eq)
        y -= row_h + gap
    return total


def para(c, text, style, x, y_top, width):
    p = Paragraph(text, style)
    _, h = p.wrap(width, 1000)
    p.drawOn(c, x, y_top - h)
    return h


def heading(c, text, x, y, size=15):
    c.setFillColor(RED)
    c.rect(x, y - 2, 4, size * 0.95, stroke=0, fill=1)
    c.setFillColor(INK)
    c.setFont("FiraSemi", size)
    c.drawString(x + 12, y, text)


def footer(c, t, page):
    c.setStrokeColor(LINE)
    c.setLineWidth(0.6)
    c.line(M, 34, W - M, 34)
    c.setFont("Fira", 8)
    c.setFillColor(MUTED)
    c.drawString(M, 22, t["foot"])
    c.drawRightString(W - M, 22, t["page"].format(page))


def build(t):
    c = canvas.Canvas(os.path.join(HERE, t["file"]), pagesize=A4)
    c.setTitle(t["doc_title"])
    c.setAuthor("AudioSwitch")
    c.setSubject(t["tagline"])

    # ---------------- Seite 1
    band = 140
    c.setFillColor(RED)
    c.rect(0, H - band, W, band, stroke=0, fill=1)
    c.setFillColor(DARKRED)
    c.rect(0, H - band, W, 5, stroke=0, fill=1)
    c.drawImage(ICON, M, H - band + 26, width=88, height=88, mask="auto")
    c.setFillColor(white)
    c.setFont("FiraBold", 40)
    c.drawString(M + 110, H - 72, "AudioSwitch")
    c.setFillColor(GOLD)
    c.setFont("FiraMed", 15)
    c.drawString(M + 112, H - 96, t["tagline"])
    c.setFillColor(HexColor("#DCE7FF"))
    c.setFont("Fira", 10)
    c.drawString(M + 112, H - 115, t["sub"])

    y = H - band - 22
    y -= para(c, t["lead"], lead, M, y, W - 2 * M)

    y -= 14
    if HAS_SHOT:
        shot_w = W - 2 * M
        shot_h = min(shot_w * SHOT_H / SHOT_W, 260)
        shot_w = shot_h * SHOT_W / SHOT_H
        sx = (W - shot_w) / 2
        c.setFillColor(DARK)
        c.roundRect(sx - 3, y - shot_h - 3, shot_w + 6, shot_h + 6, 5, stroke=0, fill=1)
        c.drawImage(SHOT, sx, y - shot_h, width=shot_w, height=shot_h)
        y -= shot_h + 14
    else:
        y -= diagram(c, t, M, y, W - 2 * M) + 14
    c.setFont("FiraItalic", 8.2)
    c.setFillColor(MUTED)
    c.drawString(M, y, t["caption"])
    y -= 24

    heading(c, t["h_features"], M, y)
    y -= 14

    col_gap, box_h, row_gap = 14, 74, 8
    col_w = (W - 2 * M - col_gap) / 2
    for i, (title, text) in enumerate(t["features"]):
        col, row = i % 2, i // 2
        x = M + col * (col_w + col_gap)
        top = y - row * (box_h + row_gap)
        c.setFillColor(PANEL)
        c.setStrokeColor(LINE)
        c.setLineWidth(0.6)
        c.roundRect(x, top - box_h, col_w, box_h, 6, stroke=1, fill=1)
        c.setFillColor(RED)
        c.roundRect(x + 12, top - 24, 10, 10, 2, stroke=0, fill=1)
        c.setFillColor(GOLD)
        c.rect(x + 15, top - 21, 4, 4, stroke=0, fill=1)
        c.setFillColor(INK)
        c.setFont("FiraSemi", 11.5)
        c.drawString(x + 30, top - 23, title)
        h = para(c, text.replace(" & ", " &amp; "), body, x + 12, top - 31, col_w - 24)
        assert 31 + h <= box_h - 4, ("Text zu lang", title, h)
    last_bottom = y - 3 * (box_h + row_gap) - box_h
    assert last_bottom > 40, ("Seite 1 läuft über", last_bottom)

    footer(c, t, 1)
    c.showPage()

    # ---------------- Seite 2
    c.setFillColor(RED)
    c.rect(0, H - 14, W, 14, stroke=0, fill=1)
    y = H - 52
    heading(c, t["h_usage"], M, y)
    y -= 14
    data = [[Paragraph(a, cellb), Paragraph(b, cell)] for a, b in t["usage"]]
    tb = Table(data, colWidths=[t["col1"], W - 2 * M - t["col1"]])
    tb.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("ROWBACKGROUNDS", (0, 0), (-1, -1), [PANEL, white]),
        ("LINEBELOW", (0, 0), (-1, -1), 0.5, LINE),
        ("LEFTPADDING", (0, 0), (-1, -1), 9), ("RIGHTPADDING", (0, 0), (-1, -1), 9),
        ("TOPPADDING", (0, 0), (-1, -1), 4.5), ("BOTTOMPADDING", (0, 0), (-1, -1), 4.5),
    ]))
    _, th = tb.wrap(W - 2 * M, 1000)
    tb.drawOn(c, M, y - th)
    y -= th + 28

    left_w = 300
    right_x = M + left_w + 20
    right_w = W - M - right_x
    heading(c, t["h_spec"], M, y)
    heading(c, t["h_install"], right_x, y)
    y -= 14

    sdata = [[Paragraph(a, cellb), Paragraph(b, cell)] for a, b in t["spec"]]
    st = Table(sdata, colWidths=[t["spec_col"], left_w - t["spec_col"]])
    st.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LINEBELOW", (0, 0), (-1, -1), 0.5, LINE),
        ("LEFTPADDING", (0, 0), (-1, -1), 0), ("RIGHTPADDING", (0, 0), (-1, -1), 8),
        ("TOPPADDING", (0, 0), (-1, -1), 5), ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
    ]))
    _, sh = st.wrap(left_w, 1000)
    st.drawOn(c, M, y - sh)

    sy = y
    for n, (title, text) in enumerate(t["steps"], 1):
        c.setFillColor(RED)
        c.circle(right_x + 11, sy - 11, 11, stroke=0, fill=1)
        c.setFillColor(white)
        c.setFont("FiraBold", 12)
        c.drawCentredString(right_x + 11, sy - 15.5, str(n))
        c.setFillColor(INK)
        c.setFont("FiraSemi", 10.5)
        c.drawString(right_x + 30, sy - 13, title)
        h = para(c, text, body, right_x + 30, sy - 19, right_w - 30)
        sy -= 19 + h + 14

    box_top = sy - 4
    box_h2 = 104
    c.setFillColor(DARK)
    c.roundRect(right_x, box_top - box_h2, right_w, box_h2, 6, stroke=0, fill=1)
    c.setFillColor(GOLD)
    c.setFont("FiraSemi", 10.5)
    c.drawString(right_x + 12, box_top - 20, t["tip_title"])
    para(c, t["tip"], tip, right_x + 12, box_top - 28, right_w - 24)

    y_end = min(y - sh, box_top - box_h2) - 22
    assert y_end - 64 > 44, ("Seite 2 läuft über", y_end)
    c.setFillColor(PANEL)
    c.setStrokeColor(LINE)
    c.roundRect(M, y_end - 64, W - 2 * M, 64, 6, stroke=1, fill=1)
    c.drawImage(ICON, M + 14, y_end - 54, width=44, height=44, mask="auto")
    c.setFillColor(INK)
    c.setFont("FiraSemi", 13)
    c.drawString(M + 72, y_end - 28, t["end_title"])
    c.setFont("Fira", 9.4)
    c.setFillColor(MUTED)
    c.drawString(M + 72, y_end - 45, t["end_sub"])

    footer(c, t, 2)
    c.showPage()
    c.save()


for lang in ("de", "en"):
    build(TEXT[lang])
    print("ok", lang)
