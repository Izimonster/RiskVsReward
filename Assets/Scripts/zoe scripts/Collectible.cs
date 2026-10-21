using JetBrains.Annotations;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    public SpawnManager spawnManager;
    public GameManager gameManager;

    private void Start()
    {
        spawnManager = FindFirstObjectByType<SpawnManager>();
        gameManager = FindFirstObjectByType<GameManager>();
    }
    public void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            Debug.Log("Collected!");


            spawnManager.SpawnObject();

            var basket = other.gameObject.GetComponentInParent<BasketScript>();
            if (basket != null)
            {
                this.transform.position = basket.basketPos.position;
            }
        }

        if (other.gameObject.CompareTag("Goal"))
        {
            TurnIn();
        }
    }

    public void TurnIn()
    {
        GetComponent<Rigidbody>().AddForce(new Vector3(0, 100, 0));
        Destroy(this.gameObject, 1f);
        gameManager.AddScore();
    }
}
