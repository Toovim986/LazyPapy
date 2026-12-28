# Contributing

Start with the [build guide](BUILDING.md). Please use English for issues and pull requests so more people can follow the discussion. Keep the existing Russian UI labels consistent unless a change specifically addresses localization.

For a bug report, include the Windows version, LazyPapy version, language, mode, steps and expected result. Use invented text and crop sensitive details from screenshots.

Before submitting a pull request, run `python -B tests/discovery.py` from the repository root. For UI changes, check 100% and 150% display scaling, tray restore and keyboard navigation. For dictation changes, test in Notepad with the built-in modes and confirm that cancelling leaves the field unchanged.

Never commit personal speech, API tokens, raw settings, model weights, installers or local build folders. Contributions are distributed under the project’s GPL-3.0-or-later license.
