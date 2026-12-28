// Die Landschaft: Polarnacht ueber Wasser, stilles Blau darunter. Der Schnitt liegt mitten im Fenster.
using System;

namespace Eis {

// Farben des Polarlichts. Entspricht der bisherigen Einstellung "Farbe".
public class Polarfarbe {
    public string Name; public Licht Unten, Mitte, Oben; public int Kurve;
    public static readonly Polarfarbe[] Alle = {
        new Polarfarbe { Name = "Nordlicht", Unten = Licht.Hex(0x7DFFB0), Mitte = Licht.Hex(0x2FD6A8), Oben = Licht.Hex(0x9A4FC4), Kurve = 0xB6FFD0 },
        new Polarfarbe { Name = "Glutrot", Unten = Licht.Hex(0xFFC27A), Mitte = Licht.Hex(0xFF5E62), Oben = Licht.Hex(0x8C2F7E), Kurve = 0xFFDDB0 },
        new Polarfarbe { Name = "Mondblau", Unten = Licht.Hex(0xC8F1FF), Mitte = Licht.Hex(0x4FA6FF), Oben = Licht.Hex(0x4A3BB8), Kurve = 0xDDF6FF }
    };
}

public class SzenenPlan {
    public double Breite = 460, Hoehe = 720;
    public double Horizont = 206, Schnee = 302, Wasser = 326;
    public double LichtLinks = 0, LichtRechts = 460;     // Bereich des ruhigen Polarlichts
    public double LichtFuss = 150, LichtStaerke = 1;
    public double LampeX = -1, LampeY = 0; public Licht Lampe = new Licht(0, 0, 0);
    public Polarfarbe Farbe = Polarfarbe.Alle[0];
    public int Saat = 3;
}

public static class Szene {
    public static Puffer Male(SzenenPlan p, double s) {
        Puffer z = new Puffer((int)Math.Round(p.Breite * s), (int)Math.Round(p.Hoehe * s), s);
        Himmel(z, p); Polarlicht(z, p); Grate(z, p); Meer(z, p); Tiefe(z, p);
        return z;
    }

    static void Himmel(Puffer z, SzenenPlan p) {
        Licht oben = Licht.Hex(0x070B22), mitte = Licht.Hex(0x0C2140), unten = Licht.Hex(0x1D5566);
        double s = z.S;
        Faden.Zeilen(0, z.H, delegate(int py) {
            double y = (py + 0.5) / s, v = Math.Min(1, y / p.Horizont);
            Licht c = v < 0.55 ? Licht.Misch(oben, mitte, v / 0.55) : Licht.Misch(mitte, unten, Math.Pow((v - 0.55) / 0.45, 1.7));
            for (int px = 0; px < z.B; px++) {
                double x = (px + 0.5) / s, w = Rauschen.Wolke(x / 90 + y / 60, y / 46 - x / 210, 71, 4);
                z[px, py] = c * (0.72 + 0.6 * w);
            }
        });
        // Sterne: viele schwache, wenige helle mit Strahlenkreuz
        for (int i = 0; i < (Stil.Polar ? 330 : 70); i++) {
            double x = Rauschen.Zufall(i, 1, p.Saat) * p.Breite, y = Rauschen.Zufall(i, 2, p.Saat) * p.Horizont, h = Math.Pow(Rauschen.Zufall(i, 3, p.Saat), 7);
            double k = (0.05 + h * (Stil.Polar ? 1.5 : 0.7)) * (1 - 0.8 * y / p.Horizont);
            Licht f = Licht.Misch(new Licht(0.75, 0.88, 1), new Licht(1, 0.86, 0.68), Rauschen.Zufall(i, 4, p.Saat));
            Punkt(z, x, y, 0.45 + h * 0.75, f, k);
            if (Stil.Polar && h > 0.45) for (int a = 0; a < 4; a++) for (double t = 0; t < 5; t += 0.5 / s)
                Punkt(z, x + (a == 0 ? t : a == 1 ? -t : 0), y + (a == 2 ? t : a == 3 ? -t : 0), 0.4, f, 0.16 * h * (1 - t / 5) / s);
        }
    }

    public static void Punkt(Puffer z, double x, double y, double r, Licht f, double kraft) {
        double s = z.S, cx = x * s, cy = y * s, q = r * s; int w = (int)(q * 2.5 + 2);
        for (int py = (int)cy - w; py <= cy + w; py++) for (int px = (int)cx - w; px <= cx + w; px++) {
            double dx = px + 0.5 - cx, dy = py + 0.5 - cy;
            z.Dazu(px, py, f, kraft * Math.Exp(-(dx * dx + dy * dy) / (q * q)));
        }
    }

