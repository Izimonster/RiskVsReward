using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class BasketScript : MonoBehaviour
{
    public Transform playerPos;
    public Transform basketPos;
    public Transform collectableVisualParent;
    public GameObject collectableUIImage;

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
    private void OnDestroy() => playerInput?.Dispose();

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

        if (basketRb != null)
            basketRb.MovePosition(candidatePos);
        else
            transform.position = candidatePos;
    }

    private Vector3 SweepAndSlide(Vector3 desiredDelta)
    {
        if (basketRb == null) return desiredDelta;

        Vector3 total = Vector3.zero;
        Vector3 remaining = desiredDelta;
        int mask = (obstacleLayers.value == 0 ? ~0 : obstacleLayers.value) & ~(1 << gameObject.layer);

        for (int iter = 0; iter < Mathf.Max(1, maxSlideIterations); iter++)
        {
            float dist = remaining.magnitude;
            if (dist <= 0.0001f) break;

            Vector3 dir = remaining / dist;
            if (!FindClosestObstacleHit(dir, dist + skinWidth, mask, out float hitDist, out Vector3 hitNormal))
            {
                total += remaining;
                break;
            }

            float travel = Mathf.Max(0f, hitDist - skinWidth);
            total += dir * travel;
            remaining -= dir * travel;

            hitNormal.y = 0f;
            if (hitNormal.sqrMagnitude > 0.0001f)
                remaining = Vector3.ProjectOnPlane(remaining, hitNormal.normalized);
            else
                break;
        }

        return total;
    }

    private bool FindClosestObstacleHit(Vector3 dir, float maxDist, int mask, out float closestDist, out Vector3 closestNormal)
    {
        closestDist = float.MaxValue;
        closestNormal = Vector3.zero;
        bool found = false;

        foreach (RaycastHit hit in basketRb.SweepTestAll(dir, maxDist, QueryTriggerInteraction.Ignore))
        {
            if (IsIgnoredObstacle(hit.collider, mask)) continue;
            if (Vector3.Dot(dir, hit.normal) >= 0f) continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                closestNormal = hit.normal;
                found = true;
            }
        }

        return found;
    }

    private bool IsIgnoredObstacle(Collider col, int mask)
    {
        if (col == null) return true;
        if ((mask & (1 << col.gameObject.layer)) == 0) return true;
        if (col.transform.IsChildOf(transform)) return true;
        if (playerPos != null && col.transform.IsChildOf(playerPos)) return true;
        if (playerRb != null && col.attachedRigidbody == playerRb) return true;
        if (col.CompareTag("Treasure")) return true;
        if (col.attachedRigidbody != null && attachedItems.Contains(col.attachedRigidbody)) return true;
        return false;
    }

    private void PruneDetachedItems()
    {
        bool changed = false;
        for (int i = attachedItems.Count - 1; i >= 0; i--)
        {
            Rigidbody itemRb = attachedItems[i];
            if (itemRb == null || !itemRb.transform.IsChildOf(transform))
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
        if (collectableVisualParent == null || collectableUIImage == null) return;

        foreach (Transform child in collectableVisualParent)
            Destroy(child.gameObject);

        for (int i = 0; i < attachedItems.Count; i++)
            Instantiate(collectableUIImage, collectableVisualParent);
    }

    private void OnTriggerEnter(Collider other) => HandleTriggerEnter(other);
    private void OnTriggerStay(Collider other) => HandleTriggerEnter(other);

    public void HandleTriggerEnter(Collider other)
    {
        if (basketPos == null || !other.CompareTag("Treasure")) return;

        Rigidbody itemRb = other.attachedRigidbody;
        if (itemRb == null || itemRb == playerRb || attachedItems.Contains(itemRb)) return;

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

        attachedItems.Add(itemRb);
        SyncBasketUI();
    }
}
