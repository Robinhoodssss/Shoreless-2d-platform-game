// 【机制脚本】ShorelessPlatform —— 一个脚本管三种平台
// 看它挂了哪个字段就知道是哪种：挂 water 是浮动木筏，挂 destination 是升降平台，
// 挂 crumbleBurst 是“站久了会塌”的木板。

using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class ShorelessPlatform : MonoBehaviour
{
    // 模式开关：water = 随水位浮动；destination = 两点间往返；
    // crumbleBurst = 可塌陷。三者都不挂就只是块静止平台。
    public ShorelessWater water;
    public Transform destination;
    public int waterSurface;
    public bool followWaterToLowTide;
    [SerializeField] bool followWaterWithoutLimits;
    public float speed = 3.5f;
    [SerializeField] ParticleSystem crumbleBurst;

    const float StandLimit = 2f;
    const float WarningTime = .5f;
    const float DropTime = .35f;

    Rigidbody2D body;
    Vector2 origin;
    bool returning;
    float bottomOffset;
    Tilemap crumbleTiles;
    TilemapRenderer crumbleRenderer;
    ShorelessGame game;
    Vector3 restAnchor;
    bool stoodOn;
    float stoodFor;
    Coroutine collapse;

    public Vector2 Velocity { get; private set; }

    // 初始化：记下出生位置；木筏还要算出“自身底部到原点”的距离，
    // 这样贴水面时才知道该抬多高。
    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        origin = body.position;
        if (crumbleBurst)
        {
            crumbleTiles = GetComponentInChildren<Tilemap>();
            crumbleRenderer = crumbleTiles.GetComponent<TilemapRenderer>();
            restAnchor = crumbleTiles.tileAnchor;
            game = FindObjectOfType<ShorelessGame>();
        }
        if (water)
        {

            body.interpolation = RigidbodyInterpolation2D.None;
            var tiles = GetComponentInChildren<Tilemap>();
            bottomOffset = float.PositiveInfinity;
            foreach (var cell in tiles.cellBounds.allPositionsWithin)
            {
                if (tiles.HasTile(cell))
                    bottomOffset = Mathf.Min(bottomOffset, tiles.CellToWorld(cell).y - origin.y);
            }
        }
    }

    public void ResetToStart()
    {
        returning = false;
        if (crumbleBurst)
        {
            if (collapse != null) StopCoroutine(collapse);
            collapse = null;
            stoodOn = false;
            stoodFor = 0f;
            crumbleTiles.tileAnchor = restAnchor;
            crumbleRenderer.enabled = true;
            body.simulated = true;
        }
        if (water)
        {
            body.position = new Vector2(origin.x, FloatHeight());
        }
        else
        {
            body.position = origin;
        }
        Velocity = Vector2.zero;
    }

    // 木筏高度的核心公式：水面高度 − 底部偏移 − 0.12 的缝隙；
    // 再按“是否跟随低潮 / 是否有上限”做夹取，保证木筏不会钻到石头下面。
    float FloatHeight()
    {
        float waterY = water.SurfaceY(waterSurface);
        float target = waterY - bottomOffset - .12f;

        if (followWaterWithoutLimits)
            return water.Flooding ? Mathf.Max(origin.y, target) : origin.y;
        float upper = destination ? destination.position.y : origin.y + water.amplitude;
        float lower = followWaterToLowTide ? float.NegativeInfinity : origin.y;
        return Mathf.Clamp(target, lower, upper);
    }

    // 玩家站在上面时由 ShorelessPlayer 每帧调用，这里只做一件事：开始计时。
    public void StandOn()
    {
        if (crumbleBurst) stoodOn = true;
    }

    // 每物理帧算出下一位置，并把“这帧移动了多少”存成 Velocity，
    // 玩家正是靠这个速度被平台带着走的；站立时间到 2 秒就启动塌陷。
    void FixedUpdate()
    {
        if (collapse != null) return;
        if (crumbleBurst)
        {
            stoodFor = stoodOn ? stoodFor + Time.fixedDeltaTime : 0f;
            stoodOn = false;
            if (stoodFor >= StandLimit - .001f)
            {
                collapse = StartCoroutine(Collapse());
                return;
            }

            crumbleTiles.tileAnchor = stoodFor >= StandLimit - WarningTime
                ? restAnchor + (Vector3)Random.insideUnitCircle * .07f
                : restAnchor;
        }

        Vector2 next = body.position;
        if (water)
        {
            next.y = FloatHeight();
        }
        else if (destination)
        {
            Vector2 target = returning ? origin : (Vector2)destination.position;
            next = Vector2.MoveTowards(body.position, target, speed * Time.fixedDeltaTime);
            if (next == target)
                returning = !returning;
        }

        Velocity = (next - body.position) / Time.fixedDeltaTime;
        body.MovePosition(next);
    }

    // 塌陷演出：先关掉物理、震屏、喷一次碎屑粒子，
    // 再用“时间平方 × 20”的曲线加速下坠，最后把瓦片渲染关掉。
    IEnumerator Collapse()
    {
        Vector3 start = transform.position;
        crumbleTiles.tileAnchor = restAnchor;
        Velocity = Vector2.zero;
        body.simulated = false;
        game.ShakeCamera(.23f);

        var debris = Instantiate(crumbleBurst, crumbleRenderer.bounds.center, crumbleBurst.transform.rotation);
        var particles = debris.main;
        particles.startColor = new Color(.67f, .43f, .24f);
        debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        debris.Play();

        for (float elapsed = 0f; elapsed < DropTime; elapsed += Time.deltaTime)
        {
            transform.position = start + Vector3.down * (elapsed * elapsed * 20f);
            yield return null;
        }

        crumbleRenderer.enabled = false;
    }
}

// ============================================================
// 作者：张家赫、程子漠
// ============================================================
