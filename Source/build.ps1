$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$framework="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$framework\csc.exe" /nologo /codepage:65001 /target:winexe /win32icon:lazypapy.ico /resource:lazypapy.ico,LazyPapy.ico /resource:lazypapy-384.png,LazyPapy.Brand /unsafe /optimize /platform:x64 /lib:"$framework\WPF" /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:netstandard.dll /r:..\NAudio.Asio.dll /r:..\NAudio.Core.dll /out:..\LazyPapyCore.exe *.cs
if ($LASTEXITCODE) {throw "Build failed"}
Copy-Item engine.py ..\engine.py
Copy-Item discover.py ..\discover.py
