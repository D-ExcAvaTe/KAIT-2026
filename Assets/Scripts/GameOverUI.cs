using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ═════════════════════════════════════════════════════════════════════════════
// GameOverUI - Works with EXISTING GameStateManager
//
// Listens to GameStateManager.OnPhaseChanged event
// Shows appropriate UI for Victory or GameOver phases
// ═════════════════════════════════════════════════════════════════════════════

public class GameOverUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject m_gameOverPanel;
    [SerializeField] private TextMeshProUGUI m_titleText;
    [SerializeField] private TextMeshProUGUI m_messageText;
    [SerializeField] private Button m_restartButton;
    [SerializeField] private Button m_mainMenuButton;
    [SerializeField] private Button m_quitButton;
    
    [Header("Messages")]
    [SerializeField] private string m_gameOverTitle = "GAME OVER";
    [SerializeField] private string m_gameOverMessage = "Your base was destroyed!";
    [SerializeField] private string m_victoryTitle = "VICTORY!";
    [SerializeField] private string m_victoryMessage = "All waves defeated!";
    
    // ─────────────────────────────────────────────────────────────────────────
    
    private void Awake()
    {
        if (m_restartButton != null)
            m_restartButton.onClick.AddListener(OnRestartClicked);
        
        if (m_mainMenuButton != null)
            m_mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        
        if (m_quitButton != null)
            m_quitButton.onClick.AddListener(OnQuitClicked);
        
        // Hide panel initially
        if (m_gameOverPanel != null)
            m_gameOverPanel.SetActive(false);
    }
    
    private void Start()
    {
        // ✅ Subscribe to EXISTING GameStateManager events
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.OnPhaseChanged += OnPhaseChanged;
        }
        else
        {
            Debug.LogWarning("[GameOverUI] GameStateManager not found!");
        }
    }
    
    private void OnDestroy()
    {
        // Unsubscribe from events
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.OnPhaseChanged -= OnPhaseChanged;
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Event Handler
    // ─────────────────────────────────────────────────────────────────────────
    
    private void OnPhaseChanged(GamePhase phase)
    {
        switch (phase)
        {
            case GamePhase.GameOver:
                ShowGameOver();
                break;
            
            case GamePhase.Victory:
                ShowVictory();
                break;
            
            default:
                // Hide UI for other phases
                Hide();
                break;
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Display Functions
    // ─────────────────────────────────────────────────────────────────────────
    
    private void ShowGameOver()
    {
        Show(m_gameOverTitle, m_gameOverMessage);
    }
    
    private void ShowVictory()
    {
        Show(m_victoryTitle, m_victoryMessage);
    }
    
    private void Show(string title, string message)
    {
        if (m_gameOverPanel != null)
            m_gameOverPanel.SetActive(true);
        
        if (m_titleText != null)
            m_titleText.text = title;
        
        if (m_messageText != null)
            m_messageText.text = message;
        
        
        // Pause game (optional - existing GameStateManager doesn't do this)
        // Time.timeScale = 0f;
    }
    
    private void Hide()
    {
        if (m_gameOverPanel != null)
            m_gameOverPanel.SetActive(false);
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Button Handlers
    // ─────────────────────────────────────────────────────────────────────────
    
    private void OnRestartClicked()
    {
        // Reset time scale
        Time.timeScale = 1f;
        
        if (SceneLoader.Instance != null)
        {
            SceneLoader.Instance.ReloadCurrentScene();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }
    
    private void OnMainMenuClicked()
    {
        // Reset time scale
        Time.timeScale = 1f;
        
        if (SceneLoader.Instance != null)
        {
            SceneLoader.Instance.LoadMainMenu();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
    }
    
    private void OnQuitClicked()
    {
        if (SceneLoader.Instance != null)
        {
            SceneLoader.Instance.QuitGame();
        }
        else
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}