    // Ein Vorhang laeuft als Band durch den Himmel. Wo er sich faltet, liegen Strahlen uebereinander und leuchten staerker.
    static void Polarlicht(Puffer z, SzenenPlan p) {
        if (p.LichtStaerke <= 0) return;
        Puffer l = new Puffer(z.B, z.H, z.S);
        double b = p.LichtRechts - p.LichtLinks;
        Vorhang(l, p, 11, p.LichtLinks - 30, b * 1.12, p.LichtFuss, 34, 96, 0.8);
        Vorhang(l, p, 29, p.LichtLinks + b * 0.22, b * 0.9, p.LichtFuss - 42, 22, 60, 0.32);
        if (!Stil.Polar) {      // nur ein breiter, matter Schein, keine Strahlen
            Puffer weit = l.Weich(30);
            for (int i = 0; i < z.D.Length; i++) z.D[i] += (float)(p.LichtStaerke * weit.D[i] * 0.9);
            return;
        }
        Puffer schein = l.Weich(9);
        for (int i = 0; i < z.D.Length; i++) z.D[i] += (float)(p.LichtStaerke * (l.D[i] * 0.72 + schein.D[i] * 0.62));
    }
    static void Vorhang(Puffer l, SzenenPlan p, int saat, double x0, double breite, double fuss, double schwung, double hoch, double kraft) {
        double s = l.S; int n = (int)(breite * s * 5);
        for (int i = 0; i < n; i++) {
            double t = i / (double)n;
            double x = x0 + breite * t + 30 * Math.Sin(t * 13 + saat) + 11 * Math.Sin(t * 31 + saat * 2);
            double y = fuss + schwung * (Rauschen.Wert(t * 3.1, 0, saat) - 0.5) * 2 + 7 * Math.Sin(t * 21 + saat);
            double strahl = Rauschen.Wert(t * breite / 3.2, 1, saat), gross = Rauschen.Wert(t * 7, 2, saat);
            double k = kraft * (0.12 + 1.15 * strahl * strahl) * (0.25 + gross) * Math.Sin(Math.PI * Math.Min(1, Math.Max(0, t))) / 5.0;
            double h = hoch * (0.45 + 0.75 * gross) * (0.7 + 0.6 * Rauschen.Wert(t * breite / 9, 3, saat));
            int px = (int)Math.Floor(x * s), von = (int)((y - h * 1.7) * s), bis = (int)((y + 5) * s);
            for (int py = Math.Max(0, von); py <= bis; py++) {
                double v = (y - (py + 0.5) / s) / h, a;
                if (v < 0) a = Math.Exp(v * h * 0.8); else a = Math.Exp(-v * 2.7) * (1 - Rauschen.Stufe(1.0, 1.7, v));
                Licht c = v < 0.35 ? Licht.Misch(p.Farbe.Unten, p.Farbe.Mitte, Math.Max(0, v) / 0.35) : Licht.Misch(p.Farbe.Mitte, p.Farbe.Oben, Math.Min(1, (v - 0.35) / 0.45));
                l.Dazu(px, py, c, a * k);
            }
        }
    }

