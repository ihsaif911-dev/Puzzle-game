using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CubeMazeEscape.Tests.EditMode
{
    public class MazeValidationTests
    {
        [Test]
        public void ExactlyThreeHandcraftedLevels_Exist()
        {
            Assert.AreEqual(3, MazeLevelData.MaxLevels);
            Assert.AreEqual(3, MazeLevelData.LevelCount, "Game must have exactly 3 playable levels.");
            Assert.Throws<ArgumentOutOfRangeException>(() => MazeLevelData.GetLevel(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => MazeLevelData.GetLevel(3));
        }

        [Test]
        public void AllThreeLevels_HaveExpectedDimensions_AndUniqueLayouts()
        {
            MazeLevel level1 = MazeLevelData.GetLevel(0);
            MazeLevel level2 = MazeLevelData.GetLevel(1);
            MazeLevel level3 = MazeLevelData.GetLevel(2);

            Assert.AreEqual(9, level1.RowCount);
            Assert.AreEqual(9, level1.ColCount);

            Assert.AreEqual(13, level2.RowCount);
            Assert.AreEqual(13, level2.ColCount);

            Assert.AreEqual(15, level3.RowCount);
            Assert.AreEqual(15, level3.ColCount);

            string raw1 = string.Join("\n", level1.RawRows);
            string raw2 = string.Join("\n", level2.RawRows);
            string raw3 = string.Join("\n", level3.RawRows);

            Assert.AreNotEqual(raw1, raw2);
            Assert.AreNotEqual(raw2, raw3);
            Assert.AreNotEqual(raw1, raw3);
        }

        [Test]
        public void AllThreeLevels_AreValid_AndSolvableViaBFS()
        {
            for (int i = 0; i < MazeLevelData.LevelCount; i++)
            {
                MazeLevel level = MazeLevelData.GetLevel(i);
                MazeValidationResult result = MazeLevelData.ValidateLevel(level);

                Assert.IsTrue(result.IsValid, $"Level {level.LevelNumber} failed validation: {result.ErrorMessage}");
                Assert.Greater(result.ShortestPathSteps, 0, $"Level {level.LevelNumber} must require moves from S to E.");
                Assert.AreEqual(result.WalkableTileCount, result.ReachableTileCount,
                    $"All walkable tiles in Level {level.LevelNumber} should be connected.");

                // Verify every step along the BFS path is strictly orthogonal (distance 1) and walkable.
                IReadOnlyList<Vector2Int> path = result.ShortestPath;
                Assert.AreEqual(level.StartPos, path[0]);
                Assert.AreEqual(level.ExitPos, path[path.Count - 1]);

                for (int step = 1; step < path.Count; step++)
                {
                    Vector2Int delta = path[step] - path[step - 1];
                    int manhattan = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
                    Assert.AreEqual(1, manhattan, "BFS route must use cardinal single-tile steps only (no diagonals).");
                    Assert.IsTrue(level.IsWalkable(path[step]), $"Path tile {path[step]} must be walkable.");
                }
            }
        }

        [Test]
        public void Difficulty_IncreasesMonotonically_AcrossLevels()
        {
            MazeValidationResult v1 = MazeLevelData.ValidateLevel(MazeLevelData.GetLevel(0));
            MazeValidationResult v2 = MazeLevelData.ValidateLevel(MazeLevelData.GetLevel(1));
            MazeValidationResult v3 = MazeLevelData.ValidateLevel(MazeLevelData.GetLevel(2));

            Assert.Less(v1.ShortestPathSteps, v2.ShortestPathSteps, "Level 2 route must be longer than Level 1.");
            Assert.Less(v2.ShortestPathSteps, v3.ShortestPathSteps, "Level 3 route must be longer than Level 2.");
            Assert.Less(v1.WalkableTileCount, v2.WalkableTileCount);
            Assert.Less(v2.WalkableTileCount, v3.WalkableTileCount);
        }

        [Test]
        public void OutOfBounds_AndWallQueries_PreventLeavingMaze()
        {
            MazeLevel level1 = MazeLevelData.GetLevel(0);

            Vector2Int[] outOfBounds =
            {
                new Vector2Int(-1, 0),
                new Vector2Int(0, -1),
                new Vector2Int(level1.ColCount, 0),
                new Vector2Int(0, level1.RowCount)
            };

            foreach (Vector2Int pos in outOfBounds)
            {
                Assert.IsFalse(level1.IsInBounds(pos));
                Assert.IsTrue(level1.IsWall(pos));
                Assert.IsFalse(level1.IsWalkable(pos));
            }
        }

        [Test]
        public void CameraController_UsesFixedTopDownOrthographicFraming_ForEachLevel()
        {
            GameObject camObj = new GameObject("TestTopDownCamera");
            try
            {
                Camera cam = camObj.AddComponent<Camera>();
                CameraController controller = camObj.AddComponent<CameraController>();

                controller.FrameMaze(MazeLevelData.GetLevel(0), 1f);
                Assert.IsTrue(cam.orthographic, "Camera must use Orthographic projection.");
                float pitch = camObj.transform.eulerAngles.x;
                Assert.GreaterOrEqual(pitch, 85f, "Camera pitch must be near-vertical (85-90 degrees).");
                Assert.LessOrEqual(pitch, 90.01f, "Camera pitch must be near-vertical (85-90 degrees).");
                float sizeL1 = cam.orthographicSize;

                controller.FrameMaze(MazeLevelData.GetLevel(1), 1f);
                float sizeL2 = cam.orthographicSize;

                controller.FrameMaze(MazeLevelData.GetLevel(2), 1f);
                float sizeL3 = cam.orthographicSize;

                Assert.Less(sizeL1, sizeL2, "Camera orthographic size must expand from Level 1 (9x9) to Level 2 (13x13).");
                Assert.Less(sizeL2, sizeL3, "Camera orthographic size must expand from Level 2 (13x13) to Level 3 (15x15).");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camObj);
            }
        }
    }
}
