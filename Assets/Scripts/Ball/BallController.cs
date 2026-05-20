using UnityEngine;

public class BallController : MonoBehaviour
{
    [Header("Ograniczenie prędkości")]
    public float maxSpeed = 18f;

    private Rigidbody2D rb;
    private PlayerController owner;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (rb.linearVelocity.magnitude > maxSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
    }

    public bool IsOwned()                    => owner != null;
    public PlayerController GetOwner()       => owner;

    public void SetOwner(PlayerController newOwner)
    {
        if (owner != null && owner != newOwner)
            owner.LoseBall();
        owner = newOwner;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }

    public void ReleaseOwner()
    {
        if (owner != null) owner.LoseBall();
        owner = null;
    }

    public void Shoot(Vector2 direction, float force)
    {
        owner = null;
        rb.AddForce(direction * force, ForceMode2D.Impulse);
    }

    public void ResetBall()
    {
        owner = null;
        rb.linearVelocity  = Vector2.zero;
        rb.angularVelocity = 0f;
        transform.position = Vector2.zero;
    }
}