using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MHCockpit.ModuleUI;

namespace NationalityMarks.UI
{
    /// <summary>
    /// Adds the same glowing cyan spotlight ring + two expanding wave rings as the
    /// Navigation Capsule Next button around Slide 02's burgerimage icon.
    /// Starts whenever Slide 02 opens, stops on first tap of the icon.
    /// No face flash so the icon stays clear.
    /// </summary>
    [DisallowMultipleComponent]
    public class Slide02ImagePulseController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private ImageSlider imageSlider;
        [SerializeField] private Image targetImage;

        [Header("Spotlight Ring Sprite (Auto-resolved from GuideTour)")]
        [SerializeField] private Sprite spotlightRingSprite;

        [Header("Visual Tuning (Matches Next Button Pulse)")]
        [SerializeField] private Color pulseColor = new Color(0.12f, 0.78f, 0.95f, 1f);
        [SerializeField] private float pulseFrequency = 0.85f;
        [SerializeField] private float maxGrowPixels = 26f;

        private GameObject containerObj;
        private RectTransform containerRect;
        private RectTransform staticRingRect;
        private Image staticRingImage;
        private RectTransform pulseWave1Rect;
        private Image pulseWave1Image;
        private RectTransform pulseWave2Rect;
        private Image pulseWave2Image;

        private bool isPulsing = false;
        private bool hooksInstalled = false;
        private static Sprite cachedFallbackRingSprite;

        private static bool sceneHookRegistered = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterSceneLoadHook()
        {
            if (!sceneHookRegistered)
            {
                sceneHookRegistered = true;
                SceneManager.sceneLoaded -= OnSceneLoaded;
                SceneManager.sceneLoaded += OnSceneLoaded;
            }
            AutoAttachToImageSliders();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            AutoAttachToImageSliders();
        }

