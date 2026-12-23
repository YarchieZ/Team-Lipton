using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SoundSlider : MonoBehaviour
{
    [SerializeField] private Slider volume;
    [SerializeField] private TMP_Text percent;
    [SerializeField] private Button mute;
    [SerializeField] private TMP_Text muteText;
    [SerializeField] private AudioSource speaker;
    [SerializeField] private Button[] buttons;
    private float lastVolume = 1f;

    private void Awake()
    {
        volume.SetValueWithoutNotify(AudioListener.volume);
        SetVolume(volume.value);
        volume.onValueChanged.AddListener(SetVolume);
        mute.onClick.AddListener(ToggleMute);
        foreach (var button in buttons) button.onClick.AddListener(PlayClick);
    }

    private void SetVolume(float value)
    {
        AudioListener.volume = value;
        if (value > 0) lastVolume = value;
        percent.text = Mathf.RoundToInt(value * 100) + "%";
        muteText.text = value > 0 ? "Mute" : "Unmute";
    }

    private void ToggleMute() => volume.value = volume.value > 0 ? 0 : lastVolume;

    private void PlayClick() => speaker.PlayOneShot(speaker.clip);

    private void OnDestroy()
    {
        if (volume) volume.onValueChanged.RemoveListener(SetVolume);
        if (mute) mute.onClick.RemoveListener(ToggleMute);
        foreach (var button in buttons)
            if (button) button.onClick.RemoveListener(PlayClick);
    }
}
