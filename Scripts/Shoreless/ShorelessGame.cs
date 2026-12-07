using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    static readonly string[] EntranceLines =
    {
        "Ah... something's in my head.",
        "Press F to switch between Reality and Illusion."
    };
    static readonly string[] FloodLines =
    {
        "I think I triggered something.",
        "The water is starting to rise.",
        "Maybe I should switch between the two worlds more often."
    };
    static readonly string[] RaftLines = { "Maybe I need to use that piece of wood." };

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
    int savedDialogue;
    bool retryDialoguePending;
    bool raftDialogueShown;
    string[] dialogueLines;
    float secondsPerLine;
    float finishStarted;
    ShorelessGemCounter gemCounter;
    GUIStyle dialogueStyle;
    GUIStyle endingStyle;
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
        gemCounter = FindObjectOfType<ShorelessGemCounter>();
        checkpointDialogueFrames = Resources.Load<Texture2D>("ShorelessCheckpointDialogue");
        ShowCheckpointDialogue(savedDialogue);
        playerBody = player.GetComponent<Rigidbody2D>();
        playerArt = player.GetComponentInChildren<SpriteRenderer>();
        checkpoint = shoreStart.position;
        player.Teleport(checkpoint);
    }

    void Update()
    {
        if (respawning || Finished) return;
        if (retryDialoguePending && Time.time >= dialogueEnd)
        {
            retryDialoguePending = false;
            ShowDialogue(3, 3f);
        }
        if (Input.GetKeyDown(KeyCode.F)) TrySwitchRealm();

        ShorelessWaterLever closest = null;
        float bestDistance = float.PositiveInfinity;
        foreach (var lever in levers)
        {
            if (!lever.isActiveAndEnabled || lever.water != (InTower ? towerWater : shoreWater) || !lever.InReach) continue;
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
        dialogueLines = null;
        dialogueColumn = column;
        dialogueStart = Time.time;
        dialogueEnd = dialogueStart + .5f + readSeconds;
    }

    void ShowDialogue(string[] lines, float readSeconds, int column = -1)
    {
        dialogueColumn = column;
        dialogueLines = lines;
        secondsPerLine = readSeconds;
        dialogueStart = Time.time;
        dialogueEnd = dialogueStart + lines.Length * readSeconds;
    }

    void ShowCheckpointDialogue(int column)
    {
        switch (column)
        {
            case 0: ShowDialogue(0, 2f); break;
            case EntranceDialogue: ShowDialogue(EntranceLines, 3f, column); break;
            case FloodDialogue: ShowDialogue(FloodLines, 2.7f, column); break;
        }
    }

    void OnGUI()
    {
        if (Finished)
        {
            DrawEnding();
            return;
        }
        if (Event.current.type != EventType.Repaint || respawning) return;

        float now = Time.time;
        if (dialogueLines != null && now < dialogueEnd)
        {
            int line = Mathf.Clamp((int)((now - dialogueStart) / secondsPerLine), 0, dialogueLines.Length - 1);
            bool hasAnimatedFrame = (dialogueColumn == EntranceDialogue && line == 0)
                || (dialogueColumn == FloodDialogue && line == 1);
            if (hasAnimatedFrame && checkpointDialogueFrames)
                DrawDialogueFrame(checkpointDialogueFrames, dialogueColumn - EntranceDialogue, 2,
                    now - dialogueStart - line * secondsPerLine, false);
            else
                DrawDialogueLine(dialogueLines[line]);
            return;
        }

        bool showLever = nearbyLever && nearbyLever.CanPull;
        if (!showLever && now >= dialogueEnd) return;

        if (!dialogueFrames) return;
        int column = showLever ? 1 : dialogueColumn;
        float start = showLever ? leverDialogueStart : dialogueStart;
        DrawDialogueFrame(dialogueFrames, column, 4, now - start, column == 1 || column == 2);
    }

    void DrawDialogueFrame(Texture2D frames, int column, int columns, float elapsed, bool compact)
    {
        int frame = Mathf.Clamp(Mathf.FloorToInt(elapsed * 30f + .0001f), 0, 15);
        Vector3 anchor = view.WorldToScreenPoint(new Vector3(player.transform.position.x, player.FeetY + 1.8f));
        float scale = Screen.height / 1080f;
        float halfInkWidth = (compact ? 97f : 165f) * scale;
        float x = Mathf.Clamp(anchor.x, halfInkWidth + 4f, Screen.width - halfInkWidth - 4f);
        float top = Mathf.Clamp(Screen.height - anchor.y - 100f * scale, 4f, Screen.height - 112f * scale);
        Rect box = new Rect(x - 180f * scale, top, 360f * scale, 112f * scale);
        float columnWidth = 1f / columns;
        Rect uv = new Rect(column * columnWidth, (15 - frame) / 16f, columnWidth, 1f / 16f);
        GUI.DrawTextureWithTexCoords(box, frames, uv);
    }

    void DrawDialogueLine(string line)
    {
        dialogueStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        dialogueStyle.fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height * .024f));
        dialogueStyle.normal.textColor = new Color(.9f, .96f, .94f);
        float padding = Mathf.Max(10f, Screen.height * .016f);
        var content = new GUIContent(line);
        float width = Mathf.Min(Screen.width - 16f, dialogueStyle.CalcSize(content).x + padding * 2f);
        float height = dialogueStyle.CalcHeight(content, width - padding * 2f) + padding;
        Vector3 anchor = view.WorldToScreenPoint(new Vector3(player.transform.position.x, player.FeetY + 2.1f));
        float x = Mathf.Clamp(anchor.x - width * .5f, 8f, Screen.width - width - 8f);
        float y = Mathf.Clamp(Screen.height - anchor.y - height, 8f, Screen.height - height - 8f);
        Rect box = new Rect(x, y, width, height);
        GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
            new Color(.64f, .79f, .74f), 0f, 5f);
        GUI.DrawTexture(new Rect(x + 1f, y + 1f, width - 2f, height - 2f),
            Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(.03f, .09f, .11f), 0f, 4f);
        GUI.Label(new Rect(x + padding, y, width - padding * 2f, height), content, dialogueStyle);
    }

    void DrawEnding()
    {
        float elapsed = Time.unscaledTime - finishStarted;
        if (elapsed < 0f) return;

        GUI.depth = -100;
        const float fade = ShorelessEnding.ResultsFadeDuration;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture,
            ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, Mathf.Clamp01(elapsed / fade)), 0f, 0f);
        if (elapsed < fade) return;

        endingStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        Color previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((elapsed - fade) / .6f));
        float height = Screen.height;
        float width = Screen.width;
        endingStyle.fontStyle = FontStyle.Bold;
        endingStyle.fontSize = Mathf.Max(22, Mathf.RoundToInt(height * .057f));
        endingStyle.normal.textColor = new Color(.91f, .96f, .93f);
        GUI.Label(new Rect(0, height * .34f, width, height * .1f), "THE TOWER IS BEHIND YOU", endingStyle);
        endingStyle.fontStyle = FontStyle.Normal;
        endingStyle.fontSize = Mathf.Max(15, Mathf.RoundToInt(height * .028f));
        endingStyle.normal.textColor = new Color(.58f, .85f, .81f);
        int gems = gemCounter ? gemCounter.Collected : 0;
        GUI.Label(new Rect(0, height * .46f, width, height * .07f), $"Gems collected: {gems}", endingStyle);
        GUI.color = previous;
        if (elapsed >= 1.5f && GUI.Button(new Rect(width * .5f - 88f, height * .59f, 176f, 34f), "Return to Title"))
            SceneManager.LoadScene(0);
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

        if (!Finished && !respawning && player.Grounded && Stage + 1 < stageEntries.Length && feet >= stageEntries[Stage + 1])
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
        if (respawning || Finished) return;
        if (action == ShorelessTrigger.Action.CoastCheckpoint)
        {
            if (!InTower && !Finished)
            {
                Vector2 spawn = point + Vector2.up * .61f;
                if ((checkpoint - spawn).sqrMagnitude > .0001f)
                {
                    checkpoint = spawn;
                    savedDialogue = -1;
                    player.PlayCheckpointFeedback();
                }
            }

            return;
        }

        int checkpointDialogue = action switch
        {
            ShorelessTrigger.Action.EntranceCheckpoint => EntranceDialogue,
            ShorelessTrigger.Action.Flood => FloodDialogue,
            _ => -1
        };
        if (action != ShorelessTrigger.Action.Gate)
        {
            if (!InTower) return;
            ShowCheckpointDialogue(checkpointDialogue);
            if (section < Stage) return;
        }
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
                savedDialogue = -1;
                towerWater.ResetTo(towerWater.low, false, false);
                player.Teleport(checkpoint);
                ShowDialogue(2, 2f);
                break;

            case ShorelessTrigger.Action.Flood:
                if (towerWater.Flooding) break;
                Stage = Mathf.Max(Stage, 1);
                SaveCheckpoint(point, true, false, startFlood: true, dialogue: checkpointDialogue);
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
                SaveCheckpoint(point, towerWater.Flooding, startedFastFlood, dialogue: checkpointDialogue);
                break;

            case ShorelessTrigger.Action.RaftHint:
                if (raftDialogueShown) break;
                raftDialogueShown = true;
                ShowDialogue(RaftLines, 3f);
                break;

            case ShorelessTrigger.Action.Finish:
                Finished = true;
                finishStarted = Time.unscaledTime;
                player.enabled = false;
                playerBody.simulated = false;
                towerWater.enabled = false;
                if (endingWarp && endingWords)
                {
                    gameObject.AddComponent<ShorelessEnding>().Play(view, endingWarp, endingWords);
                    finishStarted += ShorelessEnding.ResultsDelay;
                }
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

    void SaveCheckpoint(Vector2 point, bool flood, bool fast, bool startFlood = false, int dialogue = -1)
    {
        // Store the same checkpoint height in either version of the map.
        Vector2 spawn = point + Vector2.up * (.61f - RealmHeight);
        if ((checkpoint - spawn).sqrMagnitude > .0001f || checkpointStage != Stage)
        {
            checkpointDeaths = 0;
            retryDialoguePending = false;
        }
        checkpoint = spawn;
        savedDialogue = dialogue;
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
        ShowCheckpointDialogue(savedDialogue);
        if (InTower && checkpointDeaths == 3)
            retryDialoguePending = true;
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
