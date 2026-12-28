# Klicker - Dokumentation

Letzte Aktualisierung: 2026-12-28

## Aufbau

| Teil in `src/` | Aufgabe |
|----------------|---------|
| `Aktion` | Was gedrueckt wird und in welchem Abstand |
| `Eingabe` | Sendet Tasten und Klicks ueber `SendInput` |
| `Motor` | Ein Faden pro Aktion, sperrt das eigene Fenster |
| `Einstellungen` | Speichert und laedt die Aktionen als JSON |
| `Fenster.cs`, `FensterSpass.cs` | Hauptfenster: verbindet Motor und Statistik mit der Anzeige; Klicktest |
| `Spass.cs` | Statistik, Erfolge, Raenge, Klaenge, Muster |
| `anzeige/` | Aussehen in WPF ohne Klicker-Logik; `Stil.cs` waehlt das Theme, `Retro.cs` zeichnet den XP-Stil, `EisSeiten.cs` ordnet die Seiten an |
| `Norbert.cs`, `Hilfe.cs` | Maskottchen, Texte der Fragezeichen und der Anleitung |
| `Programm` | Einstieg, laesst nur einen Klicker gleichzeitig zu |
| `Selbsttest` | `Klicker.exe --selbsttest [Datei]`, sendet nur an sich selbst |

## Neue Fassung herausgeben

1. `VERSION` erhoehen, Changelog ergaenzen, Pull Request mergen.
2. Artefakt `klicker` des Laufs auf `main` laden und als Release `v<Version>`
   mit SHA256-Pruefsummen einstellen.

Weiter: `ROADMAP.md`, `FEATURES.md`, `BUGS.md`, `VERIFIKATION.md`,
`CHANGELOG.md`.
