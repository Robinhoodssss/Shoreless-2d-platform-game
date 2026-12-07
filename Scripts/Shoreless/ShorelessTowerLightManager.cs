using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(110)]
public sealed class ShorelessTowerLightManager : MonoBehaviour
{
    public ShorelessGame game;
    public Light2D globalLight;
    public UniversalRenderPipelineAsset towerPipeline;
    public RenderPipelineGlobalSettings towerGlobalSettings;
    public Light2D playerLight;
    public SpriteRenderer playerArt;
    public Material towerPlayerMaterial;
    public GameObject coastFixtures;
    public Color coastAmbient = new Color(.86f, .93f, 1f);
    [Range(0f, 1f)] public float coastIntensity = .61f;
    public Color realityAmbient = new Color(.28f, .52f, .58f);
    public Color illusionAmbient = new Color(.62f, .14f, .18f);
    [Range(0f, 1f)] public float realityIntensity = .14f;
    [Range(0f, 1f)] public float illusionIntensity = .16f;
    public float transitionSpeed = 6f;

    bool inTower;
    RenderPipelineAsset previousPipeline;
    bool registeredSettings;

    void Start()
    {
        previousPipeline = QualitySettings.renderPipeline;
        if (towerPipeline)
        {
            if (towerGlobalSettings && !GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>())
            {
                GraphicsSettings.RegisterRenderPipelineSettings<UniversalRenderPipeline>(towerGlobalSettings);
                registeredSettings = true;
            }
            QualitySettings.renderPipeline = towerPipeline;
        }

        globalLight.color = coastAmbient;
        globalLight.intensity = coastIntensity;
        globalLight.enabled = true;
        if (playerArt && towerPlayerMaterial) playerArt.sharedMaterial = towerPlayerMaterial;
        if (playerLight)
        {
            playerLight.color = coastAmbient;
            playerLight.intensity = .38f;
            playerLight.enabled = true;
        }
    }

    void LateUpdate()
    {
        if (!game || !game.InTower) return;

        bool illusion = game.InIllusion;
        Color ambient = illusion ? illusionAmbient : realityAmbient;
        float intensity = illusion ? illusionIntensity : realityIntensity;
        Color personalColor = illusion ? new Color(1f, .68f, .71f) : new Color(.78f, .93f, .93f);
        if (!inTower)
        {
            inTower = true;
            if (coastFixtures) coastFixtures.SetActive(false);
            globalLight.color = ambient;
            globalLight.intensity = intensity;
            if (playerLight)
            {
                playerLight.intensity = 1.1f;
                playerLight.color = personalColor;
            }
            return;
        }

        float amount = 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);
        globalLight.color = Color.Lerp(globalLight.color, ambient, amount);
        globalLight.intensity = Mathf.Lerp(globalLight.intensity, intensity, amount);
        if (playerLight) playerLight.color = Color.Lerp(playerLight.color, personalColor, amount);
    }

    void OnDestroy()
    {
        if (towerPipeline && QualitySettings.renderPipeline == towerPipeline)
            QualitySettings.renderPipeline = previousPipeline;
        if (registeredSettings && GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>() == towerGlobalSettings)
            GraphicsSettings.UnregisterRenderPipelineSettings<UniversalRenderPipeline>();
    }
}
