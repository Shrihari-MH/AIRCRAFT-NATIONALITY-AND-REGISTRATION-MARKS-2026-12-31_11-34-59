using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MHCockpit.ModuleUI;

namespace NationalityMarks.UI
{
    /// <summary>
    /// Highlights the Navigation Capsule Next button (Btn_Next) with an unmistakable,
    /// glowing cyan spotlight pulse ring matching the UI Guide Tour's spotlight pulse effect
    /// once the user completes the current slide requirement or when navigation unlocks.
    /// Position locked at Vector3(502, -41, 0).
    /// </summary>
    public class Nationality_NextButtonPulseController : MonoBehaviour
    {
        public static Nationality_NextButtonPulseController Instance { get; private set; }

        [System.Serializable]
        public class PulseButtonEntry
        {
            public Button button;
            public RectTransform buttonRect;
            public RectTransform parentRect;
            public GameObject containerObj;
            public RectTransform containerRect;

            // Dual-ring spotlight visuals matching GuideTour
            public RectTransform staticRingRect;
            public Image staticRingImage;
            public RectTransform pulseWave1Rect;
            public Image pulseWave1Image;
            public RectTransform pulseWave2Rect;
            public Image pulseWave2Image;

            public Graphic buttonHighlightGraphic;
        }

        [Header("Target Buttons")]
        [SerializeField] private Button nextButton;
        [SerializeField] private List<PulseButtonEntry> pulseEntries = new List<PulseButtonEntry>();

        [Header("GuideTour Spotlight Sprite")]
        [SerializeField] private Sprite spotlightRingSprite;

        [Header("Slide Completion Overlay Position")]
        [Tooltip("Exact target overlay position for Next Button slides completion highlight")]
        [SerializeField] private Vector3 slideCompletionOverlayPosition = new Vector3(502f, -41f, 0f);

        [Header("Visual Tuning")]
        [SerializeField] private Color cyanPulseColor = new Color(0.12f, 0.78f, 0.95f, 1f); // Cockpit Cyan
        [SerializeField] private Color greenPulseColor = new Color(0.18f, 0.88f, 0.48f, 1f); // Cockpit Done Green
        [SerializeField] private Color pulseColor = new Color(0.12f, 0.78f, 0.95f, 1f);
        [SerializeField] private float pulseFrequency = 0.85f;
        [SerializeField] private float maxGrowPixels = 26f;

        [Header("Restart Icon")]
        [SerializeField] private Sprite restartIconSprite;
        private Sprite originalNextIconSprite;

        [Header("Runtime State")]
        [SerializeField] private bool isPulsing = false;
        [SerializeField] private int currentActiveSlideIndex = -1;

        private static Sprite cachedFallbackRingSprite;

        public bool IsPulsing => isPulsing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance == null && FindFirstObjectByType<Nationality_NextButtonPulseController>() == null)
            {
                var nav = GameObject.Find("PageNavigationController");
                if (nav != null)
                {
                    nav.AddComponent<Nationality_NextButtonPulseController>();
                }
                else
                {
                    var go = new GameObject("Nationality_NextButtonPulseController");
                    go.AddComponent<Nationality_NextButtonPulseController>();
                }
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolveSpotlightSprite();
            ResolveRestartSprite();
        }

