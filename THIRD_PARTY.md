# Credits and component licenses

LazyPapy Core is distributed under [GPL-3.0-or-later](https://www.gnu.org/licenses/gpl-3.0.html). The bundled components retain their own licenses. The installer includes the application source in **Source**, model files and runtime notices.

| Component | Purpose and attribution |
| --- | --- |
| [TinyASR](https://huggingface.co/TelegramMessenger/TinyASR) | On-device speech recognition. [Rust library by dkaraush](https://github.com/dkaraush/tinyasr/tree/70dc7786290e6481693242ab9f296b6e446576e1), GPL-3.0-or-later. Includes changes from [Movo v1.5.0](https://github.com/web-revizor/movo/tree/v1.5.0/vendor). See Source/Movo-notes.md and Source/tinyasr/LICENSE. |
| [YODAS v3](https://huggingface.co/datasets/espnet/yodas) | ESPnet, CC BY 3.0. Training data attribution. |
| [Silero VAD](https://github.com/snakers4/silero-vad) | Voice activity detection, MIT. See Silero-LICENSE.txt. |
| [RUPunct_small](https://huggingface.co/RUPunct/RUPunct_small) | Russian Punctuation Research. [INT8 ONNX conversion by ekhodzitsky](https://huggingface.co/ekhodzitsky/rupunct-small-onnx), MIT. Notice below. |
| [NAudio](https://github.com/naudio/NAudio) | Windows audio components, MIT. See NAudio-LICENSE.txt and the Microsoft.Win32.Registry license and notices. |
| [llama.cpp](https://github.com/ggml-org/llama.cpp) | Optional GGUF inference. See the licenses in packs/llama, including LLVM OpenMP. |
| [Python](https://www.python.org/), [NumPy](https://numpy.org/), [ONNX Runtime](https://onnxruntime.ai/), [Tokenizers](https://github.com/huggingface/tokenizers) | Bundled processing runtime. The corresponding license files are in the runtime directory. |
| [Qwen3 4B Instruct 2507](https://huggingface.co/unsloth/Qwen3-4B-Instruct-2507-GGUF) | Optional Q4_K_M download from Unsloth. The installer does not contain these weights. |

Motion and interface references include [Rubber Dock](https://designbookmark.com/motion/rubber-dock), [Dynamic Menu](https://designbookmark.com/motion/dynamic-menu), [Streaming Reply](https://designbookmark.com/motion/streaming-reply), [shared motion tokens](https://designbookmark.com/motion-src/shared/tokens.css) and [Bencho](https://bencho.dev/blocks). The Windows controls are implemented in C#.

## RUPunct_small / ekhodzitsky ONNX — MIT

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
