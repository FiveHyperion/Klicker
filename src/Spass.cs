using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Spassfunktionen ohne Oberflaeche. Alles bleibt auf diesem Rechner.

// Lesen und Schreiben kleiner JSON-Dateien. Wirft nie.
public static class Ablage {
    // defekt: Datei ist da, liess sich aber nicht lesen. Dann hebt Schreibe sie als .alt auf.
    public static Dictionary<string, object> Lies(string datei, out bool defekt) {
        defekt = false;
        try {
            if (!File.Exists(datei)) return new Dictionary<string, object>();
            Dictionary<string, object> d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(datei));
            if (d != null) return d;
        } catch (Exception) { }
        defekt = true;
        return new Dictionary<string, object>();
    }
    public static bool Schreibe(string datei, Dictionary<string, object> alles, bool altesAufheben) {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(datei));
            string neu = datei + ".neu";
            File.WriteAllText(neu, new JavaScriptSerializer().Serialize(alles), new UTF8Encoding(false));
            if (File.Exists(datei)) File.Replace(neu, datei, altesAufheben ? datei + ".alt" : null); else File.Move(neu, datei);
            return true;
        } catch (Exception) { return false; }
    }
    // Der Serializer liefert je nach Groesse int, long oder decimal. Ungueltiges und Negatives wird 0.
    public static long Ganzzahl(object o) {
        long n = 0;
        if (o is int) n = (int)o;
        else if (o is long) n = (long)o;
        else if (o is decimal) {
            decimal m = (decimal)o;
            if (m == decimal.Truncate(m) && m >= 0 && m <= long.MaxValue) n = (long)m;
        }
        return Math.Max(0, n);
    }
    public static double Kommazahl(object o, double hoechstens) {
        double x = o is int ? (int)o : o is long ? (long)o : o is decimal ? (double)(decimal)o : o is double ? (double)o : 0;
        return x >= 0 && x <= hoechstens ? x : 0;   // NaN faellt durch beide Vergleiche
    }
    public static object Hole(Dictionary<string, object> d, string name) {
        object o;
        return d.TryGetValue(name, out o) ? o : null;
    }
    // Addiert, ohne ueberzulaufen.
    public static long Plus(long a, long b) { return a > long.MaxValue - b ? long.MaxValue : a + b; }
}

public class TagesWert {
    public DateTime Tag;
    public long Klicks;
}

// Wird nur vom Oberflaechen-Zeitgeber gefuettert, nicht aus den Klick-Faeden.
// jetzt: Ortszeit fuer das Datum. uhrMs: Stopwatch, die vom Verstellen der Uhr nichts merkt.
public class Statistik {
    const int MaxTage = 60, MaxAktionen = 300;
    const long MaxSchrittMs = 10000;   // laengere Luecken (Ruhezustand) zaehlen nicht als Laufzeit

    public long KlicksGesamt { get; private set; }
    public long Laeufe { get; private set; }
    public long LaufzeitMs { get; private set; }
    public double BesteProSekunde { get; private set; }
    public double AktuellProSekunde { get; private set; }
    public bool Laeuft { get; private set; }
    public long KlicksImLauf { get; private set; }
    public long LetzterLauf { get; private set; }         // Klicks des zuletzt beendeten Laufs, -1 = noch keiner
    public DateTime? LetzterKlick { get; private set; }   // nur seit Programmstart
    public string Datei { get; private set; }

    readonly Dictionary<string, long> proAktion = new Dictionary<string, long>();
    readonly Dictionary<DateTime, long> tage = new Dictionary<DateTime, long>();
    readonly Dictionary<string, long> aktionStand = new Dictionary<string, long>();
    readonly List<KeyValuePair<long, long>> proben = new List<KeyValuePair<long, long>>();   // uhrMs, KlicksImLauf
    long letzterStand, letzteUhr;
    bool defekt;

    public Statistik(string datei) { Datei = datei; LetzterLauf = -1; }

    public static string StandardDatei {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Klicker", "statistik.json"); }
    }

