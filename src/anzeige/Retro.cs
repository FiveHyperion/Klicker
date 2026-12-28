// Theme Retro: Fenster im Stil von Windows XP. Alles wird selbst gezeichnet, keine fremden Bilder.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Eis {
public static class Retro {
    public const double Leistenhoehe = 28;
    static Brush P(int f) { return Toene.P(f, 1); }
    static Pen S(int f) { return Toene.Stift(P(f), 1); }
    // Verlauf von oben nach unten: Farbe, Stelle in Prozent, Farbe, Stelle ...
    static Brush Lauf(params int[] f) {
        LinearGradientBrush b = new LinearGradientBrush(); b.StartPoint = new Point(0, 0); b.EndPoint = new Point(0, 1);
        for (int i = 0; i < f.Length; i += 2) b.GradientStops.Add(new GradientStop(((SolidColorBrush)P(f[i])).Color, f[i + 1] / 100.0));
        b.Freeze(); return b;
    }
    public static readonly Brush Grund = P(0xECE9D8), Auswahl = P(0x316AC5), Weiss = P(0xFFFFFF), Karte = P(0xFCFCFE), Gruen = P(0x00FF40);
    static readonly Pen feldrand = S(0x7F9DB9), knopfrand = S(0x003C74), gruppe = S(0xD0D0BF), seitenrand = S(0x919B9C), aus = S(0xC9C7BA), weissrand = S(0xFFFFFF);
    static readonly Brush knopf = Lauf(0xFFFFFF, 0, 0xECEBE5, 86, 0xD8D0C4, 100), gedrueckt = Lauf(0xCDCAC3, 0, 0xE3E3DB, 8, 0xE5E5DE, 94, 0xF2F2F1, 100), reiter = Lauf(0xFFFFFF, 0, 0xFAFAF9, 26, 0xF0F0EA, 95, 0xECEBE5, 100);
    static readonly Brush orange = Lauf(0xFFF0CF, 0, 0xFBC761, 50, 0xE5A01A, 100), blau = Lauf(0xCEE7FF, 0, 0x98B8EA, 50, 0x89ADE4, 100), frei = Lauf(0xE6F6E1, 0, 0xBCDFB1, 100);
    static readonly Brush leiste = Lauf(0x0997FF, 0, 0x0053EE, 9, 0x0050EE, 40, 0x0066FF, 88, 0x005BFF, 94, 0x003DD7, 97, 0x003DD7, 100), leisteAus = Lauf(0x7697E7, 0, 0x97B4E9, 8, 0x7996DE, 25, 0x7B99E1, 56, 0x82A9E9, 81, 0x7A93DF, 97, 0xABBAE3, 100);
    static readonly Brush zu = Lauf(0xF2A88E, 0, 0xE0532B, 35, 0xD0401A, 70, 0xA83010, 100), klein = Lauf(0x9DBDF9, 0, 0x3F78EC, 35, 0x2A62E0, 70, 0x1B48B8, 100);
    static readonly Brush band = Lauf(0x1F2F86, 0, 0x3165C4, 3, 0x3682E5, 7, 0x4490E6, 10, 0x2B68DC, 18, 0x245DDB, 50, 0x2157D7, 86, 0x1941A5, 100), ablage = Lauf(0x0C59B9, 0, 0x139EE9, 3, 0x18B5F2, 6, 0x1068BE, 16, 0x0F6AC4, 60, 0x0D5DB4, 90, 0x095BC9, 100);
    static readonly Brush start = Lauf(0x2C6E2C, 0, 0x8FCB8A, 5, 0x55A150, 12, 0x2F7D2F, 22, 0x2F7D2F, 78, 0x3B8C3B, 90, 0x1C521C, 100), stopp = Lauf(0x7A2010, 0, 0xF0A696, 5, 0xCF553F, 12, 0xB03420, 22, 0xB03420, 78, 0xC04630, 90, 0x6A1A0C, 100);
    static readonly Brush block = Lauf(0xACEDAD, 0, 0x4CDA50, 28, 0x2ED330, 45, 0x76E275, 72, 0xC6F3C6, 100), blockWarm = Lauf(0xF6B9AC, 0, 0xE0684F, 28, 0xD8553C, 45, 0xEC9583, 72, 0xFAD6CE, 100);

