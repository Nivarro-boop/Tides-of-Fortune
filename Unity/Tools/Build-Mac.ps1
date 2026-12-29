#Requires -Version 5.1
# Baut das Spiel als Mac-Programm (Intel und Apple-Prozessor) nach .work/unity/mac. Braucht das Unity-Modul "Mac Build Support (Mono)".
[CmdletBinding()]
param([string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$out = Join-Path $root '.work/unity/mac'
$log = "$out.log"
if (Test-Path -LiteralPath $out) { Move-Item -LiteralPath $out -Destination ($out + '.previous-' + [Guid]::NewGuid().ToString('N')) }
New-Item -ItemType Directory -Force $out | Out-Null
$run = Start-Process -FilePath $Unity -WindowStyle Hidden -PassThru -Wait -ArgumentList ('-batchmode -projectPath "{0}" -buildTarget StandaloneOSX -logFile "{1}" -executeMethod Tides.Editing.Builder.Build -for mac -out "{2}"' -f (Join-Path $root 'Unity/Tides'), $log, $out)
if ($run.ExitCode -ne 0) {
    Select-String -LiteralPath $log -Pattern 'error CS|Shader error|Exception|No valid Unity|another Unity instance' | Select-Object -First 15 | ForEach-Object Line
    throw "Unity-Build fehlgeschlagen ($($run.ExitCode)). Protokoll: $log"
}
Write-Output "Mac-Programm: $out"
