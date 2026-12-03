using NUnit.Framework;
using UnityEngine;

namespace BossRoom.Tests
{
    public class BossRoomLayoutTests
    {
        static Vector3 Brazier(BossRoomSettings s) => BossRoomLayout.BrazierPosition(s);

        [Test]
        public void CoalPath_StartsAtBrazier_HasCoalCountPoints()
        {
            var s = new BossRoomSettings();
            var b = Brazier(s);
            var path = BossRoomLayout.CoalPath(s, b);
            Assert.AreEqual(s.coalCount, path.Length);
            Assert.AreEqual(0f, Vector3.Distance(b, path[0]), 0.0001f);
        }

        [Test]
        public void CoalPath_EndsHigherThanItStarts_AndEndsBelowDomeHeight()
        {
            var s = new BossRoomSettings();
            var path = BossRoomLayout.CoalPath(s, Brazier(s));
            var last = path[path.Length - 1];
            Assert.Greater(last.y, path[0].y + s.domeHeight * 0.8f);
            Assert.Less(last.y, s.domeHeight);
        }

        [Test]
        public void CoalPath_AllPointsInsideDomeRadius()
        {
            var s = new BossRoomSettings();
            foreach (var p in BossRoomLayout.CoalPath(s, Brazier(s)))
            {
                float e = (p.x * p.x + p.z * p.z) / (s.domeRadius * s.domeRadius)
                          + (p.y * p.y) / (s.domeHeight * s.domeHeight);
                Assert.LessOrEqual(e, 1f, $"point {p} is outside the dome ellipsoid");
            }
        }

        [Test]
        public void Jitter_SameSeed_SameResult()
        {
            var s = new BossRoomSettings();
            var v = new Vector3(1, 2, 3);
            Assert.AreEqual(BossRoomLayout.Jitter(v, s, 7), BossRoomLayout.Jitter(v, s, 7));
        }

        [Test]
        public void Jitter_DifferentSeed_DifferentResult()
        {
            var a = new BossRoomSettings { seed = 1 };
            var b = new BossRoomSettings { seed = 2 };
            var v = new Vector3(1, 2, 3);
            Assert.AreNotEqual(BossRoomLayout.Jitter(v, a, 7), BossRoomLayout.Jitter(v, b, 7));
        }

        [Test]
        public void Jitter_NeverExceedsNoiseAmount()
        {
            var s = new BossRoomSettings();
            var v = new Vector3(1, 2, 3);
            for (int i = 0; i < 500; i++)
                Assert.LessOrEqual(Vector3.Distance(v, BossRoomLayout.Jitter(v, s, i)), s.noiseAmount + 0.0001f);
        }

        [Test]
        public void ExitLedge_IsMirrorOfTunnelEnd_AcrossPlatform()
        {
            var s = new BossRoomSettings();
            var t = BossRoomLayout.TunnelEnd(s);
            var e = BossRoomLayout.ExitLedge(s);
            Assert.Less(t.z, 0f);
            Assert.Greater(e.z, 0f);
            Assert.AreEqual(t.x, e.x, 0.0001f);
            Assert.AreEqual(t.y, e.y, 0.0001f);
            Assert.AreEqual(-t.z, e.z, 0.0001f);
        }

        [Test]
        public void Defaults_ChasmRadiusFitsInsideDome()
        {
            var s = new BossRoomSettings();
            float ringInner = s.domeRadius - s.ringWidth;
            Assert.Greater(ringInner - s.platformRadius, 4f, "bridge span between platform edge and ring must be at least 4 m");
            Assert.Greater(s.ringWidth, s.tunnelWidth, "ring must be wide enough to stand on and fit the tunnel mouth");
        }

        [Test]
        public void BrazierPosition_IsOnRingFloor()
        {
            var s = new BossRoomSettings();
            var b = BossRoomLayout.BrazierPosition(s);
            float r = new Vector2(b.x, b.z).magnitude;
            Assert.AreEqual(0f, b.y, 0.0001f);
            Assert.GreaterOrEqual(r, s.domeRadius - s.ringWidth);
            Assert.LessOrEqual(r, s.domeRadius);
            Assert.Less(b.z, 0f, "brazier is on the tunnel side");
        }

        [Test]
        public void CoalPath_ClimbingPointsAreInsideTheMeshWithRoomForNoise()
        {
            var s = new BossRoomSettings();
            var profile = BossRoomLayout.DomeProfile(s);
            foreach (var p in BossRoomLayout.CoalPath(s, Brazier(s)))
            {
                if (p.y < 0.5f) continue;
                float r = new Vector2(p.x, p.z).magnitude;
                // wall radius at this height by straight interpolation of the real profile
                float wall = 0f;
                for (int i = 0; i < profile.Length - 1; i++)
                    if (p.y <= profile[i + 1].y)
                    {
                        wall = Mathf.Lerp(profile[i].x, profile[i + 1].x, Mathf.InverseLerp(profile[i].y, profile[i + 1].y, p.y));
                        break;
                    }
                Assert.LessOrEqual(r + s.noiseAmount, wall, $"coal at {p} is too close to or outside the dome wall");
            }
        }

