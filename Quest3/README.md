# Nemesis Boxing VR for Quest 3

This is the standalone Android path from the college Unity guide. Only the first-person arena ships in the APK. The headset runs the game and a local sparring opponent. The desktop arcade menu, third-person mode and Windows build scripts are independent.

## Take the kit to college

Use [Nemesis-Quest3-College.zip](Nemesis-Quest3-College.zip) in this folder or find it under **Builds** after rebuilding. Extract all five files together. Read [START-HERE](Install/START-HERE.txt) for the complete controls, installation steps and recovery instructions.

1. Confirm the headset owner can enable [Meta Developer Mode](https://developers.meta.com/vr/documentation/android-apps/enable-developer-mode/) and allow sideloading before the demo. A managed headset may require the college administrator.
2. The development PC already has ADB. For another Windows PC, prepare [Android SDK Platform Tools](https://developer.android.com/tools/releases/platform-tools) in advance. Extract the `platform-tools` folder beside `Install-Quest.cmd`. No Unity editor, network or Quest Link session is needed for local matches.
3. Connect a USB **data** cable, approve USB debugging inside the headset, and run `Install-Quest.cmd`. The installer checks the SHA-256 checksum, device model and API level, updates the app, launches its VR activity and checks that the process stays alive for four seconds. It never removes an existing installation.
4. Disconnect USB for local play. Face forward, press **X** to center and **A** to start. Use the triggers for the first round. **B** pauses. **A** resumes after tracking returns.

The app ID is `com.nemesis.boxing.quest`. This is a debug-signed sideload build. A rebuild on another computer can have a different signing certificate. Use the same signing key for in-place updates. An uninstall erases the app's local data.

### Headset acceptance test

Allow time for this at college. Editor simulation cannot establish optical comfort, device frame rate or tracking quality.

- Check the title and status text in both eyes. Turn and tilt your head and make sure the world stays fixed. Check both gloves and center again with X.
- Begin a local match. After the bell the opponent should move in. Test each trigger, a short forward extension, grip guard and left stick movement. Physical movements request game actions. Contact and damage still use the original simulator's timing and range.
- Pause with B and resume with A. Open the system menu and return. Verify the fight stays paused until both controllers are tracked and you press A. Check that Y restarts from pause.
- Complete a round and check the next round and rematch. Stop if the view stutters or causes discomfort. Capture diagnostics with `adb logcat -d -s Unity AndroidRuntime` if startup fails.

### Optional PC opponent

Start the existing Nemesis policy server on the PC at port 5055. Run `Install-Quest.cmd -UsbAI` to reverse the port over USB. Press Y at the title to select USB AI and keep the cable connected. Use trigger controls while tethered. The app falls back to local sparring if no move arrives. The kit does not include the policy server or its weights.

## Rebuild from source

Use Git, a licensed Unity 6000.6.10f1 editor with Android Build Support, embedded JDK 17, NDK r27c, SDK platform 36 and Build Tools 36.0.0. This keeps the base game's Unity version, built-in rendering and materials. The build uses ARM64 IL2CPP, Vulkan, Android API 32 minimum and target 36. It selects Android OpenXR, Meta Quest support, Touch and Touch Plus profiles, single-pass stereo and input polling priority. The arena creates its XR Origin, tracked camera, gloves and world-space UI at runtime with Unity's Input System. No Starter Assets import or manual scene edits are needed.

Double-click `Build-Quest.cmd` for a new checkout at `D:\Nemesis-Quest-Build`, or run the following from the repository root with a new destination.

```powershell
.\Quest3\Build-Quest.cmd -Destination D:\BoxingVR -Unity "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe"
```

The script checks out [the pinned base game](https://github.com/ChiragPrasad2006/Nemesis/tree/864d55fddc229aedd23dbfb1eb0868dd52ba7d5f), moves its editor automation out of the import paths, applies this overlay, enables the new Input System, configures XR, builds and verifies the APK, then packages the kit. Use `-BaseRepo` with a local Git checkout containing the pinned commit to avoid another GitHub download. A fresh Unity import can still need network access for packages and Gradle. Check `Quest-Configure.log` and `Quest-Build.log` in the generated project for failures.

For changes in the generated project, use the Android target and run **Nemesis > Quest > Configure Android**, then **Build APK**. Run `Pack-Quest.ps1 -Project D:\BoxingVR` with the appropriate `-AndroidPlayer` directory to refresh the kit and checksum. Keep edits in this repository's overlay for subsequent clean builds.

### Repeat the simulated input test

Use a separate fresh checkout with a Windows-capable Unity editor. From PowerShell at the repository root, run

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Quest3\Build-Quest.ps1 -PrepareOnly -Destination D:\QuestInputTest
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe'
Start-Process -FilePath $editor -WindowStyle Hidden -Wait -ArgumentList '-batchmode -nographics -projectPath D:\QuestInputTest -buildTarget Win64 -executeMethod QuestSmoke.Run -logFile D:\QuestInputTest\QuestPlay.log'
Select-String -Path D:\QuestInputTest\QuestPlay.log -Pattern 'QUEST OK|QUEST FAIL|QUEST PLAY PASS|Exception:|error CS'
```

The test exits play mode on its own. Expect `QUEST PLAY PASS`. The virtual HMD and Touch Plus devices exercise the actual action bindings in the arena. No simulated device code ships in the Android player.
