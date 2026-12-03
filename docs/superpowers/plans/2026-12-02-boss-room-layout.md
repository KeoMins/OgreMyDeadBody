# Boss Room Layout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** An editor menu item (Tools > Build Boss Room) that generates the boss room geometry (tunnel, dome, platform, bridges, brazier, ordered coal trail) as editable ProBuilder objects.

**Architecture:** Pure layout math (spiral points, noise) lives in a testable static class with no Unity scene dependencies. A builder class turns that math into ProBuilder meshes under one `BossRoom` parent. Everything is parameterized by one serializable settings class with the spec's numbers as defaults.

**Tech Stack:** Unity 6000.5.9f1, ProBuilder 6.1.4, URP 17.5, Unity Test Framework 1.7.0 (edit-mode tests).

**Spec:** `docs/superpowers/specs/2026-12-02-boss-room-layout-design.md`

## Global Constraints

- 1 unit = 1 m. Defaults: tunnel 4 m wide, 3.5 m high, 25 m long; dome radius 22 m, height 14 m; platform radius 6 m, rises 4 m above ring floor; coal trail 40 segments.
- Low-poly, flat-shaded, seeded random vertex noise for rock look; no third-party assets.
- All pieces are separate, selectable ProBuilder objects under one parent named `BossRoom`; nothing merged or baked.
- Coal segments are children of `BossRoom/CoalTrail`, named `Coal_00`, `Coal_01`, ... in lighting order starting at the brazier.
- Scripts under `Assets/Project/Scripts/Editor/BossRoom/`; tests under `Assets/Project/Tests/Editor/`. Editor-only, never in builds.
- Out of scope: gameplay, cutscene, Timeline/Cinemachine, enemy AI, lighting tuning.
- Commit only when the user asks (user rule); tasks below end with a checkpoint where a commit may be requested.

## Review Focus

- Re-running the menu item with an existing `BossRoom` in the scene: it replaces it, never duplicates.
- Seed unchanged gives identical output; changed seed changes noise only.
- Coal trail starts at the brazier position and ends at the ceiling fire-bowl position (no gap or reversal).
- Ring floor stays walkable: chasm radius is smaller than dome radius minus the ring width.
- Entry bridge endpoints actually touch the tunnel ledge and the platform edge (no gap).
- Exit bridge sits on the opposite side of the platform from the tunnel.

---

### Task 1: Settings and layout math

**Files:**
- Create: `Assets/Project/Scripts/Editor/BossRoom/BossRoom.Editor.asmdef` (Editor-only platform; references `Unity.ProBuilder`)
- Create: `Assets/Project/Scripts/Editor/BossRoom/BossRoomSettings.cs`
- Create: `Assets/Project/Scripts/Editor/BossRoom/BossRoomLayout.cs`
- Create: `Assets/Project/Tests/Editor/BossRoom.Tests.asmdef` (Editor-only; references `BossRoom.Editor`, test-framework assemblies)
- Test: `Assets/Project/Tests/Editor/BossRoomLayoutTests.cs`

**Interfaces:**
- Produces:
  - `[Serializable] class BossRoomSettings` with public fields: `float tunnelWidth=4, tunnelHeight=3.5f, tunnelLength=25, domeRadius=22, domeHeight=14, ringWidth=5, platformRadius=6, platformHeight=4, noiseAmount=0.4f; int coalCount=40, seed=12345; float spiralTurns=2.5f`.
  - `static class BossRoomLayout`:
    - `static Vector3[] CoalPath(BossRoomSettings s, Vector3 brazier)` returns `s.coalCount` points: first equals `brazier`, spiral around the ring floor then climbing the dome wall, ending near the ceiling.
    - `static Vector3 TunnelEnd(BossRoomSettings s)` returns the ledge position where the tunnel meets the dome (on the −Z side of the dome center, at ring floor height 0).
    - `static Vector3 ExitLedge(BossRoomSettings s)` returns the mirrored point on the +Z side.
    - `static Vector3 Jitter(Vector3 v, BossRoomSettings s, int index)` returns `v` moved by deterministic noise of magnitude ≤ `s.noiseAmount` derived from `s.seed` and `index`.

- [ ] **Step 1: Write failing tests** in `BossRoomLayoutTests.cs`: `CoalPath_StartsAtBrazier_HasCoalCountPoints`; `CoalPath_EndsHigherThanItStarts_AndEndsBelowDomeHeight`; `CoalPath_AllPointsInsideDomeRadius`; `Jitter_SameSeed_SameResult`; `Jitter_DifferentSeed_DifferentResult`; `Jitter_NeverExceedsNoiseAmount`; `ExitLedge_IsMirrorOfTunnelEnd_AcrossPlatform` (assert z signs opposite, x equal, y equal); `Defaults_ChasmRadiusFitsInsideDome` (platform radius + a clear gap < domeRadius − ringWidth).
- [ ] **Step 2: Run to confirm failure.** Unity Test Runner, Edit Mode, or `Unity -batchmode -runTests -testPlatform EditMode -projectPath . -testResults results.xml`. Expected: compile failure/tests failing because the types don't exist.
- [ ] **Step 3: Implement the settings class and `BossRoomLayout`.** Spiral: parametrize angle by `t * spiralTurns * 2π`, radius from the ring middle (`domeRadius − ringWidth/2`) while height rises along the dome wall using the dome's ellipse profile; the final point is near the dome top. Jitter: `System.Random(seed ^ index * 7919)`, offset sampled in a sphere scaled by `noiseAmount`.
- [ ] **Step 4: Re-run tests.** Expected: all pass.
- [ ] **Step 5: Checkpoint.** Offer a commit when the user asks.

### Task 2: Builder for static geometry

