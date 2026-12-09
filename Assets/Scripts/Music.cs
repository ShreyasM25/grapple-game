using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Background music. Starts by itself when the game runs - no scene setup needed.
// Tracks live in Assets/Resources/Music:
//   "main menu"  plays on the start screen
//   "gameplay"   plays in every level
// The music keeps going across scene loads, so dying or moving to the next
// level does not restart the gameplay track; it only changes when the track changes.
public static class Music
{
    public const string MainMenu = "main menu";
    public const string Gameplay = "gameplay";
    private const string StartScreenScene = "StartScreen";

    public static float Volume = 0.5f;

    private static AudioSource _source;
    private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayForScene(SceneManager.GetActiveScene().name); // the first scene is already loaded
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PlayForScene(scene.name);

    private static void PlayForScene(string sceneName)
    {
        Play(sceneName == StartScreenScene ? MainMenu : Gameplay);
    }

    // Switch to a track (looping). Does nothing if that track is already playing.
    public static void Play(string name)
    {
        AudioSource source = GetSource();
        AudioClip clip = GetClip(name);
        if (!clip) { source.Stop(); return; }
        if (source.clip == clip && source.isPlaying) return;

        source.clip = clip;
        source.volume = Volume;
        source.Play();
    }

    public static void Stop() => GetSource().Stop();

    private static AudioClip GetClip(string name)
    {
        if (Clips.TryGetValue(name, out AudioClip clip)) return clip;
        clip = Resources.Load<AudioClip>("Music/" + name);
        if (!clip) Debug.LogWarning("Music: no track called \"" + name + "\" in Assets/Resources/Music");
        Clips[name] = clip;
        return clip;
    }

    private static AudioSource GetSource()
    {
        if (_source) return _source;
        var go = new GameObject("Music");
        Object.DontDestroyOnLoad(go);
        _source = go.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = true;
        return _source;
    }
}
