# Projektregeln Klicker

## 1. Oberste Regel

- Kein Netzwerk, kein Autostart, keine Administratorrechte. Das Programm
  schreibt nur in `%APPDATA%\Klicker` (Einstellungen, Statistik, Erfolge); nur der Installer legt
  den ueblichen Eintrag fuer die Deinstallation an.
- Der Klicker laeuft nur, wenn ich ihn mit Start-Taste oder Startknopf einschalte, und
  klickt nie in sein eigenes Fenster.
- Keine Umgehung von Anti-Cheat und keine Tarnung.

## 2. Code

- C# 5, baut mit dem Compiler aus Windows (`build.ps1`), keine fremden
  Bibliotheken.
- Nur ASCII (ae/oe/ue/ss), keine Emojis, kein Em-Dash.
- Eine gedrueckte Taste wird immer wieder losgelassen.

## 3. Datenschutz und Hygiene

- Keine Namen, E-Mail-Adressen, Benutzerpfade oder Zugangsdaten im
  Repository, auch nicht in Issues und Screenshots.

## 4. Doku

- Deutsch, Ich-Form. Jede Aenderung steht in `docs/CHANGELOG.md`
  (Zeitstempel `JJJJ-MM-TT HH:MM`), jeder Test in `docs/VERIFIKATION.md`.

## 5. Arbeitsplanung mit GitHub-Issues

- Ebenen als Sub-Issues: `epic`, `feature`, `user-story`, `work-item`; `bug`
  haengt am betroffenen Feature.
- Stories, Work Items und Bugs tragen einen Meilenstein.
- Ein Pull Request nennt jedes erledigte Issue mit `Closes #<Nr>`.

## 6. Definition of Done

- [ ] GitHub Actions ist gruen (Bauen, Selbsttest, Installer)
- [ ] Bei neuer Fassung: `VERSION` erhoeht
- [ ] Doku und Changelog aktualisiert
- [ ] Keine persoenlichen Daten im Commit
