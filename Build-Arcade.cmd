@echo off
setlocal
set "ROOT=D:\Nemesis-Night"
set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe"
if not exist "%EDITOR%" (echo Set EDITOR in this file to your installed Unity 6 Editor. & goto fail)
if exist "%ROOT%" (echo Destination exists. Nothing overwritten. Choose a fresh ROOT. & goto fail)
git clone --no-checkout https://github.com/ChiragPrasad2006/Nemesis.git "%ROOT%" || goto fail
git -C "%ROOT%" checkout --detach 864d55fddc229aedd23dbfb1eb0868dd52ba7d5f || goto fail
if not exist "%ROOT%\Assets" mkdir "%ROOT%\Assets" || goto fail
copy /Y "%~dp0ArcadeSkins.cs" "%ROOT%\Assets\ArcadeSkins.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Editor" mkdir "%ROOT%\Assets\Editor" || goto fail
copy /Y "%~dp0ArcadeChecks.cs" "%ROOT%\Assets\Editor\ArcadeChecks.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Editor" mkdir "%ROOT%\Assets\Editor" || goto fail
copy /Y "%~dp0ArcadeChecks.cs.meta" "%ROOT%\Assets\Editor\ArcadeChecks.cs.meta" >nul || goto fail
if not exist "%ROOT%\Assets" mkdir "%ROOT%\Assets" || goto fail
copy /Y "%~dp0GoldArenaHud.cs" "%ROOT%\Assets\GoldArenaHud.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Resources\NemesisFighters" mkdir "%ROOT%\Assets\Resources\NemesisFighters" || goto fail
copy /Y "%~dp0Cyborg.fbx" "%ROOT%\Assets\Resources\NemesisFighters\Cyborg.fbx" >nul || goto fail
copy /Y "%~dp0CyborgColor.png" "%ROOT%\Assets\Resources\NemesisFighters\CyborgColor.png" >nul || goto fail
if not exist "%ROOT%\Assets\Resources\NemesisFighters" mkdir "%ROOT%\Assets\Resources\NemesisFighters" || goto fail
copy /Y "%~dp0Player.fbx" "%ROOT%\Assets\Resources\NemesisFighters\Player.fbx" >nul || goto fail
copy /Y "%~dp0PlayerColor.png" "%ROOT%\Assets\Resources\NemesisFighters\PlayerColor.png" >nul || goto fail
if not exist "%ROOT%\Assets\Resources\NemesisHUD" mkdir "%ROOT%\Assets\Resources\NemesisHUD" || goto fail
copy /Y "%~dp0Blue.png" "%ROOT%\Assets\Resources\NemesisHUD\Blue.png" >nul || goto fail
if not exist "%ROOT%\Assets\Resources\NemesisHUD" mkdir "%ROOT%\Assets\Resources\NemesisHUD" || goto fail
copy /Y "%~dp0Red.png" "%ROOT%\Assets\Resources\NemesisHUD\Red.png" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0AnimatedBoxerVisuals.cs" "%ROOT%\Assets\Scripts\Boxing\AnimatedBoxerVisuals.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0ArcadeFight.cs" "%ROOT%\Assets\Scripts\Boxing\ArcadeFight.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0ArcadeFight.cs.meta" "%ROOT%\Assets\Scripts\Boxing\ArcadeFight.cs.meta" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0ArcadeMemory.cs" "%ROOT%\Assets\Scripts\Boxing\ArcadeMemory.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0ArcadeMemory.cs.meta" "%ROOT%\Assets\Scripts\Boxing\ArcadeMemory.cs.meta" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0ArenaHud.cs" "%ROOT%\Assets\Scripts\Boxing\ArenaHud.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0MainMenu.cs" "%ROOT%\Assets\Scripts\Boxing\MainMenu.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0MatchManager.cs" "%ROOT%\Assets\Scripts\Boxing\MatchManager.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0PauseMenu.cs" "%ROOT%\Assets\Scripts\Boxing\PauseMenu.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0PostFightScorecard.cs" "%ROOT%\Assets\Scripts\Boxing\PostFightScorecard.cs" >nul || goto fail
if not exist "%ROOT%\Assets\Scripts\Boxing" mkdir "%ROOT%\Assets\Scripts\Boxing" || goto fail
copy /Y "%~dp0PowerMeter.cs" "%ROOT%\Assets\Scripts\Boxing\PowerMeter.cs" >nul || goto fail
if not exist "%ROOT%\Assets" mkdir "%ROOT%\Assets" || goto fail
copy /Y "%~dp0StadiumBowl.cs" "%ROOT%\Assets\StadiumBowl.cs" >nul || goto fail
xcopy "%~dp0NemisisMotion" "%ROOT%\Assets\NemisisMotion" /E /I /Y >nul || goto fail
echo Assets/EEJANAI_Team*>>"%ROOT%\.git\info\exclude"
echo Assets/Resources/ArcadeRetarget*>>"%ROOT%\.git\info\exclude"
pushd "%ROOT%" || goto fail
set "PACK=%APPDATA%\Unity\Asset Store-5.x\EEJANAITEAM\Animation\Free Those Who Fighter Animations.unitypackage"
if not exist "%PACK%" goto original
echo Importing the local Those Who Fighter package and baking strikes.
start "" /wait "%EDITOR%" -batchmode -quit -projectPath "%ROOT%" -importPackage "%PACK%" -logFile "%ROOT%\ArcadeImport.log"
if errorlevel 1 goto fail
start "" /wait "%EDITOR%" -batchmode -quit -projectPath "%ROOT%" -executeMethod ArcadePackSetup.BakePreset -logFile "%ROOT%\ArcadeBake.log"
if errorlevel 1 goto fail
goto build
:original
echo No cached fighter package found. Using original moves.
:build
echo Checking memory and building Windows player. See ArcadeBuild.log for progress.
start "" /wait "%EDITOR%" -batchmode -quit -projectPath "%ROOT%" -executeMethod Nemesis.Editor.ArcadeChecks.Build -logFile "%ROOT%\ArcadeBuild.log"
if errorlevel 1 goto fail
if not exist "%ROOT%\Builds\Nemesis\Nemesis.exe" goto fail
echo Build complete. Select 3PP / ARCADE in the main menu.
start "" "%ROOT%\Builds\Nemesis\Nemesis.exe"
exit /b 0
:fail
echo Stopped. Check the messages above and the Arcade logs if present.
pause
exit /b 1
