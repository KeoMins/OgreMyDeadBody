# Team Workflow: Ogre My Dead Body

How we work in the same Unity project without breaking each other's work.

## The core idea

Unity breaks in Git when two people edit **the same file**, especially scenes and prefabs, which can't be merged by hand. So we avoid it by design:

1. **Everyone owns their own folders.** Nobody edits another person's files without asking.
2. **Everyone builds in their own sandbox scene.** Only one person edits the main scene.
3. **We hand work to each other as prefabs**, not by editing each other's scenes.
4. **We merge small and often**, so branches never drift far from `main`.

## Ownership

| Person | Role | Owns (folders under `Assets/_Project/`) | Sandbox scene |
|---|---|---|---|
| Aarav | Player & Combat | `Scripts/Player`, `Prefabs/Player`, `Animations/Player` | `Sandbox_Aarav` |
| Keo | Level & Lighting | `Scripts/Level`, `Prefabs/Level`, `Art/Environment`, **all `Scenes/Levels/` scenes** | `Sandbox_Keo` |
| Mikai | Enemies & Boss | `Scripts/Enemies`, `Prefabs/Enemies`, `Animations/Enemies` | `Sandbox_Mikai` |
| Chris | Puzzle, UI & Flow | `Scripts/Puzzle`, `Scripts/UI`, `Scripts/Managers`, `Prefabs/UI`, `Prefabs/Puzzle`, `Audio`, `Scenes/MainMenu` | `Sandbox_Chris` |

**Shared files** (`Scripts/Shared`, `ProjectSettings/`, `Packages/`) can be changed by anyone, but only through a pull request that everyone is told about.

## Folder structure

```
Assets/
  _Project/
    Scripts/
      Player/        (Aarav)
      Level/         (Keo)
      Enemies/       (Mikai)
      Puzzle/        (Chris)
      UI/            (Chris)
      Managers/      (Chris)
      Shared/        (everyone, via PR)
    Prefabs/
      Player/ Level/ Enemies/ Puzzle/ UI/
    Scenes/
      MainMenu.unity        (Chris only)
      Levels/               (Keo only)
        01_WakeUpCave.unity
        02_MobRoom.unity
        03_PuzzleRoom.unity
        04_BossArena.unity  (starts with the tunnel where the flashlight dies)
      Sandbox_Aarav.unity
      Sandbox_Keo.unity
      Sandbox_Mikai.unity
      Sandbox_Chris.unity
    Art/ Animations/ Audio/ Materials/   (each with a subfolder per owner)
  ThirdParty/          (downloaded packs; don't edit them, copy what you need into _Project)
```

## Shared agreements ("contracts")

Agree on these on day one, push them first (branch `shared/core-scripts`), and don't change them without telling the group:

- **Tags:** `Player`, `Enemy`, `Boss`, `Interactable`
- **Layers:** `Player`, `Enemy`, `Ground`, `Interactable`. **One person adds all layers and tags** (they live in `ProjectSettings/TagManager.asset`, which conflicts easily).
- **`Health.cs`** (Shared): `maxHealth`, `currentHealth`, `TakeDamage(int amount)`, `Heal(int amount)`, and an `OnDeath` event and `OnHealthChanged` event. The player, mobs, and the boss all use it.
- **`Gate.cs`** (Shared): `Open()` and `Close()`.
- **Player, enemies, and the boss all take damage through `Health.TakeDamage()`.** Aarav's sword calls it on enemies; Mikai's enemies call it on the player; Chris's HUD listens to `OnHealthChanged`.

## How features get into the game

Each area of the cave is its own scene. Walking through an area's exit fades to black, loads the next scene, and fades back in. Only Keo edits the level scenes. Everyone else delivers **prefabs**:

| Who | Delivers | Keo does |
|---|---|---|
| Aarav | `Player` prefab (camera, controller, sword, flashlight) | Places it at the spawn point |
| Mikai | `Mob` and `Ogre` prefabs | Places them in the rooms |
| Chris | `GameManager`, `UI Canvas`, `Puzzle` prefabs | Places them, connects the puzzle to a gate |
| Keo | Rooms, gates, lights | Wires gates to "all enemies dead" and the puzzle's solved event |

