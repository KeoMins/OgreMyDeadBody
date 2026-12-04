using NUnit.Framework;
using UnityEngine;

namespace PuzzleRoom.Tests
{
    public class PuzzleLogicTests
    {
        static readonly Vector3[] Row = { new Vector3(-1f, 0f, 5f), new Vector3(1.1f, 0f, 5f) };

        [Test]
        public void PickFocused_BetweenTwoPillars_ReturnsOnlyTheCloserToCrosshair()
        {
            // looking straight ahead: pillar 0 is 1.0 off to the left, pillar 1 is 1.1 off to the right
            int i = PuzzleLogic.PickFocused(Vector3.zero, Vector3.forward, Vector3.zero, Row, 10f, 0.7f);
            Assert.AreEqual(0, i);
        }

        [Test]
        public void PickFocused_NothingInCone_ReturnsMinusOne()
        {
            int i = PuzzleLogic.PickFocused(Vector3.zero, Vector3.back, Vector3.zero, Row, 10f, 0.7f);
            Assert.AreEqual(-1, i);
        }

        [Test]
        public void PickFocused_OutOfRange_ReturnsMinusOne()
        {
            int i = PuzzleLogic.PickFocused(Vector3.zero, Vector3.forward, Vector3.zero, Row, 3f, 0.7f);
            Assert.AreEqual(-1, i);
        }

        [Test]
        public void IsSolved_AllMatch_True()
        {
            Assert.IsTrue(PuzzleLogic.IsSolved(new[] { 1, 3, 0, 2 }, new[] { 1, 3, 0, 2 }));
        }

        [Test]
        public void IsSolved_OneWrong_False()
        {
            Assert.IsFalse(PuzzleLogic.IsSolved(new[] { 1, 3, 0, 1 }, new[] { 1, 3, 0, 2 }));
        }

        [Test]
        public void IsSolved_LengthMismatchOrEmpty_False()
        {
            Assert.IsFalse(PuzzleLogic.IsSolved(new[] { 1, 3 }, new[] { 1, 3, 0, 2 }));
            Assert.IsFalse(PuzzleLogic.IsSolved(new int[0], new int[0]));
        }

        [Test]
        public void WrongSubmitSkeletons_IsTwo()
        {
            Assert.AreEqual(2, PuzzleLogic.WrongSubmitSkeletons);
        }
    }
}
