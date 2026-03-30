using UnityEngine;
using UnityEngine.UI;

public class QuickMenuSensitivityUI : MonoBehaviour
{
    [SerializeField] private RESurvivalHorrorController playerController;
    [SerializeField] private Slider sensitivitySlider;

    private void Awake()
    {
        if (playerController == null)
            playerController = FindFirstObjectByType<RESurvivalHorrorController>();

        if (sensitivitySlider == null || playerController == null)
            return;

        sensitivitySlider.minValue = RESurvivalHorrorController.MinMouseSensitivity;
        sensitivitySlider.maxValue = RESurvivalHorrorController.MaxMouseSensitivity;
        sensitivitySlider.wholeNumbers = false;

        float savedValue = PlayerPrefs.GetFloat(
            RESurvivalHorrorController.MouseSensitivityPrefKey,
            RESurvivalHorrorController.DefaultMouseSensitivity
        );

        sensitivitySlider.SetValueWithoutNotify(savedValue);
        playerController.SetMouseSensitivity(savedValue);

        sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
    }

    private void OnDestroy()
    {
        if (sensitivitySlider != null)
            sensitivitySlider.onValueChanged.RemoveListener(OnSensitivityChanged);
    }

    private void OnSensitivityChanged(float value)
    {
        if (playerController == null)
            return;

        playerController.SetMouseSensitivity(value);
    }

    public void ResetSensitivity()
    {
        float defaultValue = RESurvivalHorrorController.DefaultMouseSensitivity;

        if (playerController != null)
            playerController.SetMouseSensitivity(defaultValue);

        if (sensitivitySlider != null)
            sensitivitySlider.SetValueWithoutNotify(defaultValue);
    }
}