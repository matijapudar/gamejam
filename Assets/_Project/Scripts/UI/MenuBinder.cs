using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Pali/gasi panele koje je napravio UI dizajner u zavisnosti od stanja igre
/// i povezuje dugmice sa GameManager-om. Sve reference su opcione.
/// </summary>
public class MenuBinder : MonoBehaviour
{
    [Header("Paneli")]
    [SerializeField] GameObject titlePanel;
    [SerializeField] GameObject winPanel;
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] GameObject hudRoot;            // HUD sakriven na naslovnom ekranu

    [Header("Tekstovi na panelima")]
    [SerializeField] TMP_Text winScoreText;
    [SerializeField] TMP_Text gameOverScoreText;
    [SerializeField] TMP_Text gameOverHighText;
    [SerializeField] TMP_Text nextLevelText;

    [Header("Dugmici")]
    [SerializeField] Button startButton;
    [SerializeField] Button nextLevelButton;
    [SerializeField] Button retryButton;
    [SerializeField] Button menuButton;
    [SerializeField] Button gameOverMenuButton;

    void Awake()
    {
        if (startButton != null) startButton.onClick.AddListener(OnStart);
        if (nextLevelButton != null) nextLevelButton.onClick.AddListener(OnNext);
        if (retryButton != null) retryButton.onClick.AddListener(OnRetry);
        if (menuButton != null) menuButton.onClick.AddListener(OnMenu);
        if (gameOverMenuButton != null) gameOverMenuButton.onClick.AddListener(OnMenu);
    }

    void OnEnable() { GameEvents.GameStateChanged += OnState; }
    void OnDisable() { GameEvents.GameStateChanged -= OnState; }

    void OnState(GameState s)
    {
        if (titlePanel != null) titlePanel.SetActive(s == GameState.Title);
        if (winPanel != null) winPanel.SetActive(s == GameState.Win);
        if (gameOverPanel != null) gameOverPanel.SetActive(s == GameState.GameOver);
        if (hudRoot != null) hudRoot.SetActive(s != GameState.Title);

        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        if (s == GameState.Win)
        {
            if (winScoreText != null) winScoreText.text = "Score: " + gm.Score;
            if (nextLevelText != null) nextLevelText.text = "Level " + (GameManager.Level + 1);
        }
        else if (s == GameState.GameOver)
        {
            if (gameOverScoreText != null) gameOverScoreText.text = "Score: " + gm.Score;
            if (gameOverHighText != null) gameOverHighText.text = "Best: " + gm.HighScore;
        }
    }

    void OnStart() { if (GameManager.Instance != null) GameManager.Instance.StartGame(); }
    void OnNext() { if (GameManager.Instance != null) GameManager.Instance.NextLevel(); }
    void OnRetry() { if (GameManager.Instance != null) GameManager.Instance.Restart(); }
    void OnMenu() { if (GameManager.Instance != null) GameManager.Instance.BackToTitle(); }
}
