using System;
using System.Collections.Generic;
using UnityEngine;

public class EnergyCoreDeliverer : MonoBehaviour
{
    public List<GameObject> objectsToDisable;
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Treasure"))
        {
            foreach (GameObject obj in objectsToDisable)
            {
                obj.SetActive(false);
            }
        }
    }
}
