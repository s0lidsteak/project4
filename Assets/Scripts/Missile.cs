using UnityEngine;

// Homing missile. Fired by MissileLauncher at a locked-on target.
// Prefab needs: a trigger collider + a kinematic Rigidbody.
public class Missile : MonoBehaviour {
    public Transform target;                // set by MissileLauncher
    public string targetTag = "Enemy";
    public int damage = 5;
    public float startSpeed = 8f;
    public float maxSpeed = 32f;
    public float acceleration = 45f;
    public float turnSpeed = 300f;          // degrees per second
    public float lifetime = 5f;
    public GameObject explosionEffect;      // optional

    float speed;

    void Start() {
        speed = startSpeed;
        Destroy(gameObject, lifetime);
    }

    void Update() {
        speed = Mathf.MoveTowards(speed, maxSpeed, acceleration * Time.deltaTime);

        if (target) {
            Vector3 dir = target.position - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        }

        transform.position += transform.forward * speed * Time.deltaTime;

        Vector3 pos = transform.position;
        pos.y = 0;
        transform.position = pos;
    }

    void OnTriggerEnter(Collider other) {
        if (!other.CompareTag(targetTag)) return;
        Health h = other.GetComponentInParent<Health>();
        if (h) h.TakeDamage(damage);
        if (explosionEffect) Instantiate(explosionEffect, transform.position, Quaternion.identity);
        if (CameraFollow.I) CameraFollow.I.Shake(0.2f, 0.15f);
        Destroy(gameObject);
    }
}
