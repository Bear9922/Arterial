# Builds build\Arterial.dll against the real game DLLs and packs Arterial.zip.
# Uses the C# compiler that ships with the .NET SDK (dotnet), so no Visual Studio is needed.
#   .\build.ps1
#   .\build.ps1 -Install      # also copies the mod into the game's Mods folder
#   .\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\Blade & Sorcery"
param(
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Blade & Sorcery",
    [switch]$Install
)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$managed = Join-Path $GameDir "BladeAndSorcery_Data\Managed"
$modsDir = Join-Path $GameDir "BladeAndSorcery_Data\StreamingAssets\Mods"

if (-not (Test-Path -LiteralPath (Join-Path $managed "ThunderRoad.dll"))) {
    throw "ThunderRoad.dll not found in $managed (pass -GameDir)"
}
$sdk = Get-ChildItem "$env:ProgramFiles\dotnet\sdk" -Directory |
    Sort-Object { [version]($_.Name -replace '-.*$','') } -Descending |
    Where-Object { Test-Path (Join-Path $_.FullName "Roslyn\bincore\csc.dll") } | Select-Object -First 1
if (-not $sdk) { throw "No .NET SDK with Roslyn found. Install the .NET SDK." }
$csc = Join-Path $sdk.FullName "Roslyn\bincore\csc.dll"

$refs = "mscorlib","System","System.Core","netstandard","UnityEngine","UnityEngine.CoreModule","UnityEngine.PhysicsModule","UnityEngine.ParticleSystemModule","UnityEngine.AnimationModule","UnityEngine.AIModule",
        "ThunderRoad" |
    ForEach-Object { "-r:" + (Join-Path $managed "$_.dll") }

$out = Join-Path $root "build"
New-Item -ItemType Directory -Force $out | Out-Null
$sources = Get-ChildItem (Join-Path $root "src") -Filter *.cs -Recurse | ForEach-Object FullName
$dll = Join-Path $out "Arterial.dll"

& dotnet $csc -nologo -noconfig -nostdlib+ -target:library -langversion:latest -nullable:disable -optimize+ -debug- `
    -nowarn:1701,1702 "-out:$dll" @refs @sources
if ($LASTEXITCODE -ne 0) { throw "compile failed" }

# Pack: Arterial\{Arterial.dll, manifest.json} + README.txt
$stage = Join-Path $out "zip"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
$modStage = Join-Path $stage "Arterial"
New-Item -ItemType Directory -Force $modStage | Out-Null
Copy-Item $dll $modStage
Copy-Item (Join-Path $root "mod\*") $modStage
Copy-Item (Join-Path $root "README.txt") $stage
$zip = Join-Path $root "Arterial.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
Write-Host "built $dll and $zip"

if ($Install) {
    $target = Join-Path $modsDir "Arterial"
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item (Join-Path $modStage "*") $target -Force
    Write-Host "installed into $target"
}
