// 【机制脚本】ShorelessArrowTrap —— 箭陷阱
// 一个三状态的小机器：冷却 → 蓄力 → 发射。

using UnityEngine;

public sealed class ShorelessArrowTrap : MonoBehaviour
{
    public ShorelessGame game;
    public SpriteRenderer launcher;
    public Sprite ready;
    public Sprite projectile;
    // 参数：射程 12 格、冷却 2.3 秒、首次延迟；
    // 另外还有两个隐藏常量：蓄力 0.55 秒、箭速 13。
    public float range = 12f;
    public float cooldown = 2.3f;
    public float initialDelay;

    const float Windup = .55f;
    const float Speed = 13f;
    Sprite idle;
    Transform arrow;
    ContactFilter2D solid;
    readonly RaycastHit2D[] hits = new RaycastHit2D[1];
    float shotAt;
    float travelled;
    bool charging;

    // 预先造一支隐藏的箭（跟随陷阱位置），设置只和地面、玩家碰撞，
    // 并记住发射器的“待机”和“蓄力”两张图。
    void Awake()
    {
        idle = launcher.sprite;
        solid.SetLayerMask((1 << 0) | (1 << game.player.gameObject.layer));
        solid.useTriggers = false;
        var art = new GameObject("Flying arrow").AddComponent<SpriteRenderer>();
        art.sprite = projectile;
        art.flipX = true;
        art.sortingOrder = launcher.sortingOrder + 1;
        arrow = art.transform;
        arrow.SetParent(transform, false);
        arrow.gameObject.SetActive(false);
        shotAt = Time.time + initialDelay;
    }

    // 状态推进：冷却结束且玩家进入 12 格范围 → 换蓄力图开始蓄力；
    // 蓄力到点 → 复位移置、显示箭、进入飞行；飞行期间每帧调用 AdvanceArrow。
    void FixedUpdate()
    {
        if (arrow.gameObject.activeSelf) AdvanceArrow();
        if (!charging)
        {
            if (Time.time < shotAt || game.Finished) return;
            if (((Vector2)game.player.transform.position - (Vector2)transform.position).sqrMagnitude > 144f) return;
            charging = true;
            launcher.sprite = ready;
            shotAt = Time.time + Windup;
            return;
        }

        if (Time.time < shotAt) return;
        launcher.sprite = idle;
        charging = false;
        shotAt = Time.time + cooldown;
        travelled = 0f;
        arrow.localPosition = new Vector3(.5f, 0f, 0f);
        arrow.gameObject.SetActive(true);
    }

    // 箭飞行：从箭头位置向前做 CircleCast，
    // 命中玩家就判定重生，命中墙或超过射程就让箭消失。
    void AdvanceArrow()
    {
        float distance = Speed * Time.fixedDeltaTime;
        Vector2 direction = transform.right;
        Vector2 tip = (Vector2)arrow.position + direction * (projectile.rect.width / projectile.pixelsPerUnit * .5f);
        int count = Physics2D.CircleCast(tip, .065f, direction, solid, hits, distance);
        if (count > 0)
        {
            if (hits[0].collider.GetComponent<ShorelessPlayer>())
                game.Respawn();
            arrow.gameObject.SetActive(false);
            return;
        }

        arrow.position += (Vector3)direction * distance;
        travelled += distance;
        if (travelled >= range) arrow.gameObject.SetActive(false);
    }
}

// ============================================================
// 作者：许思齐
// ============================================================
