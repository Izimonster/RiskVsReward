using TMPro;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;

public class DayNightCycle : MonoBehaviour
{
    public DirectionalLight sun;
    public float minimumLight = 0f;
    public float maximumLight = 1.5f;

    public AnimationCurve dayCycleLight;
    public float secondsInAnHour = 30f;
    public float hoursInADay = 24f;
    public float currentTime = 0f;

    public TextMeshProUGUI timeDisplay;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        currentTime += Time.deltaTime;
        timeDisplay.text = "Current time: " + Mathf.Floor(currentTime / secondsInAnHour).ToString("00") + ":" + (Mathf.Floor(currentTime % secondsInAnHour) * 2).ToString("00");
    }
}
