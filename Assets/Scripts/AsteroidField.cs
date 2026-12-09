using UnityEngine;

// OPTIONAL scenery. Scatters asteroids BELOW the flight plane so they drift past
// as you fly (sense of motion). They have no colliders and don't affect gameplay.
public class AsteroidField : MonoBehaviour {
    public GameObject asteroidPrefab;       // a rock model or a grey cube/sphere
    public int count = 150;
    public float radius = 120f;
    public float minDepth = -15f;
    public float maxDepth = -5f;
    public float minScale = 0.5f;
    public float maxScale = 3f;

    void Start() {
        if (!asteroidPrefab) return;
        for (int i = 0; i < count; i++) {
            Vector2 c = Random.insideUnitCircle * radius;
            Vector3 pos = transform.position + new Vector3(c.x, Random.Range(minDepth, maxDepth), c.y);
            GameObject a = Instantiate(asteroidPrefab, pos, Random.rotation, transform);
            a.transform.localScale = Vector3.one * Random.Range(minScale, maxScale);
            foreach (Collider col in a.GetComponentsInChildren<Collider>()) Destroy(col);
        }
    }
}
