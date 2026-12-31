using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// Plays the camera path of a Slide01IntroDirector in REVERSE.
/// Forward path:  P1 -s-> P2 -i-> P3 -s-> P4 -i-> P5 -s-> P6 -i-> P7 -s-> P8 -s-> P9
/// Reverse path:  P9 -s-> P8 -s-> P7 -i-> P6 -s-> P5 -i-> P4 -s-> P3 -i-> P2 -s-> P1
/// (each hop keeps the same smooth/instant type as the forward hop between the same two points).
/// Call PlayIntro() to start it (e.g. from IntroStartButtonGate).
public class ReverseIntroDirector : MonoBehaviour
{
    [Header("Source (the Slide01 director whose path is reversed)")]
    [SerializeField] private Slide01IntroDirector source;

    [Header("Timing")]
    [SerializeField] private float totalSequenceDuration = 20f;

    [Header("Voiceover")]
    [SerializeField] private AudioSource voiceoverAudioSource;
    public AudioSource VoiceoverAudioSource => voiceoverAudioSource;

    [Header("Skip Button (optional)")]
    [Tooltip("Shown while playing. Jumps to the last point of the reverse path (Point 1).")]
    [SerializeField] private Button skipButton;

    [Header("Home Button (optional)")]
    [Tooltip("Home button in BottomPanel. Kept hidden until outro completes, then enabled. Clicking resets the scene.")]
    [SerializeField] private Button homeButton;

    [Header("Events")]
    public UnityEvent onIntroComplete;

    private Coroutine _routine;
    private Transform _finalPoint;
    private bool _isResetting;

    private void Awake()
    {
        FindHomeButtonIfNeeded();
        if (homeButton != null)
        {
            homeButton.gameObject.SetActive(false);
            homeButton.onClick.RemoveListener(ResetScene);
            homeButton.onClick.AddListener(ResetScene);
        }
    }

    private void Start()
    {
        FindHomeButtonIfNeeded();
        if (homeButton != null)
        {
            homeButton.gameObject.SetActive(false);
            homeButton.onClick.RemoveListener(ResetScene);
            homeButton.onClick.AddListener(ResetScene);
        }
    }

    private void OnDisable()
    {
        bool wasPlaying = _routine != null;
        if (_routine != null) { StopCoroutine(_routine); _routine = null; }
        if (wasPlaying) GlobalSkipButtonController.Hide();
    }

    private void OnDestroy()
    {
        if (homeButton != null)
        {
            homeButton.onClick.RemoveListener(ResetScene);
        }
    }

    private void FindHomeButtonIfNeeded()
    {
        if (homeButton != null) return;

        // Search in BottomPanel first
        var bottomPanel = GameObject.Find("BottomPanel");
        if (bottomPanel != null)
        {
            var buttons = bottomPanel.GetComponentsInChildren<Button>(true);
            foreach (var b in buttons)
            {
                if (b != null && b.gameObject.name == "Home")
                {
                    homeButton = b;
                    return;
                }
            }
        }

        // Fallback: search all buttons in scene including inactive
        var allButtons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var b in allButtons)
        {
            if (b != null && b.gameObject.name == "Home")
            {
                homeButton = b;
                return;
            }
        }
    }

    public void ResetScene()
    {
        if (_isResetting) return;
        _isResetting = true;

        if (homeButton != null) homeButton.interactable = false;

        PageNavigationController.SetSelectedCountryCode("");
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    public void PlayIntro()
    {
        // Stop any page voiceover (e.g. Step 8 Fireproof.mp3) before playing extro narration
        PageVoiceoverPlayer.StopAllVO();

        if (source == null || source.cameraTransform == null)
        {
            Debug.LogWarning("[ReverseIntroDirector] Source director or its camera is not assigned.");
            return;
        }

        if (_routine != null) { StopCoroutine(_routine); _routine = null; }

        // Build the forward chain: nodes[0] = resting view, then each valid point.
        // instant[i] = type of the forward hop nodes[i] -> nodes[i+1].
        var nodes = new List<Transform>();
        var instant = new List<bool>();
        if (source.restingView != null) nodes.Add(source.restingView);
        foreach (var p in source.cameraPoints)
        {
            if (p == null || p.target == null) continue;
            if (nodes.Count > 0) instant.Add(p.instantCut);
            nodes.Add(p.target);
        }

        if (nodes.Count < 2)
        {
            Debug.LogWarning("[ReverseIntroDirector] Not enough camera points to play.");
            return;
        }

        _finalPoint = nodes[0];

        // Start at the last forward point.
        SnapTo(nodes[nodes.Count - 1]);

        if (voiceoverAudioSource != null) voiceoverAudioSource.Play();

        GlobalSkipButtonController.Show(SkipIntro);

        _routine = StartCoroutine(Run(nodes, instant));
    }

    private IEnumerator Run(List<Transform> nodes, List<bool> instant)
    {
        int smoothCount = 0;
        for (int k = nodes.Count - 1; k >= 1; k--)
            if (!instant[k - 1]) smoothCount++;

        float perMove = smoothCount > 0 ? totalSequenceDuration / smoothCount : 0f;

        for (int k = nodes.Count - 1; k >= 1; k--)
        {
            Transform dest = nodes[k - 1];
            if (instant[k - 1]) SnapTo(dest);
            else yield return SmoothMoveTo(dest, perMove);
        }

        Finish();
    }

    private IEnumerator SmoothMoveTo(Transform target, float duration)
    {
        Transform cam = source.cameraTransform;
        Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            cam.position = Vector3.Lerp(p0, target.position, e);
            cam.rotation = Quaternion.Slerp(r0, target.rotation, e);
            yield return null;
        }
        SnapTo(target);
    }

    private void SnapTo(Transform target)
    {
        if (target == null) return;
        source.cameraTransform.SetPositionAndRotation(target.position, target.rotation);
    }

    public void SkipIntro()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }
        SnapTo(_finalPoint);
        Finish();
    }

    /// <summary>
    /// Aborts the extro without completing it (e.g. learner pressed Previous on Step 9).
    /// Stops the camera flight and narration, hides Skip/Home, and does NOT fire onIntroComplete.
    /// </summary>
    public void Stop()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        if (voiceoverAudioSource != null) voiceoverAudioSource.Stop();
        GlobalSkipButtonController.Hide();

        FindHomeButtonIfNeeded();
        if (homeButton != null) homeButton.gameObject.SetActive(false);
    }

    private void Finish()
    {
        _routine = null;
        if (voiceoverAudioSource != null) voiceoverAudioSource.Stop();
        GlobalSkipButtonController.Hide();

        FindHomeButtonIfNeeded();
        if (homeButton != null)
        {
            homeButton.gameObject.SetActive(true);
            homeButton.interactable = true;
        }

        onIntroComplete?.Invoke();
    }
}