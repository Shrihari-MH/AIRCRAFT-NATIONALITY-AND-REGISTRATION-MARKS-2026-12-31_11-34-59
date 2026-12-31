using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Page-specific flow:
/// page loads -> camera moves + VO plays (drag locked) -> drag UI text onto 3D collider
/// -> world panel (dropped text + slider) appears -> slider sets font size -> at target, Next unlocks.
/// Text = SelectedCountryCode + " - " + suffix (e.g. "YA - ABC").
public class PageDragSliderManager : MonoBehaviour
{
    [Header("Page")]
    [SerializeField] private int pageIndex = 4;

    [Header("Camera")]
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private Transform cameraFocusPoint;
    [SerializeField] private float cameraMoveDuration = 1f;

    [Header("Draggable (screen canvas)")]
    [SerializeField] private RectTransform draggable;
    [SerializeField] private TMP_Text draggableText;

    [Header("Drop Target (3D)")]
    [SerializeField] private Collider dropCollider;

    [Header("Highlight While Dragging")]
    [Tooltip("Object whose material changes. Leave empty to use the drop collider's object.")]
    [SerializeField] private GameObject highlightTarget;
    [SerializeField] private Material highlightMaterial;
    [SerializeField] private bool highlightChildren = true;

    [Header("Persistence")]
    [Tooltip("If true, once the drop is correct the dropped text / slider / panel are NOT hidden when leaving the page, " +
             "and revisiting the page keeps the completed state (no reset, no camera/VO replay).")]
    [SerializeField] private bool keepCompletedState = true;

    [Header("World Panel (shown after correct drop)")]
    [SerializeField] private GameObject worldPanel;
    [SerializeField] private TMP_Text droppedText;
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text sliderValueText; // child of slider

    [Header("Text")]
    [SerializeField] private string suffix = "ABC";
    [SerializeField] private string fallbackCode = "--";

    [Header("Slider = Font Size")]
    [SerializeField] private float minSize = 10f;
    [SerializeField] private float maxSize = 60f;
    [SerializeField] private float startSize = 10f;   // must not equal target
    [Tooltip("Minimum slider value to unlock Next and turn text green (e.g. 30 for steps 5 & 6, 50 for step 7).")]
    [SerializeField] private int targetMinSize = 30;
    [Tooltip("Maximum slider value to unlock Next and turn text green (e.g. 40 for steps 5 & 6, 60 for step 7).")]
    [SerializeField] private int targetMaxSize = 40;
    [SerializeField, HideInInspector] private int targetSize = 30;
    [SerializeField] private Color targetColor = Color.green;
    [Tooltip("Real TMP font size the dropped text has when the slider is at targetMinSize. Other values scale proportionally (world-canvas friendly).")]
    [SerializeField] private float fontSizeAtTarget = 0.5f;

    [Header("Voiceover")]
    [SerializeField] private AudioSource voAudioSource;
    [SerializeField] private AudioClip welcomeClip;
    [Tooltip("Plays once on a correct drop (uses the same Voiceover Audio Source). Leave empty for none.")]
    [SerializeField] private AudioClip correctDropClip;
    [SerializeField] private Button skipButton;

    [Header("Voiceover Events")]
    public UnityEngine.Events.UnityEvent onVoiceoverEnd;

    public AudioSource VoAudioSource => voAudioSource;
    public int PageIndex => pageIndex;

    private bool _active, _camMoving, _voPlaying, _completed;
    private Coroutine _camRoutine, _voRoutine, _returnRoutine;
    private Vector2 _startAnchored;
    private Transform _startParent;
    private Vector2 _grabOffset;
    private Color _labelNormalColor;
    private bool _initDone;
    private Renderer[] _hlRenderers;
    private Material[][] _origMats;

    private bool CanDrag => _active && !_camMoving && !_voPlaying && !_completed;

    public bool IsTargetReached(int v)
    {
        int min = targetMinSize > 0 ? targetMinSize : targetSize;
        int max = targetMaxSize >= min ? targetMaxSize : min;
        return v >= min && v <= max;
    }

