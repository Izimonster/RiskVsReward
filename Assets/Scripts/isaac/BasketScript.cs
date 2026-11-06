using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class BasketScript : MonoBehaviour
{
    public Transform playerPos;
    public Vector3 clampLowerBounds;
    public Vector3 clampUpperBounds;

    public Transform basketPos;

    public Rigidbody rb;

    public float flingForce = 1f;
    
    [Header("Tweakable Settings")]
    [SerializeField] private float smoothSpeed = 15f;
    [SerializeField] private float offsetFromPlayer = 2f;

    [SerializeField] private float offsetFromGround = 1f;
    [SerializeField] private float offsetFromGroundHeldDown = 0f;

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
        
        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mouseScreen);
        Plane ground = new Plane(Vector3.up, playerPos.position);

        if (ground.Raycast(ray, out float enter))
        {
            Vector3 mouseWorld = ray.GetPoint(enter);
            Vector3 dir = (mouseWorld - playerPos.position).normalized;

            float verticalOffset = Mouse.current.leftButton.isPressed 
                ? offsetFromGroundHeldDown 
                : offsetFromGround;

            Vector3 targetPos = playerPos.position + (dir * offsetFromPlayer) + (Vector3.up * verticalOffset);

            transform.position = Vector3.Lerp(transform.position, targetPos, smoothSpeed * Time.deltaTime);
        }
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
