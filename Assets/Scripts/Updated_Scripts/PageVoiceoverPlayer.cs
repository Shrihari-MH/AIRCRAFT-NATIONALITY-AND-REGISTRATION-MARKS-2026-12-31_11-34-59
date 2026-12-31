
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// Plays one voiceover clip per page when the page becomes active.
/// One shared AudioSource and one global Skip button.
///
/// IMPORTANT:
/// The Skip button is ALWAYS active in this scene.
/// This script will NOT disable it, even when no voiceover is playing.
/// Other scripts attempting to disable it can be overridden by this script.
public class PageVoiceoverPlayer : MonoBehaviour
{
    [Header("Clips (index = page index, leave empty for no VO)")]
    [SerializeField] private List<AudioClip> pageClips = new List<AudioClip>();

    [Header("Audio")]
    [Tooltip("2D, Play On Awake off, Loop off.")]
    [SerializeField] private AudioSource voAudioSource;
    public AudioSource VoAudioSource => voAudioSource;

    [Header("Skip")]
    [SerializeField] private Button skipButton;

    [Header("Options")]
    [Tooltip("If true, each page's clip plays only the first time it is visited.")]
    [SerializeField] private bool firstVisitOnly = false;

    [Header("Events")]
    [Tooltip("Fires when a page VO finishes naturally or is skipped. Not fired if the VO is cut off by changing pages.")]
    public UnityEvent onVoiceoverEnd;

    [Tooltip("Per-page events (index = page index). Fires for that page's VO only, before the shared event above.")]
    [SerializeField] private List<UnityEvent> pageEndEvents = new List<UnityEvent>();

    private int _currentPage = -1;

    private readonly HashSet<int> _played = new HashSet<int>();
    private Coroutine _routine;

    public static PageVoiceoverPlayer Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        Instance = this;
        PageNavigationController.OnPageChanged += HandlePageChanged;
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;
        StopVO();
        if (Instance == this) Instance = null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void HandlePageChanged(int pageIndex)
    {
        StopVO();

        if (voAudioSource == null)
            return;

        // Dedicated slide managers handle VO for slides 1, 4, 5, 6, 7 (indices 0, 3, 4, 5, 6)
        if (IsPageVoiceoverManagedElsewhere(pageIndex))
            return;

        if (pageIndex < 0 || pageIndex >= pageClips.Count)
            return;

        AudioClip clip = pageClips[pageIndex];

        if (clip == null)
            return;

        if (firstVisitOnly && _played.Contains(pageIndex))
            return;

        _played.Add(pageIndex);
        _currentPage = pageIndex;

        voAudioSource.clip = clip;
        voAudioSource.Play();

        // Show skip button while VO is playing
        GlobalSkipButtonController.Show(Skip);

        _routine = StartCoroutine(WaitForEnd(clip.length));
    }

    /// <summary>
    /// Slides 0, 3, 4, 5, 6 have dedicated directors/managers:
    /// - Slide 1 (page 0): Slide01IntroDirector (camera path + narration)
    /// - Slide 4 (page 3): ScreenToWorldSnapManager (welcome VO + drag/drop)
    /// - Slide 5 (page 4): PageDragSliderManager (camera + welcome VO)
    /// - Slide 6 (page 5): PageDragSliderManager (camera + welcome VO)
    /// - Slide 7 (page 6): PageDragSliderManager (camera + welcome VO)
    /// PageVoiceoverPlayer handles:
    /// - Slide 2 (page 1): Read Wall (VO end unlocks Next)
    /// - Slide 3 (page 2): Select Country (VO)
    /// - Slide 8 (page 7): Extro Summary (VO)
    /// </summary>
    public static bool IsPageVoiceoverManagedElsewhere(int pageIndex)
    {
        return pageIndex == 0 || pageIndex == 3 || pageIndex == 4 || pageIndex == 5 || pageIndex == 6;
    }

    private IEnumerator WaitForEnd(float length)
    {
        yield return new WaitForSeconds(length);

        _routine = null;

        // Hide skip button when VO completes naturally
        GlobalSkipButtonController.Hide();

        FireEnd(_currentPage);
    }

    private void FireEnd(int page)
    {
        if (page >= 0 && page < pageEndEvents.Count)
        {
            if (pageEndEvents[page] != null)
            {
                pageEndEvents[page].Invoke();
            }
        }

        if (page == 1)
        {
            PageNavigationController.RequestNavigationUnlock();
        }

        if (onVoiceoverEnd != null)
        {
            onVoiceoverEnd.Invoke();
        }
    }

    public void Skip()
    {
        bool wasPlaying = _routine != null || (voAudioSource != null && voAudioSource.isPlaying);

        StopVO();

        if (wasPlaying)
        {
            FireEnd(_currentPage);
        }
        else if (PageNavigationController.CurrentIndex == 1)
        {
            // Always ensure Slide 2 unlocks navigation if skipped
            FireEnd(1);
        }
    }

    public void StopVO()
    {
        bool wasPlayingHere = _routine != null;

        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        if (voAudioSource != null && voAudioSource.isPlaying)
        {
            voAudioSource.Stop();
        }

        // Only hide the global skip button if THIS player was the one that showed it
        if (wasPlayingHere)
        {
            GlobalSkipButtonController.Hide();
        }
    }

    public static void StopAllVO()
    {
        if (Instance != null)
        {
            Instance.StopVO();
        }
        else
        {
            var p = Object.FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
            p?.StopVO();
        }
    }
}

