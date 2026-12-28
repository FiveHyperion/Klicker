// Die lebendigen Teile der Szene: Polarlicht als Diagramm, Norbert, Lampe im Eis, Schnee, Eiszapfen, Klicktest.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Eis {

public interface IBewegt { void Schritt(double sekunden); }

// Der Tempo-Verlauf IST das Polarlicht: der helle Saum ist der Messwert, die Strahlen wachsen daraus nach oben.
public class PolarDiagramm : FrameworkElement, IBewegt {
    public const int Punkte = 300;      // 30 Sekunden zu je 0,1 s
    readonly List<double> werte = new List<double>(); WriteableBitmap bild; byte[] puffer; double zeit; public Polarfarbe Farben = Polarfarbe.Alle[0];
    public string RuheText = "Hier siehst du gleich dein Tempo."; public double Spitze { get; private set; }
    public double Aktuell { get { return werte.Count == 0 ? 0 : werte[werte.Count - 1]; } }
    public double RechenMs;             // Dauer der letzten Bildrechnung
    public bool Ruht;       // steht still: dunkler Grund, damit die Kurve vor dem Polarlicht lesbar bleibt
    double Kopf { get { return Stil.Polar ? 64 : Stil.Schlicht ? 80 : 56; } } double Fuss { get { return Stil.Schlicht ? 23 : 18; } } const double Links = 24, Rechts = 12;
    public PolarDiagramm() { IsHitTestVisible = false; }
    int gezaehlt; public void Hinzu(double w) { gezaehlt++; werte.Add(w); if (werte.Count > Punkte) werte.RemoveAt(0); Spitze = Math.Max(Spitze, w); }
    public void Uebernimm(PolarDiagramm von) { werte.AddRange(von.werte); Spitze = von.Spitze; }
    public void Leeren() { werte.Clear(); Spitze = 0; InvalidateVisual(); }
    public void Schritt(double t) { zeit = t; if (werte.Count > 0) InvalidateVisual(); }
    double Obergrenze { get { double m = 10; foreach (double w in werte) m = Math.Max(m, w); return m <= 10 ? 12 : m * 1.12; } }
    protected override void OnRender(DrawingContext dc) {
        double b = ActualWidth - Links - Rechts, h = ActualHeight - Kopf - Fuss, boden = Kopf + h;
        Brush schrift = Stil.Retro ? Toene.P(0x7CFFA0, 1) : Toene.Leise;
        if (Stil.Retro) Retro.Raster(dc, new Rect(0, 52, ActualWidth, ActualHeight - 53), gezaehlt);
        else if (Stil.Schlicht) dc.DrawRectangle(Toene.P(0xFFFFFF, 1), Toene.Stift(Toene.P(0xCFCFCF, 1), 1), new Rect(0.5, 52.5, ActualWidth - 1, ActualHeight - 54));
        if (werte.Count < 2) { Schrift.Zeile(dc, this, RuheText, 13, false, false, Stil.Retro ? schrift : Toene.Text, new Rect(0, boden - 18, ActualWidth, 20), 0); return; }
        if (Ruht && !Stil.Schlicht) dc.DrawRoundedRectangle(Toene.P(0x071A30, 0.74), null, new Rect(2, 46, ActualWidth - 2, ActualHeight - 48), 10, 10);
        double max = Obergrenze; double stufe = max > 60 ? 50 : max > 26 ? 20 : max > 13 ? 10 : 5;
        for (double w = 0; w <= max; w += stufe) {
            double y = Math.Round(boden - h * w / max) + 0.5; dc.DrawLine(Toene.Stift(Toene.P(Stil.Retro ? 0x7CFFA0 : Stil.Schlicht ? 0x000000 : 0xCFF7FF, w == 0 ? 0.42 : 0.16), 1), new Point(Links, y), new Point(Links + b, y));
            Schrift.Zeile(dc, this, w.ToString("0"), 12, true, false, schrift, new Rect(-3, y - 8, Links - 1, 16), 1);
        }
        int n = (int)b, hoch = (int)ActualHeight;
        if (Stil.Polar) { Rechne(n, hoch, h, boden, max); dc.DrawImage(bild, new Rect(Links, 0, n, hoch)); }
        StreamGeometry g = new StreamGeometry(); int start = Punkte - werte.Count;
        using (StreamGeometryContext c = g.Open()) for (int i = 0; i < werte.Count; i++) {
            Point p = new Point(Links + b * (start + i) / (Punkte - 1), boden - h * werte[i] / max); if (i == 0) c.BeginFigure(p, false, false); else c.LineTo(p, true, true);
        }
        g.Freeze();
        if (!Stil.Polar) {      // ruhige Flaeche unter der Kurve
            StreamGeometry v = new StreamGeometry();
            using (StreamGeometryContext c = v.Open()) { c.BeginFigure(new Point(Links + b * start / (Punkte - 1), boden), true, true); for (int i = 0; i < werte.Count; i++) c.LineTo(new Point(Links + b * (start + i) / (Punkte - 1), boden - h * werte[i] / max), false, true); c.LineTo(new Point(Links + b, boden), false, false); }
            v.Freeze(); Color f = ((SolidColorBrush)Toene.P(Stil.Retro ? 0x00FF40 : Stil.Schlicht ? 0x0078D7 : Farben.Kurve, 1)).Color;
            dc.DrawGeometry(new LinearGradientBrush(Color.FromArgb(110, f.R, f.G, f.B), Color.FromArgb(18, f.R, f.G, f.B), 90), null, v);
        } else dc.DrawGeometry(null, Toene.Stift(Toene.P(Farben.Kurve, 0.28), 5), g);
        dc.DrawGeometry(null, Toene.Stift(Toene.P(Stil.Retro ? 0x00FF40 : Stil.Schlicht ? 0x0067C0 : 0xF3FFF6, 1), Stil.Polar ? 1.7 : 2), g);
        Point e = new Point(Links + b, boden - h * Aktuell / max);
        if (Stil.Polar) dc.DrawEllipse(Toene.P(Farben.Kurve, 0.30), null, e, 8, 8); dc.DrawEllipse(Toene.P(Stil.Retro ? 0x00FF40 : Stil.Schlicht ? 0x0067C0 : 0xFFFFFF, 1), null, e, 3.4, 3.4);
        Schrift.Zeile(dc, this, "vor 30 s", 12, true, false, schrift, new Rect(Links, boden + 2, 90, 17), -1); Schrift.Zeile(dc, this, "jetzt", 12, true, false, schrift, new Rect(Links + b - 60, boden + 2, 60 + Rechts - 4, 17), 1);
    }
    static readonly double[] abfall = Abfall();
    static double[] Abfall() { double[] a = new double[260]; for (int i = 0; i < a.Length; i++) a[i] = Math.Exp(-i / 100.0 * 1.55); return a; }
    // Ein Punkt je logischer Einheit genuegt, Polarlicht ist weich. Kostet deutlich unter einer Millisekunde.
    void Rechne(int n, int hoch, double h, double boden, double max) {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        if (bild == null || bild.PixelWidth != n || bild.PixelHeight != hoch) { bild = new WriteableBitmap(n, hoch, 96, 96, PixelFormats.Pbgra32, null); puffer = new byte[n * hoch * 4]; }
        Array.Clear(puffer, 0, puffer.Length); int start = Punkte - werte.Count;
        for (int x = 0; x < n; x++) {
            double q = (double)x / (n - 1) * (Punkte - 1) - start; if (q < 0) continue; int i = (int)q; double f = q - i, w = werte[i] + (werte[Math.Min(i + 1, werte.Count - 1)] - werte[i]) * f;
            // Strahlen haengen an der Zeit der Messung und wandern mit ihr nach links
            double y = boden - h * w / max, wo = x + zeit * n / 30, a = Rauschen.Wert(wo / 2.6, zeit * 0.7, 5), gr = Rauschen.Wert(wo / 17, zeit * 0.35, 6);
            double saum = Math.Min(1, x / 26.0 + 0.1) * Math.Min(1, q / 14), kraft = saum * (0.18 + 1.05 * a * a) * (0.35 + 0.9 * gr), lang = (12 + 62 * gr * gr + 26 * a) * (0.45 + 0.55 * Math.Min(1, w / max + 0.15));
            for (int j = Math.Max(0, (int)(y - 2.4 * lang)); j <= boden; j++) {
                double d = y - j, k, r, g, bl; Licht c;
                if (d >= 0) { double v = d / lang; k = kraft * abfall[(int)(v * 100)] * Math.Min(1, (2.4 - v) * 1.4) * Math.Min(1, j / 40.0); c = v < 0.5 ? Licht.Misch(Farben.Unten, Farben.Mitte, v * 2) : Licht.Misch(Farben.Mitte, Farben.Oben, Math.Min(1, (v - 0.5) * 1.1)); }
                else { k = kraft * 0.26 * Math.Exp(d / 6) + saum * 0.045 * (1 + d / h); c = Farben.Mitte; }
                r = Farbe.Schnell(c.R * k); g = Farbe.Schnell(c.G * k); bl = Farbe.Schnell(c.B * k);
                int o = (j * n + x) * 4; double m = Math.Max(r, Math.Max(g, bl)); puffer[o] = (byte)(bl * 235); puffer[o + 1] = (byte)(g * 235); puffer[o + 2] = (byte)(r * 235); puffer[o + 3] = (byte)(m * 235);
            }
        }
        bild.WritePixels(new Int32Rect(0, 0, n, hoch), puffer, n * 4, 0);
        RechenMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }
}

