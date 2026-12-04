using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// AUDIO. One persistent manager for every sound effect, loop and music track.
// It creates itself, so no scene setup is needed. Call it from any script:
//
//   AudioManager.Play("SwordSwing");                       // 2D one-shot (player sounds, UI)
//   AudioManager.PlayAt("SkeletonHurt", transform.position); // 3D one-shot (mobs, doors, fire)
//   var loop = AudioManager.Loop("FireCrackle", transform);  // loops until stopped (follows the transform)
//   AudioManager.StopLoop(loop);
//   AudioManager.PlayMusic("CaveAmbience");                  // crossfades from whatever was playing
//   AudioManager.StopMusic();
//
// Clips are found BY NAME, so there is nothing to drag into the Inspector:
//   - sound effects:  Assets/Project/Resources/Audio/SFX/<Name>.wav   (.ogg / .mp3 work too)
//   - music / ambience: Assets/Project/Resources/Audio/Music/<Name>.wav
// Several variants of one sound? Name them SwordSwing_1, SwordSwing_2, ... (or SwordSwing1, SwordSwing2).
// Play("SwordSwing") then picks one at random, never the same twice in a row.
// A sound whose file doesn't exist yet is skipped (one warning in the Console), so scripts can call
// AudioManager before the audio files are added.
public class AudioManager : MonoBehaviour
{
    const string SfxFolder = "Audio/SFX";
    const string MusicFolder = "Audio/Music";
    const int PoolSize = 16;

    public static float MasterVolume = 1f;
    public static float SfxVolume = 1f;
    public static float MusicVolume = 0.6f;

    static AudioManager instance;
    public static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("AudioManager");
                instance = go.AddComponent<AudioManager>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    // name (lowercase, variant number removed) -> all clips of that sound
    readonly Dictionary<string, List<AudioClip>> sfx = new Dictionary<string, List<AudioClip>>();
    readonly Dictionary<string, AudioClip> music = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();
    readonly HashSet<string> warned = new HashSet<string>();

    AudioSource ui;                                   // 2D one-shots
    readonly List<AudioSource> pool = new List<AudioSource>();   // 3D one-shots
    AudioSource musicA, musicB;                       // crossfading pair
    AudioSource activeMusic;
    string currentMusic;
    Coroutine musicFade;

