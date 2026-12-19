using UnityEngine;

// 16:9 camera that follows the player to the right, with screen shake.
[RequireComponent(typeof(Camera))]
public class CameraRig : MonoBehaviour
{
    public Transform target;

    Camera cam;
    float shakeTime;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 270f / 32f;     // 540 px tall in the web version
        cam.clearFlags = CameraClearFlags.SolidColor;
    }

    public void SetTheme(Theme t)
    {
        cam.backgroundColor = Color.Lerp(t.sky, t.horizon, 0.5f);
    }

    public void Shake(float seconds) { shakeTime = seconds; }

    void LateUpdate()
    {
        if (!target) return;
        float x = Mathf.Max(15f, target.position.x + 7.7f);   // player sits left of centre
        Vector3 p = new Vector3(x, -270f / 32f, -10f);
        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            p += (Vector3)(Random.insideUnitCircle * 0.15f);
        }
        transform.position = p;
    }
}
