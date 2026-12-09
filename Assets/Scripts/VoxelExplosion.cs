using UnityEngine;

// Pixel / voxel explosion made of real little cubes - no particle system setup needed.
// Make an EMPTY GameObject, add this script, set the color, save it as a prefab,
// and drag that prefab into a Health component's "Death Effect" slot.
public class VoxelExplosion : MonoBehaviour {
    public int pieces = 30;
    public float pieceSize = 0.25f;
    public float sizeVariance = 0.1f;
    public float minSpeed = 4f;
    public float maxSpeed = 14f;
    public float drag = 2f;                 // how quickly pieces slow down
    public float lifetime = 1.2f;
    public float spread = 0.5f;             // size of the area the pieces start in
    public Color color = Color.white;
    public Material material;               // optional: an emissive material makes the pixels glow with Bloom

    Transform[] parts;
    Vector3[] velocities, spins, baseScales;
    float age;

    void Start() {
        parts = new Transform[pieces];
        velocities = new Vector3[pieces];
        spins = new Vector3[pieces];
        baseScales = new Vector3[pieces];
        Material mat = null;

        for (int i = 0; i < pieces; i++) {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cube.GetComponent<Collider>());            // visual only

            Transform t = cube.transform;
            t.SetParent(transform, false);
            t.localPosition = Random.insideUnitSphere * spread;
            t.rotation = Random.rotation;
            float s = Mathf.Max(0.02f, pieceSize + Random.Range(-sizeVariance, sizeVariance));
            t.localScale = Vector3.one * s;

            Renderer r = cube.GetComponent<Renderer>();
            if (mat == null) {                                  // one shared material for all pieces
                mat = material ? new Material(material) : new Material(r.sharedMaterial);
                mat.color = color;
            }
            r.sharedMaterial = mat;

            Vector3 v = Random.onUnitSphere * Random.Range(minSpeed, maxSpeed);
            v.y *= 0.3f;                                        // mostly flat, so it reads well top-down
            velocities[i] = v;
            spins[i] = Random.insideUnitSphere * 720f;
            baseScales[i] = t.localScale;
            parts[i] = t;
        }

        Destroy(gameObject, lifetime);
    }

    void Update() {
        age += Time.deltaTime;
        float shrink = 1f - Mathf.Clamp01(age / lifetime);
        float slow = Mathf.Clamp01(1f - drag * Time.deltaTime);

        for (int i = 0; i < parts.Length; i++) {
            if (!parts[i]) continue;
            velocities[i] *= slow;
            parts[i].position += velocities[i] * Time.deltaTime;
            parts[i].Rotate(spins[i] * Time.deltaTime, Space.World);
            parts[i].localScale = baseScales[i] * shrink;
        }
    }
}
