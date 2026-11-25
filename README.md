# Turkic Roguelite Prototype

A first-person action roguelite inspired by Turkic mythology, built in Unity.
Leave the safe camp (**Oba**), fight through the rooms of the underworld (**Tamu**), face the boss, and return — or die trying.

> **Status:** Greybox prototype. Core movement, combat and the run loop are playable; most art is still primitive shapes, with the first Blender models (bow and arrow) in place.

---

## Core Loop

```
Oba ──► Room 1 ──► Room 2 ──► Boss Room ──► Oba
 (hub)    │           │           │
          └───────────┴───────────┴── death ──► Oba
```

- **Oba** — the hub. Enter the portal to start a run.
- **Tamu rooms** — a few short waves per room. Clearing a room opens the exit door.
- **Health carries between rooms** (Hades-style), so every hit matters.
- **Difficulty scales with depth** — more enemies, more health, more speed.
- **Death or victory** returns you to Oba.

## Features

**Movement**
- Acceleration / deceleration with instant direction changes
- Jump with coyote time and jump buffering
- Dash (tap Shift) and sprint (hold Shift) on the same key
- Slide-off logic so the player can't stand on enemies' heads

**Combat — Turkish composite bow**
- Hold to draw, release to fire; damage and arrow speed scale with draw
- Perfect full-draw bonus, aim zoom and slowed movement while drawing
- Physical arrows with gravity and swept raycasts (no tunneling); arrows stick into surfaces and enemies
- V-shaped bowstring driven by tip anchors

**Game feel**
- Trauma-based camera shake (Perlin noise), FOV kick on dash/sprint, head bob, landing dip
- Hit stop, red damage flash, low-health pulse, invulnerability frames
- Telegraphed enemy attacks (wind-up colour) and telegraphed spawns

**Enemies & arena**
- NavMesh chasers with hit stun, knockback and gib death effect
- Arena with walls, ramps, a raised platform, pillars, cover and lava hazards (enemies path around lava)

## Controls

| Input | Action |
|---|---|
| `W A S D` | Move |
| Mouse | Look |
| `Space` | Jump |
| `Left Shift` (tap) | Dash |
| `Left Shift` (hold, moving forward) | Sprint |
| `Left Mouse` (hold / release) | Draw / fire bow |
| `E` | Interact (portal, door, skip return screen) |
| `T` | Debug: test camera shake |

## Tech

- **Unity** 6.3 LTS (`6000.3.27f2`), **Universal Render Pipeline (URP)**
- **Input System** (new), **AI Navigation** (NavMesh)
- **Blender** 5.3 for models, exported as FBX

## Project Structure

```
Assets/_Projects/
├── Scenes/      ObaScene (build index 0), ArenaScene (1)
├── Scripts/     All gameplay code
├── Prefabs/     Player, Enemy, Arrow, Target
├── Models/      FBX exports from Blender (+ extracted materials)
└── Materials/   Greybox materials
ArtSource/       Blender source files (.blend) — not imported by Unity
```

### Key scripts

| Script | Responsibility |
|---|---|
| `PlayerMotor` | Movement, jump, dash, sprint, knockback |
| `PlayerLook` | Yaw / pitch and recoil |
| `PlayerCameraFX` | FOV, head bob, landing dip |
| `CameraShake` | Trauma-based shake |
| `PlayerBow` / `BowViewModel` / `Arrow` | Bow logic, bow visuals, arrow ballistics |
| `PlayerHealth` | Health, i-frames, hit stop, death |
| `Enemy` | Chase, telegraphed attack, hit reactions, death |
| `WaveManager` | Waves within a room, room clear, boss victory |
| `Run` / `SceneFlow` | Run state across scenes, scene loading |
| `PortalTrigger` / `HazardZone` | Interactable portals, damaging areas |

### Architecture notes

- **Single writer rule:** each transform/property is written by exactly one system.
  `Player` (yaw) and `CameraHolder` (pitch + recoil) → `PlayerLook`; `Main Camera` position/FOV → `PlayerCameraFX`; `Main Camera` rotation → `CameraShake`.
  Other systems send *requests* (`AddTrauma`, `AddRecoil`, `SetAimZoom`, `AddKnockback`) instead of writing directly.
- **Interfaces over concrete types:** weapons hit anything implementing `IDamageable`; all player weapons are tagged with `IPlayerWeapon`.
- **Run state is static data** (`Run`), so it survives scene loads without a persistent GameObject.
- **Visuals are separate from logic:** models are children of logic objects, so greybox shapes can be swapped for Blender models without code changes.

## Art Pipeline (Blender → Unity)

- Units: Metric, scale `1.0` — 1 Blender unit = 1 m = 1 Unity unit
- Apply scale/rotation (`Ctrl + A`) before editing and before export
- **The model's front faces Blender −Y** → it faces Unity **+Z** (forward)
- FBX export: *Selected Objects*, *Mesh* only, *Apply Scalings: FBX All*, *Forward: −Z*, *Up: Y*, *Apply Transform*, *Apply Modifiers*
- Export into `Assets/_Projects/Models/`; extract materials in Unity on first import
- Never parent a model under a scaled object — use an unscaled empty as the parent

## Roadmap

- [ ] Buff / boon cards after each room
- [ ] Ranged enemy and charger enemy
- [ ] More arena layouts and a real boss fight
- [ ] Weapon selection in Oba (bow, spear, sword)
- [ ] Meta-progression currency carried back to Oba
- [ ] Enemy and environment models, Turkic mythology theme (Erlik Han, Tamu)
- [ ] Proper UI (replace debug `OnGUI`)
