using UnityEngine;

// LEVEL SCRIPT (boss room). A trigger at the end of the exit corridor (added by BossFight once the ogre is dead).
// The player walking in shows the win screen.
public class WinTrigger : MonoBehaviour
{
    // set by BossFight from the fields on BridgeCollapseCutscene
    public string title = "You've escaped the ogre's cave!";
    public float titleSize = 90f;
    public string hint = "Press Enter to return to the main menu";
    public float hintSize = 32f;

    bool won;

    void OnTriggerEnter(Collider other)
    {
        if (won || !other.CompareTag("Player")) return;
        won = true;
        WinScreen.Show(title, titleSize, hint, hintSize);
    }
}
