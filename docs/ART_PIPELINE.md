# Art pipeline

How the 3D art gets into the game. Back to the [README](../README.md).

## The AI-assisted pipeline

1. **Concept image** in Gemini: one object, plain light grey background, no shadow, even light. Characters in a T-pose.
2. **Meshy** image to 3D, with textures.
3. **Blender** (headless, Python `bpy`): join meshes, reduce to 6–12k triangles, scale to real size (meters), put the base at the origin, export FBX.
4. **Mixamo** for characters: auto-rig, then download a base model with skin and each animation without skin, in place.
5. **Unity editor menus** finish the job: import settings, URP material (albedo, normal, metallic/smoothness, emission), Animator Controller built from code, prefab set-up. See `CharacterModelSetup` and `ArenaPropSetup` in [Architecture](ARCHITECTURE.md).

Glowing details (embers, runes, eyes) use an emission map cut from the albedo's bright orange-red pixels.

## Characters

Characters are made from concept art with Meshy (image to 3D), reduced to about 12k triangles in Blender, and rigged and animated in Mixamo.
Done: Körmös, Yek Okçu, Kara Buğa, Demir Körmös, Temir Han (with his hammer), and all Oba NPCs: Bolat Usta, Ulukay, Akbaş Kam (with his staff) and Kutlu. They gesture while talking. Each character lives in `Assets/_Projects/Models/<Name>/` as `<Name>.fbx` plus one `<Name>@<Clip>.fbx` per animation (Idle, Walk, Run, Attack, Hit, Death).
The capsule collider still handles hits and movement; the model is only the look. An enemy without a model still shows the old capsule.

## Arena props

Nine environment props made the same way (Gemini concept image → Meshy image to 3D → Blender, 6–12k triangles): rock column cluster, low rock pile, Old Turkic rune stone, anvil, spike barricade, dead tree, bone pile, ash pile, hanging chain. Ember cracks and runes glow via an emission map cut from the albedo's bright orange pixels. Files live in `Assets/_Projects/Models/Props/<Name>/`, prefabs in `Prefabs/Props/`. ArenaScene is dressed with them.

## Hand-made models in Blender

The first bow and arrow were modeled by hand. Rules used for those:

- Units: Metric, scale `1.0` — 1 Blender unit = 1 m = 1 Unity unit
- Apply scale/rotation (`Ctrl + A`) before editing and before export
- **The model's front faces Blender −Y** → it faces Unity **+Z** (forward)
- FBX export: *Selected Objects*, *Mesh* only, *Apply Scalings: FBX All*, *Forward: −Z*, *Up: Y*, *Apply Transform*, *Apply Modifiers*
- Make sure the object is **selected** before exporting (an empty FBX is only a few KB)
- Export into `Assets/_Projects/Models/`; extract materials in Unity on first import
- Never parent a model under a scaled object — use an unscaled empty as the parent
