# Design and roadmap

Where the game is going. Back to the [README](../README.md).

## Direction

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
- [x] Lighting / post-processing pass
- [x] Enemy, boss and NPC 3D models with animations
- [x] Arena props (ArenaScene dressed)
- [ ] Weapon models, floor and wall textures
- [ ] Ideas: a flying enemy that throws fireballs, an enemy that burrows underground and bursts out next to you
