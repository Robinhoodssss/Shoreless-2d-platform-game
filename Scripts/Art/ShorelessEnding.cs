using UnityEngine;
using UnityEngine.UI;

public sealed class ShorelessEnding : MonoBehaviour
{
    const float BlackAt = 1.12f;
    const float WhiteStarts = 1.48f;
    const float WhiteAt = 1.84f;
    const float FirstLineAt = 1.96f;
    const float SecondLineAt = 2.62f;
    const float TextFade = .42f;
    internal const float ResultsDelay = SecondLineAt + TextFade + .5f;
    internal const float ResultsFadeDuration = .9f;

    Camera view;
    RenderTexture sceneFrame;
    RenderTexture previousTarget;
    Material warp;
    Canvas canvas;
    RawImage screen;
    RawImage firstLine;
    RawImage secondLine;
    float startedAt;

    internal void Play(Camera camera, Shader warpShader, Texture2D words)
    {
        view = camera;
        previousTarget = view.targetTexture;
        sceneFrame = new RenderTexture(Screen.width, Screen.height, 24) { name = "Tower ending scene" };
        view.targetTexture = sceneFrame;
        warp = new Material(warpShader);

        canvas = new GameObject("Tower ending", typeof(Canvas)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        screen = AddImage(canvas.transform, "Tower image", sceneFrame);
        screen.rectTransform.anchorMax = Vector2.one;
        screen.rectTransform.anchorMin = Vector2.zero;
        screen.rectTransform.offsetMin = screen.rectTransform.offsetMax = Vector2.zero;
        screen.material = warp;
        firstLine = AddImage(canvas.transform, "First question", words);
        secondLine = AddImage(canvas.transform, "Second question", words);
        firstLine.uvRect = new Rect(0f, .5f, 1f, .5f);
        secondLine.uvRect = new Rect(0f, 0f, 1f, .5f);

        startedAt = Time.unscaledTime;
        Show(0f);
    }

    static RawImage AddImage(Transform parent, string label, Texture texture)
    {
        var image = new GameObject(label, typeof(RawImage)).GetComponent<RawImage>();
        image.rectTransform.SetParent(parent, false);
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    void Update() => Show(Time.unscaledTime - startedAt);

    static float Fade(float age, float start, float end) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, age));

    void Show(float age)
    {
        float closing = Mathf.Clamp01((age - ResultsDelay) / ResultsFadeDuration);
        if (age < BlackAt)
        {
            warp.SetFloat("_Warp", Fade(age, 0f, .92f));
            warp.SetFloat("_Dark", Fade(age, .48f, BlackAt));
        }
        else
        {
            if (sceneFrame)
            {
                screen.material = null;
                screen.texture = Texture2D.whiteTexture;
                ReleaseFrame();
            }
            screen.color = Color.Lerp(Color.black, Color.white, Fade(age, WhiteStarts, WhiteAt) * (1f - closing));
            if (closing >= 1f)
            {
                canvas.enabled = false;
                enabled = false;
                return;
            }
        }

        float width = Mathf.Min(Screen.width * .88f, Screen.height * .82f);
        PlaceLine(firstLine, width, .048f, Fade(age, FirstLineAt, FirstLineAt + TextFade) * (1f - closing));
        PlaceLine(secondLine, width, -.043f, Fade(age, SecondLineAt, SecondLineAt + TextFade) * (1f - closing));
    }

    static void PlaceLine(RawImage line, float width, float y, float alpha)
    {
        line.rectTransform.sizeDelta = new Vector2(width, width / 8f);
        line.rectTransform.anchoredPosition = new Vector2(0f, y * Screen.height - (1f - alpha) * 7f);
        line.color = new Color(1f, 1f, 1f, alpha);
    }

    void ReleaseFrame()
    {
        if (view && view.targetTexture == sceneFrame) view.targetTexture = previousTarget;
        if (!sceneFrame) return;
        sceneFrame.Release();
        Destroy(sceneFrame);
        sceneFrame = null;
    }

    void OnDestroy()
    {
        ReleaseFrame();
        if (warp) Destroy(warp);
    }
}
