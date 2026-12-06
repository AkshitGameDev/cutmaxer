using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public enum GameState
{
    SplashScreen,
    MainMenu,
    Playing,
    Paused,
    GameOver,
    GameWon
}

[RequireComponent(typeof(DataManager))]
public class GameManager : MonoBehaviour
{
    public static GameManager instance { get; private set; }

    private const int MAIN_MENU_SCENE = 1;
    private const int GAMEPLAY_SCENE = 2;

    [Header("Game State")]
    [SerializeField] private GameState currentState;

    [Header("Components")]
    [SerializeField] private Animator animator;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private LevelSpawnner levelSpawnner;

    [Header("UI Screens")]
    [SerializeField] private GameObject[] splashScreen;

    [Header("Score Settings")]
    [SerializeField] private TMP_Text score;

    [Header("Level Settings")]
    private int currentLevel = 1;

    private DataManager dataManager;

    private int currentScore;

    private bool isInitialized;
    private bool isLoadingScene;

    public GameState CurrentState => currentState;
    public int CurrentLevel => currentLevel;
    public int CurrentScore => currentScore;
    public bool IsPlaying => currentState == GameState.Playing;

    public float FinishX { get; private set; } =
        float.PositiveInfinity;

    // ==============================
    // Initialization
    // ==============================

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        DontDestroyOnLoad(gameObject);

        Application.targetFrameRate = 60;

        dataManager = GetComponent<DataManager>();

        // Future: load saved currentLevel here.

        if (animator == null)
            animator = GetComponent<Animator>();

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        isInitialized = true;

        HandleSceneLoaded(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;

        instance = null;
        Time.timeScale = 1f;
    }

    // ==============================
    // Scene Management
    // ==============================

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        if (!isInitialized || mode == LoadSceneMode.Additive)
            return;

        isLoadingScene = false;

