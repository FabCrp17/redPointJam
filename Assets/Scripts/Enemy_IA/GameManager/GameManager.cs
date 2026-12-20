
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
        // Ocultamos la pantalla de derrota al iniciar.
        gameOverPanel.SetActive(false);
        hud.SetActive(true);

        Time.timeScale = 1f;
    }

    public void GameOver()
    {
        if (gameEnded)
            return;

        gameEnded = true;

        // Mostramos la pantalla de derrota.
        gameOverPanel.SetActive(true);
        hud.SetActive(false);

        // Pausamos el juego.
        //Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        // Restauramos el tiempo.
        Time.timeScale = 1f;

        // Recargamos la escena actual.
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    public void QuitGame()
    {
        // Cerramos el juego.
        Application.Quit();
    }
}
