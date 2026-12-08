// 【机制脚本】ShorelessGemCounter —— 宝石计数
// 三件事：扫描地图生成拾取物、双世界去重、把数字画出来。

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public sealed class ShorelessGemCounter : MonoBehaviour
{
    [SerializeField] ShorelessGame game;
    [SerializeField] Text count;

    readonly Dictionary<Vector2Int, List<ShorelessGem>> gems = new();
    const float DigitSpacing = 17f;
    Texture2D glyphs;
    RawImage[] digits;
    RawImage plusOne;
    Coroutine pickupAnimation;
    int collected;
    int displayed;
    public int Collected => collected;

    // 从三个根节点（海岸、现实、幻觉）扫一遍图块，统计宝石，然后准备数字图集与位数。
    void Start()
    {
        AddGems(game.shoreStart.parent, Vector3.zero);
        AddGems(game.reality, Vector3.zero);
        AddGems(game.illusion, game.illusion.position - game.reality.position);
        glyphs = Resources.Load<Texture2D>("ShorelessGemDigits");
        count.enabled = false;
        digits = new RawImage[gems.Count.ToString().Length];
        for (int i = 0; i < digits.Length; i++)
        {
            digits[i] = CreateGlyph("Digit", new Vector2(25f, 43f), 0);
            digits[i].rectTransform.anchoredPosition = new Vector2(13f + DigitSpacing * i, 0f);
        }
        plusOne = CreateGlyph("+1", new Vector2(34f, 40f), 10);
        plusOne.enabled = false;
        DrawCount();
    }

    // 找所有名为 gem_blue 的图块，每格生成一个圆形触发器；
    // 关键：把世界坐标减去“层高差”当作唯一键，
    // 所以现实层和幻觉层同一位置只算同一颗宝石，不会重复计分。
    void AddGems(Transform room, Vector3 realmOffset)
    {
        foreach (var map in room.GetComponentsInChildren<Tilemap>())
        {
            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                var sprite = map.GetSprite(cell);
                if (!sprite || sprite.name != "gem_blue") continue;

                Vector3 center = map.GetCellCenterWorld(cell);

                Vector2Int key = Vector2Int.FloorToInt(center - realmOffset);
                if (!gems.TryGetValue(key, out var copies))
                {
                    copies = new List<ShorelessGem>();
                    gems.Add(key, copies);
                }

                var pickup = new GameObject("Blue gem pickup");
                pickup.layer = LayerMask.NameToLayer("Ignore Raycast");
                pickup.transform.SetParent(map.transform);
                pickup.transform.position = center;
                var trigger = pickup.AddComponent<CircleCollider2D>();
                trigger.radius = .42f;
                trigger.isTrigger = true;
                var gem = pickup.AddComponent<ShorelessGem>();
                gem.Initialize(this, key, map, cell);
                copies.Add(gem);
            }
        }
    }

    // 收到拾取：删掉这颗宝石的所有层副本、总数 +1、播音效，
    // 并只在没有动画在跑时启动一次 +1 动画。
    internal void Collect(Vector2Int key)
    {
        if (!gems.TryGetValue(key, out var copies)) return;

        gems.Remove(key);
        foreach (var copy in copies) copy.Remove();
        collected++;
        game.player.PlayGemPickupSound();
        if (pickupAnimation == null)
            pickupAnimation = StartCoroutine(AnimatePickups());
    }

    RawImage CreateGlyph(string label, Vector2 size, int glyph)
    {
        var image = new GameObject(label, typeof(RawImage)).GetComponent<RawImage>();
        image.rectTransform.SetParent(count.rectTransform, false);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, .5f);
        image.rectTransform.sizeDelta = size;
        image.texture = glyphs;
        image.raycastTarget = false;
        image.uvRect = GlyphRect(glyph);
        return image;
    }

    static Rect GlyphRect(int glyph) => new Rect(glyph / 11f, 0f, 1f / 11f, 1f);

    // 用 11 个字符的图集逐位显示数字，位数不够的位直接隐藏。
    void DrawCount()
    {
        string value = displayed.ToString();
        for (int i = 0; i < digits.Length; i++)
        {
            digits[i].enabled = i < value.Length;
            if (digits[i].enabled)
                digits[i].uvRect = GlyphRect(value[i] - '0');
        }
    }

    static float AnimationStep => Mathf.Min(Time.unscaledDeltaTime, .05f);

    // 计数动画：先弹一个 +1 上浮淡出，再把数字放大一下回落；
    // 多个宝石连拿时会排队一个一个播。
    IEnumerator AnimatePickups()
    {
        while (displayed < collected)
        {
            float x = 13f + DigitSpacing * (displayed.ToString().Length - 1);
            plusOne.enabled = true;
            for (float t = 0f; t < 1f; t += AnimationStep / .34f)
            {
                plusOne.rectTransform.anchoredPosition = new Vector2(x, Mathf.Lerp(32f, 0f, t * t));
                plusOne.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - t) * 8f));
                yield return null;
            }

            plusOne.enabled = false;
            displayed++;
            DrawCount();

            for (float t = 0f; t < 1f; t += AnimationStep / .24f)
            {
                float pulse = t < .3f ? Mathf.SmoothStep(0f, 1f, t / .3f)
                    : Mathf.SmoothStep(1f, 0f, (t - .3f) / .7f);
                count.rectTransform.localScale = Vector3.one * (1f + .3f * pulse);
                yield return null;
            }
            count.rectTransform.localScale = Vector3.one;
        }
        pickupAnimation = null;
    }
}

// ============================================================
// 作者：许思齐、程子漠
// ============================================================
