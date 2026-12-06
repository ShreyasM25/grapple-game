using System.Collections.Generic;
using UnityEngine;

// Plays sound effects from anywhere: Sfx.Play(Sfx.Jump);
// Sounds live in Assets/Resources/Sounds. To add one, drop a .wav there
// and call Sfx.Play("file_name_without_extension").
// The player survives scene loads, so death and level finish sounds
// keep playing while the next scene loads.
public static class Sfx
{
    public const string Jump = "jump";
    public const string Land = "land";
    public const string Step = "step";
    public const string Aim = "aim";
    public const string GrappleShot = "grapple_shot";
    public const string GrappleHit = "grapple_hit";
    public const string Death = "death";
    public const string LevelFinish = "level_finish";
    public const string Click = "click";

    public static float Volume = 0.25f;

    private static AudioSource _source;
    private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

    // ReSharper disable Unity.PerformanceAnalysis
    public static void Play(string name, float volume = 1f)
    {
        AudioClip clip = GetClip(name);
        if (!clip) return;
        GetSource().PlayOneShot(clip, volume * Volume);
    }

    private static AudioClip GetClip(string name)
    {
        if (Clips.TryGetValue(name, out AudioClip clip)) return clip;
        clip = Resources.Load<AudioClip>("Sounds/" + name);
        if (!clip) Debug.LogWarning("Sfx: no sound called " + name + " in Assets/Resources/Sounds");
        Clips[name] = clip;
        return clip;
    }

    private static AudioSource GetSource()
    {
        if (_source) return _source;
        var go = new GameObject("Sfx");
        if (Application.isPlaying) Object.DontDestroyOnLoad(go);
        _source = go.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        return _source;
    }
}
