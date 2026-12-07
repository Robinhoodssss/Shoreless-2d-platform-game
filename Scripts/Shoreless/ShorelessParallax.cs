using UnityEngine;

/// <summary>
/// SHORELESS 动态多层视差控制器：
/// - 支持相机视差（越远 parallaxX 越小、移动越慢）
/// - 支持横向无限无缝拼接（自动左右生成 _Tile 副本）
/// - 支持云层/海雾自动慢速横飘（autoScrollX）
/// - 支持海浪上下起伏与左右涌动（bobAmplitude / bobPeriod / swayAmplitude）
/// </summary>
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ShorelessParallax : MonoBehaviour
{
    [Header("联动相机（留空则自动使用 Camera.main）")]
    public Transform targetCamera;

    [Header("视差系数（0=粘在镜头上，1=跟前景平台同速；越远越小）")]
    [Range(0f, 1f)] public float parallaxX = 0.2f;
    [Range(0f, 1f)] public float parallaxY = 0f;

    [Header("横向无限无缝循环")]
    public bool infiniteHorizontal = true;

    [Header("自动飘移（用于云层/海雾，单位：世界单位/秒）")]
    public float autoScrollX = 0f;

    [Header("海浪起伏动效（仅海浪层填写，其余留 0）")]
    public float bobAmplitudeY = 0f;
    public float swayAmplitudeX = 0f;
    public float bobPeriod = 3.2f;
    public float bobPhaseOffset = 0f;

    Vector3 camStartPos;
    Vector3 layerStartPos;
    float spriteWidth;
    float driftX;

    void Start()
    {
        if (!targetCamera && Camera.main)
            targetCamera = Camera.main.transform;

        var sr = GetComponent<SpriteRenderer>();
        if (sr.sprite)
            spriteWidth = sr.bounds.size.x;

        if (infiniteHorizontal && spriteWidth > 0.01f)
        {
            var camera = targetCamera ? targetCamera.GetComponent<Camera>() : null;
            float halfViewWidth = camera ? camera.orthographicSize * camera.aspect : spriteWidth;
            int tiles = Mathf.Max(1, Mathf.CeilToInt(halfViewWidth / spriteWidth + .05f));
            var beam = GetComponentInChildren<ShorelessLighthouseBeam>();
            for (int i = 1; i <= tiles; i++)
                SpawnClone(beam, -i * spriteWidth, i * spriteWidth);
        }

        layerStartPos = transform.position;
        camStartPos = layerStartPos;
    }

    void SpawnClone(ShorelessLighthouseBeam beam, params float[] offsets)
    {
        var sr = GetComponent<SpriteRenderer>();
        foreach (var off in offsets)
        {
            var copy = new GameObject(name + "_Tile");
            copy.transform.SetParent(transform, false);
            copy.transform.localPosition = new Vector3(
                off / Mathf.Max(0.0001f, transform.lossyScale.x),
                0f,
                0f);
            var csr = copy.AddComponent<SpriteRenderer>();
            csr.sprite = sr.sprite;
            csr.color = sr.color;
            csr.sortingLayerID = sr.sortingLayerID;
            csr.sortingOrder = sr.sortingOrder;
            csr.sharedMaterial = sr.sharedMaterial;
            if (beam) Instantiate(beam.gameObject, copy.transform, false);
        }
    }

    void LateUpdate()
    {
        if (!targetCamera) return;

        driftX += autoScrollX * Time.deltaTime;
        Vector3 camDelta = targetCamera.position - camStartPos;

        float offsetX = camDelta.x * (1f - parallaxX) + driftX;
        float offsetY = camDelta.y * (1f - parallaxY);

        if (bobAmplitudeY > 0.0001f || swayAmplitudeX > 0.0001f)
        {
            float rad = (Time.time * (2f * Mathf.PI / Mathf.Max(0.1f, bobPeriod))) + bobPhaseOffset;
            offsetY += Mathf.Sin(rad) * bobAmplitudeY;
            offsetX += Mathf.Cos(rad) * swayAmplitudeX;
        }

        if (infiniteHorizontal && spriteWidth > 0.01f)
        {
            float relativeX = camDelta.x * parallaxX - driftX;
            float wrap = Mathf.Round(relativeX / spriteWidth) * spriteWidth;
            offsetX += wrap;
        }

        transform.position = new Vector3(
            layerStartPos.x + offsetX,
            layerStartPos.y + offsetY,
            layerStartPos.z);
    }
}
