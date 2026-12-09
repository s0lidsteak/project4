using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Launches waves of fighters, then flies you to the Mothership and starts the boss fight.
// Enemies come from just off the top/bottom/sides of the screen, and from the Mothership's hangars once it's close.
// Ships enter one at a time, with a limit on how many can be on screen at once.
// Demo key: press B to clear the wave and boost straight to the boss.
public class WaveSpawner : MonoBehaviour {
    public GameObject[] enemyPrefabs;       // e.g. Gunship, Interceptor, Shotgunner (repeat to change odds)
    public Boss boss;
    public int[] waves = { 5, 8, 12 };
    public float spawnDelay = 1.5f;         // seconds between ships entering
    public int maxAliveAtOnce = 3;          // never more than this many on screen; the rest wait their turn
    public float startDelay = 2f;
    public KeyCode skipToBossKey = KeyCode.B;
    public bool announceWaves = false;      // show "WAVE 1", "WAVE 2"... on screen

    [Header("Boss Arrival")]
    public float bossSpawnAhead = 45f;      // the boss appears this far past the stop point (just off the top of the screen)
    public bool boostToBoss = false;        // true = rush toward it; false = it slowly slides into view
    public float bossModelHeight = -3f;     // where the middle of the boss model sits vertically (a bit below the player)
    public bool autoCenterCore = true;      // moves the Core hitbox to the middle of the boss model

    [Header("Spawn Locations")]
    public Transform[] spawnPoints;         // hangar empties on the Mothership (optional)
    [Range(0f, 1f)] public float hangarChance = 0.3f;     // the rest enter from the screen edges
    public float hangarMaxDistance = 60f;   // hangars are only used once the Mothership is this close
    [Range(0f, 1f)] public float topBottomChance = 0.9f;  // of edge spawns, how many come from top/bottom vs sides
    [Range(0f, 1f)] public float topChance = 0.85f;       // of top/bottom spawns, how many come from the TOP
    public float edgeMargin = 6f;           // how far off-screen they spawn

    List<GameObject> alive = new List<GameObject>();
    Coroutine run;
    bool bossStarted, skipping;
    Transform player;
    Camera cam;

    void Start() {
        GameObject p = GameObject.FindWithTag("Player");
        if (p) player = p.transform;
        cam = Camera.main;
        run = StartCoroutine(Run());
    }

    void Update() {
        if (bossStarted || skipping || !Input.GetKeyDown(skipToBossKey)) return;
        if (GameManager.I && !GameManager.I.IsPlaying) return;

        skipping = true;
        if (run != null) StopCoroutine(run);
        foreach (GameObject e in alive) if (e) Destroy(e);
        alive.Clear();
        run = StartCoroutine(GoToBoss());
    }

    IEnumerator Run() {
        yield return new WaitForSeconds(startDelay);

        for (int w = 0; w < waves.Length; w++) {
            if (announceWaves && GameManager.I) GameManager.I.Announce("WAVE " + (w + 1));
            yield return new WaitForSeconds(announceWaves ? 1.5f : 0.5f);

            for (int i = 0; i < waves[w]; i++) {
                if (!player) yield break;   // player died
                yield return new WaitUntil(() => AliveCount() < Mathf.Max(1, maxAliveAtOnce));
                SpawnEnemy();
                yield return new WaitForSeconds(spawnDelay);
            }

            yield return new WaitUntil(() => alive.TrueForAll(e => e == null));
            alive.Clear();
            yield return new WaitForSeconds(2f);
        }

        yield return GoToBoss();
    }

    int AliveCount() {
        int n = 0;
        foreach (GameObject e in alive) if (e) n++;
        return n;
    }

