using UnityEngine;

/// <summary>
/// SHORELESS 四向（上下左右）无缝景深视差控制器（专为高塔爬升关卡设计）。
/// 开启 infiniteHorizontal + infiniteVertical 后会自动生成 3x3 无缝拼接阵列，
/// 无论相机往上下左右哪个方向移动都不会露出边缘。
/// </summary>
[DefaultExecutionOrder(120)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ShorelessParallax2D : MonoBehaviour
{
    [Header("联动相机（留空则自动使用 Camera.main）")]
    public Transform targetCamera;
    public ShorelessGame game;
    public Transform repeatedDetails;

    [Header("四向视差系数（越远数值越小、移动越慢；前景平台=1.0）")]
    [Range(0f, 1f)] public float parallaxX = 0.2f;
    [Range(0f, 1f)] public float parallaxY = 0.18f;

    [Header("开启上下左右无限无缝拼接")]
    public bool infiniteHorizontal = true;
    public bool infiniteVertical = true;

    [Header("自动飘移（仅用于雾气层，单位：世界单位/秒）")]
    public float autoScrollX = 0f;
    public float autoScrollY = 0f;

    Vector3 camStartPos;
    Vector3 layerStartPos;
    float spriteWidth;
    float spriteHeight;
    float driftX;
    float driftY;

    void Start()
    {
        if (!targetCamera && Camera.main)
            targetCamera = Camera.main.transform;

        var sr = GetComponent<SpriteRenderer>();
        if (sr.sprite)
        {
            spriteWidth = sr.bounds.size.x;
            spriteHeight = sr.bounds.size.y;
        }

        // 生成 3x3 无缝阵列（跳过中心 0,0）
        int minX = infiniteHorizontal ? -1 : 0;
        int maxX = infiniteHorizontal ? 1 : 0;
        int minY = infiniteVertical ? -1 : 0;
        int maxY = infiniteVertical ? 1 : 0;

        for (int ix = minX; ix <= maxX; ix++)
        {
            for (int iy = minY; iy <= maxY; iy++)
            {
                if (ix == 0 && iy == 0) continue;
                SpawnClone(new Vector3(ix * spriteWidth, iy * spriteHeight, 0f));
            }
        }

        camStartPos = transform.position;
        layerStartPos = transform.position;
    }

    void SpawnClone(Vector3 worldOffset)
    {
        var sr = GetComponent<SpriteRenderer>();
        var copy = new GameObject(name + "_Tile");
        copy.transform.SetParent(transform, false);
        copy.transform.localPosition = new Vector3(
            worldOffset.x / Mathf.Max(0.0001f, transform.lossyScale.x),
            worldOffset.y / Mathf.Max(0.0001f, transform.lossyScale.y),
            0f);
        var csr = copy.AddComponent<SpriteRenderer>();
        csr.sprite = sr.sprite;
        csr.color = sr.color;
        csr.sortingLayerID = sr.sortingLayerID;
        csr.sortingOrder = sr.sortingOrder;
        csr.sharedMaterial = sr.sharedMaterial;
        if (repeatedDetails) Instantiate(repeatedDetails.gameObject, copy.transform, false);
    }

    void LateUpdate()
    {
        if (!targetCamera) return;

        driftX += autoScrollX * Time.deltaTime;
        driftY += autoScrollY * Time.deltaTime;

        float realmHeight = game ? game.RealmHeight : 0f;
        Vector3 camDelta = targetCamera.position - Vector3.up * realmHeight - camStartPos;
        float offsetX = camDelta.x * (1f - parallaxX) + driftX;
        float offsetY = camDelta.y * (1f - parallaxY) + driftY;

        if (infiniteHorizontal && spriteWidth > 0.01f)
        {
            float relX = camDelta.x * parallaxX - driftX;
            offsetX += Mathf.Round(relX / spriteWidth) * spriteWidth;
        }

        if (infiniteVertical && spriteHeight > 0.01f)
        {
            float relY = camDelta.y * parallaxY - driftY;
            offsetY += Mathf.Round(relY / spriteHeight) * spriteHeight;
        }

        transform.position = new Vector3(
            layerStartPos.x + offsetX,
            layerStartPos.y + offsetY + realmHeight,
            layerStartPos.z);
    }
}
