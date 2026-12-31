using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

public class ScreenToWorldSnapManager : MonoBehaviour
{
    // =========================================================
    // DRAGGABLES AND SNAP TARGETS
    // =========================================================

    [Header("Index-Paired Lists")]
    public List<RectTransform> draggables = new List<RectTransform>();

    [Tooltip("Six entries — all pointing at the SAME target RectTransform if " +
             "there is only one drop zone in the scene.")]
    public List<RectTransform> snapTargets = new List<RectTransform>();


    // =========================================================
    // OBJECT TO HIDE AFTER CORRECT DROP
    // =========================================================

    [Header("OBJECT TO HIDE AFTER CORRECT DROP")]
    public List<GameObject> objectsToHide = new List<GameObject>();


    // =========================================================
    // PLACED IMAGES
    // =========================================================

    [Header("Placed Images (Optional)")]
    public List<GameObject> placedImages = new List<GameObject>();


    // =========================================================
    // SLIDERS
    // =========================================================

    [Header("Slider To Show After Correct Drop")]
    public List<GameObject> slidersToShow = new List<GameObject>();

    public bool hideAllSlidersAtStart = true;


    // =========================================================
    // WRONG EXPLANATION PANELS (Index-Paired)
    // =========================================================

    [Header("Wrong Explanation Panels (Index-Paired)")]
    [Tooltip("One panel per draggable. Index must match the draggables list. " +
             "The correct draggable's slot can be left null. " +
             "Shown on wrong drop, hidden when the wrong VO finishes.")]
    public List<GameObject> wrongExplanationPanels = new List<GameObject>();


    // =========================================================
    // AUDIO + DRAG COMBINED UNLOCK
    // =========================================================

    //[Header("Audio + Drag Combined Unlock")]
    //[SerializeField] private QuestionAudioPlayer questionAudioPlayer;


    // =========================================================
    // CORRECT ANSWER
    // =========================================================

    [Header("Correct Answer")]
    [Tooltip("Index into the Draggables list of the ONE draggable that is the " +
             "correct answer. All other draggables are treated as wrong.")]
    [SerializeField] private int correctDraggableIndex = 0;


    // =========================================================
    // VOICEOVER
    // =========================================================

    [Header("Voiceover")]
    [Tooltip("AudioSource used for all narration on this slide. " +
             "2D, Play On Awake off, Loop off.")]
    [SerializeField] private AudioSource voiceoverAudioSource;
    public AudioSource VoiceoverAudioSource => voiceoverAudioSource;

    [Tooltip("Welcome narration that plays when this page loads.")]
    [SerializeField] private AudioClip welcomeVoiceoverClip;

    [Tooltip("Plays when the correct draggable is dropped on the target.")]
    [SerializeField] private AudioClip correctVoiceoverClip;

    [Tooltip("Plays on any wrong drop — any of the wrong draggables.")]
    [SerializeField] private AudioClip wrongVoiceoverClip;

    [Tooltip("Optional. Any AudioSources listed here get stopped the moment a new " +
             "drop VO starts (e.g. a page-level QuestionAudioPlayer).")]
    [SerializeField]
    private List<AudioSource> otherAudioSourcesToInterrupt =
        new List<AudioSource>();


    // =========================================================
    // WELCOME VO SETTINGS
    // =========================================================

    [Header("Welcome Voiceover")]
    [Tooltip("Page index this slide lives on. Welcome VO plays on arrival here.")]
    [SerializeField] private int welcomePageIndex = 3;
    public int WelcomePageIndex => welcomePageIndex;

    [Tooltip("Skip button shown ONLY while the welcome VO plays. " +
             "Clicking it behaves exactly like the VO finishing naturally.")]
    [SerializeField] private UnityEngine.UI.Button welcomeSkipButton;

    [Tooltip("If true, the welcome VO only plays on the first visit to this page " +
             "during a session. Set false to replay on every visit.")]
    [SerializeField] private bool welcomeVoiceoverFirstVisitOnly = true;

    private bool _welcomeVoiceoverHasPlayed;


    // =========================================================
    // DROP EVENTS
    // =========================================================

