using UnityEngine;
using UnityEngine.UI;

// UI health bar for the Player or the Boss Core.
// Structure:  Bar (background Image, this script)
//             ├── DamageTrail (Image, Filled Horizontal, light color)  <- optional, shrinks a moment after a hit
//             └── Fill        (Image, Filled Horizontal)               <- the real health
public class HealthBar : MonoBehaviour {
    public Health target;
    public Image fill;
    public Image damageTrail;               // optional
    public bool hideWhenDead = true;
    public bool trackPlayer = false;        // player bar: always follows the object tagged "Player"

    [Header("Color")]
    public bool useColorGradient = true;    // green -> yellow -> red as health drops (turn off for a single-color boss bar)
    public Color fullColor = new Color(0.2f, 0.9f, 0.3f);
    public Color midColor = new Color(1f, 0.85f, 0.2f);
    public Color lowColor = new Color(1f, 0.2f, 0.2f);

    [Header("Animation")]
    public float fillSpeed = 12f;           // how fast the bar drops to the new value
    public float trailDelay = 0.4f;         // pause before the damage trail starts shrinking
    public float trailSpeed = 1.5f;         // how fast the damage trail catches up
    public bool pulseWhenLow = true;        // fill flashes below 25%

    float lastPercent = 1f, trailTimer;

    void OnEnable() {
        if (!target) return;
        lastPercent = target.Percent;
        if (fill) fill.fillAmount = lastPercent;
        if (damageTrail) damageTrail.fillAmount = lastPercent;
    }

    void Update() {
        if (!fill) return;

        if (trackPlayer && !target) {
            GameObject playerObj = GameObject.FindWithTag("Player");      // re-find the real player if we lost it
            if (playerObj) {
                target = playerObj.GetComponent<Health>();
                if (!target) target = playerObj.GetComponentInChildren<Health>();
            }
        }

        if (!target) {
            if (hideWhenDead) gameObject.SetActive(false);
            else fill.fillAmount = 0;
            return;
        }

        float p = target.Percent;
        if (p < lastPercent) trailTimer = trailDelay;      // just got hit
        lastPercent = p;

        fill.fillAmount = Mathf.Lerp(fill.fillAmount, p, fillSpeed * Time.deltaTime);

        if (useColorGradient) {
            Color c = p > 0.5f
                ? Color.Lerp(midColor, fullColor, (p - 0.5f) * 2f)
                : Color.Lerp(lowColor, midColor, p * 2f);
            if (pulseWhenLow && p < 0.25f)
                c = Color.Lerp(c, Color.white, Mathf.PingPong(Time.time * 4f, 0.6f));
            fill.color = c;
        }

        if (damageTrail) {
            if (trailTimer > 0) trailTimer -= Time.deltaTime;
            else damageTrail.fillAmount = Mathf.MoveTowards(damageTrail.fillAmount, fill.fillAmount, trailSpeed * Time.deltaTime);
            if (damageTrail.fillAmount < fill.fillAmount) damageTrail.fillAmount = fill.fillAmount;
        }
    }
}