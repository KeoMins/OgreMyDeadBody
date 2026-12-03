# Boss Room: Physical Layout (Design)

Date: 2026-12-02. Scope: the geometry of the boss room only. Gameplay (torch pickup, flashlight death, ogre AI, cutscenes, respawn) is out of scope and comes later.

## Intent
The player walks a dark tunnel into a large dark dome. Lighting the brazier sends fire along a spiral coal trail that lights the room, revealing the ogre on a raised central platform and a bright cave exit behind it. The room must look like part of a cave, stay low-poly and light on memory, and be easy to hand-edit.

## Goals
- Tunnel, dome, central platform, entry bridge, exit bridge, brazier and coal trail, all as separate scene objects.
- Flat-shaded, faceted low-poly look. Total mesh cost stays small (no high-res rock assets).
- Parametric: one editor script (Tools > Build Boss Room) generates everything from adjustable numbers, so proportions can be re-tuned by re-running it.
- Output is ordinary ProBuilder meshes, so the user can sculpt by hand afterward.
- Coal trail is generated as ordered segments (child objects named in sequence) so a later script can light them one by one and the camera can follow them.

## Non-goals
- No gameplay scripts, cutscene, Timeline/Cinemachine setup, enemy AI or lighting tuning.
- No third-party rock assets.

## Anti-goals
- A room that looks right but can't be edited afterward (baked, merged or unselectable meshes).
- Collision gaps at the bridge or platform edge that would make the later "ogre can't fall, player can" rule hard to apply.

## Layout (my calls, 1 unit = 1 m; all numbers are script parameters)
- **Tunnel:** about 4 m wide, 3.5 m high, 45 m long, straight, entering the dome at one side. Ends at a ledge with the brazier on the centre line just past the mouth.
- **Dome:** about 22 m radius, 14 m high, flattened hemisphere. There is no floor around the dome: only two ledges (one at the tunnel mouth, one at the exit), each only three cells (about 30 degrees) wide, the same width, no extra floor beside the tunnel mouth or the exit, with a central chasm everywhere else that reaches the dome wall, so the player cannot walk around to the exit. A kill volume sits near the bottom of the chasm.
- **Central platform:** cylinder, about 9 m radius (wide enough to fight on), its top flush with the ledge floors (height 0), in the middle of the chasm.
- **Entry bridge:** wooden plank bridge from the tunnel ledge to the platform. A second, "broken" version (or loose planks) is created for the cutscene later.
- **Exit ledge and opening:** on the far side of the dome from the tunnel, directly behind the platform. A bright opening in the dome wall. The exit bridge is built folded, hanging into the chasm against the platform, ready to swing up into place after the fight.
- **Coal trail:** two mirrored trails (`CoalTrail/Right`, `CoalTrail/Left`, 30 coals each) leaving the brazier in opposite directions, running along the ledge and spiraling up the dome wall to meet at one fire bowl above the exit, each joined by a continuous oil channel (`OilChannel/Right|Left`) so the fire has a visible path. Fire lights (switched off) sit on the brazier, the bowl and every sixth coal. Each segment is a small child object with a place for fire and light to be added later. (Spiral path is my proposal; the user may prefer a floor-only spiral.)
- **Cave feel:** vertices of the dome, tunnel and platform side are nudged by seeded random noise for a faceted rock look. Flat shading, simple dark rock material.

- **Player spawn:** a `PlayerSpawn` object at the far end of the tunnel using the project's `PlayerSpawnPoint` and `Player` prefab, so pressing Play creates a walkable player.

- **Darkness and the tunnel sequence:** the menu command also makes the scene dark (no sun, black ambient, no reflections). `FlashlightFailZone` (a trigger in the tunnel) flickers the flashlight, kills it, drops the held model and leaves a faint glow. `TorchSpot` marks where the torch prefab goes; `BrazierThrowTarget` marks where the thrown torch should land.
- **Bridge collapse cutscene:** `BridgeCollapseCutscene` on a trigger at the bridge end of the platform: camera leaves the player, looks back at the bridge, the bridge's pieces fall, camera returns. Works on any bridge object, including a prefab swapped in later.
- **Exit:** dark until the ogre is defeated (no emissive surface; a switched-off `ExitLight`); the exit ledge is only as wide as the opening. **Platform:** 12 m radius. **Chasm:** 30 m deep; `FallKillZone` kills the player at the bottom via the existing Health/death screen; reload resets the scene. **OgreBarrier:** invisible ring wall on the platform edge, ignored by the player.
- **Not built (owned by the user):** torch pickup and dim torch light, throwing the torch, the fire spreading from the brazier up the coal channels, ogre, respawn. The brazier and bridges are placeholders to be replaced by prefabs.

## Approaches considered
- **A, all by hand in ProBuilder:** most control, but slow, and the spiral and the bridge alignment are tedious and error-prone.
- **B, script-generated only:** fast and parametric, but nothing hand-sculpted.
- **C, script first, then hand-sculpt (chosen by the user):** the script gives exact layout and the ordered trail, then the user refines key spots in ProBuilder.

## Left to the builder
Exact noise amount, material colors, and the folder and prefab structure (put generated pieces under one parent `BossRoom` object; save the script under `Assets/Project/Scripts/Editor`). The user will also get a short ProBuilder guide for the hand-sculpting step (select faces and vertices, move, extrude).
