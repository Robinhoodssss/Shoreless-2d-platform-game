using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class ShorelessPlayer : MonoBehaviour
{
    [SerializeField] float speed = 9f;
    [SerializeField] float acceleration = 78f;
    [SerializeField] float deceleration = 100f;
    [SerializeField] float jumpHeight = 4.85f;
    [SerializeField] float minJumpFraction = .4f;
    [SerializeField] float fallMultiplier = 1.45f;
    [SerializeField] float maxFallSpeed = 19f;
    [SerializeField] float coyoteTime = .1f;
    [SerializeField] float jumpBufferTime = .12f;
    [SerializeField] LayerMask ground = 1;
    [SerializeField] AudioSource actionAudio;
    [SerializeField] AudioClip illusionIn;
    [SerializeField] AudioClip illusionOut;
    [SerializeField] AudioClip jumpSound;
    [SerializeField] AudioClip gemPickupSound;
    [SerializeField] AudioClip checkpointSound;
    [SerializeField, Range(0f, 1f)] float actionEffectVolume = .5f;

    ShorelessPlayerAppearance appearance;
    Rigidbody2D body;
    SpriteRenderer art;
    Animator animator;
    Vector3 artScale;
    float gravityScale;
    float launchSpeed;
    float direction;
    float horizontal;
    float jumpBufferUntil;
    float groundedUntil;
    bool jumpHeld;
    bool shortHop;
    bool wasGrounded;

    internal const float FeetOffset = .57f;
    public float FeetY => body.position.y - FeetOffset;
    public bool Grounded { get; private set; }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        art = GetComponentInChildren<SpriteRenderer>();
        animator = art.GetComponent<Animator>();
        appearance = new ShorelessPlayerAppearance(art);
        artScale = art.transform.localScale;
        gravityScale = body.gravityScale;
        launchSpeed = Mathf.Sqrt(2f * -Physics2D.gravity.y * gravityScale * jumpHeight);
    }

    void Update()
    {
        direction = Input.GetAxisRaw("Horizontal");
        if (Input.GetButtonDown("Jump"))
            jumpBufferUntil = Time.time + jumpBufferTime;
        jumpHeld = Input.GetButton("Jump");

        if (direction != 0f) art.flipX = direction < 0f;
        animator.SetFloat("Speed", Mathf.Abs(horizontal));
        animator.SetBool("IsGrounded", Grounded);
        animator.SetFloat("VerticalSpeed", body.velocity.y);
    }

    void FixedUpdate()
    {
        var hit = Physics2D.BoxCast(body.position + Vector2.down * .49f,
            new Vector2(.53f, .08f), 0f, Vector2.down, .12f, ground);
        var platform = hit.collider ? hit.collider.GetComponentInParent<ShorelessPlatform>() : null;
        Vector2 ride = platform ? platform.Velocity : Vector2.zero;
        Grounded = hit.collider && hit.normal.y > .6f && body.velocity.y <= ride.y + .1f;
        if (Grounded)
        {
            groundedUntil = Time.time + coyoteTime;
            shortHop = false;
            if (!wasGrounded)
                art.transform.localScale = Vector3.Scale(artScale, new Vector3(1.19f, .84f, 1f));
        }

        if (!Grounded) ride = Vector2.zero;
        float vertical = Grounded ? ride.y : body.velocity.y;
        if (jumpBufferUntil > Time.time && groundedUntil > Time.time)
        {
            vertical = launchSpeed + Mathf.Max(0f, ride.y);
            PlayActionSound(jumpSound, actionEffectVolume);
            jumpBufferUntil = groundedUntil = 0f;
            shortHop = true;
            Grounded = false;
            art.transform.localScale = Vector3.Scale(artScale, new Vector3(.85f, 1.18f, 1f));
        }

        if (shortHop && !jumpHeld)
        {
            vertical = Mathf.Min(vertical, launchSpeed * Mathf.Sqrt(minJumpFraction));
            shortHop = false;
        }

        if (Grounded && platform) platform.StandOn();
        body.gravityScale = !Grounded && vertical < 0f ? gravityScale * fallMultiplier : gravityScale;
        horizontal = Mathf.MoveTowards(horizontal, direction * speed,
            (direction == 0f ? deceleration : acceleration) * Time.fixedDeltaTime);
        body.velocity = new Vector2(horizontal + ride.x, Mathf.Max(vertical, -maxFallSpeed));
        wasGrounded = Grounded;
    }

    void LateUpdate()
    {
        art.transform.localScale = Vector3.Lerp(art.transform.localScale, artScale, 12f * Time.deltaTime);
        appearance.Refresh();
    }

    public void SetIllusionPalette(bool illusion) => appearance.SetIllusion(illusion);

    public void PlayRealmSwitch(bool inIllusion) => PlayActionSound(inIllusion ? illusionIn : illusionOut);

    void PlayActionSound(AudioClip clip, float volumeScale = 1f)
    {
        if (actionAudio && clip)
            actionAudio.PlayOneShot(clip, volumeScale);
    }

    internal void PlayGemPickupSound() => PlayActionSound(gemPickupSound, actionEffectVolume);

    public void PlayCheckpointFeedback()
    {
        appearance.PlayCheckpointFlash();
        PlayActionSound(checkpointSound, actionEffectVolume);
    }

    void OnDisable() => appearance?.StopFlash();

    void OnDestroy() => appearance?.Dispose();

    public bool CanArriveAt(Vector2 point)
    {
        var capsule = GetComponent<CapsuleCollider2D>();
        // Leave a small margin where shoes meet a platform's top.
        Vector2 size = capsule.size - new Vector2(.04f, .10f);
        return !Physics2D.OverlapCapsule(point + capsule.offset, size, capsule.direction, 0f, ground);
    }

    public void Teleport(Vector2 point, bool preserveMotion = false)
    {
        body.position = point;
        transform.position = new Vector3(point.x, point.y, transform.position.z);
        Grounded = false;
        groundedUntil = 0f;
        if (preserveMotion) return;

        body.velocity = Vector2.zero;
        body.gravityScale = gravityScale;
        horizontal = jumpBufferUntil = groundedUntil = 0f;
        shortHop = wasGrounded = false;
        art.transform.localScale = artScale;
    }
}
