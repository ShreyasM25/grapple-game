using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Boost orb (white circle). Hit it with the web and Webb is pulled in to it,
// all his speed is cancelled, and he is launched straight up - much higher than a jump.
// Drop the BoostOrb prefab anywhere in a level; it does not need to sit on the tile grid.
public class BoostOrb : MonoBehaviour
{
    // Every active orb, so the web can check them without needing a physics layer.
    public static readonly List<BoostOrb> All = new List<BoostOrb>();

    [Tooltip("Upward speed Webb is launched with. His normal jump is 20; 32 goes about 2.5x as high.")]
    public float launchSpeed = 32f;
    [Tooltip("How close the web has to pass to the orb's centre to grab it (at scale 1).")]
    [SerializeField] private float grabRadius = 0.6f;
    [Tooltip("Seconds after a launch before this orb can be grabbed again.")]
    [SerializeField] private float cooldown = 0.4f;

    private Vector3 _baseScale;
    private float _readyTime;

    public Vector2 Position => transform.position;
    public bool CanGrab => Time.time >= _readyTime;

    void Awake() => _baseScale = transform.localScale;
    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    // The closest orb the web tip would touch moving from 'from' along 'dir' for 'length'.
    public static BoostOrb FindHit(Vector2 from, Vector2 dir, float length, out float distance)
    {
        BoostOrb best = null;
        distance = float.MaxValue;
        foreach (BoostOrb orb in All)
        {
            if (!orb.CanGrab) continue;
            if (orb.RayHit(from, dir, length, out float d) && d < distance)
            {
                best = orb;
                distance = d;
            }
        }
        return best;
    }

    // Does the line segment pass within the grab radius? 'distance' = how far along it first touches.
    private bool RayHit(Vector2 from, Vector2 dir, float length, out float distance)
    {
        float radius = grabRadius * Mathf.Max(Mathf.Abs(_baseScale.x), Mathf.Abs(_baseScale.y));
        Vector2 toCentre = Position - from;
        float along = Vector2.Dot(toCentre, dir);
        float sideSq = toCentre.sqrMagnitude - along * along;
        distance = 0f;
        if (sideSq > radius * radius) return false;

        float halfChord = Mathf.Sqrt(radius * radius - sideSq);
        float entry = along - halfChord;
        float exit = along + halfChord;
        if (exit < 0f || entry > length) return false;
        distance = Mathf.Max(entry, 0f);
        return true;
    }

    // Called when the orb launches Webb: start the cooldown and give a little pop.
    public void Used()
    {
        _readyTime = Time.time + cooldown;
        StopAllCoroutines();
        StartCoroutine(Pop());
    }

    private IEnumerator Pop()
    {
        const float duration = 0.2f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            transform.localScale = _baseScale * Mathf.Lerp(1.4f, 1f, t / duration);
            yield return null;
        }
        transform.localScale = _baseScale;
    }
}
