using System.Collections;
using UnityEngine;

// The boss (the Duel Striker). Hidden until the WaveSpawner spawns it after the last wave.
// Setup:  Mothership (this script)
//         ├── Duel Striker   (the model, no collider)
//         ├── Core           (Box Collider Is Trigger + kinematic Rigidbody + Health with Is Boss Core, tag Enemy)
//         ├── GunLeft        (an enemy ship model + Turret script, Turret UNCHECKED)
//         └── GunRight       (an enemy ship model + Turret script, Turret UNCHECKED)
// Activate(): scrolling stops, camera zooms out for the BIG reveal, the guns start firing.
// Below 50% HP the guns fire faster. When the Core is destroyed: a chain of explosions
// across the ship, one huge final blast, and the ship disappears.
public class Boss : MonoBehaviour {
    public Health core;                     // the part you shoot
    public Turret[] guns;                   // the ships inside the mothership that do the shooting
    public GameObject bossHealthBar;        // set automatically by AutoHUD

    [Header("Death")]
    public GameObject explosionPrefab;      // small explosions that go off across the ship (e.g. EnemyExplosion)
    public GameObject finalExplosionPrefab; // the huge last one (e.g. a big VoxelExplosion); uses explosionPrefab if empty
    public int chainExplosions = 7;
    public float chainInterval = 0.18f;

    [Header("Optional extras")]
    public GameObject ringBulletPrefab;     // leave empty = no bullet rings from the core
    public float ringRate = 3f;
    public int ringCount = 14;
    public GameObject minionPrefab;         // leave empty = no fighters launched
    public float minionRate = 8f;

    [Header("Tuning")]
    public float enragedFireMultiplier = 0.6f;   // guns fire this much faster below 50% HP
    public float bossZoom = 2.3f;                // camera zoom-out for the BIG reveal

    bool active, enraged, finished;

    void Start() {
        if (bossHealthBar) bossHealthBar.SetActive(false);
        SetGuns(false);
    }

    public void Activate() {
        if (active) return;
        active = true;

        if (ScrollController.I) ScrollController.I.Stop();         // the chase is over - time to fight
        if (core) core.gameObject.tag = "Enemy";
        if (bossHealthBar) bossHealthBar.SetActive(true);
        SetGuns(true);

        if (CameraFollow.I) {
            CameraFollow.I.ZoomOut(bossZoom);
            CameraFollow.I.Shake(0.5f, 0.6f);
        }

        StartCoroutine(Extras());
    }

    void Update() {
        if (!active || finished) return;

        if (!core) {                                               // core destroyed: blow the whole ship up
            finished = true;
            SetGuns(false);
            StartCoroutine(DeathSequence());
            return;
        }

        if (!enraged && core.Current <= core.maxHP / 2) {
            enraged = true;
            foreach (Turret g in guns) if (g) g.SpeedUp(enragedFireMultiplier);
            ringRate *= enragedFireMultiplier;
            if (GameManager.I) GameManager.I.Announce("CORE CRITICAL!");
        }
    }

    void SetGuns(bool on) {
        if (guns == null) return;
        foreach (Turret g in guns) if (g) g.enabled = on;
    }

    IEnumerator DeathSequence() {
        Bounds b = GetVisualBounds();
        GameObject small = explosionPrefab ? explosionPrefab : finalExplosionPrefab;
        GameObject big = finalExplosionPrefab ? finalExplosionPrefab : explosionPrefab;

        // Chain of explosions popping across the hull
        for (int i = 0; i < chainExplosions; i++) {
            Vector3 p = new Vector3(Random.Range(b.min.x, b.max.x), 0f, Random.Range(b.min.z, b.max.z));
            if (small) Instantiate(small, p, Quaternion.identity);
            if (CameraFollow.I) CameraFollow.I.Shake(0.3f, 0.15f);
            yield return new WaitForSeconds(chainInterval);
        }

        // One huge final blast, then the ship is gone
        Vector3 center = new Vector3(b.center.x, 0f, b.center.z);
        if (big) Instantiate(big, center, Quaternion.identity);
        if (CameraFollow.I) CameraFollow.I.Shake(1.2f, 0.6f);

        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        Destroy(gameObject, 3f);
    }

    Bounds GetVisualBounds() {
        Bounds bounds = new Bounds(transform.position, Vector3.one * 10f);
        bool found = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return bounds;
    }

    IEnumerator Extras() {
        float nextRing = Time.time + ringRate;
        float nextMinion = Time.time + minionRate;
        float offset = 0;

        while (core) {
            if (ringBulletPrefab && Time.time >= nextRing) {
                nextRing = Time.time + ringRate;
                for (int i = 0; i < ringCount; i++) {
                    Quaternion r = Quaternion.Euler(0, offset + i * 360f / ringCount, 0);
                    Vector3 pos = core.transform.position + r * Vector3.forward * 3f;
                    pos.y = 0;
                    Instantiate(ringBulletPrefab, pos, r);
                }
                offset += 11f;
            }

            if (minionPrefab && Time.time >= nextMinion) {
                nextMinion = Time.time + minionRate;
                for (int i = 0; i < 2; i++) {
                    Vector2 c = Random.insideUnitCircle.normalized * 10f;
                    Vector3 pos = core.transform.position + new Vector3(c.x, 0, c.y);
                    pos.y = 0;
                    Instantiate(minionPrefab, pos, Quaternion.identity);
                }
            }

            yield return null;
        }
    }
}