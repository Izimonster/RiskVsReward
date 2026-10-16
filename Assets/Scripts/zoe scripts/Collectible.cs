using JetBrains.Annotations;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    public SpawnManager spawnManager;
    [Tooltip("This is the prefab that the collectible puts into the basket when touched")]
    public GameObject basketCopy;

    private void Start()
    {
        spawnManager = FindFirstObjectByType<SpawnManager>();
    }
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Collected!");

            spawnManager.SpawnObject();

            var player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.AddToBasket(basketCopy);
            }
            gameObject.SetActive(false);
        }
    }
}
