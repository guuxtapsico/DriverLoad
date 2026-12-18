param([switch]$Test, [switch]$Inspect)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path "$framework\csc.exe")) { $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$bin = New-Item -ItemType Directory -Force -Path 'bin'
$flags = @('/nologo','/optimize+','/platform:anycpu','/codepage:65001','/warnaserror+',
    '/resource:src\Main.xaml,Main.xaml','/r:System.Management.dll','/r:System.Xaml.dll','/r:Microsoft.CSharp.dll',
    "/r:$framework\WPF\PresentationFramework.dll","/r:$framework\WPF\PresentationCore.dll","/r:$framework\WPF\WindowsBase.dll")
& "$framework\csc.exe" @flags /target:winexe /out:bin\DriverLoad.exe src\*.cs
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
if ($Test -or $Inspect) {
    & "$framework\csc.exe" @flags /target:exe /main:DriverLoad.Tests /out:bin\Tests.exe src\*.cs tests\*.cs
    if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
    if ($Inspect) { & "$bin\Tests.exe" --inspect } else { & "$bin\Tests.exe" }
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
}
Write-Output "OK: $bin\DriverLoad.exe"
