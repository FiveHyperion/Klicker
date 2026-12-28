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

    public static IntPtr FensterUnterMaus() {
        PUNKT p; GetCursorPos(out p);
        return GetAncestor(WindowFromPoint(p), 2);
    }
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

public class Motor {
    readonly List<Thread> faeden = new List<Thread>();
    ManualResetEvent stopp;
    long anzahl;
    public volatile bool Laeuft;
    public IntPtr EigenesFenster;   // hier wird nie geklickt oder getippt
    public IntPtr NurFenster;       // nur fuer den Selbsttest
    public long Anzahl { get { return Interlocked.Read(ref anzahl); } }

    public void Start(List<Aktion> liste) {
        if (Laeuft || liste.Count == 0) return;
        Interlocked.Exchange(ref anzahl, 0);
        faeden.Clear();
        stopp = new ManualResetEvent(false);
        Laeuft = true;
        foreach (Aktion a in liste) {
            Aktion b = a; ManualResetEvent s = stopp;
            Thread t = new Thread(delegate() { Schleife(b, s); });
            t.IsBackground = true;
            faeden.Add(t);
            t.Start();
        }
    }
    public void Stop() {
        if (!Laeuft) return;
        Laeuft = false;
        stopp.Set();
        foreach (Thread t in faeden) t.Join(500);
    }
    bool Erlaubt(Aktion a) {
        IntPtr ziel = a.Maus ? Eingabe.FensterUnterMaus() : Eingabe.AktivesFenster();
        if (NurFenster != IntPtr.Zero) return ziel == NurFenster;
        return ziel != EigenesFenster;
    }
    void Schleife(Aktion a, ManualResetEvent s) {
        int halten = Math.Max(1, Math.Min(25, a.AbstandMs / 2));
        Stopwatch uhr = Stopwatch.StartNew();
        long naechster = 0;
        while (!s.WaitOne(0)) {
            if (Erlaubt(a) && Eingabe.Druecke(a, halten)) Interlocked.Increment(ref anzahl);
            naechster += a.AbstandMs;
            long rest = naechster - uhr.ElapsedMilliseconds;
            if (rest < 0) { naechster = uhr.ElapsedMilliseconds; rest = 1; }
            if (s.WaitOne((int)rest)) return;
        }
    }
}

// Aktionen und Start-Taste als JSON unter %APPDATA%/Klicker.
public class Einstellungen {
    public Keys Schalter = Keys.F6;
    public List<Aktion> Aktionen = new List<Aktion>();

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
            if (d.TryGetValue("schalter", out wert) && wert is int && (int)wert >= (int)Keys.F6 && (int)wert <= (int)Keys.F10) e.Schalter = (Keys)(int)wert;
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
        Directory.CreateDirectory(Path.GetDirectoryName(datei));
        string neu = datei + ".neu";
        File.WriteAllText(neu, new JavaScriptSerializer().Serialize(alles), new UTF8Encoding(false));
        if (File.Exists(datei)) File.Replace(neu, datei, null); else File.Move(neu, datei);
    }
}

