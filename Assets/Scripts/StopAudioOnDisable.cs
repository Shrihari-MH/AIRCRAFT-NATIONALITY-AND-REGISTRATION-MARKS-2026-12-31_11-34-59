using UnityEngine;

public class StopAudioOnDisable : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private ImageSlider imageSlider;

    public void Setup(AudioSource source, ImageSlider slider)
    {
        audioSource = source;
        imageSlider = slider;
    }

    private void OnDisable()
    {
        if (imageSlider != null)
            imageSlider.StopVO();
        else if (audioSource != null && audioSource.isPlaying)
            audioSource.Stop();
    }
}
