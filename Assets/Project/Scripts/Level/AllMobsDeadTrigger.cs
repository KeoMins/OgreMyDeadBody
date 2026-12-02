using UnityEngine;
using UnityEngine.Events;

// LEVEL SCRIPT (Keo). Opens a gate once every mob in the room is dead.
//
// Setup (Inspector):
//   - On All Mobs Dead: hook up the gate here (Gate.Open() or SwingGate.Open()),
//     plus any extra hooks (sound, hint popup, etc.)
//   - Mobs: leave EMPTY to automatically track every MobAI in the scene when it loads,
//     or drag specific mobs in to only track those.
public class AllMobsDeadTrigger : MonoBehaviour
{
    public Health[] mobs;

    public UnityEvent onAllMobsDead;

    int alive;
    bool opened;

    void Start()
    {
        if (mobs == null || mobs.Length == 0)
        {
            MobAI[] found = FindObjectsByType<MobAI>(FindObjectsSortMode.None);
            mobs = new Health[found.Length];
            for (int i = 0; i < found.Length; i++) mobs[i] = found[i].GetComponent<Health>();
        }

        foreach (Health h in mobs)
        {
            if (h == null || h.IsDead) continue;
            alive++;
            h.OnDeath.AddListener(OnMobDied);
        }

        if (alive == 0)
            Debug.LogWarning("AllMobsDeadTrigger: no living mobs found, the gate will stay closed", this);
    }

    void OnMobDied()
    {
        alive--;
        if (alive > 0 || opened) return;

        opened = true;
        onAllMobsDead?.Invoke();
    }
}
