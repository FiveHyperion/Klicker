// Hauptfenster mit den Seiten Klicken, Spass und Optionen.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public class KlickerFenster : Form {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);

    static readonly string[] einheiten = { "pro Sekunde", "ms Abstand", "s Abstand" };
    static readonly string[] sprueche = {
        "Hihi, das kitzelt!", "Flossen hoch!", "Hast du Fisch dabei?", "Ich klicke, also bin ich.", "Klick macht gl\u00fccklich.",
        "Dieser Hoodie ist sehr bequem.", "Robbe im Dienst!", "Vergiss nicht zu trinken." };

    readonly Motor motor = new Motor();
    readonly Einstellungen werte;
    readonly Statistik statistik;
    readonly Erfolge erfolge;
    readonly Klaenge klaenge = new Klaenge();
    readonly string datei;

    readonly Panel klickSeite = new Panel(), optionenSeite = new Panel();
    readonly SpassSeite spassSeite;
    readonly RundKnopf[] reiter = new RundKnopf[3];
    readonly Panel strich = new Panel();
    readonly WellenDiagramm diagramm = new WellenDiagramm();
    readonly NorbertBild norbert = new NorbertBild();
    readonly Karte blase = new Karte(), aktionsKarte = new Karte(), laufKarte = new Karte();
    readonly Beschriftung status = new Beschriftung();
    readonly RundKnopf start = new RundKnopf(), wahl = new RundKnopf(), dazu = new RundKnopf(), aendern = new RundKnopf(), weg = new RundKnopf();
    readonly DunkleListe liste = new DunkleListe();
    readonly DunkleAuswahl art = new DunkleAuswahl(), einheit = new DunkleAuswahl(), muster = new DunkleAuswahl(), stoppArt = new DunkleAuswahl(), schalter = new DunkleAuswahl(), thema = new DunkleAuswahl();
    readonly Zahlenfeld tempo = new Zahlenfeld(), stoppWert = new Zahlenfeld();
    readonly RundKnopf klangKnopf = new RundKnopf(), norbertKnopf = new RundKnopf(), anleitung = new RundKnopf();
    readonly HilfeKarte hilfe = new HilfeKarte();
    readonly Timer takt = new Timer();
    readonly Stopwatch uhr = Stopwatch.StartNew();
    readonly Queue<KeyValuePair<long, long>> messung = new Queue<KeyValuePair<long, long>>();

    Keys taste = Keys.W;
    bool warteAufTaste, schalterOk;
    string hinweis = "", spruch = "";
    long hinweisBis, spruchBis, countdownBis = -1, zuletztAktiv, gespeichertUm;
    int schritt, spruchNr, seite;
    double rate;

    int P(double w) { return Masse.Px(this, w); }
    void Setze(Control eltern, Control c, double x, double y, double b, double h) { c.SetBounds(P(x), P(y), P(b), P(h)); eltern.Controls.Add(c); }
    static RundKnopf Flach(RundKnopf k, string text, Action tu) { k.Flach = true; k.Text = text; k.Click += delegate { tu(); }; return k; }
    RundKnopf Fragezeichen(HilfeSeite s) {
        RundKnopf k = new RundKnopf();
        Flach(k, "?", delegate { hilfe.MitNorbert = werte.Norbert; hilfe.Oeffne(new List<HilfeSeite> { s }, k); });
        k.AccessibleName = "Hilfe: " + s.Titel;
        return k;
    }

    public KlickerFenster(string einstellungsDatei) {
        datei = einstellungsDatei;
        string ordner = Path.GetDirectoryName(datei);
        bool neu = !File.Exists(datei);
        werte = Einstellungen.Laden(datei);
        if (neu) werte.Aktionen.Add(Aktion.FuerMaus(0, 100));       // sofort startbereit
        statistik = Statistik.Laden(Path.Combine(ordner, "statistik.json"));
        erfolge = Erfolge.Laden(Path.Combine(ordner, "erfolge.json"));
        klaenge.An = werte.Klaenge;
        Farben.Setze(werte.Thema);

        Text = "Klicker " + Application.ProductVersion;
        try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch (Exception) { }
        AutoScaleMode = AutoScaleMode.None;      // Groessen kommen aus Masse.Px
        ClientSize = new Size(P(420), P(690));
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = Masse.Schrift(this, 9.5f, false);
        BackColor = Farben.Grund;

        string[] namen = { "Klicken", "Spa\u00df", "Optionen" };
        for (int i = 0; i < 3; i++) {
            int nr = i;
            reiter[i] = Flach(new RundKnopf(), namen[i], delegate { ZeigeSeite(nr); });
            Setze(this, reiter[i], 16 + i * 114, 10, 108, 32);
        }
        RundKnopf frage = Flach(new RundKnopf(), "?", ZeigeAnleitung);
        frage.AccessibleName = "Anleitung";
        Setze(this, frage, 364, 10, 40, 32);
        Setze(this, strich, 16, 45, 108, 3);

        spassSeite = new SpassSeite(statistik, erfolge, Fragezeichen);
        spassSeite.Rekord = werte.BesterTest;
        spassSeite.TempoKlicker = delegate { return EingestelltesTempo(); };
        spassSeite.NeuerRekord += delegate { werte.BesterTest = spassSeite.Rekord; Speichere(null); klaenge.Spiele(Klang.Erfolg); };
        Setze(this, klickSeite, 0, 54, 420, 636); Setze(this, spassSeite, 0, 54, 420, 636); Setze(this, optionenSeite, 0, 54, 420, 636);
        BaueKlickSeite(); BaueOptionen();
        Controls.Add(hilfe);
        hilfe.Geschlossen += delegate { werte.HilfeGesehen = true; };
        ZeigeSeite(0);
        Fuelle();

        takt.Interval = 100;
        takt.Tick += delegate { Takt(); };
        Shown += delegate {
            Farben.Anwenden(this); strich.BackColor = Farben.Akzent;
            takt.Start(); Zeige();
            if (!werte.HilfeGesehen) ZeigeAnleitung();
        };
    }

    void BaueKlickSeite() {
        Karte k = new Karte(); Setze(klickSeite, k, 16, 0, 388, 158);
        diagramm.RuheText = "Hier siehst du gleich dein Tempo.";
        Setze(k, diagramm, 14, 8, 328, 142);
        Setze(k, Fragezeichen(HilfeTexte.Diagramm), 348, 9, 28, 28);

        norbert.Cursor = Cursors.Hand;
        norbert.Click += delegate { Streichle(); };
        Setze(klickSeite, norbert, 14, 164, 128, 138);
        Setze(klickSeite, blase, 150, 168, 254, 62);
        status.TextAlign = ContentAlignment.MiddleCenter; status.BackColor = Color.Transparent;
        Setze(blase, status, 8, 5, 238, 52);
        start.Text = "Start"; start.Click += delegate { StartKnopf(); };
        Setze(klickSeite, start, 142, 230, 270, 74);

        aktionsKarte.Titel = "Was wird geklickt?"; Setze(klickSeite, aktionsKarte, 16, 310, 388, 226);
        Setze(aktionsKarte, Flach(weg, "Entfernen", Entferne), 254, 9, 88, 28);
        Setze(aktionsKarte, Fragezeichen(HilfeTexte.Aktionen), 348, 9, 28, 28);
        liste.LeerText = "Noch leer. Unten etwas ausw\u00e4hlen und hinzuf\u00fcgen.";
        liste.Links = delegate(object o) { return ((Aktion)o).Name; };
        liste.Rechts = delegate(object o) { return ((Aktion)o).Tempo; };
        liste.IstMaus = delegate(object o) { return ((Aktion)o).Maus; };
        liste.SelectedIndexChanged += delegate { LiesAuswahl(); };
        Setze(aktionsKarte, liste, 6, 42, 376, 64);
        art.Items.AddRange(new object[] { "Taste", Aktion.Knoepfe[0], Aktion.Knoepfe[1], Aktion.Knoepfe[2] });
        art.SelectedIndex = 1;
        art.SelectedIndexChanged += delegate { WahlBeenden(); wahl.Enabled = art.SelectedIndex == 0; };
        Setze(aktionsKarte, art, 12, 112, 178, 32);
        Setze(aktionsKarte, Flach(wahl, "Taste: W (\u00e4ndern)", delegate { warteAufTaste = true; wahl.Text = "Taste dr\u00fccken ..."; }), 198, 112, 178, 32);
        wahl.Enabled = false;
        tempo.Minimum = 1; tempo.Maximum = 100; tempo.Wert = 10;
        Setze(aktionsKarte, tempo, 12, 150, 72, 32);
        einheit.Items.AddRange(einheiten); einheit.SelectedIndex = 0;
        einheit.SelectedIndexChanged += delegate { EinheitGewechselt(); };
        Setze(aktionsKarte, einheit, 90, 150, 126, 32);
        Setze(aktionsKarte, Flach(aendern, "\u00c4ndern", Aendere), 222, 150, 68, 32);
        Setze(aktionsKarte, Flach(dazu, "Hinzuf\u00fcgen", Hinzufuegen), 296, 150, 80, 32);
        Vorlage("Gem\u00fctlich (5/s)", 5, 12); Vorlage("Schnell (10/s)", 10, 136); Vorlage("Turbo (30/s)", 30, 260);

        Setze(klickSeite, laufKarte, 16, 544, 388, 84);
        Beschriftung a = new Beschriftung(), b = new Beschriftung();
        a.Text = "Muster"; b.Text = "Auto-Stopp"; a.Art = b.Art = Textart.Leise; a.TextAlign = b.TextAlign = ContentAlignment.MiddleLeft;
        Setze(laufKarte, a, 10, 7, 82, 32); Setze(laufKarte, b, 10, 45, 82, 32);
        muster.Items.AddRange(Muster.Namen); Setze(laufKarte, muster, 96, 7, 244, 32);
        Setze(laufKarte, Fragezeichen(HilfeTexte.Muster), 348, 9, 28, 28);
        stoppArt.Items.AddRange(new object[] { "Nie", "nach Klicks", "nach Minuten" });
        stoppArt.SelectedIndexChanged += delegate { stoppWert.Enabled = stoppArt.SelectedIndex > 0; };
        Setze(laufKarte, stoppArt, 96, 45, 138, 32);
        stoppWert.Minimum = 1; stoppWert.Maximum = Einstellungen.MaxStopp; Setze(laufKarte, stoppWert, 240, 45, 100, 32);
        Setze(laufKarte, Fragezeichen(HilfeTexte.Stopp), 348, 47, 28, 28);
    }
    void Vorlage(string text, int proSekunde, int x) {
        Setze(aktionsKarte, Flach(new RundKnopf(), text, delegate {
            einheit.SelectedIndex = 0; tempo.Wert = proSekunde;
            int i = liste.SelectedIndex >= 0 ? liste.SelectedIndex : liste.Items.Count == 1 ? 0 : -1;
            if (i < 0) return;
            Aktion alt = (Aktion)liste.Items[i];
            Ersetze(i, alt.Maus ? Aktion.FuerMaus(alt.Knopf, AbstandMs()) : Aktion.FuerTaste((Keys)alt.Taste, AbstandMs()));
        }), x, 188, 116, 28);
    }
    void BaueOptionen() {
        Karte k = new Karte(); k.Titel = "Optionen"; Setze(optionenSeite, k, 16, 0, 388, 244);
        string[] namen = { "Start und Stopp", "Farbe", "Kl\u00e4nge", "Norbert", "Anleitung" };
        for (int i = 0; i < namen.Length; i++) {
            Beschriftung b = new Beschriftung(); b.Text = namen[i]; b.TextAlign = ContentAlignment.MiddleLeft;
            Setze(k, b, 12, 44 + i * 38, 180, 32);
        }
        foreach (Keys t in new Keys[] { Keys.F6, Keys.F7, Keys.F8, Keys.F9, Keys.F10 }) schalter.Items.Add(t);
        schalter.SelectedItem = werte.Schalter;
        schalter.SelectedIndexChanged += delegate { Beende(); hinweis = ""; SchalterAnmelden(); Zeige(); };
        Setze(k, schalter, 206, 44, 170, 32);
        for (int i = 0; i < Farben.Anzahl; i++) thema.Items.Add(Farben.NameVon(i));
        thema.SelectedIndex = Farben.Index;
        thema.SelectedIndexChanged += delegate { Farben.Setze(thema.SelectedIndex); Farben.Anwenden(this); BackColor = Farben.Grund; strich.BackColor = Farben.Akzent; };
        Setze(k, thema, 206, 82, 170, 32);
        Setze(k, Flach(klangKnopf, "", delegate {
            klaenge.An = werte.Klaenge = !werte.Klaenge; klaenge.Spiele(Klang.Start); ZeigeSchalter();
        }), 206, 120, 170, 32);
        Setze(k, Flach(norbertKnopf, "", delegate { werte.Norbert = !werte.Norbert; ZeigeSchalter(); }), 206, 158, 170, 32);
        Setze(k, Flach(anleitung, "Noch einmal zeigen", ZeigeAnleitung), 206, 196, 170, 32);

        Karte i2 = new Karte(); i2.Titel = "Gut zu wissen"; Setze(optionenSeite, i2, 16, 252, 388, 178);
        Beschriftung t2 = new Beschriftung(); t2.Art = Textart.Leise;
        t2.Text = "Programme, die als Administrator laufen, nehmen die Klicks nicht an.\n\nViele Online-Spiele verbieten Auto-Klicker, das kann zum Bann f\u00fchren. Nutze ihn nur, wo es erlaubt ist.\n\nAlles bleibt auf deinem PC, der Klicker geht nie ins Internet.";
        Setze(i2, t2, 12, 42, 364, 128);
        Beschriftung v = new Beschriftung(); v.Art = Textart.Leise; v.TextAlign = ContentAlignment.MiddleCenter;
        v.Text = "Klicker " + Application.ProductVersion + "  -  github.com/FiveHyperion/Klicker"; Setze(optionenSeite, v, 16, 438, 388, 28);
    }

    void Fuelle() {
        foreach (Aktion a in werte.Aktionen) liste.Items.Add(a);
        muster.SelectedIndex = (int)werte.Muster;
        stoppWert.Wert = werte.StoppWert; stoppArt.SelectedIndex = werte.StoppArt; stoppWert.Enabled = werte.StoppArt > 0;
        aendern.Enabled = weg.Enabled = false;
        ZeigeSchalter();
    }
    void ZeigeSchalter() {
        klangKnopf.Text = werte.Klaenge ? "An" : "Aus"; norbertKnopf.Text = werte.Norbert ? "Sichtbar" : "Versteckt";
        norbert.Visible = werte.Norbert;
        int links = werte.Norbert ? 150 : 16;
        blase.SetBounds(P(links), P(168), P(404 - links), P(62)); status.SetBounds(P(8), P(5), P(388 - links), P(52));
        start.SetBounds(P(links - 8), P(230), P(420 - links), P(74));
    }
    internal void ZeigeSeite(int nr) {
        WahlBeenden();
        seite = nr;
        klickSeite.Visible = nr == 0; spassSeite.Visible = nr == 1; optionenSeite.Visible = nr == 2;
        strich.Left = reiter[nr].Left;
        if (nr == 1) spassSeite.Aktualisiere(DateTime.Now);
    }
    internal void ZeigeAnleitung() { hilfe.MitNorbert = true; hilfe.Oeffne(HilfeTexte.Anleitung(schalter.SelectedItem.ToString()), null); }

    // --- Aktionen bearbeiten ---
    int AbstandMs() {
        long ms = einheit.SelectedIndex == 0 ? Aktion.AusProSekunde(tempo.Wert) : einheit.SelectedIndex == 1 ? tempo.Wert : tempo.Wert * 1000L;
        return (int)Math.Max(Aktion.MinMs, Math.Min(Aktion.MaxMs, ms));
    }
    void EinheitGewechselt() {
        int e = einheit.SelectedIndex;
        tempo.Maximum = e == 0 ? 100 : e == 1 ? Aktion.MaxMs : Aktion.MaxMs / 1000;
        tempo.Minimum = e == 1 ? Aktion.MinMs : 1;
        tempo.Wert = e == 0 ? 10 : e == 1 ? 100 : 1;
    }
    Aktion AusFeldern() { return art.SelectedIndex > 0 ? Aktion.FuerMaus(art.SelectedIndex - 1, AbstandMs()) : Aktion.FuerTaste(taste, AbstandMs()); }
    void Hinzufuegen() { WahlBeenden(); liste.Items.Add(AusFeldern()); hinweis = ""; }
    void Aendere() { WahlBeenden(); if (liste.SelectedIndex >= 0) Ersetze(liste.SelectedIndex, AusFeldern()); }
    void Ersetze(int i, Aktion neu) {
        bool gewaehlt = liste.SelectedIndex == i;
        liste.Items[i] = neu;
        if (gewaehlt) liste.SelectedIndex = i;
        hinweis = "";
    }
    void Entferne() { if (liste.SelectedIndex >= 0) liste.Items.RemoveAt(liste.SelectedIndex); LiesAuswahl(); }
    void LiesAuswahl() {
        Aktion a = liste.SelectedItem as Aktion;
        aendern.Enabled = weg.Enabled = a != null;
        if (a == null) return;
        art.SelectedIndex = a.Maus ? a.Knopf + 1 : 0;
        if (!a.Maus) { taste = (Keys)a.Taste; WahlBeenden(); }
        if (a.ProSekunde > 0) { einheit.SelectedIndex = 0; tempo.Wert = a.ProSekunde; }
        else if (a.AbstandMs % 1000 == 0) { einheit.SelectedIndex = 2; tempo.Wert = a.AbstandMs / 1000; }
        else { einheit.SelectedIndex = 1; tempo.Wert = a.AbstandMs; }
    }
    void WahlBeenden() { warteAufTaste = false; wahl.Text = "Taste: " + taste + " (\u00e4ndern)"; }
    List<Aktion> AlleAktionen() {
        List<Aktion> l = new List<Aktion>();
        foreach (object o in liste.Items) l.Add((Aktion)o);
        return l;
    }
    double EingestelltesTempo() {
        double t = 0;
        foreach (Aktion a in AlleAktionen()) t += 1000.0 / a.AbstandMs;
        return t;
    }

    // --- Starten und stoppen ---
    void SchalterAnmelden() {
        UnregisterHotKey(Handle, 1);
        // 0x4000: gedrueckt halten loest nicht mehrfach aus
        schalterOk = RegisterHotKey(Handle, 1, 0x4000, (uint)(Keys)schalter.SelectedItem);
        start.Zusatz = schalter.SelectedItem.ToString();
    }
    void Melde(string text) { hinweis = text; hinweisBis = uhr.ElapsedMilliseconds + 8000; }
    void Sprich(string text, int ms) { spruch = text; spruchBis = uhr.ElapsedMilliseconds + ms; }
    bool Startklar() {
        List<Aktion> l = AlleAktionen();
        if (l.Count == 0) { Melde("Die Liste ist leer. F\u00fcge unten etwas hinzu."); return false; }
        // Sonst wuerde sich der Klicker mit der eigenen Taste selbst schalten.
        if (l.Exists(delegate(Aktion a) { return !a.Maus && a.Taste == (int)(Keys)schalter.SelectedItem; })) {
            Melde(schalter.SelectedItem + " steht auch in der Liste. W\u00e4hle unter Optionen eine andere Start-Taste."); return false;
        }
        return true;
    }
    // Der Knopf laesst Zeit zum Wechseln, die Start-Taste legt sofort los.
    void StartKnopf() {
        hinweis = "";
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
        long wert = stoppWert.Wert;
        messung.Clear(); diagramm.Leeren(); rate = 0;
        statistik.LaufBeginn(DateTime.Now, uhr.ElapsedMilliseconds);
        motor.Start(AlleAktionen(), (MusterArt)muster.SelectedIndex, stoppArt.SelectedIndex == 1 ? wert : 0, stoppArt.SelectedIndex == 2 ? wert * 60000 : 0);
        klaenge.Spiele(Klang.Start);
        Sperre(true);
    }
    void Beende() {
        countdownBis = -1;
        if (!motor.Laeuft) return;
        bool vonSelbst = motor.Fertig;
        motor.Stop();
        statistik.LaufEnde(DateTime.Now, uhr.ElapsedMilliseconds, motor.Anzahl, motor.Staende());
        klaenge.Spiele(Klang.Stopp);
        Sperre(false);
        Sprich((vonSelbst ? "Fertig! " : "Gestoppt nach ") + SpassSeite.Zahl(motor.Anzahl) + " Klicks.", 6000);
        PruefeErfolge();
        statistik.Speichern();
        zuletztAktiv = uhr.ElapsedMilliseconds;
    }
    void Sperre(bool an) {
        aktionsKarte.Enabled = laufKarte.Enabled = !an;
        WahlBeenden();
        start.Laeuft = an; start.Text = an ? "Stopp" : "Start";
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
            diagramm.Hinzu(rate);
            if (motor.Fertig) Beende();
            else if (schritt % 5 == 0) {
                statistik.Fortschritt(DateTime.Now, jetzt, n, motor.Staende());
                PruefeErfolge();
                if (jetzt - gespeichertUm > 60000) { gespeichertUm = jetzt; statistik.Speichern(); }
            }
        }
        if (hinweis != "" && jetzt > hinweisBis) hinweis = "";
        if (spruch != "" && jetzt > spruchBis) spruch = "";
        if (seite == 1 && schritt % 5 == 0) spassSeite.Aktualisiere(DateTime.Now);
        Zeige();
    }
    void Zeige() {
        long jetzt = uhr.ElapsedMilliseconds;
        string t; Laune l = Laune.Bereit; Textart a = Textart.Normal;
        if (hinweis != "") { t = hinweis; l = Laune.Verwirrt; a = Textart.Warnung; }
        else if (countdownBis >= 0) {
            t = "Wechsle jetzt ins Spiel!"; l = Laune.Schwitzt;
            start.Text = "Start in " + Math.Max(1, (countdownBis - jetzt + 999) / 1000);
        } else if (spruch != "") { t = spruch; l = Laune.Jubelt; a = Textart.Akzent; }
        else if (motor.Pausiert) {
            t = AlleAktionen().Exists(delegate(Aktion x) { return x.Maus; }) ? "Pause: Die Maus ist \u00fcber dem Klicker." : "Pause: Der Klicker ist im Vordergrund.";
            l = Laune.Verwirrt; a = Textart.Warnung;
        } else if (motor.Laeuft) {
            t = SpassSeite.Zahl(motor.Anzahl) + " Klicks\n" + schalter.SelectedItem + " stoppt."; a = Textart.Akzent;
            l = rate >= 25 ? Laune.Schwitzt : Laune.Klickt;
        } else if (!schalterOk) { t = schalter.SelectedItem + " ist belegt. W\u00e4hle unter Optionen eine andere Taste."; l = Laune.Verwirrt; a = Textart.Warnung; }
        else if (liste.Items.Count == 0) t = "F\u00fcge unten etwas zum Klicken hinzu.";
        else { t = "Bereit! Wechsle ins Spiel und dr\u00fccke " + schalter.SelectedItem + "."; if (jetzt - zuletztAktiv > 60000) l = Laune.Schlaeft; }
        if (countdownBis < 0 && !motor.Laeuft && start.Text != "Start") start.Text = "Start";
        if (status.Text != t) status.Text = t;
        status.Art = a; norbert.Laune = l;
    }

    // --- Fenster ---
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); SchalterAnmelden(); }
    protected override bool ProcessCmdKey(ref Message m, Keys k) {
        if (warteAufTaste) {
            Keys nur = k & Keys.KeyCode;
            if (nur != Keys.Escape && nur != (Keys)schalter.SelectedItem) taste = nur;
            WahlBeenden();
            return true;
        }
        if (hilfe.Visible && k == Keys.Escape) { hilfe.Schliesse(); return true; }
        return base.ProcessCmdKey(ref m, k);
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x0312) Umschalten();
        base.WndProc(ref m);
    }
    void Speichere(FormClosingEventArgs e) {
        werte.Schalter = (Keys)schalter.SelectedItem; werte.Aktionen = AlleAktionen();
        werte.Muster = (MusterArt)muster.SelectedIndex; werte.StoppArt = stoppArt.SelectedIndex; werte.StoppWert = stoppWert.Wert; werte.Thema = Farben.Index;
        try { werte.Speichern(datei); }
        catch (Exception x) {
            // Beim Herunterfahren nicht mit einer Meldung aufhalten.
            if (e != null && e.CloseReason == CloseReason.UserClosing)
                MessageBox.Show(this, "Die Einstellungen konnten nicht gespeichert werden:\n" + x.Message, "Klicker", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
    protected override void OnFormClosing(FormClosingEventArgs e) {
        takt.Stop();
        Beende();
        UnregisterHotKey(Handle, 1);
        Speichere(e);
        base.OnFormClosing(e);
    }
}
