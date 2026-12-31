using System;
using UnityEngine;
using MHCockpit.ModuleUI;

namespace NationalityMarks.UI
{
    /// <summary>
    /// Connects the Aircraft Nationality & Registration Marks module to the shared MH Cockpit Module UI (CommonUI).
    /// Implements IModuleNavigation to drive the NavCapsule (Previous, Next, Step N of 9, Pause)
    /// and the slide-in HamburgerMenu (progress, 9 topic slides list, restart, skip, sound).
    /// 
    /// 9-Step Sequence (Option A):
    /// Steps 1-7 (Indices 0-6): Slides 1-7 (Intro camera path, Read wall, Country selector, 6 Requests drag/drop, Wing, Fuselage, Tail).
    /// Step 8 (Index 7): Fireproof Identification Plate drag & drop onto the aircraft.
    /// Step 9 (Index 8): Extro sequence (ReverseIntroDirector camera flight Point 9 -> 1 + Closing Panel + Restart option).
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class Nationality_ModuleNavigationAdapter : MonoBehaviour, IModuleNavigation
    {
        public static Nationality_ModuleNavigationAdapter Instance { get; private set; }

        public event Action Changed;

        [Header("Controller Reference")]
        [SerializeField] private PageNavigationController navigationController;

        private readonly string[] slideTitles = new string[]
        {
            "01. Introduction to Nationality Marks",
            "02. Country Prefixes & Allocation",
            "03. Prohibited Signal Codes",
            "04. Registration Mark Formatting",
            "05. Wing Placement & Dimensions",
            "06. Fuselage Placement & Dimensions",
            "07. Tail Placement & Dimensions",
            "08. Fireproof Identification Plate",
            "09. Summary & Extro Cinematic"
        };

        // Runtime 9-step state management
        [Header("Runtime State")]
        [SerializeField] private bool _isStep9Extro = false;
        [SerializeField] private bool _plateDropped = false;
        [SerializeField] private bool _extroCompleted = false;

        public bool IsStep9Extro => _isStep9Extro;
        public bool IsPlateDropped => _plateDropped;
        public bool IsExtroCompleted => _extroCompleted;

        // Cached Scene References for Step 8 and Step 9
        private GameObject _oldExtroButton;
        private ScreenToWorldSnapManager _step8SnapManager;
        private ReverseIntroDirector _reverseIntroDirector;
        private GameObject _step8PlateInfoPanel;
        private GameObject _closingPanel;

        private void Awake()
        {
            Instance = this;
            if (navigationController == null)
            {
                navigationController = FindFirstObjectByType<PageNavigationController>();
            }

            if (GetComponent<Nationality_VOTextAnimationController>() == null)
            {
                gameObject.AddComponent<Nationality_VOTextAnimationController>();
            }
        }

        private void Start()
        {
            if (navigationController == null)
            {
                navigationController = FindFirstObjectByType<PageNavigationController>();
            }

            PageNavigationController.OnPageChanged += HandlePageChanged;
            PageNavigationController.OnNavigationUnlockRequested += RaiseChanged;
            PageNavigationController.OnNavigationLockRequested += RaiseChanged;

            InitializeStep8And9References();

            RaiseChanged();
        }

        private void OnDestroy()
        {
            PageNavigationController.OnPageChanged -= HandlePageChanged;
            PageNavigationController.OnNavigationUnlockRequested -= RaiseChanged;
            PageNavigationController.OnNavigationLockRequested -= RaiseChanged;

            if (_step8SnapManager != null)
            {
                _step8SnapManager.onCorrectDropImmediate.RemoveListener(HandleStep8PlateCorrectDrop);
            }

            if (_reverseIntroDirector != null)
            {
                _reverseIntroDirector.onIntroComplete.RemoveListener(HandleStep9ExtroComplete);
            }

            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            // Guarantee old floating in-scene button (Button 127013601) is NEVER shown to the learner
            if (_oldExtroButton != null && _oldExtroButton.activeSelf)
            {
                _oldExtroButton.SetActive(false);
            }

            // Ensure dropped identification mark remains active on the aircraft during Step 9 Extro
            if ((_isStep9Extro || _plateDropped) && _step8SnapManager != null)
            {
                if (_step8SnapManager.snapTargets != null)
                {
                    foreach (var st in _step8SnapManager.snapTargets)
                    {
                        if (st != null && !st.gameObject.activeSelf) st.gameObject.SetActive(true);
                    }
                }
                if (_step8SnapManager.placedImages != null)
                {
                    foreach (var pi in _step8SnapManager.placedImages)
                    {
                        if (pi != null && !pi.activeSelf) pi.SetActive(true);
                    }
                }
            }
        }

        private void InitializeStep8And9References()
        {
            // Find Slide8 root
            var slide8 = GameObject.Find("Slide8");
            if (slide8 != null)
            {
                var btnTrans = slide8.transform.Find("Button");
                if (btnTrans != null)
                {
                    _oldExtroButton = btnTrans.gameObject;
                    _oldExtroButton.SetActive(false);
                }

                var infoTrans = slide8.transform.Find("Infopanel");
                if (infoTrans != null)
                {
                    _step8PlateInfoPanel = infoTrans.gameObject;
                }

                var closeTrans = slide8.transform.Find("Closing_Panel");
                if (closeTrans != null)
                {
                    _closingPanel = closeTrans.gameObject;
                }
            }

            // Find ScreenToWorldSnapManager for Step 8 (Slide8 / welcomePageIndex == 7)
            if (slide8 != null)
            {
                _step8SnapManager = slide8.GetComponentInChildren<ScreenToWorldSnapManager>(true);
            }

            if (_step8SnapManager == null)
            {
                var snapManagers = FindObjectsByType<ScreenToWorldSnapManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var sm in snapManagers)
                {
                    if (sm != null && sm.WelcomePageIndex == 7)
                    {
                        _step8SnapManager = sm;
                        break;
                    }
                }
            }

            if (_step8SnapManager != null)
            {
                _step8SnapManager.onCorrectDropImmediate.RemoveListener(HandleStep8PlateCorrectDrop);
                _step8SnapManager.onCorrectDropImmediate.AddListener(HandleStep8PlateCorrectDrop);
            }

            // Find ReverseIntroDirector
            _reverseIntroDirector = FindFirstObjectByType<ReverseIntroDirector>(FindObjectsInactive.Include);
            if (_reverseIntroDirector != null)
            {
                _reverseIntroDirector.onIntroComplete.RemoveListener(HandleStep9ExtroComplete);
                _reverseIntroDirector.onIntroComplete.AddListener(HandleStep9ExtroComplete);
            }

            // Ensure old button is hidden at initialization
            if (_oldExtroButton != null)
            {
                _oldExtroButton.SetActive(false);
            }
        }

