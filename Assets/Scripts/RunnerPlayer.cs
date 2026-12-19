using UnityEngine;
using UnityEngine.EventSystems;

// Auto-runs to the right. Space / Up / W / click / tap = jump. Press again in the air = double jump.
// Hold the button for a higher jump, release early for a short hop.
[RequireComponent(typeof(Rigidbody2D))]
public class RunnerPlayer : MonoBehaviour
{
    [Header("Setup")]
    public Transform feet;              // empty child at the bottom of the collider
    public LayerMask groundMask;        // the "Ground" layer
    public float feetRadius = 0.15f;
    public Transform visual;            // child that holds the sprite (used for squash and spin)
    public SpriteRenderer sprite;
    public Animator animator;           // optional. Params: Grounded (bool), VelY (float)

    [Header("Feel (units per second)")]
    public float gravityScale = 7.33f;
    public float jumpSpeed = 25f;
    public float doubleJumpSpeed = 22.5f;
    public float coyoteTime = 0.1f;
    public float bufferTime = 0.12f;
    public float invincibleTime = 1.6f;
    public float hurtBounce = 16.25f;

    [Header("Optional effects (prefabs)")]
    public GameObject jumpFx;
    public GameObject doubleJumpFx;
    public GameObject landFx;
    public GameObject hurtFx;

    public Vector2 Velocity => rb.linearVelocity;
    public float FeetY => feet.position.y;

    Rigidbody2D rb;
    float speed, coyote, buffer, inv, squash, spin;
    int jumps;
    bool grounded, running;

    const float FallY = -19.4f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;
        rb.freezeRotation = true;
        rb.simulated = false;
    }

    // ---------- called by GameController ----------
    public void SetSpeed(float s) { speed = s; }
    public void SetRunning(bool on) { running = on; }

    public void Place(Vector2 feetPoint)
    {
        float off = transform.position.y - feet.position.y;
        transform.position = new Vector3(feetPoint.x, feetPoint.y + off, 0);
        rb.linearVelocity = Vector2.zero;
    }

    public void Respawn(Vector2 feetPoint)
    {
        Place(feetPoint);
        inv = invincibleTime;
        jumps = 0; buffer = 0;
    }

    public void Hurt()
    {
        if (!running || inv > 0f) return;
        inv = invincibleTime;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, hurtBounce);
        Spawn(hurtFx);
        GameController.Instance.OnPlayerHurt();
    }

    public void Bounce(float v)     // used when stomping an enemy
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, v);
        jumps = 1;
    }

    // ---------- loop ----------
    void Update()
    {
        if (rb.simulated != running) rb.simulated = running;   // freeze/unfreeze safely
        if (!running) return;

        float dt = Time.deltaTime;

        if (transform.position.y < FallY) { GameController.Instance.OnPlayerFell(); return; }

        buffer -= dt;
        inv -= dt;
        if (JumpDown()) buffer = bufferTime;
        if (JumpUp() && rb.linearVelocity.y > 7.8f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);

        bool was = grounded;
        grounded = rb.linearVelocity.y <= 0.1f && Physics2D.OverlapCircle(feet.position, feetRadius, groundMask);

        if (grounded)
        {
            coyote = coyoteTime;
            jumps = 0;
            if (!was) { squash = .3f; Spawn(landFx); }
        }
        else
        {
            coyote -= dt;
            if (coyote <= 0f && jumps == 0) jumps = 1;   // walked off an edge: first jump is used
        }

        if (buffer > 0f)
        {
            if (coyote > 0f && jumps == 0)
            {
                DoJump(jumpSpeed); jumps = 1; coyote = 0f; squash = -.2f; Spawn(jumpFx);
            }
            else if (jumps < 2 && coyote <= 0f)
            {
                DoJump(doubleJumpSpeed); jumps = 2; spin = .01f; Spawn(doubleJumpFx);
            }
        }

        Visuals(dt);
    }

    void FixedUpdate()
    {
        if (running) rb.linearVelocity = new Vector2(speed, rb.linearVelocity.y);
    }

    void DoJump(float v)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, v);
        buffer = 0f;
    }

    void Visuals(float dt)
    {
        squash += (0f - squash) * Mathf.Min(1f, dt * 14f);
        if (visual)
        {
            visual.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            if (spin > 0f)
            {
                spin += dt * 3.6f;
                if (spin >= 1f) spin = 0f;
                visual.localRotation = Quaternion.Euler(0, 0, -spin * 360f);
            }
            else visual.localRotation = Quaternion.identity;
        }
        if (sprite) sprite.enabled = !(inv > 0f && Mathf.FloorToInt(Time.time * 20f) % 2 == 1);
        if (animator)
        {
            animator.SetBool("Grounded", grounded);
            animator.SetFloat("VelY", rb.linearVelocity.y);
        }
    }

    void Spawn(GameObject fx)
    {
        if (fx) Instantiate(fx, feet.position, Quaternion.identity);
    }

    // ---------- input (see GameInput.cs) ----------
    static bool JumpDown() => GameInput.JumpDown();
    static bool JumpUp() => GameInput.JumpUp();
}
