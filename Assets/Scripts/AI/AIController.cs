using UnityEngine;

public class AIController : MonoBehaviour
{
    [Header("Dane")]
    public PlayerStats stats;
    public Vector2 tacticalPosition;

    public float chaseRadius;

    private enum State { GoToBall, Dribble, Shoot, Tackle, ReturnToPosition }
    private State state = State.ReturnToPosition;

    private Rigidbody2D rb;
    private BallController ball;
    private PlayerController pc;
    private Vector2 targetGoal;

    private float decisionTimer   = 0f;
    private float tackleCooldown  = 0f;
    private const float DECISION_INTERVAL = 0.15f;

    void Start()
    {
        rb   = GetComponent<Rigidbody2D>();
        ball = FindAnyObjectByType<BallController>();
        pc   = GetComponent<PlayerController>();
        if (stats != null) stats.ResetHP();

        bool onRightSide = transform.position.x > 0;
        targetGoal = onRightSide ? new Vector2(-9.5f, 0f) : new Vector2(9.5f, 0f);
    }

    void Update()
    {
        if (ball == null || stats == null) return;

        tackleCooldown -= Time.deltaTime;

        decisionTimer += Time.deltaTime;
        if (decisionTimer >= DECISION_INTERVAL)
        {
            decisionTimer = 0f;
            UpdateState();
        }

        ExecuteState();
    }

    void UpdateState()
    {
        if (pc.isTackling) return; // Nie zmieniaj stanu w trakcie wślizgu

        bool iHaveBall  = pc != null && pc.hasBall;
        float distToBall = Vector2.Distance(transform.position, ball.transform.position);

        if (iHaveBall)
        {
            float distToGoal = Vector2.Distance(transform.position, targetGoal);
            state = distToGoal < 4.5f ? State.Shoot : State.Dribble;
            return;
        }

        // Czy wróg z piłką jest blisko? → tackle
        PlayerController ballOwner = ball.GetOwner();
        if (ballOwner != null
            && ballOwner.isPlayerTeam != pc.isPlayerTeam
            && distToBall < 1.8f
            && tackleCooldown <= 0f)
        {
            state = State.Tackle;
            return;
        }

        state = distToBall < PursuitRadius() ? State.GoToBall : State.ReturnToPosition;
    }

    float PursuitRadius() => 2f + (stats.speed / 100f) * chaseRadius;

    void ExecuteState()
    {
        switch (state)
        {
            case State.GoToBall:
                MoveTo(ball.transform.position);
                TryPickUpBall();
                break;

            case State.Dribble:
                MoveTo(targetGoal);
                break;

            case State.Shoot:
                ShootAtGoal();
                break;

            case State.Tackle:
                PerformTackle();
                break;

            case State.ReturnToPosition:
                MoveTo(tacticalPosition);
                if (Vector2.Distance(transform.position, tacticalPosition) < 0.3f)
                    rb.linearVelocity = Vector2.zero;
                break;
        }
    }

    void MoveTo(Vector2 target)
    {
        
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Vector2 dir = (target - (Vector2)transform.position).normalized;
        rb.linearVelocity = Vector2.Lerp(
            rb.linearVelocity, dir * stats.EffectiveMoveSpeed(), Time.deltaTime * 8f);

        //obracanie przy zmianie kierunku biegu
        if (rb.linearVelocity.x > 0.1f) sr.flipX = false;
        if (rb.linearVelocity.x < 0.1f) sr.flipX = true;
    }

    void TryPickUpBall()
    {
        float dist = Vector2.Distance(transform.position, ball.transform.position);
        if (dist < stats.ControlRadius && !ball.IsOwned())
        {
            ball.SetOwner(pc);
            pc.hasBall = true;
        }
    }

    void ShootAtGoal()
    {
        if (pc == null || !pc.hasBall) return;

        Vector2 dir = (targetGoal - (Vector2)transform.position).normalized;
        float inaccuracy = (1f - stats.shooting / 100f) * 0.4f;
        dir += new Vector2(
            Random.Range(-inaccuracy, inaccuracy),
            Random.Range(-inaccuracy, inaccuracy));

        ball.Shoot(dir.normalized, stats.ShootForce);
        pc.hasBall = false;
    }

    void PerformTackle()
    {
        if (pc.isTackling) return;

        Vector2 dirToBall = (ball.transform.position - transform.position).normalized;
        pc.StartTackle(dirToBall);
        tackleCooldown = stats.tackleCooldown;
        state = State.GoToBall; // Po wślizgu wróć do gry
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, PursuitRadius());
        Gizmos.color = Color.cyan;
        if (Application.isPlaying)
            Gizmos.DrawLine(transform.position, tacticalPosition);
    }
}