using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsPanelController : MonoBehaviour
{
    [Header("Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider musicSlider;

    [Header("Percentage Labels (Optional)")]
    [SerializeField] private TMP_Text masterPercentText;
    [SerializeField] private TMP_Text sfxPercentText;
    [SerializeField] private TMP_Text musicPercentText;

    private void OnEnable()
    {
        if (AudioManager.Instance == null) return;

        if (masterSlider != null)
        {
            masterSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
            UpdatePercentText(masterPercentText, AudioManager.Instance.MasterVolume);
            masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
            masterSlider.onValueChanged.AddListener(OnMasterChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
            UpdatePercentText(sfxPercentText, AudioManager.Instance.SfxVolume);
            sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            UpdatePercentText(musicPercentText, AudioManager.Instance.MusicVolume);
            musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
        }
    }

    private void OnMasterChanged(float value)
    {
        AudioManager.Instance?.SetMasterVolume(value);
        UpdatePercentText(masterPercentText, value);
    }

    private void OnSfxChanged(float value)
    {
        AudioManager.Instance?.SetSfxVolume(value);
        UpdatePercentText(sfxPercentText, value);
    }

    private void OnMusicChanged(float value)
    {
        AudioManager.Instance?.SetMusicVolume(value);
        UpdatePercentText(musicPercentText, value);
    }

    private void UpdatePercentText(TMP_Text label, float value)
    {
        if (label != null)
        {
            label.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }
    }
}