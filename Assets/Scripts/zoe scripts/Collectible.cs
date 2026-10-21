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
            gameManager.AddScore();

            var basket = other.gameObject.GetComponent<BasketScript>();
            if (basket != null)
            {
                this.transform.position = basket.basketPos.position;
            }
        }
    }
}
