# Gameplay

Everything that is in the game right now. Back to the [README](../README.md).

## Core loop

```
Oba ──► Rooms 1–4 (1st floor) ──► Rooms 5–8 (2nd floor) ──► Room 9: Temir Han ──► Oba
           [pick a door: each shows its reward]   [small heal on each new floor and before the boss]
 (hub)    │                            │                             │
          └────────────────────────────┴─────────────────────────────┴── death ──► Oba
```

- **Oba** — the hub. Pick a weapon at the weapon racks, then enter the portal to start a run. Your weapon choice is remembered between runs.
- **Oba layout** — a winter-evening camp on the snowy steppe: the sacred hearth in the middle with log seats and felt rugs, felt yurts facing the fire (Akbaş Kam, Temirçi Bolat, Tolun and Ayarıg) and the bare poles of an abandoned one, Kam's ring of standing stones holding the gate to Tamu, Bolat's forge and anvil, and his workbench where the bow and spear lie ready to pick, a sacred tree hung with cloth strips, and Ulukay's archery targets. Low hills close the camp in; snowy mountains stand on the horizon. Built with *Tamu > Oba'yı Düzenle*.
- **Tamu rooms** — a few short waves per room. Each cleared room opens **two doors with different rewards**: Tengri Ülüşü (pick 1 of 3 boons), Kut (permanent currency) or Kımız (heal). The reward is given when you clear the room behind that door. The first room always gives a boon.
- **Ocak Odası** — a survival room that can show up behind a glowing orange door, at most once per floor. A stepped hill stands in the middle; lava rises in three stages (floor, first terrace, second terrace) while enemies keep coming. The ground rumbles and embers drip from the ceiling before each rise. Survive 60 seconds on the hill and you get double kut and a boon. Enemies that wander into the lava burn too. A teleport portal links a floor corner with the first terrace for a quick escape.
- **Teleport portals** — linked pairs of glowing gates: step into one and come out of the other, facing its direction. Only the player can use them. Add a pair to any arena with *Tamu > Portal Çifti Ekle*.
- **Kül Bozkırı, the first region, has 9 rooms** across two floors: 8 combat rooms and the boss. Enemies get a little tougher in every room.
- **Health and boons carry between rooms** (Hades-style); both reset when the run ends. Reaching a new floor (and the boss) restores 30% health.
- **Difficulty scales with depth** — more enemies, more health, more speed, and new enemy types.
- **Death or victory** returns you to Oba.

## Systems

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
| **Körmös** (red eyes) | Chases, flashes yellow, then strikes | Keep your distance |
| **Yek Okçu** (pale green eyes) | Keeps range, flashes orange, fires a slow projectile; repositions when you hide | Use cover, interrupt its wind-up |
| **Kara Buka** (orange eyes) | Flashes red, then dashes in a straight line; arrows can't stop it; stunned if it hits a wall | Dodge sideways, or interrupt it with the spear; takes double damage while tired (grey) |
| **Demir Körmös** (iron, shielded) | Slow and heavy; its shield blocks arrows, thrusts and thrown spears from the front, and it turns slowly | Dash behind it, aim for the head above the shield, or knock the shield away with the spear's third hit; lightning ignores the shield. Temirçi Bolat has something to say after you meet one |
| **Karakuş** (lava-veined raven, from room 3) | Circles high over the arena, then a yellow ring marks you and it dives | Step out of the ring; it lies stunned on the ground for a moment after the dive, the spear's window. Arrows can hit it in the air, and a hit while the ring shows cancels the dive |
| **Köstebek** (from room 4) | Burrows toward you, only a moving mound of dirt shows; a red ring warns before it bursts out and bites | Move away when the ring appears; it can only be hurt while above ground, then it digs back in |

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
- *Stat boons:* Bozkır Yeli (move speed), Mergen (draw speed), Çelik Temren (damage, bow and spear), İkiz Ok (extra arrows on full draw), Delici Temren (pierce), Kurt Yüreği (max health), Tulpar (dash cooldown), Kımız (heal)
- *Behavior boons:* Börü Sürüsü (arrows ricochet from kills), Tengri'nin Öfkesi (lightning on full-draw hits), Yel Oku (instant full draw after a dash), Umay'ın Ülüşü (heal on room clear)
- *Spear boons:* Börü Dişi (the combo's third hit sends a shockwave cone), Gök Arkanı (the recalled spear drags enemies toward you), Tengri'nin Şimşeği (lightning strikes where the thrown spear sticks), Kara Toprak (thrusts shove further; enemies slammed into walls take extra damage and are stunned), Kan Kokusu (heal on every kill)
- *Gods:* every card belongs to a god and is painted in its color: Kök Börü (silver), Od Ana (red-orange), Yel Ana (light green), Umay (milk white), Ülgen (gold), Tengri (sky blue, rare cards) and Yer-Sub (earth brown)
- *New boons:* Sürü Uluması (3 kills in 3 s → +25% damage for 4 s), Pusu (bow: 35% faster draw while standing still), Börü Pençesi (spear: the third hit bleeds), Köz Temren (bow: full-draw arrows leave burning embers), Kızgın Demir (spear: the stuck spear burns around it), Ocak Yüreği (+30% damage below 30% health), Kanatlı Ok (bow: instant full draw in the air), Yel Girdabı (spear: the recalled spear knocks enemies aside), Umay'ın Kanadı (the first hit in each room is blocked), Ana Sütü (Kımız rooms heal 50% more), Koruyan El (once per run, 3 s of safety below 25% health), Gök Hükmü (every 10th hit calls lightning), Gök Yarığı (bow, needs Tengri'nin Öfkesi: full-draw hits call 3 more bolts), Yer Silkinmesi (spear: the first thrust after a dash sends a shockwave), Taş Deri (−12% damage taken), Serin Kaynak (lava in the Ocak room rises 25% slower), Ülker Saçılımı (bow: full-draw arrows burst into 5 sparks)
- *Duo boons* (offered once you own a card from both gods): Bozkır Yangını (Od Ana + Yel Ana: the dash leaves a burning trail), Dişi Kurt (Kök Börü + Umay: every ricochet heals 1), Gök Gürültüsü (Tengri + Yer-Sub: lightning knocks enemies back), Ocak Başı (Od Ana + Umay: heal 1 for every enemy burned in the room)
- *Card rerolls:* press [R] on the card screen to draw three new cards (1 per run, +1 per level of Irk Taşları). Boons you keep not seeing grow more likely to show up
- Boons can be weapon-specific: bow-only boons never show up while you carry the spear, and spear boons never show up with the bow

