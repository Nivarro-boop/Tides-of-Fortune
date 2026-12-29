#Requires -Version 5.1
<#
Baut das Spiel (zugleich Server) nach dist/Unity. Unity Hub muss laufen, das Projekt darf nicht offen sein.
  -Tests   baut stattdessen die Testversion nach .work/unity/tests (fuer Unity/Tools/Test.py --window und --net)
  -Zip     packt dist/Unity danach als dist/TidesOfFortune-Unity.zip
#>
[CmdletBinding()]
param(
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe',
    [switch]$Tests,
    [switch]$Zip,
    [string]$Destination = 'dist/Unity'
)
$ErrorActionPreference = 'Stop'
if (!$PSBoundParameters.ContainsKey('Unity') -and !(Test-Path -LiteralPath $Unity -PathType Leaf)) {
    $Unity = 'C:\Program Files\Unity 6000.7.1f1\Editor\Unity.exe'
}
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$name = if ($Tests) { 'tests' } else { 'player' }
$out = Join-Path $root ".work/unity/$name"
$log = Join-Path $root ".work/unity/$name.log"
if (!(Test-Path -LiteralPath $Unity -PathType Leaf)) { throw 'Mit -Unity den Pfad zum Editor 6000.7.1f1 angeben.' }
if (!(Get-Process -Name 'Unity Hub' -ErrorAction SilentlyContinue)) { Write-Warning 'Unity Hub laeuft nicht. Ohne Hub fehlt dem Editor meist die Lizenz.' }
if (Test-Path -LiteralPath $out) {
    $oldBuild = Get-Item -LiteralPath $out -Force
    if (($oldBuild.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $oldBuild.FullName -ne "$root\.work\unity\$name") { throw 'Unerwarteter Ausgabepfad' }
    Move-Item -LiteralPath $out -Destination ($out + '.previous-' + [Guid]::NewGuid().ToString('N'))
}
New-Item -ItemType Directory -Force $out | Out-Null
$with = if ($Tests) { '-with tests' } else { '' }
$run = Start-Process -FilePath $Unity -WindowStyle Hidden -PassThru -Wait -ArgumentList ('-batchmode -projectPath "{0}" -logFile "{1}" -executeMethod Tides.Editing.Builder.Build -out "{2}" {3}' -f (Join-Path $root 'Unity/Tides'), $log, $out, $with)
if ($run.ExitCode -ne 0) {
    Select-String -LiteralPath $log -Pattern 'error CS|Shader error|Exception|No valid Unity|another Unity instance' | Select-Object -First 15 | ForEach-Object Line
    throw "Unity-Build fehlgeschlagen ($($run.ExitCode)). Protokoll: $log"
}
if ($Tests) { Write-Output "Testversion: $out"; return }

$dist = Join-Path $root 'dist'
$dest = [IO.Path]::GetFullPath((Join-Path $root $Destination))
if (!$dest.StartsWith($dist + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Ziel muss ein eigener Ordner unter dist sein.' }
New-Item -ItemType Directory -Force $dest | Out-Null
# Programmteile eines aelteren Builds weichen, eigene Dateien wie server.cfg bleiben.
$backup = Join-Path $root ('.work/unity/previous-' + [Guid]::NewGuid().ToString('N'))
foreach ($old in 'TidesOfFortune_Data', 'MonoBleedingEdge', 'D3D12','Lizenzen') {
    $item = Join-Path $dest $old
    if (Test-Path -LiteralPath $item) {
        if ((Get-Item -LiteralPath $item -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Verknuepfung im Ausgabeordner' }
        New-Item -ItemType Directory -Force $backup | Out-Null
        Move-Item -LiteralPath $item -Destination (Join-Path $backup $old)
    }
}
New-Item -ItemType Directory -Force "$dest/Lizenzen" | Out-Null
Get-ChildItem -LiteralPath $out | Where-Object Name -notmatch 'DoNotShip|BackUpThisFolder' | Copy-Item -Destination $dest -Recurse -Force
$text = Join-Path $root 'Unity/Anleitung'
Copy-Item "$text/Spielstart.txt", "$text/Segeln.txt", "$text/Serverbetrieb.txt", "$text/Polare-Brigg.csv", "$text/Polare-Schoner.csv", "$PSScriptRoot/Server-starten.cmd", "$PSScriptRoot/Server-stoppen.cmd" $dest -Force
Copy-Item "$text/Materialien.txt", "$text/Stimme", (Join-Path $root 'Unity/Tides/Assets/StreamingAssets/res/assets/fonts/*-OFL.txt') "$dest/Lizenzen" -Recurse -Force
if (!(Test-Path "$dest/server.cfg")) { Copy-Item (Join-Path $root 'Unity/Tides/Assets/StreamingAssets/res/game/server_defaults.cfg') "$dest/server.cfg" }
$size = (Get-ChildItem -LiteralPath $dest -Recurse -File | Measure-Object Length -Sum).Sum
Write-Output ('{0}  {1:N0} MB' -f $dest, ($size / 1e6))
if ($Zip) {
    $pack = Join-Path $dist 'TidesOfFortune-Unity.zip'
    $stage = Join-Path $root ('.work/unity/package-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force $stage | Out-Null
    Get-ChildItem -LiteralPath $out | Where-Object Name -notmatch 'DoNotShip|BackUpThisFolder' | Copy-Item -Destination $stage -Recurse
    foreach ($entry in 'Spielstart.txt','Segeln.txt','Serverbetrieb.txt','Polare-Brigg.csv','Polare-Schoner.csv','Server-starten.cmd','Server-stoppen.cmd','Lizenzen') {
        Copy-Item -LiteralPath (Join-Path $dest $entry) -Destination $stage -Recurse
    }
    Copy-Item -LiteralPath (Join-Path $root 'Unity/Tides/Assets/StreamingAssets/res/game/server_defaults.cfg') -Destination "$stage/server.cfg"
    Compress-Archive -Path "$stage/*" -DestinationPath $pack -Force
    Write-Output ('{0}  {1:N0} MB' -f $pack, ((Get-Item $pack).Length / 1e6))
}
