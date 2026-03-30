using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LightBrightnessManager : MonoBehaviour
{
    [System.Serializable]
    private class LightEntry
    {
        public Light targetLight;
        [HideInInspector] public float baseIntensity;
    }

    [Header("Controlled Lights")]
    [SerializeField] private List<LightEntry> controlledLights = new List<LightEntry>();

    [Header("Optional UI")]
    [SerializeField] private Slider brightnessSlider;

    [Header("Brightness Settings")]
    [SerializeField] private float defaultMultiplier = 1f;
    [SerializeField] private float minMultiplier = 0.5f;
    [SerializeField] private float maxMultiplier = 3f;
    [SerializeField] private bool loadFromPlayerPrefs = true;

    [Header("Save Key")]
    [SerializeField] private string playerPrefsKey = "LightBrightnessMultiplier";

    private float currentMultiplier = 1f;

    private void Awake()
    {
        CacheBaseIntensities();

        if (loadFromPlayerPrefs)
            currentMultiplier = PlayerPrefs.GetFloat(playerPrefsKey, defaultMultiplier);
        else
            currentMultiplier = defaultMultiplier;

        currentMultiplier = Mathf.Clamp(currentMultiplier, minMultiplier, maxMultiplier);
        ApplyMultiplier(currentMultiplier);

        if (brightnessSlider != null)
        {
            brightnessSlider.minValue = minMultiplier;
            brightnessSlider.maxValue = maxMultiplier;
            brightnessSlider.wholeNumbers = false;
            brightnessSlider.SetValueWithoutNotify(currentMultiplier);
            brightnessSlider.onValueChanged.AddListener(SetBrightnessMultiplier);
        }
    }

    private void OnDestroy()
    {
        if (brightnessSlider != null)
            brightnessSlider.onValueChanged.RemoveListener(SetBrightnessMultiplier);
    }

    private void CacheBaseIntensities()
    {
        for (int i = 0; i < controlledLights.Count; i++)
        {
            if (controlledLights[i] == null || controlledLights[i].targetLight == null)
                continue;

            controlledLights[i].baseIntensity = controlledLights[i].targetLight.intensity;
        }
    }

    public void SetBrightnessMultiplier(float multiplier)
    {
        currentMultiplier = Mathf.Clamp(multiplier, minMultiplier, maxMultiplier);
        ApplyMultiplier(currentMultiplier);

        if (loadFromPlayerPrefs)
        {
            PlayerPrefs.SetFloat(playerPrefsKey, currentMultiplier);
            PlayerPrefs.Save();
        }
    }

    public void ApplyMultiplier(float multiplier)
    {
        for (int i = 0; i < controlledLights.Count; i++)
        {
            LightEntry entry = controlledLights[i];

            if (entry == null || entry.targetLight == null)
                continue;

            entry.targetLight.intensity = entry.baseIntensity * multiplier;
        }
    }

    [ContextMenu("Recache Base Intensities")]
    public void RecacheBaseIntensities()
    {
        CacheBaseIntensities();
        ApplyMultiplier(currentMultiplier);
    }

    [ContextMenu("Apply Default Multiplier")]
    public void ApplyDefaultMultiplier()
    {
        SetBrightnessMultiplier(defaultMultiplier);

        if (brightnessSlider != null)
            brightnessSlider.SetValueWithoutNotify(currentMultiplier);
    }
}