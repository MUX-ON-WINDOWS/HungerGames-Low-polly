# Roadmap

Legend: ✅ done · 🔄 in progress · ⏳ planned · ⏸ waiting for approval

| # | Phase | Status |
|---|---|---|
| 1 | Project foundation | ✅ |
| 2 | Main menu, character customization, friends, matchmaking (FFA), randomized arena | 🔄 Built — awaiting play-test |
| 3 | Character animations (rigged low-poly arms + full body for shadows/multiplayer, Animator) | ⏳ |
| 4 | Interaction system (interactables, prompts, pickup) | ⏳ |
| 5 | Low-poly arena (terrain, biomes, POIs, water, caves) | ⏳ |
| 6 | Inventory and resource systems | ⏳ |
| 7 | Survival mechanics (hunger, thirst, health, crafting, equipment, weather effects) | ⏳ |
| 8 | Artificial intelligence (NavMesh, AI brains, difficulty) | ⏳ |
| 9 | Match management (lobby, countdown, spawning, zone, spectator, victory, stats) | ⏳ |
| 10 | User interface (menus, settings, HUD, inventory UI, loading) | ⏳ |
| 11 | Audio and visual effects (day/night, weather, VFX, audio) | ⏳ |
| 12 | Online multiplayer | ⏳ |
| 13 | Optimization | ⏳ |
| 14 | Final testing and release preparation | ⏳ |

## Phase 1 — Project foundation
- [x] Inspect project (empty repository; Unity 6000.7.1f1 still downloading in Unity Hub)
- [x] Professional folder structure (`Assets/_Project/...`)
- [x] Project documentation (AGENTS, GDD, ROADMAP, CHANGELOG, README, ARCHITECTURE)
- [x] Coding conventions (AGENTS.md, `.editorconfig`)
- [x] Package manifest (URP 17.7, Input System 6.7, uGUI, Test Framework), `.gitignore`, `.gitattributes`
- [x] Assembly definitions: `Arena.Core`, `Arena.Gameplay`, `Arena.Editor`
- [x] Core architecture: `ServiceLocator`, typed `EventBus`
- [x] Input actions asset (keyboard/mouse + gamepad) and `PlayerInputReader`
- [x] `CharacterMotor` (walk, sprint, jump w/ coyote time + buffer, crouch w/ headroom check), `Stamina`
- [x] `ThirdPersonOrbitCamera` (smooth orbit, zoom, collision)
- [x] Editor automation: URP setup, placeholder meshes/materials, player + camera prefabs, prototype scene
- [x] Open the project in Unity 6000.7.1f1 — compiled without errors; setup ran successfully
- [x] Fix: input did not work (project used the old Input Manager) — auto-switch to the Input System
- [x] Switch to first person with procedurally animated arms (owner request)
- [x] Play-test: movement works, 55° ramp is not walkable (confirmed by the owner)

## Phase 2 — Menu, customization, friends, matchmaking, randomized arena
Phase 2 was redefined by the owner (originally "movement & camera polish", which moves to a later polish pass).
- [x] Assemblies `Arena.Services` (profile, friends, matchmaking) and `Arena.UI` (UI Toolkit controllers)
- [x] Local player profile (JSON in `Application.persistentDataPath`): name, appearance, friends
- [x] Character appearance data (`CharacterAppearance`, `CharacterCustomizationCatalog`) + applier (MaterialPropertyBlocks)
- [x] Procedural low-poly character body with headwear/backpack options (player shadow body, menu preview)
- [x] Main menu scene: customization, live preview (turntable), friends list, Free For All matchmaking
- [x] `MatchSettings` / `MatchSession` / `MatchBootstrap` (seeded match start, spawn on one of 24 pads)
- [x] Generated structures (houses, shed, ruined house, watchtower, well, ruins), obstacles and nature props
- [x] Seed-based `ArenaWorldGenerator` + `WorldGenerationProfile` asset — new layout every match
- [x] Arena scene (240 m terrain, boundary), in-game HUD and Esc menu
- [x] Compiled outside Unity with Unity's Roslyn compiler (all five assemblies, no errors)
- [x] Fix: invisible UI / empty arena (scene references lost after `NewScene`)
- [x] Larger start area (spawn ring 24 m) with a central loot cache and `LootSpawnPoint` markers
- [ ] **Run the setup in Unity and play-test** (menu → find match → arena)
- [ ] Online services (accounts, real friends/presence, invites, online matchmaking) — needs **Unity Gaming Services
      packages** (Authentication, Friends, Lobby/Matchmaker); requires the owner's approval to install. The game talks to
      `IFriendsService` / `IMatchmakingService` interfaces, so online versions can replace the local ones without UI changes.

## Next phase proposal
Phase 3 — character animations (rigged arms/body) **or** Phase 4 — interaction system, as the owner prefers.
