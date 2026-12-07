using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class ShorelessGem : MonoBehaviour
{
    ShorelessGemCounter counter;
    Vector2Int key;
    Tilemap tilemap;
    Vector3Int cell;

    internal void Initialize(ShorelessGemCounter owner, Vector2Int position, Tilemap map, Vector3Int tile)
    {
        counter = owner;
        key = position;
        tilemap = map;
        cell = tile;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<ShorelessPlayer>())
            counter.Collect(key);
    }

    internal void Remove()
    {
        tilemap.SetTile(cell, null);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}