// Norbert steht im Bild: ganze Pixel, aber im Licht der Nacht. Die Zeichnung selbst kommt unveraendert aus Norbert.cs.
public class NorbertFigur : FrameworkElement, IBewegt {
    Laune laune = Laune.Bereit; int nr, letzte = -1; public bool WarmesLicht; public event EventHandler Gestreichelt;
    public NorbertFigur() { Cursor = Stil.Retro ? Cursors.Arrow : Cursors.Hand; System.Windows.Automation.AutomationProperties.SetName(this, "Norbert"); }
    public Laune Laune { get { return laune; } set { if (laune == value) return; laune = value; nr = 0; InvalidateVisual(); } }
    public int Bild { get { return nr; } set { nr = value; InvalidateVisual(); } }
    public void Schritt(double t) { int n = (int)(t * 10); if (n == letzte) return; letzte = n; nr = (nr + 1) % 36000; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { if (Gestreichelt != null) Gestreichelt(this, EventArgs.Empty); e.Handled = true; }
    protected override void OnRender(DrawingContext dc) {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); if (Schrift.Unsichtbar) return;
        double s = Schrift.Dichte; int f = Math.Max(1, (int)(ActualWidth * s / NorbertZeichner.Breite + 0.25)), b = NorbertZeichner.Breite, h = NorbertZeichner.Hoehe;
        byte[] quelle = new byte[b * h * 4], ziel = new byte[b * f * h * f * 4];
        using (System.Drawing.Bitmap g = NorbertZeichner.Zeichne(laune, nr)) {
            System.Drawing.Imaging.BitmapData d = g.LockBits(new System.Drawing.Rectangle(0, 0, b, h), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, quelle, 0, quelle.Length); g.UnlockBits(d);
        }
        for (int y = 0; y < h; y++) for (int x = 0; x < b; x++) {
            int o = (y * b + x) * 4; if (quelle[o + 3] == 0) continue;
            // Nachtlicht: oben gruenlich vom Polarlicht, unten blau, rechts warm von der Lampe
            double oben = 1 - y / (double)h, warm = WarmesLicht ? Math.Max(0, (x - 30) / 34.0) * Math.Max(0, 1 - Math.Abs(y - 44) / 26.0) : 0;
            double r = 0.93 + 0.03 * oben + 0.10 * warm, gr = 0.96 + 0.03 * oben - 0.05 * warm, bl = 1.0 - 0.02 * oben - 0.26 * warm; if (Stil.Schlicht) r = gr = bl = 1;
            byte pr = (byte)Math.Min(quelle[o + 3], quelle[o + 2] * r), pg = (byte)Math.Min(quelle[o + 3], quelle[o + 1] * gr), pb = (byte)Math.Min(quelle[o + 3], quelle[o] * bl);
            for (int j = 0; j < f; j++) for (int i = 0; i < f; i++) { int z = ((y * f + j) * b * f + x * f + i) * 4; ziel[z] = pb; ziel[z + 1] = pg; ziel[z + 2] = pr; ziel[z + 3] = quelle[o + 3]; }
        }
        double w = b * f / s, k = h * f / s, x0 = Math.Round((ActualWidth - w) / 2 * s) / s, y0 = Math.Round((ActualHeight - 4 - k) * s) / s;
        RadialGradientBrush sch = new RadialGradientBrush(Color.FromArgb((byte)(Stil.Schlicht ? 60 : 150), 6, 32, 58), Color.FromArgb(0, 6, 32, 58)); dc.DrawEllipse(sch, null, new Point(ActualWidth / 2 - 4, ActualHeight - 4), w * 0.46, 6.5);
        BitmapSource q = BitmapSource.Create(b * f, h * f, 96 * s, 96 * s, PixelFormats.Pbgra32, null, ziel, b * f * 4); dc.DrawImage(q, new Rect(x0, y0, w, k));
    }
}

