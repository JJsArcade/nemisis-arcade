# Fighter animations

Open the project in Unity and import [Free Those Who Fighter Animations](https://assetstore.unity.com/packages/3d/animations/free-those-who-fighter-animations-318132) from My Assets. Keep licensed files and baked clips local.

1. Import Arcade-Fighter-Importer.unitypackage via Assets → Import Package → Custom Package. It contains the editor and runtime C# sources.
2. Back up existing overrides. Select the animation folder in Project and open Nemesis → Those Who Fighter.
3. Click **Suggest from selected folder**. Preview each clip in Unity, correct mismatches, and adjust strike contact timing. Leave missing moves unassigned to keep their original animations.
4. Choose **Bake assigned clips for both fighters**. Check the Console and test jab, cross, high and low kicks, guard and recovery on both fighters in Arcade mode.

## Optional Windows desktop automation

Unity-Local-Setup.zip includes a second copy of the importer. Extract the archive and review Setup.cmd and configure.py before use. Setup installs uv if needed and adds Windows MCP to local Codex settings. It allows desktop viewing and interaction. Close private windows first. Restart local Codex, check /mcp and use Unity-task.txt in the extracted folder.

Windows setup and Unity Play Mode verification are pending.
