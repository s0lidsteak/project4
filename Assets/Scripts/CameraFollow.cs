using UnityEngine;

// Top-down camera: follows the player, can zoom out (boss reveal) and shake.
// Set the camera's Rotation to (90, 0, 0) in the Inspector.
public class CameraFollow : MonoBehaviour {
    public static CameraFollow I;

    public Transform target;
    public float height = 30f;
    public float smooth = 6f;
    public float zoomSpeed = 1.5f;

    Camera cam;
    float baseHeight, baseSize;
    float zoom = 1f, targetZoom = 1f;
    float shakeTime, shakeAmount;
    Vector3 basePos;

    void Awake() {
        I = this;
        cam = GetComponent<Camera>();
        baseHeight = height;
        if (cam) baseSize = cam.orthographicSize;
        basePos = transform.position;
    }

    // factor 1 = normal view, 2 = twice as far out, etc.
    public void ZoomOut(float factor) {
        targetZoom = factor;
    }

    public void Shake(float amount, float duration) {
        shakeAmount = Mathf.Max(shakeAmount, amount);
        shakeTime = Mathf.Max(shakeTime, duration);
    }

    void LateUpdate() {
        zoom = Mathf.Lerp(zoom, targetZoom, zoomSpeed * Time.deltaTime);

        float h = baseHeight;
        if (cam && cam.orthographic) cam.orthographicSize = baseSize * zoom;
        else h = baseHeight * zoom;

        if (target) {
            Vector3 desired = new Vector3(target.position.x, h, target.position.z);
            basePos = Vector3.Lerp(basePos, desired, smooth * Time.deltaTime);
        }

        Vector3 shakeOffset = Vector3.zero;
        if (shakeTime > 0) {
            shakeTime -= Time.deltaTime;
            shakeOffset = Random.insideUnitSphere * shakeAmount;
            shakeOffset.y = 0;
            if (shakeTime <= 0) shakeAmount = 0;
        }

        transform.position = basePos + shakeOffset;
    }
}
