// Aufbau der drei Seiten und der Hilfekarte. Die Logik steht in Fenster.cs.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Eis {

public class KlickSeite : Buehne {
    public readonly EisText Rate = new EisText("0", Stil.Schlicht ? 34 : 38, true, Toene.Text, -1), Spitze = new EisText("Spitze 0", 13, false, Toene.Text, -1), Titel = new EisText("Was wird geklickt?", 16, true, Toene.Text, -1), Frost = new EisText(Stil.Polar ? "eingefroren, solange es l\u00e4uft" : "gesperrt, solange es l\u00e4uft", 12.5, false, Toene.Leise, 1);
    public readonly PolarDiagramm Diagramm = new PolarDiagramm(); public readonly NorbertFigur Norbert = new NorbertFigur(); public readonly Schneeblase Blase = new Schneeblase();
    public readonly Lampenblock Start = new Lampenblock(); public readonly EisListe Liste = new EisListe();
    public readonly EisReihe Was = new EisReihe(), Einheit = new EisReihe { Rinne = true }, Muster = new EisReihe { Hoch = true, Groesse = 12.5 }, StoppArt = new EisReihe { Rinne = true };
    public readonly EisZahl Tempo = new EisZahl(), StoppWert = new EisZahl { Max = 9999999 };
    public readonly EisKnopf Aendern = new EisKnopf { Text = "\u00c4ndern", Symbol = Zeichen.Stift }, Dazu = new EisKnopf { Text = "Hinzuf\u00fcgen", Symbol = Zeichen.Plus }, Weg = new EisKnopf { Text = "Entfernen", Symbol = Zeichen.Weg };
    public readonly EisKnopf[] Vorlagen = { new EisKnopf { Text = "Gem\u00fctlich 5/s", Symbol = Zeichen.Tempo1 }, new EisKnopf { Text = "Schnell 10/s", Symbol = Zeichen.Tempo2 }, new EisKnopf { Text = "Turbo 30/s", Symbol = Zeichen.Tempo3 } };
    public readonly List<Fragezeichen> Fragen = new List<Fragezeichen>();

