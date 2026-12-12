using UnityEngine;
using UnityEngine.InputSystem;

namespace CubeMazeEscape
{
    public enum GameState
    {
        MainMenu,
        LevelSelection,
        Playing,
        Paused,
        LevelCompleted,
        FinalVictory
    }

    /// <summary>
    /// Central coordinator for Cube Maze Escape: manages game states, level loading,
    /// restarting, progression across the 3 handcrafted levels, pause/resume, and UI updates.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private MazeBuilder mazeBuilder;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private CameraController cameraController;
        [SerializeField] private UIManager uiManager;

        [Header("Startup Options")]
        [SerializeField] private bool startAtMainMenu = true;

        private bool _initialized;
        private bool _eventsBound;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public int CurrentLevelIndex { get; private set; }
        public MazeLevel CurrentLevel { get; private set; }

        public MazeBuilder MazeBuilder => mazeBuilder;
        public PlayerMovement Player => playerMovement;
        public CameraController CameraController => cameraController;
        public UIManager UI => uiManager;

        /// <summary>
        /// Allows automated tests to verify QuitGame invocation without stopping the Editor test runner.
        /// </summary>
        public bool SuppressApplicationQuitForTesting { get; set; }
        public bool QuitWasRequested { get; private set; }

        public void ConfigureReferences(
            MazeBuilder builder,
            PlayerMovement player,
            CameraController camController,
            UIManager ui,
            bool openMainMenuOnStart = true)
        {
            mazeBuilder = builder;
            playerMovement = player;
            cameraController = camController;
            uiManager = ui;
            startAtMainMenu = openMainMenuOnStart;
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void Start()
        {
            EnsureInitialized();
            ValidateAllLevelsOnStartup();

            if (startAtMainMenu)
            {
                ShowMainMenu();
            }
            else
            {
                LoadLevel(0);
            }
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
            {
                if (CurrentState == GameState.Playing)
                {
                    PauseGame();
                }
                else if (CurrentState == GameState.Paused)
                {
                    ResumeGame();
                }
            }
            else if (kb.rKey.wasPressedThisFrame && CurrentState == GameState.Playing)
            {
                RestartLevel();
            }
        }

        private void OnDestroy()
        {
            if (_eventsBound && playerMovement != null)
            {
                playerMovement.OnExitReached -= HandleExitReached;
                playerMovement.OnMoveCompleted -= HandleMoveCompleted;
                _eventsBound = false;
            }

            Time.timeScale = 1f;
        }

        public void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            if (mazeBuilder == null)
            {
                mazeBuilder = FindAnyObjectByType<MazeBuilder>();
                if (mazeBuilder == null)
                {
                    mazeBuilder = new GameObject("MazeBuilder").AddComponent<MazeBuilder>();
                }
            }

            if (playerMovement == null)
            {
                playerMovement = FindAnyObjectByType<PlayerMovement>();
                if (playerMovement == null)
                {
                    playerMovement = new GameObject("PlayerCube").AddComponent<PlayerMovement>();
                }
            }

            if (cameraController == null)
            {
                cameraController = FindAnyObjectByType<CameraController>();
                if (cameraController == null)
                {
                    Camera mainCam = Camera.main;
                    if (mainCam == null)
                    {
                        mainCam = new GameObject("Main Camera").AddComponent<Camera>();
                        mainCam.tag = "MainCamera";
                    }
                    cameraController = mainCam.GetComponent<CameraController>();
                    if (cameraController == null)
                    {
                        cameraController = mainCam.gameObject.AddComponent<CameraController>();
                    }
                }
            }

            if (uiManager == null)
            {
                uiManager = FindAnyObjectByType<UIManager>();
                if (uiManager == null)
                {
                    uiManager = new GameObject("UICanvas").AddComponent<UIManager>();
                }
            }

            if (!_eventsBound && playerMovement != null)
            {
                playerMovement.OnExitReached += HandleExitReached;
                playerMovement.OnMoveCompleted += HandleMoveCompleted;
                _eventsBound = true;
            }

            uiManager.Initialize(this);
            _initialized = true;
        }

        /// <summary>
        /// Displays the Main Menu with Level 1 rendered in the 3D background.
        /// </summary>
        public void ShowMainMenu()
        {
            EnsureInitialized();
            Time.timeScale = 1f;
            CurrentState = GameState.MainMenu;

            // Keep a live 3D sky-island maze visible behind the Main Menu.
            BuildAndFrameLevel(0, enablePlayerInput: false);
            uiManager.ShowMainMenu();
        }

