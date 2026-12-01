using TMPro;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public float dayDurationInSeconds = 120f;
    [Range(0f, 1f)]
    public float timeOfDay = 0.25f; // 0.25 = 6:00 AM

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

        var hour = Mathf.Floor(timeOfDay * 12);
        var minutes = Mathf.Floor((timeOfDay * 12) % hour * 60);
        timeOfDayText.text = hour.ToString("00") + ":" + Mathf.Floor(minutes).ToString("00") + (timeOfDay <= 0.5 ? " AM" : " PM");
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