    public KlickSeite(Polarfarbe farbe) {
        for (int i = 0; i < 2; i++) {       // 0 bereit, 1 laeuft
            Zustand z = new Zustand(); SzenenPlan p = z.Plan = new SzenenPlan(); bool l = i == 1; p.Farbe = farbe; p.Horizont = 214; p.LichtFuss = 128; p.LichtStaerke = l && Stil.Polar ? 0.16 : 1;
            p.LampeX = 302; p.LampeY = 304; p.Lampe = l ? Licht.Hex(0xFF5A48) : Licht.Hex(0xFFA63D);
            z.Scheiben.Add(new Scheibe { Ort = new Rect(14, 52, 124, 100), Saat = 5, Risse = 0, Blasen = false, Fase = 8, Deckel = 0.092, Ecken = new double[] { 9, 16, 11, 20 }, Farne = new double[] { 0, 0.75, 0, 0.35 }, Trueb = 0.15 });
            z.Scheiben.Add(new Scheibe { Ort = new Rect(12, 310, 436, 258), Saat = 2, Gefroren = l ? 0.8 : 0 });
            z.Scheiben.Add(new Scheibe { Ort = new Rect(12, 580, 436, 128), Saat = 13, Risse = 1, Trueb = 0.15, Ton = new Licht(0.62, 0.66, 1.0), Gefroren = l ? 0.8 : 0, Ecken = new double[] { 10, 22, 12, 26 }, Farne = new double[] { 0.5, 0, 0.9, 1 } });
            Zustaende.Add(z);
        }
        Diagramm.Farben = farbe; Norbert.WarmesLicht = true;
        Setze(new Schneefall { Boden = 296 }, 0, 0, 460, 300);
        Setze(Diagramm, 140, 0, 306, 184);
        Setze(Rate, 28, 58, 100, 48); Setze(new EisText("Klicks/s", 13, false, Toene.Leise, -1), 29, 102, 90, 19); Setze(Spitze, 29, 122, 100, 18);
        if (Stil.Schlicht) Frage("Das Wellen-Diagramm", 417, 56); else Frage("Das Wellen-Diagramm", 425, 46);
        Setze(Norbert, 14, 170, 128, 140); Setze(Blase, 158, 186, 288, 42); Setze(Start, 156, 234, 288, 70);

        Setze(Titel, 28, 330, 180, 24); Setze(Frost, 180, 330, 250, 24); if (Stil.Polar) Frost.Symbol = Zeichen.Flocke; Setze(Weg, 300, 330, 100, 25); Weg.Groesse = 12.5; Frage("Was wird geklickt?", 408, 330);
        Liste.LeerText = "Noch leer. Unten etwas ausw\u00e4hlen und hinzuf\u00fcgen."; Setze(Liste, 28, 358, 404, 90);
        Was.Mit("Taste W", Zeichen.Taste, 1.3).Mit("Links", Zeichen.MausLinks, 1).Mit("Rechts", Zeichen.MausRechts, 1).Mit("Mitte", Zeichen.MausMitte, 1); Setze(Was, 28, 455, 404, 30);
        Setze(Tempo, 28, 491, 74, 30); Einheit.Mit("pro s", Zeichen.Ohne, 1.35).Mit("ms", Zeichen.Ohne, 1).Mit("s", Zeichen.Ohne, 0.8); Setze(Einheit, 107, 491, 130, 30);
        Setze(Aendern, 243, 491, 77, 30); Setze(Dazu, 325, 491, 107, 30); Setze(new EisMulde(), 28, 527, 404, 25); for (int i = 0; i < 3; i++) { Vorlagen[i].Nackt = true; Vorlagen[i].Groesse = 12.5; Setze(Vorlagen[i], 30 + i * 134, 529, 132, 21); }

        Muster.Mit("Konstant", Zeichen.Konstant, 1).Mit("Welle", Zeichen.Welle, 1).Mit("Turbo-Rampe", Zeichen.Rampe, 1).Mit("Herzschlag", Zeichen.Herz, 1); Setze(Muster, 28, 594, 374, 54); Frage("Tempo-Muster", 408, 609);
        Setze(new EisText("Auto-Stopp", 13.5, false, Toene.Text, -1), 29, 658, 76, 32); StoppArt.Mit("Nie", Zeichen.Ohne, 0.6).Mit("nach Klicks", Zeichen.Ohne, 1.2).Mit("nach Minuten", Zeichen.Ohne, 1.35); Setze(StoppArt, 104, 659, 214, 30);
        Setze(StoppWert, 324, 659, 78, 30); Frage("Auto-Stopp", 408, 662);
        if (Stil.Retro) Retro.Ordne(this);
        ZeigeLauf(false);
    }
    void Frage(string t, double x, double y) { Fragezeichen f = new Fragezeichen(t); Fragen.Add(f); Setze(f, x, y, 24, 24); }
    // Ohne Norbert ruecken Blase und Startknopf nach links.
    public void ZeigeNorbert(bool da) {
        if (Stil.Retro) { Norbert.Visibility = Visibility.Collapsed; return; }
        Norbert.Visibility = da ? Visibility.Visible : Visibility.Collapsed; double x = da ? 158 : 18;
        Blase.Zipfel = da ? (Point?)new Point(-13, 24) : null; Blase.Hoechstens = Blase.Width = 446 - x; SetLeft(Blase, x); Blase.InvalidateVisual(); SetLeft(Start, x - 2); Start.Width = 446 - x; Start.InvalidateVisual();
    }
    // Laeuft der Klicker, friert die untere Haelfte ein: sichtbar gesperrt, aber weiter lesbar.
    public void ZeigeLauf(bool an) {
        Nr = an ? 1 : 0; Start.Laeuft = an; Diagramm.Ruht = !an; Start.Text = an ? "Stopp" : "Start"; foreach (FrameworkElement e in new FrameworkElement[] { Liste, Was, Tempo, Einheit, Aendern, Dazu, Weg, Muster, StoppArt, StoppWert }) e.IsEnabled = !an;
        foreach (EisKnopf k in Vorlagen) k.IsEnabled = !an; if (Stil.Retro) { Frost.Visibility = Visibility.Collapsed; return; }      // graue Felder sagen es schon
        Weg.Visibility = an ? Visibility.Collapsed : Visibility.Visible; Frost.Visibility = an ? Visibility.Visible : Visibility.Collapsed; SetLeft(Frost, 150);
    }
}

