# TAMU

*Turkic Altai Mythology Underworld*

<!-- Gameplay GIF goes here: ![Gameplay](docs/media/gameplay.gif) -->

A first-person action roguelite inspired by Turkic mythology, built in Unity.
Pick your weapon in the steppe camp (**Oba**), fight through the rooms of the underworld (**Tamu**), collect the boons of the gods and face **Temir Han**, the smith of the underworld. Win or die, you return to Oba stronger, and the story moves on.

> **Status:** Playable prototype. One full region (9 rooms and a boss), two weapons, four enemy types, boons, meta progression and story are in. All characters are animated 3D models. A demo is planned for itch.io in early 2027.

## Highlights

- **Two weapons that play differently.** A Turkish composite bow (draw to scale damage, headshots, physical arrows that pierce and stick) and a spear (3-hit combo, throw and recall through walls).
- **Enemies that each ask for a different answer.** Körmös chase, Yek Okçu keep their distance, Kara Buğa charge in straight lines, Demir Körmös block with an iron shield.
- **A two-phase boss.** Temir Han slams, fans embers and charges; at half health he roars, the lava spreads and every attack speeds up.
- **17 boons, gifts of the gods.** Tengri's lightning, Umay's healing, wolf-pack ricochets and more; some change how a weapon behaves, not just its numbers.
- **Choose your path.** Every cleared room opens two doors with different rewards, and a survival room with rising lava can appear once per floor.
- **Death moves the story.** Kut you earn is kept for permanent upgrades in Oba, and NPCs have new things to say after each run.
- **Atmosphere.** A cave lit only by lava and embers, a procedurally synthesized Altai soundtrack (frame drums, throat singing, kopuz) and a painted opening cinematic.

## Controls

| Input | Action |
|---|---|
| `W A S D` / Mouse | Move / look |
| `Space` | Jump |
| `Left Shift` | Tap: dash, hold: sprint |
| `Left Mouse` | Bow: hold to draw, release to fire · Spear: thrust combo |
| `Right Mouse` | Spear: hold to aim, release to throw, press again to recall |
| `E` | Interact (weapon rack, portal, door, talk) |
| `F` (hold) | Skip the opening cinematic (after the first time) |
| `1` `2` `3` | Pick a boon card |
| `Esc` | Pause menu |

## Running the project

1. Install **Unity 6.3 LTS** (`6000.3.27f2`) with Unity Hub.
2. Clone this repository and open the folder from Unity Hub.
3. Open `Assets/_Projects/Scenes/MainMenu` and press **Play**.

## Under the hood

- **Event bus:** gameplay code announces what happened (arrow hit, enemy killed, room cleared); boons, kut, audio and story listen without the source knowing about them.
- **Data-driven content:** boons, story scenes and sounds are `ScriptableObject` assets. New content means a new asset, not new code.
- **Template Method enemies:** `EnemyBase` owns the update loop, each enemy type only fills in its behavior.
- **Readable boss AI:** Temir Han's whole brain is one coroutine loop, each attack its own coroutine.
- **Editor tooling:** arenas, the Oba camp, character models and props are built by Unity editor menus instead of by hand, so they can be rebuilt any time.

More detail:

- [Gameplay](docs/GAMEPLAY.md): every system, enemy, boon and room
- [Architecture](docs/ARCHITECTURE.md): project structure, every script, design rules
- [Art pipeline](docs/ART_PIPELINE.md): concept art → Meshy → Blender → Mixamo → Unity
- [Design and roadmap](docs/DESIGN.md): where the game is going

## Next up

- Two new enemies: **Karakuş**, a flying lava raven that throws fireballs, and **Köstebek**, a beast that burrows and bursts out next to you (3D models ready)
- Reward objects above the doors (kımız flask, kut crystal, amulet, shaman mirror), yurts and villagers for Oba (models ready)
- Floor and wall textures for the arenas, Lava river arena (Arena B) dressing
- Tutorial hints, settings menu, demo end screen
- itch.io demo

## Credits

Fonts: [Cinzel Decorative](https://fonts.google.com/specimen/Cinzel+Decorative) and [Cinzel](https://fonts.google.com/specimen/Cinzel) by Natanael Gama, [Alegreya](https://fonts.google.com/specimen/Alegreya) by Huerta Tipográfica, SIL Open Font License 1.1 (license files in `Assets/_Projects/Resources/Fonts/`).