// Sprechblase aus festem Schnee
public class Schneeblase : FrameworkElement {
    readonly Lager lager; string text = ""; public Point? Zipfel = new Point(-13, 24); public double Hoechstens = 288; public bool Warnung;
    public Schneeblase() { lager = new Lager(this); IsHitTestVisible = false; }
    public string Text { get { return text; } set { if (text == value) return; text = value; System.Windows.Automation.AutomationProperties.SetName(this, value); InvalidateVisual(); } }
    protected override void OnRender(DrawingContext dc) {
        if (Stil.Retro) { Schrift.Zeile(dc, this, text, 13, false, Warnung, Warnung ? Toene.P(0x9A1C00, 1) : Toene.Text, new Rect(8, 0, ActualWidth - 16, ActualHeight), -1); return; }     // Statusleiste
        double w = Schrift.Satz(text, 13.5, false, true, Toene.Tinte).Width; double b = Math.Min(Hoechstens, Math.Ceiling(w / 6) * 6 + 34);
        lager.Zeichne(dc, new Rect(0, 0, b, ActualHeight), Art.Schnee, 9, Zipfel);
        Schrift.Zeile(dc, this, text, 13.5, false, true, Warnung ? Toene.P(0x7A1F00, 1) : Toene.Tinte, new Rect(14, 0, b - 28, ActualHeight), 0);
    }
}

