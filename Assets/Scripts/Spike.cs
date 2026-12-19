using UnityEngine;

public class Spike : MonoBehaviour
{
    void OnTriggerStay2D(Collider2D c)
    {
        if (c.TryGetComponent(out RunnerPlayer player)) player.Hurt();
    }
}
