# Klicker

Kleiner Auto-Klicker fuer Windows: Maustasten und beliebige Tasten in
einstellbarem Abstand, auch mehrere gleichzeitig. Eine einzige lesbare Datei,
offline, ohne Installation.

## Starten

```powershell
powershell -STA -ExecutionPolicy Bypass -File .\Start-Klicker.ps1
```

1. Taste oder Maustaste waehlen (voreingestellt: W).
2. Abstand in Millisekunden einstellen (100 = 10-mal pro Sekunde, Minimum 10).
3. "Hinzufuegen", bei Bedarf wiederholen.
4. Ins Zielprogramm wechseln, F6 startet und stoppt (F6 bis F10 waehlbar).

## Grenzen

- Programme, die als Administrator laufen, nehmen die Eingaben nicht an.
- Einstellungen werden noch nicht gespeichert (F-002).
- Viele Online-Spiele verbieten Auto-Klicker, das kann zum Bann fuehren. Nur
  dort nutzen, wo es erlaubt ist.

## Wo was steht

| Datei | Inhalt |
|-------|--------|
| `Start-Klicker.ps1` | Das ganze Programm |
| `RULES.md` | Verbindliche Regeln |
| `docs/` | Doku, Einstieg `docs/README.md` |

Aufgaben und Aufwand stehen in den Issues.

## Lizenz

Alle Rechte vorbehalten, siehe [`LICENSE`](LICENSE).
