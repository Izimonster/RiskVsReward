using UnityEngine;

public class ClockRotate : MonoBehaviour
{
    public float rotationSpeed = 5f;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        transform.rotation = Quaternion.Euler(new Vector3(0f, 0f, (DayNightCycle.timeOfDay * 360) - 180));
    }
}
