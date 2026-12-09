using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Score, on-screen messages, title screen, game over / win, restart.
// Controls: Space/Enter = start from title, R = restart after game over/win, Esc = quit (in a build).
public class GameManager : MonoBehaviour {
    public static GameManager I;
    static bool introSeen;

    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI messageText;
    public GameObject titlePanel;           // backstory / "press SPACE to start" screen (optional)

    int score;
    bool over, waitingToStart;

    public bool IsPlaying => !over && !waitingToStart;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { introSeen = false; }

    void Awake() {
        I = this;

        if (titlePanel && !introSeen) {
            titlePanel.SetActive(true);
            waitingToStart = true;
            Time.timeScale = 0;
        } else {
            if (titlePanel) titlePanel.SetActive(false);
            Time.timeScale = 1;
        }

        if (messageText) messageText.text = "";
        UpdateScore();
    }

    void Update() {
        if (waitingToStart && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) {
            waitingToStart = false;
            introSeen = true;
            if (titlePanel) titlePanel.SetActive(false);
            Time.timeScale = 1;
        }

        if (over && Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        if (Input.GetKeyDown(KeyCode.Escape))
            Application.Quit();
    }

    public void AddScore(int s) {
        score += s;
        UpdateScore();
    }

    void UpdateScore() {
        if (scoreText) scoreText.text = "Score: " + score;
    }

    public void Announce(string m) {
        if (over || !messageText) return;
        messageText.text = m;
        CancelInvoke(nameof(ClearMsg));
        Invoke(nameof(ClearMsg), 2f);
    }

    void ClearMsg() {
        if (!over && messageText) messageText.text = "";
    }

    // Delayed so the explosion can play before time freezes
    public void GameOver() { Invoke(nameof(ShowGameOver), 1.5f); }
    public void Win()      { Invoke(nameof(ShowWin), 2f); }

    void ShowGameOver() { End("GAME OVER\nPress R to restart"); }
    void ShowWin()      { End("Press R to play again"); }

    void End(string m) {
        over = true;
        CancelInvoke(nameof(ClearMsg));
        if (messageText) messageText.text = m;
        Time.timeScale = 0;
    }
}