using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("Klicker")]
[assembly: AssemblyProduct("Klicker")]
[assembly: AssemblyDescription("Auto-Klicker fuer Maus und Tasten")]
[assembly: AssemblyCompany("FiveHyperion")]
[assembly: AssemblyCopyright("Copyright (c) 2026 FiveHyperion")]

public class Aktion {
    public string Name;
    public bool Maus;
    public int Knopf;     // 0 links, 1 rechts, 2 mitte
    public int Taste;     // virtueller Tastencode
    public int AbstandMs;
    public const int MinMs = 10, MaxMs = 3600000;
    public static readonly string[] Knoepfe = { "Maus links", "Maus rechts", "Maus mitte" };
    public static Aktion FuerMaus(int knopf, int ms) {
        return new Aktion { Maus = true, Knopf = knopf, AbstandMs = ms, Name = Knoepfe[knopf] };
    }
    public static Aktion FuerTaste(Keys t, int ms) {
        return new Aktion { Taste = (int)t, AbstandMs = ms, Name = "Taste " + t };
    }
    // Ganze Klicks pro Sekunde, die genau diesen Abstand ergeben, sonst 0
    public int ProSekunde {
        get { int n = (int)Math.Round(1000.0 / AbstandMs); return n > 0 && AusProSekunde(n) == AbstandMs ? n : 0; }
    }
    public static int AusProSekunde(int n) { return (int)Math.Round(1000.0 / n); }
    public string Tempo {
        get {
            if (ProSekunde > 0) return ProSekunde + " pro Sekunde";
            return AbstandMs % 1000 == 0 ? "alle " + AbstandMs / 1000 + " s" : "alle " + AbstandMs + " ms";
        }
    }
    public override string ToString() { return Name + "  -  alle " + AbstandMs + " ms"; }
}

public static class Eingabe {
    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)]
    struct DATEN { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public DATEN u; }
    [StructLayout(LayoutKind.Sequential)]
    struct PUNKT { public int X, Y; }

    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] p, int size);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint typ);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetCursorPos(out PUNKT p);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(PUNKT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint id);

    public static IntPtr FensterUnterMaus() {
        PUNKT p; GetCursorPos(out p);
        return GetAncestor(WindowFromPoint(p), 2);
    }
    // Auch Auswahllisten und Meldungen des Klickers zaehlen als eigene Fenster.
    public static bool GehoertUns(IntPtr fenster) {
        uint id; GetWindowThreadProcessId(fenster, out id);
        return id == eigeneId;
    }
    static readonly uint eigeneId = (uint)Process.GetCurrentProcess().Id;
    public static IntPtr AktivesFenster() { return GetForegroundWindow(); }

    static bool Erweitert(int vk) {
        // Bild auf/ab, Ende, Pos1, Pfeile, Einfg, Entf, Windows, Num /, Strg/Alt rechts
        return (vk >= 0x21 && vk <= 0x28) || vk == 0x2D || vk == 0x2E || vk == 0x5B || vk == 0x5C
            || vk == 0x6F || vk == 0xA3 || vk == 0xA5;
    }
    static bool Sende(Aktion a, bool los) {
        INPUT[] e = new INPUT[1];
        if (a.Maus) {
            uint[] runter = { 0x0002, 0x0008, 0x0020 };
            uint[] hoch = { 0x0004, 0x0010, 0x0040 };
            e[0].type = 0;
            e[0].u.mi.dwFlags = los ? hoch[a.Knopf] : runter[a.Knopf];
        } else {
            e[0].type = 1;
            e[0].u.ki.wVk = (ushort)a.Taste;
            e[0].u.ki.wScan = (ushort)MapVirtualKey((uint)a.Taste, 0);
            e[0].u.ki.dwFlags = (los ? 2u : 0u) | (Erweitert(a.Taste) ? 1u : 0u);
        }
        return SendInput(1, e, Marshal.SizeOf(typeof(INPUT))) == 1;
    }
    // Druecken, kurz halten, loslassen. Losgelassen wird immer.
    public static bool Druecke(Aktion a, int haltenMs) {
        if (!Sende(a, false)) return false;
        try { Thread.Sleep(haltenMs); } finally { Sende(a, true); }
        return true;
    }
}

