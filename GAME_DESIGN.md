# Game Design Document — ARENA (codename)

_Living document. Last updated: Phase 1._

## 1. High concept
A **first-person**, stylized low-poly **survival competition**. Twenty-four participants are released into a vast,
beautiful but dangerous natural arena. They scavenge, craft, adapt to weather and day/night, avoid or confront
each other, and are pushed together by a shrinking play area. **The last participant standing wins.**

- **Genre:** Arena survival / battle-royale-lite with survival-sim depth
- **Platform:** Windows PC (keyboard & mouse, gamepad)
- **Mode:** Single-player vs. AI first; online multiplayer later
- **Perspective:** First person with visible, animated arms (changed from third person on 2026-12-20).
  A third-person orbit camera remains available for spectator mode.
- **Match length target:** 20–30 minutes
- **Tone:** Tense, atmospheric, beautiful — nature is both refuge and threat

## 2. Design pillars
1. **Survive the place, not only the people.** Hunger, thirst, cold, storms and night matter as much as rivals.
2. **Every match tells a story.** Randomized resources, weather and events create unique runs.
3. **Read the land.** Clear low-poly shapes and lighting make terrain, paths and danger readable at a glance.
4. **Smart choices over twitch skill.** Positioning, timing and resource management beat raw aim.

## 3. Core loop
**Explore → Gather → Craft/Equip → Survive the environment → Outlast rivals → Reposition as the zone closes.**

## 4. Match structure
| Phase | Description |
|---|---|
| Lobby | Choose difficulty, character look, settings. |
| Countdown | Participants stand on 24 spawn pads around the **central starting area** (supply cache in the middle). Leaving early is not possible. |
| Opening rush | Risky dash to the central supplies, or flee to the wilderness. |
| Exploration | Gather, craft, find points of interest, settle a hideout. |
| Closing zone | The playable area shrinks in stages; outside it, the participant takes increasing damage. |
| Final confrontation | Small final area, few survivors. |
| Victory | Last participant wins; statistics screen. When eliminated, the player can spectate. |

## 5. Participants
- **24 per match** (1 player + 23 AI in single-player).
- Shared character model with stats: **Health, Stamina, Hunger, Thirst, (later) Body temperature**.
- Movement: walk, sprint forward (stamina), jump, crouch (quieter, lower profile), interact.
- First-person view model: arms are always visible and react to walking, sprinting, looking, jumping,
  landing, punching and grabbing. Tools and weapons will later be held in these hands.

## 6. Survival systems (planned)
- **Inventory:** slot/weight based, quick bar.
- **Resources:** wood, stone, fibers, berries, mushrooms, water sources, meat, scrap, cloth.
- **Food & water:** meters decay over time and faster when sprinting or in heat; starvation/dehydration drain health.
- **Crafting:** simple recipes (bandage, spear, waterskin, torch, snare, shelter).
- **Equipment:** tools, light melee weapons, bows (later), clothing for temperature.
- **Supply crates:** central cache at start + periodic airdropped crates announced to all.

## 7. World
- One large handcrafted-plus-procedural arena (target ~1.5 × 1.5 km) surrounded by impassable cliffs.
- Biomes: dense forest, meadows, mountains & cliffs, rivers and a lake, swamp edge.
- Points of interest: abandoned village, ancient ruins, underground caves, watchtowers, old mine.
- **Randomized resource spawns** per match from weighted spawn tables.
- **Environmental challenges:** storms, fog banks, cold nights, flooding river, rockslides, wildlife (later).
- **Day/night cycle** (a match spans roughly one day) and **dynamic weather**.

## 8. AI participants
- Navigation via NavMesh; behavior via a utility-AI or behavior tree "brain" that feeds the same `CharacterMotor` as the player.
- Needs-driven: seek food/water/shelter, loot, avoid danger, flee or fight based on personality.
- Difficulty levels change perception, decision quality, aggression and reaction time.

## 9. Art direction
- **Stylized low-poly**: faceted (flat-shaded) geometry, mostly flat colors, very few textures.
- **Limited, harmonious palettes** per biome; warm sun vs. cool shadows; atmospheric fog for depth.
- Readable silhouettes: tall dark pines vs. round bright broadleaf trees vs. grey rocks.
- Dynamic lighting, day/night, volumetric-looking fog via fog + post-processing.
- UI: modern and minimal, thin lines, generous spacing, few colors.
- Performance first: GPU instancing, static batching, LODs and shared materials.

## 10. Audio direction (planned)
Ambient nature beds per biome and time of day, sparse musical stingers for events (zone shrinking, elimination),
diegetic sounds carry gameplay information (footsteps, rustling bushes).

## 11. UI
**Main menu (Phase 2, implemented):** three columns on top of a live 3D preview of the player's character.
- *Customize* (left): display name (3–16 letters, digits, space, `_`, `-`), skin tone, top, pants, headwear
  (none, short hair, hood, cap, bandana) + headwear color, backpack (none, satchel, large pack), "Randomize".
  Every change is saved immediately to the local profile. Drag the preview to rotate the character.
- *Friends* (right): add by name, remove, presence dot and an Invite button (disabled until online services exist).
- *Play* (center): game mode (only **Free For All** for now) and **FIND MATCH** → matchmaking overlay with cancel.

**In-game (Phase 2, implemented):** small HUD (mode + match timer, world seed), crosshair, Esc menu (Resume / Leave match).

Planned: settings (graphics, audio, keybinds), pause menu, inventory, HUD (health, stamina, hunger, thirst,
compass, zone timer, participants remaining), loading screens, spectator UI, victory/stat screens.

## 12. Multiplayer (future)
Online matches, private lobbies, matchmaking, server-authoritative match logic and network synchronization.
Architecture rule from day one: simulation separated from input and presentation.

## 13. Game modes
| Mode | Rules |
|---|---|
| **Free For All** | Up to 24 participants, every participant for themselves, last one standing wins. (Phase 2: the arena, spawning and randomized world exist; combat/elimination arrive in later phases.) |

## 14. Randomized arena (Phase 2)
Every match gets a **seed**; the same seed always produces the same layout (needed later so all clients in an
online match build an identical world). The world generator places, in this order:
1. **Points of interest** — villages (2–6 houses, shed, ruined house around a well), ruins (altar, arch, pillars,
   broken walls), watchtowers with a ramp, single homesteads. Doors face the site center.
2. **Obstacles** — fences, stone walls, fallen logs, barricades, crate stacks, boulders.
3. **Nature** — pine, broadleaf and dead trees, rocks, stumps, bushes, grass and flowers (bushes/grass/flowers have no collision).
Rules: nothing inside the start area (16 m), slope limits per rule, minimum spacing, structures sunk slightly into
the ground. All numbers live in the `WGP_Arena` asset (`Assets/_Project/Data/World`).
**Start area:** 24 spawn pads in a ring of 24 m radius around a central stone platform with the **loot cache**
(best loot in the middle, good loot at the surrounding crates and weapon racks, common loot at the platform edge).
Every participant has to cross ~20 m of open ground to reach it: high risk, high reward. Loot points are
`LootSpawnPoint` markers; actual items arrive with the equipment/inventory phases.
The arena is 240 × 240 m with a flat center, hills and a raised rim; an invisible boundary keeps players inside.

## 15. Phase 1 prototype content
- Low-poly test arena (180 × 180 m) with flat center and rolling hills.
- Central start platform with **24 spawn pads** and a placeholder supply cache.
- Movement test course: ramps (15°/30°/45°/55°), stairs, jump boxes, crouch tunnel, camera-collision wall and pillars.
- Small ruins point of interest, scattered pine/broadleaf trees and rocks.
