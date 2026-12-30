# Using LazyPapy

## Find your way around

| Russian label | Meaning |
| --- | --- |
| Русский | Recognize Russian speech |
| Русский + English | Recognize Russian and English in the same session |
| Без ИИ | Choose a model, or use the two included modes |
| Настройки | Settings, opened with the gear |
| Микрофон | Microphone input |
| Словарь | Personal dictionary |
| Без точки в конце | Omit the final period |
| Модели и API | Advanced model and endpoint settings |
| Выйти полностью | Quit from the system tray |

## Teach LazyPapy a name

Open **Словарь** and enter one replacement per line, for example `лейзи папи=LazyPapy`. Save the file. Try the **Грамотно** mode. Verbatim mode skips dictionary replacements.

## Work with a recording

Drag a WAV file onto the main window. Use 16-bit PCM, mono or stereo, with a sample rate from 16 to 192 kHz. Choose the speech language and processing mode before importing. If a cloud model is selected for the mode, it receives the transcript.

## Troubleshooting

**F8 does nothing.** If the gear is visible, the app is running. Click the shortcut and press a different combination. Check that another app has not reserved it.

**No waveform.** Check the microphone selector and Windows microphone access for desktop apps. Confirm that another application has not taken exclusive control of the device.

**The phrase did not appear.** You can change chats or windows while speaking. Click an editable field before you stop and leave it focused until the text appears. If LazyPapy detects a change during processing, it keeps the phrase for you to copy. Click the notification to retrieve it. Some custom editors, protected controls and elevated apps may prevent insertion. Try a regular Notepad window to check.

**Only two modes appear.** This is expected until a model is connected. Open **Без ИИ**. For a model in a custom folder, use **Модели и API** and **Добавить папку**. For Ollama or LM Studio, start the local server. A recommendation is an estimate. Use **Проверить** for a test request.

**Download interrupted.** Reopen the model menu and choose **Продолжить**. Allow space for the 2.5 GB model and additional memory when running it. Pause and resume use the local partial download where supported by the host.

**No sound while talking.** The default setting mutes playback. Select **Без изменений** in the sound settings to keep normal playback.

[Back to the project](../README.md)
