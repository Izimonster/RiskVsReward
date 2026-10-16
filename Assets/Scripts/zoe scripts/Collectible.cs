using JetBrains.Annotations;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    public SpawnManager spawnManager;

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
            gameObject.SetActive(false);
        }
    }
}