    public void LaufBeginn(DateTime jetzt, long uhrMs) {
        Laeuft = true;
        Laeufe = Ablage.Plus(Laeufe, 1);
        KlicksImLauf = 0; letzterStand = 0; letzteUhr = uhrMs; AktuellProSekunde = 0;
        aktionStand.Clear();
        proben.Clear();
        proben.Add(new KeyValuePair<long, long>(uhrMs, 0));
    }
    // stand und staende zaehlen seit Laufbeginn; staende (je Aktionsname) darf null sein.
    public void Fortschritt(DateTime jetzt, long uhrMs, long stand, IDictionary<string, long> staende) {
        if (!Laeuft) return;
        long neu = Unterschied(letzterStand, stand);
        letzterStand = Math.Max(0, stand);
        if (neu > 0) {
            KlicksGesamt = Ablage.Plus(KlicksGesamt, neu);
            KlicksImLauf = Ablage.Plus(KlicksImLauf, neu);
            long bisher;
            tage.TryGetValue(jetzt.Date, out bisher);
            tage[jetzt.Date] = Ablage.Plus(bisher, neu);
            LetzterKlick = jetzt;
            TageKuerzen(jetzt);
        }
        if (staende != null) foreach (KeyValuePair<string, long> p in staende) {
            long vorher, summe;
            aktionStand.TryGetValue(p.Key, out vorher);
            aktionStand[p.Key] = Math.Max(0, p.Value);
            long dazu = Unterschied(vorher, p.Value);
            if (dazu == 0 || (!proAktion.TryGetValue(p.Key, out summe) && proAktion.Count >= MaxAktionen)) continue;
            proAktion.TryGetValue(p.Key, out summe);
            proAktion[p.Key] = Ablage.Plus(summe, dazu);
        }
        if (uhrMs < letzteUhr) { proben.Clear(); }
        else LaufzeitMs = Ablage.Plus(LaufzeitMs, Math.Min(MaxSchrittMs, uhrMs - letzteUhr));
        letzteUhr = uhrMs;
        Messen(uhrMs);
    }
    public void LaufEnde(DateTime jetzt, long uhrMs, long stand, IDictionary<string, long> staende) {
        if (!Laeuft) return;
        Fortschritt(jetzt, uhrMs, stand, staende);
        Laeuft = false;
        LetzterLauf = KlicksImLauf;
        AktuellProSekunde = 0;
    }
    // Ein kleinerer Stand heisst: der Zaehler hat neu begonnen.
    static long Unterschied(long alt, long neu) { return Math.Max(0, neu >= alt ? neu - alt : neu); }

    // Rate ueber ein gleitendes Fenster von mindestens einer Sekunde.
    void Messen(long uhrMs) {
        proben.Add(new KeyValuePair<long, long>(uhrMs, KlicksImLauf));
        while (proben.Count > 1 && uhrMs - proben[1].Key >= 1000) proben.RemoveAt(0);
        long dauer = uhrMs - proben[0].Key;
        if (dauer < 1000) return;
        AktuellProSekunde = (KlicksImLauf - proben[0].Value) * 1000.0 / dauer;
        BesteProSekunde = Math.Max(BesteProSekunde, AktuellProSekunde);
    }
    // Behaelt die Tage, die jetzt am naechsten liegen. Auch nach einer falschen Uhr
    // bleiben so die echten Tage erhalten.
    void TageKuerzen(DateTime jetzt) {
        while (tage.Count > MaxTage) {
            DateTime weg = jetzt.Date;
            foreach (DateTime t in tage.Keys) if ((t - jetzt.Date).Duration() > (weg - jetzt.Date).Duration()) weg = t;
            tage.Remove(weg);
        }
    }

