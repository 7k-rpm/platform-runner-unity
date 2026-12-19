using UnityEngine;

// Makes a UI object (like the title logo) float up and down.
public class Bob : MonoBehaviour
{
    public float amount = 12f;
    public float speed = 3f;
    public float phase = 0f;

    Vector3 start;

    void OnEnable() { start = transform.localPosition; }
    void OnDisable() { transform.localPosition = start; }

    void Update()
    {
        transform.localPosition = start + Vector3.up * Mathf.Sin(Time.unscaledTime * speed + phase) * amount;
    }
}
