using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cave ambience per scene, and a hover sound on every button.
public static class SceneAudio
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => SceneManager.sceneLoaded += OnSceneLoaded;

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "StartRoom" || scene.name == "MobRoom" || scene.name == "PuzzleRoom")
            AudioManager.PlayMusic("CaveAmbience");
        else
            AudioManager.StopMusic();

        foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (button.GetComponent<HoverSound>() == null) button.gameObject.AddComponent<HoverSound>();
    }
}

public class HoverSound : MonoBehaviour, IPointerEnterHandler
{
    public void OnPointerEnter(PointerEventData eventData) => AudioManager.Play("MenuHover", 0.5f);
}