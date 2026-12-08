using UnityEngine;

public class Enemy : MonoBehaviour {
    public enum Mode { Kamikaze, Orbit }
    public Mode mode = Mode.Kamikaze;

    [Header("Movement")]
    public float speed = 8f;
    public float turnSpeed = 150f;      // degrees per second; lower = wider arcs
    public int contactDamage = 2;

    [Header("Kamikaze")]
    public float chargeRange = 15f;     // starts wind-up when this close
    public float windupTime = 0.6f;     // warning time before charging
    public float chargeSpeed = 35f;
    public float chargeTime = 1f;       // how long the dash lasts

    [Header("Orbit")]
    public float orbitDistance = 12f;

    [Header("Shooting")]
    public GameObject bulletPrefab;     // leave empty = this enemy doesn't shoot
    public float fireRate = 1.5f;
    public float fireRange = 25f;

    enum State { Approach, Windup, Charge }
    State state = State.Approach;
    float stateTimer, orbitSide, nextFire;
    Vector3 chargeDir;
    Transform player, model;

    void Start() {
        GameObject p = GameObject.FindWithTag("Player");
        if (p) player = p.transform;
        model = transform.Find("Model");
        orbitSide = Random.value < 0.5f ? 1f : -1f;
        nextFire = Time.time + Random.Range(0.5f, fireRate);   // stagger enemy shots
    }

    void Update() {
        if (!player) return;
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0;

        if (mode == Mode.Kamikaze) UpdateKamikaze(toPlayer);
        else UpdateOrbit(toPlayer);
    }

    void UpdateKamikaze(Vector3 toPlayer) {
        switch (state) {
            case State.Approach:
                TurnToward(toPlayer);
                transform.position += transform.forward * speed * Time.deltaTime;
                TryShoot(toPlayer);
                if (toPlayer.magnitude < chargeRange) {
                    state = State.Windup;
                    stateTimer = windupTime;
                }
                break;

            case State.Windup:
                TurnToward(toPlayer);                                       // keeps aiming at you...
                if (model) model.localPosition = Random.insideUnitSphere * 0.15f;   // shake = warning
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0) {
                    state = State.Charge;
                    stateTimer = chargeTime;
                    chargeDir = transform.forward;                          // ...then locks direction
                    if (model) model.localPosition = Vector3.zero;
                }
                break;

            case State.Charge:
                transform.position += chargeDir * chargeSpeed * Time.deltaTime;
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0) state = State.Approach;                // missed: come around again
                break;
        }
    }

    void UpdateOrbit(Vector3 toPlayer) {
        float dist = toPlayer.magnitude;
        Vector3 circle = Vector3.Cross(Vector3.up, toPlayer.normalized) * orbitSide;
        Vector3 dir;
        if (dist > orbitDistance + 2) dir = toPlayer.normalized;            // close in
        else if (dist < orbitDistance - 2) dir = -toPlayer.normalized;      // back off
        else dir = circle;                                                  // circle around you

        transform.position += dir * speed * Time.deltaTime;
        TurnToward(toPlayer);
        TryShoot(toPlayer);
    }

    void TryShoot(Vector3 toPlayer) {
        if (!bulletPrefab || Time.time < nextFire) return;
        if (toPlayer.magnitude > fireRange) return;
        if (Vector3.Angle(transform.forward, toPlayer) > 20f) return;       // only when facing you
        nextFire = Time.time + fireRate;
        Instantiate(bulletPrefab, transform.position + transform.forward * 1.5f, transform.rotation);
    }

    void TurnToward(Vector3 dir) {
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other) {
        if (!other.CompareTag("Player")) return;
        other.GetComponent<Health>().TakeDamage(contactDamage);
        Destroy(gameObject);
    }
}