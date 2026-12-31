using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CountrySelector : MonoBehaviour
{
    // =========================================================
    // UI REFERENCES
    // =========================================================

    [Header("UI References")]
    [SerializeField] private TMP_InputField searchBar;
    [SerializeField] private Transform content;
    [SerializeField] private ScrollRect scrollRect;

    [Header("Country Selection UI")]
    [SerializeField] private GameObject countrySelectionPanel;


    // =========================================================
    // PAGE NAVIGATION
    // =========================================================

    [Header("Page Navigation")]
    [Tooltip("Drag the GameObject which contains PageNavigationController")]
    [SerializeField] private PageNavigationController pageNavigationController;

    [Tooltip("Drag the complete Page Navigation GameObject here")]
    [SerializeField] private GameObject pageNavigationObject;


    // =========================================================
    // TEXT SETTINGS
    // =========================================================

    [Header("Text Settings")]
    [Tooltip("TMP Font Asset for country selection items (defaults to Myriad Pro).")]
    [SerializeField] private TMP_FontAsset fontAsset;
    [SerializeField] private int fontSize = 26;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color codeTextColor = Color.black;


    // =========================================================
    // ITEM SETTINGS
    // =========================================================

    [Header("Item Settings")]
    [SerializeField] private float itemHeight = 45f;
    [SerializeField] private float spacing = 2f;

    [Header("Item Background Sprite")]
    [Tooltip("Background sprite for each country item in the list.")]
    [SerializeField] private Sprite itemBackgroundSprite;
    [Tooltip("Right-anchored badge sprite behind each country code.")]
    [SerializeField] private Sprite codeBackgroundSprite;


    // =========================================================
    // SCROLL SETTINGS (kept as-is)
    // =========================================================

    [Header("Smooth Scroll Settings")]
    [SerializeField] private float scrollSensitivity = 25f;
    [SerializeField] private float decelerationRate = 0.04f;
    [SerializeField] private float elasticity = 0.08f;


    // =========================================================
    // SWIPE / WHEEL INPUT  (NEW)
    // =========================================================

    [Header("Swipe / Wheel Input")]
    [Tooltip("Minimum vertical drag distance in pixels to trigger a page change.")]
    [SerializeField] private float swipeThreshold = 50f;

    [Tooltip("Reject swipes where the horizontal drag exceeds vertical by this ratio. " +
             "1.0 = reject only if perfectly horizontal-ish. 0.5 = strict vertical only.")]
    [SerializeField] private float horizontalRejectRatio = 0.8f;


    // =========================================================
    // PAGE TRANSITION (NEW)
    // =========================================================

    [Header("Page Transition")]
    [Tooltip("Total duration of the fade+slide between pages.")]
    [SerializeField] private float transitionDuration = 0.25f;

    [Tooltip("How many pixels the list slides during the transition.")]
    [SerializeField] private float transitionSlideDistance = 120f;

    [Tooltip("Easing curve for the transition.")]
    [SerializeField]
    private AnimationCurve transitionEase =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);


    // =========================================================
    // PAGE INDICATOR (NEW � optional)
    // =========================================================

    [Header("Map Highlight")]
    [Tooltip("Pin marker shown on the world map at the selected country. " +
             "Added automatically to this GameObject if left empty.")]
    [SerializeField] private CountryMapHighlighter mapHighlighter;

    [Header("Page Indicator (optional)")]
    [Tooltip("Optional TMP label that shows '2 / 5'. Leave null to disable.")]
    [SerializeField] private TMP_Text pageIndicatorText;


    // =========================================================
    // CAMERA
    // =========================================================

    [Header("Main Camera")]
    [SerializeField] private Camera mainCamera;


    // =========================================================
    // CAMERA ANGLES
    // =========================================================

    [Header("Camera Angles")]
    [SerializeField] private Transform asiaCameraAngle;
    [SerializeField] private Transform europeCameraAngle;
    [SerializeField] private Transform africaCameraAngle;
    [SerializeField] private Transform australiaCameraAngle;
    [SerializeField] private Transform northAmericaCameraAngle;
    [SerializeField] private Transform southAmericaCameraAngle;
    [SerializeField] private Transform indiaCameraAngle;
    [SerializeField] private Transform defaultSlide3CameraAngle;


    // =========================================================
    // CAMERA MOVEMENT
    // =========================================================

    [Header("Camera Smooth Movement")]
    [SerializeField] private float cameraMoveDuration = 1.2f;


    // =========================================================
    // INTERNAL VARIABLES
    // =========================================================

    private RectTransform contentRect;
    private CanvasGroup contentCanvasGroup; // NEW

    private readonly List<Country> countries =
        new List<Country>();

    private readonly List<Country> filteredCountries =
        new List<Country>();

    [SerializeField] private int countriesPerPage = 10;

    private int currentPage;
    private int totalPages;

    private Coroutine cameraCoroutine;
    private Coroutine pageTransitionRoutine;   // NEW
    private bool isPageTransitioning;           // NEW

    public bool IsPageTransitioning => isPageTransitioning; // NEW (read-only)


    // =========================================================
    // COUNTRY DATA
    // =========================================================

    [System.Serializable]
    public class Country
    {
        public string countryName;
        public string aircraftCode;

        public Country(string name, string code)
        {
            countryName = name;
            aircraftCode = code;
        }
    }


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
#if UNITY_EDITOR
        if (fontAsset == null)
        {
            fontAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MYRIADPRO-REGULAR SDF.asset");
        }
        if (itemBackgroundSprite == null)
        {
            itemBackgroundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI YELLOW NEW/Map text box.png");
        }
        if (codeBackgroundSprite == null)
        {
            codeBackgroundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI YELLOW NEW/a b c d.png");
        }