    [Header("Drop Events")]
    [Tooltip("Fires IMMEDIATELY when the correct draggable lands on the target " +
             "(before the correct VO plays).")]
    public UnityEvent onCorrectDropImmediate;

    [Tooltip("Fires when the correct VO finishes. Navigation is unlocked at " +
             "the same moment, automatically.")]
    public UnityEvent onCorrectVoiceoverEnd;

    [Tooltip("Fires IMMEDIATELY on ANY wrong drop, regardless of which wrong " +
             "draggable was dropped.")]
    public UnityEvent onWrongDropImmediate;

    [Tooltip("Fires when the wrong VO finishes. The active wrong explanation " +
             "panel is hidden at the same moment, automatically.")]
    public UnityEvent onWrongVoiceoverEnd;

    [Tooltip("Fires when the welcome VO finishes (naturally or via Skip).")]
    public UnityEvent onWelcomeVoiceoverEnd;


    // =========================================================
    // CAMERA FOCUS POINTS
    // =========================================================

    [Header("Camera Focus Points (Optional, Index-Paired)")]
    public Camera sceneCamera;

    public List<Transform> cameraFocusPoints = new List<Transform>();

    public float cameraMoveDuration = 0.6f;

    public bool matchFocusPointRotation = true;

    public bool interruptCameraOnNewFocus = true;

    public List<Behaviour> cameraControllersToDisable = new List<Behaviour>();

    private Coroutine _cameraMoveCoroutine;
    private CameraAnimHost _coroutineHost;


    private MonoBehaviour GetCoroutineHost()
    {
        if (_coroutineHost != null) return _coroutineHost;

        if (sceneCamera == null) sceneCamera = Camera.main;

        if (sceneCamera != null)
        {
            _coroutineHost = sceneCamera.GetComponent<CameraAnimHost>();
            if (_coroutineHost == null)
                _coroutineHost = sceneCamera.gameObject.AddComponent<CameraAnimHost>();
        }

        return _coroutineHost;
    }


    // =========================================================
    // CANVAS
    // =========================================================

    [Header("Parent Canvas")]
    public Canvas canvas;


    // =========================================================
    // SNAP ANIMATION
    // =========================================================

    [Header("Snap Animation")]
    public float snapAnimDuration = 0.15f;


    // =========================================================
    // EVENTS
    // =========================================================

    [Header("Events")]
    public UnityEngine.Events.UnityEvent OnAllSnappedUnityEvent;

    public event Action OnAllSnapped;


    // =========================================================
    // INTERNAL DRAG STATE
    // =========================================================

    private class DragState
    {
        public RectTransform rect;
        public RectTransform correctTarget;

        public Vector2 originalAnchoredPos;
        public Transform originalParent;
        public int originalSiblingIndex;

        public bool isLocked;

        public CanvasGroup canvasGroup;
        public DragHandler handler;

        public GameObject placedImage;
        public GameObject objectToHide;
        public GameObject sliderToShow;
        public GameObject wrongPanel;

        public Transform cameraFocusPoint;

        public Vector2 grabOffset;
    }

    private readonly Dictionary<RectTransform, DragState> _states =
        new Dictionary<RectTransform, DragState>();

    private int _correctSnapCount = 0;
    private bool _allSnappedFired = false;

    // Voiceover runtime
    private Coroutine voiceoverRoutine;
    private bool _isVoiceoverPlaying;
    public bool IsVoiceoverPlaying => _isVoiceoverPlaying;

    private bool _isWelcomeVoiceoverPlaying;
    public bool IsWelcomeVoiceoverPlaying => _isWelcomeVoiceoverPlaying;

    // Which wrong panel is currently showing (-1 = none)
    private int _activeWrongPanelIndex = -1;

    // Once the correct answer is placed, everything locks.
    private bool _correctAnswerPlaced;

    // Reusable delegate slot for the current VO's end callback
    private UnityEvent _currentVoiceoverEndEvent;
    private bool _currentVoiceoverUnlocksNav;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (sceneCamera == null) sceneCamera = Camera.main;

        SetupAll();

