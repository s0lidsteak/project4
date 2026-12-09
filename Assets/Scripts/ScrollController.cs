using UnityEngine;

// Moves the whole level "forward" (+Z) like a vertical scrolling shooter.
// Put on an empty GameObject named "Scroller" at (0, 0, 0).
// - Main Camera's CameraFollow target = Scroller (the camera rides along with it)
// - Stop Target = the Mothership, placed far ahead in the world (NOT a child of the Scroller)
// - Scrolling stops on its own when you reach the Mothership
// - WaveSpawner calls Boost() to rush you there if you clear the waves early (or press B)
public class ScrollController : MonoBehaviour {
    public static ScrollController I;

    public float speed = 7f;
    public float boostSpeed = 50f;          // "warp" toward the boss
    public Transform stopTarget;            // the Mothership
    public float stopDistance = 28f;        // stop this far short of the Mothership (it sits at the top of the screen)
    public float smoothness = 2f;           // how gently it speeds up / slows down

    float currentSpeed;
    bool boosting, stopped, arrived;

    public bool Arrived => arrived || !stopTarget;
    public bool Boosting => boosting;
    public Vector3 Velocity => Vector3.forward * currentSpeed;

    float StopZ => stopTarget ? stopTarget.position.z - stopDistance : float.MaxValue;

    void Awake() {
        I = this;
        currentSpeed = speed;
    }

    void Update() {
        float target = (stopped || arrived) ? 0f : (boosting ? boostSpeed : speed);

        // Ease in to the stop point instead of slamming on the brakes
        if (stopTarget && !arrived) {
            float remaining = StopZ - transform.position.z;
            target = Mathf.Min(target, Mathf.Max(remaining * 1.5f, 0f));
            if (remaining <= 0.05f) {
                arrived = true;
                boosting = false;
                target = 0f;
            }
        }

        float rate = boosting ? 3f : smoothness;
        currentSpeed = Mathf.Lerp(currentSpeed, target, rate * Time.deltaTime);
        if (target == 0f && currentSpeed < 0.05f) currentSpeed = 0f;

        Vector3 p = transform.position + Velocity * Time.deltaTime;
        if (stopTarget && p.z > StopZ) p.z = StopZ;       // never overshoot the Mothership
        transform.position = p;
    }

    public void Boost()  { if (!arrived) boosting = true; }
    public void Stop()   { stopped = true; boosting = false; }
    public void Resume() { stopped = false; }
}