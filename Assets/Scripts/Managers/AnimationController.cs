using UnityEngine;
using UnityEngine.InputSystem;

public class AnimationController : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private Animator animator;

    [SerializeField] private string animationName = "Glassrodslide2";

    private Camera mainCamera;
    private Collider[] targetColliders;

    private Vector3 originalScale;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        mainCamera = Camera.main;

        targetColliders = GetComponentsInChildren<Collider>(true);

        originalScale = transform.localScale;

        if (animator != null)
            animator.enabled = false;
    }

    private void Update()
    {
        transform.localScale = originalScale;

        if (mainCamera == null)
        {
            mainCamera = Camera.main;

            if (mainCamera == null)
                return;
        }

        // MOUSE CLICK
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mousePosition =
                Mouse.current.position.ReadValue();

            if (IsValidScreenPosition(mousePosition))
            {
                CheckObject(mousePosition);
            }
        }

        // TOUCH
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            Vector2 touchPosition =
                Touchscreen.current.primaryTouch.position.ReadValue();

            if (IsValidScreenPosition(touchPosition))
            {
                CheckObject(touchPosition);
            }
        }
    }

    private void LateUpdate()
    {
        transform.localScale = originalScale;
    }

    private bool IsValidScreenPosition(Vector2 position)
    {
        if (float.IsNaN(position.x) ||
            float.IsNaN(position.y))
            return false;

        if (float.IsInfinity(position.x) ||
            float.IsInfinity(position.y))
            return false;

        if (position.x < 0 ||
            position.y < 0 ||
            position.x > Screen.width ||
            position.y > Screen.height)
            return false;

        return true;
    }

    private void CheckObject(Vector2 position)
    {
        if (mainCamera == null)
            return;

        if (targetColliders == null ||
            targetColliders.Length == 0)
            return;

        Ray ray = mainCamera.ScreenPointToRay(position);

        foreach (Collider collider in targetColliders)
        {
            if (collider == null)
                continue;

            if (!collider.enabled)
                continue;

            RaycastHit hit;

            if (collider.Raycast(ray, out hit, Mathf.Infinity))
            {
                PlayAnimation();
                return;
            }
        }
    }

    private void PlayAnimation()
    {
        if (animator == null)
        {
            Debug.LogError("AnimationController: Animator is missing!");
            return;
        }

        if (string.IsNullOrEmpty(animationName))
        {
            Debug.LogError("AnimationController: Animation Name is empty!");
            return;
        }

        animator.enabled = true;

        animator.Play(
            "Base Layer." + animationName,
            0,
            0f
        );

        animator.Update(0f);

        // Scale same rakho
        transform.localScale = originalScale;
    }
}