public class SpassSeite : Buehne {
    public readonly EisText Rang = new EisText("", 24, true, Toene.Text, -1), Stufe = new EisText("", 13, false, Toene.Leise, -1), Stand1 = new EisText("", 13, false, Toene.Text, -1), Test = new EisText("", 13.5, false, Toene.Text, -1), Summe = new EisText("", 13, false, Toene.Text, 0), ErfolgsTitel = new EisText("", 16, true, Toene.Text, -1), Wie = new EisText("", 13.5, false, Toene.Text, -1), Wann = new EisText("", 13, false, Toene.Licht, 1), Rekord = new EisText("", 13, false, Toene.Leise, 1);
    public readonly Lichtrohr RangRohr = new Lichtrohr(), Du = new Lichtrohr(), Er = new Lichtrohr { Warm = true }; public readonly NorbertFigur Norbert = new NorbertFigur(); public readonly Hackeis TestKnopf = new Hackeis(); public readonly Zapfenwoche Woche = new Zapfenwoche(); public readonly Fundkammer Erfolge = new Fundkammer(); public readonly List<Fragezeichen> Fragen = new List<Fragezeichen>();
    public static SzenenPlan OberePlan(Polarfarbe f) { SzenenPlan p = new SzenenPlan(); p.Farbe = f; p.Horizont = 126; p.Schnee = 184; p.Wasser = 207; p.LichtFuss = 92; p.LichtStaerke = 1; p.Saat = 8; return p; }
    public SpassSeite(Polarfarbe farbe) {
        Zustand z = new Zustand(); z.Plan = OberePlan(farbe);
        z.Scheiben.Add(new Scheibe { Ort = new Rect(14, 52, 290, 112), Saat = 21, Risse = 1, Blasen = false, Fase = 6.5, Trueb = 0.1, Ecken = new double[] { 22, 9, 18, 10 }, Farne = new double[] { 0.7, 0, 0.8, 0.3 } });
        z.Scheiben.Add(new Scheibe { Ort = new Rect(12, 192, 436, 176), Saat = 9 }); z.Scheiben.Add(new Scheibe { Ort = new Rect(12, 379, 436, 156), Saat = 31, Trueb = 0.2, Ton = new Licht(0.56, 0.70, 0.95), Ecken = new double[] { 20, 9, 13, 24 }, Farne = new double[] { 0.4, 0.4, 1, 0.5 } });
        z.Scheiben.Add(new Scheibe { Ort = new Rect(12, 546, 436, 164), Saat = 17, Risse = 1, Fase = 8, Deckel = 0.11, Trueb = 0.15, Ton = new Licht(0.62, 0.66, 1.0), Ecken = new double[] { 9, 24, 15, 11 }, Farne = new double[] { 0.5, 0.2, 0.7, 1 } }); Zustaende.Add(z);
        Setze(new Schneefall { Boden = 180, Flocken = 22 }, 0, 0, 460, 190);
        Setze(Stufe, 31, 66, 200, 18); Setze(Rang, 30, 82, 250, 32); Setze(RangRohr, 31, 117, 258, 13); Setze(Stand1, 31, 133, 262, 20); Frage("R\u00e4nge und Erfolge", 268, 66);
        Setze(Norbert, 314, 52, 128, 140);
        Setze(new EisText("Klicktest", 16, true, Toene.Text, -1), 28, 214, 150, 24); Setze(Rekord, 180, 214, 222, 24); Frage("Klicktest", 408, 214);
        Setze(TestKnopf, 28, 240, 404, 54); Setze(new EisText("Du", 13, false, Toene.Text, -1), 29, 298, 60, 18); Setze(Du, 84, 301, 348, 12); Setze(new EisText("Klicker", 13, false, Toene.Text, -1), 29, 315, 60, 18); Setze(Er, 84, 318, 348, 12); Setze(Test, 29, 333, 400, 20);
        Setze(new EisText("Letzte 7 Tage", 16, true, Toene.Text, -1), 28, 390, 160, 22); Setze(Woche, 28, 411, 404, 94); Setze(Summe, 28, 503, 404, 18);
        Setze(ErfolgsTitel, 28, 556, 220, 24); Setze(Wann, 222, 557, 209, 24); Setze(Erfolge, 28, 585, 404, 86); Setze(Wie, 29, 677, 402, 20);
        if (Stil.Retro) Retro.Ordne(this);
    }
    void Frage(string t, double x, double y) { Fragezeichen f = new Fragezeichen(t); Fragen.Add(f); Setze(f, x, y, 24, 24); }
}

