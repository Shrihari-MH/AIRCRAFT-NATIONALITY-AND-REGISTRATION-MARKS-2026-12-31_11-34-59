using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// Fires a UnityEvent for each page when that page loads (index = page index),
/// plus one shared event that fires on every page load.
/// Listens to PageNavigationController.OnPageChanged, so the controller is untouched.
public class PageLoadEvents : MonoBehaviour
{
    [Header("Per-Page Events (element index = page index)")]
    [SerializeField] private List<UnityEvent> onPageLoaded = new List<UnityEvent>();

    [Header("Shared Event (fires on every page load, after the page's own event)")]
    public UnityEvent onAnyPageLoaded;

    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += HandlePageChanged;
    }

    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;
    }

    private void HandlePageChanged(int pageIndex)
    {
        if (pageIndex >= 0 && pageIndex < onPageLoaded.Count)
            onPageLoaded[pageIndex]?.Invoke();

        onAnyPageLoaded?.Invoke();
    }
}