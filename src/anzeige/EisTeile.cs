// Bedienelemente aus Eis. Zeichnen sich selbst, kennen keine Klicker-Logik und keine Beispieldaten.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Eis {

public static class Toene {
    public static Brush P(int rgb, double a) { SolidColorBrush b = new SolidColorBrush(Color.FromArgb((byte)(a * 255), (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb)); b.Freeze(); return b; }
    public static Pen Stift(Brush b, double d) { Pen p = new Pen(b, d); p.StartLineCap = p.EndLineCap = PenLineCap.Round; p.LineJoin = PenLineJoin.Round; p.Freeze(); return p; }
    // Tinte steht auf hellem Eis, Licht ist die Akzentfarbe
    public static Brush Text, Leise, Tinte, TinteWarm, TinteGlut, Licht;
    static Toene() { Stelle(Thema.Polarnacht); }
    public static void Stelle(Thema t) {
        if (t == Thema.Retro) { Text = Tinte = P(0x000000, 1); Leise = P(0x5A5A50, 1); TinteWarm = TinteGlut = P(0xFFFFFF, 1); Licht = P(0x0046D5, 1); return; }
        bool klassik = t == Thema.Klassik;
        Text = P(klassik ? 0x1A1A1A : 0xF4FCFF, 1); Leise = P(klassik ? 0x595959 : 0xCDEBF2, 1); Tinte = P(klassik ? 0x101010 : 0x06263A, 1);
        TinteWarm = P(klassik ? 0x0B5A0B : 0x351002, 1); TinteGlut = P(klassik ? 0x9B1C10 : 0x33040A, 1); Licht = P(klassik ? 0x005FB8 : 0xA6FFCB, 1);
    }
}

// Was gezeichnet wurde: Grundlage fuer Kontrastmessung und die Pruefung auf abgeschnittenen Text
public class TextSpur { public UIElement Wer; public Rect Ort; public Color Farbe; public string Text; public double Groesse; public bool Passt; }

public static class Schrift {
    static readonly FontFamily kopf = new FontFamily("Bahnschrift, Segoe UI"), lauf = new FontFamily("Segoe UI"), retro = new FontFamily("Tahoma, Segoe UI"), startschrift = new FontFamily("Trebuchet MS, Tahoma");
    static readonly CultureInfo deutsch = CultureInfo.GetCultureInfo("de-DE");
    public static List<TextSpur> Spuren; public static bool Unsichtbar, Kursiv; public static double Dichte = 1;
    public static FormattedText Satz(string t, double g, bool k, bool fett, Brush f) {
        Typeface a = new Typeface(Kursiv ? startschrift : Stil.Retro ? retro : k && !Stil.Schlicht ? kopf : lauf, Kursiv ? FontStyles.Italic : FontStyles.Normal, fett ? Stil.Retro ? FontWeights.Bold : FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal);
        return new FormattedText(t, deutsch, FlowDirection.LeftToRight, a, g, f, null, g < 17 && !k && Dichte < 1.2 ? TextFormattingMode.Display : TextFormattingMode.Ideal, Dichte);
    }
    // seite: -1 links, 0 Mitte, 1 rechts. Steht immer senkrecht mittig im Feld.
    public static double Zeile(DrawingContext dc, UIElement wer, string t, double g, bool k, bool fett, Brush f, Rect r, int seite) {
        FormattedText s = Satz(t, g, k, fett, f); s.TextAlignment = seite < 0 ? TextAlignment.Left : seite == 0 ? TextAlignment.Center : TextAlignment.Right;
        bool passt = s.WidthIncludingTrailingWhitespace <= r.Width + 0.5; double breit = s.Width;
        s.MaxTextWidth = Math.Max(1, r.Width);
        passt = passt && s.Height <= r.Height + 0.5 || s.Height <= r.Height + 0.5 && t.IndexOf(' ') > 0;
        Point o = new Point(r.X, Math.Round(r.Y + (r.Height - s.Height) / 2 + (k && !Stil.Schlicht ? g * 0.04 : 0)));
        if (Spuren != null) {
            double w = Math.Min(r.Width, s.Width), x = seite < 0 ? r.X : seite == 0 ? r.X + (r.Width - w) / 2 : r.Right - w;
            Spuren.Add(new TextSpur { Wer = wer, Ort = new Rect(x, o.Y + 1, w, Math.Max(1, s.Height - 2)), Farbe = ((SolidColorBrush)f).Color, Text = t, Groesse = g, Passt = passt });
        }
        if (!Unsichtbar) dc.DrawText(s, o);
        return breit;
    }
}

// Eine Seite des Fensters: Szene plus Scheiben. Rechnet genau einmal je Zustand und haelt das fertige Bild.
public class Buehne : Canvas {
    public class Zustand { public SzenenPlan Plan; public List<Scheibe> Scheiben = new List<Scheibe>(); public Puffer Unten; public BitmapSource Bild; }
    public readonly List<Zustand> Zustaende = new List<Zustand>();
    public double Dichte = 1; public int Stand; int nr; bool rechnet; public event Action Bereit;
    public int Nr { get { return nr; } set { if (nr == value) return; nr = value; Neu(); } }
    public Zustand Jetzt { get { return Zustaende[nr]; } }
    public void Setze(FrameworkElement e, double x, double y, double b, double h) { e.Width = b; e.Height = h; SetLeft(e, x); SetTop(e, y); Children.Add(e); }
    public static void Rechne(Zustand z, double s) {
        Puffer p = Szene.Male(z.Plan, s), hinten = p.Kopie(), leicht = hinten.Weich(3), stark = hinten.Weich(11);
        foreach (Scheibe g in z.Scheiben) Glas.Setze(p, hinten, leicht, stark, g, z.Plan.Farbe);
        Szene.Schnee(p, z.Plan, 14, z.Plan.Breite - 14);
        z.Bild = p.AlsBild(); z.Unten = p;
    }
    public void RechneSofort() { if (Stil.Schlicht) { Neu(); return; } foreach (Zustand z in Zustaende) Rechne(z, Dichte); Neu(); }
    // Im laufenden Programm: auf einem Nebenfaden, das Fenster bleibt dabei bedienbar
    public void RechneNebenbei() {
        if (Stil.Schlicht) { Dispatcher.BeginInvoke(new Action(Fertig)); return; }
        if (rechnet) return; rechnet = true; double s = Dichte;
        Thread t = new Thread(delegate() { foreach (Zustand z in Zustaende) Rechne(z, s); GC.Collect(); Dispatcher.BeginInvoke(new Action(delegate { rechnet = false; Fertig(); })); });
        t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();
    }
    void Fertig() { Neu(); if (Bereit != null) Bereit(); }
    void Neu() { Stand++; InvalidateVisual(); Auffrischen(this); }
    static void Auffrischen(DependencyObject o) {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { DependencyObject k = VisualTreeHelper.GetChild(o, i); UIElement u = k as UIElement; if (u != null) u.InvalidateVisual(); Auffrischen(k); }
    }
    protected override void OnRender(DrawingContext dc) {
        if (Stil.Schlicht) { Stil.Seite(dc, this); return; }
        if (Zustaende.Count > 0 && Jetzt.Bild != null) dc.DrawImage(Jetzt.Bild, new Rect(0, 0, Jetzt.Plan.Breite, Jetzt.Plan.Hoehe));
        else dc.DrawRectangle(Toene.P(0x0C2140, 1), null, new Rect(RenderSize));
    }
}

// Merkt sich die gerechneten Plaettchen eines Elements, damit ein Zustandswechsel nichts kostet.
public class Lager {
    class Stueck { public BitmapSource B; public Rect R; }
    readonly Dictionary<string, Stueck> da = new Dictionary<string, Stueck>(); readonly UIElement wer; int stand = -1;
    public Lager(UIElement w) { wer = w; }
    public void Zeichne(DrawingContext dc, Rect r, Art art, double rund, Point? zipfel) {
        if (Stil.Schlicht) { Stil.Flaeche(dc, r, art, rund, zipfel); return; }
        DependencyObject o = wer; while (o != null && !(o is Buehne)) o = VisualTreeHelper.GetParent(o);
        Buehne b = o as Buehne; if (b == null || b.Jetzt.Unten == null) return;
        if (stand != b.Stand) { da.Clear(); stand = b.Stand; }
        string k = (int)art + "|" + r + "|" + rund + "|" + zipfel; Stueck s;
        if (!da.TryGetValue(k, out s)) {
            Point p = wer.TranslatePoint(r.TopLeft, b); double q = b.Dichte;
            Point? z = zipfel.HasValue ? (Point?)wer.TranslatePoint(zipfel.Value, b) : null;
            s = new Stueck(); s.B = Glas.Plaettchen(b.Jetzt.Unten, new Rect(p, r.Size), art, rund, (int)(p.X * 3 + p.Y * 7), z);
            s.R = new Rect(r.X - p.X + Math.Round((p.X - Glas.Luft) * q) / q, r.Y - p.Y + Math.Round((p.Y - Glas.Luft) * q) / q, s.B.PixelWidth / q, s.B.PixelHeight / q);
            da[k] = s;
        }
        dc.DrawImage(s.B, s.R);
    }
}

public enum Zeichen { Ohne, Start, Stopp, MausLinks, MausMitte, MausRechts, Taste, Plus, Stift, Weg, Zu, Klein, Flocke, Konstant, Welle, Rampe, Herz, Uhr, Blitz, Kreis, Fisch, Ziel, Drei, Sonne, Tempo1, Tempo2, Tempo3 }

public static class Bildchen {
    // Zeichnet in ein Feld von 16 mal 16 um die Mitte m
    public static void Zeichne(DrawingContext dc, Zeichen z, Point m, Brush f, double mass) {
        if (z == Zeichen.Ohne || Schrift.Unsichtbar) return;
        dc.PushTransform(new TranslateTransform(m.X, m.Y)); dc.PushTransform(new ScaleTransform(mass, mass));
        Pen p = Toene.Stift(f, 1.5), d = Toene.Stift(f, 2);
        switch (z) {
            case Zeichen.Start: dc.DrawGeometry(f, Toene.Stift(f, 2), Geometry.Parse("M-5,-7 L7,0 L-5,7 Z")); break;
            case Zeichen.Stopp: dc.DrawRoundedRectangle(f, null, new Rect(-7, -7, 14, 14), 2.5, 2.5); break;
            case Zeichen.MausLinks: case Zeichen.MausRechts: case Zeichen.MausMitte:
                if (z == Zeichen.MausLinks) dc.DrawGeometry(f, null, Geometry.Parse("M-0.8,-8 A5.3,6 0 0 0 -5.5,-2.5 L-5.5,-1 L-0.8,-1 Z"));
                if (z == Zeichen.MausRechts) dc.DrawGeometry(f, null, Geometry.Parse("M0.8,-8 A5.3,6 0 0 1 5.5,-2.5 L5.5,-1 L0.8,-1 Z"));
                dc.DrawRoundedRectangle(null, p, new Rect(-5.5, -8, 11, 16), 5.5, 5.5);
                if (z == Zeichen.MausMitte) dc.DrawRoundedRectangle(f, null, new Rect(-1.7, -5.5, 3.4, 6), 1.7, 1.7); else dc.DrawLine(p, new Point(0, -8), new Point(0, -1));
                break;
            case Zeichen.Taste: dc.DrawRoundedRectangle(null, p, new Rect(-7.5, -7, 15, 14), 3, 3); dc.DrawLine(p, new Point(-3.5, 3.5), new Point(3.5, 3.5)); break;
            case Zeichen.Plus: dc.DrawLine(d, new Point(-5, 0), new Point(5, 0)); dc.DrawLine(d, new Point(0, -5), new Point(0, 5)); break;
            case Zeichen.Stift: dc.DrawGeometry(null, p, Geometry.Parse("M-6,6 L-5,2 L3,-6 L6,-3 L-2,5 Z M1,-4 L4,-1")); break;
            case Zeichen.Weg: dc.DrawGeometry(null, p, Geometry.Parse("M-6,-4 L6,-4 M-2,-4 L-2,-6.5 L2,-6.5 L2,-4 M-4.5,-4 L-3.8,6.5 L3.8,6.5 L4.5,-4 M-1.3,-1 L-1.2,3.5 M1.3,-1 L1.2,3.5")); break;
            case Zeichen.Zu: dc.DrawGeometry(null, p, Geometry.Parse("M-4,-4 L4,4 M4,-4 L-4,4")); break;
            case Zeichen.Klein: dc.DrawLine(p, new Point(-4.5, 1), new Point(4.5, 1)); break;
            case Zeichen.Flocke: for (int i = 0; i < 6; i++) { dc.PushTransform(new RotateTransform(i * 60)); dc.DrawGeometry(null, Toene.Stift(f, 1.2), Geometry.Parse("M0,0 L0,-7 M-2.2,-6.2 L0,-4 L2.2,-6.2")); dc.Pop(); } break;
            case Zeichen.Konstant: dc.DrawGeometry(null, d, Geometry.Parse("M-15,0 L15,0")); break;
            case Zeichen.Welle: dc.DrawGeometry(null, d, Geometry.Parse("M-15,0 C-11,-9 -8,-9 -5,0 C-2,9 2,9 5,0 C8,-9 11,-9 15,0")); break;
            case Zeichen.Rampe: dc.DrawGeometry(null, d, Geometry.Parse("M-15,6 C-4,6 0,4 4,-3 C6,-6 9,-6 15,-6")); break;
            case Zeichen.Herz: dc.DrawGeometry(null, d, Geometry.Parse("M-15,3 L-9,3 L-6,-7 L-3,6 L-1,3 L1,3 L4,-7 L7,6 L9,3 L15,3")); break;
            case Zeichen.Uhr: dc.DrawEllipse(null, p, new Point(0, 0), 7, 7); dc.DrawGeometry(null, p, Geometry.Parse("M0,-4 L0,0 L3,2")); break;
            case Zeichen.Blitz: dc.DrawGeometry(f, null, Geometry.Parse("M2,-8 L-5,1.5 L-0.5,1.5 L-2,8 L5,-2 L0.7,-2 Z")); break;
            case Zeichen.Kreis: dc.DrawGeometry(null, p, Geometry.Parse("M5.5,-3.5 A6.5,6.5 0 1 0 6.5,1 M6,-7 L5.8,-3.2 L2,-3.4")); break;
            case Zeichen.Fisch: dc.DrawGeometry(f, null, Geometry.Parse("M-8,0 C-4,-6 2,-5 4,-1 L8,-4.5 L8,4.5 L4,1 C2,5 -4,6 -8,0 Z")); break;
            case Zeichen.Ziel: dc.DrawEllipse(null, p, new Point(0, 0), 7, 7); dc.DrawEllipse(f, null, new Point(0, 0), 2.6, 2.6); break;
            case Zeichen.Drei: dc.DrawEllipse(f, null, new Point(0, -4.6), 2.7, 2.7); dc.DrawEllipse(f, null, new Point(-4.8, 3.4), 2.7, 2.7); dc.DrawEllipse(f, null, new Point(4.8, 3.4), 2.7, 2.7); break;
            case Zeichen.Sonne: dc.DrawEllipse(f, null, new Point(0, 0), 3.4, 3.4); for (int i = 0; i < 8; i++) { dc.PushTransform(new RotateTransform(i * 45)); dc.DrawLine(p, new Point(0, -5.8), new Point(0, -7.6)); dc.Pop(); } break;
            case Zeichen.Tempo1: case Zeichen.Tempo2: case Zeichen.Tempo3:
                int n = z - Zeichen.Tempo1 + 1; for (int i = 0; i < n; i++) dc.DrawGeometry(null, Toene.Stift(f, 1.8), Geometry.Parse(string.Format(CultureInfo.InvariantCulture, "M{0},-4 l4,4 l-4,4", i * 5 - n * 2.5))); break;
        }
        dc.Pop(); dc.Pop();
    }
}

public class EisKnopf : Button {
    readonly Lager lager; string text = ""; public Zeichen Symbol; public Art Art = Art.Klar; public double Rund = 7, Groesse = 13; public bool Nackt;
    public EisKnopf() { lager = new Lager(this); Template = null; FocusVisualStyle = null; Cursor = Stil.Retro ? Cursors.Arrow : Cursors.Hand; SnapsToDevicePixels = true; }
    public string Text { get { return text; } set { if (text == value) return; text = value; System.Windows.Automation.AutomationProperties.SetName(this, value); InvalidateVisual(); } }
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e) {
        base.OnPropertyChanged(e);
        if (e.Property == IsMouseOverProperty || e.Property == IsPressedProperty || e.Property == IsEnabledProperty || e.Property == IsKeyboardFocusedProperty) InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc) {
        Rect r = new Rect(0, 0, ActualWidth, ActualHeight); dc.DrawRectangle(Brushes.Transparent, null, r);
        if (Stil.Retro) Retro.Knopf(dc, r, IsEnabled, IsMouseOver, IsPressed, Art == Art.Hell, IsKeyboardFocused);
        else if (!Nackt || IsMouseOver) lager.Zeichne(dc, r, Art, Rund, null);
        Brush f = Art == Art.Hell ? Toene.Tinte : IsEnabled ? Toene.Text : Toene.Leise;
        if (IsPressed) dc.PushTransform(new TranslateTransform(0, 1));
        double b = text == "" ? 0 : Schrift.Satz(text, Groesse, false, false, f).Width, sym = Symbol == Zeichen.Ohne ? 0 : 16, luecke = b > 0 && sym > 0 ? 5 : 0, x = (r.Width - b - sym - luecke) / 2;
        if (sym > 0) Bildchen.Zeichne(dc, Symbol, new Point(x + 8, r.Height / 2), f, 0.82);
        if (b > 0) Schrift.Zeile(dc, this, text, Groesse, false, false, f, new Rect(x + sym + luecke, 0, b + 1, r.Height), -1);
        if (IsPressed) dc.Pop();
        if (!Stil.Retro) Zutat.Ueber(dc, r, Rund, this, IsMouseOver && IsEnabled, IsPressed);
    }
}
static class Zutat {
    public static void Ueber(DrawingContext dc, Rect r, double rund, UIElement wer, bool maus, bool druck) {
        if (Stil.Retro) { if (wer.IsKeyboardFocused) { r.Inflate(-3.5, -3.5); Retro.Fokus(dc, r, false); } return; }
        if (maus) dc.DrawRoundedRectangle(Toene.P(Stil.Schlicht ? 0x0078D7 : druck ? 0x04202E : 0xE0FFFF, druck ? 0.22 : 0.10), null, r, rund, rund);
        if (wer.IsKeyboardFocused) { r.Inflate(2.5, 2.5); dc.DrawRoundedRectangle(null, Toene.Stift(Toene.Licht, 1.6), r, rund + 2, rund + 2); }
    }
}
public class Fragezeichen : Button {
    public string Thema;
    public Fragezeichen(string thema) { Thema = thema; Template = null; FocusVisualStyle = null; Cursor = Cursors.Help; System.Windows.Automation.AutomationProperties.SetName(this, "Hilfe: " + thema); }
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e) { base.OnPropertyChanged(e); if (e.Property == IsMouseOverProperty || e.Property == IsKeyboardFocusedProperty) InvalidateVisual(); }
    // Eine kleine Luftblase im Eis
    protected override void OnRender(DrawingContext dc) {
        double q = Math.Min(ActualWidth, ActualHeight) / 2 - 1; Point m = new Point(ActualWidth / 2, ActualHeight / 2);
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        if (Stil.Retro) { Retro.Hilfezeichen(dc, m, IsMouseOver); Schrift.Zeile(dc, this, "?", 12, false, true, Retro.Weiss, new Rect(0, 0, ActualWidth, ActualHeight), 0); if (IsKeyboardFocused) Retro.Fokus(dc, new Rect(m.X - 9.5, m.Y - 9.5, 19, 19), false); return; }
        if (Stil.Schlicht) { dc.DrawEllipse(Toene.P(IsMouseOver ? 0xCCE4F7 : 0xFFFFFF, 1), Toene.Stift(Toene.P(0x8A8A8A, 1), 1), m, q, q); Schrift.Zeile(dc, this, "?", 12.5, false, true, Toene.Licht, new Rect(0, 0, ActualWidth, ActualHeight), 0); Zutat.Ueber(dc, new Rect(m.X - q, m.Y - q, 2 * q, 2 * q), q, this, false, false); return; }
        dc.DrawEllipse(Toene.P(IsMouseOver ? 0x1E6E86 : 0x062337, IsMouseOver ? 0.95 : 0.62), Toene.Stift(Toene.P(0xCFF7FF, 0.62), 1), m, q, q);
        dc.DrawGeometry(null, Toene.Stift(Toene.P(0xFFFFFF, 0.9), 1.3), Geometry.Parse(string.Format(CultureInfo.InvariantCulture, "M{0},{1} A{2},{2} 0 0 1 {3},{4}", m.X - q * 0.72, m.Y - q * 0.2, q * 0.76, m.X - q * 0.1, m.Y - q * 0.75)));
        Schrift.Zeile(dc, this, "?", 12.5, false, true, Toene.Text, new Rect(0, 0, ActualWidth, ActualHeight), 0);
        Zutat.Ueber(dc, new Rect(m.X - q, m.Y - q, 2 * q, 2 * q), q, this, false, false);
    }
}

