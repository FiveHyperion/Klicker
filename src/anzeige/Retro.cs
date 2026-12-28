// Theme Retro: Fenster im Stil von Windows XP. Alles wird selbst gezeichnet, keine fremden Bilder.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Eis {
public static class Retro {
    public const double Leistenhoehe = 28;
    public static readonly Brush Grund = Toene.P(0xECE9D8, 1), Blau = Toene.P(0x0046D5, 1), Auswahl = Toene.P(0x316AC5, 1), Weiss = Toene.P(0xFFFFFF, 1);
    static readonly Pen feldrand = Toene.Stift(Toene.P(0x7F9DB9, 1), 1), knopfrand = Toene.Stift(Toene.P(0x003C74, 1), 1), gruppe = Toene.Stift(Toene.P(0xC9C7B6, 1), 1), seitenrand = Toene.Stift(Toene.P(0x919B9C, 1), 1);
    static readonly Brush knopf = Lauf(0xFFFFFF, 0xF3F2EC, 0xDAD6C9), gewaehlt = Lauf(0xE3EDFC, 0xD3E2FA, 0xB9D0F3), start = Lauf(0x3A8438, 0x2F7D2F, 0x256425), stopp = Lauf(0xD0503A, 0xB03420, 0x8E2414), frei = Lauf(0xE6F6E1, 0xD2EDC9, 0xBCDFB1);
    static readonly Brush leiste = Lauf(0x3C8CF8, 0x0A5BE0, 0x0048CE), leisteAus = Lauf(0x9DB9EB, 0x7A96DF, 0x7189CF), zu = Lauf(0xF0A088, 0xDA4A26, 0xB02E10), klein = Lauf(0x86AEF7, 0x3B70E8, 0x1E4FC8);

    static Brush Lauf(int oben, int mitte, int unten) {
        LinearGradientBrush b = new LinearGradientBrush(); b.StartPoint = new Point(0, 0); b.EndPoint = new Point(0, 1); int[] f = { oben, mitte, unten };
        for (int i = 0; i < 3; i++) b.GradientStops.Add(new GradientStop(((SolidColorBrush)Toene.P(f[i], 1)).Color, i * 0.5));
        b.Freeze(); return b;
    }
    public static void Flaeche(DrawingContext dc, Rect r, Art art) {
        switch (art) {
            case Art.Hell: dc.DrawRoundedRectangle(gewaehlt, knopfrand, r, 3, 3); break;
            case Art.Mulde: dc.DrawRectangle(Weiss, feldrand, r); break;
            case Art.Laterne: dc.DrawRoundedRectangle(start, Toene.Stift(Toene.P(0x1E5220, 1), 1), r, 4, 4); break;
            case Art.Glut: dc.DrawRoundedRectangle(stopp, Toene.Stift(Toene.P(0x6E1A0D, 1), 1), r, 4, 4); break;
            case Art.Schnee: dc.DrawRectangle(Toene.P(0xFFFFE1, 1), Toene.Stift(Toene.P(0x8A8878, 1), 1), r); break;
            case Art.Zelle: dc.DrawRectangle(Weiss, gruppe, r); break;
            case Art.ZelleFrei: dc.DrawRectangle(frei, Toene.Stift(Toene.P(0x4E8F45, 1), 1), r); break;
            default: dc.DrawRoundedRectangle(knopf, knopfrand, r, 3, 3); break;
        }
    }
    // Karteiseite unter den Reitern, darauf die Gruppenrahmen
    public static void Seite(DrawingContext dc, Buehne b) {
        dc.DrawRectangle(Grund, null, new Rect(b.RenderSize));
        dc.DrawRectangle(Toene.P(0xFCFCFE, 1), seitenrand, new Rect(7.5, 38.5, 445, 674));
        foreach (Scheibe s in b.Jetzt.Scheiben) dc.DrawRoundedRectangle(null, gruppe, new Rect(s.Ort.X + 2.5, s.Ort.Y + 0.5, s.Ort.Width - 5, s.Ort.Height - 5), 4, 4);
    }
    public static void Reiter(DrawingContext dc, Rect r, bool an, bool maus) {
        double oben = an ? r.Y : r.Y + 2; Rect k = new Rect(r.X + 0.5, oben + 0.5, r.Width - 1, r.Bottom - oben - (an ? 0 : 1));
        dc.DrawRectangle(an ? Toene.P(0xFCFCFE, 1) : knopf, null, k);
        dc.DrawLine(seitenrand, k.BottomLeft, k.TopLeft); dc.DrawLine(seitenrand, k.TopLeft, k.TopRight); dc.DrawLine(seitenrand, k.TopRight, k.BottomRight);
        if (an || maus) dc.DrawRectangle(Toene.P(0xE68B2C, 1), null, new Rect(k.X - 0.5, k.Y - 0.5, k.Width + 1, 3));
    }
    // Schwarzes Raster wie im alten Task-Manager, wandert mit den Messwerten nach links
    public static void Raster(DrawingContext dc, Rect r, int schritte) {
        dc.DrawRectangle(Brushes.Black, feldrand, new Rect(r.X + 0.5, r.Y + 0.5, r.Width - 1, r.Height - 1)); Pen g = Toene.Stift(Toene.P(0x006A35, 1), 1);
        for (double y = r.Bottom - 12.5; y > r.Y + 2; y -= 12) dc.DrawLine(g, new Point(r.X + 1.5, y), new Point(r.Right - 1.5, y));
        for (double x = r.Right - 2.5 - (schritte * 0.9) % 12; x > r.X + 2; x -= 12) dc.DrawLine(g, new Point(Math.Round(x) + 0.5, r.Y + 1.5), new Point(Math.Round(x) + 0.5, r.Bottom - 1.5));
    }
    // Fortschritt aus Bloecken
    public static void Balken(DrawingContext dc, Rect r, bool warm) {
        Brush b = Toene.P(warm ? 0xD8553C : 0x3DBE3D, 1); for (double x = r.X; x < r.Right - 1; x += 9) dc.DrawRectangle(b, null, new Rect(x, r.Y + 0.5, Math.Min(7, r.Right - x), r.Height - 1));
    }

