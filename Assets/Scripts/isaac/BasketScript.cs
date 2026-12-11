using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class BasketScript : MonoBehaviour
{
    public Transform playerPos;
    public Transform basketPos;
    public GameUIController gameUI;

    [Header("Movement & Collision")]
    [SerializeField] private float maxOffsetFromPlayer = 2f;
    [SerializeField] private float offsetFromGround = 0.5f;
    [SerializeField] private float basketMoveSpeed = 15f;
    [SerializeField] private float skinWidth = 0.02f;
    [SerializeField] private int maxSlideIterations = 3;
    [SerializeField] private LayerMask obstacleLayers = ~0;

    [Header("Items")]
    [SerializeField] private float recaptureCooldown = 0.75f;

    private InputSystem_Actions playerInput;
    private Camera mainCam;
    private Rigidbody playerRb;
    private Rigidbody basketRb;
    private Vector3 relativeToPlayerPos;

    private readonly List<Rigidbody> attachedItems = new();
    private readonly Dictionary<Rigidbody, float> spillCooldowns = new();
    private readonly List<Collider> triggerColliders = new();
    private readonly RaycastHit[] hitBuffer = new RaycastHit[32];
    private readonly RaycastHit[] backoffBuffer = new RaycastHit[16];
    private readonly Collider[] overlapBuffer = new Collider[32];

    // Solid octagonal prism bounds (4 crossed boxes at 0/45/90/135 deg)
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
            var controller = FindFirstObjectByType<PlayerController>();
            if (controller != null) playerPos = controller.transform;
        }
        
        playerRb = playerPos != null ? playerPos.GetComponent<Rigidbody>() : GetComponentInParent<Rigidbody>();
        basketRb = GetComponent<Rigidbody>();

        if (playerPos != null && !transform.IsChildOf(playerPos))
            transform.SetParent(playerPos, true);

        if (gameUI == null)
            gameUI = FindFirstObjectByType<GameUIController>();

        CacheCollidersAndRelays();
        SyncBasketUI();

        relativeToPlayerPos = Vector3.up * offsetFromGround;
        if (playerPos != null)
        {
            transform.localPosition = playerPos.InverseTransformDirection(relativeToPlayerPos);
            Physics.SyncTransforms();
        }
    }

    private void OnEnable() => playerInput.Player.Enable();
    private void OnDisable() => playerInput.Player.Disable();

    private void Update()
    {
        if (playerPos == null) return;

        if (playerInput.Player.Attack.IsPressed())
        {
            UpdateRelativeOffset();
        }
        else
        {
            Vector3 actualOffset = transform.position - playerPos.position;
            relativeToPlayerPos = new Vector3(actualOffset.x, offsetFromGround, actualOffset.z);
        }
    }

    private void UpdateRelativeOffset()
    {
        if (Mouse.current == null || mainCam == null) return;

        Ray ray = mainCam.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane ground = new Plane(Vector3.up, playerPos.position);
        if (!ground.Raycast(ray, out float enter)) return;

        Vector3 flatDelta = ray.GetPoint(enter) - playerPos.position;
        flatDelta.y = 0f;
        relativeToPlayerPos = Vector3.ClampMagnitude(flatDelta, maxOffsetFromPlayer) + Vector3.up * offsetFromGround;
    }

    private void FixedUpdate()
    {
        if (playerPos == null) return;

        PruneDetachedItems();

        Vector3 currentPos = transform.position;
        Vector3 desiredDelta = Vector3.ClampMagnitude(
            (playerPos.position + relativeToPlayerPos) - currentPos,
            basketMoveSpeed * Time.fixedDeltaTime);

        Vector3 allowedDelta = SweepAndSlide(desiredDelta);
        Vector3 candidatePos = currentPos + allowedDelta;

        Vector3 horiz = candidatePos - playerPos.position;
        horiz.y = 0f;
        if (horiz.magnitude > maxOffsetFromPlayer)
        {
            Vector3 clampedTarget = playerPos.position + horiz.normalized * maxOffsetFromPlayer;
            clampedTarget.y = candidatePos.y;
            allowedDelta = SweepAndSlide(clampedTarget - currentPos);
            candidatePos = currentPos + allowedDelta;
        }

        if (allowedDelta.sqrMagnitude <= 1e-8f) return;
        if (!IsOverlappingAnyObstacle(Vector3.zero) && IsOverlappingAnyObstacle(allowedDelta)) return;

        //transform.localPosition = playerPos.InverseTransformPoint(candidatePos);
        basketRb.MovePosition(candidatePos);
        Physics.SyncTransforms();
    }

    private void CacheCollidersAndRelays()
    {
        triggerColliders.Clear();
        bool hasBounds = false;
        Vector3 minLocal = Vector3.zero, maxLocal = Vector3.zero;

        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            if (col.isTrigger)
            {
                triggerColliders.Add(col);
                continue;
            }
            if (!col.enabled || !col.gameObject.activeInHierarchy) continue;

            Bounds wb = col.bounds;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 localCorner = transform.InverseTransformPoint(
                    wb.center + new Vector3(sx * wb.extents.x, sy * wb.extents.y, sz * wb.extents.z));
                minLocal = hasBounds ? Vector3.Min(minLocal, localCorner) : localCorner;
                maxLocal = hasBounds ? Vector3.Max(maxLocal, localCorner) : localCorner;
                hasBounds = true;
            }
        }

        if (hasBounds)
        {
            minLocal.y = Mathf.Max(minLocal.y, 0f);
            solidLocalCenter = (minLocal + maxLocal) * 0.5f;
            Vector3 size = maxLocal - minLocal;
            solidLocalRadius = Mathf.Max(size.x, size.z) * 0.5f;
            solidLocalHalfHeight = Mathf.Max(size.y * 0.5f, 0.15f);
        }

        if (playerRb != null && playerRb.gameObject != gameObject)
        {
            var relay = playerRb.GetComponent<BasketTriggerRelay>() ?? playerRb.gameObject.AddComponent<BasketTriggerRelay>();
            relay.basket = this;
        }
    }

    private int GetEffectiveObstacleMask()
    {
        int raw = obstacleLayers.value == 0 ? ~0 : obstacleLayers.value;
        return raw & ~(1 << gameObject.layer);
    }

    private void GetWorldPrismParams(Vector3 worldOffset, out Vector3 worldCenter, out Vector3 halfExtents)
    {
        worldCenter = transform.TransformPoint(solidLocalCenter) + worldOffset;
        Vector3 s = transform.lossyScale;
        float r = solidLocalRadius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
        halfExtents = new Vector3(r * Cos225, solidLocalHalfHeight * Mathf.Abs(s.y), r * Sin225);
    }

    private Vector3 SweepAndSlide(Vector3 desiredDelta)
    {
        Vector3 total = Vector3.zero;
        Vector3 remaining = desiredDelta;
        bool lockHorizontal = Mathf.Abs(desiredDelta.y) < 0.001f;
        bool hasFirstNormal = false;
        Vector3 firstNormal = Vector3.zero;

        for (int iter = 0; iter < Mathf.Max(1, maxSlideIterations); iter++)
        {
            float dist = remaining.magnitude;
            if (dist <= 0.0001f) break;

            Vector3 dir = remaining / dist;
            if (!FindClosestObstacleHit(total, dir, dist, out float hitDist, out Vector3 hitNormal))
            {
                total += remaining;
                break;
            }

            float travel = Mathf.Max(0f, hitDist - skinWidth);
            total += dir * travel;
            remaining -= dir * travel;

            if (lockHorizontal)
            {
                Vector3 flat = new Vector3(hitNormal.x, 0f, hitNormal.z);
                if (flat.sqrMagnitude > 0.0001f) hitNormal = flat.normalized;
            }

            remaining = Vector3.ProjectOnPlane(remaining, hitNormal);
            if (lockHorizontal) remaining.y = 0f;

            if (!hasFirstNormal) { firstNormal = hitNormal; hasFirstNormal = true; }
            else if (Vector3.Dot(remaining, firstNormal) < 0f) break;
        }

        return total;
    }

    private bool FindClosestObstacleHit(Vector3 offset, Vector3 dir, float maxDist, out float closestDist, out Vector3 closestNormal)
    {
        closestDist = float.MaxValue;
        closestNormal = Vector3.zero;
        bool found = false;

        int mask = GetEffectiveObstacleMask();
        GetWorldPrismParams(offset, out Vector3 center, out Vector3 halfExtents);

        for (int s = 0; s < PrismAngles.Length; s++)
        {
            Quaternion rot = Quaternion.Euler(0f, transform.eulerAngles.y + PrismAngles[s], 0f);
            int hitCount = Physics.BoxCastNonAlloc(center, halfExtents, dir, hitBuffer, rot, maxDist + skinWidth, mask, QueryTriggerInteraction.Ignore);

            for (int h = 0; h < hitCount; h++)
            {
                RaycastHit hit = hitBuffer[h];
                if (IsIgnoredObstacle(hit.collider)) continue;

                if (hit.distance <= 0f)
                {
                    Vector3 testPos = center + dir * Mathf.Min(0.05f, maxDist);
                    if (!BoxOverlapsCollider(testPos, halfExtents, rot, mask, hit.collider)) continue;

                    Vector3 normal = EstimateContactNormal(center, halfExtents, rot, dir, mask, hit.collider);
                    if (Vector3.Dot(dir, normal) >= -0.001f) continue;

                    closestDist = 0f;
                    closestNormal = normal;
                    return true;
                }

                if (Vector3.Dot(dir, hit.normal) < 0f && hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    closestNormal = hit.normal;
                    found = true;
                }
            }
        }

        return found;
    }

    private Vector3 EstimateContactNormal(Vector3 center, Vector3 halfExtents, Quaternion rot, Vector3 dir, int mask, Collider target)
    {
        const float backoff = 0.25f;
        int count = Physics.BoxCastNonAlloc(center - dir * backoff, halfExtents, dir, backoffBuffer, rot, backoff + skinWidth, mask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (backoffBuffer[i].collider == target && backoffBuffer[i].distance > 0f && backoffBuffer[i].normal.sqrMagnitude > 0.0001f)
                return backoffBuffer[i].normal;
        }

        Vector3 away = center - target.ClosestPointOnBounds(center);
        away.y = 0f;
        return away.sqrMagnitude > 0.0001f ? away.normalized : -dir;
    }

    private bool BoxOverlapsCollider(Vector3 center, Vector3 halfExtents, Quaternion rot, int mask, Collider target)
    {
        int count = Physics.OverlapBoxNonAlloc(center, halfExtents, overlapBuffer, rot, mask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (overlapBuffer[i] == target) return true;
        return false;
    }

    private bool IsOverlappingAnyObstacle(Vector3 offset)
    {
        int mask = GetEffectiveObstacleMask();
        GetWorldPrismParams(offset, out Vector3 center, out Vector3 halfExtents);
        Vector3 inset = Vector3.Max(halfExtents - Vector3.one * (skinWidth * 0.5f), Vector3.one * 0.01f);

        for (int s = 0; s < PrismAngles.Length; s++)
        {
            Quaternion rot = Quaternion.Euler(0f, transform.eulerAngles.y + PrismAngles[s], 0f);
            int count = Physics.OverlapBoxNonAlloc(center, inset, overlapBuffer, rot, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!IsIgnoredObstacle(overlapBuffer[i])) return true;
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
        if (col.attachedRigidbody != null && attachedItems.Contains(col.attachedRigidbody)) return true;
        if ((col.excludeLayers.value & (1 << gameObject.layer)) != 0) return true;
        return false;
    }

    private void PruneDetachedItems()
    {
        bool changed = false;
        for (int i = attachedItems.Count - 1; i >= 0; i--)
        {
            Rigidbody itemRb = attachedItems[i];
            if (itemRb == null || !itemRb.transform.IsChildOf(basketPos))
            {
                attachedItems.RemoveAt(i);
                changed = true;
                if (itemRb != null) spillCooldowns[itemRb] = Time.time + recaptureCooldown;
            }
        }
        if (changed) SyncBasketUI();
    }

    private void SyncBasketUI()
    {
        if (gameUI == null) gameUI = FindFirstObjectByType<GameUIController>();
        if (gameUI == null) return;

        int count = attachedItems.Count;
        if (gameUI.collectible1 != null) gameUI.collectible1.enabled = count >= 1;
        if (gameUI.collectible2 != null) gameUI.collectible2.enabled = count >= 2;
        if (gameUI.collectible3 != null) gameUI.collectible3.enabled = count >= 3;
    }

    private void OnTriggerEnter(Collider other) => HandleTriggerEnter(other);

    public void HandleTriggerEnter(Collider other)
    {

        // this is for collection!!! COLLECTIOn of the collectables

        if (playerRb == null || basketPos == null)
        {
            Debug.Log("Stuff is assigned incorrectly");
            return;
        }
        if (!other.CompareTag("Treasure") || !IsOverlappingBasketTrigger(other))
        {
            Debug.Log("Other thing does not matter");
            return;
        }

        Rigidbody itemRb = other.attachedRigidbody;
        if (itemRb == null || itemRb == playerRb || attachedItems.Contains(itemRb))
        {
            Debug.Log("Item lacks a rigidbody or is already contained");
            return;
        }

        if (spillCooldowns.TryGetValue(itemRb, out float readyTime))
        {
            if (Time.time < readyTime) return;
            spillCooldowns.Remove(itemRb);
        }

        Vector2 randCircle = Random.insideUnitCircle * 0.25f;
        itemRb.linearVelocity = Vector3.zero;
        itemRb.angularVelocity = Vector3.zero;
        itemRb.transform.SetParent(transform, true);
        itemRb.transform.position = basketPos.position + new Vector3(randCircle.x, 0.1f, randCircle.y);
        Physics.SyncTransforms();

        attachedItems.Add(itemRb);
        SyncBasketUI();
    }

    private bool IsOverlappingBasketTrigger(Collider other)
    {
        if (triggerColliders.Count == 0) return true;
        Bounds otherBounds = other.bounds;
        for (int i = 0; i < triggerColliders.Count; i++)
        {
            Collider triggerCol = triggerColliders[i];
            if (triggerCol != null && triggerCol.enabled && triggerCol.gameObject.activeInHierarchy && triggerCol.bounds.Intersects(otherBounds))
                return true;
        }
        return false;
    }
}
