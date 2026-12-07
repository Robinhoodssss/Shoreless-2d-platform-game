using System.Collections.Generic;
using UnityEngine;

internal sealed class ShorelessPlayerAppearance
{
    const int RingFrames = 8;
    const float RingFps = 16f;
    const string ResourceFolder = "ShorelessAppearance/";
    static readonly Color Blue = new Color(.34f, .76f, 1f);
    static readonly Color Red = new Color(1f, .34f, .32f);

    readonly SpriteRenderer art;
    readonly Color originalColor;
    readonly SpriteRenderer ring;
    readonly Dictionary<string, Sprite> redFrames = new Dictionary<string, Sprite>();
    readonly Sprite[] ringFrames = new Sprite[RingFrames];
    Sprite blueFrame;
    Sprite displayedRed;
    bool illusion;
    float flashStart = float.NegativeInfinity;

    public ShorelessPlayerAppearance(SpriteRenderer art)
    {
        this.art = art;
        originalColor = art.color;
        foreach (var sheet in new[] { "Idle", "Run", "JumpFall" })
            foreach (var frame in Resources.LoadAll<Sprite>(ResourceFolder + "Seeker Red " + sheet))
                redFrames.Add(frame.name, frame);

        var texture = Resources.Load<Texture2D>(ResourceFolder + "Summon Circle");
        int frameWidth = texture.width / RingFrames;
        for (int i = 0; i < RingFrames; i++)
            ringFrames[i] = Sprite.Create(texture, new Rect(i * frameWidth, 0, frameWidth, texture.height),
                new Vector2(.5f, .5f), 13f, 0, SpriteMeshType.FullRect);

        ring = new GameObject("Checkpoint summon circle").AddComponent<SpriteRenderer>();
        ring.transform.SetParent(art.transform.parent, false);
        ring.transform.localPosition = new Vector3(0f, -.43f, 0f);
        ring.sortingLayerID = art.sortingLayerID;
        ring.sortingOrder = art.sortingOrder - 1;
        ring.enabled = false;
    }

    public void SetIllusion(bool active)
    {
        illusion = active;
        Refresh();
    }

    public void PlayCheckpointFlash()
    {
        flashStart = Time.time;
        Refresh();
    }

    public void Refresh()
    {
        // The Animator always supplies the original frame, even in the illusion realm.
        if (art.sprite != displayedRed)
            blueFrame = art.sprite;
        if (illusion && blueFrame && redFrames.TryGetValue(blueFrame.name, out var red))
        {
            displayedRed = red;
            art.sprite = red;
        }
        else
        {
            art.sprite = blueFrame;
            displayedRed = null;
        }

        float time = Time.time - flashStart;
        if (time >= RingFrames / RingFps)
        {
            ring.enabled = false;
            art.color = originalColor;
            return;
        }

        Color tint = illusion ? Red : Blue;
        float strength = 1f - time / (RingFrames / RingFps);
        float pulse = Mathf.Abs(Mathf.Cos(time * 24f));
        art.color = Color.Lerp(originalColor, tint, .65f * strength * pulse);
        ring.sprite = ringFrames[Mathf.FloorToInt(time * RingFps)];
        ring.color = new Color(tint.r, tint.g, tint.b, Mathf.Min(1f, strength * 2f));
        ring.enabled = true;
    }

    public void StopFlash()
    {
        flashStart = float.NegativeInfinity;
        ring.enabled = false;
        art.color = originalColor;
    }

    public void Dispose()
    {
        foreach (var sprite in ringFrames)
            Object.Destroy(sprite);
    }
}
