using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CubeMazeEscape
{
    /// <summary>
    /// Manages all game screens: Main Menu, Level Selection, Gameplay HUD,
    /// Pause Menu, Level Completion ("Level Completed!"), and Final Victory ("You Escaped the Maze!").
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectionPanel;
        [SerializeField] private GameObject gameplayHudPanel;
        [SerializeField] private GameObject pauseMenuPanel;
        [SerializeField] private GameObject levelCompletePanel;
        [SerializeField] private GameObject finalVictoryPanel;

        [Header("HUD Elements")]
        [SerializeField] private Text hudLevelText;
        [SerializeField] private Text hudInstructionsText;
        [SerializeField] private Button hudPauseButton;
        [SerializeField] private Button hudRestartButton;

        [Header("Main Menu Buttons")]
        [SerializeField] private Text mainMenuTitleText;
        [SerializeField] private Button mainMenuPlayButton;
        [SerializeField] private Button mainMenuLevelSelectButton;
        [SerializeField] private Button mainMenuExitButton;

        [Header("Level Selection Buttons")]
        [SerializeField] private Button level1Button;
        [SerializeField] private Button level2Button;
        [SerializeField] private Button level3Button;
        [SerializeField] private Button levelSelectBackButton;

        [Header("Pause Menu Buttons")]
        [SerializeField] private Button pauseResumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseMainMenuButton;

        [Header("Level Complete Elements")]
        [SerializeField] private Text levelCompleteTitleText;
        [SerializeField] private Text levelCompleteSummaryText;
        [SerializeField] private Button levelCompleteNextButton;
        [SerializeField] private Button levelCompleteRestartButton;
        [SerializeField] private Button levelCompleteMainMenuButton;

        [Header("Final Victory Elements")]
        [SerializeField] private Text finalVictoryTitleText;
        [SerializeField] private Text finalVictorySummaryText;
        [SerializeField] private Button finalVictoryPlayAgainButton;
        [SerializeField] private Button finalVictoryRestartButton;
        [SerializeField] private Button finalVictoryMainMenuButton;

        [Header("Rounded Sprite Targets")]
        [SerializeField] private List<Image> roundedSlicedImages = new List<Image>();

        private static Sprite _sharedRoundedSprite;
        private Font _uiFont;
        private GameManager _boundManager;

        // Public read-only accessors for automated UI verification tests.
        public GameObject MainMenuPanel => mainMenuPanel;
        public GameObject LevelSelectionPanel => levelSelectionPanel;
        public GameObject GameplayHudPanel => gameplayHudPanel;
        public GameObject PauseMenuPanel => pauseMenuPanel;
        public GameObject LevelCompletePanel => levelCompletePanel;
        public GameObject FinalVictoryPanel => finalVictoryPanel;
        public string DisplayedHudLevelText => hudLevelText != null ? hudLevelText.text : string.Empty;
        public string DisplayedLevelCompleteTitle => levelCompleteTitleText != null ? levelCompleteTitleText.text : string.Empty;
        public string DisplayedFinalVictoryTitle => finalVictoryTitleText != null ? finalVictoryTitleText.text : string.Empty;

        public Button MainMenuPlayButton => mainMenuPlayButton;
        public Button MainMenuLevelSelectButton => mainMenuLevelSelectButton;
        public Button MainMenuExitButton => mainMenuExitButton;
        public Button Level1Button => level1Button;
        public Button Level2Button => level2Button;
        public Button Level3Button => level3Button;
        public Button HudPauseButton => hudPauseButton;
        public Button HudRestartButton => hudRestartButton;
        public Button PauseResumeButton => pauseResumeButton;
        public Button PauseRestartButton => pauseRestartButton;
        public Button PauseMainMenuButton => pauseMainMenuButton;
        public Button LevelCompleteNextButton => levelCompleteNextButton;
        public Button LevelCompleteRestartButton => levelCompleteRestartButton;
        public Button LevelCompleteMainMenuButton => levelCompleteMainMenuButton;
        public Button FinalVictoryPlayAgainButton => finalVictoryPlayAgainButton;
        public Button FinalVictoryRestartButton => finalVictoryRestartButton;
        public Button FinalVictoryMainMenuButton => finalVictoryMainMenuButton;

        private void Awake()
        {
            ApplyRoundedSprites();
            EnsureEventSystem();
        }

        /// <summary>
        /// Ensures the UI hierarchy exists and binds button click events to GameManager actions.
        /// </summary>
        public void Initialize(GameManager manager)
        {
            _boundManager = manager;
            if (mainMenuPanel == null || gameplayHudPanel == null || levelCompletePanel == null || finalVictoryPanel == null)
            {
                BuildUIHierarchy();
            }

            ApplyRoundedSprites();
            EnsureEventSystem();
            BindButtons();
        }

        public void ShowMainMenu()
        {
            SetActivePanel(mainMenuPanel);
        }

        public void ShowLevelSelection()
        {
            SetActivePanel(levelSelectionPanel);
        }

        public void ShowGameplayHUD(MazeLevel level, int moveCount)
        {
            SetActivePanel(gameplayHudPanel);
            if (hudLevelText != null && level != null)
            {
                hudLevelText.text = $"Level {level.LevelNumber}";
            }
        }

        public void UpdateMoveCount(MazeLevel level, int moveCount)
        {
            if (hudLevelText != null && level != null)
            {
                hudLevelText.text = $"Level {level.LevelNumber}";
            }
        }

        public void ShowPauseMenu()
        {
            SetActivePanel(pauseMenuPanel);
        }

        public void ShowLevelComplete(MazeLevel level, int moveCount)
        {
            SetActivePanel(levelCompletePanel);
            if (levelCompleteTitleText != null)
            {
                levelCompleteTitleText.text = "Level Completed!";
            }
            if (levelCompleteSummaryText != null && level != null)
            {
                levelCompleteSummaryText.text = $"{level.Title} ({level.Subtitle}) cleared in {moveCount} moves";
            }
        }

        public void ShowFinalVictory(MazeLevel level, int moveCount)
        {
            SetActivePanel(finalVictoryPanel);
            if (finalVictoryTitleText != null)
            {
                finalVictoryTitleText.text = "You Escaped the Maze!";
            }
            if (finalVictorySummaryText != null)
            {
                finalVictorySummaryText.text = $"All 3 mazes conquered! Final maze solved in {moveCount} moves.";
            }
        }

        private void SetActivePanel(GameObject targetPanel)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(targetPanel == mainMenuPanel);
            if (levelSelectionPanel != null) levelSelectionPanel.SetActive(targetPanel == levelSelectionPanel);
            if (gameplayHudPanel != null) gameplayHudPanel.SetActive(targetPanel == gameplayHudPanel);
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(targetPanel == pauseMenuPanel);
            if (levelCompletePanel != null) levelCompletePanel.SetActive(targetPanel == levelCompletePanel);
            if (finalVictoryPanel != null) finalVictoryPanel.SetActive(targetPanel == finalVictoryPanel);
        }

        private void BindButtons()
        {
            if (_boundManager == null)
            {
                return;
            }

            BindButton(mainMenuPlayButton, () => _boundManager.StartGame());
            BindButton(mainMenuLevelSelectButton, () => _boundManager.ShowLevelSelection());
            BindButton(mainMenuExitButton, () => _boundManager.QuitGame());

            BindButton(level1Button, () => _boundManager.LoadLevel(0));
            BindButton(level2Button, () => _boundManager.LoadLevel(1));
            BindButton(level3Button, () => _boundManager.LoadLevel(2));
            BindButton(levelSelectBackButton, () => _boundManager.ShowMainMenu());

            BindButton(hudPauseButton, () => _boundManager.PauseGame());
            BindButton(hudRestartButton, () => _boundManager.RestartLevel());

            BindButton(pauseResumeButton, () => _boundManager.ResumeGame());
            BindButton(pauseRestartButton, () => _boundManager.RestartLevel());
            BindButton(pauseMainMenuButton, () => _boundManager.ShowMainMenu());

            BindButton(levelCompleteNextButton, () => _boundManager.NextLevel());
            BindButton(levelCompleteRestartButton, () => _boundManager.RestartLevel());
            BindButton(levelCompleteMainMenuButton, () => _boundManager.ShowMainMenu());

            BindButton(finalVictoryPlayAgainButton, () => _boundManager.StartGame());
            BindButton(finalVictoryRestartButton, () => _boundManager.RestartLevel());
            BindButton(finalVictoryMainMenuButton, () => _boundManager.ShowMainMenu());
        }

        private static void BindButton(Button button, UnityEngine.Events.UnityAction callback)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(callback);
        }

        /// <summary>
        /// Builds the complete clean uGUI hierarchy on this GameObject's Canvas.
        /// Callable both during Editor scene setup and as a runtime fallback.
        /// </summary>
        public void BuildUIHierarchy()
        {
            roundedSlicedImages.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            Color overlayColor = new Color(0.05f, 0.12f, 0.22f, 0.16f);
            Color cardColor = new Color(0.12f, 0.16f, 0.23f, 0.95f);
            Color hudPillColor = new Color(0.14f, 0.18f, 0.25f, 0.88f);
            Color primaryAmber = new Color(0.96f, 0.55f, 0.13f, 1f);
            Color secondaryCyan = new Color(0.14f, 0.59f, 0.85f, 1f);
            Color neutralSlate = new Color(0.25f, 0.31f, 0.41f, 1f);

            // 1. Main Menu Panel
            mainMenuPanel = CreateFullscreenPanel("MainMenuPanel", transform, overlayColor);
            RectTransform mainCard = CreateCard("MainMenuCard", mainMenuPanel.transform, new Vector2(600f, 490f), cardColor);
            CreateLabel("TagText", mainCard, "3D TOP-DOWN PUZZLE", 19, FontStyle.Bold, new Color(0.38f, 0.88f, 1f), new Vector2(0f, 178f), new Vector2(520f, 34f));
            mainMenuTitleText = CreateLabel("TitleText", mainCard, "Cube Maze Escape", 50, FontStyle.Bold, Color.white, new Vector2(0f, 122f), new Vector2(540f, 70f));
            CreateLabel("SubtitleText", mainCard, "Guide the cube through 3 handcrafted sky-island mazes", 19, FontStyle.Normal, new Color(0.76f, 0.84f, 0.93f), new Vector2(0f, 68f), new Vector2(560f, 34f));
            mainMenuPlayButton = CreateButton("PlayButton", mainCard, "Play", new Vector2(0f, -12f), new Vector2(410f, 68f), primaryAmber, 28);
            mainMenuLevelSelectButton = CreateButton("LevelSelectButton", mainCard, "Level Selection", new Vector2(0f, -94f), new Vector2(410f, 64f), secondaryCyan, 25);
            mainMenuExitButton = CreateButton("ExitButton", mainCard, "Exit", new Vector2(0f, -172f), new Vector2(410f, 58f), neutralSlate, 24);

            // 2. Level Selection Panel
            levelSelectionPanel = CreateFullscreenPanel("LevelSelectionPanel", transform, overlayColor);
            RectTransform selectCard = CreateCard("LevelSelectCard", levelSelectionPanel.transform, new Vector2(620f, 520f), cardColor);
            CreateLabel("HeaderText", selectCard, "Level Selection", 44, FontStyle.Bold, Color.white, new Vector2(0f, 185f), new Vector2(520f, 60f));
            CreateLabel("SubHeaderText", selectCard, "Choose a handcrafted maze challenge", 20, FontStyle.Normal, new Color(0.75f, 0.83f, 0.92f), new Vector2(0f, 136f), new Vector2(520f, 34f));
            level1Button = CreateButton("Level1Button", selectCard, "Level 1  —  Introduction (9×9)", new Vector2(0f, 58f), new Vector2(470f, 66f), primaryAmber, 24);
            level2Button = CreateButton("Level2Button", selectCard, "Level 2  —  The Challenge (13×13)", new Vector2(0f, -22f), new Vector2(470f, 66f), secondaryCyan, 24);
            level3Button = CreateButton("Level3Button", selectCard, "Level 3  —  The Final Maze (15×15)", new Vector2(0f, -102f), new Vector2(470f, 66f), secondaryCyan, 24);
            levelSelectBackButton = CreateButton("BackButton", selectCard, "Back to Main Menu", new Vector2(0f, -186f), new Vector2(470f, 58f), neutralSlate, 23);

            // 3. Gameplay HUD Panel (non-blocking clean edge pills matching reference screenshots)
            gameplayHudPanel = CreateFullscreenPanel("GameplayHUDPanel", transform, Color.clear, raycastBackground: false);

            RectTransform levelBadge = CreateAnchoredBox("LevelBadge", gameplayHudPanel.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(36f, -32f), new Vector2(210f, 68f), hudPillColor);
            hudLevelText = CreateLabel("LevelNumberText", levelBadge, "Level 1", 31, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(180f, 54f));

            hudPauseButton = CreateAnchoredButton("PauseButton", gameplayHudPanel.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-36f, -32f), new Vector2(142f, 68f), hudPillColor, "II  Pause", 24);

            hudRestartButton = CreateAnchoredButton("RestartButton", gameplayHudPanel.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-194f, -32f), new Vector2(154f, 68f), hudPillColor, "Restart", 24);

            RectTransform instructionsBox = CreateAnchoredBox("InstructionsCard", gameplayHudPanel.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(36f, 32f), new Vector2(430f, 88f), new Color(0.12f, 0.16f, 0.23f, 0.84f));
            hudInstructionsText = CreateLabel("InstructionsText", instructionsBox,
                "WASD / Arrow Keys : Move Cube\nReach the glowing portal to escape!",
                20, FontStyle.Normal, new Color(0.92f, 0.96f, 1f), Vector2.zero, new Vector2(396f, 72f));

            // 4. Pause Menu Panel
            pauseMenuPanel = CreateFullscreenPanel("PauseMenuPanel", transform, overlayColor);
            RectTransform pauseCard = CreateCard("PauseCard", pauseMenuPanel.transform, new Vector2(500f, 420f), cardColor);
            CreateLabel("PauseTitle", pauseCard, "Paused", 44, FontStyle.Bold, Color.white, new Vector2(0f, 134f), new Vector2(420f, 60f));
            pauseResumeButton = CreateButton("ResumeButton", pauseCard, "Resume", new Vector2(0f, 40f), new Vector2(370f, 66f), primaryAmber, 26);
            pauseRestartButton = CreateButton("RestartLevelButton", pauseCard, "Restart Level", new Vector2(0f, -40f), new Vector2(370f, 62f), secondaryCyan, 25);
            pauseMainMenuButton = CreateButton("MainMenuButton", pauseCard, "Main Menu", new Vector2(0f, -118f), new Vector2(370f, 58f), neutralSlate, 24);

            // 5. Level Completion Panel (Levels 1 & 2)
            levelCompletePanel = CreateFullscreenPanel("LevelCompletePanel", transform, overlayColor);
            RectTransform completeCard = CreateCard("LevelCompleteCard", levelCompletePanel.transform, new Vector2(560f, 460f), cardColor);
            levelCompleteTitleText = CreateLabel("CompleteTitle", completeCard, "Level Completed!", 45, FontStyle.Bold, new Color(0.45f, 0.98f, 0.62f), new Vector2(0f, 152f), new Vector2(500f, 62f));
            levelCompleteSummaryText = CreateLabel("CompleteSummary", completeCard, "Great job solving the maze!", 22, FontStyle.Normal, new Color(0.80f, 0.88f, 0.96f), new Vector2(0f, 96f), new Vector2(490f, 38f));
            levelCompleteNextButton = CreateButton("NextLevelButton", completeCard, "Next Level", new Vector2(0f, 16f), new Vector2(390f, 68f), primaryAmber, 27);
            levelCompleteRestartButton = CreateButton("RestartButton", completeCard, "Restart", new Vector2(0f, -66f), new Vector2(390f, 62f), secondaryCyan, 25);
            levelCompleteMainMenuButton = CreateButton("MainMenuButton", completeCard, "Main Menu", new Vector2(0f, -144f), new Vector2(390f, 58f), neutralSlate, 24);

            // 6. Final Victory Panel (After Level 3)
            finalVictoryPanel = CreateFullscreenPanel("FinalVictoryPanel", transform, overlayColor);
            RectTransform victoryCard = CreateCard("FinalVictoryCard", finalVictoryPanel.transform, new Vector2(620f, 490f), cardColor);
            CreateLabel("VictoryBadge", victoryCard, "FINAL MAZE CONQUERED", 20, FontStyle.Bold, new Color(0.38f, 0.90f, 1f), new Vector2(0f, 184f), new Vector2(520f, 32f));
            finalVictoryTitleText = CreateLabel("VictoryTitle", victoryCard, "You Escaped the Maze!", 45, FontStyle.Bold, new Color(1f, 0.87f, 0.36f), new Vector2(0f, 132f), new Vector2(560f, 64f));
            finalVictorySummaryText = CreateLabel("VictorySummary", victoryCard, "All 3 handcrafted mazes completed!", 22, FontStyle.Normal, new Color(0.82f, 0.89f, 0.96f), new Vector2(0f, 76f), new Vector2(530f, 38f));
            finalVictoryPlayAgainButton = CreateButton("PlayAgainButton", victoryCard, "Play Again (Level 1)", new Vector2(0f, -2f), new Vector2(410f, 66f), primaryAmber, 26);
            finalVictoryRestartButton = CreateButton("RestartButton", victoryCard, "Restart", new Vector2(0f, -84f), new Vector2(410f, 62f), secondaryCyan, 25);
            finalVictoryMainMenuButton = CreateButton("MainMenuButton", victoryCard, "Main Menu", new Vector2(0f, -162f), new Vector2(410f, 58f), neutralSlate, 24);

            ApplyRoundedSprites();
            EnsureEventSystem();
            ShowMainMenu();
        }

        private GameObject CreateFullscreenPanel(string name, Transform parent, Color bgColor, bool raycastBackground = true)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (bgColor.a > 0.001f || raycastBackground)
            {
                Image img = panel.AddComponent<Image>();
                img.color = bgColor;
                img.raycastTarget = raycastBackground;
            }

            return panel;
        }

        private RectTransform CreateCard(string name, Transform parent, Vector2 size, Color color)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            Image img = card.GetComponent<Image>();
            img.color = color;
            Shadow shadow = card.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.36f);
            shadow.effectDistance = new Vector2(0f, -10f);
            RegisterRoundedImage(img);
            return rt;
        }

        private RectTransform CreateAnchoredBox(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            Color color)
        {
            GameObject box = new GameObject(name, typeof(RectTransform), typeof(Image));
            box.transform.SetParent(parent, false);
            RectTransform rt = box.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = box.GetComponent<Image>();
            img.color = color;
            RegisterRoundedImage(img);
            return rt;
        }

        private Button CreateButton(string name, Transform parent, string caption, Vector2 anchoredPos, Vector2 size, Color baseColor, int fontSize)
        {
            return CreateAnchoredButton(
                name, parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                anchoredPos, size, baseColor, caption, fontSize);
        }

        private Button CreateAnchoredButton(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            Color baseColor,
            string caption,
            int fontSize)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = btnObj.GetComponent<Image>();
            img.color = Color.white;
            RegisterRoundedImage(img);

            Button btn = btnObj.GetComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = baseColor;
            cb.highlightedColor = Color.Lerp(baseColor, Color.white, 0.16f);
            cb.pressedColor = Color.Lerp(baseColor, Color.black, 0.18f);
            cb.selectedColor = cb.highlightedColor;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            CreateLabel("Label", rt, caption, fontSize, FontStyle.Bold, Color.white, Vector2.zero, size - new Vector2(20f, 8f));
            return btn;
        }

        private Text CreateLabel(
            string name,
            Transform parent,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject txtObj = new GameObject(name, typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(parent, false);
            RectTransform rt = txtObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = txtObj.GetComponent<Text>();
            txt.font = GetUIFont();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private Font GetUIFont()
        {
            if (_uiFont == null)
            {
                _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_uiFont == null)
                {
                    _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
                }
            }
            return _uiFont;
        }

        private void RegisterRoundedImage(Image img)
        {
            if (img != null && !roundedSlicedImages.Contains(img))
            {
                roundedSlicedImages.Add(img);
            }
        }

        private void ApplyRoundedSprites()
        {
            Sprite sprite = GetOrCreateRoundedSprite();
            if (sprite == null || roundedSlicedImages == null)
            {
                return;
            }

            for (int i = 0; i < roundedSlicedImages.Count; i++)
            {
                Image img = roundedSlicedImages[i];
                if (img != null)
                {
                    img.sprite = sprite;
                    img.type = Image.Type.Sliced;
                }
            }
        }

        private static Sprite GetOrCreateRoundedSprite()
        {
            if (_sharedRoundedSprite != null)
            {
                return _sharedRoundedSprite;
            }

            const int size = 64;
            const float radius = 16f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "ProceduralRoundedCard",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            float innerMin = radius;
            float innerMax = size - 1 - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, innerMin, innerMax);
                    float cy = Mathf.Clamp(y, innerMin, innerMax);
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(radius + 0.5f - dist);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);

            _sharedRoundedSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(18f, 18f, 18f, 18f));
            _sharedRoundedSprite.name = "RoundedCardSprite";
            return _sharedRoundedSprite;
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = FindAnyObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<BaseInputModule>() == null)
                {
                    existing.gameObject.AddComponent<InputSystemUIInputModule>();
                }
                return;
            }

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }
    }
}
