using UnityEngine;
using UnityEngine.Events;

// (CHRIS)
// - sits on the parent of the pillars, checks them after every turn
// - solved = each pillar sitting on the step the wall clue asks for
// - the gate is wired in the Inspector, the health reward happens here
public class RotationPuzzle : MonoBehaviour
{
    // setup
    public RotatingPillar[] pillars;
    [Tooltip("Which step each pillar must end on, in the same order as above.")]
    public int[] solution;

    // reward
    public int extraMaxHealth = 25;

    public UnityEvent onSolved;   // wire the Gate's Open() into this

    bool solved;

    void Awake()
    {
        if (pillars.Length != solution.Length)
            Debug.LogWarning("RotationPuzzle: pillars and solution are different lengths, puzzle can never be solved", this);
    }

    public void CheckSolved()
    {
        if (solved) return;
        if (pillars.Length != solution.Length) return;

        for (int i = 0; i < pillars.Length; i++)
        {
            if (pillars[i] == null) return;
            if (pillars[i].CurrentStep != solution[i]) return;
        }

        solved = true;

        foreach (RotatingPillar p in pillars)
            if (p != null) p.Lock();

        GiveMaxHealth();
        onSolved?.Invoke();
    }

    // the player persists between scenes, so find it instead of wiring a reference
    void GiveMaxHealth()
    {
        if (extraMaxHealth <= 0) return;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;

        Health health = p.GetComponent<Health>();
        if (health != null) health.IncreaseMaxHealth(extraMaxHealth);
    }
}