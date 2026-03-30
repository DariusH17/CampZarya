using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuMouseSensitivity : MonoBehaviour
{
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Text valueText;

    private void Start()
    {
        if (sensitivitySlider == null)
            return;

        sensitivitySlider.minValue = 0f;
        sensitivitySlider.maxValue = 0.5f;
        sensitivitySlider.wholeNumbers = false;

        float savedSensitivity = PlayerPrefs.GetFloat(
            RESurvivalHorrorController.MouseSensitivityPrefKey,
            RESurvivalHorrorController.DefaultMouseSensitivity
        );

        float normalizedValue = Mathf.InverseLerp(
            RESurvivalHorrorController.MinMouseSensitivity,
            RESurvivalHorrorController.MaxMouseSensitivity,
            savedSensitivity
        );

        sensitivitySlider.SetValueWithoutNotify(normalizedValue);
        UpdateValueText(normalizedValue);

        sensitivitySlider.onValueChanged.AddListener(OnSliderValueChanged);
    }

    private void OnDestroy()
    {
        if (sensitivitySlider != null)
            sensitivitySlider.onValueChanged.RemoveListener(OnSliderValueChanged);
    }

    private void OnSliderValueChanged(float normalizedValue)
    {
        float actualSensitivity = Mathf.Lerp(
            RESurvivalHorrorController.MinMouseSensitivity,
            RESurvivalHorrorController.MaxMouseSensitivity,
            normalizedValue
        );

        PlayerPrefs.SetFloat(
            RESurvivalHorrorController.MouseSensitivityPrefKey,
            actualSensitivity
        );
        PlayerPrefs.Save();

        UpdateValueText(normalizedValue);
    }

    private void UpdateValueText(float normalizedValue)
    {
        if (valueText == null)
            return;

        int percent = Mathf.RoundToInt(normalizedValue * 100f);
        valueText.text = percent.ToString();
    }
}