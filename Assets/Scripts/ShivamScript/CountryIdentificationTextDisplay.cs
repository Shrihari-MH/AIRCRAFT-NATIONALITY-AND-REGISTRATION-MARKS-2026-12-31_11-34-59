
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class CountryIdentificationTextDisplay : MonoBehaviour
{
    // =========================================================
    // 6 TMP TEXT REFERENCES
    // =========================================================

    [Header("Country Identification TMP Texts")]
    [SerializeField] private TMP_Text text1;
    [SerializeField] private TMP_Text text2;
    [SerializeField] private TMP_Text text3;
    [SerializeField] private TMP_Text text4;
    [SerializeField] private TMP_Text text5;
    [SerializeField] private TMP_Text text6;

    // =========================================================
    // TEXT FORMAT
    // =========================================================

    [Header("Text Format")]
    [SerializeField] private string suffixText = " - ABC";

    // =========================================================
    // DISPLAY SETTINGS
    // =========================================================

    [Header("Display Settings")]
    [SerializeField] private bool hideWhenNoCountrySelected = true;

    // =========================================================
    // LOWER TEXT VISIBILITY
    // =========================================================

    [Header("Lower Text Visibility")]

    [Tooltip("Start mein neeche wale 3 text hide rahenge.")]
    [SerializeField] private bool lowerTextsVisible = false;

    // =========================================================
    // SLIDER TEXT SIZE
    // =========================================================

    [Header("Slider Text Size")]

    [Tooltip("Apna Slider yahan drag karo.")]
    [SerializeField] private Slider sizeSlider;

    [Tooltip("Slider minimum par text size.")]
    [SerializeField] private float minimumTextSize = 0f;

    [Tooltip("Slider maximum par text size.")]
    [SerializeField] private float maximumTextSize = 2f;

    // =========================================================
    // PAGE-WISE TEXT SIZE
    // =========================================================

    [Header("Page Wise Text Size")]

    [SerializeField] private float defaultTextSize = 40f;

    private Dictionary<int, float> pageTextSizes =
        new Dictionary<int, float>();

    // =========================================================
    // WORLD POSITION SETTINGS
    // =========================================================

    [Header("World Position Settings")]

    [SerializeField] private bool keepWorldPosition = true;

    [SerializeField] private bool allowDragging = false;

    private bool previousAllowDragging = false;

    // =========================================================
    // COUNTRY CODE
    // =========================================================

    private string lastCountryCode = "";

    // =========================================================
    // CURRENT PAGE
    // =========================================================

    private int currentPageIndex = 0;

    // =========================================================
    // SAVED WORLD TRANSFORM DATA
    // =========================================================

    private Vector3 text1Position;
    private Quaternion text1Rotation;
    private Vector3 text1Scale;

    private Vector3 text2Position;
    private Quaternion text2Rotation;
    private Vector3 text2Scale;

    private Vector3 text3Position;
    private Quaternion text3Rotation;
    private Vector3 text3Scale;

    private Vector3 text4Position;
    private Quaternion text4Rotation;
    private Vector3 text4Scale;

    private Vector3 text5Position;
    private Quaternion text5Rotation;
    private Vector3 text5Scale;

    private Vector3 text6Position;
    private Quaternion text6Rotation;
    private Vector3 text6Scale;

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        SaveWorldPositions();

        previousAllowDragging = allowDragging;

        lastCountryCode =
            PageNavigationController.SelectedCountryCode;

        if (PageNavigationController.Instance != null)
        {
            currentPageIndex =
                PageNavigationController.CurrentIndex;
        }
        else
        {
            currentPageIndex = 0;
        }

        if (!pageTextSizes.ContainsKey(currentPageIndex))
        {
            pageTextSizes[currentPageIndex] =
                defaultTextSize;
        }

        UpdateAllTexts();
        ApplyCurrentPageTextSize();
        UpdateLowerTextVisibility();

        SetupSlider();
    }

    // =========================================================
    // SETUP SLIDER
    // =========================================================

    private void SetupSlider()
    {
        if (sizeSlider == null)
            return;

        sizeSlider.onValueChanged.RemoveListener(
            OnSizeSliderChanged);

        sizeSlider.onValueChanged.AddListener(
            OnSizeSliderChanged);
    }

    // =========================================================
    // ON ENABLE
    // =========================================================

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged -=
            OnPageChanged;

        PageNavigationController.OnPageChanged +=
            OnPageChanged;

        UpdateAllTexts();

        if (PageNavigationController.Instance != null)
        {
            currentPageIndex =
                PageNavigationController.CurrentIndex;
        }

        ApplyCurrentPageTextSize();
        UpdateLowerTextVisibility();

        SetupSlider();
    }

    // =========================================================
    // ON DISABLE
    // =========================================================

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -=
            OnPageChanged;

        if (sizeSlider != null)
        {
            sizeSlider.onValueChanged.RemoveListener(
                OnSizeSliderChanged);
        }
    }

    // =========================================================
    // PAGE CHANGED
    // =========================================================

    private void OnPageChanged(int pageIndex)
    {
        currentPageIndex = pageIndex;

        if (!pageTextSizes.ContainsKey(currentPageIndex))
        {
            pageTextSizes[currentPageIndex] =
                defaultTextSize;
        }

        UpdateAllTexts();
        ApplyCurrentPageTextSize();
        UpdateSliderFromCurrentPageSize();
        UpdateLowerTextVisibility();
    }

    // =========================================================
    // SLIDER VALUE CHANGED
    // =========================================================

    private void OnSizeSliderChanged(float sliderValue)
    {
        if (sizeSlider == null)
            return;

        float normalizedValue =
            Mathf.InverseLerp(
                sizeSlider.minValue,
                sizeSlider.maxValue,
                sliderValue);

        float newTextSize =
            Mathf.Lerp(
                minimumTextSize,
                maximumTextSize,
                normalizedValue);

        pageTextSizes[currentPageIndex] =
            newTextSize;

        // Sirf Text1, Text2, Text3 ka size change hoga
        ApplyTextSize(newTextSize);
    }

    // =========================================================
    // APPLY CURRENT PAGE TEXT SIZE
    // =========================================================

    private void ApplyCurrentPageTextSize()
    {
        float size;

        if (pageTextSizes.TryGetValue(
            currentPageIndex,
            out size))
        {
            ApplyTextSize(size);
        }
        else
        {
            ApplyTextSize(defaultTextSize);

            pageTextSizes[currentPageIndex] =
                defaultTextSize;
        }
    }

  

