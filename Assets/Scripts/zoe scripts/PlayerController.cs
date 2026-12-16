using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [System.Serializable]
    public class SpiderLeg
    {
        public Transform target;
        public Vector3 restLocalPosition;
        public float stepDistance = 0.45f;
        public float stepHeight = 0.15f;
        public float stepSpeed = 8f;

        [HideInInspector] public bool isStepping;
        [HideInInspector] public Vector3 startPos;
        [HideInInspector] public Vector3 desiredPos;
        [HideInInspector] public float stepProgress;
    }

    [Header("Leg Stuff")]
    public SpiderLeg[] legs;
    public LayerMask groundMask = ~0;
    public float raycastOriginHeight = 0.6f;
    public float raycastDistance = 1.5f;
    [SerializeField] private float strideLeadMultiplier = 0.5f;
    
    [Header("Not Leg Stuff")]
    public GameManager gameManager;
    public float moveSpeed = 5f;
    [SerializeField] private float acceleration = 40f;
    [SerializeField] private float maxDepenetrationVelocity = 1.5f;

    private Rigidbody rb;
    private readonly RaycastHit[] groundHitBuffer = new RaycastHit[8];
    private Vector2 moveInput;
    private Vector3 movement;

    public AudioClip movementSound;
    private AudioSource playerAudio;

    private Vector3 startingPos;

    private Quaternion targetRot;
    public float rotationEasingSpeed = 0.2f;
    private float currentEasingDistance;

    public DialogueDriver dialogueDriver;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.maxDepenetrationVelocity = maxDepenetrationVelocity;
        startingPos = transform.position;
        foreach (var leg in legs)
        {
            if (leg.target == null) continue;
            leg.restLocalPosition = transform.InverseTransformPoint(leg.target.position);
            leg.desiredPos = GetGroundPoint(transform.TransformPoint(leg.restLocalPosition));
            leg.target.position = leg.desiredPos;
        }

        playerAudio = GetComponent<AudioSource>();
        dialogueDriver.ShowDialogue("MOTHER is hungry. I should bring her FOOD.", 2f);
    }

    void Update()
    {
        if (!gameManager.isPlaying)
        {
            moveInput = Vector2.zero;
            UpdateLegs();
            return;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current.aKey.isPressed)
        {
            horizontal = -1f;
            playerAudio.PlayOneShot(movementSound, 1.0f);
        }

        if (Keyboard.current.dKey.isPressed)
        {
            horizontal = 1f;
            playerAudio.PlayOneShot(movementSound, 1.0f);
        }

        if (Keyboard.current.sKey.isPressed)
        {
            vertical = -1f;
            playerAudio.PlayOneShot(movementSound, 1.0f);
        }

        if (Keyboard.current.wKey.isPressed)
        {
            vertical = 1f;
            playerAudio.PlayOneShot(movementSound, 1.0f);
        }

        moveInput = new Vector2(horizontal, vertical);
        UpdateLegs();
    }

    void FixedUpdate()
    {
        movement = new Vector3(moveInput.x, 0f, moveInput.y).normalized;

        Vector3 currentVel = rb.linearVelocity;
        Vector3 currentHorizontalVel = new Vector3(currentVel.x, 0f, currentVel.z);

        // speed cap
        if (currentHorizontalVel.magnitude > moveSpeed)
        {
            currentHorizontalVel = currentHorizontalVel.normalized * moveSpeed;
            rb.linearVelocity = new Vector3(currentHorizontalVel.x, currentVel.y, currentHorizontalVel.z);
        }

        rb.angularVelocity = Vector3.zero;

        Vector3 targetVel = movement * moveSpeed;
        Vector3 velDiff = targetVel - currentHorizontalVel;

        rb.AddForce(velDiff * acceleration, ForceMode.Acceleration);
    }


    public void Ouchie()
    {
        FindFirstObjectByType<GameManager>().LoseAttempt();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        transform.position = startingPos;
        ResetLegsToRest();
        dialogueDriver.ShowDialogue("ouch. i should avoid those guys", 2f);
    }

    private void ResetLegsToRest()
    {
        foreach (var leg in legs)
        {
            if (leg.target == null) continue;
            leg.isStepping = false;
            leg.stepProgress = 0f;
            leg.desiredPos = GetGroundPoint(transform.TransformPoint(leg.restLocalPosition));
            leg.target.position = leg.desiredPos;
        }
    }
    
    private void UpdateLegs()
    {
        Vector3 horizontalVel = rb != null
            ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z)
            : Vector3.zero;

        foreach (var leg in legs)
        {
            if (leg.target == null) continue;

            Vector3 restWorld = transform.TransformPoint(leg.restLocalPosition);
            float stepDuration = 1f / Mathf.Max(leg.stepSpeed, 0.01f);
            Vector3 leadOffset = Vector3.ClampMagnitude(
                horizontalVel * (stepDuration * strideLeadMultiplier),
                leg.stepDistance * 1.25f);

            if (!leg.isStepping)
            {
                Vector3 restGround = GetGroundPoint(restWorld);
                if (Vector3.Distance(leg.target.position, restGround) >= leg.stepDistance)
                {
                    leg.isStepping = true;
                    leg.startPos = leg.target.position;
                    leg.desiredPos = GetGroundPoint(restWorld + leadOffset);
                    leg.stepProgress = 0f;
                }
            }
            else
            {
                // leg goes ahead of body instead of behind i hope
                leg.desiredPos = GetGroundPoint(restWorld + leadOffset);
                leg.stepProgress += Time.deltaTime * leg.stepSpeed;
                float t = Mathf.Clamp01(leg.stepProgress);

                Vector3 pos = Vector3.Lerp(leg.startPos, leg.desiredPos, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * leg.stepHeight;
                leg.target.position = pos;

                if (t >= 1f)
                {
                    leg.isStepping = false;
                    leg.target.position = leg.desiredPos;
                }
            }
        }
    }

    private Vector3 GetGroundPoint(Vector3 anchor)
    {
        Vector3 origin = anchor + Vector3.up * raycastOriginHeight;
        Debug.DrawRay(origin, Vector3.down * raycastDistance, Color.red);

        int hitCount = Physics.RaycastNonAlloc(
            origin,
            Vector3.down,
            groundHitBuffer,
            raycastDistance,
            groundMask,
            QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        Vector3 closestPoint = anchor;
        bool foundGround = false;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = groundHitBuffer[i];
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                closestPoint = hit.point;
                foundGround = true;
            }
        }

        return foundGround ? closestPoint : anchor;
    }
}
