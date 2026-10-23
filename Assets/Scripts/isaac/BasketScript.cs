using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class BasketScript : MonoBehaviour
{
    public Vector3 clampLowerBounds;
    public Vector3 clampUpperBounds;

    public Transform basketPos;

    public Rigidbody rb;

    public float flingForce = 1f;

    private void Awake()
    {
        rb =  GetComponent<Rigidbody>();
    }
    
    void Update()
    {
        transform.localRotation = Quaternion.Euler(
            new Vector3(
            Mathf.Clamp(transform.localRotation.x, clampLowerBounds.x, clampUpperBounds.x),
            Mathf.Clamp(transform.localRotation.y, clampLowerBounds.y, clampUpperBounds.y),
            Mathf.Clamp(transform.localRotation.z, clampLowerBounds.z, clampUpperBounds.z)));
    }

    public void AddToBasket(GameObject toAdd)
    {
        Instantiate(toAdd, basketPos.position, Quaternion.identity);
    }

    public void FlingBasket()
    {
        rb.AddForce(Vector3.one * Random.Range(-1, 1) * flingForce);
    }
}
