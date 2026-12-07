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

    void AddGems(Transform room, Vector3 realmOffset)
    {
        foreach (var map in room.GetComponentsInChildren<Tilemap>())
        {
            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                var sprite = map.GetSprite(cell);
                if (!sprite || sprite.name != "gem_blue") continue;

                Vector3 center = map.GetCellCenterWorld(cell);
                // Both versions of the same tower cell represent one collectible.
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

