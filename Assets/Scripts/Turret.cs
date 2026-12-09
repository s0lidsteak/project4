using System.Collections;
using UnityEngine;

// A gun on the boss (e.g. an enemy ship model inside the mothership).
// Leave this component UNCHECKED in the Inspector - the Boss turns it on when the fight starts.
// Give each gun its own projectile: one fires laser bolts, the other normal enemy bullets.
public class Turret : MonoBehaviour {
    public GameObject projectilePrefab;     // EnemyBullet, or a laser bolt prefab
    public float fireRate = 1.5f;           // seconds between volleys
    public int shotsPerVolley = 1;          // 3 = a burst like the enemy ships
    public float shotInterval = 0.12f;      // time between shots in a volley
    public float aimSpread = 3f;            // random degrees of inaccuracy
    public float fireRange = 60f;
    public float muzzleDistance = 2f;       // how far in front of the gun the shot appears
    public bool faceThePlayer = true;       // rotate the gun model to aim at the player

    Transform player;
    float nextFire;

    void OnEnable() {
        if (!player) {
            GameObject p = GameObject.FindWithTag("Player");
            if (p) player = p.transform;
        }
        nextFire = Time.time + Random.Range(0.5f, 1.5f);           // the two guns don't fire in sync
    }

    void Update() {
        if (!player) return;

        Vector3 d = player.position - transform.position;
        d.y = 0;
        if (faceThePlayer && d.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 180f * Time.deltaTime);

        if (Time.time >= nextFire && d.magnitude <= fireRange) {
            nextFire = Time.time + fireRate;
            StartCoroutine(Volley());
        }
    }

    public void SpeedUp(float multiplier) {
        fireRate *= multiplier;
    }

    IEnumerator Volley() {
        for (int i = 0; i < Mathf.Max(1, shotsPerVolley); i++) {
            if (!enabled || !player || !projectilePrefab) yield break;
            Vector3 d = player.position - transform.position;
            d.y = 0;
            if (d.sqrMagnitude > 0.01f) {
                Quaternion rot = Quaternion.LookRotation(d) * Quaternion.Euler(0, Random.Range(-aimSpread, aimSpread), 0);
                Vector3 pos = transform.position + d.normalized * muzzleDistance;
                pos.y = 0;
                Instantiate(projectilePrefab, pos, rot);
            }
            yield return new WaitForSeconds(shotInterval);
        }
    }
}