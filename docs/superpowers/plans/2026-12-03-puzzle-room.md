# Puzzle Room Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix the double-rotating pillars, add a submit button with a wrong-answer skeleton penalty, and build the PuzzleRoom level that ends in the 200 HP reward and fade to BossRoom.

**Architecture:** Pure maths (which target the crosshair picks, is the puzzle solved) lives in a tiny runtime assembly so it can be unit-tested. Runtime behaviours stay in Assembly-CSharp like the rest of the project. `RotationPuzzle` becomes the single arbiter of what the player is looking at. A `Tools/Build Puzzle Room` editor builder (same pattern as `BossRoomBuilder`, runtime scripts added by type name) generates and wires the scene.

**Tech Stack:** Unity (C#), Input System, TextMeshPro, ProBuilder, NUnit editor tests.

**Spec:** `docs/superpowers/specs/2026-12-03-puzzle-room-design.md`

## Global Constraints
- Wrong submit always spawns exactly **2** skeletons, whatever number of pillars are wrong.
- Solution array `[1, 3, 0, 2]` (step 0 = north/gate, 1 = east, 2 = south, 3 = west; marker is on the pillar's local +Z; one step = 90° about Y).
- Riddles (one per pillar, I to IV, serialized `[TextArea] string[] riddles` on `RotationPuzzle`):
  1. "Face the bed where the sun is born."
  2. "The sun's last gasp falls here. Look toward the hollow where it sinks."
  3. "Look to the iron that wants to open, and cannot yet."
  4. "Return your gaze to where your fear began."
- Max health becomes 200 (`Health.IncreaseMaxHealth(100)`), on entering the exit trigger. Glow is a ~1.5 s warm point-light pulse on the player.
- Do not modify `MobRoom.unity`. Reuse `SwingGate`, `GateCutscene`, `GateBarrier`, `GameManager.LoadScene("BossRoom")`.
- Scene is `Assets/Project/Scenes/Levels/PuzzleRoom.unity` (already in Build Settings). Entrance -Z, gate +Z, west alcove (moon) -X, east alcove (sun) +X.
- Follow the project's comment style (short, plain). No Claude co-author trailers on commits (user memory). Commit only when the user asks.

## Review Focus
- Player standing exactly between two pillars: only one responds, never both, never neither (Task 1 test).
- Looking at nothing / pillars out of range: no prompt, E does nothing (Task 1 test).
- Submitting while the alcove sequence or cutscene runs: ignored (Task 3 and 4 play-test).
- Mashing the button after a wrong answer with skeletons alive: always allowed, spawns two more, doors don't jam (Task 4 play-test).
- Dying in the puzzle room after the reward: respawn keeps 200 max health (Task 5 play-test).

---

### Task 1: Pure puzzle logic (tested)

**Files:**
- Create: `Assets/Project/Scripts/Puzzle/Logic/Puzzle.Logic.asmdef` (name `Puzzle.Logic`, no references, autoReferenced true)
- Create: `Assets/Project/Scripts/Puzzle/Logic/PuzzleLogic.cs`
- Create: `Assets/Project/Tests/Editor/Puzzle.Tests.asmdef` (editor-only, references `Puzzle.Logic`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, precompiled `nunit.framework.dll`, define constraint `UNITY_INCLUDE_TESTS`; copy `BossRoom.Tests.asmdef`)
- Test: `Assets/Project/Tests/Editor/PuzzleLogicTests.cs`

**Interfaces:**
- Produces:
  - `public static class PuzzleLogic`
  - `public const int WrongSubmitSkeletons = 2;`
  - `public static int PickFocused(Vector3 camPos, Vector3 camForward, Vector3 playerPos, Vector3[] points, float maxRange, float minDot)` returns index of the point with the highest dot to `camForward` among those with `dot >= minDot` and `Vector3.Distance(playerPos, point) <= maxRange`, or `-1`.
  - `public static bool IsSolved(int[] steps, int[] solution)` true only if same length (nonzero) and element-wise equal.

- [ ] **Step 1: Write failing tests** in `PuzzleLogicTests`: `PickFocused_BetweenTwoPillars_ReturnsOnlyTheCloserToCrosshair` (cam at origin looking +Z, points `(-1,0,5)` and `(1.1,0,5)`, expect index 1... assert the returned index is the one with larger dot and the result is a single int); `PickFocused_NothingInCone_ReturnsMinusOne`; `PickFocused_OutOfRange_ReturnsMinusOne`; `IsSolved_AllMatch_True`; `IsSolved_OneWrong_False`; `IsSolved_LengthMismatchOrEmpty_False`; `WrongSubmitSkeletons_IsTwo`.
- [ ] **Step 2: Run** Unity Test Runner (EditMode) or `Unity -batchmode -runTests -testPlatform EditMode -projectPath . -testFilter PuzzleLogicTests`. Expected: compile fail / FAIL.
- [ ] **Step 3: Implement** `PuzzleLogic` per the signatures above (normalise direction `point - camPos` before dot).
- [ ] **Step 4: Run tests.** Expected: all PASS, and the existing BossRoom tests still pass.

---

### Task 2: Single-target interaction + submit refactor

**Files:**
- Modify: `Assets/Project/Scripts/Puzzle/RotatingPillar.cs` (remove its own `Update`/prompt logic and the `CheckSolved` call)
- Modify: `Assets/Project/Scripts/Puzzle/RotationPuzzle.cs`
- Create: `Assets/Project/Scripts/Puzzle/IPuzzleInteractable.cs`
- Create: `Assets/Project/Scripts/Puzzle/PuzzleButton.cs`

**Interfaces:**
- Consumes: `PuzzleLogic.PickFocused`, `PuzzleLogic.IsSolved`.
- Produces:
  - `public interface IPuzzleInteractable { Vector3 FocusPoint { get; } string Prompt { get; } bool CanInteract { get; } void Interact(); }`
  - `RotatingPillar : MonoBehaviour, IPuzzleInteractable` (keeps `CurrentStep`, `Lock()`, the turn coroutine; `CanInteract` is false while turning or locked; `FocusPoint` is the pivot position).
  - `PuzzleButton : MonoBehaviour, IPuzzleInteractable` with `public string promptText = "Press E to submit"`, a short press animation (child `Cap` moves down and back, ~0.25 s), `CanInteract` false while pressing or `puzzle.Busy`, and `Interact()` calls `puzzle.Submit()`.
  - `RotationPuzzle` gains: `public PuzzleButton button;`, `[TextArea] public string[] riddles;`, `public bool Busy { get; set; }` (set true by whoever is running a sequence; blocks the button), `public void Submit()`, `public UnityEvent onWrong;` (kept `onSolved`). `Update` collects all pillars plus the button, calls `PuzzleLogic.PickFocused(cam.position, cam.forward, player.position, focusPoints, interactRange 3, minDot 0.7)`, shows the prompt only for that target (and only if `CanInteract`), and on `E` calls `Interact()` on it. Skips while `GameManager.InputBlocked`. `CheckSolved` is removed; `Submit()` builds the steps array from the pillars, ignores calls if `Busy` or already solved, then: if `PuzzleLogic.IsSolved` → lock pillars and button, `onSolved.Invoke()`; else `onWrong.Invoke()`. `extraMaxHealth`/`GiveMaxHealth` are removed from this class (moved to Task 5).

- [ ] **Step 1: Implement** the interface, refactor pillar, add button, rewrite `RotationPuzzle` per the above. Keep the existing `InteractPrompt` API (`Show(owner,text)`, `Hide(owner)`).
- [ ] **Step 2: Verify compile** in Unity (no console errors). Then in `ChrisSandbox` or a throwaway scene with the existing `PuzzleRoot` prefab, play: standing between two pillars and pressing E turns exactly one (the one nearer the crosshair); nothing turns when looking away.
- [ ] **Step 3: Fix the prefab wiring** if needed: add `PuzzleButton` not required in the prefab; `RotationPuzzle.solution` on the prefab stays as is (the builder sets it).

---

### Task 3: Wrong-answer alcoves

**Files:**
- Create: `Assets/Project/Scripts/Puzzle/AlcoveSpawner.cs`

**Interfaces:**
- Consumes: `SwingGate.Open()/Close()/IsMoving`, `RotationPuzzle.Busy`, `PuzzleLogic.WrongSubmitSkeletons`.
- Produces: `AlcoveSpawner : MonoBehaviour` with `public SwingGate[] doors` (2), `public Transform[] spawnPoints` (2), `public GameObject skeletonPrefab`, `public RotationPuzzle puzzle`, `public float closeDelay = 3f`, and `public void Spawn()` (wired to `puzzle.onWrong`). `Spawn()`: sets `puzzle.Busy = true`, opens both doors, waits until `!IsMoving`, instantiates `skeletonPrefab` at each spawn point, makes each chase immediately (set `MobAI.detectRange` huge or equivalent so it notices the player at once), waits `closeDelay`, closes doors, waits until closed, `Busy = false`. Exactly `PuzzleLogic.WrongSubmitSkeletons` skeletons per call.

- [ ] **Step 1: Implement `AlcoveSpawner`** as above.
- [ ] **Step 2: Verify compile.** Full behaviour is play-tested in Task 6 (needs the room's NavMesh): two skeletons per wrong press regardless of pillar count; doors close behind them; pressing again while skeletons are alive spawns two more.

---

### Task 4: Exit reward, glow and fade

**Files:**
- Create: `Assets/Project/Scripts/Puzzle/PuzzleExit.cs`

**Interfaces:**
- Consumes: `Health.IncreaseMaxHealth(int)`, `GameManager.Instance.LoadScene(string)`.
- Produces: `PuzzleExit : MonoBehaviour` on a trigger BoxCollider beyond the gate. Fields: `public int targetMaxHealth = 200`, `public string nextScene = "BossRoom"`, `public float loadDelay = 1.5f`, glow colour/intensity/duration (`1.5f`). `OnTriggerEnter` (player tag, once): `Health.IncreaseMaxHealth(targetMaxHealth - health.maxHealth)` if below target, start glow (a warm point light parented to the player that fades in and out then is destroyed), after `loadDelay` call `GameManager.Instance.LoadScene(nextScene)` (fallback `SceneManager.LoadScene`). The trigger is only enabled after the puzzle is solved (`public void Arm()`, wired to `puzzle.onSolved`) so it cannot be entered through the closed gate.

- [ ] **Step 1: Implement `PuzzleExit`.**
- [ ] **Step 2: Verify compile.** Play-test in Task 6: health bar shows 200 max, glow plays, fade then BossRoom loads; dying afterwards respawns at 200 max (the persistent Player keeps `maxHealth`; `Health.Revive()` uses it).

---

### Task 5: Room layout maths (tested)

**Files:**
- Create: `Assets/Project/Scripts/Editor/PuzzleRoom/PuzzleRoom.Editor.asmdef` (name `PuzzleRoom.Editor`, namespace `PuzzleRoom`, editor-only, references `Unity.ProBuilder`; copy the BossRoom one)
- Create: `Assets/Project/Scripts/Editor/PuzzleRoom/PuzzleRoomLayout.cs`
- Modify: `Assets/Project/Tests/Editor/Puzzle.Tests.asmdef` (also reference `PuzzleRoom.Editor`)
- Test: `Assets/Project/Tests/Editor/PuzzleRoomLayoutTests.cs`

**Interfaces:**
- Produces: `public static class PuzzleRoomLayout` in namespace `PuzzleRoom`:
  - `public static readonly int[] Solution = { 1, 3, 0, 2 };`
  - `public static readonly string[] DefaultRiddles` (the four Global Constraints texts, in order).
  - `public static readonly string[] Numerals = { "I", "II", "III", "IV" };`
  - `public static Vector3 PillarPosition(int index)`: pillars along X at `x = (index - 1.5) * PillarSpacing` with `PillarSpacing = 3f` (wider than the prefab's 2 m; exact spacing no longer matters now that targeting is crosshair-based), `y = 1`, `z = 0`.
  - `public static Vector3 FacingForStep(int step)`: step 0 → `Vector3.forward`, 1 → `Vector3.right`, 2 → `Vector3.back`, 3 → `Vector3.left`.
  - Room dimensions constants (`RoomWidth`, `RoomDepth`, `WallHeight`) and the alcove, button, gate, exit anchor positions as `Vector3` properties.

- [ ] **Step 1: Write failing tests**: `Solution_FacesEastWestNorthSouth` (`FacingForStep(Solution[i])` equals right, left, forward, back for i = 0..3); `PillarPositions_AreDistinctAndInsideRoom`; `DefaultRiddles_HasOnePerPillar_AllNonEmpty`; `Anchors_AlcovesOnOppositeXSidesGateAtPositiveZEntranceAtNegativeZ`.
- [ ] **Step 2: Run** (EditMode `PuzzleRoomLayoutTests`). Expected FAIL (not defined).
- [ ] **Step 3: Implement `PuzzleRoomLayout`.**
- [ ] **Step 4: Run tests.** Expected PASS.

---

### Task 6: Room builder, wiring and play-test

**Files:**
- Create: `Assets/Project/Scripts/Editor/PuzzleRoom/PuzzleRoomBuilder.cs`
- Modify: `Assets/Project/Scenes/Levels/PuzzleRoom.unity` (by running the menu item)
- Test: `Assets/Project/Tests/Editor/PuzzleRoomBuilderTests.cs`

**Interfaces:**
- Consumes: `PuzzleRoomLayout`, runtime scripts by name via `AddScript(go, "RotationPuzzle")` and `SerializedObject` (pattern at `BossRoomBuilder.cs:368-376`, `:450-465`), prefab GUIDs: Player `9fbdf617e2e314fc1ace7427ed4ea90e`, GameManager `58e7cbc36f93c424cb09c6b76d0b5787`, Skeleton `5f2bea3d0988463ebfb8adca0c719f92`, MobRoom fence prefabs `3b11171e2a148a34a92bec2f1dd14b59` (left) and `8f8787e47e9365c45b1e4ea8bc9a582c` (right), wall torch `c6e4d33bb855020619256de90daa0ffe`, `PuzzleRoot` prefab `Assets/Project/Prefabs/Puzzle/PuzzleRoot.prefab`.
- Produces: `public static class PuzzleRoomBuilder` with `public const string RootName = "PuzzleRoom"`, `[MenuItem("Tools/Build Puzzle Room")]`, and `public static GameObject Build()`.

`Build()` creates one `PuzzleRoom` root (existing one is replaced; user-edited `riddles` text on an existing `RotationPuzzle` is carried over):
- ProBuilder floor, four walls, ceiling, dark stone material; `RuntimeNavMesh` on the geometry object (as in MobRoom/BossRoom).
- Entrance opening at -Z with the `PlayerSpawn` (`PlayerSpawnPoint` wired like `AttachPlayerSpawn`, facing +Z); gate at +Z built as `SwingGate` + two `Hinge` objects with the two MobRoom fence prefabs as children, `openAngle` +90 / -90 (copy hinge offsets from `MobRoom.unity` `HingeLeft`/`HingeRight`), `GateBarrier` zone in front, `GateCutscene` wired to the gate and barrier.
- West alcove (moon carving) and east alcove (sun carving): recess, a `SwingGate` door each, spawn point inside, carvings as simple generated shapes.
- Instantiate `PuzzleRoot`; set `RotationPuzzle.pillars` (Pillar1..4 left to right), `solution = Solution`, `riddles = DefaultRiddles`, `button`; set pillars' starting steps to 0 (none solved: assert `Solution` is not all zeros).
- Per pillar: world-space TextMeshPro plaque with the riddle and numeral, floor disc with the numeral inlaid.
- `PuzzleButton` pedestal near the gate (collider, child `Cap`).
- `AlcoveSpawner` wired (doors, spawn points, Skeleton prefab, puzzle); `puzzle.onWrong` → `AlcoveSpawner.Spawn`; `puzzle.onSolved` → `GateCutscene.Play` and `PuzzleExit.Arm` (use `UnityEventTools.AddPersistentListener`).
- `PuzzleExit` trigger beyond the gate, `nextScene = "BossRoom"`.
- Wall torches for lighting; `EnsureGameManager`; disable the scene Main Camera like `BuildFromMenu` in BossRoom.

- [ ] **Step 1: Write failing builder tests** (mirror `BossRoomBuilderTests` SetUp/TearDown): `Build_CreatesPillarsPlaquesButtonAlcovesGateAndExit` (named children exist), `Build_SolutionAndRiddlesWired` (the `RotationPuzzle` has 4 pillars, solution `{1,3,0,2}`, 4 non-empty riddles), `Build_IsRebuildable_KeepsEditedRiddles` (change riddle 0, rebuild, text kept), `Build_SolutionIsNotInitialState`.
- [ ] **Step 2: Run** `PuzzleRoomBuilderTests`. Expected FAIL.
- [ ] **Step 3: Implement `PuzzleRoomBuilder`.**
- [ ] **Step 4: Run all editor tests.** Expected PASS (BossRoom + Puzzle).
- [ ] **Step 5: Build the scene.** In Unity open `PuzzleRoom.unity`, run `Tools/Build Puzzle Room`, save the scene.
- [ ] **Step 6: Play-test checklist** (press Play in `PuzzleRoom`, report results): (a) aiming between two pillars turns only one per E press; (b) plaques are readable and the numeral matches the pillar; (c) button prompt appears only when aimed at it; (d) wrong submit with 1 pillar wrong and with 4 wrong each spawns exactly 2 skeletons, doors open then close; (e) wrong submit again with skeletons alive works; (f) correct submit `[1,3,0,2]`: no skeletons, camera flies to gate and back, gate opens, pillars lock; (g) walking through the gate: glow, max health 200, fade, BossRoom loads; (h) dying then respawning keeps 200 max health.

---

## Self-review
- **Spec coverage:** targeting fix (T1, T2), submit button (T2), 2 skeletons per wrong submit (T1 constant, T3), gate cutscene on success (T6 wiring), 200 HP + glow + fade (T4), riddles with numerals and serialized text (T5, T6), builder + rebuild (T6), health respawn check (T6 step 6h). All spec sections have a task.
- **Type consistency:** `IPuzzleInteractable`, `PuzzleLogic.PickFocused/IsSolved/WrongSubmitSkeletons`, `RotationPuzzle.Busy/Submit/onWrong/onSolved/riddles/button`, `AlcoveSpawner.Spawn`, `PuzzleExit.Arm` are named identically wherever used.
- **Known risk:** runtime scripts are in Assembly-CSharp, so only `PuzzleLogic` and the layout/builder are unit-tested; behaviour is verified by the play-test checklist.
