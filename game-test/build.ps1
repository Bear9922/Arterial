$m="C:\Program Files (x86)\Steam\steamapps\common\Blade & Sorcery\BladeAndSorcery_Data\Managed"
$sdk = Get-ChildItem "C:\Program Files\dotnet\sdk" -Directory | Where-Object { Test-Path (Join-Path $_.FullName "Roslyn\bincore\csc.dll") } | Sort-Object LastWriteTime | Select-Object -Last 1
$csc = Join-Path $sdk.FullName "Roslyn\bincore\csc.dll"
$n="mscorlib","System","System.Core","netstandard","ThunderRoad","ThunderRoad.Reveal","ThunderRoad.MaterialInstance","Unity.InputSystem"+(Get-ChildItem $m -Filter "UnityEngine*.dll" | ForEach-Object BaseName) 
$refs=$n | Where-Object { Test-Path (Join-Path $m "$_.dll") } | ForEach-Object { "-r:" + (Join-Path $m "$_.dll") }
& dotnet $csc -nologo -noconfig -nostdlib+ -target:library -langversion:latest -nowarn:1701,1702,0162 "-out:$PSScriptRoot\mod\ArterialGameTest.dll" @refs "$PSScriptRoot\Test.cs"
