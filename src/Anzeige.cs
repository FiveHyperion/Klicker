// Anzeige: selbst gezeichnete, dunkle Bedienelemente fuer Klicker.
// Alle Masse sind Werte bei 96 dpi und werden ueber Masse.Px umgerechnet.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Ein Satz Farben. Texte haben auf ihren Flaechen mindestens 4,5:1 Kontrast.
public sealed class Thema {
    public string Name;
    public Color Grund, Karte, Rand, Eingabe, Text, TextLeise;
    public Color Akzent, Akzent2, AufAkzent, Stopp, AufStopp;
}

public static class Farben {
    static readonly Thema[] themen = {
        new Thema { Name = "Neon", Grund = H(0x0E1220), Karte = H(0x171D30), Rand = H(0x2B3552), Eingabe = H(0x212A44),
            Text = H(0xEEF2FF), TextLeise = H(0xAAB6D4), Akzent = H(0x38D6F5), Akzent2 = H(0x8F82FF),
            AufAkzent = H(0x06131A), Stopp = H(0xFF7382), AufStopp = H(0x22050A) },
        new Thema { Name = "Lava", Grund = H(0x140F12), Karte = H(0x21181C), Rand = H(0x432F36), Eingabe = H(0x30232A),
            Text = H(0xFFF3EE), TextLeise = H(0xC4ABA8), Akzent = H(0xFFB03A), Akzent2 = H(0xFF6A8E),
            AufAkzent = H(0x1E0A08), Stopp = H(0xFF7382), AufStopp = H(0x22050A) },
        new Thema { Name = "Minze", Grund = H(0x0B1412), Karte = H(0x13201D), Rand = H(0x273E38), Eingabe = H(0x1B2E29),
            Text = H(0xECFBF5), TextLeise = H(0xA2C2B7), Akzent = H(0x4BE3A4), Akzent2 = H(0x3DB9F2),
            AufAkzent = H(0x04140E), Stopp = H(0xFF7382), AufStopp = H(0x22050A) }
    };
    static int index;

    // Meldet einen Themenwechsel. Statisch: wer sich anmeldet, muss sich in Dispose abmelden.
    public static event EventHandler Geaendert;

    public static int Anzahl { get { return themen.Length; } }
    public static int Index { get { return index; } }
    public static Thema Aktuell { get { return themen[index]; } }
    public static Color Grund { get { return Aktuell.Grund; } }
    public static Color Karte { get { return Aktuell.Karte; } }
    public static Color Rand { get { return Aktuell.Rand; } }
    public static Color Eingabe { get { return Aktuell.Eingabe; } }
    public static Color Text { get { return Aktuell.Text; } }
    public static Color TextLeise { get { return Aktuell.TextLeise; } }
    public static Color Akzent { get { return Aktuell.Akzent; } }
    public static Color Akzent2 { get { return Aktuell.Akzent2; } }
    public static Color AufAkzent { get { return Aktuell.AufAkzent; } }
    public static Color Stopp { get { return Aktuell.Stopp; } }
    public static Color Stopp2 { get { return Color.FromArgb(255, 160, 110); } }
    public static Color AufStopp { get { return Aktuell.AufStopp; } }
    public static Color Auswahl { get { return Misch(Eingabe, Akzent, 0.18); } }

    // Ungueltige Werte (etwa aus einer alten Datei) fallen auf das erste Thema zurueck.
    public static void Setze(int neu) {
        if (neu < 0 || neu >= themen.Length) neu = 0;
        if (neu == index) return;
        index = neu;
        EventHandler h = Geaendert;
        if (h != null) h(null, EventArgs.Empty);
    }
    public static void Naechstes() { Setze((index + 1) % themen.Length); }
    public static string NameVon(int i) { return themen[i].Name; }

    // Grundfarben und dunkle Titelleiste fuer ein Fenster; nach jedem Themenwechsel erneut aufrufen.
    public static void Anwenden(Form f) {
        f.BackColor = Grund;
        f.ForeColor = Text;
        if (!f.IsHandleCreated) return;
        try {
            int an = 1;
            DwmSetWindowAttribute(f.Handle, 20, ref an, 4);
        } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
    }
    public static Color Misch(Color a, Color b, double anteil) {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * anteil), (int)(a.G + (b.G - a.G) * anteil), (int)(a.B + (b.B - a.B) * anteil));
    }
    static Color H(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int was, ref int wert, int groesse);
}

public static class Masse {
    // Nur fuer Probebilder: erzwingt eine Aufloesung. 0 = die des Elements.
    internal static int FesteDpi = 0;
    // Wenige feste Groessen; die Schriften leben bis zum Programmende und werden geteilt.
    static readonly Dictionary<string, Font> schriften = new Dictionary<string, Font>();

    public static int Dpi(Control c) { return FesteDpi > 0 ? FesteDpi : systemDpi; }
    static readonly int systemDpi = LiesDpi();
    static int LiesDpi() { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return (int)Math.Round(g.DpiX); }
    public static int Px(Control c, double bei96) { return (int)Math.Round(bei96 * Dpi(c) / 96.0); }
    // Schrift in Pixeln, damit Text und Flaechen immer gleich wachsen. Nicht freigeben.
    public static Font Schrift(Control c, float punkt, bool fett) {
        int dpi = Dpi(c);
        string k = punkt.ToString(CultureInfo.InvariantCulture) + (fett ? "f" : "n") + dpi;
        Font f;
        if (!schriften.TryGetValue(k, out f)) {
            f = new Font(fett ? "Segoe UI Semibold" : "Segoe UI", punkt * dpi / 72f, FontStyle.Regular, GraphicsUnit.Pixel);
            schriften[k] = f;
        }
        return f;
    }
    // Der Aufrufer gibt den Pfad frei.
    public static GraphicsPath Rund(RectangleF r, float radius) {
        GraphicsPath p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d < 1) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    // Rand liegt ganz innerhalb von r.
    public static void Flaeche(Graphics g, RectangleF r, float radius, Color innen, Color rand, float breite) {
        SmoothingMode alt = g.SmoothingMode;
        PixelOffsetMode altP = g.PixelOffsetMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        r.Inflate(-breite / 2, -breite / 2);
        using (GraphicsPath p = Rund(r, radius - breite / 2))
        using (SolidBrush b = new SolidBrush(innen))
        using (Pen s = new Pen(rand, breite)) { g.FillPath(b, p); g.DrawPath(s, p); }
        g.SmoothingMode = alt;
        g.PixelOffsetMode = altP;
    }
    public static Color Hinten(Control c) { return c.Parent != null ? c.Parent.BackColor : Farben.Grund; }
}