    // ---------------------------------------------------------
    private void Awake()
    {
        if (sceneCamera == null) sceneCamera = Camera.main;

        if (targetMinSize <= 0) targetMinSize = targetSize > 0 ? targetSize : 30;
        if (targetMaxSize < targetMinSize) targetMaxSize = targetMinSize;

        if (draggable != null)
        {
            _startAnchored = draggable.anchoredPosition;
            _startParent = draggable.parent;
            var relay = draggable.GetComponent<DragRelay>();
            if (relay == null) relay = draggable.gameObject.AddComponent<DragRelay>();
            relay.owner = this;
        }

        if (slider != null)
        {
            slider.wholeNumbers = true;
            slider.minValue = minSize;
            slider.maxValue = maxSize;
        }
        if (sliderValueText != null) _labelNormalColor = sliderValueText.color;
        if (droppedText != null) droppedText.enableAutoSizing = false;
        GameObject hl = highlightTarget != null ? highlightTarget
                      : (dropCollider != null ? dropCollider.gameObject : null);
        if (hl != null)
        {
            _hlRenderers = highlightChildren ? hl.GetComponentsInChildren<Renderer>(true)
                                             : hl.GetComponents<Renderer>();
            _origMats = new Material[_hlRenderers.Length][];
            for (int i = 0; i < _hlRenderers.Length; i++)
                _origMats[i] = _hlRenderers[i].sharedMaterials;
        }
        _initDone = true;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (targetMinSize <= 0) targetMinSize = targetSize > 0 ? targetSize : 30;
        if (targetMaxSize < targetMinSize) targetMaxSize = targetMinSize;
        targetSize = targetMinSize;
    }
#endif

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += HandlePageChanged;
        if (slider != null) slider.onValueChanged.AddListener(OnSliderChanged);

