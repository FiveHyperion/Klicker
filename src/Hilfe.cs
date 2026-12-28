// Texte der Fragezeichen und der Anleitung in drei Schritten.
using System.Collections.Generic;
using Eis;

public static class HilfeTexte {
    // Schluessel: Thema des Fragezeichens
    static readonly Dictionary<string, HilfeSeite> alle = new Dictionary<string, HilfeSeite>();
    static HilfeTexte() {
        Neu("Das Wellen-Diagramm", "Zeigt live, wie oft pro Sekunde der Klicker in den letzten 30 Sekunden ausgel\u00f6st hat.\n\nLinks steht das aktuelle Tempo, darunter der h\u00f6chste Wert in diesem Lauf. Gez\u00e4hlt wird, was gesendet wurde.", Laune.Bereit);
        Neu("Was wird geklickt?", "In der Liste steht alles, was gleichzeitig ausgel\u00f6st wird.\n\nW\u00e4hle Taste oder Maus und das Tempo, dann \"Hinzuf\u00fcgen\". F\u00fcr eine andere Taste das Tastenfeld anklicken und sie dr\u00fccken.\n\nZum \u00c4ndern den Eintrag anklicken, Werte einstellen und \"\u00c4ndern\" dr\u00fccken.", Laune.Klickt);
        Neu("Tempo-Muster", "Konstant: immer gleich schnell.\nWelle: wird sanft schneller und langsamer.\nTurbo-Rampe: startet langsam und zieht an.\nHerzschlag: zwei kurze Schl\u00e4ge, dann Pause.\n\nDas Muster siehst du sch\u00f6n im Diagramm.", Laune.Jubelt);
        Neu("Auto-Stopp", "H\u00f6rt von selbst auf: nach einer Anzahl Klicks oder nach Minuten.\n\nBei mehreren Aktionen z\u00e4hlen alle zusammen. Mit der Start-Taste kannst du trotzdem jederzeit selbst stoppen.", Laune.Schlaeft);
        Neu("Klicktest", "Wie schnell bist du selbst? Klick 5 Sekunden lang so schnell du kannst auf das Feld.\n\nDie Balken zeigen dich im Rennen gegen den Klicker mit deinem eingestellten Tempo. Dein Rekord wird gespeichert.", Laune.Schwitzt);
        Neu("R\u00e4nge und Erfolge", "Jeder Klick des Klickers z\u00e4hlt f\u00fcr deinen Rang. Erfolge gibt es f\u00fcr besondere Momente.\n\nKlick einen Erfolg an, um zu sehen, wie du ihn bekommst. Alles bleibt nur auf deinem PC.", Laune.Jubelt);
    }
    static void Neu(string titel, string text, Laune laune) { alle[titel] = new HilfeSeite(titel, text, laune); }
    public static List<HilfeSeite> Fuer(string thema, string taste, bool norbert) {
        HilfeSeite s;
        return alle.TryGetValue(thema, out s) ? new List<HilfeSeite> { s } : Anleitung(taste, norbert);
    }
    public static List<HilfeSeite> Anleitung(string taste, bool norbert) {
        return new List<HilfeSeite> {
            new HilfeSeite(norbert ? "Hallo, ich bin Norbert!" : "Willkommen!", (norbert ? "Ich zeige dir in drei Schritten, wie der Klicker funktioniert." : "In drei Schritten zum ersten Klick.") + "\n\n1. W\u00e4hle, was geklickt werden soll. Am Anfang ist es die linke Maustaste, 10-mal pro Sekunde.", Laune.Bereit),
            new HilfeSeite("Schritt 2: Starten", "Wechsle in dein Spiel oder Programm und dr\u00fccke " + taste + ". Schon geht es los.\n\nMit dem gro\u00dfen Startknopf hast du 3 Sekunden Zeit, um hin\u00fcberzuwechseln.", Laune.Klickt),
            new HilfeSeite("Schritt 3: Stoppen", taste + " noch einmal dr\u00fccken, fertig.\n\nIm Klicker selbst wird nie geklickt, da macht er Pause. Mehr erf\u00e4hrst du \u00fcber die kleinen Fragezeichen.\n\nViele Online-Spiele verbieten Auto-Klicker. Nutze ihn nur, wo es erlaubt ist.", Laune.Jubelt)
        };
    }
}
