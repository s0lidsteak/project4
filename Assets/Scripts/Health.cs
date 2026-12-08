using UnityEngine;

public class Health : MonoBehaviour {
    public int maxHP = 3;
    public int scoreValue = 10;
    public bool isPlayer, isBossCore;
    public bool invincible;
    public GameObject deathEffect;
    int hp;

    public int Current => hp;

    void Awake() { hp = maxHP; }

    public void TakeDamage(int d) {
        if (invincible) return;
        hp -= d;
        if (hp > 0) return;

        if (isPlayer) GameManager.I.GameOver();
        else GameManager.I.AddScore(scoreValue);
        if (isBossCore) GameManager.I.Win();

        if (deathEffect) Instantiate(deathEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}