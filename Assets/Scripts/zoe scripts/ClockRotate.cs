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
        float rotation = rotationSpeed * Time.deltaTime;
        transform.Rotate(0f, 0f, rotation);
    }
}