    readonly List<AudioSource> loops = new List<AudioSource>();
    readonly Dictionary<AudioSource, Transform> loopFollow = new Dictionary<AudioSource, Transform>();
    readonly Dictionary<AudioSource, float> loopVolume = new Dictionary<AudioSource, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() { var _ = Instance; }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);

        ui = NewSource("UI", false);
        for (int i = 0; i < PoolSize; i++) pool.Add(NewSource("Pooled3D_" + i, true));
        musicA = NewSource("MusicA", false); musicA.loop = true;
        musicB = NewSource("MusicB", false); musicB.loop = true;
        activeMusic = musicA;

        foreach (var clip in Resources.LoadAll<AudioClip>(SfxFolder))
        {
            string key = Key(clip.name);
            if (!sfx.TryGetValue(key, out var list)) sfx[key] = list = new List<AudioClip>();
            list.Add(clip);
        }
        foreach (var clip in Resources.LoadAll<AudioClip>(MusicFolder))
            music[clip.name.ToLowerInvariant()] = clip;
        Debug.Log("AudioManager: loaded " + sfx.Count + " sound effects and " + music.Count + " music tracks");   // TEMP: remove once sound is confirmed
    }

    AudioSource NewSource(string name, bool spatial)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = spatial ? 1f : 0f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 2f;
        s.maxDistance = 30f;
        return s;
    }

    // "SwordSwing_2" / "SwordSwing2" / "swordswing 2" -> "swordswing"
    static string Key(string clipName) =>
        Regex.Replace(clipName, @"[\s_\-]?\d+$", "").ToLowerInvariant();

    AudioClip Pick(string name)
    {
        string key = Key(name);
        if (!sfx.TryGetValue(key, out var list) || list.Count == 0)
        {
            if (warned.Add(key)) Debug.LogWarning("AudioManager: no sound effect called \"" + name + "\" in Resources/" + SfxFolder);
            return null;
        }
        if (list.Count == 1) return list[0];
        int i = Random.Range(0, list.Count);
        if (lastVariant.TryGetValue(key, out int last) && i == last) i = (i + 1) % list.Count;
        lastVariant[key] = i;
        return list[i];
    }

    static float Vary(float amount) => 1f + Random.Range(-amount, amount);

    // ---------- one-shots ----------

    // 2D (heard the same everywhere): player, UI and other non-positional sounds.
    public static void Play(string name, float volume = 1f, float pitchVariance = 0.05f)
    {
        var m = Instance;
        var clip = m.Pick(name);
        if (clip == null) return;
        Debug.Log("AudioManager: playing " + clip.name + " (listener present: " + (FindFirstObjectByType<AudioListener>() != null) + ", paused: " + AudioListener.pause + ", volume: " + AudioListener.volume + ")");   // TEMP
        m.ui.pitch = Vary(pitchVariance);
        m.ui.PlayOneShot(clip, volume * SfxVolume * MasterVolume);
    }

    // 3D (louder when the listener is close): mobs, doors, fire, anything in the world.
    public static void PlayAt(string name, Vector3 position, float volume = 1f, float pitchVariance = 0.05f)
    {
        var m = Instance;
        var clip = m.Pick(name);
        if (clip == null) return;
        AudioSource s = m.FreeSource();
        s.transform.position = position;
        s.clip = clip;
        s.volume = volume * SfxVolume * MasterVolume;
        s.pitch = Vary(pitchVariance);
        s.Play();
    }

    AudioSource FreeSource()
    {
        foreach (var s in pool) if (!s.isPlaying) return s;
        return pool[0];   // all busy: steal the first
    }

    // ---------- loops (fire crackle, chewing, ...) ----------

    // Starts a looping sound. If "follow" is given it moves with that object (and is 3D); otherwise it is 2D.
    // Keep the returned handle and pass it to StopLoop. Returns null if the sound doesn't exist.
    public static AudioSource Loop(string name, Transform follow = null, float volume = 1f)
    {
        var m = Instance;
        var clip = m.Pick(name);
        if (clip == null) return null;
        var s = m.NewSource("Loop_" + name, follow != null);
        s.clip = clip;
        s.loop = true;
        s.volume = volume * SfxVolume * MasterVolume;
        if (follow != null) s.transform.position = follow.position;
        s.Play();
        m.loops.Add(s);
        m.loopFollow[s] = follow;
        m.loopVolume[s] = volume;
        return s;
    }

    public static void StopLoop(AudioSource loop, float fadeSeconds = 0.2f)
    {
        if (loop == null || instance == null) return;
        instance.StartCoroutine(instance.FadeOutAndDestroy(loop, fadeSeconds));
    }

    IEnumerator FadeOutAndDestroy(AudioSource s, float seconds)
    {
        loops.Remove(s);
        loopFollow.Remove(s);
        loopVolume.Remove(s);
        float start = s.volume;
        for (float t = 0f; t < seconds && s != null; t += Time.unscaledDeltaTime)
        {
            s.volume = Mathf.Lerp(start, 0f, t / seconds);
            yield return null;
        }
        if (s != null) Destroy(s.gameObject);
    }

    // ---------- music / ambience ----------

    // Crossfades to the named track. Does nothing if it is already the one playing.
    public static void PlayMusic(string name, float fadeSeconds = 1.5f, float volume = 1f)
    {
        var m = Instance;
        string key = name.ToLowerInvariant();
        if (m.currentMusic == key) return;
        if (!m.music.TryGetValue(key, out var clip))
        {
            if (m.warned.Add("music:" + key)) Debug.LogWarning("AudioManager: no music called \"" + name + "\" in Resources/" + MusicFolder);
            return;
        }
        m.currentMusic = key;
        var from = m.activeMusic;
        var to = from == m.musicA ? m.musicB : m.musicA;
        to.clip = clip;
        to.volume = 0f;
        to.Play();
        m.activeMusic = to;
        if (m.musicFade != null) m.StopCoroutine(m.musicFade);
        m.musicFade = m.StartCoroutine(m.Crossfade(from, to, fadeSeconds, volume));
    }

    public static void StopMusic(float fadeSeconds = 1.5f)
    {
        var m = Instance;
        m.currentMusic = null;
        if (m.musicFade != null) m.StopCoroutine(m.musicFade);
        m.musicFade = m.StartCoroutine(m.Crossfade(m.activeMusic, null, fadeSeconds, 0f));
    }

    float musicTarget = 1f;

    IEnumerator Crossfade(AudioSource from, AudioSource to, float seconds, float volume)
    {
        musicTarget = volume;
        float fromStart = from.volume;
        float toStart = to != null ? to.volume : 0f;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = t / seconds;
            from.volume = Mathf.Lerp(fromStart, 0f, k);
            if (to != null) to.volume = Mathf.Lerp(toStart, volume * MusicVolume * MasterVolume, k);
            yield return null;
        }
        from.volume = 0f;
        from.Stop();
        if (to != null) to.volume = volume * MusicVolume * MasterVolume;
        musicFade = null;
    }

    void Update()
    {
        // keep looping sounds attached to the objects they follow; drop them if the object is gone
        for (int i = loops.Count - 1; i >= 0; i--)
        {
            var s = loops[i];
            if (s == null) { loops.RemoveAt(i); continue; }
            var follow = loopFollow[s];
            if (follow != null) s.transform.position = follow.position;
            else if (s.spatialBlend > 0f) { Destroy(s.gameObject); loops.RemoveAt(i); }
        }
        // volume sliders apply live to the music that is playing
        if (musicFade == null && activeMusic != null && activeMusic.isPlaying)
            activeMusic.volume = musicTarget * MusicVolume * MasterVolume;
    }
}
