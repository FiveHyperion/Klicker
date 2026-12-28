// Rechenkern: lineares Licht, Rauschen, Weichzeichner, Striche. Kennt weder WPF-Steuerelemente noch Daten.
using System;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Eis {

public struct Licht {
    public float R, G, B;
    public Licht(double r, double g, double b) { R = (float)r; G = (float)g; B = (float)b; }
    public static Licht operator +(Licht a, Licht b) { return new Licht(a.R + b.R, a.G + b.G, a.B + b.B); }
    public static Licht operator *(Licht a, double f) { return new Licht(a.R * f, a.G * f, a.B * f); }
    public static Licht operator *(Licht a, Licht b) { return new Licht(a.R * b.R, a.G * b.G, a.B * b.B); }
    public static Licht Misch(Licht a, Licht b, double t) { return new Licht(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t); }
    public double Hell { get { return 0.2126 * R + 0.7152 * G + 0.0722 * B; } }
    public static Licht Hex(int c) { return new Licht(Farbe.Linear(c >> 16 & 255), Farbe.Linear(c >> 8 & 255), Farbe.Linear(c & 255)); }
    // Begrenzt nur die Helligkeit, der Farbton bleibt. Weiches Knie, damit keine Kante entsteht.
    public Licht Gedeckelt(double max) {
        double h = Hell, knie = max * 0.55;
        if (h <= knie) return this;
        return this * ((knie + (max - knie) * (1 - Math.Exp(-(h - knie) / (max - knie)))) / h);
    }
}

// Hoechstens = 1 rechnet ganz auf dem aufrufenden Faden, der dann niedrigen Vorrang haben darf (Spiel im Vordergrund).
public static class Faden {
    public static int Hoechstens = -1;
    public static void Zeilen(int von, int bis, Action<int> tu) {
        if (Hoechstens == 1) { for (int i = von; i < bis; i++) tu(i); return; }
        Parallel.For(von, bis, new ParallelOptions { MaxDegreeOfParallelism = Hoechstens }, tu);
    }
}

public static class Farbe {
    static readonly byte[] tabelle = Baue();
    static byte[] Baue() {
        byte[] t = new byte[4097];
        for (int i = 0; i <= 4096; i++) t[i] = (byte)Math.Round(255 * Gamma(i / 4096.0));
        return t;
    }
    public static double Linear(int b) { double c = b / 255.0; return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
    public static double Gamma(double c) { return c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055; }
    // Tabelle statt Potenz, fuer alles, was je Bild gerechnet wird
    public static double Schnell(double c) { return tabelle[c >= 1 ? 4096 : c <= 0 ? 0 : (int)(c * 4096)] / 255.0; }
    // Weiche Schulter fuer Glanzlichter
    public static double Schulter(double c) { return c < 0.75 ? Math.Max(0, c) : 0.75 + 0.25 * (1 - Math.Exp(-(c - 0.75) / 0.25)); }
    // Feines Korn gegen Farbstufen in den dunklen Verlaeufen
    public static byte Byte(double c, double korn) {
        double g = Gamma(Schulter(c)) * 255 + korn;
        return (byte)(g < 0 ? 0 : g > 255 ? 255 : g + 0.5);
    }
}

public static class Rauschen {
    public static double Zufall(int x, int y, int saat) {
        unchecked {
            uint h = (uint)(x * 374761393 + y * 668265263 + saat * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; h *= 2246822519u; h ^= h >> 13;
            return h / 4294967296.0;
        }
    }
    public static double Wert(double x, double y, int saat) {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        double fx = x - ix, fy = y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        double a = Zufall(ix, iy, saat), b = Zufall(ix + 1, iy, saat), c = Zufall(ix, iy + 1, saat), d = Zufall(ix + 1, iy + 1, saat);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }
    public static double Wolke(double x, double y, int saat, int stufen) {
        double s = 0, a = 0.5, n = 0;
        for (int i = 0; i < stufen; i++) { s += a * Wert(x, y, saat + i); n += a; x = x * 2.03 + 11.3; y = y * 2.03 + 7.7; a *= 0.5; }
        return s / n;
    }
    public static double Stufe(double a, double b, double x) { double t = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }
}

// Bild in linearem Licht. Alle Masse von aussen sind logische Einheiten (96 dpi), S rechnet in Pixel um.
public class Puffer {
    public readonly int B, H; public readonly double S; public readonly float[] D;
    public Puffer(int b, int h, double s) { B = b; H = h; S = s; D = new float[b * h * 3]; }
    public Puffer Kopie() { Puffer p = new Puffer(B, H, S); Array.Copy(D, p.D, D.Length); return p; }
    public Licht this[int x, int y] {
        get { int i = (y * B + x) * 3; return new Licht(D[i], D[i + 1], D[i + 2]); }
        set { int i = (y * B + x) * 3; D[i] = value.R; D[i + 1] = value.G; D[i + 2] = value.B; }
    }
    public void Dazu(int x, int y, Licht l, double f) {
        if (x < 0 || y < 0 || x >= B || y >= H) return;
        int i = (y * B + x) * 3; D[i] += (float)(l.R * f); D[i + 1] += (float)(l.G * f); D[i + 2] += (float)(l.B * f);
    }
    // Farbkanal an logischer Stelle, bilinear
    public float Kanal(double lx, double ly, int k) {
        double x = lx * S - 0.5, y = ly * S - 0.5;
        x = x < 0 ? 0 : x > B - 1.001 ? B - 1.001 : x; y = y < 0 ? 0 : y > H - 1.001 ? H - 1.001 : y;
        int ix = (int)x, iy = (int)y; float fx = (float)(x - ix), fy = (float)(y - iy);
        int i = (iy * B + ix) * 3 + k, j = i + B * 3;
        float a = D[i] + (D[i + 3] - D[i]) * fx, b = D[j] + (D[j + 3] - D[j]) * fx;
        return a + (b - a) * fy;
    }
    public Licht Probe(double x, double y) { return new Licht(Kanal(x, y, 0), Kanal(x, y, 1), Kanal(x, y, 2)); }

    // Drei Kastenfilter ergeben fast eine Gauss-Kurve. Der einzige teure Schritt, laeuft einmal je Szene.
    public Puffer Weich(double radius) {
        int r = Math.Max(1, (int)Math.Round(radius * S * 0.6));
        Puffer p = Kopie(), q = new Puffer(B, H, S);
        for (int n = 0; n < 3; n++) { Kasten(p.D, q.D, H, B, B * 3, 3, r); Kasten(q.D, p.D, B, H, 3, B * 3, r); }
        return p;
    }
    static void Kasten(float[] a, float[] z, int zeilen, int laenge, int zeile, int schritt, int r) {
        Faden.Zeilen(0, zeilen, delegate(int y) {
            float f = 1f / (2 * r + 1);
            for (int k = 0; k < 3; k++) {
                int o = y * zeile + k; float s = 0;
                for (int i = -r; i <= r; i++) s += a[o + Math.Max(0, Math.Min(laenge - 1, i)) * schritt];
                for (int i = 0; i < laenge; i++) {
                    z[o + i * schritt] = s * f;
                    s += a[o + Math.Min(laenge - 1, i + r + 1) * schritt] - a[o + Math.Max(0, i - r) * schritt];
                }
            }
        });
    }
    public BitmapSource AlsBild() {
        byte[] p = new byte[B * H * 4];
        Faden.Zeilen(0, H, delegate(int y) {
            for (int x = 0; x < B; x++) {
                int i = (y * B + x) * 3, o = (y * B + x) * 4; double korn = Rauschen.Zufall(x, y, 5) - 0.5;
                p[o] = Farbe.Byte(D[i + 2], korn); p[o + 1] = Farbe.Byte(D[i + 1], korn); p[o + 2] = Farbe.Byte(D[i], korn); p[o + 3] = 255;
            }
        });
        BitmapSource b = BitmapSource.Create(B, H, 96 * S, 96 * S, PixelFormats.Pbgra32, null, p, B * 4);
        b.Freeze(); return b;
    }
}

// Einkanalige Maske fuer Reif, Risse und Blasen
public class Maske {
    public readonly int B, H; public readonly double S; public readonly float[] D;
    public Maske(int b, int h, double s) { B = b; H = h; S = s; D = new float[b * h]; }
    public void Strich(double x0, double y0, double x1, double y1, double breite, double kraft) {
        x0 *= S; y0 *= S; x1 *= S; y1 *= S; breite = Math.Max(0.55, breite * S / 2);
        int l = (int)Math.Max(0, Math.Min(x0, x1) - breite - 1), r = (int)Math.Min(B - 1, Math.Max(x0, x1) + breite + 1);
        int o = (int)Math.Max(0, Math.Min(y0, y1) - breite - 1), u = (int)Math.Min(H - 1, Math.Max(y0, y1) + breite + 1);
        double dx = x1 - x0, dy = y1 - y0, q = dx * dx + dy * dy + 1e-6;
        for (int y = o; y <= u; y++) for (int x = l; x <= r; x++) {
            double px = x + 0.5 - x0, py = y + 0.5 - y0, t = Math.Max(0, Math.Min(1, (px * dx + py * dy) / q));
            double ex = px - t * dx, ey = py - t * dy, a = breite + 0.5 - Math.Sqrt(ex * ex + ey * ey);
            if (a > 0) { int i = y * B + x; D[i] = Math.Max(D[i], (float)(Math.Min(1, a) * kraft)); }
        }
    }
    // Eisblume: gebogener Stiel, Zweige werden zur Spitze kuerzer und lehnen sich unregelmaessig nach vorn
    public void Farn(double x, double y, double winkel, double laenge, double kraft, int tiefe, Random z) {
        double bieg = (z.NextDouble() - 0.5) * (tiefe == 2 ? 0.13 : 0.2), lauf = 0;
        while (lauf < laenge) {
            double schritt = (tiefe == 2 ? 2.4 : 1.9) + 2.2 * z.NextDouble(), rest = 1 - lauf / laenge;
            double nx = x + Math.Cos(winkel) * schritt, ny = y + Math.Sin(winkel) * schritt;
            Strich(x, y, nx, ny, 0.25 + 0.55 * rest * tiefe / 2, kraft * (0.25 + 0.75 * rest));
            if (tiefe > 0) for (int v = -1; v <= 1; v += 2)
                if (z.NextDouble() < 0.62) Farn(nx, ny, winkel + v * (0.62 + 0.4 * z.NextDouble()), laenge * 0.42 * (0.2 + 0.8 * rest) * (0.25 + 0.95 * z.NextDouble()), kraft * 0.66, tiefe - 1, z);
            x = nx; y = ny; winkel += bieg; lauf += schritt;
        }
    }
    public void Riss(double x, double y, double winkel, double laenge, double kraft, int tiefe, Random z) {
        double rest = laenge;
        while (rest > 0) {
            double s = 5 + z.NextDouble() * 13, w = winkel + (z.NextDouble() - 0.5) * 0.75;
            double nx = x + Math.Cos(w) * s, ny = y + Math.Sin(w) * s, k = kraft * (0.35 + 0.65 * rest / laenge);
            Strich(x, y, nx, ny, 0.5 + 0.6 * rest / laenge, k);
            if (tiefe > 0 && z.NextDouble() < 0.34) Riss(nx, ny, w + (z.NextDouble() < 0.5 ? -1 : 1) * (0.5 + z.NextDouble() * 0.6), rest * 0.45, k * 0.75, tiefe - 1, z);
            x = nx; y = ny; rest -= s;
        }
    }
}
}
