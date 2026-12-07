using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class ShorelessWater : MonoBehaviour
{
    public Transform[] surfaces;
    public SpriteRenderer[] fills;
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
    float intro;
    float introStart;
    float currentSpeed;
    const float IntroSeconds = 1.4f;
    const float FillBottom = -32f;

    public float SurfaceY(int index)
    {
        return surfaces[index].position.y + surfaceOffset;
    }

    public const float FreezeDuration = 3f;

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

    void FixedUpdate()
    {
        if (Frozen && Time.time < resumeAt) return;
        Frozen = false;

        float dt = Time.fixedDeltaTime;
        if (!Flooding)
        {
            phase += dt;
            // Cosine starts at low water, reaches high water, then returns.
            float wave = (1f - Mathf.Cos(phase * 2f * Mathf.PI / period)) * .5f;
            Height = low + amplitude * wave;
        }
        else if (intro < IntroSeconds)
        {
            intro += dt;
            Height = Mathf.SmoothStep(introStart, introStart + 1.5f, intro / IntroSeconds);
        }
        else
        {
            Height += currentSpeed * dt;
        }

        Height = Mathf.Min(Height, ceiling);
        DrawWater();
    }

    public void BeginRise(float minimum)
    {
        if (Flooding) return;
        Flooding = true;
        intro = 0f;
        introStart = Mathf.Max(Height, minimum);
        currentSpeed = riseSpeed;
    }

    public void SpeedUp(float minimum)
    {
        BeginRise(minimum);
        currentSpeed = fastSpeed;
        intro = IntroSeconds;
        if (!Frozen) Height = Mathf.Max(Height, minimum);
    }

    public void ResetTo(float height, bool flood, bool fast)
    {
        Frozen = false;
        phase = 0f;
        intro = IntroSeconds;
        Height = height;
        Flooding = flood;
        currentSpeed = fast ? fastSpeed : riseSpeed;
        DrawWater();
    }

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
