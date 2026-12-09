using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Enemy starfighters. They never ram you - they keep their distance and shoot.
// Hover (Gunship / Shotgunner / Sniper): flies to a spot on the upper part of the screen, holds there
//        shooting for a moment, then picks a new spot. It does NOT shadow your every move.
// FlyBy (Interceptor): strafing runs toward where you WERE a moment ago, veers away, loops back.
// Attack patterns: Single (aimed shot), Burst (quick volley), Spread (shotgun fan).
// They ride along with the scrolling screen, steer smoothly, and spread out from each other.
public class Enemy : MonoBehaviour {
    public enum Mode { Hover = 1, FlyBy = 2 }      // (old "Orbit" prefabs become Hover automatically)
    public enum Pattern { Single, Burst, Spread }
    public Mode mode = Mode.Hover;

    [Header("Movement")]
    public float speed = 10f;
    public float acceleration = 20f;        // how quickly it changes direction (lower = floatier)
    public float turnSpeed = 180f;          // how fast it rotates

    [Header("Reaction")]
    public float reactionSpeed = 1.5f;      // how quickly it notices where you moved (lower = slower, easier)

    [Header("Keep Away")]
    public float keepAwayDistance = 7f;     // enemies never let you get closer than this
    public float keepAwayStrength = 3f;     // how hard they push away when you get too close
    public int contactDamage = 1;           // only if you somehow ram each other

    [Header("Crowd Avoidance")]
    public float separationRadius = 4f;     // keeps this much space from other enemies
    public float separationStrength = 1.5f;

    [Header("Hover")]
    public Vector2 hoverAreaX = new Vector2(0.12f, 0.88f);   // screen area it hovers in (0 = left, 1 = right)
    public Vector2 hoverAreaY = new Vector2(0.55f, 0.9f);    // (0 = bottom, 1 = top) - upper part of the screen
    public Vector2 holdTime = new Vector2(1.2f, 2.5f);       // seconds it stays at a spot (min, max)
    [Range(0f, 1f)] public float pressureChance = 0.3f;      // chance its next spot is right above you

    [Header("FlyBy")]
    public float breakOffDistance = 11f;    // starts veering away when this close
    public float returnDistance = 26f;      // how far it flies off before looping back

    [Header("Shooting")]
    public GameObject bulletPrefab;         // leave empty = this enemy doesn't shoot
    public Pattern pattern = Pattern.Single;
    public float fireRate = 1.5f;           // seconds between attacks
    public float fireRange = 30f;
    [Range(0f, 1f)] public float aimLead = 0.4f;      // how much it predicts your movement
    public float aimSpread = 4f;            // random degrees of inaccuracy
    public bool onlyShootOnScreen = true;   // no cheap shots from off-screen
    public float onScreenMargin = 0.05f;    // must be this far inside the screen edge (0.05 = 5%)

    [Header("Burst Pattern")]
    public int burstCount = 3;
    public float burstInterval = 0.12f;

    [Header("Spread Pattern")]
    public int spreadCount = 5;
    public float spreadAngle = 40f;         // total width of the fan in degrees

    static readonly List<Enemy> all = new List<Enemy>();

    float nextFire, holdUntil;
    float bulletSpeed = 15f;
    bool breakingOff, holding;
    Vector2 hoverSpot;                      // viewport position (0..1)
    Vector3 velocity, playerVel, trackedPos, lastPlayerPos;
    Transform player;
    PlayerController playerCtrl;
    Camera cam;

    Vector3 ScrollVelocity => ScrollController.I ? ScrollController.I.Velocity : Vector3.zero;

