using UnityEngine;
using UnityEngine.UI;

// Lock-on missiles. Goes on the Player next to PlayerController.
// Hover the crosshair over an enemy to lock on, RIGHT CLICK to fire a homing missile.
// Works at the same time as the normal guns (left click).
public class MissileLauncher : MonoBehaviour {
    public GameObject missilePrefab;
    public float cooldown = 2f;
    public float lockTime = 0.5f;           // seconds the crosshair must stay on a target
    public float lockScreenRadius = 80f;    // pixels around the crosshair that count as "on target"
    public float maxLockDistance = 60f;     // world units
    public float muzzleDistance = 1.5f;

    [Header("Lock-on Reticle (UI)")]
    public RectTransform lockReticle;       // a UI Image on the Canvas (start it disabled)
    public Color lockingColor = Color.yellow;
    public Color lockedColor = Color.red;
    public Color cooldownColor = Color.gray;

    Camera cam;
    Image reticleImage;
    Transform candidate;
    float lockProgress, nextFire;

    public bool IsLocked => candidate && lockProgress >= lockTime;

    void Start() {
        cam = Camera.main;
        if (lockReticle) {
            reticleImage = lockReticle.GetComponent<Image>();
            lockReticle.gameObject.SetActive(false);
        }
    }

    void Update() {
        if (GameManager.I && !GameManager.I.IsPlaying) { HideReticle(); return; }

        Transform best = FindTargetNearCursor();
        if (best != candidate) {
            candidate = best;
            lockProgress = 0;
        } else if (candidate) {
            lockProgress += Time.deltaTime;
        }

        if (Input.GetMouseButtonDown(1) && IsLocked && Time.time >= nextFire)
            Fire();

        UpdateReticle();
    }

    Transform FindTargetNearCursor() {
        Vector2 mouse = Input.mousePosition;

        // Sticky: keep the current target while the crosshair is still near it
        if (candidate && InLockRange(candidate, mouse, lockScreenRadius * 1.5f)) return candidate;

        Transform best = null;
        float bestDist = lockScreenRadius;
        foreach (GameObject e in GameObject.FindGameObjectsWithTag("Enemy")) {
            Vector3 sp = cam.WorldToScreenPoint(e.transform.position);
            if (sp.z < 0) continue;
            if ((e.transform.position - transform.position).magnitude > maxLockDistance) continue;
            float d = Vector2.Distance(mouse, sp);
            if (d < bestDist) {
                bestDist = d;
                best = e.transform;
            }
        }
        return best;
    }

    bool InLockRange(Transform t, Vector2 mouse, float radius) {
        if (!t || !t.CompareTag("Enemy")) return false;
        Vector3 sp = cam.WorldToScreenPoint(t.position);
        if (sp.z < 0) return false;
        if ((t.position - transform.position).magnitude > maxLockDistance) return false;
        return Vector2.Distance(mouse, sp) < radius;
    }

    void Fire() {
        if (!missilePrefab) return;
        nextFire = Time.time + cooldown;
        Vector3 pos = transform.position + transform.forward * muzzleDistance;
        GameObject m = Instantiate(missilePrefab, pos, transform.rotation);
        Missile missile = m.GetComponent<Missile>();
        if (missile) missile.target = candidate;
        lockProgress = 0;                   // have to re-lock for the next one
    }

    void UpdateReticle() {
        if (!lockReticle) return;
        if (!candidate) { HideReticle(); return; }

        lockReticle.gameObject.SetActive(true);
        lockReticle.position = cam.WorldToScreenPoint(candidate.position);

        float t = Mathf.Clamp01(lockProgress / lockTime);
        lockReticle.localScale = Vector3.one * Mathf.Lerp(2f, 1f, t);          // shrinks onto the target
        if (t < 1f) lockReticle.Rotate(0, 0, 360f * Time.deltaTime);           // spins while locking
        else lockReticle.rotation = Quaternion.identity;

        if (reticleImage) {
            if (t < 1f) reticleImage.color = lockingColor;
            else reticleImage.color = Time.time >= nextFire ? lockedColor : cooldownColor;
        }
    }

    void HideReticle() {
        if (lockReticle && lockReticle.gameObject.activeSelf) lockReticle.gameObject.SetActive(false);
    }
}