**Files:**
- Create: `Assets/Project/Scripts/Editor/BossRoom/BossRoomBuilder.cs`
- Test: `Assets/Project/Tests/Editor/BossRoomBuilderTests.cs`

**Interfaces:**
- Consumes: `BossRoomSettings`, `BossRoomLayout` (Task 1).
- Produces:
  - `static class BossRoomBuilder` with `[MenuItem("Tools/Build Boss Room")] static void BuildFromMenu()` and `static GameObject Build(BossRoomSettings s)`, which deletes any existing root named `BossRoom` and returns a new root with children named exactly: `Tunnel`, `Dome`, `ChasmFloor` (with a trigger collider named `KillVolume`), `Platform`, `EntryBridge`, `ExitBridge`, `ExitOpening`, `Brazier`, `CoalTrail`, `FireBowl`.

- [ ] **Step 1: Write failing tests** (Edit Mode): `Build_CreatesAllNamedChildren`; `Build_Twice_LeavesExactlyOneBossRoom`; `Build_SameSettings_SameVertexPositionsOnDome` (compare mesh vertices across two builds); `Platform_RadiusAndHeightMatchSettings` (renderer bounds within 0.1 of settings); `EntryBridge_EndsTouchTunnelLedgeAndPlatformEdge` (bridge bounds min/max z reach within 0.25 of `TunnelEnd` and the platform edge); `ExitBridge_IsOnOppositeSideOfPlatformFromEntry`; `AllPiecesAreProBuilderMeshes` (each static piece has a `ProBuilderMesh` component, so they stay hand-editable); `KillVolume_IsTriggerBelowPlatformBase`.
- [ ] **Step 2: Run to confirm failure** (same runner command as Task 1). Expected: `BossRoomBuilder` not defined.
- [ ] **Step 3: Implement `Build`.** Use `ShapeGenerator.CreateShape` (`ShapeType.Cube`, `Cylinder`, `Sphere`/`Cube`) from ProBuilder; flip face normals inward for Tunnel and Dome (`ProBuilderMesh.faces` with `Face.Reverse()`); build the dome as a half-sphere, scaled to `domeRadius`/`domeHeight`, with the lower part cut by the ring-floor/chasm (ring as a hollow cylinder, chasm floor as a disc far below). Apply `BossRoomLayout.Jitter` to vertices of Tunnel, Dome and Platform side, then `ToMesh()` and `Refresh()` so shading is flat. Bridge = a thin box, rotated and sized to span endpoints, plus planks as child boxes. Exit bridge is the same piece but rotated upright (folded) and pivoted at the platform edge. Assign a plain dark rock URP material to rock pieces and a brown one to bridges (create materials under `Assets/Project/Materials/Environment/` if missing). `BuildFromMenu` calls `Build(new BossRoomSettings())` and selects the result.
- [ ] **Step 4: Re-run tests.** Expected: all pass.
- [ ] **Step 5: Run the menu item in the editor.** Visually confirm the room reads correctly (tunnel opens onto the dome, platform in the middle, bridge connects). Checkpoint; offer a commit when the user asks.

### Task 3: Coal trail and brazier

**Files:**
- Modify: `Assets/Project/Scripts/Editor/BossRoom/BossRoomBuilder.cs` (add `BuildCoalTrail`)
- Test: `Assets/Project/Tests/Editor/BossRoomBuilderTests.cs` (add tests)

**Interfaces:**
- Consumes: `BossRoomLayout.CoalPath`, `BossRoomLayout.TunnelEnd`.
- Produces: `CoalTrail` children `Coal_00 … Coal_{coalCount-1}` ordered by lighting sequence; each has an empty child `FirePoint` (where fire and a light are added later). `Brazier` sits at `Coal_00`.

- [ ] **Step 1: Write failing tests:** `CoalTrail_HasCoalCountChildren_NamedInOrder`; `CoalTrail_FirstSegmentIsAtBrazier`; `CoalTrail_LastSegmentIsNearFireBowl` (within 1 m); `CoalTrail_EachSegmentHasFirePoint`; `CoalTrail_Names_ZeroPaddedTwoDigits`.
- [ ] **Step 2: Run to confirm failure.**
- [ ] **Step 3: Implement `BuildCoalTrail`:** for each path point create a small ProBuilder cube (about 0.4 m) named `Coal_{i:00}`, with a dark emissive-capable material and an empty `FirePoint` child at the top. Place `Brazier` (a short ProBuilder cylinder bowl) at the first point and `FireBowl` at the last. Call it from `Build`.
- [ ] **Step 4: Re-run all tests.** Expected: all pass.
- [ ] **Step 5: Run the menu item, check the spiral visually.** Confirm the trail follows the ring and climbs the wall, with no gaps.

### Task 4: ProBuilder hand-sculpt guide

**Files:**
- Create: `docs/superpowers/plans/boss-room-probuilder-guide.md`

- [ ] **Step 1: Write a short guide** (one page) covering: opening ProBuilder (Tools > ProBuilder > ProBuilder Window), selecting a generated piece, switching between vertex/edge/face modes (keys 1/2/3/4 in this version's default), moving vertices, extruding faces, re-running the menu item (it replaces the room, so hand-edits are lost; duplicate `BossRoom` and disable the copy first to keep edits), and which spots matter most: tunnel entrance, dome ceiling, platform rim.
- [ ] **Step 2: Hand off.** Tell the user how to run the menu item and how to revert (see below).

## Revert path

All work is on `level/boss-room`, branched from `main` at `5f495e8`. If the user rejects the result: `git switch main`, then delete the branch (`git branch -D level/boss-room`), after which the user builds the base layout by hand in ProBuilder. The design and plan docs stay available on the branch if wanted.