        private void HandleStep8PlateCorrectDrop()
        {
            Debug.Log("[Nationality_ModuleNavigationAdapter] Step 8 Identification Plate correctly placed!");
            _plateDropped = true;

            // Immediately suppress the old floating button if UnityEvent tried to enable it
            if (_oldExtroButton != null)
            {
                _oldExtroButton.SetActive(false);
            }

            // Unlock navigation so Next button is active
            PageNavigationController.RequestNavigationUnlock();
            if (PageNavigationController.Instance != null)
            {
                PageNavigationController.Instance.EnableNavigationButtons();
            }

            // Pulse the Next button in Navigation Capsule to prompt progression
            if (Nationality_NextButtonPulseController.Instance != null)
            {
                Nationality_NextButtonPulseController.Instance.TriggerStep8CompletionPulse();
            }

            RaiseChanged();
        }

        private void HandleStep9ExtroComplete()
        {
            Debug.Log("[Nationality_ModuleNavigationAdapter] Step 9 Extro cinematic completed!");
            _extroCompleted = true;

            // Show Closing Panel
            if (_closingPanel != null)
            {
                _closingPanel.SetActive(true);
            }

            // Turn Navigation Capsule Next button into pulsing green Restart button
            if (Nationality_NextButtonPulseController.Instance != null)
            {
                Nationality_NextButtonPulseController.Instance.TriggerRestartPulse();
            }

            RaiseChanged();
        }

        private void HandlePageChanged(int pageIndex)
        {
            if (pageIndex < 7)
            {
                _isStep9Extro = false;
                if (Nationality_NextButtonPulseController.Instance != null)
                {
                    Nationality_NextButtonPulseController.Instance.ResetRestartIcon();
                }
            }
            else if (pageIndex == 7 && !_isStep9Extro)
            {
                SetStep8PlateUIVisible(true);
                if (Nationality_NextButtonPulseController.Instance != null)
                {
                    Nationality_NextButtonPulseController.Instance.ResetRestartIcon();
                    if (_plateDropped)
                    {
                        Nationality_NextButtonPulseController.Instance.TriggerStep8CompletionPulse();
                    }
                }
            }

            RaiseChanged();
        }

        public void RaiseChanged()
        {
            Changed?.Invoke();
        }

        // ---------- Steps (Navigation Capsule) ----------
        public int StepCount => 9;

        public int CurrentStep
        {
            get
            {
                if (_isStep9Extro) return 8;
                return PageNavigationController.CurrentIndex;
            }
        }

