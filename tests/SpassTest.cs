using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

#if ALLEIN
// Ersatz fuer die Klasse aus Klicker.cs, damit der Test ohne Oberflaeche baut.
public class Aktion { public const int MinMs = 10, MaxMs = 3600000; }
#endif

public static class SpassTest {
    static int gut, schlecht;
    static string ordner;
    static void Pruefe(string was, bool ok) {
        if (ok) gut++; else schlecht++;
        Console.WriteLine((ok ? "OK      " : "FEHLER  ") + was);
    }
    static string Datei(string name, string inhalt) {
        string d = Path.Combine(ordner, name);
        if (inhalt != null) File.WriteAllText(d, inhalt);
        return d;
    }
    static Statistik Aus(string json) { return Statistik.Laden(Datei("s.json", json)); }
    static Dictionary<string, long> Je(params object[] p) {
        Dictionary<string, long> d = new Dictionary<string, long>();
        for (int i = 0; i < p.Length; i += 2) d[(string)p[i]] = Convert.ToInt64(p[i + 1]);
        return d;
    }

    public static int Main(string[] args) {
        ordner = Path.Combine(Path.GetTempPath(), "spass-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(ordner);
        try { Laden(); Zaehlen(); Zeiten(); PruefeErfolge(); Raenge(); PruefeMuster(); PruefeKlaenge(args.Length > 0 && args[0] == "--geraet"); }
        catch (Exception x) { Pruefe("Ausnahme: " + x, false); }
        finally { Directory.Delete(ordner, true); }
        Console.WriteLine(gut + " OK, " + schlecht + " FEHLER");
        return schlecht == 0 ? 0 : 1;
    }

    static void Laden() {
        Pruefe("Fehlende Datei: alles null", Statistik.Laden(Datei("fehlt.json", null)).KlicksGesamt == 0);
        bool ok = true;
        foreach (string j in new string[] { "", "{kaputt", "null", "[]", "5", "\"x\"", "{\"klicks\":\"viel\",\"tage\":7,\"aktionen\":[1]}", "\0\0\0" }) {
            Statistik k = Aus(j);
            ok &= k.KlicksGesamt == 0 && k.ProAktion().Count == 0 && Erfolge.Laden(Datei("s.json", j)).AnzahlFrei == 0;
        }
        Pruefe("Kaputte Dateien: kein Absturz, alles null", ok);
        Statistik s = Aus("{\"klicks\":77,\"laeufe\":-3,\"laufzeitMs\":1.5,\"besteProSekunde\":-2,\"aktionen\":{\"A\":5,\"B\":\"x\",\"C\":-1,\"D\":null},\"tage\":{\"2026-13-40\":3,\"2026-05-01\":4,\"quatsch\":1}}");
        Pruefe("Kaputte Eintraege uebersprungen, gute behalten", s.KlicksGesamt == 77 && s.Laeufe == 0 && s.LaufzeitMs == 0 && s.BesteProSekunde == 0
            && s.ProAktion().Count == 1 && s.KlicksAm(new DateTime(2026, 5, 1)) == 4);
        s = Aus("{\"klicks\":77,\"besteProSekunde\":1e400}");
        Pruefe("Zahl groesser als double: ganze Datei gilt als kaputt, kein Absturz", s.KlicksGesamt == 0 && s.BesteProSekunde == 0);
        s = Aus("{\"klicks\":99999999999999999999999}");
        Pruefe("Zahl groesser als long: 0 statt Absturz", s.KlicksGesamt == 0);

        string d = Datei("defekt.json", "{kaputt");
        s = Statistik.Laden(d);
        Pruefe("Kaputte Datei wird beim Speichern als .alt aufgehoben", s.Speichern() && File.ReadAllText(d + ".alt") == "{kaputt" && s.Speichern() && File.ReadAllText(d + ".alt") == "{kaputt");
        s = new Statistik("Z:\\gibt|es\\nicht.json");
        Pruefe("Unmoeglicher Speicherort: false statt Ausnahme", !s.Speichern());
        Pruefe("Keine .neu-Datei bleibt liegen", Directory.GetFiles(ordner, "*.neu").Length == 0);
    }

    static void Zaehlen() {
        DateTime t = new DateTime(2026, 3, 10, 15, 0, 0);
        string d = Datei("gross.json", "{\"klicks\":2147483647,\"laufzeitMs\":2147483647,\"aktionen\":{\"Taste W\":2147483647}}");
        Statistik s = Statistik.Laden(d);
        s.LaufBeginn(t, 0);
        s.Fortschritt(t, 200, 3000000000L, Je("Taste W", 3000000000L));
        s.LaufEnde(t, 400, 3000000001L, Je("Taste W", 3000000001L));
        long soll = 2147483647L + 3000000001L;
        Pruefe("Ueber int.MaxValue gezaehlt", s.KlicksGesamt == soll && s.ProAktion()[0].Value == soll && s.LaufzeitMs == 2147484047L);
        s.Speichern();
        s = Statistik.Laden(d);
        Pruefe("Ueber int.MaxValue gespeichert und geladen", s.KlicksGesamt == soll && s.ProAktion()[0].Value == soll && s.LaufzeitMs == 2147484047L && s.KlicksAm(t) == 3000000001L);
        s = Aus("{\"klicks\":9223372036854775807}");
        s.LaufBeginn(t, 0); s.LaufEnde(t, 200, 5, null); s.Speichern();
        Pruefe("Am Ende von long kein Ueberlauf", Statistik.Laden(s.Datei).KlicksGesamt == long.MaxValue);

        s = new Statistik(Datei("n.json", null));
        s.Fortschritt(t, 0, 50, null); s.LaufEnde(t, 0, 50, null);
        Pruefe("Ohne Lauf wird nichts gezaehlt", s.KlicksGesamt == 0 && s.LetzterLauf == -1);
        s.LaufBeginn(t, 0); s.Fortschritt(t, 200, 10, Je("A", 7, "B", 3)); s.Fortschritt(t, 400, 10, Je("A", 7, "B", 3)); s.LaufEnde(t, 600, 12, Je("A", 7, "B", 5));
        s.LaufBeginn(t, 9000); s.LaufEnde(t, 9200, 4, Je("B", 4));
        Pruefe("Zwei Laeufe, Zaehler beginnt neu", s.KlicksGesamt == 16 && s.Laeufe == 2 && s.LetzterLauf == 4 && s.LaufzeitMs == 800);
        Pruefe("Je Aktion, haeufigste zuerst", s.ProAktion()[0].Key == "B" && s.ProAktion()[0].Value == 9 && s.ProAktion()[1].Value == 7);
        s.LaufBeginn(t, 0); s.Fortschritt(t, 200, 10, null); s.Fortschritt(t, 400, 3, null);
        Pruefe("Zaehler faellt im Lauf zurueck: nichts negativ", s.KlicksGesamt == 29);
        s.Zuruecksetzen();
        Pruefe("Zuruecksetzen", s.KlicksGesamt == 0 && s.ProAktion().Count == 0 && s.KlicksAm(t) == 0);
    }

    static void Zeiten() {
        DateTime t = new DateTime(2026, 12, 31, 23, 59, 59, 900);
        Statistik s = new Statistik(Datei("z.json", null));
        s.LaufBeginn(t, 0);
        s.Fortschritt(t, 200, 5, null);
        s.Fortschritt(t.AddMilliseconds(200), 400, 8, null);
        DateTime neujahr = new DateTime(2027, 1, 1);
        TagesWert[] w = s.LetzteSiebenTage(neujahr);
        Pruefe("Mitternacht und Jahreswechsel", s.KlicksAm(t) == 5 && s.KlicksAm(neujahr) == 3 && w.Length == 7 && w[6].Klicks == 3 && w[5].Klicks == 5 && w[0].Tag == new DateTime(2026, 12, 26));
        Pruefe("Neuer Tag ohne Klick: heute 0", s.KlicksAm(neujahr.AddDays(1)) == 0 && s.LetzteSiebenTage(neujahr.AddDays(1))[6].Klicks == 0);
        s.Fortschritt(t.AddDays(-2), 600, 10, null);
        Pruefe("Uhr zurueckgestellt: Laufzeit und Summe stimmen", s.LaufzeitMs == 600 && s.KlicksGesamt == 10 && s.KlicksAm(t.AddDays(-2)) == 2 && s.KlicksAm(t) == 5);
        w = s.LetzteSiebenTage(t.AddDays(-2));
        long summe = 0; foreach (TagesWert x in w) summe += x.Klicks;
        Pruefe("Uhr zurueckgestellt: Zukunft erscheint nicht", summe == 2);

        s = new Statistik(s.Datei);
        s.LaufBeginn(t, 0);
        for (int i = 0; i < 100; i++) s.Fortschritt(t.AddDays(i), i, i + 1, null);
        s.Fortschritt(t.AddYears(50), 200, 101, null);
        s.Fortschritt(t.AddDays(100), 300, 102, null);
        s.Speichern();
        s = Statistik.Laden(s.Datei);
        Pruefe("Alte Tage gekuerzt, falsche Zukunft verdraengt keine echten", s.LetzteSiebenTage(t.AddDays(100))[0].Klicks == 1 && s.KlicksAm(t) == 0 && s.KlicksAm(t.AddYears(50)) == 0);

        s = new Statistik(s.Datei);
        s.LaufBeginn(t, 0);
        for (int i = 1; i <= 50; i++) s.Fortschritt(t, i * 200, i * 4, null);
        Pruefe("20 Klicks je Sekunde gemessen", Math.Abs(s.BesteProSekunde - 20) < 0.001);
        s.Fortschritt(t, 10000 + 3600000, 210, null);
        Pruefe("Ruhezustand: hoechstens 10 s Laufzeit, kein falscher Rekord", s.LaufzeitMs == 20000 && Math.Abs(s.BesteProSekunde - 20) < 0.001);
        s.Fortschritt(t, 5, 211, null);
        Pruefe("Rueckwaerts laufende Stoppuhr stoert nicht", s.LaufzeitMs == 20000 && s.KlicksGesamt == 211);
        s = new Statistik(s.Datei);
        s.LaufBeginn(t, 0); s.LaufEnde(t, 50, 40, null);
        Pruefe("Lauf unter einer Sekunde ergibt keinen Rekord", s.BesteProSekunde == 0);
    }

    static void PruefeErfolge() {
        DateTime t = new DateTime(2026, 6, 15, 15, 0, 0);
        string woche6 = "", woche7;
        for (int i = 0; i < 6; i++) woche6 += (i > 0 ? "," : "") + "\"" + t.AddDays(-i).ToString("yyyy-MM-dd") + "\":1";
        woche7 = woche6 + ",\"" + t.AddDays(-6).ToString("yyyy-MM-dd") + "\":1";
        // Id, knapp darunter, genau erreicht
        string[][] f = {
            new string[] { "klicks1", "{}", "{\"klicks\":1}" },
            new string[] { "klicks100", "{\"klicks\":99}", "{\"klicks\":100}" },
            new string[] { "klicks1000", "{\"klicks\":999}", "{\"klicks\":1000}" },
            new string[] { "klicks10000", "{\"klicks\":9999}", "{\"klicks\":10000}" },
            new string[] { "klicks100000", "{\"klicks\":99999}", "{\"klicks\":100000}" },
            new string[] { "klicks1000000", "{\"klicks\":999999}", "{\"klicks\":1000000}" },
            new string[] { "klicks10000000", "{\"klicks\":9999999}", "{\"klicks\":10000000}" },
            new string[] { "tag5000", "{\"tage\":{\"2026-06-15\":4999,\"2026-06-14\":9000}}", "{\"tage\":{\"2026-06-15\":5000}}" },
            new string[] { "laeufe10", "{\"laeufe\":9}", "{\"laeufe\":10}" },
            new string[] { "laeufe100", "{\"laeufe\":99}", "{\"laeufe\":100}" },
            new string[] { "zeit1h", "{\"laufzeitMs\":3599999}", "{\"laufzeitMs\":3600000}" },
            new string[] { "zeit10h", "{\"laufzeitMs\":35999999}", "{\"laufzeitMs\":36000000}" },
            new string[] { "tempo15", "{\"besteProSekunde\":14.9}", "{\"besteProSekunde\":15}" },
            new string[] { "tempo50", "{\"besteProSekunde\":49.9}", "{\"besteProSekunde\":50}" },
            new string[] { "vielfalt3", "{\"aktionen\":{\"A\":1,\"B\":1}}", "{\"aktionen\":{\"A\":1,\"B\":1,\"C\":1}}" },
            new string[] { "woche", "{\"tage\":{" + woche6 + "}}", "{\"tage\":{" + woche7 + "}}" },
            new string[] { "mahlzeit", null, null },
            new string[] { "punktlandung", null, null }
        };
        HashSet<string> ids = new HashSet<string>();
        foreach (Erfolg e in new Erfolge("x").Alle) ids.Add(e.Id);
        Pruefe("18 Erfolge, Kennungen eindeutig, alle im Test", ids.Count == 18 && f.Length == 18 && new Erfolge("x").Alle.Count == 18);
        foreach (string[] z in f) {
            Statistik vor, nach;
            if (z[1] != null) { vor = Aus(z[1]); nach = Aus(z[2]); }
            else {
                bool essen = z[0] == "mahlzeit";
                vor = new Statistik("x"); nach = new Statistik("x");
                vor.LaufBeginn(t, 0); nach.LaufBeginn(t, 0);
                DateTime mittag = t.Date.AddHours(12);
                vor.LaufEnde(essen ? mittag.AddMilliseconds(-1) : t, 200, essen ? 5 : 101, null);
                nach.LaufEnde(essen ? mittag : t, 200, essen ? 5 : 100, null);
            }
            Erfolge e = new Erfolge(Datei("e.json", null));
            Predicate<Erfolg> dieser = delegate(Erfolg x) { return x.Id == z[0]; };
            bool vorher = e.Pruefe(vor, t).Exists(dieser);
            double p = e.Alle.Find(dieser).Fortschritt;
            int mal = 0;
            for (int i = 0; i < 5; i++) mal += e.Pruefe(nach, t.AddSeconds(i)).FindAll(dieser).Count;
            e.Speichern();
            Erfolge g = Erfolge.Laden(e.Datei);
            for (int i = 0; i < 5; i++) mal += g.Pruefe(nach, t.AddDays(1)).FindAll(dieser).Count;
            Erfolg erg = g.Alle.Find(dieser);
            Pruefe("Erfolg " + z[0] + " genau einmal", !vorher && p >= 0 && p < 1 && mal == 1 && erg.Freigeschaltet == t && erg.Fortschritt == 1);
        }
        Erfolge k = Erfolge.Laden(Datei("e.json", "{\"klicks1\":\"gestern\",\"klicks100\":5,\"unbekannt\":\"x\",\"klicks1000\":\"2026-01-02T03:04:05\"}"));
        Pruefe("Kaputte Erfolgseintraege uebersprungen", k.AnzahlFrei == 1);
    }

    static void Raenge() {
        bool ok = true; double letzter = 0; int stufe = 1;
        for (long n = 0; n < 3000000000L; n += 1 + n / 50) {
            Rang r = Rang.Fuer(n);
            ok &= r.Fortschritt >= 0 && r.Fortschritt <= 1 && r.Stufe >= stufe && r.Ab <= n && (r.Naechster == -1 || r.Naechster > n);
            if (r.Stufe == stufe) ok &= r.Fortschritt >= letzter;
            stufe = r.Stufe; letzter = r.Fortschritt;
        }
        Pruefe("Raenge steigen lueckenlos bis Stufe 12", ok && stufe == 12 && Rang.Anzahl == 12);
        Pruefe("Ranggrenzen", Rang.Fuer(99).Stufe == 1 && Rang.Fuer(100).Stufe == 2 && Rang.Fuer(-5).Stufe == 1 && Rang.Fuer(long.MaxValue).Stufe == 12 && Rang.Fuer(300).Fortschritt == 0.5);
    }

    static void PruefeMuster() {
        MusterArt[] arten = (MusterArt[])Enum.GetValues(typeof(MusterArt));
        bool ok = arten.Length == Muster.Namen.Length && arten.Length == Muster.Erklaerungen.Length;
        foreach (MusterArt a in arten)
            foreach (int b in new int[] { int.MinValue, -1, 0, 1, 10, 11, 17, 100, 3600000, int.MaxValue })
                foreach (long v in new long[] { long.MinValue, -1, 0, 1, 999, 7999, 8000, int.MaxValue, 3000000000L, long.MaxValue - 1, long.MaxValue }) {
                    int i = Muster.Intervall(a, b, v);
                    ok &= i >= 10 && i <= 7200000 && i == Muster.Intervall(a, b, v);
                }
        foreach (double p in new double[] { double.NaN, double.PositiveInfinity, -1, 2 }) foreach (MusterArt a in arten) ok &= Muster.Tempo(a, p) > 0;
        Pruefe("Muster: Grenzwerte, nie unter 10 ms", ok);
        foreach (MusterArt a in arten) {
            double summe = 0, max = 0, min = 9;
            for (int i = 0; i < 100000; i++) { double x = Muster.Tempo(a, (i + 0.5) / 100000); summe += x; max = Math.Max(max, x); min = Math.Min(min, x); }
            Pruefe(string.Format("{0}: Tempo {1:0.00} bis {2:0.00}, Mittel {3:0.0000}", a, min, max, summe / 100000), Math.Abs(summe / 100000 - 1) < 0.0001 && max < 2);
            foreach (int b in new int[] { 10, 20, 100, 1000, 3600000 }) {
                long ende = b == 100 ? 30L * 86400000 : Muster.PeriodeMs(a, b) * 200, v = 0, n = 0;
                while (v < ende) { v += Muster.Intervall(a, b, v); n++; }
                double ist = v / (double)n / b;
                // Bei 10 ms bremst die Untergrenze; das ist gewollt und wird nur angezeigt.
                Pruefe(string.Format("{0}, {1} ms, {2:0.0} h: Schnitt {3:0.000} mal eingestellter Abstand", a, b, ende / 3600000.0, ist), b == 10 ? ist >= 1 && ist < 1.4 : Math.Abs(ist - 1) < 0.02);
            }
        }
    }

    static int Spitze(byte[] w) {
        int m = 0;
        for (int i = 44; i < w.Length; i += 2) m = Math.Max(m, Math.Abs((int)BitConverter.ToInt16(w, i)));
        return m;
    }
    static void PruefeKlaenge(bool geraet) {
        foreach (Klang k in Enum.GetValues(typeof(Klang))) {
            byte[] w = Klaenge.Erzeuge(k, 1);
            bool kopf = Encoding.ASCII.GetString(w, 0, 4) == "RIFF" && BitConverter.ToInt32(w, 4) == w.Length - 8 && Encoding.ASCII.GetString(w, 8, 8) == "WAVEfmt "
                && BitConverter.ToInt32(w, 16) == 16 && BitConverter.ToInt16(w, 20) == 1 && BitConverter.ToInt16(w, 22) == 1 && BitConverter.ToInt32(w, 24) == 44100
                && BitConverter.ToInt32(w, 28) == 88200 && BitConverter.ToInt16(w, 32) == 2 && BitConverter.ToInt16(w, 34) == 16
                && Encoding.ASCII.GetString(w, 36, 4) == "data" && BitConverter.ToInt32(w, 40) == w.Length - 44 && w.Length % 2 == 0;
            int sprung = Math.Max(Math.Abs((int)BitConverter.ToInt16(w, 44)), Math.Abs((int)BitConverter.ToInt16(w, w.Length - 2)));
            Pruefe(string.Format("Klang {0}: WAV-Kopf, {1} ms, Spitze {2}, leise {3}", k, (w.Length - 44) / 88.2 < 1000 ? (int)((w.Length - 44) / 88.2) : -1, Spitze(w), Spitze(Klaenge.Erzeuge(k, 0.3))),
                kopf && Spitze(w) <= 14746 && Spitze(w) > 14000 && sprung < 50 && (w.Length - 44) / 88.2 < 800);
            Pruefe("Klang " + k + ": 0 und NaN sind still, 99 bleibt begrenzt", Spitze(Klaenge.Erzeuge(k, 0)) == 0 && Spitze(Klaenge.Erzeuge(k, double.NaN)) == 0 && Spitze(Klaenge.Erzeuge(k, 99)) <= 14746);
        }
        int rufe = 0;
        Klaenge l = new Klaenge(delegate(byte[] w) { Interlocked.Increment(ref rufe); throw new InvalidOperationException("kein Geraet"); });
        Pruefe("Voreinstellung leise", l.An && l.Lautstaerke == 0.3);
        l.An = false; l.Spiele(Klang.Start); l.An = true; l.Lautstaerke = 0; l.Spiele(Klang.Start); l.Lautstaerke = double.NaN; l.Spiele(Klang.Start);
        Thread.Sleep(100);
        Pruefe("Aus oder Lautstaerke 0: keine Ausgabe", rufe == 0);
        l.Lautstaerke = 5; l.Spiele(Klang.Erfolg); Thread.Sleep(300); l.Spiele(Klang.Stopp); Thread.Sleep(300);
        Pruefe("Fehler der Ausgabe bleibt folgenlos, naechster Klang geht", rufe == 2 && l.Lautstaerke == 1);
        rufe = 0;
        l = new Klaenge(delegate(byte[] w) { Interlocked.Increment(ref rufe); Thread.Sleep(200); return true; });
        System.Diagnostics.Stopwatch uhr = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 1000; i++) l.Spiele(Klang.Start);
        long dauer = uhr.ElapsedMilliseconds;
        Thread.Sleep(900);
        Pruefe("1000 Aufrufe blockieren nicht und stauen sich nicht", dauer < 150 && rufe >= 1 && rufe <= 2);
        if (geraet) {
            // Echter Weg ueber Windows, aber nur Stille.
            byte[] still = Klaenge.Erzeuge(Klang.Start, 0);
            if (Spitze(still) == 0) { bool r = Klaenge.AusgabeWindows(still); Thread.Sleep(500); Pruefe("Windows nimmt den Klang an (stumm)", r); }
        }
    }
}
