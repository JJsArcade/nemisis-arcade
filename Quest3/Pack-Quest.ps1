param(
    [string]$Project = 'D:\Nemesis-Quest3',
    [string]$AndroidPlayer = 'D:\Nemesis-QuestTools\Editor\Data\PlaybackEngines\AndroidPlayer'
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$folder = "$Project\Builds\Quest"
$apk = "$folder\Nemesis-Quest3.apk"
$zip = "$Project\Builds\Nemesis-Quest3-College.zip"
$tools = "$AndroidPlayer\SDK\build-tools\36.0.0"
$oldJava = $env:JAVA_HOME
try {
    $env:JAVA_HOME = "$AndroidPlayer\OpenJDK"
    & "$tools\apksigner.bat" verify --verbose $apk
    if ($LASTEXITCODE) { throw 'Invalid APK signature.' }
} finally { $env:JAVA_HOME = $oldJava }
$manifest = (& "$tools\aapt.exe" dump xmltree $apk AndroidManifest.xml) -join "`n"
if ($LASTEXITCODE) { throw 'Cannot inspect the Android manifest.' }
foreach ($part in 'com.nemesis.boxing.quest','com.unity3d.player.UnityPlayerGameActivity',
    'android.hardware.vr.headtracking','com.oculus.intent.category.VR','com.oculus.supportedDevices','eureka') {
    if (!$manifest.Contains($part)) { throw "Missing Quest manifest entry $part" }
}
$files = & "$tools\aapt.exe" list $apk
foreach ($library in 'libUnityOpenXR','libopenxr_loader','libunity','libil2cpp') {
    if ($files -notcontains "lib/arm64-v8a/$library.so") { throw "Missing ARM64 $library" }
}
$hash = (Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash
Set-Content -LiteralPath "$apk.sha256" -Value $hash -Encoding Ascii
$kit = @($apk,"$apk.sha256")
foreach ($name in 'Install-Quest.cmd','Install-Quest.ps1','START-HERE.txt') {
    Copy-Item -LiteralPath "$PSScriptRoot\Install\$name" -Destination $folder -Force
    $kit += "$folder\$name"
}
Compress-Archive -LiteralPath $kit -DestinationPath $zip -CompressionLevel Fastest -Force
Write-Host "Verified Quest APK $hash"
Write-Host "Take $zip to college."
