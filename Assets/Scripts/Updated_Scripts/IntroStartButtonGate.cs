using UnityEngine;
using UnityEngine.UI;

/// Starts a Slide01IntroDirector only after a Start button is clicked.
/// The button is disabled when the page loads and becomes clickable when
/// EnableStartButton() is called (wire it to any UnityEvent).
public class IntroStartButtonGate : MonoBehaviour
{
    [SerializeField] private int pageIndex = 7;

    [Tooltip("Intro director for this page. Set ITS 'Intro Page Index' to -1 so it doesn't auto-play.")]
    [SerializeField] private Slide01IntroDirector director;

    [Tooltip("Optional: use this instead of the director above to play the reversed path.")]
    [SerializeField] private ReverseIntroDirector reverseDirector;

    [SerializeField] private Button startButton;

    [Tooltip("If true, the button is hidden until EnableStartButton() is called. " +
             "If false, it is visible but not clickable.")]
    [SerializeField] private bool hideUntilEnabled = false;

    private bool _active;

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += HandlePageChanged;
        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);

        if (PageNavigationController.Instance != null &&
            PageNavigationController.CurrentIndex == pageIndex)
            EnterPage();
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;
        if (startButton != null) startButton.onClick.RemoveListener(OnStartClicked);
    }

    private void HandlePageChanged(int index)
    {
        if (index == pageIndex) EnterPage();
        else LeavePage();
    }

    private void EnterPage()
    {
        _active = true;
        if (startButton == null) return;
        startButton.gameObject.SetActive(!hideUntilEnabled);
        startButton.interactable = false;
    }

    private void LeavePage()
    {
        _active = false;
        if (startButton != null) startButton.gameObject.SetActive(false);
    }

    /// Wire this to the event that should unlock the button.
    public void EnableStartButton()
    {
        if (!_active || startButton == null) return;
        startButton.gameObject.SetActive(true);
        startButton.interactable = true;
    }

    private void OnStartClicked()
    {
        if (!_active) return;
        if (reverseDirector == null && director == null) return;
        startButton.gameObject.SetActive(false);
        if (reverseDirector != null) reverseDirector.PlayIntro();
        else director.PlayIntro();
    }
}