        // Hide all wrong panels at startup
        HideAllWrongPanels();
    }


    // =========================================================
    // PAGE HANDLING
    // =========================================================

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += HandlePageChanged;

        // If we were activated while already on the welcome page, play now.
        if (PageNavigationController.Instance != null &&
            PageNavigationController.CurrentIndex == welcomePageIndex)
        {
            PlayWelcomeVoiceover();
        }
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;
        if (_isWelcomeVoiceoverPlaying)
        {
            FinishWelcomeVoiceover();
        }
    }

    private void HandlePageChanged(int pageIndex)
    {
        if (pageIndex != welcomePageIndex)
        {
            if (_isWelcomeVoiceoverPlaying)
            {
                FinishWelcomeVoiceover();
            }
            return;
        }

        if (welcomeVoiceoverFirstVisitOnly && _welcomeVoiceoverHasPlayed) return;

        PlayWelcomeVoiceover();
    }


    // =========================================================
    // SETUP ALL DRAGGABLES
    // =========================================================

    private void SetupAll()
    {
        if (draggables.Count != snapTargets.Count)
        {
            Debug.LogError(
                "[ScreenToWorldSnapManager] " +
                "Draggables and Snap Targets count must match."
            );
        }

        int count = Mathf.Min(draggables.Count, snapTargets.Count);

        for (int i = 0; i < count; i++)
        {
            RectTransform draggable = draggables[i];
            RectTransform target = snapTargets[i];

            if (draggable == null || target == null)
            {
                Debug.LogWarning(
                    "[ScreenToWorldSnapManager] Null entry at index " + i
                );
                continue;
            }

            DragState state = new DragState();

            state.rect = draggable;
            state.correctTarget = target;
            state.originalAnchoredPos = draggable.anchoredPosition;
            state.originalParent = draggable.parent;
            state.originalSiblingIndex = draggable.GetSiblingIndex();
            state.isLocked = false;

            CanvasGroup canvasGroup = draggable.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = draggable.gameObject.AddComponent<CanvasGroup>();
            state.canvasGroup = canvasGroup;

            DragHandler handler = draggable.GetComponent<DragHandler>();
            if (handler == null)
                handler = draggable.gameObject.AddComponent<DragHandler>();
            handler.Init(this, draggable);
            state.handler = handler;

            if (i < objectsToHide.Count && objectsToHide[i] != null)
                state.objectToHide = objectsToHide[i];

            if (i < placedImages.Count && placedImages[i] != null)
            {
                state.placedImage = placedImages[i];
                state.placedImage.SetActive(false);
            }

            if (i < slidersToShow.Count && slidersToShow[i] != null)
            {
                state.sliderToShow = slidersToShow[i];
                if (hideAllSlidersAtStart)
                    state.sliderToShow.SetActive(false);
            }

            if (i < wrongExplanationPanels.Count && wrongExplanationPanels[i] != null)
                state.wrongPanel = wrongExplanationPanels[i];

            if (i < cameraFocusPoints.Count && cameraFocusPoints[i] != null)
                state.cameraFocusPoint = cameraFocusPoints[i];

            _states[draggable] = state;
        }
    }


    // =========================================================
    // HANDLE DROP
    // =========================================================

    internal void HandleDrop(RectTransform draggedRect, PointerEventData eventData)
    {
        if (_isVoiceoverPlaying) return;
        if (_isWelcomeVoiceoverPlaying) return;
        if (_correctAnswerPlaced) return;

        if (!_states.TryGetValue(draggedRect, out DragState state)) return;
        if (state.isLocked) return;

        RectTransform hitTarget = FindTargetUnderPointer(draggedRect, eventData);

        bool isCorrectAnswer =
            correctDraggableIndex >= 0 &&
            correctDraggableIndex < draggables.Count &&
            draggedRect == draggables[correctDraggableIndex] &&
            hitTarget != null &&
            hitTarget == state.correctTarget;

        if (isCorrectAnswer)
        {
            SnapCorrect(state);
            _correctAnswerPlaced = true;
            PlayCorrectVoiceover();
        }
        else
        {
            // Find which draggable was dropped so we can show its panel
            int droppedIndex = draggables.IndexOf(draggedRect);
            SnapBack(state);
            PlayWrongVoiceover(droppedIndex);
        }
    }


    // =========================================================
    // WELCOME VOICEOVER
    // =========================================================

    public void PlayWelcomeVoiceover()
    {
        // Stop whatever's playing (a drop VO can't be, but be safe)
        StopVoiceover();

        if (welcomeVoiceoverClip == null || voiceoverAudioSource == null)
        {
            // Nothing to play — fire end so nothing blocks
            _isWelcomeVoiceoverPlaying = false;
            onWelcomeVoiceoverEnd?.Invoke();
            return;
        }

        _isWelcomeVoiceoverPlaying = true;
        _welcomeVoiceoverHasPlayed = true;

        GlobalSkipButtonController.Show(SkipWelcomeVoiceover);

        voiceoverAudioSource.clip = welcomeVoiceoverClip;
        voiceoverAudioSource.Play();

        StartCoroutine(WelcomeVoiceoverRoutine(welcomeVoiceoverClip.length));
    }

    public void SkipWelcomeVoiceover()
    {
        // Behave identically to natural end
        FinishWelcomeVoiceover();
    }

    private IEnumerator WelcomeVoiceoverRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        FinishWelcomeVoiceover();
    }

    private void FinishWelcomeVoiceover()
    {
        StopCoroutine(nameof(WelcomeVoiceoverRoutine));

        if (voiceoverAudioSource != null)
            voiceoverAudioSource.Stop();

        _isWelcomeVoiceoverPlaying = false;

        // Snap camera immediately to target position if still moving
        if (GlobalCameraController.Instance != null)
        {
            GlobalCameraController.Instance.SnapToTarget();
        }

        GlobalSkipButtonController.Hide();

        onWelcomeVoiceoverEnd?.Invoke();
    }


    // =========================================================
    // DROP VOICEOVER
    // =========================================================

    private void PlayCorrectVoiceover()
    {
        onCorrectDropImmediate?.Invoke();
        PageNavigationController.RequestNavigationUnlock();
        StartVoiceover(
            correctVoiceoverClip,
            onCorrectVoiceoverEnd,
            unlocksNav: true,
            wrongPanelIndex: -1
        );
    }

    private void PlayWrongVoiceover(int droppedDraggableIndex)
    {
        onWrongDropImmediate?.Invoke();

        // Hide every panel first, then show the one matching the dropped draggable
        HideAllWrongPanels();

        if (droppedDraggableIndex >= 0 &&
            droppedDraggableIndex < draggables.Count &&
            _states.TryGetValue(draggables[droppedDraggableIndex], out DragState state) &&
            state.wrongPanel != null)
        {
            state.wrongPanel.SetActive(true);
            _activeWrongPanelIndex = droppedDraggableIndex;
        }
        else
        {
            _activeWrongPanelIndex = -1;
        }

        StartVoiceover(
            wrongVoiceoverClip,
            onWrongVoiceoverEnd,
            unlocksNav: false,
            wrongPanelIndex: _activeWrongPanelIndex
        );
    }

    private void StartVoiceover(
        AudioClip clip,
        UnityEvent onEnd,
        bool unlocksNav,
        int wrongPanelIndex)
    {
        StopVoiceover();

        // Stop external audio sources
        if (otherAudioSourcesToInterrupt != null)
        {
            for (int i = 0; i < otherAudioSourcesToInterrupt.Count; i++)
            {
                if (otherAudioSourcesToInterrupt[i] != null)
                    otherAudioSourcesToInterrupt[i].Stop();
            }
        }

        // No clip? Fire end immediately.
        if (clip == null || voiceoverAudioSource == null)
        {
            _isVoiceoverPlaying = false;
            onEnd?.Invoke();

            if (unlocksNav)
                PageNavigationController.RequestNavigationUnlock();

            if (wrongPanelIndex >= 0)
                HideWrongPanel(wrongPanelIndex);

            return;
        }

        _isVoiceoverPlaying = true;
        _currentVoiceoverEndEvent = onEnd;
        _currentVoiceoverUnlocksNav = unlocksNav;

        voiceoverAudioSource.clip = clip;
        voiceoverAudioSource.Play();

        voiceoverRoutine = StartCoroutine(
            VoiceoverRoutine(clip.length, onEnd, unlocksNav, wrongPanelIndex)
        );
    }

    private IEnumerator VoiceoverRoutine(
        float duration,
        UnityEvent onEnd,
        bool unlocksNav,
        int wrongPanelIndex)
    {
        yield return new WaitForSeconds(duration);

        voiceoverRoutine = null;
        _isVoiceoverPlaying = false;
        _currentVoiceoverEndEvent = null;

        onEnd?.Invoke();

        if (unlocksNav)
            PageNavigationController.RequestNavigationUnlock();

        // Auto-hide the wrong explanation panel when its VO finishes
        if (wrongPanelIndex >= 0)
            HideWrongPanel(wrongPanelIndex);
    }

    private void StopVoiceover()
    {
        if (voiceoverRoutine != null)
        {
            StopCoroutine(voiceoverRoutine);
            voiceoverRoutine = null;
        }

        if (voiceoverAudioSource != null)
            voiceoverAudioSource.Stop();

        _isVoiceoverPlaying = false;
        _currentVoiceoverEndEvent = null;
    }

    private void HideWrongPanel(int index)
    {
        if (index < 0 || index >= draggables.Count) return;

        if (_states.TryGetValue(draggables[index], out DragState state) &&
            state.wrongPanel != null)
        {
            state.wrongPanel.SetActive(false);
        }

        if (_activeWrongPanelIndex == index)
            _activeWrongPanelIndex = -1;
    }

    private void HideAllWrongPanels()
    {
        for (int i = 0; i < draggables.Count; i++)
            HideWrongPanel(i);

        _activeWrongPanelIndex = -1;
    }


    // =========================================================
    // RESOLVE CAMERA
    // =========================================================

    private Camera ResolveCameraFor(RectTransform rect, PointerEventData eventData)
    {
        Canvas rectCanvas = rect.GetComponentInParent<Canvas>();

        if (rectCanvas == null) return ResolveCamera(eventData);

        if (rectCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        if (rectCanvas.renderMode == RenderMode.WorldSpace)
            return rectCanvas.worldCamera != null ? rectCanvas.worldCamera : Camera.main;

        return rectCanvas.worldCamera != null ? rectCanvas.worldCamera : ResolveCamera(eventData);
    }

    private Camera ResolveCamera(PointerEventData eventData)
    {
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        if (eventData != null && eventData.pressEventCamera != null) return eventData.pressEventCamera;
        if (canvas != null) return canvas.worldCamera;
        return null;
    }


    // =========================================================
    // FIND TARGET UNDER POINTER
    // =========================================================

    private RectTransform FindTargetUnderPointer(RectTransform draggedRect, PointerEventData eventData)
    {
        for (int i = 0; i < snapTargets.Count; i++)
        {
            RectTransform target = snapTargets[i];
            if (target == null) continue;

            Camera targetCamera = ResolveCameraFor(target, eventData);

            bool inside = RectTransformUtility.RectangleContainsScreenPoint(
                target, eventData.position, targetCamera);

            if (inside) return target;
        }

        return null;
    }


    // =========================================================
    // CORRECT DROP
    // =========================================================

    private void SnapCorrect(DragState state)
    {
        if (state.isLocked) return;

        state.isLocked = true;

        if (state.objectToHide != null)
            state.objectToHide.SetActive(false);

        if (state.canvasGroup != null)
            state.canvasGroup.blocksRaycasts = false;

        if (state.handler != null)
            state.handler.enabled = false;

        if (state.placedImage != null)
        {
            state.rect.gameObject.SetActive(false);
            state.placedImage.SetActive(true);
        }
        else
        {
            state.rect.SetParent(state.correctTarget, true);
            state.rect.SetAsLastSibling();
            state.rect.localRotation = Quaternion.identity;
            state.rect.localScale = Vector3.one;
            StopAndAnimate(state.rect, Vector2.zero);
        }

        if (state.sliderToShow != null)
            state.sliderToShow.SetActive(true);

        if (state.cameraFocusPoint != null)
            MoveCameraToPoint(state.cameraFocusPoint);

        _correctSnapCount++;
        CheckAllSnapped();
    }


    // =========================================================
    // CAMERA MOVE
    // =========================================================

    public void MoveCameraToPoint(Transform focusPoint)
    {
        if (focusPoint == null) return;

        if (sceneCamera == null) sceneCamera = Camera.main;
        if (sceneCamera == null) return;

        MonoBehaviour host = GetCoroutineHost();
        if (host == null) return;

        if (_cameraMoveCoroutine != null)
        {
            if (interruptCameraOnNewFocus) host.StopCoroutine(_cameraMoveCoroutine);
            else return;
        }

        _cameraMoveCoroutine = host.StartCoroutine(AnimateCameraTo(focusPoint));
    }

    private IEnumerator AnimateCameraTo(Transform focusPoint)
    {
        Transform camTransform = sceneCamera.transform;

        List<Behaviour> disabledControllers = new List<Behaviour>();
        for (int i = 0; i < cameraControllersToDisable.Count; i++)
        {
            Behaviour b = cameraControllersToDisable[i];
            if (b != null && b.enabled)
            {
                b.enabled = false;
                disabledControllers.Add(b);
            }
        }

        Vector3 startPos = camTransform.position;
        Quaternion startRot = camTransform.rotation;
        Vector3 targetPos = focusPoint.position;
        Quaternion targetRot = matchFocusPointRotation ? focusPoint.rotation : startRot;

        if (cameraMoveDuration <= 0f)
        {
            camTransform.position = targetPos;
            if (matchFocusPointRotation) camTransform.rotation = targetRot;

            for (int i = 0; i < disabledControllers.Count; i++)
                disabledControllers[i].enabled = true;

            _cameraMoveCoroutine = null;
            yield break;
        }

        float time = 0f;
        while (time < cameraMoveDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / cameraMoveDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            camTransform.position = Vector3.Lerp(startPos, targetPos, eased);
            if (matchFocusPointRotation)
                camTransform.rotation = Quaternion.Slerp(startRot, targetRot, eased);

            yield return null;
        }

        camTransform.position = targetPos;
        if (matchFocusPointRotation) camTransform.rotation = targetRot;

        for (int i = 0; i < disabledControllers.Count; i++)
            disabledControllers[i].enabled = true;

        _cameraMoveCoroutine = null;
    }


    // =========================================================
    // GIZMOS
    // =========================================================

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (cameraFocusPoints == null) return;

        Gizmos.color = Color.cyan;

        for (int i = 0; i < cameraFocusPoints.Count; i++)
        {
            Transform point = cameraFocusPoints[i];
            if (point == null) continue;

            Gizmos.DrawWireSphere(point.position, 0.3f);
            Gizmos.DrawLine(point.position, point.position + point.forward * 1.5f);

            UnityEditor.Handles.Label(
                point.position + Vector3.up * 0.4f,
                "CamPoint " + i
            );
        }
    }
