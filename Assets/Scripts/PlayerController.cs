using UnityEngine;

public class PlayerController : MonoBehaviour {
    public float speed = 10f;
    public float turnSpeed = 120f;
    public GameObject bulletPrefab;
    public float fireRate = 0.15f;
    float nextFire;
    public float strafeSpeed = 8f;
    Camera cam;

    void Start() { cam = Camera.main; }

    void Update() {
        // Movement
        float turn = Input.GetAxisRaw("Horizontal");
        float thrust = Input.GetAxisRaw("Vertical");
        transform.Rotate(0, turn * turnSpeed * Time.deltaTime, 0);
        transform.position += transform.forward * thrust * speed * Time.deltaTime;

        float strafe = 0;
        if (Input.GetKey(KeyCode.Q)) strafe -= 1;
        if (Input.GetKey(KeyCode.E)) strafe += 1;
        transform.position += transform.right * strafe * strafeSpeed * Time.deltaTime;

        // Aiming
        Vector3 aimDir = GetAimPoint() - transform.position;
        aimDir.y = 0;
        if (aimDir.sqrMagnitude < 0.01f) aimDir = transform.forward;

        // Shooting
        if (Input.GetMouseButton(0) && Time.time >= nextFire) {
            nextFire = Time.time + fireRate;
            Vector3 spawn = transform.position + aimDir.normalized * 1.5f;
            Instantiate(bulletPrefab, spawn, Quaternion.LookRotation(aimDir));
        }
    }

    Vector3 GetAimPoint() {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        Plane flightPlane = new Plane(Vector3.up, transform.position);
        if (flightPlane.Raycast(ray, out float dist))
            return ray.GetPoint(dist);
        return transform.position + transform.forward * 20f;
    }
}