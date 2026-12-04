using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace BossRoom.Tests
{
    public class BossRoomBuilderTests
    {
        GameObject root;
        BossRoomSettings s;

        [SetUp]
        public void SetUp()
        {
            s = new BossRoomSettings();
            root = BossRoomBuilder.Build(s);
        }

        [TearDown]
        public void TearDown()
        {
            while (GameObject.Find(BossRoomBuilder.RootName) != null)
                Object.DestroyImmediate(GameObject.Find(BossRoomBuilder.RootName));
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        Transform Child(string n) => root.transform.Find(n);

        [Test]
        public void Build_CreatesAllNamedChildren()
        {
            foreach (var n in new[] { "Tunnel", "Dome", "ChasmFloor", "Platform", "EntryBridge", "ExitBridge",
                                      "ExitOpening", "Brazier", "CoalTrail", "FireBowl" })
                Assert.IsNotNull(Child(n), $"missing child {n}");
        }

        [Test]
        public void Build_Twice_LeavesExactlyOneBossRoom()
        {
            BossRoomBuilder.Build(s);
            var roots = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                              .Count(t => t.parent == null && t.name == BossRoomBuilder.RootName);
            Assert.AreEqual(1, roots);
        }

        [Test]
        public void Build_SameSettings_SameVertexPositionsOnDome()
        {
            var first = Child("Dome").GetComponent<MeshFilter>().sharedMesh.vertices;
            var second = BossRoomBuilder.Build(s).transform.Find("Dome").GetComponent<MeshFilter>().sharedMesh.vertices;
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Dome_FacesPointInward()
        {
            var m = Child("Dome").GetComponent<MeshFilter>().sharedMesh;
            var v = m.vertices; var n = m.normals;
            int inward = 0;
            for (int i = 0; i < v.Length; i++)
                if (Vector3.Dot(n[i], -v[i]) > 0f) inward++;
            Assert.Greater(inward / (float)v.Length, 0.9f);
        }

        [Test]
        public void Platform_HeightAndRadiusMatchSettings()
        {
            var mesh = Child("Platform").GetComponent<MeshFilter>().sharedMesh;
            var top = mesh.vertices.Where(v => v.y > s.platformHeight - 0.01f).ToArray(); // the flat top
            Assert.AreEqual(s.platformHeight, mesh.bounds.max.y, 0.01f);
            Assert.AreEqual(2f * s.platformRadius, top.Max(v => v.x) - top.Min(v => v.x), 2f * s.noiseAmount + 0.1f);
        }

        [Test]
        public void EntryBridge_EndsTouchTunnelLedgeAndPlatformEdge()
        {
            var b = BoundsOf(Child("EntryBridge").gameObject);
            Assert.AreEqual(BossRoomLayout.TunnelEnd(s).z, b.min.z, 0.5f);
            Assert.AreEqual(-s.platformRadius, b.max.z, 0.5f);
        }

        [Test]
        public void ExitBridge_IsOnOppositeSideOfPlatformFromEntry()
        {
            Assert.Greater(Child("ExitBridge").position.z, 0f);
            Assert.Less(BoundsOf(Child("EntryBridge").gameObject).center.z, 0f);
        }

        [Test]
        public void AllPiecesAreProBuilderMeshes()
        {
            foreach (var n in new[] { "Tunnel", "Dome", "ChasmFloor", "Platform" })
                Assert.IsNotNull(Child(n).GetComponent<ProBuilderMesh>(), n);
            Assert.IsNotNull(Child("EntryBridge").GetComponentInChildren<ProBuilderMesh>());
            Assert.IsNotNull(Child("CoalTrail").GetComponentInChildren<ProBuilderMesh>());
        }

        [Test]
        public void KillVolume_IsTriggerBelowRingFloor()
        {
            var c = Child("ChasmFloor").Find("KillVolume").GetComponent<Collider>();
            Assert.IsTrue(c.isTrigger);
            Assert.Less(c.bounds.max.y, 0f);
        }

        [Test]
        public void ExitBridge_IsFoldedDownIntoTheChasm_NotThroughTheCeiling()
        {
            // Folded = hanging against the platform, so it can swing up into place later and never pokes through the dome.
            var b = BoundsOf(Child("ExitBridge").gameObject);
            Assert.Less(b.max.y, s.domeHeight - 1f);
            Assert.Greater(b.min.y, -s.chasmDepth);
            Assert.Less(b.center.y, s.platformHeight);
        }

        [Test]
        public void RingFloor_IsTwoLedges_NotAWalkwayAroundTheDome()
        {
            var verts = Child("RingFloor").GetComponent<MeshFilter>().sharedMesh.vertices;
            Assert.Greater(verts.Length, 0);
            foreach (var v in verts)
            {
                float a = Mathf.Atan2(v.z, v.x) * Mathf.Rad2Deg;
                float toTunnel = Mathf.Abs(Mathf.DeltaAngle(a, -90f));
                float toExit = Mathf.Abs(Mathf.DeltaAngle(a, 90f));
                Assert.LessOrEqual(Mathf.Min(toTunnel, toExit), 40f, $"floor vertex {v} is on the side of the dome");
            }
        }

        [Test]
        public void ChasmFloor_ReachesTheDomeWall()
        {
            var b = BoundsOf(Child("ChasmFloor").gameObject);
            Assert.GreaterOrEqual(b.size.x, 2f * s.domeRadius - 1f);
        }

        [Test]
        public void Platform_IsWideEnoughToFight()
        {
            Assert.GreaterOrEqual(s.platformRadius, 11f);
        }

        [Test]
        public void PlayerSpawn_IsAtTheTunnelStartFacingTheDome_AndSpawnsThePlayerPrefab()
        {
            var spawn = Child("PlayerSpawn");
            Assert.IsNotNull(spawn);
            Assert.Less(spawn.position.z, -40f);
            Assert.Greater(spawn.forward.z, 0.99f);
            var comp = spawn.GetComponent("PlayerSpawnPoint");
            Assert.IsNotNull(comp, "PlayerSpawnPoint component missing");
            var prefab = new UnityEditor.SerializedObject(comp).FindProperty("playerPrefab").objectReferenceValue;
            Assert.IsNotNull(prefab, "playerPrefab not assigned");
        }

        static readonly string[] Sides = { "Right", "Left" };

        [Test]
        public void CoalTrail_BothSides_HaveCoalCountChildren_NamedInOrder()
        {
            foreach (var side in Sides)
            {
                var trail = Child("CoalTrail").Find(side);
                Assert.IsNotNull(trail, side);
                Assert.AreEqual(s.coalCount, trail.childCount);
                for (int i = 0; i < trail.childCount; i++)
                    Assert.AreEqual($"Coal_{i:00}", trail.GetChild(i).name);
            }
        }

        [Test]
        public void CoalTrail_BothSidesStartAtTheBrazier_AndEndAtTheFireBowl()
        {
            var b = BossRoomLayout.BrazierPosition(s);
            foreach (var side in Sides)
            {
                var trail = Child("CoalTrail").Find(side);
                var first = trail.GetChild(0).position;
                Assert.AreEqual(0f, Vector2.Distance(new Vector2(first.x, first.z), new Vector2(b.x, b.z)), 0.1f, side);
                Assert.Less(Vector3.Distance(trail.GetChild(trail.childCount - 1).position, Child("FireBowl").position), 1f, side);
            }
        }

        [Test]
        public void CoalTrail_EachSegmentHasFirePoint()
        {
            foreach (var side in Sides)
            {
                var trail = Child("CoalTrail").Find(side);
                for (int i = 0; i < trail.childCount; i++)
                    Assert.IsNotNull(trail.GetChild(i).Find("FirePoint"), $"{side}/{trail.GetChild(i).name}");
            }
        }

        [Test]
        public void OilChannel_BothSides_ConnectBrazierThroughEveryCoal()
        {
            foreach (var side in Sides)
            {
                var channel = Child("OilChannel").Find(side);
                var trail = Child("CoalTrail").Find(side);
                Assert.AreEqual(trail.childCount - 1, channel.childCount, side);
                var first = BoundsOf(channel.GetChild(0).gameObject);
                first.Expand(0.3f);
                Assert.IsTrue(first.Contains(BossRoomLayout.BrazierPosition(s)), $"{side} channel must start at the brazier");
                for (int i = 0; i < channel.childCount; i++)
                {
                    var b = BoundsOf(channel.GetChild(i).gameObject);
                    b.Expand(0.3f);
                    Assert.IsTrue(b.Contains(trail.GetChild(i).position), $"{side} channel {i} misses coal {i}");
                    Assert.IsTrue(b.Contains(trail.GetChild(i + 1).position), $"{side} channel {i} misses coal {i + 1}");
                }
            }
        }

        [Test]
        public void Brazier_IsRightAtTheTunnelMouth()
        {
            var c = BoundsOf(Child("Brazier").gameObject).center;
            Assert.Less(Mathf.Abs(c.z + s.domeRadius), 3.5f);
            Assert.AreEqual(0f, c.x, 0.1f);
        }

        [Test]
        public void Platform_TopIsFlushWithTheLedgeFloor()
        {
            var mesh = Child("Platform").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(0f, mesh.bounds.max.y, 0.01f);
            Assert.AreEqual(0f, s.platformHeight);
        }

        [Test]
        public void Tunnel_IsLongEnough()
        {
            Assert.GreaterOrEqual(s.tunnelLength, 40f);
            var b = BoundsOf(Child("Tunnel").gameObject);
            Assert.GreaterOrEqual(b.size.z, s.tunnelLength - 1f);
        }

        [Test]
        public void TorchSpot_IsInsideTheTunnelNearTheEnd()
        {
            var spot = Child("TorchSpot");
            Assert.IsNotNull(spot);
            float mouthZ = -s.domeRadius;
            Assert.Less(spot.position.z, mouthZ);
            Assert.Greater(spot.position.z, mouthZ - 12f, "torch is towards the end of the tunnel");
            Assert.Less(Mathf.Abs(spot.position.x), s.tunnelWidth * 0.5f);
        }

        [Test]
        public void BrazierThrowTarget_IsInsideTheTopOfTheBrazier()
        {
            var target = Child("BrazierThrowTarget");
            Assert.IsNotNull(target);
            var b = BoundsOf(Child("Brazier").gameObject);
            Assert.AreEqual(b.center.x, target.position.x, 0.3f);
            Assert.Greater(target.position.y, b.min.y + b.size.y * 0.5f);
            Assert.LessOrEqual(target.position.y, b.max.y + 0.01f);
        }

        [Test]
        public void Brazier_StandsOnTheLedge()
        {
            Assert.AreEqual(0f, BoundsOf(Child("Brazier").gameObject).min.y, 0.05f);
        }

        [Test]
        public void TorchSpot_HoldsTheWallTorchPrefab_AndThePickupScriptIsWired()
        {
            var spot = Child("TorchSpot");
            Assert.IsNotNull(spot.Find("WallTorch"), "pack torch prefab missing under TorchSpot");
            var pickup = spot.GetComponent("TorchPickup");
            Assert.IsNotNull(pickup, "TorchPickup script missing");
            var so = new UnityEditor.SerializedObject(pickup);
            Assert.IsNotNull(so.FindProperty("heldTorchPrefab").objectReferenceValue);
            Assert.IsNotNull(so.FindProperty("firePrefab").objectReferenceValue);
        }

        [Test]
        public void BrazierIgnition_IsWiredToTheBrazierTheTrailsAndTheBowl()
        {
            var ig = Child("BrazierIgnition");
            Assert.IsNotNull(ig);
            var throwComp = ig.GetComponent("BrazierThrow");
            var fireComp = ig.GetComponent("CoalTrailFire");
            Assert.IsNotNull(throwComp, "BrazierThrow missing");
            Assert.IsNotNull(fireComp, "CoalTrailFire missing");
            var t = new UnityEditor.SerializedObject(throwComp);
            Assert.AreEqual(Child("BrazierThrowTarget"), t.FindProperty("throwTarget").objectReferenceValue);
            Assert.IsNotNull(t.FindProperty("brazierLight").objectReferenceValue);
            Assert.AreEqual(fireComp, t.FindProperty("trailFire").objectReferenceValue);
            Assert.IsNotNull(t.FindProperty("firePrefab").objectReferenceValue);
            var f = new UnityEditor.SerializedObject(fireComp);
            Assert.AreEqual(Child("CoalTrail"), f.FindProperty("coalTrail").objectReferenceValue);
            Assert.AreEqual(Child("OilChannel"), f.FindProperty("oilChannel").objectReferenceValue);
            Assert.AreEqual(Child("FireBowl"), f.FindProperty("fireBowl").objectReferenceValue);
            Assert.IsNotNull(f.FindProperty("firePrefab").objectReferenceValue);
        }

        [Test]
        public void FireBowl_HasItsOwnSwitchedOffFireLight_ForCoalTrailFireToFind()
        {
            var l = Child("FireBowl").Find("FireLight");
            Assert.IsNotNull(l);
            Assert.IsFalse(l.GetComponent<Light>().enabled);
        }

        [Test]
        public void AllFireLights_StartSwitchedOff()
        {
            var lights = root.GetComponentsInChildren<Light>(true).Where(l => l.name == "FireLight" && !l.transform.IsChildOf(Child("TorchSpot"))).ToArray(); // the wall torch is lit on purpose
            Assert.Greater(lights.Length, 3);
            foreach (var l in lights) Assert.IsFalse(l.enabled, "room must be dark until the fire is lit");
        }

        [Test]
        public void FlashlightFailZone_IsATriggerInsideTheTunnel_WithItsScript()
        {
            var zone = Child("FlashlightFailZone");
            Assert.IsNotNull(zone);
            Assert.IsTrue(zone.GetComponent<Collider>().isTrigger);
            Assert.Less(zone.position.z, -s.domeRadius);
            Assert.IsNotNull(zone.GetComponent("FlashlightFailZone"), "script missing");
        }

        [Test]
        public void BridgeCollapseTrigger_IsOnThePlatformAtTheBridgeEnd_AndPointsAtTheEntryBridge()
        {
            var trig = Child("BridgeCollapseTrigger");
            Assert.IsNotNull(trig);
            Assert.IsTrue(trig.GetComponent<Collider>().isTrigger);
            Assert.AreEqual(-(s.platformRadius - 2f), trig.position.z, 0.01f);
            var comp = trig.GetComponent("BridgeCollapseCutscene");
            Assert.IsNotNull(comp, "script missing");
            Assert.AreEqual(Child("EntryBridge"), new UnityEditor.SerializedObject(comp).FindProperty("bridge").objectReferenceValue);
        }

        [Test]
        public void BridgeCollapseTrigger_HasTheOgrePrefab_SoBossFightCanSpawnIt()
        {
            var comp = Child("BridgeCollapseTrigger").GetComponent("BridgeCollapseCutscene");
            var prefab = new UnityEditor.SerializedObject(comp).FindProperty("ogrePrefab").objectReferenceValue as GameObject;
            Assert.IsNotNull(prefab, "ogrePrefab not set");
            Assert.IsNotNull(prefab.GetComponent("OgreAI"), "ogrePrefab has no OgreAI");
        }

        [Test]
        public void ExitReveal_PartsExistForBossFight()
        {
            foreach (var n in new[] { "ExitSeal", "ExitOpening", "ExitCorridor", "ExitBridge" })
                Assert.IsNotNull(Child(n), $"BossFight needs {n}");
            Assert.IsNotNull(Child("ExitOpening").Find("ExitLight"), "BossFight needs ExitOpening/ExitLight");
        }

        [Test]
        public void ExitLedge_IsNoWiderThanTheExitOpening()
        {
            int S = BossRoomLayout.DomeSegments(s);
            float cellDeg = 360f / S;
            foreach (var v in Child("RingFloor").GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                if (v.z <= 0f) continue; // exit side only
                float a = Mathf.Atan2(v.z, v.x) * Mathf.Rad2Deg;
                Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(a, 90f)), (BossRoomLayout.ExitLedgeHalfCells + 0.5f) * cellDeg + 0.5f,
                    $"floor vertex {v} sticks out beside the exit opening");
            }
        }

        [Test]
        public void ExitOpening_IsDark_AndItsLightIsSwitchedOff()
        {
            var opening = Child("ExitOpening");
            var mat = opening.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.Less(mat.color.grayscale, 0.1f, "exit must not look bright");
            Assert.IsFalse(mat.IsKeywordEnabled("_EMISSION"));
            var light = opening.Find("ExitLight").GetComponent<Light>();
            Assert.IsFalse(light.enabled, "exit light stays off until the ogre is defeated");
        }

        [Test]
        public void ChasmIsDeep_AndKillVolumeIsNearTheBottom()
        {
            Assert.GreaterOrEqual(s.chasmDepth, 25f);
            var c = Child("ChasmFloor").Find("KillVolume").GetComponent<Collider>();
            Assert.Less(c.bounds.max.y, -s.chasmDepth + 5f);
            Assert.IsNotNull(c.GetComponent("FallKillZone"), "FallKillZone script missing");
        }

        [Test]
        public void OgreBarrier_RingsThePlatformEdge_IsInvisible_AndTallEnough()
        {
            var barrier = Child("OgreBarrier");
            Assert.IsNotNull(barrier);
            Assert.IsNotNull(barrier.GetComponent("OgreBarrier"), "OgreBarrier script missing");
            var boxes = barrier.GetComponentsInChildren<BoxCollider>();
            Assert.GreaterOrEqual(boxes.Length, 16);
            Assert.AreEqual(0, barrier.GetComponentsInChildren<Renderer>().Length, "barrier must be invisible");
            foreach (var b in boxes)
            {
                Assert.IsFalse(b.isTrigger);
                float r = new Vector2(b.transform.position.x, b.transform.position.z).magnitude;
                Assert.Less(r, s.platformRadius, "barrier must sit on the platform, inside its edge");
                Assert.Greater(r, s.platformRadius - 2f, "barrier must be at the edge");
                Assert.GreaterOrEqual(b.bounds.max.y, s.platformHeight + 4f);
            }
        }

        [Test]
        public void Rebuild_KeepsAMovedFlashlightFailZone()
        {
            var zone = Child("FlashlightFailZone");
            zone.position += new Vector3(0f, 0f, -7f);
            var moved = zone.position;
            var again = BossRoomBuilder.Build(s);
            var zone2 = again.transform.Find("FlashlightFailZone");
            Assert.IsNotNull(zone2);
            Assert.AreEqual(moved, zone2.position);
            Assert.AreEqual(1, again.GetComponentsInChildren<Transform>().Count(t => t.name == "FlashlightFailZone"));
        }

        [Test]
        public void ExitSeal_ClosesTheOpeningFlushWithTheDomeWall()
        {
            var seal = Child("ExitSeal");
            Assert.IsNotNull(seal);
            Assert.IsNotNull(seal.GetComponent<MeshCollider>(), "seal must be solid");
            var b = BoundsOf(seal.gameObject);
            Assert.Greater(b.center.z, s.domeRadius - 4f);
            Assert.Less(b.center.z, s.domeRadius + 0.1f);
            Assert.GreaterOrEqual(b.size.x, 10f, "seal covers the three-cell-wide opening");
            Assert.GreaterOrEqual(b.size.y, 2f * s.tunnelHeight - 0.1f, "seal covers the opening's full height");
        }

        [Test]
        public void Exit_IsClosedOff_FromInsideTheDome()
        {
            Physics.SyncTransforms();
            // from just beyond the platform, looking straight at the exit at head height: the first thing hit must be the seal
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 2f, s.platformRadius + 3f), Vector3.forward, out var hit, 40f));
            Assert.AreEqual("ExitSeal", hit.collider.name);
        }

        [Test]
        public void ExitCorridor_IsClosedAtTheFarEnd_AndHoldsTheDarkOpeningAndItsLight()
        {
            var corridor = Child("ExitCorridor");
            Assert.IsNotNull(corridor);
            var cb = BoundsOf(corridor.gameObject);
            // The mouth is cut into the dome wall: its top corners (profile row 2, 3 cells wide) sit where the dome has
            // already curved in, so the corridor starts there, not at the floor radius.
            float cell = 2f * Mathf.PI / BossRoomLayout.DomeSegments(s);
            float mouthTopZ = BossRoomLayout.DomeProfile(s)[2].x * Mathf.Cos(1.5f * cell);
            Assert.GreaterOrEqual(cb.min.z, mouthTopZ - 0.05f, "corridor must not reach back into the room");
            Assert.Less(cb.min.z, s.domeRadius, "corridor starts at the dome wall");
            Assert.GreaterOrEqual(cb.size.z, 6f);
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 2f, cb.max.z - 4f), Vector3.forward, out var hit, 10f), "far end must be closed");
            Assert.AreEqual("ExitCorridor", hit.collider.name);
            Assert.Greater(BoundsOf(Child("ExitOpening").gameObject).center.z, s.domeRadius + 5f, "dark opening sits at the end of the corridor");
        }

        [Test]
        public void FireBowlLight_IsStrongEnoughToLightTheRoom()
        {
            Assert.GreaterOrEqual(Child("FireBowl").Find("FireLight").GetComponent<Light>().intensity, 300f);
        }

        [Test]
        public void HeldTorchLight_IsBrighterThanBefore()
        {
            var so = new UnityEditor.SerializedObject(Child("TorchSpot").GetComponent("TorchPickup"));
            Assert.GreaterOrEqual(so.FindProperty("heldLightIntensity").floatValue, 3f);
        }

        [Test]
        public void TunnelLedge_IsNoWiderThanTheExitLedge()
        {
            int S = BossRoomLayout.DomeSegments(s);
            float cellDeg = 360f / S;
            foreach (var v in Child("RingFloor").GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                if (v.z >= 0f) continue; // tunnel side only
                float a = Mathf.Atan2(v.z, v.x) * Mathf.Rad2Deg;
                Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(a, -90f)), (BossRoomLayout.LedgeHalfCells + 0.5f) * cellDeg + 0.5f,
                    $"floor vertex {v} sticks out beside the tunnel mouth");
            }
        }
    }
}
