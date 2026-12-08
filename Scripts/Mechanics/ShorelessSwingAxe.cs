// 【机制脚本】ShorelessSwingAxe —— 摆斧
// 全项目最简单的危险物：正弦摆动的斧头，碰到就死。适合当讲解危险物的最小例子。

using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class ShorelessSwingAxe : MonoBehaviour
{
    public ShorelessGame game;
    public float angle = 35f;
    public float period = 3.4f;

    Rigidbody2D body;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    // 用正弦函数把旋转角度在 ±angle 之间来回摆，周期可配（默认 3.4 秒）。
    void FixedUpdate()
    {
        float swing = Mathf.Sin(Time.fixedTime * (2f * Mathf.PI / period));
        body.MoveRotation(swing * angle);
    }

    // 玩家碰到斧头碰撞体 → 直接调用 Game.Respawn()。
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<ShorelessPlayer>())
            game.Respawn();
    }
}

// ============================================================
// 作者：许思齐
// ============================================================