public class Wahlstueck { public string Text; public Zeichen Symbol; public double Breite = 1; public Polarfarbe Muster; public Wahlstueck(string t, Zeichen z) { Text = t; Symbol = z; } }
// Auswahl nebeneinander statt Aufklappliste: alles ist mit einem Klick erreichbar.
public class EisReihe : FrameworkElement {
    readonly Lager lager; public readonly List<Wahlstueck> Stuecke = new List<Wahlstueck>(); int gewaehlt, unter = -1;
    public bool Rinne, Hoch, Frei; public double Groesse = 13, Luecke = 6;
    public event EventHandler Geaendert; public event Action<int> Geklickt;
    public EisReihe() { lager = new Lager(this); Focusable = true; FocusVisualStyle = null; Cursor = Stil.Retro ? Cursors.Arrow : Cursors.Hand; IsEnabledChanged += delegate { InvalidateVisual(); }; }
    public EisReihe Mit(string t, Zeichen z, double breite) { Stuecke.Add(new Wahlstueck(t, z) { Breite = breite }); return this; }
    public int Gewaehlt { get { return gewaehlt; } set { if (value < 0 || value >= Stuecke.Count || gewaehlt == value) return; gewaehlt = value; InvalidateVisual(); if (Geaendert != null) Geaendert(this, EventArgs.Empty); } }
    public void Beschrifte(int i, string t) { if (Stuecke[i].Text == t) return; Stuecke[i].Text = t; InvalidateVisual(); }
    Rect Feld(int i) {
        double l = Rinne ? 0 : Luecke, summe = 0, vor = 0, rand = Rinne ? 3 : 0; for (int k = 0; k < Stuecke.Count; k++) { if (k < i) vor += Stuecke[k].Breite; summe += Stuecke[k].Breite; }
        double b = ActualWidth - 2 * rand - l * (Stuecke.Count - 1), x0 = Math.Round(rand + b * vor / summe + l * i), x1 = Math.Round(rand + b * (vor + Stuecke[i].Breite) / summe + l * i);
        return new Rect(x0, rand, x1 - x0, ActualHeight - 2 * rand);
    }
    int Bei(Point p) { for (int i = 0; i < Stuecke.Count; i++) if (Feld(i).Contains(p)) return i; return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int n = Bei(e.GetPosition(this)); if (n != unter) { unter = n; InvalidateVisual(); } }
    protected override void OnMouseLeave(MouseEventArgs e) { unter = -1; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); int n = Bei(e.GetPosition(this)); if (n < 0) return; Gewaehlt = n; if (Geklickt != null) Geklickt(n); e.Handled = true; }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.Key == Key.Left) { Gewaehlt--; e.Handled = true; } else if (e.Key == Key.Right) { Gewaehlt++; e.Handled = true; } }
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { InvalidateVisual(); }
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc) {
        Rect g = new Rect(0, 0, ActualWidth, ActualHeight); dc.DrawRectangle(Brushes.Transparent, null, g);
        if (Stil.Retro && !Frei && !Hoch) {     // Optionsfelder
            for (int i = 0; i < Stuecke.Count; i++) {
                Rect r = Feld(i); Brush f = IsEnabled ? Toene.Text : Toene.Leise; string t = Stuecke[i].Text; Retro.Punkt(dc, new Point(r.X + 7, Math.Round(r.Y + r.Height / 2)), i == gewaehlt, i == unter, IsEnabled);
                Schrift.Zeile(dc, this, t, Groesse, false, false, f, new Rect(r.X + 18, r.Y, Math.Max(1, r.Width - 18), r.Height), -1);
                if (i == gewaehlt && IsKeyboardFocused) Retro.Fokus(dc, new Rect(r.X + 15.5, Math.Round(r.Y + r.Height / 2) - 8.5, Math.Ceiling(Schrift.Satz(t, Groesse, false, false, f).Width) + 5, 17), false);
            }
            return;
        }
        if (Rinne) lager.Zeichne(dc, g, Art.Mulde, 8, null);
        for (int i = 0; i < Stuecke.Count; i++) {
            Rect r = Feld(i); Wahlstueck w = Stuecke[i]; bool an = i == gewaehlt; double rund = Rinne ? 6 : 7;
            if (Frei && Stil.Retro) Retro.Reiter(dc, r, an, i == unter);
            else if (Stil.Retro) Retro.Werkzeug(dc, r, an, i == unter && IsEnabled, IsEnabled);
            else if (an) lager.Zeichne(dc, r, Art.Hell, rund, null); else if (!Rinne && !Frei) lager.Zeichne(dc, r, Art.Klar, rund, null);
            if (an && !IsEnabled && !Stil.Schlicht) dc.DrawRoundedRectangle(Toene.P(0x2F7F95, 0.30), null, r, rund, rund);
            Brush f = an ? Toene.Tinte : IsEnabled ? Toene.Text : Toene.Leise;
            if (Hoch) { Bildchen.Zeichne(dc, w.Symbol, new Point(r.X + r.Width / 2, r.Y + r.Height * 0.34), f, 1); Schrift.Zeile(dc, this, w.Text, Groesse, false, an, f, new Rect(r.X + 2, r.Y + r.Height * 0.54, r.Width - 4, r.Height * 0.40), 0); }
            else {
                double b = Schrift.Satz(w.Text, Groesse, false, an, f).Width, sym = w.Symbol != Zeichen.Ohne || w.Muster != null ? 16 : 0, l = sym > 0 ? 6 : 0, x = r.X + (r.Width - b - sym - l) / 2;
                if (w.Muster != null && !Schrift.Unsichtbar) {
                    LinearGradientBrush v = new LinearGradientBrush(); v.StartPoint = new Point(0, 1); v.EndPoint = new Point(0, 0); Licht[] c = { w.Muster.Unten, w.Muster.Mitte, w.Muster.Oben };
                    for (int k = 0; k < 3; k++) v.GradientStops.Add(new GradientStop(Color.FromRgb(Farbe.Byte(c[k].R, 0), Farbe.Byte(c[k].G, 0), Farbe.Byte(c[k].B, 0)), k * 0.5));
                    dc.DrawEllipse(v, Toene.Stift(f, 1), new Point(x + 8, r.Y + r.Height / 2), 6.5, 6.5);
                } else if (sym > 0) Bildchen.Zeichne(dc, w.Symbol, new Point(x + 8, r.Y + r.Height / 2), f, 0.9);
                Schrift.Zeile(dc, this, w.Text, Groesse, false, an, f, new Rect(x + sym + l, r.Y, b + 1, r.Height), -1);
            }
            if (an || !IsKeyboardFocused) Zutat.Ueber(dc, r, rund, this, i == unter && !an && IsEnabled && !(Frei && Stil.Retro), false);
        }
    }
}

