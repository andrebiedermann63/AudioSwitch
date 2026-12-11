#!/usr/bin/env python3
"""
Prüft die Sprachtexte von AudioSwitch und erzeugt Languages/deutsch.ini neu.

- Sucht im Code (src/*.cs) alle Aufrufe Lang.T("Schlüssel", "Deutscher Text") und Lang.F(...).
- Meldet Schlüssel, die im Code mit zwei verschiedenen deutschen Texten vorkommen.
- Schreibt Languages/deutsch.ini aus den deutschen Texten im Code (Reihenfolge wie im Code).
- Prüft Languages/english.ini: fehlende Schlüssel, doppelte Schlüssel, nicht mehr benutzte Schlüssel.
  Fehlende englische Texte muss man von Hand ergänzen; die Datei wird danach in Code-Reihenfolge neu geschrieben.

Aufruf im Projektordner:  python3 tools/check_lang.py
Rückgabewert 0 = alles in Ordnung, 1 = Probleme gefunden.
"""
import collections
import glob
import os
import re
import sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
PAT = re.compile(r'Lang\.[TF]\("(\w+)",\s*"((?:[^"\\]|\\.)*)"')
HEADER = ("; AudioSwitch – {}\n"
          "; \\n = Zeilenumbruch / line break, {{0}} {{1}} = eingesetzte Werte / inserted values\n\n"
          "[Info]\nName={}\n\n[Texte]\n")


def code_keys():
    keys, conflicts = collections.OrderedDict(), []
    for f in sorted(glob.glob(os.path.join(ROOT, "src", "*.cs"))):
        for k, v in PAT.findall(open(f, encoding="utf-8").read()):
            v = v.replace('\\"', '"').replace("\\\\", "\\")
            if k in keys and keys[k] != v:
                conflicts.append((k, os.path.basename(f), keys[k], v))
            keys.setdefault(k, v)
    return keys, conflicts


def read_ini(path):
    entries, dupes, section = collections.OrderedDict(), [], ""
    for line in open(path, encoding="utf-8-sig"):
        line = line.rstrip("\r\n")
        if line.startswith("["):
            section = line
            continue
        if section != "[Texte]" or "=" not in line or line.startswith(";"):
            continue
        k, v = line.split("=", 1)
        if k in entries:
            dupes.append(k)
        entries[k] = v
    return entries, dupes


def write_ini(path, title, name, keys, values):
    body = "".join("{}={}\n".format(k, values[k]) for k in keys if k in values)
    with open(path, "w", encoding="utf-8-sig", newline="\r\n") as f:
        f.write(HEADER.format(title, name) + body)


def main():
    keys, conflicts = code_keys()
    ok = True
    for k, f, a, b in conflicts:
        ok = False
        print("UNTERSCHIEDLICH: {} in {}\n  bisher: {}\n  hier:   {}".format(k, f, a, b))

    lang_dir = os.path.join(ROOT, "Languages")
    write_ini(os.path.join(lang_dir, "deutsch.ini"), "Sprachdatei Deutsch", "Deutsch", keys, keys)
    print("deutsch.ini: {} Schlüssel geschrieben".format(len(keys)))

    en_path = os.path.join(lang_dir, "english.ini")
    en, dupes = read_ini(en_path)
    missing = [k for k in keys if k not in en]
    unused = [k for k in en if k not in keys]
    if dupes:
        ok = False
        print("english.ini DOPPELT:", ", ".join(dupes))
    if missing:
        ok = False
        print("english.ini FEHLT:")
        for k in missing:
            print("  {}={}".format(k, keys[k]))
    if unused:
        print("english.ini nicht mehr benutzt (werden entfernt):", ", ".join(unused))
    if not missing:
        write_ini(en_path, "language file English", "English", keys, en)
        print("english.ini: {} Schlüssel, in Code-Reihenfolge geschrieben".format(len(keys)))
    print("OK" if ok else "PROBLEME GEFUNDEN")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