    // Eisgrate: jeder Gipfel hat eine Licht- und eine Schattenseite, getrennt durch eine gezackte Gratlinie.
    static void Grate(Puffer z, SzenenPlan p) {
        double[][] gipfel = {
            new double[] { -10,40,70, 74,30,62, 130,42,58, 196,24,60, 262,36,72, 330,30,54, 392,48,70, 470,42,60 },
            new double[] { 26,30,44, 98,19,50, 168,30,46, 236,16,48, 300,24,46, 360,36,48, 440,28,52 },
            new double[] { -4,17,60, 120,9,60, 210,13,44, 286,8,50, 420,17,70 } };
        Licht[] hell = { Licht.Hex(0x4E9AA3), Licht.Hex(0x66B4B5), Licht.Hex(0x9AD9D2) }, dunkel = { Licht.Hex(0x173A55), Licht.Hex(0x123149), Licht.Hex(0x0E2A40) };
        double s = z.S;
        for (int e = 0; e < 3; e++) {
            double[] g = gipfel[e]; int ebene = e; Licht lh = hell[e], ld = dunkel[e];
            double licht = 0.55 + 0.45 * Math.Min(1, p.LichtStaerke);
            Faden.Zeilen(0, z.B, delegate(int px) {
                double x = (px + 0.5) / s, zack = 5.5 * (Rauschen.Wert(x / 6, ebene, 91) - 0.5) + 2.2 * (Rauschen.Wert(x / 2.1, ebene, 92) - 0.5);
                double best = 0; int nr = 0;
                for (int i = 0; i < g.Length; i += 3) { double h = g[i + 1] * (1 - Math.Abs(x - g[i]) / g[i + 2]); if (h > best) { best = h; nr = i; } }
                if (best <= 0) return;
                double hoch = Math.Max(0.5, best + zack * Math.Min(1, best / 9)), oben = p.Horizont - hoch;
                for (int py = Math.Max(0, (int)(oben * s) - 1); py < p.Horizont * s && py < z.H; py++) {
                    double y = (py + 0.5) / s, tief = y - oben, deck = Math.Min(1, Math.Max(0, (y - oben) * s + 0.5));
                    double grat = g[nr] + 0.55 * (y - (p.Horizont - g[nr + 1])) * (Rauschen.Wert(y / 7, nr, 93) - 0.35) * 1.6;
                    double seite = Rauschen.Stufe(-1.2, 1.2, x - grat);
                    double furche = Rauschen.Wolke((x + y * 0.8) / 7, (y - x * 0.5) / 15, 94 + ebene, 3);
                    Licht c = Licht.Misch(lh * (0.45 + 0.9 * furche), ld * (0.7 + 0.8 * furche), seite) * licht;
                    c = Licht.Misch(c, Licht.Hex(0x2A6B78), Rauschen.Stufe(0, 1, 1 - (p.Horizont - y) / 26) * (0.62 - ebene * 0.2));      // Dunst am Fuss
                    c += lh * (0.35 * licht * (1 - seite) * Math.Exp(-tief * 0.9));                                          // Schneekante
                    z[px, py] = Licht.Misch(z[px, py], c, deck);
                }
            });
        }
    }

    static void Meer(Puffer z, SzenenPlan p) {
        double s = z.S; int von = (int)(p.Horizont * s), bis = Math.Min(z.H, (int)((p.Wasser + 6) * s));
        Puffer v = z.Kopie();
        Faden.Zeilen(von, bis, delegate(int py) {
            double y = (py + 0.5) / s, t = (y - p.Horizont) / (p.Wasser - p.Horizont), eng = 1.2 + t * 7;
            for (int px = 0; px < z.B; px++) {
                double x = (px + 0.5) / s;
                double w1 = Rauschen.Wolke(x / (9 + 40 * t), y / eng * 2.2, 51, 3) - 0.5, w2 = Rauschen.Wert(x / (5 + 22 * t), y / eng * 3.1, 52) - 0.5;
                double sy = p.Horizont - (y - p.Horizont) * 1.35 + w1 * (14 + 60 * t), sx = x + w2 * (4 + 16 * t);
                Licht c = v.Probe(sx, Math.Max(2, Math.Min(p.Horizont - 1, sy))) * (0.62 - 0.12 * t);
                double funkel = Rauschen.Stufe(0.70, 0.92, Rauschen.Wert(x / (4 + 14 * t), y / (0.8 + 2.4 * t), 53));
                z[px, py] = c + Licht.Hex(0x0A3244) * 0.55 + p.Farbe.Mitte * (funkel * 0.12 * p.LichtStaerke);
            }
        });
        // treibende Schollen
        double[] sch = { 176, 0.16, 17, 238, 0.36, 30, 420, 0.24, 22, 330, 0.12, 12, 60, 0.3, 26, 448, 0.6, 34, 12, 0.66, 30 };
        for (int i = 0; i < sch.Length; i += 3) {
            double cy = p.Horizont + sch[i + 1] * (p.Wasser - p.Horizont), r = sch[i + 2], dick = 1.5 + r * 0.1;
            for (int py = (int)((cy - r * 0.2) * s); py < (cy + r * 0.2 + dick * 2) * s; py++) for (int px = Math.Max(0, (int)((sch[i] - r) * s)); px < Math.Min(z.B, (sch[i] + r) * s); px++) {
                double x = (px + 0.5) / s, y = (py + 0.5) / s, u = (x - sch[i]) / r, k = Math.Sqrt(Math.Max(0, 1 - u * u)) * r * 0.13 * (0.7 + 0.6 * Rauschen.Wert(x / 5, i, 54));
                if (py < 0 || py >= z.H || k <= 0) continue;
                double o = cy - k, m = cy + k * 0.6;
                if (y > o && y <= m) z[px, py] = Licht.Misch(z[px, py], Licht.Hex(0xA9DDE0) * (0.55 + 0.4 * Rauschen.Wert(x / 4, y, 55)), Math.Min(1, (y - o) * s));
                else if (y > m && y < m + dick) z[px, py] = Licht.Hex(0x2D8791) * 0.8;
                else if (y >= m + dick && y < m + dick * 3) z[px, py] = z[px, py] * 0.6;
            }
        }
    }

