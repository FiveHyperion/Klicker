// Fragezeichen-Knoepfe, Erklaerkarten und die Anleitung in drei Schritten.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public class HilfeSeite {
    public readonly string Titel, Text;
    public readonly Laune Laune;
    public HilfeSeite(string titel, string text, Laune laune) { Titel = titel; Text = text; Laune = laune; }
}

public static class HilfeTexte {
    public static readonly HilfeSeite Diagramm = new HilfeSeite("Das Wellen-Diagramm",
        "Zeigt live, wie oft pro Sekunde der Klicker in den letzten 30 Sekunden ausgel\u00f6st hat.\n\nLinks steht das aktuelle Tempo, rechts der h\u00f6chste Wert in diesem Lauf. Gez\u00e4hlt wird, was gesendet wurde.", Laune.Bereit);
    public static readonly HilfeSeite Aktionen = new HilfeSeite("Was wird geklickt?",
        "In der Liste steht alles, was gleichzeitig ausgel\u00f6st wird.\n\nW\u00e4hle unten Taste oder Maus und das Tempo, dann \"Hinzuf\u00fcgen\". Zum \u00c4ndern den Eintrag anklicken, Werte einstellen und \"\u00c4ndern\" dr\u00fccken.\n\nGem\u00fctlich, Schnell und Turbo stellen das Tempo mit einem Klick ein.", Laune.Klickt);
    public static readonly HilfeSeite Muster = new HilfeSeite("Tempo-Muster",
        "Konstant: immer gleich schnell.\nWelle: wird sanft schneller und langsamer.\nTurbo-Rampe: startet langsam und zieht an.\nHerzschlag: zwei kurze Schl\u00e4ge, dann Pause.\n\nDas Muster siehst du sch\u00f6n im Diagramm.", Laune.Jubelt);
    public static readonly HilfeSeite Stopp = new HilfeSeite("Auto-Stopp",
        "H\u00f6rt von selbst auf: nach einer Anzahl Klicks oder nach Minuten.\n\nBei mehreren Aktionen z\u00e4hlen alle zusammen. Mit der Start-Taste kannst du trotzdem jederzeit selbst stoppen.", Laune.Schlaeft);
    public static readonly HilfeSeite Klicktest = new HilfeSeite("Klicktest",
        "Wie schnell bist du selbst? Klick 5 Sekunden lang so schnell du kannst auf den Knopf.\n\nDie Balken zeigen dich im Rennen gegen den Klicker mit deinem eingestellten Tempo. Dein Rekord wird gespeichert.", Laune.Schwitzt);
    public static readonly HilfeSeite Erfolge = new HilfeSeite("R\u00e4nge und Erfolge",
        "Jeder Klick des Klickers z\u00e4hlt f\u00fcr deinen Rang. Erfolge gibt es f\u00fcr besondere Momente.\n\nKlick einen Erfolg an, um zu sehen, wie du ihn bekommst. Alles bleibt nur auf deinem PC.", Laune.Jubelt);

    public static List<HilfeSeite> Anleitung(string taste) {
        return new List<HilfeSeite> {
            new HilfeSeite("Hallo, ich bin Norbert!", "Ich zeige dir in drei Schritten, wie der Klicker funktioniert.\n\n1. W\u00e4hle, was geklickt werden soll. Am Anfang ist es die linke Maustaste, 10-mal pro Sekunde.", Laune.Bereit),
            new HilfeSeite("Schritt 2: Starten", "Wechsle in dein Spiel oder Programm und dr\u00fccke " + taste + ". Schon geht es los.\n\nMit dem gro\u00dfen Startknopf hast du 3 Sekunden Zeit, um hin\u00fcberzuwechseln.", Laune.Klickt),
            new HilfeSeite("Schritt 3: Stoppen", taste + " noch einmal dr\u00fccken, fertig.\n\nIm Klicker selbst wird nie geklickt, da mache ich Pause. Mehr erf\u00e4hrst du \u00fcber die kleinen Fragezeichen.\n\nViele Online-Spiele verbieten Auto-Klicker. Nutze ihn nur, wo es erlaubt ist.", Laune.Jubelt)
        };
    }
}