public class KlickerFenster : Form {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);

    readonly Motor motor = new Motor();
    readonly ComboBox art = new ComboBox();
    readonly Button wahl = new Button();
    readonly NumericUpDown abstand = new NumericUpDown();
    readonly ListBox liste = new ListBox();
    readonly ComboBox schalter = new ComboBox();
    readonly Label status = new Label();
    readonly System.Windows.Forms.Timer takt = new System.Windows.Forms.Timer();
    Keys taste = Keys.W;
    bool warteAufTaste, schalterOk;
    string hinweis = "";
    readonly string datei;

    public KlickerFenster(string einstellungsDatei) {
        datei = einstellungsDatei;
        Text = "Klicker " + Application.ProductVersion;
        try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch (Exception) { }
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(390, 372);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        Beschrifte("Was:", 12, 15);
        art.DropDownStyle = ComboBoxStyle.DropDownList;
        art.Items.AddRange(new object[] { "Taste", Aktion.Knoepfe[0], Aktion.Knoepfe[1], Aktion.Knoepfe[2] });
        art.SelectedIndex = 0;
        art.SetBounds(95, 12, 120, 26);
        art.SelectedIndexChanged += delegate { wahl.Enabled = art.SelectedIndex == 0; };
        wahl.SetBounds(225, 11, 153, 28);
        wahl.Text = "Taste: W (\u00e4ndern)";
        wahl.Click += delegate { warteAufTaste = true; wahl.Text = "Jetzt Taste dr\u00fccken"; };

        Beschrifte("Abstand (ms):", 12, 51);
        abstand.Minimum = Aktion.MinMs; abstand.Maximum = Aktion.MaxMs; abstand.Value = 100;
        abstand.SetBounds(105, 48, 110, 26);
        Button dazu = new Button(); dazu.Text = "Hinzuf\u00fcgen";
        dazu.SetBounds(225, 47, 153, 28);
        dazu.Click += delegate { Hinzufuegen(); };

        liste.SetBounds(12, 86, 366, 130);
        Button weg = new Button(); weg.Text = "Auswahl entfernen";
        weg.SetBounds(12, 224, 366, 28);
        weg.Click += delegate { if (!motor.Laeuft && liste.SelectedIndex >= 0) liste.Items.RemoveAt(liste.SelectedIndex); };

        Beschrifte("Start/Stopp:", 12, 267);
        schalter.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach (Keys k in new Keys[] { Keys.F6, Keys.F7, Keys.F8, Keys.F9, Keys.F10 }) schalter.Items.Add(k);
        Einstellungen gespeichert = Einstellungen.Laden(datei);
        schalter.SelectedItem = gespeichert.Schalter;
        foreach (Aktion a in gespeichert.Aktionen) liste.Items.Add(a);
        schalter.SetBounds(105, 264, 110, 26);
        schalter.SelectedIndexChanged += delegate { motor.Stop(); hinweis = ""; SchalterAnmelden(); Zeige(); };

        status.SetBounds(12, 300, 366, 62);
        Controls.AddRange(new Control[] { art, wahl, abstand, dazu, liste, weg, schalter, status });
        takt.Interval = 200;
        takt.Tick += delegate { Zeige(); };
        takt.Start();
    }
    void Beschrifte(string t, int x, int y) {
        Label l = new Label(); l.Text = t; l.AutoSize = true; l.Location = new Point(x, y); Controls.Add(l);
    }
    void Hinzufuegen() {
        if (motor.Laeuft) return;
        int ms = (int)abstand.Value;
        liste.Items.Add(art.SelectedIndex > 0 ? Aktion.FuerMaus(art.SelectedIndex - 1, ms) : Aktion.FuerTaste(taste, ms));
        hinweis = "";
        Zeige();
    }
    void SchalterAnmelden() {
        UnregisterHotKey(Handle, 1);
        // 0x4000: gedrueckt halten loest nicht mehrfach aus
        schalterOk = RegisterHotKey(Handle, 1, 0x4000, (uint)(Keys)schalter.SelectedItem);
    }
    List<Aktion> AlleAktionen() {
        List<Aktion> l = new List<Aktion>();
        foreach (object o in liste.Items) l.Add((Aktion)o);
        return l;
    }
    void Umschalten() {
        hinweis = "";
        if (motor.Laeuft) motor.Stop();
        else {
            List<Aktion> l = AlleAktionen();
            // Sonst wuerde sich der Klicker mit der eigenen Taste selbst schalten.
            if (l.Exists(delegate(Aktion a) { return !a.Maus && a.Taste == (int)(Keys)schalter.SelectedItem; }))
                hinweis = schalter.SelectedItem + " steht auch in der Liste.\nBitte eine andere Start-Taste w\u00e4hlen.";
            else motor.Start(l);
        }
        Zeige();
    }
    void Zeige() {
        string t;
        if (!schalterOk) t = schalter.SelectedItem + " ist schon von einem anderen Programm belegt.\nBitte eine andere Taste w\u00e4hlen.";
        else if (hinweis != "") t = hinweis;
        else if (motor.Laeuft) t = "L\u00c4UFT - " + motor.Anzahl + " mal ausgel\u00f6st\n" + schalter.SelectedItem + " stoppt.";
        else if (liste.Items.Count == 0) t = "Oben etwas ausw\u00e4hlen und hinzuf\u00fcgen.";
        else t = "Bereit. Ins Spiel wechseln und " + schalter.SelectedItem + " dr\u00fccken.";
        if (status.Text != t) status.Text = t;
        status.ForeColor = !schalterOk || hinweis != "" ? Color.Firebrick : motor.Laeuft ? Color.Green : Color.Black;
    }
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        motor.EigenesFenster = Handle;
        SchalterAnmelden();
    }
    protected override bool ProcessCmdKey(ref Message m, Keys k) {
        if (warteAufTaste) {
            Keys nur = k & Keys.KeyCode;
            if (nur != (Keys)schalter.SelectedItem) {
                taste = nur; warteAufTaste = false;
                wahl.Text = "Taste: " + taste + " (\u00e4ndern)";
            }
            return true;
        }
        return base.ProcessCmdKey(ref m, k);
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x0312) {
            Umschalten();
        }
        base.WndProc(ref m);
    }
    protected override void OnFormClosing(FormClosingEventArgs e) {
        motor.Stop();
        UnregisterHotKey(Handle, 1);
        Einstellungen s = new Einstellungen();
        s.Schalter = (Keys)schalter.SelectedItem;
        s.Aktionen = AlleAktionen();
        try { s.Speichern(datei); }
        catch (Exception x) {
            // Beim Herunterfahren nicht mit einer Meldung aufhalten.
            if (e.CloseReason == CloseReason.UserClosing)
                MessageBox.Show(this, "Die Einstellungen konnten nicht gespeichert werden:\n" + x.Message, "Klicker", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        base.OnFormClosing(e);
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
            Application.Run(new KlickerFenster(Einstellungen.StandardDatei));
        }
        return 0;
    }
}
