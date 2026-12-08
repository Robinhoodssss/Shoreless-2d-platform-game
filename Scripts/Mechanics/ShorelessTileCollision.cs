// 【机制脚本/支撑】ShorelessTileCollision —— 瓦片碰撞体生成
// 把 Tilemap 里的图块“翻译”成尽量少的碰撞体，既有正确碰撞又省性能。

using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
public sealed class ShorelessTileCollision : MonoBehaviour
{
    // 逐行扫描：遇到连续的一串非空格子，就合并成一条 BoxCollider2D；
    // 这样一层地面只需要几个碰撞体，而不是每格一个。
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

                var body = gameObject.AddComponent<BoxCollider2D>();
                body.offset = new Vector2((start + x) * .5f, y + .5f);
                body.size = new Vector2(x - start, 1f);
            }
        }
    }
}

// ============================================================
// 作者：许思齐
// ============================================================
