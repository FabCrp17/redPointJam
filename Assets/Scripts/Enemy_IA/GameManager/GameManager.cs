using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Interfaz de derrota")]
    public GameObject gameOverPanel;

    private bool gameEnded;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void Start()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    public void BeginRun()
    {
        gameEnded = false;
        Time.timeScale = 1f;
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    public void GameOver()
    {
        if (gameEnded)
        {
            return;
        }

        gameEnded = true;
        Time.timeScale = 0f;
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        GameUIController uiController = FindFirstObjectByType<GameUIController>();
        if (uiController == null)
        {
            Debug.LogError("Game Over was triggered but no GameUIController is present in the scene.", this);
            return;
        }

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

        LoadCurrentScene();
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }

    private void LoadCurrentScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }



}