// Zeitgeber, der nur laeuft, solange das Element sichtbar und das Fenster nicht minimiert ist.
sealed class Bewegung : IDisposable {
    readonly Control ziel;
    readonly Action schritt;
    readonly Timer uhr = new Timer();
    Form fenster;
    int abstand;

    public Bewegung(Control c, Action beiSchritt) {
        ziel = c; schritt = beiSchritt;
        uhr.Tick += delegate { if (Erlaubt()) schritt(); else uhr.Stop(); };
        c.HandleCreated += Umgebung;
        c.HandleDestroyed += Umgebung;
        c.VisibleChanged += Umgebung;
        c.ParentChanged += Umgebung;
    }
    public bool Laeuft { get { return uhr.Enabled; } }
    // Abstand in ms, 0 = keine Bewegung noetig.
    public void Setze(int ms) {
        if (ms == abstand && (ms == 0 || uhr.Enabled)) return;
        abstand = ms;
        Pruefe();
    }
    bool Erlaubt() {
        return ziel.IsHandleCreated && !ziel.IsDisposed && ziel.Visible && (fenster == null || fenster.WindowState != FormWindowState.Minimized);
    }
    void Umgebung(object s, EventArgs e) {
        Form neu = ziel.FindForm();
        if (neu != fenster) {
            if (fenster != null) fenster.Resize -= FensterGroesse;
            fenster = neu;
            if (fenster != null) fenster.Resize += FensterGroesse;
        }
        Pruefe();
    }
    void FensterGroesse(object s, EventArgs e) { Pruefe(); }
    void Pruefe() {
        bool an = abstand > 0 && Erlaubt();
        if (an && uhr.Interval != abstand) uhr.Interval = abstand;
        if (uhr.Enabled != an) uhr.Enabled = an;
    }
    public void Dispose() {
        if (fenster != null) { fenster.Resize -= FensterGroesse; fenster = null; }
        uhr.Dispose();
    }
}

// Wellendiagramm der letzten 30 Sekunden.
// Hinzu nur aufrufen, solange etwas laeuft: ohne neue Werte faellt die Kurve
// auf 0, laeuft aus dem Bild und das Diagramm geht in den Ruhezustand.
public class WellenDiagramm : Control {
    const double Spanne = 30;
    // Werte werden je Fach gemittelt. Ein Fach aendert sich nach dem Schliessen
    // nicht mehr, deshalb zittert die Kurve beim Wandern nicht.
    const double Fach = 0.4;
    // So weit haengt das Bild nach, damit rechts nur geschlossene Faecher gebraucht werden.
    const double Verzug = 2.5 * Fach;
    const int Platz = 128;

    readonly double[] werte = new double[Platz];
    readonly Stopwatch uhr = Stopwatch.StartNew();
    readonly Bewegung bewegung;
    long offen;                 // Nummer des Faches, das gerade gefuellt wird
    long letztesMitDaten = -1;
    double summe, letzterWert, letzteZeit = -10;
    int zahl;
    double aktuell, spitze, skala = 5, ziel = 5, schrittZeit;
    string ruheText = "Bereit";
    internal double FesteZeit = -1;     // nur fuer Probebilder und Messung

    // Zeichenmittel, nur bei neuer Groesse, Aufloesung oder neuem Thema ersetzt
    string mittelFuer = "";
    Pen glanz1, glanz2, glanz3, linie, gitter, ruhe1, ruhe2;
    LinearGradientBrush flaeche, linienFarbe, blende;
    SolidBrush punkt, hof;
    Rectangle feld;
    PointF[] kurve = new PointF[0], gefuellt = new PointF[0];

    public WellenDiagramm() {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        AccessibleRole = AccessibleRole.Chart;
        AccessibleName = "Klicks pro Sekunde";
        bewegung = new Bewegung(this, Schritt);
        bewegung.Setze(66);
        Farben.Geaendert += FarbenNeu;
    }
    protected override Size DefaultSize { get { return new Size(380, 160); } }

    public double Aktuell { get { return aktuell; } }
    public double Spitze { get { return spitze; } }     // seit dem letzten Leeren, Mittel ueber 0,4 s
    [DefaultValue("Bereit")]
    public string RuheText { get { return ruheText; } set { ruheText = value ?? ""; Invalidate(); } }
    public bool InRuhe {
        get { return letztesMitDaten < 0 || (letztesMitDaten + 2) * Fach < Jetzt() - Verzug - Spanne; }
    }

    public void Hinzu(double klicksProSekunde) {
        if (double.IsNaN(klicksProSekunde) || double.IsInfinity(klicksProSekunde) || klicksProSekunde < 0) klicksProSekunde = 0;
        double t = Jetzt();
        Schliesse(t);
        summe += klicksProSekunde; zahl++;
        letzterWert = klicksProSekunde; letzteZeit = t;
        letztesMitDaten = offen;
    }
    public void Leeren() {
        Array.Clear(werte, 0, Platz);
        summe = 0; zahl = 0; letztesMitDaten = -1; letzteZeit = -10;
        aktuell = 0; spitze = 0; skala = 5; ziel = 5;
        Invalidate();
    }

    double Jetzt() { return FesteZeit >= 0 ? FesteZeit : uhr.Elapsed.TotalSeconds; }

    void Schliesse(double t) {
        long jetzt = (long)Math.Floor(t / Fach);
        if (jetzt - offen > Platz) {    // lange unsichtbar: alles ist veraltet
            Array.Clear(werte, 0, Platz);
            summe = 0; zahl = 0; aktuell = 0;
            offen = jetzt;
        }
        while (offen < jetzt) {
            double w;
            if (zahl > 0) w = summe / zahl;
            else w = (offen + 1) * Fach - letzteZeit < 0.8 ? letzterWert : 0;   // kurzes Stocken ist keine Pause
            werte[offen & (Platz - 1)] = w;
            aktuell = w;
            if (w > spitze) spitze = w;
            summe = 0; zahl = 0;
            offen++;
        }
    }
    double Wert(long i) { return i < 0 || i >= offen || i <= offen - Platz ? 0 : werte[i & (Platz - 1)]; }

    void Schritt() {
        Vorruecken();
        // Im Hintergrund (etwa hinter einem Spiel) reicht die halbe Bildrate.
        bewegung.Setze(InRuhe || Form.ActiveForm == null ? 66 : 33);
        Invalidate();
    }
    internal void Vorruecken() {
        double t = Jetzt(), dt = Math.Max(0, Math.Min(1, t - schrittZeit));
        schrittZeit = t;
        Schliesse(t);
        double max = 0;
        long von = Math.Max(0, (long)Math.Floor((t - Verzug - Spanne) / Fach) - 1);
        for (long i = von; i < offen; i++) max = Math.Max(max, Wert(i));
        ziel = Math.Max(4, max * 1.15);
        skala += (ziel - skala) * (1 - Math.Exp(-dt * (ziel > skala ? 6 : 1.5)));
    }

