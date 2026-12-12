using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CubeMazeEscape.Tests.PlayMode
{
    public class CubeMazeGameplayTests
    {
        private GameObject _rootObj;
        private GameManager _gameManager;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            _rootObj = new GameObject("TestGameRoot");

            GameObject camObj = new GameObject("TestCamera");
            camObj.transform.SetParent(_rootObj.transform);
            camObj.tag = "MainCamera";
            camObj.AddComponent<Camera>();
            CameraController camCtrl = camObj.AddComponent<CameraController>();

            GameObject builderObj = new GameObject("TestMazeBuilder");
            builderObj.transform.SetParent(_rootObj.transform);
            MazeBuilder builder = builderObj.AddComponent<MazeBuilder>();

            GameObject playerObj = new GameObject("TestPlayerCube");
            playerObj.transform.SetParent(_rootObj.transform);
            PlayerMovement player = playerObj.AddComponent<PlayerMovement>();

            GameObject uiObj = new GameObject("TestUICanvas");
            uiObj.transform.SetParent(_rootObj.transform);
            UIManager ui = uiObj.AddComponent<UIManager>();

            GameObject gmObj = new GameObject("TestGameManager");
            gmObj.transform.SetParent(_rootObj.transform);
            _gameManager = gmObj.AddComponent<GameManager>();
            _gameManager.SuppressApplicationQuitForTesting = true;
            _gameManager.ConfigureReferences(builder, player, camCtrl, ui, openMainMenuOnStart: true);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (_rootObj != null)
            {
                Object.Destroy(_rootObj);
            }
        }

        [UnityTest]
        public IEnumerator CubeMovesInAllFourDirections_WallsBlock_AndOnlyOneMoveAtATime()
        {
            yield return null; // Allow Start() to initialize MainMenu

            _gameManager.LoadLevel(0);
            yield return null;

            PlayerMovement player = _gameManager.Player;
            MazeLevel level1 = _gameManager.CurrentLevel;

            Assert.AreEqual(level1.StartPos, player.CurrentGridPos, "Player must spawn on S (1, 7).");

            // Wall blocking left (col 0 is outer wall) and down (row 8 is outer wall).
            Assert.IsFalse(player.TryMove(MoveDirection.Left), "Outer left wall must block movement.");
            Assert.IsFalse(player.TryMove(MoveDirection.Down), "Outer bottom wall must block movement.");
            Assert.AreEqual(level1.StartPos, player.CurrentGridPos);

            // 1. Move Right: (1,7) -> (2,7) with real smooth animation verification.
            Assert.IsTrue(player.TryMove(MoveDirection.Right), "Should start moving Right along open path.");
            Assert.IsTrue(player.IsMoving, "Cube should animate smoothly across tile.");
            Assert.IsFalse(player.TryMove(MoveDirection.Right), "Second move must be rejected while already moving.");

            yield return new WaitForSeconds(0.18f);
            Assert.IsFalse(player.IsMoving, "Smooth tile animation should have completed.");
            Assert.AreEqual(new Vector2Int(2, 7), player.CurrentGridPos);

            // 2. Move Left: (2,7) -> (1,7)
            Assert.IsTrue(player.TryMove(MoveDirection.Left));
            yield return new WaitForSeconds(0.18f);
            Assert.AreEqual(new Vector2Int(1, 7), player.CurrentGridPos);

            // 3. Move Up: (1,7) -> (1,6)
            Assert.IsTrue(player.TryMove(MoveDirection.Up));
            yield return new WaitForSeconds(0.18f);
            Assert.AreEqual(new Vector2Int(1, 6), player.CurrentGridPos);

            // Verify interior wall blocks Right from (1,6) -> (2,6) is '#'
            Assert.IsFalse(player.TryMove(MoveDirection.Right), "Interior maze wall at (2,6) must block movement.");
            Assert.AreEqual(new Vector2Int(1, 6), player.CurrentGridPos);

            // 4. Move Down: (1,6) -> (1,7)
            Assert.IsTrue(player.TryMove(MoveDirection.Down));
            yield return new WaitForSeconds(0.18f);
            Assert.AreEqual(new Vector2Int(1, 7), player.CurrentGridPos);
            Assert.AreEqual(4, player.MoveCount);
        }

        [UnityTest]
        public IEnumerator Restart_MainMenu_LevelSelection_AndPauseMenu_WorkCorrectly()
        {
            yield return null;

            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            Assert.IsTrue(_gameManager.UI.MainMenuPanel.activeSelf);

            // Open Level Selection via UI button
            _gameManager.UI.MainMenuLevelSelectButton.onClick.Invoke();
            Assert.AreEqual(GameState.LevelSelection, _gameManager.CurrentState);
            Assert.IsTrue(_gameManager.UI.LevelSelectionPanel.activeSelf);

            // Select Level 2 (13x13)
            _gameManager.UI.Level2Button.onClick.Invoke();
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(1, _gameManager.CurrentLevelIndex);
            Assert.AreEqual("Level 2", _gameManager.UI.DisplayedHudLevelText);

            // Move Up from Level 2 Start (1,11) -> (1,10)
            Assert.IsTrue(_gameManager.Player.TryMove(MoveDirection.Up));
            _gameManager.Player.CompleteMoveImmediate();
            Assert.AreEqual(new Vector2Int(1, 10), _gameManager.Player.CurrentGridPos);
            Assert.AreEqual(1, _gameManager.Player.MoveCount);

            // Pause and Resume
            _gameManager.UI.HudPauseButton.onClick.Invoke();
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(_gameManager.UI.PauseMenuPanel.activeSelf);
            Assert.IsFalse(_gameManager.Player.InputEnabled);

            _gameManager.UI.PauseResumeButton.onClick.Invoke();
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(_gameManager.UI.GameplayHudPanel.activeSelf);

            // Restart restores start tile and resets move counter
            _gameManager.UI.HudRestartButton.onClick.Invoke();
            Assert.AreEqual(_gameManager.CurrentLevel.StartPos, _gameManager.Player.CurrentGridPos);
            Assert.AreEqual(0, _gameManager.Player.MoveCount);
        }

        [UnityTest]
        public IEnumerator FullProgression_AllThreeLevels_ReachesFinalVictoryScreen()
        {
            yield return null;

            // Start from Main Menu Play button -> Level 1
            _gameManager.UI.MainMenuPlayButton.onClick.Invoke();
            Assert.AreEqual(0, _gameManager.CurrentLevelIndex);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);

            // Solve Level 1 via BFS route
            ExecuteBfsSolution(_gameManager.CurrentLevel, _gameManager.Player);
            Assert.AreEqual(GameState.LevelCompleted, _gameManager.CurrentState);
            Assert.IsTrue(_gameManager.UI.LevelCompletePanel.activeSelf);
            Assert.AreEqual("Level Completed!", _gameManager.UI.DisplayedLevelCompleteTitle);

            // Advance to Level 2 via Next Level button
            _gameManager.UI.LevelCompleteNextButton.onClick.Invoke();
            Assert.AreEqual(1, _gameManager.CurrentLevelIndex);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual("Level 2", _gameManager.UI.DisplayedHudLevelText);

            // Solve Level 2 via BFS route
            ExecuteBfsSolution(_gameManager.CurrentLevel, _gameManager.Player);
            Assert.AreEqual(GameState.LevelCompleted, _gameManager.CurrentState);
            Assert.IsTrue(_gameManager.UI.LevelCompletePanel.activeSelf);
            Assert.AreEqual("Level Completed!", _gameManager.UI.DisplayedLevelCompleteTitle);

            // Advance to Level 3 via Next Level button
            _gameManager.UI.LevelCompleteNextButton.onClick.Invoke();
            Assert.AreEqual(2, _gameManager.CurrentLevelIndex);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual("Level 3", _gameManager.UI.DisplayedHudLevelText);

            // Solve Level 3 via BFS route -> Final Victory!
            ExecuteBfsSolution(_gameManager.CurrentLevel, _gameManager.Player);
            Assert.AreEqual(GameState.FinalVictory, _gameManager.CurrentState);
            Assert.IsTrue(_gameManager.UI.FinalVictoryPanel.activeSelf);
            Assert.AreEqual("You Escaped the Maze!", _gameManager.UI.DisplayedFinalVictoryTitle);
        }

        private static void ExecuteBfsSolution(MazeLevel level, PlayerMovement player)
        {
            List<Vector2Int> path = MazeLevelData.FindShortestPathBFS(level);
            Assert.IsNotEmpty(path, $"BFS path must exist for Level {level.LevelNumber}.");

            for (int i = 1; i < path.Count; i++)
            {
                Vector2Int prev = path[i - 1];
                Vector2Int next = path[i];
                MoveDirection dir = GetDirection(prev, next);

                bool moved = player.TryMove(dir);
                Assert.IsTrue(moved, $"Step {i} ({prev} -> {next}, {dir}) in Level {level.LevelNumber} should succeed.");
                player.CompleteMoveImmediate();
            }

            Assert.AreEqual(level.ExitPos, player.CurrentGridPos);
        }

        private static MoveDirection GetDirection(Vector2Int from, Vector2Int to)
        {
            Vector2Int diff = to - from;
            if (diff == new Vector2Int(0, -1)) return MoveDirection.Up;
            if (diff == new Vector2Int(0, 1)) return MoveDirection.Down;
            if (diff == new Vector2Int(-1, 0)) return MoveDirection.Left;
            return MoveDirection.Right;
        }
    }
}