        private void ResolveRestartSprite()
        {
            if (restartIconSprite != null) return;

            var hm = FindFirstObjectByType<HamburgerMenu>() ?? FindFirstObjectByType<HamburgerMenu>(FindObjectsInactive.Include);
            if (hm != null && hm.restartModuleButton != null)
            {
                var images = hm.restartModuleButton.GetComponentsInChildren<Image>(true);
                foreach (var img in images)
                {
                    if (img != null && img.sprite != null && img.sprite.name.Contains("Restart"))
                    {
                        restartIconSprite = img.sprite;
                        return;
                    }
                }
            }

            var allImages = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var img in allImages)
            {
                if (img != null && img.sprite != null && img.sprite.name.Contains("Restart"))
                {
                    restartIconSprite = img.sprite;
                    return;
                }
            }

#if UNITY_EDITOR
            restartIconSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/New_Ui/CommonUI/Runtime/Sprites/Icons/RestartAll_White.png");
            if (restartIconSprite == null)
            {
                restartIconSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/New_UI/CommonUI/Runtime/Sprites/Icons/RestartAll_White.png");
            }
#endif
        }

        private void Start()
        {
            FindAllNextButtons();
            SetupPulseOverlays();

            PageNavigationController.OnPageChanged += OnSlideChanged;
            PageNavigationController.OnNavigationUnlockRequested += OnNavigationUnlocked;
            PageNavigationController.OnNavigationLockRequested += OnNavigationLocked;
            GuideTour.OnTourEnded += OnTourEnded;
            UIButtonFeedback.Clicked += HandleGlobalButtonClicked;

            // Hook slide 1 intro completion if present
            var introDirector = FindFirstObjectByType<Slide01IntroDirector>();
            if (introDirector != null && introDirector.onIntroComplete != null)
            {
                introDirector.onIntroComplete.AddListener(OnIntroComplete);
            }

            OnSlideChanged(PageNavigationController.CurrentIndex);
        }

        private void OnDestroy()
        {
            PageNavigationController.OnPageChanged -= OnSlideChanged;
            PageNavigationController.OnNavigationUnlockRequested -= OnNavigationUnlocked;
            PageNavigationController.OnNavigationLockRequested -= OnNavigationLocked;
            GuideTour.OnTourEnded -= OnTourEnded;
            UIButtonFeedback.Clicked -= HandleGlobalButtonClicked;

            var introDirector = FindFirstObjectByType<Slide01IntroDirector>();
            if (introDirector != null && introDirector.onIntroComplete != null)
            {
                introDirector.onIntroComplete.RemoveListener(OnIntroComplete);
            }

            for (int i = 0; i < pulseEntries.Count; i++)
            {
                if (pulseEntries[i] != null && pulseEntries[i].containerObj != null)
                {
                    Destroy(pulseEntries[i].containerObj);
                }
            }

            if (Instance == this) Instance = null;
        }

        private void ResolveSpotlightSprite()
        {
            var tour = FindFirstObjectByType<GuideTour>();
            if (tour != null && tour.ringRound != null)
            {
                spotlightRingSprite = tour.ringRound;
                return;
            }

#if UNITY_EDITOR
            if (spotlightRingSprite == null)
            {
                spotlightRingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/New_Ui/CommonUI/Runtime/Sprites/Guide/Spotlight_Ring_Round.png");
                if (spotlightRingSprite == null)
                {
                    spotlightRingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                        "Assets/New_UI/CommonUI/Runtime/Sprites/Guide/Spotlight_Ring_Round.png");
                }
                if (spotlightRingSprite != null) return;
            }
