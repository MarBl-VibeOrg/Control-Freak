$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $fx 'csc.exe'
$references = @(
    (Join-Path $fx 'WPF\PresentationCore.dll')
    (Join-Path $fx 'WPF\PresentationFramework.dll')
    (Join-Path $fx 'WPF\WindowsBase.dll')
    (Join-Path $fx 'System.Xaml.dll')
)
foreach ($file in @($compiler) + $references) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) {
        throw "Missing .NET Framework build file: $file. Check the Windows .NET Framework installation."
    }
}

Push-Location -LiteralPath $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path bin | Out-Null
    $options = @(
        '/nologo', '/codepage:65001', '/win32icon:ControlFreak.ico', '/resource:LICENSE,LICENSE'
        '/platform:x64', '/target:winexe', '/out:bin\Control Freak.exe'
    )
    foreach ($reference in $references) { $options += "/r:$reference" }
    & $compiler @options ControlFreak.cs
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
    Write-Output 'Built bin\Control Freak.exe'
} finally {
    Pop-Location
}
