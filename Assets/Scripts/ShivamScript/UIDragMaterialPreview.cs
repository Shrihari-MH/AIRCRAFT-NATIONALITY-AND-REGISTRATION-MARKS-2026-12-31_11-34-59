using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIDragMaterialPreview : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
   

    [Header("UI Image")]
    [SerializeField] private RectTransform dragImage;

    
    [Header("3D Target Object")]
    [SerializeField] private GameObject target3DObject;

    [Tooltip("")]
    [SerializeField] private Material previewMaterial;

    // =========================================================
    // CAMERA
    // =========================================================

    [Header("Camera")]
    [SerializeField] private Camera mainCamera;

    // =========================================================
    // SETTINGS
    // =========================================================

    [Header("Settings")]
    [SerializeField] private bool hideMaterialOnDrop = true;

    // =========================================================
    // INTERNAL
    // =========================================================

    private Renderer targetRenderer;

    private Material[] originalMaterials;

    private Canvas canvas;
    private CanvasGroup canvasGroup;

    private bool isDragging = false;
    private bool isOverTarget = false;

    private Vector3 originalPosition;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (dragImage == null)
            dragImage = GetComponent<RectTransform>();

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (target3DObject != null)
        {
            targetRenderer = target3DObject.GetComponent<Renderer>();

            if (targetRenderer != null)
            {
                // Original material save
                originalMaterials = targetRenderer.materials;
            }
        }

        canvas = GetComponentInParent<Canvas>();

        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    // =========================================================
    // BEGIN DRAG
    // =========================================================

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (dragImage == null)
            dragImage = GetComponent<RectTransform>();

        originalPosition = dragImage.position;

        isDragging = true;
        isOverTarget = false;

        // Image ko 3D object ke upar visible rakho
        canvasGroup.blocksRaycasts = false;

        HidePreviewMaterial();
    }

    // =========================================================
    // DRAG
    // =========================================================

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        // -----------------------------------------------------
        // UI IMAGE MOVE
        // -----------------------------------------------------

        if (canvas != null)
        {
            RectTransform canvasRect =
                canvas.transform as RectTransform;

            Vector2 localPoint;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                eventData.position,
                eventData.pressEventCamera,
                out localPoint))
            {
                dragImage.localPosition = localPoint;
            }
        }

        // -----------------------------------------------------
        // 3D OBJECT RAYCAST
        // -----------------------------------------------------

        Check3DTarget(eventData.position);
    }

    // =========================================================
    // CHECK 3D OBJECT
    // =========================================================

    private void Check3DTarget(Vector2 screenPosition)
    {
        if (mainCamera == null || target3DObject == null)
            return;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);

        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 1000f))
        {
            // Check whether hit object is target
            if (hit.collider.gameObject == target3DObject ||
                hit.collider.transform.IsChildOf(target3DObject.transform))
            {
                if (!isOverTarget)
                {
                    isOverTarget = true;

                    // MATERIAL SHOW
                    ShowPreviewMaterial();
                }

                return;
            }
        }

        // Image target ke upar nahi hai
        if (isOverTarget)
        {
            isOverTarget = false;

            // MATERIAL HIDE
            HidePreviewMaterial();
        }
    }

    // =========================================================
    // END DRAG
    // =========================================================

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;

        if (hideMaterialOnDrop)
        {
            HidePreviewMaterial();
        }

        isOverTarget = false;

        dragImage.position = originalPosition;

        // Raycast blocks wapas ON
        canvasGroup.blocksRaycasts = true;
    }

    // =========================================================
    // SHOW MATERIAL
    // =========================================================

    private void ShowPreviewMaterial()
    {
        if (targetRenderer == null)
            return;

        if (previewMaterial == null)
            return;

        Material[] materials = targetRenderer.materials;

        for (int i = 0; i < materials.Length; i++)
        {
            materials[i] = previewMaterial;
        }

        targetRenderer.materials = materials;
    }

    // =========================================================
    // HIDE MATERIAL
    // =========================================================

    private void HidePreviewMaterial()
    {
        if (targetRenderer == null)
            return;

        if (originalMaterials == null)
            return;

        targetRenderer.materials = originalMaterials;
    }

    // =========================================================
    // OPTIONAL PUBLIC FUNCTIONS
    // =========================================================

    public void ShowMaterial()
    {
        ShowPreviewMaterial();
    }

    public void HideMaterial()
    {
        HidePreviewMaterial();
    }
}