#endif

        if (content != null)
        {
            contentRect = content.GetComponent<RectTransform>();
        }

        if (scrollRect == null && content != null)
        {
            scrollRect = content.GetComponentInParent<ScrollRect>();
        }

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        // Auto-find PageNavigationController
        if (pageNavigationController == null)
        {
            pageNavigationController =
                FindFirstObjectByType<PageNavigationController>(
                    FindObjectsInactive.Include
                );
        }

        if (pageNavigationController != null)
        {
            Debug.Log("CountrySelector: PageNavigationController Found");

            if (pageNavigationObject == null)
            {
                pageNavigationObject =
                    pageNavigationController.gameObject;
            }
        }
        else
        {
            Debug.LogError(
                "CountrySelector: PageNavigationController NOT FOUND!"
            );
        }

        // Map highlight marker
        if (mapHighlighter == null)
        {
            mapHighlighter = GetComponent<CountryMapHighlighter>();
            if (mapHighlighter == null)
                mapHighlighter = gameObject.AddComponent<CountryMapHighlighter>();
        }
        mapHighlighter.SetLabelFont(fontAsset);

        // ScrollRect setup
        if (scrollRect != null)
        {
            scrollRect.content = contentRect;
            scrollRect.vertical = true;
            scrollRect.horizontal = false;
            scrollRect.inertia = false;
            scrollRect.decelerationRate = decelerationRate;
            scrollRect.elasticity = elasticity;
            scrollRect.scrollSensitivity = 0f;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            CountryScrollInput input =
                scrollRect.GetComponent<CountryScrollInput>();

            if (input == null)
            {
                input = scrollRect.gameObject.AddComponent<CountryScrollInput>();
            }

            input.Initialize(this);
            input.SetSwipeThreshold(swipeThreshold);                    // NEW
            input.SetHorizontalRejectRatio(horizontalRejectRatio);      // NEW

            Debug.Log("CountrySelector: ScrollRect configured.");
        }
        else
        {
            Debug.LogError("CountrySelector: ScrollRect is NOT assigned.");
        }
    }


    // =========================================================
    // LIFECYCLE
    // =========================================================

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += HandlePageChanged;

        if (PageNavigationController.Instance != null && PageNavigationController.CurrentIndex == 2)
        {
            ShowCountrySelectionUI();
        }
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;
    }

    private void HandlePageChanged(int pageIndex)
    {
        // When arriving on Slide 3 (index 2), ensure selection panel is visible
        // allowing re-selection of country at any time and reset camera to Slide 03 overview
        if (pageIndex == 2)
        {
            if (cameraCoroutine != null)
            {
                StopCoroutine(cameraCoroutine);
                cameraCoroutine = null;
            }
            ShowCountrySelectionUI();
            ResetCameraToSlide3();
        }
    }

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        CreateCountryList();
        SetupScrollView();

        if (searchBar != null)
        {
            searchBar.onValueChanged.RemoveListener(SearchCountry);
            searchBar.onValueChanged.AddListener(SearchCountry);
        }

        ShowCountries("");
    }


    // =========================================================
    // COUNTRY LIST (unchanged � full data set preserved)
    // =========================================================

    private void CreateCountryList()
    {
        countries.Clear();

        countries.Add(new Country("AFGHANISTAN", "YA"));
        countries.Add(new Country("ALBANIA", "ZA"));
        countries.Add(new Country("ALGERIA", "7T"));
        countries.Add(new Country("ANDORRA", "C3"));
        countries.Add(new Country("ANGOLA", "D2"));
        countries.Add(new Country("ARGENTINA", "LV"));
        countries.Add(new Country("ARMENIA", "EK"));
        countries.Add(new Country("AUSTRALIA", "VH"));
        countries.Add(new Country("AUSTRIA", "OE"));
        countries.Add(new Country("AZERBAIJAN", "4K"));
        countries.Add(new Country("BAHAMAS", "C6"));
        countries.Add(new Country("BAHRAIN", "A9C"));
        countries.Add(new Country("BANGLADESH", "S2"));
        countries.Add(new Country("BARBADOS", "8P"));
        countries.Add(new Country("BELARUS", "EW"));
        countries.Add(new Country("BELGIUM", "OO"));
        countries.Add(new Country("BELIZE", "V3"));
        countries.Add(new Country("BENIN", "TY"));
        countries.Add(new Country("BHUTAN", "A5"));
        countries.Add(new Country("BOLIVIA", "CP"));
        countries.Add(new Country("BOTSWANA", "A2"));
        countries.Add(new Country("BRAZIL", "PP"));
        countries.Add(new Country("BRUNEI", "V8"));
        countries.Add(new Country("BULGARIA", "LZ"));
        countries.Add(new Country("BURKINA FASO", "XT"));
        countries.Add(new Country("BURUNDI", "9U"));
        countries.Add(new Country("CAMBODIA", "XU"));
        countries.Add(new Country("CAMEROON", "TJ"));
        countries.Add(new Country("CANADA", "C"));
        countries.Add(new Country("CAPE VERDE", "D4"));
        countries.Add(new Country("CHAD", "TT"));
        countries.Add(new Country("CHILE", "CC"));
        countries.Add(new Country("CHINA", "B"));
        countries.Add(new Country("COLOMBIA", "HK"));
        countries.Add(new Country("COMOROS", "D6"));
        countries.Add(new Country("CONGO", "TN"));
        countries.Add(new Country("COSTA RICA", "TI"));
        countries.Add(new Country("CROATIA", "9A"));
        countries.Add(new Country("CUBA", "CU"));
        countries.Add(new Country("CYPRUS", "5B"));
        countries.Add(new Country("CZECH REPUBLIC", "OK"));
        countries.Add(new Country("DENMARK", "OY"));
        countries.Add(new Country("DJIBOUTI", "J2"));
        countries.Add(new Country("DOMINICA", "J7"));
        countries.Add(new Country("DOMINICAN R", "HI"));
        countries.Add(new Country("ECUADOR", "HC"));
        countries.Add(new Country("EGYPT", "SU"));
        countries.Add(new Country("EL SALVADOR", "YS"));
        countries.Add(new Country("ENGLAND", "G"));
        countries.Add(new Country("ESTONIA", "ES"));
        countries.Add(new Country("ETHIOPIA", "ET"));
        countries.Add(new Country("FIJI", "DQ"));
        countries.Add(new Country("FINLAND", "OH"));
        countries.Add(new Country("FRANCE", "F"));
        countries.Add(new Country("GABON", "TR"));
        countries.Add(new Country("GAMBIA", "C5"));
        countries.Add(new Country("GEORGIA", "4L"));
        countries.Add(new Country("GERMANY", "D"));
        countries.Add(new Country("GHANA", "9G"));
        countries.Add(new Country("GREECE", "SX"));
        countries.Add(new Country("GRENADA", "J3"));
        countries.Add(new Country("GUATEMALA", "TG"));
        countries.Add(new Country("GUINEA", "3X"));
        countries.Add(new Country("GUYANA", "8R"));
        countries.Add(new Country("HAITI", "HH"));
        countries.Add(new Country("HONDURAS", "HR"));
        countries.Add(new Country("HUNGARY", "HA"));
        countries.Add(new Country("ICELAND", "TF"));
        countries.Add(new Country("INDIA", "VT"));
        countries.Add(new Country("INDONESIA", "PK"));
        countries.Add(new Country("IRAN", "EP"));
        countries.Add(new Country("IRAQ", "YI"));
        countries.Add(new Country("IRELAND", "EI"));
        countries.Add(new Country("ISRAEL", "4X"));
        countries.Add(new Country("ITALY", "I"));
        countries.Add(new Country("JAMAICA", "6Y"));
        countries.Add(new Country("JAPAN", "JA"));
        countries.Add(new Country("JORDAN", "JY"));
        countries.Add(new Country("KAZAKHSTAN", "UP"));
        countries.Add(new Country("KENYA", "5Y"));
        countries.Add(new Country("KUWAIT", "9K"));
        countries.Add(new Country("KYRGYZSTAN", "EX"));
        countries.Add(new Country("LATVIA", "YL"));
        countries.Add(new Country("LEBANON", "OD"));
        countries.Add(new Country("LESOTHO", "7P"));
        countries.Add(new Country("LIBERIA", "A8"));
        countries.Add(new Country("LIBYA", "5A"));
        countries.Add(new Country("LIECHTENSTEIN", "HB"));
        countries.Add(new Country("LITHUANIA", "LY"));
        countries.Add(new Country("LUXEMBOURG", "LX"));
        countries.Add(new Country("MADAGASCAR", "5R"));
        countries.Add(new Country("MALAWI", "7Q"));
        countries.Add(new Country("MALAYSIA", "9M"));
        countries.Add(new Country("MALDIVES", "8Q"));
        countries.Add(new Country("MALI", "TZ"));
        countries.Add(new Country("MALTA", "9H"));
        countries.Add(new Country("MAURITIUS", "3B"));
        countries.Add(new Country("MEXICO", "XA"));
        countries.Add(new Country("MOLDOVA", "ER"));
        countries.Add(new Country("MONACO", "3A"));
        countries.Add(new Country("MONGOLIA", "JU"));
        countries.Add(new Country("MONTENEGRO", "4O"));
        countries.Add(new Country("MOROCCO", "CN"));
        countries.Add(new Country("MOZAMBIQUE", "C9"));
        countries.Add(new Country("MYANMAR", "XY"));
        countries.Add(new Country("NAMIBIA", "V5"));
        countries.Add(new Country("NEPAL", "9N"));
        countries.Add(new Country("NETHERLANDS", "PH"));
        countries.Add(new Country("NEW ZEALAND", "ZK"));
        countries.Add(new Country("NICARAGUA", "YN"));
        countries.Add(new Country("NIGER", "5U"));
        countries.Add(new Country("NIGERIA", "5N"));
        countries.Add(new Country("NORWAY", "LN"));
        countries.Add(new Country("OMAN", "A4O"));
        countries.Add(new Country("PAKISTAN", "AP"));
        countries.Add(new Country("PANAMA", "HP"));
        countries.Add(new Country("PAPUA GUINEA", "P2"));
        countries.Add(new Country("PARAGUAY", "ZP"));
        countries.Add(new Country("PERU", "OB"));
        countries.Add(new Country("PHILIPPINES", "RP"));
        countries.Add(new Country("POLAND", "SP"));
        countries.Add(new Country("PORTUGAL", "CS"));
        countries.Add(new Country("QATAR", "A7"));
        countries.Add(new Country("ROMANIA", "YR"));
        countries.Add(new Country("RUSSIA", "RA"));
        countries.Add(new Country("RWANDA", "9XR"));
        countries.Add(new Country("SAUDI ARABIA", "HZ"));
        countries.Add(new Country("SERBIA", "YU"));
        countries.Add(new Country("SEYCHELLES", "S7"));
        countries.Add(new Country("SINGAPORE", "9V"));
        countries.Add(new Country("SLOVAKIA", "OM"));
        countries.Add(new Country("SLOVENIA", "S5"));
        countries.Add(new Country("SOMALIA", "6O"));
        countries.Add(new Country("SOUTH AFRICA", "ZS"));
        countries.Add(new Country("SOUTH KOREA", "HL"));
        countries.Add(new Country("SPAIN", "EC"));
        countries.Add(new Country("SRI LANKA", "4R"));
        countries.Add(new Country("SUDAN", "ST"));
        countries.Add(new Country("SURINAME", "PZ"));
        countries.Add(new Country("SWEDEN", "SE"));
        countries.Add(new Country("SWITZERLAND", "HB"));
        countries.Add(new Country("SYRIA", "YK"));
        countries.Add(new Country("TAIWAN", "B"));
        countries.Add(new Country("TAJIKISTAN", "EY"));
        countries.Add(new Country("TANZANIA", "5H"));
        countries.Add(new Country("THAILAND", "HS"));
        countries.Add(new Country("TUNISIA", "TS"));
        countries.Add(new Country("TURKEY", "TC"));
        countries.Add(new Country("TURKMENISTAN", "EZ"));
        countries.Add(new Country("UGANDA", "5X"));
        countries.Add(new Country("UKRAINE", "UR"));
        countries.Add(new Country("UAE", "A6"));
        countries.Add(new Country("UNITED KINGDOM", "G"));
        countries.Add(new Country("UNITED STATES", "N"));
        countries.Add(new Country("URUGUAY", "CX"));
        countries.Add(new Country("UZBEKISTAN", "UK"));
        countries.Add(new Country("VENEZUELA", "YV"));
        countries.Add(new Country("VIETNAM", "VN"));
        countries.Add(new Country("YEMEN", "7O"));
        countries.Add(new Country("ZAMBIA", "9J"));
        countries.Add(new Country("ZIMBABWE", "Z"));
    }


    // =========================================================
    // SCROLL VIEW SETUP
    // =========================================================

    private void SetupScrollView()
    {
        if (content == null)
            return;

        // CanvasGroup for fading (NEW)
        contentCanvasGroup = content.GetComponent<CanvasGroup>();

        if (contentCanvasGroup == null)
        {
            contentCanvasGroup = content.gameObject.AddComponent<CanvasGroup>();
        }

        contentCanvasGroup.alpha = 1f;

        // Layout group + fitter
        VerticalLayoutGroup layout =
            content.GetComponent<VerticalLayoutGroup>();

        if (layout == null)
        {
            layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        }

        layout.spacing = spacing;
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter =
            content.GetComponent<ContentSizeFitter>();

        if (fitter == null)
        {
            fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        }

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ----------------------------------------------
        // DEAD-ZONE FIX (NEW)
        // Add a transparent raycast catcher on the ScrollRect's
        // own GameObject so wheel/swipe register over empty space.
        // ----------------------------------------------
        if (scrollRect != null)
        {
            Image catcher = scrollRect.GetComponent<Image>();

            if (catcher == null)
            {
                catcher = scrollRect.gameObject.AddComponent<Image>();
                catcher.color = new Color(1f, 1f, 1f, 0f);
            }

            catcher.raycastTarget = true;
        }

        UpdatePageIndicator(); // NEW
    }


    // =========================================================
    // SEARCH
    // =========================================================

    public void SearchCountry(string searchText)
    {
        if (searchText == null)
            searchText = "";

        searchText = searchText.Trim().ToUpper();

        ShowCountries(searchText);
    }


    private static string ToTitleCase(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text.ToLowerInvariant());
    }

    private void ShowCountries(string searchText)
    {
        filteredCountries.Clear();

        foreach (Country country in countries)
        {
            if (
                string.IsNullOrEmpty(searchText) ||
                country.countryName.IndexOf(searchText, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                country.aircraftCode.IndexOf(searchText, System.StringComparison.OrdinalIgnoreCase) >= 0
            )
            {
                filteredCountries.Add(country);
            }
        }

        totalPages =
            Mathf.CeilToInt(
                (float)filteredCountries.Count /
                Mathf.Max(1, countriesPerPage)
            );

        currentPage = 0;

        // Immediate rebuild � search is a discrete action, no transition
        RebuildContent();

        UpdatePageIndicator();

        StartCoroutine(ResetScrollNextFrame());
    }


    // =========================================================
    // PAGE NAVIGATION
    // =========================================================

    public void GoToNextPage()
    {
        if (isPageTransitioning) return;                    // NEW
        if (totalPages <= 1) return;
        if (currentPage >= totalPages - 1) return;

        StartPageTransition(currentPage + 1);               // NEW
    }


    public void GoToPreviousPage()
    {
        if (isPageTransitioning) return;                    // NEW
        if (currentPage <= 0) return;

        StartPageTransition(currentPage - 1);               // NEW
    }


    // =========================================================
    // PAGE TRANSITION (NEW)
    // =========================================================

    private void StartPageTransition(int newPage)
    {
        if (pageTransitionRoutine != null)
        {
            StopCoroutine(pageTransitionRoutine);
            pageTransitionRoutine = null;
        }

        pageTransitionRoutine = StartCoroutine(PageTransitionRoutine(newPage));
    }


    private IEnumerator PageTransitionRoutine(int newPage)
    {
        if (contentRect == null || contentCanvasGroup == null)
            yield break;

        isPageTransitioning = true;

        int oldPage = currentPage;
        currentPage = newPage;

        // Next page = 1, previous page = -1
        float direction = (newPage > oldPage) ? 1f : -1f;

        Vector2 restPos = contentRect.anchoredPosition;

        float halfDuration = Mathf.Max(0.01f, transitionDuration * 0.5f);

        // ----------------------------------------------
        // Phase 1: fade out + slide out
        // Next page:     old list slides UP     (+Y)
        // Previous page: old list slides DOWN   (-Y)
        // ----------------------------------------------
        float t = 0f;

        while (t < halfDuration)
        {
            t += Time.deltaTime;

            float p = transitionEase.Evaluate(
                Mathf.Clamp01(t / halfDuration)
            );

            contentCanvasGroup.alpha = 1f - p;

            contentRect.anchoredPosition =
                restPos +
                new Vector2(0f, direction * transitionSlideDistance * p);

            yield return null;
        }

        contentCanvasGroup.alpha = 0f;

        contentRect.anchoredPosition =
            restPos +
            new Vector2(0f, direction * transitionSlideDistance);

        // ----------------------------------------------
        // Rebuild while hidden
        // ----------------------------------------------
        RebuildContent();
        UpdatePageIndicator();

        // New content starts on the OPPOSITE side:
        // Next page:     new list starts BELOW    (-Y) and slides up
        // Previous page: new list starts ABOVE    (+Y) and slides down
        contentRect.anchoredPosition =
            restPos +
            new Vector2(0f, -direction * transitionSlideDistance);

        // Let layout settle
        yield return null;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

        // Reset scroll to top while invisible
        if (scrollRect != null)
        {
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;
        }

        // ----------------------------------------------
        // Phase 2: fade in + slide in
        // ----------------------------------------------
        Vector2 startPos = contentRect.anchoredPosition;
        t = 0f;

        while (t < halfDuration)
        {
            t += Time.deltaTime;

            float p = transitionEase.Evaluate(
                Mathf.Clamp01(t / halfDuration)
            );

            contentCanvasGroup.alpha = p;

            contentRect.anchoredPosition =
                Vector2.Lerp(startPos, restPos, p);

            yield return null;
        }

        contentCanvasGroup.alpha = 1f;
        contentRect.anchoredPosition = restPos;

        isPageTransitioning = false;
        pageTransitionRoutine = null;
    }


    // =========================================================
    // REBUILD CONTENT (extracted from old ShowCurrentPage)
    // =========================================================

    private void RebuildContent()
    {
        ClearContent();

        if (filteredCountries.Count == 0)
        {
            CreateMessageText("NO COUNTRY FOUND");
            return;
        }

        int startIndex = currentPage * countriesPerPage;

        int endIndex =
            Mathf.Min(
                startIndex + countriesPerPage,
                filteredCountries.Count
            );

        for (int i = startIndex; i < endIndex; i++)
        {
            CreateCountryText(filteredCountries[i]);
        }
    }


    // =========================================================
    // PAGE INDICATOR (NEW)
    // =========================================================

    private void UpdatePageIndicator()
    {
        if (pageIndicatorText == null) return;

        if (fontAsset != null)
        {
            pageIndicatorText.font = fontAsset;
        }

        if (totalPages <= 1)
        {
            pageIndicatorText.gameObject.SetActive(false);
            return;
        }

        pageIndicatorText.gameObject.SetActive(true);
        pageIndicatorText.text = (currentPage + 1) + " / " + totalPages;
    }


    // =========================================================
    // CREATE COUNTRY TEXT
    // =========================================================

    private void CreateCountryText(Country country)
    {
        GameObject countryObject =
            new GameObject(country.countryName + "_Item");

        countryObject.transform.SetParent(content, false);

        RectTransform itemRect =
            countryObject.AddComponent<RectTransform>();

        itemRect.anchorMin = new Vector2(0f, 1f);
        itemRect.anchorMax = new Vector2(1f, 1f);
        itemRect.pivot = new Vector2(0.5f, 1f);
        itemRect.offsetMin = Vector2.zero;
        itemRect.offsetMax = Vector2.zero;
        itemRect.localScale = Vector3.one;

        LayoutElement layoutElement =
            countryObject.AddComponent<LayoutElement>();

        layoutElement.minHeight = itemHeight;
        layoutElement.preferredHeight = itemHeight;
        layoutElement.flexibleHeight = 0f;
        layoutElement.flexibleWidth = 1f;

        // Background Image using "Map text box.png"
        Image bgImage = countryObject.AddComponent<Image>();
        if (itemBackgroundSprite != null)
        {
            bgImage.sprite = itemBackgroundSprite;
            bgImage.type = Image.Type.Simple;
            bgImage.preserveAspect = false;
        }
        bgImage.raycastTarget = true;

        // 1. Country Name Text (Left Section)
        GameObject nameObj = new GameObject("CountryName_Text");
        nameObj.transform.SetParent(countryObject.transform, false);

        RectTransform nameRect = nameObj.AddComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0f, 0f);
        nameRect.anchorMax = new Vector2(0.83f, 1f);
        nameRect.pivot = new Vector2(0f, 0.5f);
        nameRect.offsetMin = new Vector2(25f, 0f);
        nameRect.offsetMax = new Vector2(-10f, 0f);
        nameRect.localScale = Vector3.one;

        TextMeshProUGUI nameText = nameObj.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null)
        {
            nameText.font = fontAsset;
        }
        nameText.text = ToTitleCase(country.countryName);
        nameText.fontSize = fontSize;
        nameText.color = textColor;
        nameText.alignment = TextAlignmentOptions.Left;
        nameText.verticalAlignment = VerticalAlignmentOptions.Middle;
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 14;
        nameText.fontSizeMax = fontSize;
        nameText.raycastTarget = false;
        nameText.margin = Vector4.zero;

        // 2. Country Code Badge Background (Right Section)
        GameObject codeBgObj = new GameObject("CountryCode_Bg");
        codeBgObj.transform.SetParent(countryObject.transform, false);

        RectTransform codeBgRect = codeBgObj.AddComponent<RectTransform>();
        codeBgRect.anchorMin = new Vector2(0.83f, 0f);
        codeBgRect.anchorMax = new Vector2(1f, 1f);
        codeBgRect.pivot = new Vector2(1f, 0.5f);
        codeBgRect.offsetMin = new Vector2(4f, 4f);
        codeBgRect.offsetMax = new Vector2(-6f, -4f);
        codeBgRect.localScale = Vector3.one;

        Image codeBgImage = codeBgObj.AddComponent<Image>();
        if (codeBackgroundSprite != null)
        {
            codeBgImage.sprite = codeBackgroundSprite;
            codeBgImage.type = (codeBackgroundSprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple;
            codeBgImage.preserveAspect = false;
        }
        codeBgImage.raycastTarget = false;

        // 3. Country Code Text (Inside Right Badge)
        GameObject codeObj = new GameObject("CountryCode_Text");
        codeObj.transform.SetParent(codeBgObj.transform, false);

        RectTransform codeRect = codeObj.AddComponent<RectTransform>();
        codeRect.anchorMin = Vector2.zero;
        codeRect.anchorMax = Vector2.one;
        codeRect.pivot = new Vector2(0.5f, 0.5f);
        codeRect.offsetMin = new Vector2(4f, 0f);
        codeRect.offsetMax = new Vector2(-4f, 0f);
        codeRect.localScale = Vector3.one;

        TextMeshProUGUI codeText = codeObj.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null)
        {
            codeText.font = fontAsset;
        }
        codeText.text = country.aircraftCode.ToUpperInvariant();
        codeText.fontSize = fontSize;
        codeText.color = codeTextColor;
        codeText.alignment = TextAlignmentOptions.Center;
        codeText.verticalAlignment = VerticalAlignmentOptions.Middle;
        codeText.textWrappingMode = TextWrappingModes.NoWrap;
        codeText.overflowMode = TextOverflowModes.Ellipsis;
        codeText.enableAutoSizing = true;
        codeText.fontSizeMin = 14;
        codeText.fontSizeMax = fontSize;
        codeText.raycastTarget = false;
        codeText.margin = Vector4.zero;

        CountryClickHandler clickHandler =
            countryObject.AddComponent<CountryClickHandler>();

        clickHandler.Initialize(this, country);
    }


    // =========================================================
    // CLICK HANDLER (unchanged)
    // =========================================================

    private class CountryClickHandler :
        MonoBehaviour,
        IPointerClickHandler
    {
        private CountrySelector selector;
        private Country country;

        public void Initialize(
            CountrySelector owner,
            Country selectedCountry
        )
        {
            selector = owner;
            country = selectedCountry;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (selector != null && country != null)
            {
                selector.OnCountryClicked(country);
            }
        }
    }


    // =========================================================
    // COUNTRY CLICKED (unchanged)
    // =========================================================

    private void OnCountryClicked(Country country)
    {
        if (country == null)
            return;

        string name = country.countryName.ToUpper();

        PageNavigationController.SetSelectedCountryCode(
            country.aircraftCode
        );

        Debug.Log(
            "Country Selected: " + name +
            " | Identification Code: " + country.aircraftCode
        );

        // Pin the selected country on the world map
        if (mapHighlighter != null)
            mapHighlighter.Highlight(country.countryName, country.aircraftCode);

        EnablePageNavigation();
        HideCountrySelectionUI();

        Transform target = null;

        if (name == "INDIA") target = indiaCameraAngle;
        else if (IsAsia(name)) target = asiaCameraAngle;
        else if (IsEurope(name)) target = europeCameraAngle;
        else if (IsAfrica(name)) target = africaCameraAngle;
        else if (IsAustralia(name)) target = australiaCameraAngle;
        else if (IsNorthAmerica(name)) target = northAmericaCameraAngle;
        else if (IsSouthAmerica(name)) target = southAmericaCameraAngle;

        if (target == null)
        {
            Debug.LogWarning("Camera angle missing for: " + name);
            return;
        }

        if (cameraCoroutine != null)
        {
            StopCoroutine(cameraCoroutine);
        }

        cameraCoroutine = StartCoroutine(SmoothCameraMove(target));
    }


    // =========================================================
    // ENABLE PAGE NAVIGATION (unchanged)
    // =========================================================

    private void EnablePageNavigation()
    {
        if (pageNavigationObject != null)
        {
            pageNavigationObject.SetActive(true);
        }

        if (pageNavigationController != null)
        {
            pageNavigationController.enabled = true;
            pageNavigationController.EnableNavigationButtons();
        }

        // Unlock CommonUI Next button and trigger cyan pulse highlight
        PageNavigationController.RequestNavigationUnlock();
    }


    // =========================================================
    // HIDE / SHOW COUNTRY UI (unchanged)
    // =========================================================

    private void HideCountrySelectionUI()
    {
        if (countrySelectionPanel != null)
        {
            countrySelectionPanel.SetActive(false);
            return;
        }

        if (searchBar != null)
            searchBar.gameObject.SetActive(false);

        if (scrollRect != null)
            scrollRect.gameObject.SetActive(false);
    }


    public void ShowCountrySelectionUI()
    {
        if (countrySelectionPanel != null)
        {
            countrySelectionPanel.SetActive(true);
        }
        else
        {
            if (searchBar != null)
                searchBar.gameObject.SetActive(true);

            if (scrollRect != null)
                scrollRect.gameObject.SetActive(true);
        }

        // When country UI is opened on slide 3, ensure camera returns to overview
        if (PageNavigationController.CurrentIndex == 2)
        {
            ResetCameraToSlide3();
        }
    }

    public void ResetCameraToSlide3()
    {
        if (GlobalCameraController.Instance != null)
        {
            GlobalCameraController.Instance.MoveToSlide3Overview();
            return;
        }

        Transform target = defaultSlide3CameraAngle;
        if (target != null)
        {
            if (cameraCoroutine != null)
            {
                StopCoroutine(cameraCoroutine);
                cameraCoroutine = null;
            }
            cameraCoroutine = StartCoroutine(SmoothCameraMove(target));
        }
        else
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.transform.SetPositionAndRotation(
                    GlobalCameraController.Slide3DefaultPosition,
                    GlobalCameraController.Slide3DefaultRotation
                );
            }
        }
    }


    // =========================================================
    // CONTINENT CHECKS (unchanged)
    // =========================================================

    private bool IsAsia(string name)
    {
        string[] list =
        {
            "AFGHANISTAN","RUSSIA","BANGLADESH","PAKISTAN","ARMENIA",
            "AZERBAIJAN","BAHRAIN","BHUTAN","BRUNEI","CAMBODIA","CHINA",
            "CYPRUS","GEORGIA","INDONESIA","IRAN","IRAQ","ISRAEL","JAPAN",
            "JORDAN","KAZAKHSTAN","KUWAIT","KYRGYZSTAN","LEBANON","MALAYSIA",
            "MALDIVES","MONGOLIA","MYANMAR","NEPAL","OMAN","PHILIPPINES",
            "QATAR","SAUDI ARABIA","SINGAPORE","SOUTH KOREA","SRI LANKA",
            "SYRIA","TAIWAN","TAJIKISTAN","THAILAND","TURKEY","TURKMENISTAN",
            "UAE","UZBEKISTAN","VIETNAM","YEMEN"
        };

        return System.Array.IndexOf(list, name) >= 0;
    }


    private bool IsEurope(string name)
    {
        string[] list =
        {
            "ALBANIA","ENGLAND","BELGIUM","BULGARIA","CROATIA",
            "CZECH REPUBLIC","DENMARK","ESTONIA","FINLAND","FRANCE",
            "GERMANY","GREECE","HUNGARY","ICELAND","IRELAND","ITALY",
            "LATVIA","LIECHTENSTEIN","LITHUANIA","LUXEMBOURG","MALTA",
            "MOLDOVA","MONACO","MONTENEGRO","NETHERLANDS","NORWAY",
            "POLAND","PORTUGAL","ROMANIA","SERBIA","SLOVAKIA","SLOVENIA",
            "SPAIN","SWEDEN","SWITZERLAND","UKRAINE","UNITED KINGDOM",
            "ANDORRA","AUSTRIA","BELARUS"
        };

        return System.Array.IndexOf(list, name) >= 0;
    }


    private bool IsAfrica(string name)
    {
        string[] list =
        {
            "ALGERIA","ANGOLA","BENIN","BOTSWANA","BURKINA FASO","BURUNDI",
            "CAMEROON","CAPE VERDE","CHAD","COMOROS","CONGO","DJIBOUTI",
            "EGYPT","ETHIOPIA","GABON","GAMBIA","GHANA","GUINEA","KENYA",
            "LESOTHO","LIBERIA","LIBYA","MADAGASCAR","MALAWI","MALI",
            "MAURITIUS","MOROCCO","MOZAMBIQUE","NAMIBIA","NIGER","NIGERIA",
            "RWANDA","SEYCHELLES","SOMALIA","SOUTH AFRICA","SUDAN",
            "TANZANIA","TUNISIA","UGANDA","ZAMBIA","ZIMBABWE"
        };

        return System.Array.IndexOf(list, name) >= 0;
    }


    private bool IsAustralia(string name)
    {
        string[] list =
        {
            "AUSTRALIA","FIJI","NEW ZEALAND","PAPUA GUINEA"
        };

        return System.Array.IndexOf(list, name) >= 0;
    }


    private bool IsNorthAmerica(string name)
    {
        string[] list =
        {
            "BAHAMAS","BARBADOS","BELIZE","CANADA","COSTA RICA","CUBA",
            "DOMINICA","DOMINICAN R","EL SALVADOR","GRENADA","GUATEMALA",
            "HAITI","HONDURAS","JAMAICA","MEXICO","NICARAGUA","PANAMA",
            "UNITED STATES"
        };

        return System.Array.IndexOf(list, name) >= 0;
    }


    private bool IsSouthAmerica(string name)
    {
        string[] list =
        {
            "ARGENTINA","BOLIVIA","BRAZIL","CHILE","COLOMBIA","ECUADOR",
            "GUYANA","PARAGUAY","PERU","SURINAME","URUGUAY","VENEZUELA"
        };

        return System.Array.IndexOf(list, name) >= 0;
    }


    // =========================================================
    // CAMERA SMOOTH MOVE (unchanged)
    // =========================================================

    private IEnumerator SmoothCameraMove(Transform target)
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null || target == null)
            yield break;

        Transform cam = mainCamera.transform;

        Vector3 startPosition = cam.position;
        Quaternion startRotation = cam.rotation;

        Vector3 targetPosition = target.position;
        Quaternion targetRotation = target.rotation;

        float time = 0f;

        while (time < cameraMoveDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / cameraMoveDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            cam.position = Vector3.Lerp(startPosition, targetPosition, t);
            cam.rotation = Quaternion.Slerp(startRotation, targetRotation, t);

            yield return null;
        }

        cam.position = targetPosition;
        cam.rotation = targetRotation;

        cameraCoroutine = null;
    }


    // =========================================================
    // MESSAGE TEXT (unchanged)
    // =========================================================

    private void CreateMessageText(string message)
    {
        GameObject messageObject = new GameObject("Message_Item");
        messageObject.transform.SetParent(content, false);

        RectTransform itemRect =
            messageObject.AddComponent<RectTransform>();

        itemRect.anchorMin = new Vector2(0f, 1f);
        itemRect.anchorMax = new Vector2(1f, 1f);
        itemRect.pivot = new Vector2(0.5f, 1f);
        itemRect.offsetMin = Vector2.zero;
        itemRect.offsetMax = Vector2.zero;

        LayoutElement layoutElement =
            messageObject.AddComponent<LayoutElement>();

        layoutElement.minHeight = itemHeight;
        layoutElement.preferredHeight = itemHeight;

        TextMeshProUGUI text =
            messageObject.AddComponent<TextMeshProUGUI>();

        if (fontAsset != null)
        {
            text.font = fontAsset;
        }

        text.text = message;
        text.fontSize = fontSize;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.verticalAlignment = VerticalAlignmentOptions.Middle;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }


    // =========================================================
    // CLEAR CONTENT (unchanged)
    // =========================================================

    private void ClearContent()
    {
        if (content == null) return;

        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Destroy(content.GetChild(i).gameObject);
        }
    }


    // =========================================================
    // RESET SCROLL (unchanged)
    // =========================================================

    private IEnumerator ResetScrollNextFrame()
    {
        yield return null;

        if (scrollRect == null || contentRect == null)
            yield break;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

        yield return null;

        scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = 1f;
    }


    // =========================================================
    // CLEAR SEARCH (unchanged)
    // =========================================================

    public void ClearSearch()
    {
        if (searchBar != null)
        {
            searchBar.SetTextWithoutNotify("");
        }

        ShowCountries("");
    }


    // =========================================================
    // DESTROY (unchanged)
    // =========================================================

    private void OnDestroy()
    {
        StopAllCoroutines();

        if (searchBar != null)
        {
            searchBar.onValueChanged.RemoveListener(SearchCountry);
        }
    }
}


