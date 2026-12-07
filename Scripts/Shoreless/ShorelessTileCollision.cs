using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
public sealed class ShorelessTileCollision : MonoBehaviour
{
    void Awake()
    {
        var map = GetComponent<Tilemap>();
        var bounds = map.cellBounds;
        for (int y = bounds.yMin; y < bounds.yMax; y++)
        {
            int x = bounds.xMin;
            while (x < bounds.xMax)
            {
                if (!map.HasTile(new Vector3Int(x, y, 0)))
                {
                    x++;
                    continue;
                }

                int start = x;
                while (x < bounds.xMax && map.HasTile(new Vector3Int(x, y, 0)))
                    x++;

                // One collider covers each run of adjacent tiles on this row.
                var body = gameObject.AddComponent<BoxCollider2D>();
                body.offset = new Vector2((start + x) * .5f, y + .5f);
                body.size = new Vector2(x - start, 1f);
            }
        }
    }
}