    // Unter Wasser: Lichtbahnen, Lichtnetz, Blasen, ein kleiner Fischschwarm
    static void Tiefe(Puffer z, SzenenPlan p) {
        double s = z.S;
        Licht oben = Licht.Hex(0x23818F), mitte = Licht.Hex(0x0D3D66), unten = Licht.Hex(0x100E3A);
        Faden.Zeilen(Math.Max(0, (int)((p.Wasser - 6) * s)), z.H, delegate(int py) {
            double y = (py + 0.5) / s;
            for (int px = 0; px < z.B; px++) {
                double x = (px + 0.5) / s, linie = p.Wasser + 2.2 * Math.Sin(x / 17 + 1) + 1.5 * Math.Sin(x / 7.3), d = y - linie;
                if (d < 0) continue;
                double v = d / (p.Hoehe - p.Wasser);
                Licht c = v < 0.4 ? Licht.Misch(oben, mitte, Math.Pow(v / 0.4, 0.75)) : Licht.Misch(mitte, unten, (v - 0.4) / 0.6);
                double u = (x - 300) / (d + 330) * 11, bahn = Rauschen.Wert(u, 0.5, 61) * 0.7 + Rauschen.Wert(u * 2.7, 3.5, 62) * 0.3;
                bahn = Rauschen.Stufe(0.45, 0.9, bahn) * Math.Pow(Math.Max(0, 1 - v), 1.1);
                c = c * (0.7 + 0.5 * Rauschen.Wolke(x / 60, y / 60, 63, 3)) + Licht.Misch(Licht.Misch(p.Farbe.Unten, Licht.Hex(0x7FE6F0), 0.35), Licht.Misch(p.Farbe.Oben, Licht.Hex(0x8FB8FF), 0.35) * 1.5, Rauschen.Stufe(150, 400, x - d * 0.25)) * (bahn * (Stil.Polar ? 1.05 : 0.35));
                if (Stil.Polar) c += Licht.Hex(0xA8FFF0) * (Netz(x / 34, y / 24) * 0.34 * Math.Exp(-v * 3.0));
                if (d < 1.6) c += Licht.Hex(0xD8FFFA) * (0.6 * (1 - d / 1.6));
                z[px, py] = Licht.Misch(z[px, py], c, Math.Min(1, d * s));
            }
        });
        if (!Stil.Polar) return;
        Random r = new Random(p.Saat);
        for (int i = 0; i < 46; i++) {      // aufsteigende Luftblasen in drei Ketten
            double[] kx = { 8, 232, 452 };
            double y = p.Wasser + 14 + r.NextDouble() * (p.Hoehe - p.Wasser - 14), x = kx[i % 3] + 5 * Math.Sin(y / 13) + (r.NextDouble() - 0.5) * 9;
            Blase(z, x, y, 0.8 + 2.6 * Math.Pow(r.NextDouble(), 2), 0.5);
        }
        double[] fisch = { 0, 0, 9, 15, 7, 7, 24, -5, 8, 33, 5, 9, 47, -2, 7, 57, 8, 6, 10, 17, 6, 40, 16, 7, 68, 1, 6 };
        for (int i = 0; i < fisch.Length; i += 3) Fisch(z, 330 + fisch[i], p.Hoehe - 78 + fisch[i + 1] * 1.3, fisch[i + 2] * 1.5);
        for (int i = 0; i < fisch.Length; i += 3) Fisch(z, 60 + fisch[i] * 1.2, p.Wasser + 120 + fisch[i + 1] * 1.6, fisch[i + 2] * 1.3);
    }
    // Lichtnetz: Abstand zu den Zellgrenzen verzerrter Zellen, hell nur auf den Naehten
    public static double Netz(double x, double y) {
        x += 0.5 * Math.Sin(y * 1.7) + 0.3 * Math.Sin(y * 3.1 + 1); y += 0.4 * Math.Sin(x * 1.3 + 2);
        double a = 9, b = 9; int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
            double dx = ix + i + Rauschen.Zufall(ix + i, iy + j, 65) - x, dy = iy + j + Rauschen.Zufall(ix + i, iy + j, 66) - y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < a) { b = a; a = d; } else if (d < b) b = d;
        }
        return Math.Exp(-(b - a) * 9) * (0.3 + 1.2 * a);
    }
    public static void Blase(Puffer z, double x, double y, double r, double kraft) {
        double s = z.S;
        for (int py = (int)((y - r - 1) * s); py <= (y + r + 1) * s; py++) for (int px = (int)((x - r - 1) * s); px <= (x + r + 1) * s; px++) {
            double dx = ((px + 0.5) / s - x) / r, dy = ((py + 0.5) / s - y) / r, d = Math.Sqrt(dx * dx + dy * dy);
            if (d > 1.15) continue;
            double rand = Math.Exp(-Math.Pow((d - 0.88) / 0.2, 2)) * (0.35 + 0.65 * Math.Max(0, -(dx + dy * 1.4) / 1.7)) + Math.Exp(-(Math.Pow(dx + 0.35, 2) + Math.Pow(dy + 0.38, 2)) * 22);
            z.Dazu(px, py, Licht.Hex(0xCFFBFF), rand * kraft);
        }
    }
    static void Fisch(Puffer z, double x, double y, double l) {
        double s = z.S;
        for (int py = (int)((y - l) * s); py < (y + l) * s; py++) for (int px = (int)((x - l) * s); px < (x + l) * s; px++) {
            if (px < 0 || py < 0 || px >= z.B || py >= z.H) continue;
            double u = ((px + 0.5) / s - x) / l, v = ((py + 0.5) / s - y) / l;
            double leib = 0.2 * (1 - u * u * 3.2) - Math.Abs(v), flosse = u > 0.42 && u < 0.8 ? (u - 0.38) * 0.62 - Math.Abs(v) : -1;
            double a = Math.Max(leib, flosse) * l * s; if (a <= -0.5) continue;
            Licht c = Licht.Misch(Licht.Hex(0xBFF3EE), Licht.Hex(0x0C3350), Rauschen.Stufe(-0.1, 0.08, v));
            z[px, py] = Licht.Misch(z[px, py], c, Math.Min(1, a + 0.5) * 0.75);
        }
    }

    // Schneehaube der grossen Scholle, liegt ueber der Glaskante.
    public static double SchneeOben(double x, SzenenPlan p) {
        return p.Schnee + 3.4 * Math.Sin(x / 41 + 0.7) + 2.4 * (Rauschen.Wert(x / 15, 0, 81) - 0.5) + 16 * Math.Pow(Math.Abs(x - p.Breite / 2) / (p.Breite / 2), 9);
    }
    public static void Schnee(Puffer z, SzenenPlan p, double links, double rechts) {
        double s = z.S; Puffer b = z;
        Faden.Zeilen((int)((links - 4) * s), (int)((rechts + 4) * s), delegate(int px) {
            if (px < 0 || px >= z.B) return;
            double x = (px + 0.5) / s, o = SchneeOben(x, p);
            double zapfen = !Stil.Polar ? 0 : Math.Pow(Rauschen.Wert(x / 8.5, 1, 82), 3) * 13 + Math.Pow(Rauschen.Wert(x / 3.3, 2, 83), 6) * 10;
            double rand = Math.Min(1, Math.Min(x - links + 4, rechts + 4 - x) / 14), u = o + ((Stil.Polar ? 15 : 8) + zapfen) * Math.Sqrt(Math.Max(0, rand));
            for (int py = (int)(o * s) - 1; py < (u + 9) * s && py < z.H; py++) {
                double y = (py + 0.5) / s, t = Math.Max(0, (y - o) / Math.Max(1, u - o));
                if (t >= 1) { b[px, py] = b[px, py] * (1 - 0.55 * Math.Exp(-(y - u) / 3.2)); continue; }     // Schatten auf dem Eis
                double deck = Math.Min(1, Math.Max(0, (y - o) * s + 0.5)), wehe = Rauschen.Wolke(x / 34, y / 5, 84, 3), korn = Rauschen.Zufall(px, py, 85);
                Licht c = Licht.Misch(Licht.Hex(0xD3EFF3), Licht.Hex(0x5F9FBC), Math.Pow(t, 1.5)) * (0.55 + 0.55 * wehe);
                c += p.Farbe.Mitte * (0.09 * p.LichtStaerke * (1 - t)) + Licht.Hex(0xFFFFFF) * (0.45 * Math.Exp(-(y - o) * 1.1));
                if (korn > 0.988) c += new Licht(0.5, 0.55, 0.6) * (1 - t);
                if (p.LampeX >= 0) {
                    double dx = (x - p.LampeX) / 150, dy = (y - p.LampeY) / 44; c += p.Lampe * (0.85 * Math.Exp(-(dx * dx + dy * dy)) * (1 - 0.7 * t));
                }
                b[px, py] = Licht.Misch(b[px, py], c, deck);
            }
        });
    }
}
}