// Jede Aktion laeuft in einem eigenen Faden. Diese Faeden zaehlen nur, alles andere macht das Fenster.
public class Motor {
    [StructLayout(LayoutKind.Sequential)]
    struct DROSSEL { public uint Version, Maske, Zustand; }
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
    [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr p, int was, ref DROSSEL d, int groesse);
    // Windows rundet Wartezeiten sonst auf 16 ms und drosselt verdeckte Fenster, dann waeren 50 pro Sekunde nicht moeglich.
    static void GenaueZeit(bool an) {
        if (!an) { timeEndPeriod(1); return; }
        timeBeginPeriod(1);
        DROSSEL d = new DROSSEL(); d.Version = 1; d.Maske = 4;
        try { SetProcessInformation(Process.GetCurrentProcess().Handle, 4, ref d, Marshal.SizeOf(typeof(DROSSEL))); }
        catch (EntryPointNotFoundException) { }     // Windows 7
    }
    readonly List<Thread> faeden = new List<Thread>();
    ManualResetEvent stopp;
    Aktion[] aktionen = new Aktion[0];
    long[] staende = new long[0];
    bool[] wartet = new bool[0];
    long anzahl, vergeben, maxKlicks, maxMs;
    MusterArt muster;
    Stopwatch uhr = new Stopwatch();
    volatile bool fertig;
    public volatile bool Laeuft;
    public IntPtr NurFenster;       // nur fuer den Selbsttest

    public long Anzahl { get { return Interlocked.Read(ref anzahl); } }
    public long LaufzeitMs { get { return uhr.ElapsedMilliseconds; } }
    // Grenze erreicht: es wird nichts mehr gesendet, das Fenster ruft dann Stop auf.
    public bool Fertig { get { return fertig; } }
    // Alle Aktionen warten, weil der Klicker selbst das Ziel waere.
    public bool Pausiert { get { return Laeuft && wartet.Length > 0 && Array.TrueForAll(wartet, delegate(bool w) { return w; }); } }
    // Zaehler je Aktionsname seit dem Start; gleiche Namen werden zusammengezaehlt.
    public Dictionary<string, long> Staende() {
        Dictionary<string, long> d = new Dictionary<string, long>();
        for (int i = 0; i < aktionen.Length; i++) {
            long bisher; d.TryGetValue(aktionen[i].Name, out bisher);
            d[aktionen[i].Name] = bisher + Interlocked.Read(ref staende[i]);
        }
        return d;
    }

