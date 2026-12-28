param([switch]$CheckOnly, [switch]$UsbAI, [string]$AdbPath)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$package = 'com.nemesis.boxing.quest'
$apk = Join-Path $PSScriptRoot 'Nemesis-Quest3.apk'
$hashFile = "$apk.sha256"
function Find-PlatformTools {
    if ($AdbPath) { return (Get-Item -LiteralPath $AdbPath).FullName }
    $paths = @(
        "$PSScriptRoot\platform-tools\adb.exe",
        'D:\Nemesis-QuestTools\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe',
        "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe",
        "$env:ProgramFiles\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
    )
    if ($env:ANDROID_HOME) { $paths += "$env:ANDROID_HOME\platform-tools\adb.exe" }
    foreach ($path in $paths) {
        $item = Get-Item -Path $path -ErrorAction SilentlyContinue | Select-Object -Last 1
        if ($item) { return $item.FullName }
    }
    $exe = Get-Command adb.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($exe) { return $exe.Source }
    throw 'ADB is missing. Get Windows SDK Platform Tools from https://developer.android.com/tools/releases/platform-tools and extract the platform-tools folder next to this script.'
}
function Invoke-Headset {
    $result = & $adb -s $serial @args
    if ($LASTEXITCODE -ne 0) { throw "ADB failed during $($args[0]). $result" }
    return $result
}
try {
    if (!(Test-Path -LiteralPath $apk) -or !(Test-Path -LiteralPath $hashFile)) { throw 'Extract the complete Quest demo zip before running this installer.' }
    if ((Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash -ne (Get-Content -LiteralPath $hashFile -Raw).Trim()) { throw 'APK checksum mismatch. Copy a fresh demo zip.' }
    Write-Host 'APK checksum OK'
    $adb = Find-PlatformTools
    Write-Host "Using $adb"
    $devices = @(& $adb devices -l)
    if ($LASTEXITCODE -ne 0) { throw 'ADB could not list devices. Close other Android tools and reconnect.' }
    $targets = @($devices | Where-Object { $_ -match '^\S+\s+device\s+.*model:Quest_3(S)?(\s|$)' })
    if ($targets.Count -ne 1) {
        $devices | Write-Host
        throw 'Connect one Quest 3 over USB data. Enable Developer Mode and approve USB debugging inside the headset. Disconnect extra Quest devices and retry.'
    }
    $serial = ($targets[0] -split '\s+')[0]
    $model = (Invoke-Headset shell getprop ro.product.model).Trim()
    $sdk = [int](Invoke-Headset shell getprop ro.build.version.sdk)
    if ($model -notmatch '^Quest 3S?$' -or $sdk -lt 32) { throw "Unsupported device $model (Android API $sdk)." }
    Write-Host "Found $model on Android API $sdk"
    if ($CheckOnly) { Write-Host 'Ready to install.'; exit 0 }
    $result = Invoke-Headset install -r $apk
    if ($result -notcontains 'Success') { throw "Install failed. $result" }
    if ($UsbAI) {
        Invoke-Headset reverse tcp:5055 tcp:5055
        Write-Host 'USB port 5055 forwarded. Press Y at the title to select USB AI.'
    }
    $component = "$package/com.unity3d.player.UnityPlayerGameActivity"
    $launch = Invoke-Headset shell am start -W -n $component -a android.intent.action.MAIN -c com.oculus.intent.category.VR
    if (($launch -join ' ') -notmatch 'Status: ok') { throw "Check headset launch. $launch" }
    Start-Sleep -Seconds 4
    $running = Invoke-Headset shell pidof $package
    if (!$running) { throw 'App stopped during startup. Collect adb logcat before retrying.' }
    Write-Host 'Nemesis Boxing VR is running. Face forward, press X to center, then A to start.'
    exit 0
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Yellow
    exit 1
}
