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
    public GameUIController gameUI;

    public float flingForce = 4f;

    [Header("Movement & Sweep")]
    [SerializeField] private float maxOffsetFromPlayer = 2f;
    [SerializeField] private float offsetFromGround = 1f;
    [SerializeField] private float offsetFromGroundHeldDown = 0f;
    [SerializeField] private float basketMoveSpeed = 15f;
    [SerializeField] private float skinWidth = 0.02f;
    [SerializeField] private int maxSlideIterations = 3;
    [SerializeField] private LayerMask obstacleLayers = ~0;
    [SerializeField] private bool showSweepGizmo = true;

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
    private readonly List<Collider> triggerColliders = new();
    private readonly RaycastHit[] hitBuffer = new RaycastHit[32];
    private readonly RaycastHit[] backoffHitBuffer = new RaycastHit[16];
    private readonly Collider[] overlapBuffer = new Collider[32];

    private Rigidbody playerRb;

    private Vector3 solidLocalCenter = new Vector3(0f, 0.45f, -0.05f);
    private float solidLocalRadius = 1.0f;
    private float solidLocalHalfHeight = 0.4f;

    private static readonly float[] PrismAngles = { 0f, 45f, 90f, 135f };
    private const float Cos225 = 0.9238795f;
    private const float Sin225 = 0.3826834f;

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

        if (gameUI == null)
        {
            gameUI = FindFirstObjectByType<GameUIController>();
        }

        CacheCollidersAndRelays();
        SyncBasketUI();

        relativeToPlayerPos = Vector3.up * offsetFromGround;
        if (playerPos != null)
        {
            transform.localPosition = playerPos.InverseTransformDirection(relativeToPlayerPos);
            Physics.SyncTransforms();
        }
    }

    private void CacheCollidersAndRelays()
    {
        triggerColliders.Clear();

        bool hasBounds = false;
        Vector3 minLocal = Vector3.zero;
        Vector3 maxLocal = Vector3.zero;

        Collider[] allColliders = GetComponentsInChildren<Collider>(true);
        foreach (Collider col in allColliders)
        {
            if (col.isTrigger)
            {
                triggerColliders.Add(col);
                continue;
            }

            if (!col.enabled || !col.gameObject.activeInHierarchy) continue;

            Bounds wb = col.bounds;
            Vector3 c = wb.center;
            Vector3 e = wb.extents;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 cornerWorld = new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z);
                        Vector3 cornerLocal = transform.InverseTransformPoint(cornerWorld);
                        if (!hasBounds)
                        {
                            minLocal = cornerLocal;
                            maxLocal = cornerLocal;
                            hasBounds = true;
                        }
                        else
                        {
                            minLocal = Vector3.Min(minLocal, cornerLocal);
                            maxLocal = Vector3.Max(maxLocal, cornerLocal);
                        }
                    }
                }
            }
        }

        if (hasBounds)
        {
            minLocal.y = Mathf.Max(minLocal.y, 0.0f);
            solidLocalCenter = (minLocal + maxLocal) * 0.5f;
            Vector3 localSize = maxLocal - minLocal;
            solidLocalRadius = Mathf.Max(localSize.x, localSize.z) * 0.5f;
            solidLocalHalfHeight = Mathf.Max(localSize.y * 0.5f, 0.15f);
        }

        if (playerRb != null && playerRb.gameObject != gameObject)
        {
            BasketTriggerRelay relay = playerRb.GetComponent<BasketTriggerRelay>();
            if (relay == null)
            {
                relay = playerRb.gameObject.AddComponent<BasketTriggerRelay>();
            }
            relay.basket = this;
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

        if (!IsOverlappingAnyObstacle(Vector3.zero) && IsOverlappingAnyObstacle(allowedDelta))
        {
            return;
        }

        transform.localPosition = playerPos.InverseTransformPoint(candidateWorldPos);
        Physics.SyncTransforms();
        SyncAttachedItems(allowedDelta);
    }

    private int GetEffectiveObstacleMask()
    {
        int rawMask = obstacleLayers.value == 0 ? ~0 : obstacleLayers.value;
        return rawMask & ~(1 << gameObject.layer);
    }

    private void GetWorldPrismParams(Vector3 worldOffset, out Vector3 worldCenter, out Vector3 slabHalfExtents)
    {
        worldCenter = transform.TransformPoint(solidLocalCenter) + worldOffset;
        Vector3 lossy = transform.lossyScale;
        float horizScale = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Abs(lossy.z));
        float worldRadius = solidLocalRadius * horizScale;
        float worldHalfHeight = solidLocalHalfHeight * Mathf.Abs(lossy.y);
        slabHalfExtents = new Vector3(worldRadius * Cos225, worldHalfHeight, worldRadius * Sin225);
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

        int mask = GetEffectiveObstacleMask();
        GetWorldPrismParams(currentOffset, out Vector3 worldCenter, out Vector3 halfExtents);

        for (int s = 0; s < PrismAngles.Length; s++)
        {
            Quaternion rot = Quaternion.Euler(0f, transform.eulerAngles.y + PrismAngles[s], 0f);

            int hitCount = Physics.BoxCastNonAlloc(
                worldCenter,
                halfExtents,
                dir,
                hitBuffer,
                rot,
                maxDist + skinWidth,
                mask,
                QueryTriggerInteraction.Ignore);

            for (int h = 0; h < hitCount; h++)
            {
                RaycastHit hit = hitBuffer[h];
                Collider hitCol = hit.collider;
                if (IsIgnoredObstacle(hitCol)) continue;

                if (hit.distance <= 0f)
                {
                    Vector3 testPos = worldCenter + dir * Mathf.Min(0.05f, maxDist);
                    if (!BoxOverlapsSpecificCollider(testPos, halfExtents, rot, mask, hitCol))
                    {
                        continue;
                    }

                    // Moving into or along an already-touched obstacle: recover its true outward surface normal
                    Vector3 normal = EstimateContactNormal(worldCenter, halfExtents, rot, dir, mask, hitCol);
                    if (Vector3.Dot(dir, normal) >= -0.001f) continue;

                    closestDist = 0f;
                    closestNormal = normal;
                    return true;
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

    private Vector3 EstimateContactNormal(
        Vector3 worldCenter,
        Vector3 halfExtents,
        Quaternion rot,
        Vector3 dir,
        int mask,
        Collider targetCol)
    {
        const float backoff = 0.25f;
        int count = Physics.BoxCastNonAlloc(
            worldCenter - dir * backoff,
            halfExtents,
            dir,
            backoffHitBuffer,
            rot,
            backoff + skinWidth,
            mask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            if (backoffHitBuffer[i].collider == targetCol && backoffHitBuffer[i].distance > 0f && backoffHitBuffer[i].normal.sqrMagnitude > 0.0001f)
            {
                return backoffHitBuffer[i].normal;
            }
        }

        // Fallback: vector pointing away from obstacle's closest point on bounds
        Vector3 away = worldCenter - targetCol.ClosestPointOnBounds(worldCenter);
        away.y = 0f;
        if (away.sqrMagnitude > 0.0001f)
        {
            return away.normalized;
        }

        return -dir;
    }

    private bool BoxOverlapsSpecificCollider(
        Vector3 center,
        Vector3 halfExtents,
        Quaternion rot,
        int mask,
        Collider targetCol)
    {
        int count = Physics.OverlapBoxNonAlloc(center, halfExtents, overlapBuffer, rot, mask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (overlapBuffer[i] == targetCol) return true;
        }
        return false;
    }

    private bool IsOverlappingAnyObstacle(Vector3 worldOffset)
    {
        int mask = GetEffectiveObstacleMask();
        GetWorldPrismParams(worldOffset, out Vector3 worldCenter, out Vector3 halfExtents);
        // Slightly inset so resting flush against skinWidth doesn't falsely reject valid slides
        Vector3 insetExtents = Vector3.Max(halfExtents - Vector3.one * (skinWidth * 0.5f), Vector3.one * 0.01f);

        for (int s = 0; s < PrismAngles.Length; s++)
        {
            Quaternion rot = Quaternion.Euler(0f, transform.eulerAngles.y + PrismAngles[s], 0f);
            int count = Physics.OverlapBoxNonAlloc(worldCenter, insetExtents, overlapBuffer, rot, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!IsIgnoredObstacle(overlapBuffer[i])) return true;
            }
        }

        return false;
    }

    private bool IsIgnoredObstacle(Collider col)
    {
        if (col == null) return true;
        if (col.transform.IsChildOf(transform)) return true;
        if (playerPos != null && col.transform.IsChildOf(playerPos)) return true;
        if (playerRb != null && col.attachedRigidbody == playerRb) return true;
        if (col.CompareTag("Treasure")) return true;
        if (col.attachedRigidbody != null && attachedItems.ContainsKey(col.attachedRigidbody)) return true;
        // Respect Unity 6 per-collider Exclude Layers (e.g. MOTHER excluding Layer 6 Basket)
        if ((col.excludeLayers.value & (1 << gameObject.layer)) != 0) return true;
        return false;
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

        if (cleanupBuffer.Count > 0)
        {
            SyncBasketUI();
        }
    }

    private void SyncBasketUI()
    {
        if (gameUI == null)
        {
            gameUI = FindFirstObjectByType<GameUIController>();
        }
        if (gameUI != null)
        {
            int count = attachedItems.Count;
            if (gameUI.collectible1 != null) gameUI.collectible1.enabled = count >= 1;
            if (gameUI.collectible2 != null) gameUI.collectible2.enabled = count >= 2;
            if (gameUI.collectible3 != null) gameUI.collectible3.enabled = count >= 3;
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
        if (!IsOverlappingBasketTrigger(other)) return;

        FindFirstObjectByType<GameUIController>().UpdateCollectible(true);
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
        SyncBasketUI();
    }

    private bool IsOverlappingBasketTrigger(Collider other)
    {
        if (triggerColliders.Count == 0) return true;

        Bounds otherBounds = other.bounds;
        for (int i = 0; i < triggerColliders.Count; i++)
        {
            Collider triggerCol = triggerColliders[i];
            if (triggerCol == null || !triggerCol.enabled || !triggerCol.gameObject.activeInHierarchy) continue;
            if (triggerCol.bounds.Intersects(otherBounds)) return true;
        }
        return false;
    }
}
