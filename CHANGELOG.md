# Changelog

Versions follow [Semantic Versioning](https://semver.org).

## 2.0.4, December 2026

- AIZEN starts its core sooner when it isn't already running and connects as soon as the core is ready.
- The eye appears sooner. AIZEN now compiles all 24 graphics shaders during the build, keeping the startup animation and its timing unchanged.
- Neon lines, Hologram and Night glow render faster when you change your wallpaper style. The blur and edge detection use SIMD where available and reuse temporary memory.

## 2.0.3, December 2026

- `THIRD-PARTY-NOTICES.txt`, shipped with every install: the full licence and notices of each open-source library, model and typeface inside AIZEN. `scripts/notices.py` rebuilds it.

## 2.0.2, December 2026

- Shortcuts show the new logo: they now take it from AIZEN's own logo file (`assets\aizen.ico`), and after installing or updating Windows is told the icons changed. Windows had kept the old logo for the program itself.

## 2.0.1, December 2026

- Voice through a laptop's speakers no longer gets stuck or stops. With no echo cancelling, Gemini heard AIZEN's own answer, took it for you interrupting, cut the answer off and then answered AIZEN's own words. Now Gemini hears silence while AIZEN talks through speakers; you interrupt with "stop", or by talking in a pause.
- AIZEN no longer obeys its own voice: "that's all", "stop listening" or "background" said by AIZEN itself is ignored, as "stop" already was. "Stop listening" heard from its own voice had closed the microphone until Ctrl+Alt+V.
- Result pictures are decoded and shrunk away from the drawing thread, so opening a result doesn't freeze the screen on a slow processor.
- The installer downloads the eye wallpaper from Google Drive, checks its SHA-256 fingerprint, and sets it: AIZEN and EREN sit on its eyes from the first start. Only where the eyes are, the link and the fingerprint are built in (`assets/wallpaper.json`, kept out of git; `assets/wallpaper.example.json` is the template). Installing with `/N` leaves the desktop alone.
- Settings, Looks, Eye wallpaper: Original, or redrawn in light on this PC as Neon lines, Hologram or Night glow (a second or two at 4K), with AIZEN and EREN still on the eyes; Off puts back the wallpaper you had before, which the installer keeps.
- A new logo: a blue A with an eye in it, and a violet arc for EREN.

## 2.0.0, December 2026

- Always listening for its name: from the moment Windows starts, the small eye waits for "Aizen" (or "Jarvis") on this PC. Nothing leaves the PC until the name is heard. It answers "Yes?" in about half a second, from a clip kept on the PC, while Gemini connects behind it.
- The name is heard more reliably, Indian English included: in a bench of eight Windows voices, 47 of 48 calls woke it, and 385 seconds of ordinary talk woke it never.
- Conversations stay open without the name and close after two minutes of silence (Settings, Voice, "Keep the conversation open"). A call followed by nothing closes after 20 seconds.
- Spoken orders, heard on this PC with no internet: "stop" while AIZEN is talking, "go to sleep" or "that's all", "stay in background", "stop listening" (the microphone stays closed until Ctrl+Alt+V). An order counts only when it ends what you said, so "put the background music lower" is left alone. The Hindi and Hinglish ones still work.
- Smooth speech: answers are collected for 1.2 seconds before AIZEN starts talking, and a slow connection makes it keep more in hand next time, up to what you allow (Settings, Voice, "Smooth speech"). Where it must still wait, the pause falls between words. In a simulation of a bursty connection, breaks went from about two per answer to one in fifty answers.
- Starts small: every start shows only the small eye in the corner, with AIZEN and EREN running on the eyes of the wallpaper whenever the desktop is in view. The cockpit opens only on Ctrl+Alt+H or a click on the small eye.
- Keeps out of your way: over an app only the small eye is drawn, with what is being said beside it. The eyes on the wallpaper and anything AIZEN was showing wait for the desktop; a question that needs your yes still shows.
- "Stop" ends the conversation: the next question needs the name again.
- A new result screen, in three styles (Settings, Appearance, "How results are shown"): Cinema Reel, the default, puts each chapter on a picture card in a row that turns, with the screen taking the picture's colour; Dot-Matrix Wall sets every fact on a tilted wall of numbered tiles drawn in light dots; Case File opens a dossier with photographs and an index card per chapter. What AIZEN is reading is lit and its pointer follows it.
- Asking to be shown opens the result screen, by voice or typed: "tell me about SpaceX and show the result", "show me details about the Taj Mahal", "SpaceX ke baare mein dikhao". A plain question ("who was Gandhi") is still answered by voice. A result asked for while an app is in front shows over it.
- Without echo cancelling, AIZEN's own voice through the speakers could sound like "stop" to the listener on this PC and cut an answer off. While Gemini is connected, its transcript of your words now decides whether you said "stop".
- Over speakers with no echo cancelling, a spoken tour of a result is told to the end. Gemini used to take AIZEN's own voice for you interrupting and stopped after a section or two. End a tour early by closing the window or choosing a section. If Gemini skips a section or never says it has finished one, the tour asks again, reads the section with AIZEN's own voice if Gemini stays silent, and goes on to the next. The listener on this PC no longer takes the echo in the pause between two sentences for you starting to talk, and its spoken orders wait until the tour is over. Every stop of a tour is logged with what stopped it.
- A window in front that nobody can see or use (no title, tiny, off screen, see-through) no longer counts as an open app, so the wallpaper eyes stay on the desktop. The overlay's log now names the window it saw.
- A damaged conversation record can no longer stop an answer or its result from appearing; the problem is written to the log instead, and the start-up log says if the database fails its own check.
- The cockpit wears the look you chose for results, and changes the moment you pick another in Settings. Cinema Reel: numbered cards turned toward the eyes, the time as a subtitle with glass facts, a chapter bar of controls. Dot-Matrix Wall: numbered tiles leaning back, the clock and each panel's main value in points of light, a row of tiles. Case File: the left panels as papers in a folder, the right ones as index cards, the time over a date tag, and pill buttons around a glowing "Talk to AIZEN". The eyes are unchanged.
- Sign in like any other app. Settings, Connections has one "Sign in with Google" button for Gmail, Calendar, Drive, Sheets and YouTube, and one "Sign in with GitHub" button that shows a short code to enter on github.com. It uses the sign-in IDs this copy ships in assets\signin.json; your own Google client or GitHub token still works, under Advanced.
- Update in one click. Settings, About finds the newest release on GitHub, downloads its installer, checks it against the release's SHA256.txt and installs it; AIZEN closes and opens again by itself. Once a day AIZEN also says when a new version is out (Settings, About turns that off). An eye wallpaper already installed is always kept, even by a public installer.
- Frosted glass everywhere. In all three looks, the side panels, the dock, the panel chooser, every window, the typing box and the captions are frosted glass that blurs the desktop's own picture behind it, with a soft shine from the top-left and a bright top edge; over an app they are a see-through tint. The side panels stand straight instead of leaning toward the eyes.
- The Settings window wears the chosen look too: Windows' acrylic glass behind it, numbered badges for Cinema Reel, numbered tiles for Dot-Matrix Wall and folder tabs with numbered rows for Case File, and every choice as a glass pill. The look settings have their own page, Looks.
- EREN mode switches when you ask for it even if Gemini's written version of your words loses the name: Gemini now has its own switch for it, and more mishearings of "EREN" are understood.
- Where the words go: while a result is on screen, what you and AIZEN say stands beside the small eye in the corner; a spoken answer with nothing to show still rises in the centre eye.
- The two eyes on the wallpaper are found also when the picture was set from another app, such as Photos.

## 1.1.0, December 2026

- Glass side panels: rounded, frosted cards. Pick six of 19 (system status, cores, storage, today, voice, accounts, greeting, weather, markets, crypto, headlines, network, battery, now playing, focus timer, tasks, this week, coming up, shortcuts) from the grid button on the rail at the left. The choice is kept in `panels.json` in the data folder.
- Weather, markets, crypto and headlines come from Open-Meteo, Yahoo Finance's public charts, CoinGecko and any RSS feed, with no key. Set the city, symbols, coins and feed in Settings under "Side panels".
- The panels are sized to the screen, from a small laptop to 4K, and keep clear of the eyes where there is room.
- The wallpaper eyes: a crystal iris recoloured from the picture's own, rays, data rings, a notched frame with small instruments, and a readout for each identity.
- The wallpaper eyes stay centred on the pupils on any screen size and with any of Windows' wallpaper fits; each pupil is found in the picture itself when AIZEN starts.

## 1.0.0, December 2026

AIZEN, its own project.

- New name everywhere: programs, folders, installer, data folder `%LOCALAPPDATA%\AizenAssistant` (your ITACHI data moves over on first start) and the wake word "Aizen".
- Two identities: AIZEN in blue and EREN in violet. One eye at a time in the centre, the same size; say "EREN mode on" to switch.
- A new original eye with breathing, listening, thinking, speaking and off states, ripples and drifting points; reduced motion is respected.
- Eye wallpaper: with your own picture, AIZEN and EREN live in its two eyes while the cockpit is open.
- Release script for the installer, zip, tar.gz and checksums.

## 0.9.0, December 2026 (as ITACHI)

First public version.

- Talk or type in English, Hindi and Hinglish, with an optional wake word.
- Day planning, reminders, memory, research with sources, and visual explanations.
- Opens apps and files, controls media, and presses buttons in other windows, under a permission system with a full record and an emergency stop.
- Choice of AI: Gemini, OpenAI, Anthropic, OpenRouter, Groq, any OpenAI-format server, or an offline model.
- Offline voice, hearing and AI models, downloaded inside the app and checked before use.
- Installer for Windows 11 and Windows 10 (version 2004 or newer). Not yet tested on a real Windows 10 PC.
- An original eye design as an alternative to the default one.