public class EisZahl : Canvas {
    readonly Lager lager; readonly TextBox feld = new TextBox(); long wert = 1; public long Min = 1, Max = 100; public event EventHandler Geaendert;
    static readonly ControlTemplate schale = (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='TextBox'><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center'/></ControlTemplate>");
    public EisZahl() {
        lager = new Lager(this); feld.Template = schale; feld.Background = null; feld.BorderThickness = new Thickness(0); feld.Foreground = Toene.Text; feld.CaretBrush = Toene.Licht; feld.SelectionBrush = Toene.P(0x7DFFB0, 1);
        feld.FontFamily = new FontFamily(Stil.Retro ? "Tahoma, Segoe UI" : "Bahnschrift, Segoe UI"); feld.FontSize = Stil.Retro ? 14 : 15; feld.TextAlignment = TextAlignment.Center; feld.MaxLength = 7; feld.FocusVisualStyle = null;
        feld.LostKeyboardFocus += delegate { Lies(); InvalidateVisual(); }; feld.GotKeyboardFocus += delegate { feld.SelectAll(); InvalidateVisual(); };
        feld.PreviewKeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Up) Wert++; else if (e.Key == Key.Down) Wert--; else if (e.Key == Key.Enter) Lies(); else return; e.Handled = true; };
        feld.PreviewTextInput += delegate(object o, TextCompositionEventArgs e) { foreach (char c in e.Text) if (!char.IsDigit(c)) e.Handled = true; };
        Children.Add(feld); feld.Text = "1"; IsEnabledChanged += delegate { feld.Foreground = IsEnabled ? Toene.Text : Toene.Leise; InvalidateVisual(); };
    }
    public void Lies() { long n; if (long.TryParse(feld.Text, out n)) Wert = n; feld.Text = wert.ToString(); }
    public long Wert { get { return wert; } set { long n = Math.Max(Min, Math.Min(Max, value)); bool neu = n != wert; wert = n; feld.Text = n.ToString(); InvalidateVisual(); if (neu && Geaendert != null) Geaendert(this, EventArgs.Empty); } }
    protected override Size MeasureOverride(Size s) { feld.Width = Math.Max(1, Width - 26); feld.Height = Height; SetLeft(feld, 3); return base.MeasureOverride(s); }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { Wert += e.Delta > 0 ? 1 : -1; e.Handled = true; }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Lies(); Wert += e.GetPosition(this).Y < ActualHeight / 2 ? 1 : -1; e.Handled = true; }
    protected override void OnRender(DrawingContext dc) {
        Rect r = new Rect(0, 0, ActualWidth, ActualHeight); dc.DrawRectangle(Brushes.Transparent, null, r); lager.Zeichne(dc, r, Art.Mulde, 8, null);
        feld.Opacity = Schrift.Unsichtbar ? 0 : 1;
        if (Stil.Retro) { double m = Math.Floor(r.Height / 2); Retro.Pfeilknopf(dc, new Rect(r.Width - 18, 1, 17, m - 1), true, IsEnabled); Retro.Pfeilknopf(dc, new Rect(r.Width - 18, m, 17, r.Height - m - 1), false, IsEnabled); }
        else if (!Schrift.Unsichtbar) {
            double x = r.Width - 14, y = r.Height / 2; Pen p = Toene.Stift(IsEnabled ? Toene.Text : Toene.Leise, 1.6);
            dc.DrawLine(p, new Point(x - 4, y - 4), new Point(x, y - 8)); dc.DrawLine(p, new Point(x, y - 8), new Point(x + 4, y - 4)); dc.DrawLine(p, new Point(x - 4, y + 4), new Point(x, y + 8)); dc.DrawLine(p, new Point(x, y + 8), new Point(x + 4, y + 4));
        }
        if (Schrift.Spuren != null) { double b = Schrift.Satz(feld.Text, 15, true, false, Toene.Text).Width; Schrift.Spuren.Add(new TextSpur { Wer = this, Ort = new Rect(3 + (r.Width - 26 - b) / 2, r.Height / 2 - 8, b, 16), Farbe = ((SolidColorBrush)feld.Foreground).Color, Text = feld.Text, Groesse = 15, Passt = b <= r.Width - 26 }); }
        if (feld.IsKeyboardFocused && !Stil.Retro) dc.DrawRoundedRectangle(null, Toene.Stift(Toene.Licht, 1.4), r, 8, 8);
    }
}

