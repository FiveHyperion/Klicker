// Hauptfenster: verbindet Motor, Einstellungen und Statistik mit den Seiten aus src/anzeige.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Eis;
using Keys = System.Windows.Forms.Keys;

public partial class KlickerFenster : Window {
    [StructLayout(LayoutKind.Sequential)] struct Kasten { public int L, O, R, U; }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Kasten r);
    [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr form, bool neu);
    [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int l, int o, int r, int u, int b, int h);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int was, ref int wert, int groesse);

    const int Hotkey = 0x0312;
    static readonly string[] sprueche = {
        "Hihi, das kitzelt!", "Flossen hoch!", "Hast du Fisch dabei?", "Ich klicke, also bin ich.", "Klick macht gl\u00fccklich.",
        "Dieser Hoodie ist sehr bequem.", "Robbe im Dienst!", "Vergiss nicht zu trinken." };

    readonly Motor motor = new Motor();
    readonly Einstellungen werte;
    readonly Statistik statistik;
    readonly Erfolge erfolge;
    readonly Klaenge klaenge = new Klaenge();
    readonly string datei;
    readonly DispatcherTimer takt = new DispatcherTimer(DispatcherPriority.Normal), bildtakt = new DispatcherTimer(DispatcherPriority.Background);
    readonly Stopwatch uhr = Stopwatch.StartNew();
    readonly Queue<KeyValuePair<long, long>> messung = new Queue<KeyValuePair<long, long>>();

    Ansicht a;                  // wird bei jedem Theme-Wechsel neu gebaut
    HwndSource quelle;
    Keys taste = Keys.W;
    bool warteAufTaste, schalterOk = true, fuellt, verdeckt, windowsEnde;
    string hinweis = "", spruch = "";
    long hinweisBis, spruchBis, countdownBis = -1, zuletztAktiv, gespeichertUm;
    int schritt, spruchNr;
    double rate;

    KlickSeite K { get { return a.Klicken; } }
    string Taste { get { return werte.Schalter.ToString(); } }

    public KlickerFenster(string einstellungsDatei) {
        datei = einstellungsDatei;
        string ordner = Path.GetDirectoryName(datei);
        bool neu = !File.Exists(datei);
        werte = Einstellungen.Laden(datei);
        if (neu) werte.Aktionen.Add(Aktion.FuerMaus(0, 100));       // sofort startbereit
        statistik = Statistik.Laden(Path.Combine(ordner, "statistik.json"));
        erfolge = Erfolge.Laden(Path.Combine(ordner, "erfolge.json"));
        erfolge.Pruefe(statistik, DateTime.Now);
        klaenge.An = werte.Klaenge;

        Title = "Klicker " + System.Windows.Forms.Application.ProductVersion;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        try {
            using (Icon i = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location))
                Icon = Imaging.CreateBitmapSourceFromHIcon(i.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            Stil.Symbol = Icon;
        } catch (Exception) { }
        BaueAnsicht(0);

        MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (!Stil.Klassik && e.GetPosition(a).Y < (Stil.Retro ? Retro.Leistenhoehe : 44)) DragMove(); };
        PreviewKeyDown += delegate(object o, KeyEventArgs e) { TasteGedrueckt(e); };
        Activated += delegate { StelleBildtakt(); };
        Deactivated += delegate { StelleBildtakt(); };
        StateChanged += delegate { StelleBildtakt(); };
        takt.Interval = TimeSpan.FromMilliseconds(100); takt.Tick += delegate { Takt(); };
        bildtakt.Interval = TimeSpan.FromMilliseconds(40); bildtakt.Tick += delegate { a.Schritt(uhr.Elapsed.TotalSeconds); };
        testTakt.Interval = TimeSpan.FromMilliseconds(50); testTakt.Tick += delegate { Testtakt(); };
        Application app = Application.Current;
        if (app != null) app.SessionEnding += delegate { windowsEnde = true; };
    }

    // --- Aufbau ---
    void BaueAnsicht(int seite) {
        PolarDiagramm alt = a == null ? null : K.Diagramm;
        Stil.Jetzt = (Thema)werte.Thema;
        a = new Ansicht(Polarfarbe.Alle[werte.Polarlicht]);
        if (alt != null) K.Diagramm.Uebernimm(alt);
        Verbinde();
        Fuelle();
        a.ZeigeSeite(seite);
        WindowStyle = Stil.Klassik ? WindowStyle.SingleBorderWindow : WindowStyle.None;
        Background = Toene.P(Stil.Schlicht ? 0xF0F0F0 : 0x0C2140, 1);
        // Auf niedrigen Bildschirmen wird alles gleichmaessig kleiner.
        double rand = Stil.Klassik ? SystemParameters.WindowCaptionHeight + 14 : 0, k = Math.Min(1, (SystemParameters.WorkArea.Height - rand) / a.Height);
        a.LayoutTransform = k < 1 ? new ScaleTransform(k, k) : null;
        Content = a;
        if (quelle != null) { Forme(); Male(k); }
    }
    // Zuerst die sichtbare Seite, die anderen danach.
    void Male(double masstab) {
        Ansicht neu = a;
        neu.SetzeDichte(quelle.CompositionTarget.TransformToDevice.M11 * masstab);
        Buehne vorn = neu.Seiten[neu.Seite];
        vorn.Bereit += delegate {
            foreach (Buehne b in neu.Seiten) if (b != vorn) b.RechneNebenbei();
            if (!werte.HilfeGesehen && neu == a) Hilf("Anleitung");
        };
        vorn.RechneNebenbei();
    }
    void Verbinde() {
        KlickSeite k = K; Ansicht neu = a;
        a.Klein += delegate { WindowState = WindowState.Minimized; };
        a.Zu += delegate { Close(); };
        a.Reiter += delegate(int n) { WahlBeenden(); if (n == 1) ZeigeSpass(DateTime.Now); Zeige(); };
        a.HilfeGewuenscht += Hilf;
        a.Hilfe.Geschlossen += delegate { if (werte.HilfeGesehen) return; werte.HilfeGesehen = true; Speichere(false); };
        // Ein Klick neben die Karte schliesst nur die Karte.
        a.Hilfe.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (!neu.Hilfe.Karte.Contains(e.GetPosition(neu.Hilfe))) neu.Hilfe.Schliesse(); };

        k.Norbert.Gestreichelt += delegate { Streichle(); };
        k.Start.Click += delegate { StartKnopf(); };
        k.Liste.Geaendert += delegate { LiesAuswahl(); };
        k.Was.Geklickt += delegate(int n) { if (n == 0) WarteAufTaste(); else WahlBeenden(); };
        k.Was.Geaendert += delegate { if (k.Was.Gewaehlt != 0) WahlBeenden(); };
        k.Einheit.Geaendert += delegate { EinheitGewechselt(); };
        k.Dazu.Click += delegate { Hinzufuegen(); };
        k.Aendern.Click += delegate { Aendere(); };
        k.Weg.Click += delegate { Entferne(); };
        int[] tempo = { 5, 10, 30 };
        for (int i = 0; i < 3; i++) { int n = tempo[i]; k.Vorlagen[i].Click += delegate { Vorlage(n); }; }
        k.Muster.Geaendert += delegate { werte.Muster = (MusterArt)k.Muster.Gewaehlt; };
        k.StoppArt.Geaendert += delegate { werte.StoppArt = k.StoppArt.Gewaehlt; Sperre(); };
        k.StoppWert.Geaendert += delegate { werte.StoppWert = (int)k.StoppWert.Wert; };

        VerbindeSpass();
        OptionenSeite p = a.Optionen;
        p.Norbert.Gestreichelt += delegate { Streichle(); };
        p.Schalter.Geaendert += delegate { if (fuellt) return; Beende(); hinweis = ""; werte.Schalter = Keys.F6 + p.Schalter.Gewaehlt; k.Start.Taste = Taste; SchalterAnmelden(); Zeige(); };
        p.Thema.Geaendert += delegate { if (!fuellt) Umziehen(); };
        p.Polarlicht.Geaendert += delegate { if (!fuellt) Umziehen(); };
        p.Klang.Geaendert += delegate { if (fuellt) return; klaenge.An = werte.Klaenge = p.Klang.Gewaehlt == 0; klaenge.Spiele(Klang.Start); };
        p.NorbertDa.Geaendert += delegate { if (fuellt) return; werte.Norbert = p.NorbertDa.Gewaehlt == 0; ZeigeNorbert(); };
        p.Anleitung.Click += delegate { Hilf("Anleitung"); };
        p.Fassung.Text = "Klicker " + System.Windows.Forms.Application.ProductVersion + "  -  github.com/FiveHyperion/Klicker";
    }
    void Fuelle() {
        fuellt = true;
        KlickSeite k = K; OptionenSeite p = a.Optionen;
        foreach (Aktion x in werte.Aktionen) k.Liste.Zeilen.Add(Zeile(x));
        k.Was.Gewaehlt = 1; WahlBeenden();
        EinheitGewechselt();
        k.StoppWert.Max = Einstellungen.MaxStopp;
        k.Muster.Gewaehlt = (int)werte.Muster; k.StoppWert.Wert = werte.StoppWert; k.StoppArt.Gewaehlt = werte.StoppArt;
        k.Start.Taste = Taste;
        p.Schalter.Gewaehlt = werte.Schalter - Keys.F6; p.Thema.Gewaehlt = werte.Thema; p.Polarlicht.Gewaehlt = werte.Polarlicht;
        p.Polarlicht.IsEnabled = !Stil.Schlicht; p.Polarlicht.Opacity = Stil.Schlicht ? 0.45 : 1;      // nur die Eis-Themes haben ein Polarlicht
        p.NorbertDa.IsEnabled = !Stil.Retro; p.NorbertDa.Opacity = Stil.Retro ? 0.45 : 1;                    // Retro kommt ohne Norbert aus
        p.Klang.Gewaehlt = werte.Klaenge ? 0 : 1; p.NorbertDa.Gewaehlt = werte.Norbert ? 0 : 1;
        ZeigeNorbert();
        k.ZeigeLauf(motor.Laeuft); Sperre();
        ZeigeSpass(DateTime.Now);
        fuellt = false;
        Zeige();
    }
    // Anderes Theme oder andere Farbe: alles neu aufbauen, ein laufender Klicker laeuft weiter.
    void Umziehen() {
        werte.Thema = a.Optionen.Thema.Gewaehlt; werte.Polarlicht = a.Optionen.Polarlicht.Gewaehlt;
        BaueAnsicht(a.Seite);
        Speichere(false);
    }
    bool MitNorbert { get { return werte.Norbert && !Stil.Retro; } }
    void ZeigeNorbert() {
        a.Hilfe.MitNorbert = MitNorbert; K.ZeigeNorbert(MitNorbert);
        a.Spass.Norbert.Visibility = a.Optionen.Norbert.Visibility = MitNorbert ? Visibility.Visible : Visibility.Collapsed;
        a.Optionen.Blase.Zipfel = MitNorbert ? (System.Windows.Point?)new System.Windows.Point(-13, 22) : null; a.Optionen.Blase.InvalidateVisual();
    }
    void Hilf(string thema) { WahlBeenden(); a.Oeffne(HilfeTexte.Fuer(thema, Taste, MitNorbert)); }

    // --- Aktionen bearbeiten ---
    static Zeilenwerk Zeile(Aktion x) {
        Zeichen z = !x.Maus ? Zeichen.Taste : x.Knopf == 0 ? Zeichen.MausLinks : x.Knopf == 1 ? Zeichen.MausRechts : Zeichen.MausMitte;
        return new Zeilenwerk { Links = x.Name, Rechts = x.Tempo, Symbol = z };
    }
    int AbstandMs() {
        K.Tempo.Lies();
        long t = K.Tempo.Wert, ms = K.Einheit.Gewaehlt == 0 ? Aktion.AusProSekunde((int)t) : K.Einheit.Gewaehlt == 1 ? t : t * 1000;
        return (int)Math.Max(Aktion.MinMs, Math.Min(Aktion.MaxMs, ms));
    }
    void EinheitGewechselt() {
        int e = K.Einheit.Gewaehlt; EisZahl z = K.Tempo;
        z.Max = e == 0 ? 100 : e == 1 ? Aktion.MaxMs : Aktion.MaxMs / 1000;
        z.Min = e == 1 ? Aktion.MinMs : 1;
        z.Wert = e == 0 ? 10 : e == 1 ? 100 : 1;
    }
    Aktion AusFeldern() { int w = K.Was.Gewaehlt; return w > 0 ? Aktion.FuerMaus(w - 1, AbstandMs()) : Aktion.FuerTaste(taste, AbstandMs()); }
    void Hinzufuegen() {
        WahlBeenden();
        Aktion x = AusFeldern();
        werte.Aktionen.Add(x); K.Liste.Zeilen.Add(Zeile(x));
        K.Liste.Gewaehlt = werte.Aktionen.Count - 1;      // neuen Eintrag zeigen
        hinweis = "";
    }
    void Aendere() { WahlBeenden(); if (K.Liste.Gewaehlt >= 0) Ersetze(K.Liste.Gewaehlt, AusFeldern()); }
    void Ersetze(int i, Aktion neu) { werte.Aktionen[i] = neu; K.Liste.Zeilen[i] = Zeile(neu); K.Liste.InvalidateVisual(); hinweis = ""; }
    void Entferne() {
        int i = K.Liste.Gewaehlt; if (i < 0) return;
        werte.Aktionen.RemoveAt(i); K.Liste.Zeilen.RemoveAt(i);
        K.Liste.Gewaehlt = -1;
    }
    void Vorlage(int proSekunde) {
        K.Einheit.Gewaehlt = 0; K.Tempo.Wert = proSekunde;
        int i = K.Liste.Gewaehlt >= 0 ? K.Liste.Gewaehlt : werte.Aktionen.Count == 1 ? 0 : -1;
        if (i < 0) return;
        Aktion alt = werte.Aktionen[i];
        Ersetze(i, alt.Maus ? Aktion.FuerMaus(alt.Knopf, AbstandMs()) : Aktion.FuerTaste((Keys)alt.Taste, AbstandMs()));
    }
    void LiesAuswahl() {
        WahlBeenden(); Sperre();
        int i = K.Liste.Gewaehlt; if (i < 0) return;
        Aktion x = werte.Aktionen[i];
        if (!x.Maus) taste = (Keys)x.Taste;
        K.Was.Gewaehlt = x.Maus ? x.Knopf + 1 : 0; WahlBeenden();
        if (x.ProSekunde > 0) { K.Einheit.Gewaehlt = 0; K.Tempo.Wert = x.ProSekunde; }
        else if (x.AbstandMs % 1000 == 0) { K.Einheit.Gewaehlt = 2; K.Tempo.Wert = x.AbstandMs / 1000; }
        else { K.Einheit.Gewaehlt = 1; K.Tempo.Wert = x.AbstandMs; }
    }
    void Sperre() {
        bool frei = !motor.Laeuft;
        K.Aendern.IsEnabled = K.Weg.IsEnabled = frei && K.Liste.Gewaehlt >= 0;
        K.StoppWert.IsEnabled = frei && werte.StoppArt > 0;
    }
    void WarteAufTaste() { warteAufTaste = true; K.Was.Beschrifte(0, "Taste dr\u00fccken"); }
    void WahlBeenden() { warteAufTaste = false; K.Was.Beschrifte(0, "Taste " + taste); }
    void TasteGedrueckt(KeyEventArgs e) {
        Key k = e.Key == Key.System ? e.SystemKey : e.Key == Key.DeadCharProcessed ? e.DeadCharProcessedKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
        if (warteAufTaste) {
            int vk = KeyInterop.VirtualKeyFromKey(k);
            if (vk >= 0xA0 && vk <= 0xA5) vk = 0x10 + (vk - 0xA0) / 2;     // Umschalt, Strg und Alt ohne links und rechts
            if (vk > 0 && k != Key.Escape && vk != (int)werte.Schalter) taste = (Keys)vk;
            WahlBeenden(); e.Handled = true;
        } else if (k == Key.Escape && a.Hilfe.Visibility == Visibility.Visible) { a.Hilfe.Schliesse(); e.Handled = true; }
        else if ((k == Key.Enter || k == Key.Space) && K.Was.IsKeyboardFocused && K.Was.Gewaehlt == 0) { WarteAufTaste(); e.Handled = true; }
        else if (e.IsRepeat && a.Spass.TestKnopf.IsKeyboardFocused) e.Handled = true;       // gedrueckt halten zaehlt nicht
    }
    double EingestelltesTempo() {
        double t = 0;
        foreach (Aktion x in werte.Aktionen) t += 1000.0 / x.AbstandMs;
        return t;
    }

    // --- Starten und stoppen ---
    void SchalterAnmelden() {
        if (quelle == null) return;
        UnregisterHotKey(quelle.Handle, 1);
        // 0x4000: gedrueckt halten loest nicht mehrfach aus
        schalterOk = RegisterHotKey(quelle.Handle, 1, 0x4000, (uint)werte.Schalter);
    }
    void Melde(string text) { hinweis = text; hinweisBis = uhr.ElapsedMilliseconds + 8000; }
    void Sprich(string text, int ms) { spruch = text; spruchBis = uhr.ElapsedMilliseconds + ms; }
    bool Startklar() {
        if (werte.Aktionen.Count == 0) { Melde("Die Liste ist leer. F\u00fcge unten etwas hinzu."); return false; }
        // Sonst wuerde sich der Klicker mit der eigenen Taste selbst schalten.
        if (werte.Aktionen.Exists(delegate(Aktion x) { return !x.Maus && x.Taste == (int)werte.Schalter; })) {
            Melde(Taste + " steht auch in der Liste. W\u00e4hle unter Optionen eine andere Start-Taste."); return false;
        }
        return true;
    }
    // Der Knopf laesst Zeit zum Wechseln, die Start-Taste legt sofort los.
    void StartKnopf() {
        hinweis = ""; WahlBeenden();
        if (motor.Laeuft) Beende();
        else if (countdownBis >= 0) countdownBis = -1;
        else if (Startklar()) countdownBis = uhr.ElapsedMilliseconds + 3000;
        Zeige();
    }
    void Umschalten() {
        if (warteAufTaste) return;
        hinweis = ""; countdownBis = -1;
        if (motor.Laeuft) Beende(); else if (Startklar()) Beginne();
        Zeige();
    }
    void Beginne() {
        countdownBis = -1; spruch = "";
        K.StoppWert.Lies();
        long wert = werte.StoppWert;
        messung.Clear(); K.Diagramm.Leeren(); rate = 0;
        statistik.LaufBeginn(DateTime.Now, uhr.ElapsedMilliseconds);
        motor.Start(new List<Aktion>(werte.Aktionen), werte.Muster, werte.StoppArt == 1 ? wert : 0, werte.StoppArt == 2 ? wert * 60000 : 0);
        klaenge.Spiele(Klang.Start);
        WahlBeenden(); K.ZeigeLauf(true); Sperre();
    }
    void Beende() {
        countdownBis = -1;
        if (!motor.Laeuft) return;
        bool vonSelbst = motor.Fertig;
        motor.Stop();
        statistik.LaufEnde(DateTime.Now, uhr.ElapsedMilliseconds, motor.Anzahl, motor.Staende());
        klaenge.Spiele(Klang.Stopp);
        K.ZeigeLauf(false); Sperre();
        Sprich((vonSelbst ? "Fertig! " : "Gestoppt nach ") + Zahl(motor.Anzahl) + " Klicks.", 6000);
        PruefeErfolge();
        statistik.Speichern();
        zuletztAktiv = uhr.ElapsedMilliseconds;
    }
    void PruefeErfolge() {
        List<Erfolg> neu = erfolge.Pruefe(statistik, DateTime.Now);
        if (neu.Count == 0) return;
        erfolge.Speichern(); statistik.Speichern();
        Sprich("Erfolg: " + neu[neu.Count - 1].Name + (neu.Count > 1 ? " (und " + (neu.Count - 1) + " mehr)" : ""), 6000);
        klaenge.Spiele(Klang.Erfolg);
    }
    void Streichle() {
        zuletztAktiv = uhr.ElapsedMilliseconds;
        if (motor.Laeuft || countdownBis >= 0) return;
        Sprich(sprueche[spruchNr++ % sprueche.Length], 3000);
        Zeige();
    }

    // --- Takt und Anzeige ---
    // Zehnmal je Sekunde, auch wenn das Fenster verdeckt oder minimiert ist.
    void Takt() {
        long jetzt = uhr.ElapsedMilliseconds;
        schritt++;
        if (countdownBis >= 0 && jetzt >= countdownBis) { if (Startklar()) Beginne(); else countdownBis = -1; }
        if (motor.Laeuft) {
            // Mittel ueber eine Sekunde, sonst zappelt die Kurve
            long n = motor.Anzahl;
            messung.Enqueue(new KeyValuePair<long, long>(jetzt, n));
            while (messung.Count > 2 && jetzt - messung.Peek().Key > 1000) messung.Dequeue();
            long dauer = jetzt - messung.Peek().Key;
            rate = dauer < 200 ? 0 : (n - messung.Peek().Value) * 1000.0 / dauer;
            K.Diagramm.Hinzu(rate);
            if (motor.Fertig) Beende();
            else if (schritt % 5 == 0) {
                statistik.Fortschritt(DateTime.Now, jetzt, n, motor.Staende());
                PruefeErfolge();
                if (jetzt - gespeichertUm > 60000) { gespeichertUm = jetzt; statistik.Speichern(); }
            }
        }
        if (hinweis != "" && jetzt > hinweisBis) hinweis = "";
        if (spruch != "" && jetzt > spruchBis) spruch = "";
        if (WindowState == WindowState.Minimized) return;
        if (a.Seite == 1 && schritt % 5 == 0) ZeigeSpass(DateTime.Now);
        Zeige();
        // Nicht im Vordergrund, etwa auf dem zweiten Bildschirm: sparsam weiterzeichnen, verdeckt gar nicht.
        if (IsActive) return;
        if (schritt % 10 == 0) verdeckt = Verdeckt();
        if (!verdeckt && schritt % 2 == 0) a.Sparsam(uhr.Elapsed.TotalSeconds);
    }
    void StelleBildtakt() {
        if (a.Leiste != null) a.Leiste.Aktiv = IsActive;
        if (IsActive && WindowState != WindowState.Minimized) { verdeckt = false; bildtakt.Start(); } else bildtakt.Stop();
    }
    // Liegt das Fenster im Vordergrund (etwa ein Vollbildspiel) ganz ueber uns?
    bool Verdeckt() {
        if (quelle == null) return false;
        IntPtr v = GetForegroundWindow(); Kasten x, y;
        return v != IntPtr.Zero && v != quelle.Handle && GetWindowRect(v, out x) && GetWindowRect(quelle.Handle, out y) && x.L <= y.L && x.O <= y.O && x.R >= y.R && x.U >= y.U;
    }
    void Zeige() {
        long jetzt = uhr.ElapsedMilliseconds;
        string t; Laune l = Laune.Bereit; bool warnung = false, wichtig = true;
        if (hinweis != "") { t = hinweis; l = Laune.Verwirrt; warnung = true; }
        else if (countdownBis >= 0) {
            t = "Wechsle jetzt ins Spiel!"; l = Laune.Schwitzt;
            K.Start.Text = "Start in " + Math.Max(1, (countdownBis - jetzt + 999) / 1000);
        } else if (spruch != "") { t = spruch; l = Laune.Jubelt; }
        else if (motor.Pausiert) {
            t = werte.Aktionen.Exists(delegate(Aktion x) { return x.Maus; }) ? "Pause: Die Maus ist \u00fcber dem Klicker." : "Pause: Der Klicker ist im Vordergrund.";
            l = Laune.Verwirrt; warnung = true;
        } else if (motor.Laeuft) { t = Zahl(motor.Anzahl) + " Klicks!  " + Taste + " stoppt."; l = rate >= 25 ? Laune.Schwitzt : Laune.Klickt; }
        else if (!schalterOk) { t = Taste + " ist belegt. W\u00e4hle unter Optionen eine andere Taste."; l = Laune.Verwirrt; warnung = true; }
        else {
            wichtig = false;
            t = werte.Aktionen.Count == 0 ? "F\u00fcge unten etwas zum Klicken hinzu." : "Bereit! Wechsle ins Spiel und dr\u00fccke " + Taste + ".";
            if (jetzt - zuletztAktiv > 60000) l = Laune.Schlaeft;
        }
        if (countdownBis < 0 && !motor.Laeuft) K.Start.Text = "Start";
        K.Blase.Warnung = a.Optionen.Blase.Warnung = warnung;
        K.Blase.Text = t; K.Norbert.Laune = l;
        a.Optionen.Blase.Text = wichtig ? t : "Hier stellst du alles ein."; a.Optionen.Norbert.Laune = l;
        a.Spass.Norbert.Laune = testUhr.IsRunning && !testSperre ? Laune.Schwitzt : testSperre ? Laune.Jubelt : l;
        K.Rate.Text = Komma(motor.Laeuft ? rate : 0); K.Spitze.Text = "Spitze " + Komma(K.Diagramm.Spitze);
    }

    // --- Fenster ---
    protected override void OnSourceInitialized(EventArgs e) {
        base.OnSourceInitialized(e);
        quelle = (HwndSource)PresentationSource.FromVisual(this);
        quelle.AddHook(Nachricht);
        Forme();
        SchalterAnmelden();
        ScaleTransform s = a.LayoutTransform as ScaleTransform;
        Male(s == null ? 1 : s.ScaleX);
        takt.Start(); StelleBildtakt(); Zeige();
    }
    // Retro ist nur oben rund wie frueher, alle anderen bekommen die runden Ecken von Windows 11.
    void Forme() {
        int rund = Stil.Retro ? 1 : 2; try { DwmSetWindowAttribute(quelle.Handle, 33, ref rund, 4); } catch (Exception) { }
        Kasten k; if (!Stil.Retro || !GetWindowRect(quelle.Handle, out k)) { SetWindowRgn(quelle.Handle, IntPtr.Zero, true); return; }
        int b = k.R - k.L, q = (int)Math.Round(14.0 * b / 460); SetWindowRgn(quelle.Handle, CreateRoundRectRgn(0, 0, b + 1, k.U - k.O + 2 * q, q, q), true);
    }
    IntPtr Nachricht(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool erledigt) {
        if (msg == 5 && quelle != null) Forme();      // Groesse geaendert
        if (msg == Hotkey) { Umschalten(); erledigt = true; }
        return IntPtr.Zero;
    }
    void Speichere(bool melden) {
        try { werte.Speichern(datei); }
        catch (Exception x) {
            // Beim Herunterfahren nicht mit einer Meldung aufhalten.
            if (melden && !windowsEnde) MessageBox.Show(this, "Die Einstellungen konnten nicht gespeichert werden:\n" + x.Message, "Klicker", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e) {
        takt.Stop(); bildtakt.Stop(); testTakt.Stop();
        Beende();
        if (quelle != null) UnregisterHotKey(quelle.Handle, 1);
        K.StoppWert.Lies();
        Speichere(true);
        base.OnClosing(e);
    }
}
