using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NationalityMarks.UI;

namespace NationalityMarks.UI
{
    /// <summary>
    /// Manages the visibility of VO_text content panels and the playback state
    /// of Live_anim audio-wave indicators across all 9 steps of the module.
    ///
    /// Rules:
    /// 1. General: VO_text panels remain ENABLED throughout the slide (for interactive steps 2, 4, 5, 6, 7, and 8).
    /// 2. Exceptions (Step 1 and Step 9): As soon as the voiceover ends (or user clicks Skip),
    ///    the entire VO_text panel is disabled (SetActive(false)).
    /// 3. Live_anim: Animates while VO is playing. When VO stops (finishes naturally or via Skip),
    ///    the animation freezes at frame 0 (Option A: animator.speed = 0f; animator.Play("Tap Icon", 0, 0f);)
    ///    keeping the static icon visible alongside text.
    /// 4. Step 8 vs Step 9:
    ///    Both VO_text panels are children of Canvas/Slide8 (VO_Slide08 and VO_Slide09).
    ///    During Step 8 (Plate drop), VO_Slide08 panel is active and VO_Slide09 panel is inactive.
    ///    During Step 9 (Extro sequence), VO_Slide08 panel is inactive and VO_Slide09 panel is active until extro VO ends.
    /// 5. Slide 3: Has no VO_text panel (skipped).
    /// </summary>
    [DefaultExecutionOrder(-30)]
    public class Nationality_VOTextAnimationController : MonoBehaviour
    {
        public static Nationality_VOTextAnimationController Instance { get; private set; }

        [System.Serializable]
        public class StepVOBinding
        {
            public int stepIndex;             // 0 to 8
            public string stepName;
            public GameObject panel;          // The VO_text GameObject (parent)
            public GameObject textObject;     // The VO_Slide0X GameObject (child)
            public Animator liveAnimator;     // The Animator on Live_anim
            public AudioSource audioSource;   // The AudioSource playing VO
            public bool disablePanelOnEnd;    // true for Step 1 (0) and Step 9 (8)
            public bool isVOStopped;          // tracks if VO has stopped for current visit
        }

        [Header("Bindings")]
        [SerializeField] private List<StepVOBinding> bindings = new List<StepVOBinding>();

        private Coroutine _monitorRoutine;
        private int _currentStep = -1;
        [Header("Slide 02 VO_text Toggle")]
        [SerializeField] private UnityEngine.UI.Button slide02VoTriggerButton;

        private GameObject _slide1IntroPanel;

        private void SetSlide1PanelVisible(bool visible)
        {
            if (visible)
            {
                var intro = FindFirstObjectByType<Slide01IntroDirector>(FindObjectsInactive.Include);
                if (intro != null && intro.IsPlaying)
                {
                    return;
                }
            }

            if (_slide1IntroPanel == null)
            {
                var slide1 = GameObject.Find("Slide1");
                if (slide1 != null)
                {
                    var p = slide1.transform.Find("Panel");
                    if (p != null) _slide1IntroPanel = p.gameObject;
                }
                if (_slide1IntroPanel == null)
                {
                    var allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var t in allTransforms)
                    {
                        if (t != null && t.name == "Panel" && t.parent != null && t.parent.name == "Slide1")
                        {
                            _slide1IntroPanel = t.gameObject;
                            break;
                        }
                    }
                }
            }

            if (_slide1IntroPanel != null)
            {
                _slide1IntroPanel.SetActive(visible);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            AutoDiscoverBindings();
        }

        private void Start()
        {
            HookEvents();

            int initialStep = 0;
            if (PageNavigationController.Instance != null)
            {
                initialStep = PageNavigationController.CurrentIndex;
            }
            OnStepEntered(initialStep);
        }

        private void OnDestroy()
        {
            UnhookEvents();
            if (Instance == this) Instance = null;
        }

        private void HookEvents()
        {
            GlobalSkipButtonController.OnSkipClicked -= HandleSkipClicked;
            GlobalSkipButtonController.OnSkipClicked += HandleSkipClicked;

            PageNavigationController.OnPageChanged -= HandlePageChanged;
            PageNavigationController.OnPageChanged += HandlePageChanged;

            var intro = FindFirstObjectByType<Slide01IntroDirector>(FindObjectsInactive.Include);
            if (intro != null)
            {
                intro.onIntroComplete.RemoveListener(HandleSlide1IntroComplete);
                intro.onIntroComplete.AddListener(HandleSlide1IntroComplete);
            }

            var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
            if (voPlayer != null)
            {
                voPlayer.onVoiceoverEnd.RemoveListener(HandlePageVoiceoverEnd);
                voPlayer.onVoiceoverEnd.AddListener(HandlePageVoiceoverEnd);
            }

            var snapManagers = FindObjectsByType<ScreenToWorldSnapManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var sm in snapManagers)
            {
                if (sm != null && sm.WelcomePageIndex == 3)
                {
                    sm.onWelcomeVoiceoverEnd.RemoveListener(HandleSlide4WelcomeEnd);
                    sm.onWelcomeVoiceoverEnd.AddListener(HandleSlide4WelcomeEnd);
                }
            }

