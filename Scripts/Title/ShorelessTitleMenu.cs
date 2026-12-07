using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public sealed class ShorelessTitleMenu : MonoBehaviour
{
    const string VolumeKey = "Shoreless.MasterVolume";
    const float StartRevealTime = 4.55f;
    const float SettingsRevealTime = 5.03f;
    const float ButtonRevealSeconds = .85f;

    [SerializeField] VideoPlayer intro;
    [SerializeField] VideoPlayer idle;
    [SerializeField] RawImage videoImage;
    [SerializeField] Image fallbackPoster;
    [SerializeField] AudioSource introMusic;
    [SerializeField] AudioSource idleMusic;
    [SerializeField] CanvasGroup menu;
    [SerializeField] GameObject settings;
    [SerializeField] ShorelessTitleButton startButton;
    [SerializeField] ShorelessTitleButton settingsButton;
    [SerializeField] Button backButton;
    [SerializeField] Slider volume;
    [SerializeField] Text volumeLabel;
    [SerializeField] string gameplayScene = "01_Shoreless";

    RenderTexture introFrame;
    RenderTexture idleFrame;
    float menuTime;
    float prepareDeadline;
    bool animationReady;
    bool menuReady;
    bool initialFocusSet;
    bool startingGame;
    bool idleRequested;
    bool idleFailed;
    bool idlePrepareStarted;
    bool fallbackActive;
    const float PosterFadeSeconds = 2.2f;
    bool musicStarted;

    void Start()
    {
        startButton.SetEntrance(0f);
        settingsButton.SetEntrance(0f);
        menu.alpha = 1f;
        menu.interactable = menu.blocksRaycasts = false;
        settings.SetActive(false);
        videoImage.enabled = false;
        fallbackPoster.enabled = false;

        float savedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        volume.SetValueWithoutNotify(savedVolume);
        SetVolume(savedVolume);
        volume.onValueChanged.AddListener(SetVolume);
        startButton.onClick.AddListener(StartGame);
        settingsButton.onClick.AddListener(OpenSettings);
        backButton.onClick.AddListener(CloseSettings);

        introFrame = ConfigureVideo(intro);
        idleFrame = ConfigureVideo(idle);
        intro.prepareCompleted += OnIntroPrepared;
        intro.loopPointReached += OnIntroFinished;
        idle.prepareCompleted += OnIdlePrepared;
        prepareDeadline = Time.unscaledTime + 15f;
        intro.Prepare();
    }

    RenderTexture ConfigureVideo(VideoPlayer player)
    {
        var frame = new RenderTexture((int)player.clip.width, (int)player.clip.height, 0)
        {
            name = player.name + " frame",
            filterMode = FilterMode.Bilinear
        };
        player.targetTexture = frame;
        player.frameReady += ShowFrame;
        player.errorReceived += OnVideoError;
        player.sendFrameReadyEvents = true;
        return frame;
    }

    void OnIntroPrepared(VideoPlayer player)
    {
        if (idleRequested || fallbackActive) return;
        if (player.canSetSkipOnDrop) player.skipOnDrop = false;
        player.Play();
    }

    void OnIntroFinished(VideoPlayer player) => RequestIdle();

    void OnIdlePrepared(VideoPlayer player)
    {
        if (idleRequested) player.Play();
    }

    void PrepareIdle()
    {
        if (idlePrepareStarted || idleFailed) return;
        idlePrepareStarted = true;
        idle.Prepare();
    }

    void RequestIdle()
    {
        idleRequested = true;
        PrepareIdle();
        if (!idleFailed && idle.isPrepared) idle.Play();
    }

    void OnVideoError(VideoPlayer player, string message)
    {
        Debug.LogWarning("SHORELESS title video: " + message);
        if (player == idle) idleFailed = true;
        if (player == intro) BeginFallback();
    }

    void ShowFrame(VideoPlayer player, long index)
    {
        if (player == intro && (idleRequested || fallbackActive)) return;
        fallbackPoster.enabled = false;
        videoImage.texture = player.targetTexture;
        videoImage.enabled = true;
        player.sendFrameReadyEvents = false;
        if (player == intro)
        {
            animationReady = true;
            StartMusic();
        }
    }

    void StartMusic()
    {
        if (musicStarted || !introMusic.clip || !idleMusic.clip) return;
        musicStarted = true;
        double start = AudioSettings.dspTime + .12;
        double splice = start + (double)introMusic.clip.samples / introMusic.clip.frequency;
        introMusic.PlayScheduled(start);
        introMusic.SetScheduledEndTime(splice);
        idleMusic.PlayScheduled(splice);
    }

    void BeginFallback()
    {
        if (fallbackActive || idleRequested) return;
        fallbackActive = true;
        menuTime = 0f;
        intro.Stop();
        videoImage.enabled = false;
        fallbackPoster.color = new Color(1f, 1f, 1f, 0f);
        fallbackPoster.enabled = true;
        StartMusic();
        PrepareIdle();
    }

    void Update()
    {
        if (!animationReady && !fallbackActive && Time.unscaledTime >= prepareDeadline)
            BeginFallback();

        if (fallbackActive && !idleRequested)
        {
            float opacity = Mathf.SmoothStep(0f, 1f, menuTime / PosterFadeSeconds);
            fallbackPoster.color = new Color(1f, 1f, 1f, opacity);
            if (menuTime >= PosterFadeSeconds) RequestIdle();
        }
        else if (animationReady && menuTime >= 3f)
        {
            PrepareIdle();
        }

        if (!menuReady)
        {
            if (animationReady || fallbackActive || idleRequested) menuTime += Time.unscaledDeltaTime;
            startButton.SetEntrance((menuTime - StartRevealTime) / ButtonRevealSeconds);
            settingsButton.SetEntrance((menuTime - SettingsRevealTime) / ButtonRevealSeconds);
            if (!initialFocusSet && menuTime >= StartRevealTime)
            {
                initialFocusSet = true;
                menu.interactable = true;
                EventSystem.current.SetSelectedGameObject(startButton.gameObject);
            }
            if (menuTime >= SettingsRevealTime + ButtonRevealSeconds)
            {
                menuReady = true;
                menu.blocksRaycasts = true;
            }
        }

        if (settings.activeSelf && Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
    }

    void OpenSettings()
    {
        menu.gameObject.SetActive(false);
        settings.SetActive(true);
        EventSystem.current.SetSelectedGameObject(backButton.gameObject);
    }

    void CloseSettings()
    {
        PlayerPrefs.Save();
        settings.SetActive(false);
        menu.gameObject.SetActive(true);
        EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
    }

    void SetVolume(float value)
    {
        AudioListener.volume = value;
        volumeLabel.text = Mathf.RoundToInt(value * 100f) + "%";
        PlayerPrefs.SetFloat(VolumeKey, value);
    }

    void StartGame()
    {
        if (startingGame) return;
        startingGame = true;
        menu.interactable = menu.blocksRaycasts = false;
        PlayerPrefs.Save();
        SceneManager.LoadSceneAsync(gameplayScene);
    }

    void OnDestroy()
    {
        if (introFrame) Destroy(introFrame);
        if (idleFrame) Destroy(idleFrame);
    }
}