        private static void AutoAttachToImageSliders()
        {
            var sliders = FindObjectsByType<ImageSlider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var slider in sliders)
            {
                if (slider != null && slider.GetComponent<Slide02ImagePulseController>() == null)
                {
                    slider.gameObject.AddComponent<Slide02ImagePulseController>();
                }
            }
        }

        private void Awake()
        {
            if (imageSlider == null) imageSlider = GetComponent<ImageSlider>();
            if (targetImage == null) targetImage = GetComponent<Image>();
            ResolveSpotlightSprite();
        }

        private void OnEnable()
        {
            if (imageSlider == null) imageSlider = GetComponent<ImageSlider>();
            if (targetImage == null) targetImage = GetComponent<Image>();

            if (imageSlider != null)
            {
                imageSlider.OnUserInteracted -= DismissPulse;
                imageSlider.OnUserInteracted += DismissPulse;
            }

            InstallInteractionHooks();
            EnsureOverlayCreated();
            SetPulsing(true);
        }

        private void OnDisable()
        {
            if (imageSlider != null)
            {
                imageSlider.OnUserInteracted -= DismissPulse;
            }
            SetPulsing(false);
        }

        private void Start()
        {
            // Retry hook installation in case Step 2 VO overlay buttons were spawned during Start()
            InstallInteractionHooks();
            if (containerObj == null) EnsureOverlayCreated();
            if (isActiveAndEnabled && isPulsing && containerObj != null)
            {
                containerObj.SetActive(true);
            }
        }

        public void DismissPulse()
        {
            SetPulsing(false);
        }

        public void SetPulsing(bool active)
        {
            isPulsing = active;
            if (containerObj != null)
            {
                containerObj.SetActive(active);
            }
        }

        private void InstallInteractionHooks()
        {
            if (hooksInstalled) return;

            if (targetImage != null)
            {
                var btn = targetImage.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveListener(DismissPulse);
                    btn.onClick.AddListener(DismissPulse);
                }
                else
                {
                    AddPointerClickDismiss(targetImage.gameObject);
                }
            }

            hooksInstalled = (targetImage != null);
        }

        private void AddPointerClickDismiss(GameObject go)
        {
            var trigger = go.GetComponent<EventTrigger>();
            if (trigger == null) trigger = go.AddComponent<EventTrigger>();

            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            entry.callback.AddListener(_ => DismissPulse());
            trigger.triggers.Add(entry);
        }

        private void ResolveSpotlightSprite()
        {
            if (spotlightRingSprite != null) return;

            var tour = FindFirstObjectByType<GuideTour>(FindObjectsInactive.Include);
            if (tour != null && tour.ringRound != null)
            {
                spotlightRingSprite = tour.ringRound;
                return;
            }

#if UNITY_EDITOR
            spotlightRingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/New_Ui/CommonUI/Runtime/Sprites/Guide/Spotlight_Ring_Round.png");
            if (spotlightRingSprite == null)
            {
                spotlightRingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/New_UI/CommonUI/Runtime/Sprites/Guide/Spotlight_Ring_Round.png");
            }
            if (spotlightRingSprite != null) return;
#endif

            spotlightRingSprite = GetOrCreateFallbackRingSprite();
        }

        private static Sprite GetOrCreateFallbackRingSprite()
        {
            if (cachedFallbackRingSprite != null) return cachedFallbackRingSprite;

            const int size = 64;
            const int border = 14;
            const float radius = 12f;
            const float thickness = 4f;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = size * 0.5f;
            Vector2 boxHalf = new Vector2(half - radius - 2f, half - radius - 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    Vector2 q = new Vector2(Mathf.Abs(p.x) - boxHalf.x, Mathf.Abs(p.y) - boxHalf.y);
                    float sdf = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude +
                                Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;

                    float alpha = Mathf.Clamp01(1f - Mathf.Abs(sdf) / thickness);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            cachedFallbackRingSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            return cachedFallbackRingSprite;
        }

        private void EnsureOverlayCreated()
        {
            if (containerObj != null || targetImage == null) return;

            var targetRect = targetImage.rectTransform;
            var parentRect = targetRect.parent as RectTransform;
            if (parentRect == null) return;

            ResolveSpotlightSprite();

            containerObj = new GameObject("Slide02_ImagePulseOverlay", typeof(RectTransform));
            containerRect = containerObj.GetComponent<RectTransform>();
            containerRect.SetParent(parentRect, false);
            containerRect.anchorMin = targetRect.anchorMin;
            containerRect.anchorMax = targetRect.anchorMax;
            containerRect.pivot = new Vector2(0.5f, 0.5f);
            containerRect.localScale = Vector3.one;

            staticRingImage = CreateRingLayer("StaticRing", out staticRingRect);
            pulseWave1Image = CreateRingLayer("PulseWave1", out pulseWave1Rect);
            pulseWave2Image = CreateRingLayer("PulseWave2", out pulseWave2Rect);

            // Place above sibling icon/buttons so the ring is never obscured
            containerRect.SetAsLastSibling();

            SyncOverlayPosition();
            containerObj.SetActive(isPulsing);
        }

        private Image CreateRingLayer(string layerName, out RectTransform rt)
        {
            var go = new GameObject(layerName, typeof(RectTransform), typeof(Image));
            rt = go.GetComponent<RectTransform>();
            rt.SetParent(containerRect, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.sprite = spotlightRingSprite;
            img.type = (spotlightRingSprite != null && spotlightRingSprite.border != Vector4.zero)
                ? Image.Type.Sliced
                : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 2f;
            img.raycastTarget = false;
            return img;
        }

        private void SyncOverlayPosition()
        {
            if (targetImage == null || containerRect == null) return;
            var targetRect = targetImage.rectTransform;
            containerRect.position = targetRect.TransformPoint(targetRect.rect.center);
            containerRect.rotation = targetRect.rotation;
        }

        private void Update()
        {
            if (!isPulsing || targetImage == null) return;
            if (containerObj == null)
            {
                EnsureOverlayCreated();
                if (containerObj == null) return;
            }

            if (!containerObj.activeSelf) containerObj.SetActive(true);
            SyncOverlayPosition();

            float time = Time.unscaledTime;
            float p1 = Mathf.Repeat(time * pulseFrequency, 1f);
            float p2 = Mathf.Repeat(time * pulseFrequency + 0.5f, 1f);

            float grow1 = 4f + p1 * maxGrowPixels;
            float grow2 = 4f + p2 * maxGrowPixels;

            Color c1 = pulseColor;
            c1.a = (1f - p1) * 0.85f;

            Color c2 = pulseColor;
            c2.a = (1f - p2) * 0.70f;

            Color ringColor = pulseColor;
            ringColor.a = 0.82f + Mathf.Sin(time * 4f) * 0.18f;

            var rect = targetImage.rectTransform.rect;
            float w = rect.width > 0f ? rect.width : 400f;
            float h = rect.height > 0f ? rect.height : 250f;

            if (staticRingRect != null && staticRingImage != null)
            {
                staticRingRect.sizeDelta = new Vector2(w + 8f, h + 8f);
                staticRingImage.color = ringColor;
            }

            if (pulseWave1Rect != null && pulseWave1Image != null)
            {
                pulseWave1Rect.sizeDelta = new Vector2(w + grow1 * 2f, h + grow1 * 2f);
                pulseWave1Image.color = c1;
            }

            if (pulseWave2Rect != null && pulseWave2Image != null)
            {
                pulseWave2Rect.sizeDelta = new Vector2(w + grow2 * 2f, h + grow2 * 2f);
                pulseWave2Image.color = c2;
            }
        }
    }
}
