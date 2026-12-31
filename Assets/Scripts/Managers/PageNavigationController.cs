using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using TMPro;

public class PageNavigationController : MonoBehaviour
{
    // =========================================================
    // NAVIGATION BUTTONS
    // =========================================================

    [Header("Navigation Buttons")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button previousButton;


    // =========================================================
    // PAGE DISPLAY
    // =========================================================

    [Header("Page Display")]
    [SerializeField] private TMP_Text pageNumberText;


    // =========================================================
    // COUNTRY NUMBER PLATE
    // =========================================================

    [Header("Country Number Plate")]
    [Tooltip("Page 2 ke number plate par jo TMP Text hai usko yahan drag karo.")]
    [SerializeField] private TMP_Text numberPlateText;


    // =========================================================
    // MATERIAL VISIBILITY
    // =========================================================

    [Header("Material Visibility")]

    [Tooltip("Jis material ko selected slides par completely hide karna hai.")]
    [SerializeField] private Material targetMaterial;

    [Tooltip("In Page/Slide indexes par target material completely hide rahega. " +
             "Example: 3 means Slide 4.")]
    [SerializeField] private List<int> hideMaterialOnPages =
        new List<int>();


    // =========================================================
    // DEVELOPER SETTINGS
    // =========================================================

    [Header("Developer Settings")]
    [SerializeField] private bool developerIndexMode = false;


    // =========================================================
    // TESTING
    // =========================================================

    [Header("Testing Mode (Ignore Locks)")]
    [SerializeField] private bool testing = false;


    // =========================================================
    // PAGE INTERACTION
    // =========================================================

    [Header("Requires Interaction Per Page")]
    [SerializeField] private List<bool> requiresInteraction =
        new List<bool>();


    // =========================================================
    // OBJECTS TO REMEMBER
    // =========================================================

    [Header("Objects To Remember Per Page")]
    [Tooltip("Add all objects whose position/rotation/scale should be remembered separately on each page.")]
    [SerializeField] private List<Transform> objectsToRestore =
        new List<Transform>();


    // =========================================================
    // PAGE-WISE OBJECT STATE
    // =========================================================

    [Serializable]
    private class ObjectState
    {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;


        public ObjectState(Transform target)
        {
            position = target.position;
            rotation = target.rotation;
            scale = target.localScale;
        }


        public void Apply(Transform target)
        {
            target.position = position;
            target.rotation = rotation;
            target.localScale = scale;
        }
    }


    // pageIndex -> object -> state
    private readonly Dictionary<int, Dictionary<Transform, ObjectState>>
        pageStates =
        new Dictionary<int, Dictionary<Transform, ObjectState>>();


    // =========================================================
    // MATERIAL RENDERER MEMORY
    // =========================================================

    [Serializable]
    private class MaterialRendererState
    {
        public Renderer renderer;
        public bool originalEnabled;


        public MaterialRendererState(
            Renderer renderer,
            bool originalEnabled)
        {
            this.renderer = renderer;
            this.originalEnabled = originalEnabled;
        }
    }


    private readonly List<MaterialRendererState>
        materialRenderers =
        new List<MaterialRendererState>();


    private bool materialRenderersInitialized = false;


    // =========================================================
    // EVENTS
    // =========================================================

    public static event Action<int> OnPageChanged;
    public static event Action OnNavigationUnlockRequested;

    // NAYA: jab kisi wajah se (jaise slider target se hat gaya) page ko
    // WAPAS lock karna ho, tab ye event fire hoga.
    public static event Action OnNavigationLockRequested;


    // =========================================================
    // COUNTRY CODE
    // =========================================================

    public static string SelectedCountryCode { get; private set; } = "";


    public static void SetSelectedCountryCode(string code)
    {
        if (string.IsNullOrEmpty(code))
        {
            SelectedCountryCode = "";
        }
        else
        {
            SelectedCountryCode = code.ToUpper();
        }


        Debug.Log(
            "Selected Country Identification Code = " +
            SelectedCountryCode
        );


        if (Instance != null)
        {
            Instance.UpdateNumberPlate();
        }
    }


    // =========================================================
    // STATE
    // =========================================================

    public static int CurrentIndex { get; private set; }

    public static PageNavigationController Instance { get; private set; }

    [SerializeField] private int currentIndex = 0;

    private readonly HashSet<int> visitedPages =
        new HashSet<int>();

    private readonly HashSet<int> completedPages =
        new HashSet<int>();


    private int NavigationPageCount =>
        Mathf.Max(1, requiresInteraction.Count);


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        Instance = this;

        SelectedCountryCode = "";

        currentIndex = Mathf.Clamp(
            currentIndex,
            0,
            NavigationPageCount - 1
        );
    }


