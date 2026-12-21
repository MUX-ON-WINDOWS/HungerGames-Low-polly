# AGENTS.md — Permanent Development Instructions

These rules apply to every contributor (human or AI agent) working on this project.

## Project
- Original 3D stylized low-poly **arena survival** game (codename **ARENA**, final title TBD).
- Inspired by competitive survival fiction, but **no copyrighted names, characters, maps or assets** are used.
- Engine: **Unity 6.7 LTS (6000.7.1f1)**, C#, **URP 17.7**, **Input System 6.7**, Windows PC, **first person** (changed from third person on 2026-12-20 at the owner's request).

## Communication
- Talk to the project owner in **Dutch**.
- Write all **code, comments and technical documentation in English**.

## Working rules
1. Inspect the existing project before changing anything.
2. Work directly in the Unity project; create real files instead of pasting snippets.
3. Automate repetitive editor tasks with Editor scripts (see `Assets/_Project/Scripts/Editor`).
4. Use procedural placeholder assets until final art exists.
5. Avoid deprecated Unity APIs and unnecessary dependencies. Verify APIs against the installed Unity version.
6. Preserve `.meta` files. Never touch `Library/`, `Temp/`, `Logs/`, `UserSettings/`.
7. Ask before deleting important files or installing packages. Never download paid or copyrighted assets.
8. Fix compilation errors before continuing.
9. Never claim a test succeeded unless it was actually performed.
10. Work on **one development phase at a time** and wait for approval before starting the next phase.
11. Keep `README.md`, `ROADMAP.md`, `CHANGELOG.md`, `ARCHITECTURE.md`, `GAME_DESIGN.md` up to date.

## Folder rules
- All project content lives under `Assets/_Project/` (see ARCHITECTURE.md for the full tree).
- Third-party content (if ever approved) goes under `Assets/ThirdParty/<Vendor>/`.
- Generated placeholder content lives in `Art/Models/Generated`, `Art/Materials/Prototype` and `Prefabs/*`;
  it is created by **Arena > Setup** and may be regenerated at any time.

## Coding conventions (C#)
- **Namespaces** mirror assemblies and folders: `Arena.Core.*`, `Arena.Gameplay.*`, `Arena.Services.*`, `Arena.UI.*`, `Arena.EditorTools.*`.
  - Never name a namespace `Input`, `Camera`, `Debug` or `Editor` (they shadow Unity types). In UI code with `using UnityEngine.UIElements`, write `UnityEngine.Cursor` (UI Toolkit also has a `Cursor` type).
- **Naming**
  - Types, methods, properties, events, public fields: `PascalCase`.
  - Private fields: `_camelCase`. Constants: `PascalCase`. Locals/parameters: `camelCase`.
  - Interfaces: `IName`. Event payload structs end with `Event` and implement `IGameEvent`.
- **Unity specifics**
  - Expose tunables with `[SerializeField] private` fields, not public fields. Add `[Tooltip]` for non-obvious values.
  - Use `[Min]`, `[Range]` and `OnValidate()` to keep data valid.
  - Put shared tuning data in **ScriptableObjects** (e.g. `CharacterMotorSettings`).
  - Cache component references in `Awake`; no `GetComponent`/`Find` in `Update`.
  - No `FindObjectOfType`/`GameObject.Find` in gameplay code; use serialized references, the EventBus or the ServiceLocator.
  - Use non-allocating physics queries (`*NonAlloc`) in per-frame code.
  - Use frame-rate independent smoothing: `1 - Mathf.Exp(-sharpness * deltaTime)`.
  - Gameplay code never reads devices directly; it reads `PlayerInputReader` (or another input source).
  - Use `[DisallowMultipleComponent]` and `[RequireComponent]` where appropriate.
- **Style**: 4 spaces, Allman braces, always use braces, one type per file (small related structs may share), file name = type name.
- **Language level**: C# 9 (Unity). Do not use C# 10+ features (`with` on structs, `record struct`, file-scoped namespaces, global usings).
- **Asset naming prefixes**: `PF_` prefab, `M_` material, `SM_` mesh, `T_` texture, `SO`/`CMS_` scriptable data, `VP_` volume profile, `URP_` pipeline assets, `SFX_`/`MUS_` audio.
- **Multiplayer readiness**: keep simulation (motor, stats, match rules) separate from input and presentation
  so it can later run server-authoritative.
