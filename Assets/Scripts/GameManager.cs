using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static bool IsGameOver { get; private set; }
    public static bool IsPaused { get; private set; }
    [SerializeField] private int targetScore = 30;
    [SerializeField] private int enemiesRequired = 3;
    [SerializeField] private float timeLimit = 180f;
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text scoreText, targetText, timerText, enemyText, stateText;
    [SerializeField] private Button restartButton;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton, mainMenuButton;
    private int score, defeatedEnemies;
    private float timeRemaining;
    private bool ended, paused;

    private void Awake()
    {
        Instance = this;
        IsGameOver = false;
        IsPaused = false;
        paused = false;
        Time.timeScale = 1f;
        timeRemaining = timeLimit;
    }
    private void Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (targetText != null) targetText.text = "HEDEF  " + targetScore;
        if (restartButton != null) restartButton.onClick.AddListener(RestartLevel);
        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        RefreshHud();
        if (stateText != null) stateText.gameObject.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R) && ended) { RestartLevel(); return; }
        if (ended) return;
        if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
        if (paused) return;
        timeRemaining -= Time.deltaTime;
        if (timerText != null) timerText.text = "SÜRE  " + Mathf.CeilToInt(Mathf.Max(0f, timeRemaining));
        if (timeRemaining <= 0f) EndGame(false, "GAME OVER\nSüre doldu!");
    }
    public void AddScore(int amount)
    {
        if (ended) return;
        score = Mathf.Max(0, score + amount);
        RefreshHud();
        CheckVictory();
    }
    public void RegisterEnemyDefeated()
    {
        if (ended) return;
        defeatedEnemies++;
        RefreshHud();
        CheckVictory();
    }
    public void TogglePause()
    {
        if (ended) return;
        paused = !paused;
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
        if (pausePanel != null) pausePanel.SetActive(paused);
    }
    public void ResumeGame()
    {
        if (!paused) return;
        TogglePause();
    }
    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        SceneManager.LoadScene("MainMenu");
    }
    private void CheckVictory()
    {
        if (score >= targetScore && defeatedEnemies >= enemiesRequired) EndGame(true, "VICTORY\nBölüm tamamlandı!");
    }
    private void RefreshHud()
    {
        if (scoreText != null) scoreText.text = "SKOR  " + score;
        if (enemyText != null) enemyText.text = "HEDEFLER  " + Mathf.Min(defeatedEnemies, enemiesRequired) + "/" + enemiesRequired;
    }
    private void ShowState(string message)
    {
        if (stateText == null) return;
        stateText.text = message;
        stateText.gameObject.SetActive(true);
    }
    public void EndGame(bool victory, string message)
    {
        if (ended) return;
        ended = true;
        IsGameOver = true;
        paused = false;
        IsPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (player != null) player.SetInputEnabled(false);
        if (restartButton != null) restartButton.gameObject.SetActive(true);
        ShowState(message + "\nR tuşu veya Restart ile yeniden başla");
        if (victory)
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            if (next < SceneManager.sceneCountInBuildSettings)
            {
                ShowState("VICTORY!\nSonraki bölüme geçiliyor...");
                StartCoroutine(LoadNextLevel(next));
            }
            else ShowState("VICTORY! TÜM BÖLÜMLER TAMAMLANDI\nR tuşu veya Restart ile yeniden başla");
        }
    }
    private System.Collections.IEnumerator LoadNextLevel(int buildIndex)
    {
        yield return new WaitForSecondsRealtime(1.8f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(buildIndex);
    }
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        IsGameOver = false;
        IsPaused = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
