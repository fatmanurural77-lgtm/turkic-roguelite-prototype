# TAMU

*Turkic Altai Mythology Underworld*

A first-person action roguelite with RPG elements, inspired by Turkic mythology, built in Unity.
Pick your weapon in the safe camp (**Oba**), fight through the rooms of the underworld (**Tamu**), collect the boons of the gods, face the boss — and return, whether in victory or in death.

> **Status:** Gameplay prototype. Movement, two weapons (bow and spear), four enemy types, a two-phase boss, buff cards, meta progression and the run loop are playable. All characters are 3D models with animations; ArenaScene is dressed with 3D props, the other arenas are still partly greybox.

---

## Core Loop

```
Oba ──► Rooms 1–4 (1st floor) ──► Rooms 5–8 (2nd floor) ──► Room 9: Temir Han ──► Oba
           [pick a door: each shows its reward]   [small heal on each new floor and before the boss]
 (hub)    │                            │                             │
          └────────────────────────────┴─────────────────────────────┴── death ──► Oba
```

- **Oba** — the hub. Pick a weapon at the weapon racks, then enter the portal to start a run. Your weapon choice is remembered between runs.
- **Oba layout** — a winter-evening camp on the snowy steppe: the sacred hearth in the middle with log seats and felt rugs, felt yurts facing the fire (Akbaş Kam, Bolat Usta, Tolun and Ayaru) and the bare poles of an abandoned one, Kam's ring of standing stones holding the gate to Tamu, Bolat's forge and anvil, and his workbench where the bow and spear lie ready to pick, a sacred tree hung with cloth strips, and Ulukay's archery targets. Low hills close the camp in; snowy mountains stand on the horizon. Built with *Tamu > Oba'yı Düzenle*.
- **Tamu rooms** — a few short waves per room. Each cleared room opens **two doors with different rewards**: Tanrı Lütfu (pick 1 of 3 boons), Kut (permanent currency) or Kımız (heal). The reward is given when you clear the room behind that door. The first room always gives a boon.
- **Ocak Odası** — a survival room that can show up behind a glowing orange door, at most once per floor. A stepped hill stands in the middle; lava rises in three stages (floor, first terrace, second terrace) while enemies keep coming. The ground rumbles and embers drip from the ceiling before each rise. Survive 60 seconds on the hill and you get double kut and a boon. Enemies that wander into the lava burn too. A teleport portal links a floor corner with the first terrace for a quick escape.
- **Teleport portals** — linked pairs of glowing gates: step into one and come out of the other, facing its direction. Only the player can use them. Add a pair to any arena with *Tamu > Portal Çifti Ekle*.
- **Kül Bozkırı, the first region, has 9 rooms** across two floors: 8 combat rooms and the boss. Enemies get a little tougher in every room.
- **Health and boons carry between rooms** (Hades-style); both reset when the run ends. Reaching a new floor (and the boss) restores 30% health.
- **Difficulty scales with depth** — more enemies, more health, more speed, and new enemy types.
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
- Physical arrows with gravity and swept raycasts (no tunneling); arrows stick into surfaces and enemies; piercing support
- V-shaped bowstring driven by tip anchors
- Headshots: hitting the top of an enemy deals double damage (gold hit marker, "KAFA!")
- A full-draw arrow pierces one extra enemy

**Combat — Spear**
- 3-hit combo: two quick thrusts and a heavy lunging finisher (double damage, longer reach, longer recovery)
- Startup / active / recovery phases, like fighting-game frame data; hold the button to keep the combo flowing
- Thrusts pierce through every enemy in a line and stop at the first wall
- Every thrust shoves enemies back and staggers them; the finisher sends them flying. A spear hit interrupts a charger's wind-up or charge
- Throw and recall: hold right mouse to aim, release to throw (double damage). The spear pierces enemies and sticks into the first wall. Press right mouse again to recall it — it flies back through walls, hitting everything on its way. No thrusting while the spear is away.

