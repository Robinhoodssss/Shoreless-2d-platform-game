// 【机制脚本】ShorelessPlayer —— 玩家移动与跳跃
// 把键盘输入翻译成“手感”：加速、减速、跳跃高度、滞空缓冲都在这里。
// 注意它不直接改位置，只改刚体速度，靠物理系统去推。

using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class ShorelessPlayer : MonoBehaviour
{
    // 手感参数面板：水平速度、加速度、减速度、跳跃高度、短跳比例、
    // 下落加速倍率、最大下落速度、土狼时间、跳跃缓冲、地面图层。
    // 老师如果问“手感怎么调”，看这一块就够了。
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
    [SerializeField] AudioClip leverPullSound;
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

    // 输入帧：只记录方向、跳跃按下时间、跳跃键是否按住；不改物理。
    // 同时把速度和落地状态喂给 Animator 做动画切换。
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

    // 物理帧，整个人物控制的核心：
    // ① 向下打一个 BoxCast，判断脚下有没有地（同时拿到平台速度，站上去会被带着走）；
    // ② 落地时刷新土狼时间，离开地面时按“缓冲时间”决定能不能起跳；
    // ③ 松开跳跃键就截断上升速度，形成“短跳”；
    // ④ 下落时加大重力，最后把水平+垂直速度写回刚体。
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

    // 视觉帧：把挤压拉伸的缩放插值回正常，并刷新外观（换色/闪光）。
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

    internal void PlayLeverPullSound() => PlayActionSound(leverPullSound, actionEffectVolume);

    public void PlayCheckpointFeedback()
    {
        appearance.PlayCheckpointFlash();
        PlayActionSound(checkpointSound, actionEffectVolume);
    }

    void OnDisable() => appearance?.StopFlash();

    void OnDestroy() => appearance?.Dispose();

    // 切换世界前的落点体检：用胶囊体在目标点做一次重叠检测，
    // 有东西就返回 false，避免切过去卡墙里。
    public bool CanArriveAt(Vector2 point)
    {
        var capsule = GetComponent<CapsuleCollider2D>();

        Vector2 size = capsule.size - new Vector2(.04f, .10f);
        return !Physics2D.OverlapCapsule(point + capsule.offset, size, capsule.direction, 0f, ground);
    }

    // 传送：直接改刚体位置。preserveMotion=true 时保留速度和惯性，
    // 切世界就是用它把玩家“平移”到另一层。
    public void Teleport(Vector2 point, bool preserveMotion = false)
    {
        body.position = point;
        transform.position = new Vector3(point.x, point.y, transform.position.z);
        Grounded = false;
        groundedUntil = 0f;
        if (preserveMotion) return;

        body.velocity = Vector2.zero;
        body.gravityScale = gravityScale;
        horizontal = jumpBufferUntil = 0f;
        shortHop = wasGrounded = false;
        art.transform.localScale = artScale;
    }
}

// ============================================================
// 作者：张家赫、程子漠
// ============================================================