**Audio**
- Sound bank asset (`Resources/SoundBank`): every game event has a named slot (bow release, arrow hit, headshot, spear swing, footsteps, archer shot, charger wind-up, boss slam...) where clips are assigned in the Inspector; an empty slot is silent
- Character voices: every speaker has a short vocal bark (Akbaş Kam's hum, Bolat's grunt, Ulukay's scoff, Kutlu's curious "hm?", Erklig's growl) that plays once at the start of each line, in dialogue and in the opening cinematic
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
- Every enemy carries a faint light of its own so its outline reads in the dark, and arena walls hold wolf-headed torches whose fires grow stronger the deeper you go. Enemies have glowing eyes too: red Körmös, pale green Yek Okçu, orange Kara Buka, molten yellow Temir Han
- Cave atmosphere: no sky, the void and fog share one dark red color; light comes from glowing lava and a soft light around the player
- Each region keeps one visual identity, but gets darker and more threatening the deeper you go: light turns red and dims, fog thickens, lava burns brighter (`RoomAtmosphere`)
- Arena pools per floor: 1st floor picks between the original arena and **Arena B** (a lava river splits the arena; enemies cross only on three bridges, two corner towers for the player, a raised dais for archers); 2nd floor uses the **large arena** (45 × 45 m, lava lake with a stone bridge, a high north terrace for archers, exit door on the terrace)

**Meta-progression (kut)**
- Earn kut from kills (+1), room clears (+5) and the boss (+25); kut is kept when you die
- Spend it at the Kut Altar in Oba on permanent upgrades: Ata Ruhu (max health), Demirci Ocağı (damage), Tulpar Yelesi (dash cooldown), Umay'ın Kucağı (heal on room clear), Davulun Yankısı (survive one death per run), Irk Taşları (+1 card reroll per run)

**Story**
- Opening cinematic on the first start: six painted scenes with slow pan and zoom, crossfades, embers and typewriter subtitles — Kutlu falls ill, Ayarıg goes down into Tamu to bring his kut back and never wakes up, Tolun swears to save her. It can't be skipped the first time; after that, hold [F] to skip. Images go in `Resources/Intro/intro_1..6`
- Subtitle-style dialogue with a typewriter effect that moves on by itself (longer lines stay on screen longer): an intro in Oba, lines when you return after a death or a victory, and Erklig Han speaking at the moment you die
- Conditional lines: the game picks the highest-priority scene that matches your death and victory counts; special moments (first death, first win, tenth death) play once
- Talkable NPCs in Oba: Akbaş Kam, Temirçi Bolat, Ulukay, Kutlu, Bars the huntress and Ezgi the kopuz player. After a death, Bars and Ezgi react to what killed you (lava, an archer, Demir Körmös, Temir Han), and the first time you talk to Ezgi she asks *"What did you see this time?"*: pick one of three answers with 1/2/3 and it becomes a verse of her song. A **!** above an NPC means they have something new to say; story lines unlock with deaths and victories, and everyday chatter fills the gaps
- Speaker portraits: a lit bust of the speaking NPC sits at the left of the dialogue box (images in `Resources/Portreler`); Erklig Han and Tolun have none
- Save file (`save.json`) keeps runs, deaths, victories and which scenes you have already seen; a scene only counts as seen once it has played to the end

## Onboarding and demo

- **First-run hints:** in the first room of your first run, short hints appear one by one above the dialogue box (move, attack, dash, jump) and each fades once you have done it. With the spear, throw and recall get their own hints. After the room is cleared, a hint explains the reward doors. General hints show once; weapon hints show once per weapon, so trying the spear later still teaches it. Deleting the save shows them again.
- **Display settings:** fullscreen and graphics quality, in both the main menu and the pause menu; quality is saved between sessions.
- **Demo end screen:** beating Temir Han in the demo build shows a closing screen (kut earned this run, where to follow the game) and waits for [E] before returning to Oba. Turn off *Demo Build* on the WaveManager for the full game.

## All controls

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
| `Esc` | Pause menu (controls, mouse sensitivity, volume, music, fullscreen, graphics quality, abandon run, main menu, quit) |
| `Enter` / `Space` (main menu) | Start |
| `E` | Interact (weapon rack, portal, door, talk to NPC, skip return screen) |
| `F` (hold) | Skip the opening cinematic (after the first time) |
| `T` | Debug: test camera shake |
