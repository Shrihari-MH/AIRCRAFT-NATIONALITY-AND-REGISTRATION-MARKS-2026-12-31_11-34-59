using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class PlatePopupCloseButton : MonoBehaviour
{
    [SerializeField] private GameObject popupToClose;
    [SerializeField] private ImageSlider imageSlider;
    [SerializeField] private AudioSource audioSource;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (button != null)
        {
            bool hasPersistent = false;
            int count = button.onClick.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                if (button.onClick.GetPersistentMethodName(i) == nameof(Close))
                {
                    hasPersistent = true;
                    break;
                }
            }
            if (!hasPersistent)
            {
                button.onClick.AddListener(Close);
            }
        }
    }

    public void Setup(GameObject popup, ImageSlider slider, AudioSource source)
    {
        popupToClose = popup;
        imageSlider = slider;
        audioSource = source;
    }

    public void Close()
    {
        if (imageSlider != null)
            imageSlider.StopVO();
        else if (audioSource != null && audioSource.isPlaying)
            audioSource.Stop();

        if (popupToClose != null)
            popupToClose.SetActive(false);
        else
            gameObject.SetActive(false);
    }
}