        /// <summary>
        /// Opens the Level Selection screen from the Main Menu.
        /// </summary>
        public void ShowLevelSelection()
        {
            EnsureInitialized();
            Time.timeScale = 1f;
            CurrentState = GameState.LevelSelection;
            if (playerMovement != null)
            {
                playerMovement.InputEnabled = false;
            }
            uiManager.ShowLevelSelection();
        }

        /// <summary>
        /// Starts a playthrough from Level 1 (index 0).
        /// </summary>
        public void StartGame()
        {
            LoadLevel(0);
        }

        /// <summary>
        /// Loads one of the 3 handcrafted levels by zero-based index (0 = Level 1, 1 = Level 2, 2 = Level 3).
        /// </summary>
        public void LoadLevel(int levelIndex)
        {
            EnsureInitialized();
            int clampedIndex = Mathf.Clamp(levelIndex, 0, MazeLevelData.LevelCount - 1);

            Time.timeScale = 1f;
            BuildAndFrameLevel(clampedIndex, enablePlayerInput: true);
            CurrentState = GameState.Playing;
            uiManager.ShowGameplayHUD(CurrentLevel, playerMovement.MoveCount);
        }

        /// <summary>
        /// Restarts the active level, restoring maze state and resetting the player cube to 'S'.
        /// </summary>
        public void RestartLevel()
        {
            LoadLevel(CurrentLevelIndex);
        }

        /// <summary>
        /// Pauses active gameplay and opens the Pause Menu.
        /// </summary>
        public void PauseGame()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            CurrentState = GameState.Paused;
            if (playerMovement != null)
            {
                playerMovement.InputEnabled = false;
            }
            Time.timeScale = 0f;
            uiManager.ShowPauseMenu();
        }

        /// <summary>
        /// Resumes gameplay from the Pause Menu.
        /// </summary>
        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused)
            {
                return;
            }

            Time.timeScale = 1f;
            CurrentState = GameState.Playing;
            if (playerMovement != null)
            {
                playerMovement.InputEnabled = true;
            }
            uiManager.ShowGameplayHUD(CurrentLevel, playerMovement != null ? playerMovement.MoveCount : 0);
        }

        /// <summary>
        /// Advances to the next handcrafted level (Level 1 -> Level 2 -> Level 3).
        /// </summary>
        public void NextLevel()
        {
            if (CurrentLevelIndex + 1 < MazeLevelData.LevelCount)
            {
                LoadLevel(CurrentLevelIndex + 1);
            }
            else
            {
                ShowMainMenu();
            }
        }

        /// <summary>
        /// Exits the application (or stops Play Mode in the Unity Editor).
        /// </summary>
        public void QuitGame()
        {
            QuitWasRequested = true;
            Time.timeScale = 1f;

            if (SuppressApplicationQuitForTesting)
            {
                return;
            }

            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void BuildAndFrameLevel(int levelIndex, bool enablePlayerInput)
        {
            CurrentLevelIndex = levelIndex;
            CurrentLevel = MazeLevelData.GetLevel(levelIndex);

            mazeBuilder.BuildMaze(CurrentLevel);
            cameraController.FrameMaze(CurrentLevel, mazeBuilder.TileSize);

            playerMovement.InitializeForLevel(
                CurrentLevel,
                mazeBuilder.TileSize,
                mazeBuilder.PlayerCubeMaterial,
                mazeBuilder.PlayerTopMaterial);
            playerMovement.InputEnabled = enablePlayerInput;
        }

        private void HandleMoveCompleted(int moveCount)
        {
            if (CurrentState == GameState.Playing && uiManager != null)
            {
                uiManager.UpdateMoveCount(CurrentLevel, moveCount);
            }
        }

        private void HandleExitReached()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            if (playerMovement != null)
            {
                playerMovement.InputEnabled = false;
            }

            int moves = playerMovement != null ? playerMovement.MoveCount : 0;
            bool isFinalLevel = CurrentLevelIndex >= MazeLevelData.LevelCount - 1;

            if (isFinalLevel)
            {
                CurrentState = GameState.FinalVictory;
                uiManager.ShowFinalVictory(CurrentLevel, moves);
            }
            else
            {
                CurrentState = GameState.LevelCompleted;
                uiManager.ShowLevelComplete(CurrentLevel, moves);
            }
        }

        private static void ValidateAllLevelsOnStartup()
        {
            for (int i = 0; i < MazeLevelData.LevelCount; i++)
            {
                MazeLevel level = MazeLevelData.GetLevel(i);
                MazeValidationResult validation = MazeLevelData.ValidateLevel(level);
                if (!validation.IsValid)
                {
                    Debug.LogError($"[CubeMazeEscape] Level {level.LevelNumber} failed validation: {validation.ErrorMessage}");
                }
            }
        }
    }
}
