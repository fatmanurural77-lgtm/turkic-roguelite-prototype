# Architecture

How the code is organized. Back to the [README](../README.md).

## Project structure

```
Assets/_Projects/
├── Scenes/      MainMenu (build index 0), ObaScene, ArenaScene (floor 1, also the boss room),
│                ArenaScene_B (floor 1, lava river), ArenaScene_Large (floor 2), ArenaScene_Ocak (survival room)
├── Scripts/     Gameplay code; Scripts/Editor/ holds the editor menus (Tamu > ...) that build scenes and set up models
├── Prefabs/     Player, enemies, boss, projectiles, Arrow, ThrownSpear; Prefabs/Props/ holds the arena props
├── Models/      Characters (<Name>/<Name>.fbx + <Name>@<Clip>.fbx animations) and Models/Props/ for arena props
├── Buffs/       Boon assets (BuffDefinition) and the BuffPool
├── Resources/   Fonts, music, SoundBank, intro images (loaded at runtime)
└── Materials/   Shared and greybox materials
ArtSource/       Source files (Blender, Mixamo downloads), not imported by Unity
```

## Scripts

| Script | Responsibility |
|---|---|
| `PlayerMotor` | Movement, jump, dash, sprint, knockback |
| `PlayerLook` | Yaw / pitch and recoil |
| `PlayerCameraFX` / `CameraShake` | FOV, head bob, landing dip / trauma-based shake |
| `PlayerBow` / `BowViewModel` / `Arrow` | Bow logic, bow visuals, arrow ballistics |
| `PlayerSpear` / `SpearViewModel` / `ThrownSpear` | Spear thrust combo and throw, spear visuals, thrown spear flight and recall |
| `WeaponType` / `WeaponLoadout` / `WeaponPickup` | Weapon list, enabling the selected weapon, weapon racks in Oba |
| `PlayerHealth` | Health, i-frames, hit stop, death |
| `PlayerStats` | Current player values computed from collected boons |
| `EnemyBase` | Shared enemy behavior: health, hit reactions, scaling, death |
| `Enemy` / `EnemyArcher` / `EnemyCharger` | Körmös (chaser), Yek Okçu (archer) and Kara Buka (charger) behaviors |
| `DemirKormos` | Shielded enemy: front block, exposed head, slow turn, shield knocked away by heavy shoves |
| `EnemyProjectile` | Archer projectile |
| `WaveManager` | Waves within a room, enemy mix, room clear, boss fight, victory |
| `BossGuardian` / `BossWeakPoint` / `Shockwave` | Boss brain (coroutine-driven attack patterns, two phases, health bar), expanding shockwave ring |
| `MainMenu` | Title screen with embers and a drum-pulsing title: start/continue, settings, delete save, quit |
| `IntroCutscene` | Opening cinematic: painted scenes with pan/zoom, subtitles, title card; plays before the first visit to Oba |
| `MusicPlayer` | Background music per scene from `Resources/Music`, crossfades, music volume |
| `GameAudio` / `SoundBank` | Voice pool, 2D/3D playback, event-driven sounds, footsteps, master volume / event → clips table edited in the Inspector |
| `GameFonts` / `GameFontApplier` | Game fonts loaded from Resources; sets the default UI font |
| `PauseMenu` | Pause, controls, mouse sensitivity (saved), back to main menu (in Oba), quit |
| `SaveSystem` | Persistent save file (JSON): runs, deaths, victories, seen story scenes, kut, upgrade levels |
| `RoomAtmosphere` | Cave look (no sky, lava lights, player light) that darkens with run depth |
| `SceneLook` / `LavaFlicker` | Per-scene post-processing and ambient ash/ember particles / breathing lava glow |
| `RoomReward` / `DoorReward` | Room reward types and weighted rolls, reward doors (color, light, label) |
| `RisingLava` | Ocak Odası lava: rises in timed stages with warnings and ember drips, burns enemies below the surface |
| `TeleportPortal` / `PortalTools` (Editor) | Linked teleport gates for the player / *Tamu > Portal Çifti Ekle* menu |
| `FxPulse` | Short-lived glowing shapes for effects (shockwave ring, portal flash) |
| `CharacterModelSetup` (Editor) | *Tamu > Model Kur > ...* menu: sets up a Mixamo character (import settings, material, Animator), fits it to the capsule and puts it on its prefab |
| `ArcherBowSetup` (Editor) / `ArcherBowRig` | Puts the bone bow in Yek Okçu's left hand and shows an arrow in the right hand while drawing |
| `DemirShieldSetup` (Editor) / `ShieldRig` | Puts the rune shield on Demir Körmös's left forearm; when the guard breaks, the shield falls off |
| `HammerRig` / `TemirHanHammerSetup` (Editor) | Temir Han holds his hammer in both hands; it drops when he dies |
| `StaffRig` / `KamStaffSetup` (Editor) | Akbaş Kam's staff stands upright under his right hand |
| `PropSetup` (Editor) | Shared helpers for held props (bow, shield, hammer): import, material, auto-orientation by measuring the mesh |
| `DemirKormosBuilder` (Editor) | *Tamu > Demir Körmös Prefabını Oluştur* menu: builds the shielded enemy prefab and assigns it to every arena's WaveManager |
| `ObaBuilder` (Editor) | *Tamu > Oba'yı Düzenle* menu: builds the Oba camp, its surroundings and winter-evening lighting, and moves NPCs, racks and the portal into place |
| `OcakRoomBuilder` (Editor) | *Tamu > Ocak Odasını Kur* menu: builds the Ocak arena (hill, ramps, cover, lava, spawn points, doors) in the open scene |
| `NehirArenaBuilder` (Editor) | *Tamu > Lav Nehri Arenasını Kur* menu: rebuilds ArenaScene_B as a lava-river arena (two banks, three bridges, north dais, two corner towers with ramps, portal pair). The river is outside the NavMeshSurface, so enemies can only cross on bridges |
| `ArenaPropSetup` (Editor) | *Tamu > Arena Parçalarını Kur* menu: turns the Meshy arena props in `Models/Props/` into prefabs (URP material with ember glow, box collider, carving NavMeshObstacle). *Tamu > Seçili Parçaları Karıştır* randomizes rotation and scale of selected props |
| `KutWallet` / `KutAltar` / `MetaUpgrades` | Earning kut, the upgrade altar in Oba, upgrade table |
| `StoryDatabase` / `NarrativeDirector` | Story scenes with conditions and priorities (asset), choosing and showing them as subtitles |
| `NpcTalk` | Talkable NPC in Oba: name label, "!" for new story, faces the player |
| `BuffDefinition` / `BuffPool` / `BuffSelection` | Boon data, boon pool, card selection |
| `BuffEffects` | Behavior boons driven by game events |
| `GameEvents` | Global event bus (arrow hit, enemy killed, dash, damage, room cleared, player died) |
| `Run` / `SceneFlow` | Run state across scenes (room, health, boons, selected weapon), scene loading |
| `PortalTrigger` / `HazardZone` | Interactable portals, damaging areas |

