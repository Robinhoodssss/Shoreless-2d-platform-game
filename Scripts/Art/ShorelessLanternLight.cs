using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 挂在提灯预制体（带有 URP Light 2D 组件）上：
/// 1. 驱动真实 2D 点光源的呼吸闪烁与半径微动（围绕光源照亮周围石柱与雾气）。
/// 2. 联动 ShorelessGame.InIllusion，踩祭坛切换现实/幻觉层时自动从幽青光切为猩红光。
/// （注：需先按教程安装 Universal RP 包后编译本脚本）
/// </summary>
[RequireComponent(typeof(Light2D))]
public sealed class ShorelessLanternLight : MonoBehaviour
{
    [Header("关联游戏管理器（留空则自动查找）")]
    public ShorelessGame game;

    [Header("可选：同步变色的灯芯/光晕 SpriteRenderer")]
    public SpriteRenderer glowSprite;
    public SpriteRenderer lanternSprite;
    public Sprite crimsonSprite;

    Sprite realitySprite;

    [Header("现实层（冷青）与幻觉层（猩红）光源配色")]
    public Color realityColor = new Color(0.45f, 0.92f, 0.90f, 1f);
    public Color illusionColor = new Color(1.00f, 0.22f, 0.28f, 1f);

    [Header("呼吸闪烁参数")]
    public float baseIntensity = 1.65f;
    public float flickerAmplitude = 0.22f;
    public float flickerSpeed = 2.4f;
    public float baseOuterRadius = 5.5f;
    public float radiusPulse = 0.35f;

    Light2D pointLight;
    float seed;

    void Awake()
    {
        pointLight = GetComponent<Light2D>();
        if (lanternSprite) realitySprite = lanternSprite.sprite;
        if (!game) game = FindObjectOfType<ShorelessGame>();
        seed = Random.Range(0f, 100f);
    }

    void Update()
    {
        float t = Time.time * flickerSpeed + seed;
        float noise = (Mathf.PerlinNoise(t, seed) - 0.5f) * 2f;
        float breath = Mathf.Sin(t * 0.7f);

        pointLight.intensity = baseIntensity + (breath * 0.6f + noise * 0.4f) * flickerAmplitude;
        pointLight.pointLightOuterRadius = baseOuterRadius + breath * radiusPulse;

        bool inIllusion = game && game.InIllusion;
        Color targetColor = inIllusion ? illusionColor : realityColor;
        if (lanternSprite && crimsonSprite)
            lanternSprite.sprite = inIllusion ? crimsonSprite : realitySprite;
        pointLight.color = Color.Lerp(pointLight.color, targetColor, Time.deltaTime * 8f);

        if (glowSprite)
        {
            Color gc = pointLight.color;
            gc.a = 0.55f + breath * 0.12f;
            glowSprite.color = gc;
        }
    }
}
