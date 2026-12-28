# Fighter animations

The Arcade overlay uses [Free Those Who Fighter Animations 1.0](https://assetstore.unity.com/packages/3d/animations/free-those-who-fighter-animations-318132) from EEJANAI,TEAM. Download it in Unity Package Manager under My Assets. Keep the store files and baked clips local.

## Fresh Windows project

Run Build-Arcade.cmd with the repository files together. It uses Unity 6000.6.10f1, matching the pinned base game. If the package is in Unity's default Windows cache, setup imports it, bakes both fighters and builds the game. A missing cache uses the original moves. A failed import or bake stops the build. Check ArcadeImport.log, ArcadeBake.log and ArcadeBuild.log in the new project.

## Existing Arcade project

1. Update Assets/ArcadeSkins.cs and copy AnimatedBoxerVisuals.cs, ArcadeFight.cs and MainMenu.cs into Assets/Scripts/Boxing. The build script already installs NemisisMotion. For an older checkout, copy that folder into Assets or import Arcade-Fighter-Importer.unitypackage. Use one copy.
2. Keep Assets/EEJANAI_Team and Assets/Resources/ArcadeRetarget and their .meta files out of version control. Import the pack through My Assets with the default paths.
3. Run **Nemesis > Bake Those Who Fighter preset**. The command needs the three Humanoid .anim assets under Assets/EEJANAI_Team/FreeFighterAnimations/Animations. It generates six overrides and backs up replaced .anim files under UserSettings/ArcadeBackups.
4. Open the arena in Arcade mode. In a standalone build select 3PP / ARCADE. Check the moves below, J for the original jab, L for guard, and the return to idle or movement. Use **Nemesis > Build Standalone Windows** to pick up changes in the executable.

| Input | Arcade move | Pack clip | Source contact |
| --- | --- | --- | --- |
| K | Cross | charge fist | 62.5% |
| I | Low kick | low kick | 27.5% |
| O | High kick | axe kick | 32.5% |

The preset maps contact to the combat impact frame. Both rigs use the same timings. Heat Rush also uses Cross. The CPU's move selection is unchanged. The short punch in the pack ends extended, so the original jab supplies its own recovery. Guards and all other unassigned actions keep the existing clips on a fresh install.

## Verify the Windows player

Launch the rebuilt executable and play an Arcade round. Check that both fighters move, that J, K, I and O produce visibly different poses, and that releasing L returns to movement. Check Player.log for "Non-Legacy animations cannot be sampled". Unity Editor can sample these clips without an Animator on the model, but the standalone player requires one on each cloned fighter. ArcadeSkins creates it before sampling.

For manual assignments open **Nemesis > Those Who Fighter** and load the preset or select a folder to suggest clips. Preview clips in the Inspector and adjust contact before baking. The folder search prefers standalone clips over duplicate FBX takes. Empty slots preserve any previously baked files. To return to the original moves, back up any custom clips first and use **Remove generated overrides**.

Unity-Local-Setup.zip contains the same importer and optional Windows MCP setup. No desktop automation is needed for the bake.