    static double SchoenerSchritt(double roh) {
        double p = Math.Pow(10, Math.Floor(Math.Log10(roh))), r = roh / p;
        return Math.Max(1, (r <= 1 ? 1 : r <= 2 ? 2 : r <= 5 ? 5 : 10) * p);
    }
    static string Zahl(double w) {
        return w.ToString(w < 99.95 ? "0.0" : "0", CultureInfo.GetCultureInfo("de-DE"));
    }

    void Mittel() {
        string k = Width + "x" + Height + "@" + Masse.Dpi(this) + "#" + Farben.Index + "/" + Masse.Hinten(this).ToArgb();
        if (k == mittelFuer) return;
        MittelFreigeben();
        mittelFuer = k;
        int links = Masse.Px(this, 32), oben = Masse.Px(this, 46), unten = Masse.Px(this, 20), rechts = Masse.Px(this, 10);
        feld = new Rectangle(links, oben, Math.Max(8, Width - links - rechts), Math.Max(8, Height - oben - unten));
        float e = Masse.Dpi(this) / 96f;
        Color a = Farben.Akzent, hinten = Masse.Hinten(this);
        glanz1 = Stift(Color.FromArgb(16, a), 11 * e);
        glanz2 = Stift(Color.FromArgb(30, a), 7 * e);
        glanz3 = Stift(Color.FromArgb(60, a), 4 * e);
        Rectangle weit = Rectangle.Inflate(feld, Masse.Px(this, 12), Masse.Px(this, 12));
        linienFarbe = new LinearGradientBrush(weit, Farben.Akzent2, a, LinearGradientMode.Horizontal);
        linie = new Pen(linienFarbe, 2 * e);
        linie.LineJoin = LineJoin.Round;
        gitter = new Pen(Farben.Rand, Math.Max(1, (int)e));
        ruhe1 = Stift(Color.FromArgb(120, Farben.TextLeise), 1.6f * e);
        ruhe2 = Stift(Color.FromArgb(50, Farben.TextLeise), 1.6f * e);
        flaeche = new LinearGradientBrush(new Rectangle(feld.X, feld.Y - 2, feld.Width, feld.Height + 4),
            Color.FromArgb(120, a), Color.FromArgb(6, a), LinearGradientMode.Vertical);
        flaeche.WrapMode = WrapMode.TileFlipXY;
        blende = new LinearGradientBrush(new Rectangle(feld.X - 1, feld.Y, Masse.Px(this, 28) + 1, feld.Height),
            hinten, Color.FromArgb(0, hinten), LinearGradientMode.Horizontal);
        blende.WrapMode = WrapMode.TileFlipXY;
        punkt = new SolidBrush(Farben.Text);
        hof = new SolidBrush(Color.FromArgb(70, a));
        int n = Math.Max(2, feld.Width / Math.Max(2, Masse.Px(this, 2)) + 1);
        kurve = new PointF[n];
        gefuellt = new PointF[n + 2];
    }
    static Pen Stift(Color c, float breite) {
        Pen p = new Pen(c, breite);
        p.LineJoin = LineJoin.Round;
        return p;
    }
    void MittelFreigeben() {
        foreach (IDisposable d in new IDisposable[] { glanz1, glanz2, glanz3, linie, gitter, ruhe1, ruhe2, flaeche, linienFarbe, blende, punkt, hof })
            if (d != null) d.Dispose();
        glanz1 = glanz2 = glanz3 = linie = gitter = ruhe1 = ruhe2 = null;
        flaeche = linienFarbe = blende = null;
        punkt = hof = null;
        mittelFuer = "";
    }

    protected override void OnPaint(PaintEventArgs e) { Male(e.Graphics); base.OnPaint(e); }

    internal void Male(Graphics g) {
        if (Width < 1 || Height < 1) return;
        Mittel();
        g.Clear(Masse.Hinten(this));
        g.PixelOffsetMode = PixelOffsetMode.Half;
        if (InRuhe) MaleRuhe(g); else MaleDaten(g);
        g.SmoothingMode = SmoothingMode.None;
    }

    void Schreibe(Graphics g, string t, Font f, Rectangle r, Color c, TextFormatFlags wie) {
        TextRenderer.DrawText(g, t, f, r, c, wie | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoClipping);
    }

