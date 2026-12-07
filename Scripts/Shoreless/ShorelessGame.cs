using System.Collections;
using UnityEngine;

public sealed class ShorelessGame : MonoBehaviour
{
    public ShorelessPlayer player;
    public Camera view;
    public Transform shoreStart;
    public Transform towerStart;
    public Transform reality;
    public Transform illusion;
    public float[] stageEntries;
    public ShorelessWater shoreWater;
    public ShorelessWater towerWater;
    [SerializeField] ParticleSystem deathBurst;
    [SerializeField] GameObject shoreParallaxBg;
    [SerializeField] GameObject shorePixelRain;
    [SerializeField] GameObject towerParallaxBg;
    [SerializeField] float towerViewSize = 8.5f;
    [SerializeField] float towerTop = 200f;
    [SerializeField] Shader endingWarp;
    [SerializeField] Texture2D endingWords;

    const float TowerWidth = 44f;
    const float TowerCameraPlayerOffset = .14f;
    const float TowerBottom = -3f;
    const float ShakeDuration = .15f;
    const float RespawnDelay = 1f;
    const float FloodWaterGap = 5f;
    const int EntranceDialogue = 4;
    const int FloodDialogue = 5;

    public bool InTower { get; private set; }
    public bool InIllusion { get; private set; }
    public bool Finished { get; private set; }
    public int Stage { get; private set; }

    Vector2 checkpoint;
    int checkpointStage;
    bool checkpointFlood;
    bool checkpointFast;
    bool startedFastFlood;
    ShorelessWaterLever[] levers;
    ShorelessWaterLever nearbyLever;
    Texture2D dialogueFrames;
    Texture2D checkpointDialogueFrames;
    float leverDialogueStart;
    float dialogueStart;
    float dialogueEnd;
    int dialogueColumn;
    bool entranceDialogueShown;
    int checkpointDeaths;
    Rigidbody2D playerBody;
    SpriteRenderer playerArt;
    bool respawning;
    float shakeStarted = float.NegativeInfinity;
    float shakeAmount;
    public float RealmHeight => InIllusion ? illusion.position.y - reality.position.y : 0f;

    void Start()
    {
        levers = FindObjectsOfType<ShorelessWaterLever>();
        dialogueFrames = Resources.Load<Texture2D>("ShorelessDialogue");
        checkpointDialogueFrames = Resources.Load<Texture2D>("ShorelessCheckpointDialogue");
        ShowDialogue(0, 2f);
        playerBody = player.GetComponent<Rigidbody2D>();
        playerArt = player.GetComponentInChildren<SpriteRenderer>();
        checkpoint = shoreStart.position;
        player.Teleport(checkpoint);
    }

    void Update()
    {
        if (respawning) return;
        if (Input.GetKeyDown(KeyCode.F)) TrySwitchRealm();

        ShorelessWaterLever closest = null;
        float bestDistance = float.PositiveInfinity;
        foreach (var lever in levers)
        {
            if (lever.water != (InTower ? towerWater : shoreWater) || !lever.InReach) continue;
            float distance = (lever.transform.position - player.transform.position).sqrMagnitude;
            if (distance >= bestDistance) continue;
            closest = lever;
            bestDistance = distance;
        }

        if (nearbyLever != closest)
        {
            nearbyLever = closest;
            leverDialogueStart = Time.time;
        }

        if (closest && Input.GetKeyDown(KeyCode.E))
            closest.TryPull();
    }

    void ShowDialogue(int column, float readSeconds)
    {
        dialogueColumn = column;
        dialogueStart = Time.time;
        dialogueEnd = dialogueStart + .5f + readSeconds;
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || respawning || Finished) return;

        float now = Time.time;
        bool showCheckpoint = dialogueColumn >= EntranceDialogue && now < dialogueEnd;
        bool showLever = !showCheckpoint && nearbyLever && nearbyLever.CanPull;
        if (!showLever && now >= dialogueEnd) return;

        Texture2D frames = showCheckpoint ? checkpointDialogueFrames : dialogueFrames;
        if (!frames) return;

        int column = showLever ? 1 : dialogueColumn;
        float start = showLever ? leverDialogueStart : dialogueStart;
        int frame = Mathf.Clamp(Mathf.FloorToInt((now - start) * 30f + .0001f), 0, 15);

