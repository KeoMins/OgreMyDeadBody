# StartRoom Player Integration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Use the real Player prefab in StartRoom with working sword/flashlight pickups (left/right placement), "Press E" prompts, and hold-E mushroom healing for a player who spawns damaged.

**Architecture:** New small scripts follow the existing HintPopup pattern (self-building UI, no scene setup). Scene (`StartRoom.unity`) and `Player.prefab` are edited as YAML with Unity closed.

**Tech Stack:** Unity (URP), new Input System, TextMeshPro, C#.

**Spec:** Agreed in conversation 2026-11-23 (no spec file).

## Global Constraints

- Do not change `Health` public API (`TakeDamage`, `Heal`, `OnHealthChanged`, `OnDeath`).
- Player starts at 40/100 health; mushroom hold = 1.0 s, then instant +20 HP; mushrooms reusable, inactive at full health.
- Flashlight on LEFT of screen (x = -0.2), sword stays RIGHT (x = 0.35).
- Pickups: E, only when in range AND looking at the object. Sword `OnPickedUp` -> `ExitBarrier.Unlock()`.
- No Claude co-author trailer in commits.

## Review Focus

- Player looks away / leaves range mid-hold -> hold progress resets, no heal.
- Player at full health near mushrooms -> no prompt, no heal.
- Pickup destroyed while prompt showing -> prompt must hide (OnDestroy/OnDisable).
- Two prompt sources (pickup + mushroom) overlapping -> last caller wins, no stuck text.
- Heal never exceeds max (already guaranteed by `Health.Heal`).

---

### Task 1: InteractPrompt + look check

**Files:** Create `Assets/Project/Scripts/UI/InteractPrompt.cs`

**Interfaces:**
- Produces: `static void InteractPrompt.Show(string text)`, `static void InteractPrompt.Hide()`, `static bool InteractPrompt.IsLookingAt(Transform cam, Vector3 worldPoint, float minDot = 0.85f)`. Self-creating screen-space TMP text, lower-centre, same pattern as `HintPopup.Create()`.

- [ ] Implement as above; `IsLookingAt` = dot(cam.forward, normalized(point - cam.position)) >= minDot.
- [ ] Verify: Unity compiles with no console errors.

### Task 2: Pickups show prompt and require looking

**Files:** Modify `Scripts/Player/SwordPickup.cs`, `Scripts/Player/FlashlightPickup.cs`

**Interfaces:** Consumes Task 1 API.

- [ ] In `Update`, when `playerInRange != null` and `IsLookingAt(Camera.main.transform, transform.position)`: `InteractPrompt.Show("Press E to pick up sword")` / `"... flashlight"`; E equips as before. Otherwise `Hide()` if this pickup was showing it.
- [ ] `OnTriggerExit` and `OnDestroy` hide the prompt.

### Task 3: MushroomHeal

**Files:** Create `Scripts/Level/MushroomHeal.cs`

**Interfaces:** Consumes Task 1 and `Health.Heal(int)`, `Health.CurrentHealth`, `Health.maxHealth`. Fields: `int healAmount = 20`, `float holdSeconds = 1f`.

- [ ] Trigger tracks player's `Health` (tag `Player`). While in range, looking at the zone centre, below max health: prompt "Hold E to eat mushroom"; hold E accumulates time; at >= `holdSeconds` call `Heal(healAmount)` once and reset timer. Release E / look away / leave range resets timer.
- [ ] No prompt at full health.

### Task 4: Player start damage + health bar

**Files:** Create `Scripts/Player/PlayerStartHealth.cs` (`int startHealth = 40`; in `Start`, `TakeDamage(max - startHealth)`), create `Scripts/UI/HealthBarHUD.cs` (self-building bar subscribed to `Health.OnHealthChanged`, added by `PlayerStartHealth`).

- [ ] Verify in Play: bar shows 40/100 on spawn.

### Task 5: Prefab + scene wiring (Unity closed)

**Files:** Modify `Prefabs/Player/Player.prefab` (Flashlight localPosition x 0.2 -> -0.2; add `PlayerStartHealth` to Player), `Scenes/Levels/StartRoom.unity`.

- [ ] Scene: remove `PREVIEW_Walker`; add Player prefab instance at `PlayerSpawn` position.
- [ ] `Flashlight` object: add `FlashlightPickup` (keeps existing trigger). `StarterSword`: add trigger BoxCollider + `SwordPickup`; `OnPickedUp` -> `HintZone`'s `ExitBarrier.Unlock`.
- [ ] `MushroomHealth`: add trigger BoxCollider sized around the 3 mushrooms + `MushroomHeal`.
- [ ] Verify by YAML review (script GUIDs match `.meta`, fileIDs unique); then user opens Unity, presses Play.

### Task 6: Commit

- [ ] Commit on `level/mob-room`: `git add` new scripts, prefab, scene, plan. Message: "Integrate player, pickups, prompts, mushroom healing into StartRoom".