### Scene flow between areas
- **`GameManager`** (Chris) is created once and survives scene loads (`DontDestroyOnLoad`). It holds the fade-to-black screen and the player's saved stats: health, max health, sword level, whether they have the flashlight/torch.
- **`SceneExit`** (Chris writes it, Keo places it) is a trigger at each area's exit. When the player walks in, it calls `GameManager.Instance.LoadArea("02_MobRoom")`, which fades out, loads the scene, and fades in.
- **Every level scene has its own `Player` prefab** at the spawn point. On `Start`, the player reads its stats from the `GameManager`, so upgrades carry over between areas.
- **Dying reloads the current area**, which gives you checkpoints for free.
- To test a level scene directly (without starting from the menu), the `GameManager` prefab should also be placed in each scene, and it deletes itself if one already exists.

Prefabs work even when they're rough, so ship an ugly first version early and improve it afterward. Everyone can drop another person's prefab into their own sandbox scene to test how it works with their stuff.

## Branches

- **`main`** always opens and plays. Nobody commits to it directly (turn on branch protection in GitHub: Settings → Branches).
- **Feature branches**, named `area/what`, short-lived (1-3 days):
  - `player/movement`, `player/sword-combat`, `player/flashlight`
  - `level/wake-up-cave`, `level/mob-room`, `level/lighting`
  - `enemies/basic-mob`, `enemies/ogre-boss`
  - `ui/pause-menu`, `ui/health-hud`, `puzzle/rotation-puzzle`
- Delete the branch after it merges.

## Daily workflow

**Start of work session:**
```
git checkout main
git pull
git checkout -b player/sword-combat     # new branch (or `git checkout <branch>` to continue one)
```
If you're continuing a branch that's a day or more old, also run `git merge main` so you have everyone's latest work.

**While working:** commit often with clear messages.
```
git add .
git commit -m "Add sword swing and hit detection"
git push -u origin player/sword-combat
```
(GitHub Desktop does the same with buttons.)

**When a feature works:**
1. Open the project once more, press Play in your sandbox scene, and make sure nothing is broken and there are no red errors in the Console.
2. `git merge main` into your branch, open Unity, and check it still works.
3. Push, then open a **Pull Request** into `main` on GitHub.
4. Post in the group chat: "PR for sword combat, touches Shared/Health.cs."
5. A teammate pulls your branch, opens it, and plays it for a minute. Then they merge it. (During crunch time, merging your own PR after telling the group is fine, as long as the project still opens.)
6. Everyone pulls `main` the next time they start working.

## Merging everything together

- **Merge into `main` often**, each time something small works. Several small merges are much safer than one big one.
- **Integration day (Sun, Nov 22):** everyone's work is in `main` by the evening. Keo places the prefabs into `01_WakeUpCave` and `02_MobRoom`, and the whole group plays through it together. Record the backup video on Mon, Nov 23.
- **After the halfway check:** do a quick integration every 2-3 days.

## Unity rules

1. **Don't edit another person's scene or prefab.** Ask them, or copy it into your own folder.
2. **Don't edit scenes in shared branches.** Use your sandbox scene, and save it often.
3. **Always commit `.meta` files** with their assets. Never delete or rename files outside of Unity, since it breaks the `.meta` link.
4. **Move and rename files inside the Unity Project window**, not in Finder or Explorer.
5. **Don't change `ProjectSettings/` or `Packages/` casually** (Input actions, render pipeline, Unity version). Ask first, and do it in a PR.
6. **Same Unity version for everyone.** Don't accept a "Upgrade project?" prompt.
7. **Before importing a big pack, tell the group.** Git LFS must be on for large files.
8. **Don't commit `Library/`, `Temp/`, `Logs/`, `Builds/`.** The `.gitignore` handles it.
9. **Save before you commit** (File → Save, and also Save Project), or the changes don't make it in.

## If there's a merge conflict

- **In a script (`.cs`):** open the file, keep both people's changes where they make sense, delete the `<<<<<<<` lines, and test it.
- **In a scene or prefab (`.unity`, `.prefab`):** don't try to fix it by hand. Pick one version (`git checkout --theirs <file>` or `--ours <file>`), then redo the smaller change in Unity. Tell the other person.
- **In `TagManager.asset`** (tags/layers): keep both sets of additions.
- If you're stuck, ask in the group chat before forcing anything, and never `git push --force` on `main`.

## Before you open a pull request

- [ ] The project opens with no errors in the Console
- [ ] I tested my feature in my sandbox scene
- [ ] I merged the latest `main` into my branch
- [ ] I didn't change anyone else's scene, prefab, or folder
- [ ] My PR title says what it does and what shared files it touches

## Making sure everyone contributes

The rubric needs check-ins from at least two people, but aim for **every person committing at least every day or two**. Small, clear commits, each made under your own name, show your professor who did what.
