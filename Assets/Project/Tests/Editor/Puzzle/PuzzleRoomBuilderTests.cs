using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PuzzleRoom.Tests
{
    public class PuzzleRoomBuilderTests
    {
        GameObject root;

        [SetUp]
        public void SetUp()
        {
            root = PuzzleRoomBuilder.Build();
        }

        [TearDown]
        public void TearDown()
        {
            while (GameObject.Find(PuzzleRoomBuilder.RootName) != null)
                Object.DestroyImmediate(GameObject.Find(PuzzleRoomBuilder.RootName));
        }

        Transform Child(string n) => root.transform.Find(n);

        // RotationPuzzle lives in Assembly-CSharp, which the test assembly can't reference
        SerializedObject Puzzle()
        {
            var type = System.Type.GetType("RotationPuzzle, Assembly-CSharp");
            Assert.NotNull(type, "RotationPuzzle script not found");
            var comp = root.GetComponentInChildren(type);
            Assert.NotNull(comp, "no RotationPuzzle in the built room");
            return new SerializedObject(comp);
        }

        [Test]
        public void Build_CreatesPillarsPlaquesButtonAlcovesGateAndExit()
        {
            foreach (var n in new[] { "Geometry", "PuzzleRoot", "SubmitButton", "PuzzleRoomGate", "GateBarrierZone", "GateCutscene",
                                      "PuzzleExit", "AlcoveSpawner", "WestAlcoveDoor", "EastAlcoveDoor", "WestAlcoveSpawn",
                                      "EastAlcoveSpawn", "SunCarving", "MoonCarving", "PlayerSpawn", "Plaque_I", "Plaque_II",
                                      "Plaque_III", "Plaque_IV" })
                Assert.NotNull(Child(n), "missing " + n);
        }

        [Test]
        public void Build_HasEntranceTunnel()
        {
            foreach (var n in new[] { "EntranceFloor", "EntranceBackWall", "SouthWallLintel" })
                Assert.NotNull(Child("Geometry/" + n), "missing " + n);
        }

        [Test]
        public void Build_PillarsAreShorter_AndButtonIsRightOfThem()
        {
            var pillars = Puzzle().FindProperty("pillars");
            for (int i = 0; i < 4; i++)
            {
                var c = (Component)pillars.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.AreEqual(PuzzleRoomLayout.PillarHeight, c.transform.localScale.y, 0.001f);
            }
            Assert.Greater(Child("SubmitButton").position.x, PuzzleRoomLayout.PillarPosition(3).x);
        }

        [Test]
        public void Build_PillarsAndButtonBlockTheNavMesh()
        {
            var type = System.Type.GetType("RuntimeNavMesh, Assembly-CSharp");
            var nav = root.GetComponentInChildren(type);
            Assert.NotNull(nav, "no RuntimeNavMesh in the built room");
            var extra = new SerializedObject(nav).FindProperty("extraGeometry");
            var found = new System.Collections.Generic.List<Object>();
            for (int i = 0; i < extra.arraySize; i++) found.Add(extra.GetArrayElementAtIndex(i).objectReferenceValue);
            Assert.Contains(Child("SubmitButton"), found);
            Assert.Contains(Child("PuzzleRoot"), found);
        }

        [Test]
        public void Build_SolutionAndRiddlesWired()
        {
            var so = Puzzle();
            var solution = so.FindProperty("solution");
            Assert.AreEqual(4, solution.arraySize);
            for (int i = 0; i < 4; i++) Assert.AreEqual(PuzzleRoomLayout.Solution[i], solution.GetArrayElementAtIndex(i).intValue);

            Assert.AreEqual(4, so.FindProperty("pillars").arraySize);
            var riddles = so.FindProperty("riddles");
            Assert.AreEqual(4, riddles.arraySize);
            for (int i = 0; i < 4; i++) Assert.IsNotEmpty(riddles.GetArrayElementAtIndex(i).stringValue);
            Assert.NotNull(so.FindProperty("button").objectReferenceValue);
        }

        [Test]
        public void Build_PillarsStandAtLayoutPositions()
        {
            var pillars = Puzzle().FindProperty("pillars");
            for (int i = 0; i < 4; i++)
            {
                var c = (Component)pillars.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.AreEqual(0f, Vector3.Distance(PuzzleRoomLayout.PillarPosition(i), c.transform.position), 0.001f);
            }
        }

        [Test]
        public void Build_WrongAndSolvedEventsAreWired()
        {
            var so = Puzzle();
            Assert.AreEqual(1, so.FindProperty("onWrong.m_PersistentCalls.m_Calls").arraySize);
            Assert.AreEqual(2, so.FindProperty("onSolved.m_PersistentCalls.m_Calls").arraySize);
        }

        [Test]
        public void Build_IsRebuildable_KeepsEditedRiddles()
        {
            var so = Puzzle();
            so.FindProperty("riddles").GetArrayElementAtIndex(0).stringValue = "My own riddle.";
            so.ApplyModifiedPropertiesWithoutUndo();

            root = PuzzleRoomBuilder.Build();

            Assert.AreEqual("My own riddle.", Puzzle().FindProperty("riddles").GetArrayElementAtIndex(0).stringValue);
            Assert.AreEqual(PuzzleRoomLayout.DefaultRiddles[1], Puzzle().FindProperty("riddles").GetArrayElementAtIndex(1).stringValue);
            Assert.AreEqual(1, CountRoots());
        }

        static int CountRoots()
        {
            int n = 0;
            foreach (var go in Object.FindObjectsByType<Transform>())
                if (go.parent == null && go.name == PuzzleRoomBuilder.RootName) n++;
            return n;
        }
    }
}
