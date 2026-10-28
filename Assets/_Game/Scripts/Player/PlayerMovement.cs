using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4.5f;

    private Rigidbody2D rb;
    private PlayerRoomTracker roomTracker;
    private Vector2 moveInput;
    private bool isMovementLocked = false;

    public bool IsMovementLocked => isMovementLocked;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        roomTracker = GetComponent<PlayerRoomTracker>();
    }

    public void SetMovementLocked(bool locked)
    {
        isMovementLocked = locked;
        if (locked && rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            moveInput = Vector2.zero;
        }
    }

    private void Update()
    {
        if (isMovementLocked)
        {
            moveInput = Vector2.zero;
            return;
        }

        if (Keyboard.current == null)
            return;

        Vector2 input = Vector2.zero;

        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            input.y += 1;

        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            input.y -= 1;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            input.x -= 1;

        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            input.x += 1;

        moveInput = input.normalized;
    }

    private void FixedUpdate()
    {
        if (isMovementLocked)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 velocity = moveInput * moveSpeed;

        // If player is out of Speed points, prevent crossing outside current room bounds.
        // Free movement within current room is always permitted.
        if (roomTracker != null && roomTracker.SpeedPoints <= 0)
        {
            Vector2 nextX = rb.position + new Vector2(velocity.x * Time.fixedDeltaTime, 0f);
            Vector2 nextY = rb.position + new Vector2(0f, velocity.y * Time.fixedDeltaTime);

            if (!roomTracker.CanMoveTo(nextX))
                velocity.x = 0f;

            if (!roomTracker.CanMoveTo(nextY))
                velocity.y = 0f;
        }

        rb.linearVelocity = velocity;
    }
}