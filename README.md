# Nemisis Arcade • Night Arena

Three-round Unity fighting mode for [Nemesis](https://github.com/ChiragPrasad2006/Nemesis). The opponent adapts between rounds. A rematch clears its memory.

**Quest 3 first-person boxing** — [Download the standalone APK and Windows installer](https://github.com/JJsArcade/nemisis-arcade/raw/refs/heads/main/Quest3/Nemesis-Quest3-College.zip) or read [Quest setup and testing](Quest3/README.md). The Windows arcade build remains separate.

## Fighter animations

The Windows setup includes the retargeting tools. See [Fighter setup](FIGHTER-SETUP.md) to add Those Who Fighter clips locally and rebuild. The original moves work without the pack.

## Windows build

Download this repository as a ZIP and extract it. Keep the files together. The build script maps the source and artwork into a fresh checkout of the base game at commit `864d55fddc229aedd23dbfb1eb0868dd52ba7d5f`. The original game is fetched during setup.

Extract the entire archive, close Unity, and run `Build-Arcade.cmd`. Requires Git, internet, licensed Unity 6000.6.10f1 with Windows build support. Edit EDITOR if installed elsewhere. Clones a pinned version into D:\Nemesis-Night. Stops if the destination already exists. It never copies over your existing projects. The script executes Unity editor checks before the Windows build. Review ArcadeBuild.log if it stops. For a manual retry open the new project, run Nemesis > Test Arcade Memory, then Nemesis > Build Standalone Windows.

Launch Builds\Nemesis\Nemesis.exe and select 3PP / ARCADE. First-person Gemma mode still needs its separate AI server.

A/D move, J jab, K cross, I low kick, O high kick, L guard, Space slip. H help. Enter skips intermission. R rematch, M menu after round 3.

U Heat Rush: 5 clean normal attacks charge it. 19 damage, reach 1.86. P Rage Hook: once per round at 1 to 30 HP. 28 damage, reach 1.54. Specials cost their charge on startup even if blocked or missed. Blocking stops damage and drains 40 guard. Cyborg uses both with a 0.68 second warning. Landing a lethal special triggers its finishing camera sweep in third person, sparks and gold callout. These use existing punch and knockdown animations. Power resets each round; learning resets each match.

Playtest checklist: Confirm rear crowd bounces on hits. Check U disabled before five hits, charge spent on miss, guard and dodge against CPU specials, P at 30 HP and single use. KO with U and P separately and check camera restoration, scorecard, six moves per round, rematch reset. Confirm normal boxing still loads. Unity compile and playtesting required locally.

