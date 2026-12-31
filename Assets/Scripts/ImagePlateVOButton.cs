using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Button))]
public class ImagePlateVOButton : MonoBehaviour
{
    [Header("Audio Settings")]
    [SerializeField] private AudioClip voClip;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private ImageSlider imageSlider;

    [Header("Visual Feedback - Live Animation")]
    [SerializeField] private Image buttonBg;
    [SerializeField] private Animator animator;
    [SerializeField] private RuntimeAnimatorController animController;
    [SerializeField] private TextMeshProUGUI buttonText;
    [SerializeField] private Color buttonColor = new Color(0f, 31f / 255f, 89f / 255f, 1f); // #001F59

    private Button button;
    private int lastClickFrame = -1;
    private float lastPlayTime = -1f;
    private bool wasPlaying = false;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (buttonBg == null)
            buttonBg = GetComponent<Image>();
        if (buttonText == null)
            buttonText = GetComponentInChildren<TextMeshProUGUI>();

        EnsureAnimator();

        // Only register runtime listener if persistent listener is NOT already wired up
        if (button != null)
        {
            bool hasPersistent = false;
            int count = button.onClick.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                if (button.onClick.GetPersistentMethodName(i) == nameof(OnClick))
                {
                    hasPersistent = true;
                    break;
                }
            }
            if (!hasPersistent)
            {
                button.onClick.AddListener(OnClick);
            }
        }
    }

    private void Start()
    {
        EnsureAudioReferences();
        EnsureAnimator();
    }

    private void OnEnable()
    {
        wasPlaying = false;
        UpdateAnimationState(false);
    }

    private void OnDisable()
    {
        wasPlaying = false;
        UpdateAnimationState(false);
    }

    public void Setup(AudioClip clip, AudioSource source, ImageSlider slider, string label = null)
    {
        voClip = clip;
        audioSource = source;
        imageSlider = slider;

        if (buttonBg == null)
            buttonBg = GetComponent<Image>();
        if (buttonText == null)
            buttonText = GetComponentInChildren<TextMeshProUGUI>();

        EnsureAnimator();

        if (buttonText != null && !string.IsNullOrEmpty(label))
            buttonText.text = label;
    }

    public void SetAnimator(Animator anim, RuntimeAnimatorController controller)
    {
        animator = anim;
        animController = controller;
        if (animator != null && animController != null && animator.runtimeAnimatorController == null)
        {
            animator.runtimeAnimatorController = animController;
        }
        UpdateAnimationState(false);
    }

    public void EnsureAnimator()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null)
            animator = gameObject.AddComponent<Animator>();

        if (animController == null && animator != null && animator.runtimeAnimatorController != null)
            animController = animator.runtimeAnimatorController;

#if UNITY_EDITOR
        if (animController == null)
        {
            animController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/New_Ui/Png_sequence/Png Seq/Image 1.controller"
            );
        }
#endif

        if (animator != null && animController != null && animator.runtimeAnimatorController == null)
        {
            animator.runtimeAnimatorController = animController;
        }

        if (animator != null)
        {
            animator.speed = 0f;
            animator.Play("Tap Icon", 0, 0f);
            animator.Update(0f);
        }
    }

    private void UpdateAnimationState(bool isPlaying)
    {
        if (animator == null) return;

        if (isPlaying)
        {
            animator.enabled = true;
            animator.speed = 1f;
            animator.Play("Tap Icon", 0, 0f);
        }
        else
        {
            animator.speed = 0f;
            animator.Play("Tap Icon", 0, 0f);
            animator.Update(0f);
        }
    }

    public void OnClick()
    {
        // 1. Guard against duplicate invocation in the exact same frame (e.g. persistent + dynamic listener)
        if (Time.frameCount == lastClickFrame) return;
        lastClickFrame = Time.frameCount;

        if (voClip == null)
        {
            Debug.LogWarning($"[ImagePlateVOButton] No AudioClip assigned on {gameObject.name}");
            return;
        }

        EnsureAudioReferences();

        // 2. Debounce toggle stop: only stop if currently playing this clip AND has been playing for at least 0.35s
        bool isThisPlaying = (audioSource != null && audioSource.isPlaying && audioSource.clip == voClip);
        if (isThisPlaying && (Time.unscaledTime - lastPlayTime > 0.35f))
        {
            if (imageSlider != null)
                imageSlider.StopVO();
            else if (audioSource != null)
                audioSource.Stop();

            lastPlayTime = -1f;
            wasPlaying = false;
            UpdateAnimationState(false);
            return;
        }

        // 3. Play clip
        lastPlayTime = Time.unscaledTime;

        // Stop background slide VO if active so speech doesn't overlap
        PageVoiceoverPlayer.Instance?.StopVO();

        if (imageSlider != null)
        {
            imageSlider.PlayVO(voClip);
        }
        else if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = voClip;
            audioSource.Play();
        }

        wasPlaying = true;
        UpdateAnimationState(true);
    }

    private void EnsureAudioReferences()
    {
        if (imageSlider == null)
            imageSlider = GetComponentInParent<ImageSlider>();
        if (imageSlider == null)
            imageSlider = Object.FindFirstObjectByType<ImageSlider>(FindObjectsInactive.Include);

        if (audioSource == null && imageSlider != null)
            audioSource = imageSlider.VoAudioSource;
        if (audioSource == null && imageSlider != null)
            audioSource = imageSlider.GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = GetComponentInParent<AudioSource>();

        if (audioSource == null)
        {
            GameObject target = imageSlider != null ? imageSlider.gameObject : gameObject;
            audioSource = target.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 1f;
            if (imageSlider != null) imageSlider.SetAudioSource(audioSource);
        }

        if (audioSource != null)
        {
            audioSource.spatialBlend = 0f; // 2D audio
            audioSource.mute = false;
            if (audioSource.volume <= 0.01f) audioSource.volume = 1f;
        }
    }

    private void Update()
    {
        bool isThisPlaying = (audioSource != null && audioSource.isPlaying && audioSource.clip == voClip);

        if (isThisPlaying != wasPlaying)
        {
            wasPlaying = isThisPlaying;
            UpdateAnimationState(isThisPlaying);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (buttonBg == null)
            buttonBg = GetComponent<Image>();
        if (animator == null)
            animator = GetComponent<Animator>();

        if (animController == null)
        {
            animController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/New_Ui/Png_sequence/Png Seq/Image 1.controller"
            );
        }
    }
#endif

    public AudioClip Clip => voClip;
}