// =============================================================
// COUNTRY SCROLL INPUT (MODIFIED)
// - Threshold and horizontal reject come from CountrySelector
// - Wheel direction flipped: wheel down = next, wheel up = previous
// =============================================================
public class CountryScrollInput :
    MonoBehaviour,
    IBeginDragHandler,
    IEndDragHandler,
    IScrollHandler
{
    private CountrySelector countrySelector;

    private Vector2 startPos;      // was float startY
    private float swipeThreshold = 50f;
    private float horizontalRejectRatio = 0.8f;

    public void Initialize(CountrySelector selector)
    {
        countrySelector = selector;
    }

    public void SetSwipeThreshold(float threshold)
    {
        swipeThreshold = Mathf.Max(1f, threshold);
    }

    public void SetHorizontalRejectRatio(float ratio)
    {
        horizontalRejectRatio = Mathf.Max(0f, ratio);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        startPos = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (countrySelector == null) return;
        if (countrySelector.IsPageTransitioning) return;

        Vector2 delta = eventData.position - startPos;

        // Reject mostly-horizontal drags
        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * horizontalRejectRatio)
            return;

        // Swipe up = next page (unchanged)
        if (delta.y > swipeThreshold)
        {
            countrySelector.GoToNextPage();
        }
        // Swipe down = previous page (unchanged)
        else if (delta.y < -swipeThreshold)
        {
            countrySelector.GoToPreviousPage();
        }
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (countrySelector == null) return;
        if (countrySelector.IsPageTransitioning) return;

        // FLIPPED: wheel down (scrollDelta.y < 0) = next page
        if (eventData.scrollDelta.y < 0f)
        {
            countrySelector.GoToNextPage();
        }
        // Wheel up (scrollDelta.y > 0) = previous page
        else if (eventData.scrollDelta.y > 0f)
        {
            countrySelector.GoToPreviousPage();
        }
    }
}