            var dragManagers = FindObjectsByType<PageDragSliderManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var dm in dragManagers)
            {
                if (dm != null)
                {
                    dm.onVoiceoverEnd.RemoveListener(HandleDragSliderVoiceoverEnd);
                    dm.onVoiceoverEnd.AddListener(HandleDragSliderVoiceoverEnd);
                }
            }

            var reverse = FindFirstObjectByType<ReverseIntroDirector>(FindObjectsInactive.Include);
            if (reverse != null)
            {
                reverse.onIntroComplete.RemoveListener(HandleStep9ExtroComplete);
                reverse.onIntroComplete.AddListener(HandleStep9ExtroComplete);
            }

            WireSlide02VoTriggerButton();
        }

        private void WireSlide02VoTriggerButton()
        {
            if (slide02VoTriggerButton == null)
            {
                var btns = FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var b in btns)
                {
                    if (b != null && b.name == "VO_Trigger")
                    {
                        slide02VoTriggerButton = b;
                        break;
                    }
                }
            }

            if (slide02VoTriggerButton != null)
            {
                slide02VoTriggerButton.onClick.RemoveListener(ToggleSlide02VOText);
                slide02VoTriggerButton.onClick.AddListener(ToggleSlide02VOText);
            }
        }

        public void ToggleSlide02VOText()
        {
            var b2 = GetBinding(1);
            if (b2 == null || b2.panel == null) return;

            bool nextActive = !b2.panel.activeSelf;
            b2.panel.SetActive(nextActive);

            if (nextActive && b2.liveAnimator != null)
            {
                bool isPlaying = b2.audioSource != null && b2.audioSource.isPlaying;
                b2.liveAnimator.enabled = true;
                b2.liveAnimator.speed = isPlaying ? 1f : 0f;
                b2.liveAnimator.Play("Tap Icon", 0, 0f);
                if (!isPlaying) b2.liveAnimator.Update(0f);
            }
        }

        private void UnhookEvents()
        {
            GlobalSkipButtonController.OnSkipClicked -= HandleSkipClicked;
            PageNavigationController.OnPageChanged -= HandlePageChanged;

            var intro = FindFirstObjectByType<Slide01IntroDirector>(FindObjectsInactive.Include);
            if (intro != null) intro.onIntroComplete.RemoveListener(HandleSlide1IntroComplete);

            var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
            if (voPlayer != null) voPlayer.onVoiceoverEnd.RemoveListener(HandlePageVoiceoverEnd);

            var snapManagers = FindObjectsByType<ScreenToWorldSnapManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var sm in snapManagers)
            {
                if (sm != null && sm.WelcomePageIndex == 3)
                    sm.onWelcomeVoiceoverEnd.RemoveListener(HandleSlide4WelcomeEnd);
            }

            var dragManagers = FindObjectsByType<PageDragSliderManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var dm in dragManagers)
            {
                if (dm != null) dm.onVoiceoverEnd.RemoveListener(HandleDragSliderVoiceoverEnd);
            }

            var reverse = FindFirstObjectByType<ReverseIntroDirector>(FindObjectsInactive.Include);
            if (reverse != null) reverse.onIntroComplete.RemoveListener(HandleStep9ExtroComplete);
        }

        private void HandleSlide1IntroComplete() => OnVoiceoverEnded(0);
        private void HandlePageVoiceoverEnd()
        {
            if (_currentStep == 1 || _currentStep == 7)
                OnVoiceoverEnded(_currentStep);
        }
        private void HandleSlide4WelcomeEnd() => OnVoiceoverEnded(3);
        private void HandleDragSliderVoiceoverEnd()
        {
            if (_currentStep >= 4 && _currentStep <= 6)
                OnVoiceoverEnded(_currentStep);
        }
        private void HandleStep9ExtroComplete() => OnVoiceoverEnded(8);
        private void HandleSkipClicked() => OnVoiceoverSkipped();

        private void HandlePageChanged(int pageIndex)
        {
            if (pageIndex < 7)
            {
                OnStepEntered(pageIndex);
            }
            else if (pageIndex == 7)
            {
                var adapter = Nationality_ModuleNavigationAdapter.Instance;
                if (adapter != null && adapter.IsStep9Extro)
                {
                    OnStepEntered(8);
                }
                else
                {
                    OnStepEntered(7);
                }
            }
        }

        /// <summary>
        /// Automatically discovers all VO_text panels, VO_Slide children, Live_anim Animators,
        /// and AudioSources across the scene hierarchy.
        /// </summary>
        public void AutoDiscoverBindings()
        {
            bindings.Clear();

            var allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            var intro = FindFirstObjectByType<Slide01IntroDirector>(FindObjectsInactive.Include);
            var voPlayer = FindFirstObjectByType<PageVoiceoverPlayer>(FindObjectsInactive.Include);
            var reverse = FindFirstObjectByType<ReverseIntroDirector>(FindObjectsInactive.Include);
            var snapManagers = FindObjectsByType<ScreenToWorldSnapManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var dragManagers = FindObjectsByType<PageDragSliderManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            ScreenToWorldSnapManager snap4 = null;
            foreach (var sm in snapManagers)
            {
                if (sm != null && sm.WelcomePageIndex == 3)
                {
                    snap4 = sm;
                    break;
                }
            }

            PageDragSliderManager drag5 = null, drag6 = null, drag7 = null;
            foreach (var dm in dragManagers)
            {
                if (dm == null) continue;
                if (dm.PageIndex == 4) drag5 = dm;
                else if (dm.PageIndex == 5) drag6 = dm;
                else if (dm.PageIndex == 6) drag7 = dm;
            }

            var stepMapping = new Dictionary<string, (int step, string name, bool disableOnEnd)>()
            {
                { "VO_Slide01", (0, "01. Introduction", true) },
                { "VO_Slide02", (1, "02. Country Prefixes", false) },
                { "VO_Slide04", (3, "04. Registration Formatting", false) },
                { "VO_Slide05", (4, "05. Wing Placement", false) },
                { "VO_Slide06", (5, "06. Fuselage Placement", false) },
                { "VO_Slide07", (6, "07. Tail Placement", false) },
                { "VO_Slide08", (7, "08. Identification Plate", false) },
                { "VO_Slide09", (8, "09. Extro Cinematic", true) }
            };

            foreach (var t in allTransforms)
            {
                if (t == null) continue;
                if (stepMapping.TryGetValue(t.name, out var info))
                {
                    var binding = new StepVOBinding();
                    binding.stepIndex = info.step;
                    binding.stepName = info.name;
                    binding.textObject = t.gameObject;
                    binding.panel = t.parent != null ? t.parent.gameObject : t.gameObject;
                    binding.disablePanelOnEnd = info.disableOnEnd;

                    binding.liveAnimator = t.GetComponentInChildren<Animator>(true);
                    if (binding.liveAnimator == null && t.parent != null)
                    {
                        binding.liveAnimator = t.parent.GetComponentInChildren<Animator>(true);
                    }

                    switch (info.step)
                    {
                        case 0:
                            if (intro != null) binding.audioSource = intro.voiceoverAudioSource;
                            break;
                        case 1:
                            if (voPlayer != null) binding.audioSource = voPlayer.VoAudioSource;
                            break;
                        case 3:
                            if (snap4 != null) binding.audioSource = snap4.VoiceoverAudioSource;
                            break;
                        case 4:
                            if (drag5 != null) binding.audioSource = drag5.VoAudioSource;
                            break;
                        case 5:
                            if (drag6 != null) binding.audioSource = drag6.VoAudioSource;
                            break;
                        case 6:
                            if (drag7 != null) binding.audioSource = drag7.VoAudioSource;
                            break;
                        case 7:
                            if (voPlayer != null) binding.audioSource = voPlayer.VoAudioSource;
                            break;
                        case 8:
                            if (reverse != null) binding.audioSource = reverse.VoiceoverAudioSource;
                            break;
                    }

                    bindings.Add(binding);
                }
            }

            bindings.Sort((a, b) => a.stepIndex.CompareTo(b.stepIndex));
            Debug.Log($"[Nationality_VOTextAnimationController] Auto-discovered {bindings.Count} VO bindings.");
        }

        public StepVOBinding GetBinding(int stepIndex)
        {
            foreach (var b in bindings)
            {
                if (b.stepIndex == stepIndex) return b;
            }
            return null;
        }

        /// <summary>
        /// Called whenever a step starts (via page change or Step 8 -> Step 9 extro transition).
        /// </summary>
        public void OnStepEntered(int stepIndex)
        {
            _currentStep = stepIndex;

            if (_monitorRoutine != null)
            {
                StopCoroutine(_monitorRoutine);
                _monitorRoutine = null;
            }

            // Exclusivity between Step 8 and Step 9 on Slide 8:
            var b8 = GetBinding(7);
            var b9 = GetBinding(8);

            if (stepIndex == 7)
            {
                if (b9 != null && b9.panel != null) b9.panel.SetActive(false);
                if (b8 != null && b8.panel != null) b8.panel.SetActive(true);
            }
            else if (stepIndex == 8)
            {
                if (b8 != null && b8.panel != null) b8.panel.SetActive(false);
                if (b9 != null && b9.panel != null) b9.panel.SetActive(true);
            }
            else
            {
                if (b8 != null && b8.panel != null && stepIndex < 7) b8.panel.SetActive(false);
                if (b9 != null && b9.panel != null && stepIndex < 7) b9.panel.SetActive(false);
            }

            var current = GetBinding(stepIndex);
            if (current == null) return;

            current.isVOStopped = false;

            // For Step 0 (Slide 1), ensure intro Panel is hidden while VO is playing
            if (stepIndex == 0)
            {
                SetSlide1PanelVisible(false);
            }

            // Keep Slide 02 VO_text disabled by default (toggled exclusively via VO_Trigger)
            if (stepIndex != 1)
            {
                var b2 = GetBinding(1);
                if (b2 != null && b2.panel != null) b2.panel.SetActive(false);
            }

            // 1. Enable VO_text panel for this step (except Slide 02 which starts disabled)
            if (current.panel != null)
            {
                current.panel.SetActive(stepIndex != 1);
            }

            // 2. Start Live_anim animation
            if (current.liveAnimator != null)
            {
                current.liveAnimator.enabled = true;
                current.liveAnimator.speed = 1f;
                current.liveAnimator.Play("Tap Icon", 0, 0f);
            }

            // 3. Monitor audio playback (only for steps other than Step 0; Step 0 waits for Slide01IntroDirector)
            if (stepIndex != 0)
            {
                _monitorRoutine = StartCoroutine(MonitorAudioPlayback(current));
            }
        }

        private IEnumerator MonitorAudioPlayback(StepVOBinding entry)
        {
            if (entry == null) yield break;

            float waitStartTimeout = 1.5f;
            while (entry.audioSource != null && !entry.audioSource.isPlaying && waitStartTimeout > 0f)
            {
                waitStartTimeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            while (entry.audioSource != null && entry.audioSource.isPlaying)
            {
                yield return null;
            }

            OnVoiceoverEnded(entry.stepIndex);
        }

        /// <summary>
        /// Called when the skip button is clicked on the active step.
        /// </summary>
        public void OnVoiceoverSkipped()
        {
            if (_monitorRoutine != null)
            {
                StopCoroutine(_monitorRoutine);
                _monitorRoutine = null;
            }

            OnVoiceoverEnded(_currentStep);
        }

        /// <summary>
        /// Called when the voiceover finishes (naturally or via Skip).
        /// </summary>
        public void OnVoiceoverEnded(int stepIndex)
        {
            var entry = GetBinding(stepIndex);
            if (entry == null) return;

            if (entry.isVOStopped) return;
            entry.isVOStopped = true;

            // 1. Freeze / pause Live_anim animation at frame 0 (Option A)
            if (entry.liveAnimator != null)
            {
                entry.liveAnimator.speed = 0f;
                entry.liveAnimator.Play("Tap Icon", 0, 0f);
                entry.liveAnimator.Update(0f);
            }

            // 2. Handle panel visibility rule:
            // Step 1 (0) & Step 9 (8): Disable VO_text panel completely
            if (entry.disablePanelOnEnd)
            {
                if (entry.panel != null)
                {
                    entry.panel.SetActive(false);
                }
            }
            else
            {
                // Steps 2, 4, 5, 6, 7, 8: Keep VO_text panel active throughout the slide
                if (entry.panel != null)
                {
                    entry.panel.SetActive(true);
                }
            }

            // Step-specific unlock and panel actions:
            if (stepIndex == 0)
            {
                // On Step 1: enable intro Panel and unlock Next button
                SetSlide1PanelVisible(true);
                PageNavigationController.RequestNavigationUnlock();
            }
            else if (stepIndex == 1)
            {
                // On Step 2: unlock Next button
                PageNavigationController.RequestNavigationUnlock();
            }
        }
    }
}
