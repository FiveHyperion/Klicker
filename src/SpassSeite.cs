// Seite "Spass": Rang, Klicktest, letzte sieben Tage und Erfolge.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

// Waagerechter Balken, Anteil 0 bis 1
public class Balken : Control {
    double anteil;
    public bool Zweitfarbe;
    public Balken() {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        Farben.Geaendert += Neu;
    }
    void Neu(object o, EventArgs e) { Invalidate(); }
    public double Anteil {
        get { return anteil; }
        set { double w = Math.Max(0, Math.Min(1, value)); if (w == anteil) return; anteil = w; Invalidate(); }
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(Masse.Hinten(this));
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
        Masse.Flaeche(e.Graphics, r, r.Height / 2, Farben.Eingabe, Farben.Rand, 1);
        if (anteil <= 0) return;
        r.Width = Math.Max(r.Height, (float)(r.Width * anteil));
        Color c = Zweitfarbe ? Farben.Stopp : Farben.Akzent;
        Masse.Flaeche(e.Graphics, r, r.Height / 2, c, c, 1);
    }
    protected override void Dispose(bool alles) { if (alles) Farben.Geaendert -= Neu; base.Dispose(alles); }
}

public class WochenDiagramm : Control {
    TagesWert[] tage = new TagesWert[0];
    static readonly string[] namen = { "So", "Mo", "Di", "Mi", "Do", "Fr", "Sa" };
    public WochenDiagramm() {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleName = "Klicks der letzten sieben Tage"; AccessibleRole = AccessibleRole.Chart;
        Farben.Geaendert += Neu;
    }
    void Neu(object o, EventArgs e) { Invalidate(); }
    public TagesWert[] Tage { set { tage = value; Invalidate(); } }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        g.Clear(Masse.Hinten(this));
        if (tage.Length == 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        long max = 1;
        foreach (TagesWert t in tage) max = Math.Max(max, t.Klicks);
        int zeile = Masse.Px(this, 16), hoch = Height - 2 * zeile - Masse.Px(this, 4);
        float feld = Width / (float)tage.Length, breit = feld * 0.56f;
        const TextFormatFlags mitte = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
        Font klein = Masse.Schrift(this, 8f, false);
        for (int i = 0; i < tage.Length; i++) {
            bool heute = i == tage.Length - 1;
            float h = Math.Max(Masse.Px(this, 3), (float)(hoch * (tage[i].Klicks / (double)max))), x = i * feld + (feld - breit) / 2;
            Color c = tage[i].Klicks == 0 ? Farben.Rand : heute ? Farben.Akzent : Farben.Misch(Farben.Karte, Farben.Akzent, 0.55);
            Masse.Flaeche(g, new RectangleF(x, zeile + hoch - h, breit, h), Math.Min(h / 2, Masse.Px(this, 4)), c, c, 1);
            Rectangle spalte = new Rectangle((int)(i * feld), 0, (int)feld, zeile);
            if (tage[i].Klicks > 0) { spalte.Y = (int)(hoch - h); TextRenderer.DrawText(g, SpassSeite.Kurz(tage[i].Klicks), klein, spalte, Farben.Text, mitte); }
            spalte.Y = Height - zeile;
            TextRenderer.DrawText(g, heute ? "heute" : namen[(int)tage[i].Tag.DayOfWeek], klein, spalte, heute ? Farben.Text : Farben.TextLeise, mitte);
        }
    }
    protected override void Dispose(bool alles) { if (alles) Farben.Geaendert -= Neu; base.Dispose(alles); }
}

