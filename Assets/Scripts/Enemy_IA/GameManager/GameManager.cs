
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Interfaz de derrota")]
    public GameObject gameOverPanel;
    public GameObject hud;

    private bool gameEnded = false;
    public bool IsRunActive { get; private set; }

    void Awake()
    {
        instance = this;
        IsRunActive = false;
    }

    void Start()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
        if (hud != null)
            hud.SetActive(false);
    }

    public void BeginRun()
    {
        gameEnded = false;
        IsRunActive = true;
        Time.timeScale = 1f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
        if (hud != null)
            hud.SetActive(true);
    }

    public void StopRun()
    {
        IsRunActive = false;
    }

    public void GameOver()
    {
        if (gameEnded)
            return;

        gameEnded = true;
        StopRun();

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
