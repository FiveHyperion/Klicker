<#
Zweck:   Eigener Auto-Klicker mit Fenster. Klickt Maustasten und drueckt
         beliebige Tasten (z. B. W) in einem einstellbaren Abstand, auch
         mehrere gleichzeitig. Kein Internet, kein Autostart, keine Registry,
         speichert nichts.
Aufruf:  .\Start-Klicker.ps1
         .\Start-Klicker.ps1 -SelfTest   (kurzer Test im eigenen Fenster)
Ausgabe: Fenster. Start/Stopp mit der gewaehlten Taste (Standard F6).
         Mit -SelfTest: BESTANDEN / NICHT BESTANDEN / NICHT PRUEFBAR.
#>
param([switch]$SelfTest)
$ErrorActionPreference = 'Stop'

Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

public class Aktion {
    public string Name;
    public bool Maus;
    public int Knopf;     // 0 links, 1 rechts, 2 mitte
    public int Taste;     // virtueller Tastencode
    public int AbstandMs;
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

    public KlickerFenster() {
        Text = "Klicker";
        ClientSize = new Size(390, 372);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        Beschrifte("Was:", 12, 15);
        art.DropDownStyle = ComboBoxStyle.DropDownList;
        art.Items.AddRange(new object[] { "Taste", "Maus links", "Maus rechts", "Maus mitte" });
        art.SelectedIndex = 0;
        art.SetBounds(95, 12, 120, 26);
        art.SelectedIndexChanged += delegate { wahl.Enabled = art.SelectedIndex == 0; };
        wahl.SetBounds(225, 11, 153, 28);
        wahl.Text = "Taste: W (aendern)";
        wahl.Click += delegate { warteAufTaste = true; wahl.Text = "Jetzt Taste druecken"; };

        Beschrifte("Abstand (ms):", 12, 51);
        abstand.Minimum = 10; abstand.Maximum = 3600000; abstand.Value = 100;
        abstand.SetBounds(105, 48, 110, 26);
        Button dazu = new Button(); dazu.Text = "Hinzufuegen";
        dazu.SetBounds(225, 47, 153, 28);
        dazu.Click += delegate { Hinzufuegen(); };

        liste.SetBounds(12, 86, 366, 130);
        Button weg = new Button(); weg.Text = "Auswahl entfernen";
        weg.SetBounds(12, 224, 366, 28);
        weg.Click += delegate { if (!motor.Laeuft && liste.SelectedIndex >= 0) liste.Items.RemoveAt(liste.SelectedIndex); };

        Beschrifte("Start/Stopp:", 12, 267);
        schalter.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach (Keys k in new Keys[] { Keys.F6, Keys.F7, Keys.F8, Keys.F9, Keys.F10 }) schalter.Items.Add(k);
        schalter.SelectedIndex = 0;
        schalter.SetBounds(105, 264, 110, 26);
        schalter.SelectedIndexChanged += delegate { motor.Stop(); SchalterAnmelden(); Zeige(); };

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
        Aktion a = new Aktion();
        a.Maus = art.SelectedIndex > 0;
        a.AbstandMs = (int)abstand.Value;
        if (a.Maus) { a.Knopf = art.SelectedIndex - 1; a.Name = art.Text; }
        else { a.Taste = (int)taste; a.Name = "Taste " + taste; }
        liste.Items.Add(a);
        Zeige();
    }
    void SchalterAnmelden() {
        UnregisterHotKey(Handle, 1);
        // 0x4000: gedrueckt halten loest nicht mehrfach aus
        schalterOk = RegisterHotKey(Handle, 1, 0x4000, (uint)(Keys)schalter.SelectedItem);
    }
    void Zeige() {
        string t;
        if (!schalterOk) t = schalter.SelectedItem + " ist schon von einem anderen Programm belegt.\nBitte eine andere Taste waehlen.";
        else if (motor.Laeuft) t = "LAEUFT - " + motor.Anzahl + " mal ausgeloest\n" + schalter.SelectedItem + " stoppt.";
        else if (liste.Items.Count == 0) t = "Oben etwas auswaehlen und hinzufuegen.";
        else t = "Bereit. Ins Spiel wechseln und " + schalter.SelectedItem + " druecken.";
        if (status.Text != t) status.Text = t;
        status.ForeColor = !schalterOk ? Color.Firebrick : motor.Laeuft ? Color.Green : Color.Black;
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
                wahl.Text = "Taste: " + taste + " (aendern)";
            }
            return true;
        }
        return base.ProcessCmdKey(ref m, k);
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x0312) {
            if (motor.Laeuft) motor.Stop();
            else {
                List<Aktion> l = new List<Aktion>();
                foreach (object o in liste.Items) l.Add((Aktion)o);
                motor.Start(l);
            }
            Zeige();
        }
        base.WndProc(ref m);
    }
    protected override void OnFormClosing(FormClosingEventArgs e) {
        motor.Stop();
        UnregisterHotKey(Handle, 1);
        base.OnFormClosing(e);
    }
}