    void MaleRuhe(Graphics g) {
        Font klein = Masse.Schrift(this, 9f, false);
        Schreibe(g, "Klicks pro Sekunde", klein, new Rectangle(0, 0, Width, Masse.Px(this, 20)), Farben.TextLeise, TextFormatFlags.Left);
        double t = Jetzt();
        float e = Masse.Dpi(this) / 96f, mitte = feld.Y + feld.Height * 0.62f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int lage = 0; lage < 2; lage++) {
            for (int i = 0; i < kurve.Length; i++) {
                double x = (double)i / (kurve.Length - 1);
                double huelle = Math.Sin(Math.PI * x);  // an den Raendern flach
                kurve[i] = new PointF((float)(x * Width), mitte + (float)(huelle * 5 * e * Math.Sin(x * (lage == 0 ? 15 : 11) + t * (lage == 0 ? 0.9 : -0.6))));
            }
            g.DrawLines(lage == 0 ? ruhe1 : ruhe2, kurve);
        }
        Schreibe(g, ruheText, Masse.Schrift(this, 11f, true), new Rectangle(0, (int)mitte - Masse.Px(this, 40), Width, Masse.Px(this, 24)),
            Farben.TextLeise, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    void MaleDaten(Graphics g) {
        double rechtsZeit = Jetzt() - Verzug, max = 0;
        int n = kurve.Length;
        for (int i = 0; i < n; i++) {
            double anteil = (double)i / (n - 1);
            double u = (rechtsZeit - Spanne * (1 - anteil)) / Fach - 0.5;     // Stuetzwerte liegen in der Fachmitte
            long k = (long)Math.Floor(u);
            // Kubischer B-Spline: ein gewichtetes Mittel mit Gewichten >= 0. Die Kurve
            // schwingt deshalb nie ueber die Werte hinaus und faellt nie unter 0.
            double s = u - k, s2 = s * s, s3 = s2 * s, q = 1 - s;
            double w = (q * q * q * Wert(k - 1) + (3 * s3 - 6 * s2 + 4) * Wert(k)
                + (-3 * s3 + 3 * s2 + 3 * s + 1) * Wert(k + 1) + s3 * Wert(k + 2)) / 6;
            if (w > max) max = w;
            kurve[i] = new PointF((float)(feld.X + anteil * feld.Width), (float)w);
        }
        if (skala < max * 1.04) skala = max * 1.04;     // die Kurve verlaesst das Feld nie
        for (int i = 0; i < n; i++) {
            kurve[i].Y = (float)(feld.Bottom - kurve[i].Y / skala * feld.Height);
            gefuellt[i] = kurve[i];
        }
        gefuellt[n] = new PointF(kurve[n - 1].X, feld.Bottom);
        gefuellt[n + 1] = new PointF(kurve[0].X, feld.Bottom);

        // Gitter mit wenigen, leisen Beschriftungen
        Font mini = Masse.Schrift(this, 8f, false);
        int zeile = Masse.Px(this, 14);
        double abstand = SchoenerSchritt(ziel / 3);
        for (double w = 0; w <= skala; w += abstand) {
            int y = (int)Math.Round(feld.Bottom - w / skala * feld.Height);
            if (y < feld.Y - 1) break;
            g.DrawLine(gitter, feld.X, y, feld.Right, y);
            Schreibe(g, w.ToString("0", CultureInfo.InvariantCulture), mini, new Rectangle(0, y - zeile / 2, feld.X - Masse.Px(this, 7), zeile),
                Farben.TextLeise, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
        Rectangle fuss = new Rectangle(feld.X, feld.Bottom + Masse.Px(this, 5), feld.Width, zeile);
        Schreibe(g, "vor 30 s", mini, fuss, Farben.TextLeise, TextFormatFlags.Left);
        Schreibe(g, "jetzt", mini, fuss, Farben.TextLeise, TextFormatFlags.Right);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.FillPolygon(flaeche, gefuellt);
        g.DrawLines(glanz1, kurve);
        g.DrawLines(glanz2, kurve);
        g.DrawLines(glanz3, kurve);
        g.DrawLines(linie, kurve);
        g.FillRectangle(blende, feld.X - 1, feld.Y - Masse.Px(this, 8), Masse.Px(this, 28), feld.Height + Masse.Px(this, 7));
        float e = Masse.Dpi(this) / 96f;
        PointF ende = kurve[n - 1];
        g.FillEllipse(hof, ende.X - 7 * e, ende.Y - 7 * e, 14 * e, 14 * e);
        g.FillEllipse(punkt, ende.X - 3 * e, ende.Y - 3 * e, 6 * e, 6 * e);

        // Kopf: aktueller Wert gross, Spitze rechts
        Font gross = Masse.Schrift(this, 20f, true), klein = Masse.Schrift(this, 9f, false);
        int hoch = Masse.Px(this, 34);
        // passend zum Punkt am Ende der Kurve, wechselt nur einmal je Fach
        string jetzt = Zahl(Wert((long)Math.Floor(rechtsZeit / Fach)));
        int breit = TextRenderer.MeasureText(g, jetzt, gross, Size.Empty, TextFormatFlags.NoPadding).Width;
        Schreibe(g, jetzt, gross, new Rectangle(0, 0, breit + Masse.Px(this, 4), hoch), Farben.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        int unten = Masse.Px(this, 27);
        Schreibe(g, "Klicks/s", klein, new Rectangle(breit + Masse.Px(this, 7), 0, Masse.Px(this, 80), unten), Farben.TextLeise, TextFormatFlags.Left | TextFormatFlags.Bottom);
        Schreibe(g, "Spitze " + Zahl(spitze), klein, new Rectangle(Width / 2, 0, Width - Width / 2, unten), Farben.TextLeise, TextFormatFlags.Right | TextFormatFlags.Bottom);
    }

    void FarbenNeu(object s, EventArgs e) { Invalidate(); }
    protected override void Dispose(bool alles) {
        if (alles) { Farben.Geaendert -= FarbenNeu; bewegung.Dispose(); MittelFreigeben(); }
        base.Dispose(alles);
    }
}

// Knopf mit runden Ecken. Gross (Start/Stopp) oder Flach (normale Knoepfe).
public class RundKnopf : Control {
    readonly Bewegung bewegung;
    readonly Stopwatch uhr = Stopwatch.StartNew();
    bool flach, laeuft, puls = true, effekt, ueber, gedrueckt, tasteUnten;
    string zusatz = "";
    double ringStart = -1;
    Point ringOrt;
    internal double FesteZeit = -1;     // nur fuer Probebilder

    public RundKnopf() {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.Opaque | ControlStyles.Selectable, true);
        // Click kommt nur von der linken Taste und der Tastatur, siehe unten.
        SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
        bewegung = new Bewegung(this, Schritt);
        Farben.Geaendert += FarbenNeu;
    }
    protected override Size DefaultSize { get { return new Size(200, 72); } }

    [DefaultValue(false)]
    public bool Flach { get { return flach; } set { flach = value; Neu(); } }
    // Schaltet den grossen Knopf auf die Stopp-Darstellung.
    [DefaultValue(false)]
    public bool Laeuft { get { return laeuft; } set { if (laeuft == value) return; laeuft = value; Neu(); } }
    // Ringe um den Knopf, solange Laeuft gesetzt ist.
    [DefaultValue(true)]
    public bool Puls { get { return puls; } set { puls = value; Neu(); } }
    // Ring an der Klickstelle.
    [DefaultValue(false)]
    public bool Effekt { get { return effekt; } set { effekt = value; Neu(); } }
    // Kleiner Text rechts im grossen Knopf, etwa die Start-Taste.
    [DefaultValue("")]
    public string Zusatz { get { return zusatz; } set { zusatz = value ?? ""; Invalidate(); } }

    public void PerformClick() { if (Enabled && Visible) OnClick(EventArgs.Empty); }

    double Jetzt() { return FesteZeit >= 0 ? FesteZeit : uhr.Elapsed.TotalSeconds; }
    void Neu() { Takt(); Invalidate(); }
    void Takt() {
        bool ring = ringStart >= 0;
        bool pulst = laeuft && puls && !flach && Enabled;
        bewegung.Setze(ring ? 33 : pulst ? (Form.ActiveForm == null ? 100 : 40) : 0);
    }
    void Schritt() {
        if (ringStart >= 0 && Jetzt() - ringStart > 0.5) ringStart = -1;
        Neu();
    }
    void Ring(Point ort) {
        if (!effekt) return;
        ringOrt = ort; ringStart = Jetzt();
        Neu();
    }

    protected override void OnMouseEnter(EventArgs e) { ueber = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { ueber = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) {
        if (e.Button == MouseButtons.Left) { gedrueckt = true; Focus(); Ring(e.Location); Invalidate(); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        bool drin = ClientRectangle.Contains(e.Location);
        if (drin != ueber) { ueber = drin; Invalidate(); }
        base.OnMouseMove(e);
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        bool los = gedrueckt && e.Button == MouseButtons.Left;
        if (los) { gedrueckt = false; Invalidate(); }
        base.OnMouseUp(e);
        if (los && ClientRectangle.Contains(e.Location)) OnClick(e);
    }
    protected override void OnMouseCaptureChanged(EventArgs e) {
        if (!Capture && gedrueckt && !tasteUnten && MouseButtons == MouseButtons.None) { gedrueckt = false; Invalidate(); }
        base.OnMouseCaptureChanged(e);
    }
    protected override bool IsInputKey(Keys k) { return k == Keys.Enter || base.IsInputKey(k); }
    // Leertaste loest beim Loslassen aus, Enter beim Druecken; Halten wiederholt nicht.
    protected override void OnKeyDown(KeyEventArgs e) {
        if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && !e.Alt && !e.Control) {
            e.Handled = true;
            if (!tasteUnten) {
                tasteUnten = true; gedrueckt = true;
                Ring(new Point(Width / 2, Height / 2));
                Invalidate();
                if (e.KeyCode == Keys.Enter) OnClick(EventArgs.Empty);
            }
        }
        base.OnKeyDown(e);
    }
    protected override void OnKeyUp(KeyEventArgs e) {
        if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && tasteUnten) {
            tasteUnten = false; gedrueckt = false;
            e.Handled = true;
            Invalidate();
            if (e.KeyCode == Keys.Space) OnClick(EventArgs.Empty);
        }
        base.OnKeyUp(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { tasteUnten = false; gedrueckt = false; Invalidate(); base.OnLostFocus(e); }
    protected override void OnChangeUICues(UICuesEventArgs e) { Invalidate(); base.OnChangeUICues(e); }
    protected override void OnEnabledChanged(EventArgs e) { gedrueckt = false; tasteUnten = false; Neu(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

    protected override void OnPaint(PaintEventArgs e) {
        Male(e.Graphics, ueber, gedrueckt, Focused && ShowFocusCues);
        base.OnPaint(e);
    }

    internal void Male(Graphics g, bool maus, bool unten, bool fokus) {
        Color hinten = Masse.Hinten(this);
        g.Clear(hinten);
        if (Width < 8 || Height < 8) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        if (flach) MaleFlach(g, maus, unten, fokus); else MaleGross(g, hinten, maus, unten, fokus);
        g.SmoothingMode = SmoothingMode.None;
    }

    void MaleFlach(Graphics g, bool maus, bool unten, bool fokus) {
        float e = Masse.Dpi(this) / 96f;
        Color innen = Farben.Eingabe, rand = Farben.Rand, schrift = Farben.Text;
        if (!Enabled) { innen = Masse.Hinten(this); schrift = Farben.Misch(innen, Farben.TextLeise, 0.6); }
        else if (unten) innen = Farben.Misch(Farben.Eingabe, Farben.Grund, 0.5);
        else if (maus) { innen = Farben.Misch(Farben.Eingabe, Farben.Text, 0.08); rand = Farben.Misch(Farben.Rand, Farben.Akzent, 0.6); }
        if (fokus) rand = Farben.Akzent;
        RectangleF r = new RectangleF(0, 0, Width, Height);
        Masse.Flaeche(g, r, 8 * e, innen, rand, fokus ? 2 * e : Math.Max(1, (int)e));
        MaleRing(g, r, 8 * e, Farben.Akzent);
        TextRenderer.DrawText(g, Text, Masse.Schrift(this, 9.5f, false), Rectangle.Inflate(ClientRectangle, -Masse.Px(this, 6), 0), schrift,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    void MaleGross(Graphics g, Color hinten, bool maus, bool unten, bool fokus) {
        float e = Masse.Dpi(this) / 96f, luft = 8 * e, radius = 16 * e;
        RectangleF r = new RectangleF(luft, luft, Width - 2 * luft, Height - 2 * luft);
        Color links = laeuft ? Farben.Stopp : Farben.Akzent;
        Color rechts = laeuft ? Farben.Stopp2 : Farben.Akzent2;
        Color schrift = laeuft ? Farben.AufStopp : Farben.AufAkzent;
        if (!Enabled) {
            links = rechts = Farben.Misch(hinten, Farben.Eingabe, 0.9);
            schrift = Farben.Misch(links, Farben.TextLeise, 0.65);
        } else if (unten) { links = Farben.Misch(links, hinten, 0.18); rechts = Farben.Misch(rechts, hinten, 0.12); }
        else if (maus) { links = Farben.Misch(links, Color.White, 0.22); rechts = Farben.Misch(rechts, Color.White, 0.22); }

        if (Enabled) {
            if (laeuft && puls) {
                // zwei versetzte Ringe, die nach aussen verblassen
                for (int i = 0; i < 2; i++) {
                    double p = (Jetzt() / 1.6 + i * 0.5) % 1;
                    float weit = (float)(p * (luft - 1.5f * e));
                    using (GraphicsPath pfad = Masse.Rund(RectangleF.Inflate(r, weit, weit), radius + weit))
                    using (Pen s = new Pen(Color.FromArgb((int)(150 * (1 - p)), links), 2 * e)) g.DrawPath(s, pfad);
                }
            } else {
                // ruhiger Schein
                for (int i = 3; i >= 1; i--) {
                    float weit = i * 2 * e;
                    using (GraphicsPath pfad = Masse.Rund(RectangleF.Inflate(r, weit, weit), radius + weit))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(maus ? 30 : 18, links))) g.FillPath(b, pfad);
                }
            }
        }
        if (unten) r.Inflate(-1.5f * e, -1.5f * e);
        using (GraphicsPath pfad = Masse.Rund(r, radius))
        using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), links, rechts, LinearGradientMode.Horizontal)) g.FillPath(b, pfad);
        MaleRing(g, r, radius, Color.White);
        if (fokus) {
            using (GraphicsPath pfad = Masse.Rund(RectangleF.Inflate(r, 4 * e, 4 * e), radius + 4 * e))
            using (Pen s = new Pen(Farben.Text, 2 * e)) g.DrawPath(s, pfad);
        }

        // Zeichen und Text zusammen mittig
        Font f = Masse.Schrift(this, 14f, true), klein = Masse.Schrift(this, 9.5f, true);
        const TextFormatFlags wie = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        int textBreite = TextRenderer.MeasureText(g, Text, f, Size.Empty, wie).Width;
        float zeichen = 14 * e, abstand = 11 * e;
        float x = r.X + (r.Width - zeichen - abstand - textBreite) / 2, mitte = r.Y + r.Height / 2;
        using (SolidBrush b = new SolidBrush(schrift)) {
            if (laeuft) {
                using (GraphicsPath pfad = Masse.Rund(new RectangleF(x, mitte - zeichen / 2, zeichen, zeichen), 3 * e)) g.FillPath(b, pfad);
            } else {
                g.FillPolygon(b, new PointF[] { new PointF(x + e, mitte - 8 * e), new PointF(x + zeichen, mitte), new PointF(x + e, mitte + 8 * e) });
            }
        }
        TextRenderer.DrawText(g, Text, f, new Rectangle((int)(x + zeichen + abstand), (int)r.Y, textBreite + Masse.Px(this, 4), (int)r.Height), schrift, wie | TextFormatFlags.VerticalCenter);
        if (zusatz.Length > 0) {
            int b2 = TextRenderer.MeasureText(g, zusatz, klein, Size.Empty, wie).Width + Masse.Px(this, 16), h2 = Masse.Px(this, 24);
            RectangleF schild = new RectangleF(r.Right - b2 - 14 * e, mitte - h2 / 2f, b2, h2);
            if (schild.X > x + zeichen + abstand + textBreite + 6 * e) {
                using (GraphicsPath pfad = Masse.Rund(schild, 6 * e))
                using (Pen s = new Pen(Color.FromArgb(150, schrift), 1.3f * e)) g.DrawPath(s, pfad);
                TextRenderer.DrawText(g, zusatz, klein, Rectangle.Round(schild), schrift, wie | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    void MaleRing(Graphics g, RectangleF r, float radius, Color farbe) {
        if (ringStart < 0) return;
        double p = (Jetzt() - ringStart) / 0.5;
        if (p < 0 || p >= 1) return;
        float weit = (float)(Math.Sqrt(p) * Math.Max(r.Width, r.Height) * 0.6);
        GraphicsState alt = g.Save();
        using (GraphicsPath pfad = Masse.Rund(r, radius))
        using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(80 * (1 - p)), farbe))) {
            g.SetClip(pfad);
            g.FillEllipse(b, ringOrt.X - weit, ringOrt.Y - weit, weit * 2, weit * 2);
        }
        g.Restore(alt);
    }

    void FarbenNeu(object s, EventArgs e) { Invalidate(); }
    protected override AccessibleObject CreateAccessibilityInstance() { return new Zugang(this); }
    protected override void Dispose(bool alles) {
        if (alles) { Farben.Geaendert -= FarbenNeu; bewegung.Dispose(); }
        base.Dispose(alles);
    }
    // Damit auch Vorleseprogramme den Knopf ausloesen koennen.
    sealed class Zugang : ControlAccessibleObject {
        readonly RundKnopf knopf;
        public Zugang(RundKnopf k) : base(k) { knopf = k; }
        public override string DefaultAction { get { return "Dr\u00fccken"; } }
        public override void DoDefaultAction() { knopf.PerformClick(); }
    }
}

// Abgerundeter Behaelter, auf Wunsch mit Ueberschrift.
public class Karte : Panel {
    string titel = "";
    public bool Betont;     // Rand in der Akzentfarbe
    public Karte() {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Farben.Karte;   // Kinder uebernehmen diese Farbe
        Farben.Geaendert += FarbenNeu;
    }
    [DefaultValue("")]
    public string Titel { get { return titel; } set { titel = value ?? ""; Invalidate(); } }
    protected override void OnPaintBackground(PaintEventArgs e) {
        float d = Masse.Dpi(this) / 96f;
        e.Graphics.Clear(Masse.Hinten(this));
        Masse.Flaeche(e.Graphics, new RectangleF(0, 0, Width, Height), 14 * d, Farben.Karte, (Betont ? Farben.Akzent : Farben.Rand), Math.Max(1, (int)d));
        if (titel.Length > 0)
            TextRenderer.DrawText(e.Graphics, titel, Masse.Schrift(this, 10.5f, true), new Rectangle(Masse.Px(this, 14), Masse.Px(this, 8), Width - Masse.Px(this, 28), Masse.Px(this, 28)),
                Farben.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
    void FarbenNeu(object s, EventArgs e) { BackColor = Farben.Karte; Invalidate(); }
    protected override void Dispose(bool alles) {
        if (alles) Farben.Geaendert -= FarbenNeu;
        base.Dispose(alles);
    }
}

public enum Textart { Normal, Leise, Akzent, Warnung }

// Label, dessen Farbe dem Thema folgt.
public class Beschriftung : Label {
    Textart art;
    public Beschriftung() { UseMnemonic = false; Faerbe(); Farben.Geaendert += FarbenNeu; }
    [DefaultValue(Textart.Normal)]
    public Textart Art { get { return art; } set { if (art == value) return; art = value; Faerbe(); } }
    // Windows zeichnet gesperrten Text sonst mit hellem Schatten.
    protected override void OnPaint(PaintEventArgs e) {
        if (Enabled) { base.OnPaint(e); return; }
        TextFormatFlags wie = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        if (TextAlign == ContentAlignment.MiddleLeft || TextAlign == ContentAlignment.MiddleCenter) wie |= TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        if (TextAlign == ContentAlignment.MiddleCenter) wie |= TextFormatFlags.HorizontalCenter;
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Farben.Misch(Masse.Hinten(this), Farben.TextLeise, 0.6), wie);
    }
    void Faerbe() { ForeColor = art == Textart.Leise ? Farben.TextLeise : art == Textart.Akzent ? Farben.Akzent : art == Textart.Warnung ? Farben.Stopp : Farben.Text; }
    void FarbenNeu(object s, EventArgs e) { Faerbe(); }
    protected override void Dispose(bool alles) {
        if (alles) Farben.Geaendert -= FarbenNeu;
        base.Dispose(alles);
    }
}

// Dunkle Liste. Links, Rechts und IstMaus sagen, was je Eintrag gezeigt wird; ohne sie zaehlt ToString.
public class DunkleListe : ListBox {
    public Func<object, string> Links, Rechts;
    public Func<object, bool> IstMaus;
    string leerText = "";

    public DunkleListe() {
        DrawMode = DrawMode.OwnerDrawFixed;
        BorderStyle = BorderStyle.None;
        IntegralHeight = false;
        Faerbe();
        Farben.Geaendert += FarbenNeu;
    }
    [DefaultValue("")]
    public string LeerText { get { return leerText; } set { leerText = value ?? ""; Invalidate(); } }

    void Faerbe() { BackColor = Farben.Karte; ForeColor = Farben.Text; }
    void FarbenNeu(object s, EventArgs e) { Faerbe(); }
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        ItemHeight = Math.Min(255, Masse.Px(this, 32));
        try { SetWindowTheme(Handle, "DarkMode_Explorer", null); } catch (DllNotFoundException) { }     // dunkle Bildlaufleiste
    }
    protected override void OnDrawItem(DrawItemEventArgs e) {
        if (e.Index < 0 || e.Index >= Items.Count || e.Bounds.Width < 1 || e.Bounds.Height < 1) return;
        // Zwischenbild gegen Flackern
        using (BufferedGraphics bild = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds)) {
            MaleEintrag(bild.Graphics, e.Bounds, Items[e.Index], (e.State & DrawItemState.Selected) != 0, Focused);
            bild.Render(e.Graphics);
        }
    }
    void MaleEintrag(Graphics g, Rectangle r, object o, bool gewaehlt, bool fokus) {
        float d = Masse.Dpi(this) / 96f;
        using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, r);
        if (gewaehlt) {
            RectangleF f = new RectangleF(r.X, r.Y + d, r.Width, r.Height - 2 * d);
            Masse.Flaeche(g, f, 7 * d, Farben.Auswahl, fokus ? Farben.Akzent : Farben.Auswahl, Math.Max(1, (int)d));
        }
        int x = r.X + Masse.Px(this, 10);
        if (IstMaus != null) {
            Symbol(g, new RectangleF(x, r.Y + (r.Height - 16 * d) / 2, 18 * d, 16 * d), d, IstMaus(o));
            x += Masse.Px(this, 28);
        }
        const TextFormatFlags wie = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping | TextFormatFlags.PreserveGraphicsTranslateTransform;
        Font schrift = Masse.Schrift(this, 9.5f, false);
        int rechts = r.Right - Masse.Px(this, 10);
        if (Rechts != null) {
            string t = Rechts(o);
            int breit = Math.Min((rechts - x) / 2, TextRenderer.MeasureText(g, t, schrift, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + 2);
            TextRenderer.DrawText(g, t, schrift, new Rectangle(rechts - breit, r.Y, breit, r.Height), Farben.TextLeise, wie | TextFormatFlags.Right);
            rechts -= breit + Masse.Px(this, 8);
        }
        TextRenderer.DrawText(g, Links != null ? Links(o) : o.ToString(), schrift, new Rectangle(x, r.Y, rechts - x, r.Height), Farben.Text, wie);
    }
    // Kleine Maus oder Tastenkappe
    static void Symbol(Graphics g, RectangleF r, float d, bool maus) {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using (Pen s = new Pen(maus ? Farben.Akzent : Farben.Akzent2, 1.5f * d)) {
            RectangleF k = maus ? new RectangleF(r.X + 3.5f * d, r.Y + 0.5f * d, 11 * d, 15 * d) : new RectangleF(r.X + d, r.Y + d, 15 * d, 14 * d);
            using (GraphicsPath p = Masse.Rund(k, maus ? 5.5f * d : 3.5f * d)) g.DrawPath(s, p);
            if (maus) g.DrawLine(s, r.X + 9 * d, r.Y + 3.5f * d, r.X + 9 * d, r.Y + 6.5f * d);
            else g.DrawLine(s, r.X + 5.5f * d, r.Y + 11 * d, r.X + 11.5f * d, r.Y + 11 * d);
        }
        g.SmoothingMode = SmoothingMode.None;
    }
    protected override void WndProc(ref Message m) {
        base.WndProc(ref m);
        if (Items.Count > 0 || leerText.Length == 0) return;
        if (m.Msg == 0x000F) { using (Graphics g = CreateGraphics()) MaleLeer(g); }                             // WM_PAINT
        else if (m.Msg == 0x0318) { using (Graphics g = Graphics.FromHdc(m.WParam)) MaleLeer(g); }              // WM_PRINTCLIENT
    }
    void MaleLeer(Graphics g) {
        TextRenderer.DrawText(g, leerText, Masse.Schrift(this, 9.5f, false), ClientRectangle, Farben.TextLeise, BackColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void Dispose(bool alles) {
        if (alles) Farben.Geaendert -= FarbenNeu;
        base.Dispose(alles);
    }
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string ids);
}

// Dunkle Auswahlliste zum Aufklappen (nur Auswahl, keine freie Eingabe).
public class DunkleAuswahl : ComboBox {
    string vorsatz = "";
    bool ueber;
    public DunkleAuswahl() {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Faerbe();
        Farben.Geaendert += FarbenNeu;
    }
    // Leiser Text vor dem gewaehlten Wert.
    [DefaultValue("")]
    public string Vorsatz { get { return vorsatz; } set { vorsatz = value ?? ""; Invalidate(); } }

    void Faerbe() { BackColor = Farben.Eingabe; ForeColor = Farben.Text; }
    void FarbenNeu(object s, EventArgs e) { Faerbe(); Invalidate(); }
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        // Die Hoehe einer Auswahlliste folgt aus der Zeilenhoehe: Ziel sind 32 Einheiten.
        int soll = Masse.Px(this, 32);
        ItemHeight = Math.Max(8, soll - 6);
        if (Height != soll) ItemHeight = Math.Max(8, ItemHeight + soll - Height);
    }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        float d = Masse.Dpi(this) / 96f;
        g.Clear(Masse.Hinten(this));
        bool fokus = Focused && ShowFocusCues;
        Color rand = fokus ? Farben.Akzent : ueber && Enabled ? Farben.Misch(Farben.Rand, Farben.Akzent, 0.6) : Farben.Rand;
        Masse.Flaeche(g, new RectangleF(0, 0, Width, Height), 8 * d, Farben.Eingabe, rand, fokus ? 2 * d : Math.Max(1, (int)d));
        const TextFormatFlags wie = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        Font f = Masse.Schrift(this, 9.5f, false);
        int x = Masse.Px(this, 10), pfeil = Masse.Px(this, 24);
        if (vorsatz.Length > 0) {
            int b = TextRenderer.MeasureText(g, vorsatz, f, Size.Empty, TextFormatFlags.NoPadding).Width;
            TextRenderer.DrawText(g, vorsatz, f, new Rectangle(x, 0, b + 2, Height), Farben.TextLeise, wie);
            x += b + Masse.Px(this, 5);
        }
        Color schrift = Enabled ? Farben.Text : Farben.Misch(Farben.Eingabe, Farben.TextLeise, 0.6);
        TextRenderer.DrawText(g, SelectedIndex < 0 ? "" : GetItemText(SelectedItem), f, new Rectangle(x, 0, Math.Max(1, Width - x - pfeil), Height), schrift, wie);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float px = Width - 15 * d, py = Height / 2f + d;
        using (Pen s = new Pen(Farben.TextLeise, 1.6f * d)) {
            s.StartCap = s.EndCap = LineCap.Round;
            g.DrawLines(s, new PointF[] { new PointF(px - 4 * d, py - 2.5f * d), new PointF(px, py + 1.5f * d), new PointF(px + 4 * d, py - 2.5f * d) });
        }
        g.SmoothingMode = SmoothingMode.None;
    }
    protected override void OnDrawItem(DrawItemEventArgs e) {
        if (e.Index < 0) return;
        bool an = (e.State & DrawItemState.Selected) != 0;
        using (SolidBrush b = new SolidBrush(an ? Farben.Auswahl : Farben.Eingabe)) e.Graphics.FillRectangle(b, e.Bounds);
        Rectangle r = new Rectangle(e.Bounds.X + Masse.Px(this, 10), e.Bounds.Y, e.Bounds.Width - Masse.Px(this, 12), e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Masse.Schrift(this, 9.5f, false), r, Farben.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
    internal void MaleZeile(DrawItemEventArgs e) { OnDrawItem(e); }     // nur fuer Probebilder
    protected override void OnMouseEnter(EventArgs e) { ueber = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { ueber = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnSelectedIndexChanged(EventArgs e) { Invalidate(); base.OnSelectedIndexChanged(e); }
    protected override void Dispose(bool alles) {
        if (alles) Farben.Geaendert -= FarbenNeu;
        base.Dispose(alles);
    }
}

// Ganzzahl mit Pfeilen, Mausrad und Pfeiltasten; dunkler Ersatz fuer NumericUpDown.
public class Zahlenfeld : Control {
    readonly TextBox text = new TextBox();
    readonly Timer halten = new Timer();
    int minimum, maximum = 100, wert, richtung, ueber;
    // Bei Pfeilen und Mausrad sofort, bei getipptem Text erst beim Verlassen des Feldes.
    public event EventHandler WertGeaendert;

    public Zahlenfeld() {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;    // den Fokus bekommt das Textfeld darin
        text.BorderStyle = BorderStyle.None;
        text.TextAlign = HorizontalAlignment.Left;
        text.MaxLength = 9;
        text.Text = "0";
        text.KeyPress += delegate(object s, KeyPressEventArgs e) { if (!char.IsControl(e.KeyChar) && (e.KeyChar < '0' || e.KeyChar > '9')) e.Handled = true; };
        text.KeyDown += delegate(object s, KeyEventArgs e) {
            if (e.KeyCode == Keys.Up) { Aendere(1); e.Handled = true; }
            else if (e.KeyCode == Keys.Down) { Aendere(-1); e.Handled = true; }
        };
        text.MouseWheel += delegate(object s, MouseEventArgs e) { Aendere(Math.Sign(e.Delta)); };
        text.GotFocus += delegate { Invalidate(); };
        text.LostFocus += delegate { Wert = Wert; Invalidate(); };
        Controls.Add(text);
        halten.Tick += delegate { halten.Interval = 60; Aendere(richtung); };
        Faerbe();
        Farben.Geaendert += FarbenNeu;
    }
    protected override Size DefaultSize { get { return new Size(110, 32); } }

    public int Minimum { get { return minimum; } set { minimum = value; if (maximum < value) maximum = value; Wert = Wert; } }
    public int Maximum { get { return maximum; } set { maximum = value; if (minimum > value) minimum = value; Wert = Wert; } }
    // Beruecksichtigt auch gerade getippten Text, immer innerhalb der Grenzen.
    public int Wert {
        get {
            int n;
            return Begrenzt(int.TryParse(text.Text, NumberStyles.None, CultureInfo.InvariantCulture, out n) ? n : wert);
        }
        set {
            int neu = Begrenzt(value);
            string t = neu.ToString(CultureInfo.InvariantCulture);
            if (text.Text != t) { text.Text = t; text.SelectionStart = t.Length; }
            if (neu == wert) return;
            wert = neu;
            EventHandler h = WertGeaendert;
            if (h != null) h(this, EventArgs.Empty);
        }
    }
    int Begrenzt(int n) { return Math.Max(minimum, Math.Min(maximum, n)); }
    // Schrittweite waechst mit der Zahl: 1 bis 20, dann 10, 100, 1000.
    void Aendere(int wohin) {
        if (wohin == 0 || !Enabled) return;
        int w = Wert, basis = wohin < 0 ? w - 1 : w;
        int schritt = basis < 20 ? 1 : basis < 1000 ? 10 : basis < 10000 ? 100 : 1000;
        long neu = wohin > 0 ? ((long)w / schritt + 1) * schritt : ((long)w - 1) / schritt * schritt;
        Wert = (int)Math.Max(minimum, Math.Min(maximum, neu));
    }

    int Zone(Point p) { return p.X < Width - Masse.Px(this, 24) || !ClientRectangle.Contains(p) ? 0 : p.Y < Height / 2 ? 1 : -1; }
    protected override void OnMouseDown(MouseEventArgs e) {
        text.Focus();
        richtung = e.Button == MouseButtons.Left ? Zone(e.Location) : 0;
        if (richtung != 0) { Aendere(richtung); halten.Interval = 400; halten.Start(); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e) { halten.Stop(); base.OnMouseUp(e); }
    protected override void OnMouseCaptureChanged(EventArgs e) { halten.Stop(); base.OnMouseCaptureChanged(e); }
    protected override void OnMouseMove(MouseEventArgs e) {
        int z = Zone(e.Location);
        if (z != ueber) { ueber = z; Invalidate(); }
        Cursor = z == 0 ? Cursors.IBeam : Cursors.Default;
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { ueber = 0; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { halten.Stop(); Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); PerformLayout(); }
    protected override void OnLayout(LayoutEventArgs e) {
        base.OnLayout(e);
        if (!IsHandleCreated) return;
        text.Font = Masse.Schrift(this, 9.5f, false);
        int x = Masse.Px(this, 10);
        text.SetBounds(x, (Height - text.Height) / 2, Math.Max(1, Width - x - Masse.Px(this, 26)), text.Height);
    }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        float d = Masse.Dpi(this) / 96f;
        g.Clear(Masse.Hinten(this));
        Masse.Flaeche(g, new RectangleF(0, 0, Width, Height), 8 * d, Farben.Eingabe, text.Focused ? Farben.Akzent : Farben.Rand, Math.Max(1, (int)d));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        float px = Width - 14 * d;
        for (int z = 1; z >= -1; z -= 2) {
            float y = Height / 2f - z * 5.5f * d;
            using (Pen s = new Pen(ueber == z && Enabled ? Farben.Akzent : Farben.TextLeise, 1.6f * d)) {
                s.StartCap = s.EndCap = LineCap.Round;
                g.DrawLines(s, new PointF[] { new PointF(px - 3.5f * d, y + z * 1.7f * d), new PointF(px, y - z * 1.7f * d), new PointF(px + 3.5f * d, y + z * 1.7f * d) });
            }
        }
        g.SmoothingMode = SmoothingMode.None;
        base.OnPaint(e);
    }
    void Faerbe() { text.BackColor = Farben.Eingabe; text.ForeColor = Farben.Text; }
    void FarbenNeu(object s, EventArgs e) { Faerbe(); Invalidate(); }
    protected override void Dispose(bool alles) {
        if (alles) { Farben.Geaendert -= FarbenNeu; halten.Dispose(); }
        base.Dispose(alles);
    }
}