    // After the waves: spawn the boss just off the top of the screen, fly up to it, then start the fight
    IEnumerator GoToBoss() {
        ScrollController sc = ScrollController.I;

        if (boss && !boss.gameObject.activeSelf) {
            Vector3 basePos = sc ? sc.transform.position : (player ? player.position : Vector3.zero);
            float stopDist = sc ? sc.stopDistance : 28f;
            Vector3 target = new Vector3(basePos.x, 0f, basePos.z + stopDist + bossSpawnAhead);

            boss.gameObject.SetActive(true);
            boss.transform.position = target;

            // Line up the VISIBLE ship with the target, no matter where the model's pivot is
            if (GetVisualBounds(boss.transform, out Bounds b)) {
                Vector3 visualTarget = new Vector3(target.x, bossModelHeight, target.z);
                boss.transform.position += visualTarget - b.center;
            }

            // Put the Core hitbox in the middle of the ship
            if (autoCenterCore && boss.core) boss.core.transform.position = target;

            // The scroll stops relative to the middle of the ship
            Transform anchor = new GameObject("BossCenter").transform;
            anchor.position = target;
            anchor.SetParent(boss.transform, true);
            if (sc) sc.stopTarget = anchor;
        }

        if (sc && sc.stopTarget && !sc.Arrived) {
            if (boostToBoss) sc.Boost();
            yield return new WaitUntil(() => sc.Arrived);
            yield return new WaitForSeconds(0.5f);
        }
        StartBoss();
    }

    // Combined bounds of every visible mesh under the boss (ignores particles, trails and UI)
    bool GetVisualBounds(Transform t, out Bounds bounds) {
        bounds = new Bounds();
        bool found = false;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    void SpawnEnemy() {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0 || !player) return;
        GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];

        Vector3 pos;
        Transform hangar = PickNearbyHangar();
        if (hangar && Random.value < hangarChance) {
            pos = hangar.position + Random.insideUnitSphere * 2f;
        } else {
            pos = ScreenEdgePosition();
        }
        pos.y = 0;

        Vector3 toPlayer = player.position - pos;
        toPlayer.y = 0;
        Quaternion rot = toPlayer.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toPlayer) : Quaternion.identity;

        alive.Add(Instantiate(prefab, pos, rot));
    }

    // A random hangar, but only if the Mothership is close enough to matter
    Transform PickNearbyHangar() {
        if (spawnPoints == null || spawnPoints.Length == 0) return null;
        Transform sp = spawnPoints[Random.Range(0, spawnPoints.Length)];
        if (!sp) return null;
        Vector3 from = cam ? cam.transform.position : player.position;
        Vector3 d = sp.position - from;
        d.y = 0;
        return d.magnitude <= hangarMaxDistance ? sp : null;
    }

    // A point just outside the visible screen (mostly from the top, sometimes bottom or sides).
    // Uses the camera's own up/right directions, so "top" is always the top of the screen.
    Vector3 ScreenEdgePosition() {
        if (!cam) {
            Vector2 c = Random.insideUnitCircle.normalized * 30f;
            return player.position + new Vector3(c.x, 0, c.y);
        }

        Vector3 center = cam.transform.position;
        float halfH = cam.orthographic
            ? cam.orthographicSize
            : Mathf.Abs(center.y) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfW = halfH * cam.aspect;

        // Screen directions flattened onto the flight plane
        Vector3 up = cam.transform.up;    up.y = 0;
        Vector3 right = cam.transform.right; right.y = 0;
        if (up.sqrMagnitude < 0.01f) up = Vector3.forward;
        if (right.sqrMagnitude < 0.01f) right = Vector3.right;
        up.Normalize();
        right.Normalize();

        float x, y;
        if (Random.value < topBottomChance) {
            x = Random.Range(-halfW * 0.9f, halfW * 0.9f);
            y = (Random.value < topChance ? 1f : -1f) * (halfH + edgeMargin);   // top (mostly) or bottom
        } else {
            x = (Random.value < 0.5f ? 1f : -1f) * (halfW + edgeMargin);        // left or right
            y = Random.Range(0f, halfH);                                         // upper half of the sides
        }

        Vector3 pos = new Vector3(center.x, 0, center.z) + right * x + up * y;
        pos.y = 0;
        return pos;
    }

    void StartBoss() {
        bossStarted = true;
        if (boss) boss.Activate();
        else if (GameManager.I) GameManager.I.Win();   // no boss assigned: win after last wave
    }
}