    static Rect Scharf(Rect r) { return new Rect(r.X + 0.5, r.Y + 0.5, Math.Max(0, r.Width - 1), Math.Max(0, r.Height - 1)); }
    static Geometry Oben(Rect r, double q, bool links) {
        StreamGeometry g = new StreamGeometry(); double l = links ? q : 0;
        using (StreamGeometryContext c = g.Open()) {
            c.BeginFigure(new Point(r.X, r.Bottom), true, true); c.LineTo(new Point(r.X, r.Y + l), false, false); if (links) c.ArcTo(new Point(r.X + q, r.Y), new Size(q, q), 0, false, SweepDirection.Clockwise, false, false);
            c.LineTo(new Point(r.Right - q, r.Y), false, false); c.ArcTo(new Point(r.Right, r.Y + q), new Size(q, q), 0, false, SweepDirection.Clockwise, false, false);
            if (links) c.LineTo(new Point(r.Right, r.Bottom), false, false); else { c.LineTo(new Point(r.Right, r.Bottom - q), false, false); c.ArcTo(new Point(r.Right - q, r.Bottom), new Size(q, q), 0, false, SweepDirection.Clockwise, false, false); }
        }
        g.Freeze(); return g;
    }
    public static void Fokus(DrawingContext dc, Rect r, bool hell) {
        Pen p = new Pen(hell ? Weiss : Brushes.Black, 1); p.DashStyle = new DashStyle(new double[] { 1, 1 }, 0.5); p.DashCap = PenLineCap.Flat; p.Freeze(); dc.DrawRectangle(null, p, r);
    }
    public static void Flaeche(DrawingContext dc, Rect r, Art art) {
        switch (art) {
            case Art.Mulde: dc.DrawRectangle(Weiss, feldrand, r); break;
            case Art.Zelle: dc.DrawRectangle(Weiss, S(0xC9C7B6), r); break;
            case Art.ZelleFrei: dc.DrawRectangle(frei, S(0x4E8F45), r); break;
            case Art.Hell: dc.DrawRoundedRectangle(knopf, knopfrand, r, 3, 3); Innen(dc, r, blau); break;
            default: dc.DrawRoundedRectangle(knopf, knopfrand, r, 3, 3); break;
        }
    }
    static void Innen(DrawingContext dc, Rect r, Brush b) { r.Inflate(-1.5, -1.5); dc.DrawRoundedRectangle(null, Toene.Stift(b, 2), r, 1.5, 1.5); }
    public static void Knopf(DrawingContext dc, Rect g, bool an, bool maus, bool druck, bool vor, bool fokus) {
        Rect r = Scharf(g); if (!an) { dc.DrawRoundedRectangle(P(0xF5F4EA), aus, r, 3, 3); return; }
        dc.DrawRoundedRectangle(druck ? gedrueckt : knopf, knopfrand, r, 3, 3); if (druck) return;
        if (maus) Innen(dc, r, orange); else if (vor || fokus) Innen(dc, r, blau);
        if (fokus) { r.Inflate(-3, -3); Fokus(dc, r, false); }
    }
    // Umschalter wie in einer Symbolleiste
    public static void Werkzeug(DrawingContext dc, Rect g, bool gewaehlt, bool maus, bool an) {
        if (!gewaehlt && !maus) { Knopf(dc, g, an, false, false, false, false); return; }
        dc.DrawRoundedRectangle(P(!an ? 0xE4E2D4 : gewaehlt ? 0xC1D2EE : 0xE0E8F6), an ? S(0x316AC5) : aus, Scharf(g), 3, 3);
    }
    // Optionsfeld: runder Kreis, gewaehlt mit gruenem Punkt
    public static void Punkt(DrawingContext dc, Point m, bool gewaehlt, bool maus, bool an) {
        dc.DrawEllipse(an ? Lauf(0xDCDCD7, 0, 0xFFFFFF, 80) : Weiss, an ? S(0x1C5180) : aus, m, 6, 6);
        if (maus && an) dc.DrawEllipse(null, Toene.Stift(orange, 2), m, 4.5, 4.5);
        if (!gewaehlt) return;
        dc.DrawEllipse(an ? new RadialGradientBrush(Color.FromRgb(0x5B, 0xD6, 0x57), Color.FromRgb(0x1E, 0x9A, 0x1C)) { GradientOrigin = new Point(0.35, 0.3) } : P(0xB5B3A6), null, m, 2.9, 2.9);
    }
    // Drehfeld mit zwei kleinen Pfeilknoepfen; dieselben Pfeile stehen in der Bildlaufleiste
    static readonly Brush pfeilgrund = Lauf(0xE6EEFC, 0, 0xC3D5FD, 45, 0xAEC8F7, 100);
    public static void Pfeilknopf(DrawingContext dc, Rect g, bool hoch, bool an) {
        dc.DrawRoundedRectangle(an ? pfeilgrund : P(0xF5F4EA), an ? S(0xA3BEF5) : aus, Scharf(g), 2, 2); double x = g.X + g.Width / 2, y = g.Y + g.Height / 2, d = hoch ? -1.5 : 1.5;
        Pen p = Toene.Stift(an ? P(0x4D6185) : P(0xB5B3A6), 1.8); dc.DrawLine(p, new Point(x - 3, y - d), new Point(x, y + d)); dc.DrawLine(p, new Point(x, y + d), new Point(x + 3, y - d));
    }
    public static void Laufleiste(DrawingContext dc, Rect g, double von, double teil) {
        dc.DrawRectangle(P(0xF3F2EC), null, g); Pfeilknopf(dc, new Rect(g.X, g.Y, g.Width, 17), true, true); Pfeilknopf(dc, new Rect(g.X, g.Bottom - 17, g.Width, 17), false, true);
        double h = g.Height - 34, t = Math.Max(10, h * teil); Rect s = new Rect(g.X, g.Y + 17 + (h - t) * von, g.Width, t); dc.DrawRoundedRectangle(P(0xC8D6FB), S(0x98B1E4), Scharf(s), 2, 2);
        for (int i = -1; i < 3 && t > 14; i++) dc.DrawLine(S(0x8CB0F8), new Point(s.X + 4.5, Math.Round(s.Y + t / 2 + i * 2) + 0.5), new Point(s.Right - 4.5, Math.Round(s.Y + t / 2 + i * 2) + 0.5));
    }
    // Karteiseite unter den Reitern, darauf die Gruppenrahmen, unten die Statusleiste
    public static void Seite(DrawingContext dc, Buehne b) {
        dc.DrawRectangle(Grund, null, new Rect(b.RenderSize)); dc.DrawRectangle(Lauf(0xFCFCFE, 0, 0xFCFCFE, 60, 0xF4F3EE, 100), seitenrand, new Rect(7.5, 38.5, 445, 644));
        foreach (Scheibe s in b.Jetzt.Scheiben) dc.DrawRoundedRectangle(null, gruppe, Scharf(s.Ort), 4, 4);
        dc.DrawLine(S(0xACA899), new Point(3, 690.5), new Point(457, 690.5)); dc.DrawLine(weissrand, new Point(3, 691.5), new Point(457, 691.5));
    }
    public static void Reiter(DrawingContext dc, Rect r, bool an, bool maus) {
        double oben = an ? r.Y : r.Y + 2; Rect k = new Rect(r.X + 0.5, oben + 0.5, r.Width - 1, r.Bottom - oben - (an ? 0 : 1));
        dc.DrawGeometry(an ? Karte : reiter, null, Oben(k, 3, true));
        dc.DrawLine(seitenrand, k.BottomLeft, new Point(k.X, k.Y + 2)); dc.DrawLine(seitenrand, new Point(k.X + 2, k.Y), new Point(k.Right - 2, k.Y)); dc.DrawLine(seitenrand, new Point(k.Right, k.Y + 2), k.BottomRight);
        if (!an && !maus) return;
        dc.DrawGeometry(P(0xFFC73C), null, Oben(new Rect(k.X - 0.5, k.Y - 0.5, k.Width + 1, 3), 2.5, true)); dc.DrawLine(S(0xE5972D), new Point(k.X + 2, k.Y), new Point(k.Right - 2, k.Y));
    }
    // Schwarzes Raster wie im alten Task-Manager, wandert mit den Messwerten nach links
    public static void Raster(DrawingContext dc, Rect r, int schritte) {
        Schirm(dc, r); Pen g = S(0x006A35);
        for (double y = r.Bottom - 12.5; y > r.Y + 2; y -= 12) dc.DrawLine(g, new Point(r.X + 2.5, y), new Point(r.Right - 2.5, y));
        for (double x = r.Right - 3.5 - (schritte * 0.9) % 12; x > r.X + 2; x -= 12) dc.DrawLine(g, new Point(Math.Round(x) + 0.5, r.Y + 2.5), new Point(Math.Round(x) + 0.5, r.Bottom - 2.5));
    }
    static void Schirm(DrawingContext dc, Rect r) { dc.DrawRectangle(Brushes.Black, S(0xACA899), Scharf(r)); dc.DrawLine(weissrand, new Point(r.X, r.Bottom - 0.5), new Point(r.Right, r.Bottom - 0.5)); dc.DrawLine(weissrand, new Point(r.Right - 0.5, r.Y), new Point(r.Right - 0.5, r.Bottom)); }
    // Schwarzes Feld fuer die grosse Zahl
    public class Anzeige : FrameworkElement { public Anzeige() { IsHitTestVisible = false; } protected override void OnRender(DrawingContext dc) { Schirm(dc, new Rect(RenderSize)); } }
    // Fortschritt aus Bloecken
    public static void Balken(DrawingContext dc, Rect g, double anteil, bool warm) {
        dc.DrawRoundedRectangle(Weiss, S(0x868686), Scharf(g), 3, 3); double ende = g.X + 3 + (g.Width - 6) * anteil; if (anteil <= 0) return;
        for (double x = g.X + 3; x < ende; x += 9) dc.DrawRectangle(warm ? blockWarm : block, null, new Rect(x, g.Y + 2, Math.Min(7, Math.Max(1, ende - x)), g.Height - 4));
    }
    // Hilfezeichen: blaue Kugel mit weissem Fragezeichen
    public static void Hilfezeichen(DrawingContext dc, Point m, bool maus) {
        dc.DrawEllipse(maus ? P(0x2A62E0) : P(0x2558C8), S(0x14357F), m, 8, 8); dc.DrawEllipse(Toene.P(0xFFFFFF, 0.12), null, new Point(m.X, m.Y - 4.6), 4.6, 2.2);
    }
    // Breite Taste als Taskleiste: links der gruene Startknopf, rechts das Feld mit der Taste
    public static void Startleiste(DrawingContext dc, UIElement wer, Size g, string text, string taste, bool laeuft, bool maus, bool druck, bool fokus) {
        double b = g.Width, h = g.Height, feld = 104, breit = 206; dc.DrawRectangle(band, null, new Rect(0, 0, b, h));
        dc.DrawRectangle(ablage, null, new Rect(b - feld, 0, feld, h)); dc.DrawLine(S(0x0A3C8C), new Point(b - feld - 0.5, 0), new Point(b - feld - 0.5, h)); dc.DrawLine(Toene.Stift(Toene.P(0x5FC8F8, 0.8), 1), new Point(b - feld + 0.5, 1), new Point(b - feld + 0.5, h - 1));
        dc.DrawGeometry(Toene.P(0x000000, 0.28), null, Oben(new Rect(0, 0, breit + 3, h), 14, false)); Geometry k = Oben(new Rect(0, 0, breit, h), 14, false); dc.DrawGeometry(laeuft ? stopp : start, null, k);
        if (druck) dc.DrawGeometry(Toene.P(0x000000, 0.22), null, k); else if (maus) dc.DrawGeometry(Toene.P(0xFFFFFF, 0.08), null, k);
        Schrift.Kursiv = true; double w = Schrift.Satz(text, 25, true, true, Weiss).Width, x = Math.Max(14, (breit - w - 30) / 2), dy = druck ? 1 : 0;
        if (!Schrift.Unsichtbar) dc.DrawText(Schrift.Satz(text, 25, true, true, Toene.P(0x000000, 0.45)), new Point(x + 31.5, Math.Round((h - Schrift.Satz(text, 25, true, true, Weiss).Height) / 2) + 1.5 + dy));
        Bildchen.Zeichne(dc, laeuft ? Zeichen.Stopp : Zeichen.Start, new Point(x + 10, h / 2 + dy), Weiss, 1.2); Schrift.Zeile(dc, wer, text, 25, true, true, Weiss, new Rect(x + 30, dy, w + 6, h), -1); Schrift.Kursiv = false;
        Schrift.Zeile(dc, wer, "Taste " + taste, 13.5, false, false, Weiss, new Rect(b - feld + 6, 0, feld - 12, h), 0); if (fokus) Fokus(dc, new Rect(6.5, 6.5, breit - 16, h - 13), true);
    }
    // Hilfe als Meldungsfenster
    public static void Dialog(DrawingContext dc, Rect k) {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 460, 720)); dc.DrawGeometry(P(0x0831D9), null, Oben(k, 7, true)); dc.DrawRectangle(Grund, null, new Rect(k.X + 3, k.Y + 26, k.Width - 6, k.Height - 29));
        dc.DrawGeometry(leiste, null, Oben(new Rect(k.X, k.Y, k.Width, 28), 7, true));
        Point m = new Point(k.X + 38, k.Y + 62); dc.DrawEllipse(Toene.P(0x000000, 0.18), null, new Point(m.X + 2, m.Y + 2), 17, 17); dc.DrawEllipse(Lauf(0xFFFFFF, 0, 0xD5E1F8, 100), S(0x8A9CC4), m, 16.5, 16.5);
        Pen i = Toene.Stift(P(0x1F4FC4), 5); dc.DrawLine(i, new Point(m.X, m.Y - 1), new Point(m.X, m.Y + 7)); dc.DrawEllipse(P(0x1F4FC4), null, new Point(m.X, m.Y - 8.5), 3, 3);
    }

    // --- Anordnung: Gruppenrahmen mit Titel auf der Linie wie in den Eigenschaften-Dialogen ---
    static void Lege(FrameworkElement e, double x, double y, double b, double h) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); e.Width = b; e.Height = h; }
    static EisText Suche(Buehne b, string t) { foreach (UIElement e in b.Children) { EisText s = e as EisText; if (s != null && s.Text == t) return s; } return null; }
    static void Gruppe(Buehne b, EisText titel, Fragezeichen frage, double x, double y, double breit, double hoch) {
        foreach (Buehne.Zustand z in b.Zustaende) z.Scheiben.Add(new Scheibe { Ort = new Rect(x, y, breit, hoch) });
        double w = Schrift.Satz(titel.Text, titel.Groesse, false, titel.Fett, titel.Farbe).Width; Lege(titel, x + 10, y - 9, 180, 18); titel.Auf = Karte; titel.Rand = frage == null ? 5 : 26; if (frage != null) { b.Children.Remove(frage); b.Children.Add(frage); Lege(frage, x + 10 + w + 1, y - 11, 24, 22); }
    }
    static EisText Neu(Buehne b, string t) { EisText e = new EisText(t, 16, true, Toene.Licht, -1); b.Setze(e, 0, 0, 100, 18); return e; }
    static void Leere(Buehne b) { foreach (Buehne.Zustand z in b.Zustaende) z.Scheiben.Clear(); }
    static void Status(Buehne b, FrameworkElement e) { Lege(e, 6, 694, 440, 20); }

    public static void Ordne(KlickSeite s) {
        Leere(s); Gruppe(s, Neu(s, "Klicks/s"), null, 14, 58, 120, 154); Gruppe(s, Neu(s, "Verlauf"), s.Fragen[0], 142, 58, 304, 154); Suche(s, "Klicks/s").Visibility = Visibility.Collapsed;
        Anzeige a = new Anzeige(); s.Setze(a, 24, 76, 100, 92); s.Children.Remove(s.Rate); s.Children.Add(s.Rate); Lege(s.Rate, 26, 78, 96, 88); s.Rate.Farbe = Gruen; s.Rate.Seite = 0; s.Rate.Groesse = 32; Lege(s.Spitze, 24, 178, 100, 20); s.Spitze.Seite = 0;
        Lege(s.Diagramm, 152, 24, 284, 178); Lege(s.Start, 14, 224, 432, 50);
        Gruppe(s, s.Titel, s.Fragen[1], 14, 294, 432, 212); s.Liste.LeerText = "Noch nichts ausgew\u00e4hlt."; Lege(s.Liste, 28, 312, 300, 90); Lege(s.Dazu, 338, 312, 96, 26); Lege(s.Aendern, 338, 344, 96, 26); Lege(s.Weg, 338, 376, 96, 26);
        Lege(s.Was, 28, 410, 404, 24); Lege(s.Tempo, 28, 438, 74, 24); Lege(s.Einheit, 116, 438, 200, 24); for (int i = 0; i < 3; i++) { s.Vorlagen[i].Nackt = false; Lege(s.Vorlagen[i], 28 + i * 137, 470, 132, 26); }
        Gruppe(s, Neu(s, "Tempo-Muster"), s.Fragen[2], 14, 526, 432, 78); Lege(s.Muster, 28, 541, 404, 54); foreach (UIElement e in s.Children) if (e is EisMulde) e.Visibility = Visibility.Collapsed;
        EisText alt = Suche(s, "Auto-Stopp"); alt.Visibility = Visibility.Collapsed; Gruppe(s, Neu(s, "Auto-Stopp"), s.Fragen[3], 14, 624, 432, 46); Lege(s.StoppArt, 26, 636, 300, 26); Lege(s.StoppWert, 340, 637, 92, 24); Status(s, s.Blase);
        s.Dazu.Symbol = s.Aendern.Symbol = s.Weg.Symbol = Zeichen.Ohne; foreach (EisKnopf k in s.Vorlagen) k.Symbol = Zeichen.Ohne;
    }
    public static void Ordne(SpassSeite s) {
        EisText test = Suche(s, "Klicktest"), woche = Suche(s, "Letzte 7 Tage"), du = Suche(s, "Du"), er = Suche(s, "Klicker"); Leere(s);
        Gruppe(s, Neu(s, "Dein Rang"), s.Fragen[0], 14, 58, 432, 104); Lege(s.Rang, 28, 72, 270, 34); Lege(s.Stufe, 300, 80, 132, 20); s.Stufe.Seite = 1; Lege(s.RangRohr, 28, 110, 404, 17); Lege(s.Stand1, 28, 133, 404, 20);
        Gruppe(s, test, s.Fragen[1], 14, 182, 432, 138); Lege(s.TestKnopf, 28, 198, 404, 48); Lege(du, 28, 253, 60, 18); Lege(s.Du, 84, 254, 348, 16); Lege(er, 28, 273, 60, 18); Lege(s.Er, 84, 274, 348, 16);
        Lege(s.Test, 28, 295, 270, 20); Lege(s.Rekord, 290, 295, 142, 20);
        Gruppe(s, woche, null, 14, 340, 432, 154); Lege(s.Woche, 28, 354, 404, 112); Lege(s.Summe, 28, 469, 404, 20);
        Gruppe(s, s.ErfolgsTitel, null, 14, 514, 432, 158); Lege(s.Wann, 222, 522, 210, 18); Lege(s.Erfolge, 28, 544, 404, 86); Lege(s.Wie, 28, 642, 404, 22);
        EisText status = new EisText("Dein Rang, deine Rekorde und Erfolge.", 13, false, Toene.Text, -1); s.Setze(status, 14, 694, 420, 20);
    }
    public static void Ordne(OptionenSeite s) {
        EisText hilfe = Suche(s, "Gut zu wissen"), titel = Suche(s, "Optionen"); Leere(s); EisText[] n = { Suche(s, "Start und Stopp"), Suche(s, "Kl\u00e4nge"), Suche(s, "Anleitung") }; FrameworkElement[] f = { s.Schalter, s.Klang, s.Anleitung };
        foreach (string t in new string[] { "Theme", "Polarlicht", "Norbert" }) Suche(s, t).Visibility = Visibility.Collapsed; s.Polarlicht.Visibility = s.NorbertDa.Visibility = Visibility.Collapsed;
        Gruppe(s, Neu(s, "Theme"), null, 14, 58, 432, 254); s.Setze(new Bildschirm(), 118, 72, 224, 194); Lege(s.Thema, 50, 276, 364, 26);
        Gruppe(s, titel, null, 14, 332, 432, 114); for (int i = 0; i < 3; i++) { Lege(n[i], 28, 346 + i * 31, 110, 26); Lege(f[i], i == 2 ? 145 : 142, 346 + i * 31, i == 2 ? 150 : 290, 26); }
        Gruppe(s, hilfe, null, 14, 466, 432, 206); double y = 482; foreach (UIElement e in s.Children) { EisText t = e as EisText; if (t == null || t.Text.IndexOf(' ') < 0 || t.Text.Length < 40) continue; Lege(t, 28, y, 404, 36); y += 46; }
        Lege(s.Fassung, 28, 636, 404, 22); Status(s, s.Blase);
    }
    // Kleiner Bildschirm wie bei den Anzeige-Einstellungen
    class Bildschirm : FrameworkElement {
        public Bildschirm() { IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext dc) {
            Pen r = S(0x9A9682); dc.DrawEllipse(P(0xCFCBB8), r, new Point(112, 185), 52, 7); dc.DrawRectangle(P(0xD8D4C2), r, new Rect(84.5, 168.5, 55, 14));
            dc.DrawRoundedRectangle(Lauf(0xF6F4EA, 0, 0xE4E0CF, 70, 0xCDC9B6, 100), r, new Rect(0.5, 0.5, 223, 170), 7, 7); Rect s = new Rect(13, 13, 198, 140); dc.DrawRectangle(null, S(0x6E6B5C), new Rect(12.5, 12.5, 199, 141));
            dc.PushClip(new RectangleGeometry(s)); dc.DrawRectangle(Lauf(0x3C78D8, 0, 0x8DB8EE, 55, 0xDCEBFA, 80), null, s);
            foreach (double[] w in new double[][] { new double[] { 52, 40, 22 }, new double[] { 70, 36, 15 }, new double[] { 164, 54, 20 }, new double[] { 182, 50, 12 } }) dc.DrawEllipse(Toene.P(0xFFFFFF, 0.75), null, new Point(w[0], w[1]), w[2], w[2] * 0.38);
            dc.DrawEllipse(Lauf(0x7DB83E, 0, 0x4C8A22, 40), null, new Point(170, 176), 150, 74); dc.DrawEllipse(Lauf(0x93C94E, 0, 0x5A9A2A, 40), null, new Point(50, 184), 130, 68);
            dc.DrawRectangle(band, null, new Rect(13, 141, 198, 12)); dc.DrawGeometry(start, null, Oben(new Rect(13, 141, 34, 12), 4, false)); dc.DrawRectangle(ablage, null, new Rect(183, 141, 28, 12));
            Rect f = new Rect(70, 34, 84, 88); dc.DrawGeometry(leiste, null, Oben(f, 3, true)); dc.DrawRectangle(Grund, null, new Rect(71, 44, 82, 77)); dc.DrawRectangle(zu, null, new Rect(146, 36, 6, 6));
            dc.DrawRectangle(Brushes.Black, null, new Rect(76, 50, 72, 26)); dc.DrawGeometry(null, Toene.Stift(Gruen, 1.2), Geometry.Parse("M78,70 C84,52 90,52 96,63 C102,74 108,74 114,63 C120,52 126,52 132,63 C136,70 140,72 146,64"));
            dc.DrawRectangle(start, null, new Rect(76, 81, 72, 9)); for (int i = 0; i < 3; i++) dc.DrawRectangle(Weiss, S(0xB5C4D4), new Rect(76.5, 95.5 + i * 8, 71, 5)); dc.Pop();
        }
    }

    public class Fensterknopf : Button {
        readonly int art;       // 0 Verkleinern, 1 Vergroessern (gesperrt), 2 Schliessen
        public Fensterknopf(int a) { art = a; Template = null; Focusable = false; Width = Height = 21; IsEnabled = a != 1; System.Windows.Automation.AutomationProperties.SetName(this, a == 0 ? "Verkleinern" : a == 1 ? "Vergr\u00f6\u00dfern" : "Schlie\u00dfen"); }
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e) { base.OnPropertyChanged(e); if (e.Property == IsMouseOverProperty || e.Property == IsPressedProperty) InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc) {
            Rect r = new Rect(0.5, 0.5, 20, 20); dc.DrawRoundedRectangle(art == 2 ? zu : klein, Toene.Stift(Toene.P(0xFFFFFF, art == 1 ? 0.45 : 1), 1), r, 3, 3);
            if (IsMouseOver) dc.DrawRoundedRectangle(Toene.P(IsPressed ? 0x000000 : 0xFFFFFF, 0.2), null, r, 3, 3); Pen p = Toene.Stift(Weiss, 2.2);
            if (art == 0) dc.DrawLine(p, new Point(6, 15), new Point(12, 15));
            else if (art == 1) { Brush m = Toene.P(0xFFFFFF, 0.45); dc.DrawRectangle(null, new Pen(m, 1), new Rect(5.5, 5.5, 10, 10)); dc.DrawRectangle(m, null, new Rect(6, 6, 9, 2)); }
            else { dc.DrawLine(p, new Point(6, 6), new Point(15, 15)); dc.DrawLine(p, new Point(15, 6), new Point(6, 15)); }
        }
    }
    // Blaue Titelleiste mit runden Ecken
    public class Leiste : Canvas {
        bool aktiv = true; public readonly Button Klein = new Fensterknopf(0), Zu = new Fensterknopf(2);
        public Leiste() { Height = Leistenhoehe; VerticalAlignment = VerticalAlignment.Top; Button gross = new Fensterknopf(1); Button[] k = { Klein, gross, Zu }; for (int i = 0; i < 3; i++) { SetLeft(k[i], 387 + i * 23); SetTop(k[i], 4); Children.Add(k[i]); } }
        public bool Aktiv { set { if (aktiv == value) return; aktiv = value; InvalidateVisual(); } }
        protected override void OnRender(DrawingContext dc) {
            dc.DrawGeometry(aktiv ? leiste : leisteAus, null, Oben(new Rect(RenderSize), 7, true)); if (Stil.Symbol != null) dc.DrawImage(Stil.Symbol, new Rect(7, 6, 16, 16)); if (Schrift.Unsichtbar) return;
            Typeface t = new Typeface(new FontFamily("Trebuchet MS, Tahoma"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            for (int i = 1; i >= 0; i--) dc.DrawText(new FormattedText("Klicker", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, t, 14, i == 1 ? P(0x0F1089) : Weiss, Schrift.Dichte), new Point(28 + i, 5 + i));
        }
    }
    // Blauer Rand links, rechts und unten
    public class Rahmen : FrameworkElement {
        public Rahmen() { IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext dc) {
            int[] f = { 0x0019CF, 0x0831D9, 0x166AEE }; double w = ActualWidth, h = ActualHeight, o = Leistenhoehe;
            for (int i = 0; i < 3; i++) { Brush b = P(f[i]); dc.DrawRectangle(b, null, new Rect(i, o, 1, h - o - i)); dc.DrawRectangle(b, null, new Rect(w - 1 - i, o, 1, h - o - i)); dc.DrawRectangle(b, null, new Rect(i, h - 1 - i, w - 2 * i, 1)); }
        }
    }
}
}
