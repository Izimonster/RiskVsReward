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
    
    
    public GameManager gameManager;
    public float moveSpeed = 5f;

    private Rigidbody rb;
    private Vector2 moveInput;
    private Vector3 movement;

    public AudioClip movementSound;
    private AudioSource playerAudio;

    private Vector3 startingPos;

    private Quaternion targetRot;
    public float rotationEasingSpeed = 0.2f;
    private float currentEasingDistance;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        startingPos = transform.position;
        foreach (var leg in legs)
        {
            if (leg.target == null) continue;
            leg.restLocalPosition = transform.InverseTransformPoint(leg.target.position);
            leg.desiredPos = GetGroundPoint(transform.TransformPoint(leg.restLocalPosition));
            leg.target.position = leg.desiredPos;
        }

        playerAudio = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (!gameManager.isPlaying)
        {
            moveInput = Vector2.zero;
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

        // rotation lerping logic

        if (transform.rotation != Quaternion.LookRotation(movement))
        {
            targetRot = Quaternion.Lerp(transform.rotation, Quaternion.LookRotation(movement), currentEasingDistance);
            if (currentEasingDistance < rotationEasingSpeed)
            {
                currentEasingDistance += Time.deltaTime;
            }
        }
        else
        {
            currentEasingDistance = 0f;
        }

        //transform.rotation = targetRot;
    }

    void FixedUpdate()
    {
        movement = new Vector3(moveInput.x, 0f, moveInput.y);

        movement = movement.normalized;


        rb.MovePosition(
            rb.position +
            movement * moveSpeed * Time.fixedDeltaTime
        );
        UpdateLegs();
    }


    public void Ouchie()
    {
        FindFirstObjectByType<GameManager>().LoseAttempt();
        transform.position = startingPos;
    }
    
    private void UpdateLegs()
    {
        foreach (var leg in legs)
        {
            if (leg.target == null) continue;

            if (!leg.isStepping)
            {
                Debug.Log("stepping leg");
                Vector3 idealPos = GetGroundPoint(transform.TransformPoint(leg.restLocalPosition));
                if (Vector3.Distance(leg.target.position, idealPos) >= leg.stepDistance)
                {
                    leg.isStepping = true;
                    leg.startPos = leg.target.position;
                    leg.desiredPos = idealPos;
                    leg.stepProgress = 0f;
                }
            }
            else
            {
                Debug.Log("Not");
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
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, raycastDistance, groundMask))
        {
            return hit.point;
        }
        return anchor;
    }
}