// Der eine grosse Schalter: eine Lampe, eingefroren im Eisblock. Bernstein heisst bereit, Glut heisst laeuft.
public class Lampenblock : Button, IBewegt {
    readonly Lager lager; bool laeuft; string text = "Start", taste = "F6"; double puls;
    public Lampenblock() { lager = new Lager(this); Template = null; FocusVisualStyle = null; Cursor = Stil.Retro ? Cursors.Arrow : Cursors.Hand; }
    public bool Laeuft { get { return laeuft; } set { laeuft = value; InvalidateVisual(); } }
    public string Text { get { return text; } set { if (text == value) return; text = value; System.Windows.Automation.AutomationProperties.SetName(this, value); InvalidateVisual(); } }
    public string Taste { get { return taste; } set { taste = value; InvalidateVisual(); } }
    public void Schritt(double t) { double n = laeuft && !Stil.Schlicht ? 0.5 + 0.5 * Math.Sin(t * 4.2) : 0; if (Math.Abs(n - puls) > 0.02) { puls = n; InvalidateVisual(); } }
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e) { base.OnPropertyChanged(e); if (e.Property == IsMouseOverProperty || e.Property == IsPressedProperty || e.Property == IsKeyboardFocusedProperty) InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc) {
        double b = ActualWidth, h = ActualHeight; Rect r = new Rect(0, 0, b, h); dc.DrawRectangle(Brushes.Transparent, null, r);
        if (Stil.Retro) { Retro.Startleiste(dc, this, RenderSize, text, taste, laeuft, IsMouseOver, IsPressed, IsKeyboardFocused); return; }
        lager.Zeichne(dc, r, laeuft ? Art.Glut : Art.Laterne, 13, null); Brush f = laeuft ? Toene.TinteGlut : Toene.TinteWarm;
        if (!Stil.Schlicht && (puls > 0 || IsMouseOver)) { RadialGradientBrush g = new RadialGradientBrush(Color.FromArgb((byte)(70 * puls + (IsMouseOver ? 60 : 0)), 255, 244, 214), Color.FromArgb(0, 255, 244, 214)); dc.DrawRoundedRectangle(g, null, new Rect(10, 9, b - 20, h - 18), 6, 6); }
        if (IsPressed) dc.PushTransform(new TranslateTransform(0, 1.5));
        bool lang = text.Length > 6; double g0 = lang ? 25 : 32, w = Schrift.Satz(text, g0, true, true, f).Width, x = Math.Max(24, (b - 62 - w - 30) / 2);
        Bildchen.Zeichne(dc, laeuft ? Zeichen.Stopp : Zeichen.Start, new Point(x + 9, h / 2), f, 1.35);
        Schrift.Zeile(dc, this, text, g0, true, true, f, new Rect(x + 32, 0, w + 4, h), -1);
        // Tastenkappe, in den Block geschnitten
        Rect k = new Rect(b - 68, h / 2 - 16, 44, 32); dc.DrawRoundedRectangle(Toene.P(0xFFFFFF, 0.34), Toene.Stift(f, 1.5), k, 7, 7); dc.DrawLine(Toene.Stift(Toene.P(0xFFFFFF, 0.85), 1.4), new Point(k.X + 7, k.Y + 2.6), new Point(k.Right - 7, k.Y + 2.6));
        Schrift.Zeile(dc, this, taste, 17, true, true, f, k, 0);
        if (IsPressed) dc.Pop();
        if (IsKeyboardFocused) dc.DrawRoundedRectangle(null, Toene.Stift(Toene.Licht, 2), new Rect(-4, -4, b + 8, h + 8), 12, 12);
    }
}

