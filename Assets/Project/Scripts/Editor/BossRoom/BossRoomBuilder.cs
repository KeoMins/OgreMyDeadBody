using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace BossRoom
{
    /// <summary>
    /// Generates the boss room as editable ProBuilder meshes under one "BossRoom" root.
    /// Dome centre is the origin, ledge floors are at y = 0, the tunnel enters from -Z, the exit is at +Z.
    /// There is no floor between the two ledges: the dome is a chasm with a platform in the middle.
    /// </summary>
    public static class BossRoomBuilder
    {
        public const string RootName = "BossRoom";
        const string MaterialDir = "Assets/Project/Materials/Environment";
        const string PlayerPrefabGuid = "9fbdf617e2e314fc1ace7427ed4ea90e";
        const string SwordModelGuid = "9891eec797d45634dbf057ab61a81d15";
        const string FlashlightModelGuid = "74b1d93aeb749c845bb0f4aed171c8ea";
        const string OgrePrefabGuid = "ac86b113e0aa444e3b43e63c870fd2a2";      // Prefabs/Enemies/Ogre.prefab
        const string GameManagerGuid = "58e7cbc36f93c424cb09c6b76d0b5787";
        // LowPolyDungeonFree pack
        const string BrazierPrefabGuid = "d50cff86a2e6a8d474d99ffe34f79fd4";   // SM_LPD_Light_BrazierTripodUnlit_01
        const string WallTorchPrefabGuid = "c6e4d33bb855020619256de90daa0ffe"; // SM_LPD_Light_TorchWallLit_01
        const string HeldTorchPrefabGuid = "32aa896d7524838362d850406848ab70"; // SM_LPD_Light_TorchHeld_01
        const string FirePrefabGuid = "6de0198a6200e7a9115dabf8f3ec4b59";      // FX_LPD_Fire
        const int PlatformSegments = 24;
        const float BridgeWidth = 2.5f;
        static readonly string[] PreservedChildren = { "FlashlightFailZone" };

        [MenuItem("Tools/Build Boss Room")]
        static void BuildFromMenu()
        {
            var root = Build(new BossRoomSettings());
            Undo.RegisterCreatedObjectUndo(root, "Build Boss Room");
            Selection.activeGameObject = root;
            MakeSceneDark();
            EnsureGameManager();

            // The Player prefab brings its own camera; a second scene camera would fight it.
            var cam = GameObject.FindWithTag("MainCamera");
            if (cam != null && cam.activeSelf && !cam.transform.IsChildOf(root.transform))
            {
                Undo.RecordObject(cam, "Disable scene camera");
                cam.SetActive(false);
                Debug.Log("Build Boss Room: disabled the scene's Main Camera because the Player prefab has its own. Re-enable it if you want it back.");
            }
        }

        public static GameObject Build(BossRoomSettings s)
        {
            // Pieces the user may have moved or tuned by hand survive a rebuild: they are lifted out of the old room
            // and put back in the new one in place of the generated version.
            var kept = new List<Transform>();
            GameObject existing;
            while ((existing = GameObject.Find(RootName)) != null)
            {
                kept.Clear();
                foreach (var name in PreservedChildren)
                {
                    var child = existing.transform.Find(name);
                    if (child == null) continue;
                    child.SetParent(null, true);
                    kept.Add(child);
                }
                Object.DestroyImmediate(existing);
            }

            var root = new GameObject(RootName);
            var rock = Mat("BossRoom_Rock", new Color(0.3f, 0.27f, 0.25f), false);
            var wood = Mat("BossRoom_Wood", new Color(0.35f, 0.22f, 0.11f), false);
            var coal = Mat("BossRoom_Coal", new Color(0.06f, 0.05f, 0.05f), false);
            var oil = Mat("BossRoom_Oil", new Color(0.03f, 0.03f, 0.04f), false);
            Mat("BossRoom_ExitGlow", new Color(1f, 0.93f, 0.7f), true); // BossFight lights ExitOpening with this colour when the ogre dies
            var exitDark = Mat("BossRoom_ExitDark", new Color(0.02f, 0.02f, 0.02f), false);

            // Dome grid is shared by the dome mesh and the tunnel mouth so their edges match exactly.
            int segments = BossRoomLayout.DomeSegments(s);
            float dTheta = 2f * Mathf.PI / segments;
            float theta0 = -Mathf.PI * 0.5f - dTheta * 0.5f; // cell 0 is centred on -Z (tunnel), cell S/2 on +Z (exit)
            var domeProfile = BossRoomLayout.DomeProfile(s);
            int rows = domeProfile.Length;
            var dome = Lathe(domeProfile, segments, theta0);

            int half = segments / 2;
            var frozen = new HashSet<(int, int)>();
            for (int r = 0; r <= 1; r++) for (int c = 0; c <= 1; c++) frozen.Add((r, c));
            for (int r = 0; r <= 2; r++) for (int c = half - 1; c <= half + 2; c++) frozen.Add((r, c % segments));
            var skipCells = new HashSet<(int, int)> { (0, 0) };
            for (int r = 0; r <= 1; r++) for (int c = half - 1; c <= half + 1; c++) skipCells.Add((r, c));

            var domeGrid = (Vector3[,])dome.Clone();
            for (int r = 1; r < rows - 1; r++)
                for (int c = 0; c < segments; c++)
                    if (!frozen.Contains((r, c)))
                        domeGrid[r, c] = BossRoomLayout.Jitter(dome[r, c], s, r * segments + c);
            Piece(MeshFromQuads(LatheQuads(domeGrid, segments, skipCells)), "Dome", root, rock, true);

            // Tunnel: straight box from the dome's mouth cell, running out along -Z.
            Piece(Extrude(s, new[] { dome[0, 0], dome[0, 1], dome[1, 1], dome[1, 0] }, Vector3.back, s.tunnelLength, true, 9000), "Tunnel", root, rock, true);

            // Two ledges (tunnel side and exit side) at floor level, with nothing between them.
            float inner = s.domeRadius - s.ringWidth;
            var notLedge = new HashSet<(int, int)>();
            for (int c = 0; c < segments; c++)
                if (!BossRoomLayout.IsLedgeCell(c, segments)) notLedge.Add((0, c)); // cells to skip so only ledge cells are built
            var ring = Lathe(new[] { new Vector2(inner, 0f), new Vector2(s.domeRadius, 0f) }, segments, theta0);
            Piece(MeshFromQuads(LatheQuads(ring, segments, notLedge)), "RingFloor", root, rock, true);

            // Chasm walls: dome base all the way round, the ledges' inner edges, and the ledges' side edges.
            var wallQuads = new List<Vector3[]>();
            var baseWall = Lathe(new[] { new Vector2(s.domeRadius, -s.chasmDepth), new Vector2(s.domeRadius, 0f) }, segments, theta0);
            wallQuads.AddRange(LatheQuads(baseWall, segments, null));
            var innerWall = Lathe(new[] { new Vector2(inner, -s.chasmDepth), new Vector2(inner, 0f) }, segments, theta0);
            wallQuads.AddRange(LatheQuads(innerWall, segments, notLedge));
            for (int c = 0; c < segments; c++)
            {
                if (!BossRoomLayout.IsLedgeCell(c, segments)) continue;
                if (!BossRoomLayout.IsLedgeCell((c + segments - 1) % segments, segments))
                    wallQuads.Add(SideWall(theta0 + c * dTheta, inner, s.domeRadius, s.chasmDepth, false));
                if (!BossRoomLayout.IsLedgeCell((c + 1) % segments, segments))
                    wallQuads.Add(SideWall(theta0 + (c + 1) * dTheta, inner, s.domeRadius, s.chasmDepth, true));
            }
            Piece(MeshFromQuads(wallQuads), "ChasmWall", root, rock, true);

            // Chasm floor reaches the dome wall everywhere, so nothing can be walked around.
            var floor = Lathe(new[] { new Vector2(0f, -s.chasmDepth), new Vector2(s.domeRadius, -s.chasmDepth) }, segments, theta0);
            var chasmFloor = Piece(MeshFromQuads(LatheQuads(floor, segments, null)), "ChasmFloor", root, rock, true);
            var kill = new GameObject("KillVolume");
            kill.transform.SetParent(chasmFloor.transform, false);
            kill.transform.position = new Vector3(0f, -s.chasmDepth + 3f, 0f);
            var box = kill.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(s.domeRadius * 2f - 1f, 1f, s.domeRadius * 2f - 1f);
            AddScript(kill, "FallKillZone");

            // Platform: noisy sides, flat top.
            float top = s.platformHeight;
            var platProfile = new[]
            {
                new Vector2(0f, top), new Vector2(s.platformRadius, top),
                new Vector2(s.platformRadius * 1.04f, top - s.chasmDepth * 0.15f),
                new Vector2(s.platformRadius * 1.02f, -s.chasmDepth * 0.5f),
                new Vector2(s.platformRadius * 1.08f, -s.chasmDepth),
            };
            var plat = Lathe(platProfile, PlatformSegments, 0f);
            for (int r = 1; r < platProfile.Length - 1; r++)
                for (int c = 0; c < PlatformSegments; c++)
                {
                    var j = BossRoomLayout.Jitter(plat[r, c], s, 5000 + r * PlatformSegments + c);
                    plat[r, c] = new Vector3(j.x, plat[r, c].y, j.z); // keep the top flat and the height exact
                }
            Piece(MeshFromQuads(LatheQuads(plat, PlatformSegments, null)), "Platform", root, rock, true);

            // Invisible wall around the platform edge: stops the ogre, ignored by the player (see OgreBarrier).
            var barrier = new GameObject("OgreBarrier");
            barrier.transform.SetParent(root.transform, false);
            const int barrierSides = 24;
            float barrierRadius = s.platformRadius - 0.6f;
            float barrierHeight = 6f;
            float chord = 2f * barrierRadius * Mathf.Tan(Mathf.PI / barrierSides);
            for (int i = 0; i < barrierSides; i++)
            {
                float ang = i * 2f * Mathf.PI / barrierSides;
                var wallPiece = new GameObject($"Wall_{i:00}");
                wallPiece.transform.SetParent(barrier.transform, false);
                wallPiece.transform.position = new Vector3(Mathf.Cos(ang) * barrierRadius, top + barrierHeight * 0.5f, Mathf.Sin(ang) * barrierRadius);
                wallPiece.transform.rotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f); // local X runs along the edge
                var wallBox = wallPiece.AddComponent<BoxCollider>();
                wallBox.size = new Vector3(chord + 0.3f, barrierHeight, 0.6f);
            }
            AddScript(barrier, "OgreBarrier");

            // Bridges.
            var entryA = BossRoomLayout.TunnelEnd(s);
            var entryB = new Vector3(0f, top, -(s.platformRadius - 0.3f));
            BuildBridge("EntryBridge", root, entryA, entryB, wood);
            var exitA = new Vector3(0f, top, s.platformRadius - 0.3f);
            var exitB = BossRoomLayout.ExitLedge(s);
            var exit = BuildBridge("ExitBridge", root, exitA, exitB, wood);
            // Folded: hanging into the chasm against the platform (75 degrees below horizontal), ready to swing up into place.
            float slopeDown = Mathf.Atan2(top, exitB.z - exitA.z) * Mathf.Rad2Deg;
            exit.localRotation = Quaternion.Euler(75f - slopeDown, 0f, 0f);

            // Exit: fully enclosed. A closed, dark corridor sits behind the opening in the dome wall, and ExitSeal (the dome's
            // own wall cells, put back) closes the opening, so nothing shows through. When the ogre dies, BossFight removes ExitSeal,
            // makes ExitOpening glow, switches on ExitLight and adds the WinTrigger at the end of the corridor.
            const float corridorLength = 8f;
            var exitMouth = new[] { dome[0, half - 1], dome[0, half + 2], dome[2, half + 2], dome[2, half - 1] };
            var corridor = Extrude(s, exitMouth, Vector3.forward, corridorLength, false, 0);
            Piece(corridor, "ExitCorridor", root, rock, true);

            var sealSkip = new HashSet<(int, int)>();
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < segments; c++)
                    if (!skipCells.Contains((r, c)) || c < half - 1 || c > half + 1) sealSkip.Add((r, c));
            var sealQuads = LatheQuads(domeGrid, segments, sealSkip);
            Piece(MeshFromQuads(sealQuads), "ExitSeal", root, rock, true);

            float capZ = exitMouth[0].z + corridorLength - 0.05f;
            float xMin = Mathf.Min(exitMouth[0].x, exitMouth[1].x), xMax = Mathf.Max(exitMouth[0].x, exitMouth[1].x);
            var glowQuad = new List<Vector3[]>
            {
                new[]
                {
                    new Vector3(xMin, 0f, capZ), new Vector3(xMin, exitMouth[2].y, capZ),
                    new Vector3(xMax, exitMouth[2].y, capZ), new Vector3(xMax, 0f, capZ),
                },
            };
            var exitOpening = Piece(MeshFromQuads(glowQuad), "ExitOpening", root, exitDark, false);
            AddFireLight(exitOpening.gameObject, "ExitLight", new Vector3(0f, s.tunnelHeight, capZ - 3f), 80f, 30f); // switched off

            // Brazier (right at the tunnel mouth), then a coal trail + oil channel running both ways round the dome to one fire bowl.
            var brazierPos = BossRoomLayout.BrazierPosition(s);
            var brazierGo = BuildBrazier(brazierPos, root, rock, out float brazierTop);
            AddFireLight(brazierGo, "FireLight", Vector3.up * brazierTop * 0.8f, 80f, 22f);
            var target = new GameObject("BrazierThrowTarget"); // where the thrown torch lands
            target.transform.SetParent(root.transform, false);
            target.transform.position = new Vector3(brazierPos.x, Mathf.Max(brazierTop - 0.15f, 0.5f), brazierPos.z);

            var right = BossRoomLayout.CoalPath(s, brazierPos);
            var left = BossRoomLayout.Mirror(right);
            var trail = new GameObject("CoalTrail");
            trail.transform.SetParent(root.transform, false);
            var channel = new GameObject("OilChannel");
            channel.transform.SetParent(root.transform, false);
            BuildTrail("Right", right, s, trail, channel, coal, oil);
            BuildTrail("Left", left, s, trail, channel, coal, oil);

            var bowl = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 8, 1.2f, 0.6f, 1);
            Piece(bowl, "FireBowl", root, rock, false);
            bowl.transform.position = right[right.Length - 1];
            AddFireLight(bowl.gameObject, "FireLight", Vector3.up * 0.8f, 400f, 60f);

            // Torch spot: the torch hangs on the tunnel wall a few metres before the tunnel mouth.
            float mouthZ = dome[0, 0].z;
            var torchSpot = new GameObject("TorchSpot");
            torchSpot.transform.SetParent(root.transform, false);
            torchSpot.transform.position = new Vector3(s.tunnelWidth * 0.5f - 0.25f, 1.6f, mouthZ - 6f);
            var wallTorch = InstantiatePrefab(WallTorchPrefabGuid, torchSpot.transform);
            if (wallTorch != null)
            {
                wallTorch.name = "WallTorch";
                wallTorch.transform.localPosition = Vector3.zero;
                wallTorch.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); // back of the sconce toward the +X wall; rotate it if it faces the wrong way
            }
            var pickup = AddScript(torchSpot, "TorchPickup");
            if (pickup != null)
            {
                var pso = new SerializedObject(pickup);
                pso.FindProperty("heldTorchPrefab").objectReferenceValue = LoadByGuid(HeldTorchPrefabGuid);
                pso.FindProperty("firePrefab").objectReferenceValue = LoadByGuid(FirePrefabGuid);
                pso.ApplyModifiedPropertiesWithoutUndo();
            }

            // Ignition: throw the torch into the brazier, then the fire spreads along both coal trails to the fire bowl.
            var ignition = new GameObject("BrazierIgnition");
            ignition.transform.SetParent(root.transform, false);
            var throwScript = AddScript(ignition, "BrazierThrow");
            var spreadScript = AddScript(ignition, "CoalTrailFire");
            if (spreadScript != null)
            {
                var sso = new SerializedObject(spreadScript);
                sso.FindProperty("coalTrail").objectReferenceValue = trail.transform;
                sso.FindProperty("oilChannel").objectReferenceValue = channel.transform;
                sso.FindProperty("fireBowl").objectReferenceValue = bowl.transform;
                sso.FindProperty("firePrefab").objectReferenceValue = LoadByGuid(FirePrefabGuid);
                sso.ApplyModifiedPropertiesWithoutUndo();
            }
            if (throwScript != null)
            {
                var tso = new SerializedObject(throwScript);
                tso.FindProperty("throwTarget").objectReferenceValue = target.transform;
                tso.FindProperty("firePrefab").objectReferenceValue = LoadByGuid(FirePrefabGuid);
                tso.FindProperty("brazierLight").objectReferenceValue = brazierGo.transform.Find("FireLight").GetComponent<Light>();
                tso.FindProperty("trailFire").objectReferenceValue = spreadScript;
                tso.ApplyModifiedPropertiesWithoutUndo();
            }

            // Player spawn at the far end of the tunnel, facing the dome. The project's PlayerSpawnPoint creates the Player on Play.
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.position = new Vector3(0f, 1.1f, dome[0, 0].z - s.tunnelLength + 3f);
            spawn.transform.rotation = Quaternion.identity; // forward = +Z, toward the dome
            AttachPlayerSpawn(spawn);

            // Flashlight dies in the tunnel: a trigger box roughly 40% of the way along, before the torch.
            float spawnZ = spawn.transform.position.z;
            var failZone = new GameObject("FlashlightFailZone");
            failZone.transform.SetParent(root.transform, false);
            failZone.transform.position = new Vector3(0f, s.tunnelHeight * 0.5f, spawnZ + (mouthZ - spawnZ) * 0.4f);
            var failBox = failZone.AddComponent<BoxCollider>();
            failBox.isTrigger = true;
            failBox.size = new Vector3(s.tunnelWidth, s.tunnelHeight, 2f);
            AddScript(failZone, "FlashlightFailZone");

            // Bridge collapse: a trigger on the platform just past the end of the entry bridge.
            var collapse = new GameObject("BridgeCollapseTrigger");
            collapse.transform.SetParent(root.transform, false);
            collapse.transform.position = new Vector3(0f, top + 1f, -(s.platformRadius - 2f));
            var collapseBox = collapse.AddComponent<BoxCollider>();
            collapseBox.isTrigger = true;
            collapseBox.size = new Vector3(BridgeWidth + 3f, 2.5f, 1.5f);
            var cutscene = AddScript(collapse, "BridgeCollapseCutscene");
            if (cutscene != null)
            {
                var cso = new SerializedObject(cutscene);
                cso.FindProperty("bridge").objectReferenceValue = root.transform.Find("EntryBridge");
                cso.FindProperty("ogrePrefab").objectReferenceValue = LoadByGuid(OgrePrefabGuid); // BossFight spawns it on the platform
                cso.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (var k in kept)
            {
                var generated = root.transform.Find(k.name);
                if (generated != null) Object.DestroyImmediate(generated.gameObject);
                k.SetParent(root.transform, true);
            }
            return root;
        }

        // One side of the trail: ordered Coal_00.. under CoalTrail/<side>, and a trough Channel_00.. under OilChannel/<side>
        // joining brazier -> every coal, so the fire has a continuous path to follow.
        static void BuildTrail(string side, Vector3[] path, BossRoomSettings s, GameObject trailRoot, GameObject channelRoot, Material coal, Material oil)
        {
            var trail = new GameObject(side);
            trail.transform.SetParent(trailRoot.transform, false);
            var channel = new GameObject(side);
            channel.transform.SetParent(channelRoot.transform, false);
            for (int i = 0; i < path.Length; i++)
            {
                var seg = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.4f, 0.4f, 0.4f));
                Piece(seg, $"Coal_{i:00}", trail, coal, false);
                seg.transform.position = CoalPoint(path[i]);
                var dir = path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)];
                seg.transform.rotation = Quaternion.LookRotation(dir, BossRoomLayout.SurfaceNormal(s, path[i]));
                var fire = new GameObject("FirePoint");
                fire.transform.SetParent(seg.transform, false);
                fire.transform.localPosition = Vector3.up * 0.3f;
                if (i % 4 == 2) AddFireLight(fire, "FireLight", Vector3.zero, 60f, 16f); // a few lights only, not one per coal
            }
            for (int i = 0; i < path.Length - 1; i++)
            {
                var a = CoalPoint(path[i]);
                var b = CoalPoint(path[i + 1]);
                var n = BossRoomLayout.SurfaceNormal(s, (path[i] + path[i + 1]) * 0.5f);
                var piece = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.5f, 0.8f, (b - a).magnitude + 0.2f));
                Piece(piece, $"Channel_{i:00}", channel, oil, false);
                piece.transform.position = (a + b) * 0.5f - n * 0.35f; // sunk back toward the wall so it touches it
                piece.transform.rotation = Quaternion.LookRotation(b - a, n);
            }
        }

        // A fire light that starts switched OFF; your fire script turns it on when the flames arrive.
        static void AddFireLight(GameObject parent, string name, Vector3 localPos, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.6f, 0.25f);
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.enabled = false;
        }

        // Runtime scripts live in Assembly-CSharp, which the editor assembly can't reference, so they are added by name.
        static Component AddScript(GameObject go, string typeName)
        {
            var type = System.Type.GetType(typeName + ", Assembly-CSharp");
            if (type == null)
            {
                Debug.LogWarning($"Build Boss Room: script {typeName} not found; {go.name} has no behaviour.");
                return null;
            }
            return go.AddComponent(type);
        }

        // Every level scene needs a GameManager (death screen, respawn, fade). The boss room scene didn't have one.
        static void EnsureGameManager()
        {
            var type = System.Type.GetType("GameManager, Assembly-CSharp");
            if (type == null || Object.FindFirstObjectByType(type) != null) return;
            if (!(LoadByGuid(GameManagerGuid) is GameObject prefab)) return;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Add GameManager");
            Debug.Log("Build Boss Room: added the GameManager prefab to this scene (it shows the death screen and handles respawn).");
        }

        // Darkness until the brazier is lit: no sun, no ambient light, no skybox reflections. Scene-wide, so only done from the menu.
        static void MakeSceneDark()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            RenderSettings.reflectionIntensity = 0f;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Directional && l.enabled)
                {
                    Undo.RecordObject(l, "Disable sun");
                    l.enabled = false;
                    Debug.Log("Build Boss Room: disabled directional light '" + l.name + "' so the room is dark until the brazier is lit.");
                }
        }

        // The brazier is the pack's prefab (unlit version). It is moved so it stands on the ledge floor, centred on brazierPos.
        // Falls back to a plain cylinder if the pack is missing.
        static GameObject BuildBrazier(Vector3 brazierPos, GameObject root, Material fallbackMat, out float top)
        {
            var go = InstantiatePrefab(BrazierPrefabGuid, root.transform);
            if (go == null)
            {
                var cyl = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 8, 0.7f, 1f, 1);
                Piece(cyl, "Brazier", root, fallbackMat, false);
                cyl.transform.position = brazierPos + Vector3.up * 0.5f;
                top = 1f;
                return cyl.gameObject;
            }
            go.name = "Brazier";
            go.transform.position = brazierPos;
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                if (b.size.y < 0.5f || b.size.y > 3f) // an odd import scale: bring it to about a metre and a bit
                {
                    go.transform.localScale *= 1.2f / Mathf.Max(b.size.y, 0.01f);
                    b = renderers[0].bounds;
                    foreach (var r in renderers) b.Encapsulate(r.bounds);
                }
                go.transform.position += new Vector3(brazierPos.x - b.center.x, -b.min.y, brazierPos.z - b.center.z);
                top = b.max.y - b.min.y;
            }
            else top = 1f;
            return go;
        }

        static GameObject InstantiatePrefab(string guid, Transform parent)
        {
            if (!(LoadByGuid(guid) is GameObject prefab)) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            return go;
        }

        // Coals sit slightly above the floor; on the wall they are centred on the path point.
        static Vector3 CoalPoint(Vector3 p) => p + (p.y < 0.5f ? Vector3.up * 0.2f : Vector3.zero);

        static void AttachPlayerSpawn(GameObject spawn)
        {
            var type = System.Type.GetType("PlayerSpawnPoint, Assembly-CSharp");
            if (type == null)
            {
                Debug.LogWarning("Build Boss Room: PlayerSpawnPoint script not found; PlayerSpawn has no player hookup.");
                return;
            }
            var comp = spawn.AddComponent(type);
            var so = new SerializedObject(comp);
            so.FindProperty("playerPrefab").objectReferenceValue = LoadByGuid(PlayerPrefabGuid);
            so.FindProperty("swordModelPrefab").objectReferenceValue = LoadByGuid(SwordModelGuid);
            so.FindProperty("flashlightModelPrefab").objectReferenceValue = LoadByGuid(FlashlightModelGuid);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Object LoadByGuid(string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadMainAssetAtPath(path);
        }

        static Vector3[,] Lathe(Vector2[] profile, int segments, float startAngle)
        {
            var g = new Vector3[profile.Length, segments];
            for (int i = 0; i < profile.Length; i++)
                for (int j = 0; j < segments; j++)
                {
                    float a = startAngle + j * 2f * Mathf.PI / segments;
                    g[i, j] = new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x);
                }
            return g;
        }

        // Each cell gets its own vertices, so shading is flat (faceted). Winding follows the profile direction.
        static List<Vector3[]> LatheQuads(Vector3[,] g, int segments, HashSet<(int, int)> skip)
        {
            var quads = new List<Vector3[]>();
            for (int i = 0; i < g.GetLength(0) - 1; i++)
                for (int j = 0; j < segments; j++)
                {
                    if (skip != null && skip.Contains((i, j))) continue;
                    int j2 = (j + 1) % segments;
                    Vector3 p00 = g[i, j], p01 = g[i, j2], p11 = g[i + 1, j2], p10 = g[i + 1, j];
                    if ((p11 - p10).sqrMagnitude < 1e-6f) quads.Add(new[] { p00, p01, p11 });
                    else if ((p01 - p00).sqrMagnitude < 1e-6f) quads.Add(new[] { p00, p11, p10 });
                    else quads.Add(new[] { p00, p01, p11, p10 });
                }
            return quads;
        }

        // Radial wall at angle a from radius r0 to r1, spanning y = -depth..0. The normal faces +angle (high edge) or -angle (low edge),
        // which is away from the ledge and into the chasm.
        static Vector3[] SideWall(float angle, float r0, float r1, float depth, bool facesIncreasingAngle)
        {
            var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 p0 = dir * r0 + Vector3.down * depth, p1 = dir * r1 + Vector3.down * depth;
            Vector3 p2 = dir * r1, p3 = dir * r0;
            return facesIncreasingAngle ? new[] { p0, p1, p2, p3 } : new[] { p3, p2, p1, p0 };
        }

        static ProBuilderMesh MeshFromQuads(List<Vector3[]> polys)
        {
            var positions = new List<Vector3>();
            var faces = new List<Face>();
            foreach (var p in polys)
            {
                int o = positions.Count;
                positions.AddRange(p);
                faces.Add(new Face(p.Length == 3
                    ? new[] { o, o + 1, o + 2 }
                    : new[] { o, o + 1, o + 2, o, o + 2, o + 3 }));
            }
            return ProBuilderMesh.Create(positions, faces);
        }

        // A closed, inward-facing box running out from four mouth corners (bl, br, tr, tl) along dir. Used for the tunnel
        // (rough, jittered) and the exit corridor (clean). The far end is capped. The mouth edge is left open.
        static ProBuilderMesh Extrude(BossRoomSettings s, Vector3[] mouth, Vector3 dir, float length, bool jitter, int seedBase)
        {
            int rings = Mathf.Max(4, Mathf.CeilToInt(length / 2.5f));
            var ring = new Vector3[rings + 1][];
            for (int k = 0; k <= rings; k++)
            {
                ring[k] = new Vector3[4];
                for (int c = 0; c < 4; c++)
                {
                    var p = mouth[c] + dir * (length * k / rings);
                    if (jitter && k > 0)
                    {
                        var j = BossRoomLayout.Jitter(p, s, seedBase + k * 4 + c);
                        p = c < 2 ? new Vector3(j.x, p.y, p.z) : j; // floor stays level so it's walkable
                    }
                    ring[k][c] = p;
                }
            }
            var quads = new List<Vector3[]>();
            for (int k = 0; k < rings; k++)
                for (int c = 0; c < 4; c++)
                {
                    int c2 = (c + 1) % 4;
                    quads.Add(new[] { ring[k][c], ring[k][c2], ring[k + 1][c2], ring[k + 1][c] });
                }
            var end = ring[rings];
            quads.Add(new[] { end[0], end[1], end[2], end[3] }); // closes the far end, faces back toward the dome
            return MeshFromQuads(quads);
        }

        static Transform BuildBridge(string name, GameObject parent, Vector3 a, Vector3 b, Material wood)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent.transform, false);
            root.position = a;
            var d = b - a;
            float len = d.magnitude;
            var deck = new GameObject("Deck").transform;
            deck.SetParent(root, false);
            deck.position = a + d * 0.5f;
            deck.rotation = Quaternion.LookRotation(d.normalized);
            var col = deck.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(BridgeWidth, 0.2f, len);
            int count = Mathf.CeilToInt(len / 0.6f);
            for (int i = 0; i < count; i++)
            {
                var plank = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(BridgeWidth, 0.12f, 0.5f));
                Piece(plank, $"Plank_{i:00}", deck.gameObject, wood, false);
                plank.transform.localPosition = new Vector3(0f, 0f, (i + 0.5f) / count * len - len * 0.5f);
                plank.transform.localRotation = Quaternion.identity;
            }
            return root;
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
                if (m.color != color) { m.color = color; EditorUtility.SetDirty(m); } // keep existing assets in step with the code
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
    }
}