public class OptionenSeite : Buehne {
    public readonly EisReihe Schalter = new EisReihe { Rinne = true }, Thema = new EisReihe(), Polarlicht = new EisReihe(), Klang = new EisReihe { Rinne = true }, NorbertDa = new EisReihe { Rinne = true }; public readonly EisKnopf Anleitung = new EisKnopf { Text = "Noch einmal zeigen" }; public readonly NorbertFigur Norbert = new NorbertFigur(); public readonly Schneeblase Blase = new Schneeblase(); public readonly EisText Fassung = new EisText("", 13, false, Toene.Leise, 0);
    public OptionenSeite(Polarfarbe farbe) {
        Zustand z = new Zustand(); z.Plan = SpassSeite.OberePlan(farbe); z.Scheiben.Add(new Scheibe { Ort = new Rect(12, 192, 436, 292), Saat = 9 }); z.Scheiben.Add(new Scheibe { Ort = new Rect(12, 496, 436, 196), Saat = 23, Trueb = 0.15, Ton = new Licht(0.62, 0.66, 1.0), Ecken = new double[] { 22, 10, 26, 13 }, Farne = new double[] { 0.6, 0.3, 1, 0.8 } }); Zustaende.Add(z);
        Setze(new Schneefall { Boden = 180, Flocken = 26 }, 0, 0, 460, 190); Setze(Norbert, 24, 52, 128, 140); Setze(Blase, 168, 92, 270, 40); Blase.Hoechstens = 270;
        string[] n = { "Start und Stopp", "Theme", "Polarlicht", "Kl\u00e4nge", "Norbert", "Anleitung" }; FrameworkElement[] f = { Schalter, Thema, Polarlicht, Klang, NorbertDa, Anleitung };
        Setze(new EisText("Optionen", 16, true, Toene.Text, -1), 28, 214, 200, 24);
        for (int i = 0; i < 6; i++) { Setze(new EisText(n[i], 13.5, false, Toene.Text, -1), 29, 246 + i * 39, 110, 31); Setze(f[i], 142, 246 + i * 39, 290, 31); }
        Thema.Groesse = 12.5; Thema.Luecke = 4; double[] breit = { 0.85, 1.25, 0.85, 0.95 }; for (int i = 0; i < 4; i++) Thema.Mit(Stil.Namen[i], Zeichen.Ohne, breit[i]); foreach (string t in new string[] { "F6", "F7", "F8", "F9", "F10" }) Schalter.Mit(t, Zeichen.Ohne, 1); foreach (Polarfarbe p in Polarfarbe.Alle) { Polarlicht.Mit(p.Name, Zeichen.Ohne, 1); Polarlicht.Stuecke[Polarlicht.Stuecke.Count - 1].Muster = p; }
        Klang.Mit("An", Zeichen.Ohne, 1).Mit("Aus", Zeichen.Ohne, 1); NorbertDa.Mit("Sichtbar", Zeichen.Ohne, 1).Mit("Versteckt", Zeichen.Ohne, 1);
        Setze(new EisText("Gut zu wissen", 16, true, Toene.Text, -1), 30, 508, 200, 24);
        Setze(new EisText("Programme, die als Administrator laufen, nehmen die Klicks nicht an.", 13, false, Toene.Text, -1), 30, 534, 400, 38);
        Setze(new EisText("Viele Online-Spiele verbieten Auto-Klicker, das kann zum Bann f\u00fchren. Nutze ihn nur, wo es erlaubt ist.", 13, false, Toene.Text, -1), 30, 576, 400, 38);
        Setze(new EisText("Alles bleibt auf deinem PC, der Klicker geht nie ins Internet.", 13, false, Toene.Text, -1), 30, 620, 400, 20); Setze(Fassung, 30, 652, 400, 20);
        if (Stil.Retro) Retro.Ordne(this);
    }
}

