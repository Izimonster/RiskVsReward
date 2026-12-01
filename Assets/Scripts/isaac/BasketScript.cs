using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class BasketScript : MonoBehaviour
{
    public Transform playerPos;
    public Vector3 clampLowerBounds;
    public Vector3 clampUpperBounds;
    public Transform basketPos;
    public Rigidbody rb;

    public float flingForce = 4f;

    [Header("Movement & Swing")]
    [SerializeField] private float followStiffness = 45f;
    [SerializeField] private float damping = 10f;
    [SerializeField] private float maxSpeed = 18f;
    [SerializeField] private float maxOffsetFromPlayer = 2f;
    [SerializeField] private float offsetFromGround = 1f;
    [SerializeField] private float offsetFromGroundHeldDown = 0f;
    [SerializeField] private float swingTiltAmount = 8f;
    [SerializeField] private float tiltSpeed = 8f;

    private Camera mainCam;
    private Vector3 targetPos;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.angularDamping = 3f;
        mainCam = Camera.main;
        targetPos = transform.position;
    }

    private void Update()
    {
        if (Mouse.current == null || playerPos == null || mainCam == null) return;

        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        Ray ray = mainCam.ScreenPointToRay(mouseScreen);
        Plane ground = new Plane(Vector3.up, playerPos.position);

        if (ground.Raycast(ray, out float enter))
        {
            Vector3 mouseWorld = ray.GetPoint(enter);
            Vector3 clampedOffset = Vector3.ClampMagnitude(mouseWorld - playerPos.position, maxOffsetFromPlayer);

            float verticalOffset = Mouse.current.leftButton.isPressed
                ? offsetFromGroundHeldDown
                : offsetFromGround;

            Vector3 rawTarget = playerPos.position + clampedOffset + (Vector3.up * verticalOffset);

            rawTarget.x = Mathf.Clamp(rawTarget.x, clampLowerBounds.x, clampUpperBounds.x);
            rawTarget.y = Mathf.Clamp(rawTarget.y, clampLowerBounds.y, clampUpperBounds.y);
            rawTarget.z = Mathf.Clamp(rawTarget.z, clampLowerBounds.z, clampUpperBounds.z);

            targetPos = rawTarget;
        }
    }

    private void FixedUpdate()
    {
        Vector3 displacement = targetPos - rb.position;
        Vector3 springForce = (displacement * followStiffness) - (rb.linearVelocity * damping);
        rb.AddForce(springForce, ForceMode.Acceleration);

        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }

        Vector3 localVel = transform.InverseTransformDirection(rb.linearVelocity);
        float tiltX = Mathf.Clamp(-localVel.z * swingTiltAmount * 0.1f, -swingTiltAmount, swingTiltAmount);
        float tiltZ = Mathf.Clamp(localVel.x * swingTiltAmount * 0.1f, -swingTiltAmount, swingTiltAmount);

        Quaternion desiredRot = Quaternion.Euler(tiltX, transform.eulerAngles.y, tiltZ);
        Quaternion smoothedRot = Quaternion.Slerp(rb.rotation, desiredRot, tiltSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(smoothedRot);
    }

    public void AddToBasket(GameObject toAdd)
    {
        Instantiate(toAdd, basketPos.position, Quaternion.identity);
    }

    public void FlingBasket()
    {
        Vector3 randomDir = new Vector3(
            Random.Range(-1f, 1f),
            Random.Range(0.3f, 1f),
            Random.Range(-1f, 1f)
        ).normalized;

        rb.AddForce(randomDir * flingForce, ForceMode.Impulse);
    }
}