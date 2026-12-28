// Glas aus echtem Eis: bricht, was dahinter liegt, statt nur eine durchsichtige Farbe darueberzulegen.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Eis {

// Grosse Scheibe, wird fest ins Hintergrundbild gerechnet.
public class Scheibe {
    public Rect Ort; public int Saat = 1;
    public double[] Ecken = { 14, 8, 20, 11 };      // Bruchkanten: oben links, oben rechts, unten rechts, unten links
    public double Fase = 11, Deckel = 0.125, Trueb = 0.4;
    public double[] Farne = { 1, 0.6, 1, 0.8 };     // Reif je Ecke, 0 bis 1
    public int Risse = 2; public bool Blasen = true;
    public Licht Ton = new Licht(0.52, 0.74, 0.86); public double Gefroren;                         // 1: Reif kriecht von allen Seiten herein
}

public enum Art { Klar, Hell, Mulde, Laterne, Glut, Schnee, Zelle, ZelleFrei }

public static class Glas {
    // --- Form ---
    public static Point[] Bruchform(Rect r, double[] e, int saat) {
        Random z = new Random(saat); Func<double> f = delegate { return 0.65 + 0.7 * z.NextDouble(); };
        List<Point> p = new List<Point>();
        // Reihum: je Ecke eine Bruchkante, dazwischen leicht geknickte Laengsseiten
        p.Add(new Point(r.Left + e[0] * f() * 1.3, r.Top)); Seite(p, new Point(r.Right - e[1] * f() * 1.4, r.Top), 0, 1, z);
        p.Add(new Point(r.Right, r.Top + e[1] * f())); Seite(p, new Point(r.Right, r.Bottom - e[2] * f() * 0.9), -1, 0, z);
        p.Add(new Point(r.Right - e[2] * f() * 1.5, r.Bottom)); Seite(p, new Point(r.Left + e[3] * f(), r.Bottom), 0, -1, z);
        p.Add(new Point(r.Left, r.Bottom - e[3] * f() * 1.2)); Seite(p, new Point(r.Left, r.Top + e[0] * f() * 0.8), 1, 0, z);
        return p.ToArray();
    }
    static void Seite(List<Point> p, Point ziel, double nx, double ny, Random z) {
        Point a = p[p.Count - 1]; double l = Math.Abs(ziel.X - a.X) + Math.Abs(ziel.Y - a.Y); int n = (int)(l / 85);
        for (int i = 1; i <= n; i++) {
            double t = (i - 0.35 + 0.7 * z.NextDouble()) / (n + 1), tief = Math.Min(2.6, l / 60) * z.NextDouble();
            p.Add(new Point(a.X + (ziel.X - a.X) * t + nx * tief, a.Y + (ziel.Y - a.Y) * t + ny * tief));
        }
        p.Add(ziel);
    }
    static double Vieleck(Point[] v, double x, double y) {
        double d = double.MaxValue, vz = 1;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++) {
            double ex = v[j].X - v[i].X, ey = v[j].Y - v[i].Y, wx = x - v[i].X, wy = y - v[i].Y;
            double t = Math.Max(0, Math.Min(1, (wx * ex + wy * ey) / (ex * ex + ey * ey))), bx = wx - ex * t, by = wy - ey * t;
            d = Math.Min(d, bx * bx + by * by);
            bool a = y >= v[i].Y, b = y < v[j].Y, c = ex * wy > ey * wx;
            if (a && b && c || !a && !b && !c) vz = -vz;
        }
        return vz * Math.Sqrt(d);
    }
    static double Rundeck(Rect r, double rad, double x, double y) {
        double qx = Math.Abs(x - r.X - r.Width / 2) - r.Width / 2 + rad, qy = Math.Abs(y - r.Y - r.Height / 2) - r.Height / 2 + rad;
        return Math.Min(Math.Max(qx, qy), 0) + Math.Sqrt(Math.Pow(Math.Max(qx, 0), 2) + Math.Pow(Math.Max(qy, 0), 2)) - rad;
    }

    // --- Grosse Scheibe ---
    // hinten: ungestoerte Szene. leicht und stark: ihre beiden Weichzeichnungen.
    public static void Setze(Puffer ziel, Puffer hinten, Puffer leicht, Puffer stark, Scheibe g, Polarfarbe farbe) {
        double s = ziel.S; const double rand = 16; bool ruhig = !Stil.Polar;
        Rect r = g.Ort; Point[] form = Bruchform(r, g.Ecken, g.Saat);
        int x0 = Math.Max(0, (int)((r.Left - rand) * s)), y0 = Math.Max(0, (int)((r.Top - rand) * s));
        int x1 = Math.Min(ziel.B, (int)((r.Right + rand) * s)), y1 = Math.Min(ziel.H, (int)((r.Bottom + rand) * s)), b = x1 - x0, h = y1 - y0;
        float[] d = new float[b * h];
        Faden.Zeilen(0, h, delegate(int j) {
            double y = (y0 + j + 0.5) / s;
            for (int i = 0; i < b; i++) {
                double x = (x0 + i + 0.5) / s, a = ruhig ? Rundeck(r, 16, x, y) : Vieleck(form, x, y);
                if (!ruhig && Math.Abs(a) < 14) {     // von Hand gebrochen: leichte Wellen und Muschelbrueche
                    a += (Rauschen.Wert(x / 19, y / 19, g.Saat) - 0.5) * 1.8;
                    a += Math.Max(0, Rauschen.Wert(x / 6.5, y / 6.5, g.Saat + 1) - 0.74) * 13 * Math.Exp(-Math.Abs(a) / 5);
                }
                d[j * b + i] = (float)a;
            }
        });
        Maske reif = new Maske(b, h, s), risse = new Maske(b, h, s);
        Random z = new Random(g.Saat * 7 + 1);
        double ol = r.Left - x0 / s, oo = r.Top - y0 / s;
        Point[] eck = { new Point(ol + 3, oo + 3), new Point(ol + r.Width - 3, oo + 3), new Point(ol + r.Width - 3, oo + r.Height - 3), new Point(ol + 3, oo + r.Height - 3) };
        double[] mitte = { Math.PI / 4, Math.PI * 0.75, -Math.PI * 0.75, -Math.PI / 4 };
        for (int e = 0; e < 4; e++) {
            if (ruhig || g.Farne[e] <= 0) continue;
            for (int k = 0; k < 6; k++) reif.Farn(eck[e].X, eck[e].Y, mitte[e] + (k - 2.5) * 0.33 + (z.NextDouble() - 0.5) * 0.3, (k == 0 || k == 5 ? 66 : 38) * g.Farne[e] * (0.5 + 0.8 * z.NextDouble()), 0.55, 2, z);
        }
        if (!ruhig && g.Gefroren > 0) for (double t = 0; t < 2 * (r.Width + r.Height); t += 10 + 22 * z.NextDouble()) {
            double u = t, px, py, w;
            if (u < r.Width) { px = u; py = 0; w = Math.PI / 2; } else if ((u -= r.Width) < r.Height) { px = r.Width; py = u; w = Math.PI; }
            else if ((u -= r.Height) < r.Width) { px = u; py = r.Height; w = -Math.PI / 2; } else { px = 0; py = u - r.Width; w = 0; }
            reif.Farn(ol + px, oo + py, w + (z.NextDouble() - 0.5) * 1.7, (14 + 40 * Math.Pow(z.NextDouble(), 2)) * g.Gefroren, 0.55, 2, z);
        }
        for (int k = 0; k < (ruhig ? 0 : g.Risse); k++) {
            bool rechts = k % 2 == 0;
            risse.Riss(ol + (rechts ? r.Width - 2 : 2), oo + r.Height * (0.22 + 0.55 * z.NextDouble()), rechts ? Math.PI + 0.75 - 1.5 * z.NextDouble() : -0.75 + 1.5 * z.NextDouble(), 60 + 62 * z.NextDouble(), 0.8, 2, z);
        }

        Faden.Zeilen(0, h, delegate(int j) {
            double y = (y0 + j + 0.5) / s;
            for (int i = 0; i < b; i++) {
                int q = j * b + i; double a = d[q], x = (x0 + i + 0.5) / s;
                Licht grund = ziel[x0 + i, y0 + j];
                if (a > 0.7) {      // Schatten und Lichtsaum, den das Eis ins Wasser wirft
                    double sx = ruhig ? Rundeck(r, 16, x - 1, y - 6) : Vieleck(form, x - 1, y - 6), sch = 0.55 * Math.Exp(-Math.Max(0, sx) / 6.5);
                    grund = grund * (1 - sch * (1 - Math.Exp(-a / 1.5) * 0.4));
                    double saum = Math.Exp(-Math.Pow((a - 3.2) / 1.7, 2)) * Rauschen.Stufe(0.45, 0.9, Rauschen.Wert(x / 23, y / 23, g.Saat + 4)) * (y > r.Bottom - 6 ? 1 : 0.25);
                    ziel[x0 + i, y0 + j] = grund + Licht.Hex(0x9BFFE6) * (saum * 0.30);
                    continue;
                }
                int il = Math.Max(0, i - 1), ir = Math.Min(b - 1, i + 1), jo = Math.Max(0, j - 1), ju = Math.Min(h - 1, j + 1);
                double nx = d[j * b + ir] - d[j * b + il], ny = d[ju * b + i] - d[jo * b + i], nl = Math.Sqrt(nx * nx + ny * ny) + 1e-9; nx /= nl; ny /= nl;
                double gf = ruhig ? 7 : g.Fase * (0.42 + 1.25 * Rauschen.Wert(x / 47, y / 47, g.Saat + 30));
                double innen = Math.Max(0, -a), fase = Math.Max(0, 1 - innen / gf), hang = Math.Pow(fase, 1.6);
                // 1. Brechung: am Rand stark und farbig zerlegt, innen nur die Unebenheit der Flaeche
                double welle = ruhig ? 0 : 9, wx = (Rauschen.Wert(x / 15, y / 15, g.Saat + 9) - 0.5) * welle, wy = (Rauschen.Wert(x / 15, y / 15, g.Saat + 10) - 0.5) * welle;
                Licht klar = new Licht(0, 0, 0);
                double k = 34 * hang;
                klar.R = hinten.Kanal(x - nx * k * 0.86 + wx, y - ny * k * 0.86 + wy, 0);
                klar.G = hinten.Kanal(x - nx * k + wx, y - ny * k + wy, 1);
                klar.B = hinten.Kanal(x - nx * k * 1.15 + wx, y - ny * k * 1.15 + wy, 2);
                Licht weich = Licht.Misch(leicht.Probe(x + wx, y + wy), stark.Probe(x, y), ruhig ? 1 : g.Trueb);
                weich = weich * Math.Max(0.4, Math.Min(2.3, Math.Pow(weich.Hell / 0.085, 0.75)));      // Licht hebt sich vom Dunkel ab
                double wolke = ruhig ? 0.45 : Rauschen.Wolke(x / 62, y / 38, g.Saat + 12, 4);
                double matt = Rauschen.Stufe(gf * 0.7, gf * 2.1, innen) * (0.55 + 0.45 * Rauschen.Stufe(0.36, 0.56, wolke));
                double rf = reif.D[q];
                if (!ruhig && g.Gefroren > 0) {       // Raureif zwischen den Eisblumen
                    double rw = innen + 16 * (Rauschen.Wolke(x / 17, y / 17, g.Saat + 40, 4) - 0.5) * 2;
                    rf = Math.Max(rf, g.Gefroren * 0.55 * Math.Exp(-Math.Max(0, rw) / 11) * (0.7 + 0.5 * Rauschen.Zufall(i, j, 41)));
                }
                matt = ruhig || g.Trueb >= 1 ? Rauschen.Stufe(0, 1, innen / gf) : Math.Max(matt, rf * 0.8);
                Licht c = Licht.Misch(klar * 1.12, weich, matt);
                // 2. Eigenfarbe des Eises, oben heller, weil das Licht durch den Schnee faellt
                double tief = (y - r.Top) / r.Height;
                c = c * g.Ton + Licht.Hex(0x3DA3B8) * g.Ton * (0.02 + 0.30 * Math.Max(0, wolke - 0.40) * (1.3 - tief));
                // 3. Ruhe: hinter Text wird nur die Helligkeit gedeckelt, Farbe und Zeichnung bleiben
                double ruhe = Rauschen.Stufe(gf * 0.6, gf * 1.5, innen);
                c = Licht.Misch(c, c.Gedeckelt(g.Deckel), ruhe);
                // 4. Einschluesse
                double ri = risse.D[q], schein = 0;
                if (!ruhig && g.Risse > 0) { int v = (int)(2.2 * s); if (i > v && j > v) schein = risse.D[(j - v) * b + i - v]; }
                double daempf = 1 - 0.80 * ruhe;
                c += Licht.Hex(0xD9FFFF) * (ri * 0.85 * (1 - 0.72 * ruhe)) + Licht.Hex(0x6FD6E2) * (schein * 0.10 * daempf);
                c += Licht.Hex(0xE6FBFF) * (rf * (0.50 - 0.34 * ruhe));
                c = Licht.Misch(c, c.Gedeckelt(g.Deckel * 1.16), ruhe);
                // 5. Kanten: oben links Glanz, unten rechts tritt gruenes Licht aus
                double lauf = ruhig ? 0.38 : 0.35 + 0.95 * Rauschen.Wert(x / 31, y / 31, g.Saat + 20);
                double l1 = Math.Max(0, -(nx * 0.55 + ny * 0.83)), l2 = Math.Max(0, nx * 0.5 + ny * 0.86), l3 = 0.22 + 0.78 * Math.Abs(nx);
                double saum1 = Math.Exp(-Math.Pow((innen - 0.9) / 0.85, 2)), saum2 = Math.Exp(-Math.Pow((innen - gf * 0.82) / 0.75, 2)), band = Math.Exp(-Math.Pow((innen - gf * 0.42) / (gf * 0.25), 2));
                c += Licht.Hex(0xF4FEFF) * (saum1 * lauf * (0.30 * l3 + 1.0 * l1 + 0.35 * l2));
                c += Licht.Hex(0xB9F6FF) * (saum2 * lauf * (0.30 * l1 + 0.15 * l3 + 0.18 * l2));
                c += Licht.Misch(farbe.Unten, Licht.Hex(0x8FF2FF), 0.45) * (band * (0.46 * l2 * lauf + 0.16 * l1));
                c = c * (1 - 0.35 * Math.Exp(-Math.Pow((innen - gf) / 2.4, 2)) * (1 - l1));
                ziel[x0 + i, y0 + j] = Licht.Misch(grund, c, Math.Min(1, Math.Max(0, 0.5 - a * s)));
            }
        });
        if (g.Blasen && !ruhig) Saeulen(ziel, g, z);
    }
    // Methanblasen, die beim Zufrieren uebereinander stecken geblieben sind
    static void Saeulen(Puffer z, Scheibe g, Random r) {
        for (int k = 0; k < 3; k++) {
            double x = k == 1 ? g.Ort.Left + 7 : g.Ort.Right - 8 - 3 * k, y = g.Ort.Top + g.Ort.Height * (0.3 + 0.2 * k), w = 3.2 + 2 * r.NextDouble();
            for (int i = 0; i < 6; i++) {
                double hell = 0.34 - 0.04 * i, s = z.S, bx = x + (r.NextDouble() - 0.5) * 2, by = y + i * (4.2 + 2 * r.NextDouble()), rw = w * (0.6 + 0.6 * r.NextDouble());
                for (int py = (int)((by - 3) * s); py < (by + 3) * s; py++) for (int px = (int)((bx - rw - 1) * s); px < (bx + rw + 1) * s; px++) {
                    double dx = ((px + 0.5) / s - bx) / rw, dy = ((py + 0.5) / s - by) / (rw * 0.34), q = Math.Sqrt(dx * dx + dy * dy);
                    if (q < 1.1) z.Dazu(px, py, Licht.Hex(0xE2FCFF), hell * (0.45 + Math.Exp(-Math.Pow((q - 0.9) / 0.2, 2)) * (dy < 0 ? 1 : 0.4)) * Math.Min(1, (1.1 - q) * 5));
                }
            }
        }
    }

    // --- Kleine Plaettchen fuer Bedienelemente ---
    public const double Luft = 14;      // Platz fuer Schein und Schatten rund um das Plaettchen
    // Liefert ein Bild, das um Luft groesser ist als ort. unten: fertiger Hintergrund samt Scheiben.
    public static BitmapSource Plaettchen(Puffer unten, Rect ort, Art art, double rund, int saat, Point? zipfel) {
        double s = unten.S; int x0 = (int)Math.Round((ort.Left - Luft) * s), y0 = (int)Math.Round((ort.Top - Luft) * s);
        int b = (int)Math.Round((ort.Width + 2 * Luft) * s), h = (int)Math.Round((ort.Height + 2 * Luft) * s);
        byte[] aus = new byte[b * h * 4];
        bool block = art == Art.Laterne || art == Art.Glut, ruhig = !Stil.Polar, gebrochen = !ruhig && (block || art == Art.Schnee || art == Art.Hell && ort.Height > 50);
        Point[] form = gebrochen ? Bruchform(ort, new double[] { rund, rund * 0.7, rund * 1.25, rund * 0.85 }, saat) : null;
        double fase = block ? 9 : art == Art.Hell || art == Art.Schnee ? 4.5 : art == Art.Mulde ? 3 : 4;
        Func<double, double, double> abstand = delegate(double x, double y) {
            double a = gebrochen ? Vieleck(form, x, y) : Rundeck(ort, rund, x, y);
            if (gebrochen) a += (Rauschen.Wert(x / 13, y / 13, saat) - 0.5) * 1.5;
            else if (!ruhig) a += (Rauschen.Wert(x / 11, y / 11, saat) - 0.5) * 0.7;
            if (zipfel.HasValue) {      // Zipfel der Sprechblase
                Point t = zipfel.Value; double my = Math.Max(ort.Top + 14, Math.Min(ort.Bottom - 14, t.Y));
                a = Math.Min(a, Vieleck(new Point[] { new Point(ort.Left + 4, my - 8), new Point(ort.Left + 4, my + 6), t }, x, y));
            }
            return a;
        };
        Maske riss = null;
        if (block) riss = new Maske(b, h, s);
        if (block && !ruhig) {
            Random z = new Random(saat);
            riss.Riss(ort.Width + Luft - 2, Luft + ort.Height * 0.3, Math.PI - 0.5, 34, 0.9, 1, z); riss.Riss(Luft + 3, Luft + ort.Height * 0.8, -0.5, 24, 0.8, 1, z);
        }
        Faden.Zeilen(0, h, delegate(int j) {
            double y = (y0 + j + 0.5) / s;
            for (int i = 0; i < b; i++) {
                double x = (x0 + i + 0.5) / s, a = abstand(x, y), deck = Math.Min(1, Math.Max(0, 0.5 - a * s)), innen = Math.Max(0, -a);
                int o = (j * b + i) * 4; double korn = Rauschen.Zufall(i, j, 6) - 0.5;
                double nx = abstand(x + 0.6, y) - abstand(x - 0.6, y), ny = abstand(x, y + 0.6) - abstand(x, y - 0.6), nl = Math.Sqrt(nx * nx + ny * ny) + 1e-9; nx /= nl; ny /= nl;
                double u = (x - ort.Left) / ort.Width, v = (y - ort.Top) / ort.Height;
                // Aussen: Schatten oder Lampenschein mit Deckkraft
                Licht aussenF = new Licht(0, 0, 0); double aussenA = 0;
                if (deck < 1) {
                    if (block) { aussenF = art == Art.Laterne ? Licht.Hex(0xFFA63D) : Licht.Hex(0xFF5B45); aussenA = 0.55 * Math.Exp(-Math.Max(0, a) / 4.6) * Rauschen.Stufe(Luft, Luft * 0.5, a); }
                    else if (art == Art.Mulde) { aussenF = Licht.Hex(0xBFF6FF); aussenA = 0.42 * Math.Exp(-Math.Pow((a - 0.5) / 0.7, 2)) * Math.Max(0, ny); }
                    else { double q = abstand(x, y - 2.2); aussenA = (art == Art.Schnee ? 0.42 : 0.34) * Math.Exp(-Math.Max(0, q) / 3) * Rauschen.Stufe(Luft, Luft * 0.5, a); }
                }
                Licht c = new Licht(0, 0, 0);
                if (deck > 0) {
                    double hang = Math.Pow(Math.Max(0, 1 - innen / fase), 1.5), k = (block ? 30 : 11) * hang;
                    double wx = block && !ruhig ? (Rauschen.Wert(x / 10, y / 10, saat + 3) - 0.5) * 10 : 0;
                    c = new Licht(unten.Kanal(x - nx * k * 0.85 + wx, y - ny * k * 0.85, 0), unten.Kanal(x - nx * k + wx, y - ny * k, 1), unten.Kanal(x - nx * k * 1.17 + wx, y - ny * k * 1.17, 2));
                    double lauf = ruhig ? 0.7 : 0.5 + 0.8 * Rauschen.Wert(x / 21, y / 21, saat + 5), auf = Math.Max(0, -(nx * 0.4 + ny * 0.92)), ab = Math.Max(0, nx * 0.4 + ny * 0.92);
                    double saum = Math.Exp(-Math.Pow((innen - 0.8) / 0.75, 2)), saum2 = Math.Exp(-Math.Pow((innen - fase) / 0.9, 2));
                    Licht weiss = Licht.Hex(0xF4FEFF);
                    if (art == Art.Klar) {
                        c = (c * 1.06 + Licht.Hex(0x4FB4C8) * (0.050 + 0.045 * (1 - v))).Gedeckelt(0.128);
                        c += weiss * (saum * lauf * (0.05 + 0.50 * auf + 0.10 * ab)) + Licht.Hex(0x8FF2E8) * (0.10 * ab * Math.Exp(-innen / 3));
                    } else if (art == Art.Mulde) {
                        double sch = Math.Exp(-Math.Max(0, y - ort.Top) / 4.5) + 0.5 * Math.Exp(-Math.Max(0, x - ort.Left) / 3);
                        c = (c * 0.46).Gedeckelt(0.045) * (1 - 0.6 * Math.Min(1, sch)) + Licht.Hex(0x7FE6F0) * (saum * 0.20 * ab);
                    } else if (art == Art.Hell) {
                        double w = ruhig ? 0.3 : Rauschen.Wolke(x / 26, y / 13, saat + 7, 3), schliere = ruhig ? 0 : Rauschen.Stufe(0.58, 0.72, Rauschen.Wert((x + y * 0.9) / 13, saat, 8));
                        c = c * 0.55 + Licht.Misch(Licht.Hex(0xD9F8FA), Licht.Hex(0x86CEDC), Math.Min(1, v * 0.75 + w * 0.45)) * 0.92 + weiss * (0.10 * schliere);
                        c += weiss * (saum * (0.35 + 0.6 * auf)) + weiss * (saum2 * 0.18 * lauf); c = c * (1 - 0.30 * ab * Math.Exp(-innen / 2.2));
                    } else if (art == Art.Schnee) {
                        double w = ruhig ? 0.3 : Rauschen.Wolke(x / 30, y / 12, saat + 7, 4);
                        c = Licht.Misch(Licht.Hex(0xF3FCFD), Licht.Hex(0xBFE3EC), Math.Min(1, v * 0.7 + w * 0.4)); c += weiss * (saum * 0.4 * auf);
                        c = c * (1 - 0.35 * ab * Math.Exp(-innen / 2.6)); if (!ruhig && Rauschen.Zufall(i, j, 87) > 0.992) c += weiss * 0.2;
                    } else if (block) {
                        // Eine Lampe, eingefroren im Block: warmer Kern, am Rand bleibt das Eis kalt und bricht die Landschaft
                        bool warm = art == Art.Laterne;
                        Licht kern = warm ? Licht.Hex(0xFFE09A) : Licht.Hex(0xFFB59A), koerper = warm ? Licht.Hex(0xFFA834) : Licht.Hex(0xFF6B52), tief = warm ? Licht.Hex(0xE0641A) : Licht.Hex(0xC22A3C);
                        double lx = (u - 0.20) * ort.Width / 74, ly = (v - 0.46) * ort.Height / 40, l = Math.Exp(-(lx * lx + ly * ly));
                        double wolke = ruhig ? 0.4 : Rauschen.Wolke((x + y * 0.6) / 25, y / 16, saat + 7, 4), voll = Rauschen.Stufe(fase * 0.35, fase * 1.25, innen);
                        Licht g = Licht.Misch(Licht.Misch(koerper, tief, Math.Min(1, 0.42 * Math.Abs(v - 0.4) * 2 + 0.62 * Math.Max(0, wolke - 0.42) * 2)), kern, l * 0.95);
                        c = Licht.Misch(c * 1.15 + tief * 0.22, g, voll);
                        double fx = (x + y * 0.55) / 47 + 0.3 * Rauschen.Wert(x / 60, 2, saat), facette = fx - Math.Floor(fx);
                        c += kern * ((ruhig ? 0 : 0.13) * voll * Math.Pow(facette, 3) * (0.4 + 0.6 * (1 - v)));
                        c += weiss * (riss.D[j * b + i] * 0.5) + weiss * (saum * lauf * (0.4 + 1.1 * auf + 0.3 * ab)) + kern * (saum2 * (0.5 * ab + 0.42 * auf) * lauf);
                        double ob = (y - ort.Top - fase - 2) / 3.0; c += weiss * (0.32 * Math.Exp(-ob * ob) * voll * Rauschen.Stufe(0.03, 0.12, u) * Rauschen.Stufe(0.62, 0.3, u));
                    } else {        // Zellen der Erfolge: zugefroren oder aufgetaut
                        double w = Rauschen.Wolke(x / 9, y / 9, saat + 7, 3), m = Math.Exp(-(Math.Pow((u - 0.5) * 2.2, 2) + Math.Pow((v - 0.5) * 2.2, 2)));
                        if (art == Art.Zelle) c = (c * 0.8 + Licht.Hex(0x7FC4D6) * (0.05 + 0.24 * w * w)).Gedeckelt(0.15);
                        else c = c * 0.5 + Licht.Misch(Licht.Hex(0x1E8A6B), Licht.Hex(0xC9FFDD), m * 0.9 + 0.1 * w);
                        c += weiss * (saum * lauf * (0.18 + 0.7 * auf + 0.2 * ab));
                    }
                }
                double al = deck + (1 - deck) * aussenA;
                if (al <= 0.002) continue;
                Licht m2 = (c * deck + aussenF * ((1 - deck) * aussenA)) * (1 / al);
                aus[o] = (byte)(Farbe.Byte(m2.B, korn) * al); aus[o + 1] = (byte)(Farbe.Byte(m2.G, korn) * al); aus[o + 2] = (byte)(Farbe.Byte(m2.R, korn) * al); aus[o + 3] = (byte)(255 * al + 0.5);
            }
        });
        BitmapSource bild = BitmapSource.Create(b, h, 96 * s, 96 * s, PixelFormats.Pbgra32, null, aus, b * 4);
        bild.Freeze(); return bild;
    }

    // Karte, die ueber fertigen Inhalten liegt (Hilfe): das Fensterbild wird einmal aufgenommen und zu Glas gerechnet.
    public static Puffer AusBild(BitmapSource b, double s) {
        Puffer p = new Puffer(b.PixelWidth, b.PixelHeight, s); byte[] d = new byte[p.B * p.H * 4]; b.CopyPixels(d, p.B * 4, 0);
        double[] lin = new double[256]; for (int i = 0; i < 256; i++) lin[i] = Farbe.Linear(i);
        for (int i = 0; i < p.B * p.H; i++) { p.D[i * 3] = (float)lin[d[i * 4 + 2]]; p.D[i * 3 + 1] = (float)lin[d[i * 4 + 1]]; p.D[i * 3 + 2] = (float)lin[d[i * 4]]; }
        return p;
    }
}
}
