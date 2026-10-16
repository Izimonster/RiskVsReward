using UnityEngine;

public class PlayerReset : MonoBehaviour
{
    public Transform resetPoint;
    public GameManager gameManager;
    private Rigidbody player;

    void Start()
    {
        player = GetComponent<Rigidbody>();
    }
    void OnTriggerEnter(Collider other)
    {

        if (other.CompareTag("Hazard"))
        {
            Debug.Log("Too risky!");
            gameManager.LoseAttempt();

            player.linearVelocity = Vector3.zero;
            player.angularVelocity = Vector3.zero;

            player.position = resetPoint.position;
            player.rotation = resetPoint.rotation;
        }
    }
}