**Enemies** — each type asks for a different answer
| Enemy | Behavior | Counter |
|---|---|---|
| **Chaser** (purple) | Chases, flashes yellow, then strikes | Keep your distance |
| **Archer** (blue) | Keeps range, flashes orange, fires a slow projectile; repositions when you hide | Use cover, interrupt its wind-up |
| **Charger** (green) | Flashes red, then dashes in a straight line; arrows can't stop it; stunned if it hits a wall | Dodge sideways, or interrupt it with the spear; takes double damage while tired (grey) |
| **Demir Körmös** (iron, shielded) | Slow and heavy; its shield blocks arrows, thrusts and thrown spears from the front, and it turns slowly | Dash behind it, aim for the head above the shield, or knock the shield away with the spear's third hit; lightning ignores the shield. Bolat Usta has something to say after you meet one |

**Boss — Temir Han (prototype)**
- Picks its next attack by distance and never repeats the same one twice in a row
  - *Ground Slam* — an expanding ring of rocks; jump over it
  - *Ember Fan* — a fan of slow projectiles; slip through the gaps or use cover
  - *Bull Charge* — a long straight charge; dash aside, and it is stunned if it hits a wall
- At half health it roars (briefly invulnerable), summons minions and enters an enraged phase: every attack gets faster and doubles up
- Big health bar with name; all minions die with the boss
- Weak point: the glowing bellows on his back takes double damage; a full-draw arrow to the bellows hits once more
- Phase 2 roar makes the lava pools spread, shrinking the arena

