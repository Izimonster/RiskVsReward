using UnityEngine;

public class PlayerReset : MonoBehaviour
{
    public Transform resetPoint;

    private Rigidbody player;

    void Start()
    {
        player = GetComponent<Rigidbody>();
    }
    public void ResetPlayer()
    {
        player.linearVelocity = Vector3.zero;
        player.angularVelocity = Vector3.zero;

        player.position = resetPoint.position;
        player.rotation = resetPoint.rotation;
    }
}
