# Building the Windows player (B-2)

A fresh clone can't build on its own: the art packs, the Mixamo clips, UMA and the Blender output are laptop-only (owner, 2026-12-18: no more Git LFS). To set up a working copy from Git plus those folders (or the backup), follow `docs/storage.md`, "A working copy from Git plus the laptop-only folders".

## Build

In the editor: **CRPG → Build → Windows Player** (or **Windows Player With Test DLC**).

From a terminal (Unity closed):

```
"C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -projectPath C:\Users\antho\CRPG ^
  -executeMethod Crpg.Editor.PlayerBuild.BuildWindowsFromCommandLine -logFile build.log
```

Add `-withTestDlc` to ship the test DLC, and `-buildOutput <folder>` to choose the folder.

Each build does the following, in order:
1. Updates the Addressables groups. This writes each pack's archive, which is all of the pack's content files in one text (`Assets/_Project/Generated/PackArchives/<pack id>.json`, ignored by git).
2. Builds the Addressables content.
3. Builds the 64-bit player from the scenes in the Build Settings.

The "Include Test DLC in Builds" setting goes back to what it was afterwards.

| Build | Folder |
|---|---|
| Base game only | `Builds/Windows/Crpg.exe` |
| With the test DLC | `Builds/Windows-TestDlc/Crpg.exe` |

`Builds/` is ignored by git; never commit a build.

## Smoke test

Run the built game with `-smoketest` and a log path:

```
Builds\Windows\Crpg.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -smoketest smoke.log -logFile player.log
```

It plays the route on its own and writes each step to `smoke.log`:
1. Main menu, then Quick Start with the first ready-made character.
2. Arrives in Silverdell on the Ravensmoor road.
3. Walks the party to the mine gate and goes in.
4. Walks up to the first encounter and fights it. The party is played by the enemy AI. After round 6 the fight is ended so the route can go on.
5. Quicksaves.
6. Goes back to the main menu and loads the save with Continue (same scene, same hit points).

The last line is `SMOKE PASS` and the exit code is 0 when every step worked. On failure the last line is `SMOKE FAIL: <reason>` and the exit code is 1; any error or exception logged on the way also counts as a failure.

Saves go to a temporary folder (`%TEMP%\DefaultCompany\CRPG\smoketest-saves`), never to the player's own saves. Without a log path the log goes to the game's persistent data folder (`smoketest.log`).

Last run (2026-12-06), both pack setups:

| Build | Packs | Content items | Result |
|---|---|---|---|
| Base game only | pack.base 0.1.0 | 2500 | Passed: fight won in round 2 |
| With the test DLC | pack.base 0.1.0, pack.test-dlc 0.1.0 | 2504 | Passed: fight won in round 3 |

## The build to share (V-7)
**CRPG > Build > Release Zip** (batch mode: `-executeMethod Crpg.Editor.PlayerBuild.BuildReleaseFromCommandLine`) builds the player without the test DLC into `Builds/ChroniclesOfTellune-TheUnwrittenDoor-<version>-win64/` (X-1), adds `README.txt` (from `docs/release/README.txt`, with `{version}` filled in) and a `Licenses` folder (`LICENSES/ORC-NOTICE.md` and the fonts' OFL texts), and zips it all to `Builds/ChroniclesOfTellune-TheUnwrittenDoor-<version>-win64.zip`. Unity's "DoNotShip" and "DontShip" folders stay out of the zip. It also compiles the small launcher `Chronicles of Tellune.exe` from `Tools/Launcher/` into the folder (HH-15: starting `Crpg.exe` straight from a Windows shortcut can freeze it at start-up, so shortcuts point at the launcher). `Builds/` is git-ignored: never commit the zip.

The version is **Player Settings > Version** (`bundleVersion`, now 0.1.0). It shows on the main menu and is the first line of each log file. In batch mode, `-buildVersion 0.1.10.1` builds with that version without changing `bundleVersion` (it is put back after the build). With `-perftest`, `-perfheroes` swaps the companions for three generated quick-start heroes.

## Frame rate (V-5)
`Crpg.exe -perftest [table.md] -screen-width 1920 -screen-height 1080 -screen-fullscreen 0` takes a four-person party round every story scene at midday. In each scene, at each Quality level with vsync off, it settles for 4 s, then pans the camera in a slow circle for 10 s. It writes a table (average, 1% low and worst frame, draw calls) plus any errors logged on the way, then quits. Without a path, the table goes to the data folder as `perftest.md`.

## Log files (V-5)
The built game writes one log per run to `%USERPROFILE%AppDataLocalLowRoy GamesCRPGLogscrpg-<date>-<time>.log`. It keeps the newest 10. After 4 MB it keeps only warnings and errors. The editor doesn't write these; it keeps to the Console.

## Known issues

- **Fixed in B-2:** a build used to hang at startup. It read each of its 2,500 content files as a separate Addressables asset and released each one at once, which unloaded and reloaded the bundle every time; a synchronous wait on a bundle that is still unloading never finishes. Packs now ship as one archive each and stay loaded until reading ends. Content loads in about 0.2 s.
- The build is about 133 MB, mostly the engine and URP shaders.
- Building changes a few URP settings assets and adds a define to `ProjectSettings.asset`; these changes are reverted rather than committed.
- The company name is still Unity's default ("DefaultCompany"), so saves and logs sit under `%USERPROFILE%\AppData\LocalLow\DefaultCompany\CRPG`.
- Scenes, art and Yarn scripts aren't in pack groups yet: they are built into the player (see `docs/content-packs.md`).
