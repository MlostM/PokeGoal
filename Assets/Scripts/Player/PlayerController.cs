//using System.Numerics;
//using System.Threading.Tasks.Dataflow;
//using System.Diagnostics;

using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Dane piłkarza")]
    public PlayerStats stats;

    [Header("Stan")]
    public bool hasBall       = false;
    public bool isPlayerTeam  = true;
    public bool isTackling    = false;

    [Header("Pozycja offensywna")]
    public Vector2 attackPosition;

    [Header("Pozycja deffensywna")]
    public Vector2 deffensePosition;

    public static PlayerController activePlayer;

    private float pickupCooldown = 0f;

    //pomocnicza lista pilkarzy gracza
    private System.Collections.Generic.List<PlayerController> team = new System.Collections.Generic.List<PlayerController>();

    private Rigidbody2D rb;
    private BallController ball;
    private Transform ballTransform;
    private static bool tabHandledThisFrame = false;

    // Cooldown wślizgu
    private float tackleCooldownTimer = 0f;

    // Kierunek ruchu (używany przez wślizg)
    private Vector2 moveDirection = Vector2.right;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        ball = FindAnyObjectByType<BallController>();
        if (ball != null) ballTransform = ball.transform;
        if (stats != null) stats.ResetHP();
        if (activePlayer == null && isPlayerTeam) activePlayer = this;
        
    }

    void Update()
    {
        if (!isPlayerTeam) return;
        if (activePlayer != this)
        {
            HandleTeammateMovement();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Tab) && !tabHandledThisFrame)
        {
            tabHandledThisFrame = true;
            foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                if (p.isPlayerTeam) 
                {
                    team.Add(p);
                    Debug.LogError($"{p.name}");
                }
            SwitchToNextPlayer();
        } 
        

        tackleCooldownTimer -= Time.deltaTime;

        if (!isTackling)
        {
            HandleMovement();
            HandleBallControl();
            HandleShoot();
            HandleTackle();
        }
        // Gdy isTackling – ruch obsługuje TackleController
    }

    void LateUpdate()
    {
        tabHandledThisFrame = false;
    }

    void HandleTeammateMovement()
    {
        if (ball == null) return;
        //podazaj w kierunku pilki ale zatrymaj sie w poblizu pozycji docelowej
        Vector2 ballPos = ballTransform.position;
        Vector2 torwardBall = Vector2.Lerp(attackPosition, ballPos, 0.4f);
        Vector2 dir = (torwardBall - (Vector2)transform.position).normalized;

                    //Debug.LogError($"teammate ma pilke");
        if (Vector2.Distance(transform.position, torwardBall) > 0.8f)
            rb.linearVelocity = dir * stats.MoveSpeed * 0.75f;
        else
            rb.linearVelocity = Vector2.zero;
        
    }


    void SwitchToNextPlayer()
    {
        //znajdz wszystkich pilkarzy gracza i przelacz na nast
        /*PlayerController[] team = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        System.Array.Sort(team, (a, b) => a.name.CompareTo(b.name));
        for (int i = 0; i < team.Length; i++)
        {
            if (team[i].isPlayerTeam && team[i] == activePlayer)
            {
                int next = (i + 1) % team.Length;
                while (!team[next].isPlayerTeam) next = (next + 1) % team.Length;
                activePlayer = team[next];
                return;
            }
        }*/

        
        

        if (team.Count == 0) return;

        int currentIndex = team.IndexOf(activePlayer);
        int nextIndex = (currentIndex + 1) % team.Count;
        activePlayer = team[nextIndex];
        Debug.LogError($"aa{team[currentIndex].name}");
        Debug.LogError($"bb{team[nextIndex].name}");
    }

    void HandleMovement()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Vector2 dir = new Vector2(h, v).normalized;

        if (dir.magnitude > 0.1f)
            moveDirection = dir;

        rb.linearVelocity = dir * stats.EffectiveMoveSpeed();

        //obracanie przy zmianie kierunku biegu
        if (rb.linearVelocity.x > 0.1f) sr.flipX = false;
        if (rb.linearVelocity.x < 0.1f) sr.flipX = true;
    }

    void HandleBallControl()
    {
        pickupCooldown -= Time.deltaTime;
        if (ball == null || pickupCooldown > 0) return;
        float dist = Vector2.Distance(transform.position, ballTransform.position);

        if (dist < stats.ControlRadius && !ball.IsOwned())
        {
            ball.SetOwner(this);
            hasBall = true;
        }

        if (hasBall)
        {
            Vector2 offset = rb.linearVelocity.magnitude > 0.1f
                ? rb.linearVelocity.normalized * 0.55f
                : moveDirection * 0.55f;

            ballTransform.position = Vector2.Lerp(
                ballTransform.position,
                (Vector2)transform.position + offset,
                Time.deltaTime * 12f);
        }
    }

    void HandleShoot()
    {
        if (!hasBall) return;
        if (Input.GetKeyDown(KeyCode.Space))
        {
            //Vector3 mouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            //Vector2 dir = ((Vector2)(mouse - transform.position)).normalized;
            Vector2 dir = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
            /*float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector2 dir = new Vector2(h, v).normalized;*/

            //zeby pilka sie nie przyklejala do collidera i mozna bylo strzelic
            Vector2 shootOffset = dir * (stats.ControlRadius + 0.5f);
            ball.transform.position = (Vector2)transform.position + shootOffset;

            //strzal
            ball.Shoot(dir, stats.ShootForce);
            hasBall = false;
            pickupCooldown = 0.1f;
        }
    }

    void HandleTackle()
    {
        // Q = wślizg / tackle
        if (Input.GetKeyDown(KeyCode.Q) && tackleCooldownTimer <= 0f)
        {
            StartTackle(moveDirection);
        }
    }

    public void StartTackle(Vector2 direction)
    {
        if (isTackling) return;
        isTackling = true;
        tackleCooldownTimer = stats.tackleCooldown;

        // Przesuń z prędkością tackle przez krótki czas
        StartCoroutine(TackleRoutine(direction));
    }

    private System.Collections.IEnumerator TackleRoutine(Vector2 direction)
    {
        float duration = 0.25f; // czas wślizgu w sekundach
        float elapsed  = 0f;

        // Puść piłkę jeśli ją trzymasz
        if (hasBall)
        {
            ball.ReleaseOwner();
            hasBall = false;
        }

        while (elapsed < duration)
        {
            rb.linearVelocity = direction.normalized * stats.TackleSpeed;
            elapsed += Time.deltaTime;
            yield return null;
        }

        rb.linearVelocity = Vector2.zero;
        isTackling = false;
    }

    // Wywoływane gdy ktoś w nas wślizguje
    public void ReceiveTackle(PlayerStats attackerStats)
    {
        if (stats == null) return;
        stats.TakeDamage(attackerStats.TackleDamage);
        Debug.Log($"{attackerStats.playerName} wślizguje się w {stats.playerName}!" +
                  $" HP: {stats.currentHP}/{stats.maxHP}");

        // Strać piłkę
        if (hasBall)
        {
            ball.ReleaseOwner();
            hasBall = false;
        }

        // Krótki nokdaun – chwilowe spowolnienie
        StartCoroutine(KnockdownRoutine());
    }

    private System.Collections.IEnumerator KnockdownRoutine()
    {
        pickupCooldown = 0.8f;
        float stunTime = 0.4f;
        rb.linearVelocity = Vector2.zero;
        enabled = false; // wyłącz input na chwilę
        yield return new WaitForSeconds(stunTime);
        enabled = true;
    }

    public void LoseBall()
    {
        hasBall = false;
    }
}