using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// ═════════════════════════════════════════════════════════════════════════════
// SceneLoader - Singleton for managing scene transitions
//
// Provides fade transitions and loading screens
// Persists across scenes (DontDestroyOnLoad)
// ═════════════════════════════════════════════════════════════════════════════

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }
    
    [Header("Transition Settings")]
    [SerializeField] private float m_fadeDuration = 0.5f;
    [SerializeField] private bool m_useLoadingScreen = false;
    
    [Header("Optional: Loading Screen UI")]
    [SerializeField] private GameObject m_loadingScreenPanel;
    [SerializeField] private CanvasGroup m_fadeCanvasGroup;
    
    private bool _isLoading = false;
    
    // ─────────────────────────────────────────────────────────────────────────
    
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        // Hide loading screen initially
        if (m_loadingScreenPanel != null)
            m_loadingScreenPanel.SetActive(false);
        
        if (m_fadeCanvasGroup != null)
            m_fadeCanvasGroup.alpha = 0f;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Public API - Scene Loading
    // ─────────────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Load scene by name
    /// </summary>
    public void LoadScene(string sceneName)
    {
        if (_isLoading)
        {
            Debug.LogWarning("[SceneLoader] Already loading a scene!");
            return;
        }
        
        StartCoroutine(LoadSceneCoroutine(sceneName));
    }
    
    /// <summary>
    /// Load scene by build index
    /// </summary>
    public void LoadScene(int sceneIndex)
    {
        if (_isLoading)
        {
            Debug.LogWarning("[SceneLoader] Already loading a scene!");
            return;
        }
        
        StartCoroutine(LoadSceneCoroutine(sceneIndex));
    }
    
    /// <summary>
    /// Reload current scene
    /// </summary>
    public void ReloadCurrentScene()
    {
        LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    
    /// <summary>
    /// Load main menu (assumes scene index 0)
    /// </summary>
    public void LoadMainMenu()
    {
        LoadScene(0);
    }
    
    /// <summary>
    /// Quit application
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("[SceneLoader] Quitting game...");
        
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Coroutines
    // ─────────────────────────────────────────────────────────────────────────
    
    private IEnumerator LoadSceneCoroutine(string sceneName)
    {
        _isLoading = true;
        
        // Reset time scale (in case game was paused)
        Time.timeScale = 1f;
        
        // Fade out
        yield return StartCoroutine(FadeOut());
        
        // Show loading screen
        if (m_useLoadingScreen && m_loadingScreenPanel != null)
            m_loadingScreenPanel.SetActive(true);
        
        // Load scene asynchronously
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;
        
        // Wait for scene to load
        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }
        
        // Small delay for loading screen visibility
        yield return new WaitForSecondsRealtime(0.5f);
        
        // Activate scene
        asyncLoad.allowSceneActivation = true;
        
        // Wait for scene activation
        while (!asyncLoad.isDone)
        {
            yield return null;
        }
        
        // Hide loading screen
        if (m_loadingScreenPanel != null)
            m_loadingScreenPanel.SetActive(false);
        
        // Fade in
        yield return StartCoroutine(FadeIn());
        
        _isLoading = false;
    }
    
    private IEnumerator LoadSceneCoroutine(int sceneIndex)
    {
        _isLoading = true;
        
        // Reset time scale
        Time.timeScale = 1f;
        
        // Fade out
        yield return StartCoroutine(FadeOut());
        
        // Show loading screen
        if (m_useLoadingScreen && m_loadingScreenPanel != null)
            m_loadingScreenPanel.SetActive(true);
        
        // Load scene asynchronously
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneIndex);
        asyncLoad.allowSceneActivation = false;
        
        // Wait for scene to load
        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }
        
        // Small delay
        yield return new WaitForSecondsRealtime(0.5f);
        
        // Activate scene
        asyncLoad.allowSceneActivation = true;
        
        // Wait for activation
        while (!asyncLoad.isDone)
        {
            yield return null;
        }
        
        // Hide loading screen
        if (m_loadingScreenPanel != null)
            m_loadingScreenPanel.SetActive(false);
        
        // Fade in
        yield return StartCoroutine(FadeIn());
        
        _isLoading = false;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Fade Effects
    // ─────────────────────────────────────────────────────────────────────────
    
    private IEnumerator FadeOut()
    {
        if (m_fadeCanvasGroup == null) yield break;
        
        float elapsed = 0f;
        
        while (elapsed < m_fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            m_fadeCanvasGroup.alpha = Mathf.Clamp01(elapsed / m_fadeDuration);
            yield return null;
        }
        
        m_fadeCanvasGroup.alpha = 1f;
    }
    
    private IEnumerator FadeIn()
    {
        if (m_fadeCanvasGroup == null) yield break;
        
        float elapsed = 0f;
        
        while (elapsed < m_fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            m_fadeCanvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / m_fadeDuration);
            yield return null;
        }
        
        m_fadeCanvasGroup.alpha = 0f;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Utility
    // ─────────────────────────────────────────────────────────────────────────
    
    public bool IsLoading()
    {
        return _isLoading;
    }
}
