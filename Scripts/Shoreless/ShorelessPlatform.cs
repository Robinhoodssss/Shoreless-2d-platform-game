using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class ShorelessPlatform : MonoBehaviour
{
    public ShorelessWater water;
    public Transform destination;
    public int waterSurface;
    public bool followWaterToLowTide;
    [SerializeField] bool followWaterWithoutLimits;
    public float speed = 3.5f;
    [SerializeField] ParticleSystem crumbleBurst;

    const float StandLimit = 2f;
    const float WarningTime = .5f;
    const float DropTime = .35f;

    Rigidbody2D body;
    Vector2 origin;
    bool returning;
    float bottomOffset;
    Tilemap crumbleTiles;
    TilemapRenderer crumbleRenderer;
    ShorelessGame game;
    Vector3 restAnchor;
    bool stoodOn;
    float stoodFor;
    Coroutine collapse;

    public Vector2 Velocity { get; private set; }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        origin = body.position;
        if (crumbleBurst)
        {
            crumbleTiles = GetComponentInChildren<Tilemap>();
            crumbleRenderer = crumbleTiles.GetComponent<TilemapRenderer>();
            restAnchor = crumbleTiles.tileAnchor;
            game = FindObjectOfType<ShorelessGame>();
        }
        if (water)
        {
            // The water renderer and the floating collider update in the same physics step.
            body.interpolation = RigidbodyInterpolation2D.None;
            var tiles = GetComponentInChildren<Tilemap>();
            bottomOffset = float.PositiveInfinity;
            foreach (var cell in tiles.cellBounds.allPositionsWithin)
            {
                if (tiles.HasTile(cell))
                    bottomOffset = Mathf.Min(bottomOffset, tiles.CellToWorld(cell).y - origin.y);
            }
        }
    }

    public void ResetToStart()
    {
        returning = false;
        if (crumbleBurst)
        {
            if (collapse != null) StopCoroutine(collapse);
            collapse = null;
            stoodOn = false;
            stoodFor = 0f;
            crumbleTiles.tileAnchor = restAnchor;
            crumbleRenderer.enabled = true;
            body.simulated = true;
        }
        if (water)
        {
            body.position = new Vector2(origin.x, FloatHeight());
        }
        else
        {
            body.position = origin;
        }
        Velocity = Vector2.zero;
    }

    float FloatHeight()
    {
        float waterY = water.SurfaceY(waterSurface);
        float target = waterY - bottomOffset - .12f;
        // The raft rests on stone until the flood reaches its underside.
        if (followWaterWithoutLimits)
            return water.Flooding ? Mathf.Max(origin.y, target) : origin.y;
        float upper = destination ? destination.position.y : origin.y + water.amplitude;
        float lower = followWaterToLowTide ? float.NegativeInfinity : origin.y;
        return Mathf.Clamp(target, lower, upper);
    }

    public void StandOn()
    {
        if (crumbleBurst) stoodOn = true;
    }

    void FixedUpdate()
    {
        if (collapse != null) return;
        if (crumbleBurst)
        {
            stoodFor = stoodOn ? stoodFor + Time.fixedDeltaTime : 0f;
            stoodOn = false;
            if (stoodFor >= StandLimit - .001f)
            {
                collapse = StartCoroutine(Collapse());
                return;
            }

            // Shake the tiles visually while the supporting collider stays steady.
            crumbleTiles.tileAnchor = stoodFor >= StandLimit - WarningTime
                ? restAnchor + (Vector3)Random.insideUnitCircle * .07f
                : restAnchor;
        }

        Vector2 next = body.position;
        if (water)
        {
            next.y = FloatHeight();
        }
        else if (destination)
        {
            Vector2 target = returning ? origin : (Vector2)destination.position;
            next = Vector2.MoveTowards(body.position, target, speed * Time.fixedDeltaTime);
            if (next == target)
                returning = !returning;
        }

        Velocity = (next - body.position) / Time.fixedDeltaTime;
        body.MovePosition(next);
    }

    IEnumerator Collapse()
    {
        Vector3 start = transform.position;
        crumbleTiles.tileAnchor = restAnchor;
        Velocity = Vector2.zero;
        body.simulated = false;
        game.ShakeCamera(.23f);

        var debris = Instantiate(crumbleBurst, crumbleRenderer.bounds.center, crumbleBurst.transform.rotation);
        var particles = debris.main;
        particles.startColor = new Color(.67f, .43f, .24f);
        debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        debris.Play();

        for (float elapsed = 0f; elapsed < DropTime; elapsed += Time.deltaTime)
        {
            transform.position = start + Vector3.down * (elapsed * elapsed * 20f);
            yield return null;
        }

        crumbleRenderer.enabled = false;
    }
}
