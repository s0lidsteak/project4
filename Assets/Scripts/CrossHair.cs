using UnityEngine;

// Put on a UI Image (Canvas in Screen Space - Overlay). Uncheck Raycast Target on the Image.
public class Crosshair : MonoBehaviour {
    void Start() { Cursor.visible = false; }
    void Update() { transform.position = Input.mousePosition; }
    void OnDisable() { Cursor.visible = true; }
}