using System;
using UnityEngine;
using UnityEngine.UI;
using MHCockpit.ModuleUI;
using NationalityMarks.UI;

/// <summary>
/// Central controller for the global Skip button.
/// Guarantees that the Skip button is always properly wired,
/// appears when VO or camera sequences are playing,
/// and automatically skips both VO and camera for the current page when clicked
/// (even if enabled manually in the Inspector).
/// </summary>
public class GlobalSkipButtonController : MonoBehaviour
{
    public static GlobalSkipButtonController Instance { get; private set; }

    /// <summary>
    /// Event fired whenever the skip button is triggered.
    /// </summary>
    public static event Action OnSkipClicked;

    [Header("Skip Button UI")]
    [SerializeField] private Button skipButton;

    [Header("Skip Highlight Pulse (Matches Btn_Next)")]
    [SerializeField] private bool enableHighlightPulse = true;
    [SerializeField] private Sprite spotlightRingSprite;
    [SerializeField] private Color pulseColor = new Color(0.12f, 0.78f, 0.95f, 1f);
    [SerializeField] private float pulseFrequency = 0.85f;
    [SerializeField] private float maxGrowPixels = 22f;

    private Action _currentSkipAction;
    private int _showFrame = -1;
    private bool _isHighlighting = false;

    private GameObject _pulseOverlayObj;
    private RectTransform _pulseOverlayRect;
    private RectTransform _staticRingRect;
    private Image _staticRingImage;
    private RectTransform _pulseWave1Rect;
    private Image _pulseWave1Image;
    private RectTransform _pulseWave2Rect;
    private Image _pulseWave2Image;
    private Outline _buttonOutline;
    private Color _originalOutlineColor;
    private bool _hasOriginalOutlineColor;
    private static Sprite _cachedFallbackSprite;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        FindSkipButtonIfNeeded();
        SetupButtonPermanentListener();
    }

    private void Start()
    {
        FindSkipButtonIfNeeded();
        SetupButtonPermanentListener();
    }

    private void Update()
    {
        // Safety: if the button is active in the scene, guarantee our listener is bound
        // so that manual enabling in the Inspector or runtime listener stripping never breaks it!
        if (skipButton != null && skipButton.gameObject.activeInHierarchy)
        {
            SetupButtonPermanentListener();
        }

        UpdateHighlightPulse();
    }

    public void SetupButtonPermanentListener()
    {
        if (skipButton == null) return;

        // Ensure OnButtonClicked is listening without clearing it when hiding
        skipButton.onClick.RemoveListener(OnButtonClicked);
        skipButton.onClick.AddListener(OnButtonClicked);
    }

    public void FindSkipButtonIfNeeded()
    {
        if (skipButton != null) return;

        // 1. Try finding from Slide01IntroDirector reference
        Slide01IntroDirector intro = FindFirstObjectByType<Slide01IntroDirector>(FindObjectsInactive.Include);
        if (intro != null && intro.skipButton != null)
        {
            skipButton = intro.skipButton;
            SetupButtonPermanentListener();
            return;
        }

        // 2. Try finding from PageDragSliderManager reference
        PageDragSliderManager[] drags = FindObjectsByType<PageDragSliderManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var drag in drags)
        {
            Button b = drag.GetComponentInChildren<Button>(true);
            if (b != null)
            {
                skipButton = b;
                SetupButtonPermanentListener();
                return;
            }
        }

        // 3. Try finding by name (preferring CommonUI's Btn_GlobalSkip)
        Button[] allButtons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button b in allButtons)
        {
            if (b != null && b.name == "Btn_GlobalSkip")
            {
                skipButton = b;
                SetupButtonPermanentListener();
                return;
            }
        }
        foreach (Button b in allButtons)
        {
            if (b != null && (b.name == "Volume" || b.name == "Skip" || b.name == "SkipButton"))
            {
                skipButton = b;
                SetupButtonPermanentListener();
                break;
            }
        }
    }

    /// <summary>
    /// Invoked whenever the skip button is clicked (by user in UI or if enabled manually).
    /// </summary>
    public void OnButtonClicked()
    {
        Debug.Log("[GlobalSkipButtonController] Skip button clicked! Current page index = " + PageNavigationController.CurrentIndex);

        Action customAction = _currentSkipAction;
        _currentSkipAction = null;

        // Hide the button UI immediately
        ForceHide();

        // Notify listeners that Skip was clicked
        OnSkipClicked?.Invoke();

        // 1. If a custom skip action was registered for this page, execute it
        if (customAction != null)
        {
            try
            {
                customAction.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError("[GlobalSkipButtonController] Error invoking custom skip action: " + ex);
            }
        }

        // 2. Master fallback: ALWAYS ensure current page's VO & camera are stopped/snapped
        ExecuteFallbackSkipForCurrentPage();
    }

    /// <summary>
    /// Master skip logic based on current page index, ensuring that clicking Skip
    /// WILL skip VO, snap camera, and update navigation states for the current page.
    /// </summary>
    public void ExecuteFallbackSkipForCurrentPage()
    {
        int pageIndex = PageNavigationController.CurrentIndex;
        Debug.Log("[GlobalSkipButtonController] Executing master skip for page: " + pageIndex);

        // Page 0 (Slide 1): Intro sequence
        if (pageIndex == 0)
        {
            var intro = FindFirstObjectByType<Slide01IntroDirector>(FindObjectsInactive.Include);
            if (intro != null)
            {
                intro.SkipIntro();
            }
            var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
            if (voPlayer != null)
            {
                voPlayer.Skip();
            }
        }
        // Page 1 (Slide 2): Read Wall (VO only, unlock Next button)
        else if (pageIndex == 1)
        {
            var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
            if (voPlayer != null)
            {
                voPlayer.Skip();
            }
            PageNavigationController.RequestNavigationUnlock();
            if (PageNavigationController.Instance != null)
            {
                PageNavigationController.Instance.EnableNavigationButtons();
            }
        }
        // Page 2 (Slide 3): Select Country (VO only)
        else if (pageIndex == 2)
        {
            var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
            if (voPlayer != null)
            {
                voPlayer.Skip();
            }
        }
        // Page 3 (Slide 4): Six Requests (ScreenToWorldSnapManager + GlobalCameraController)
        else if (pageIndex == 3)
        {
            var snapManagers = FindObjectsByType<ScreenToWorldSnapManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var sm in snapManagers)
            {
                sm.SkipWelcomeVoiceover();
            }
            if (GlobalCameraController.Instance != null)
            {
                GlobalCameraController.Instance.SnapToTarget();
            }
            var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
            if (voPlayer != null)
            {
                voPlayer.Skip();
            }
        }
        // Pages 4, 5, 6 (Slides 5, 6, 7): Drag & Slider (PageDragSliderManager)
        else if (pageIndex == 4 || pageIndex == 5 || pageIndex == 6)
        {
            var dragManagers = FindObjectsByType<PageDragSliderManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var dm in dragManagers)
            {
                dm.SkipVO();
            }
            if (GlobalCameraController.Instance != null)
            {
                GlobalCameraController.Instance.SnapToTarget();
            }
            var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
            if (voPlayer != null)
            {
                voPlayer.Skip();
            }
        }
        // Page 7 (Slide 8): Plate Drop (Step 8) vs Extro sequence (Step 9)
        else if (pageIndex == 7)
        {
            var navAdapter = NationalityMarks.UI.Nationality_ModuleNavigationAdapter.Instance;
            bool isStep9Extro = navAdapter != null && navAdapter.IsStep9Extro;

            if (isStep9Extro)
            {
                var reverse = FindFirstObjectByType<ReverseIntroDirector>(FindObjectsInactive.Include);
                if (reverse != null)
                {
                    reverse.SkipIntro();
                }
            }
            else
            {
                var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
                if (voPlayer != null)
                {
                    voPlayer.Skip();
                }
            }
        }

        // Universal Safety: silence any playing VO audio sources in the scene
        StopAllVoiceoverAudioSources();

        // Final guarantee button is hidden
        ForceHide();
    }

    /// <summary>
    /// Explicitly silences all voiceover AudioSources in the project to guarantee
    /// no lingering voiceover audio plays after skip is clicked.
    /// </summary>
    public static void StopAllVoiceoverAudioSources()
    {
        // 1. PageVoiceoverPlayer AudioSource
        var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
        if (voPlayer != null)
        {
            var src = voPlayer.GetComponent<AudioSource>();
            if (src != null && src.isPlaying)
            {
                src.Stop();
            }
        }

        // 2. Slide01IntroDirector voiceoverAudioSource
        var intro = FindFirstObjectByType<Slide01IntroDirector>(FindObjectsInactive.Include);
        if (intro != null && intro.voiceoverAudioSource != null && intro.voiceoverAudioSource.isPlaying)
        {
            intro.voiceoverAudioSource.Stop();
        }

        // 3. ScreenToWorldSnapManager / PageDragSliderManager shared AudioSource
        var snapManagers = FindObjectsByType<ScreenToWorldSnapManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var sm in snapManagers)
        {
            var src = sm.GetComponent<AudioSource>();
            if (src != null && src.isPlaying)
            {
                src.Stop();
            }
        }

        var dragManagers = FindObjectsByType<PageDragSliderManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var dm in dragManagers)
        {
            var src = dm.GetComponent<AudioSource>();
            if (src != null && src.isPlaying)
            {
                src.Stop();
            }
        }

        // 4. ReverseIntroDirector voiceoverAudioSource
        var reverse = FindFirstObjectByType<ReverseIntroDirector>(FindObjectsInactive.Include);
        if (reverse != null)
        {
            var src = reverse.GetComponent<AudioSource>();
            if (src != null && src.isPlaying)
            {
                src.Stop();
            }
        }
    }

    /// <summary>
    /// Unconditionally hides the Skip button and clears any pending skip action.
    /// </summary>
    public static void ForceHide()
    {
        if (Instance != null)
        {
            Instance._currentSkipAction = null;
            Instance.SetHighlightActive(false);
            if (Instance.skipButton != null)
            {
                Instance.skipButton.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Displays the Skip button and wires it to the provided onSkip callback.
    /// Automatically highlights whenever Skip is blocking Next or interaction.
    /// </summary>
    public static void Show(Action onSkip)
    {
        EnsureInstance();
        if (Instance != null)
        {
            Instance.ShowInternal(onSkip, null);
        }
    }

    /// <summary>
    /// Displays the Skip button with an explicit highlight override.
    /// </summary>
    public static void Show(Action onSkip, bool highlight)
    {
        EnsureInstance();
        if (Instance != null)
        {
            Instance.ShowInternal(onSkip, highlight);
        }
    }

    /// <summary>
    /// Hides the Skip button without removing its permanent click listener.
    /// </summary>
    public static void Hide()
    {
        if (Instance != null)
        {
            Instance.HideInternal();
        }
    }

    private void ShowInternal(Action onSkip, bool? highlightOverride)
    {
        FindSkipButtonIfNeeded();
        if (skipButton == null)
        {
            Debug.LogWarning("[GlobalSkipButtonController] Show called but skipButton is null!");
            return;
        }

        _currentSkipAction = onSkip;
        _showFrame = Time.frameCount;
        SetupButtonPermanentListener();
        skipButton.gameObject.SetActive(true);
        bool shouldHighlight = highlightOverride ?? ShouldHighlightForCurrentPage();
        SetHighlightActive(shouldHighlight);
        Debug.Log("[GlobalSkipButtonController] Skip button SHOW for action: " + (onSkip != null ? onSkip.Method.Name : "null"));
    }

    private void HideInternal()
    {
        // Frame protection: if Show() was called THIS frame, don't hide.
        // This prevents race conditions from multicast delegate ordering
        // where a leaving-page script calls Hide() AFTER the entering-page script calls Show().
        if (_showFrame == Time.frameCount)
        {
            Debug.Log("[GlobalSkipButtonController] Hide BLOCKED - Show was called this frame");
            return;
        }

        _currentSkipAction = null;
        SetHighlightActive(false);
        if (skipButton != null)
        {
            // Do NOT remove listeners! Just set active false!
            skipButton.gameObject.SetActive(false);
            Debug.Log("[GlobalSkipButtonController] Skip button HIDE");
        }
    }

    /// <summary>
    /// Highlights Btn_GlobalSkip on steps where Skip is needed to unblock Next or drag interaction:
    /// Steps 1, 2, 4, 5, 6, 7 (indices 0, 1, 3, 4, 5, 6) and Step 9 Extro (index 7 in extro mode).
    /// </summary>
    private static bool ShouldHighlightForCurrentPage()
    {
        int pageIndex = PageNavigationController.CurrentIndex;
        if (pageIndex == 0 || pageIndex == 1 || pageIndex == 3 || pageIndex == 4 || pageIndex == 5 || pageIndex == 6)
            return true;

        if (pageIndex == 7)
        {
            var adapter = Nationality_ModuleNavigationAdapter.Instance;
            return adapter != null && adapter.IsStep9Extro;
        }

        return false;
    }

    private void SetHighlightActive(bool active)
    {
        _isHighlighting = active && enableHighlightPulse;

        if (skipButton != null && _buttonOutline == null)
        {
            _buttonOutline = skipButton.GetComponent<Outline>();
            if (_buttonOutline != null)
            {
                _originalOutlineColor = _buttonOutline.effectColor;
                _hasOriginalOutlineColor = true;
            }
        }

        if (_isHighlighting)
        {
            EnsurePulseOverlay();
        }
        else
        {
            if (_pulseOverlayObj != null) _pulseOverlayObj.SetActive(false);
            if (_buttonOutline != null && _hasOriginalOutlineColor)
                _buttonOutline.effectColor = _originalOutlineColor;
        }
    }

    private void EnsurePulseOverlay()
    {
        if (skipButton == null) return;

        if (spotlightRingSprite == null) ResolveSpotlightSprite();

        RectTransform btnRect = skipButton.GetComponent<RectTransform>();
        if (btnRect == null) return;

        if (_pulseOverlayObj == null)
        {
            Transform existing = btnRect.Find("Btn_GlobalSkip_PulseOverlay");
            if (existing != null)
            {
                _pulseOverlayObj = existing.gameObject;
                _pulseOverlayRect = existing.GetComponent<RectTransform>();
                _staticRingRect = existing.Find("StaticRing")?.GetComponent<RectTransform>();
                _staticRingImage = _staticRingRect != null ? _staticRingRect.GetComponent<Image>() : null;
                _pulseWave1Rect = existing.Find("PulseWave1")?.GetComponent<RectTransform>();
                _pulseWave1Image = _pulseWave1Rect != null ? _pulseWave1Rect.GetComponent<Image>() : null;
                _pulseWave2Rect = existing.Find("PulseWave2")?.GetComponent<RectTransform>();
                _pulseWave2Image = _pulseWave2Rect != null ? _pulseWave2Rect.GetComponent<Image>() : null;
            }
            else
            {
                _pulseOverlayObj = new GameObject("Btn_GlobalSkip_PulseOverlay");
                _pulseOverlayRect = _pulseOverlayObj.AddComponent<RectTransform>();
                _pulseOverlayRect.SetParent(btnRect, false);
                _pulseOverlayRect.anchorMin = new Vector2(0.5f, 0.5f);
                _pulseOverlayRect.anchorMax = new Vector2(0.5f, 0.5f);
                _pulseOverlayRect.pivot = new Vector2(0.5f, 0.5f);
                _pulseOverlayRect.anchoredPosition = Vector2.zero;
                _pulseOverlayRect.sizeDelta = Vector2.zero;

                _staticRingImage = CreateRingLayer("StaticRing", _pulseOverlayRect, out _staticRingRect);
                _pulseWave1Image = CreateRingLayer("PulseWave1", _pulseOverlayRect, out _pulseWave1Rect);
                _pulseWave2Image = CreateRingLayer("PulseWave2", _pulseOverlayRect, out _pulseWave2Rect);
            }
        }

        if (_pulseOverlayObj != null)
        {
            _pulseOverlayObj.transform.SetAsLastSibling();
            _pulseOverlayObj.SetActive(!GuideTour.IsActive);
        }
    }

    private Image CreateRingLayer(string layerName, RectTransform parent, out RectTransform rect)
    {
        var go = new GameObject(layerName);
        go.transform.SetParent(parent, false);
        rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;

        var img = go.AddComponent<Image>();
        img.raycastTarget = false;
        img.sprite = spotlightRingSprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 2f;
        img.color = pulseColor;
        return img;
    }

    private void UpdateHighlightPulse()
    {
        if (!_isHighlighting || skipButton == null || !skipButton.gameObject.activeInHierarchy)
            return;

        if (GuideTour.IsActive)
        {
            if (_pulseOverlayObj != null && _pulseOverlayObj.activeSelf)
                _pulseOverlayObj.SetActive(false);
            return;
        }

        EnsurePulseOverlay();
        if (_pulseOverlayRect == null) return;

        RectTransform btnRect = skipButton.GetComponent<RectTransform>();
        float btnW = btnRect != null && btnRect.rect.width > 0f ? btnRect.rect.width : 136f;
        float btnH = btnRect != null && btnRect.rect.height > 0f ? btnRect.rect.height : 44f;

        float t = Time.unscaledTime;
        float p1 = Mathf.Repeat(t * pulseFrequency, 1f);
        float p2 = Mathf.Repeat(t * pulseFrequency + 0.5f, 1f);

        float grow1 = 4f + p1 * maxGrowPixels;
        float grow2 = 4f + p2 * maxGrowPixels;

        Color c1 = pulseColor;
        c1.a = (1f - p1) * 0.85f;

        Color c2 = pulseColor;
        c2.a = (1f - p2) * 0.70f;

        Color ringColor = pulseColor;
        ringColor.a = 0.82f + Mathf.Sin(t * 4f) * 0.18f;

        if (_staticRingRect != null && _staticRingImage != null)
        {
            _staticRingRect.sizeDelta = new Vector2(btnW + 8f, btnH + 8f);
            _staticRingImage.color = ringColor;
        }
        if (_pulseWave1Rect != null && _pulseWave1Image != null)
        {
            _pulseWave1Rect.sizeDelta = new Vector2(btnW + grow1 * 2f, btnH + grow1 * 2f);
            _pulseWave1Image.color = c1;
        }
        if (_pulseWave2Rect != null && _pulseWave2Image != null)
        {
            _pulseWave2Rect.sizeDelta = new Vector2(btnW + grow2 * 2f, btnH + grow2 * 2f);
            _pulseWave2Image.color = c2;
        }

        if (_buttonOutline != null)
        {
            Color oc = pulseColor;
            oc.a = 0.65f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 4.5f));
            _buttonOutline.effectColor = oc;
        }
    }

    private void ResolveSpotlightSprite()
    {
        var tour = FindFirstObjectByType<GuideTour>(FindObjectsInactive.Include);
        if (tour != null)
        {
            spotlightRingSprite = tour.ringSoft != null ? tour.ringSoft : tour.ringRound;
            if (spotlightRingSprite != null) return;
        }

#if UNITY_EDITOR
        spotlightRingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/New_UI/CommonUI/Runtime/Sprites/Guide/Spotlight_Ring_Soft.png");
        if (spotlightRingSprite != null) return;
#endif

        if (_cachedFallbackSprite == null)
            _cachedFallbackSprite = CreateFallbackSoftBoxSprite(64);
        spotlightRingSprite = _cachedFallbackSprite;
    }

    private static Sprite CreateFallbackSoftBoxSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] cols = new Color[size * size];
        int border = 8;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool onRing = x < border || x >= size - border || y < border || y >= size - border;
                cols[y * size + x] = onRing ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void AutoInitialize()
    {
        EnsureInstance();
    }

    public static void EnsureInstance()
    {
        if (Instance == null)
        {
            Instance = FindFirstObjectByType<GlobalSkipButtonController>(FindObjectsInactive.Include);
            if (Instance == null)
            {
                var nav = FindFirstObjectByType<PageNavigationController>(FindObjectsInactive.Include);
                if (nav != null)
                {
                    Instance = nav.gameObject.AddComponent<GlobalSkipButtonController>();
                }
                else
                {
                    GameObject go = new GameObject("GlobalSkipButtonController");
                    Instance = go.AddComponent<GlobalSkipButtonController>();
                }
            }
            Instance.FindSkipButtonIfNeeded();
            Instance.SetupButtonPermanentListener();
        }
    }

    public static bool IsShowing => Instance != null && Instance.skipButton != null && Instance.skipButton.gameObject.activeSelf;
}
