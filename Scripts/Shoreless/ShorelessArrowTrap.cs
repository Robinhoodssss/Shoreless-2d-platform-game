using UnityEngine;

public sealed class ShorelessArrowTrap : MonoBehaviour
{
    public ShorelessGame game;
    public SpriteRenderer launcher;
    public Sprite ready;
    public Sprite projectile;
    public float range = 12f;
    public float cooldown = 2.3f;
    public float initialDelay;

    const float Windup = .55f;
    const float Speed = 13f;
    Sprite idle;
    Transform arrow;
    ContactFilter2D solid;
    readonly RaycastHit2D[] hits = new RaycastHit2D[1];
    float shotAt;
    float travelled;
    bool charging;

    void Awake()
    {
        idle = launcher.sprite;
        solid.SetLayerMask((1 << 0) | (1 << game.player.gameObject.layer));
        solid.useTriggers = false;
        var art = new GameObject("Flying arrow").AddComponent<SpriteRenderer>();
        art.sprite = projectile;
        art.flipX = true; // The supplied arrow sprite points left.
        art.sortingOrder = launcher.sortingOrder + 1;
        arrow = art.transform;
        arrow.SetParent(transform, false);
        arrow.gameObject.SetActive(false);
        shotAt = Time.time + initialDelay;
    }

    void FixedUpdate()
    {
        if (arrow.gameObject.activeSelf) AdvanceArrow();
        if (!charging)
        {
            if (Time.time < shotAt || game.Finished) return;
            if (((Vector2)game.player.transform.position - (Vector2)transform.position).sqrMagnitude > 144f) return;
            charging = true;
            launcher.sprite = ready;
            shotAt = Time.time + Windup;
            return;
        }

        if (Time.time < shotAt) return;
        launcher.sprite = idle;
        charging = false;
        shotAt = Time.time + cooldown;
        travelled = 0f;
        arrow.localPosition = new Vector3(.5f, 0f, 0f);
        arrow.gameObject.SetActive(true);
    }

    void AdvanceArrow()
    {
        float distance = Speed * Time.fixedDeltaTime;
        Vector2 direction = transform.right;
        Vector2 tip = (Vector2)arrow.position + direction * (projectile.rect.width / projectile.pixelsPerUnit * .5f);
        int count = Physics2D.CircleCast(tip, .065f, direction, solid, hits, distance);
        if (count > 0)
        {
            if (hits[0].collider.GetComponent<ShorelessPlayer>())
                game.Respawn();
            arrow.gameObject.SetActive(false);
            return;
        }

        arrow.position += (Vector3)direction * distance;
        travelled += distance;
        if (travelled >= range) arrow.gameObject.SetActive(false);
    }
}
