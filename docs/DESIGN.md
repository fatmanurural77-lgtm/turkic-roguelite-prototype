# Design and roadmap

Where the game is going. Back to the [README](../README.md).

## Direction

- **Hades-style structure, FPS combat:** multiple Tamu regions, each with its own enemies and boss; room types such as elite, rest and merchant rooms.
- **Boons as gifts of the gods** of Turkic mythology (Tengri, Umay, Od Ana, Ülgen…).
- **A living Oba:** a blacksmith for weapon upgrades, a shaman (kam) with a skill tree, NPCs with side quests tied to goals in Tamu, and rescued souls who settle in Oba and make the village visibly grow.
- **Death advances the story:** new dialogue and progress after each run.
- **Bonds in Oba:** Bars and Ezgi are in the demo with their first meeting, everyday lines, death-cause reactions and Ezgi's *"What did you see?"* choice. Still to come after the demo: gifts found in Tamu deepen relationships with Oba NPCs, Hades-style. Two possible romance options: **Bars**, a quiet huntress whose respect is earned in battle, and **Ezgi**, a bard who turns Tolun's runs into an epic and asks what he saw after every death. Both support his oath to save his sister Ayarıg instead of competing with it.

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
- [x] Save file and first story scenes (intro, death/victory returns, Erklig on death)
- [x] Painted opening cinematic, NPC dialogue and character voices
- [x] Meta-progression currency (kut) and the Kut Altar
- [ ] More Oba systems: blacksmith weapon upgrades, skill tree, side quests, rescued souls
- [ ] More weapons: sword, shield (parry)
- [x] Lighting / post-processing pass
- [x] Enemy, boss and NPC 3D models with animations
- [x] Arena props (ArenaScene dressed)
- [x] Weapon models (bow, arrow, spear)
- [x] More props: 38 arena and Oba pieces, yurts, two villagers
- [x] Floor and wall textures, dressed arenas, Oba dusk lighting and trees
- [x] Reward objects shown above the doors
- [x] Speaker portraits in dialogue
- [x] First-run tutorial hints, display settings, demo end screen
- [x] Gods on boon cards, 17 new boons and 4 duo boons
- [x] Wall torches in every arena
- [ ] itch.io demo (Windows build)
- [ ] Karakuş: a flying enemy that throws fireballs (model ready)
- [ ] Köstebek: an enemy that burrows underground and bursts out next to you (model ready)

## Period accuracy

The game is set in the 600s, in the First Turkic Khaganate (Göktürk) world. The mythology is an Altai synthesis: figures such as Ülgen, Kızağan, Körmös and Temir Han come from Altai tales collected much later, so in-game they are framed as the stories the kams tell.

- Names follow Old Turkic forms where the modern one was anachronistic: **Erklig Han** (not Erlik), **Ayarıg** (ay + *arıg* "pure"), **Temirçi Bolat** (not "Bolat Usta"), **Kara Buka** (not Buğa).
- Kinship words: *eçi* (elder brother) and *eke* (elder sister; to be verified).
- The kam's drum is the **tüngür** in dialogue; menus keep "davul" for readability.
- Boon and upgrade names avoid later Persian/Arabic loans: Bozkır Yeli, Yel Oku, Gök Arkanı, Mergen, Umay'ın Ülüşü, Tengri Ülüşü (boon door), Tulpar Yelesi, Irk Taşları (from the *Irk Bitig* divination book).
- Gods and Erklig speak the purest Turkic; people speak readable modern Turkish with only the obviously out-of-period words removed (dakika, rüya, ateş, silah, hastalanmak…). Vandak, a Sogdian merchant, may keep his Persian loanwords.
- To verify against an Old Turkic dictionary or TDK's *Türk Mitoloji Sözlüğü*: eke, ülüş, tül, ig, Oba.
