// 【机制脚本】ShorelessWaterLever —— 水位拉杆
// 给玩家的一个“暂停键”：在水快淹上来时把水冻住，换取通行时间。

using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class ShorelessWaterLever : MonoBehaviour
{
    public ShorelessGame game;
    public ShorelessWater water;
    public Tilemap map;
    public Vector3Int cell;
    public TileBase activeTile;

    // 交互距离 1.65 格，超过这个距离就不显示提示、也拉不动。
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

    // 能不能拉要同时满足三个条件：距离够近、没通关、水还没被冻结。
    public bool InReach => Vector2.Distance(game.player.transform.position, transform.position) <= Reach;
    public bool CanPull => !game.Finished && !water.Frozen && InReach;

    // 拉杆成功时：冻结水位 + 把瓦片换成“已拉下”的图标；
    // 水位解冻后 Update 会自动把图标换回去，形成可重复使用。
    public bool TryPull()
    {
        if (!CanPull || !water.Freeze())
            return false;

        pulled = true;
        map.SetTile(cell, activeTile);
        game.player.PlayLeverPullSound();
        return true;
    }
}

// ============================================================
// 作者：张家赫、程子漠
// ============================================================
