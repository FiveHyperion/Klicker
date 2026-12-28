# Klicker

Kleiner Auto-Klicker fuer Windows: Maustasten und beliebige Tasten in
einstellbarem Abstand, auch mehrere gleichzeitig. Klein, offline, ohne
Administratorrechte.

## Installieren

1. Unter [Releases](https://github.com/FiveHyperion/Klicker/releases) die Datei
   `Klicker-Setup-<Version>.exe` laden und starten.
2. Windows warnt beim ersten Start ("Der Computer wurde durch Windows
   geschuetzt"), weil das Programm nicht signiert ist. Ueber "Weitere
   Informationen" laesst es sich trotzdem ausfuehren. Die SHA256-Pruefsumme
   steht beim Release.

Ohne Installation geht es mit der einzelnen `Klicker.exe`. Entfernen: Windows
-> Einstellungen -> Apps -> Klicker; dabei werden auch die gespeicherten Tasten
geloescht.

## Bedienen

1. Taste oder Maustaste waehlen (voreingestellt: W).
2. Abstand in Millisekunden einstellen (100 = 10-mal pro Sekunde, Minimum 10).
3. "Hinzufuegen", bei Bedarf wiederholen.
4. Ins Zielprogramm wechseln, F6 startet und stoppt (F6 bis F10 waehlbar).

Tasten, Abstaende und Start-Taste werden beim Schliessen gespeichert.

## Grenzen

- Programme, die als Administrator laufen, nehmen die Eingaben nicht an.
- Viele Online-Spiele verbieten Auto-Klicker, das kann zum Bann fuehren. Nur
  dort nutzen, wo es erlaubt ist.

## Selbst bauen

```powershell
.\build.ps1             # dist\Klicker.exe, nur mit Bordmitteln von Windows
.\build.ps1 -Installer  # zusaetzlich der Installer, braucht Inno Setup 6
```

## Wo was steht

| Datei | Inhalt |
|-------|--------|
| `src/` | Programm, Selbsttest und Icon |
| `installer/` | Installer (Inno Setup) |
| `tests/` | Pruefungen, laufen bei jedem Pull Request |
| `RULES.md` | Verbindliche Regeln |
| `docs/` | Doku, Einstieg `docs/README.md` |

Aufgaben und Aufwand stehen in den Issues.

## Lizenz

Alle Rechte vorbehalten, siehe [`LICENSE`](LICENSE).