// Testfenster: zaehlt nur Eingaben, die bei ihm selbst ankommen.
public class TestFenster : Form {
    public int TasteW, Links, Rechts, NachStopp;
    public bool WarAktiv, Gestoppt;
    readonly Motor motor = new Motor();
    public TestFenster() {
        Text = "Klicker Selbsttest"; ClientSize = new Size(300, 160); TopMost = true; KeyPreview = true;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(Cursor.Position.X - 150, Cursor.Position.Y - 100);
        KeyDown += delegate(object o, KeyEventArgs e) { if (Gestoppt) NachStopp++; else if (e.KeyCode == Keys.W) TasteW++; };
        MouseDown += delegate(object o, MouseEventArgs e) {
            if (Gestoppt) NachStopp++; else if (e.Button == MouseButtons.Left) Links++; else if (e.Button == MouseButtons.Right) Rechts++; };
        Shown += delegate { Activate(); Nach(300, Starte); };
    }
    void Nach(int ms, Action tu) {
        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = ms;
        t.Tick += delegate { t.Stop(); t.Dispose(); tu(); }; t.Start();
    }
    void Starte() {
        WarAktiv = Eingabe.AktivesFenster() == Handle;
        motor.NurFenster = Handle;
        List<Aktion> l = new List<Aktion>();
        l.Add(new Aktion { Name = "W", Taste = (int)Keys.W, AbstandMs = 100 });
        l.Add(new Aktion { Name = "L", Maus = true, Knopf = 0, AbstandMs = 100 });
        l.Add(new Aktion { Name = "R", Maus = true, Knopf = 1, AbstandMs = 200 });
        motor.Start(l);
        Nach(2000, delegate { motor.Stop(); Nach(200, delegate { Gestoppt = true; Nach(500, Close); }); });
    }
}
'@

[System.Windows.Forms.Application]::EnableVisualStyles()
if ($SelfTest) {
    $t = New-Object TestFenster
    [void]$t.ShowDialog()
    "Fenster war aktiv: $($t.WarAktiv)"
    "In 2 s angekommen: W $($t.TasteW) (erwartet um 20), links $($t.Links) (um 20), rechts $($t.Rechts) (um 10)"
    "Nach dem Stopp angekommen: $($t.NachStopp) (erwartet 0)"
    $ok = $t.TasteW -ge 15 -and $t.TasteW -le 22 -and $t.Links -ge 15 -and $t.Links -le 22 -and $t.Rechts -ge 7 -and $t.Rechts -le 12 -and $t.NachStopp -eq 0
    if ($ok) { 'BESTANDEN' }
    elseif (-not $t.WarAktiv) { 'NICHT PRUEFBAR - ein anderes Programm (z. B. ein Spiel) ist im Vordergrund. Erst schliessen, dann erneut testen.' }
    else { 'NICHT BESTANDEN' }
} else {
    [void](New-Object KlickerFenster).ShowDialog()
}
