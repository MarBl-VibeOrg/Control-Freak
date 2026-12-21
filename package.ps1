param([string]$Compiler)
$ErrorActionPreference = 'Stop'
if (!$Compiler) {
    $Compiler = @(
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    ) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}
if (!$Compiler) { throw 'Install Inno Setup 6.7 or specify -Compiler with the path to ISCC.exe.' }
& (Join-Path $PSScriptRoot 'build.ps1')
$exe = Join-Path $PSScriptRoot 'bin\Control Freak.exe'
$version = [version](Get-Item -LiteralPath $exe).VersionInfo.FileVersion
$shortVersion = $version.ToString(3)
& $Compiler /Qp (Join-Path $PSScriptRoot 'ControlFreak.iss')
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
$setup = Join-Path $PSScriptRoot "bin\Control-Freak-Setup-$shortVersion.exe"
if (!(Test-Path $setup) -or [version](Get-Item $setup).VersionInfo.FileVersion -ne $version) {
    throw 'Installer and application versions must match.'
}
$portable = Join-Path $PSScriptRoot "bin\Control-Freak-$shortVersion.exe"
Copy-Item -LiteralPath $exe -Destination $portable -Force
Get-FileHash -Algorithm SHA256 -LiteralPath $portable,$setup
