using System;
using UnityEngine;

public class HazardZone : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        EnergyCore core = other.GetComponent<EnergyCore>();
        if (core != null)
        {
            Debug.Log("Energy Core lost!");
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