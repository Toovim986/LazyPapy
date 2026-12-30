# Run on an interactive Windows desktop. Activate test A if needed.
param([Parameter(Mandatory=$true)][string]$Stage)
$ErrorActionPreference='Stop'
$Stage=(Resolve-Path -LiteralPath $Stage).Path
Push-Location (Split-Path $PSScriptRoot)
try {
    $framework="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $out=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('LazyPapyFocus-'+[guid]::NewGuid()))
    $sources=Get-ChildItem -Path 'Source\*.cs' -Exclude 'Mic.cs','Voice.cs' | ForEach-Object {$_.FullName}
    $exe=Join-Path $out.FullName 'FocusTest.exe'
    $refs=@("/lib:$framework\WPF",'/r:UIAutomationClient.dll','/r:UIAutomationTypes.dll','/r:WindowsBase.dll',
        '/r:System.Security.dll','/r:System.Web.Extensions.dll','/r:netstandard.dll',"/r:$Stage\NAudio.Asio.dll","/r:$Stage\NAudio.Core.dll",
        '/resource:Source\lazypapy.ico,LazyPapy.ico','/resource:Source\lazypapy-384.png,LazyPapy.Brand')
    & "$framework\csc.exe" /nologo /codepage:65001 /unsafe /optimize /platform:x64 /main:FocusTest "/out:$exe" @refs $sources tests\Focus.cs
    if ($LASTEXITCODE) {throw 'Test build failed'}
    Copy-Item -LiteralPath "$Stage\NAudio.Asio.dll","$Stage\NAudio.Core.dll","$Stage\Microsoft.Win32.Registry.dll" -Destination $out.FullName
    & $exe $Stage
    if ($LASTEXITCODE) {throw 'Focus test failed'}
} finally {
    Pop-Location
}
