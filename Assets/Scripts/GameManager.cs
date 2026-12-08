using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour {
    public static GameManager I;
    public TextMeshProUGUI scoreText, messageText;
    int score;
    bool over;

    void Awake() { I = this; Time.timeScale = 1; }

    public void AddScore(int s) {
        score += s;
        if (scoreText) scoreText.text = "Score: " + score;
    }

    public void GameOver() { End("GAME OVER - press R"); }
    public void Win() { End("YOU WIN - press R"); }

    void End(string m) {
        over = true;
        if (messageText) messageText.text = m;
        Time.timeScale = 0;
    }

    void Update() {
        if (over && Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}