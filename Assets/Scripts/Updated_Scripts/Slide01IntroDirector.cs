using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static System.Net.Mime.MediaTypeNames;

/// <summary>
/// Camera intro director for Slide 01.
///
/// CAMERA PATH:
///
/// Point 1 (restingView)
///     ↓ SMOOTH
/// Point 2
///     ↓ INSTANT
/// Point 3
///     ↓ SMOOTH
/// Point 4
///     ↓ INSTANT
/// Point 5
///     ↓ SMOOTH
/// Point 6
///     ↓ INSTANT
/// Point 7
///     ↓ SMOOTH
/// Point 8
///     ↓ SMOOTH
/// Point 9
///
/// The entire camera sequence lasts exactly 24 seconds.
///
/// The 5 smooth movements share the 24 seconds equally:
///
/// 1 → 2 = 4.8 sec
/// 2 → 3 = instant
/// 3 → 4 = 4.8 sec
/// 4 → 5 = instant
/// 5 → 6 = 4.8 sec
/// 6 → 7 = instant
/// 7 → 8 = 4.8 sec
/// 8 → 9 = 4.8 sec
///
/// Audio clip length has NO effect on camera timing.
/// </summary>
public class Slide01IntroDirector : MonoBehaviour
{
    // =========================================================
    // CAMERA POINT
    // =========================================================

    [System.Serializable]
    public class CameraPoint
    {
        [Tooltip("Camera waypoint.")]
        public Transform target;

        [Tooltip("If true, camera instantly cuts to this point. " +
                 "If false, camera smoothly moves to this point.")]
        public bool instantCut = false;
    }

    // =========================================================
    // CAMERA
    // =========================================================

    [Header("Camera")]

    [Tooltip("The Main Camera transform.")]
    public Transform cameraTransform;

    [Tooltip("Point 1 - starting camera position.")]
    public Transform restingView;

    // =========================================================
    // CAMERA POINTS
    // =========================================================

    [Header("Camera Points")]

    [Tooltip(
        "Assign camera points in this order:\n\n" +
        "Element 0 = Point 2\n" +
        "Element 1 = Point 3\n" +
        "Element 2 = Point 4\n" +
        "Element 3 = Point 5\n" +
        "Element 4 = Point 6\n" +
        "Element 5 = Point 7\n" +
        "Element 6 = Point 8\n" +
        "Element 7 = Point 9\n\n" +

        "Point 1 is the Resting View above."
    )]
    public List<CameraPoint> cameraPoints =
        new List<CameraPoint>();

    // =========================================================
    // FIXED TIMING
    // =========================================================

    [Header("Timing")]

    [Tooltip(
        "The complete camera sequence always lasts exactly 24 seconds."
    )]
    public float totalSequenceDuration = 24f;

    // =========================================================
    // VOICEOVER
    // =========================================================

    [Header("Voiceover")]

    [Tooltip(
        "AudioSource used for the intro narration. " +
        "The audio clip length does NOT control camera timing."
    )]
    public AudioSource voiceoverAudioSource;

    // =========================================================
    // PAGE
    // =========================================================

    [Header("Page")]

    [Tooltip("The page index this intro belongs to.")]
    public int introPageIndex = 0;

    // =========================================================
    // SKIP
    // =========================================================

    [Header("Skip Button (Optional)")]

    [Tooltip(
        "Button shown while the intro is playing. " +
        "Clicking it jumps to the final camera point."
    )]
    public Button skipButton;

    // =========================================================
    // EVENTS
    // =========================================================

    [Header("Events")]

    [Tooltip(
        "Called when the 24-second intro finishes naturally " +
        "or when Skip is pressed."
    )]
    public UnityEvent onIntroComplete;

    [Header("Intro Panel")]
    [Tooltip("Panel under Slide1 that must be hidden during intro and enabled only after intro VO finishes.")]
    [SerializeField] private GameObject introPanel;

    // =========================================================
    // INTERNAL
    // =========================================================

    private Coroutine sequenceRoutine;

    public bool IsPlaying => sequenceRoutine != null;

    private void Update()
    {
        if (IsPlaying)
        {
            FindIntroPanelIfNeeded();
            if (introPanel != null && introPanel.activeSelf)
            {
                introPanel.SetActive(false);
            }
        }
    }

    // =========================================================
    // LIFECYCLE
    // =========================================================

