using System.Collections;
using DG.Tweening.Core.Easing;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;

public class EnemyController : MonoBehaviour
{
    public float speed = 5f;
    private NavMeshAgent agent;
    private Transform player;
    public GameObject particleSystem;
    public GameManager gameManager;
    public Animator  animator;

    public bool sleeping = false;
    public Vector2 wakingHours = new Vector2(0.25f, 0.75f);

    public float chompRange = 10f;
    public float wanderRadius = 15f;
    public float wanderInterval = 3f;
    private float wanderTimer;
    private AudioSource audioSource;
    void Awake()
    {
        audioSource =  GetComponent<AudioSource>();
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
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

        if (DayNightCycle.timeOfDay < wakingHours.x || DayNightCycle.timeOfDay > wakingHours.y)
        {
            if (particleSystem.activeSelf)
            {
                StartCoroutine(WakeSequence());
                particleSystem.SetActive(false);
                audioSource.Play();
            }
        }
        else
        {
            audioSource.Stop();
            agent.enabled = false;
            sleeping = true;
            particleSystem.SetActive(true);
        }
        animator.SetBool("sleeping", sleeping);
        animator.SetBool("moving", agent.enabled && !sleeping && agent.velocity.magnitude > 0.1f);
        if (Vector3.Distance(player.transform.position, this.transform.position) < chompRange && !sleeping)
        {
            animator.SetBool("attacking", true);
            if (agent.enabled)
                agent.destination = player.position;
        }
        else
        {
            animator.SetBool("attacking", false);
            if (!sleeping && agent.enabled)
            {
                wanderTimer -= Time.fixedDeltaTime;
                if (wanderTimer <= 0f || (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.5f))
                {
                    Vector3 randomDir = Random.insideUnitSphere * wanderRadius + transform.position;
                    if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
                    {
                        agent.destination = hit.position;
                    }
                    wanderTimer = wanderInterval;
                }
            }
        }
    }

    IEnumerator WakeSequence()
    {
        yield return new WaitForSeconds(2f);
        sleeping = false;
        agent.enabled = true;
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
