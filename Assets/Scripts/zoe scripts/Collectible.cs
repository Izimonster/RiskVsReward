using System;
using JetBrains.Annotations;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    public SpawnManager spawnManager;
    public GameManager gameManager;

    private bool turnedIn = false;

    public float cooldown = 1f;
    private bool onCooldown = false;
    private float currentCooldown = 0f;
    private void Start()
    {
        spawnManager = FindFirstObjectByType<SpawnManager>();
        gameManager = FindFirstObjectByType<GameManager>();
    }

    private void FixedUpdate()
    {
        if (onCooldown)
        {
            currentCooldown -= Time.fixedDeltaTime;
            if (currentCooldown <= 0)
            {
                onCooldown = false;
            }
        }
    }

    public void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Goal"))
        {
            if (turnedIn)
                return;
            turnedIn = true;
            TurnIn();
        }
    }

    public void OnTriggerExit(Collider other)
    {
        if (other.gameObject.CompareTag("Basket"))
        {
            onCooldown = true;
            currentCooldown = cooldown;
            transform.parent = null;
        }
    }

    public void TurnIn()
    {
        transform.SetParent(null, true);
        if (TryGetComponent<Rigidbody>(out var itemRb))
        {
            itemRb.isKinematic = false;
            itemRb.AddForce(new Vector3(0, 100, 0));
        }
        Destroy(this.gameObject, 1f);
        if (gameManager != null) gameManager.AddScore();
        if (spawnManager != null) spawnManager.SpawnObject();
    }
}
