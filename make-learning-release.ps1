# Builds the release zip from the committed source, never from the working folder, so that
# local settings and community translation files cannot get into it.
# Usage: .\make-learning-release.ps1 -Version 1.0 -Model <folder en-cs> [-Out <folder>]
param(
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string]$Model,
    [string]$Out = (Join-Path ([IO.Path]::GetTempPath()) 'rst-learning-release')
)
$ErrorActionPreference = 'Stop'
$name = "RSTGameTranslation-Learning-$Version"
$work = Join-Path $Out ([guid]::NewGuid().ToString('N').Substring(0, 8))
$source = Join-Path $work 'source'
$stage = Join-Path $work $name
New-Item -ItemType Directory -Force "$stage\FirefoxTranslations" | Out-Null

git clone -q $PSScriptRoot $source
if ($LASTEXITCODE -ne 0) { throw 'CLONE_FAILED' }
# No debug data: it would record folder names of the computer the release was built on
dotnet build "$source\RST.csproj" -c Release -nologo -v q "-p:OutputPath=$stage\" -p:DebugType=none -p:DebugSymbols=false
if ($LASTEXITCODE -ne 0) { throw 'BUILD_FAILED' }

foreach ($folder in 'Languages', 'Learning', 'AudioModel') { Copy-Item "$source\app\$folder" $stage -Recurse -Force }
Copy-Item $Model "$stage\FirefoxTranslations\en-cs" -Recurse -Force
foreach ($file in 'LICENSE.md', 'README.md', 'README_cs.md', 'CHANGES.md', 'THIRD-PARTY.md', 'guides') { Copy-Item "$source\$file" $stage -Recurse }
Get-ChildItem $stage -File | Where-Object { $_.Extension -in '.pdb', '.lib' } | Remove-Item

if (Get-ChildItem $stage -Recurse -File | Where-Object { $_.Extension -in '.pak', '.locres', '.ucas', '.utoc' -or $_.Name -like '*config.txt' }) { throw 'UNWANTED_FILES' }
$zip = Join-Path $work "$name.zip"
& "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C $work $name
if ($LASTEXITCODE -ne 0) { throw 'ZIP_FAILED' }
"$((Get-FileHash $zip -Algorithm SHA256).Hash.ToLower())  $name.zip" | Out-File "$zip.sha256" -Encoding ascii
Get-Item $zip | Select-Object FullName, Length | Format-List
