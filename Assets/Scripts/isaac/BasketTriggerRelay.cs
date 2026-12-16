using UnityEngine;

public class BasketTriggerRelay : MonoBehaviour
{
    public BasketScript basket;

    private void OnTriggerEnter(Collider other)
    {
        if (basket != null)
        {
            basket.HandleTriggerEnter(other);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (basket != null)
        {
            basket.HandleTriggerEnter(other);
        }
    }
}
