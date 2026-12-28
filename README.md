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

![Klicken, Spass und Hilfe](docs/bilder/klicker.png)

Beim ersten Start erklaert Norbert, die Robbe im Hoodie, alles in drei
Schritten. Danach helfen die kleinen Fragezeichen.

1. Voreingestellt ist die linke Maustaste, 10-mal pro Sekunde. Unten laesst
   sich jede Taste oder Maustaste mit eigenem Tempo hinzufuegen oder aendern.
2. Ins Zielprogramm wechseln, F6 startet und stoppt (F6 bis F10 waehlbar). Der
   Startknopf wartet 3 Sekunden, damit Zeit zum Wechseln bleibt.
3. Auf Wunsch: Tempo-Muster (Welle, Turbo-Rampe, Herzschlag) und Auto-Stopp nach
   Klicks oder Minuten.

Auf der Seite "Spass" gibt es Raenge, 18 Erfolge, einen Klicktest und die
Klicks der letzten sieben Tage. Farben, Klaenge und Norbert stehen unter
"Optionen". Alles wird nur auf dem eigenen PC gespeichert.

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
