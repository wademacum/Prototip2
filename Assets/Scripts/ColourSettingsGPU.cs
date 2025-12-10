using UnityEngine;

[CreateAssetMenu(
    fileName = "GPU Colour Settings",
    menuName = "Planet/GPU Biome Colour Settings"
)]
public class ColourSettingsGPU : ScriptableObject
{
    [Header("Ocean Colors")]
    public Color deepOceanColor   = new Color(0.02f, 0.05f, 0.15f);
    public Color shallowOceanColor = new Color(0.0f, 0.25f, 0.4f);

    [Header("Land Colors")]
    public Color beachColor  = new Color(0.9f, 0.8f, 0.6f);
    public Color grassColor  = new Color(0.2f, 0.55f, 0.22f);
    public Color forestColor = new Color(0.1f, 0.3f, 0.1f);
    public Color rockColor   = new Color(0.45f, 0.43f, 0.40f);
    public Color snowColor   = new Color(0.95f, 0.97f, 1f);

    [Header("Height Thresholds (0–1)")]
    [Range(0f, 1f)] public float seaLevel    = 0.33f;
    [Range(0f, 1f)] public float beachHeight = 0.37f;
    [Range(0f, 1f)] public float grassHeight = 0.65f;
    [Range(0f, 1f)] public float rockHeight  = 0.80f;
    [Range(0f, 1f)] public float snowHeight  = 0.90f;

    [Header("Temperature Settings")]
    [Tooltip("0 = sadece tepeler soğuk, 1 = tüm gezegen soğuk.")]
    [Range(0f, 1f)] public float polarTemperatureThreshold = 0.35f;

    [Header("Moisture (Nem) Settings")]
    [Tooltip("Noise scale; yüksek değer = daha karmaşık nem dağılımı.")]
    public float moistureNoiseScale = 2f;

    [Tooltip("Bu değerin altı kurak (çöl, taşlık).")]
    [Range(0f, 1f)] public float moistureDryThreshold = 0.33f;

    [Tooltip("Bu değerin üstü çok nemli (orman).")]
    [Range(0f, 1f)] public float moistureWetThreshold = 0.66f;

    public event System.Action OnSettingsUpdated;

    void OnValidate()
    {
        OnSettingsUpdated?.Invoke();
    }
}