public class SpassSeite : Panel {
    public static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");
    public const int TestSekunden = 5;
    readonly Beschriftung rang = new Beschriftung(), rangText = new Beschriftung(), test = new Beschriftung(), summe = new Beschriftung(), wie = new Beschriftung();
    readonly Balken rangBalken = new Balken(), du = new Balken(), er = new Balken();
    readonly RundKnopf testKnopf = new RundKnopf();
    readonly WochenDiagramm woche = new WochenDiagramm();
    readonly DunkleListe erfolgsListe = new DunkleListe();
    readonly Karte erfolgsKarte;
    readonly Timer takt = new Timer();
    readonly Stopwatch uhr = new Stopwatch();
    readonly Statistik statistik;
    readonly Erfolge erfolge;
    int klicks;
    bool sperre;
    public int Rekord;
    public Func<double> TempoKlicker;       // eingestellte Klicks pro Sekunde
    public event EventHandler NeuerRekord;

    public static string Zahl(long n) { return n.ToString("N0", Deutsch); }
    public static string Kurz(long n) {
        if (n < 10000) return Zahl(n);
        return n < 1000000 ? (n / 1000) + "k" : (n / 1000000.0).ToString("0.#", Deutsch) + "M";
    }

    int P(double w) { return Masse.Px(this, w); }
    void Setze(Control eltern, Control c, double x, double y, double b, double h) { c.SetBounds(P(x), P(y), P(b), P(h)); eltern.Controls.Add(c); }