## Design rules

- **Single writer rule:** each transform/property is written by exactly one system.
  `Player` (yaw) and `CameraHolder` (pitch + recoil) → `PlayerLook`; `Main Camera` position/FOV → `PlayerCameraFX`; `Main Camera` rotation → `CameraShake`.
  Other systems send *requests* (`AddTrauma`, `AddRecoil`, `SetAimZoom`, `AddKnockback`) instead of writing directly.
- **Event bus:** gameplay code announces what happened through `GameEvents`; listeners (boon effects, later quests and stats) subscribe without the source knowing about them. Subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- **Data-driven boons:** boons are `ScriptableObject` assets. Adding a boon means creating an asset, not writing code. New `StatType` values are appended at the end of the enum so existing assets keep their meaning.
- **Single source of truth for stats:** `PlayerStats.Rebuild()` recomputes every value from permanent upgrades plus the run's boon list instead of incrementally adding to it.
- **Template Method for enemies:** `EnemyBase` owns the update skeleton (stun, player-on-top, stop decision, color priority); subclasses only fill in `UpdateBehavior`, `TryGetStateColor`, `OnHit` and optionally `CanTakeDamage`.
- **Coroutine boss brain:** the boss's whole AI is one readable loop (chase → choose → attack → maybe enrage); each attack is its own coroutine.
- **Pause:** `Time.timeScale = 0` freezes game time, but `Update` still runs, so every input reader checks `PauseMenu.IsPaused` first.
- **Interfaces over concrete types:** weapons hit anything implementing `IDamageable`; all player weapons are tagged with `IPlayerWeapon`.
- **All weapons live on the Player, one is enabled:** `WeaponLoadout` switches the selected weapon's logic and visuals on and the others off, so switching is instant and allocates nothing. New `WeaponType` values are appended at the end of the enum.
- **Run state is static data** (`Run`), so it survives scene loads without a persistent GameObject.
- **Two kinds of memory:** `Run` lives only for one run; `SaveSystem` is written to disk (`Application.persistentDataPath/save.json`) and survives closing the game. `PlayerPrefs` is used only for settings.
- **Data-driven story:** dialogue lives in a `StoryDatabase` asset. Each scene has a trigger, conditions and a priority, so new lines are added without code.
- **Visuals are separate from logic:** models are children of logic objects, so greybox shapes can be swapped for Blender models without code changes.

## Tech

- **Unity** 6.3 LTS (`6000.3.27f2`), **Universal Render Pipeline (URP)**
- **Input System** (new), **AI Navigation** (NavMesh)
