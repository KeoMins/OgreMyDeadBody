# Sculpting the generated boss room in ProBuilder

## Generate it
1. Open the boss room scene (`Assets/Project/Scenes/Levels/BossRoom.unity`).
2. Menu: **Tools > Build Boss Room**. A `BossRoom` object appears with every piece as a child.
3. Re-running the menu item **deletes and rebuilds** `BossRoom`, so hand edits are lost. To keep edits, duplicate `BossRoom` first and disable the original.
4. Numbers (sizes, noise, seed, coal count) live in `BossRoomSettings.cs` as defaults. Change them there and re-run.

## Open ProBuilder
- **Tools > ProBuilder > ProBuilder Window** (the toolbar with the vertex/edge/face buttons).
- Click a piece in the Hierarchy (e.g. `BossRoom/Dome`), then use the toolbar to switch to element mode.

## Basics
- Modes: vertex, edge, face (toolbar buttons; keys are shown on hover).
- Select an element in the Scene view, then use the normal Move tool (W) to drag it. Dragging a few vertices or faces is how you rough up a wall.
- Extrude a face: select it and press **Ctrl/Cmd + E** (or the toolbar button) and drag. Good for stalactites or bumps.
- Undo with Ctrl/Cmd + Z if a drag goes wrong.
- Pieces were built with flat shading. Keep it that way for the low-poly look.

## Spots worth sculpting first
1. **Tunnel entrance**: pull a few mouth vertices outward and add a ragged lip.
2. **Dome ceiling**: select the faces near the apex and drag them down in clumps for a cave roof.
3. **Platform rim**: move rim vertices in and out so it isn't a perfect circle.

## Leave alone
- Floor vertices at y = 0 of the two ledges and the tunnel, and the platform top. They are flat on purpose so the player can walk and the bridges line up.
- The exact corners of the tunnel mouth and exit opening. Moving them opens gaps with the dome.

## Playing it
Press Play in the boss room scene: `BossRoom/PlayerSpawn` creates the Player at the far end of the tunnel. The build step disables the scene's own Main Camera because the Player prefab has one.

## What the scene gives you to hook up
- `TorchSpot` (in the tunnel): holds the pack's lit wall torch (`WallTorch`) and the `TorchPickup` script. Look at it and press E: a small-light torch appears in the player's hand and the wall torch goes out. If the wall torch faces the wrong way, rotate `WallTorch`.
- `Brazier`: the pack's unlit brazier prefab. `BrazierThrowTarget` is where the thrown torch lands. `BrazierIgnition` holds `BrazierThrow` (press E while holding the torch near the brazier) and `CoalTrailFire` (spreads the fire along both trails, one coal at a time, then lights the fire bowl and room). Tune the speed with `Seconds Per Coal`. If you swap the brazier for another prefab, keep `BrazierThrowTarget` at its top.
- `CoalTrail/Right` and `CoalTrail/Left`: `Coal_00 ...` in lighting order, each with a `FirePoint` (and a switched-off `FireLight` on every sixth). Light both sides at once, starting at the brazier, ending at `FireBowl`.
- `OilChannel/Right|Left`: the visible trough between the coals.
- `Brazier/FireLight` and `FireBowl/FireLight`: switched off, switch on as the fire arrives.
- `FlashlightFailZone`: flickers and kills the flashlight when the player walks in. Event: On Flashlight Died.
- `BridgeCollapseTrigger` (`BridgeCollapseCutscene`): camera look-back and bridge break. Events: On Bridge Broken, On Cutscene Ended. If you swap the entry bridge for a prefab, drag it onto the Bridge field. Every renderer under it falls and every collider under it turns off.
- `ExitBridge` hangs folded into the chasm; rotate its X to 0 to swing it up into place.

- `BossRoomGuards` (added automatically next to `BridgeCollapseTrigger` at runtime, no scene setup): an invisible gate stops the player crossing the entry bridge until the fire has reached the bowl (shows a hint), and an invisible wall ring through the middle of the chasm gap stops jumping between the platform and the ledges. Its doors: the entry door closes when the bridge breaks; the exit door stays closed until you call `BossRoomGuards.Current.SetExitOpen(true)` (ogre dead, new bridge swings up). `SetEntryOpen(true)` reopens the entry side.
- `OgreBarrier`: invisible wall around the platform edge. The ogre can't pass it, the player ignores it (so the player can still fall). A NavMeshAgent stays on the platform because the platform is its own NavMesh island.
- `ChasmFloor/KillVolume` (`FallKillZone`): kills the player at the bottom of the chasm (30 m down). The normal death screen shows; the respawn key reloads the scene, which resets everything and re-places the player at `PlayerSpawn`. `FlashlightFailZone` hands the flashlight back on reload.
- The exit is fully enclosed: `ExitSeal` closes the opening in the dome wall, and behind it `ExitCorridor` is a closed dark corridor ending in `ExitOpening`. When the ogre dies: disable/destroy `ExitSeal`, switch on `ExitOpening/ExitLight`, and swap `ExitOpening`'s material to `BossRoom_ExitGlow` (kept in `Materials/Environment`).

Re-running Tools > Build Boss Room rebuilds all of this. The one thing it keeps is a `FlashlightFailZone` you moved or tuned (it is lifted out of the old room and put back). Everything else generated is replaced, so don't hand-edit the room and then rebuild.
