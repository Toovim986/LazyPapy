# Building LazyPapy Core on Windows

The repository contains the Windows application, Python workers, native TinyASR source, setup recipe and artwork. The prebuilt third-party runtime and model data are distributed in the [Windows release](https://github.com/Toovim986/LazyPapy/releases/tag/v1.3.4). A GitHub source ZIP alone is insufficient to run dictation.

## Rebuild the desktop app

Use Windows x64, PowerShell and .NET Framework 4.8. Install the matching release and use a separate writable staging directory. The following commands assume the default install location and a PowerShell session in the repository root.

```powershell
$installed = Join-Path $env:LOCALAPPDATA 'Programs\LazyPapy Core'
$stage = Join-Path $env:TEMP ('LazyPapy-' + [guid]::NewGuid())
New-Item $stage -ItemType Directory | Out-Null
$assets = 'runtime','tinyasr.dll','en-ru-uk.tzf','tinypar.tpar','vad.onnx','NAudio.Core.dll','NAudio.Asio.dll','Microsoft.Win32.Registry.dll','LICENSE.txt','NAudio-LICENSE.txt','Silero-LICENSE.txt','Registry-LICENSE.txt','Registry-NOTICES.txt'
foreach ($name in $assets) {
    Copy-Item -LiteralPath (Join-Path $installed $name) -Destination $stage -Recurse
}
New-Item "$stage\packs" -ItemType Directory | Out-Null
foreach ($name in 'ru','llama') {
    Copy-Item -LiteralPath "$installed\packs\$name" -Destination "$stage\packs" -Recurse
}
Copy-Item Source "$stage\Source" -Recurse
Copy-Item Source\HELP.txt "$stage\README.txt"
Copy-Item Source\dictionary.example.txt "$stage\dictionary.txt"
Copy-Item THIRD_PARTY.md $stage
& "$stage\runtime\python.exe" -B tests\discovery.py
& "$stage\Source\build.ps1"
& "$stage\LazyPapyCore.exe"
```

Exit any running instance from the tray first. The desktop app uses a single-instance lock. Test discovery with the working directory set to the repository root.

## Test field switching

From the repository root, run `.\tests\Focus.ps1 -Stage $stage` on an interactive Windows desktop. Activate the **LazyPapy test A** window if needed, then let the test finish without switching apps. It uses a fixed phrase and two temporary windows to check insertion, cancellation and recovery. No microphone or recording is required.

## Native library and installer

See [Source/BUILD.txt](Source/BUILD.txt) for the Rust build. The checked-in TinyASR source uses the GNU Windows target. To make an installer from a clean staging tree, run Inno Setup 6.4.3 with English and Russian languages installed.

```powershell
ISCC.exe "/O$env:TEMP" "$stage\Source\setup.iss"
```

Keep personal dictionaries, recordings, local API configuration, downloaded GGUF files and credentials out of release builds. The setup script recursively packages its parent folder.
