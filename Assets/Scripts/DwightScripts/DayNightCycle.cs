using TMPro;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public float dayDurationInSeconds = 120f;
    [Range(0f, 1f)]
    public static float timeOfDay = 0.25f; // 0.25 = 6:00 AM

    public Light sunLight;
    public Gradient sunColorGradient;
    public AnimationCurve sunIntensityCurve;

    public Gradient ambientColorGradient;
    public Gradient fogColorGradient;

    public TextMeshProUGUI timeOfDayText;

    void Update()
    {
        timeOfDay += Time.deltaTime / dayDurationInSeconds;
        if (timeOfDay >= 1f)
        {
            timeOfDay -= 1f;
        }

        UpdateLighting();

        int totalMinutes = Mathf.FloorToInt(timeOfDay * 1440f) % 1440;
        int hour24 = totalMinutes / 60;
        int minutes = totalMinutes % 60;

        int hour12 = hour24 % 12;
        if (hour12 == 0) hour12 = 12;

        string period = hour24 < 12 ? "AM" : "PM";
        timeOfDayText.text = $"{hour12:00}:{minutes:00} {period}";
    }

    void UpdateLighting()
    {
        if (sunLight == null) return;

        float sunRotation = (timeOfDay * 360f) - 90f;
        sunLight.transform.localRotation = Quaternion.Euler(sunRotation, 170f, 0f);

        sunLight.color = sunColorGradient.Evaluate(timeOfDay);
        sunLight.intensity = sunIntensityCurve.Evaluate(timeOfDay);

        RenderSettings.ambientLight = ambientColorGradient.Evaluate(timeOfDay);
        RenderSettings.fogColor = fogColorGradient.Evaluate(timeOfDay);
    }
    void OnValidate()
    {
        UpdateLighting();
    }
}
