using UnityEngine;

public class HazardZone : MonoBehaviour
{
    public GameManager gameManager;
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Too risky!");
            gameManager.LoseAttempt();

            Rigidbody player = other.GetComponent<Rigidbody>();


        }
    }
    
    //Need way to reset player when hazard
}
