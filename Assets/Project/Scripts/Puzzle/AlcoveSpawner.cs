using System.Collections;
using UnityEngine;

// LEVEL SCRIPT. The wrong-answer punishment in the puzzle room.
// Hook up: RotationPuzzle > On Wrong  ->  AlcoveSpawner.Spawn()
// Both alcove doors swing open, a skeleton walks out of each, then the doors close behind them.
// Always exactly PuzzleLogic.WrongSubmitSkeletons skeletons, however many pillars were wrong.
public class AlcoveSpawner : MonoBehaviour
{
    public RotationPuzzle puzzle;
    public SwingGate[] doors;           // one per alcove
    public Transform[] spawnPoints;     // one per alcove, inside it
    public GameObject skeletonPrefab;
    public float closeDelay = 3f;       // seconds the doors stay open after the skeletons are out

    public void Spawn()
    {
        if (puzzle != null && puzzle.Busy) return;
        StartCoroutine(Run());
    }

    // one sound for both doors, from the middle of them
    void PlayDoorSound()
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (SwingGate d in doors) if (d != null) { sum += d.transform.position; n++; }
        if (n > 0) AudioManager.PlayAt("SkeletonDoorOpen", sum / n);
    }

    IEnumerator Run()
    {
        if (puzzle != null) puzzle.Busy = true;

        PlayDoorSound();
        foreach (SwingGate d in doors) if (d != null) d.Open();
        yield return null;                                   // let the doors start moving
        while (AnyMoving()) yield return null;

        int count = Mathf.Min(PuzzleLogic.WrongSubmitSkeletons, spawnPoints.Length);
        for (int i = 0; i < count; i++) SpawnSkeleton(spawnPoints[i]);

        yield return new WaitForSeconds(closeDelay);

        foreach (SwingGate d in doors) if (d != null) d.Close();
        yield return null;
        while (AnyMoving()) yield return null;

        if (puzzle != null && !puzzle.Solved) puzzle.Busy = false;
    }

    void SpawnSkeleton(Transform point)
    {
        if (skeletonPrefab == null || point == null) return;

        GameObject go = Instantiate(skeletonPrefab, point.position, point.rotation);

        // they come out hunting: notice the player at once, from anywhere in the room
        MobAI ai = go.GetComponent<MobAI>();
        if (ai != null)
        {
            ai.detectRange = 100f;
            ai.loseRange = 200f;
            ai.requireLineOfSight = false;
        }
    }

    bool AnyMoving()
    {
        foreach (SwingGate d in doors) if (d != null && d.IsMoving) return true;
        return false;
    }
}
