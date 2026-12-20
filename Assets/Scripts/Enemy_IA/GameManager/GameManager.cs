
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Interfaz de derrota")]
    public GameObject gameOverPanel;
    public GameObject hud;

    private bool gameEnded = false;

    void Awake()
    {
        // Configuramos el Singleton.
        instance = this;
    }

    void Start()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
        if (hud != null)
            hud.SetActive(true);
    }

    public void BeginRun()
    {
        gameEnded = false;
        Time.timeScale = 1f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
        if (hud != null)
            hud.SetActive(true);
    }

    public void GameOver()
    {
        if (gameEnded)
            return;

        gameEnded = true;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
        if (hud != null)
            hud.SetActive(false);

        GameUIController uiController = FindFirstObjectByType<GameUIController>();
        if (uiController != null)
            uiController.ShowGameOver();
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        GameUIController uiController = FindFirstObjectByType<GameUIController>();
        if (uiController != null)
        {
            uiController.RestartGame();
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        // Cerramos el juego.
        Application.Quit();
    }
}
