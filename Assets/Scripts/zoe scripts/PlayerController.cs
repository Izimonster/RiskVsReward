using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public GameManager gameManager;
    public float moveSpeed = 5f;

    private Rigidbody rb;
    private Vector2 moveInput;
    private Vector3 movement;

    private Vector3 startingPos;

    private Quaternion targetRot;
    public float rotationEasingSpeed = 0.2f;
    private float currentEasingDistance;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        startingPos = transform.position;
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
            horizontal = -1f;

        if (Keyboard.current.dKey.isPressed)
            horizontal = 1f;

        if (Keyboard.current.sKey.isPressed)
            vertical = -1f;

        if (Keyboard.current.wKey.isPressed)
            vertical = 1f;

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

        transform.rotation = targetRot;
    }

    void FixedUpdate()
    {
        movement = new Vector3(moveInput.x, 0f, moveInput.y);

        movement = movement.normalized;


        rb.MovePosition(
            rb.position +
            movement * moveSpeed * Time.fixedDeltaTime
        );
    }


    public void Ouchie()
    {
        FindFirstObjectByType<GameManager>().LoseAttempt();
        transform.position = startingPos;
    }
}
