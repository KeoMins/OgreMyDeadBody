# Puzzle Room: design

## Intent
The third level. The player faces four rotating pillars, sets them to the orientation described by riddle plaques,
and presses a submit button. A wrong submission releases two skeletons. A right one opens the gate (same cutscene
as MobRoom), raises max health to 200 as the player walks out, and fades to BossRoom.

## Goals
1. Fix the double-rotate bug: one E press turns only the pillar the player is aiming at.
2. Submit button: the puzzle is checked as a whole only when the button is pressed.
3. Wrong submit (every time): exactly **two** skeletons, regardless of how many pillars are wrong. Alcove doors open,
   skeletons come out, doors close behind them.
4. Right submit: no skeletons; GateCutscene (camera to gate and back); player walks out; max health becomes 200 with a
   short glow; SceneExit-style fade to BossRoom.
5. Four distinct clues (riddle plaques) with matching floor numerals under each pillar.
6. A generated, rebuildable PuzzleRoom scene (same approach as the BossRoom builder).

## Non-goals / anti-goals
- No auto-check after each turn (today `RotationPuzzle.CheckSolved` runs after every turn; that goes away).
- Not a guessing game: the solution must be derivable from the room alone.
- No change to the MobRoom scene or its gate.

## Approaches considered
**Pillar targeting**
- A. Spread pillars further apart. Only shrinks the overlap, still ambiguous at the edges. Rejected.
- B. Each pillar raycasts at the crosshair. Precise, but fails if the player aims slightly past a small pillar.
- C. (chosen) `RotationPuzzle` picks the single in-range pillar with the smallest angle to the crosshair; only that
  pillar shows the prompt and responds to E. Always exactly one target, forgiving aim.

**Room construction**
- A. Hand-placed in the Unity editor. Not reproducible by me; rejected.
- B. (chosen) `Tools/Build Puzzle Room` editor builder with ProBuilder walls/floor (like BossRoom), dungeon torches,
  rebuildable. Own editor assembly + tests for the layout/solution maths.

**Gate**: the MobRoom gate is a scene object, not a prefab (SwingGate + two hinges, fence prefab children). The builder
recreates the same structure from the same fence prefabs and the same `SwingGate` and `GateCutscene` scripts. MobRoom is untouched.

## Layout (my calls)
Entrance at -Z (south), exit gate at +Z (north). Alcoves: west wall (moon carving) and east wall (sun carving), each
with a swinging door (`SwingGate`) and a skeleton spawn point inside. Pillars in a row along X, numbered I-IV from
the west. Submit button on a pedestal near the gate. Exit trigger beyond the gate.

Marker facing by step (marker is on the pillar's local +Z): 0 = north/gate, 1 = east/sun alcove, 2 = south/entrance, 3 = west/moon alcove.

## Riddles (chosen by you) and solution
| Pillar | Plaque | Answer | Step |
|---|---|---|---|
| I   | "Face the bed where the sun is born." | east alcove | 1 |
| II  | "The sun's last gasp falls here. Look toward the hollow where it sinks." | west alcove | 3 |
| III | "Look to the iron that wants to open, and cannot yet." | north, the gate | 0 |
| IV  | "Return your gaze to where your fear began." | south, the entrance | 2 |

Solution array = [1, 3, 0, 2]. The riddle text is a serialized field (`[TextArea] string[] riddles` on `RotationPuzzle`, one per pillar), so it can be edited in the Inspector. The builder fills in the defaults above, and a rebuild keeps edited text. Plaques are world-space TextMeshPro next to each pillar, with the numeral (I-IV) also
inlaid on the floor disc under the pillar so each plaque is tied to its pillar. Sun/moon symbols are drawn as carved
shapes above the alcoves, not font glyphs (TMP default font may lack them).

## Behaviour details (my calls)
- Submit button: E to press (same interact pattern, picks by crosshair, short press animation). Disabled while an
  alcove sequence or the gate cutscene is running. Pressing again after a wrong answer is always allowed, even with
  skeletons still alive.
- Wrong: both alcove doors swing open, Skeleton prefab spawned at each spawn point (set to chase immediately),
  doors close after ~3 s. No hint about which pillars were wrong.
- Right: lock pillars and button, `GateCutscene.Play()`, then the barrier at the gate unlocks.
- Health: on entering the exit trigger, max health becomes 200 and health is refilled (existing
  `Health.IncreaseMaxHealth`, called with +100; the `extraMaxHealth` default of 25 is replaced). A warm point-light
  pulse on the player (~1.5 s) is the glow. Then fade to BossRoom after a short delay via `GameManager.LoadScene`.
- Skeleton navigation uses `RuntimeNavMesh` on the room geometry, as in MobRoom.

## Verify during implementation (not yet checked)
- Whether 200 max health survives death-respawn scene reload (GameManager keeps its own `maxHealth` fields).
- Skeleton prefab works when instantiated at runtime (MobAI needs NavMesh under the spawn point).
- Tests: editor-assembly tests cover layout and solution maths only; runtime scripts are in Assembly-CSharp and
  cannot be referenced from the existing test asmdef pattern, so they are verified by play-testing.

## Left to the builder
Exact dimensions, materials, torch placement, timings, button look.
