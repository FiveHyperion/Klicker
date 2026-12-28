using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

// Aufruf: Klicker.exe --selbsttest [Berichtsdatei]
// Rueckgabe: 0 bestanden, 1 nicht bestanden, 2 nicht pruefbar (Fenster nicht vorn)
public static class Selbsttest {
    static readonly StringBuilder bericht = new StringBuilder();
    static bool ok = true;

    static void Pruefe(string was, bool gut) {
        ok &= gut;
        bericht.AppendLine((gut ? "OK      " : "FEHLER  ") + was);
    }
    public static int Ausfuehren(string datei) {
        PruefeEinstellungen();
        TestFenster t = new TestFenster();
        t.ShowDialog();
        if (t.WarAktiv) {
            Pruefe("W: " + t.TasteW + " von etwa 20", t.TasteW >= 15 && t.TasteW <= 22);
            Pruefe("Maus links: " + t.Maus[0] + " von etwa 20", t.Maus[0] >= 15 && t.Maus[0] <= 22);
            Pruefe("Maus rechts: " + t.Maus[1] + " von etwa 10", t.Maus[1] >= 7 && t.Maus[1] <= 12);
            Pruefe("Maus mitte: " + t.Maus[2] + " von etwa 10", t.Maus[2] >= 7 && t.Maus[2] <= 12);
            Pruefe("Auto-Stopp nach 25 Klicks, 3 Aktionen: " + t.MitGrenze, t.MitGrenze == 25 && t.GrenzeErreicht);
            Pruefe("Auto-Stopp nach 700 ms: " + t.ZeitMs + " ms", t.ZeitMs >= 690 && t.ZeitMs <= 900);
            Pruefe("50 pro Sekunde: " + t.Schnell + " von etwa 50", t.Schnell >= 42 && t.Schnell <= 53);
            Pruefe("Nach dem Stopp: " + t.NachStopp + " von 0", t.NachStopp == 0);
        } else bericht.AppendLine("OFFEN   Eingaben: ein anderes Programm war im Vordergrund");
        int code = !ok ? 1 : t.WarAktiv ? 0 : 2;
        bericht.AppendLine(code == 0 ? "BESTANDEN" : code == 1 ? "NICHT BESTANDEN" : "NICHT PRUEFBAR");
        if (datei != null) File.WriteAllText(datei, bericht.ToString());
        else MessageBox.Show(bericht.ToString(), "Klicker Selbsttest");
        return code;
    }
    static void PruefeEinstellungen() {
        string ordner = Path.Combine(Path.GetTempPath(), "klicker-test-" + Guid.NewGuid().ToString("N"));
        string datei = Path.Combine(ordner, "einstellungen.json");
        try {
            Pruefe("Fehlende Datei: Standardwerte", Einstellungen.Laden(datei).Schalter == Keys.F6);
            Einstellungen e = new Einstellungen();
            e.Schalter = Keys.F8;
            e.Aktionen.Add(Aktion.FuerTaste(Keys.W, 100));
            e.Aktionen.Add(Aktion.FuerMaus(2, 250));
            e.Muster = MusterArt.Welle; e.StoppArt = 2; e.StoppWert = 5; e.Thema = 1; e.Polarlicht = 2; e.Klaenge = true; e.Norbert = false; e.HilfeGesehen = true; e.BesterTest = 42;
            e.Speichern(datei);
            e.Speichern(datei);
            Einstellungen g = Einstellungen.Laden(datei);
            Pruefe("Speichern und Laden", g.Schalter == Keys.F8 && g.Aktionen.Count == 2
                && g.Aktionen[0].ToString() == e.Aktionen[0].ToString() && g.Aktionen[1].ToString() == e.Aktionen[1].ToString()
                && g.Aktionen[0].Taste == (int)Keys.W && g.Aktionen[1].Maus && g.Aktionen[1].Knopf == 2);
            Pruefe("Neue Einstellungen bleiben erhalten", g.Muster == MusterArt.Welle && g.StoppArt == 2 && g.StoppWert == 5 && g.Thema == 1 && g.Polarlicht == 2
                && g.Klaenge && !g.Norbert && g.HilfeGesehen && g.BesterTest == 42);
            File.WriteAllText(datei, "{\"schalter\":118,\"aktionen\":[{\"maus\":true,\"code\":0,\"abstandMs\":100}]}");
            g = Einstellungen.Laden(datei);
            Pruefe("Datei von 0.2.0 wird uebernommen", g.Schalter == Keys.F7 && g.Aktionen.Count == 1 && g.Norbert && g.StoppArt == 0);
            Pruefe("Tempo in Klicks pro Sekunde", Aktion.FuerMaus(0, 33).ProSekunde == 30 && Aktion.FuerMaus(0, 250).ProSekunde == 4 && Aktion.FuerMaus(0, 1500).ProSekunde == 0);
            int[] themes = new int[3];
            for (int i = 0; i < 3; i++) { File.WriteAllText(datei, "{\"thema\":" + i + "}"); themes[i] = Einstellungen.Laden(datei).Thema; }
            Pruefe("Theme aus 0.3.0: Ruhig und Klassik bleiben, sonst Retro", themes[0] == 0 && themes[1] == 2 && themes[2] == 3);
            File.WriteAllText(datei, "{kaputt");
            Pruefe("Kaputte Datei: Standardwerte", Einstellungen.Laden(datei).Aktionen.Count == 0);
            File.WriteAllText(datei, "{\"schalter\":1,\"aktionen\":[5,{\"maus\":true,\"code\":9,\"abstandMs\":100},{\"maus\":false,\"code\":65,\"abstandMs\":1},{\"maus\":false,\"code\":65,\"abstandMs\":50}]}");
            g = Einstellungen.Laden(datei);
            Pruefe("Ungueltige Eintraege uebersprungen", g.Schalter == Keys.F6 && g.Aktionen.Count == 1 && g.Aktionen[0].Taste == 65);
        } catch (Exception x) { Pruefe("Einstellungen: " + x.Message, false); }
        finally { if (Directory.Exists(ordner)) Directory.Delete(ordner, true); }
    }
}

