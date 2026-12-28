<#
Zweck:   Baut und startet die Pruefungen fuer Statistik, Erfolge, Klaenge und Muster.
Aufruf:  .\tests\Test-Spass.ps1
Ausgabe: Pruefzeilen; Fehler, wenn eine Pruefung nicht stimmt.
#>
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
New-Item -ItemType Directory -Force obj | Out-Null
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /warn:4 /warnaserror+ /define:ALLEIN /reference:System.Web.Extensions.dll /out:obj\SpassTest.exe src\Spass.cs tests\SpassTest.cs
if ($LASTEXITCODE) { throw 'Die Pruefung liess sich nicht bauen.' }
.\obj\SpassTest.exe
if ($LASTEXITCODE) { throw 'Pruefung nicht bestanden.' }