        Vector3 anchor = view.WorldToScreenPoint(new Vector3(player.transform.position.x, player.FeetY + 1.8f));
        float scale = Screen.height / 1080f;
        float halfInkWidth = (column == 1 || column == 2 ? 97f : 165f) * scale;
        float x = Mathf.Clamp(anchor.x, halfInkWidth + 4f, Screen.width - halfInkWidth - 4f);
        float top = Mathf.Clamp(Screen.height - anchor.y - 100f * scale, 4f, Screen.height - 112f * scale);
        Rect box = new Rect(x - 180f * scale, top, 360f * scale, 112f * scale);
        float columnWidth = showCheckpoint ? .5f : .25f;
        int atlasColumn = showCheckpoint ? column - EntranceDialogue : column;
        Rect uv = new Rect(atlasColumn * columnWidth, (15 - frame) / 16f, columnWidth, 1f / 16f);
        GUI.DrawTextureWithTexCoords(box, frames, uv);
    }

    public bool TrySwitchRealm()
    {
        if (!InTower || Finished || respawning) return false;
        float offset = illusion.position.y - reality.position.y;
        if (InIllusion) offset = -offset;
        Vector2 target = (Vector2)player.transform.position + Vector2.up * offset;
        if (!player.CanArriveAt(target)) return false;

        InIllusion = !InIllusion;
        player.Teleport(target, preserveMotion: true);
        player.SetIllusionPalette(InIllusion);
        player.PlayRealmSwitch(InIllusion);
        return true;
    }

    void LateUpdate()
    {
        float strength = Mathf.Clamp01(1f - (Time.time - shakeStarted) / ShakeDuration);
        Vector2 shake = strength > 0f ? Random.insideUnitCircle * (shakeAmount * strength) : Vector2.zero;

        if (!InTower)
        {
            if (player.FeetY <= shoreWater.SurfaceY(0)) Respawn();
            view.orthographicSize = 8.5f;
            float halfWidth = view.orthographicSize * view.aspect;
            float right = 116f - halfWidth;
            float x = Mathf.Clamp(player.transform.position.x, halfWidth, Mathf.Max(halfWidth, right));
            view.transform.position = new Vector3(x + shake.x, 6f + shake.y, -10f);
            return;
        }

        float feet = player.FeetY - RealmHeight;
        int waterSurface = InIllusion ? 1 : 0;
        if (!Finished && !respawning && player.FeetY <= towerWater.SurfaceY(waterSurface))
            Respawn();

        if (!respawning && player.Grounded && Stage + 1 < stageEntries.Length && feet >= stageEntries[Stage + 1])
            Stage++;

        float size = TowerCameraSize;
        float halfViewWidth = size * view.aspect;
        float left = reality.position.x;
        float baseY = reality.position.y + RealmHeight;
        // Keep the player slightly right of center as the camera follows the right shaft.
        float followX = player.transform.position.x - halfViewWidth * TowerCameraPlayerOffset;
        float towerX = Mathf.Max(left + halfViewWidth, followX + shake.x);
        float towerY = Mathf.Clamp(player.transform.position.y + size * .45f + shake.y,
            baseY + TowerBottom + size, baseY + towerTop - size);
        view.orthographicSize = size;
        view.transform.position = new Vector3(towerX, towerY, -10f);
    }

    float TowerCameraSize => Mathf.Min(towerViewSize, TowerWidth / (2f * view.aspect));

    public void Touch(ShorelessTrigger.Action action, Vector2 point, int section)
    {
        if (respawning) return;
        if (action == ShorelessTrigger.Action.CoastCheckpoint)
        {
            if (!InTower && !Finished)
            {
                Vector2 spawn = point + Vector2.up * .61f;
                if ((checkpoint - spawn).sqrMagnitude > .0001f)
                {
                    checkpoint = spawn;
                    player.PlayCheckpointFeedback();
                }
            }

            return;
        }

        if (action != ShorelessTrigger.Action.Gate && (!InTower || Finished || section < Stage)) return;
        switch (action)
        {
            case ShorelessTrigger.Action.Gate:
                if (InTower) return;
                InTower = true;
                if (shoreParallaxBg) shoreParallaxBg.SetActive(false);
                if (shorePixelRain) shorePixelRain.SetActive(false);
                if (towerParallaxBg) towerParallaxBg.SetActive(true);
                Stage = 0;
                checkpoint = towerStart.position;
                towerWater.ResetTo(towerWater.low, false, false);
                player.Teleport(checkpoint);
                ShowDialogue(2, 2f);
                break;

            case ShorelessTrigger.Action.Flood:
                if (towerWater.Flooding) break;
                Stage = Mathf.Max(Stage, 1);
                SaveCheckpoint(point, true, false, startFlood: true);
                ShowDialogue(FloodDialogue, 2f);
                break;

            case ShorelessTrigger.Action.FasterFlood:
                Stage = Mathf.Max(Stage, 2);
                if (towerWater.Flooding && !startedFastFlood)
                {
                    // The upper checkpoint changes the speed without moving the waterline.
                    towerWater.SpeedUp(towerWater.Height);
                    startedFastFlood = true;
                }
                SaveCheckpoint(point, towerWater.Flooding, startedFastFlood);
                break;

            case ShorelessTrigger.Action.Checkpoint:
            case ShorelessTrigger.Action.EntranceCheckpoint:
                SaveCheckpoint(point, towerWater.Flooding, startedFastFlood);
                if (action == ShorelessTrigger.Action.EntranceCheckpoint && !entranceDialogueShown)
                {
                    entranceDialogueShown = true;
                    ShowDialogue(EntranceDialogue, 3f);
                }
                break;

            case ShorelessTrigger.Action.Finish:
                Finished = true;
                player.enabled = false;
                playerBody.simulated = false;
                gameObject.AddComponent<ShorelessEnding>().Play(view, endingWarp, endingWords);
                Debug.Log("SHORELESS tower completed");
                break;
        }
    }

    System.Collections.Generic.IEnumerable<ShorelessPlatform> GetComponentsInTower()
    {
        foreach (var tower in new[] { reality, illusion })
            foreach (var lift in tower.GetComponentsInChildren<ShorelessPlatform>())
                yield return lift;
    }

    void SaveCheckpoint(Vector2 point, bool flood, bool fast, bool startFlood = false)
    {
        // Store the same checkpoint height in either version of the map.
        Vector2 spawn = point + Vector2.up * (.61f - RealmHeight);
        if ((checkpoint - spawn).sqrMagnitude > .0001f || checkpointStage != Stage)
            checkpointDeaths = 0;
        checkpoint = spawn;
        checkpointStage = Stage;
        checkpointFlood = flood;
        checkpointFast = fast;
        if (startFlood)
        {
            float surfaceBase = towerWater.SurfaceY(0) - towerWater.Height;
            float spawnFeet = checkpoint.y - ShorelessPlayer.FeetOffset;
            towerWater.ResetTo(spawnFeet - surfaceBase - FloodWaterGap, true, fast);
        }

        player.PlayCheckpointFeedback();
    }

    public void ShakeCamera(float amount)
    {
        shakeStarted = Time.time;
        shakeAmount = amount;
    }

    public void Respawn()
    {
        if (Finished || respawning) return;
        respawning = true;
        nearbyLever = null;
        dialogueEnd = 0f;
        if (InTower) checkpointDeaths++;
        ShakeCamera(.35f);
        player.enabled = false;
        playerBody.simulated = false;
        StartCoroutine(PlayDeathAndRespawn());
    }

    IEnumerator PlayDeathAndRespawn()
    {
        yield return new WaitForSeconds(ShakeDuration);
        playerArt.enabled = false;
        if (deathBurst)
            Instantiate(deathBurst, player.transform.position, deathBurst.transform.rotation);

        yield return new WaitForSeconds(RespawnDelay - ShakeDuration);
        RestoreCheckpoint();
        playerBody.simulated = true;
        playerArt.enabled = true;
        player.enabled = true;
        respawning = false;
        if (InTower && checkpointDeaths == 3)
            ShowDialogue(3, 3f);
    }

    void RestoreCheckpoint()
    {
        player.Teleport(checkpoint + Vector2.up * RealmHeight);
        if (!InTower)
        {
            if (shoreWater.Frozen) shoreWater.ResetTo(shoreWater.low, false, false);
            return;
        }

        Stage = checkpointStage;
        startedFastFlood = checkpointFast;
        float restoreWater = towerWater.low;
        if (checkpointFlood)
        {
            float surfaceBase = towerWater.SurfaceY(InIllusion ? 1 : 0) - towerWater.Height;
            restoreWater = player.FeetY - surfaceBase - FloodWaterGap;
        }
        towerWater.ResetTo(restoreWater, checkpointFlood, checkpointFast);
        foreach (var lift in GetComponentsInTower())
            lift.ResetToStart();
    }
}