    public void Start(List<Aktion> liste) { Start(liste, MusterArt.Konstant, 0, 0); }
    // klicks und ms: 0 heisst ohne Grenze
    public void Start(List<Aktion> liste, MusterArt art, long klicks, long ms) {
        if (Laeuft || liste.Count == 0) return;
        anzahl = vergeben = 0; maxKlicks = klicks; maxMs = ms; muster = art; fertig = false;
        aktionen = liste.ToArray(); staende = new long[aktionen.Length]; wartet = new bool[aktionen.Length];
        faeden.Clear();
        stopp = new ManualResetEvent(false);
        GenaueZeit(true);
        uhr = Stopwatch.StartNew();
        Laeuft = true;
        for (int i = 0; i < aktionen.Length; i++) {
            int nr = i; ManualResetEvent s = stopp;
            Thread t = new Thread(delegate() { Schleife(nr, s); });
            t.IsBackground = true;
            faeden.Add(t);
            t.Start();
        }
    }
    public void Stop() {
        if (!Laeuft) return;
        stopp.Set();
        foreach (Thread t in faeden) t.Join(500);
        uhr.Stop();
        GenaueZeit(false);
        Laeuft = false;
    }
    bool Erlaubt(Aktion a) {
        IntPtr ziel = a.Maus ? Eingabe.FensterUnterMaus() : Eingabe.AktivesFenster();
        if (NurFenster != IntPtr.Zero) return ziel == NurFenster;
        return !Eingabe.GehoertUns(ziel);
    }
    void Schleife(int nr, ManualResetEvent s) {
        Aktion a = aktionen[nr];
        long naechster = 0;
        while (!s.WaitOne(0)) {
            if (maxMs > 0 && uhr.ElapsedMilliseconds >= maxMs) { fertig = true; s.Set(); return; }
            int ms = Muster.Intervall(muster, a.AbstandMs, uhr.ElapsedMilliseconds);
            wartet[nr] = !Erlaubt(a);
            // Erst einen Klick reservieren, dann senden: so geht auch bei mehreren Aktionen keiner zu viel raus.
            if (!wartet[nr]) {
                if (maxKlicks > 0 && Interlocked.Increment(ref vergeben) > maxKlicks) {
                    Interlocked.Decrement(ref vergeben);
                    if (s.WaitOne(10)) return;
                    continue;
                }
                if (Eingabe.Druecke(a, Math.Max(1, Math.Min(25, ms / 2)))) {
                    Interlocked.Increment(ref staende[nr]);
                    if (Interlocked.Increment(ref anzahl) >= maxKlicks && maxKlicks > 0) { fertig = true; s.Set(); return; }
                } else if (maxKlicks > 0) Interlocked.Decrement(ref vergeben);
            }
            naechster += ms;
            long rest = naechster - uhr.ElapsedMilliseconds;
            if (rest < 0) { naechster = uhr.ElapsedMilliseconds; rest = 1; }
            if (maxMs > 0) rest = Math.Min(rest, Math.Max(0, maxMs - uhr.ElapsedMilliseconds));
            if (s.WaitOne((int)rest)) return;
        }
    }
}

// Aktionen und Start-Taste als JSON unter %APPDATA%/Klicker.
public class Einstellungen {
    public Keys Schalter = Keys.F6;
    public List<Aktion> Aktionen = new List<Aktion>();
    public MusterArt Muster = MusterArt.Konstant;
    public int StoppArt;            // 0 nie, 1 nach Klicks, 2 nach Minuten
    public int StoppWert = 100;
    public int Thema;              // 0 Retro, 1 Polarnacht, 2 Ruhig, 3 Klassik
    public int Polarlicht;         // Farbe 0 bis 2
    public bool Klaenge;            // erst an, wenn man es will
    public bool Norbert = true;
    public bool HilfeGesehen;
    public int BesterTest;          // Rekord im Klicktest, Klicks in 5 Sekunden
    public const int MaxStopp = 1000000;

    static int Zahl(Dictionary<string, object> d, string name, int von, int bis, int sonst) {
        object w;
        return d.TryGetValue(name, out w) && w is int && (int)w >= von && (int)w <= bis ? (int)w : sonst;
    }
    static bool Ja(Dictionary<string, object> d, string name, bool sonst) {
        object w;
        return d.TryGetValue(name, out w) && w is bool ? (bool)w : sonst;
    }

