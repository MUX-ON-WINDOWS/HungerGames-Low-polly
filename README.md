# ARENA — Low-Poly Arena Survival (codename)

An original first-person, stylized low-poly arena survival game for Windows PC.
24 participants enter a natural arena, gather resources, survive the environment and a shrinking play area.
The last one standing wins.

> Status: **Phase 2 — Main menu, customization, friends, matchmaking and a randomized arena** (awaiting play-test). See [ROADMAP.md](ROADMAP.md).

## Requirements
- **Unity 6.7 LTS — 6000.7.1f1** (installed via Unity Hub), Windows 10/11.
- Packages (declared in `Packages/manifest.json`, installed automatically by Unity):
  Universal RP 17.7.0, Input System 6.7.0, uGUI 2.7.0, Test Framework 1.9.0, IDE integrations.

## First-time setup
1. Finish installing **Unity 6000.7.1f1** in Unity Hub.
2. Unity Hub → **Projects → Add → Add project from disk** → select this folder
   (the folder that contains `Assets`, `Packages`, `ProjectSettings`).
3. Open the project. The first import takes several minutes.
4. If Unity says the project must switch to the **Input System** and restart: click **Restart Unity** / **Yes**.
   (Manual alternative: Edit → Project Settings → Player → Other Settings → Active Input Handling → *Input System Package (New)*.)
5. When the dialog **"Arena — First-time setup"** appears, click **Run setup**.
   (Or later: menu **Arena → Setup → Run Full Prototype Setup**.)
6. The scene `Assets/_Project/Scenes/MainMenu.unity` opens. Press **Play**.

## How to play (Phase 2)
1. In the **main menu**, customize your character on the left (changes are saved automatically) and drag the
   character in the middle to rotate it. Add friends by name on the right.
2. Choose **Free For All** and click **FIND MATCH**. After a short (simulated) search the arena loads.
3. Every match has a different seed, so buildings, obstacles and nature are placed differently each time.
4. Press **Esc** in the arena for the match menu (Resume / Leave match).

> Friends and matchmaking are **local/offline** for now. Online play needs Unity Gaming Services packages, which will
> only be installed with the owner's approval.

Other scenes: **Arena → Open Arena Scene** (starts a match directly with a random seed) and
**Arena → Open Prototype Scene** (movement test course).

## Controls (prototype)
| Action | Keyboard & mouse | Gamepad |
|---|---|---|
| Move | WASD / arrow keys | Left stick |
| Look | Mouse | Right stick |
| Sprint (forward only) | Left Shift (hold) | Left stick press |
| Jump | Space | A / Cross |
| Crouch (toggle) | Left Ctrl or C | B / Circle |
| Punch (alternating hands) | Left mouse button | Right trigger |
| Grab / interact | E | X / Square |
| Match menu (arena) / release cursor (prototype) | Esc | Start |
| Toggle debug overlay | F1 | — |

## Troubleshooting
- **Cannot walk or look around:** the project still uses the old Input Manager. Run **Arena → Setup → 3. Enable Input System** and restart Unity.
- **Old third-person camera still in the scene / no main menu:** run **Arena → Setup → Run Full Prototype Setup** to rebuild everything.
- **Main menu shows no buttons:** check that `MainMenuUI` has a UIDocument with `PS_Arena` and `MainMenu.uxml`; rerun the setup.
- **Reset your profile:** delete `profile.json` in `%USERPROFILE%\AppData\LocalLow\<company>\<product>`.

## Project layout
See [ARCHITECTURE.md](ARCHITECTURE.md). All game content lives in `Assets/_Project/`.

## Documentation
- [AGENTS.md](AGENTS.md) — development rules and coding conventions
- [GAME_DESIGN.md](GAME_DESIGN.md) — game design document
- [ARCHITECTURE.md](ARCHITECTURE.md) — technical architecture
- [ROADMAP.md](ROADMAP.md) — phases and progress
- [CHANGELOG.md](CHANGELOG.md) — completed changes

## Note about OneDrive
This folder is inside OneDrive. Unity's `Library/` folder contains many thousands of files that change constantly;
syncing them slows Unity down and can cause file-lock errors. Recommended: move the project to a folder outside
OneDrive (e.g. `C:\Dev\Arena`), or pause OneDrive sync while working.