    // Blaue Titelleiste mit Verkleinern und Schliessen
    public class Leiste : Canvas {
        class Feld : Button {
            readonly bool schliessen;
            public Feld(bool s) { schliessen = s; Template = null; Focusable = false; Width = Height = 21; System.Windows.Automation.AutomationProperties.SetName(this, s ? "Schlie\u00dfen" : "Verkleinern"); }
            protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e) { base.OnPropertyChanged(e); if (e.Property == IsMouseOverProperty || e.Property == IsPressedProperty) InvalidateVisual(); }
            protected override void OnRender(DrawingContext dc) {
                Rect r = new Rect(0.5, 0.5, 20, 20); dc.DrawRoundedRectangle(schliessen ? zu : klein, Toene.Stift(Weiss, 1), r, 3, 3);
                if (IsMouseOver) dc.DrawRoundedRectangle(Toene.P(IsPressed ? 0x000000 : 0xFFFFFF, 0.2), null, r, 3, 3);
                Pen p = Toene.Stift(Weiss, 2.2); if (!schliessen) { dc.DrawLine(p, new Point(6, 15), new Point(12, 15)); return; }
                dc.DrawLine(p, new Point(6, 6), new Point(15, 15)); dc.DrawLine(p, new Point(15, 6), new Point(6, 15));
            }
        }
        bool aktiv = true; public readonly Button Klein = new Feld(false), Zu = new Feld(true);
        public Leiste() { Height = Leistenhoehe; VerticalAlignment = VerticalAlignment.Top; SetLeft(Klein, 410); SetTop(Klein, 4); SetLeft(Zu, 434); SetTop(Zu, 4); Children.Add(Klein); Children.Add(Zu); }
        public bool Aktiv { set { if (aktiv == value) return; aktiv = value; InvalidateVisual(); } }
        protected override void OnRender(DrawingContext dc) {
            dc.DrawRectangle(aktiv ? leiste : leisteAus, null, new Rect(RenderSize)); if (Stil.Symbol != null) dc.DrawImage(Stil.Symbol, new Rect(7, 6, 16, 16));
            Typeface t = new Typeface(new FontFamily("Trebuchet MS, Tahoma"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            for (int i = 1; i >= 0; i--) dc.DrawText(new FormattedText("Klicker", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, t, 14, i == 1 ? Toene.P(0x0A1E5C, 1) : Weiss, Schrift.Dichte), new Point(29 + i, 5 + i));
        }
    }
    // Blauer Rand links, rechts und unten
    public class Rahmen : FrameworkElement {
        public Rahmen() { IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext dc) {
            Brush b = Toene.P(0x0A5BE0, 1); double w = ActualWidth, h = ActualHeight; dc.DrawRectangle(b, null, new Rect(0, 0, 3, h)); dc.DrawRectangle(b, null, new Rect(w - 3, 0, 3, h)); dc.DrawRectangle(b, null, new Rect(0, h - 3, w, 3));
        }
    }
}
}
