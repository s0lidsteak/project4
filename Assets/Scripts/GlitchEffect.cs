using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// OPTIONAL. Screen glitch when the player dies.
// Put on a Global Volume (Weight 0) with Chromatic Aberration, Lens Distortion and Film Grain overrides.
public class GlitchEffect : MonoBehaviour {
    public static GlitchEffect I;
    public float endWeight = 0.6f;
    Volume vol;

    void Awake() {
        I = this;
        vol = GetComponent<Volume>();
        if (vol) vol.weight = 0;
    }

    public void Play(float duration = 1f) {
        if (vol) StartCoroutine(Glitch(duration));
    }

    IEnumerator Glitch(float duration) {
        float end = Time.unscaledTime + duration;
        while (Time.unscaledTime < end) {
            vol.weight = Random.value > 0.3f ? 1f : 0f;   // flicker on/off
            yield return new WaitForSecondsRealtime(0.05f);
        }
        vol.weight = endWeight;   // stay a bit glitchy on the Game Over screen
    }
}
