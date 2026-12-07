using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class ShorelessWaterLever : MonoBehaviour
{
    public ShorelessGame game;
    public ShorelessWater water;
    public Tilemap map;
    public Vector3Int cell;
    public TileBase activeTile;

    const float Reach = 1.65f;
    TileBase restingTile;
    bool pulled;

    void Awake()
    {
        restingTile = map.GetTile(cell);
    }

    void Update()
    {
        if (pulled && !water.Frozen)
        {
            map.SetTile(cell, restingTile);
            pulled = false;
        }
    }

    public bool InReach => Vector2.Distance(game.player.transform.position, transform.position) <= Reach;
    public bool CanPull => !game.Finished && !water.Frozen && InReach;

    public bool TryPull()
    {
        if (!CanPull || !water.Freeze())
            return false;

        pulled = true;
        map.SetTile(cell, activeTile);
        return true;
    }
}