        [Test]
        public void CoalPath_ClimbNeverCrossesExitOrTunnelOpening()
        {
            var s = new BossRoomSettings();
            float exitHalf = BossRoomLayout.ExitHalfAngle(s);
            foreach (var p in BossRoomLayout.CoalPath(s, Brazier(s)))
            {
                if (p.y < 0.5f) continue; // floor coals sit on the ground and are fine
                float a = Mathf.Atan2(p.z, p.x);
                float exitDelta = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f)) * Mathf.Deg2Rad;
                bool inExit = exitDelta < exitHalf && p.y < 2f * s.tunnelHeight + 0.4f;
                float tunnelDelta = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, -90f)) * Mathf.Deg2Rad;
                bool inTunnel = tunnelDelta < 8f * Mathf.Deg2Rad && p.y < s.tunnelHeight + 0.4f;
                Assert.IsFalse(inExit || inTunnel, $"coal at {p} floats in an opening");
            }
        }

        [Test]
        public void CoalPath_LeftTrailClearsOpeningsToo_AndBothTrailsMeetAboveTheExit()
        {
            var s = new BossRoomSettings();
            var right = BossRoomLayout.CoalPath(s, BossRoomLayout.BrazierPosition(s));
            var left = BossRoomLayout.Mirror(right);
            float exitHalf = BossRoomLayout.ExitHalfAngle(s);
            foreach (var p in left)
            {
                if (p.y < 0.5f) continue;
                float exitDelta = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg, 90f)) * Mathf.Deg2Rad;
                Assert.IsFalse(exitDelta < exitHalf && p.y < 2f * s.tunnelHeight + 0.4f, $"left coal at {p} floats in the exit opening");
            }
            Assert.AreEqual(0f, Vector3.Distance(right[right.Length - 1], left[left.Length - 1]), 0.05f, "trails must end at the same fire bowl");
            Assert.Greater(right[right.Length - 1].z, 0f, "the fire bowl is above the exit side");
            Assert.AreEqual(right[0], left[0], "both trails start at the brazier");
        }

        [Test]
        public void Mirror_FlipsXOnly()
        {
            var m = BossRoomLayout.Mirror(new[] { new Vector3(1, 2, 3) });
            Assert.AreEqual(new Vector3(-1, 2, 3), m[0]);
        }

        [Test]
        public void BrazierPosition_IsRightAtTheTunnelMouth_OnTheCentreLine()
        {
            var s = new BossRoomSettings();
            var b = BossRoomLayout.BrazierPosition(s);
            Assert.AreEqual(0f, b.x, 0.0001f);
            Assert.AreEqual(-s.domeRadius, b.z, 3f, "within 3 m of the tunnel mouth");
        }

        [Test]
        public void CoalPath_FinalPointIsUnderTheApexWithRoomForTheFireBowl()
        {
            var s = new BossRoomSettings();
            var path = BossRoomLayout.CoalPath(s, Brazier(s));
            Assert.Less(path[path.Length - 1].y + 1f, s.domeHeight);
        }

        [Test]
        public void IsLedgeCell_OnlyNearTunnelAndExit_NotTheSidesOfTheDome()
        {
            int S = BossRoomLayout.DomeSegments(new BossRoomSettings());
            Assert.IsTrue(BossRoomLayout.IsLedgeCell(0, S));
            Assert.IsTrue(BossRoomLayout.IsLedgeCell(S / 2, S));
            Assert.IsTrue(BossRoomLayout.IsLedgeCell(S - BossRoomLayout.LedgeHalfCells, S));
            Assert.IsTrue(BossRoomLayout.IsLedgeCell(S / 2 + BossRoomLayout.ExitLedgeHalfCells, S));
            Assert.IsFalse(BossRoomLayout.IsLedgeCell(S / 2 + BossRoomLayout.ExitLedgeHalfCells + 1, S), "no extra floor beside the exit");
            Assert.IsFalse(BossRoomLayout.IsLedgeCell(S / 2 - BossRoomLayout.ExitLedgeHalfCells - 1, S), "no extra floor beside the exit");
            Assert.IsFalse(BossRoomLayout.IsLedgeCell(S / 4, S), "the +X side must be chasm, not floor");
            Assert.IsFalse(BossRoomLayout.IsLedgeCell(3 * S / 4, S), "the -X side must be chasm, not floor");
        }

        [Test]
        public void CoalPath_GroundCoalsStayOnTheTunnelLedge()
        {
            var s = new BossRoomSettings();
            int S = BossRoomLayout.DomeSegments(s);
            float dTheta = 2f * Mathf.PI / S;
            foreach (var p in BossRoomLayout.CoalPath(s, Brazier(s)))
            {
                if (p.y >= 0.5f) continue;
                float a = Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg;
                float delta = Mathf.Abs(Mathf.DeltaAngle(a, -90f));
                Assert.LessOrEqual(delta, (BossRoomLayout.LedgeHalfCells + 0.5f) * dTheta * Mathf.Rad2Deg, $"coal at {p} would float over the chasm");
            }
        }

        [Test]
        public void CoalPath_NeighboursAreCloseEnoughToBridgeWithAChannel()
        {
            var s = new BossRoomSettings();
            var path = BossRoomLayout.CoalPath(s, Brazier(s));
            for (int i = 1; i < path.Length; i++)
                Assert.Less(Vector3.Distance(path[i - 1], path[i]), 4f, $"gap between coal {i - 1} and {i}");
        }

        [Test]
        public void TunnelLedgeAndExitLedge_AreTheSameWidth()
        {
            int S = BossRoomLayout.DomeSegments(new BossRoomSettings());
            int tunnelSide = 0, exitSide = 0;
            for (int c = 0; c < S; c++)
            {
                if (!BossRoomLayout.IsLedgeCell(c, S)) continue;
                if (Mathf.Min(c, S - c) < S / 4) tunnelSide++; else exitSide++;
            }
            Assert.AreEqual(tunnelSide, exitSide, "no extra floor beside the tunnel mouth that the exit doesn't have");
            Assert.AreEqual(BossRoomLayout.LedgeHalfCells, BossRoomLayout.ExitLedgeHalfCells);
        }
    }
}
