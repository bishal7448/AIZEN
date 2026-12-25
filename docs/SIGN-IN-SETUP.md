# Making one-click sign-in work (for whoever publishes AIZEN)

Settings, Connections shows "Sign in with Google" and "Sign in with GitHub" once `assets/signin.json` holds the IDs below. They identify the app, not a person, and are made to ship inside desktop apps. Do this once.

## Google (about 8 minutes)

1. Open https://console.cloud.google.com/projectcreate, name the project `AIZEN`, press **Create**, and make sure it is selected at the top.
2. Open https://console.cloud.google.com/apis/library and enable each of these (search, open, **Enable**): **Gmail API**, **Google Calendar API**, **Google Drive API**, **Google Sheets API**, **YouTube Data API v3**.
3. Open https://console.cloud.google.com/auth/overview, press **Get started**:
   - App name `AIZEN`, your email as the support email, **Next**.
   - Audience **External**, **Next**. Contact email: yours. Agree, **Create**.
4. Open https://console.cloud.google.com/auth/audience and press **Publish app**, then **Confirm**. (In "Testing", Google signs everyone out every 7 days.)
5. Open https://console.cloud.google.com/auth/clients, press **Create client**:
   - Application type **Desktop app**, name `AIZEN desktop`, **Create**.
   - Copy the **Client ID** and the **Client secret**.
6. Copy `assets/signin.example.json` to `assets/signin.json` (kept out of git) and put them in under `google.client` and `google.secret`.

Until Google reviews the app, people see "Google hasn't verified this app". They press **Advanced**, then **Go to AIZEN (unsafe)**. At most 100 people can sign in. To lift that, apply for verification on the same Audience page. Gmail's read access is a restricted scope, so Google also asks for a security assessment.

## GitHub (about 2 minutes)

1. Open https://github.com/settings/applications/new.
2. Application name `AIZEN`. Homepage URL `https://github.com/bishal7448/AIZEN`. Authorization callback URL: the same address (device sign-in doesn't use it, but the form wants one).
3. Tick **Enable Device Flow**, press **Register application**.
4. Copy the **Client ID** (no secret is needed) into `assets/signin.json` under `github.client`.

## Then

Build and install as usual (`scripts/package.ps1`). The installer copies `assets/signin.json` next to the program, and the buttons appear.
