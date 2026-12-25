<div align="center">

# AIZEN

**A personal AI assistant for Windows that you talk to or type to, with two eyes: AIZEN and EREN**

[![Licence: MIT](https://img.shields.io/badge/licence-MIT-blue)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)

### Download the installer from this repository's Releases page

![The AIZEN cockpit, with demo data](docs/images/cockpit.jpg)

</div>

AIZEN plans your day, remembers what you tell it, explains things with pictures, finds and opens files and apps, can press buttons for you, and shows it all in a glass cockpit over your desktop.

AIZEN began as a fork of [ITACHI](https://github.com/techgptoffical/ITACHI), an MIT-licensed assistant, and has been renamed and reworked into its own project.

**Contents:** [What's new in AIZEN](#whats-new-in-aizen) · [What it does](#what-it-does) · [Install](#install) · [Give it an AI](#give-it-an-ai) · [Use it](#use-it) · [Privacy](#privacy) · [Build it yourself](#build-it-yourself) · [Make the release files](#make-the-release-files) · [Known limits](#known-limits) · [Contributing](#contributing) · [Licence](#licence)

It is free and open source. You bring your own AI: an online service with your own key, or a model that runs on your graphics card.

> This is an early version made by one person with the help of AI. Expect rough edges.

## What's new in AIZEN

- **Two identities.** AIZEN is blue (`#57ADED`, highlight `#96D7FF`, on deep navy `#04101E`), calm and slow. EREN is violet (`#A878F0`, highlight `#CDAFFF`), sharper and quicker, and takes over for long reasoning or when you say "EREN mode on". In the centre only one is shown at a time, at the same size and in the same place. The active name is shown everywhere.
- **A new eye**, drawn for this project: a void-black pupil with a white-blue rim light, radial fibres, a dashed ring, two or three turning arcs, 120 ticks with a longer one every tenth, four corner brackets, ripples when it wakes and a faint field of drifting points. Idle breathes about every 4 seconds, Listening tightens the rings and pulses with the microphone, Thinking spins the arcs 2.5 times as fast, Speaking pulses with the voice, and Off is grey and still. "Less motion" stops all turning and ripples.
- **Eyes on your own wallpaper.** Give AIZEN a picture with two eyes in it, and when the cockpit is open AIZEN lives in one eye and EREN in the other: the iris takes their colour and the rings, arcs, ticks, brackets and ripples are drawn around it. See [Eye wallpaper](#eye-wallpaper).
- **Glass side panels.** Rounded, frosted cards at both sides of the cockpit. Pick six of 19 with the grid button on the rail at the left: system status, processor cores, storage, today, voice, accounts, greeting, weather, markets, crypto, headlines, network, battery, now playing, a focus timer, tasks, this week, coming up and shortcuts. They are sized to your screen, from a small laptop to 4K.
- Every eye design here is original. No anime eye patterns are drawn.

| EREN thinking deeply |
|---|
| ![EREN thinking, with demo data](docs/images/deep-focus.jpg) |

### Eye wallpaper

No picture ships with AIZEN. To use your own, put it in a folder called `wallpaper` with a `wallpaper.json` beside it, either in AIZEN's data folder (`%LOCALAPPDATA%\AizenAssistant\data\wallpaper`) or next to the `app` folder of an installed copy:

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

`x` and `y` are the centre of each pupil and `r` a radius that takes in the whole iris, in the picture's own pixels; `pupil` is the pupil's radius as a share of `r`. They needn't be exact: when AIZEN starts it finds each pupil in the picture itself and centres the eye on it. Set the same picture as your desktop wallpaper with any fit; AIZEN places the eyes the way Windows places the picture, on any screen size. The eyes appear only while the cockpit is open (Ctrl+Alt+H) and only while the desktop shows that picture.

A personal installer can carry your picture and set it as the wallpaper for you: put the folder at `private/wallpaper` (git never sees it) and run `./scripts/package.ps1 -Personal`. Don't publish that installer: the picture is not yours to share unless you made it.

## What it does

- **Talk or type** in English, Hindi or Hinglish. It can answer to its name, or stay silent until you press a key.
- **Plans your day** around deadlines, and reminds you.
- **Researches and explains** with sources, pictures and a guided tour.
- **Works your PC**: opens apps and files, controls media, and presses buttons in other windows when you ask.
- **Asks first** before anything that can't be undone, keeps a record of every action, and has an emergency stop.
- **Your choice of AI**: Gemini, ChatGPT, Claude, OpenRouter, Groq, any server that speaks the OpenAI format, or a model on your own graphics card.

| Research with its sources |
|---|
| ![Research window, with demo data](docs/images/research.jpg) |

## Install

1. Download `AIZEN-Setup-1.1.0.exe` from this repository's Releases page and run it. It needs 64-bit Windows 11, or Windows 10 version 2004 or newer, about 300 MB, and no administrator rights.
2. Windows may say **"Windows protected your PC"**, because the installer isn't signed with a paid certificate. Compare the file's SHA-256 with the one in `SHA256.txt` on the same page, then choose *More info*, *Run anyway*. If they differ, don't run it.

   ```powershell
   Get-FileHash .\AIZEN-Setup-1.1.0.exe
   ```
3. AIZEN opens, and its first page asks for an AI key.

   ![The first page of the settings](docs/images/first-steps.jpg)

To remove it: Windows Settings, Apps, AIZEN. Your data is kept unless you tick the box.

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

Paste the key and press Enter. AIZEN checks it, picks a model, and you can choose another one. Keys are encrypted for your Windows account and are sent only to the service they belong to. **Never show a key in a video or a screenshot, and never put one in the source code.**

Without the internet: **Settings, Offline** downloads a voice, speech recognition and an AI model. The last two need an NVIDIA card and the free [Microsoft Visual C++ runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe); that page tells you if yours is missing.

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

Things to try: "what's my plan today", "add a task: edit the video by Friday", "explain black holes visually", "open Notepad", "find my invoice", "remember that I film on Sundays". English, Hindi and Hinglish work.

## Privacy

Your memory, tasks and keys stay on your PC, in `%LOCALAPPDATA%\AizenAssistant`. What you ask goes to the AI service you chose. Mail, memory and earlier chats are kept from an online AI unless you allow it. The side panels for weather, markets, crypto and headlines ask Open-Meteo, Yahoo Finance, CoinGecko and your news feed directly, sending only a city name, the symbols and coin names you chose, and nothing about you; the other panels read this PC only. There is no account and no tracking. The full list is in [docs/SECURITY.md](docs/SECURITY.md).

## Build it yourself

You need Windows 10 or 11, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Git for Windows](https://git-scm.com/download/win). In Git Bash:

```bash
git clone https://github.com/<your-name>/AIZEN.git
cd AIZEN
bash scripts/get-models.sh small   # three small voice models, about 20 MB
./run.sh                           # builds and starts AIZEN
./test.sh                          # runs the tests
```

A copy built this way keeps its data in its own `data` folder.

## Make the release files

In PowerShell (Windows PowerShell 5.1 or PowerShell 7), from the project folder:

```powershell
./scripts/release.ps1
```

It writes to `dist\release`: the installer `AIZEN-Setup-<version>.exe`, the program without an installer as `AIZEN-<version>-win-x64.zip` and `.tar.gz`, the source code as `AIZEN-<version>-source.zip` and `.tar.gz` (taken from git, so only committed files), and `SHA256.txt` with the checksum of each. Upload those files to a GitHub release. Nothing here uploads anything by itself.

How it is put together: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md). Connecting Google, GitHub or a phone: [docs/INTEGRATIONS.md](docs/INTEGRATIONS.md).

## Known limits

- Developed and tested on one Windows 11 PC. Windows 10 is supported by the code but has not been tested on a real one yet; reports are welcome.
- The offline AI and hearing need an NVIDIA card. AMD and Intel cards aren't supported for those.
- The small and medium offline models are offered but have had no real testing; the large one has.
- Pressing buttons in other apps works best in ordinary Windows apps and sometimes misses.
- FFmpeg is needed for cutting silence and making subtitles, and isn't included.

## Contributing

Bug reports, ideas and pull requests are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md). Report a security problem [privately](.github/SECURITY.md), not in an issue. Changes are listed in [CHANGELOG.md](CHANGELOG.md).

## Licence

The code is under the [MIT licence](LICENSE). Other people's work inside it is listed in [docs/THIRD_PARTY_LICENSES.md](docs/THIRD_PARTY_LICENSES.md). Read [NOTICE.md](NOTICE.md) for what the licence does and doesn't cover.
