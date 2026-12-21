$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $fx 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'The 64-bit .NET Framework C# compiler is required.' }
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path bin | Out-Null
    & $compiler /nologo /win32icon:ControlFreak.ico /platform:x64 /target:winexe '/out:bin\Control Freak.exe' /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\PresentationFramework.dll" /r:"$fx\WPF\WindowsBase.dll" /r:"$fx\System.Xaml.dll" ControlFreak.cs
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
} finally {
    Pop-Location
}
