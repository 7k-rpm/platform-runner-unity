using UnityEngine;

public class Coin : MonoBehaviour
{
    public GameObject pickupFx;   // optional particle prefab

    Vector3 start;
    float baseScaleX;
    bool got;

    void Start()
    {
        start = transform.position;
        baseScaleX = transform.localScale.x;
    }

    void Update()   // float up and down + spin
    {
        transform.position = start + Vector3.up * Mathf.Sin(Time.time * 3f + start.x) * 0.1f;
        var s = transform.localScale;
        s.x = baseScaleX * (0.15f + 0.85f * Mathf.Abs(Mathf.Cos(Time.time * 4f + start.x * 0.6f)));
        transform.localScale = s;
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        if (got || !c.CompareTag("Player")) return;
        got = true;
        GameController.Instance.AddCoin();
        if (pickupFx) Instantiate(pickupFx, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
