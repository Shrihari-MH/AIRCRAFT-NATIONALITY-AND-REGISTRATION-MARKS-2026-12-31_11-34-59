using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using System.Collections;

[AddComponentMenu("UI/Package Target")]
public class PackageTarget : MonoBehaviour
{
    public string correctColourName;
    public string contentsLabel;
    public GameObject correctOverlay;
    public GameObject wrongOverlay;
}

[RequireComponent(typeof(CanvasGroup))]
public class UIDragToUIDrop : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Canvas")]
    public Canvas canvas;

    [Header("Correct Drop Target")]
    public RectTransform targetSlot;

    [Header("Return Animation")]
    public float returnSpeed = 10f;

    [Header("Snap Sound")]
    public AudioSource audioSource;
    public AudioClip correctAudioClip;
    public AudioClip wrongAudioClip;

    [Header("Streamer identity (for message text)")]
    public string colourName;       // "Red"
    public string colourPurpose;   // "medical supplies & first aid equipment"

    // =========================================================
    // DRAG IMAGE
    // =========================================================

    [Header("Image Show While Dragging")]
    [Tooltip("This image will be shown when dragging starts.")]
    public GameObject dragImage;

    [Header("Events")]
    public UnityEvent onCorrectDrop;
    public UnityEvent<string> onWrongDrop;

    public bool IsCorrect => droppedCorrectly;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Vector2 originalAnchoredPosition;
    private Transform originalParent;
    private bool droppedCorrectly;
    private bool hasCapturedOriginal;
    private Coroutine returnRoutine;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        originalParent = rectTransform.parent;

        // Drag image starting state
        if (dragImage != null)
            dragImage.SetActive(false);
    }

    // =========================================================
    // BEGIN DRAG
    // =========================================================

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (droppedCorrectly) return;

        if (!hasCapturedOriginal)
        {
            originalAnchoredPosition = rectTransform.anchoredPosition;
            hasCapturedOriginal = true;
        }

        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.8f;

        // SHOW IMAGE WHEN DRAG STARTS
        if (dragImage != null)
            dragImage.SetActive(true);
    }

    // =========================================================
    // DRAG
    // =========================================================

    public void OnDrag(PointerEventData eventData)
    {
        if (droppedCorrectly) return;

        rectTransform.anchoredPosition += eventData.delta / canvas.scaleFactor;
    }

    // =========================================================
    // END DRAG
    // =========================================================

    public void OnEndDrag(PointerEventData eventData)
    {
        if (droppedCorrectly) return;

        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        // HIDE IMAGE AFTER DRAG
        if (dragImage != null)
            dragImage.SetActive(false);

        GameObject hit = eventData.pointerCurrentRaycast.gameObject;

        bool isCorrect = hit != null &&
            (hit.transform == targetSlot ||
             hit.transform.IsChildOf(targetSlot));

        // =====================================================
        // CORRECT DROP
        // =====================================================

        if (isCorrect)
        {
            droppedCorrectly = true;

            if (audioSource != null && correctAudioClip != null)
                audioSource.PlayOneShot(correctAudioClip);

            rectTransform.SetParent(targetSlot, worldPositionStays: false);

            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            canvasGroup.blocksRaycasts = false;

            // Show correct overlay
            var targetInfo = targetSlot.GetComponent<PackageTarget>();

            if (targetInfo != null &&
                targetInfo.correctOverlay != null)
            {
                targetInfo.correctOverlay.SetActive(true);
            }

            onCorrectDrop?.Invoke();

            return;
        }

        // =====================================================
        // WRONG DROP
        // =====================================================

        if (audioSource != null && wrongAudioClip != null)
            audioSource.PlayOneShot(wrongAudioClip);

        PackageTarget hitPackage = null;

        if (hit != null)
            hitPackage = hit.GetComponentInParent<PackageTarget>();

        // Flash wrong overlay
        if (hitPackage != null &&
            hitPackage.wrongOverlay != null)
        {
            StartCoroutine(
                FlashWrong(hitPackage.wrongOverlay)
            );
        }

        // Build reason
        string reason;

        if (hitPackage != null &&
            !string.IsNullOrEmpty(hitPackage.correctColourName))
        {
            reason =
                $"{colourName} is for {colourPurpose}, not {hitPackage.contentsLabel}. " +
                $"{hitPackage.correctColourName} is required here per Doc 7333.";
        }
        else
        {
            reason =
                $"{colourName} is for {colourPurpose}. Drop it on the matching package " +
                $"per Doc 7333.";
        }

        onWrongDrop?.Invoke(reason);

        // Return to original position
        if (returnRoutine != null)
            StopCoroutine(returnRoutine);

        returnRoutine = StartCoroutine(
            ReturnToOrigin()
        );
    }

    // =========================================================
    // WRONG OVERLAY
    // =========================================================

    private IEnumerator FlashWrong(GameObject overlay)
    {
        overlay.SetActive(true);

        yield return new WaitForSeconds(0.4f);

        overlay.SetActive(false);
    }

    // =========================================================
    // RETURN TO ORIGINAL POSITION
    // =========================================================

    private IEnumerator ReturnToOrigin()
    {
        while (
            Vector2.Distance(
                rectTransform.anchoredPosition,
                originalAnchoredPosition
            ) > 0.1f)
        {
            rectTransform.anchoredPosition =
                Vector2.Lerp(
                    rectTransform.anchoredPosition,
                    originalAnchoredPosition,
                    Time.deltaTime * returnSpeed
                );

            yield return null;
        }

        rectTransform.anchoredPosition =
            originalAnchoredPosition;
    }

    // =========================================================
    // RESET
    // =========================================================

    public void ResetDraggable()
    {
        droppedCorrectly = false;
        hasCapturedOriginal = false;

        gameObject.SetActive(true);

        rectTransform.SetParent(
            originalParent,
            worldPositionStays: false
        );

        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        // Hide drag image
        if (dragImage != null)
            dragImage.SetActive(false);

        // Reset overlays
        if (targetSlot != null)
        {
            var targetInfo =
                targetSlot.GetComponent<PackageTarget>();

            if (targetInfo != null)
            {
                if (targetInfo.correctOverlay != null)
                    targetInfo.correctOverlay.SetActive(false);

                if (targetInfo.wrongOverlay != null)
                    targetInfo.wrongOverlay.SetActive(false);
            }
        }
    }
}