    public SpassSeite(Statistik s, Erfolge e, Func<HilfeSeite, RundKnopf> fragezeichen) {
        statistik = s; erfolge = e;
        Font = Masse.Schrift(this, 9.5f, false);
        Karte k1 = new Karte(); Setze(this, k1, 16, 0, 388, 88);
        rang.Font = Masse.Schrift(this, 13f, true); rang.TextAlign = ContentAlignment.MiddleLeft;
        Setze(k1, rang, 12, 8, 320, 28); Setze(k1, fragezeichen(HilfeTexte.Erfolge), 348, 10, 28, 28);
        rangText.Art = Textart.Leise; rangText.TextAlign = ContentAlignment.MiddleLeft;
        Setze(k1, rangBalken, 14, 43, 360, 12); Setze(k1, rangText, 12, 60, 364, 22);

        Karte k2 = new Karte(); k2.Titel = "Klicktest"; Setze(this, k2, 16, 96, 388, 172);
        Setze(k2, fragezeichen(HilfeTexte.Klicktest), 348, 9, 28, 28);
        testKnopf.Text = "Klick mich!"; testKnopf.Puls = false; testKnopf.Effekt = true;
        testKnopf.MouseDown += delegate(object o, MouseEventArgs m) { if (m.Button == MouseButtons.Left) Testklick(); };
        Setze(k2, testKnopf, 6, 40, 376, 66);
        Beschriftung a = new Beschriftung(), b = new Beschriftung();
        a.Text = "Du"; b.Text = "Klicker"; a.Art = b.Art = Textart.Leise;
        Setze(k2, a, 12, 108, 60, 18); Setze(k2, du, 74, 111, 300, 11);
        Setze(k2, b, 12, 126, 60, 18); Setze(k2, er, 74, 129, 300, 11); er.Zweitfarbe = true;
        test.TextAlign = ContentAlignment.MiddleLeft; Setze(k2, test, 12, 145, 364, 22);

        Karte k3 = new Karte(); k3.Titel = "Letzte 7 Tage"; Setze(this, k3, 16, 276, 388, 142);
        Setze(k3, woche, 12, 40, 364, 74);
        summe.Art = Textart.Leise; summe.TextAlign = ContentAlignment.MiddleCenter; Setze(k3, summe, 10, 116, 368, 22);

        erfolgsKarte = new Karte(); Setze(this, erfolgsKarte, 16, 426, 388, 204);
        erfolgsListe.Links = delegate(object o) { return ((Erfolg)o).Name; };
        erfolgsListe.Rechts = delegate(object o) {
            Erfolg f = (Erfolg)o;
            return f.Freigeschaltet.HasValue ? "geschafft " + f.Freigeschaltet.Value.ToString("d.M.yy", Deutsch) : (int)(f.Fortschritt * 100) + " %";
        };
        erfolgsListe.SelectedIndexChanged += delegate { Beschreibe(); };
        Setze(erfolgsKarte, erfolgsListe, 6, 44, 376, 128);
        wie.Art = Textart.Akzent; wie.TextAlign = ContentAlignment.MiddleCenter; Setze(erfolgsKarte, wie, 8, 175, 372, 24);
        foreach (Erfolg f in erfolge.Alle) erfolgsListe.Items.Add(f);

        takt.Interval = 50; takt.Tick += delegate { Testtakt(); };
    }
    void Beschreibe() {
        Erfolg f = erfolgsListe.SelectedItem as Erfolg;
        wie.Text = f == null ? "Klick einen Erfolg an, um mehr zu sehen." : f.Beschreibung;
    }
    // Nur aufrufen, solange die Seite zu sehen ist.
    public void Aktualisiere(DateTime jetzt) {
        Rang r = Rang.Fuer(statistik.KlicksGesamt);
        rang.Text = r.Titel; rangBalken.Anteil = r.Fortschritt;
        rangText.Text = Zahl(statistik.KlicksGesamt) + " Klicks" + (r.Naechster < 0 ? ", h\u00f6chster Rang!" : ", ab " + Zahl(r.Naechster) + ": " + r.NaechsterTitel);
        woche.Tage = statistik.LetzteSiebenTage(jetzt);
        summe.Text = "Heute " + Zahl(statistik.KlicksAm(jetzt.Date)) + "   |   L\u00e4ufe " + Zahl(statistik.Laeufe) + "   |   Bestes Tempo " + statistik.BesteProSekunde.ToString("0.#", Deutsch) + "/s";
        erfolgsKarte.Titel = "Erfolge: " + erfolge.AnzahlFrei + " von " + erfolgsListe.Items.Count;
        erfolgsListe.Invalidate();
        Beschreibe();
        if (!uhr.IsRunning && !sperre && klicks == 0) test.Text = Rekord > 0 ? "Dein Rekord: " + Rekord + " Klicks, " + ProSekunde(Rekord) + " pro Sekunde" : "Der erste Klick startet die Zeit.";
    }
    static string ProSekunde(int n) { return (n / (double)TestSekunden).ToString("0.0", Deutsch); }
    internal void Testklick() {
        if (sperre) return;
        if (!uhr.IsRunning) { klicks = 0; uhr.Restart(); takt.Start(); }
        klicks++;
        testKnopf.Text = klicks.ToString();
    }
    void Testtakt() {
        double t = uhr.Elapsed.TotalSeconds;
        if (sperre) {       // kurz warten, damit Nachklicks keinen neuen Test starten
            if (t >= TestSekunden + 1.5) { sperre = false; uhr.Reset(); takt.Stop(); testKnopf.Enabled = true; testKnopf.Text = "Nochmal!"; }
            return;
        }
        double tempo = TempoKlicker == null ? 0 : TempoKlicker(), klicker = tempo * Math.Min(t, TestSekunden), ziel = Math.Max(Math.Max(tempo * TestSekunden, klicks), 40);
        du.Anteil = klicks / ziel; er.Anteil = klicker / ziel;
        if (t < TestSekunden) { test.Text = "Noch " + (TestSekunden - t).ToString("0.0", Deutsch) + " Sekunden"; return; }
        sperre = true; testKnopf.Enabled = false;
        bool rekord = klicks > Rekord;
        test.Text = (rekord ? "Neuer Rekord: " : "Geschafft: ") + klicks + " Klicks, " + ProSekunde(klicks) + " pro Sekunde" + (klicks > klicker ? ". Klicker besiegt!" : "");
        if (rekord) { Rekord = klicks; if (NeuerRekord != null) NeuerRekord(this, EventArgs.Empty); }
    }
    protected override void Dispose(bool alles) { if (alles) takt.Dispose(); base.Dispose(alles); }
}