// Liegt als Karte im Fenster selbst, damit kein zweites Fenster stoert.
public class HilfeKarte : Karte, IMessageFilter {
    readonly Beschriftung titel = new Beschriftung(), text = new Beschriftung(), zaehler = new Beschriftung();
    readonly NorbertBild bild = new NorbertBild();
    readonly RundKnopf weiter = new RundKnopf(), zurueck = new RundKnopf();
    List<HilfeSeite> seiten = new List<HilfeSeite>();
    int nr;
    Control vorher;
    public bool MitNorbert = true;
    public event EventHandler Geschlossen;

    int P(double w) { return Masse.Px(this, w); }
    public HilfeKarte() {
        Visible = false; Betont = true;
        titel.Font = Masse.Schrift(this, 12f, true);
        text.Font = Masse.Schrift(this, 9.5f, false);
        zaehler.Art = Textart.Leise; zaehler.TextAlign = ContentAlignment.MiddleLeft;
        weiter.Flach = zurueck.Flach = true; zurueck.Text = "Zur\u00fcck";
        weiter.Click += delegate { if (nr + 1 < seiten.Count) { nr++; Zeige(); } else Schliesse(); };
        zurueck.Click += delegate { if (nr > 0) { nr--; Zeige(); } };
        Controls.AddRange(new Control[] { titel, text, bild, zaehler, zurueck, weiter });
    }
    // unter: Knopf, an dem die Karte erscheint; null heisst Mitte
    public void Oeffne(List<HilfeSeite> neu, Control unter) {
        if (!Visible) vorher = FindForm().ActiveControl;
        seiten = neu; nr = 0;
        Zeige();
        int y = (Parent.ClientSize.Height - Height) / 2;
        if (unter != null) {
            Point p = Parent.PointToClient(unter.PointToScreen(Point.Empty));
            y = p.Y + unter.Height + P(6);
            if (y + Height > Parent.ClientSize.Height - P(8)) y = Math.Max(P(8), p.Y - Height - P(6));
        }
        Location = new Point((Parent.ClientSize.Width - Width) / 2, y);
        if (!Visible) Application.AddMessageFilter(this);
        Visible = true;
        BringToFront();
        weiter.Focus();
    }
    void Zeige() {
        HilfeSeite s = seiten[nr];
        int breite = P(372), rand = P(18), links = MitNorbert ? rand + P(74) : rand, textbreite = breite - links - rand;
        titel.Text = s.Titel; text.Text = s.Text;
        titel.SetBounds(links, P(14), textbreite, P(28));
        int hoehe = text.GetPreferredSize(new Size(textbreite, 0)).Height + P(6);
        hoehe = Math.Max(hoehe, P(60));
        text.SetBounds(links, P(46), textbreite, hoehe);
        bild.Visible = MitNorbert; bild.Laune = s.Laune;
        bild.SetBounds(rand - P(4), P(18), P(68), P(72));
        int y = P(46) + hoehe + P(8);
        zaehler.Text = seiten.Count > 1 ? (nr + 1) + " von " + seiten.Count : "";
        zaehler.SetBounds(rand, y, P(70), P(32));
        zurueck.Visible = nr > 0;
        zurueck.SetBounds(breite - rand - P(216), y, P(100), P(32));
        weiter.Text = nr + 1 < seiten.Count ? "Weiter" : "Alles klar";
        weiter.SetBounds(breite - rand - P(108), y, P(108), P(32));
        Size = new Size(breite, y + P(46));
        using (GraphicsPath p = Masse.Rund(new RectangleF(0, 0, Width, Height), P(12))) {
            Region alt = Region; Region = new Region(p); if (alt != null) alt.Dispose();
        }
        AccessibleName = s.Titel; AccessibleDescription = s.Text;
    }
    public void Schliesse() {
        if (!Visible) return;
        Application.RemoveMessageFilter(this);
        Visible = false;
        if (vorher != null && vorher.CanFocus) vorher.Focus();
        if (Geschlossen != null) Geschlossen(this, EventArgs.Empty);
    }
    // Ein Klick daneben schliesst nur die Karte und loest sonst nichts aus.
    public bool PreFilterMessage(ref Message m) {
        if (m.Msg != 0x0201 && m.Msg != 0x00A1) return false;
        Control c = Control.FromChildHandle(m.HWnd);
        if (c == null || c == this || Contains(c) || c.FindForm() != FindForm() || m.Msg == 0x00A1) return false;
        Schliesse();
        return true;
    }
    protected override void Dispose(bool alles) { if (alles) Application.RemoveMessageFilter(this); base.Dispose(alles); }
}
