// Norbert, das Maskottchen: eine Baby-Robbe im Hoodie auf einem 64x68-Pixelraster.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public enum Laune { Bereit, Schlaeft, Klickt, Schwitzt, Jubelt, Verwirrt }

public static class NorbertZeichner {
    public const int Breite = 64, Hoehe = 68;
    static readonly Color FellHell = Color.FromArgb(252, 251, 246), Fell = Color.FromArgb(236, 234, 222), FellDunkel = Color.FromArgb(200, 197, 185);
    static readonly Color Schwarz = Color.FromArgb(16, 12, 8), Iris = Color.FromArgb(30, 24, 16), Pupille = Color.FromArgb(6, 4, 2);
    static readonly Color Glanz = Color.White, GlanzBlau = Color.FromArgb(208, 222, 255), Nase = Color.FromArgb(26, 18, 12), NaseHell = Color.FromArgb(56, 44, 36);
    static readonly Color Hoodie = Color.FromArgb(28, 40, 88), HoodieDunkel = Color.FromArgb(18, 26, 66), HoodieHell = Color.FromArgb(48, 62, 110);
    static readonly Color Schuh = Color.FromArgb(34, 44, 94), SchuhDunkel = Color.FromArgb(22, 30, 70), Sohle = Color.FromArgb(242, 238, 228);
    static readonly Color Barthaar = Color.FromArgb(188, 186, 174), Zunge = Color.FromArgb(202, 112, 108), Wange = Color.FromArgb(252, 208, 200), WangeRot = Color.FromArgb(255, 160, 160);
    static readonly Color Klickfarbe = Color.FromArgb(90, 190, 255), Tropfen = Color.FromArgb(90, 180, 245);

