using System.Collections;
using UnityEngine;

// One floating island. Crumbling islands shake, then fall.
[RequireComponent(typeof(BoxCollider2D))]
public class Platform : MonoBehaviour
{
    public SpriteRenderer body;        // the main sprite (Draw Mode = Tiled)
    public SpriteRenderer topStrip;    // child sprite "Top" (Draw Mode = Tiled)

    public float Left { get; private set; }
    public float TopY { get; private set; }
    public bool Fallen { get; private set; }

    const float H = 28f / 32f;
    const float STRIP = 9f / 32f;

    bool crumble, triggered;
    Collider2D col;

    public void Init(float left, float topY, float width, Theme th, bool isCrumble)
    {
        Left = left; TopY = topY; crumble = isCrumble;
        col = GetComponent<BoxCollider2D>();

        transform.position = new Vector3(left + width / 2f, topY - H / 2f, 0);
        body.size = new Vector2(width, H);
        topStrip.size = new Vector2(width, STRIP);
        topStrip.transform.localPosition = new Vector3(0, H / 2f - STRIP / 2f, 0);

        var box = (BoxCollider2D)col;
        box.size = new Vector2(width, H);
        box.offset = Vector2.zero;

        body.color = crumble ? Theme.Hex("#a98760") : th.body;
        topStrip.color = crumble ? Theme.Hex("#d9b88a") : th.top;
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (!crumble || triggered || !c.collider.CompareTag("Player")) return;
        if (c.transform.position.y < TopY) return;   // only when landing on top
        triggered = true;
        StartCoroutine(Crumble());
    }

    IEnumerator Crumble()
    {
        Vector3 basePos = transform.position;
        float t = .5f;
        while (t > 0)
        {
            t -= Time.deltaTime;
            transform.position = basePos + new Vector3(Random.Range(-.05f, .05f), 0, 0);
            yield return null;
        }
        Fallen = true;
        col.enabled = false;
        float v = 0;
        while (transform.position.y > -60f)
        {
            v += (1500f / 32f) * Time.deltaTime;
            transform.position += Vector3.down * v * Time.deltaTime;
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
