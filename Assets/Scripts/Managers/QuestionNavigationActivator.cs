using UnityEngine;

public class QuestionNavigationActivator : MonoBehaviour
{
    [Header("Page Navigation")]
    [SerializeField] private PageNavigationController pageNavigationController;

    [Header("Question")]
    [SerializeField] private GameObject targetQuestion;

    [Header("Click Settings")]
    [SerializeField] private bool onlyIfQuestionIsActive = true;

    private void OnMouseDown()
    {
        // PageNavigationController missing
        if (pageNavigationController == null)
        {
            Debug.LogError("PageNavigationController ");
            return;
        }

        // Target Question missing
        if (targetQuestion == null)
        {
            Debug.LogError(".");
            return;
        }

        if (onlyIfQuestionIsActive && !targetQuestion.activeInHierarchy)
        {
            return;
        }

        pageNavigationController.EnableNavigationButtons();

    }
}