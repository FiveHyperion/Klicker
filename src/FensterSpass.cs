// Seite "Spass" des Hauptfensters: Rang, Klicktest, letzte sieben Tage und Erfolge.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Threading;
using Eis;

public partial class KlickerFenster {
    static readonly CultureInfo deutsch = CultureInfo.GetCultureInfo("de-DE");
    static readonly string[] wochentage = { "So", "Mo", "Di", "Mi", "Do", "Fr", "Sa" };
    const int TestSekunden = 5;
    readonly DispatcherTimer testTakt = new DispatcherTimer();
    readonly Stopwatch testUhr = new Stopwatch();
    int testKlicks;
    bool testSperre;

    static string Zahl(long n) { return n.ToString("N0", deutsch); }
    static string Kurz(long n) {
        if (n < 10000) return Zahl(n);
        return n < 1000000 ? (n / 1000) + "k" : (n / 1000000.0).ToString("0.#", deutsch) + "M";
    }
    static string Komma(double w) { return w <= 0 ? "0" : w.ToString("0.0", deutsch); }
    static string ProSekunde(int n) { return Komma(n / (double)TestSekunden); }

    // Bild und Kurztext im Feld eines Erfolgs
    static Fund FundFuer(Erfolg e) {
        Fund f = new Fund { Name = e.Name, Text = e.Beschreibung };
        switch (e.Id) {
            case "klicks1": f.Kurz = "1"; break;
            case "klicks100": f.Kurz = "100"; break;
            case "klicks1000": f.Kurz = "1k"; break;
            case "klicks10000": f.Kurz = "10k"; break;
            case "klicks100000": f.Kurz = "100k"; break;
            case "klicks1000000": f.Kurz = "1M"; break;
            case "klicks10000000": f.Kurz = "10M"; break;
            case "tag5000": f.Symbol = Zeichen.Sonne; f.Kurz = "5k"; break;
            case "laeufe10": f.Symbol = Zeichen.Kreis; f.Kurz = "10"; break;
            case "laeufe100": f.Symbol = Zeichen.Kreis; f.Kurz = "100"; break;
            case "zeit1h": f.Symbol = Zeichen.Uhr; f.Kurz = "1 h"; break;
            case "zeit10h": f.Symbol = Zeichen.Uhr; f.Kurz = "10 h"; break;
            case "tempo15": f.Symbol = Zeichen.Blitz; f.Kurz = "15"; break;
            case "tempo50": f.Symbol = Zeichen.Blitz; f.Kurz = "50"; break;
            case "vielfalt3": f.Symbol = Zeichen.Drei; break;
            case "woche": f.Kurz = "7"; break;
            case "mahlzeit": f.Symbol = Zeichen.Fisch; break;
            default: f.Symbol = Zeichen.Ziel; break;
        }
        return f;
    }
    void VerbindeSpass() {
        SpassSeite s = a.Spass;
        foreach (Erfolg e in erfolge.Alle) s.Erfolge.Alle.Add(FundFuer(e));
        s.Erfolge.Geaendert += delegate { Beschreibe(); };
        s.Woche.Kurz = Kurz;
        s.Norbert.Gestreichelt += delegate { Streichle(); };
        s.TestKnopf.Click += delegate { Testklick(); };
        if (!testUhr.IsRunning) testKlicks = 0;
    }
    void Beschreibe() {
        SpassSeite s = a.Spass; Erfolg e = erfolge.Alle[s.Erfolge.Gewaehlt];
        s.Wie.Text = e.Name + ": " + e.Beschreibung;
        s.Wann.Text = e.Freigeschaltet.HasValue ? "geschafft am " + e.Freigeschaltet.Value.ToString("d.M.yy", deutsch) : (int)(e.Fortschritt * 100) + " % geschafft";
    }
    // Nur aufrufen, solange die Seite zu sehen ist.
    void ZeigeSpass(DateTime jetzt) {
        SpassSeite s = a.Spass; Rang r = Rang.Fuer(statistik.KlicksGesamt);
        s.Stufe.Text = "Rang " + r.Stufe + " von " + Rang.Anzahl; s.Rang.Text = r.Titel; s.RangRohr.Anteil = r.Fortschritt;
        s.Stand1.Text = Zahl(statistik.KlicksGesamt) + " Klicks" + (r.Naechster < 0 ? ", h\u00f6chster Rang!" : ", ab " + Kurz(r.Naechster) + ": " + r.NaechsterTitel);
        TagesWert[] w = statistik.LetzteSiebenTage(jetzt); Tag[] tage = new Tag[w.Length]; bool neu = s.Woche.Tage.Length != w.Length;
        for (int i = 0; i < w.Length; i++) {
            tage[i] = new Tag { Name = i == w.Length - 1 ? "heute" : wochentage[(int)w[i].Tag.DayOfWeek], Klicks = w[i].Klicks };
            neu |= !neu && (s.Woche.Tage[i].Klicks != tage[i].Klicks || s.Woche.Tage[i].Name != tage[i].Name);
        }
        if (neu) { s.Woche.Tage = tage; s.Woche.InvalidateVisual(); }
        s.Summe.Text = "Heute " + Zahl(statistik.KlicksAm(jetzt.Date)) + "     L\u00e4ufe " + Zahl(statistik.Laeufe) + "     Bestes Tempo " + Komma(statistik.BesteProSekunde) + "/s";
        s.ErfolgsTitel.Text = "Erfolge: " + erfolge.AnzahlFrei + " von " + erfolge.Alle.Count;
        neu = false;
        for (int i = 0; i < erfolge.Alle.Count; i++) {
            double f = erfolge.Alle[i].Fortschritt; Fund x = s.Erfolge.Alle[i];
            if (Math.Abs(x.Fortschritt - f) > 0.005 || f >= 1 && !x.Frei) { x.Fortschritt = f; neu = true; }
        }
        if (neu) s.Erfolge.InvalidateVisual();
        Beschreibe();
        s.Rekord.Text = werte.BesterTest > 0 ? "Dein Rekord: " + werte.BesterTest + " Klicks" : "";
        if (!testUhr.IsRunning && testKlicks == 0) s.Test.Text = "Der erste Klick startet die Zeit.";
    }

