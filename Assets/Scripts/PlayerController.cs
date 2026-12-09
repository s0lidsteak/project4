using System.Collections;
using UnityEngine;

// Player ship controls (keyboard + mouse):
//   WASD / Arrows     = move
//   Mouse             = aim (the ship faces the cursor)
//   Left Click (hold) = fire
//   Left Shift/Space  = dodge slide (quick sidestep, invincible for a moment)
// With a ScrollController in the scene, the ship is carried forward and kept inside the screen.
public class PlayerController : MonoBehaviour {
    public static PlayerController I;

    [Header("Movement")]
    public float speed = 12f;
    public float acceleration = 80f;         // higher = snappier start
    public float deceleration = 60f;         // higher = stops faster (lower = more drift)

    [Header("Bounds")]
    public bool clampToScreen = true;        // keep the ship inside the visible screen
    public float screenMargin = 1.5f;        // how far from the screen edge the ship can go
    public float arenaRadius = 0f;           // only used if Clamp To Screen is off (0 = no limit)
    public Vector3 arenaCenter = Vector3.zero;

    [Header("Shooting")]
    public GameObject bulletPrefab;
    public float fireRate = 0.15f;
    public float muzzleDistance = 1.5f;      // how far in front of the ship bullets spawn

    [Header("Dodge Slide")]
    public float dodgeDistance = 5f;         // how far the slide goes
    public float dodgeTime = 0.12f;          // how fast the slide is (shorter = snappier)
    public float invincibleTime = 0.4f;      // invincible this long from the start of the dodge
    public float dodgeCooldown = 0.5f;
    public float dodgeTilt = 60f;            // ship tilts hard into the slide
    public bool flickerWhileInvincible = true;
    public TrailRenderer dashTrail;          // optional

    [Header("Banking (visual only)")]
    public float bankAngle = 30f;            // how far the ship tilts when moving sideways
    public float bankSmooth = 10f;

    [Header("Thrusters (optional)")]
    public ParticleSystem[] thrusters;
    public float thrusterIdleRate = 15f;
    public float thrusterMoveRate = 80f;

    // Real movement in the world (your input + the scroll).
    public Vector3 Velocity => velocity + ScrollVelocity;
    // Movement as seen on screen (just your input). Enemies use this to lead their shots.
    public Vector3 ScreenVelocity => velocity;
    public bool IsDodging => dodging;

    Camera cam;
    Health health;
    Transform model;
    Quaternion modelBaseRot;
    Renderer[] modelRenderers;
    Vector3 velocity, lastMoveDir = Vector3.right;
    float nextFire, nextDodge, dodgeTiltNow;
    bool dodging;

    Vector3 ScrollVelocity => ScrollController.I ? ScrollController.I.Velocity : Vector3.zero;

    void Awake() { I = this; }

    void Start() {
        cam = Camera.main;
        health = GetComponent<Health>();
        model = transform.Find("Model");
        if (model) {
            modelBaseRot = model.localRotation;
            modelRenderers = model.GetComponentsInChildren<Renderer>();
        } else {
            Debug.LogWarning("PlayerController: no child named 'Model' under the Player - tilt and dodge flicker are disabled.");
        }
        if (dashTrail) dashTrail.emitting = false;
    }

    void Update() {
        if (GameManager.I && !GameManager.I.IsPlaying) return;

        // Ride along with the scrolling level
        transform.position += ScrollVelocity * Time.deltaTime;

        // Move with acceleration / deceleration (snappy but smooth)
        Vector3 move = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized;
        if (move != Vector3.zero) lastMoveDir = move;

        if (!dodging) {
            float rate = move != Vector3.zero ? acceleration : deceleration;
            velocity = Vector3.MoveTowards(velocity, move * speed, rate * Time.deltaTime);
            transform.position += velocity * Time.deltaTime;
        }

        // Dodge slide: works even when standing still (slides the last way you moved)
        bool dodgePressed = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.Space);
        if (dodgePressed && !dodging && Time.time >= nextDodge)
            StartCoroutine(Dodge(move != Vector3.zero ? move : lastMoveDir));

        KeepInBounds();

