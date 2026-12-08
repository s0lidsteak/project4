using UnityEngine;

public class Projectile : MonoBehaviour {
    public float speed = 25f;
    public int damage = 1;
    public string targetTag = "Enemy";

    void Start() { Destroy(gameObject, 3f); }

    void Update() {
        transform.position += transform.forward * speed * Time.deltaTime;
    }

    void OnTriggerEnter(Collider other) {
        if (!other.CompareTag(targetTag)) return;
        Health h = other.GetComponentInParent<Health>();
        if (h) h.TakeDamage(damage);
        Destroy(gameObject);
    }
}