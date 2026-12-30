# Release history

## [1.3.4](https://github.com/Toovim986/LazyPapy/releases/tag/v1.3.4)

### Added

- When LazyPapy cannot insert a phrase, it now copies the text to the Windows clipboard. Click the intended field and press **Ctrl+V**.
- The new setting is **on by default**, including after an upgrade. Turn it off in Settings to preserve the previous clipboard contents. LazyPapy remembers your choice.
- The tray notification confirms a successful copy. If the clipboard is busy, the phrase stays available in LazyPapy.

Successful insertion, cancellation and drafts awaiting review leave the clipboard unchanged.

## [1.3.3](https://github.com/Toovim986/LazyPapy/releases/tag/v1.3.3)

### Fixed

- Switch chats, fields or windows during dictation. LazyPapy now uses the field focused when you stop recording, even if you started without a cursor.
- Switching windows while the microphone connects no longer cancels the recording.
- LazyPapy checks the focused editor again before typing. If it detects a different field or cannot identify a writable one, the phrase stays in LazyPapy for copying.
- Reviewed Church Slavonic drafts now return to the field selected at the end of recording.

## [1.3.2](https://github.com/Toovim986/LazyPapy/releases/tag/v1.3.2)

- Fixed a reset when starting dictation with a hotkey after switching modes in the compact recorder.
- The compact recorder and main window now share the same saved mode, including across restarts.

## [1.3.1](https://github.com/Toovim986/LazyPapy/releases/tag/v1.3.1)

- Find local GGUF language models outside default folders on fixed drives.
- Show results during the search and recheck saved paths on later launches.
- Use **Обновить список моделей** to refresh the index from the model menu.

## [1.3.0](https://github.com/Toovim986/LazyPapy/releases/tag/v1.3.0)

- Dictate English, Russian and mixed speech into a focused Windows text field with F8 or a custom shortcut.
- Preview a phrase from the compact recorder and recover it from the notification when insertion fails.
- Use offline Russian punctuation, dictionary replacements, optional editing and translation.
- Discover local models, compare memory estimates and optionally download a verified Qwen3 4B GGUF.
- Customize the avatar, microphone, recording shortcut, motion and playback behavior.

The interface is in Russian. Church Slavonic translation is experimental. The Windows installer is unsigned.