    static void R(Graphics g, Color c, int x, int y, int w, int h) {
        using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h);
    }
    // Zeile von x0 bis ausschliesslich x1
    static void Z(Graphics g, Color c, int y, int x0, int x1, int h) { R(g, c, x0, y, x1 - x0, h); }

    // bild zaehlt fortlaufend mit etwa 10 Bildern pro Sekunde. Der Aufrufer gibt das Bitmap frei.
    public static Bitmap Zeichne(Laune laune, int bild) {
        Bitmap b = new Bitmap(Breite, Hoehe);
        using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.None;
            Koerper(g, laune, bild);
            Kopf(g);
            Augen(g, laune, bild);
            Schnauze(g, laune);
            Beiwerk(g, laune, bild);
        }
        return b;
    }

    static void Kopf(Graphics g) {
        int[] haare = { 19, 2, 22, 1, 26, 2, 30, 1, 34, 1, 38, 2, 42, 1, 46, 2, 49, 2 };
        for (int i = 0; i < haare.Length; i += 2) R(g, FellHell, haare[i], haare[i + 1], 1, 2);
        Z(g, Fell, 3, 22, 43, 1); Z(g, FellHell, 4, 19, 46, 1); Z(g, FellHell, 5, 17, 48, 2);
        Z(g, FellHell, 7, 15, 50, 2); Z(g, FellHell, 9, 14, 51, 18); Z(g, FellHell, 27, 15, 50, 2);
        Z(g, FellHell, 29, 17, 48, 2); Z(g, FellHell, 31, 19, 46, 1); Z(g, Fell, 32, 22, 43, 1);
        Z(g, FellDunkel, 24, 14, 16, 3); Z(g, FellDunkel, 24, 49, 51, 3);
        Z(g, Fell, 7, 15, 17, 2); Z(g, Fell, 7, 48, 50, 2);
    }

    static void Augen(Graphics g, Laune l, int bild) {
        bool zu = l == Laune.Schlaeft || bild % 45 > 42;
        foreach (int x in new int[] { 16, 42 }) {
            int y = 12;
            if (l == Laune.Jubelt) {            // lachende Augen
                Z(g, Schwarz, y + 2, x + 2, x + 5, 1);
                R(g, Schwarz, x + 1, y + 3, 2, 1); R(g, Schwarz, x + 4, y + 3, 2, 1);
                R(g, Schwarz, x, y + 4, 2, 2); R(g, Schwarz, x + 5, y + 4, 2, 2);
                continue;
            }
            if (zu) {
                Z(g, Schwarz, y + 3, x, x + 7, 1); Z(g, Schwarz, y + 4, x + 1, x + 6, 1);
                continue;
            }
            R(g, Schwarz, x, y, 7, 7); R(g, Iris, x + 1, y + 1, 5, 5); R(g, Pupille, x + 2, y + 2, 3, 3);
            R(g, Glanz, x + 1, y + 1, 2, 2); R(g, GlanzBlau, x + 4, y + 4, 2, 2); R(g, Glanz, x + 5, y + 1, 1, 1);
            if (l == Laune.Verwirrt) {          // eine Braue hoch
                int h = x < 32 ? 0 : 2;
                R(g, FellDunkel, x, y - 3 - h, 3, 1); R(g, FellDunkel, x + 3, y - 4 - h, 4, 1);
            } else if (l == Laune.Schwitzt) {   // angestrengt
                bool links = x < 32;
                R(g, Schwarz, links ? x : x + 4, y - 3, 3, 1); R(g, Schwarz, links ? x + 3 : x + 1, y - 2, 3, 1);
            }
        }
        Color w = l == Laune.Jubelt || l == Laune.Schwitzt ? WangeRot : Wange;
        R(g, w, 16, 22, 4, 3); R(g, w, 45, 22, 4, 3);
    }

    static void Schnauze(Graphics g, Laune l) {
        using (Pen p = new Pen(Barthaar)) {
            g.DrawLine(p, 25, 24, 12, 22); g.DrawLine(p, 25, 26, 10, 27); g.DrawLine(p, 25, 28, 13, 31);
            g.DrawLine(p, 39, 24, 52, 22); g.DrawLine(p, 39, 26, 54, 27); g.DrawLine(p, 39, 28, 51, 31);
        }
        Z(g, Nase, 23, 28, 37, 3); Z(g, Nase, 26, 30, 35, 1); R(g, NaseHell, 29, 23, 3, 1);
        R(g, Nase, 32, 27, 1, 1);
        if (l == Laune.Jubelt) {
            Z(g, Schwarz, 28, 27, 38, 1); Z(g, Schwarz, 29, 28, 37, 2); Z(g, Zunge, 30, 30, 35, 1); Z(g, Schwarz, 31, 30, 35, 1);
        } else if (l == Laune.Schwitzt) {
            Z(g, Schwarz, 28, 29, 36, 3); Z(g, Glanz, 29, 30, 35, 1);
        } else if (l == Laune.Schlaeft || l == Laune.Verwirrt) {
            R(g, Schwarz, 31, 28, 3, 2);
        } else {
            R(g, Nase, 28, 27, 1, 1); R(g, Nase, 36, 27, 1, 1); Z(g, Nase, 28, 29, 32, 1); Z(g, Nase, 28, 33, 36, 1);
        }
    }

    static void Koerper(Graphics g, Laune l, int bild) {
        Z(g, FellHell, 55, 18, 46, 6); Z(g, FellDunkel, 59, 19, 45, 1);
        foreach (int x in new int[] { 14, 36 }) {
            bool links = x == 14;
            Z(g, Schuh, 60, x, x + 14, 5); Z(g, SchuhDunkel, 60, links ? x : x + 11, links ? x + 3 : x + 14, 5);
            Z(g, Sohle, 65, x - 1, x + 15, 2); Z(g, Sohle, 62, links ? x - 1 : x + 12, links ? x + 2 : x + 15, 3);
            for (int i = 4; i <= 10; i += 2) { R(g, Sohle, x + i, 61, 1, 1); R(g, Sohle, x + i, 63, 1, 1); }
        }
        bool arbeitet = l == Laune.Klickt || l == Laune.Schwitzt;
        bool unten = arbeitet && bild % 2 == 0;
        int linkerArm = l == Laune.Jubelt ? -14 : arbeitet && unten ? -4 : 0;
        int rechterArm = l == Laune.Jubelt ? -14 : arbeitet && !unten ? -4 : 0;
        if (l == Laune.Jubelt && bild % 4 < 2) { linkerArm += 2; rechterArm += 2; }
        Arm(g, 3, linkerArm, true); Arm(g, 52, rechterArm, false);
        Z(g, Hoodie, 33, 10, 54, 22); Z(g, HoodieDunkel, 33, 10, 13, 22); Z(g, HoodieDunkel, 33, 51, 54, 22);
        Z(g, HoodieHell, 34, 20, 45, 2); Z(g, HoodieDunkel, 52, 11, 53, 1);
        // Mauszeiger auf dem Hoodie, leuchtet beim Klicken
        Color c = unten ? Klickfarbe : Glanz;
        for (int i = 0; i < 9; i++) Z(g, c, 38 + i, 29, 30 + i * 3 / 4, 1);
        R(g, c, 29, 47, 2, 1); R(g, c, 32, 47, 2, 2); R(g, c, 33, 49, 2, 1);
        if (unten) { R(g, Klickfarbe, 25, 37, 2, 1); R(g, Klickfarbe, 28, 35, 1, 2); R(g, Klickfarbe, 25, 40, 2, 1); }
    }

    static void Arm(Graphics g, int x, int dy, bool links) {
        int y = 37 + dy;
        Z(g, Hoodie, y, x, x + 9, 10); Z(g, HoodieDunkel, y, links ? x : x + 6, links ? x + 3 : x + 9, 10);
        // Bei erhobenem Arm sitzt die Flosse oben
        int hand = dy <= -10 ? y - 4 : y + 9;
        Z(g, FellHell, hand, x + 1, x + 8, 3); Z(g, Fell, hand + 3, x + 2, x + 7, 1);
    }

    static void Beiwerk(Graphics g, Laune l, int bild) {
        if (l == Laune.Schlaeft) {
            int s = bild / 5 % 3;
            Zett(g, 53, 14, 3); if (s > 0) Zett(g, 57, 8, 4); if (s > 1) Zett(g, 58, 1, 5);
        } else if (l == Laune.Schwitzt) {
            int y = bild % 6;
            R(g, Tropfen, 53, 8 + y, 2, 3); R(g, Tropfen, 11, 10 + (y + 3) % 6, 2, 3); R(g, Tropfen, 56, 16 + (y + 2) % 6, 1, 2);
        } else if (l == Laune.Jubelt) {
            Color[] f = { Color.Gold, Color.FromArgb(255, 95, 95), Color.FromArgb(80, 200, 255), Color.FromArgb(150, 240, 90) };
            int[] sx = { 5, 11, 54, 60, 8, 57 };
            for (int i = 0; i < sx.Length; i++) R(g, f[(i + bild / 3) % 4], sx[i], (i * 5 + bild) % 18, 2, 2);
        } else if (l == Laune.Verwirrt) {
            Color c = Color.Gold;
            R(g, c, 55, 3, 5, 2); R(g, c, 59, 5, 2, 3); R(g, c, 57, 8, 2, 3); R(g, c, 57, 13, 2, 2);
        }
    }
    static void Zett(Graphics g, int x, int y, int n) {
        Color c = Color.FromArgb(150, 175, 255);
        Z(g, c, y, x, x + n, 1); Z(g, c, y + n - 1, x, x + n, 1);
        for (int i = 1; i < n - 1; i++) R(g, c, x + n - 1 - i, y + i, 1, 1);
    }
}

