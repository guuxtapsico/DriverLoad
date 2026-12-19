param([switch]$Test, [switch]$Inspect, [string]$ReleaseVersion = '1.3.0')
if ($ReleaseVersion -cnotmatch '\A(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\z' -or
    ($ReleaseVersion.Split('.') | Where-Object { [int]$_ -gt 65534 })) { throw 'Expected a stable version such as 1.3.0.' }
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path "$framework\csc.exe")) { $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$bin = New-Item -ItemType Directory -Force -Path 'bin'
Set-Content -LiteralPath 'bin\Version.cs' -Encoding ascii -Value ('[assembly: System.Reflection.AssemblyVersion("' + $ReleaseVersion + '.0")]')
$flags = @('/nologo','/optimize+','/platform:anycpu','/codepage:65001','/warnaserror+',
    '/resource:src\Main.xaml,Main.xaml','/r:System.Management.dll','/r:System.Web.Extensions.dll','/r:System.Xaml.dll','/r:Microsoft.CSharp.dll',
    "/r:$framework\WPF\PresentationFramework.dll","/r:$framework\WPF\PresentationCore.dll","/r:$framework\WPF\WindowsBase.dll")
& "$framework\csc.exe" @flags /target:winexe /out:bin\DriverLoad.exe bin\Version.cs src\*.cs
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
if ($Test -or $Inspect) {
    & "$framework\csc.exe" @flags /target:exe /main:DriverLoad.Tests /out:bin\Tests.exe bin\Version.cs src\*.cs tests\*.cs
    if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
    if ($Inspect) { & "$bin\Tests.exe" --inspect } else { & "$bin\Tests.exe" }
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
    $probe = New-Item -ItemType Directory -Path (Join-Path $bin.FullName ("restart-" + [Guid]::NewGuid().ToString('N')))
    & "$framework\csc.exe" @flags /target:exe /main:DriverLoad.RestartTest "/out:$probe\DriverLoad.exe" bin\Version.cs src\*.cs tests\RestartTest.cs
    if ($LASTEXITCODE -ne 0) { throw 'Restart test build failed.' }
    & "$probe\DriverLoad.exe" --test
    if ($LASTEXITCODE -ne 0) { throw 'Restart test failed.' }
}
Write-Output "OK: $bin\DriverLoad.exe"