**Boons (buff cards)** — data-driven, picked after each room
- *Stat boons:* Bozkır Rüzgârı (move speed), Usta Okçu (draw speed), Çelik Temren (damage, bow and spear), İkiz Ok (extra arrows on full draw), Delici Temren (pierce), Kurt Yüreği (max health), Tulpar (dash cooldown), Kımız (heal)
- *Behavior boons:* Börü Sürüsü (arrows ricochet from kills), Tengri'nin Öfkesi (lightning on full-draw hits), Rüzgâr Oku (instant full draw after a dash), Umay'ın Lütfu (heal on room clear)
- *Spear boons:* Börü Dişi (the combo's third hit sends a shockwave cone), Gök Kementi (the recalled spear drags enemies toward you), Tengri'nin Şimşeği (lightning strikes where the thrown spear sticks), Kara Toprak (thrusts shove further; enemies slammed into walls take extra damage and are stunned), Kan Kokusu (heal on every kill)
- Boons can be weapon-specific: bow-only boons never show up while you carry the spear, and spear boons never show up with the bow

**Audio**
- Sound bank asset (`Resources/SoundBank`): every game event has a named slot (bow release, arrow hit, headshot, spear swing, footsteps, archer shot, charger wind-up, boss slam...) where clips are assigned in the Inspector; an empty slot is silent
- Character voices: every speaker has a short vocal bark (Akbaş Kam's hum, Bolat's grunt, Ulukay's scoff, Kutlu's curious "hm?", Erlik's growl) that plays once at the start of each line, in dialogue and in the opening cinematic
- Several clips per slot are picked at random with slight pitch variation; per-slot volume; master volume in the main menu and pause menu
- Music per place (main menu, Oba, Tamu, Temir Han) with crossfades; the Tamu track keeps playing across rooms; separate music volume
- Post-processing set up from code for every scene: a soft, warm look in Oba; in Tamu strong ember-tinted bloom, filmic tone mapping, a blood-dark vignette and film grain
- Ash drifting down and embers rising around the player in Tamu; lava surfaces and their lights slowly breathe and flicker
- Tamu theme: a procedurally synthesized Altai piece (shaman frame drums, kargyraa throat singing with an overtone melody, igil, kopuz, rattles)

**Game feel**
- Trauma-based camera shake (Perlin noise), FOV kick on dash/sprint, head bob, landing dip
- Hit stop, red damage flash, low-health pulse, invulnerability frames
- Telegraphed enemy attacks and telegraphed spawns

**Arena**
- Walls, ramps, a raised platform, pillars, cover and lava hazards (enemies path around lava)
- Enemies have glowing eyes so they stay readable in the dark: red Körmös, pale green Yek Okçu, orange Kara Buğa, molten yellow Temir Han
- Cave atmosphere: no sky, the void and fog share one dark red color; light comes from glowing lava and a soft light around the player
- Each region keeps one visual identity, but gets darker and more threatening the deeper you go: light turns red and dims, fog thickens, lava burns brighter (`RoomAtmosphere`)
- Arena pools per floor: 1st floor picks between the original arena and **Arena B** (X-shaped lava, raised Ocak Tepesi in the center); 2nd floor uses the **large arena** (45 × 45 m, lava lake with a stone bridge, a high north terrace for archers, exit door on the terrace)

**Meta-progression (kut)**
- Earn kut from kills (+1), room clears (+5) and the boss (+25); kut is kept when you die
- Spend it at the Kut Altar in Oba on permanent upgrades: Ata Ruhu (max health), Demirci Ocağı (damage), Tulpar Nalı (dash cooldown), Umay'ın Kucağı (heal on room clear), Davulun Yankısı (survive one death per run)

**Story**
- Opening cinematic on the first start: six painted scenes with slow pan and zoom, crossfades, embers and typewriter subtitles — Kutlu falls ill, Ayaru goes down into Tamu to bring his kut back and never wakes up, Tolun swears to save her. It can't be skipped the first time; after that, hold [F] to skip. Images go in `Resources/Intro/intro_1..6`
- Subtitle-style dialogue with a typewriter effect: an intro in Oba, lines when you return after a death or a victory, and Erlik Han speaking at the moment you die
- Conditional lines: the game picks the highest-priority scene that matches your death and victory counts; special moments (first death, first win, tenth death) play once
- Talkable NPCs in Oba: Akbaş Kam, Bolat Usta, Ulukay and Kutlu. A **!** above an NPC means they have something new to say; story lines unlock with deaths and victories, and everyday chatter fills the gaps
- Save file (`save.json`) keeps runs, deaths, victories and which scenes you have already seen; a scene only counts as seen once it has played to the end

## Controls

| Input | Action |
|---|---|
| `W A S D` | Move |
| Mouse | Look |
| `Space` | Jump |
| `Left Shift` (tap) | Dash |
| `Left Shift` (hold, moving forward) | Sprint |
| `Left Mouse` (hold / release) | Bow: draw / fire |
| `Left Mouse` (press or hold) | Spear: thrust combo |
| `Right Mouse` (hold / release) | Spear: aim / throw |
| `Right Mouse` (spear thrown) | Spear: recall |
| `1` `2` `3` | Pick a boon card |
| `1` – `5` (at the Kut Altar) | Buy a permanent upgrade |
| `Esc` | Pause menu (controls, mouse sensitivity, abandon run, main menu, quit) |
| `Enter` / `Space` (main menu) | Start |
| `E` | Interact (weapon rack, portal, door, talk to NPC, skip return screen) |
| `F` | Dialogue: show full line / next line |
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
├── Prefabs/     Player, Enemy, EnemyArcher, EnemyCharger, DemirKormos, Boss, EnemyProjectile, Arrow, ThrownSpear, Target
├── Buffs/       Boon assets (BuffDefinition) and the BuffPool
├── Models/      FBX exports from Blender (+ extracted materials)
└── Materials/   Greybox materials
ArtSource/       Blender source files (.blend) — not imported by Unity
```

### Key scripts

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
| `Enemy` / `EnemyArcher` / `EnemyCharger` | Chaser, archer and charger behaviors |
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

### Architecture notes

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

## Art Pipeline (Blender → Unity)

- Units: Metric, scale `1.0` — 1 Blender unit = 1 m = 1 Unity unit
- Apply scale/rotation (`Ctrl + A`) before editing and before export
- **The model's front faces Blender −Y** → it faces Unity **+Z** (forward)
- FBX export: *Selected Objects*, *Mesh* only, *Apply Scalings: FBX All*, *Forward: −Z*, *Up: Y*, *Apply Transform*, *Apply Modifiers*
- Make sure the object is **selected** before exporting (an empty FBX is only a few KB)
- Export into `Assets/_Projects/Models/`; extract materials in Unity on first import
- Never parent a model under a scaled object — use an unscaled empty as the parent

## Design Direction

- **Hades-style structure, FPS combat:** multiple Tamu regions, each with its own enemies and boss; room types such as elite, rest and merchant rooms.
- **Boons as gifts of the gods** of Turkic mythology (Tengri, Umay, Od Ana, Ülgen…).
- **A living Oba:** a blacksmith for weapon upgrades, a shaman (kam) with a skill tree, NPCs with side quests tied to goals in Tamu, and rescued souls who settle in Oba and make the village visibly grow.
- **Death advances the story:** new dialogue and progress after each run.

## Roadmap

- [x] Run loop: Oba → rooms → boss → Oba
- [x] Buff / boon cards after each room
- [x] Ranged enemy (archer) and charger enemy
- [x] Behavior-changing boons via an event bus
- [x] Weapon selection in Oba; spear with a 3-hit combo
- [x] Spear throw and recall
- [x] Spear-specific boons
- [x] Boss prototype (Temir Han: three attacks, two phases)
- [x] Pause menu
- [x] Temir Han polish: weak point on its back (bellows), lava growth in phase 2
- [x] Longer runs: 9 rooms in Kül Bozkırı, two floors, gentler difficulty curve
- [x] Reward doors: boon, kut or heal
- [x] Three arena layouts (two for floor 1, one large for floor 2)
- [ ] More room types (elite, rest, merchant, soul rooms)
- [x] *Ocak Odası* survival room: rising lava, stepped hill, exit doors at the summit
- [x] Teleport portals inside arenas
- [ ] Idea — shortcut portal in Oba: after beating Temir Han once, start a run from the 2nd floor
- [ ] Idea — enemy rifts: enemies pour out of red portals; break a rift to stop that side
- [x] Shielded enemy (Demir Körmös), from the 3rd room on
- [ ] Clickable card UI and proper HUD (replace debug `OnGUI`)
- [x] Save file and first story scenes (intro, death/victory returns, Erlik on death)
- [x] Painted opening cinematic, NPC dialogue and character voices
- [x] Meta-progression currency (kut) and the Kut Altar
- [ ] More Oba systems: blacksmith weapon upgrades, skill tree, side quests, rescued souls
- [ ] More weapons: sword, shield (parry)
- [ ] Lighting / post-processing pass, then enemy and environment models

## Credits

- Fonts: [Cinzel Decorative](https://fonts.google.com/specimen/Cinzel+Decorative) and [Cinzel](https://fonts.google.com/specimen/Cinzel) by Natanael Gama, [Alegreya](https://fonts.google.com/specimen/Alegreya) by Huerta Tipográfica — SIL Open Font License 1.1 (license files in `Assets/_Projects/Resources/Fonts/`)

## 3D Models

Characters are made from concept art with Meshy (image to 3D), reduced to about 12k triangles in Blender, and rigged and animated in Mixamo.
Done: Körmös, Yek Okçu, Kara Buğa, Demir Körmös, Temir Han (with his hammer), and all Oba NPCs: Bolat Usta, Ulukay, Akbaş Kam (with his staff) and Kutlu. They gesture while talking. Each character lives in `Assets/_Projects/Models/<Name>/` as `<Name>.fbx` plus one `<Name>@<Clip>.fbx` per animation (Idle, Walk, Run, Attack, Hit, Death).
The capsule collider still handles hits and movement; the model is only the look. An enemy without a model still shows the old capsule.

### Arena props

Nine environment props made the same way (Gemini concept image → Meshy image to 3D → Blender, 6–12k triangles): rock column cluster, low rock pile, Old Turkic rune stone, anvil, spike barricade, dead tree, bone pile, ash pile, hanging chain. Ember cracks and runes glow via an emission map cut from the albedo's bright orange pixels. Files live in `Assets/_Projects/Models/Props/<Name>/`, prefabs in `Prefabs/Props/`. ArenaScene is dressed with them.
