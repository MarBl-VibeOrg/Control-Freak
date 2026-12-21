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
# Each invocation packages a private snapshot and only exports validated artifacts.
$stage = Join-Path $PSScriptRoot ('bin\stage-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage -ErrorAction Stop | Out-Null
$payload = Join-Path $stage 'Control Freak.exe'
Copy-Item -LiteralPath $exe -Destination $payload
$setupName = "Control-Freak-Setup-$shortVersion.exe"
$stagedSetup = Join-Path $stage $setupName
try {
    & $Compiler /Qp "/DPayload=$payload" "/O$stage" (Join-Path $PSScriptRoot 'ControlFreak.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
    foreach ($file in @($payload, $stagedSetup)) {
        if (!(Test-Path -LiteralPath $file -PathType Leaf) -or [version](Get-Item -LiteralPath $file).VersionInfo.FileVersion -ne $version) {
            throw 'Missing or mismatched build output in fresh staging directory.'
        }
    }
    $setup = Join-Path $PSScriptRoot "bin\$setupName"
    $portable = Join-Path $PSScriptRoot "bin\Control-Freak-$shortVersion.exe"
    Copy-Item -LiteralPath $payload -Destination $portable -Force
    Copy-Item -LiteralPath $stagedSetup -Destination $setup -Force
    Get-FileHash -Algorithm SHA256 -LiteralPath $portable,$setup
} finally {
    foreach ($file in @($payload, $stagedSetup)) {
        if (Test-Path -LiteralPath $file -PathType Leaf) { Remove-Item -LiteralPath $file -Force }
    }
    if (!(Get-ChildItem -LiteralPath $stage -Force)) { Remove-Item -LiteralPath $stage }
}
