using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeMazeEscape
{
    /// <summary>
    /// Four cardinal movement directions (no diagonal movement allowed).
    /// </summary>
    public enum MoveDirection
    {
        Up,
        Down,
        Left,
        Right
    }

    /// <summary>
    /// Grid tile categories parsed from ASCII map definitions.
    /// </summary>
    public enum TileType
    {
        Wall,
        Path,
        Start,
        Exit
    }

    /// <summary>
    /// Result of validating a maze layout and running Breadth-First Search (BFS) from S to E.
    /// </summary>
    public sealed class MazeValidationResult
    {
        public bool IsValid { get; }
        public string ErrorMessage { get; }
        public IReadOnlyList<Vector2Int> ShortestPath { get; }
        public int ShortestPathSteps => ShortestPath != null && ShortestPath.Count > 0 ? ShortestPath.Count - 1 : -1;
        public int WalkableTileCount { get; }
        public int ReachableTileCount { get; }

        public MazeValidationResult(
            bool isValid,
            string errorMessage,
            IReadOnlyList<Vector2Int> shortestPath,
            int walkableTileCount,
            int reachableTileCount)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage ?? string.Empty;
            ShortestPath = shortestPath ?? Array.Empty<Vector2Int>();
            WalkableTileCount = walkableTileCount;
            ReachableTileCount = reachableTileCount;
        }
    }

    /// <summary>
    /// Immutable parsed representation of a single handcrafted maze level.
    /// Grid coordinates use Vector2Int(col, row), where:
    /// - x = column (0 = West/Left, ColCount - 1 = East/Right)
    /// - y = row    (0 = North/Top, RowCount - 1 = South/Bottom)
    /// </summary>
    public sealed class MazeLevel
    {
        public const char WallSymbol = '#';
        public const char PathSymbol = '.';
        public const char StartSymbol = 'S';
        public const char ExitSymbol = 'E';

        public int LevelNumber { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public int RowCount { get; }
        public int ColCount { get; }
        public Vector2Int StartPos { get; }
        public Vector2Int ExitPos { get; }

        private readonly string[] _rawRows;
        private readonly TileType[,] _tiles;

        public MazeLevel(int levelNumber, string title, string subtitle, string[] rows)
        {
            if (rows == null || rows.Length == 0)
            {
                throw new ArgumentException("Maze rows cannot be null or empty.", nameof(rows));
            }

            LevelNumber = levelNumber;
            Title = title;
            Subtitle = subtitle;
            _rawRows = (string[])rows.Clone();
            RowCount = rows.Length;
            ColCount = rows[0] != null ? rows[0].Length : 0;
            _tiles = new TileType[ColCount, RowCount];

            Vector2Int foundStart = new Vector2Int(-1, -1);
            Vector2Int foundExit = new Vector2Int(-1, -1);

            for (int r = 0; r < RowCount; r++)
            {
                string row = rows[r] ?? string.Empty;
                if (row.Length != ColCount)
                {
                    throw new ArgumentException($"Level {levelNumber} row {r} length ({row.Length}) does not match column count ({ColCount}).");
                }

                for (int c = 0; c < ColCount; c++)
                {
                    char symbol = row[c];
                    switch (symbol)
                    {
                        case WallSymbol:
                            _tiles[c, r] = TileType.Wall;
                            break;
                        case PathSymbol:
                            _tiles[c, r] = TileType.Path;
                            break;
                        case StartSymbol:
                            _tiles[c, r] = TileType.Start;
                            foundStart = new Vector2Int(c, r);
                            break;
                        case ExitSymbol:
                            _tiles[c, r] = TileType.Exit;
                            foundExit = new Vector2Int(c, r);
                            break;
                        default:
                            throw new ArgumentException($"Unsupported maze symbol '{symbol}' at (col={c}, row={r}) in Level {levelNumber}.");
                    }
                }
            }

            StartPos = foundStart;
            ExitPos = foundExit;
        }

        public IReadOnlyList<string> RawRows => _rawRows;

        public bool IsInBounds(Vector2Int gridPos)
        {
            return gridPos.x >= 0 && gridPos.x < ColCount &&
                   gridPos.y >= 0 && gridPos.y < RowCount;
        }

        public TileType GetTile(Vector2Int gridPos)
        {
            if (!IsInBounds(gridPos))
            {
                return TileType.Wall;
            }
            return _tiles[gridPos.x, gridPos.y];
        }

        public char GetSymbol(int col, int row)
        {
            if (row < 0 || row >= RowCount || col < 0 || col >= ColCount)
            {
                return WallSymbol;
            }
            return _rawRows[row][col];
        }

        public bool IsWall(Vector2Int gridPos)
        {
            return !IsInBounds(gridPos) || _tiles[gridPos.x, gridPos.y] == TileType.Wall;
        }

        public bool IsWalkable(Vector2Int gridPos)
        {
            if (!IsInBounds(gridPos))
            {
                return false;
            }
            TileType t = _tiles[gridPos.x, gridPos.y];
            return t == TileType.Path || t == TileType.Start || t == TileType.Exit;
        }

        public bool IsExit(Vector2Int gridPos)
        {
            return IsInBounds(gridPos) && _tiles[gridPos.x, gridPos.y] == TileType.Exit;
        }

        /// <summary>
        /// Computes the adjacent grid coordinate one tile away in a cardinal direction.
        /// </summary>
        public static Vector2Int Step(Vector2Int from, MoveDirection direction)
        {
            switch (direction)
            {
                case MoveDirection.Up:
                    return new Vector2Int(from.x, from.y - 1);
                case MoveDirection.Down:
                    return new Vector2Int(from.x, from.y + 1);
                case MoveDirection.Left:
                    return new Vector2Int(from.x - 1, from.y);
                case MoveDirection.Right:
                    return new Vector2Int(from.x + 1, from.y);
                default:
                    return from;
            }
        }

        /// <summary>
        /// Converts a grid coordinate (col, row) to 3D world coordinates centered around (0, y, 0).
        /// Top row (row 0) maps to +Z; bottom row maps to -Z; col 0 maps to -X; last col maps to +X.
        /// </summary>
        public Vector3 GridToWorld(Vector2Int gridPos, float tileSize = 1f, float y = 0f)
        {
            float halfWidth = (ColCount - 1) * 0.5f;
            float halfDepth = (RowCount - 1) * 0.5f;
            float worldX = (gridPos.x - halfWidth) * tileSize;
            float worldZ = (halfDepth - gridPos.y) * tileSize;
            return new Vector3(worldX, y, worldZ);
        }
    }

    /// <summary>
    /// Stores the three handcrafted maze layouts for Cube Maze Escape and provides BFS pathfinding validation.
    /// Symbols: '#' = Wall, '.' = Walkable path, 'S' = Start, 'E' = Exit.
    /// </summary>
    public static class MazeLevelData
    {
        public const int MaxLevels = 3;

        // Level 1: Introduction (9x9) - Basic turns, 3 clear decision forks, 16-step solution.
        private static readonly string[] Level1Rows =
        {
            "#########",
            "#...#.#E#",
            "#.###.#.#",
            "#.#...#.#",
            "#.#.#.#.#",
            "#...#...#",
            "#.#######",
            "#S......#",
            "#########"
        };

        // Level 2: The Challenge (13x13) - Multi-branch intersections, deceptive corridors, 32-step solution.
        private static readonly string[] Level2Rows =
        {
            "#############",
            "#...#...#.#E#",
            "#.###.###.#.#",
            "#...#.#...#.#",
            "#.###.#.#.#.#",
            "#.#.....#...#",
            "#.#.#########",
            "#.#...#...#.#",
            "#.###.###.#.#",
            "#...#.#...#.#",
            "#.#.#.#.#.#.#",
            "#S#.....#...#",
            "#############"
        };

        // Level 3: The Final Maze (15x15) - Deep branching pathways, multiple dead ends, 44-step solution.
        private static readonly string[] Level3Rows =
        {
            "###############",
            "#...#...#...#E#",
            "#.###.###.#.#.#",
            "#.#.....#.#...#",
            "#.#.###.#.#####",
            "#.#.#.#.....#.#",
            "#.#.#.#######.#",
            "#.#...#...#...#",
            "#.###.#.###.###",
            "#...#...#...#.#",
            "#.#####.#.###.#",
            "#.#...#.#...#.#",
            "#.#.#.#.#.#.#.#",
            "#S..#.....#...#",
            "###############"
        };

        private static readonly MazeLevel[] Levels =
        {
            new MazeLevel(1, "Level 1", "Introduction", Level1Rows),
            new MazeLevel(2, "Level 2", "The Challenge", Level2Rows),
            new MazeLevel(3, "Level 3", "The Final Maze", Level3Rows)
        };

        public static int LevelCount => Levels.Length;

        /// <summary>
        /// Gets a handcrafted maze level by zero-based index (0..2).
        /// </summary>
        public static MazeLevel GetLevel(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= Levels.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(levelIndex), $"Level index must be between 0 and {Levels.Length - 1}.");
            }
            return Levels[levelIndex];
        }

        /// <summary>
        /// Uses Breadth-First Search (BFS) across cardinal neighbors to find the shortest walkable route from S to E.
        /// Returns an empty list if no route exists.
        /// </summary>
        public static List<Vector2Int> FindShortestPathBFS(MazeLevel level)
        {
            if (level == null)
            {
                return new List<Vector2Int>();
            }

            return FindShortestPathBFS(level, level.StartPos, level.ExitPos);
        }

        /// <summary>
        /// Generic cardinal BFS between two grid positions on a MazeLevel.
        /// </summary>
        public static List<Vector2Int> FindShortestPathBFS(MazeLevel level, Vector2Int start, Vector2Int goal)
        {
            var path = new List<Vector2Int>();
            if (level == null || !level.IsWalkable(start) || !level.IsWalkable(goal))
            {
                return path;
            }

            var queue = new Queue<Vector2Int>();
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var visited = new HashSet<Vector2Int>();

            queue.Enqueue(start);
            visited.Add(start);

            MoveDirection[] directions =
            {
                MoveDirection.Up,
                MoveDirection.Down,
                MoveDirection.Left,
                MoveDirection.Right
            };

            bool reachedGoal = false;
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                if (current == goal)
                {
                    reachedGoal = true;
                    break;
                }

                for (int i = 0; i < directions.Length; i++)
                {
                    Vector2Int next = MazeLevel.Step(current, directions[i]);
                    if (level.IsWalkable(next) && visited.Add(next))
                    {
                        cameFrom[next] = current;
                        queue.Enqueue(next);
                    }
                }
            }

            if (!reachedGoal)
            {
                return path;
            }

            Vector2Int trace = goal;
            path.Add(trace);
            while (trace != start)
            {
                trace = cameFrom[trace];
                path.Add(trace);
            }

            path.Reverse();
            return path;
        }

        /// <summary>
        /// Validates structural rules (dimensions, single S & E, closed outer boundary) and BFS solvability.
        /// </summary>
        public static MazeValidationResult ValidateLevel(MazeLevel level)
        {
            if (level == null)
            {
                return new MazeValidationResult(false, "Level is null.", null, 0, 0);
            }

            int startCount = 0;
            int exitCount = 0;
            int walkableCount = 0;

            for (int r = 0; r < level.RowCount; r++)
            {
                for (int c = 0; c < level.ColCount; c++)
                {
                    char sym = level.GetSymbol(c, r);
                    bool isBorder = r == 0 || r == level.RowCount - 1 || c == 0 || c == level.ColCount - 1;
                    if (isBorder && sym != MazeLevel.WallSymbol)
                    {
                        return new MazeValidationResult(
                            false,
                            $"Outer boundary must be enclosed by walls ('#'), found '{sym}' at (col={c}, row={r}).",
                            null,
                            0,
                            0);
                    }

                    if (sym == MazeLevel.StartSymbol) startCount++;
                    if (sym == MazeLevel.ExitSymbol) exitCount++;
                    if (sym != MazeLevel.WallSymbol) walkableCount++;
                }
            }

            if (startCount != 1)
            {
                return new MazeValidationResult(false, $"Expected exactly 1 Start ('S'), found {startCount}.", null, walkableCount, 0);
            }

            if (exitCount != 1)
            {
                return new MazeValidationResult(false, $"Expected exactly 1 Exit ('E'), found {exitCount}.", null, walkableCount, 0);
            }

            // Count all reachable tiles from Start via BFS and extract shortest path to Exit.
            var visited = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(level.StartPos);
            visited.Add(level.StartPos);

            MoveDirection[] directions =
            {
                MoveDirection.Up,
                MoveDirection.Down,
                MoveDirection.Left,
                MoveDirection.Right
            };

            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                for (int i = 0; i < directions.Length; i++)
                {
                    Vector2Int next = MazeLevel.Step(cur, directions[i]);
                    if (level.IsWalkable(next) && visited.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            List<Vector2Int> shortestPath = FindShortestPathBFS(level);
            if (shortestPath.Count == 0)
            {
                return new MazeValidationResult(
                    false,
                    $"Exit {level.ExitPos} is unreachable from Start {level.StartPos} in Level {level.LevelNumber}.",
                    shortestPath,
                    walkableCount,
                    visited.Count);
            }

            return new MazeValidationResult(true, string.Empty, shortestPath, walkableCount, visited.Count);
        }
    }
}
