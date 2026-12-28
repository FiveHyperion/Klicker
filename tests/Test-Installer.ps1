<#
Zweck:   Installiert, startet, aktualisiert und deinstalliert Klicker still.
         Gedacht fuer GitHub Actions; bricht ab, wenn Klicker schon da ist.
Aufruf:  .\tests\Test-Installer.ps1
Ausgabe: OK-Zeilen; Fehler beim ersten Problem.
#>
$ErrorActionPreference = 'Stop'
$setup = (Get-ChildItem "$PSScriptRoot\..\dist\Klicker-Setup-*.exe" | Select-Object -First 1).FullName
$ordner = "$env:LOCALAPPDATA\Programs\Klicker"
$daten = "$env:APPDATA\Klicker"
$menue = "$([Environment]::GetFolderPath('Programs'))\Klicker.lnk"
$desktop = "$([Environment]::GetFolderPath('Desktop'))\Klicker.lnk"
$eintrag = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{6B0C6E0B-7D7C-4C43-9B0E-5B1D0C7A2F61}_is1'
if ((Test-Path $ordner) -or (Test-Path $daten)) { throw 'Klicker ist hier schon installiert, Test abgebrochen.' }

function Pruefe([string]$was, [bool]$gut) { if ($gut) { "OK  $was" } else { throw "FEHLER  $was" } }
function Starte([string]$exe) {
    $p = Start-Process $exe -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -PassThru -Wait
    Pruefe "$(Split-Path $exe -Leaf) endet mit 0" ($p.ExitCode -eq 0)
}
Starte $setup
Pruefe 'Programm, Startmenue und Desktop' ((Test-Path "$ordner\Klicker.exe") -and (Test-Path $menue) -and (Test-Path $desktop))
$version = (Get-Content "$PSScriptRoot\..\VERSION" -Raw).Trim()
Pruefe 'Eintrag unter Installierte Apps' ((Get-ItemProperty $eintrag).DisplayVersion -eq $version)

$p = Start-Process "$ordner\Klicker.exe" -PassThru
Start-Sleep 3
$p.Refresh()
Pruefe 'Programm laeuft mit Fenster' (-not $p.HasExited -and $p.MainWindowTitle -eq "Klicker $version")
$zweites = Start-Process "$ordner\Klicker.exe" -PassThru
Pruefe 'Zweiter Start beendet sich selbst' $zweites.WaitForExit(5000)
[void]$p.CloseMainWindow()
Pruefe 'Programm schliesst sich' $p.WaitForExit(5000)
Pruefe 'Einstellungen gespeichert' (Test-Path "$daten\einstellungen.json")

Starte $setup
Pruefe 'Neuinstallation behaelt Einstellungen' (Test-Path "$daten\einstellungen.json")
Starte "$ordner\unins000.exe"
Start-Sleep 3
Pruefe 'Alles entfernt' (-not ((Test-Path $ordner) -or (Test-Path $daten) -or (Test-Path $menue) -or (Test-Path $desktop) -or (Test-Path $eintrag)))
