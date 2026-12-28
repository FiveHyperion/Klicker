<#
Zweck:   Fuehrt den Selbsttest von dist\Klicker.exe aus.
Aufruf:  .\tests\Test-Programm.ps1
Ausgabe: Bericht; Fehler, wenn der Test nicht bestanden oder nicht pruefbar ist.
#>
$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot '..\dist\Klicker.exe'
$bericht = Join-Path $env:TEMP 'klicker-selbsttest.txt'
$p = Start-Process $exe -ArgumentList '--selbsttest', "`"$bericht`"" -PassThru
if (-not $p.WaitForExit(30000)) { $p.Kill(); throw 'Der Selbsttest haengt.' }
Get-Content $bericht
Remove-Item $bericht
if ($p.ExitCode) { throw "Selbsttest nicht bestanden (Code $($p.ExitCode))" }
