using UnityEngine;
using UnityEngine.Tilemaps;

// A tile that spawns a spike hazard in its cell. Paint it on any tilemap (it has no solid collision).
// Rotating or flipping the tile in the palette also turns the hazard's hitbox to match.
[CreateAssetMenu(fileName = "SpikeTile", menuName = "Tiles/Spike Tile")]
public class SpikeTile : Tile
{
    public override bool StartUp(Vector3Int position, ITilemap tilemap, GameObject go)
    {
        if (go != null)
        {
            Vector3 up = tilemap.GetTransformMatrix(position).MultiplyVector(Vector3.up);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, up);
        }
        return true;
    }
}