public class Zeilenwerk { public string Links, Rechts; public Zeichen Symbol; public object Sache; }
public class EisListe : FrameworkElement {
    readonly Lager lager; public readonly List<Zeilenwerk> Zeilen = new List<Zeilenwerk>(); int gewaehlt = -1, erste; public double Hoch = 28; public string LeerText = "";
    public event EventHandler Geaendert;
    public EisListe() { lager = new Lager(this); Focusable = true; FocusVisualStyle = null; IsEnabledChanged += delegate { InvalidateVisual(); }; }
    int Sicht { get { return Math.Max(1, (int)((ActualHeight - 6) / Hoch)); } }
    public int Gewaehlt { get { return gewaehlt; } set { gewaehlt = Math.Max(-1, Math.Min(Zeilen.Count - 1, value)); if (gewaehlt >= 0) erste = Math.Max(gewaehlt - Sicht + 1, Math.Min(erste, gewaehlt)); InvalidateVisual(); if (Geaendert != null) Geaendert(this, EventArgs.Empty); } }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { erste = Math.Max(0, Math.Min(Zeilen.Count - Sicht, erste - Math.Sign(e.Delta))); InvalidateVisual(); e.Handled = true; }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) {
        Focus(); Point p = e.GetPosition(this); e.Handled = true;
        if (Stil.Retro && Zeilen.Count > Sicht && p.X > ActualWidth - 19) { erste = Math.Max(0, Math.Min(Zeilen.Count - Sicht, erste + (p.Y < ActualHeight / 2 ? -1 : 1))); InvalidateVisual(); return; }      // Bildlaufleiste
        int i = erste + (int)((e.GetPosition(this).Y - 3) / Hoch); Gewaehlt = i < Zeilen.Count ? i : -1; e.Handled = true; }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.Key == Key.Up && gewaehlt > 0) { Gewaehlt--; e.Handled = true; } else if (e.Key == Key.Down) { Gewaehlt++; e.Handled = true; } }
    protected override void OnRender(DrawingContext dc) {
        Rect g = new Rect(0, 0, ActualWidth, ActualHeight); dc.DrawRectangle(Brushes.Transparent, null, g); lager.Zeichne(dc, g, Art.Mulde, 9, null);
        Brush grund = IsEnabled ? Toene.Text : Toene.Leise; bool voll = Zeilen.Count > Sicht;
        if (Zeilen.Count == 0) Schrift.Zeile(dc, this, LeerText, 13, false, false, Toene.Leise, g, 0);
        for (int k = 0; k < Sicht && erste + k < Zeilen.Count; k++) {
            int i = erste + k; bool blau = Stil.Retro && i == gewaehlt && IsEnabled; Brush f = blau ? Retro.Weiss : grund; Rect r = new Rect(3, 3 + k * Hoch, g.Width - (voll ? Stil.Retro ? 22 : 14 : 6), Hoch);
            if (blau) dc.DrawRectangle(Retro.Auswahl, null, r);
            else if (Stil.Retro) { if (i == gewaehlt) dc.DrawRectangle(Retro.Grund, null, r); }
            else if (i == gewaehlt) {
                lager.Zeichne(dc, new Rect(r.X, r.Y, r.Width, r.Height), Stil.Schlicht ? Art.Hell : Art.Klar, 7, null);
                dc.DrawRoundedRectangle(Toene.Licht, null, new Rect(r.X + 5, r.Y + 7, 3, r.Height - 14), 1.5, 1.5);
            } else if (k > 0 && i - 1 != gewaehlt) dc.DrawLine(Toene.Stift(Toene.P(Stil.Schlicht ? 0x000000 : 0xBFF4FF, 0.13), 1), new Point(r.X + 12, r.Y + 0.5), new Point(r.Right - 12, r.Y + 0.5));
            Bildchen.Zeichne(dc, Zeilen[i].Symbol, new Point(r.X + 23, r.Y + r.Height / 2), i == gewaehlt && !Stil.Retro ? Toene.Licht : f, 0.92);
            Schrift.Zeile(dc, this, Zeilen[i].Links, 13.5, false, i == gewaehlt && !Stil.Retro, f, new Rect(r.X + 38, r.Y, 180, r.Height), -1);
            Schrift.Zeile(dc, this, Zeilen[i].Rechts, 13, false, false, blau ? f : i == gewaehlt ? Toene.Text : Toene.Leise, new Rect(r.Right - 152, r.Y, 142, r.Height), 1);
        }
        if (voll && Stil.Retro) Retro.Laufleiste(dc, new Rect(g.Width - 18, 1, 17, g.Height - 2), (double)erste / (Zeilen.Count - Sicht), (double)Sicht / Zeilen.Count);
        else if (voll) { double h = g.Height - 14, t = h * Sicht / Zeilen.Count; dc.DrawRoundedRectangle(Toene.P(Stil.Schlicht ? 0x6A6A6A : 0xBFF4FF, 0.55), null, new Rect(g.Width - 9, 7 + h * erste / Zeilen.Count, 3, t), 1.5, 1.5); }
        if (IsKeyboardFocused && !Stil.Retro) dc.DrawRoundedRectangle(null, Toene.Stift(Toene.Licht, 1.4), g, 9, 9);
    }
}

