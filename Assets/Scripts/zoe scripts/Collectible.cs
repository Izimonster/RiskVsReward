using System;
using JetBrains.Annotations;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    public SpawnManager spawnManager;
    public GameManager gameManager;
    public GameUIController gameUI;

    private bool collected = false;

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
        if (other.gameObject.CompareTag("Basket"))
        {
            Debug.Log("Collected!");

            if (!collected)
            {
                var basket = other.gameObject.GetComponentInParent<BasketScript>();
                if (basket != null)
                {
                    this.transform.position = basket.basketPos.position;
                    this.transform.parent = basket.transform;
                    collected = true;
                    gameUI.UpdateCollectible(true);
                }
            }
        }

        if (other.gameObject.CompareTag("Goal"))
        {
            TurnIn();
        }
    }

    public void OnTriggerExit(Collider other)
    {
        onCooldown = true;
        currentCooldown = cooldown;
        collected = false;
        transform.parent = null;
        gameUI.UpdateCollectible(false);
    }

    public void TurnIn()
    {
        GetComponent<Rigidbody>().AddForce(new Vector3(0, 100, 0));
        Destroy(this.gameObject, 1f);
        gameManager.AddScore();
    }
}
