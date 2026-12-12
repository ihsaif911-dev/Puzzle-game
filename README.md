# Cube Maze Escape

A clean, low-poly 3D top-down maze puzzle game built in **Unity 6.6 (`6000.6.4f1`)** using Universal Render Pipeline (URP), Unity Input System, Unity CLI, and the **Unity Pipeline (`com.unity.pipeline` 1.1.0)** automation workflow.

---

## 1. Game Overview

- **Title:** Cube Maze Escape
- **Genre:** 3D Top-Down Grid Maze Puzzle
- **Engine:** Unity 6.6 (`6000.6.4f1`) with URP (`17.6.0`)
- **Platform:** Windows PC (`StandaloneWindows64`)
- **Camera:** Fixed near-vertical (`85°`) Orthographic Top-Down Camera with automatic per-level framing
- **Objective:** Guide the bright orange player cube one tile at a time through three handcrafted floating sky-island mazes to reach the glowing cyan exit portal.

---

## 2. Controls

| Input | Action |
| :--- | :--- |
| **W / Up Arrow** | Move Up (North, 1 tile) |
| **S / Down Arrow** | Move Down (South, 1 tile) |
| **A / Left Arrow** | Move Left (West, 1 tile) |
| **D / Right Arrow** | Move Right (East, 1 tile) |
| **R** | Quick-restart current level |
| **Esc / P** | Toggle Pause Menu |
| **Mouse Left Click** | Interact with Main Menu, Level Selection, HUD, Pause, and Completion buttons |

**Movement Rules:**
- Movement is strictly cardinal (Up, Down, Left, Right) — diagonal movement is disabled.
- Only one smooth tile-to-tile movement executes at a time.
- Solid 3D stone maze walls (`#`) and outer boundaries block movement.

---

## 3. Handcrafted Maze Levels & BFS Validation

All three levels are manually designed using ASCII grid symbols (`#` = Wall, `.` = Walkable Path, `S` = Start, `E` = Exit) and verified via **Breadth-First Search (BFS)** in `MazeLevelData.ValidateLevel`:

| Level | Name | Grid Size | Walkable Tiles | BFS Shortest Route |
| :---: | :--- | :---: | :---: | :---: |
| **1** | **Introduction** | `9 × 9` | 31 / 31 reachable | **16 steps** |
| **2** | **The Challenge** | `13 × 13` | 71 / 71 reachable | **32 steps** |
| **3** | **The Final Maze** | `15 × 15` | 97 / 97 reachable | **44 steps** |

- Completing **Level 1** or **Level 2** opens the **"Level Completed!"** screen (`Next Level`, `Restart`, `Main Menu`).
- Completing **Level 3** opens the final victory screen displaying **"You Escaped the Maze!"** (`Play Again`, `Restart`, `Main Menu`).

---

## 4. Project Structure

```text
Puzzle-game/
├── Assets/
│   ├── Materials/                         # 15 URP Lit materials (floor checkerboard, stone walls, glowing portal, player cube, sky island)
│   ├── Scenes/
│   │   └── CubeMazeEscape.unity           # Main playable scene (configured in Build Settings)
│   ├── Scripts/
│   │   ├── CubeMazeEscape.asmdef          # Runtime assembly definition
│   │   ├── BackgroundFloatAnimator.cs     # Gentle floating motion for background islands and clouds
│   │   ├── CameraController.cs            # Fixed 85° orthographic top-down camera with automatic level framing
│   │   ├── ExitBeaconAnimator.cs          # Rotating & bobbing animation for the glowing exit portal beacon
│   │   ├── GameManager.cs                 # Game state machine, level progression, pause/resume, restart
│   │   ├── MazeBuilder.cs                 # Constructs 3D floating sky-island, checkerboard floor, walls, and glowing exit
│   │   ├── MazeLevelData.cs               # Stores the 3 handcrafted mazes + BFS pathfinding validator
│   │   ├── PlayerMovement.cs              # Smooth 1-tile grid movement, wall/boundary blocking, exit trigger
│   │   ├── UIManager.cs                   # Main Menu, Level Selection, HUD, Pause, Level Complete, Final Victory UI
│   │   └── Editor/
│   │       ├── CubeMazeEscape.Editor.asmdef
│   │       └── CubeMazeSceneSetup.cs      # Editor scene/asset builder (Tools > Cube Maze Escape > Rebuild Scene and Assets)
│   ├── Settings/
│   │   └── CubeMazeVolumeProfile.asset    # URP Global Volume profile (Bloom for glowing exit portal)
│   └── Tests/
│       ├── EditMode/
│       │   ├── CubeMazeEscape.EditModeTests.asmdef
│       │   └── MazeValidationTests.cs     # NUnit EditMode tests (3-level rule, BFS solvability, bounds, camera framing)
│       └── PlayMode/
│           ├── CubeMazeEscape.PlayModeTests.asmdef
│           └── CubeMazeGameplayTests.cs   # NUnit PlayMode tests (4-way movement, wall blocking, UI flow, full L1->L2->L3 victory)
├── Build/
│   └── CubeMazeEscape.exe                 # Windows Standalone x64 playable build
├── Packages/
│   └── manifest.json                      # Includes com.unity.pipeline 1.1.0, URP 17.6.0, Input System 1.20.0, Test Framework 1.8.0
└── ProjectSettings/
```

---

## 5. Setup Instructions

### Opening in Unity Editor
1. Install **Unity 6.6 (`6000.6.4f1`)** with **Windows Build Support (Mono / IL2CPP)** via Unity Hub or Unity CLI.
2. Open this folder (`Puzzle-game`) in Unity Editor `6000.6.4f1` (or run `unity open .`).
3. Open `Assets/Scenes/CubeMazeEscape.unity` and press **Play**.
4. *(Optional)* To regenerate the scene, lighting, UI hierarchy, and materials at any time in the Editor, select **`Tools > Cube Maze Escape > Rebuild Scene and Assets`**.

### Running the Windows Build
Launch `Build/CubeMazeEscape.exe` directly on Windows PC.

---

## 6. Unity CLI & Pipeline Commands Used

```powershell
# 1. Environment, Editor & Pipeline discovery
unity --version
unity --help
unity --no-banner status
unity --no-banner editors
unity --no-banner pipeline editors
unity --no-banner cmd

# 2. Folder creation & script compilation
unity --no-banner cmd asset create_folder --path Assets/Scripts
unity --no-banner cmd asset create_folder --path Assets/Materials
unity --no-banner cmd asset create_folder --path Assets/Tests/EditMode
unity --no-banner cmd asset create_folder --path Assets/Tests/PlayMode
unity --no-banner recompile

# 3. Material & Scene automation via Unity Pipeline
unity --no-banner cmd editor invoke_menu --menu-path "Tools/Cube Maze Escape/Rebuild Scene and Assets"
unity --no-banner cmd console status

# 4. Automated Edit Mode & Play Mode testing
unity --no-banner cmd test list --mode all
unity --no-banner cmd test run --mode editor --save true
unity --no-banner cmd test run --mode playmode --async-tests true --save true
unity --no-banner cmd test status

# 5. Live Play Mode visual inspection & Game View capture
unity --no-banner cmd editor.playmode start
unity --no-banner cmd capture game_view --width 1280 --height 720 --output-path Screenshots/gameplay.png
unity --no-banner cmd editor.playmode stop

# 6. Windows Standalone x64 Build
unity --no-banner cmd build run --target StandaloneWindows64 --output-path Build/CubeMazeEscape.exe --confirm true
unity --no-banner cmd build status
```
