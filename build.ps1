<#
Zweck:   Baut Klicker.exe mit dem Compiler, der in Windows enthalten ist.
         Mit -Installer zusaetzlich Klicker-Setup-<Version>.exe (Inno Setup 6).
Aufruf:  .\build.ps1 [-Installer]
Ausgabe: dist\
#>
param([switch]$Installer)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$version = (Get-Content VERSION -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "VERSION ist ungueltig: $version" }
New-Item -ItemType Directory -Force dist, obj | Out-Null
"[assembly: System.Reflection.AssemblyVersion(`"$version.0`")]`n[assembly: System.Reflection.AssemblyInformationalVersion(`"$version`")]" |
    Set-Content obj\Version.cs -Encoding ASCII
$netz = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$netz\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ /warn:4 /warnaserror+ /out:dist\Klicker.exe `
    /win32icon:src\klicker.ico /win32manifest:src\app.manifest `
    "/lib:$netz\WPF" /reference:PresentationFramework.dll /reference:PresentationCore.dll /reference:WindowsBase.dll /reference:System.Xaml.dll `
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll `
    (Get-ChildItem src -Recurse -Filter *.cs).FullName obj\Version.cs
if ($LASTEXITCODE) { throw 'Klicker.exe liess sich nicht bauen.' }
"gebaut: dist\Klicker.exe $version"
if ($Installer) {
    $iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $iscc) { throw 'Inno Setup 6 fehlt (https://jrsoftware.org/isinfo.php).' }
    & $iscc /Qp "/DAppVersion=$version" installer\Klicker.iss
    if ($LASTEXITCODE) { throw 'Der Installer liess sich nicht bauen.' }
    "gebaut: dist\Klicker-Setup-$version.exe"
}
