using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ImageSlider : MonoBehaviour
{
    [Header("Main Display Image")]
    [SerializeField] private Image displayImage;

    [Header("Images To Show")]
    [SerializeField] private Sprite[] images;

    [Header("Next / Previous Images")]
    [SerializeField] private Image nextImage;
    [SerializeField] private Image previousImage;

    [Header("Page Button Overlays")]
    [SerializeField] private GameObject[] pageOverlays;

    [Header("Voiceover Audio Source")]
    [SerializeField] private AudioSource voAudioSource;

    private int currentIndex = 0;

    public int CurrentIndex => currentIndex;
    public AudioSource VoAudioSource => voAudioSource;
    public GameObject[] PageOverlays => pageOverlays;
    public Image DisplayImage => displayImage;
    public event System.Action OnUserInteracted;

    private void Start()
    {
        if (voAudioSource == null)
            voAudioSource = GetComponent<AudioSource>();

        ShowImage();

        // Add click events to Images
        AddClickEvent(nextImage, NextImage);
        AddClickEvent(previousImage, PreviousImage);
    }

    private void OnEnable()
    {
        if (voAudioSource == null)
            voAudioSource = GetComponent<AudioSource>();

        ShowImage();
    }

    private void OnDisable()
    {
        StopVO();
    }

    private void AddClickEvent(Image image, UnityEngine.Events.UnityAction action)
    {
        if (image == null)
            return;

        EventTrigger trigger = image.gameObject.GetComponent<EventTrigger>();

        if (trigger == null)
            trigger = image.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerClick;

        entry.callback.AddListener((data) =>
        {
            action.Invoke();
        });

        trigger.triggers.Add(entry);
    }

    public void NextImage()
    {
        OnUserInteracted?.Invoke();
        if (images == null || images.Length == 0)
            return;

        if (currentIndex < images.Length - 1)
        {
            currentIndex++;
            ShowImage();
        }
    }

    public void PreviousImage()
    {
        OnUserInteracted?.Invoke();
        if (images == null || images.Length == 0)
            return;

        if (currentIndex > 0)
        {
            currentIndex--;
            ShowImage();
        }
    }

    public void ShowImage()
    {
        if (displayImage == null || images == null || images.Length == 0)
            return;

        displayImage.sprite = images[currentIndex];

        // Hide Previous image on first image
        if (previousImage != null)
            previousImage.gameObject.SetActive(currentIndex > 0);

        // Hide Next image on last image
        if (nextImage != null)
            nextImage.gameObject.SetActive(currentIndex < images.Length - 1);

        UpdateOverlays();
        StopVO();
    }

    public void UpdateOverlays()
    {
        if (pageOverlays == null) return;
        for (int i = 0; i < pageOverlays.Length; i++)
        {
            if (pageOverlays[i] != null)
            {
                pageOverlays[i].SetActive(i == currentIndex);
            }
        }
    }

    public void PlayVO(AudioClip clip)
    {
        OnUserInteracted?.Invoke();
        if (clip == null) return;

        if (voAudioSource == null)
        {
            voAudioSource = GetComponent<AudioSource>();
            if (voAudioSource == null)
            {
                voAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        if (voAudioSource != null)
        {
            voAudioSource.playOnAwake = false;
            voAudioSource.spatialBlend = 0f; // 2D audio
            voAudioSource.mute = false;
            if (voAudioSource.volume <= 0.01f) voAudioSource.volume = 1f;

            voAudioSource.Stop();
            voAudioSource.clip = clip;
            voAudioSource.Play();
        }
    }

    public void StopVO()
    {
        if (voAudioSource != null && voAudioSource.isPlaying)
        {
            voAudioSource.Stop();
        }
    }

    public void SetOverlays(GameObject[] overlays)
    {
        pageOverlays = overlays;
    }

    public void SetAudioSource(AudioSource source)
    {
        voAudioSource = source;
    }
}
