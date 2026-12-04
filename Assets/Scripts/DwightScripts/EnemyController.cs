using UnityEngine;
public class EnemyController : MonoBehaviour
{
    public float speed = 5f;
    private Rigidbody enemyRb;
    private Transform player;
    void Awake()
    {
        enemyRb = GetComponent<Rigidbody>();
        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null)
            player = playerObject.transform;
        else
            Debug.LogError("EnemyController: Player not found.");
    }
    void FixedUpdate()
    {
        if (player == null) return;
        Vector3 lookDirection = (player.position - transform.position).normalized;
        enemyRb.AddForce(lookDirection * speed);
    }
}
