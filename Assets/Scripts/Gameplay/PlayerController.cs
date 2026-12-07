using UnityEngine;

/// <summary>
/// WASD / arrow-key movement using a Rigidbody2D so walls and furniture block the player.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float acceleration = 45f; // higher = snappier, lower = floatier

    Rigidbody2D rb;
    Vector2 input;

    Vector2 Velocity
    {
        get
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }
        set
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = value;
#else
            rb.velocity = value;
#endif
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    void Update()
    {
        bool canMove = GameManager.Instance == null || GameManager.Instance.CanMove;
        input = canMove ? InputHelper.GetMove() : Vector2.zero;
        if (input.sqrMagnitude > 1f) input.Normalize(); // no faster diagonals
    }

    void FixedUpdate()
    {
        Vector2 target = input * moveSpeed;
        Velocity = Vector2.MoveTowards(Velocity, target, acceleration * Time.fixedDeltaTime);
    }

    public void Stop()
    {
        input = Vector2.zero;
        Velocity = Vector2.zero;
    }

    public void ResetTo(Vector2 position)
    {
        Stop();
        rb.position = position;
        transform.position = position;
    }
}