public class HilfeSeite {
    public readonly string Titel, Text; public readonly Laune Laune;
    public HilfeSeite(string titel, string text, Laune laune) { Titel = titel; Text = text; Laune = laune; }
}
// Erklaerkarte: eine klare Eisscheibe vor dem beschlagenen Fenster. Das Bild dahinter wird beim Oeffnen einmal gerechnet.
public class HilfeKarte : Buehne {
    public readonly NorbertFigur Norbert = new NorbertFigur(); readonly EisText titel = new EisText("", 21, true, Toene.Text, -1), zaehler = new EisText("", 13, false, Toene.Leise, -1); readonly StackPanel absaetze = new StackPanel();
    public readonly EisKnopf Weiter = new EisKnopf { Art = Art.Hell, Groesse = 14 }, Zurueck = new EisKnopf { Text = "Zur\u00fcck", Groesse = 14 }; IList<HilfeSeite> seiten; int nr; public Rect Karte; public bool MitNorbert = true; FrameworkElement hinter; readonly Button zu; public event EventHandler Geschlossen; public double RechenMs;
    public HilfeKarte() {
        Visibility = Visibility.Collapsed; Background = Brushes.Transparent; KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle); Zustand z = new Zustand(); z.Plan = new SzenenPlan(); Zustaende.Add(z);
        Weiter.Click += delegate { if (nr + 1 < seiten.Count) Zeige(nr + 1); else Schliesse(); }; Zurueck.Click += delegate { if (nr > 0) Zeige(nr - 1); };
        Setze(Norbert, 40, 0, 128, 140); Setze(titel, 184, 0, 232, 30); Setze(absaetze, 184, 0, 232, 300); Setze(zaehler, 48, 0, 100, 30); Setze(Zurueck, 214, 0, 92, 32); Setze(Weiter, 314, 0, 102, 32);
        if (!Stil.Retro) return;
        titel.Groesse = 13.5; titel.Farbe = Retro.Weiss; Weiter.Groesse = Zurueck.Groesse = 13; Button x = new Retro.Fensterknopf(2); x.Click += delegate { Schliesse(); }; Setze(x, 411, 0, 21, 21); zu = x;
    }
    public void Oeffne(IList<HilfeSeite> neu, FrameworkElement dahinter) { seiten = neu; hinter = dahinter; Visibility = Visibility.Visible; Zeige(0); }
    public void Schliesse() { Visibility = Visibility.Collapsed; Jetzt.Unten = null; Jetzt.Bild = null; if (Geschlossen != null) Geschlossen(this, EventArgs.Empty); }
    void Zeige(int n) {
        double x = MitNorbert ? 184 : Stil.Retro ? 92 : 48, breit = 416 - x; Norbert.Visibility = MitNorbert ? Visibility.Visible : Visibility.Collapsed; SetLeft(titel, x); SetLeft(absaetze, x); titel.Width = absaetze.Width = breit;
        nr = n; HilfeSeite s = seiten[n]; titel.Text = s.Titel; Norbert.Laune = s.Laune; absaetze.Children.Clear(); double h = 0;
        foreach (string t in s.Text.Split('\n')) { if (t == "") { absaetze.Children.Add(new Border { Height = 9 }); h += 9; continue; } FormattedText m = Schrift.Satz(t, 13.5, false, false, Toene.Text); m.MaxTextWidth = breit; EisText e = new EisText(t, 13.5, false, Toene.Text, -1) { Height = Math.Ceiling(m.Height) + 1, Width = breit }; absaetze.Children.Add(e); h += e.Height; }
        double hoch = Stil.Retro ? Math.Max(148, h + 104) : Math.Max(MitNorbert ? 236 : 150, h + 126), oben = Math.Round((720 - hoch) / 2) + 20; Weiter.Text = n + 1 < seiten.Count ? "Weiter" : "Alles klar"; Zurueck.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed; zaehler.Text = seiten.Count > 1 ? (n + 1) + " von " + seiten.Count : "";
        SetTop(titel, oben + 24); SetTop(absaetze, oben + 60); absaetze.Height = h; SetTop(Norbert, oben + hoch - 196); SetTop(Weiter, oben + hoch - 52); SetTop(Zurueck, oben + hoch - 52); SetTop(zaehler, oben + hoch - 51);
        Karte = new Rect(24, oben, 412, hoch);
        if (Stil.Retro) { Weiter.Text = n + 1 < seiten.Count ? "Weiter >" : "OK"; Zurueck.Text = "< Zur\u00fcck"; SetLeft(titel, 34); titel.Width = 360; SetTop(titel, oben - 1); SetTop(absaetze, oben + 42); SetTop(zu, oben + 4); Weiter.Height = Zurueck.Height = 26; Weiter.Width = Zurueck.Width = 88; SetLeft(Weiter, 334); SetLeft(Zurueck, 240); SetTop(Weiter, oben + hoch - 40); SetTop(Zurueck, oben + hoch - 40); SetTop(zaehler, oben + hoch - 42); }
        if (Stil.Schlicht) { InvalidateVisual(); foreach (UIElement e in Children) e.InvalidateVisual(); return; }
        System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); double d = Dichte; RenderTargetBitmap b = new RenderTargetBitmap((int)Math.Round(460 * d), (int)Math.Round(720 * d), 96 * d, 96 * d, PixelFormats.Pbgra32); hinter.UpdateLayout(); b.Render(hinter);
        Puffer klar = Glas.AusBild(b, d), leicht = klar.Weich(4), stark = klar.Weich(15), p = leicht.Kopie();
        for (int i = 0; i < p.D.Length; i++) p.D[i] = p.D[i] * 0.42f + 0.004f;      // beschlagen und abgedunkelt
        Glas.Setze(p, klar, stark, stark, new Scheibe { Ort = new Rect(24, oben, 412, hoch), Saat = 41, Fase = 14, Trueb = 1, Deckel = 0.10, Ecken = new double[] { 24, 11, 30, 14 }, Farne = new double[] { 1.1, 0.5, 1.2, 0.9 }, Risse = 2 }, Polarfarbe.Alle[0]);
        Jetzt.Bild = p.AlsBild(); Jetzt.Unten = p; Stand++; RechenMs = w.Elapsed.TotalMilliseconds; InvalidateVisual(); Weiter.InvalidateVisual(); Zurueck.InvalidateVisual(); foreach (UIElement e in Children) e.InvalidateVisual();
    }
}

