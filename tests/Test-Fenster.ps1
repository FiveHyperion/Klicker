<#
Zweck:   Bedient das echte Fenster mit Maus und Tastatur: Anleitung, Themes, Verschieben,
         Tastenwahl, Start und Stopp mit F6. Speichert Bilder vom Bildschirm.
         Gedacht fuer GitHub Actions; bricht ab, wenn Klicker schon benutzt wurde.
Aufruf:  .\tests\Test-Fenster.ps1
Ausgabe: OK-Zeilen und dist\bilder\*.png; Fehler beim ersten Problem.
#>
$ErrorActionPreference = 'Stop'
if (-not $env:GITHUB_ACTIONS) { throw 'Dieser Test uebernimmt Maus und Tastatur und laeuft deshalb nur auf GitHub.' }
$daten = "$env:APPDATA\Klicker"
if (Test-Path $daten) { throw 'Klicker wurde hier schon benutzt, Test abgebrochen.' }
$wurzel = (Resolve-Path "$PSScriptRoot\..").Path
$bilder = "$wurzel\dist\bilder"
New-Item -ItemType Directory -Force $bilder | Out-Null
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Name Live -Namespace Klicker -MemberDefinition @'
[StructLayout(LayoutKind.Sequential)] public struct Punkt { public int X, Y; }
[StructLayout(LayoutKind.Sequential)] public struct Kasten { public int L, O, R, U; }
[DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref Punkt p);
[DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out Kasten r);
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Kasten r);
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e);
[DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr e);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
'@
function Pruefe([string]$was, [bool]$gut) { if ($gut) { "OK  $was" } else { Bild 'fehler'; throw "FEHLER  $was" } }
function Zeiger([int]$x, [int]$y) {
    # Masse gelten fuer 460 Pixel Breite; auf niedrigen Bildschirmen ist das Fenster kleiner
    $c = New-Object Klicker.Live+Kasten; [void][Klicker.Live]::GetClientRect($h, [ref]$c); $m = $c.R / 460
    $p = New-Object Klicker.Live+Punkt; $p.X = [int]($x * $m); $p.Y = [int]($y * $m)
    [void][Klicker.Live]::ClientToScreen($h, [ref]$p); [void][Klicker.Live]::SetCursorPos($p.X, $p.Y); Start-Sleep -Milliseconds 80
}
function Klick([int]$x, [int]$y) {
    Zeiger $x $y
    [Klicker.Live]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 40
    [Klicker.Live]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 250
}
function Taste([int]$k) {
    [Klicker.Live]::keybd_event($k, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 40
    [Klicker.Live]::keybd_event($k, 0, 2, [IntPtr]::Zero); Start-Sleep -Milliseconds 250
}
function Bild([string]$name) {
    $r = New-Object Klicker.Live+Kasten; [void][Klicker.Live]::GetWindowRect($h, [ref]$r)
    $b = New-Object System.Drawing.Bitmap ($r.R - $r.L), ($r.U - $r.O)
    $g = [System.Drawing.Graphics]::FromImage($b); $g.CopyFromScreen($r.L, $r.O, 0, 0, $b.Size); $g.Dispose()
    $b.Save("$bilder\$name.png"); $farben = @{}
    for ($x = 5; $x -lt $b.Width; $x += 23) { for ($y = 5; $y -lt $b.Height; $y += 23) { $farben[$b.GetPixel($x, $y).ToArgb()] = 1 } }
    $b.Dispose(); $script:farbzahl = $farben.Count
}
function Einstellung { Get-Content "$daten\einstellungen.json" -Raw | ConvertFrom-Json }

$p = Start-Process "$wurzel\dist\Klicker.exe" -PassThru
try {
    for ($i = 0; $i -lt 40 -and $p.MainWindowHandle -eq 0; $i++) { Start-Sleep -Milliseconds 250; $p.Refresh() }
    $h = $p.MainWindowHandle
    Start-Sleep 4
    [void][Klicker.Live]::SetForegroundWindow($h)
    Bild 'anleitung'
    Pruefe "Fenster zeichnet sich ($farbzahl Farben)" ($farbzahl -gt 40)
    Taste 0x0D; Taste 0x0D; Taste 0x0D
    Pruefe 'Anleitung mit der Eingabetaste durchgeblaettert' ((Test-Path "$daten\einstellungen.json") -and (Einstellung).hilfeGesehen)
    Bild 'retro'

    # Verschieben an der Kopfzeile
    $vor = New-Object Klicker.Live+Kasten; [void][Klicker.Live]::GetWindowRect($h, [ref]$vor)
    Zeiger 200 14; [Klicker.Live]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 100
    foreach ($s in 1..8) { [Klicker.Live]::mouse_event(1, 10, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 30 }
    [Klicker.Live]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 300
    $nach = New-Object Klicker.Live+Kasten; [void][Klicker.Live]::GetWindowRect($h, [ref]$nach)
    Pruefe "Fenster laesst sich verschieben ($($nach.L - $vor.L) Pixel)" ($nach.L -gt $vor.L)

    # Taste K waehlen und hinzufuegen (Retro hat oben eine 28 Pixel hohe Titelleiste)
    Klick 85 498; Taste 0x4B; Klick 378 534

    # Eigenes Ziel: Klicks und Tasten landen in einem leeren Textfeld
    $ziel = Start-Process powershell -PassThru -ArgumentList '-NoProfile', '-WindowStyle', 'Hidden', '-Command', "Add-Type -A System.Windows.Forms; `$f = New-Object Windows.Forms.Form; `$f.Text = 'KlickZiel'; `$f.StartPosition = 'Manual'; `$f.Left = 0; `$f.Top = 0; `$f.Width = 220; `$f.Height = 300; `$f.TopMost = `$true; `$t = New-Object Windows.Forms.TextBox; `$t.Multiline = `$true; `$t.Dock = 'Fill'; `$f.Controls.Add(`$t); `$f.Add_Shown({ `$f.Activate() }); [void]`$f.ShowDialog()"
    Start-Sleep 5
    [void][Klicker.Live]::SetCursorPos(100, 200); Start-Sleep -Milliseconds 100
    [Klicker.Live]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); [Klicker.Live]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 500
    Taste 0x75; Start-Sleep 3; Bild 'laeuft'; Taste 0x75
    Start-Sleep 1
    Stop-Process -Id $ziel.Id -Force
    $statistik = Get-Content "$daten\statistik.json" -Raw
    $klicks = ($statistik | ConvertFrom-Json).klicks
    Pruefe "F6 startet und stoppt, $klicks Klicks in gut 3 Sekunden bei 2 x 10/s" ($klicks -ge 40 -and $klicks -le 100)
    Start-Sleep 1
    Pruefe 'Nach dem Stopp kommt nichts mehr' (((Get-Content "$daten\statistik.json" -Raw | ConvertFrom-Json).klicks) -eq $klicks)

    # Themes umschalten: Optionen, dann Polarnacht, Ruhig und Klassik
    [void][Klicker.Live]::SetForegroundWindow($h); Start-Sleep -Milliseconds 300
    Klick 228 53; Klick 251 244; Start-Sleep 2
    Pruefe 'Theme Polarnacht gewaehlt' ((Einstellung).stil -eq 1)
    Klick 57 24; Bild 'polarnacht'
    Klick 228 24; Klick 330 301; Start-Sleep 2
    Pruefe 'Theme Ruhig gewaehlt' ((Einstellung).stil -eq 2)
    Klick 57 24; Bild 'ruhig'
    Klick 228 24; Klick 398 301; Start-Sleep 2
    Pruefe 'Theme Klassik gewaehlt' ((Einstellung).stil -eq 3)
    Klick 57 24; Bild 'klassik'
    [void]$p.CloseMainWindow()
    Pruefe 'Programm schliesst sich' $p.WaitForExit(5000)
    $e = Einstellung
    Pruefe 'Taste K wurde mit gespeichert' (@($e.aktionen).Count -eq 2 -and $e.aktionen[1].code -eq 0x4B)
} finally {
    if (-not $p.HasExited) { $p.Kill(); $p.WaitForExit(5000) | Out-Null }
    if (Test-Path $daten) { Remove-Item $daten -Recurse }
}
