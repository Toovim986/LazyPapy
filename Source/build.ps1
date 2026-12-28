$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:lazypapy.ico /resource:lazypapy.ico,LazyPapy.ico /resource:lazypapy-384.png,LazyPapy.Brand /unsafe /optimize /platform:x64 /r:netstandard.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:..\NAudio.Asio.dll /r:..\NAudio.Core.dll /out:..\LazyPapyCore.exe *.cs
if ($LASTEXITCODE) {throw "Build failed"}
Copy-Item engine.py ..\engine.py


Copy-Item discover.py ..\discover.py