        public bool IsStepCompleted(int step)
        {
            if (step == 0) return true; // Slide 1 intro has no interaction requirement
            if (step >= 1 && step <= 6)
            {
                return navigationController != null && navigationController.IsPageCompleted(step);
            }
            if (step == 7) // Step 8: Plate Drop
            {
                return _plateDropped;
            }
            if (step == 8) // Step 9: Extro
            {
                return _extroCompleted;
            }
            return false;
        }

        public bool CanGoPrevious => CurrentStep > 0;

        public bool CanGoNext
        {
            get
            {
                // Steps 3, 4, 5, 6, 7 (indices 2, 3, 4, 5, 6):
                // Next button should not be enabled until and unless the user has selected the country!
                if (CurrentStep >= 2 && CurrentStep <= 6)
                {
                    if (string.IsNullOrEmpty(PageNavigationController.SelectedCountryCode))
                    {
                        return false;
                    }
                }

                if (CurrentStep < 7)
                {
                    if (navigationController == null) return true;
                    bool needsInteraction = navigationController.NeedsInteraction(CurrentStep);
                    return !needsInteraction || navigationController.IsPageCompleted(CurrentStep);
                }
                if (CurrentStep == 7) // Step 8: Fireproof Identification Plate
                {
                    return _plateDropped;
                }
                if (CurrentStep == 8) // Step 9: Extro
                {
                    // Unlocked when extro completes to act as the restart option
                    return _extroCompleted;
                }
                return false;
            }
        }

        public bool HasNextStep
        {
            get
            {
                if (CurrentStep < 8) return true;
                // On Step 9, keep button visible after extro completes to act as Restart button
                return _extroCompleted;
            }
        }

        public void GoPrevious()
        {
            if (CurrentStep == 8)
            {
                ExitStep9Extro();
                _isStep9Extro = false;

                // Still on page 7, so no page-change event fires: bring the camera back
                // to the Step 8 view ourselves and re-prompt Next (plate is already placed).
                if (GlobalCameraController.Instance != null)
                {
                    GlobalCameraController.Instance.ResetToPageDefault();
                }
                if (_plateDropped && Nationality_NextButtonPulseController.Instance != null)
                {
                    Nationality_NextButtonPulseController.Instance.TriggerStep8CompletionPulse();
                }

                RaiseChanged();
            }
            else if (navigationController != null && CanGoPrevious)
            {
                _isStep9Extro = false;
                navigationController.PreviousPage();
                RaiseChanged();
            }
        }

        public void GoNext()
        {
            if (CurrentStep == 0)
            {
                var intro = FindFirstObjectByType<Slide01IntroDirector>(FindObjectsInactive.Include);
                if (intro != null && intro.IsPlaying)
                {
                    Debug.Log("[Nationality_ModuleNavigationAdapter] Next clicked while intro is playing -> Skipping/completing intro sequence.");
                    intro.SkipIntro();
                    RaiseChanged();
                    return;
                }
            }

            if (CurrentStep < 7)
            {
                if (navigationController != null && CanGoNext)
                {
                    navigationController.NextPage();
                    RaiseChanged();
                }
            }
            else if (CurrentStep == 7)
            {
                if (_plateDropped)
                {
                    TransitionToStep9Extro();
                }
            }
            else if (CurrentStep == 8)
            {
                if (_extroCompleted)
                {
                    RestartModule();
                }
            }
        }

        private void TransitionToStep9Extro()
        {
            _isStep9Extro = true;

            // Stop Step 8 Voiceover immediately so it doesn't overlap with Step 9 Extro VO
            PageVoiceoverPlayer.StopAllVO();

            if (_step8SnapManager != null && _step8SnapManager.VoiceoverAudioSource != null)
            {
                if (_step8SnapManager.VoiceoverAudioSource.isPlaying)
                {
                    _step8SnapManager.VoiceoverAudioSource.Stop();
                }
            }

            // Hide Step 8 plate UI
            SetStep8PlateUIVisible(false);

            // Ensure dropped identification mark and snap target remain active on the aircraft
            if (_step8SnapManager != null)
            {
                if (_step8SnapManager.snapTargets != null)
                {
                    foreach (var st in _step8SnapManager.snapTargets)
                    {
                        if (st != null) st.gameObject.SetActive(true);
                    }
                }
                if (_step8SnapManager.placedImages != null)
                {
                    foreach (var pi in _step8SnapManager.placedImages)
                    {
                        if (pi != null) pi.SetActive(true);
                    }
                }
            }

            // Switch VO text panels from Step 8 to Step 9
            Nationality_VOTextAnimationController.Instance?.OnStepEntered(8);

            // Hide old button
            if (_oldExtroButton != null)
            {
                _oldExtroButton.SetActive(false);
            }

            // Start Extro reverse camera flight
            if (_reverseIntroDirector == null)
            {
                _reverseIntroDirector = FindFirstObjectByType<ReverseIntroDirector>(FindObjectsInactive.Include);
            }

            if (_reverseIntroDirector != null)
            {
                _reverseIntroDirector.PlayIntro();
            }

            RaiseChanged();
        }