#endif

            if (spotlightRingSprite == null)
            {
                if (cachedFallbackRingSprite == null)
                {
                    cachedFallbackRingSprite = CreateProceduralRingSprite(128);
                }
                spotlightRingSprite = cachedFallbackRingSprite;
            }
        }

        public void FindAllNextButtons()
        {
            List<Button> foundButtons = new List<Button>();

            var stepInd = FindFirstObjectByType<StepIndicator>();
            if (stepInd != null && stepInd.nextButton != null)
            {
                if (!foundButtons.Contains(stepInd.nextButton))
                    foundButtons.Add(stepInd.nextButton);
            }

            var navCapsule = GameObject.Find("NavCapsule");
            if (navCapsule != null)
            {
                var btnNextInCapsule = navCapsule.transform.Find("Btn_Next");
                if (btnNextInCapsule != null)
                {
                    var btn = btnNextInCapsule.GetComponent<Button>();
                    if (btn != null && !foundButtons.Contains(btn))
                        foundButtons.Add(btn);
                }
            }

            pulseEntries.Clear();
            for (int i = 0; i < foundButtons.Count; i++)
            {
                var b = foundButtons[i];
                if (b == null) continue;

                var rt = b.GetComponent<RectTransform>();
                var pRt = b.transform.parent as RectTransform;
                var hlGraphic = b.targetGraphic;

                pulseEntries.Add(new PulseButtonEntry
                {
                    button = b,
                    buttonRect = rt,
                    parentRect = pRt,
                    buttonHighlightGraphic = hlGraphic
                });
            }

            if (pulseEntries.Count > 0)
            {
                nextButton = pulseEntries[0].button;
            }
        }

        public void SetupPulseOverlays()
        {
            if (pulseEntries.Count == 0) FindAllNextButtons();
            if (spotlightRingSprite == null) ResolveSpotlightSprite();

            for (int i = 0; i < pulseEntries.Count; i++)
            {
                var entry = pulseEntries[i];
                if (entry == null || entry.button == null || entry.buttonRect == null) continue;

                Transform parentTransform = entry.parentRect != null ? (Transform)entry.parentRect : entry.buttonRect;
                string overlayName = entry.button.name + "_PulseHighlighterOverlay";

                Transform existing = parentTransform.Find(overlayName);
                if (existing != null)
                {
                    entry.containerObj = existing.gameObject;
                    entry.containerRect = entry.containerObj.GetComponent<RectTransform>();
                    if (entry.containerRect != null)
                    {
                        entry.containerRect.anchorMin = new Vector2(0f, 1f);
                        entry.containerRect.anchorMax = new Vector2(0f, 1f);
                        entry.containerRect.pivot = new Vector2(0.5f, 0.5f);
                        entry.containerRect.localPosition = slideCompletionOverlayPosition;
                        entry.containerRect.anchoredPosition = new Vector2(slideCompletionOverlayPosition.x, slideCompletionOverlayPosition.y);
                    }
                    BindOverlayComponents(entry);
                }
                else
                {
                    entry.containerObj = new GameObject(overlayName);
                    entry.containerRect = entry.containerObj.AddComponent<RectTransform>();
                    entry.containerRect.SetParent(parentTransform, false);
                    entry.containerRect.anchorMin = new Vector2(0f, 1f);
                    entry.containerRect.anchorMax = new Vector2(0f, 1f);
                    entry.containerRect.pivot = new Vector2(0.5f, 0.5f);
                    entry.containerRect.localPosition = slideCompletionOverlayPosition;
                    entry.containerRect.anchoredPosition = new Vector2(slideCompletionOverlayPosition.x, slideCompletionOverlayPosition.y);
                    entry.containerRect.sizeDelta = Vector2.zero;

                    // 1. Static Framing Ring
                    var staticRingObj = new GameObject("StaticRing");
                    staticRingObj.transform.SetParent(entry.containerRect, false);
                    entry.staticRingRect = staticRingObj.AddComponent<RectTransform>();
                    entry.staticRingRect.anchorMin = new Vector2(0.5f, 0.5f);
                    entry.staticRingRect.anchorMax = new Vector2(0.5f, 0.5f);
                    entry.staticRingRect.pivot = new Vector2(0.5f, 0.5f);
                    entry.staticRingRect.anchoredPosition = Vector2.zero;
                    entry.staticRingImage = staticRingObj.AddComponent<Image>();
                    entry.staticRingImage.raycastTarget = false;
                    entry.staticRingImage.sprite = spotlightRingSprite;
                    entry.staticRingImage.type = Image.Type.Sliced;
                    entry.staticRingImage.pixelsPerUnitMultiplier = 2f;
                    entry.staticRingImage.color = pulseColor;

                    // 2. Pulse Wave 1
                    var wave1Obj = new GameObject("PulseWave1");
                    wave1Obj.transform.SetParent(entry.containerRect, false);
                    entry.pulseWave1Rect = wave1Obj.AddComponent<RectTransform>();
                    entry.pulseWave1Rect.anchorMin = new Vector2(0.5f, 0.5f);
                    entry.pulseWave1Rect.anchorMax = new Vector2(0.5f, 0.5f);
                    entry.pulseWave1Rect.pivot = new Vector2(0.5f, 0.5f);
                    entry.pulseWave1Rect.anchoredPosition = Vector2.zero;
                    entry.pulseWave1Image = wave1Obj.AddComponent<Image>();
                    entry.pulseWave1Image.raycastTarget = false;
                    entry.pulseWave1Image.sprite = spotlightRingSprite;
                    entry.pulseWave1Image.type = Image.Type.Sliced;
                    entry.pulseWave1Image.pixelsPerUnitMultiplier = 2f;
                    entry.pulseWave1Image.color = pulseColor;

                    // 3. Pulse Wave 2
                    var wave2Obj = new GameObject("PulseWave2");
                    wave2Obj.transform.SetParent(entry.containerRect, false);
                    entry.pulseWave2Rect = wave2Obj.AddComponent<RectTransform>();
                    entry.pulseWave2Rect.anchorMin = new Vector2(0.5f, 0.5f);
                    entry.pulseWave2Rect.anchorMax = new Vector2(0.5f, 0.5f);
                    entry.pulseWave2Rect.pivot = new Vector2(0.5f, 0.5f);
                    entry.pulseWave2Rect.anchoredPosition = Vector2.zero;
                    entry.pulseWave2Image = wave2Obj.AddComponent<Image>();
                    entry.pulseWave2Image.raycastTarget = false;
                    entry.pulseWave2Image.sprite = spotlightRingSprite;
                    entry.pulseWave2Image.type = Image.Type.Sliced;
                    entry.pulseWave2Image.pixelsPerUnitMultiplier = 2f;
                    entry.pulseWave2Image.color = pulseColor;

                    entry.containerObj.transform.SetAsLastSibling();
                }

                if (entry.containerObj != null)
                {
                    entry.containerObj.SetActive(false);
                }
            }

            isPulsing = false;
        }

        private void BindOverlayComponents(PulseButtonEntry entry)
        {
            if (entry == null || entry.containerRect == null) return;

            var sr = entry.containerRect.Find("StaticRing");
            if (sr != null)
            {
                entry.staticRingRect = sr.GetComponent<RectTransform>();
                entry.staticRingImage = sr.GetComponent<Image>();
            }

            var w1 = entry.containerRect.Find("PulseWave1");
            if (w1 != null)
            {
                entry.pulseWave1Rect = w1.GetComponent<RectTransform>();
                entry.pulseWave1Image = w1.GetComponent<Image>();
            }

            var w2 = entry.containerRect.Find("PulseWave2");
            if (w2 != null)
            {
                entry.pulseWave2Rect = w2.GetComponent<RectTransform>();
                entry.pulseWave2Image = w2.GetComponent<Image>();
            }
        }

        public void SetPulseColor(Color color)
        {
            pulseColor = color;
            for (int i = 0; i < pulseEntries.Count; i++)
            {
                var entry = pulseEntries[i];
                if (entry == null) continue;
                if (entry.staticRingImage != null) entry.staticRingImage.color = color;
                if (entry.pulseWave1Image != null) entry.pulseWave1Image.color = color;
                if (entry.pulseWave2Image != null) entry.pulseWave2Image.color = color;
            }
        }

        public void ApplyRestartIcon(bool isRestart)
        {
            if (nextButton == null) FindAllNextButtons();
            if (nextButton == null) return;

            var iconTrans = nextButton.transform.Find("Icon");
            if (iconTrans != null)
            {
                var img = iconTrans.GetComponent<Image>();
                if (img != null)
                {
                    if (originalNextIconSprite == null && img.sprite != null && img.sprite != restartIconSprite)
                    {
                        originalNextIconSprite = img.sprite;
                    }

                    if (isRestart)
                    {
                        if (restartIconSprite == null) ResolveRestartSprite();
                        if (restartIconSprite != null)
                        {
                            img.sprite = restartIconSprite;
                        }
                    }
                    else if (originalNextIconSprite != null)
                    {
                        img.sprite = originalNextIconSprite;
                    }
                }
            }
        }

        public void TriggerStep8CompletionPulse()
        {
            SetPulseColor(greenPulseColor);
            SetPulsing(true);
        }

        public void TriggerRestartPulse()
        {
            SetPulseColor(greenPulseColor);
            ApplyRestartIcon(true);
            SetPulsing(true);
        }

        public void ResetRestartIcon()
        {
            ApplyRestartIcon(false);
            SetPulseColor(cyanPulseColor);
        }

        private void OnSlideChanged(int pageIndex)
        {
            if (pageIndex == currentActiveSlideIndex && isPulsing)
            {
                return;
            }

            currentActiveSlideIndex = pageIndex;
            ResetRestartIcon();
            SetPulsing(false);

            if (pageIndex < 7)
            {
                // If page is already completed or does not require interaction, check if we should pulse cyan
                if (PageNavigationController.Instance != null)
                {
                    bool isCompleted = PageNavigationController.Instance.IsPageCompleted(pageIndex);
                    bool needsInteraction = PageNavigationController.Instance.NeedsInteraction(pageIndex);

                    if (isCompleted)
                    {
                        if (pageIndex >= 2 && pageIndex <= 6 && string.IsNullOrEmpty(PageNavigationController.SelectedCountryCode))
                        {
                            SetPulsing(false);
                            return;
                        }

                        SetPulseColor(cyanPulseColor);
                        SetPulsing(true);
                    }
                    else if (!needsInteraction && pageIndex != 0)
                    {
                        if (pageIndex >= 2 && pageIndex <= 6 && string.IsNullOrEmpty(PageNavigationController.SelectedCountryCode))
                        {
                            SetPulsing(false);
                            return;
                        }

                        SetPulseColor(cyanPulseColor);
                        SetPulsing(true);
                    }
                }
            }
            else if (pageIndex == 7)
            {
                var adapter = Nationality_ModuleNavigationAdapter.Instance;
                if (adapter != null)
                {
                    if (adapter.IsStep9Extro)
                    {
                        if (adapter.IsExtroCompleted)
                        {
                            TriggerRestartPulse();
                        }
                    }
                    else
                    {
                        if (adapter.IsPlateDropped)
                        {
                            TriggerStep8CompletionPulse();
                        }
                    }
                }
            }
        }

        private void OnIntroComplete()
        {
            if (currentActiveSlideIndex == 0)
            {
                SetPulseColor(cyanPulseColor);
                SetPulsing(true);
            }
        }

        private void OnNavigationUnlocked()
        {
            if (currentActiveSlideIndex >= 2 && currentActiveSlideIndex <= 6 && string.IsNullOrEmpty(PageNavigationController.SelectedCountryCode))
            {
                SetPulsing(false);
                return;
            }

            if (currentActiveSlideIndex == 7)
            {
                TriggerStep8CompletionPulse();
            }
            else
            {
                SetPulseColor(cyanPulseColor);
                SetPulsing(true);
            }
        }

        private void OnNavigationLocked()
        {
            SetPulsing(false);
        }

        private void HandleGlobalButtonClicked()
        {
            // Optional click feedback
        }

        private void OnTourEnded()
        {
            if (PageNavigationController.Instance != null)
            {
                bool isCompleted = PageNavigationController.Instance.IsPageCompleted(currentActiveSlideIndex);
                bool needsInteraction = PageNavigationController.Instance.NeedsInteraction(currentActiveSlideIndex);
                if (isCompleted || !needsInteraction)
                {
                    SetPulsing(true);
                }
            }
        }

        public void SetPulsing(bool active)
        {
            if (GuideTour.IsActive && active)
            {
                active = false;
            }

            if (isPulsing == active) return;
            isPulsing = active;

            for (int i = 0; i < pulseEntries.Count; i++)
            {
                var entry = pulseEntries[i];
                if (entry == null) continue;

                if (entry.containerObj != null)
                {
                    entry.containerObj.SetActive(active);
                    if (active && entry.containerRect != null)
                    {
                        entry.containerRect.localPosition = slideCompletionOverlayPosition;
                        entry.containerRect.anchoredPosition = new Vector2(slideCompletionOverlayPosition.x, slideCompletionOverlayPosition.y);
                        entry.containerObj.transform.SetAsLastSibling();
                    }
                }

                if (!active && entry.buttonHighlightGraphic != null)
                {
                    entry.buttonHighlightGraphic.canvasRenderer.SetAlpha(0f);
                }
            }
        }

        private void Update()
        {
#if UNITY_EDITOR
            UpdateEditorDebug();
#endif

            if (!isPulsing) return;

            float time = Time.unscaledTime;

            float p1 = Mathf.Repeat(time * pulseFrequency, 1f);
            float p2 = Mathf.Repeat(time * pulseFrequency + 0.5f, 1f);

            float grow1 = 4f + p1 * maxGrowPixels;
            float grow2 = 4f + p2 * maxGrowPixels;

            Color c1 = pulseColor;
            c1.a = (1f - p1) * 0.85f;

            Color c2 = pulseColor;
            c2.a = (1f - p2) * 0.70f;

            float ringBreathAlpha = 0.82f + Mathf.Sin(time * 4f) * 0.18f;
            Color ringColor = pulseColor;
            ringColor.a = ringBreathAlpha;

            float buttonFaceAlpha = 0.22f + Mathf.Sin(time * 4.5f) * 0.18f;

            for (int i = 0; i < pulseEntries.Count; i++)
            {
                var entry = pulseEntries[i];
                if (entry == null || entry.buttonRect == null || entry.containerRect == null) continue;

                entry.containerRect.localPosition = slideCompletionOverlayPosition;
                entry.containerRect.anchoredPosition = new Vector2(slideCompletionOverlayPosition.x, slideCompletionOverlayPosition.y);
                entry.containerRect.SetAsLastSibling();

                float btnW = entry.buttonRect.rect.width > 0 ? entry.buttonRect.rect.width : 64f;
                float btnH = entry.buttonRect.rect.height > 0 ? entry.buttonRect.rect.height : 64f;

                if (entry.staticRingRect != null && entry.staticRingImage != null)
                {
                    entry.staticRingRect.sizeDelta = new Vector2(btnW + 8f, btnH + 8f);
                    entry.staticRingImage.color = ringColor;
                }

                if (entry.pulseWave1Rect != null && entry.pulseWave1Image != null)
                {
                    entry.pulseWave1Rect.sizeDelta = new Vector2(btnW + grow1 * 2f, btnH + grow1 * 2f);
                    entry.pulseWave1Image.color = c1;
                }

                if (entry.pulseWave2Rect != null && entry.pulseWave2Image != null)
                {
                    entry.pulseWave2Rect.sizeDelta = new Vector2(btnW + grow2 * 2f, btnH + grow2 * 2f);
                    entry.pulseWave2Image.color = c2;
                }

                if (entry.buttonHighlightGraphic != null)
                {
                    entry.buttonHighlightGraphic.canvasRenderer.SetAlpha(buttonFaceAlpha);
                }
            }
        }

#if UNITY_EDITOR
        private void UpdateEditorDebug()
        {
            if (Input.GetKeyDown(KeyCode.P))
            {
                Debug.Log($"[NextButtonPulse] Debug Key 'P' toggled pulse. Was: {isPulsing}");
                SetPulsing(!isPulsing);
            }
        }
#endif

        private static Sprite CreateProceduralRingSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float center = (size - 1) * 0.5f;
            float outerR = center - 2f;
            float innerR = outerR - 10f;

            Color[] cols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    if (dist >= innerR - 2f && dist <= outerR + 2f)
                    {
                        float alphaOuter = Mathf.Clamp01((outerR + 2f - dist) / 2f);
                        float alphaInner = Mathf.Clamp01((dist - (innerR - 2f)) / 2f);
                        float a = Mathf.Min(alphaOuter, alphaInner);
                        cols[y * size + x] = new Color(1f, 1f, 1f, a);
                    }
                    else
                    {
                        cols[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(32, 32, 32, 32));
        }
    }
}
