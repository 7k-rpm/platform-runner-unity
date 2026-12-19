using UnityEngine;

// Walks left and right on its island. Jump on its head to squash it. Touch from the side = hurt.
public class Enemy : MonoBehaviour
{
    public float speed = 70f / 32f;
    public GameObject stompFx;       // optional
    public float stompBounce = 19.4f;

    float minX, maxX;
    int dir = 1;
    bool alive = true;
    float baseScaleX;

    void Awake() { baseScaleX = Mathf.Abs(transform.localScale.x); }

    public void Setup(float a, float b) { minX = a; maxX = b; }

    void Update()
    {
        if (!alive || !GameController.Instance.IsPlaying) return;

        Vector3 p = transform.position;
        p.x += dir * speed * Time.deltaTime;
        if (p.x < minX || p.x > maxX) dir = -dir;
        transform.position = p;

        var s = transform.localScale;
        s.x = baseScaleX * dir;
        transform.localScale = s;
    }

    void OnTriggerStay2D(Collider2D c)
    {
        if (!alive || !c.TryGetComponent(out RunnerPlayer player)) return;

        bool fallingOnTop = player.Velocity.y <= 0f && player.FeetY > transform.position.y - 0.1f;
        if (fallingOnTop)
        {
            alive = false;
            player.Bounce(stompBounce);
            if (stompFx) Instantiate(stompFx, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
        else player.Hurt();
    }
}
