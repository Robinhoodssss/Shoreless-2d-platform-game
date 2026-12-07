using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(110)]
[RequireComponent(typeof(ParticleSystem))]
public sealed class ShorelessPixelRain : MonoBehaviour
{
    public Camera targetCamera;
    public LayerMask impactLayers = (1 << 0) | (1 << 2);
    [Min(0f)] public float emissionRate = 95f;
    [Min(1f)] public float fallSpeed = 24f;
    public float windAngleDegrees = -14f;
    public int sortingOrder = 100;
    public Color rainColor = new Color(.58f, .78f, .82f, .42f);

    readonly List<ParticleCollisionEvent> contacts = new List<ParticleCollisionEvent>();
    ParticleSystem rain;
    ParticleSystem splashes;
    Material material;
    float emissionBudget;

    void Awake()
    {
        rain = GetComponent<ParticleSystem>();
        material = new Material(Shader.Find("Sprites/Default"));
        Configure(rain, 400, ParticleSystemRenderMode.Stretch, sortingOrder);
        var renderer = rain.GetComponent<ParticleSystemRenderer>();
        renderer.velocityScale = .045f;
        renderer.lengthScale = 1.6f;

        var collision = rain.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision2D;
        collision.quality = ParticleSystemCollisionQuality.High;
        collision.collidesWith = impactLayers;
        collision.enableDynamicColliders = true;
        collision.sendCollisionMessages = true;
        collision.colliderForce = 0f;
        collision.radiusScale = .35f;
        collision.bounce = 0f;
        collision.lifetimeLoss = 1f;

        var splashObject = new GameObject("Shore rain splashes");
        splashObject.transform.SetParent(transform, false);
        splashes = splashObject.AddComponent<ParticleSystem>();
        Configure(splashes, 180, ParticleSystemRenderMode.Billboard, sortingOrder + 1);
        var splashMain = splashes.main;
        splashMain.gravityModifier = .75f;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        var color = splashes.colorOverLifetime;
        color.enabled = true;
        color.color = fade;
    }

    void Configure(ParticleSystem system, int capacity, ParticleSystemRenderMode mode, int order)
    {
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = capacity;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = mode;
        renderer.sortingOrder = order;
        renderer.maxParticleSize = .2f;
    }

    void OnEnable()
    {
        rain.Play();
        splashes.Play();
    }

    void LateUpdate()
    {
        if (!targetCamera) return;

        float halfHeight = targetCamera.orthographicSize;
        float halfWidth = halfHeight * targetCamera.aspect;
        Vector3 center = targetCamera.transform.position;
        Vector2 direction = Quaternion.Euler(0f, 0f, windAngleDegrees) * Vector2.down;
        float margin = Mathf.Abs(direction.x) * (2f * halfHeight + 4f);
        emissionBudget += emissionRate * Time.deltaTime;
        int count = Mathf.FloorToInt(emissionBudget);
        emissionBudget -= count;

        for (int i = 0; i < count; i++)
        {
            float speed = fallSpeed * Random.Range(.85f, 1.15f);
            rain.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(center.x + Random.Range(-halfWidth - margin, halfWidth + margin),
                    center.y + halfHeight + Random.Range(.6f, 2.5f), 0f),
                velocity = direction * speed,
                startLifetime = (2f * halfHeight + 5f) / Mathf.Max(1f, -direction.y * speed),
                startSize = Random.Range(.035f, .06f),
                startColor = rainColor
            }, 1);
        }
    }

    void OnParticleCollision(GameObject target)
    {
        if (!isActiveAndEnabled) return;

        int count = rain.GetCollisionEvents(target, contacts);
        for (int i = 0; i < count && i < 12; i++)
        {
            var contact = contacts[i];
            if (contact.normal.y < .15f) continue;
            Vector2 normal = contact.normal;
            Vector2 tangent = new Vector2(normal.y, -normal.x);
            for (int j = 0; j < 3; j++)
            {
                splashes.Emit(new ParticleSystem.EmitParams
                {
                    position = contact.intersection + contact.normal * .02f,
                    velocity = normal * Random.Range(.9f, 2.1f) + tangent * Random.Range(-1.6f, 1.6f),
                    startLifetime = Random.Range(.12f, .24f),
                    startSize = Random.Range(.025f, .055f),
                    startColor = new Color(.69f, .88f, .95f, .72f)
                }, 1);
            }
        }
    }

    void OnDisable()
    {
        if (rain) rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (splashes) splashes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        emissionBudget = 0f;
    }

    void OnDestroy()
    {
        if (material) Destroy(material);
    }
}
