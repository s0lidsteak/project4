using UnityEngine;

// Goes on the Player, every enemy, every boss turret, and the boss core.
public class Health : MonoBehaviour {
    public int maxHP = 3;
    public int scoreValue = 10;
    public bool isPlayer;
    public bool isBossCore;
    public bool invincible;                 // set by the dash; leave unchecked
    public GameObject deathEffect;          // explosion prefab (optional)
    public float deathShake = 0.3f;         // camera shake on death (0 = none)

    int hp;
    public int Current => hp;
    public float Percent => maxHP > 0 ? (float)hp / maxHP : 0f;

    void Awake() { hp = maxHP; }

    public void TakeDamage(int d) {
        if (invincible || hp <= 0) return;
        hp -= d;

        if (hp > 0) {
            if (isPlayer && CameraFollow.I) CameraFollow.I.Shake(0.15f, 0.15f);   // small hit shake
            return;
        }

        if (GameManager.I) {
            if (isPlayer) GameManager.I.GameOver();
            else GameManager.I.AddScore(scoreValue);
            if (isBossCore) GameManager.I.Win();
        }

        if (isPlayer && GlitchEffect.I) GlitchEffect.I.Play();
        if (CameraFollow.I && deathShake > 0) CameraFollow.I.Shake(deathShake, 0.3f);
        if (deathEffect) Instantiate(deathEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
