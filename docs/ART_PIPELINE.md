# Art pipeline

How the 3D art gets into the game. Back to the [README](../README.md).

## The AI-assisted pipeline

1. **Concept image** in Gemini: one object, plain light grey background, no shadow, even light. Characters in a T-pose.
2. **Meshy** image to 3D, with textures.
3. **Blender** (headless, Python `bpy`): join meshes, reduce to 6–12k triangles, scale to real size (meters), put the base at the origin, export FBX.
4. **Mixamo** for characters: auto-rig, then download a base model with skin and each animation without skin, in place.
5. **Unity editor menus** finish the job: import settings, URP material (albedo, normal, metallic/smoothness, emission), Animator Controller built from code, prefab set-up. See `CharacterModelSetup`, `ArenaPropSetup` and `WeaponModelSetup` in [Architecture](ARCHITECTURE.md).

Glowing details (embers, runes, eyes) use an emission map cut from the albedo's bright orange-red pixels.

## Characters

Characters are made from concept art with Meshy (image to 3D), reduced to about 12k triangles in Blender, and rigged and animated in Mixamo.
Done: Körmös, Yek Okçu, Kara Buka, Demir Körmös, Temir Han (with his hammer), and all Oba NPCs: Temirçi Bolat, Ulukay, Akbaş Kam (with his staff) and Kutlu. They gesture while talking. Each character lives in `Assets/_Projects/Models/<Name>/` as `<Name>.fbx` plus one `<Name>@<Clip>.fbx` per animation (Idle, Walk, Run, Attack, Hit, Death).
The capsule collider still handles hits and movement; the model is only the look. An enemy without a model still shows the old capsule.

## Arena props

Twenty environment props made the same way (Gemini concept image → Meshy image to 3D → Blender, 6–12k triangles): rock column cluster, low rock pile, Old Turkic rune stone, anvil, spike barricade, dead tree, bone pile, ash pile, hanging chain, rune archway (only its two pillars block, you can walk through), brazier and lava cauldron (each with its own orange point light), balbal statue, skull totem, a hanging cage with a skeleton, a giant ribcage arch to walk through, a horsetail war standard (tuğ), a blacksmith throne, a carved chest, and a glowing crystal cluster (with its own light). Ember cracks and runes glow via an emission map cut from the albedo's bright orange pixels. Files live in `Assets/_Projects/Models/Props/<Name>/`, prefabs in `Prefabs/Props/`. ArenaScene is dressed with them. Five more were made for the Oba camp: a shaman drum, a campfire pit (with its own light), a quiver of arrows, a saddle on a stand, and a firewood pile. They use the same set-up menu.

A third batch adds a yurt (otağ) in three door states (closed, open, ajar), a low table set, a clay storage jar, a standing rune portal ring (walk through the middle), a wolf-head stone railing, and hanging chains with hooks. Reward objects for the room doors were made too: kımız flask, golden kut crystal (with its own light), wolf amulet, shaman mirror, and a rune pedestal to stand them on. Two new enemy bodies are in as static models for now: Karakuş, a flying lava raven, and Köstebek, a rock-skinned beast that bursts out of the ground. Big source files (4M triangles) need about 8 GB of memory to import in Blender.

Wall torch (`Mesale`, 1.1 m, wolf-head bracket): the model ships unlit; `Tamu > Arenalara Meşale Koy` adds the flame and spark particles and a flickering light to the prefab, then hangs torches along every arena wall, keeping clear of doors, portals and spawn points.

## Weapons

The bow, arrow and spear are Meshy models too (bow 0.95 m tip to tip, arrow 0.8 m, spear 1.75 m; 2.5–7k triangles). Blender turns them so the tip faces forward (Unity +Z) and the bow stands upright with its belly forward, and centers them. `Tamu > Silah Modellerini Kur` puts them in the first-person view (bow with its string tips and the nocked arrow, spear), in the flying arrow and thrown spear prefabs, and on Temirçi Bolat's workbench in the Oba. Files live in `Assets/_Projects/Models/Weapons/<Name>/`.

## Hand-made models in Blender

The very first bow and arrow were modeled by hand (since replaced). Rules used for those:

- Units: Metric, scale `1.0` — 1 Blender unit = 1 m = 1 Unity unit
- Apply scale/rotation (`Ctrl + A`) before editing and before export
- **The model's front faces Blender −Y** → it faces Unity **+Z** (forward)
- FBX export: *Selected Objects*, *Mesh* only, *Apply Scalings: FBX All*, *Forward: −Z*, *Up: Y*, *Apply Transform*, *Apply Modifiers*
- Make sure the object is **selected** before exporting (an empty FBX is only a few KB)
- Export into `Assets/_Projects/Models/`; extract materials in Unity on first import
- Never parent a model under a scaled object — use an unscaled empty as the parent

## Surfaces, dressing and light

- **Textures:** seven tileable textures made in Gemini (steppe ground, dirt path, ash floor, rune wall, lava, flagstone, iron-banded tower wall). Seams are blended away and normal maps are made from brightness. `Tamu > Zemin ve Duvar Dokularını Giydir` gives every floor, wall, bridge and lava surface in Oba and the four arenas new UVs in world meters, so a texture repeats every 3–5 m whatever the size of the box.
- **Arena dressing:** `Tamu > Arenaları Süsle` places props in Arena B, the large arena and the Ocak arena under `--- Tamu Süsleme ---`. Anything closer than 2 m to a spawn point, door, portal or the player start is skipped.
- **Oba light:** `Tamu > Oba Işık Şovu` sets a low sunset sun, a dusk sky, blue fog, a flickering hearth with sparks, lamps at every yurt door, a purple glow at the Tamu portal and a cool light under the sacred tree, plus bloom, ACES tonemapping and a vignette. It also plants the sacred tree and 16 pines and birches around the camp.
- **Trees:** Siberian pine, birch and a sacred tree with cloth ribbons (Meshy). Only the trunk blocks the player.
