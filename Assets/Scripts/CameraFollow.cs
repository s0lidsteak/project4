using UnityEngine;

public class CameraFollow : MonoBehaviour {
    public Transform target;
    public Vector3 offset = new Vector3(0, 9, -12);
    public float smooth = 5f;
    public float deadZone = 4f;   // how far you can strafe before the camera follows
    Vector3 anchor;

    void Start() { if (target) anchor = target.position; }

    void LateUpdate() {
        if (!target) return;

        // Keep the ship within the dead zone sideways; follow fully forward/back
        Vector3 local = Quaternion.Inverse(target.rotation) * (target.position - anchor);
        float x = Mathf.Clamp(local.x, -deadZone, deadZone);
        anchor = target.position - target.rotation * new Vector3(x, 0, 0);

        Vector3 desiredPos = anchor + target.rotation * offset;
        Quaternion desiredRot = Quaternion.LookRotation(anchor + target.forward * 5f - desiredPos);

        transform.position = Vector3.Lerp(transform.position, desiredPos, smooth * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, smooth * Time.deltaTime);
    }
}