        private void ExitStep9Extro()
        {
            _isStep9Extro = false;

            // Abort the extro camera flight + narration. Without this the flight keeps
            // running and, when it ends, shows the Closing Panel / Restart on Step 8.
            if (_reverseIntroDirector != null)
            {
                _reverseIntroDirector.Stop();
            }

            GlobalSkipButtonController.Hide();

            if (_closingPanel != null)
            {
                _closingPanel.SetActive(false);
            }

            if (Nationality_NextButtonPulseController.Instance != null)
            {
                Nationality_NextButtonPulseController.Instance.ResetRestartIcon();
            }

            SetStep8PlateUIVisible(true);

            // Restore VO text panel for Step 8
            Nationality_VOTextAnimationController.Instance?.OnStepEntered(7);
        }

        private void SetStep8PlateUIVisible(bool visible)
        {
            if (_oldExtroButton != null)
            {
                _oldExtroButton.SetActive(false); // ALWAYS suppressed
            }

            if (_step8PlateInfoPanel != null)
            {
                _step8PlateInfoPanel.SetActive(visible);
            }

            if (_step8SnapManager != null)
            {
                if (_step8SnapManager.draggables != null)
                {
                    foreach (var d in _step8SnapManager.draggables)
                    {
                        if (d != null) d.gameObject.SetActive(visible);
                    }
                }

                // If plate was already dropped (or in Step 9 extro), keep snap target & placed plate enabled on aircraft!
                bool keepTargetActive = visible || _plateDropped || _isStep9Extro;

                if (_step8SnapManager.snapTargets != null)
                {
                    foreach (var st in _step8SnapManager.snapTargets)
                    {
                        if (st != null) st.gameObject.SetActive(keepTargetActive);
                    }
                }

                if (_plateDropped || _isStep9Extro)
                {
                    if (_step8SnapManager.placedImages != null)
                    {
                        foreach (var pi in _step8SnapManager.placedImages)
                        {
                            if (pi != null) pi.SetActive(true);
                        }
                    }
                }
            }
        }

        // ---------- Menu Actions ----------
        public void SkipStep()
        {
            GoNext();
        }

        public void RestartStep()
        {
            if (CurrentStep == 8)
            {
                TransitionToStep9Extro();
            }
            else if (CurrentStep == 7)
            {
                _plateDropped = false;
                ExitStep9Extro();
                if (navigationController != null)
                {
                    navigationController.JumpToPage(7);
                }
                SetStep8PlateUIVisible(true);
                RaiseChanged();
            }
            else if (navigationController != null)
            {
                _isStep9Extro = false;
                navigationController.JumpToPage(CurrentStep);
                RaiseChanged();
            }
        }

        public void RestartModule()
        {
            Debug.Log("[Nationality_ModuleNavigationAdapter] Restarting module cleanly via scene reload.");
            PageNavigationController.SetSelectedCountryCode("");
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        // ---------- Menu List (9 Topics) ----------
        public int EntryCount => StepCount;

        public string EntryName(int entry)
        {
            if (entry >= 0 && entry < slideTitles.Length)
                return slideTitles[entry];
            return $"Topic {entry + 1:D2}";
        }

        public bool IsEntryCompleted(int entry) => IsStepCompleted(entry);
        public bool IsEntryCurrent(int entry) => entry == CurrentStep;

        public void SelectEntry(int entry)
        {
            if (navigationController == null || entry < 0 || entry >= StepCount) return;

            // If learner attempts to jump to steps 4-9 (indices 3-8) without having selected a country
            if (entry >= 3 && string.IsNullOrEmpty(PageNavigationController.SelectedCountryCode))
            {
                Nationality_CountryWarningDialog.Show(
                    "Please select a country on Step 03 first.\nThis step will unlock once a country is selected.",
                    () => {
                        // Redirect to Step 03 (Country Selection)
                        SelectEntry(2);
                    }
                );
                return;
            }

            if (entry < 7)
            {
                ExitStep9Extro();
                _isStep9Extro = false;
                navigationController.JumpToPage(entry);
                RaiseChanged();
            }
            else if (entry == 7) // Step 8: Fireproof Plate
            {
                ExitStep9Extro();
                _isStep9Extro = false;
                navigationController.JumpToPage(7);
                SetStep8PlateUIVisible(true);
                RaiseChanged();
            }
            else if (entry == 8) // Step 9: Extro
            {
                navigationController.JumpToPage(7);
                TransitionToStep9Extro();
            }
        }
    }
}
