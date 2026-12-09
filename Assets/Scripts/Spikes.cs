using UnityEngine;

// Hazard placed on every painted SpikeTile (via the SpikeHazard prefab).
// Builds its own triangular trigger so the prefab stays simple; touching it kills the player.
public class Spikes : MonoBehaviour
{
    [Tooltip("Hitbox width as a fraction of one tile. Smaller = more forgiving.")]
    [SerializeField] private float hitboxWidth = 0.8f;
    [Tooltip("Hitbox height as a fraction of one tile, measured from the spike's base.")]
    [SerializeField] private float hitboxHeight = 0.8f;

    // Stops several spikes touched in the same frame from each reloading the level.
    private static int _lastKillFrame = -1;

    void Awake()
    {
        PolygonCollider2D col = GetComponent<PolygonCollider2D>();
        if (col == null) col = gameObject.AddComponent<PolygonCollider2D>();
        col.isTrigger = true;

        // Triangle pointing "up" in local space; SpikeTile rotates this object to match the tile.
        float halfWidth = hitboxWidth * 0.5f;
        col.pathCount = 1;
        col.SetPath(0, new Vector2[]
        {
            new Vector2(-halfWidth, -0.5f),
            new Vector2(halfWidth, -0.5f),
            new Vector2(0f, -0.5f + hitboxHeight),
        });
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;
        if (_lastKillFrame == Time.frameCount) return;
        _lastKillFrame = Time.frameCount;

        Sfx.Play(Sfx.Death);
        GameObject levelManager = GameObject.Find("LevelManager");
        if (levelManager != null) levelManager.GetComponent<LevelManager>().ReloadLevel();
    }
}
