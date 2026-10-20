using JetBrains.Annotations;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    public SpawnManager spawnManager;

    private void Start()
    {
        spawnManager = FindFirstObjectByType<SpawnManager>();
    }
    public void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            Debug.Log("Collected!");

            spawnManager.SpawnObject();

            var basket = other.gameObject.GetComponent<BasketScript>();
            if (basket != null)
            {
                this.transform.position = basket.basketPos.position;
            }
        }
    }
}