private void ApplyTextSize(float size)
{
    SetTextSize(text4, size);
    SetTextSize(text5, size);
    SetTextSize(text6, size);

}

    

    private void SetTextSize(
        TMP_Text target,
        float size)
    {
        if (target == null)
            return;

        target.fontSize = size;
    }

    
    private void Update()
    {
        

        if (previousAllowDragging && !allowDragging)
        {
            SaveWorldPositions();
        }

        previousAllowDragging = allowDragging;



        string currentCode =
            PageNavigationController.SelectedCountryCode;

        if (currentCode != lastCountryCode)
        {
            lastCountryCode = currentCode;

            UpdateAllTexts();
        }

        // =====================================================
        // KEEP WORLD POSITION
        // =====================================================

        if (keepWorldPosition && !allowDragging)
        {
            RestoreWorldPositions();
        }
    }

    // =========================================================
    // LOWER TEXT VISIBILITY
    // =========================================================

    private void UpdateLowerTextVisibility()
    {
        if (text4 != null)
            text4.gameObject.SetActive(lowerTextsVisible);

        if (text5 != null)
            text5.gameObject.SetActive(lowerTextsVisible);

        if (text6 != null)
            text6.gameObject.SetActive(lowerTextsVisible);
    }

    // =========================================================
    // SHOW LOWER TEXTS AFTER UPPER TEXT DRAG
    // =========================================================

    public void ShowLowerTextsAfterUpperDrag()
    {
        lowerTextsVisible = true;

        UpdateLowerTextVisibility();
    }

    // =========================================================
    // HIDE LOWER TEXTS
    // =========================================================

    public void HideLowerTexts()
    {
        lowerTextsVisible = false;

        UpdateLowerTextVisibility();
    }

    // =========================================================
    // UPDATE SLIDER FROM CURRENT PAGE SIZE
    // =========================================================

    private void UpdateSliderFromCurrentPageSize()
    {
        if (sizeSlider == null)
            return;

        float currentSize;

        if (!pageTextSizes.TryGetValue(
            currentPageIndex,
            out currentSize))
        {
            currentSize = defaultTextSize;
        }

        float normalized =
            Mathf.InverseLerp(
                minimumTextSize,
                maximumTextSize,
                currentSize);

        float sliderValue =
            Mathf.Lerp(
                sizeSlider.minValue,
                sizeSlider.maxValue,
                normalized);

        sizeSlider.onValueChanged.RemoveListener(
            OnSizeSliderChanged);

        sizeSlider.value = sliderValue;

        sizeSlider.onValueChanged.AddListener(
            OnSizeSliderChanged);
    }

    // =========================================================
    // SAVE WORLD POSITIONS
    // =========================================================

    private void SaveWorldPositions()
    {
        SaveTransform(
            text1,
            ref text1Position,
            ref text1Rotation,
            ref text1Scale);

        SaveTransform(
            text2,
            ref text2Position,
            ref text2Rotation,
            ref text2Scale);

        SaveTransform(
            text3,
            ref text3Position,
            ref text3Rotation,
            ref text3Scale);

        SaveTransform(
            text4,
            ref text4Position,
            ref text4Rotation,
            ref text4Scale);

        SaveTransform(
            text5,
            ref text5Position,
            ref text5Rotation,
            ref text5Scale);

        SaveTransform(
            text6,
            ref text6Position,
            ref text6Rotation,
            ref text6Scale);
    }

    private void SaveTransform(
        TMP_Text target,
        ref Vector3 position,
        ref Quaternion rotation,
        ref Vector3 scale)
    {
        if (target == null)
            return;

        position = target.transform.position;
        rotation = target.transform.rotation;
        scale = target.transform.lossyScale;
    }

    // =========================================================
    // RESTORE WORLD POSITIONS
    // =========================================================

    private void RestoreWorldPositions()
    {
        RestoreTransform(
            text1,
            text1Position,
            text1Rotation,
            text1Scale);

        RestoreTransform(
            text2,
            text2Position,
            text2Rotation,
            text2Scale);

        RestoreTransform(
            text3,
            text3Position,
            text3Rotation,
            text3Scale);

        RestoreTransform(
            text4,
            text4Position,
            text4Rotation,
            text4Scale);

        RestoreTransform(
            text5,
            text5Position,
            text5Rotation,
            text5Scale);

        RestoreTransform(
            text6,
            text6Position,
            text6Rotation,
            text6Scale);
    }

    private void RestoreTransform(
        TMP_Text target,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale)
    {
        if (target == null)
            return;

        target.transform.position = position;
        target.transform.rotation = rotation;

        RestoreWorldScale(
            target.transform,
            scale);
    }

    // =========================================================
    // RESTORE WORLD SCALE
    // =========================================================

    private void RestoreWorldScale(
        Transform target,
        Vector3 desiredWorldScale)
    {
        if (target == null)
            return;

        Transform parent = target.parent;

        if (parent == null)
        {
            target.localScale = desiredWorldScale;
            return;
        }

        Vector3 parentScale = parent.lossyScale;

        float x =
            parentScale.x != 0f
                ? desiredWorldScale.x / parentScale.x
                : target.localScale.x;

        float y =
            parentScale.y != 0f
                ? desiredWorldScale.y / parentScale.y
                : target.localScale.y;

        float z =
            parentScale.z != 0f
                ? desiredWorldScale.z / parentScale.z
                : target.localScale.z;

        target.localScale =
            new Vector3(x, y, z);
    }

    // =========================================================
    // UPDATE ALL 6 TEXTS
    // =========================================================

    private void UpdateAllTexts()
    {
        string selectedCode =
            PageNavigationController.SelectedCountryCode;

        if (string.IsNullOrEmpty(selectedCode))
        {
            if (hideWhenNoCountrySelected)
            {
                SetText(text1, "");
                SetText(text2, "");
                SetText(text3, "");
                SetText(text4, "");
                SetText(text5, "");
                SetText(text6, "");
            }

            return;
        }

        string finalText =
            selectedCode + suffixText;

        SetText(text1, finalText);
        SetText(text2, finalText);
        SetText(text3, finalText);
        SetText(text4, finalText);
        SetText(text5, finalText);
        SetText(text6, finalText);
    }

    // =========================================================
    // SET TEXT
    // =========================================================

    private void SetText(
        TMP_Text target,
        string value)
    {
        if (target == null)
            return;

        target.text = value;
    }

    // =========================================================
    // PUBLIC REFRESH
    // =========================================================

    public void RefreshCountryCode()
    {
        UpdateAllTexts();
        ApplyCurrentPageTextSize();
        UpdateLowerTextVisibility();
    }

    // =========================================================
    // PUBLIC SAVE POSITION
    // =========================================================

    public void SavePositionsAgain()
    {
        SaveWorldPositions();
    }

    // =========================================================
    // PUBLIC DRAG CONTROLS
    // =========================================================

    public void EnableDragging()
    {
        allowDragging = true;
    }

    public void DisableDragging()
    {
        allowDragging = false;
        SaveWorldPositions();
    }

    // =========================================================
    // PUBLIC RESET CURRENT PAGE TEXT SIZE
    // =========================================================

    public void ResetCurrentPageTextSize()
    {
        pageTextSizes[currentPageIndex] =
            defaultTextSize;

        ApplyCurrentPageTextSize();

        UpdateSliderFromCurrentPageSize();
    }
}