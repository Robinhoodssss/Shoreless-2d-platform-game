using UnityEngine;

/// <summary>
/// 挂在 L1b_LighthouseBeam 上（作为 L1_FarLighthouse 的子物体），
/// 将 Sprite 的 Pivot 设为 Left (0, 0.5) 后放在灯塔灯室中心，即可模拟 360° 旋转扫射光束。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ShorelessLighthouseBeam : MonoBehaviour
{
    [Header("灯塔光束完整旋转一圈的秒数")]
    public float sweepPeriod = 7.5f;

    [Header("光束最大水平长度缩放")]
    public float maxScaleX = 1.0f;

    [Header("光束扫到正面时的最高透明度 / 背面暗度")]
    [Range(0f, 1f)] public float maxAlpha = 0.88f;
    [Range(0f, 1f)] public float minAlpha = 0.08f;

    [Header("光束轻微仰俯角（度）")]
    public float tiltDegrees = 2.5f;

    SpriteRenderer sr;
    Vector3 baseScale;
    Color baseColor;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        baseColor = sr.color;
    }

    void Update()
    {
        float phase = Time.time * (2f * Mathf.PI / Mathf.Max(0.5f, sweepPeriod));
        // cos 控制左右伸展方向（+1 朝右，0 正对或背对镜头，-1 朝左）
        float dirX = Mathf.Cos(phase);
        // sin > 0 表示光束扫向镜头正面（更亮），sin < 0 表示扫向背面（变暗）
        float frontFactor = Mathf.Clamp01((Mathf.Sin(phase) + 1f) * 0.5f);

        transform.localScale = new Vector3(dirX * maxScaleX * Mathf.Abs(baseScale.x), baseScale.y, baseScale.z);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * tiltDegrees);

        Color c = baseColor;
        c.a = Mathf.Lerp(minAlpha, maxAlpha, frontFactor * 0.75f + Mathf.Abs(dirX) * 0.25f);
        sr.color = c;
    }
}
