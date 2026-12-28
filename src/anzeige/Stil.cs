// Die vier Themes. Anordnung und Bedienung sind ueberall gleich, nur das Zeichnen unterscheidet sich.
using System.Windows;
using System.Windows.Media;

namespace Eis {
public enum Thema { Retro, Polarnacht, Ruhig, Klassik }

public static class Stil {
    public static readonly string[] Namen = { "Retro", "Polarnacht", "Ruhig", "Klassik" };
    static Thema jetzt;
    // Gilt fuer alles, was danach gebaut wird. Nach dem Wechsel die Seiten neu bauen.
    public static Thema Jetzt { get { return jetzt; } set { jetzt = value; Toene.Stelle(value); } }
    public static bool Polar { get { return jetzt == Thema.Polarnacht; } }
    public static bool Klassik { get { return jetzt == Thema.Klassik; } }
    public static bool Retro { get { return jetzt == Thema.Retro; } }
    public static bool Schlicht { get { return Klassik || Retro; } }      // helle Flaechen ohne Landschaft
    public static ImageSource Symbol;                                     // Programmsymbol fuer die Titelleiste

    static readonly Brush grund = Toene.P(0xF0F0F0, 1), weiss = Toene.P(0xFFFFFF, 1);
    static readonly Pen gruppe = Toene.Stift(Toene.P(0xCFCFCF, 1), 1);
    static Rect Scharf(Rect r) { return new Rect(r.X + 0.5, r.Y + 0.5, System.Math.Max(0, r.Width - 1), System.Math.Max(0, r.Height - 1)); }

    // Schlichte Windows-Flaechen statt Eis
    public static void Flaeche(DrawingContext dc, Rect r, Art art, double rund, Point? zipfel) {
        if (Retro) { Eis.Retro.Flaeche(dc, Scharf(r), art); return; }
        int innen, rand;
        switch (art) {
            case Art.Hell: innen = 0xCCE4F7; rand = 0x0078D7; break;
            case Art.Mulde: innen = 0xFFFFFF; rand = 0xABABAB; break;
            case Art.Laterne: case Art.ZelleFrei: innen = 0xDFF6DD; rand = 0x107C10; break;
            case Art.Glut: innen = 0xFDE7E9; rand = 0xC42B1C; break;
            case Art.Schnee: innen = 0xFFFFFF; rand = 0xB4B4B4; break;
            case Art.Zelle: innen = 0xFAFAFA; rand = 0xC4C4C4; break;
            default: innen = 0xE1E1E1; rand = 0xADADAD; break;
        }
        Pen p = Toene.Stift(Toene.P(rand, 1), art == Art.Laterne || art == Art.Glut ? 1.6 : 1); Brush b = Toene.P(innen, 1);
        double e = System.Math.Min(2, rund);
        dc.DrawRoundedRectangle(b, p, Scharf(r), e, e);
        if (!zipfel.HasValue) return;
        Point t = zipfel.Value; double y = System.Math.Max(r.Top + 14, System.Math.Min(r.Bottom - 14, t.Y));
        StreamGeometry g = new StreamGeometry();
        using (StreamGeometryContext c = g.Open()) { c.BeginFigure(new Point(r.Left + 1.2, y - 7), true, false); c.LineTo(t, true, true); c.LineTo(new Point(r.Left + 1.2, y + 6), true, true); }
        g.Freeze(); dc.DrawGeometry(b, p, g);
    }
    public static void Seite(DrawingContext dc, Buehne b) {
        Rect ganz = new Rect(b.RenderSize); HilfeKarte h = b as HilfeKarte;
        if (h != null && Retro) { Eis.Retro.Dialog(dc, h.Karte); return; }
        if (h != null) { dc.DrawRectangle(Toene.P(0x000000, 0.38), null, ganz); dc.DrawRectangle(weiss, Toene.Stift(Toene.P(0x0078D7, 1), 1), Scharf(h.Karte)); return; }
        if (Retro) { Eis.Retro.Seite(dc, b); return; }
        dc.DrawRectangle(grund, null, ganz);
        foreach (Scheibe s in b.Jetzt.Scheiben) dc.DrawRoundedRectangle(null, gruppe, Scharf(s.Ort), 2, 2);
    }
}
}