public class Schneefall : FrameworkElement, IBewegt {
    double zeit = 40; public int Flocken = 34; public double Boden = 300;
    static readonly Brush[] weiss = { Toene.P(0xEAFBFF, 0.35), Toene.P(0xEAFBFF, 0.55), Toene.P(0xFFFFFF, 0.8) };
    public Schneefall() { IsHitTestVisible = false; }
    public void Schritt(double t) { if (!Stil.Polar) return; zeit = 40 + t; InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc) {
        if (!Stil.Polar) return;
        for (int i = 0; i < Flocken; i++) {
            double nah = Rauschen.Zufall(i, 1, 9), tempo = 7 + 15 * nah, y = (Rauschen.Zufall(i, 2, 9) * Boden + zeit * tempo) % Boden, x = (Rauschen.Zufall(i, 3, 9) * 500 + zeit * 4 * nah + 9 * Math.Sin(zeit * 0.6 + i)) % 480 - 10;
            dc.DrawEllipse(weiss[i % 3], null, new Point(x, y), 0.5 + 1.1 * nah, 0.5 + 1.1 * nah);
        }
    }
}

// Glasrohr, das sich mit Polarlicht fuellt
public class Lichtrohr : FrameworkElement {
    readonly Lager lager; double anteil; public bool Warm, Mulde = true;
    public Lichtrohr() { lager = new Lager(this); IsHitTestVisible = false; }
    public double Anteil { get { return anteil; } set { double w = Math.Max(0, Math.Min(1, value)); if (w == anteil) return; anteil = w; InvalidateVisual(); } }
    protected override void OnRender(DrawingContext dc) {
        if (Stil.Retro) { Retro.Balken(dc, new Rect(RenderSize), anteil, Warm); return; }
        double b = ActualWidth, h = ActualHeight; lager.Zeichne(dc, new Rect(0, 0, b, h), Art.Mulde, h / 2, null); if (anteil <= 0) return;
        double w = Math.Max(h - 4, (b - 4) * anteil), r = (h - 4) / 2; Rect f = new Rect(2, 2, w, h - 4);
        if (Stil.Schlicht) { dc.DrawRectangle(Toene.P(Warm ? 0xD9534F : 0x06B025, 1), null, f); return; }
        LinearGradientBrush g = Warm ? new LinearGradientBrush(Color.FromRgb(0xD9, 0x4B, 0x3E), Color.FromRgb(0xFF, 0x9A, 0x6B), 0) : new LinearGradientBrush(Color.FromRgb(0x1C, 0x8F, 0x86), Color.FromRgb(0x8D, 0xFF, 0xBE), 0);
        dc.DrawRoundedRectangle(g, null, f, r, r);
        dc.DrawRoundedRectangle(Toene.P(0xFFFFFF, 0.42), null, new Rect(5, 3, Math.Max(1, w - 6), Math.Max(1, (h - 4) * 0.28)), 1.5, 1.5);
        Point k = new Point(2 + w - r, h / 2); dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(200, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)), null, k, h * 0.8, h * 0.8);
    }
}

