[CmdletBinding()]
param([string]$Unity = $env:UNITY_EDITOR, [string]$Compiler = "${env:ProgramFiles(x86)}\NSIS\makensis.exe",
      [switch]$UseVerifiedPlayer, [switch]$PublishDraft)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Set-Location $root
if (!(Test-Path -LiteralPath $Compiler)) { throw 'Install NSIS 3 or pass -Compiler.' }
if (!$UseVerifiedPlayer) { & "$root\Build-Windows.ps1" -Unity $Unity }
$src = "$root\Build\Win64"
foreach ($path in @('Genesis.exe','Genesis_Data\globalgamemanagers','UnityPlayer.dll','Proof\result.txt')) {
    if (!(Test-Path -LiteralPath "$src\$path" -PathType Leaf)) { throw "Missing $path" }
}
if (!(Select-String -Quiet -Path "$src\Proof\result.txt" -Pattern '^PASS ')) { throw 'Player check failed' }
foreach ($path in @('Genesis.exe','UnityPlayer.dll')) {
    $pe = [IO.BinaryReader]::new([IO.File]::OpenRead((Join-Path $src $path)))
    try {
        if ($pe.ReadUInt16() -ne 0x5a4d) { throw 'Invalid binary' }
        $pe.BaseStream.Position = 60
        $pe.BaseStream.Position = $pe.ReadInt32()
        if ($pe.ReadUInt32() -ne 17744 -or $pe.ReadUInt16() -ne 34404) { throw 'Expected x64 player' }
    } finally { $pe.Dispose() }
}
$work = New-Item -ItemType Directory -Path "$root\Build\setup-$([guid]::NewGuid())"
$exe = Join-Path $work 'Genesis-Setup-x64.exe'
Copy-Item "$PSScriptRoot\Setup.nsi" $work
$install = @()
$remove = @()
$dirs = @()
function Add-PlayerFiles([string]$sub) {
    $script:install += 'SetOutPath "$INSTDIR' + $sub + '"'
    foreach ($item in Get-ChildItem -LiteralPath ($src + $sub) -Force) {
        if ($item.Name -match 'Do(Not|nt)Ship|^Proof$|\.pdb$|\.genesis$|\.log$') { continue }
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint -or $item.Name -match '\$|^Uninstall\.exe$') { throw "Unsafe name $item" }
        $relative = $sub + '\' + $item.Name
        if ($item.PSIsContainer) {
            Add-PlayerFiles $relative
            # NSIS SetOutPath persists across the recursive call.
            $script:install += 'SetOutPath "$INSTDIR' + $sub + '"'
            $script:dirs += 'RMDir "$INSTDIR' + $relative + '"'
        } else {
            $script:install += 'File "..\Win64' + $relative + '"'
            $script:remove += 'Delete "$INSTDIR' + $relative + '"'
        }
    }
}
Add-PlayerFiles ''
$install | Set-Content "$work\payload.nsh" -Encoding UTF8
($remove + $dirs) | Set-Content "$work\remove.nsh" -Encoding UTF8
& $Compiler '/INPUTCHARSET' 'UTF8' '/DOUTPUT=Genesis-Setup-x64.exe' "$work\Setup.nsi"
if ($LASTEXITCODE -ne 0 -or !(Test-Path $exe)) { throw 'NSIS failed' }
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash
"$hash  Genesis-Setup-x64.exe" | Set-Content "$exe.sha256" -Encoding ASCII
Write-Host "$exe SHA256=$hash"
if ($PublishDraft) {
    if ($UseVerifiedPlayer) { throw 'Publishing requires a fresh build.' }
    $sha = git rev-parse HEAD
    if ($LASTEXITCODE -or !$sha -or (git status --porcelain --untracked-files=normal)) { throw 'Expected clean checkout.' }
    gh release create "windows-$($sha.Substring(0,10))" $exe "$exe.sha256" --repo Dizzelimon/PROJECT-GENESIS --target $sha --draft --prerelease --title "Project Genesis Windows x64 ($sha)" --notes "Windows x64. SHA256 $hash"
    if ($LASTEXITCODE) { throw 'Draft upload failed.' }
}