    public long KlicksAm(DateTime tag) {
        long n;
        tage.TryGetValue(tag.Date, out n);
        return n;
    }
    // Immer 7 Werte, aeltester zuerst, heute zuletzt. Tage in der Zukunft erscheinen nicht.
    public TagesWert[] LetzteSiebenTage(DateTime jetzt) {
        TagesWert[] w = new TagesWert[7];
        for (int i = 0; i < 7; i++) {
            DateTime t = jetzt.Date.AddDays(i - 6);
            w[i] = new TagesWert { Tag = t, Klicks = KlicksAm(t) };
        }
        return w;
    }
    // Haeufigste Aktion zuerst, bei Gleichstand nach Name.
    public List<KeyValuePair<string, long>> ProAktion() {
        List<KeyValuePair<string, long>> l = new List<KeyValuePair<string, long>>(proAktion);
        l.Sort(delegate(KeyValuePair<string, long> a, KeyValuePair<string, long> b) {
            return a.Value != b.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key);
        });
        return l;
    }
    // Loescht alle Zahlen im Speicher; danach Speichern aufrufen. Ein laufender Lauf zaehlt ab jetzt weiter.
    public void Zuruecksetzen() {
        KlicksGesamt = 0; Laeufe = 0; LaufzeitMs = 0; BesteProSekunde = 0; LetzterLauf = -1; LetzterKlick = null;
        proAktion.Clear(); tage.Clear();
    }

    public static Statistik Laden(string datei) {
        Statistik s = new Statistik(datei);
        Dictionary<string, object> d = Ablage.Lies(datei, out s.defekt);
        s.KlicksGesamt = Ablage.Ganzzahl(Ablage.Hole(d, "klicks"));
        s.Laeufe = Ablage.Ganzzahl(Ablage.Hole(d, "laeufe"));
        s.LaufzeitMs = Ablage.Ganzzahl(Ablage.Hole(d, "laufzeitMs"));
        s.BesteProSekunde = Ablage.Kommazahl(Ablage.Hole(d, "besteProSekunde"), 1000000);
        Dictionary<string, object> teil = Ablage.Hole(d, "aktionen") as Dictionary<string, object>;
        if (teil != null) foreach (KeyValuePair<string, object> p in teil) {
            long n = Ablage.Ganzzahl(p.Value);
            if (n > 0 && s.proAktion.Count < MaxAktionen) s.proAktion[p.Key] = n;
        }
        teil = Ablage.Hole(d, "tage") as Dictionary<string, object>;
        if (teil != null) foreach (KeyValuePair<string, object> p in teil) {
            DateTime t;
            long n = Ablage.Ganzzahl(p.Value);
            if (n > 0 && DateTime.TryParseExact(p.Key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) s.tage[t] = n;
        }
        return s;
    }
    public bool Speichern() {
        Dictionary<string, long> t = new Dictionary<string, long>();
        foreach (KeyValuePair<DateTime, long> p in tage) t[p.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)] = p.Value;
        Dictionary<string, object> d = new Dictionary<string, object>();
        d["klicks"] = KlicksGesamt; d["laeufe"] = Laeufe; d["laufzeitMs"] = LaufzeitMs;
        d["besteProSekunde"] = BesteProSekunde; d["aktionen"] = proAktion; d["tage"] = t;
        if (!Ablage.Schreibe(Datei, d, defekt)) return false;
        defekt = false;
        return true;
    }
}

public class Erfolg {
    public string Id, Name, Beschreibung;
    public DateTime? Freigeschaltet;
    public double Fortschritt;   // 0..1, Stand der letzten Pruefung
    internal Func<Statistik, DateTime, double> Mass;
}

public class Erfolge {
    const string Format = "yyyy-MM-dd'T'HH:mm:ss";
    public readonly List<Erfolg> Alle = new List<Erfolg>();
    public string Datei { get; private set; }
    bool defekt;

    public static string StandardDatei {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Klicker", "erfolge.json"); }
    }

