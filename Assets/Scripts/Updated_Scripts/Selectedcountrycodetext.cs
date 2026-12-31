using TMPro;
using UnityEngine;

/// Put this ON a TMP text. It shows the country code picked on page 2
/// (PageNavigationController.SelectedCountryCode) instead of any hard-coded default.
/// Refreshes whenever the object is enabled and on every page change.
[RequireComponent(typeof(TMP_Text))]
public class SelectedCountryCodeText : MonoBehaviour
{
    [Tooltip("{0} is replaced by the country code. Example: \"{0}\" or \"{0} - ABC\".")]
    [SerializeField] private string format = "{0}";

    [Tooltip("Shown when no country has been selected yet (e.g. you jumped to this page).")]
    [SerializeField] private string fallbackText = "--";

    private TMP_Text _text;

    private void Awake()
    {
        _text = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += HandlePageChanged;
        Refresh();
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;
    }

    private void HandlePageChanged(int pageIndex) => Refresh();

    public void Refresh()
    {
        if (_text == null) _text = GetComponent<TMP_Text>();

        string code = PageNavigationController.SelectedCountryCode;
        _text.text = string.IsNullOrEmpty(code)
            ? fallbackText
            : format.Replace("{0}", code);
    }
}