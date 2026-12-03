using NUnit.Framework;
using UnityEngine;

namespace PuzzleRoom.Tests
{
    public class PuzzleRoomLayoutTests
    {
        [Test]
        public void Solution_FacesEastWestNorthSouth()
        {
            Assert.AreEqual(Vector3.right, PuzzleRoomLayout.FacingForStep(PuzzleRoomLayout.Solution[0]));
            Assert.AreEqual(Vector3.left, PuzzleRoomLayout.FacingForStep(PuzzleRoomLayout.Solution[1]));
            Assert.AreEqual(Vector3.forward, PuzzleRoomLayout.FacingForStep(PuzzleRoomLayout.Solution[2]));
            Assert.AreEqual(Vector3.back, PuzzleRoomLayout.FacingForStep(PuzzleRoomLayout.Solution[3]));
        }

        [Test]
        public void Solution_IsNotTheStartingOrientation()
        {
            // pillars start at step 0, so an all-zero solution would be solved before the player touches anything
            Assert.IsTrue(System.Array.Exists(PuzzleRoomLayout.Solution, s => s != 0));
        }

        [Test]
        public void PillarPositions_AreDistinctAndInsideRoom()
        {
            for (int i = 0; i < 4; i++)
            {
                var p = PuzzleRoomLayout.PillarPosition(i);
                Assert.Less(Mathf.Abs(p.x), PuzzleRoomLayout.RoomHalfWidth - 1f);
                for (int j = i + 1; j < 4; j++)
                    Assert.Greater(Vector3.Distance(p, PuzzleRoomLayout.PillarPosition(j)), 2f);
            }
        }

        [Test]
        public void DefaultRiddles_HasOnePerPillar_AllNonEmpty()
        {
            Assert.AreEqual(4, PuzzleRoomLayout.DefaultRiddles.Length);
            Assert.AreEqual(4, PuzzleRoomLayout.Numerals.Length);
            foreach (var r in PuzzleRoomLayout.DefaultRiddles) Assert.IsNotEmpty(r);
        }

        [Test]
        public void Anchors_AlcovesOnOppositeXSidesGateNorthEntranceSouth()
        {
            Assert.Less(PuzzleRoomLayout.AlcoveDoorCenter(-1).x, 0f);
            Assert.Greater(PuzzleRoomLayout.AlcoveDoorCenter(1).x, 0f);
            Assert.Less(PuzzleRoomLayout.AlcoveSpawn(-1).x, PuzzleRoomLayout.AlcoveDoorCenter(-1).x);
            Assert.Greater(PuzzleRoomLayout.AlcoveSpawn(1).x, PuzzleRoomLayout.AlcoveDoorCenter(1).x);
            Assert.Greater(PuzzleRoomLayout.GatePosition.z, 0f);
            Assert.Less(PuzzleRoomLayout.PlayerSpawn.z, 0f);
        }

        [Test]
        public void PlayerSpawn_IsHighEnoughThatTheCapsuleIsNotInTheFloor()
        {
            // the Player's CharacterController is 2 m tall and centred on its origin
            Assert.GreaterOrEqual(PuzzleRoomLayout.PlayerSpawn.y, 1.05f);
        }

        [Test]
        public void PlayerSpawn_IsInsideTheEntranceTunnel()
        {
            Assert.Less(PuzzleRoomLayout.PlayerSpawn.z, PuzzleRoomLayout.RoomSouthZ);
            Assert.Greater(PuzzleRoomLayout.PlayerSpawn.z, PuzzleRoomLayout.RoomSouthZ - PuzzleRoomLayout.EntranceLength);
        }

        [Test]
        public void ExitTunnel_IsLong_AndTheExitTriggerIsJustPastTheGate()
        {
            Assert.GreaterOrEqual(PuzzleRoomLayout.ExitDepth, 16f);
            Assert.Greater(PuzzleRoomLayout.ExitTriggerCenter.z, PuzzleRoomLayout.RoomNorthZ);
            Assert.Less(PuzzleRoomLayout.ExitTriggerCenter.z, PuzzleRoomLayout.RoomNorthZ + 6f);
        }

        [Test]
        public void Button_IsToTheRightOfAllPillars()
        {
            for (int i = 0; i < 4; i++)
                Assert.Greater(PuzzleRoomLayout.ButtonPosition.x, PuzzleRoomLayout.PillarPosition(i).x + 1f);
            Assert.Less(PuzzleRoomLayout.ButtonPosition.x, PuzzleRoomLayout.RoomHalfWidth - 1f);
        }

        [Test]
        public void Plaques_HangAboveTheirPillars_NotInFrontOfThem()
        {
            for (int i = 0; i < 4; i++)
            {
                var plaque = PuzzleRoomLayout.PlaquePosition(i);
                var pillar = PuzzleRoomLayout.PillarPosition(i);
                Assert.AreEqual(pillar.x, plaque.x, 0.001f);
                Assert.Greater(plaque.y - 0.75f, pillar.y + PuzzleRoomLayout.PillarHeight * 0.5f + 0.5f);
            }
        }

        [Test]
        public void Pillars_AreShorterThanBefore()
        {
            Assert.Less(PuzzleRoomLayout.PillarHeight, 2f);
        }
    }
}
