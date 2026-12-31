[CmdletBinding()]
param([string]$Unity = $env:UNITY_EDITOR, [switch]$Offscreen, [switch]$AudioCheck, [string]$EraCheck)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (!$Unity) {
    $Unity = "$env:ProgramFiles\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe"
    if (!(Test-Path $Unity)) {
        $Unity = Get-ChildItem "$env:ProgramFiles\Unity\Hub\Editor\6000.3.*\Editor\Unity.exe" |
            Sort-Object { $_.LastWriteTime } -Descending | Select-Object -First 1 -ExpandProperty FullName
    }
}
if (!$Unity -or !(Test-Path $Unity)) {throw 'Install and activate Unity 6000.3 LTS or pass -Unity with the editor path.'}
$build=Join-Path $PSScriptRoot 'Build'
$out=Join-Path $build 'Win64'
New-Item $build -ItemType Directory -Force | Out-Null
if (Test-Path $out) {Move-Item $out (Join-Path $build ("previous-" + [guid]::NewGuid()))}
$log=Join-Path $build 'Editor.log'
$editor=Start-Process -WindowStyle Hidden -FilePath $Unity -ArgumentList "-batchmode -quit -projectPath `"$PSScriptRoot`" -buildTarget Win64 -executeMethod Genesis.Editor.GenesisBuild.Windows -logFile `"$log`"" -PassThru
$editor.WaitForExit()
$editor.Refresh()
$player=Join-Path $out 'Genesis.exe'
if ($editor.ExitCode -ne 0 -or !(Test-Path $player)){throw "Unity build failed. See $log"}
$runlog=Join-Path $build 'Player.log'
$style = if ($Offscreen) { 'Hidden' } else { 'Normal' }
$extra = if ($Offscreen) { '-genesisOffscreen' } else { '' }
if ($AudioCheck) { $extra += ' -genesisAudioCheck' }
if ($EraCheck) {
    if ($Offscreen) {throw 'EraCheck requires a visible player'}
    $file=(Resolve-Path -LiteralPath $EraCheck).Path
    $extra += " -genesisEraCheck `"$file`""
}
$test=Start-Process -WindowStyle $style -FilePath $player -WorkingDirectory $out -ArgumentList "-genesisSmoke $extra -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile `"$runlog`"" -PassThru
$timeout=if($EraCheck){480000}else{150000}
if (!$test.WaitForExit($timeout)) { $test.Kill(); throw "Player timeout. See $runlog" }
$test.Refresh()
if ($test.ExitCode -ne 0) {throw "Player failed. See $runlog"}
$proof=Join-Path $out 'Proof'
$frames = @('Village.png','Expedition.png','Homecoming.png','Citizen.png','Farmer.png','Night.png','Carrying.png','Depot.png',
    'Preview-Snow.png','Preview-Fog.png','Preview-Storm.png','Preview-Rain.png')
if (!$Offscreen) { $frames += @('Menu.png','Atlas.png','Profile.png','Family.png','Journal.png','Roster.png','Request.png','NewHome.png','Council.png','GateOpen.png','GateClosed.png','Strips.png','Region.png','Nature.png') }
if ($AudioCheck -and !$Offscreen) { $frames += 'AudioSettings.png' }
if ($EraCheck) { $frames += @('BeforeDecade.png','Era.png','Decade.png','Dynasties.png','AfterDecade.png','Neighbor.png') }
foreach ($file in ($frames + @('result.txt','smoke.genesis'))) {
    if (!(Test-Path (Join-Path $proof $file))) {throw "Missing $file. See $runlog"}
}
if (!(Select-String -Quiet -Path "$proof\result.txt" -Pattern '^PASS ')) {throw 'Load check failed'}
if (Select-String -Quiet -Path $runlog -Pattern 'Exception:|Shader error|Failed to load|is not supported on this GPU') {throw "Runtime diagnostics detected. See $runlog"}
Add-Type -AssemblyName System.Drawing
foreach ($file in $frames) {
    $pic=[System.Drawing.Bitmap]::new((Join-Path $proof $file))
    try {
        $colors=@{}
        for ($x=140; $x -lt $pic.Width-420; $x+=18) {
            for ($y=110; $y -lt $pic.Height-110; $y+=18) { $colors[$pic.GetPixel($x,$y).ToArgb()]=$true }
        }
        if ($colors.Count -lt 24) {throw "Frame looks empty. Inspect $file"}
    } finally { $pic.Dispose() }
}
$zip=Join-Path $build 'Genesis-0.4.1-Windows-x64.zip'
$files=Get-ChildItem $out | Where-Object { $_.Name -notlike '*DoNotShip*' -and $_.Name -notlike '*DontShip*' -and $_.Name -ne 'Proof' }
Compress-Archive -LiteralPath $files.FullName -DestinationPath $zip -Force
Get-Content "$proof\result.txt"
Write-Host "Verified player archive: $zip"