    private void Awake()
    {
        FindIntroPanelIfNeeded();
        if (introPanel != null)
        {
            introPanel.SetActive(false);
        }
    }

    public void FindIntroPanelIfNeeded()
    {
        if (introPanel != null) return;

        var slide1 = GameObject.Find("Slide1");
        if (slide1 != null)
        {
            var p = slide1.transform.Find("Panel");
            if (p != null)
            {
                introPanel = p.gameObject;
                return;
            }
        }

        var allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in allTransforms)
        {
            if (t != null && t.name == "Panel" && t.parent != null && t.parent.name == "Slide1")
            {
                introPanel = t.gameObject;
                break;
            }
        }
    }

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += HandlePageChanged;

        // If the object was activated while already on the
        // intro page, start immediately.
        if (PageNavigationController.Instance != null &&
            PageNavigationController.CurrentIndex == introPageIndex)
        {
            PlayIntro();
        }
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;
        bool wasRunning = sequenceRoutine != null;
        if (sequenceRoutine != null)
        {
            StopCoroutine(sequenceRoutine);
            sequenceRoutine = null;
        }
        if (wasRunning)
        {
            GlobalSkipButtonController.Hide();
        }
    }

    private void HandlePageChanged(int pageIndex)
    {
        if (pageIndex == introPageIndex)
        {
            PlayIntro();
        }
        else
        {
            bool wasRunning = sequenceRoutine != null;
            if (sequenceRoutine != null)
            {
                StopCoroutine(sequenceRoutine);
                sequenceRoutine = null;
            }
            if (voiceoverAudioSource != null)
            {
                voiceoverAudioSource.Stop();
            }
            if (wasRunning)
            {
                Transform finalPoint = GetFinalCameraPoint();
                if (finalPoint != null) SnapCameraTo(finalPoint);
                GlobalSkipButtonController.Hide();
            }
        }
    }

    // =========================================================
    // PLAY INTRO
    // =========================================================

    public void PlayIntro()
    {
        // Stop any previous sequence.
        if (sequenceRoutine != null)
        {
            StopCoroutine(sequenceRoutine);
            sequenceRoutine = null;
        }

        // Hide Panel until VO ends
        FindIntroPanelIfNeeded();
        if (introPanel != null)
        {
            introPanel.SetActive(false);
        }

        // -----------------------------------------------------
        // START AT POINT 1
        // -----------------------------------------------------

        if (restingView != null)
        {
            SnapCameraTo(restingView);
        }

        // -----------------------------------------------------
        // PLAY VOICEOVER
        // -----------------------------------------------------

        if (voiceoverAudioSource != null)
        {
            voiceoverAudioSource.Play();
        }

        // -----------------------------------------------------
        // SHOW SKIP BUTTON
        // -----------------------------------------------------

        GlobalSkipButtonController.Show(SkipIntro);

        // -----------------------------------------------------
        // START CAMERA SEQUENCE
        // -----------------------------------------------------

        sequenceRoutine = StartCoroutine(SequenceRoutine());
    }

    // =========================================================
    // MAIN CAMERA SEQUENCE
    // =========================================================

    private IEnumerator SequenceRoutine()
    {
        Debug.Log(
            "[Slide01Intro] Starting camera sequence. " +
            "Total duration = " +
            totalSequenceDuration.ToString("F2") +
            " seconds."
        );

        // -----------------------------------------------------
        // We have:
        //
        // Point 1 → Point 2 = smooth
        // Point 2 → Point 3 = instant
        // Point 3 → Point 4 = smooth
        // Point 4 → Point 5 = instant
        // Point 5 → Point 6 = smooth
        // Point 6 → Point 7 = instant
        // Point 7 → Point 8 = smooth
        // Point 8 → Point 9 = smooth
        //
        // Therefore there are 5 smooth transitions.
        // -----------------------------------------------------

        int smoothMovementCount = 0;

        foreach (CameraPoint point in cameraPoints)
        {
            if (point == null || point.target == null)
            {
                continue;
            }

            if (!point.instantCut)
            {
                smoothMovementCount++;
            }
        }

        // Safety check.
        if (smoothMovementCount <= 0)
        {
            Debug.LogWarning(
                "[Slide01Intro] No smooth camera movements found."
            );

            FinishIntro();
            yield break;
        }

        // -----------------------------------------------------
        // Divide 24 seconds equally between smooth movements.
        // -----------------------------------------------------

        float smoothMovementDuration =
            totalSequenceDuration / smoothMovementCount;

        Debug.Log(
            "[Slide01Intro] Smooth movements = " +
            smoothMovementCount +
            ", each smooth movement = " +
            smoothMovementDuration.ToString("F2") +
            " seconds."
        );

        // -----------------------------------------------------
        // MOVE THROUGH CAMERA POINTS
        // -----------------------------------------------------

        foreach (CameraPoint point in cameraPoints)
        {
            if (point == null || point.target == null)
            {
                continue;
            }

            // -------------------------------------------------
            // INSTANT CUT
            // -------------------------------------------------

            if (point.instantCut)
            {
                Debug.Log(
                    "[Slide01Intro] INSTANT CUT → " +
                    point.target.name
                );

                SnapCameraTo(point.target);

                // No waiting.
                continue;
            }

            // -------------------------------------------------
            // SMOOTH MOVEMENT
            // -------------------------------------------------

            Debug.Log(
                "[Slide01Intro] SMOOTH MOVE → " +
                point.target.name +
                " (" +
                smoothMovementDuration.ToString("F2") +
                " sec)"
            );

            yield return SmoothMoveTo(
                point.target,
                smoothMovementDuration
            );
        }

        // -----------------------------------------------------
        // FINISHED
        // -----------------------------------------------------

        FinishIntro();
    }

    // =========================================================
    // SMOOTH CAMERA MOVEMENT
    // =========================================================

    private IEnumerator SmoothMoveTo(
        Transform target,
        float duration)
    {
        if (cameraTransform == null ||
            target == null)
        {
            yield break;
        }

        Vector3 startPosition =
            cameraTransform.position;

        Quaternion startRotation =
            cameraTransform.rotation;

        Vector3 endPosition =
            target.position;

        Quaternion endRotation =
            target.rotation;

        if (duration <= 0f)
        {
            cameraTransform.position =
                endPosition;

            cameraTransform.rotation =
                endRotation;

            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsed / duration);

            // Smooth-step easing.
            float easedProgress =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    progress
                );

            cameraTransform.position =
                Vector3.Lerp(
                    startPosition,
                    endPosition,
                    easedProgress
                );

            cameraTransform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    endRotation,
                    easedProgress
                );

            yield return null;
        }

        // Guarantee exact final position.
        cameraTransform.position =
            endPosition;

        cameraTransform.rotation =
            endRotation;
    }

    // =========================================================
    // SNAP CAMERA
    // =========================================================

    private void SnapCameraTo(Transform target)
    {
        if (cameraTransform == null ||
            target == null)
        {
            return;
        }

        cameraTransform.position =
            target.position;

        cameraTransform.rotation =
            target.rotation;
    }

    // =========================================================
    // SKIP
    // =========================================================

    public void SkipIntro()
    {
        if (sequenceRoutine != null)
        {
            StopCoroutine(sequenceRoutine);
            sequenceRoutine = null;
        }

        // Stop narration.
        if (voiceoverAudioSource != null)
        {
            voiceoverAudioSource.Stop();
        }

        // Jump to Point 9.
        Transform finalPoint =
            GetFinalCameraPoint();

        if (finalPoint != null)
        {
            SnapCameraTo(finalPoint);
        }

        FinishIntro();
    }

    // =========================================================
    // GET FINAL CAMERA POINT
    // =========================================================

    private Transform GetFinalCameraPoint()
    {
        for (int i = cameraPoints.Count - 1; i >= 0; i--)
        {
            if (cameraPoints[i] != null &&
                cameraPoints[i].target != null)
            {
                return cameraPoints[i].target;
            }
        }

        return restingView;
    }

    // =========================================================
    // FINISH
    // =========================================================

    private void FinishIntro()
    {
        sequenceRoutine = null;

        // Stop voiceover.
        if (voiceoverAudioSource != null)
        {
            voiceoverAudioSource.Stop();
        }

        GlobalSkipButtonController.Hide();

        // Enable Panel only after VO ends
        FindIntroPanelIfNeeded();
        if (introPanel != null)
        {
            introPanel.SetActive(true);
        }

        // Unlock Next button and highlight
        PageNavigationController.RequestNavigationUnlock();

        // Notify navigation/controller.
        if (onIntroComplete != null)
        {
            onIntroComplete.Invoke();
        }
    }
}