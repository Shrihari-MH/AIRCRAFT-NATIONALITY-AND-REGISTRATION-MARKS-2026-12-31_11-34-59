using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.Events;
using DG.Tweening;

/// Evaluation-only MCQ controller.
///
/// Adapted version: keeps the original page-per-question flow (driven by
/// EvaluationManager / PageNavigationController) and the original
/// MCQQuestionData asset format, but borrows two things from the newer
/// MCQUIController presentation style:
///   - Option feedback is sprite-swapped (default/correct/wrong) with a
///     DOTween punch-scale on click, instead of toggling 3 child GameObjects.
///   - Explanation is shown in a single toggleable "Solution" panel that
///     slides/fades in via DOTween, instead of two separate full-screen
///     wrong/right panels with Retry/Continue buttons.
///
/// Differences from the previous EvaluationMCQController:
///   - Wrong answer: inline red tint on the clicked option only. That option
///     becomes non-interactable, but the others stay clickable so the
///     learner can keep trying. No panel is forced open.
///   - Correct answer: green tint, all options disabled. The Solution panel
///     is available on demand via the Solution button at any time.
///   - State is still cached per question (Dictionary<MCQQuestionData, ...>)
///     so revisiting a page restores sprite state without re-opening panels.
///   - No auto-advance, no page control — sequencing is still done entirely
///     by EvaluationManager / PageNavigationController.
public class EvaluationMCQController : MonoBehaviour
{
    // ============================================================
    // PANELS
    // ============================================================
    [Header("Panels")]
    [Tooltip("The question card itself. Hidden while the Solution panel is open.")]
    public GameObject mcqPanel;

    // ============================================================
    // QUESTION UI
    // ============================================================
    [Header("Question UI")]
    public TMP_Text questionText;
    public Image referenceImage;

    // ============================================================
    // OPTIONS
    // ============================================================
    [Header("Options")]
    public Button[] optionButtons;
    public TMP_Text[] optionTexts;

    [Tooltip("Images that get sprite-swapped for feedback. If left empty, auto-detected from each button's own Image.")]
    public Image[] optionImages;

    [Header("Option Sprites")]
    public Sprite optionDefaultSprite;
    public Sprite optionCorrectSprite;
    public Sprite optionWrongSprite;

    [Header("Option Click Feedback")]
    public float optionPunchScale = 0.08f;
    public float optionPunchDuration = 0.3f;

    // ============================================================
    // SOLUTION BUTTON & PANEL
    // ============================================================
    [Header("Solution Buttons (optional)")]
    [Tooltip("Shown once the correct answer has been found.")]
    public Button solutionButtonCorrect;
    public Image solutionButtonCorrectImage;

    [Tooltip("Shown while the learner has at least one wrong attempt and hasn't found the correct answer yet.")]
    public Button solutionButtonWrong;
    public Image solutionButtonWrongImage;

    [Tooltip("Shared sprites for whichever solution button is currently visible.")]
    public Sprite solutionClosedSprite;
    public Sprite solutionOpenSprite;

    [Header("Solution Panel")]
    [Tooltip("The Solution Panel GameObject. Can be assigned directly or via solutionPanelGroup.")]
    public GameObject solutionPanel;
    public CanvasGroup solutionPanelGroup;
    [Tooltip("Optional: assign to also slide the panel vertically as it fades in/out. Leave blank for a plain fade.")]
    public RectTransform solutionPanelRect;
    [Tooltip("Anchored Y position when the panel is hidden.")]
    public float solutionPanelClosedY = -400f;
    [Tooltip("Anchored Y position when the panel is shown.")]
    public float solutionPanelOpenY = 0f;
    public float solutionAnimDuration = 0.4f;
    public TMP_Text explanationText;
    [Tooltip("Button inside the Solution panel that just closes it and returns to the question.")]
    public Button solutionContinueButton;

    // ============================================================
    // ADDITIONAL WRONG UI (optional)
    // ============================================================
    [Header("Additional UI For Each Wrong Option (optional)")]
    public Image[] additionalWrongUI;

    // ============================================================
    // DATA
    // ============================================================
    [Header("Question Data (usually set by EvaluationManager)")]
    public MCQQuestionData questionData;

