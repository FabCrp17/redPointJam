using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameUIController : MonoBehaviour
{
    private static bool startImmediatelyAfterReload;
    private static readonly Color32 DarkRed = new Color32(0x52, 0x06, 0x06, 0xFF);
    private static readonly Color32 LightText = new Color32(0xE5, 0xE5, 0xE5, 0xFF);

    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject scoreHud;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text finalScoreLabelText;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_FontAsset titleFont;
    [SerializeField] private TMP_FontAsset buttonFont;
    [SerializeField] private Sprite selectedButtonSprite;
    [SerializeField] private float distancePerPoint = 5f;

    private PuppetRunner puppetRunner;
    private NetworkSessionController networkSessionController;
    private int displayedScore;
    private bool gameStarted;
    private bool isPaused;

    private void Awake()
    {
        FindSceneReferences();
    }

    private void Start()
    {
        if (GameManager.instance == null)
        {
            Debug.LogError("GameUIController requires a GameManager in the scene.", this);
            enabled = false;
            return;
        }

        if (puppetRunner == null)
        {
            puppetRunner = FindFirstObjectByType<PuppetRunner>();
        }

        networkSessionController = FindFirstObjectByType<NetworkSessionController>();
        if (networkSessionController == null)
        {
            Debug.LogError("NetworkSessionController is missing from the scene.", this);
            enabled = false;
            return;
        }

        if (!ValidateSceneReferences())
        {
            enabled = false;
            return;
        }

        ConfigurePanelTypography();
        BindButtons(mainMenuPanel.transform);
        BindButtons(pausePanel.transform);
        ConfigureGameOverButtons();

        bool startImmediately = startImmediatelyAfterReload;
        startImmediatelyAfterReload = false;
        if (networkSessionController.IsNetworkSessionActive)
        {
            NetworkPuppetSync puppetSync = FindFirstObjectByType<NetworkPuppetSync>();
            if (puppetSync != null && puppetSync.IsSpawned && puppetSync.IsRunStarted)
            {
                StartGame();
            }
            else if (puppetRunner != null && puppetRunner.IsNetworkSession)
            {
                ShowLobby("LOBBY\nWAITING FOR PLAYERS", networkSessionController.IsHost);
            }
            else
            {
                ShowMainMenu();
            }
        }
        else if (startImmediately)
        {
            StartGame();
        }
        else
        {
            ShowMainMenu();
        }
    }

    private void Update()
    {
        if (!gameStarted)
        {
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        if (!isPaused && puppetRunner != null)
        {
            int score = Mathf.FloorToInt(puppetRunner.DistanceTravelled / Mathf.Max(distancePerPoint, 0.01f));
            if (score != displayedScore)
            {
                displayedScore = score;
                scoreText.text = displayedScore.ToString();
            }

            if (puppetRunner.IsDead)
            {
                if (networkSessionController.IsNetworkSessionActive && !networkSessionController.IsHost)
                {
                    GameManager.instance.StopRun();
                    ShowWaitingForHost();
                }
                else
                {
                    GameManager.instance.GameOver();
                }
            }
        }
    }

    public void ShowLobby(string playerList, bool isHost)
    {
        NetworkPuppetSync puppetSync = FindFirstObjectByType<NetworkPuppetSync>();
        if (puppetSync != null && puppetSync.IsSpawned && puppetSync.IsRunStarted)
        {
            StartGame();
            return;
        }

        gameStarted = false;
        isPaused = false;
        if (GameManager.instance != null)
        {
            GameManager.instance.StopRun();
        }

        Time.timeScale = 1f;
        mainMenuPanel.SetActive(true);
        pausePanel.SetActive(false);
        scoreHud.SetActive(false);
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        TMP_Text title = mainMenuPanel.GetComponentInChildren<TMP_Text>(true);
        if (title != null)
        {
            title.text = isHost ? playerList : playerList + "\nWAITING FOR HOST";
            title.fontSize = 34f;
        }

        foreach (Button button in mainMenuPanel.GetComponentsInChildren<Button>(true))
        {
            string buttonName = NormalizeButtonName(button.gameObject.name);
            if (buttonName == "HOSTGAME" || buttonName == "PLAY")
            {
                button.gameObject.SetActive(isHost);
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null && isHost)
                {
                    label.text = "START GAME";
                }
            }
            else if (buttonName == "JOINGAME")
            {
                button.gameObject.SetActive(false);
            }
        }
    }

    public void ShowWaitingForHost()
    {
        gameStarted = false;
        isPaused = false;
        pausePanel.SetActive(false);
        scoreHud.SetActive(false);
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        mainMenuPanel.SetActive(true);
        Image background = mainMenuPanel.GetComponent<Image>();
        if (background != null)
        {
            Color color = background.color;
            color.a = 0.72f;
            background.color = color;
        }

        TMP_Text title = mainMenuPanel.GetComponentInChildren<TMP_Text>(true);
        if (title != null)
        {
            title.text = "GAME OVER\nWAITING FOR HOST";
            title.fontSize = 48f;
            title.alignment = TextAlignmentOptions.Center;
            title.rectTransform.anchoredPosition = Vector2.zero;
        }

        foreach (Button button in mainMenuPanel.GetComponentsInChildren<Button>(true))
        {
            button.gameObject.SetActive(false);
        }
    }

    public void StartGame()
    {
        if (GameManager.instance == null)
        {
            Debug.LogError("Cannot start the game because GameManager is missing from the scene.", this);
            return;
        }

        GameManager.instance.BeginRun();
        if (gameStarted)
        {
            return;
        }

        gameStarted = true;
        isPaused = false;
        Image menuBackground = mainMenuPanel.GetComponent<Image>();
        if (menuBackground != null)
        {
            Color color = menuBackground.color;
            color.a = 1f;
            menuBackground.color = color;
        }
        mainMenuPanel.SetActive(false);
        pausePanel.SetActive(false);
        scoreHud.SetActive(true);
        displayedScore = 0;
        scoreText.text = "0";
    }

    public void ShowGameOver()
    {
        gameStarted = false;
        isPaused = false;
        pausePanel.SetActive(false);
        scoreHud.SetActive(false);
        if (gameOverPanel == null)
        {
            Debug.LogError("Game Over Panel is not assigned in the UI controller.", this);
            return;
        }

        gameOverPanel.SetActive(true);
        mainMenuPanel.SetActive(false);
        Transform animatedPanel = gameOverPanel.transform.Find("GameOverPanel");
        if (animatedPanel != null)
        {
            animatedPanel.gameObject.SetActive(true);
        }

        SetFinalScoreVisible(false);
        Animator animator = gameOverPanel.GetComponent<Animator>();
        int gameOverState = Animator.StringToHash("Base Layer.Gameover");
        if (animator != null && animator.runtimeAnimatorController != null &&
            animator.HasState(0, gameOverState))
        {
            animator.enabled = true;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.Rebind();
            animator.Play(gameOverState, 0, 0f);
            animator.Update(0f);
            StartCoroutine(ShowFinalScoreAfterJumpscare(animator));
        }
        else
        {
            Debug.LogWarning("Game-over animation state 'Base Layer.Gameover' is unavailable; showing the death menu without it.", this);
            SetFinalScoreVisible(true);
        }

        ConfigureGameOverButtons();
        if (finalScoreText != null)
        {
            finalScoreText.text = puppetRunner == null
                ? displayedScore.ToString()
                : Mathf.FloorToInt(puppetRunner.DistanceTravelled / Mathf.Max(distancePerPoint, 0.01f)).ToString();
        }
    }

    public void RestartGame()
    {
        if (networkSessionController.RestartNetworkSession())
        {
            return;
        }

        startImmediatelyAfterReload = true;
        LoadCurrentScene();
    }

    public void ReturnToMainMenu()
    {
        startImmediatelyAfterReload = false;
        networkSessionController.LeaveSession();
        LoadCurrentScene();
    }

    public void PauseGame()
    {
        if (!gameStarted || isPaused)
        {
            return;
        }

        isPaused = true;
        if (!networkSessionController.IsNetworkSessionActive)
        {
            Time.timeScale = 0f;
        }

        pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        if (!isPaused)
        {
            return;
        }

        isPaused = false;
        if (!networkSessionController.IsNetworkSessionActive)
        {
            Time.timeScale = 1f;
        }

        pausePanel.SetActive(false);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }

    public void BakeInterfaceForEditor(GameObject existingGameOverPanel)
    {
        FindSceneReferences();
        gameOverPanel = existingGameOverPanel;
        if (gameOverPanel != null && gameOverPanel.transform.parent != transform)
        {
            gameOverPanel.transform.SetParent(transform, false);
            StretchToParent(gameOverPanel.GetComponent<RectTransform>());
        }

        if (mainMenuPanel == null || pausePanel == null || scoreHud == null || scoreText == null)
        {
            Debug.LogError("The scene Canvas must contain RuntimeGameUI with MainMenuPanel, PausePanel and ScoreHud.", this);
            return;
        }

        FindTextReferences();
        ConfigurePanelTypography();
        BindButtons(mainMenuPanel.transform);
        BindButtons(pausePanel.transform);
        ConfigureGameOverButtons();
    }

    private void FindSceneReferences()
    {
        mainMenuPanel = FindChild("MainMenuPanel");
        pausePanel = FindChild("PausePanel");
        scoreHud = FindChild("ScoreHud");
        gameOverPanel = GameManager.instance != null ? GameManager.instance.gameOverPanel : FindChild("Gameover");
        FindTextReferences();
        titleFont = Resources.Load<TMP_FontAsset>("UI/Fonts/Foul Fiend SDF");
        buttonFont = Resources.Load<TMP_FontAsset>("UI/Fonts/Forum-Regular SDF");
        selectedButtonSprite = Resources.Load<Sprite>("UI/Boton_Seleccionado");
    }

    private GameObject FindChild(string childName)
    {
        Transform child = transform.Find(childName);
        return child != null ? child.gameObject : null;
    }

    private void FindTextReferences()
    {
        if (scoreHud != null)
        {
            Transform score = scoreHud.transform.Find("ScoreText");
            scoreText = score != null ? score.GetComponent<TMP_Text>() : null;
        }

        if (gameOverPanel != null)
        {
            Transform finalScoreLabel = gameOverPanel.transform.Find("GameOverPanel/FinalScoreLabel");
            finalScoreLabelText = finalScoreLabel != null ? finalScoreLabel.GetComponent<TMP_Text>() : null;
            Transform finalScore = gameOverPanel.transform.Find("GameOverPanel/FinalScoreValue");
            finalScoreText = finalScore != null ? finalScore.GetComponent<TMP_Text>() : null;
        }
    }

    private IEnumerator ShowFinalScoreAfterJumpscare(Animator animator)
    {
        yield return null;
        while (animator != null && animator.enabled && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            yield return null;
        }

        SetFinalScoreVisible(true);
    }

    private void SetFinalScoreVisible(bool visible)
    {
        if (finalScoreLabelText != null)
        {
            finalScoreLabelText.enabled = visible;
        }

        if (finalScoreText != null)
        {
            finalScoreText.enabled = visible;
        }
    }

    private bool ValidateSceneReferences()
    {
        if (mainMenuPanel == null || pausePanel == null || scoreHud == null || scoreText == null)
        {
            Debug.LogError("The baked UI hierarchy is incomplete. Use Tools > Spider Runner > Bake UI Into Scene.", this);
            return false;
        }

        return true;
    }

    private void ShowMainMenu()
    {
        gameStarted = false;
        isPaused = false;
        bool networkSessionActive = networkSessionController != null &&
            networkSessionController.IsNetworkSessionActive;
        Time.timeScale = networkSessionActive ? 1f : 0f;
        mainMenuPanel.SetActive(true);
        pausePanel.SetActive(false);
        scoreHud.SetActive(false);
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    private void LoadCurrentScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void BindButtons(Transform panel)
    {
        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
        {
            button.onClick.RemoveAllListeners();
            string buttonName = NormalizeButtonName(button.gameObject.name);
            switch (buttonName)
            {
                case "PLAY":
                case "HOSTGAME":
                    button.onClick.AddListener(networkSessionController.StartOrBeginSession);
                    break;
                case "JOINGAME":
                    button.onClick.AddListener(networkSessionController.JoinHost);
                    break;
                case "RESUME":
                case "CONTINUE":
                    button.onClick.AddListener(ResumeGame);
                    break;
                case "MAINMENU":
                    button.onClick.AddListener(ReturnToMainMenu);
                    break;
                case "EXIT":
                    button.onClick.AddListener(QuitGame);
                    break;
                case "LEAVE":
                    button.onClick.AddListener(networkSessionController.LeaveSession);
                    break;
                case "EXITGAME":
                    button.onClick.AddListener(QuitGame);
                    break;
            }

            ConfigureButtonHover(button);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                ConfigureButtonLabel(label, panel.gameObject == mainMenuPanel ? 50f : 28f, DarkRed, buttonFont);
                MenuButtonVisual visual = button.GetComponent<MenuButtonVisual>();
                if (visual == null)
                {
                    visual = button.gameObject.AddComponent<MenuButtonVisual>();
                }
                visual.Initialize(label, LightText);
            }
        }
    }

    private static string NormalizeButtonName(string buttonName)
    {
        return buttonName.Replace(" ", string.Empty).Replace("_", string.Empty).ToUpperInvariant();
    }

    private void ConfigureGameOverButtons()
    {
        if (gameOverPanel == null)
        {
            return;
        }

        if (finalScoreLabelText != null)
        {
            ConfigureButtonLabel(finalScoreLabelText, 42f, LightText, buttonFont, 10f);
            RectTransform labelRect = finalScoreLabelText.rectTransform;
            labelRect.sizeDelta = new Vector2(800f, 70f);
            labelRect.anchoredPosition = new Vector2(0f, 145f);
        }
        if (finalScoreText != null)
        {
            ConfigureButtonLabel(finalScoreText, 60f, LightText, buttonFont, 10f);
            RectTransform valueRect = finalScoreText.rectTransform;
            valueRect.sizeDelta = new Vector2(800f, 85f);
            valueRect.anchoredPosition = new Vector2(0f, 65f);
        }

        foreach (Button button in gameOverPanel.GetComponentsInChildren<Button>(true))
        {
            ConfigureButtonHover(button);
            RectTransform buttonRect = button.GetComponent<RectTransform>();
            if (buttonRect != null)
            {
                buttonRect.sizeDelta = new Vector2(360f, 100f);
                buttonRect.anchoredPosition = new Vector2(0f,
                    button.gameObject.name == "Button Reset" ? -55f : -175f);
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = button.gameObject.name == "Button Reset" ? "RESTART" : "EXIT GAME";
                ConfigureButtonLabel(label, 50f, DarkRed, buttonFont, 21f);
                label.alignment = TextAlignmentOptions.Center;
                MenuButtonVisual visual = button.GetComponent<MenuButtonVisual>();
                if (visual == null)
                {
                    visual = button.gameObject.AddComponent<MenuButtonVisual>();
                }
                visual.Initialize(label, LightText);
            }
        }
    }

    private void ConfigurePanelTypography()
    {
        TMP_Text title = mainMenuPanel.GetComponentInChildren<TMP_Text>(true);
        if (title != null && title.gameObject.name == "Title")
        {
            title.text = "SPIDER TREE";
            title.fontSize = 110f;
            title.characterSpacing = 21f;
            title.color = LightText;
            if (titleFont != null)
            {
                title.font = titleFont;
            }
        }

        TMP_Text pauseTitle = pausePanel.GetComponentInChildren<TMP_Text>(true);
        if (pauseTitle != null && pauseTitle.gameObject.name == "PauseTitle")
        {
            pauseTitle.text = "PAUSE";
            pauseTitle.fontSize = 110f;
            pauseTitle.characterSpacing = 21f;
            pauseTitle.color = DarkRed;
            if (titleFont != null)
            {
                pauseTitle.font = titleFont;
            }
        }

        foreach (TMP_Text text in scoreHud.GetComponentsInChildren<TMP_Text>(true))
        {
            text.color = LightText;
            text.characterSpacing = 21f;
            if (text.gameObject.name == "ScoreLabel")
            {
                text.text = "POINTS";
                text.fontSize = 25f;
                if (buttonFont != null)
                {
                    text.font = buttonFont;
                }
            }
            else if (text.gameObject.name == "ScoreText")
            {
                text.fontSize = 32f;
                if (buttonFont != null)
                {
                    text.font = buttonFont;
                }
            }
        }
    }

    private void ConfigureButtonHover(Button button)
    {
        Image image = button.GetComponent<Image>();
        if (image != null)
        {
            if (selectedButtonSprite != null)
            {
                image.sprite = selectedButtonSprite;
            }
            image.color = Color.white;
            button.targetGraphic = image;
        }

        button.transition = Selectable.Transition.ColorTint;
        button.colors = new ColorBlock
        {
            normalColor = new Color(1f, 1f, 1f, 0f),
            highlightedColor = Color.white,
            pressedColor = new Color(0.65f, 0.8f, 1f, 1f),
            selectedColor = new Color(1f, 1f, 1f, 0f),
            disabledColor = new Color(1f, 1f, 1f, 0f),
            colorMultiplier = 1f,
            fadeDuration = 0.08f
        };
    }

    private static void ConfigureButtonLabel(TMP_Text label, float fontSize, Color color, TMP_FontAsset font,
        float characterSpacing = 21f)
    {
        label.fontSize = fontSize;
        label.characterSpacing = characterSpacing;
        label.color = color;
        if (font != null)
        {
            label.font = font;
        }
    }

    private static void StretchToParent(RectTransform rect)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
