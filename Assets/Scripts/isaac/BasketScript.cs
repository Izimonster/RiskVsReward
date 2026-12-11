using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class BasketScript : MonoBehaviour
{
    private struct AttachedItem
    {
        public FixedJoint Joint;
        public Vector3 BasketLocalSlot;
    }

    public InputSystem_Actions playerInput;

    public Transform playerPos;
    public Transform basketPos;
    public Rigidbody rb;

    public float flingForce = 4f;

    [Header("Movement & Sweep")]
    [SerializeField] private float maxOffsetFromPlayer = 2f;
    [SerializeField] private float offsetFromGround = 1f;
    [SerializeField] private float offsetFromGroundHeldDown = 0f;
    [SerializeField] private float basketMoveSpeed = 15f;
    [SerializeField] private float skinWidth = 0.02f;
    [SerializeField] private int maxSlideIterations = 3;
    [SerializeField] private LayerMask obstacleLayers = ~0;

    private Camera mainCam;
    private Vector3 relativeToPlayerPos;
    private bool isAttackHeld;

    [Header("Item Joint Settings")]
    [SerializeField] private float itemBreakForce = 25f;
    [SerializeField] private float itemBreakTorque = 25f;
    [SerializeField] private float recaptureCooldown = 0.75f;

    private readonly Dictionary<Rigidbody, AttachedItem> attachedItems = new();
    private readonly Dictionary<Rigidbody, float> spillCooldowns = new();
    private readonly List<Rigidbody> cleanupBuffer = new();
    private readonly List<BoxCollider> solidColliders = new();
    private readonly RaycastHit[] hitBuffer = new RaycastHit[32];

    private Rigidbody playerRb;

    private void Awake()
    {
        playerInput = new InputSystem_Actions();
        mainCam = Camera.main;

        if (playerPos == null)
        {
            PlayerController controller = GetComponentInParent<PlayerController>();
            if (controller == null)
            {
                controller = FindFirstObjectByType<PlayerController>();
            }
            if (controller != null)
            {
                playerPos = controller.transform;
            }
        }

        playerRb = playerPos != null
            ? playerPos.GetComponent<Rigidbody>()
            : GetComponentInParent<Rigidbody>();

        if (playerPos != null && !transform.IsChildOf(playerPos))
        {
            transform.SetParent(playerPos, true);
        }

        rb = playerRb;

        CacheCollidersAndRelays();

        relativeToPlayerPos = Vector3.up * offsetFromGround;
        if (playerPos != null)
        {
            transform.localPosition = playerPos.InverseTransformDirection(relativeToPlayerPos);
        }
    }

    private void CacheCollidersAndRelays()
    {
        solidColliders.Clear();
        Collider[] allColliders = GetComponentsInChildren<Collider>(true);
        foreach (Collider col in allColliders)
        {
            if (col.isTrigger)
            {
                if (col.gameObject != gameObject)
                {
                    BasketTriggerRelay relay = col.GetComponent<BasketTriggerRelay>();
                    if (relay == null)
                    {
                        relay = col.gameObject.AddComponent<BasketTriggerRelay>();
                    }
                    relay.basket = this;
                }
            }
            else if (col is BoxCollider boxCol)
            {
                solidColliders.Add(boxCol);
            }
        }
    }

    private void OnEnable()
    {
        playerInput.Player.Enable();
    }

    private void OnDisable()
    {
        playerInput.Player.Disable();
    }

    private void Update()
    {
        if (playerPos == null) return;

        isAttackHeld = playerInput.Player.Attack.IsPressed();

        if (isAttackHeld)
        {
            UpdateRelativeOffset(offsetFromGround);
        }
        else
        {
            Vector3 actualOffset = transform.position - playerPos.position;
            relativeToPlayerPos = new Vector3(actualOffset.x, offsetFromGround, actualOffset.z);
        }
    }

    private void UpdateRelativeOffset(float verticalOffset)
    {
        if (Mouse.current == null || playerPos == null || mainCam == null) return;

        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        Ray ray = mainCam.ScreenPointToRay(mouseScreen);
        Plane ground = new Plane(Vector3.up, playerPos.position);

        if (ground.Raycast(ray, out float enter))
        {
            Vector3 mouseWorld = ray.GetPoint(enter);
            Vector3 flatDelta = mouseWorld - playerPos.position;
            flatDelta.y = 0f;
            Vector3 clampedOffset = Vector3.ClampMagnitude(flatDelta, maxOffsetFromPlayer);
            relativeToPlayerPos = clampedOffset + (Vector3.up * verticalOffset);
        }
    }

    private void FixedUpdate()
    {
        if (playerPos == null) return;

        PruneDetachedItems();

        Vector3 currentWorldPos = transform.position;
        Vector3 targetWorldPos = playerPos.position + relativeToPlayerPos;
        Vector3 desiredDelta = targetWorldPos - currentWorldPos;

        float maxStep = basketMoveSpeed * Time.fixedDeltaTime;
        if (desiredDelta.sqrMagnitude > maxStep * maxStep)
        {
            desiredDelta = desiredDelta.normalized * maxStep;
        }

        if (desiredDelta.sqrMagnitude <= 1e-8f) return;

        Vector3 allowedDelta = SweepAndSlide(desiredDelta);

        // locks the basket in the player's range
        Vector3 candidateWorldPos = currentWorldPos + allowedDelta;
        Vector3 horizontalFromPlayer = candidateWorldPos - playerPos.position;
        horizontalFromPlayer.y = 0f;
        if (horizontalFromPlayer.magnitude > maxOffsetFromPlayer)
        {
            Vector3 clampedHoriz = horizontalFromPlayer.normalized * maxOffsetFromPlayer;
            Vector3 clampedTarget = new Vector3(
                playerPos.position.x + clampedHoriz.x,
                candidateWorldPos.y,
                playerPos.position.z + clampedHoriz.z);
            allowedDelta = SweepAndSlide(clampedTarget - currentWorldPos);
            candidateWorldPos = currentWorldPos + allowedDelta;
        }

        if (allowedDelta.sqrMagnitude <= 1e-8f) return;

        transform.localPosition = playerPos.InverseTransformPoint(candidateWorldPos);
        SyncAttachedItems(allowedDelta);
    }

    private Vector3 SweepAndSlide(Vector3 desiredDelta)
    {
        Vector3 accumulatedDelta = Vector3.zero;
        Vector3 remaining = desiredDelta;
        bool lockHorizontal = Mathf.Abs(desiredDelta.y) < 0.001f;

        bool hasFirstNormal = false;
        Vector3 firstNormal = Vector3.zero;

        int iterations = Mathf.Max(1, maxSlideIterations);
        for (int iter = 0; iter < iterations; iter++)
        {
            float dist = remaining.magnitude;
            if (dist <= 0.0001f) break;

            Vector3 dir = remaining / dist;
            if (!FindClosestObstacleHit(accumulatedDelta, dir, dist, out float closestDist, out Vector3 closestNormal))
            {
                accumulatedDelta += remaining;
                break;
            }

            float safeTravel = Mathf.Max(0f, closestDist - skinWidth);
            accumulatedDelta += dir * safeTravel;
            remaining -= dir * safeTravel;

            Vector3 slideNormal = closestNormal;
            if (lockHorizontal)
            {
                Vector3 flatNormal = new Vector3(slideNormal.x, 0f, slideNormal.z);
                if (flatNormal.sqrMagnitude > 0.0001f)
                {
                    slideNormal = flatNormal.normalized;
                }
            }

            remaining = Vector3.ProjectOnPlane(remaining, slideNormal);
            if (lockHorizontal)
            {
                remaining.y = 0f;
            }

            if (!hasFirstNormal)
            {
                firstNormal = slideNormal;
                hasFirstNormal = true;
            }
            else if (Vector3.Dot(remaining, firstNormal) < 0f)
            {
                // edge case hopefully we stop breaking
                break;
            }
        }

        return accumulatedDelta;
    }

    private bool FindClosestObstacleHit(
        Vector3 currentOffset,
        Vector3 dir,
        float maxDist,
        out float closestDist,
        out Vector3 closestNormal)
    {
        closestDist = float.MaxValue;
        closestNormal = Vector3.zero;
        bool foundHit = false;

        for (int i = 0; i < solidColliders.Count; i++)
        {
            BoxCollider col = solidColliders[i];
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;

            Transform colTransform = col.transform;
            Vector3 worldCenter = colTransform.TransformPoint(col.center) + currentOffset;
            Vector3 worldPos = colTransform.position + currentOffset;
            Vector3 halfExtents = GetWorldHalfExtents(col);
            Quaternion rotation = colTransform.rotation;

            int hitCount = Physics.BoxCastNonAlloc(
                worldCenter,
                halfExtents,
                dir,
                hitBuffer,
                rotation,
                maxDist + skinWidth,
                obstacleLayers,
                QueryTriggerInteraction.Ignore);

            for (int h = 0; h < hitCount; h++)
            {
                RaycastHit hit = hitBuffer[h];
                Collider hitCol = hit.collider;
                if (IsIgnoredObstacle(hitCol)) continue;

                if (hit.distance <= 0f)
                {
                    // Already overlapping or touching: use ComputePenetration to get the true separation normal
                    bool overlapping = Physics.ComputePenetration(
                        col,
                        worldPos,
                        rotation,
                        hitCol,
                        hitCol.transform.position,
                        hitCol.transform.rotation,
                        out Vector3 depenDir,
                        out float depenDist);

                    if (overlapping && depenDist > 0f)
                    {
                        // Allow pulling away from or sliding parallel to an obstacle we are touching
                        if (Vector3.Dot(dir, depenDir) >= -0.001f) continue;

                        closestDist = 0f;
                        closestNormal = depenDir;
                        return true;
                    }

                    if (hit.normal.sqrMagnitude > 0.0001f && Vector3.Dot(dir, hit.normal) < -0.001f)
                    {
                        closestDist = 0f;
                        closestNormal = hit.normal;
                        return true;
                    }

                    continue;
                }

                if (Vector3.Dot(dir, hit.normal) >= 0f) continue;

                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    closestNormal = hit.normal;
                    foundHit = true;
                }
            }
        }

        return foundHit;
    }

    private bool IsIgnoredObstacle(Collider col)
    {
        if (col == null) return true;
        if (col.transform.IsChildOf(transform)) return true;
        if (playerPos != null && col.transform.IsChildOf(playerPos)) return true;
        if (playerRb != null && col.attachedRigidbody == playerRb) return true;
        if (col.CompareTag("Treasure")) return true;
        if (col.attachedRigidbody != null && attachedItems.ContainsKey(col.attachedRigidbody)) return true;
        return false;
    }

    private static Vector3 GetWorldHalfExtents(BoxCollider col)
    {
        Vector3 lossy = col.transform.lossyScale;
        Vector3 size = col.size;
        return new Vector3(
            Mathf.Abs(size.x * lossy.x) * 0.5f,
            Mathf.Abs(size.y * lossy.y) * 0.5f,
            Mathf.Abs(size.z * lossy.z) * 0.5f);
    }

    private void PruneDetachedItems()
    {
        if (attachedItems.Count == 0) return;

        cleanupBuffer.Clear();
        foreach (var kvp in attachedItems)
        {
            if (kvp.Key == null || kvp.Value.Joint == null)
            {
                cleanupBuffer.Add(kvp.Key);
            }
        }

        for (int i = 0; i < cleanupBuffer.Count; i++)
        {
            Rigidbody detachedRb = cleanupBuffer[i];
            attachedItems.Remove(detachedRb);
            if (detachedRb != null)
            {
                spillCooldowns[detachedRb] = Time.time + recaptureCooldown;
            }
        }
    }

    private void SyncAttachedItems(Vector3 worldDelta)
    {
        if (attachedItems.Count == 0 || playerPos == null || basketPos == null) return;

        foreach (var kvp in attachedItems)
        {
            Rigidbody itemRb = kvp.Key;
            AttachedItem item = kvp.Value;
            if (itemRb == null || item.Joint == null) continue;

            itemRb.position += worldDelta;
            Vector3 slotWorldPos = basketPos.TransformPoint(item.BasketLocalSlot);
            item.Joint.connectedAnchor = playerPos.InverseTransformPoint(slotWorldPos);
            itemRb.WakeUp();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleTriggerEnter(other);
    }

    public void HandleTriggerEnter(Collider other)
    {
        if (playerRb == null || basketPos == null) return;
        if (!other.CompareTag("Treasure")) return;

        Rigidbody itemRb = other.attachedRigidbody;
        if (itemRb == null || itemRb == playerRb || itemRb.isKinematic) return;
        if (attachedItems.ContainsKey(itemRb)) return;

        if (spillCooldowns.TryGetValue(itemRb, out float readyTime))
        {
            if (Time.time < readyTime) return;
            spillCooldowns.Remove(itemRb);
        }

        Vector2 randCircle = Random.insideUnitCircle * 0.25f;
        Vector3 worldSlotOffset = new Vector3(randCircle.x, 0.1f, randCircle.y);
        Vector3 slotWorldPos = basketPos.position + worldSlotOffset;
        Vector3 basketLocalSlot = basketPos.InverseTransformPoint(slotWorldPos);

        itemRb.linearVelocity = playerRb.linearVelocity;
        itemRb.angularVelocity = Vector3.zero;
        itemRb.position = slotWorldPos;
        itemRb.transform.position = slotWorldPos;
        Physics.SyncTransforms();

        FixedJoint itemJoint = itemRb.gameObject.AddComponent<FixedJoint>();
        itemJoint.connectedBody = playerRb;
        itemJoint.autoConfigureConnectedAnchor = false;
        itemJoint.anchor = Vector3.zero;
        itemJoint.connectedAnchor = playerPos.InverseTransformPoint(slotWorldPos);
        itemJoint.breakForce = itemBreakForce;
        itemJoint.breakTorque = itemBreakTorque;
        itemJoint.enableCollision = false;

        attachedItems[itemRb] = new AttachedItem
        {
            Joint = itemJoint,
            BasketLocalSlot = basketLocalSlot
        };
    }
}