    // =========================================================
    // ENABLE
    // =========================================================

    private void OnEnable()
    {
        OnNavigationUnlockRequested +=
            EnableNavigationButtons;

        // NAYA: lock-back event subscribe
        OnNavigationLockRequested +=
            DisableNavigationButtons;
    }


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        if (nextButton)
            nextButton.onClick.AddListener(NextPage);


        if (previousButton)
            previousButton.onClick.AddListener(PreviousPage);


        // Material ke saare renderers find karo.
        FindTargetMaterialRenderers();


        // Starting page ki position save karo.
        SaveCurrentPageState();


        visitedPages.Add(currentIndex);


        UpdateButtons();
        UpdateDisplay();


        // Country number plate.
        UpdateNumberPlate();


        // Material visibility.
        UpdateMaterialVisibility();


        RaisePageChanged();
    }


    // =========================================================
    // DISABLE
    // =========================================================

    private void OnDisable()
    {
        OnNavigationUnlockRequested -=
            EnableNavigationButtons;

        // NAYA: lock-back event unsubscribe
        OnNavigationLockRequested -=
            DisableNavigationButtons;
    }


    // =========================================================
    // DESTROY
    // =========================================================

    private void OnDestroy()
    {
        if (nextButton)
            nextButton.onClick.RemoveListener(NextPage);


        if (previousButton)
            previousButton.onClick.RemoveListener(PreviousPage);


        if (Instance == this)
            Instance = null;
    }


    // =========================================================
    // FIND TARGET MATERIAL RENDERERS
    // =========================================================

    private void FindTargetMaterialRenderers()
    {
        materialRenderers.Clear();

        materialRenderersInitialized = false;


        if (targetMaterial == null)
        {
            Debug.LogWarning(
                "Target Material is NOT assigned!"
            );

            return;
        }


        Renderer[] allRenderers =
            FindObjectsByType<Renderer>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );


        foreach (Renderer renderer in allRenderers)
        {
            if (renderer == null)
                continue;


            Material[] materials =
                renderer.sharedMaterials;


            bool containsTargetMaterial = false;


            foreach (Material material in materials)
            {
                if (material == targetMaterial)
                {
                    containsTargetMaterial = true;
                    break;
                }
            }


            if (containsTargetMaterial)
            {
                materialRenderers.Add(
                    new MaterialRendererState(
                        renderer,
                        renderer.enabled
                    )
                );


                Debug.Log(
                    "Target Material found on: " +
                    renderer.gameObject.name
                );
            }
        }


        materialRenderersInitialized = true;


        Debug.Log(
            "Total Renderers containing target material = " +
            materialRenderers.Count
        );
    }


    // =========================================================
    // UPDATE MATERIAL VISIBILITY
    // =========================================================

    private void UpdateMaterialVisibility()
    {
        if (targetMaterial == null)
        {
            return;
        }


        if (!materialRenderersInitialized)
        {
            FindTargetMaterialRenderers();
        }


        // Current page hide list mein hai?
        bool shouldHide =
            hideMaterialOnPages.Contains(currentIndex);


        foreach (MaterialRendererState state
                 in materialRenderers)
        {
            if (state.renderer == null)
                continue;


            if (shouldHide)
            {
                // COMPLETE RENDERER HIDE
                // Isliye koi doosra/default material
                // bhi show nahi hoga.
                state.renderer.enabled = false;
            }
            else
            {
                // Original renderer state restore.
                state.renderer.enabled =
                    state.originalEnabled;
            }
        }


        Debug.Log(
            "Material Visibility | Page = " +
            currentIndex +
            " | Hidden = " +
            shouldHide
        );
    }


    // =========================================================
    // SAVE CURRENT PAGE STATE
    // =========================================================

    private void SaveCurrentPageState()
    {
        if (!pageStates.ContainsKey(currentIndex))
        {
            pageStates[currentIndex] =
                new Dictionary<Transform, ObjectState>();
        }


        Dictionary<Transform, ObjectState> states =
            pageStates[currentIndex];


        foreach (Transform obj in objectsToRestore)
        {
            if (obj == null)
                continue;


            states[obj] =
                new ObjectState(obj);
        }


        Debug.Log(
            $"Saved object positions for Page {currentIndex}"
        );
    }


    // =========================================================
    // RESTORE PAGE STATE
    // =========================================================

    private void RestorePageState(int pageIndex)
    {
        if (!pageStates.ContainsKey(pageIndex))
        {
            Debug.Log(
                $"No saved state for Page {pageIndex}"
            );

            return;
        }


        Dictionary<Transform, ObjectState> states =
            pageStates[pageIndex];


        foreach (
            KeyValuePair<Transform, ObjectState> pair
            in states
        )
        {
            Transform obj = pair.Key;


            if (obj == null)
                continue;


            pair.Value.Apply(obj);
        }


        Debug.Log(
            $"Restored object positions for Page {pageIndex}"
        );
    }


    // =========================================================
    // NEXT PAGE
    // =========================================================

    public void NextPage()
    {
        if (currentIndex == 0)
        {
            var intro = FindFirstObjectByType<Slide01IntroDirector>(FindObjectsInactive.Include);
            if (intro != null && intro.IsPlaying)
            {
                Debug.Log("[PageNavigationController] NextPage called while intro is playing -> Skipping/completing intro sequence.");
                intro.SkipIntro();
                return;
            }
        }

        if (currentIndex >= NavigationPageCount - 1)
            return;


        // Current page ki latest position save.
        SaveCurrentPageState();


        // Next page.
        currentIndex++;


        visitedPages.Add(currentIndex);


        // Agar page pehle visit hua hai
        // to saved position restore karo.
        if (pageStates.ContainsKey(currentIndex))
        {
            RestorePageState(currentIndex);
        }


        // Number plate update.
        UpdateNumberPlate();


        // Material hide/show.
        UpdateMaterialVisibility();


        UpdateButtons();
        UpdateDisplay();


        RaisePageChanged();
    }


    // =========================================================
    // PREVIOUS PAGE
    // =========================================================

    public void PreviousPage()
    {
        if (currentIndex <= 0)
            return;


        // Current page ki latest position save.
        SaveCurrentPageState();


        // Previous page.
        currentIndex--;


        visitedPages.Add(currentIndex);


        // Previous page ki saved position restore.
        RestorePageState(currentIndex);


        // Number plate update.
        UpdateNumberPlate();


        // Material hide/show.
        UpdateMaterialVisibility();


        UpdateButtons();
        UpdateDisplay();


        RaisePageChanged();
    }


    // =========================================================
    // PAGE CHANGED EVENT
    // =========================================================

    private void RaisePageChanged()
    {
        CurrentIndex = currentIndex;


        OnPageChanged?.Invoke(currentIndex);
    }


    // =========================================================
    // NUMBER PLATE
    // =========================================================

    private void UpdateNumberPlate()
    {
        if (numberPlateText == null)
        {
            Debug.LogWarning(
                "Number Plate Text is NOT assigned!"
            );

            return;
        }


        // No country selected.
        if (string.IsNullOrEmpty(SelectedCountryCode))
        {
            numberPlateText.text = "";
            return;
        }


        // Selected country code show.
        numberPlateText.text =
            SelectedCountryCode;


        Debug.Log(
            "Number Plate Updated = " +
            SelectedCountryCode
        );
    }


    // =========================================================
    // BUTTON STATE
    // =========================================================

    private void UpdateButtons()
    {
        if (testing)
        {
            SetNormalButtonState();
            return;
        }


        bool needsInteraction =
            currentIndex < requiresInteraction.Count &&
            requiresInteraction[currentIndex];


        bool isCompleted =
            completedPages.Contains(currentIndex);


        // Previous.
        if (previousButton)
        {
            previousButton.interactable =
                currentIndex > 0;
        }


        // Next.
        if (nextButton)
        {
            if (!needsInteraction)
            {
                nextButton.interactable = true;
            }
            else
            {
                nextButton.interactable =
                    isCompleted;
            }
        }
    }


    // =========================================================
    // NORMAL BUTTON STATE
    // =========================================================

    private void SetNormalButtonState()
    {
        if (previousButton)
        {
            previousButton.interactable =
                currentIndex > 0;
        }


        if (nextButton)
        {
            nextButton.interactable = true;
        }
    }


    // =========================================================
    // NAVIGATION UNLOCK
    // =========================================================

    private static bool _isBroadcastingUnlock = false;

    public void EnableNavigationButtons()
    {
        completedPages.Add(currentIndex);

        UpdateButtons();

        if (!_isBroadcastingUnlock)
        {
            RequestNavigationUnlock();
        }
    }


    public static void RequestNavigationUnlock()
    {
        if (_isBroadcastingUnlock) return;
        _isBroadcastingUnlock = true;
        try
        {
            OnNavigationUnlockRequested?.Invoke();
        }
        finally
        {
            _isBroadcastingUnlock = false;
        }
    }


    // =========================================================
    // NAVIGATION LOCK (NEW)
    // =========================================================

    /// <summary>
    /// Current page ko wapas "not completed" mark karta hai, taaki
    /// Next button phir se disable ho jaye (agar us page par
    /// requiresInteraction = true hai). Ye tab use hota hai jab
    /// koi condition (jaise slider target) exact match se hat jaaye.
    /// </summary>
    public void DisableNavigationButtons()
    {
        // Testing mode mein locks ignore hote hain, isliye kuch mat karo.
        if (testing)
        {
            return;
        }

        bool wasCompleted =
            completedPages.Remove(currentIndex);

        if (wasCompleted)
        {
            Debug.Log(
                "Navigation LOCKED again for Page = " +
                currentIndex
            );
        }

        UpdateButtons();
    }


    /// <summary>
    /// Kisi bhi script se call karo jab current page ko wapas
    /// lock karna ho (e.g. slider exact target se hat gaya).
    /// </summary>
    public static void RequestNavigationLock()
    {
        OnNavigationLockRequested?.Invoke();
    }


    // =========================================================
    // PAGE DISPLAY
    // =========================================================

    private void UpdateDisplay()
    {
        if (!pageNumberText)
            return;


        int displayedPage =
            developerIndexMode
                ? currentIndex
                : currentIndex + 1;


        pageNumberText.text =
            $"{displayedPage}/{NavigationPageCount}";
    }


    // =========================================================
    // HELPER METHODS
    // =========================================================

    public bool IsPageVisited(int pageIndex)
    {
        return visitedPages.Contains(pageIndex);
    }


    public bool IsPageCompleted(int pageIndex)
    {
        return completedPages.Contains(pageIndex);
    }


    public bool NeedsInteraction(int index)
    {
        if (testing) return false;
        return index >= 0 && index < requiresInteraction.Count && requiresInteraction[index];
    }


    public int TotalPages => NavigationPageCount;


    public void JumpToPage(int targetIndex)
    {
        if (targetIndex < 0 || targetIndex >= NavigationPageCount)
            return;

        SaveCurrentPageState();
        currentIndex = targetIndex;
        visitedPages.Add(currentIndex);

        if (pageStates.ContainsKey(currentIndex))
        {
            RestorePageState(currentIndex);
        }

        UpdateNumberPlate();
        UpdateMaterialVisibility();
        UpdateButtons();
        UpdateDisplay();
        RaisePageChanged();
    }
}