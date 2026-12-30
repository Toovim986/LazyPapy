<p align="center"><picture><source media="(prefers-color-scheme: light)" srcset="docs/logo.png"><img src="docs/logo-white.svg" width="82" height="82" alt="LazyPapy"></picture></p>

<h1 align="center">LazyPapy</h1>
<p align="center"><strong>Dictate into the Windows app you already use.</strong><br>
Press F8, say a sentence, and press F8 again. Your words appear at the cursor.</p>

<p align="center">
  <a href="https://github.com/Toovim986/LazyPapy/releases/latest/download/LazyPapy-Core-1.3.4-Setup-x64.exe"><strong>Download for Windows x64</strong></a> &nbsp; · &nbsp;
  <a href="https://toovim986.github.io/LazyPapy/LazyPapy.pdf"><strong>Quick guide (PDF, Russian)</strong></a> &nbsp; · &nbsp;
  <a href="https://github.com/Toovim986/LazyPapy/releases/tag/v1.3.4">Release notes &amp; checksum</a> &nbsp; · &nbsp;
  <a href="PRIVACY.md">Privacy</a> &nbsp; · &nbsp;
  <a href="BUILDING.md">Build from source</a>
</p>

<p align="center"><img src="docs/transcript.png" width="546" alt="Compact LazyPapy panel showing live English text, waveform, timer, mode and stop button"></p>

LazyPapy is a small, tray-based dictation app for **English, Russian and mixed Russian–English speech**. Speech recognition runs on your PC. You can dictate, use a personal dictionary and restore Russian punctuation offline, without an account or a separate language model.

The desktop interface is currently in Russian. The installer offers English and Russian. This guide pairs the on-screen labels with their English meanings.

## Your first sentence

1. Install [LazyPapy Core 1.3.4](https://github.com/Toovim986/LazyPapy/releases/download/v1.3.4/LazyPapy-Core-1.3.4-Setup-x64.exe) on Windows 10 (1809 or later) or Windows 11, x64, with .NET Framework 4.8. The installer is unsigned. [Verify the download](#verify-the-download) before running it.
2. Open the bottom-left menu, **Русский**, and choose **English** for English speech. For a mix of languages, choose **Русский + English**.
3. Click inside a blank document in Notepad. Tap **F8**, wait for the waveform, and say “Let’s move the meeting to Friday.”
4. Tap **F8** again to insert the text. You can also hold the shortcut while speaking and release it to finish. **Esc** cancels the recording.

**Switching chats?** You can change windows or click another field while speaking. LazyPapy uses the field focused when you stop. Keep the cursor there until the text appears.

**No cursor when you stopped?** LazyPapy copies the phrase to the Windows clipboard if it cannot insert it. Click a field and press **Ctrl+V**. This replaces the previous clipboard contents by default. To turn it off, open the gear and clear **Заменять содержимое буфера обмена, если вставка не удалась**. Successful insertion and cancellation leave the clipboard alone.

**Playback is muted during dictation by default.** To keep listening to other audio, open the gear, find **Звук при диктовке** and choose **Без изменений**. A third option lowers playback volume.

## Stay in the document

<p align="center"><img src="docs/compact.png" width="546" alt="Compact recorder with a speech meter and elapsed time"></p>

- Click the waveform to see the transcript while you speak. Click the mode name to change how the current phrase will be processed.
- The white stop button finishes recording. The small × on the recorder cancels it.
- If automatic copying is off or the clipboard is busy, click the notification to open the phrase and use the copy button in the speech bubble.
- Click the shortcut in the main window to assign a different key or combination. The 8BitDo Dual Super Button is also supported on compatible keyboard setups.
- Closing the main window keeps LazyPapy available in the system tray. Right-click the tray icon and choose **Выйти полностью** to quit.

## Choose what gets typed

| On screen | Mode | Result |
| --- | --- | --- |
| Дословно | Verbatim | Keeps the recognizer’s wording, including repetitions. |
| Грамотно | Punctuation | Applies dictionary substitutions and restores punctuation in Russian. |
| Редактор | Editor | Uses a model to revise grammar, repetitions and slips of speech. |
| English | Translate | Translates the finished transcript into English. |
| ЦСЯ | Church Slavonic | Creates an experimental draft in the Russian recension for review. |

Choose a mode in the compact recorder or main window. LazyPapy remembers your last selection for the next dictation, even after a restart.

The first two modes are included. The last three appear after you connect a compatible language model. **English** in the language picker means *listen in English*. **English** in the mode bar means *translate into English*.

<p align="center"><img src="docs/window.png" width="530" alt="LazyPapy main window with the Lamb avatar, two offline modes and shortcut selector"></p>

## Optional language models

Open **Без ИИ** (“No AI”) to see the local search. Models appear as they are found. **Рекомендуется** is a suggestion based on available hardware, model size and any manual checks in the current session. It does not change your selection.

- Open **Без ИИ** to watch the search. LazyPapy checks known locations first, then looks for GGUF language models on fixed local drives in the background. Results appear as they are found. Choose **Обновить список моделей** (Refresh model list) to search again after adding a model.
- Select a local GGUF, Ollama or LM Studio model. For other folders or endpoints, open the gear → **Модели и API**.
- If no compatible models are found, the menu offers [Qwen3 4B](https://huggingface.co/unsloth/Qwen3-4B-Instruct-2507-GGUF) as an optional **2.5 GB** download. Click the progress row to pause or continue. LazyPapy checks the file’s SHA-256 before connecting it.
- A configured cloud provider receives transcript text for model-assisted modes. Local servers can also relay requests. See [data flow and storage](PRIVACY.md).

## Verify the download

Download both the installer and **SHA256SUMS.txt** from the [same release](https://github.com/Toovim986/LazyPapy/releases/tag/v1.3.4). Run this in the download folder in PowerShell.

```powershell
Get-FileHash .\LazyPapy-Core-1.3.4-Setup-x64.exe -Algorithm SHA256
Get-Content .\SHA256SUMS.txt
```

The two hash values must match. A checksum checks the file contents. The installer has no publisher signature.

## Help and development

[User guide](docs/guide.md) · [Report a problem](https://github.com/Toovim986/LazyPapy/issues/new/choose) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md) · [Changelog](CHANGELOG.md)

LazyPapy is distributed under [GPL-3.0-or-later](LICENSE). See [third-party credits](THIRD_PARTY.md) for TinyASR, the speech and punctuation models, llama.cpp and the bundled runtime.
