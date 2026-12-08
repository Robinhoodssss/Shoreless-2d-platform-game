// 【机制脚本】ShorelessWater —— 水位系统
// 整个关卡只有“一个高度值”，水面、填充和死亡判定都读它。
// 潮汐和水漫金山是同一套代码的两种模式。

using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class ShorelessWater : MonoBehaviour
{
    public Transform[] surfaces;
    public SpriteRenderer[] fills;
    // 参数区：最低水位、振幅、周期、洪水上限，以及普通/加速两种上涨速度。
    public float low = -1f;
    public float surfaceOffset = .85f;
    public float amplitude = 2.5f;
    public float period = 10f;
    public float ceiling = 194f;
    public float riseSpeed = 1.25f;
    public float fastSpeed = 2f;

    public float Height { get; private set; }
    public bool Flooding { get; private set; }
    public bool Frozen { get; private set; }
    float resumeAt;
    float phase;
    float currentSpeed;
    const float FillBottom = -32f;

    // 对外查询接口：死亡判定和木筏都靠它拿“现在水面多高”。
    // index 用来区分现实层和幻觉层两个水面。
    public float SurfaceY(int index)
    {
        return surfaces[index].position.y + surfaceOffset;
    }

    public const float FreezeDuration = 3f;

    // 给拉杆用：冻结 3 秒。冻结期间水位一步都不涨，玩家就有时间通过。
    public bool Freeze()
    {
        if (Frozen) return false;
        Frozen = true;
        resumeAt = Time.time + FreezeDuration;
        return true;
    }

    void Awake()
    {
        ResetTo(low, false, false);
    }

    // 两种模式的切换点：
    // 未洪水时用余弦曲线在最低和最高之间来回，形成潮汐；
    // 洪水时按速度一直上涨，碰到天花板就停住。最后统一调用 DrawWater 刷新画面。
    void FixedUpdate()
    {
        if (Frozen && Time.time < resumeAt) return;
        Frozen = false;

        float dt = Time.fixedDeltaTime;
        if (!Flooding)
        {
            phase += dt;

            float wave = (1f - Mathf.Cos(phase * 2f * Mathf.PI / period)) * .5f;
            Height = low + amplitude * wave;
        }
        else
        {
            Height += currentSpeed * dt;
        }

        Height = Mathf.Min(Height, ceiling);
        DrawWater();
    }

    // 加速洪水：把速度换成快的，但高度不接受“瞬间跳一下”，
    // 只保证不低于传入的最低值，避免玩家被瞬移的水淹死。
    public void SpeedUp(float minimum)
    {
        Flooding = true;
        currentSpeed = fastSpeed;
        if (!Frozen) Height = Mathf.Max(Height, minimum);
    }

    // 检查点/重生用：一次性把水位、是否洪水、用哪档速度全部设回去。
    public void ResetTo(float height, bool flood, bool fast)
    {
        Frozen = false;
        phase = 0f;
        Height = height;
        Flooding = flood;
        currentSpeed = fast ? fastSpeed : riseSpeed;
        DrawWater();
    }

    // 把高度值同步到画面：挪动水面节点、改填充 Sprite 的高度（纯表现，不影响判定）。
    void DrawWater()
    {
        foreach (var surface in surfaces)
            surface.localPosition = new Vector3(0f, Height, 0f);

        foreach (var fill in fills)
        {
            float top = Height + surfaceOffset - .10f;
            float depth = Mathf.Max(.05f, top - FillBottom);
            fill.size = new Vector2(fill.size.x, depth);
            var position = fill.transform.localPosition;
            position.y = top - depth * .5f;
            fill.transform.localPosition = position;
        }
    }
}

// ============================================================
// 作者：张家赫、程子漠
// ============================================================