public class Tag { public string Name; public long Klicks; }
// Sieben Tage als Eiszapfen: je laenger, desto mehr Klicks
public class Zapfenwoche : FrameworkElement {
    public Tag[] Tage = new Tag[0]; public Func<long, string> Kurz = delegate(long n) { return n.ToString("N0", CultureInfo.GetCultureInfo("de-DE")); };
    public Zapfenwoche() { IsHitTestVisible = false; }
    static void Splitter(DrawingContext dc, double x, double y, double l, double r, bool heute) {
        StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext c = g.Open()) { c.BeginFigure(new Point(x - r, y), true, true); c.BezierTo(new Point(x - r * 0.7, y + l * 0.4), new Point(x - r * 0.3, y + l * 0.7), new Point(x, y + l), true, true); c.BezierTo(new Point(x + r * 0.4, y + l * 0.7), new Point(x + r * 0.8, y + l * 0.4), new Point(x + r, y), true, true); }
        g.Freeze(); dc.DrawGeometry(Toene.P(heute ? 0x8DEBB8 : 0x8FD3E4, 0.5), Toene.Stift(Toene.P(0xEFFEFF, 0.5), 0.7), g);
    }
    protected override void OnRender(DrawingContext dc) {
        if (Tage.Length == 0) return; double feld = ActualWidth / Tage.Length, kante = 21, platz = ActualHeight - kante - 24; long max = 1; foreach (Tag t in Tage) max = Math.Max(max, t.Klicks);
        for (int i = 0; i < Tage.Length; i++) {
            bool heute = i == Tage.Length - 1; double m = feld * (i + 0.5), l = platz * Tage[i].Klicks / max, w = feld * 0.25;
            Schrift.Zeile(dc, this, Tage[i].Name, 12.5, false, heute, heute ? Toene.Licht : Toene.Leise, new Rect(feld * i, 0, feld, 17), 0);
            if (!Stil.Polar) {      // schlichte Balken von unten
                double hb = Math.Max(2, (platz + 4) * Tage[i].Klicks / max), unten = ActualHeight - 2;
                Brush fb = Stil.Schlicht ? Toene.P(Stil.Retro ? heute ? 0x316AC5 : 0x9DB9EB : heute ? 0x0078D7 : 0x8FC1EA, 1) : Toene.P(heute ? 0xA6FFCB : 0x7CC4D6, heute ? 0.95 : 0.7);
                dc.DrawRoundedRectangle(fb, Stil.Retro ? Toene.Stift(Toene.P(0x003C74, 1), 1) : null, new Rect(m - feld * 0.27, unten - hb, feld * 0.54, hb), Stil.Schlicht ? 0 : 3, Stil.Schlicht ? 0 : 3);
                Schrift.Zeile(dc, this, Tage[i].Klicks == 0 ? "0" : Kurz(Tage[i].Klicks), 12.5, true, heute, heute ? Toene.Licht : Toene.Text, new Rect(feld * i, unten - hb - 18, feld, 17), 0);
                continue;
            }
            if (l > 0 && !Schrift.Unsichtbar) {
                l = Math.Max(5, l); Splitter(dc, m - 11, kante, l * 0.30 + 2, 2.6, heute); Splitter(dc, m + 10.5, kante, l * 0.42 + 2, 3.2, heute); Splitter(dc, m + 17, kante, l * 0.18 + 2, 2.2, heute);
                StreamGeometry g = new StreamGeometry(); double r = Math.Min(w, 5 + l * 0.12);
                using (StreamGeometryContext c = g.Open()) {
                    c.BeginFigure(new Point(m - r - 3, kante), true, true); c.BezierTo(new Point(m - r, kante + 2), new Point(m - r * 0.92, kante + l * 0.28), new Point(m - r * 0.62, kante + l * 0.46), true, true);
                    c.BezierTo(new Point(m - r * 0.52, kante + l * 0.62), new Point(m - r * 0.24, kante + l * 0.8), new Point(m, kante + l), true, true);
                    c.BezierTo(new Point(m + r * 0.2, kante + l * 0.78), new Point(m + r * 0.66, kante + l * 0.6), new Point(m + r * 0.7, kante + l * 0.4), true, true);
                    c.BezierTo(new Point(m + r * 0.96, kante + l * 0.24), new Point(m + r, kante + 2), new Point(m + r + 3, kante), true, true);
                }
                g.Freeze(); LinearGradientBrush f = new LinearGradientBrush(); f.StartPoint = new Point(0, 0); f.EndPoint = new Point(1, 0.12);
                Color a = heute ? Color.FromArgb(245, 0xE4, 0xFF, 0xEC) : Color.FromArgb(235, 0xE8, 0xFB, 0xFF), n = heute ? Color.FromArgb(205, 0x3F, 0xC9, 0x8E) : Color.FromArgb(150, 0x4F, 0xB0, 0xC8), z = heute ? Color.FromArgb(240, 0xA9, 0xFF, 0xCB) : Color.FromArgb(215, 0xA8, 0xE4, 0xF0);
                f.GradientStops.Add(new GradientStop(n, 0)); f.GradientStops.Add(new GradientStop(a, 0.3)); f.GradientStops.Add(new GradientStop(n, 0.55)); f.GradientStops.Add(new GradientStop(z, 0.85)); f.GradientStops.Add(new GradientStop(n, 1));
                dc.DrawGeometry(f, Toene.Stift(Toene.P(0xEFFEFF, 0.75), 0.9), g);
                dc.PushClip(g); for (int k = 0; k < 3; k++) { double y = kante + l * (0.2 + 0.24 * k); dc.DrawLine(Toene.Stift(Toene.P(0xFFFFFF, 0.4), 0.9), new Point(m - r, y), new Point(m + r, y + 2.5)); } dc.Pop();
            }
            Schrift.Zeile(dc, this, Tage[i].Klicks == 0 ? "0" : Kurz(Tage[i].Klicks), 12.5, true, heute, heute ? Toene.Licht : Toene.Text, new Rect(feld * i, kante + l + 3, feld, 17), 0);
        }
        // Schneebrett, an dem die Zapfen haengen
        if (Schrift.Unsichtbar || !Stil.Polar) return; StreamGeometry s = new StreamGeometry();
        using (StreamGeometryContext c = s.Open()) { c.BeginFigure(new Point(0, kante - 2), true, true); for (double x = 4; x <= ActualWidth; x += 4) c.LineTo(new Point(x, kante - 2.6 + 1.6 * (Rauschen.Wert(x / 21, 3, 7) - 0.5)), true, true); for (double x = ActualWidth; x >= 0; x -= 4) c.LineTo(new Point(x, kante + 2 + 2.6 * Rauschen.Wert(x / 9, 4, 7)), true, true); }
        s.Freeze(); dc.DrawGeometry(new LinearGradientBrush(Color.FromRgb(0xFB, 0xFF, 0xFF), Color.FromRgb(0x9F, 0xCF, 0xDE), 90), null, s);
    }
}

