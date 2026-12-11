using UnityEngine;
using UnityEngine.InputSystem;

namespace Febucci.DialogueSounds.Samples
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Player : MonoBehaviour
    {
        public enum Direction8
        {
            Right,
            UpRight,
            Up,
            UpLeft,
            Left,
            DownLeft,
            Down,
            DownRight
        }

        static readonly Vector2[] DirectionVectors =
        {
            Vector2.right,
            new(1f, 1f),
            Vector2.up,
            new(-1f, 1f),
            Vector2.left,
            new(-1f, -1f),
            Vector2.down,
            new(1f, -1f)
        };

        [SerializeField] InputActionReference moveAction;
        [SerializeField] InputActionReference interactAction;
        [SerializeField, Min(0f)] float maxWalkSpeed = 4f;
        [SerializeField, Range(0f, 1f)] float inputDeadZone = 0.125f;
        [SerializeField, Min(0f)] float acceleration = 10f;
        [SerializeField] SpriteRenderer sprite;
        [SerializeField] float scaleSpeed = 1.0f;

        Rigidbody2D body;
        InputAction activeMoveAction;
        InputAction activeInteractAction;
        Vector2 movementDirection;
        bool ownsActionEnable;
        bool ownsInteractActionEnable;
        Vector2 targetVelocity;
        Villager nearbyVillager;

        public Vector2 MoveInput { get; private set; }
        public Vector2 MovementDirection => movementDirection;
        public Direction8 FacingDirection { get; private set; } = Direction8.Down;
        public bool IsMoving => movementDirection != Vector2.zero;

        #region Initialization
        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }
        #endregion

        #region Animation
        void UpdateSprite()
        {
            if (movementDirection.magnitude == 0)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, Time.deltaTime * 20.0f);
                return;
            }

            if (sprite != null && movementDirection.x != 0.0)
                sprite.flipX = movementDirection.x < 0.0;

            transform.localScale = QuickStartAnimation.GetBreathingScale(
                transform.localScale,
                Time.time,
                scaleSpeed);
        }
        #endregion


        #region Interaction
        void ReadInteractInput(InputAction.CallbackContext context)
        {
            if (nearbyVillager != null)
                nearbyVillager.Interact();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var villager = other.GetComponentInParent<Villager>();
            if (villager == null)
                return;

            SetNearbyVillager(villager);
        }

        void OnTriggerExit2D(Collider2D other)
        {
            var villager = other.GetComponentInParent<Villager>();
            if (villager != nearbyVillager)
                return;

            SetNearbyVillager(null);
        }

        void SetNearbyVillager(Villager villager)
        {
            if (nearbyVillager == villager)
                return;

            if (nearbyVillager != null)
            {
                nearbyVillager.SetPlayerNearby(false);
                nearbyVillager.Stop();
            }

            nearbyVillager = villager;

            if (nearbyVillager != null)
                nearbyVillager.SetPlayerNearby(true);
        }
        #endregion


        private void Update()
        {
            UpdateSprite();
        }


        #region Movement
        void Move()
        {
            targetVelocity = Vector2.Lerp(targetVelocity, movementDirection * maxWalkSpeed, (acceleration * Time.fixedDeltaTime));
            body.MovePosition(body.position + targetVelocity);
        }


        void FixedUpdate()
        {
            Move();
        }
        #endregion

        #region Input
        void OnEnable()
        {
            activeMoveAction = moveAction != null ? moveAction.action : null;
            if (activeMoveAction != null)
            {
                activeMoveAction.performed += ReadMoveInput;
                activeMoveAction.canceled += ReadMoveInput;

                ownsActionEnable = !activeMoveAction.enabled;
                if (ownsActionEnable)
                    activeMoveAction.Enable();

                SetMoveInput(activeMoveAction.ReadValue<Vector2>());
            }

            activeInteractAction = interactAction != null ? interactAction.action : null;
            if (activeInteractAction != null)
            {
                activeInteractAction.performed += ReadInteractInput;

                ownsInteractActionEnable = !activeInteractAction.enabled;
                if (ownsInteractActionEnable)
                    activeInteractAction.Enable();
            }
        }

        void OnDisable()
        {
            SetNearbyVillager(null);

            if (activeMoveAction != null)
            {
                activeMoveAction.performed -= ReadMoveInput;
                activeMoveAction.canceled -= ReadMoveInput;

                if (ownsActionEnable)
                    activeMoveAction.Disable();
            }

            if (activeInteractAction != null)
            {
                activeInteractAction.performed -= ReadInteractInput;

                if (ownsInteractActionEnable)
                    activeInteractAction.Disable();
            }

            activeMoveAction = null;
            activeInteractAction = null;
            ownsActionEnable = false;
            ownsInteractActionEnable = false;
            SetMoveInput(Vector2.zero);
        }
        void ReadMoveInput(InputAction.CallbackContext context)
        {
            SetMoveInput(context.ReadValue<Vector2>());
        }

        void SetMoveInput(Vector2 value)
        {
            MoveInput = value;

            if (value.sqrMagnitude <= inputDeadZone * inputDeadZone)
            {
                movementDirection = Vector2.zero;
                return;
            }

            var sector = Mathf.RoundToInt(Mathf.Atan2(value.y, value.x) * Mathf.Rad2Deg / 45f);
            sector = (sector + DirectionVectors.Length) % DirectionVectors.Length;

            FacingDirection = (Direction8)sector;
            movementDirection = DirectionVectors[sector].normalized;
        }
        #endregion
    }
}