// Alles zusammen: Seiten, Kopfzeile, Hilfe. Haengt in jedem beliebigen Fenster.
public class Ansicht : Grid {
    public KlickSeite Klicken; public SpassSeite Spass; public OptionenSeite Optionen; public readonly HilfeKarte Hilfe = new HilfeKarte(); readonly Grid seiten = new Grid(); int seite; public double Dichte = 1;
    public Retro.Leiste Leiste;       // nur im Theme Retro
    public event Action<int> Reiter; public event Action<string> HilfeGewuenscht; public event Action Klein, Zu;
    public Ansicht(Polarfarbe f) { Width = 460; Height = 720; ClipToBounds = true; UseLayoutRounding = true; Children.Add(seiten); Children.Add(Hilfe); Baue(f);
        if (!Stil.Retro) return;
        Height += Retro.Leistenhoehe; seiten.Margin = Hilfe.Margin = new Thickness(0, Retro.Leistenhoehe, 0, 0); Leiste = new Retro.Leiste(); Children.Add(Leiste); Children.Add(new Retro.Rahmen());
        Leiste.Klein.Click += delegate { if (Klein != null) Klein(); }; Leiste.Zu.Click += delegate { if (Zu != null) Zu(); };
    }
    public void Baue(Polarfarbe f) {
        seiten.Children.Clear(); Klicken = new KlickSeite(f); Spass = new SpassSeite(f); Optionen = new OptionenSeite(f); int i = 0;
        foreach (Buehne b in Seiten) { b.Width = 460; b.Height = 720; Kopfzeile(b, i++); seiten.Children.Add(b); }
        foreach (Fragezeichen q in Klicken.Fragen) Verbinde(q); foreach (Fragezeichen q in Spass.Fragen) Verbinde(q); ZeigeSeite(seite);
    }
    void Verbinde(Fragezeichen q) { q.Click += delegate { if (HilfeGewuenscht != null) HilfeGewuenscht(q.Thema); }; }
    public Buehne[] Seiten { get { return new Buehne[] { Klicken, Spass, Optionen }; } }
    void Kopfzeile(Buehne b, int nr) {
        EisReihe r = new EisReihe { Frei = true, Groesse = 14.5, Luecke = 4 }; r.Mit("Klicken", Zeichen.Ohne, 1).Mit("Spa\u00df", Zeichen.Ohne, 0.85).Mit("Optionen", Zeichen.Ohne, 1.1); r.Gewaehlt = nr;
        r.Geklickt += delegate(int n) { r.Gewaehlt = nr; ZeigeSeite(n); if (Reiter != null) Reiter(n); }; if (Stil.Retro) { r.Luecke = 0; r.Groesse = 13; } b.Setze(r, Stil.Retro ? 10 : 14, Stil.Retro ? 13 : 9, Stil.Retro ? 230 : 262, Stil.Retro ? 26 : 30);
        Fragezeichen q = new Fragezeichen("Anleitung"); Verbinde(q); b.Setze(q, 366, 11, 26, 26);
        EisKnopf k = new EisKnopf { Nackt = true, Symbol = Zeichen.Klein }, z = new EisKnopf { Nackt = true, Symbol = Zeichen.Zu }; System.Windows.Automation.AutomationProperties.SetName(k, "Verkleinern"); System.Windows.Automation.AutomationProperties.SetName(z, "Schlie\u00dfen");
        if (Stil.Schlicht) { SetzeRechts(q); return; }     // eigene Titelleiste
        k.Click += delegate { if (Klein != null) Klein(); }; z.Click += delegate { if (Zu != null) Zu(); }; b.Setze(k, 396, 11, 26, 26); b.Setze(z, 424, 11, 26, 26);
    }
    static void SetzeRechts(FrameworkElement q) { Canvas.SetLeft(q, 420); }
    public int Seite { get { return seite; } }
    public void ZeigeSeite(int n) { seite = n; int i = 0; foreach (Buehne b in Seiten) b.Visibility = i++ == n ? Visibility.Visible : Visibility.Collapsed; }
    public void SetzeDichte(double d) { Dichte = d; Schrift.Dichte = d; Hilfe.Dichte = d; foreach (Buehne b in Seiten) b.Dichte = d; }
    public void Oeffne(IList<HilfeSeite> s) { Hilfe.Oeffne(s, seiten); Hilfe.Weiter.Focus(); }
    // Nur was gerade zu sehen ist, wird bewegt.
    public void Schritt(double t) { Bewege(Hilfe.Visibility == Visibility.Visible ? (Panel)Hilfe : Seiten[seite], t); }
    // Fenster sichtbar, aber nicht aktiv: nur Diagramm und Norbert.
    public void Sparsam(double t) { if (seite != 0 || Hilfe.Visibility == Visibility.Visible) return; Klicken.Diagramm.Schritt(t); Klicken.Norbert.Schritt(t); }
    static void Bewege(Panel p, double t) { foreach (UIElement e in p.Children) { IBewegt b = e as IBewegt; if (b != null && e.Visibility == Visibility.Visible) b.Schritt(t); } }
}
}
