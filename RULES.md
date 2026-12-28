# Projektregeln Klicker

## 1. Oberste Regel

- Kein Netzwerk, kein Autostart, keine Registry, keine Administratorrechte.
- Der Klicker laeuft nur, wenn ich ihn mit der Start-Taste einschalte, und
  klickt nie in sein eigenes Fenster.
- Keine Umgehung von Anti-Cheat und keine Tarnung.

## 2. Code

- Eine Datei, Windows PowerShell 5.1, keine fremden Bibliotheken.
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

- [ ] `-SelfTest` meldet BESTANDEN
- [ ] Doku und Changelog aktualisiert
- [ ] Keine persoenlichen Daten im Commit
