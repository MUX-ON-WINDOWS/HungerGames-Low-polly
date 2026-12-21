# Technical Architecture

_Last updated: Phase 2._

## 1. Technology
| Item | Choice |
|---|---|
| Engine | Unity 6.7 LTS (6000.7.1f1) |
| Render pipeline | URP 17.7 (Forward, HDR, MSAA 4x, ACES tonemapping) |
| Input | Input System 6.7 (action asset, no `PlayerInput` component) |
| Language | C# 9 |
| Target | Windows x64 |
| Camera | Custom first-person rig with URP overlay camera for the arms; orbit camera kept for spectating |

## 2. Folder structure
```
Assets/_Project/
├── Art/
│   ├── Materials/Prototype/   generated flat-color URP materials (M_*)
│   ├── Models/Generated/      generated low-poly meshes (SM_*)
│   ├── Shaders/  Textures/
├── Audio/Music/  Audio/SFX/
├── Data/Characters/           CMS_Default (motor tuning), CustomizationCatalog
├── Data/World/                WGP_Arena (world generation profile)
├── Prefabs/
│   ├── Characters/            PF_Player, PF_CharacterPreview
│   ├── Cameras/               PF_ThirdPersonCamera
│   ├── Environment/           PF_Tree_*, PF_Rock_*
│   ├── Structures/            PF_House_*, PF_Shed, PF_Watchtower, PF_Well, PF_Ruin_*
│   ├── Obstacles/             PF_Fence, PF_StoneWall, PF_FallenLog, PF_Barricade, PF_CrateStack, PF_Boulder
│   └── Nature/                PF_Tree_Dead, PF_Stump, PF_Bush, PF_GrassTuft, PF_Flowers
├── Scenes/                    MainMenu.unity (index 0), Arena.unity, Prototype.unity
├── Scripts/
│   ├── Runtime/Core/          Arena.Core      — engine-agnostic-ish foundation (services, events)
│   ├── Runtime/Gameplay/      Arena.Gameplay  — input, characters, appearance, camera, arms, match, world generation
│   ├── Runtime/Services/      Arena.Services  — player profile, friends, matchmaking (local implementations)
│   ├── Runtime/UI/            Arena.UI        — UI Toolkit controllers (main menu, in-game)
│   ├── Editor/                Arena.Editor    — setup automation & tools (editor only)
│   └── Tests/                 (Phase 2+) EditMode/PlayMode tests
├── Settings/
│   ├── Input/                 ArenaInputActions.inputactions
│   └── Rendering/             URP_PC, URP_PC_Renderer, VP_Prototype
└── UI/                        UI Toolkit: Themes (TSS, PS_Arena), Shared (USS), MainMenu, InGame (UXML + USS)
```

## 3. Assemblies
```
Arena.Core ◄── Arena.Gameplay ◄── Arena.Services ◄── Arena.UI
                    ▲                                   ▲
                    └──────── Arena.Editor (Editor only, references all of them + URP, Input System, uGUI)
```
- `Arena.Services` depends on Gameplay only for shared data types (`CharacterAppearance`, `MatchSettings`).
  Gameplay never references Services: it reads the local look through the `IPlayerAppearanceSource` interface
  registered in the `ServiceLocator`.
- `Arena.Core` has no gameplay knowledge. Future: save system, settings, scene loading, time/match clock.
- `Arena.Gameplay` contains all runtime gameplay. Will likely split later into `Arena.Survival`, `Arena.AI`, `Arena.Match`, `Arena.UI`.
- Assemblies keep compile times low and dependencies explicit.

## 4. Core patterns
- **EventBus&lt;T&gt;** (`Arena.Core.Events`): typed, decoupled global events (`struct : IGameEvent`).
  Example: `LocalPlayerSpawnedEvent` lets the camera bind to the player without a direct reference.
- **ServiceLocator** (`Arena.Core.Services`): registry for truly global services (audio, match manager, settings).
  Cleared automatically on play-mode start.
- **ScriptableObject data**: tuning lives in assets (`CharacterMotorSettings`) so designers can create variants.
- **Serialized references first**: scene/prefab wiring uses `[SerializeField]`; no `Find` calls in gameplay code.

## 5. Character pipeline
```
[Device] → Input System → PlayerInputReader ─┬─► FirstPersonLook (yaw/pitch, -75)
                                              │
                                              ├─► PlayerCharacterController ─► CharacterInputState ─► CharacterMotor ─► CharacterController
[Future] AI Brain / Network input ────────────┘                                         ▲
                                                                       Stamina ◄────────┘ (sprint drain, jump cost)
CharacterBodyAdjuster: syncs placeholder visual + camera pivot with crouch height
FirstPersonCameraEffects: head bob / landing dip / sprint FOV (LateUpdate)
FirstPersonArmsAnimator: procedural arm animation (LateUpdate)
ThirdPersonOrbitCamera: spectator / debug camera (not used by the player prefab)
```

