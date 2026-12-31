using UnityEngine;
using TMPro;

public class QuestionImageController : MonoBehaviour
{
    [System.Serializable]
    public class QuestionContent
    {
        public int questionNumber;

        [Header("Image")]
        public GameObject image;

        [Header("Text")]
        public GameObject text;
    }

    [Header("Question Images & Text")]
    [SerializeField] private QuestionContent[] questionContents;

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += OnPageChanged;
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= OnPageChanged;
    }

    private void Start()
    {
        UpdateContent(PageNavigationController.CurrentIndex);
    }

    private void OnPageChanged(int pageIndex)
    {
        UpdateContent(pageIndex);
    }

    private void UpdateContent(int pageIndex)
    {
        int currentQuestion = pageIndex + 1;

        // Pehle sab Image aur Text hide karo
        if (questionContents != null)
        {
            foreach (QuestionContent item in questionContents)
            {
                if (item.image != null)
                    item.image.SetActive(false);

                if (item.text != null)
                    item.text.SetActive(false);
            }

            foreach (QuestionContent item in questionContents)
            {
                if (item.questionNumber == currentQuestion)
                {
                    if (item.image != null)
                        item.image.SetActive(true);

                    if (item.text != null)
                        item.text.SetActive(true);

                    break;
                }
            }
        }
    }
}