public class Fund { public string Name, Text, Wann, Kurz; public double Fortschritt; public Zeichen Symbol; public bool Frei { get { return Fortschritt >= 1; } } }
// Erfolge stecken im Eis. Der Fortschritt taut die Zelle von unten her auf.
public class Fundkammer : FrameworkElement {
    readonly Lager lager; public readonly List<Fund> Alle = new List<Fund>(); int gewaehlt, unter = -1; public int Spalten = 9; public event EventHandler Geaendert;
    public Fundkammer() { lager = new Lager(this); Focusable = true; FocusVisualStyle = null; Cursor = Stil.Retro ? Cursors.Arrow : Cursors.Hand; }
    public int Gewaehlt { get { return gewaehlt; } set { if (value < 0 || value >= Alle.Count) return; gewaehlt = value; InvalidateVisual(); if (Geaendert != null) Geaendert(this, EventArgs.Empty); } }
    Rect Feld(int i) { double l = 5, b = Math.Floor((ActualWidth - l * (Spalten - 1)) / Spalten); return new Rect(Math.Round((i % Spalten) * (ActualWidth + l) / Spalten), (i / Spalten) * (b + l), b, b); }
    int Bei(Point p) { for (int i = 0; i < Alle.Count; i++) if (Feld(i).Contains(p)) return i; return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int n = Bei(e.GetPosition(this)); if (n != unter) { unter = n; InvalidateVisual(); } }
    protected override void OnMouseLeave(MouseEventArgs e) { unter = -1; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); Gewaehlt = Bei(e.GetPosition(this)); e.Handled = true; }
    protected override void OnKeyDown(KeyEventArgs e) { int d = e.Key == Key.Left ? -1 : e.Key == Key.Right ? 1 : e.Key == Key.Up ? -Spalten : e.Key == Key.Down ? Spalten : 0; if (d != 0) { Gewaehlt += d; e.Handled = true; } }
    protected override void OnRender(DrawingContext dc) {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        for (int i = 0; i < Alle.Count; i++) {
            Fund f = Alle[i]; Rect r = Feld(i); lager.Zeichne(dc, r, f.Frei ? Art.ZelleFrei : Art.Zelle, 7, null);
            if (!f.Frei && f.Fortschritt > 0.01) {
                double h = (r.Height - 4) * f.Fortschritt; dc.PushClip(new RectangleGeometry(new Rect(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), 5, 5));
                dc.DrawRectangle(Toene.P(Stil.Schlicht ? 0xBDE3BB : 0x18745F, 0.85), null, new Rect(r.X, r.Bottom - 2 - h, r.Width, h)); Pen m = Toene.Stift(Toene.Licht, 1.5); double my = r.Bottom - 2 - h; dc.DrawLine(m, new Point(r.X + 2, my), new Point(r.X + 5, my)); dc.DrawLine(m, new Point(r.Right - 5, my), new Point(r.Right - 2, my)); dc.Pop();
            }
            Brush b = f.Frei ? Toene.Tinte : Toene.Text;
            if (f.Kurz != null && f.Symbol == Zeichen.Ohne) Schrift.Zeile(dc, this, f.Kurz, f.Kurz.Length > 3 ? 13 : 15, true, true, b, r, 0);
            else if (f.Kurz != null) { Bildchen.Zeichne(dc, f.Symbol, new Point(r.X + r.Width / 2, r.Y + 13), b, 0.8); Schrift.Zeile(dc, this, f.Kurz, 12, true, true, b, new Rect(r.X, r.Y + 21, r.Width, 17), 0); }
            else Bildchen.Zeichne(dc, f.Symbol, new Point(r.X + r.Width / 2, r.Y + r.Height / 2), b, 1.15);
            if (Stil.Retro) { if (i == gewaehlt || i == unter) dc.DrawRectangle(null, Toene.Stift(Toene.P(i == gewaehlt ? 0x316AC5 : 0xF2A83B, 1), 2), r); continue; }
            if (i == gewaehlt || i == unter) { Rect g = r; g.Inflate(2, 2); dc.DrawRoundedRectangle(null, Toene.Stift(Stil.Schlicht ? Toene.P(0x0078D7, i == gewaehlt ? 1 : 0.5) : i == gewaehlt ? Toene.P(0xFFFFFF, 1) : Toene.P(0xD5F7FF, 0.6), 1.8), g, 8.5, 8.5); }
        }
    }
}

