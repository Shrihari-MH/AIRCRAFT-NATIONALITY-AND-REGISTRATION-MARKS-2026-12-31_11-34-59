using UnityEngine;
using UnityEngine.Events;
using TMPro;
using UnityEngine.UI;

public class EvaluationManager : MonoBehaviour
{
    [Header("Questions (fixed order — one per page, starting at firstQuestionPageIndex)")]
    public MCQQuestionData[] questions = new MCQQuestionData[10];

    [Header("Page range")]
    [Tooltip("Page index of the first question. Each following question uses the next page.")]
    public int firstQuestionPageIndex = 0;

    [Header("MCQ")]
    public EvaluationMCQController mcqController;

    [Header("Progress text (optional)")]
    public TMP_Text progressText;
    public string progressFormat = "Question {0} / {1}";

    [Header("Complete panel (optional)")]
    public GameObject completePanel;
    public Button completeNextButton;

    [Header("Score (optional)")]
    [Tooltip("Shown on the complete panel: how many questions were answered correctly on the first try.")]
    public TMP_Text scoreText;
    public string scoreFormat = "Score: {0} / {1}";

    [Header("Home / Reset (optional)")]
    [Tooltip("Shown together with the complete panel. Clicking it reloads the whole scene so the learner can start over.")]
    public Button homeButton;

    [Header("Events")]
    public UnityEvent onEvaluationComplete;

    private void Start()
    {
        if (homeButton != null)
        {
            homeButton.gameObject.SetActive(false);
            homeButton.onClick.AddListener(ResetScene);
        }
    }

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += HandlePageChanged;
        if (mcqController != null)
            mcqController.OnCorrectAnswer.AddListener(HandleAnyCorrectAnswer);
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;
        if (mcqController != null)
            mcqController.OnCorrectAnswer.RemoveListener(HandleAnyCorrectAnswer);
    }

    /// <summary>
    /// Fires on every correct answer, on any question page. Shows the
    /// complete panel the moment all questions have been answered correctly,
    /// without waiting for the learner to navigate to a page past the last
    /// question.
    /// </summary>
    private void HandleAnyCorrectAnswer()
    {
        if (mcqController == null) return;
        if (!mcqController.IsAllAnsweredCorrectly(questions)) return;

        ShowCompletionUI();
    }

    private void HandlePageChanged(int pageIndex)
    {
        int questionIdx = pageIndex - firstQuestionPageIndex;

        // Beyond the last question → show complete
        if (questionIdx >= questions.Length)
        {
            ShowCompletionUI();
            return;
        }

        // Below 0 → not a question page
        if (questionIdx < 0) return;

        // Hide complete if we're back in questions
        if (completePanel != null) completePanel.SetActive(false);
        if (mcqController != null && mcqController.gameObject != null)
            mcqController.gameObject.SetActive(true);
        if (homeButton != null) homeButton.gameObject.SetActive(false);

        // Load this page's question (state is preserved automatically on revisit)
        if (mcqController != null)
            mcqController.LoadNewQuestion(questions[questionIdx]);

        UpdateProgress(questionIdx);
    }

    /// <summary>
    /// Shows the complete panel + home button and disables the MCQ panel.
    /// Called either when navigation reaches a page past the last question,
    /// or the instant every question has been answered correctly.
    /// </summary>
    private void ShowCompletionUI()
    {
        if (completePanel != null) completePanel.SetActive(true);
        if (mcqController != null && mcqController.gameObject != null)
            mcqController.gameObject.SetActive(false);
        if (homeButton != null) homeButton.gameObject.SetActive(true);

        UpdateScore();
        onEvaluationComplete?.Invoke();
    }

    private void ResetScene()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateProgress(int questionIdx)
    {
        if (progressText == null) return;
        progressText.text = string.Format(progressFormat, questionIdx + 1, questions.Length);
    }

    private void UpdateScore()
    {
        if (scoreText == null || mcqController == null) return;
        int score = mcqController.GetTotalScore(questions);
        scoreText.text = string.Format(scoreFormat, score, questions.Length);
    }

    public void OnCompleteNextPressed()
    {
        if (PageNavigationController.Instance != null)
            PageNavigationController.Instance.NextPage();
    }
}