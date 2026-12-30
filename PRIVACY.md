# How LazyPapy handles your data

## Recording and text

Recording starts when you use the shortcut or click record. TinyASR processes microphone audio in memory on your computer. The app can also read a WAV file you choose. It does not create an audio archive or keep a transcript history on disk by default.

The current transcript and the most recent phrase associated with a notification can remain in memory until replaced or the app exits. Closing the window sends the app to the tray. To end the session, choose **Выйти полностью** in the tray menu.

Choose the destination before you stop speaking. LazyPapy checks keyboard focus when you stop recording and again before it sends keystrokes. For custom editors it uses Windows UI Automation locally to check the identity and editability of the focused control. It does not request the text of the field. If a chat app reuses the same editor for multiple conversations, Windows may not report a change. Keep the intended chat open until your words appear.

The destination app may save what you dictate. If insertion fails, LazyPapy automatically copies the phrase to the Windows clipboard, replacing the previous contents. **This is on by default, including after an upgrade.** To disable it, open Settings and clear **Заменять содержимое буфера обмена, если вставка не удалась**. Your choice persists across restarts.

Windows clipboard history, device sync and other apps with clipboard access may retain copied text. This applies to both manual and automatic copying. Successful insertion, cancelled recordings and drafts awaiting review leave the clipboard unchanged.

## Connections

- The two built-in dictation modes work without an internet connection.
- Local discovery checks model folders, installed tools and loopback endpoints on ports 11434, 1234, 8080 and 1337, plus configured local endpoints. It requests model metadata without sending your transcript or API key. On first use, once a day while active and on manual refresh, LazyPapy also searches accessible folders on fixed local drives for GGUF files. It skips common system folders and reparse points. It reads model headers and stores matching file paths locally in `model-index.json` in the application folder. This index stays on your computer. Discovery does not load a model for inference.
- Downloading the optional model contacts Hugging Face and its file hosting infrastructure. The download starts only when requested.
- A local GGUF runs through a bundled llama.cpp server on the loopback interface. Other local servers are separate applications and may use remote services.
- Model-assisted actions send text and instructions to the selected model. If you enable a cloud API, that provider receives text and may bill your account. The model check uses a short test prompt. Review the provider’s retention policy before using it with private material.

## Local files

The default installation folder is `%LOCALAPPDATA%\Programs\LazyPapy Core`. The app stores preferences in `preferences.txt`, model settings and paths in `engine.json`, and your substitutions in `dictionary.txt`. Saved API tokens use Windows DPAPI for the current user. Avoid sharing these files. Choosing **Без ИИ** disables model-assisted modes but can leave saved connections in place.

Remove saved sources through **Модели и API**. Uninstalling removes the app’s settings files. The dictionary, downloaded models and partial downloads may remain. Review the installation directory before deleting any personal files.