        if (_initDone && PageNavigationController.Instance != null &&
            PageNavigationController.CurrentIndex == pageIndex)
            EnterPage();
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;
        if (slider != null) slider.onValueChanged.RemoveListener(OnSliderChanged);
        LeavePage();
    }

    private void HandlePageChanged(int index)
    {
        if (index == pageIndex) EnterPage();
        else if (_active) LeavePage();
    }

    // ---------------------------------------------------------
    // ENTER / LEAVE
    // ---------------------------------------------------------
    private void EnterPage()
    {
        if (keepCompletedState && _completed)
        {
            // Already solved earlier: leave everything as it is, just restore the nav lock state.
            _active = true;
            if (slider != null)
            {
                slider.minValue = minSize;
                slider.maxValue = maxSize;
                if (IsTargetReached(Mathf.RoundToInt(slider.value)))
                    PageNavigationController.RequestNavigationUnlock();
                else
                    PageNavigationController.RequestNavigationLock();
            }
            return;
        }

        StopAllCoroutines();
        _active = true;
        _completed = false;
        RestoreMaterials();
        _camMoving = false;
        _voPlaying = false;

        // Texts (built here, so nothing can leave them empty)
        string code = PageNavigationController.SelectedCountryCode;
        if (string.IsNullOrEmpty(code))
        {
            code = fallbackCode;
            Debug.LogWarning("[PageDragSliderManager] No country selected on page 2, using fallback.");
        }
        string full = code + " - " + suffix;
        if (draggableText != null) draggableText.text = full;
        if (droppedText != null) droppedText.text = full;

        // Draggable back to start
        if (draggable != null)
        {
            draggable.SetParent(_startParent, false);
            draggable.anchoredPosition = _startAnchored;
            draggable.gameObject.SetActive(true);
        }

        // World panel, slider and dropped text hidden until correct drop
        HideWorldObjects();

        // Slider reset (label + color) without triggering unlock
        if (slider != null)
        {
            slider.minValue = minSize;
            slider.maxValue = maxSize;
            slider.SetValueWithoutNotify(Mathf.Clamp(startSize, minSize, maxSize));
            RefreshSliderVisuals(slider.value);
        }

        // Next locked until slider hits target
        PageNavigationController.RequestNavigationLock();

        // Show skip button while camera or VO is playing
        GlobalSkipButtonController.Show(SkipVO);

        // Camera + VO
        if (cameraFocusPoint != null) _camRoutine = StartCoroutine(MoveCamera());
        else _camMoving = false;

        StartVO();
    }

    private void LeavePage()
    {
        bool wasSequenceActive = _camMoving || _voPlaying;
        _active = false;
        RestoreMaterials();
        StopAllCoroutines();
        _camMoving = false;
        if (_voPlaying && voAudioSource != null && voAudioSource.clip == welcomeClip)
        {
            voAudioSource.Stop();
        }
        _voPlaying = false;
        if (wasSequenceActive)
        {
            GlobalSkipButtonController.Hide();
        }
        if (keepCompletedState && _completed) return; // leave dropped text / slider / panel visible

        if (draggable != null) draggable.gameObject.SetActive(false);
        HideWorldObjects();
    }

    // ---------------------------------------------------------
    // CAMERA
    // ---------------------------------------------------------
    private IEnumerator MoveCamera()
    {
        _camMoving = true;
        Transform cam = sceneCamera.transform;
        Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
        float t = 0f;
        while (t < cameraMoveDuration)
        {
            t += Time.deltaTime;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, cameraMoveDuration)));
            cam.position = Vector3.Lerp(p0, cameraFocusPoint.position, e);
            cam.rotation = Quaternion.Slerp(r0, cameraFocusPoint.rotation, e);
            yield return null;
        }
        cam.SetPositionAndRotation(cameraFocusPoint.position, cameraFocusPoint.rotation);
        _camMoving = false;
        _camRoutine = null;
        CheckSequenceFinished();
    }

    // ---------------------------------------------------------
    // VOICEOVER
    // ---------------------------------------------------------
    private void StartVO()
    {
        if (welcomeClip == null || voAudioSource == null) 
        { 
            _voPlaying = false; 
            CheckSequenceFinished();
            return; 
        }
        _voPlaying = true;
        voAudioSource.clip = welcomeClip;
        voAudioSource.Play();
        _voRoutine = StartCoroutine(VORoutine(welcomeClip.length));
    }

    private IEnumerator VORoutine(float len)
    {
        yield return new WaitForSeconds(len);
        _voPlaying = false;
        _voRoutine = null;
        onVoiceoverEnd?.Invoke();
        CheckSequenceFinished();
    }

    public void SkipVO()
    {
        if (!_active) return;

        if (_camRoutine != null)
        {
            StopCoroutine(_camRoutine);
            _camRoutine = null;
        }
        if (cameraFocusPoint != null && sceneCamera != null)
        {
            sceneCamera.transform.SetPositionAndRotation(cameraFocusPoint.position, cameraFocusPoint.rotation);
        }
        _camMoving = false;

        if (_voRoutine != null)
        {
            StopCoroutine(_voRoutine);
            _voRoutine = null;
        }
        if (voAudioSource != null) voAudioSource.Stop();
        _voPlaying = false;

        onVoiceoverEnd?.Invoke();
        GlobalSkipButtonController.Hide();
    }

    private void CheckSequenceFinished()
    {
        if (!_camMoving && !_voPlaying)
        {
            GlobalSkipButtonController.Hide();
        }
    }

    // ---------------------------------------------------------
    // DRAG (called by DragRelay)
    // ---------------------------------------------------------
    private Camera UICam()
    {
        Canvas c = draggable.GetComponentInParent<Canvas>();
        if (c == null) return null;
        c = c.rootCanvas;
        return c.renderMode == RenderMode.ScreenSpaceOverlay ? null : (c.worldCamera != null ? c.worldCamera : sceneCamera);
    }

    internal void DragBegin(PointerEventData e)
    {
        if (!CanDrag) return;
        if (_returnRoutine != null) StopCoroutine(_returnRoutine);
        draggable.SetAsLastSibling();
        ApplyHighlight();
        var parent = draggable.parent as RectTransform;
        _grabOffset = Vector2.zero;
        if (parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, UICam(), out Vector2 local))
            _grabOffset = draggable.anchoredPosition - local;
    }

    internal void Drag(PointerEventData e)
    {
        if (!CanDrag) return;
        var parent = draggable.parent as RectTransform;
        if (parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, UICam(), out Vector2 local))
            draggable.anchoredPosition = local + _grabOffset;
    }

    internal void DragEnd(PointerEventData e)
    {
        if (!CanDrag) return;
        RestoreMaterials();
        if (HitDropCollider(e.position)) CorrectDrop();
        else _returnRoutine = StartCoroutine(ReturnToStart());
    }

    private bool HitDropCollider(Vector2 screenPos)
    {
        if (sceneCamera == null || dropCollider == null) return false;
        Ray ray = sceneCamera.ScreenPointToRay(screenPos);
        foreach (RaycastHit h in Physics.RaycastAll(ray, Mathf.Infinity, ~0, QueryTriggerInteraction.Collide))
        {
            if (h.collider == dropCollider || h.collider.transform.IsChildOf(dropCollider.transform))
                return true;
        }
        return false;
    }

    private IEnumerator ReturnToStart()
    {
        Vector2 from = draggable.anchoredPosition;
        float t = 0f;
        while (t < 0.15f)
        {
            t += Time.deltaTime;
            draggable.anchoredPosition = Vector2.Lerp(from, _startAnchored, Mathf.SmoothStep(0f, 1f, t / 0.15f));
            yield return null;
        }
        draggable.anchoredPosition = _startAnchored;
    }

    // ---------------------------------------------------------
    // CORRECT DROP + SLIDER
    // ---------------------------------------------------------
    private void HideWorldObjects()
    {
        if (slider != null) slider.gameObject.SetActive(false);
        if (droppedText != null) droppedText.gameObject.SetActive(false);
        if (sliderValueText != null) sliderValueText.gameObject.SetActive(false);
        if (worldPanel != null) worldPanel.SetActive(false);
    }

    private void ApplyHighlight()
    {
        if (highlightMaterial == null || _hlRenderers == null) return;
        for (int i = 0; i < _hlRenderers.Length; i++)
        {
            if (_hlRenderers[i] == null) continue;
            var mats = new Material[_origMats[i].Length];
            for (int m = 0; m < mats.Length; m++) mats[m] = highlightMaterial;
            _hlRenderers[i].sharedMaterials = mats;
        }
    }

    private void RestoreMaterials()
    {
        if (_hlRenderers == null || _origMats == null) return;
        for (int i = 0; i < _hlRenderers.Length; i++)
            if (_hlRenderers[i] != null) _hlRenderers[i].sharedMaterials = _origMats[i];
    }

    // Enables the object AND any inactive parents (SetActive on a parent
    // does not wake children that were switched off individually).
    private static void Show(GameObject go)
    {
        if (go == null) return;
        for (Transform t = go.transform; t != null; t = t.parent)
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
    }

    private void CorrectDrop()
    {
        _completed = true;
        draggable.gameObject.SetActive(false);

        if (correctDropClip != null && voAudioSource != null)
        {
            voAudioSource.Stop();
            voAudioSource.clip = correctDropClip;
            voAudioSource.Play();
        }

        if (worldPanel == null)
            Debug.LogWarning("[PageDragSliderManager] World Panel is not assigned!");
        Show(worldPanel);
        if (droppedText != null) Show(droppedText.gameObject);
        if (slider != null)
        {
            slider.minValue = minSize;
            slider.maxValue = maxSize;
            Show(slider.gameObject);
        }
        if (sliderValueText != null) Show(sliderValueText.gameObject);
        if (slider != null) OnSliderChanged(slider.value); // applies size, checks target

        // Force TMP to build its mesh now (text was set while the canvas was off)
        Canvas.ForceUpdateCanvases();
        if (droppedText != null) droppedText.ForceMeshUpdate();
        if (sliderValueText != null) sliderValueText.ForceMeshUpdate();
    }

    private void OnSliderChanged(float value)
    {
        if (!_active || !_completed) return; // ignore slider until dropped
        RefreshSliderVisuals(value);

        if (IsTargetReached(Mathf.RoundToInt(value)))
            PageNavigationController.RequestNavigationUnlock();
        else
            PageNavigationController.RequestNavigationLock();
    }

    // Slider value -> real font size. At targetMinSize it equals fontSizeAtTarget; other values scale proportionally.
    private float ToFontSize(float v)
    {
        int baseSize = targetMinSize > 0 ? targetMinSize : targetSize;
        return v * (fontSizeAtTarget / Mathf.Max(1, baseSize));
    }

    private void RefreshSliderVisuals(float value)
    {
        int v = Mathf.RoundToInt(value);
        if (droppedText != null)
        {
            droppedText.fontSize = ToFontSize(v);
            Debug.Log("[PageDragSliderManager] '" + name + "' slider " + v +
                      " -> fontSize " + droppedText.fontSize +
                      " on text '" + droppedText.name + "' (atTarget=" + fontSizeAtTarget + ")");
        }
        if (sliderValueText != null)
        {
            sliderValueText.text = v.ToString();
            sliderValueText.color = IsTargetReached(v) ? targetColor : _labelNormalColor;
        }
    }

    // ---------------------------------------------------------
    // Tiny relay so the draggable receives drag events
    // ---------------------------------------------------------
    public class DragRelay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal PageDragSliderManager owner;
        public void OnBeginDrag(PointerEventData e) { if (owner != null) owner.DragBegin(e); }
        public void OnDrag(PointerEventData e) { if (owner != null) owner.Drag(e); }
        public void OnEndDrag(PointerEventData e) { if (owner != null) owner.DragEnd(e); }
    }
}
