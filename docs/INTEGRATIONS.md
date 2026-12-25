# Connecting accounts

Nothing is connected until you do it. Each item below needs something only you can do. Open Settings by typing "settings" into AIZEN.

Commands below use `<AIZEN>` for the folder AIZEN is in. For an installed copy that is `%LOCALAPPDATA%\Programs\AIZEN`, with its programs in `app`; for a copy built from source it is the project folder, with its programs in `dist\app`.

## An online AI

Settings, AI. Choose a service, press "Get a key", paste the key and press Enter. AIZEN checks it and suggests a model. OpenAI and Anthropic charge your account by use, and AIZEN can't see the amount; set a limit on their site. Settings, AI also has a daily limit on the number of requests.

## Gemini, for the natural voice (about 2 minutes)

1. Go to https://aistudio.google.com/apikey and create a key in a project **without billing**. That is what keeps it free.
2. In Settings, AI (or on the Start page), paste it next to Gemini.

On the free plan Google may use what you say to improve its products. If you don't want that, leave the key out; AIZEN then uses the voice on this PC.

## Google: Gmail, Calendar, Drive, Sheets, YouTube (one click)

1. Settings, Connections, **Sign in with Google**. Your browser opens Google's own page.
2. Pick your account. Google may say "Google hasn't verified this app" until the app has been through Google's review: press **Advanced**, then **Go to AIZEN**.
3. Tick what AIZEN may use and press **Continue**. The tab says "AIZEN is connected" and Settings shows the account.

Your password is typed only on Google's page; AIZEN keeps a sign-in token, encrypted for your Windows account. Sign out in the same place.

| Account | AIZEN may | AIZEN can't |
|---|---|---|
| Gmail | read mail, recognise sponsorships and deadlines; write drafts if you turn that on | send, delete, or change mail |
| Calendar | read events and plan around them | change events |
| Drive | find files by name | read the contents |
| Sheets | keep one sponsorship sheet that it created; off until you turn it on | see your other sheets |
| YouTube | read your channel's public figures and uploads | upload, edit or comment |

A copy you build yourself has no sign-in IDs until you add your own: see [SIGN-IN-SETUP.md](SIGN-IN-SETUP.md). You can also use your own Google client in Settings, Connections, Advanced.

## GitHub (one click)

1. Settings, Connections, **Sign in with GitHub**. AIZEN shows a short code, copies it, and opens github.com/login/device.
2. Paste the code, press **Continue**, then **Authorize**. Settings shows "Signed in as …" by itself.

AIZEN only reads: issues and pull requests assigned to you. Prefer a token? Settings, Connections, Advanced takes a fine-grained personal access token.

## Your phone (about 15 minutes, once)

You need a free Cloudflare account and [Node.js](https://nodejs.org). In a terminal:

```powershell
cd <AIZEN>\cloud
npx wrangler login
npx wrangler d1 create aizen
```

Copy the `database_id` it prints into `<AIZEN>\cloud\wrangler.toml`, then:

```powershell
npx wrangler d1 execute aizen --remote --file schema.sql
npx wrangler deploy
```

Put the address it prints into Settings, Connections, Phone. AIZEN shows two values and a QR code:

```powershell
npx wrangler secret put PC_HASH
npx wrangler secret put PHONE_HASH
```

Scan the code with the phone's camera, then use "Add to Home screen". The code is the key, so don't show it on stream.

## Other AI assistants

| Service | Bringing earlier conversations in | While you chat |
|---|---|---|
| ChatGPT | Settings, Data controls, Export. Then `aizen-cli import <file>` | not possible |
| Claude | Settings, Privacy, Export. Same import | through MCP, see below |
| Gemini | Google Takeout, My Activity, Gemini Apps, JSON | not possible |
| Any of them | the "Save to AIZEN" browser button, one page at a time | no |

**MCP** lets Claude Desktop or Claude Code read your plan and memory and add tasks. Turn on "Let them use AIZEN" in Settings, Connections, then:

```powershell
claude mcp add aizen -- <AIZEN>\app\aizen-cli.exe mcp
```

**Browser button (prototype):** in Chrome open `chrome://extensions`, turn on Developer mode, Load unpacked, choose `<AIZEN>\extension`. It saves the page you're on to Downloads\AIZEN, only when you press it. Tested on imitation pages, not yet on the real sites.

## Not available

- **vidIQ**: no sign-in exists that AIZEN could use. Shown as "Not available".
- **YouTube Studio**: private analytics (revenue, retention) aren't read. Shown as "Limited".
- **Instagram, WhatsApp, Discord, Notion**: not built.
