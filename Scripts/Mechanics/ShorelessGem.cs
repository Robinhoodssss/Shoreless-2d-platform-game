// 【机制脚本】ShorelessGem —— 宝石拾取物
// 很短的一份代码 只判断是否被触发 计数和动画都在计数器
// Author:Xu Siqi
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

    // 玩家碰到 把唯一坐标键交给 ShorelessGemCounter，由它负责去重、计数和动画。
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<ShorelessPlayer>())
            counter.Collect(key);
    }

    // 真正消失：从图块上删掉这格，并销毁自己（同一颗宝石在现实/幻觉各有一份，会一起删）。
    internal void Remove()
    {
        tilemap.SetTile(cell, null);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