    public Erfolge(string datei) {
        Datei = datei;
        Klicks("klicks1", "Es lebt!", "Der allererste Klick.", 1);
        Klicks("klicks100", "Warmgeklickt", "100 Klicks insgesamt.", 100);
        Klicks("klicks1000", "Popcorn-Modus", "1.000 Klicks insgesamt. Plopp, plopp, plopp.", 1000);
        Klicks("klicks10000", "Klickgewitter", "10.000 Klicks insgesamt.", 10000);
        Klicks("klicks100000", "Klickfeuerwerk", "100.000 Klicks insgesamt.", 100000);
        Klicks("klicks1000000", "Klickion\u00e4r", "Eine Million Klicks insgesamt.", 1000000);
        Klicks("klicks10000000", "Klick-Galaxie", "10 Millionen Klicks insgesamt.", 10000000);
        Neu("tag5000", "Flei\u00dfiges Bienchen", "5.000 Klicks an einem Tag.", delegate(Statistik s, DateTime j) { return s.KlicksAm(j) / 5000.0; });
        Neu("laeufe10", "Nochmal, nochmal!", "10-mal gestartet.", delegate(Statistik s, DateTime j) { return s.Laeufe / 10.0; });
        Neu("laeufe100", "Stammgast", "100-mal gestartet.", delegate(Statistik s, DateTime j) { return s.Laeufe / 100.0; });
        Neu("zeit1h", "Kakaopause", "Zusammen eine Stunde gelaufen.", delegate(Statistik s, DateTime j) { return s.LaufzeitMs / 3600000.0; });
        Neu("zeit10h", "Dauerl\u00e4ufer", "Zusammen 10 Stunden gelaufen.", delegate(Statistik s, DateTime j) { return s.LaufzeitMs / 36000000.0; });
        Neu("tempo15", "Flinke Pfoten", "15 Klicks in einer Sekunde.", delegate(Statistik s, DateTime j) { return s.BesteProSekunde / 15.0; });
        Neu("tempo50", "Turbo-Hamster", "50 Klicks in einer Sekunde.", delegate(Statistik s, DateTime j) { return s.BesteProSekunde / 50.0; });
        Neu("vielfalt3", "Jongleur", "3 verschiedene Tasten oder Maustasten benutzt.", delegate(Statistik s, DateTime j) { return s.ProAktion().Count / 3.0; });
        Neu("woche", "Sieben auf einen Streich", "An 7 Tagen hintereinander geklickt.", delegate(Statistik s, DateTime j) {
            int n = 0;
            foreach (TagesWert t in s.LetzteSiebenTage(j)) if (t.Klicks > 0) n++;
            return n / 7.0;
        });
        Neu("mahlzeit", "Mahlzeit!", "Zwischen 12 und 13 Uhr geklickt.", delegate(Statistik s, DateTime j) {
            return s.LetzterKlick.HasValue && s.LetzterKlick.Value.Hour == 12 ? 1 : 0;
        });
        Neu("punktlandung", "Punktlandung", "Einen Lauf bei genau 100 Klicks gestoppt.", delegate(Statistik s, DateTime j) { return s.LetzterLauf == 100 ? 1 : 0; });
    }
    void Klicks(string id, string name, string text, long ziel) {
        Neu(id, name, text, delegate(Statistik s, DateTime j) { return s.KlicksGesamt / (double)ziel; });
    }
    void Neu(string id, string name, string text, Func<Statistik, DateTime, double> mass) {
        Alle.Add(new Erfolg { Id = id, Name = name, Beschreibung = text, Mass = mass });
    }
    public int AnzahlFrei {
        get { int n = 0; foreach (Erfolg e in Alle) if (e.Freigeschaltet.HasValue) n++; return n; }
    }
    // Aktualisiert den Fortschritt und liefert jeden neuen Erfolg genau einmal.
    // Ist die Liste nicht leer, gleich Speichern aufrufen.
    public List<Erfolg> Pruefe(Statistik s, DateTime jetzt) {
        List<Erfolg> neu = new List<Erfolg>();
        foreach (Erfolg e in Alle) {
            if (e.Freigeschaltet.HasValue) continue;
            e.Fortschritt = Math.Max(0, Math.Min(1, e.Mass(s, jetzt)));
            if (e.Fortschritt < 1) continue;
            e.Freigeschaltet = jetzt;
            neu.Add(e);
        }
        return neu;
    }
    public static Erfolge Laden(string datei) {
        Erfolge alle = new Erfolge(datei);
        Dictionary<string, object> d = Ablage.Lies(datei, out alle.defekt);
        foreach (Erfolg e in alle.Alle) {
            DateTime t;
            if (!DateTime.TryParseExact(Ablage.Hole(d, e.Id) as string, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) continue;
            e.Freigeschaltet = t;
            e.Fortschritt = 1;
        }
        return alle;
    }
    public bool Speichern() {
        Dictionary<string, object> d = new Dictionary<string, object>();
        foreach (Erfolg e in Alle)
            if (e.Freigeschaltet.HasValue) d[e.Id] = e.Freigeschaltet.Value.ToString(Format, CultureInfo.InvariantCulture);
        if (!Ablage.Schreibe(Datei, d, defekt)) return false;
        defekt = false;
        return true;
    }
}

public class Rang {
    public int Stufe;            // ab 1
    public string Titel;
    public long Ab;              // Klicks, ab denen der Rang gilt
    public long Naechster;       // Klicks fuer den naechsten Rang, -1 = hoechster Rang
    public string NaechsterTitel;
    public double Fortschritt;   // 0..1 bis zum naechsten Rang

    static readonly long[] Grenzen = { 0, 100, 500, 2000, 10000, 50000, 200000, 1000000, 5000000, 25000000, 100000000, 1000000000 };
    static readonly string[] Titelliste = {
        "Klick-K\u00fcken", "Tasten-Tapser", "Maus-Lehrling", "Klick-Kumpel", "Taktgeber", "Tasten-Tornado",
        "Mausmeister", "Klick-Kapit\u00e4n", "Turbo-Tiger", "Klick-Legende", "Gro\u00dfmeister der Klicks", "Klickosaurus Rex"
    };
    public static int Anzahl { get { return Grenzen.Length; } }