        // Aim at mouse
        Vector3 aimDir = GetAimPoint() - transform.position;
        aimDir.y = 0;
        if (aimDir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(aimDir);

        // Shoot (you can keep firing while dodging)
        if (bulletPrefab && Input.GetMouseButton(0) && Time.time >= nextFire) {
            nextFire = Time.time + fireRate;
            Instantiate(bulletPrefab, transform.position + transform.forward * muzzleDistance, transform.rotation);
        }

        UpdateModel();
        UpdateThrusters(move != Vector3.zero);
    }

    IEnumerator Dodge(Vector3 dir) {
        dodging = true;
        nextDodge = Time.time + dodgeCooldown;
        if (health) health.invincible = true;
        if (dashTrail) dashTrail.emitting = true;

        // Tilt toward the side we're sliding to (relative to where the ship is facing)
        float side = Vector3.Dot(dir, transform.right);
        dodgeTiltNow = -Mathf.Sign(side == 0 ? 1f : side) * dodgeTilt;

        float slideSpeed = dodgeDistance / dodgeTime;
        float t = 0;
        while (t < invincibleTime || t < dodgeTime) {
            t += Time.deltaTime;

            if (t <= dodgeTime) {
                transform.position += dir * slideSpeed * Time.deltaTime;     // the slide
                KeepInBounds();
            } else if (dodging) {
                dodging = false;                                             // control returns right away...
                velocity = dir * speed * 0.6f;
                if (dashTrail) dashTrail.emitting = false;
            }

            if (flickerWhileInvincible) SetModelVisible(Mathf.Repeat(t, 0.08f) < 0.05f);   // ...but you're still invincible
            yield return null;
        }

        SetModelVisible(true);
        if (dodging) velocity = dir * speed * 0.6f;
        dodging = false;
        dodgeTiltNow = 0;
        if (health) health.invincible = false;
        if (dashTrail) dashTrail.emitting = false;
    }

    void SetModelVisible(bool visible) {
        if (modelRenderers == null) return;
        foreach (Renderer r in modelRenderers)
            if (r && !(r is ParticleSystemRenderer) && !(r is TrailRenderer)) r.enabled = visible;
    }

    void UpdateModel() {
        if (!model) return;

        float roll;
        if (dodging) {
            roll = dodgeTiltNow;
        } else {
            float side = Vector3.Dot(velocity, transform.right) / Mathf.Max(speed, 0.01f);
            roll = -Mathf.Clamp(side, -1f, 1f) * bankAngle;
        }

        Quaternion target = Quaternion.AngleAxis(roll, Vector3.forward) * modelBaseRot;
        float smooth = dodging ? 30f : bankSmooth;
        model.localRotation = Quaternion.Slerp(model.localRotation, target, smooth * Time.deltaTime);
    }

    void KeepInBounds() {
        if (clampToScreen && cam) {
            Vector3 camPos = cam.transform.position;
            float height = Mathf.Abs(camPos.y - transform.position.y);
            float halfH = cam.orthographic
                ? cam.orthographicSize
                : height * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfW = halfH * cam.aspect;

            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, camPos.x - halfW + screenMargin, camPos.x + halfW - screenMargin);
            p.z = Mathf.Clamp(p.z, camPos.z - halfH + screenMargin, camPos.z + halfH - screenMargin);
            transform.position = p;
            return;
        }

        if (arenaRadius <= 0) return;
        Vector3 offset = transform.position - arenaCenter;
        offset.y = 0;
        if (offset.magnitude > arenaRadius) {
            offset = offset.normalized * arenaRadius;
            transform.position = new Vector3(arenaCenter.x + offset.x, transform.position.y, arenaCenter.z + offset.z);
        }
    }

    void UpdateThrusters(bool moving) {
        if (thrusters == null) return;
        foreach (ParticleSystem t in thrusters) {
            if (!t) continue;
            var em = t.emission;
            em.rateOverTime = moving ? thrusterMoveRate : thrusterIdleRate;
        }
    }

    Vector3 GetAimPoint() {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        Plane flightPlane = new Plane(Vector3.up, transform.position);
        if (flightPlane.Raycast(ray, out float dist))
            return ray.GetPoint(dist);
        return transform.position + transform.forward * 10f;
    }
}