using UnityEngine;

// Pure maths for the puzzle room, kept free of scene stuff so it can be unit tested.
public static class PuzzleLogic
{
    // a wrong submit always releases this many skeletons, however many pillars are wrong
    public const int WrongSubmitSkeletons = 2;

    // Which point the crosshair is on: the one closest to the view direction, inside the cone and in range.
    // Returns its index, or -1 when nothing qualifies. Only ever one winner, so two close pillars can't both fire.
    public static int PickFocused(Vector3 camPos, Vector3 camForward, Vector3 playerPos,
                                  Vector3[] points, float maxRange, float minDot)
    {
        int best = -1;
        float bestDot = minDot;
        for (int i = 0; i < points.Length; i++)
        {
            if (Vector3.Distance(playerPos, points[i]) > maxRange) continue;
            float dot = Vector3.Dot(camForward, (points[i] - camPos).normalized);
            if (dot >= bestDot)
            {
                bestDot = dot;
                best = i;
            }
        }
        return best;
    }

    // the whole orientation is checked at once, not pillar by pillar
    public static bool IsSolved(int[] steps, int[] solution)
    {
        if (steps == null || solution == null) return false;
        if (steps.Length == 0 || steps.Length != solution.Length) return false;
        for (int i = 0; i < steps.Length; i++)
            if (steps[i] != solution[i]) return false;
        return true;
    }
}
