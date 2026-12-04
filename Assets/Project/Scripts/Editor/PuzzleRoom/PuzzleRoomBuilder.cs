using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace PuzzleRoom
{
    /// <summary>
    /// Generates the puzzle room under one "PuzzleRoom" root and wires it up (pillars, plaques, button, alcoves, gate, exit).
    /// Run it from Tools > Build Puzzle Room. Rebuilding replaces the room but keeps riddle text you edited on RotationPuzzle.
    /// Runtime scripts live in Assembly-CSharp, which the editor assembly can't reference, so they are added by name.
    /// </summary>
    public static class PuzzleRoomBuilder
    {
        public const string RootName = "PuzzleRoom";
        const string MaterialDir = "Assets/Project/Materials/Environment";
        const string PuzzleRootPrefabPath = "Assets/Project/Prefabs/Puzzle/PuzzleRoot.prefab";
        const string PlayerPrefabGuid = "9fbdf617e2e314fc1ace7427ed4ea90e";
        const string SwordModelGuid = "9891eec797d45634dbf057ab61a81d15";
        const string FlashlightModelGuid = "74b1d93aeb749c845bb0f4aed171c8ea";
        const string GameManagerGuid = "58e7cbc36f93c424cb09c6b76d0b5787";
        const string SkeletonPrefabGuid = "5f2bea3d0988463ebfb8adca0c719f92";
        const string FenceLeafGuid = "5ed047d4cc35d174eaccd9a2e59f860f";        // MetObj_Fence1, the MobRoom gate's leaf
        const string WallTorchPrefabGuid = "c6e4d33bb855020619256de90daa0ffe";  // SM_LPD_Light_TorchWallLit_01

        // the MobRoom gate: a root scaled (0.3, 0.35, 0.35) and turned 90 degrees, hinges at local z = +-12.9, leaf at (0, 6.68, -+6.45)
        static readonly Vector3 GateScale = new Vector3(0.3f, 0.35f, 0.35f);
        const float GateHingeZ = 12.9f;
        static readonly Vector3 GateLeafLocal = new Vector3(0f, 6.68f, 6.45f);

        [MenuItem("Tools/Build Puzzle Room")]
        static void BuildFromMenu()
        {
            var root = Build();
            Undo.RegisterCreatedObjectUndo(root, "Build Puzzle Room");
            Selection.activeGameObject = root;
            EnsureGameManager();
            DimScene();

            // The Player prefab brings its own camera; a second scene camera would fight it.
            var cam = GameObject.FindWithTag("MainCamera");
            if (cam != null && cam.activeSelf && !cam.transform.IsChildOf(root.transform))
            {
                Undo.RecordObject(cam, "Disable scene camera");
                cam.SetActive(false);
                Debug.Log("Build Puzzle Room: disabled the scene's Main Camera because the Player prefab has its own.");
            }
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        public static GameObject Build()
        {
            // keep riddle text edited in the Inspector across rebuilds
            string[] riddles = (string[])PuzzleRoomLayout.DefaultRiddles.Clone();
            GameObject existing;
            while ((existing = GameObject.Find(RootName)) != null)
            {
                ReadRiddles(existing, riddles);
                Object.DestroyImmediate(existing);
            }

            var root = new GameObject(RootName);
            var stone = Mat("PuzzleRoom_Stone", new Color(0.22f, 0.2f, 0.19f), false);
            var floorMat = Mat("PuzzleRoom_Floor", new Color(0.15f, 0.14f, 0.13f), false);
            var wood = Mat("PuzzleRoom_Wood", new Color(0.3f, 0.19f, 0.1f), false);
            var plaqueMat = Mat("PuzzleRoom_Plaque", new Color(0.12f, 0.11f, 0.1f), false);
            var discMat = Mat("PuzzleRoom_Disc", new Color(0.35f, 0.32f, 0.28f), false);
            var buttonMat = Mat("PuzzleRoom_Button", new Color(0.7f, 0.1f, 0.1f), false);
            var gold = Mat("PuzzleRoom_Sun", new Color(1f, 0.8f, 0.3f), true);
            var moon = Mat("PuzzleRoom_Moon", new Color(0.75f, 0.85f, 1f), true);

            var geo = new GameObject("Geometry");
            geo.transform.SetParent(root.transform, false);

            BuildShell(geo, stone, floorMat);
            var doors = new Component[2];
            var spawns = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                BuildAlcove(geo, side, stone, floorMat);
                doors[i] = BuildAlcoveDoor(root, side, wood);
                spawns[i] = BuildSpawnPoint(root, side);
                BuildCarving(root, side, side > 0 ? gold : moon, stone, side > 0);
            }

            var puzzleRoot = BuildPillars(root, riddles, plaqueMat, discMat, out Component puzzle);
            var button = BuildButton(root, puzzle, stone, buttonMat);
            SetObject(puzzle, "button", button);

            var gate = BuildGate(root);
            var barrier = BuildGateBarrier(root);
            var cutscene = new GameObject("GateCutscene");
            cutscene.transform.SetParent(root.transform, false);
            var cs = AddScript(cutscene, "GateCutscene");
            SetObject(cs, "gate", gate);
            SetObject(cs, "barrier", barrier);

            var exit = BuildExit(root);

            var spawner = new GameObject("AlcoveSpawner");
            spawner.transform.SetParent(root.transform, false);
            var sp = AddScript(spawner, "AlcoveSpawner");
            SetObject(sp, "puzzle", puzzle);
            SetObjects(sp, "doors", doors);
            SetObjects(sp, "spawnPoints", spawns);
            SetObject(sp, "skeletonPrefab", LoadByGuid(SkeletonPrefabGuid));

            AddCall(puzzle, "onWrong", sp, "Spawn");
            AddCall(puzzle, "onSolved", cs, "Play");
            AddCall(puzzle, "onSolved", exit, "Arm");

            BuildTorches(root);
            BuildPlayerSpawn(root);

            // the mobs' NavMesh is built from the room at load; the pillars and the button pedestal must block it too,
            // or the skeletons walk straight through them
            var nav = AddScript(geo, "RuntimeNavMesh");
            SetObjects(nav, "extraGeometry", new Object[] { puzzleRoot.transform, button.transform });

            return root;
        }

        // ---------- shell ----------

        static void BuildShell(GameObject geo, Material stone, Material floorMat)
        {
            const float hw = PuzzleRoomLayout.RoomHalfWidth;
            const float s = PuzzleRoomLayout.RoomSouthZ;
            const float n = PuzzleRoomLayout.RoomNorthZ;
            const float h = PuzzleRoomLayout.WallHeight;
            const float t = PuzzleRoomLayout.WallThickness;
            const float gw = PuzzleRoomLayout.GateWidth * 0.5f;
            const float aw = PuzzleRoomLayout.AlcoveWidth * 0.5f;
            const float ac = PuzzleRoomLayout.AlcoveCenterZ;
            const float ah = PuzzleRoomLayout.AlcoveHeight;
            const float exitEnd = n + PuzzleRoomLayout.ExitDepth;

            Box("Floor", geo, new Vector3(0f, -0.25f, (s + exitEnd) * 0.5f), new Vector3(hw * 2f + 2 * t, 0.5f, exitEnd - s + 2 * t), floorMat);
            Box("Ceiling", geo, new Vector3(0f, h + 0.3f, (s + n) * 0.5f), new Vector3(hw * 2f + 2 * t, 0.6f, n - s + 2 * t), stone);

            // south wall has an opening for the entrance tunnel, lintel above
            float ew = PuzzleRoomLayout.EntranceWidth * 0.5f;
            float eh = PuzzleRoomLayout.EntranceHeight;
            Box("SouthWallWest", geo, new Vector3(-(ew + hw + t) * 0.5f, h * 0.5f, s - t * 0.5f), new Vector3(hw + t - ew, h, t), stone);
            Box("SouthWallEast", geo, new Vector3((ew + hw + t) * 0.5f, h * 0.5f, s - t * 0.5f), new Vector3(hw + t - ew, h, t), stone);
            Box("SouthWallLintel", geo, new Vector3(0f, (eh + h) * 0.5f, s - t * 0.5f), new Vector3(ew * 2f, h - eh, t), stone);

            // entrance tunnel running south from the opening, closed at the far end
            float el = PuzzleRoomLayout.EntranceLength;
            float tz = s - el * 0.5f;
            Box("EntranceFloor", geo, new Vector3(0f, -0.25f, tz), new Vector3(ew * 2f + 2 * t, 0.5f, el), floorMat);
            Box("EntranceCeiling", geo, new Vector3(0f, eh + 0.3f, tz), new Vector3(ew * 2f + 2 * t, 0.6f, el), stone);
            Box("EntranceWallWest", geo, new Vector3(-ew - t * 0.5f, eh * 0.5f, tz), new Vector3(t, eh, el), stone);
            Box("EntranceWallEast", geo, new Vector3(ew + t * 0.5f, eh * 0.5f, tz), new Vector3(t, eh, el), stone);
            Box("EntranceBackWall", geo, new Vector3(0f, eh * 0.5f, s - el - t * 0.5f), new Vector3(ew * 2f + 2 * t, eh, t), stone);

            // side walls have a gap for the alcove door; a lintel closes it above
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                string nm = i == 0 ? "West" : "East";
                float x = side * (hw + t * 0.5f);
                float z0 = ac - aw, z1 = ac + aw;
                Box(nm + "WallSouth", geo, new Vector3(x, h * 0.5f, (s + z0) * 0.5f), new Vector3(t, h, z0 - s), stone);
                Box(nm + "WallNorth", geo, new Vector3(x, h * 0.5f, (z1 + n) * 0.5f), new Vector3(t, h, n - z1), stone);
                Box(nm + "WallLintel", geo, new Vector3(x, (ah + h) * 0.5f, ac), new Vector3(t, h - ah, z1 - z0), stone);
            }

            // north wall has a gap for the gate (opening is as high as the gate), lintel above
            float gh = PuzzleRoomLayout.GateHeight;
            Box("NorthWallWest", geo, new Vector3(-(gw + hw) * 0.5f, h * 0.5f, n + t * 0.5f), new Vector3(hw - gw, h, t), stone);
            Box("NorthWallEast", geo, new Vector3((gw + hw) * 0.5f, h * 0.5f, n + t * 0.5f), new Vector3(hw - gw, h, t), stone);
            Box("NorthWallLintel", geo, new Vector3(0f, (gh + h) * 0.5f, n + t * 0.5f), new Vector3(gw * 2f, h - gh, t), stone);

            // exit corridor beyond the gate
            float cz = (n + exitEnd) * 0.5f;
            float cl = exitEnd - n;
            Box("ExitWallWest", geo, new Vector3(-gw - t * 0.5f, h * 0.5f, cz + t * 0.5f), new Vector3(t, h, cl + t), stone);
            Box("ExitWallEast", geo, new Vector3(gw + t * 0.5f, h * 0.5f, cz + t * 0.5f), new Vector3(t, h, cl + t), stone);
            Box("ExitBackWall", geo, new Vector3(0f, h * 0.5f, exitEnd + t * 0.5f), new Vector3(gw * 2f + 2 * t, h, t), stone);
            Box("ExitCeiling", geo, new Vector3(0f, h + 0.3f, cz), new Vector3(gw * 2f + 2 * t, 0.6f, cl + t), stone);
        }

        static void BuildAlcove(GameObject geo, int side, Material stone, Material floorMat)
        {
            float hw = PuzzleRoomLayout.RoomHalfWidth;
            float d = PuzzleRoomLayout.AlcoveDepth;
            float aw = PuzzleRoomLayout.AlcoveWidth;
            float ah = PuzzleRoomLayout.AlcoveHeight;
            float ac = PuzzleRoomLayout.AlcoveCenterZ;
            float t = PuzzleRoomLayout.WallThickness;
            string nm = side < 0 ? "WestAlcove" : "EastAlcove";
            float cx = side * (hw + d * 0.5f);

            Box(nm + "Floor", geo, new Vector3(cx, -0.25f, ac), new Vector3(d, 0.5f, aw), floorMat);
            Box(nm + "Ceiling", geo, new Vector3(cx, ah + 0.3f, ac), new Vector3(d, 0.6f, aw + 2 * t), stone);
            Box(nm + "Back", geo, new Vector3(side * (hw + d + t * 0.5f), ah * 0.5f, ac), new Vector3(t, ah + 0.6f, aw + 2 * t), stone);
            Box(nm + "SideSouth", geo, new Vector3(cx, ah * 0.5f, ac - aw * 0.5f - t * 0.5f), new Vector3(d, ah, t), stone);
            Box(nm + "SideNorth", geo, new Vector3(cx, ah * 0.5f, ac + aw * 0.5f + t * 0.5f), new Vector3(d, ah, t), stone);
        }

        // two leaves hinged on the opening's edges; they swing into the alcove
        static Component BuildAlcoveDoor(GameObject root, int side, Material wood)
        {
            float hw = PuzzleRoomLayout.RoomHalfWidth;
            float ac = PuzzleRoomLayout.AlcoveCenterZ;
            float half = PuzzleRoomLayout.AlcoveWidth * 0.5f;
            float h = PuzzleRoomLayout.AlcoveHeight - 0.1f;

            var door = new GameObject(side < 0 ? "WestAlcoveDoor" : "EastAlcoveDoor");
            door.transform.SetParent(root.transform, false);
            door.transform.position = new Vector3(side * hw, 0f, ac);
            var gate = AddScript(door, "SwingGate");

            var hinges = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float dir = i == 0 ? -1f : 1f;   // leaf 0 hangs on the south edge, leaf 1 on the north edge
                var hinge = new GameObject(i == 0 ? "HingeSouth" : "HingeNorth").transform;
                hinge.SetParent(door.transform, false);
                hinge.position = new Vector3(side * hw, 0f, ac + dir * half);
                var panel = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.12f, h, half - 0.05f));
                Piece(panel, "Panel", hinge.gameObject, wood, true);
                panel.transform.position = hinge.position + new Vector3(0f, h * 0.5f, -dir * (half * 0.5f));
                hinges[i] = hinge;
            }

            // west: south leaf -90, north leaf +90 swings toward -X; east is the mirror image
            float a = side < 0 ? -90f : 90f;
            var so = new SerializedObject(gate);
            var leaves = so.FindProperty("leaves");
            leaves.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                var e = leaves.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("hinge").objectReferenceValue = hinges[i];
                e.FindPropertyRelative("openAngle").floatValue = i == 0 ? a : -a;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return gate;
        }

        static Transform BuildSpawnPoint(GameObject root, int side)
        {
            var go = new GameObject(side < 0 ? "WestAlcoveSpawn" : "EastAlcoveSpawn");
            go.transform.SetParent(root.transform, false);
            go.transform.position = PuzzleRoomLayout.AlcoveSpawn(side);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(-side, 0f, 0f));   // faces the room
            return go.transform;
        }

        // sun (east) / moon (west) carved above the alcove door, on the lintel's room-facing side
        static void BuildCarving(GameObject root, int side, Material glow, Material stone, bool sun)
        {
            var carving = new GameObject(sun ? "SunCarving" : "MoonCarving");
            carving.transform.SetParent(root.transform, false);
            float x = side * (PuzzleRoomLayout.RoomHalfWidth - 0.06f);
            var centre = new Vector3(x, 5f, PuzzleRoomLayout.AlcoveCenterZ);

            var disc = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 24, 0.6f, 0.08f, 1);
            Piece(disc, "Disc", carving, glow, false);
            disc.transform.position = centre;
            disc.transform.rotation = Quaternion.Euler(0f, 0f, 90f);   // axis along X so the face looks into the room

            if (sun)
            {
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * Mathf.PI * 0.25f;
                    var radial = new Vector3(0f, Mathf.Sin(ang), Mathf.Cos(ang));
                    var ray = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.08f, 0.08f, 0.4f));
                    Piece(ray, $"Ray_{k}", carving, glow, false);
                    ray.transform.position = centre + radial * 1.0f;
                    ray.transform.rotation = Quaternion.LookRotation(radial);
                }
            }
            else
            {
                // a stone-coloured disc nudged over the first one leaves a crescent
                var bite = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 24, 0.5f, 0.08f, 1);
                Piece(bite, "Bite", carving, stone, false);
                bite.transform.position = centre + new Vector3(-side * 0.02f, 0.05f, 0.3f);
                bite.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        // ---------- pillars, plaques, button ----------

        static GameObject BuildPillars(GameObject root, string[] riddles, Material plaqueMat, Material discMat, out Component puzzle)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PuzzleRootPrefabPath);
            var puzzleRoot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            puzzleRoot.transform.SetParent(root.transform, false);
            puzzleRoot.transform.localPosition = Vector3.zero;
            puzzleRoot.transform.localRotation = Quaternion.identity;

            puzzle = puzzleRoot.GetComponent(System.Type.GetType("RotationPuzzle, Assembly-CSharp"));
            var so = new SerializedObject(puzzle);
            var pillars = so.FindProperty("pillars");
            for (int i = 0; i < pillars.arraySize && i < 4; i++)
            {
                var pillar = (Component)pillars.GetArrayElementAtIndex(i).objectReferenceValue;
                pillar.transform.position = PuzzleRoomLayout.PillarPosition(i);
                pillar.transform.rotation = Quaternion.identity;
                var ls = pillar.transform.localScale;
                pillar.transform.localScale = new Vector3(ls.x, PuzzleRoomLayout.PillarHeight, ls.z);

                var disc = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 24, 0.9f, 0.04f, 1);
                Piece(disc, $"Disc_{PuzzleRoomLayout.Numerals[i]}", root, discMat, false);
                disc.transform.position = new Vector3(pillar.transform.position.x, 0.02f, 0f);

                // numeral inlaid in the floor in front of the pillar, readable from the south
                Text($"FloorNumeral_{PuzzleRoomLayout.Numerals[i]}", root.transform,
                     new Vector3(pillar.transform.position.x, 0.05f, -1.2f), Quaternion.Euler(90f, 0f, 0f),
                     new Vector2(1.2f, 1f), $"<b>{PuzzleRoomLayout.Numerals[i]}</b>", 10f, false, new Color(1f, 0.8f, 0.4f));

                BuildPlaque(root, i, riddles[i], plaqueMat);
            }

            var solution = so.FindProperty("solution");
            solution.arraySize = PuzzleRoomLayout.Solution.Length;
            for (int i = 0; i < solution.arraySize; i++) solution.GetArrayElementAtIndex(i).intValue = PuzzleRoomLayout.Solution[i];
            // the prefab ships with an old, target-less onSolved call (Gate.Open); the room wires its own
            so.FindProperty("onSolved.m_PersistentCalls.m_Calls").arraySize = 0;
            so.FindProperty("onWrong.m_PersistentCalls.m_Calls").arraySize = 0;
            var riddleProp = so.FindProperty("riddles");
            riddleProp.arraySize = riddles.Length;
            for (int i = 0; i < riddles.Length; i++) riddleProp.GetArrayElementAtIndex(i).stringValue = riddles[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return puzzleRoot;
        }

        static void BuildPlaque(GameObject root, int i, string riddle, Material plaqueMat)
        {
            var pos = PuzzleRoomLayout.PlaquePosition(i);
            var plaque = new GameObject($"Plaque_{PuzzleRoomLayout.Numerals[i]}");
            plaque.transform.SetParent(root.transform, false);

            var backing = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(2.6f, 1.5f, 0.15f));
            Piece(backing, "Backing", plaque, plaqueMat, true);
            backing.transform.position = pos;

            // hangs from the ceiling on two chains, above the pillar
            float top = pos.y + 0.75f;
            float len = PuzzleRoomLayout.WallHeight - top;
            for (int c = 0; c < 2; c++)
            {
                var chain = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.05f, len, 0.05f));
                Piece(chain, $"Chain_{c}", plaque, plaqueMat, false);
                chain.transform.position = new Vector3(pos.x + (c == 0 ? -1.1f : 1.1f), top + len * 0.5f, pos.z);
            }

            // text faces the player: readable from the south (-Z side)
            Text("Riddle", plaque.transform, pos + new Vector3(0f, 0f, -0.09f), Quaternion.identity, new Vector2(2.4f, 1.3f),
                 $"<size=140%><b>{PuzzleRoomLayout.Numerals[i]}</b></size>\n{riddle}", 4f, true, new Color(0.9f, 0.85f, 0.7f));
        }

        static Component BuildButton(GameObject root, Component puzzle, Material stone, Material buttonMat)
        {
            var pedestal = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.8f, 1f, 0.8f));
            Piece(pedestal, "SubmitButton", root, stone, true);
            pedestal.transform.position = PuzzleRoomLayout.ButtonPosition + Vector3.up * 0.5f;

            var cap = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.5f, 0.12f, 0.5f));
            Piece(cap, "Cap", pedestal.gameObject, buttonMat, false);
            cap.transform.position = PuzzleRoomLayout.ButtonPosition + Vector3.up * 1.06f;

            var button = AddScript(pedestal.gameObject, "PuzzleButton");
            SetObject(button, "puzzle", puzzle);
            SetObject(button, "cap", cap.transform);
            return button;
        }

        // ---------- gate, exit ----------

        // the same gate as the MobRoom: SwingGate + two hinges, each carrying a MetObj_Fence1 leaf
        static Component BuildGate(GameObject root)
        {
            var go = new GameObject("PuzzleRoomGate");
            go.transform.SetParent(root.transform, false);
            go.transform.position = PuzzleRoomLayout.GatePosition;
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            go.transform.localScale = GateScale;
            var gate = AddScript(go, "SwingGate");

            var hinges = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? 1f : -1f;   // leaf 0 is the "left" hinge at +Z
                var hinge = new GameObject(i == 0 ? "HingeLeft" : "HingeRight").transform;
                hinge.SetParent(go.transform, false);
                hinge.localPosition = new Vector3(0f, 0f, sign * GateHingeZ);
                var leaf = InstantiatePrefab(FenceLeafGuid, hinge);
                if (leaf != null) leaf.transform.localPosition = new Vector3(GateLeafLocal.x, GateLeafLocal.y, -sign * GateLeafLocal.z);
                else Debug.LogWarning("Build Puzzle Room: MetObj_Fence1 prefab not found, the gate has no fence.");
                hinges[i] = hinge;
            }

            var so = new SerializedObject(gate);
            var leaves = so.FindProperty("leaves");
            leaves.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                var e = leaves.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("hinge").objectReferenceValue = hinges[i];
                e.FindPropertyRelative("openAngle").floatValue = i == 0 ? 90f : -90f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return gate;
        }

        static Component BuildGateBarrier(GameObject root)
        {
            var go = new GameObject("GateBarrierZone");
            go.transform.SetParent(root.transform, false);
            go.transform.position = new Vector3(0f, 1.5f, PuzzleRoomLayout.RoomNorthZ - 1.6f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(PuzzleRoomLayout.GateWidth, 3f, 2.4f);
            var barrier = AddScript(go, "GateBarrier");
            var so = new SerializedObject(barrier);
            so.FindProperty("blockedMessage").stringValue = "The pillars must face the right way before the gate will open";
            so.ApplyModifiedPropertiesWithoutUndo();
            return barrier;
        }

        static Component BuildExit(GameObject root)
        {
            var go = new GameObject("PuzzleExit");
            go.transform.SetParent(root.transform, false);
            go.transform.position = PuzzleRoomLayout.ExitTriggerCenter;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(PuzzleRoomLayout.GateWidth, 3f, 2f);
            return AddScript(go, "PuzzleExit");
        }

        // ---------- lights, spawn ----------

        static void BuildTorches(GameObject root)
        {
            var torches = new GameObject("Torches");
            torches.transform.SetParent(root.transform, false);
            float x = PuzzleRoomLayout.RoomHalfWidth - 0.1f;
            var spots = new List<(Vector3 pos, Vector3 facing)>
            {
                (new Vector3(-x, 2.6f, -8f), Vector3.right), (new Vector3(x, 2.6f, -8f), Vector3.left),
                (new Vector3(-x, 2.6f, 9f), Vector3.right), (new Vector3(x, 2.6f, 9f), Vector3.left),
                (new Vector3(-4f, 2.6f, PuzzleRoomLayout.RoomSouthZ + 0.1f), Vector3.forward), (new Vector3(4f, 2.6f, PuzzleRoomLayout.RoomSouthZ + 0.1f), Vector3.forward),
                (new Vector3(-6f, 2.6f, PuzzleRoomLayout.RoomNorthZ - 0.1f), Vector3.back), (new Vector3(6f, 2.6f, PuzzleRoomLayout.RoomNorthZ - 0.1f), Vector3.back),
                // entrance tunnel and exit tunnel
                (new Vector3(-PuzzleRoomLayout.EntranceWidth * 0.5f + 0.1f, 2.4f, PuzzleRoomLayout.RoomSouthZ - 4f), Vector3.right),
                (new Vector3(PuzzleRoomLayout.EntranceWidth * 0.5f - 0.1f, 2.4f, PuzzleRoomLayout.RoomSouthZ - 8f), Vector3.left),
                (new Vector3(-PuzzleRoomLayout.GateWidth * 0.5f + 0.1f, 2.6f, PuzzleRoomLayout.RoomNorthZ + 8f), Vector3.right),
                (new Vector3(PuzzleRoomLayout.GateWidth * 0.5f - 0.1f, 2.6f, PuzzleRoomLayout.RoomNorthZ + 15f), Vector3.left),
            };
            for (int i = 0; i < spots.Count; i++)
            {
                var torch = InstantiatePrefab(WallTorchPrefabGuid, torches.transform);
                var holder = torch != null ? torch : new GameObject();
                holder.name = $"Torch_{i}";
                holder.transform.SetParent(torches.transform, false);
                holder.transform.SetPositionAndRotation(spots[i].pos, Quaternion.LookRotation(spots[i].facing));

                var light = new GameObject("Light");
                light.transform.SetParent(holder.transform, false);
                light.transform.position = spots[i].pos + spots[i].facing * 0.5f + Vector3.up * 0.3f;
                var l = light.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.65f, 0.3f);
                l.intensity = 8f;
                l.range = 12f;
                l.shadows = LightShadows.None;
            }
        }

        static void BuildPlayerSpawn(GameObject root)
        {
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.SetPositionAndRotation(PuzzleRoomLayout.PlayerSpawn, Quaternion.identity);
            var comp = AddScript(spawn, "PlayerSpawnPoint");
            if (comp == null) return;
            SetObject(comp, "playerPrefab", LoadByGuid(PlayerPrefabGuid));
            SetObject(comp, "swordModelPrefab", LoadByGuid(SwordModelGuid));
            SetObject(comp, "flashlightModelPrefab", LoadByGuid(FlashlightModelGuid));
        }

        // ---------- helpers ----------

        static void ReadRiddles(GameObject oldRoot, string[] into)
        {
            var type = System.Type.GetType("RotationPuzzle, Assembly-CSharp");
            if (type == null) return;
            var puzzle = oldRoot.GetComponentInChildren(type);
            if (puzzle == null) return;
            var p = new SerializedObject(puzzle).FindProperty("riddles");
            for (int i = 0; i < p.arraySize && i < into.Length; i++)
            {
                string s = p.GetArrayElementAtIndex(i).stringValue;
                if (!string.IsNullOrEmpty(s)) into[i] = s;
            }
        }

        static Component AddScript(GameObject go, string typeName)
        {
            var type = System.Type.GetType(typeName + ", Assembly-CSharp");
            if (type == null)
            {
                Debug.LogWarning($"Build Puzzle Room: script {typeName} not found; {go.name} has no behaviour.");
                return null;
            }
            return go.AddComponent(type);
        }

        static void SetObject(Object target, string field, Object value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetObjects(Object target, string field, Object[] items)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // adds a saved (no-argument) call to a UnityEvent field, the same thing the Inspector's + button does
        static void AddCall(Object owner, string eventField, Object target, string method)
        {
            if (owner == null || target == null) return;
            var so = new SerializedObject(owner);
            var calls = so.FindProperty(eventField + ".m_PersistentCalls.m_Calls");
            calls.arraySize++;
            var c = calls.GetArrayElementAtIndex(calls.arraySize - 1);
            c.FindPropertyRelative("m_Target").objectReferenceValue = target;
            var t = target.GetType();
            c.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue = t.FullName + ", " + t.Assembly.GetName().Name;
            c.FindPropertyRelative("m_MethodName").stringValue = method;
            c.FindPropertyRelative("m_Mode").intValue = 1;       // void, no arguments
            c.FindPropertyRelative("m_CallState").intValue = 2;  // runtime only
            c.FindPropertyRelative("m_Arguments.m_ObjectArgumentAssemblyTypeName").stringValue = "UnityEngine.Object, UnityEngine";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static TextMeshPro Text(string name, Transform parent, Vector3 pos, Quaternion rot, Vector2 size, string text,
                                float fontSize, bool autoSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            var t = go.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = size;
            t.text = text;
            t.fontSize = fontSize;
            t.enableAutoSizing = autoSize;
            if (autoSize) { t.fontSizeMin = 1f; t.fontSizeMax = fontSize; }
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            return t;
        }

        static ProBuilderMesh Box(string name, GameObject parent, Vector3 center, Vector3 size, Material mat)
        {
            var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            Piece(pb, name, parent, mat, true);
            pb.transform.position = center;
            return pb;
        }

        static ProBuilderMesh Piece(ProBuilderMesh pb, string name, GameObject parent, Material mat, bool collider)
        {
            pb.ToMesh();
            pb.Refresh();
            pb.gameObject.name = name;
            pb.transform.SetParent(parent.transform, false);
            pb.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) pb.gameObject.AddComponent<MeshCollider>().sharedMesh = pb.GetComponent<MeshFilter>().sharedMesh;
            return pb;
        }

        static Material Mat(string name, Color color, bool unlit)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null)
            {
                if (m.color != color) { m.color = color; EditorUtility.SetDirty(m); }
                return m;
            }
            if (!AssetDatabase.IsValidFolder(MaterialDir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Project/Materials"))
                    AssetDatabase.CreateFolder("Assets/Project", "Materials");
                AssetDatabase.CreateFolder("Assets/Project/Materials", "Environment");
            }
            m = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            m.color = color;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Object LoadByGuid(string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadMainAssetAtPath(path);
        }

        static GameObject InstantiatePrefab(string guid, Transform parent)
        {
            if (!(LoadByGuid(guid) is GameObject prefab)) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            return go;
        }

        static void EnsureGameManager()
        {
            var type = System.Type.GetType("GameManager, Assembly-CSharp");
            if (type == null || Object.FindAnyObjectByType(type) != null) return;
            if (!(LoadByGuid(GameManagerGuid) is GameObject prefab)) return;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Add GameManager");
            Debug.Log("Build Puzzle Room: added the GameManager prefab to this scene (it shows the death screen and handles respawn).");
        }

        // Only the scene's lighting settings change (no objects are touched, so hand edits to the room are safe).
        [MenuItem("Tools/Puzzle Room/Make Scene Dark")]
        static void MakeSceneDarkFromMenu()
        {
            DimScene();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("Puzzle Room: scene lighting set to dark (no sun, no ambient, no sky reflections). Save the scene.");
        }

        // a dark indoor room: no sun, almost no ambient light, and no sky reflections bouncing off the walls
        static void DimScene()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.01f, 0.01f, 0.012f);
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            RenderSettings.reflectionIntensity = 0f;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Directional && l.enabled)
                {
                    Undo.RecordObject(l, "Disable sun");
                    l.enabled = false;
                }
        }
    }
}