    void OnEnable()  { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    void Start() {
        if (mode != Mode.Hover && mode != Mode.FlyBy) mode = Mode.Hover;   // old prefabs

        GameObject p = GameObject.FindWithTag("Player");
        if (p) {
            player = p.transform;
            playerCtrl = p.GetComponent<PlayerController>();
            trackedPos = player.position;
            lastPlayerPos = player.position;
        }
        cam = Camera.main;

        PickHoverSpot(false);
        nextFire = Time.time + Random.Range(0.8f, fireRate + 0.8f);       // stagger enemy shots

        if (bulletPrefab) {
            Bullet b = bulletPrefab.GetComponent<Bullet>();
            if (b) bulletSpeed = b.speed;
        }

        velocity = transform.forward * speed * (mode == Mode.FlyBy ? 1f : 0.5f);
    }

    void Update() {
        if (!player || Time.deltaTime <= 0) return;

        // Player's on-screen movement (for aiming)
        if (playerCtrl) playerVel = playerCtrl.ScreenVelocity;
        else {
            playerVel = (player.position - lastPlayerPos) / Time.deltaTime - ScrollVelocity;
            lastPlayerPos = player.position;
        }
        playerVel.y = 0;

        // A delayed "where I think the player is" - this is what stops enemies feeling glued to you
        trackedPos += ScrollVelocity * Time.deltaTime;
        trackedPos = Vector3.Lerp(trackedPos, player.position, reactionSpeed * Time.deltaTime);
        trackedPos.y = 0;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0;

        if (mode == Mode.FlyBy) UpdateFlyBy(toPlayer);
        else UpdateHover(toPlayer);

        // Ride along with the scrolling screen
        transform.position += ScrollVelocity * Time.deltaTime;

        // Stay on the flight plane
        Vector3 pos = transform.position;
        pos.y = 0;
        transform.position = pos;
    }

    // ---------------- Hover ----------------
    void UpdateHover(Vector3 toPlayer) {
        Vector3 spot = ViewportToPlane(hoverSpot);
        Vector3 toSpot = spot - transform.position;
        toSpot.y = 0;
        float dist = toSpot.magnitude;

        if (!holding && dist < 1.5f) {                                   // arrived: hold and shoot
            holding = true;
            holdUntil = Time.time + Random.Range(holdTime.x, holdTime.y);
        }
        if (holding && Time.time >= holdUntil) PickHoverSpot(true);     // time to reposition

        // Slow down smoothly as it arrives
        Vector3 desired = dist > 0.01f ? toSpot / dist * speed * Mathf.Clamp01(dist / 4f) : Vector3.zero;
        float playerDist = toPlayer.magnitude;
        Vector3 dirToPlayer = playerDist > 0.01f ? toPlayer / playerDist : transform.forward;
        desired += KeepAway(dirToPlayer, playerDist) + Separation();
        Steer(desired);

        Face(Predict(toPlayer, bulletSpeed, aimLead));                    // always aiming at you
        TryShoot(toPlayer);
    }

    void PickHoverSpot(bool allowPressure) {
        holding = false;
        float x = Random.Range(hoverAreaX.x, hoverAreaX.y);
        float y = Random.Range(hoverAreaY.x, hoverAreaY.y);

        // Sometimes move to a spot above where the player is (using the delayed position)
        if (allowPressure && cam && Random.value < pressureChance) {
            Vector3 v = cam.WorldToViewportPoint(trackedPos);
            x = Mathf.Clamp(v.x + Random.Range(-0.1f, 0.1f), hoverAreaX.x, hoverAreaX.y);
        }
        hoverSpot = new Vector2(x, y);
    }

    // Viewport (0..1) -> point on the flight plane. Moves with the screen automatically.
    Vector3 ViewportToPlane(Vector2 vp) {
        if (!cam) return transform.position;
        Ray ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0));
        Plane plane = new Plane(Vector3.up, Vector3.zero);
        if (plane.Raycast(ray, out float d)) return ray.GetPoint(d);
        return transform.position;
    }

    // ---------------- FlyBy (strafing runs) ----------------
    void UpdateFlyBy(Vector3 toPlayer) {
        float dist = toPlayer.magnitude;
        Vector3 dirToPlayer = dist > 0.01f ? toPlayer / dist : transform.forward;

        if (breakingOff) {
            if (dist > returnDistance) breakingOff = false;            // far enough: loop back for another run
        } else if (dist < breakOffDistance) {
            breakingOff = true;                                        // getting close: veer away
        }

        if (breakingOff) {
            Face(-dirToPlayer);                                        // turn away from you
        } else {
            Vector3 toTracked = trackedPos - transform.position;       // chase where it THINKS you are
            toTracked.y = 0;
            Face(toTracked);
        }

        // Always flying forward at full speed, like a real starfighter
        Vector3 desired = transform.forward * speed
                        + KeepAway(dirToPlayer, dist)
                        + Separation() * 0.5f;
        velocity = Vector3.MoveTowards(velocity, desired, acceleration * 2f * Time.deltaTime);
        transform.position += velocity * Time.deltaTime;

        if (!breakingOff) TryShoot(toPlayer);
    }

    // ---------------- Shooting ----------------
    void TryShoot(Vector3 toPlayer) {
        if (!bulletPrefab || Time.time < nextFire) return;
        if (toPlayer.magnitude > fireRange) return;
        if (onlyShootOnScreen && !IsOnScreen()) return;

        Vector3 aim = Predict(toPlayer, bulletSpeed, aimLead);
        if (aim.sqrMagnitude < 0.01f) return;
        if (Vector3.Angle(transform.forward, aim) > 30f) return;      // only when roughly facing you

        nextFire = Time.time + fireRate * Random.Range(0.8f, 1.2f);

        switch (pattern) {
            case Pattern.Single:
                FireAt(aim, aimSpread);
                break;

            case Pattern.Burst:
                StartCoroutine(BurstFire());
                break;

            case Pattern.Spread:
                int n = Mathf.Max(1, spreadCount);
                for (int i = 0; i < n; i++) {
                    float t = n == 1 ? 0.5f : (float)i / (n - 1);
                    float angle = Mathf.Lerp(-spreadAngle / 2f, spreadAngle / 2f, t);
                    FireAt(Quaternion.Euler(0, angle, 0) * aim, 0f);
                }
                break;
        }
    }

    IEnumerator BurstFire() {
        for (int i = 0; i < burstCount; i++) {
            if (!player) yield break;
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0;
            FireAt(Predict(toPlayer, bulletSpeed, aimLead), aimSpread);   // re-aims every shot
            yield return new WaitForSeconds(burstInterval);
        }
    }

    void FireAt(Vector3 dir, float spread) {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion rot = Quaternion.LookRotation(dir) * Quaternion.Euler(0, Random.Range(-spread, spread), 0);
        Vector3 pos = transform.position + dir.normalized * 1.5f;
        pos.y = 0;
        Instantiate(bulletPrefab, pos, rot);
    }

    // ---------------- Helpers ----------------
    bool IsOnScreen() {
        if (!cam) return true;
        Vector3 v = cam.WorldToViewportPoint(transform.position);
        return v.z > 0
            && v.x > onScreenMargin && v.x < 1f - onScreenMargin
            && v.y > onScreenMargin && v.y < 1f - onScreenMargin;
    }

    // Strong push away from the player when they get inside keepAwayDistance
    Vector3 KeepAway(Vector3 dirToPlayer, float dist) {
        if (dist >= keepAwayDistance) return Vector3.zero;
        float urgency = 1f - dist / keepAwayDistance;                 // 0 at the edge, 1 right on top of you
        return -dirToPlayer * speed * keepAwayStrength * urgency;
    }

    void Steer(Vector3 desiredVelocity) {
        desiredVelocity.y = 0;
        velocity = Vector3.MoveTowards(velocity, desiredVelocity, acceleration * Time.deltaTime);
        transform.position += velocity * Time.deltaTime;
    }

    void Face(Vector3 dir) {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    Vector3 Separation() {
        Vector3 push = Vector3.zero;
        foreach (Enemy e in all) {
            if (e == this || !e) continue;
            Vector3 away = transform.position - e.transform.position;
            away.y = 0;
            float d = away.magnitude;
            if (d > 0.01f && d < separationRadius)
                push += away / d * (1f - d / separationRadius);
        }
        return push * speed * separationStrength;
    }

    // Where to aim so a projectile moving at projectileSpeed meets the player (on-screen movement only)
    Vector3 Predict(Vector3 toPlayer, float projectileSpeed, float lead) {
        float travelTime = toPlayer.magnitude / Mathf.Max(projectileSpeed, 0.1f);
        Vector3 aim = toPlayer + playerVel * travelTime * lead;
        aim.y = 0;
        return aim;
    }

    // Rare: only happens if the player rams an enemy. Both take damage, nobody instantly dies.
    void OnTriggerEnter(Collider other) {
        if (!other.CompareTag("Player")) return;
        Health playerHealth = other.GetComponentInParent<Health>();
        if (playerHealth) playerHealth.TakeDamage(contactDamage);
        Health myHealth = GetComponent<Health>();
        if (myHealth) myHealth.TakeDamage(1);
    }
}