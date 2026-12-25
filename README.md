<div align="center">

![AIZEN: your own AI assistant for Windows](docs/images/banner.jpg)

[![Latest release](https://img.shields.io/github/v/release/bishal7448/AIZEN?label=release&color=57ADED)](https://github.com/bishal7448/AIZEN/releases/latest) [![Licence: MIT](https://img.shields.io/badge/licence-MIT-blue)](LICENSE) ![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)

**[Download AIZEN for Windows](https://github.com/bishal7448/AIZEN/releases/latest)** · [What it does](#what-it-does) · [Install](#install) · [Wallpaper](#lives-on-your-wallpaper) · [Use it](#use-it) · [Privacy](#privacy) · [Build it](#build-it-yourself)

</div>

AIZEN is a personal AI assistant for Windows that you talk to or type to. It plans your day, remembers what you tell it, explains things with pictures, finds and opens files and apps, and can press buttons for you. All of it shows in a frosted-glass cockpit over your desktop, with an eye at its centre: AIZEN in blue, and EREN in violet when it thinks hard.

It is free and open source. You bring your own AI: an online service with your own key, or a model that runs on your graphics card.

![The AIZEN cockpit over its eye wallpaper, with AIZEN and EREN in the eyes and demo data in the panels](docs/images/cockpit-wallpaper.jpg)

## What it does

- **Talk or type**, in English, Hindi or Hinglish. Say "Aizen" at any time and it answers "Yes?"; nothing leaves the PC until it hears its name.
- **Plans your day** around your deadlines and calendar, and reminds you.
- **Researches and explains** with sources, pictures and a guided spoken tour.
- **Works your PC**: opens apps and files, controls media, and presses buttons in other windows when you ask.
- **Asks first** before anything that can't be undone, keeps a record of every action, and has an emergency stop.
- **Your choice of AI**: Gemini, ChatGPT, Claude, OpenRouter, Groq, any server that speaks the OpenAI format, or a model on your own graphics card.
- **Lives on your wallpaper**: the installer sets an eye wallpaper, and AIZEN and EREN sit exactly on its eyes.
- **Signs in with one click** to Google (Gmail, Calendar, Drive, Sheets, YouTube) and GitHub, and **updates itself** from Settings.

## Lives on your wallpaper

The installer downloads AIZEN's eye wallpaper and sets it on your desktop. AIZEN lives in one eye and EREN in the other, drawn exactly on the pupils: the iris takes their colour, with turning rings, ticks and a readout beside each. When EREN thinks deeply, its eye lights up.

| AIZEN and EREN in the eyes | EREN thinking it through |
|---|---|
| ![AIZEN and EREN on the eye wallpaper](docs/images/wallpaper-eyes.jpg) | ![EREN thinking, on the eye wallpaper](docs/images/wallpaper-eren.jpg) |

**Settings, Looks, Eye wallpaper** changes it at any time. Neon lines, Hologram and Night glow redraw the picture in light, here on your PC in a second or two, and AIZEN and EREN stay on its eyes. Off puts back the wallpaper you had before installing.

| Neon lines | Hologram | Night glow |
|---|---|---|
| ![Neon lines](docs/images/look-neon.jpg) | ![Hologram](docs/images/look-hologram.jpg) | ![Night glow](docs/images/look-night.jpg) |

## One look, three styles

The cockpit, the side panels, the results and every window, Settings included, wear the look you choose. Each is frosted glass that blurs your wallpaper behind it.

| Cinema Reel | Dot-Matrix Wall | Case File |
|---|---|---|
| ![Cinema Reel](docs/images/cockpit-reel.jpg) | ![Dot-Matrix Wall](docs/images/cockpit-wall.jpg) | ![Case File](docs/images/cockpit-file.jpg) |

Pick six side panels out of 19: system status, processor cores, storage, today, voice, accounts, greeting, weather, markets, crypto, headlines, network, battery, now playing, a focus timer, tasks, this week, coming up and shortcuts. They size themselves to your screen, from a small laptop to 4K.

![Choosing the side panels](docs/images/panel-chooser.jpg)

### Two eyes: AIZEN and EREN

AIZEN is blue, calm and slow. EREN is violet, sharper and quicker, and takes over for long reasoning, or when you say "EREN mode on". Only one is shown at a time, in the same place and at the same size. Every eye design here is original.

![EREN thinking it through](docs/images/eren.jpg)

### Settings

| Connections: one-click sign-in | Looks: choose the style |
|---|---|
| ![Settings, Connections](docs/images/settings-connections.jpg) | ![Settings, Looks](docs/images/settings-looks.jpg) |
| **First steps, in Dot-Matrix Wall** | **Connections, in Case File** |
| ![Settings, Start](docs/images/settings-start.jpg) | ![Settings in Case File](docs/images/settings-file.jpg) |

## Install

1. Download `AIZEN-Setup-<version>.exe` from the [latest release](https://github.com/bishal7448/AIZEN/releases/latest) and run it. It needs 64-bit Windows 11, or Windows 10 version 2004 or newer, about 300 MB, and no administrator rights.
2. Windows may say **"Windows protected your PC"**, because the installer isn't signed with a paid certificate. Compare the file's SHA-256 with the one in `SHA256.txt` on the same page, then choose *More info*, *Run anyway*. If they differ, don't run it.

   ```powershell
   Get-FileHash .\AIZEN-Setup-2.0.2.exe
   ```
3. AIZEN opens, and its first page asks for an AI key.

**Updating:** Settings, About, **Update now**. AIZEN downloads the newest release from this page, checks it against `SHA256.txt`, installs it and reopens. Your memory, keys, settings and wallpaper are kept. AIZEN also checks once a day and tells you when there is a new version; it never updates without you pressing the button.

**Removing:** Windows Settings, Apps, AIZEN. Your data is kept unless you tick the box.

## Give it an AI

You need one of these. All are set under **Settings, AI**; type `settings` to AIZEN to open it.

| Service | Where to get a key | Cost |
|---|---|---|
| Google Gemini | https://aistudio.google.com/apikey | has a free tier; also gives AIZEN its natural voice |
| OpenAI (ChatGPT) | https://platform.openai.com/api-keys | paid by use |
| Anthropic (Claude) | https://platform.claude.com/settings/keys | paid by use |
| OpenRouter | https://openrouter.ai/settings/keys | some models are free |
| Groq | https://console.groq.com/keys | has a free tier |
| Another address | anything that speaks the OpenAI format, such as Ollama or LM Studio | your own |

Paste the key and press Enter. AIZEN checks it, picks a model, and lets you choose another. Keys are encrypted for your Windows account and are sent only to the service they belong to. **Never show a key in a video or a screenshot, and never put one in the source code.**

Without the internet: **Settings, Offline** downloads a voice, speech recognition and an AI model. The last two need an NVIDIA card and the free [Microsoft Visual C++ runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe); that page tells you if yours is missing.

## Connect your accounts

Open **Settings, Connections**:

- **Sign in with Google**: your browser opens Google's page. Until the app has been through Google's review, Google shows "Google hasn't verified this app"; press **Advanced**, then **Go to AIZEN**. AIZEN reads Gmail, Calendar, Drive file names and YouTube figures. It can write Gmail drafts if you allow it, and it can't send mail.
- **Sign in with GitHub**: AIZEN copies a short code and opens github.com. Paste it and press **Authorize**. AIZEN reads the issues and pull requests assigned to you.
- **Phone**: talk to AIZEN from your phone through a free Cloudflare node of your own.

Your passwords are typed only on Google's and GitHub's own pages. Details are in [docs/INTEGRATIONS.md](docs/INTEGRATIONS.md).

## Use it

| Press | To |
|---|---|
| say "Aizen" | talk, at any time: it answers "Yes?" and listens until two minutes of silence |
| `Ctrl+Alt+V` | talk; press again to stop |
| `Ctrl+Alt+Space` | type (`Ctrl+Alt+I` if another program uses that) |
| `Ctrl+Alt+H` | open or close the cockpit |
| `Ctrl+Alt+X` | dismiss everything and stop speaking |
| `Ctrl+Alt+Y` / `N` | yes or no when it asks for permission |
| `Ctrl+Alt+End` | emergency stop, until you type `resume` |

While it talks or listens you can say "stop" (it goes quiet and listens), "go to sleep" or "that's all" (back to waiting for its name), "stay in background" (the cockpit goes, the listening stays) and "stop listening" (the microphone closes until `Ctrl+Alt+V`). These are heard on your PC, without the internet.

The cockpit appears only over the desktop: when an app is in front, AIZEN keeps to the small eye in the corner.

Things to try: "what's my plan today", "add a task: edit the video by Friday", "explain black holes visually", "open Notepad", "find my invoice", "remember that I film on Sundays".

### Use a picture of your own

Put it in a folder called `wallpaper` with a `wallpaper.json` beside it, either in AIZEN's data folder (`%LOCALAPPDATA%\AizenAssistant\data\wallpaper`) or next to the `app` folder of an installed copy:

```json
{
  "image": "my-picture.jpg",
  "width": 3840, "height": 2160,
  "eyes": [
    { "name": "AIZEN", "x": 1275, "y": 1212, "r": 182, "pupil": 0.23 },
    { "name": "EREN",  "x": 2914, "y": 822,  "r": 173, "pupil": 0.24 }
  ]
}
```

`x` and `y` are the centre of each pupil and `r` a radius that takes in the whole iris, in the picture's own pixels; `pupil` is the pupil's radius as a share of `r`. They needn't be exact: AIZEN finds each pupil in the picture itself. Set the same picture as your desktop wallpaper with any fit, and AIZEN places the eyes the way Windows places the picture, on any screen size.

To have your own installers download a picture, fill in `assets/wallpaper.json` from [`assets/wallpaper.example.json`](assets/wallpaper.example.json): add the eyes, a download link (a Google Drive sharing link works) and the picture's SHA-256 (`Get-FileHash picture.jpg`). The picture itself never goes into git.

## Privacy

Your memory, tasks and keys stay on your PC, in `%LOCALAPPDATA%\AizenAssistant`. What you ask goes to the AI service you chose. Mail, memory and earlier chats are kept from an online AI unless you allow it. The side panels for weather, markets, crypto and headlines ask Open-Meteo, Yahoo Finance, CoinGecko and your news feed directly, sending only a city name, the symbols and coin names you chose, and nothing about you; the other panels read this PC only. The update check asks GitHub for the newest release, and the installer downloads the eye wallpaper from Google Drive. There is no AIZEN account and no tracking. The full list is in [docs/SECURITY.md](docs/SECURITY.md).

## Build it yourself

You need Windows 10 or 11, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Git for Windows](https://git-scm.com/download/win). In Git Bash:

```bash
git clone https://github.com/bishal7448/AIZEN.git
cd AIZEN
bash scripts/get-models.sh small   # three small voice models, about 20 MB
./run.sh                           # builds and starts AIZEN
./test.sh                          # runs the tests
```

A copy built this way keeps its data in its own `data` folder.

One-click sign-in needs sign-in IDs, which are kept out of git. Without them, Settings shows "Not set up in this copy", and you can still use your own Google client or a GitHub token under Connections, Advanced. To ship your own IDs, follow [docs/SIGN-IN-SETUP.md](docs/SIGN-IN-SETUP.md): it fills in `assets/signin.json` from the template `assets/signin.example.json`.

### Make the release files

In PowerShell (Windows PowerShell 5.1 or PowerShell 7), from the project folder:

```powershell
./scripts/release.ps1
```

It writes to `dist\release`: the installer `AIZEN-Setup-<version>.exe`, the program without an installer as `AIZEN-<version>-win-x64.zip` and `.tar.gz`, the source code as `AIZEN-<version>-source.zip` and `.tar.gz` (taken from git, so only committed files), and `SHA256.txt` with the checksum of each. Upload all of them to a GitHub release: the Update button needs the installer and `SHA256.txt`. Nothing here uploads anything by itself.

How it is put together: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md). The look: [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md).

## Known limits

- Developed and tested on one Windows 11 PC. Windows 10 is supported by the code but hasn't been tested on a real one yet; reports are welcome.
- The frosted glass in Settings needs Windows 11 22H2 or newer; older versions show it plain.
- The offline AI and hearing need an NVIDIA card. AMD and Intel cards aren't supported for those.
- The small and medium offline models are offered but have had no real testing; the large one has.
- On a laptop's speakers with no echo cancelling, you interrupt AIZEN with "stop" or in a pause between its sentences; with headphones, or echo cancelling, you can simply talk over it.
- Pressing buttons in other apps works best in ordinary Windows apps and sometimes misses.
- FFmpeg is needed for cutting silence and making subtitles, and isn't included.

## Contributing

Bug reports, ideas and pull requests are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md). Report a security problem [privately](.github/SECURITY.md), not in an issue. Changes are listed in [CHANGELOG.md](CHANGELOG.md).

## Licence

The code is under the [MIT licence](LICENSE). The eye wallpaper is fan art, not made by this project, and isn't covered by that licence. Other people's work inside AIZEN keeps its own licence: the full texts are in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt), with a summary in [docs/THIRD_PARTY_LICENSES.md](docs/THIRD_PARTY_LICENSES.md) and [NOTICE.md](NOTICE.md).

## Credits

AIZEN is built with these open-source projects. Thank you to everyone who made them.

| Project | Licence | Used for |
|---|---|---|
| [ITACHI](https://github.com/techgptoffical/ITACHI) | MIT | the assistant this project builds on |
| [.NET runtime](https://github.com/dotnet/runtime) | MIT | everything |
| [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore) | MIT | memory and tasks |
| [SQLitePCLRaw](https://github.com/ericsink/SQLitePCL.raw) | Apache-2.0 | the database engine |
| [Vortice.Windows](https://github.com/amerkoleci/Vortice.Windows) | MIT | drawing and sound |
| [Vortice.Mathematics](https://github.com/amerkoleci/Vortice.Mathematics) | MIT | drawing |
| [SharpGen](https://github.com/SharpGenTools/SharpGenTools) | MIT | Vortice's bindings |
| [UIAutomation-Interop](https://github.com/FlaUI/UIAutomation-Interop) | MIT | reading and using other windows |
| [QRCoder](https://github.com/Shane32/QRCoder) | MIT | the phone pairing code |
| [sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx) | Apache-2.0 | offline voice, wake word |
| [ONNX Runtime](https://github.com/microsoft/onnxruntime) | MIT | running the voice models |
| [Silero VAD](https://github.com/snakers4/silero-vad) | MIT | noticing speech |
| [GTCRN](https://github.com/Xiaobin-Rong/gtcrn) | MIT | noise removal |
| [icefall (keyword model)](https://github.com/k2-fsa/icefall) | Apache-2.0 | hearing "Aizen" |
| [llama.cpp](https://github.com/ggml-org/llama.cpp) | MIT | the local AI model |
| [whisper.cpp](https://github.com/ggml-org/whisper.cpp) | MIT | offline speech recognition |
| [Gemma](https://github.com/google-deepmind/gemma) | Apache-2.0 | the local AI model |
| [Whisper](https://github.com/openai/whisper) | MIT | offline speech recognition |
| [Kokoro](https://github.com/hexgrad/kokoro) | Apache-2.0 | the offline voice |
| [Anek](https://github.com/EkType/Anek) | OFL-1.1 | all text |
| [Oxanium](https://github.com/sevmeyer/oxanium) | OFL-1.1 | headings |
| [FFmpeg](https://github.com/FFmpeg/FFmpeg) | LGPL/GPL | cutting silence and subtitles |
