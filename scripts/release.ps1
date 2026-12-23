# Makes every file for a GitHub release in dist\release: the installer, the program as .zip and .tar.gz, the source as .zip and .tar.gz
# (from the last git commit), and SHA256.txt. Works in Windows PowerShell 5.1 and PowerShell 7. Uploads nothing.
$ErrorActionPreference = 'Stop'; $root = Split-Path $PSScriptRoot; $out = Join-Path $root 'dist\release'; $stage = Join-Path $root 'dist\stage'
$version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props'))).Project.PropertyGroup.Version
if (Test-Path $out) { Get-ChildItem $out -File | Remove-Item }
& (Join-Path $PSScriptRoot 'package.ps1')
Add-Type -AssemblyName System.IO.Compression; Add-Type -AssemblyName System.IO.Compression.FileSystem
$name = "AIZEN-$version-win-x64"; $zip = Join-Path $out "$name.zip"; [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, 'Optimal', $false)
& tar.exe -czf (Join-Path $out "$name.tar.gz") -C $stage .; if ($LASTEXITCODE) { throw 'Making the program .tar.gz failed.' }
Push-Location $root
try
{
    if (git status --porcelain --untracked-files=no) { Write-Warning 'There are uncommitted changes. The source archives hold only the last commit.' }
    foreach ($f in 'zip', 'tar.gz') { git archive --format=$f --prefix="AIZEN-$version/" -o (Join-Path $out "AIZEN-$version-source.$f") HEAD; if ($LASTEXITCODE) { throw "git archive $f failed." } }
}
finally { Pop-Location }
$sums = Get-ChildItem $out -File | Where-Object Name -ne 'SHA256.txt' | Sort-Object Name | ForEach-Object { '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower(), $_.Name }
[IO.File]::WriteAllLines((Join-Path $out 'SHA256.txt'), [string[]]$sums); $sums; Get-ChildItem $out -File | ForEach-Object { '{0,-40} {1,8:0.0} MB' -f $_.Name, ($_.Length / 1MB) }
