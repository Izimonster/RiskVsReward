using UnityEngine;
using UnityEngine.InputSystem;

public class SpawnManager : MonoBehaviour
{
    public GameObject objectPrefab;
    public Transform[] spawnPoints;

    void Update()
    {
        if (Keyboard.current.pKey.wasPressedThisFrame)
        {
            SpawnObject();
        }
    }

    public void SpawnObject()
    {
        if (objectPrefab == null)
        {
            Debug.Log("No prefab :/");
            return;
        }

        if (spawnPoints.Length == 0)
        {
            Debug.Log("No spawnpoints assigned :/");
            return;
        }

        int randomIndex = Random.Range(0, spawnPoints.Length);

        Transform selectedSpawnPoint = spawnPoints[randomIndex];

        Instantiate(
            objectPrefab,
            selectedSpawnPoint.position,
            selectedSpawnPoint.rotation
            );

        Debug.Log("object yay!!");
    }
}