        HandleSceneLoaded(scene.buildIndex);
    }

    private void HandleSceneLoaded(int sceneIndex)
    {
        ResetScore();

        switch (sceneIndex)
        {
            case MAIN_MENU_SCENE:
                ChangeState(GameState.MainMenu);
                break;

            case GAMEPLAY_SCENE:
                InitializeGameplay();
                break;

            default:
                ChangeState(GameState.SplashScreen);
                break;
        }
    }

    private void LoadScene(int sceneIndex)
    {
        if (isLoadingScene)
            return;

        isLoadingScene = true;

        FinishX = float.PositiveInfinity;
        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneIndex);
    }

    // ==============================
    // State Management
    // ==============================

    private void ChangeState(GameState newState)
    {
        currentState = newState;

        Time.timeScale = newState switch
        {
            GameState.Paused => 0f,
            GameState.GameOver => 0f,
            GameState.GameWon => 0f,
            _ => 1f
        };

        JuggleScreens(newState);

        if (newState == GameState.SplashScreen &&
            animator != null)
        {
            animator.SetBool("playSplash", true);
        }
    }

    // ==============================
    // Score Management
    // ==============================

    public void AddScore(int amount = 1)
    {
        if (!IsPlaying || isLoadingScene || amount <= 0)
            return;

        currentScore += amount;

        UpdateScoreUI();
    }

    private void ResetScore()
    {
        currentScore = 0;

        UpdateScoreUI();
    }

    private void UpdateScoreUI()
    {
        if (score != null)
            score.SetText("{0}", currentScore);
    }

    // ==============================
    // UI Button Events
    // ==============================

    public void PlayButtonPressed()
    {
        StartGame();
    }

    public void StartGame()
    {
        if (isLoadingScene)
            return;

        if (SceneManager.GetActiveScene().buildIndex != GAMEPLAY_SCENE)
            LoadScene(GAMEPLAY_SCENE);
        else if (currentState == GameState.Paused)
            ResumeGame();
    }

    public void PauseGame()
    {
        if (IsPlaying && !isLoadingScene)
            ChangeState(GameState.Paused);
    }

    public void ResumeGame()
    {
        if (currentState == GameState.Paused && !isLoadingScene)
            ChangeState(GameState.Playing);
    }

    public void RestartGame()
    {
        if (isLoadingScene ||
            (currentState != GameState.Paused &&
             currentState != GameState.GameOver))
            return;

        LoadScene(GAMEPLAY_SCENE);
    }

    public void NextLevel()
    {
        if (currentState != GameState.GameWon || isLoadingScene)
            return;

        // GameWon() already advanced currentLevel.
        LoadScene(GAMEPLAY_SCENE);
    }

    public void MainMenu()
    {
        if (isLoadingScene)
            return;

        if (SceneManager.GetActiveScene().buildIndex != MAIN_MENU_SCENE)
            LoadScene(MAIN_MENU_SCENE);
        else
            ChangeState(GameState.MainMenu);
    }

    public void Settings()
    {
        Debug.Log("Settings Menu");
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    // ==============================
    // Splash Screen
    // ==============================

    public void FinishSplashScreen()
    {
        if (currentState != GameState.SplashScreen)
            return;

        if (animator != null)
            animator.SetBool("playSplash", false);

        LoadScene(MAIN_MENU_SCENE);
    }

    // ==============================
    // Level Completion
    // ==============================

    public void SetFinishPosition(float positionX)
    {
        FinishX = positionX;
    }

    public void GameOver()
    {
        if (IsPlaying && !isLoadingScene)
            ChangeState(GameState.GameOver);
    }

    public void GameWon()
    {
        if (!IsPlaying || isLoadingScene)
            return;

        LevelData[] levels = dataManager.levelData;

        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("No levels available!", this);
            return;
        }

        AdvanceLevel(levels.Length);
        ChangeState(GameState.GameWon);
    }

    private void AdvanceLevel(int totalLevels)
    {
        currentLevel = currentLevel >= totalLevels
            ? 1
            : currentLevel + 1;

        // Future: save currentLevel here.
    }

    // ==============================
    // UI Management
    // ==============================

    private void JuggleScreens(GameState state)
    {
        if (splashScreen == null)
            return;

        int activeIndex = (int)state;

        for (int i = 0; i < splashScreen.Length; i++)
        {
            GameObject screen = splashScreen[i];

            if (screen == null)
                continue;

            bool shouldBeActive = i == activeIndex;

            if (screen.activeSelf != shouldBeActive)
                screen.SetActive(shouldBeActive);
        }
    }

    // ==============================
    // Level Initialization
    // ==============================

    private void InitializeGameplay()
    {
        FinishX = float.PositiveInfinity;

        levelSpawnner =
            FindFirstObjectByType<LevelSpawnner>();

        if (levelSpawnner == null)
        {
            Debug.LogError("LevelSpawnner not found!", this);
            return;
        }

        ChangeState(GameState.Playing);

        ProcessLevelData();
    }

    private void ProcessLevelData()
    {
        LevelData[] levels = dataManager.levelData;

        if (levels == null ||
            currentLevel < 1 ||
            currentLevel > levels.Length)
        {
            Debug.LogError($"Invalid level: {currentLevel}", this);
            return;
        }

        string[] segments = levels[currentLevel - 1].segments;

        if (segments == null || segments.Length == 0)
        {
            Debug.LogError("Level contains no segments!", this);
            return;
        }

        int length = segments.Length;

        string[] directions = new string[length];
        int[] obstacleTypes = new int[length];
        int[] counts = new int[length];

        for (int i = 0; i < length; i++)
        {
            if (!TryParseSegment(
                    segments[i],
                    out directions[i],
                    out obstacleTypes[i],
                    out counts[i]))
            {
                Debug.LogError(
                    $"Invalid segment: {segments[i]}",
                    this
                );

                return;
            }
        }

        levelSpawnner.DataProccessing(
            directions,
            obstacleTypes,
            counts
        );
    }

    private static bool TryParseSegment(
        string segment,
        out string direction,
        out int obstacleType,
        out int count)
    {
        direction = null;
        obstacleType = 0;
        count = 0;

        if (string.IsNullOrEmpty(segment) ||
            segment.Length != 5)
            return false;

        direction = segment[0] switch
        {
            'H' => "H",
            'V' => "V",
            'N' => "N",
            'A' => "A",
            'B' => "B",
            _ => null
        };

        if (direction == null)
            return false;

        for (int i = 1; i < 5; i++)
        {
            if (segment[i] < '0' || segment[i] > '9')
                return false;
        }

        obstacleType =
            (segment[1] - '0') * 10 +
            (segment[2] - '0');

        count =
            (segment[3] - '0') * 10 +
            (segment[4] - '0');

        return true;
    }

}