public class EisMulde : FrameworkElement { readonly Lager lager; public EisMulde() { lager = new Lager(this); IsHitTestVisible = false; } protected override void OnRender(DrawingContext dc) { lager.Zeichne(dc, new Rect(0, 0, ActualWidth, ActualHeight), Art.Mulde, 8, null); } }

// Reiner Text auf ruhigem Eis
public class EisText : FrameworkElement {
    string text = ""; public double Groesse = 13; public bool Kopf, Fett; public Brush Farbe = Toene.Text; public int Seite = -1; public Zeichen Symbol; public Brush Auf; public double Rand;      // Auf: deckt die Rahmenlinie hinter einem Gruppentitel ab
    public EisText() { IsHitTestVisible = false; }
    public EisText(string t, double g, bool kopf, Brush f, int seite) : this() { text = t; Groesse = g; Kopf = kopf; Fett = kopf; Farbe = f; Seite = seite; if (Stil.Retro && kopf && g == 16) { Groesse = 13; Fett = false; Farbe = Toene.Licht; } }
    public string Text { get { return text; } set { if (text == value) return; text = value; InvalidateVisual(); } }
    protected override void OnRender(DrawingContext dc) {
        if (Auf != null) dc.DrawRectangle(Auf, null, new Rect(-4, 0, Schrift.Satz(text, Groesse, Kopf, Fett, Farbe).Width + 4 + Rand, ActualHeight));
        double x = 0; if (Symbol != Zeichen.Ohne) { double b = Schrift.Satz(text, Groesse, Kopf, Fett, Farbe).Width; Bildchen.Zeichne(dc, Symbol, new Point(Seite > 0 ? ActualWidth - b - 14 : 8, ActualHeight / 2), Farbe, 0.8); if (Seite < 0) x = 21; }
        Schrift.Zeile(dc, this, text, Groesse, Kopf, Fett, Farbe, new Rect(x, 0, Math.Max(1, ActualWidth - x), ActualHeight), Seite);
    }
}
}