    // --- Klicktest ---
    void Testklick() {
        if (testSperre) return;
        if (!testUhr.IsRunning) { testKlicks = 0; testUhr.Restart(); testTakt.Start(); }
        testKlicks++;
        a.Spass.TestKnopf.Schlaege = testKlicks; a.Spass.TestKnopf.Text = testKlicks.ToString();
    }
    void Testtakt() {
        SpassSeite s = a.Spass; double t = testUhr.Elapsed.TotalSeconds;
        if (testSperre) {       // kurz warten, damit Nachklicks keinen neuen Test starten
            if (t >= TestSekunden + 1.5) { testSperre = false; testUhr.Reset(); testTakt.Stop(); s.TestKnopf.Schlaege = 0; s.TestKnopf.Text = "Nochmal!"; }
            return;
        }
        double tempo = EingestelltesTempo(), klicker = tempo * Math.Min(t, TestSekunden), ziel = Math.Max(Math.Max(tempo * TestSekunden, testKlicks), 40);
        s.Du.Anteil = testKlicks / ziel; s.Er.Anteil = klicker / ziel;
        if (t < TestSekunden) { s.Test.Text = "Noch " + (TestSekunden - t).ToString("0.0", deutsch) + " Sekunden"; return; }
        testSperre = true;
        bool rekord = testKlicks > werte.BesterTest;
        s.Test.Text = (rekord ? "Neuer Rekord: " : "Geschafft: ") + testKlicks + " Klicks, " + ProSekunde(testKlicks) + " pro Sekunde" + (testKlicks > klicker ? ". Klicker besiegt!" : "");
        if (!rekord) return;
        werte.BesterTest = Math.Min(1000, testKlicks); Speichere(false); klaenge.Spiele(Klang.Erfolg);
        s.Rekord.Text = "Dein Rekord: " + werte.BesterTest + " Klicks";
    }
}