// Klicktest: jeder Klick schlaegt einen Riss in die Eisplatte.
public class Hackeis : Button {
    readonly Lager lager; int schlaege; string text = "Klick mich!"; readonly List<Geometry> risse = new List<Geometry>(); double breit;
    public Hackeis() { lager = new Lager(this); Template = null; FocusVisualStyle = null; Cursor = Stil.Retro ? Cursors.Arrow : Cursors.Hand; ClickMode = ClickMode.Press; }
    public int Schlaege { get { return schlaege; } set { schlaege = value; InvalidateVisual(); } }
    public string Text { get { return text; } set { text = value; System.Windows.Automation.AutomationProperties.SetName(this, value); InvalidateVisual(); } }
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e) { base.OnPropertyChanged(e); if (Stil.Retro && (e.Property == IsMouseOverProperty || e.Property == IsPressedProperty || e.Property == IsKeyboardFocusedProperty)) InvalidateVisual(); }
    void Baue() {
        breit = ActualWidth; risse.Clear();
        for (int i = 0; i < 40; i++) {
            Random z = new Random(i * 31 + 7); double x = 14 + (ActualWidth - 28) * z.NextDouble(), y = 12 + (ActualHeight - 24) * z.NextDouble(); StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext c = g.Open()) for (int k = 0, n = 4 + z.Next(3); k < n; k++) {
                double w = k * 2 * Math.PI / n + z.NextDouble(), px = x, py = y, l = 6 + 15 * z.NextDouble(); c.BeginFigure(new Point(x, y), false, false);
                for (int j = 0; j < 3; j++) { w += (z.NextDouble() - 0.5) * 0.9; px += Math.Cos(w) * l / 2; py += Math.Sin(w) * l / 2; c.LineTo(new Point(px, py), true, true); }
            }
            g.Freeze(); risse.Add(g);
        }
    }
    protected override void OnRender(DrawingContext dc) {
        double b = ActualWidth, h = ActualHeight; Rect r = new Rect(0, 0, b, h); dc.DrawRectangle(Brushes.Transparent, null, r); if (breit != b) Baue();
        if (Stil.Retro) { Retro.Knopf(dc, r, IsEnabled, IsMouseOver, IsPressed, true, IsKeyboardFocused); Schrift.Zeile(dc, this, text, 22, true, true, Toene.Text, r, 0); return; }
        lager.Zeichne(dc, r, Art.Hell, 12, null); dc.PushClip(new RectangleGeometry(new Rect(5, 4, b - 10, h - 8), 9, 9));
        Pen dunkel = Toene.Stift(Toene.P(0x2A7D98, 0.75), 1), hell = Toene.Stift(Toene.P(0xFFFFFF, 0.95), 0.9);
        for (int i = 0; i < (Stil.Schlicht ? 0 : Math.Min(schlaege, risse.Count)); i++) { dc.DrawGeometry(null, dunkel, risse[i]); dc.PushTransform(new TranslateTransform(0.8, 1)); dc.DrawGeometry(null, hell, risse[i]); dc.Pop(); }
        dc.Pop(); double w = Schrift.Satz(text, 25, true, true, Toene.Tinte).Width + 44;
        if (schlaege > 0 && !Stil.Schlicht) { RadialGradientBrush g = new RadialGradientBrush(); g.GradientStops.Add(new GradientStop(Color.FromArgb(255, 0xD6, 0xF4, 0xF8), 0)); g.GradientStops.Add(new GradientStop(Color.FromArgb(235, 0xD0, 0xF1, 0xF6), 0.55)); g.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0xD0, 0xF1, 0xF6), 1)); dc.DrawEllipse(g, null, new Point(b / 2, h / 2), w * 0.72, h * 0.62); }
        Schrift.Zeile(dc, this, text, 25, true, true, Toene.Tinte, r, 0);
        if (IsKeyboardFocused) dc.DrawRoundedRectangle(null, Toene.Stift(Toene.Licht, 2), new Rect(-3, -3, b + 6, h + 6), 12, 12);
    }
}
}
