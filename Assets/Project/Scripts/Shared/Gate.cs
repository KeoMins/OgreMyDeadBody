using UnityEngine;

// Used when opening gate/door to next area/level
// Call Open() for all mobs dead, puzzle solved, boss defeated.
public class Gate : MonoBehaviour
{
    public Vector3 openOffset = new Vector3(0, 4, 0); // how far it moves when opening
    public float openSpeed = 2f;

    Vector3 closedPosition;
    Vector3 targetPosition;

    void Start()
    {
        closedPosition = transform.position;
        targetPosition = closedPosition;
    }

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, openSpeed * Time.deltaTime);
    }

    public void Open()
    {
        targetPosition = closedPosition + openOffset;
    }

    public void Close()
    {
        targetPosition = closedPosition;
    }
}
