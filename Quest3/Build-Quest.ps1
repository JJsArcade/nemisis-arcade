param(
    [string]$Destination = 'D:\Nemesis-Quest-Build',
    [string]$BaseRepo = 'https://github.com/ChiragPrasad2006/Nemesis.git',
    [string]$Unity,
    [switch]$PrepareOnly
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$revision = '864d55fddc229aedd23dbfb1eb0868dd52ba7d5f'
$Destination = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $Destination) { throw "Choose a new -Destination. $Destination already exists." }
if (!$Unity) {
    $Unity = 'D:\Nemesis-QuestTools\Editor\Unity.exe'
    if (!(Test-Path -LiteralPath $Unity)) {
        $Unity = "$env:ProgramFiles\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe"
    }
}
$android = Join-Path (Split-Path $Unity) 'Data\PlaybackEngines\AndroidPlayer'
if (!$PrepareOnly) {
    foreach ($file in @($Unity, "$android\OpenJDK\bin\java.exe", "$android\NDK\source.properties",
        "$android\SDK\platforms\android-36\android.jar", "$android\SDK\build-tools\36.0.0\apksigner.bat")) {
        if (!(Test-Path -LiteralPath $file)) { throw "Missing $file. Install Unity 6000.6.10f1 with Android support, SDK 36, NDK and JDK." }
    }
}
git clone --no-checkout -- $BaseRepo $Destination
if ($LASTEXITCODE) { throw 'Could not clone Nemesis.' }
git -C $Destination checkout --detach $revision
if ($LASTEXITCODE) { throw 'Could not check out the pinned game revision.' }
# Keep editor automation from the original project outside Unity's import roots.
$unused = Join-Path $Destination 'UnusedEditorPlugin'
Move-Item -LiteralPath "$Destination\Packages\com.coplaydev.unity-mcp" -Destination $unused
Move-Item -LiteralPath "$Destination\Assets\Editor\SetStdioTransport.cs","$Destination\Assets\Editor\SetStdioTransport.cs.meta" -Destination $unused
foreach ($folder in 'Assets','Packages') {
    Copy-Item -Path "$PSScriptRoot\$folder\*" -Destination "$Destination\$folder" -Recurse -Force
}
$settings = "$Destination\ProjectSettings\ProjectSettings.asset"
$content = [IO.File]::ReadAllText($settings)
if (!$content.Contains('activeInputHandler: 0')) { throw 'Unexpected Unity input settings.' }
[IO.File]::WriteAllText($settings,$content.Replace('activeInputHandler: 0','activeInputHandler: 1'))
if ($PrepareOnly) { Write-Host "Sources prepared in $Destination. Run QuestBuild.Configure on Android before building."; exit 0 }
foreach ($method in 'Configure','Build') {
    $log = "$Destination\Quest-$method.log"
    Write-Host "Running QuestBuild.$method. Log at $log"
    $arguments = "-batchmode -nographics -quit -buildTarget Android -projectPath `"$Destination`" -executeMethod QuestBuild.$method -logFile `"$log`""
    $process = Start-Process -FilePath $Unity -ArgumentList $arguments -Wait -WindowStyle Hidden -PassThru
    if ($process.ExitCode -ne 0) { throw "Unity failed. Check $log" }
}
& "$PSScriptRoot\Pack-Quest.ps1" -Project $Destination -AndroidPlayer $android