// Zeigt Norbert scharf vergroessert. Der Zeitgeber laeuft nur, wenn man ihn auch sieht.
public class NorbertBild : Control {
    readonly Timer takt = new Timer();
    Laune laune = Laune.Bereit;
    int bild;
    public bool Bewegt = true;

    public NorbertBild() {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleName = "Norbert"; AccessibleRole = AccessibleRole.Graphic;
        takt.Interval = 100;
        takt.Tick += delegate {
            Form f = FindForm();
            if (!Bewegt || f == null || f.WindowState == FormWindowState.Minimized) return;
            bild = (bild + 1) % 36000;
            Invalidate();
        };
    }
    public Laune Laune {
        get { return laune; }
        set { if (laune == value) return; laune = value; bild = 0; Invalidate(); }
    }
    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); takt.Enabled = Visible; }
    protected override void OnPaint(PaintEventArgs e) {
        int faktor = Math.Max(1, Math.Min(Width / NorbertZeichner.Breite, Height / NorbertZeichner.Hoehe));
        int w = NorbertZeichner.Breite * faktor, h = NorbertZeichner.Hoehe * faktor;
        e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        using (Bitmap b = NorbertZeichner.Zeichne(laune, bild)) e.Graphics.DrawImage(b, (Width - w) / 2, Height - h, w, h);
    }
    protected override void Dispose(bool disposing) { if (disposing) takt.Dispose(); base.Dispose(disposing); }
}