// Zaehlt nur Eingaben, die bei ihm selbst ankommen, und sendet nur an sich selbst.
public class TestFenster : Form {
    public int TasteW, NachStopp;
    public readonly int[] Maus = new int[3];
    public bool WarAktiv;
    public int MitGrenze, Schnell;
    public long ZeitMs;
    public bool GrenzeErreicht;
    bool gestoppt, grenzlauf, schnelllauf;
    readonly Motor motor = new Motor();

    public TestFenster() {
        Text = "Klicker Selbsttest"; ClientSize = new Size(300, 160); TopMost = true; KeyPreview = true;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(Cursor.Position.X - 150, Cursor.Position.Y - 100);
        KeyDown += delegate(object o, KeyEventArgs e) { if (schnelllauf) Schnell++; else if (grenzlauf) MitGrenze++; else if (gestoppt) NachStopp++; else if (e.KeyCode == Keys.W) TasteW++; };
        MouseDown += delegate(object o, MouseEventArgs e) {
            if (grenzlauf) MitGrenze++;
            else if (gestoppt) NachStopp++;
            else if (e.Button == MouseButtons.Left) Maus[0]++;
            else if (e.Button == MouseButtons.Right) Maus[1]++;
            else if (e.Button == MouseButtons.Middle) Maus[2]++;
        };
        Shown += delegate { Activate(); Nach(500, Starte); };
    }
    void Nach(int ms, Action tu) {
        Timer t = new Timer(); t.Interval = ms;
        t.Tick += delegate { t.Stop(); t.Dispose(); tu(); }; t.Start();
    }
    void Starte() {
        WarAktiv = Eingabe.AktivesFenster() == Handle && Eingabe.FensterUnterMaus() == Handle;
        if (!WarAktiv) { Close(); return; }
        motor.NurFenster = Handle;
        List<Aktion> l = new List<Aktion>();
        l.Add(Aktion.FuerTaste(Keys.W, 100));
        l.Add(Aktion.FuerMaus(0, 100));
        l.Add(Aktion.FuerMaus(1, 200));
        l.Add(Aktion.FuerMaus(2, 200));
        motor.Start(l);
        Nach(2000, delegate { motor.Stop(); Nach(200, Grenzlauf); });
    }
    // Drei schnelle Aktionen gleichzeitig duerfen zusammen genau 25-mal ausloesen.
    void Grenzlauf() {
        grenzlauf = true;
        List<Aktion> l = new List<Aktion>();
        l.Add(Aktion.FuerTaste(Keys.W, 20)); l.Add(Aktion.FuerMaus(0, 20)); l.Add(Aktion.FuerMaus(1, 20));
        motor.Start(l, MusterArt.Konstant, 25, 0);
        Nach(1500, delegate {
            GrenzeErreicht = motor.Fertig && motor.Anzahl == 25; motor.Stop();
            Nach(200, delegate {
                grenzlauf = false; Schnelllauf();
            });
        });
    }
    void Schnelllauf() {
        schnelllauf = true;
        List<Aktion> l = new List<Aktion>(); l.Add(Aktion.FuerTaste(Keys.W, 20));
        motor.Start(l);
        Nach(1000, delegate {
            motor.Stop();
            Nach(200, delegate { schnelllauf = false; gestoppt = true; Nach(500, Zeitlauf); });
        });
    }
    // Zaehlt nicht mehr mit; geprueft wird nur, wann der Motor von selbst aufhoert.
    void Zeitlauf() {
        motor.NurFenster = new IntPtr(-1);
        List<Aktion> l = new List<Aktion>(); l.Add(Aktion.FuerTaste(Keys.W, 300));
        motor.Start(l, MusterArt.Welle, 0, 700);
        Timer t = new Timer(); t.Interval = 15;
        t.Tick += delegate {
            if (!motor.Fertig && motor.LaufzeitMs < 3000) return;
            t.Stop(); t.Dispose(); ZeitMs = motor.LaufzeitMs; motor.Stop(); Close();
        };
        t.Start();
    }
}
