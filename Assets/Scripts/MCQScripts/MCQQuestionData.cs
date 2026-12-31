using UnityEngine;

[CreateAssetMenu(menuName = "Evaluation/MCQ Question")]
public class MCQQuestionData : ScriptableObject
{
    // ============================================================
    // QUESTION INFO
    // ============================================================

    [Header("Question Info")]
    [TextArea(2, 5)]
    public string questionText;


    // ============================================================
    // REFERENCE IMAGE
    // ============================================================

    [Header("Common")]
    public Sprite referenceImage;


    // ============================================================
    // OPTIONS
    // ============================================================

    [Header("Options")]
    public string[] options;


    // ============================================================
    // CORRECT OPTION
    // ============================================================

    [Header("Correct Answer")]
    [Tooltip("0 = first option, 1 = second option, etc.")]
    public int correctOptionIndex;


    // ============================================================
    // CORRECT EXPLANATION
    // ============================================================

    [Header("Correct Explanation")]
    [TextArea(3, 8)]
    public string explanationText;


    // ============================================================
    // WRONG EXPLANATIONS
    // ============================================================

    [Header("Per-Option Wrong Explanations")]
    [Tooltip("Must match the options array length. Put the explanation for each option " +
             "at the same index. The correct option can be left empty.")]
    [TextArea(2, 4)]
    public string[] perOptionWrongExplanation;

    // ============================================================
    // COMPATIBILITY ALIASES
    // ------------------------------------------------------------
    // Added so this same asset type can also be used by the newer
    // MCQQuizManager / MCQUIController scripts, which expect these
    // property/method names. Purely additive — every original field
    // above is untouched, so existing scenes/assets keep working.
    // ============================================================
    public string QuestionText => questionText;
    public int CorrectIndex => correctOptionIndex;
    public string Explanation => explanationText;
    public int OptionsCount => options != null ? options.Length : 0;

    public string GetOption(int index)
    {
        if (options != null && index >= 0 && index < options.Length)
        {
            return options[index];
        }
        return string.Empty;
    }
}