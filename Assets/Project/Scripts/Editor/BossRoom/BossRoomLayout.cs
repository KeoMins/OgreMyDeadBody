using UnityEngine;

namespace BossRoom
{
    /// <summary>Pure layout math for the boss room. Dome centre is the origin; the tunnel enters from -Z, the exit is at +Z.</summary>
    public static class BossRoomLayout
    {
        const float AngleMargin = 5f * Mathf.Deg2Rad; // keep the climb this far from the exit opening
        const float ClimbRow = 4;                      // the trail climbs to the height of dome profile row 4 (0.9 of dome height)

        /// <summary>Bridge head on the tunnel side: the inner edge of the ring floor, on the Z axis.</summary>
        public static Vector3 TunnelEnd(BossRoomSettings s) => new Vector3(0f, 0f, -(s.domeRadius - s.ringWidth));

        /// <summary>Bridge head on the exit side, mirrored across the platform.</summary>
        public static Vector3 ExitLedge(BossRoomSettings s) => new Vector3(0f, 0f, s.domeRadius - s.ringWidth);

        /// <summary>Brazier sits on the tunnel ledge on the centre line, just past the tunnel mouth.</summary>
        public static Vector3 BrazierPosition(BossRoomSettings s) => new Vector3(0f, 0f, -(s.domeRadius - 2f));

        /// <summary>Even number of columns so the exit cell sits exactly opposite the tunnel cell; one cell is as wide as the tunnel.</summary>
        public static int DomeSegments(BossRoomSettings s)
        {
            float cell = 2f * Mathf.Asin(Mathf.Clamp(s.tunnelWidth / (2f * s.domeRadius), 0.01f, 0.5f));
            int n = Mathf.RoundToInt(2f * Mathf.PI / cell);
            return Mathf.Max(8, n + (n % 2));
        }

        /// <summary>The dome's vertical profile as (radius, y) rows from the floor to the apex.</summary>
        public static Vector2[] DomeProfile(BossRoomSettings s)
        {
            float[] ys = { 0f, s.tunnelHeight, 2f * s.tunnelHeight, s.domeHeight * 0.75f, s.domeHeight * 0.9f, s.domeHeight * 0.97f, s.domeHeight };
            var p = new Vector2[ys.Length];
            for (int i = 0; i < ys.Length; i++)
            {
                float k = ys[i] / s.domeHeight;
                p[i] = new Vector2(i == ys.Length - 1 ? 0f : s.domeRadius * Mathf.Sqrt(1f - k * k), ys[i]);
            }
            return p;
        }

        /// <summary>Half-angle (radians) around +Z that the exit opening occupies (three cells), plus a margin.</summary>
        public static float ExitHalfAngle(BossRoomSettings s) => 1.5f * 2f * Mathf.PI / DomeSegments(s) + AngleMargin;

        /// <summary>The tunnel ledge is this many cells either side of the tunnel cell (cell 0): the same width as the exit ledge.</summary>
        public const int LedgeHalfCells = 1;

        /// <summary>The exit ledge is only as wide as the exit opening: this many cells either side of cell S/2.</summary>
        public const int ExitLedgeHalfCells = 1;

        /// <summary>True if dome column <paramref name="col"/> belongs to the tunnel ledge or the exit ledge.</summary>
        public static bool IsLedgeCell(int col, int segments)
        {
            int toTunnel = Mathf.Min(col, segments - col);
            int toExit = Mathf.Abs(col - segments / 2);
            return toTunnel <= LedgeHalfCells || toExit <= ExitLedgeHalfCells;
        }

        // Radius of the actual (straight-segmented) dome wall at height y.
        public static float WallRadius(Vector2[] profile, float y)
        {
            for (int i = 0; i < profile.Length - 1; i++)
                if (y <= profile[i + 1].y)
                    return Mathf.Lerp(profile[i].x, profile[i + 1].x, Mathf.InverseLerp(profile[i].y, profile[i + 1].y, y));
            return profile[profile.Length - 1].x;
        }

        /// <summary>Inward-facing surface normal where a coal sits: up on the ledge, the dome's inward normal on the wall.</summary>
        public static Vector3 SurfaceNormal(BossRoomSettings s, Vector3 p)
        {
            if (p.y < 0.5f) return Vector3.up;
            var n = -new Vector3(p.x / (s.domeRadius * s.domeRadius), p.y / (s.domeHeight * s.domeHeight), p.z / (s.domeRadius * s.domeRadius));
            return n.normalized;
        }

        /// <summary>
        /// Ordered coal positions for the trail that leaves the brazier toward +X. First point is the brazier. It runs a
        /// short way along the tunnel ledge, then spirals up the dome wall (inside the actual mesh, with room for noise)
        /// and ends high above the exit opening, on the +Z axis. It climbs fast enough to clear the exit opening.
        /// The other direction is <see cref="Mirror"/> of this path (same end point).
        /// </summary>
        public static Vector3[] CoalPath(BossRoomSettings s, Vector3 brazier)
        {
            const float LedgeFraction = 0.1f;
            const float LedgeSweep = 12f * Mathf.Deg2Rad;   // stays within the narrow ledge (+/-15 degrees)
            const float ClimbCurve = 0.5f;   // y = climbY * u^0.5: steep at first so the exit opening is cleared

            int n = Mathf.Max(2, s.coalCount);
            var path = new Vector3[n];
            var profile = DomeProfile(s);
            float inset = s.noiseAmount + 0.3f;
            float startAngle = Mathf.Atan2(brazier.z, brazier.x);
            float startRadius = new Vector2(brazier.x, brazier.z).magnitude;
            float wallRadius = s.domeRadius - inset;
            float climbY = profile[(int)ClimbRow].y;

            float wallStart = startAngle + LedgeSweep;
            float wallSweep = Mathf.PI * 0.5f - wallStart;   // ends at +Z, above the exit opening
            while (wallSweep < 0f) wallSweep += 2f * Mathf.PI;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                if (t <= LedgeFraction)
                {
                    float f = t / LedgeFraction;
                    float a = Mathf.Lerp(startAngle, wallStart, f);
                    float r = Mathf.Lerp(startRadius, wallRadius, f);
                    path[i] = new Vector3(Mathf.Cos(a) * r, brazier.y, Mathf.Sin(a) * r);
                }
                else
                {
                    float u = (t - LedgeFraction) / (1f - LedgeFraction);
                    float a = wallStart + u * wallSweep;
                    float y = climbY * Mathf.Pow(u, ClimbCurve);
                    float r = WallRadius(profile, y) - inset;
                    path[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                }
            }
            path[0] = brazier;
            return path;
        }

        /// <summary>Mirror a path across the X = 0 plane (the left-hand trail).</summary>
        public static Vector3[] Mirror(Vector3[] path)
        {
            var m = new Vector3[path.Length];
            for (int i = 0; i < path.Length; i++) m[i] = new Vector3(-path[i].x, path[i].y, path[i].z);
            return m;
        }

        /// <summary>Deterministic offset of at most noiseAmount, derived from seed and index.</summary>
        public static Vector3 Jitter(Vector3 v, BossRoomSettings s, int index)
        {
            var rng = new System.Random(unchecked(s.seed * 397) ^ index);
            var o = new Vector3((float)rng.NextDouble() * 2f - 1f,
                                (float)rng.NextDouble() * 2f - 1f,
                                (float)rng.NextDouble() * 2f - 1f);
            if (o.sqrMagnitude > 1f) o.Normalize();
            return v + o * s.noiseAmount;
        }
    }
}