#endif


    // =========================================================
    // WRONG DROP
    // =========================================================

    private void SnapBack(DragState state)
    {
        if (state.rect.parent != state.originalParent)
        {
            state.rect.SetParent(state.originalParent, false);
            state.rect.SetSiblingIndex(state.originalSiblingIndex);
        }

        StopAndAnimate(state.rect, state.originalAnchoredPos);
    }


    // =========================================================
    // SNAP ANIMATION
    // =========================================================

    private void StopAndAnimate(RectTransform rect, Vector2 targetPosition)
    {
        DragHandler handler = rect.GetComponent<DragHandler>();

        if (handler != null)
        {
            handler.StopAllCoroutines();
            handler.StartCoroutine(handler.AnimateTo(rect, targetPosition, snapAnimDuration));
        }
        else
        {
            rect.anchoredPosition = targetPosition;
        }
    }


    // =========================================================
    // CHECK ALL SNAPPED
    // =========================================================

    private void CheckAllSnapped()
    {
        if (_allSnappedFired) return;
        if (_states.Count == 0) return;

        if (_correctSnapCount >= _states.Count)
        {
            _allSnappedFired = true;

           // if (questionAudioPlayer != null)
            //    questionAudioPlayer.NotifyObjectDropped();

            OnAllSnapped?.Invoke();
            OnAllSnappedUnityEvent?.Invoke();
        }
    }


    // =========================================================
    // PUBLIC STATUS
    // =========================================================

    public bool IsAllSnapped() => _states.Count > 0 && _correctSnapCount >= _states.Count;
    public int CorrectSnapCount => _correctSnapCount;
    public int TotalDraggables => _states.Count;


    // =========================================================
    // DRAG HANDLERS
    // =========================================================

    internal void HandleBeginDrag(RectTransform draggedRect, PointerEventData eventData)
    {
        if (_isVoiceoverPlaying) return;
        if (_isWelcomeVoiceoverPlaying) return;
        if (_correctAnswerPlaced) return;

        if (!_states.TryGetValue(draggedRect, out DragState state)) return;
        if (state.isLocked) return;

        if (state.canvasGroup != null)
            state.canvasGroup.blocksRaycasts = false;

        draggedRect.SetAsLastSibling();

        Camera camera = ResolveCamera(eventData);
        RectTransform parentRect = draggedRect.parent as RectTransform;

        if (parentRect != null)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position, camera, out Vector2 pointerLocal))
            {
                state.grabOffset = draggedRect.anchoredPosition - pointerLocal;
            }
            else
            {
                state.grabOffset = Vector2.zero;
            }
        }
        else
        {
            state.grabOffset = Vector2.zero;
        }
    }

    internal void HandleDrag(RectTransform draggedRect, PointerEventData eventData)
    {
        if (_isVoiceoverPlaying) return;
        if (_isWelcomeVoiceoverPlaying) return;
        if (_correctAnswerPlaced) return;

        if (!_states.TryGetValue(draggedRect, out DragState state)) return;
        if (state.isLocked) return;

        Camera camera = ResolveCamera(eventData);
        RectTransform parentRect = draggedRect.parent as RectTransform;

        if (parentRect != null)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position, camera, out Vector2 pointerLocal))
            {
                draggedRect.anchoredPosition = pointerLocal + state.grabOffset;
            }
        }
    }

    internal void HandleEndDrag(RectTransform draggedRect, PointerEventData eventData)
    {
        if (_isVoiceoverPlaying) return;
        if (_isWelcomeVoiceoverPlaying) return;
        if (_correctAnswerPlaced) return;

        if (!_states.TryGetValue(draggedRect, out DragState state)) return;
        if (state.isLocked) return;

        if (state.canvasGroup != null)
            state.canvasGroup.blocksRaycasts = true;

        HandleDrop(draggedRect, eventData);
    }
}



public class CameraAnimHost : MonoBehaviour
{
}


// =============================================================
// DRAG HANDLER
// =============================================================

[RequireComponent(typeof(RectTransform))]
public class DragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private ScreenToWorldSnapManager _manager;
    private RectTransform _rect;

    public void Init(ScreenToWorldSnapManager manager, RectTransform rect)
    {
        _manager = manager;
        _rect = rect;
    }

    public void OnBeginDrag(PointerEventData eventData) => _manager?.HandleBeginDrag(_rect, eventData);
    public void OnDrag(PointerEventData eventData) => _manager?.HandleDrag(_rect, eventData);
    public void OnEndDrag(PointerEventData eventData) => _manager?.HandleEndDrag(_rect, eventData);

    public IEnumerator AnimateTo(RectTransform rect, Vector2 target, float duration)
    {
        if (duration <= 0f)
        {
            rect.anchoredPosition = target;
            yield break;
        }

        Vector2 start = rect.anchoredPosition;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            rect.anchoredPosition = Vector2.Lerp(start, target, eased);
            yield return null;
        }

        rect.anchoredPosition = target;
    }
}