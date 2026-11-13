using System;
using UnityEngine;

public class HazardZone : MonoBehaviour
{
    public GameManager gameManager;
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

    private void OnCollisionEnter(Collision other)
    {
    }
}