    // ============================================================
    // AUDIO
    // ============================================================
    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip correctClip;
    public AudioClip wrongClip;

    // ============================================================
    // EVENTS
    // ============================================================
    [Header("Events")]
    public UnityEvent OnCorrectAnswer;
    public UnityEvent OnWrongAnswer;

    // ============================================================
    // BEHAVIOUR
    // ============================================================
    [Header("Behaviour")]
    public bool shuffleOptions = true;

    // ============================================================
    // STATE (per question, so revisits keep state)
    // ============================================================
    private class MCQState
    {
        public bool answeredCorrectly;
        public HashSet<int> wrongAttempts = new HashSet<int>();  // data indices
    }

    private readonly Dictionary<MCQQuestionData, MCQState> questionStates = new();
    private MCQState state = new MCQState();

    // display index -> data index
    private int[] currentShuffleMap;

    // Solution panel runtime state
    private bool _solutionVisible;
    private Tween _solutionTween;

    // ============================================================
    // UNITY LIFECYCLE
    // ============================================================
    void Awake()
    {
        // Auto-detect option images if not explicitly assigned
        if (optionButtons != null)
        {
            if (optionImages == null || optionImages.Length != optionButtons.Length)
                optionImages = new Image[optionButtons.Length];

            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] == null) continue;
                if (optionImages[i] == null)
                {
                    optionImages[i] = optionButtons[i].image != null
                        ? optionButtons[i].image
                        : optionButtons[i].GetComponentInChildren<Image>();
                }
            }
        }

        if (solutionButtonCorrect != null)
        {
            solutionButtonCorrect.onClick.AddListener(ToggleSolutionPanel);
            solutionButtonCorrect.gameObject.SetActive(false);
        }

        if (solutionButtonWrong != null)
        {
            solutionButtonWrong.onClick.AddListener(ToggleSolutionPanel);
            solutionButtonWrong.gameObject.SetActive(false);
        }

        if (solutionContinueButton != null)
            solutionContinueButton.onClick.AddListener(() => HideSolutionPanel(false));

        // Start with the solution panel fully hidden, no animation.
        HideSolutionPanel(true);
    }

    void OnDestroy()
    {
        _solutionTween?.Kill();
    }

    // ============================================================
    // SHUFFLE MAP
    // ============================================================
    void BuildShuffleMap()
    {
        int n = optionButtons != null ? optionButtons.Length : 0;
        currentShuffleMap = new int[n];
        for (int i = 0; i < n; i++) currentShuffleMap[i] = i;

        if (!shuffleOptions || n < 2) return;

        for (int i = n - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = currentShuffleMap[i];
            currentShuffleMap[i] = currentShuffleMap[j];
            currentShuffleMap[j] = tmp;
        }
    }

    int FindDisplayIndexFor(int dataIndex)
    {
        if (currentShuffleMap == null) return dataIndex;
        for (int i = 0; i < currentShuffleMap.Length; i++)
            if (currentShuffleMap[i] == dataIndex) return i;
        return -1;
    }

    // ============================================================
    // VISUAL STATE HELPERS (sprite-based)
    // ============================================================
    void SetOptionVisual(int displayIndex, OptionVisualState target)
    {
        if (optionImages == null || displayIndex < 0 || displayIndex >= optionImages.Length) return;
        Image img = optionImages[displayIndex];
        if (img == null) return;

        switch (target)
        {
            case OptionVisualState.Default:
                if (optionDefaultSprite != null) img.sprite = optionDefaultSprite;
                break;
            case OptionVisualState.Correct:
                if (optionCorrectSprite != null) img.sprite = optionCorrectSprite;
                break;
            case OptionVisualState.Wrong:
                if (optionWrongSprite != null) img.sprite = optionWrongSprite;
                break;
        }
    }

    void ResetAllOptionVisuals()
    {
        for (int i = 0; i < optionButtons.Length; i++)
            SetOptionVisual(i, OptionVisualState.Default);
    }

    void PlayOptionPunch(int displayIndex)
    {
        if (optionButtons == null || displayIndex < 0 || displayIndex >= optionButtons.Length) return;
        Button btn = optionButtons[displayIndex];
        if (btn == null) return;

        btn.transform.DOKill();
        btn.transform.DOPunchScale(Vector3.one * optionPunchScale, optionPunchDuration, 8, 1f);
    }

    // ============================================================
    // LOAD QUESTION
    // ============================================================
    public void LoadNewQuestion(MCQQuestionData data)
    {
        if (data == null)
        {
            Debug.LogError("[EvaluationMCQController] Null question data.");
            return;
        }

        questionData = data;

        // Get or create state for this question
        if (!questionStates.TryGetValue(data, out var s))
        {
            s = new MCQState();
            questionStates[data] = s;
        }
        state = s;

        LoadQuestion();
        RestoreState();
    }

    void LoadQuestion()
    {
        BuildShuffleMap();

        if (questionText != null) questionText.text = questionData.questionText;

        // Reference image
        if (referenceImage != null)
        {
            if (questionData.referenceImage != null)
            {
                referenceImage.gameObject.SetActive(true);
                referenceImage.sprite = questionData.referenceImage;
                referenceImage.color = Color.white;
            }
            else
            {
                referenceImage.gameObject.SetActive(false);
            }
        }

        HideAllAdditionalWrongUI();
        HideSolutionPanel(true);
        if (solutionButtonCorrect != null) solutionButtonCorrect.gameObject.SetActive(false);
        if (solutionButtonWrong != null) solutionButtonWrong.gameObject.SetActive(false);

        // Set option text + attach click handlers
        for (int displayIndex = 0; displayIndex < optionButtons.Length; displayIndex++)
        {
            if (optionButtons[displayIndex] == null) continue;

            int dataIndex = (currentShuffleMap != null && displayIndex < currentShuffleMap.Length)
                ? currentShuffleMap[displayIndex]
                : displayIndex;

            if (optionTexts != null &&
                displayIndex < optionTexts.Length &&
                optionTexts[displayIndex] != null &&
                questionData.options != null &&
                dataIndex < questionData.options.Length)
            {
                optionTexts[displayIndex].text = questionData.options[dataIndex];
            }

            optionButtons[displayIndex].interactable = true;
            optionButtons[displayIndex].onClick.RemoveAllListeners();
            int captured = displayIndex;
            optionButtons[displayIndex].onClick.AddListener(() => OnOptionSelected(captured));
        }

        // All visuals back to default
        ResetAllOptionVisuals();

        if (mcqPanel != null) mcqPanel.SetActive(true);
    }

    // ============================================================
    // RESTORE STATE (for revisit)
    // ============================================================
    void RestoreState()
    {
        if (questionData == null) return;

        // Restore wrong attempts
        foreach (int wrongDataIndex in state.wrongAttempts)
        {
            int displayIndex = FindDisplayIndexFor(wrongDataIndex);
            if (displayIndex < 0 || displayIndex >= optionButtons.Length) continue;
            if (optionButtons[displayIndex] == null) continue;

            SetOptionVisual(displayIndex, OptionVisualState.Wrong);
            optionButtons[displayIndex].interactable = false;
        }

        // Restore correct answer
        if (state.answeredCorrectly)
        {
            int correctDisplayIndex = FindDisplayIndexFor(questionData.correctOptionIndex);
            if (correctDisplayIndex >= 0 && correctDisplayIndex < optionButtons.Length)
            {
                SetOptionVisual(correctDisplayIndex, OptionVisualState.Correct);
            }
            DisableAllOptions();
        }

        // Solution panel stays closed on revisit — the learner can reopen it
        // any time with the relevant Solution button; we never force it open.
        UpdateSolutionButtonsVisibility();
    }

    /// <summary>
    /// Shows solutionButtonCorrect once the correct answer has been found,
    /// or solutionButtonWrong while there's a wrong attempt and it's still
    /// unsolved. The two are mutually exclusive.
    /// </summary>
    void UpdateSolutionButtonsVisibility()
    {
        bool isCorrect = state.answeredCorrectly;
        bool hasWrongAttempt = state.wrongAttempts.Count > 0;

        if (solutionButtonCorrect != null)
            solutionButtonCorrect.gameObject.SetActive(isCorrect);

        if (solutionButtonWrong != null)
            solutionButtonWrong.gameObject.SetActive(hasWrongAttempt && !isCorrect);
    }

    // ============================================================
    // ANSWER LOGIC
    // ============================================================
    void OnOptionSelected(int displayIndex)
    {
        if (questionData == null) return;
        if (optionButtons == null || displayIndex < 0 || displayIndex >= optionButtons.Length) return;
        if (optionButtons[displayIndex] == null) return;

        int dataIndex = (currentShuffleMap != null &&
                         displayIndex >= 0 &&
                         displayIndex < currentShuffleMap.Length)
            ? currentShuffleMap[displayIndex]
            : displayIndex;

        bool isCorrect = dataIndex == questionData.correctOptionIndex;

        PlayOptionPunch(displayIndex);

        if (isCorrect)
        {
            if (state.answeredCorrectly) return;

            state.answeredCorrectly = true;

            PlaySound(correctClip);

            SetOptionVisual(displayIndex, OptionVisualState.Correct);
            DisableAllOptions();

            if (explanationText != null)
                explanationText.text = questionData.explanationText;

            UpdateSolutionButtonsVisibility();
            OnCorrectAnswer?.Invoke();
        }
        else
        {
            if (!state.wrongAttempts.Contains(dataIndex))
                state.wrongAttempts.Add(dataIndex);

            PlaySound(wrongClip);

            SetOptionVisual(displayIndex, OptionVisualState.Wrong);
            optionButtons[displayIndex].interactable = false;

            ShowAdditionalWrongUI(dataIndex);

            UpdateSolutionButtonsVisibility();
            OnWrongAnswer?.Invoke();
        }
    }

    // ============================================================
    // ADDITIONAL WRONG UI
    // ============================================================
    void ShowAdditionalWrongUI(int dataIndex)
    {
        HideAllAdditionalWrongUI();
        if (additionalWrongUI == null) return;
        if (dataIndex < 0 || dataIndex >= additionalWrongUI.Length) return;

        Image selectedUI = additionalWrongUI[dataIndex];
        if (selectedUI == null) return;
        selectedUI.gameObject.SetActive(true);
    }

    void HideAllAdditionalWrongUI()
    {
        if (additionalWrongUI == null) return;
        for (int i = 0; i < additionalWrongUI.Length; i++)
            if (additionalWrongUI[i] != null)
                additionalWrongUI[i].gameObject.SetActive(false);
    }

    // ============================================================
    // SOLUTION PANEL
    // ============================================================
    public void ToggleSolutionPanel()
    {
        if (_solutionVisible) HideSolutionPanel(false);
        else ShowSolutionPanel();
    }

    public void ShowSolutionPanel()
    {
        if (solutionPanelGroup == null && solutionPanel != null)
            solutionPanelGroup = solutionPanel.GetComponent<CanvasGroup>() ?? solutionPanel.AddComponent<CanvasGroup>();

        if (solutionPanelGroup == null)
        {
            Debug.LogError("[EvaluationMCQController] ShowSolutionPanel failed: no Solution Panel assigned.");
            return;
        }

        if (explanationText != null && questionData != null)
            explanationText.text = questionData.explanationText;

        _solutionVisible = true;
        _solutionTween?.Kill();

        if (mcqPanel != null) mcqPanel.SetActive(false);

        solutionPanelGroup.gameObject.SetActive(true);
        solutionPanelGroup.interactable = true;
        solutionPanelGroup.blocksRaycasts = true;

        if (solutionPanelRect != null)
        {
            solutionPanelRect.DOKill();
            solutionPanelRect.anchoredPosition = new Vector2(solutionPanelRect.anchoredPosition.x, solutionPanelClosedY);
            solutionPanelRect.DOAnchorPosY(solutionPanelOpenY, solutionAnimDuration).SetEase(Ease.OutBack);
        }

        solutionPanelGroup.alpha = 0f;
        _solutionTween = solutionPanelGroup.DOFade(1f, solutionAnimDuration).SetEase(Ease.OutCubic);

        UpdateSolutionButtonVisual(true);
    }

    public void HideSolutionPanel(bool immediate)
    {
        if (solutionPanelGroup == null && solutionPanel != null)
            solutionPanelGroup = solutionPanel.GetComponent<CanvasGroup>();

        if (solutionPanelGroup == null) return;

        _solutionVisible = false;
        _solutionTween?.Kill();

        if (mcqPanel != null) mcqPanel.SetActive(true);

        solutionPanelGroup.interactable = false;
        solutionPanelGroup.blocksRaycasts = false;

        if (immediate)
        {
            solutionPanelGroup.alpha = 0f;
            solutionPanelGroup.gameObject.SetActive(false);
            if (solutionPanelRect != null)
            {
                solutionPanelRect.DOKill();
                solutionPanelRect.anchoredPosition = new Vector2(solutionPanelRect.anchoredPosition.x, solutionPanelClosedY);
            }
        }
        else
        {
            if (solutionPanelRect != null)
            {
                solutionPanelRect.DOKill();
                solutionPanelRect.DOAnchorPosY(solutionPanelClosedY, solutionAnimDuration * 0.8f).SetEase(Ease.InBack);
            }

            _solutionTween = solutionPanelGroup.DOFade(0f, solutionAnimDuration * 0.8f)
                .SetEase(Ease.InCubic)
                .OnComplete(() => solutionPanelGroup.gameObject.SetActive(false));
        }

        UpdateSolutionButtonVisual(false);
    }

    void UpdateSolutionButtonVisual(bool isOpen)
    {
        UpdateSingleSolutionButtonVisual(solutionButtonCorrect, solutionButtonCorrectImage, isOpen);
        UpdateSingleSolutionButtonVisual(solutionButtonWrong, solutionButtonWrongImage, isOpen);
    }

    void UpdateSingleSolutionButtonVisual(Button button, Image icon, bool isOpen)
    {
        if (button == null) return;

        if (icon != null)
        {
            if (isOpen && solutionOpenSprite != null) icon.sprite = solutionOpenSprite;
            else if (!isOpen && solutionClosedSprite != null) icon.sprite = solutionClosedSprite;
        }

        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label != null)
            label.text = isOpen ? "Hide Explanation" : "View Explanation";
    }

    // ============================================================
    // HELPERS
    // ============================================================
    void DisableAllOptions()
    {
        if (optionButtons == null) return;
        foreach (Button btn in optionButtons)
            if (btn != null) btn.interactable = false;
    }

    void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    // ============================================================
    // SCORING
    // ============================================================

    /// <summary>
    /// Returns 1 if this question was answered correctly on the very first
    /// attempt (no wrong attempts before the correct one was found), 0
    /// otherwise — including if it was never attempted, or was eventually
    /// answered correctly only after one or more wrong guesses.
    /// </summary>
    public int GetFirstTryScore(MCQQuestionData data)
    {
        if (data == null) return 0;
        if (!questionStates.TryGetValue(data, out var s)) return 0;
        return (s.answeredCorrectly && s.wrongAttempts.Count == 0) ? 1 : 0;
    }

    /// <summary>
    /// Sums GetFirstTryScore across a list of questions (e.g. the full quiz),
    /// regardless of the order they were actually answered in.
    /// </summary>
    public int GetTotalScore(IEnumerable<MCQQuestionData> allQuestions)
    {
        int total = 0;
        if (allQuestions == null) return total;
        foreach (var q in allQuestions)
            total += GetFirstTryScore(q);
        return total;
    }

    /// <summary>
    /// Returns true only once every question in the list has been answered
    /// correctly at least once (regardless of any earlier wrong attempts).
    /// </summary>
    public bool IsAllAnsweredCorrectly(IEnumerable<MCQQuestionData> allQuestions)
    {
        if (allQuestions == null) return false;
        foreach (var q in allQuestions)
        {
            if (q == null) continue;
            if (!questionStates.TryGetValue(q, out var s) || !s.answeredCorrectly)
                return false;
        }
        return true;
    }

    // ============================================================
    // RESET (optional — call if you ever want a hard reset)
    // ============================================================
    public void ResetAllStates()
    {
        questionStates.Clear();
        state = new MCQState();
    }
}

// ============================================================
// SUPPORTING TYPES
// ============================================================

public enum OptionVisualState { Default, Correct, Wrong }