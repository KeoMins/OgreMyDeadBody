using UnityEngine;

// LEVEL SCRIPT (Keo). Double gate whose leaves swing open on hinges.
// Same idea as Shared/Gate.cs (Open / Close) but rotates instead of sliding.
//
// Setup: each leaf is an empty "Hinge" object placed on the OUTER edge of the panel, with the
// fence panel as its child (offset inward). Add each hinge to Leaves.
//   Open Angle: how far that hinge turns around Y. The two leaves need opposite signs
//               (+90 / -90) so they swing the same way. Flip both signs to swing the other way.
// Hook up: AllMobsDeadTrigger > On All Mobs Dead  ->  SwingGate.Open()
public class SwingGate : MonoBehaviour
{
    [System.Serializable]
    public class Leaf
    {
        public Transform hinge;
        public float openAngle = 90f;
        [HideInInspector] public Quaternion closedRotation;
        [HideInInspector] public Quaternion targetRotation;
    }

    public Leaf[] leaves;
    public float openSpeed = 45f;   // degrees per second

    void Start()
    {
        foreach (Leaf l in leaves)
        {
            if (l.hinge == null) continue;
            l.closedRotation = l.hinge.localRotation;
            l.targetRotation = l.closedRotation;
        }
    }

    void Update()
    {
        foreach (Leaf l in leaves)
        {
            if (l.hinge == null) continue;
            l.hinge.localRotation = Quaternion.RotateTowards(l.hinge.localRotation, l.targetRotation, openSpeed * Time.deltaTime);
        }
    }

    // true while any leaf is still turning
    public bool IsMoving
    {
        get
        {
            foreach (Leaf l in leaves)
                if (l.hinge != null && Quaternion.Angle(l.hinge.localRotation, l.targetRotation) > 0.01f) return true;
            return false;
        }
    }

    [ContextMenu("Open (test)")]
    public void Open()
    {
        foreach (Leaf l in leaves)
            if (l.hinge != null) l.targetRotation = l.closedRotation * Quaternion.Euler(0f, l.openAngle, 0f);
    }

    public void Close()
    {
        foreach (Leaf l in leaves)
            if (l.hinge != null) l.targetRotation = l.closedRotation;
    }
}