    public static string StandardDatei {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Klicker", "einstellungen.json"); }
    }
    // Fehlende oder kaputte Dateien und Eintraege werden uebersprungen.
    public static Einstellungen Laden(string datei) {
        Einstellungen e = new Einstellungen();
        try {
            if (!File.Exists(datei)) return e;
            Dictionary<string, object> d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(datei));
            if (d == null) return e;
            object wert;
            e.Schalter = (Keys)Zahl(d, "schalter", (int)Keys.F6, (int)Keys.F10, (int)Keys.F6);
            e.Muster = (MusterArt)Zahl(d, "muster", 0, (int)MusterArt.Herzschlag, 0);
            e.StoppArt = Zahl(d, "stoppArt", 0, 2, 0);
            e.StoppWert = Zahl(d, "stoppWert", 1, MaxStopp, 100);
            // 0.3.0 speicherte unter "thema": 0 Polarnacht (Voreinstellung), 1 Ruhig, 2 Klassik
            int alt = Zahl(d, "thema", 1, 2, 0);
            e.Thema = Zahl(d, "stil", 0, 3, alt == 0 ? 0 : alt + 1);
            e.Polarlicht = Zahl(d, "polarlicht", 0, 2, 0);
            e.Klaenge = Ja(d, "klaenge", false);
            e.Norbert = Ja(d, "norbert", true);
            e.HilfeGesehen = Ja(d, "hilfeGesehen", false);
            e.BesterTest = Zahl(d, "besterTest", 0, 1000, 0);
            if (!d.TryGetValue("aktionen", out wert) || !(wert is System.Collections.ArrayList)) return e;
            foreach (object o in (System.Collections.ArrayList)wert) {
                Aktion a = Lies(o as Dictionary<string, object>);
                if (a != null) e.Aktionen.Add(a);
            }
        } catch (Exception) { }
        return e;
    }
    static Aktion Lies(Dictionary<string, object> d) {
        object maus, code, abstand;
        if (d == null || !d.TryGetValue("maus", out maus) || !d.TryGetValue("code", out code) || !d.TryGetValue("abstandMs", out abstand)) return null;
        if (!(maus is bool) || !(code is int) || !(abstand is int)) return null;
        int c = (int)code, ms = (int)abstand;
        if (ms < Aktion.MinMs || ms > Aktion.MaxMs) return null;
        if ((bool)maus) return c >= 0 && c <= 2 ? Aktion.FuerMaus(c, ms) : null;
        return c >= 1 && c <= 254 ? Aktion.FuerTaste((Keys)c, ms) : null;
    }
    public void Speichern(string datei) {
        List<object> liste = new List<object>();
        foreach (Aktion a in Aktionen) {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["maus"] = a.Maus; d["code"] = a.Maus ? a.Knopf : a.Taste; d["abstandMs"] = a.AbstandMs;
            liste.Add(d);
        }
        Dictionary<string, object> alles = new Dictionary<string, object>();
        alles["schalter"] = (int)Schalter; alles["aktionen"] = liste;
        alles["muster"] = (int)Muster; alles["stoppArt"] = StoppArt; alles["stoppWert"] = StoppWert; alles["stil"] = Thema; alles["polarlicht"] = Polarlicht;
        alles["klaenge"] = Klaenge; alles["norbert"] = Norbert; alles["hilfeGesehen"] = HilfeGesehen; alles["besterTest"] = BesterTest;
        Directory.CreateDirectory(Path.GetDirectoryName(datei));
        string neu = datei + ".neu";
        File.WriteAllText(neu, new JavaScriptSerializer().Serialize(alles), new UTF8Encoding(false));
        if (File.Exists(datei)) File.Replace(neu, datei, null); else File.Move(neu, datei);
    }
}

public static class Programm {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string klasse, string titel);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int wie);

    [STAThread]
    public static int Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length > 0 && args[0] == "--selbsttest") return Selbsttest.Ausfuehren(args.Length > 1 ? args[1] : null);
        bool neu;
        // Der Name steht auch in installer/Klicker.iss (AppMutex).
        using (Mutex m = new Mutex(true, "FiveHyperion.Klicker", out neu)) {
            if (!neu) {
                IntPtr h = FindWindow(null, "Klicker " + Application.ProductVersion);
                if (h != IntPtr.Zero) { ShowWindow(h, 9); SetForegroundWindow(h); }
                return 0;
            }
            System.Windows.Application app = new System.Windows.Application();
            app.Run(new KlickerFenster(Einstellungen.StandardDatei));
        }
        return 0;
    }
}
