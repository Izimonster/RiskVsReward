using DG.Tweening.Core.Easing;
using UnityEngine;
public class EnemyController : MonoBehaviour
{
    public float speed = 5f;
    private Rigidbody enemyRb;
    private Transform player;
    public GameObject particleSystem;
    public GameManager gameManager;
    void Awake()
    {
        enemyRb = GetComponent<Rigidbody>();
        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null)
            player = playerObject.transform;
        else
            Debug.LogError("EnemyController: Player not found.");
        particleSystem.SetActive(false);
        gameManager = FindFirstObjectByType<GameManager>();
    }
    void FixedUpdate()
    {
        if (player == null) return;

        if (DayNightCycle.timeOfDay < 0.25f || DayNightCycle.timeOfDay > 0.75f)
        {
            Vector3 lookDirection = (player.position - transform.position).normalized;
            enemyRb.AddForce(lookDirection * speed);
            particleSystem.SetActive(false);
        }
        else
        {
            particleSystem.SetActive(true);
        }
    }
    void OnTriggerEnter(Collider other)
    {
        EnergyCore core = other.GetComponent<EnergyCore>();
        if (core != null)
        {
            Debug.Log("Energy Core lost!");
            gameManager.LoseAttempt();
            core.ResetCore();
        }
        PlayerController player = other.gameObject.GetComponent<PlayerController>();
        if (player != null)
        {
            Debug.Log("oof ow my bones");
            player.Ouchie();
        }
    }
}
