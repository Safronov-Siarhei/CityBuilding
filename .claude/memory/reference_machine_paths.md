---
name: reference-machine-paths
description: "Where the tools live on each of the user's machines: the G: machine (since 2026-10-20) and SAFRON_AI_BOOK (project on D:, set up 2026-12-05)."
metadata:
  node_type: memory
  type: reference
  originSessionId: 0f587829-fe18-4bb5-a5b7-742486c4675e
  modified: 2026-10-21T07:02:34.008Z
---

Since 2026-10-20 the user works on a new machine:
- Project: G:\Fork\CityBuilding (memory folder G--Fork-CityBuilding). Scripts and old notes still say D:/Fork/CityBuilding -- use G: instead.
- Blender 5.2.2: G:\SteamLibrary\steamapps\common\Blender\blender.exe (Steam install, not on PATH).
- Unity 6000.5.4f1: D:\unity\6000.5.4f1\Editor\Unity.exe (also 6000.1.4f1, 6000.3.5f2 there).
- The .blend files live on the user's Google Drive, synced across their devices: H:\Другие компьютеры\Ноутбук\blender projects\Buildings3D (Buildings-Size1.blend, Buildings-Size1-Models.blend, maps). The user (2026-10-21): "меняй сразу на гугл драйве" -- run Blender on the H: files directly, no local copies. Claude MAY now edit Buildings-Size1.blend placeholders there too (Gate1 is 1x1, FortifiedGate1 1x3 since 2026-10-21; previous versions kept as .blend1). Export: `blender --background "<H:>/Buildings-Size1-Models.blend" --python export_fbx.py -- G:/Fork/CityBuilding <Names>`.

See [[project_current_state]], [[feedback_batchmode_workflow]].
- Push works since 2026-10-20 10:00: the user re-signed git in via Git Credential Manager (the old cached login SAFRONOV277 got 403). If a push hangs, a "Connect to GitHub" GCM window is waiting behind other windows.
- Claude in Chrome works here after the user signed the extension in with the app's account (2026-10-20). Localization tab: data ends at row 266+ (append below the last; ctrl+Down from A2 finds it); read cells via #t-name-box and #t-formula-bar-input.
- Tools/research/run.ps1 -Steps setup,setup,editmode,playmode [-Filter X] [-Graphics] finds Unity itself; warm runs: setup ~30-45 s, EditMode ~10 s, PlayMode ~4 min.
- PlayMode flakes (2026-10-20): Map1-based tests fail one at a time in full runs (a different one each run: StorageAndUpgradeTests.Photograph_TheBuildingLevels, AuthoredModelTests.Photograph_TheAuthoredBuilding, PrisonerCageTests.AnOrcWithNoSoldierToFightKillsAPrisoner) and pass alone -- order-dependent, not caused by the map work.
- Since 2026-11-11 a copy of that Blender folder is in the repo at `Blender/` (Tools/blend_sync.py keeps it in step; .blend1 backups skipped).

**Machine SAFRON_AI_BOOK (set up 2026-12-05), project at D:\Fork\CityBuilding (memory folder D--Fork-CityBuilding):**
- Git 2.56.1 `C:\Program Files\Git\cmd\git.exe` and Python 3.12.10 `%LOCALAPPDATA%\Programs\Python\Python312\python.exe` (+ numpy, pillow, opencv-python, scipy, requests) installed by winget 2026-12-05. A shell opened before that has a stale PATH: re-read it from the registry.
- The D: disk came from another Windows: git needed `safe.directory D:/Fork/CityBuilding` (set globally). Git identity set globally by Fork: `Siarhei Bareika` + the work email of the history.
- Smart App Control is ON: blocks Burst JIT dlls in setup (error 4551), setup still exits 0 (first cold setup 451 s). See build-and-test card.
- Blender 5.2.2: `D:\SteamLibrary\steamapps\common\Blender\blender.exe`.
- Fork 2.25.0 (the user's git GUI): `%LOCALAPPDATA%\Fork\current\Fork.exe` (winget 2026-12-05).
- Unity 6000.5.4f1 + Android (OpenJDK/SDK/NDK): `C:\Program Files\Unity\Hub\Editor\6000.5.4f1` (Hub CLI 2026-12-05; run.ps1 finds it). No `UNITY_EXE` variable here. Hub is an old copy at `D:\unity\Unity Hub\Unity Hub.exe` (from the previous Windows; its `unityhub://` handler had to self-heal, sign-in worked after a retry). License: `%LOCALAPPDATA%\Unity\licenses\UnityEntitlementLicense.xml`.
- Google Drive for desktop (winget 2026-12-05) mounts as G: (English UI): the Blender working folder is `G:\Other computers\Ноутбук\blender projects\Buildings3D` (blend_sync.py finds it). On 2026-12-05 it lacked 3 files the repo has: Map-M2.blend, Map-M3.blend, Islands\Isl-campaign1.blend. No `TELEGRAM_BOT_TOKEN`.
- Upload key copied here 2026-12-05: `D:\Keys\citycraft-upload.jks`; user env CB_KEYSTORE / CB_KEY_ALIAS (`upload`) / CB_KEYSTORE_PASS / CB_KEY_PASS set (passwords by the user). keytool (Unity's OpenJDK, `-storepass:env CB_KEYSTORE_PASS`) opens it, SHA-1 F9:9E:...:2D:41 = the one in Design/store/PLAY_BILLING_AND_GAMES.md. The Claude app needs a restart to see new user env vars (re-read them from the registry meanwhile).
- Claude Code itself runs from `%LOCALAPPDATA%\Claude-Data\claude_pzs8sxrjxfjjc\claude-code\<ver>\...\claude.exe` (the app is an MSIX package).

- GitHub push (2026-12-07): boreikos-gif was given Write on Safronov-Siarhei/CityBuilding; on a new machine the first push needs a Git Credential Manager sign-in (a push without it hangs silently).
