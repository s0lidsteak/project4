using UnityEngine;

public class SelfDestructTest : MonoBehaviour {
    void Update() {
        if (Input.GetKeyDown(KeyCode.K))
            GetComponent<Health>().TakeDamage(999);
    }
}