### Player prefab hierarchy (first person)
```
PF_Player   CharacterController, PlayerInputReader, Stamina, CharacterMotor, FirstPersonLook,
│           PlayerCharacterController, CharacterBodyAdjuster
├── Visual              placeholder body (ShadowsOnly: casts a shadow, invisible to the player)
└── CameraPivot         pitch (FirstPersonLook) + height (CharacterBodyAdjuster)
    └── CameraHolder    FirstPersonCameraEffects
        └── Main Camera Base camera, culls the ViewModel layer, stack = [ViewModelCamera]
            ├── ViewModelCamera   Overlay camera, renders only the ViewModel layer (fixed 60° FOV, no clipping)
            └── ViewModel         FirstPersonArmsAnimator
                ├── RightArm      shoulder pivot → Sleeve, Cuff, Hand (Palm, Fingers, Thumb)
                └── LeftArm
```
- `CharacterMotor` is **input-agnostic**: anything that produces a `CharacterInputState` can drive it
  (player, AI, replay, network). This is the main hook for Phase 8 (AI) and Phase 12 (multiplayer).
- Execution order: `PlayerInputReader` (-100) → `FirstPersonLook` (-75) → `PlayerCharacterController` (-50) → `CharacterMotor` (0) → camera effects and arms (`LateUpdate`).
- In first person the controller sends `FacingDirection` = view yaw, so the body turns exactly with the mouse.
- Motor features: camera-relative movement, exponential acceleration smoothing, air control, sprint with stamina
  and exhaustion, jump with coyote time and jump buffering, crouch with head-room check, ceiling bump.

## 6. Camera
`ThirdPersonOrbitCamera`: yaw/pitch orbit with separate mouse (deg/pixel) and gamepad (deg/s) sensitivities,
frame-rate independent smoothing, scroll zoom, over-the-shoulder offset, sphere-cast collision that pulls in
instantly and eases back out. Auto-binds to the local player through `LocalPlayerSpawnedEvent`.

## 7. Editor automation
Menu **Arena > Setup**:
| Item | Does |
|---|---|
| Run Full Prototype Setup | URP setup → assets & prefabs (player, preview, structures, obstacles, nature) → world profile → Prototype, MainMenu and Arena scenes → build settings |
| 1. Configure URP Only | creates `URP_PC` + renderer, assigns as default pipeline, linear color space |
| 2. Regenerate Prefabs And Materials Only | rebuilds generated meshes, materials and prefabs **in place** (GUIDs preserved) |
| Arena > Open Main Menu / Arena / Prototype Scene | opens that scene |

Generated assets are overwritten in place (`EditorUtility.CopySerialized`) so references never break.
`CMS_Default` (motor tuning) is never overwritten once it exists.

## 8. Phase 2 systems

### Services (`Arena.Services`)
`GameServices` registers at `RuntimeInitializeOnLoadMethod(BeforeSceneLoad)`:
| Interface | Implementation (now) | Later (needs approval) |
|---|---|---|
| `PlayerProfileService` (+ `IPlayerAppearanceSource`) | JSON file `profile.json` in `persistentDataPath` | cloud save |
| `IFriendsService` | `LocalFriendsService` (stored in the profile, presence Unknown) | UGS Friends |
| `IMatchmakingService` | `LocalMatchmakingService` (simulated search → random seed) | UGS Lobby/Matchmaker or own backend |

### Scene flow
```
MainMenu ──FIND MATCH──► IMatchmakingService.MatchFound(MatchSettings) ──► MatchSession.Begin ──► load "Arena"
Arena: MatchBootstrap.Start ─► ArenaWorldGenerator.Generate(seed) ─► spawn PF_Player on a seeded spawn pad
       ─► MatchStartedEvent (HUD) ; Esc menu "Leave match" ─► MatchSession.End ─► load "MainMenu"
```
Starting the Arena scene directly works too: `MatchSession.GetOrCreate()` makes random FFA settings.

### Character appearance
`CharacterAppearance` stores indices into `CharacterCustomizationCatalog`. `CharacterAppearanceApplier` tints renderer
groups (skin, outfit, pants, headwear) with `MaterialPropertyBlock`s on one shared white material, and toggles
headwear/backpack option objects. `LocalPlayerAppearance` applies the profile's look to the player at spawn.

### World generation
`ArenaWorldGenerator.Generate(seed)` uses `System.Random(seed)` only (never `UnityEngine.Random`), so a seed always
produces the same layout. Ground heights come from `Collider.Raycast` on the terrain collider. Circular footprints
prevent overlaps; non-blocking scatter (grass, bushes, flowers) skips footprint registration. Generated content is
combined with `StaticBatchingUtility.Combine` (all generated meshes are readable for this reason).

## 9. Rendering & performance guidelines
- Flat-shaded meshes with shared materials and GPU instancing enabled.
- Environment objects marked **Batching static**; generated match content is combined at runtime with `StaticBatchingUtility`.
- Fog (exponential squared) + light post-processing (ACES, bloom, color adjustments, vignette).
- Later: LOD groups, occlusion culling bake, GPU Resident Drawer evaluation, quality tiers.

## 10. Multiplayer readiness (Phase 12)
- Keep simulation deterministic-friendly and separate from presentation.
- All gameplay input already flows through `CharacterInputState` structs, which can be serialized and sent to a server.
- Match rules will live in a server-authoritative `MatchManager` service; clients only predict their own motor.

## 11. Known risks / open items
- Friends and matchmaking are local stand-ins; online versions need UGS packages (owner approval required).
- Arms are procedural placeholders; Phase 3 replaces them with a rigged model + Animator (same component API: `PlayPunch`, `PlayGrab`).
- The *Active Input Handling* setting must be *Input System*; the editor tooling enforces this on load.
- Project currently lives inside OneDrive; moving it out is recommended.
