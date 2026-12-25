"""Writes THIRD-PARTY-NOTICES.txt: the licence and notices of everything AIZEN ships that it didn't write.

Each text is fetched from the project's own repository with the GitHub CLI (`gh`), so it is the project's
exact wording. Run it again when a package is added or upgraded:  python scripts/notices.py
"""
import base64, datetime, json, os, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "THIRD-PARTY-NOTICES.txt")

# name, version, repository, licence, what AIZEN ships from it, extra notice files in the repository
PARTS = [
    (".NET runtime and libraries", "10.0.16", "dotnet/runtime", "MIT",
     "the .NET runtime, its base libraries and System.Security.Cryptography.ProtectedData in app\\", ["THIRD-PARTY-NOTICES.TXT"]),
    ("WPF (Windows Presentation Foundation)", "10.0.16", "dotnet/wpf", "MIT",
     "PresentationFramework.dll, wpfgfx_cor3.dll, D3DCompiler_47_cor3.dll and the other WPF files in app\\", ["THIRD-PARTY-NOTICES.TXT"]),
    ("MsQuic", "with .NET 10.0.16", "microsoft/msquic", "MIT", "app\\msquic.dll", []),
    ("C#/WinRT", "with .NET 10.0.16", "microsoft/CsWinRT", "MIT", "app\\WinRT.Runtime.dll", []),
    ("Microsoft.Data.Sqlite", "10.0.16", "dotnet/efcore", "MIT", "app\\Microsoft.Data.Sqlite.dll", []),
    ("SQLitePCLRaw", "2.1.14", "ericsink/SQLitePCL.raw", "Apache-2.0",
     "app\\SQLitePCLRaw.*.dll and app\\e_sqlite3.dll", ["NOTICE.TXT"]),
    ("Vortice.Windows", "3.9.0", "amerkoleci/Vortice.Windows", "MIT", "app\\Vortice.*.dll except Vortice.Mathematics", []),
    ("Vortice.Mathematics", "2.1.0", "amerkoleci/Vortice.Mathematics", "MIT", "app\\Vortice.Mathematics.dll", []),
    ("SharpGen", "2.4.2-beta", "SharpGenTools/SharpGenTools", "MIT", "app\\SharpGen.Runtime.dll, app\\SharpGen.Runtime.COM.dll", []),
    ("UIAutomation-Interop", "10.19041.0", "FlaUI/UIAutomation-Interop", "MIT", "app\\Interop.UIAutomationClient.dll", []),
    ("QRCoder", "1.10.0", "Shane32/QRCoder", "MIT", "app\\QRCoder.dll", []),
    ("sherpa-onnx", "2.0.4", "k2-fsa/sherpa-onnx", "Apache-2.0", "app\\sherpa-onnx.dll, app\\sherpa-onnx-c-api.dll", []),
    ("ONNX Runtime", "with sherpa-onnx 2.0.4", "microsoft/onnxruntime", "MIT", "app\\onnxruntime.dll", ["ThirdPartyNotices.txt"]),
    ("Silero VAD", "5", "snakers4/silero-vad", "MIT", "models\\audio\\silero_vad.onnx", []),
    ("GTCRN", "simple", "Xiaobin-Rong/gtcrn", "MIT", "models\\audio\\gtcrn_simple.onnx", []),
    ("Zipformer keyword model (GigaSpeech), trained with icefall", "3.3M, 2024-01-01", "k2-fsa/icefall", "Apache-2.0",
     "models\\audio\\sherpa-onnx-kws-zipformer-gigaspeech-3.3M-2024-01-01\\", []),
    ("ITACHI", "", "techgptoffical/ITACHI", "MIT", "parts of AIZEN's own source code (its notice is also in LICENSE)", []),
]
FONTS = [
    ("Anek", "EkType/Anek", "assets\\fonts\\Anek.ttf and cloud\\app\\anek.ttf", "assets/fonts/Anek-OFL.txt"),
    ("Oxanium", "sevmeyer/oxanium", "assets\\fonts\\Oxanium.ttf", "assets/fonts/Oxanium-OFL.txt"),
]
LINE = "=" * 78


def gh(*args):
    r = subprocess.run(["gh", "api", *args], capture_output=True, text=True, encoding="utf-8")
    if r.returncode != 0:
        sys.exit(f"gh api {' '.join(args)} failed: {r.stderr.strip()}")
    return r.stdout


def licence(repo):
    j = json.loads(gh(f"repos/{repo}/license"))
    return j["path"], base64.b64decode(j["content"]).decode("utf-8", "replace")


def raw(repo, path):
    return gh(f"repos/{repo}/contents/{path}", "-H", "Accept: application/vnd.github.raw")


def block(title, lines, text):
    return "\n".join([LINE, title, *lines, LINE, "", text.replace("\r\n", "\n").strip(), "", ""])


def main():
    today = datetime.date.today().isoformat()
    out = [f"""THIRD-PARTY NOTICES FOR AIZEN

AIZEN is under the MIT licence (see LICENSE). It also ships the open-source software,
models and typefaces below, each under its own licence. For each one this file gives
its version, its home, the files in AIZEN that come from it, and the licence and
notices exactly as its project publishes them (fetched on {today}).

SQLite, inside e_sqlite3.dll, is in the public domain: https://sqlite.org/copyright.html

Microsoft.Windows.SDK.NET.dll (the Windows SDK projection for .NET, 10.0.22621.57)
comes with .NET's Windows tools and is under the Microsoft Windows SDK licence:
https://aka.ms/WinSDKLicenseURL

Not shipped, downloaded only when you ask for them, each under its own licence:
llama.cpp and whisper.cpp (MIT), Gemma (Gemma terms), Whisper (MIT), Kokoro
(Apache-2.0). FFmpeg is used only if you install it yourself.

Contents
"""]
    names = [p[0] for p in PARTS] + [f[0] + " typeface" for f in FONTS]
    out.append("\n".join(f"  {i + 1:2}. {n}" for i, n in enumerate(names)) + "\n\n")
    for n, (name, ver, repo, spdx, files, extra) in enumerate(PARTS, 1):
        path, text = licence(repo)
        head = [f"Version:  {ver}" if ver else None, f"Home:     https://github.com/{repo}",
                f"Licence:  {spdx} ({path})", f"In AIZEN: {files}"]
        out.append(block(f"{n}. {name}", [h for h in head if h], text))
        for e in extra:
            out.append(block(f"{n}. {name}: {e}", [f"From:     https://github.com/{repo}/blob/HEAD/{e}"], raw(repo, e)))
        print(f"{name}: {path}{''.join(', ' + e for e in extra)}")
    for m, (name, repo, files, local) in enumerate(FONTS, len(PARTS) + 1):
        with open(os.path.join(ROOT, local), encoding="utf-8") as f:
            text = f.read()
        out.append(block(f"{m}. {name} typeface", [f"Home:     https://github.com/{repo}", "Licence:  SIL Open Font License 1.1",
                                                   f"In AIZEN: {files}"], text))
        print(f"{name}: {local}")
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("".join(out).rstrip("\n") + "\n")
    print(f"wrote {OUT} ({os.path.getsize(OUT) // 1024} KB)")


if __name__ == "__main__":
    main()