    public static Rang Fuer(long klicks) {
        klicks = Math.Max(0, klicks);
        int i = Grenzen.Length - 1;
        while (Grenzen[i] > klicks) i--;
        Rang r = new Rang { Stufe = i + 1, Titel = Titelliste[i], Ab = Grenzen[i], Naechster = -1, Fortschritt = 1 };
        if (i + 1 < Grenzen.Length) {
            r.Naechster = Grenzen[i + 1];
            r.NaechsterTitel = Titelliste[i + 1];
            r.Fortschritt = (klicks - r.Ab) / (double)(r.Naechster - r.Ab);
        }
        return r;
    }
}

public enum Klang { Start, Stopp, Erfolg }

// Kurze, weiche Toene, im Speicher berechnet. Wirft nie, auch nicht ohne Tonausgabe.
public class Klaenge {
    [DllImport("winmm.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern bool PlaySoundW(IntPtr daten, IntPtr modul, uint art);

    const int Rate = 44100, Stufen = 20;
    public bool An = true;
    int stufe = 6;   // 30 Prozent
    // 0..1 in Schritten von 5 Prozent. Auch bei 1 bleibt der Ton unter halber Aussteuerung.
    public double Lautstaerke {
        get { return stufe / (double)Stufen; }
        set {
            if (!(value > 0)) stufe = 0;   // auch NaN
            else stufe = Math.Max(1, (int)Math.Round(Math.Min(1, value) * Stufen));
        }
    }

    readonly Func<byte[], bool> ausgabe;
    readonly object sperre = new object();
    bool arbeitet, wartet;
    Klang naechster;
    int naechsteStufe;

    public Klaenge() : this(AusgabeWindows) { }
    // Andere Ausgabe nur fuer Tests.
    public Klaenge(Func<byte[], bool> ausgabe) { this.ausgabe = ausgabe; }

    // Kehrt sofort zurueck. Kommt waehrend der Ausgabe mehreres dazu, zaehlt nur das Letzte.
    public void Spiele(Klang k) {
        if (!An || stufe == 0) return;
        lock (sperre) {
            naechster = k; naechsteStufe = stufe; wartet = true;
            if (arbeitet) return;
            arbeitet = true;
        }
        try { ThreadPool.QueueUserWorkItem(Arbeite); }
        catch (Exception) { lock (sperre) { arbeitet = false; } }
    }
    void Arbeite(object egal) {
        while (true) {
            Klang k; int s;
            lock (sperre) {
                if (!wartet) { arbeitet = false; return; }
                wartet = false; k = naechster; s = naechsteStufe;
            }
            try { ausgabe(Erzeuge(k, s / (double)Stufen)); } catch (Exception) { }
        }
    }

    // Windows liest beim Abspielen weiter aus dem Speicher. Darum wird er nie freigegeben;
    // es gibt hoechstens 3 Klaenge mal 20 Lautstaerken.
    static readonly Dictionary<string, IntPtr> puffer = new Dictionary<string, IntPtr>();
    public static bool AusgabeWindows(byte[] wav) {
        IntPtr p;
        lock (puffer) {
            string schluessel;
            using (System.Security.Cryptography.SHA256 h = System.Security.Cryptography.SHA256.Create())
                schluessel = Convert.ToBase64String(h.ComputeHash(wav));
            if (!puffer.TryGetValue(schluessel, out p)) {
                p = Marshal.AllocHGlobal(wav.Length);
                Marshal.Copy(wav, 0, p, wav.Length);
                puffer[schluessel] = p;
            }
        }
        return PlaySoundW(p, IntPtr.Zero, 1 | 2 | 4);   // asynchron, kein Ersatzton, aus dem Speicher
    }

    // Fertige WAV-Datei: PCM, mono, 16 Bit, 44100 Hz.
    public static byte[] Erzeuge(Klang k, double lautstaerke) {
        double[] toene; double versatz, laenge;
        if (k == Klang.Start) { toene = new double[] { 523.25, 783.99 }; versatz = 0.08; laenge = 0.20; }
        else if (k == Klang.Stopp) { toene = new double[] { 659.26, 440.00 }; versatz = 0.08; laenge = 0.20; }
        else { toene = new double[] { 523.25, 659.26, 783.99, 1046.50 }; versatz = 0.09; laenge = 0.40; }
        double[] summe = new double[(int)((versatz * (toene.Length - 1) + laenge) * Rate)];
        for (int t = 0; t < toene.Length; t++) {
            int ab = (int)(t * versatz * Rate), n = Math.Min((int)(laenge * Rate), summe.Length - ab);
            for (int i = 0; i < n; i++) {
                double s = i / (double)Rate, w = 2 * Math.PI * toene[t] * s;
                // Weich einblenden, ausklingen, am Ende genau null: kein Knacken.
                double huelle = Math.Min(1, s / 0.008) * Math.Exp(-4 * s / laenge) * (1 - i / (double)n);
                summe[ab + i] += huelle * (Math.Sin(w) + 0.2 * Math.Sin(2 * w));
            }
        }
        double spitze = 0;
        foreach (double x in summe) spitze = Math.Max(spitze, Math.Abs(x));
        double laut = lautstaerke > 0 ? Math.Min(1, lautstaerke) : 0;
        double faktor = laut * 0.45 * short.MaxValue / spitze;
        int bytes = summe.Length * 2;
        using (MemoryStream m = new MemoryStream(44 + bytes))
        using (BinaryWriter b = new BinaryWriter(m)) {
            b.Write(Encoding.ASCII.GetBytes("RIFF")); b.Write(36 + bytes); b.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            b.Write(16); b.Write((short)1); b.Write((short)1); b.Write(Rate); b.Write(Rate * 2); b.Write((short)2); b.Write((short)16);
            b.Write(Encoding.ASCII.GetBytes("data")); b.Write(bytes);
            foreach (double x in summe) b.Write((short)Math.Round(x * faktor));
            b.Flush();
            return m.ToArray();
        }
    }
}

public enum MusterArt { Konstant, Welle, TurboRampe, Herzschlag }

// Sichtbares Rhythmus-Spielzeug: immer gleich, ohne Zufall.
// Reine Funktionen, daher aus jedem Faden nutzbar.
public static class Muster {
    public static readonly string[] Namen = { "Konstant", "Welle", "Turbo-Rampe", "Herzschlag" };
    public static readonly string[] Erklaerungen = {
        "Immer im eingestellten Tempo.",
        "Wird sanft schneller und langsamer, im Schnitt bleibt es beim eingestellten Tempo.",
        "Startet mit halbem Tempo, steigert sich auf das Anderthalbfache und beginnt von vorn; im Schnitt das eingestellte Tempo.",
        "Zwei schnelle Schl\u00e4ge, dann Ruhe; im Schnitt das eingestellte Tempo."
    };

    static int Basis(int ms) { return Math.Max(Aktion.MinMs, Math.Min(Aktion.MaxMs, ms)); }

    // Mindestens 40 Klicks je Durchgang, sonst waere das Muster bei grossen Abstaenden nicht zu erkennen.
    public static long PeriodeMs(MusterArt art, int basisMs) {
        long kurz = art == MusterArt.Welle ? 8000 : art == MusterArt.TurboRampe ? 10000 : art == MusterArt.Herzschlag ? 2000 : 1000;
        return Math.Max(kurz, 40L * Basis(basisMs));
    }
    // Tempo im Verhaeltnis zum eingestellten, auch zum Zeichnen. phase 0..1; Mittel ueber 0..1 ist genau 1.
    public static double Tempo(MusterArt art, double phase) {
        if (!(phase >= 0 && phase <= 1)) phase = 0;
        switch (art) {
            case MusterArt.Welle: return 1 + 0.6 * Math.Sin(2 * Math.PI * phase);
            case MusterArt.TurboRampe: return 0.5 + phase;
            case MusterArt.Herzschlag: return 0.796 + Schlag(phase, 0.15, 1.0) + Schlag(phase, 0.42, 0.7);
            default: return 1;
        }
    }
    // Glatter Huegel der Breite 0.24; seine Flaeche ist hoehe * 0.12.
    static double Schlag(double phase, double mitte, double hoehe) {
        double x = (phase - mitte) / 0.12;
        return Math.Abs(x) >= 1 ? 0 : hoehe * 0.5 * (1 + Math.Cos(Math.PI * x));
    }
    // Abstand bis zum naechsten Klick, vergangenMs seit Laufbeginn.
    public static int Intervall(MusterArt art, int basisMs, long vergangenMs) {
        long periode = PeriodeMs(art, basisMs);
        double phase = Math.Max(0, vergangenMs) % periode / (double)periode;
        double ms = Math.Round(Basis(basisMs) / Tempo(art, phase));
        return (int)Math.Max(Aktion.MinMs, Math.Min(2.0 * Aktion.MaxMs, ms));
    }
}
