using UnityEngine;

// Used for BOTH player and enemy bullets.
// Player bullet: Target Tag = Enemy, Homing on (curves slightly toward enemies in front of it).
// Enemy bullet:  Target Tag = Player, Homing OFF (flies straight so it can be dodged).
public class Bullet : MonoBehaviour {
    public float speed = 25f;
    public int damage = 1;
    public string targetTag = "Enemy";
    public float lifetime = 3f;
    public bool rideScroll = true;   // moves with the scrolling screen, so it flies straight from the player's view
    public GameObject hitEffect;     // optional small spark on hit

    [Header("Homing (soft lock-on)")]
    public bool homing = false;
    public float homingTurnSpeed = 240f;     // degrees per second it can curve
    public float homingAngle = 35f;          // only locks onto targets within this angle in front of it
    public float homingRange = 25f;
    public float retargetInterval = 0.15f;

    Transform target;
    float nextRetarget;

    void Start() {
        Destroy(gameObject, lifetime);
        if (homing) FindTarget();
    }

    void Update() {
        if (homing) {
            if (Time.time >= nextRetarget || !target) FindTarget();
            if (target) {
                Vector3 dir = target.position - transform.position;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), homingTurnSpeed * Time.deltaTime);
            }
        }

        Vector3 move = transform.forward * speed;
        if (rideScroll && ScrollController.I) move += ScrollController.I.Velocity;
        transform.position += move * Time.deltaTime;
    }

    // Closest target inside a cone in front of the bullet
    void FindTarget() {
        nextRetarget = Time.time + retargetInterval;
        target = null;
        float best = homingRange;
        foreach (GameObject g in GameObject.FindGameObjectsWithTag(targetTag)) {
            Vector3 d = g.transform.position - transform.position;
            d.y = 0;
            float dist = d.magnitude;
            if (dist > best) continue;
            if (Vector3.Angle(transform.forward, d) > homingAngle) continue;
            best = dist;
            target = g.transform;
        }
    }

    void OnTriggerEnter(Collider other) {
        if (!other.CompareTag(targetTag)) return;
        Health h = other.GetComponentInParent<Health>();
        if (h) h.TakeDamage(damage);
        if (hitEffect) Instantiate(hitEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}