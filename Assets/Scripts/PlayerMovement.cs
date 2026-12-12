using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CubeMazeEscape
{
    /// <summary>
    /// Controls the playable 3D cube character on a cardinal grid.
    /// Supports WASD and Arrow keys (via Unity Input System) as well as programmatic Move calls.
    /// Enforces one-tile-at-a-time smooth movement, strict wall/boundary blocking, and no diagonal motion.
    /// </summary>
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Movement Settings")]
        [Tooltip("Duration in seconds to smoothly animate moving one grid tile.")]
        [SerializeField] private float moveDuration = 0.125f;

        [Tooltip("Cube visual size relative to a 1x1 maze tile.")]
        [SerializeField] private float cubeSize = 0.70f;

        [Tooltip("Subtle hop height during tile-to-tile movement.")]
        [SerializeField] private float hopArcHeight = 0.09f;

        [Tooltip("Subtle forward tilt angle in degrees while moving.")]
        [SerializeField] private float moveTiltAngle = 10f;

        private MazeLevel _currentLevel;
        private float _tileSize = 1f;
        private Transform _visualRoot;

        private Vector3 _moveFromWorld;
        private Vector3 _moveToWorld;
        private Vector3 _moveTiltAxis;
        private float _moveElapsed;

        private float _bumpElapsed = -1f;
        private Vector3 _bumpDirection;
        private const float BumpDuration = 0.08f;

        public Vector2Int CurrentGridPos { get; private set; }
        public bool IsMoving { get; private set; }
        public bool InputEnabled { get; set; }
        public int MoveCount { get; private set; }

        /// <summary>
        /// Fired once when the player cube finishes moving onto the Exit ('E') tile.
        /// </summary>
        public event Action OnExitReached;

        /// <summary>
        /// Fired each time the player completes a valid 1-tile move (passes new move count).
        /// </summary>
        public event Action<int> OnMoveCompleted;

        private float BaseCenterY => cubeSize * 0.5f;

        /// <summary>
        /// Builds or updates the 3D cube visuals and places the cube at the level's starting tile ('S').
        /// </summary>
        public void InitializeForLevel(MazeLevel level, float tileSize, Material bodyMaterial, Material topMaterial)
        {
            _currentLevel = level ?? throw new ArgumentNullException(nameof(level));
            _tileSize = Mathf.Max(0.1f, tileSize);

            EnsureVisualHierarchy(bodyMaterial, topMaterial);
            ResetToStart();
        }

        /// <summary>
        /// Resets the cube immediately back to the current level's starting position ('S') and clears movement state.
        /// </summary>
        public void ResetToStart()
        {
            if (_currentLevel == null)
            {
                return;
            }

            IsMoving = false;
            _moveElapsed = 0f;
            _bumpElapsed = -1f;
            MoveCount = 0;
            CurrentGridPos = _currentLevel.StartPos;

            Vector3 startWorld = _currentLevel.GridToWorld(CurrentGridPos, _tileSize, BaseCenterY);
            transform.SetPositionAndRotation(startWorld, Quaternion.identity);

            if (_visualRoot != null)
            {
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localRotation = Quaternion.identity;
            }
        }

        private void Update()
        {
            UpdateBumpFeedback();

            if (IsMoving)
            {
                AdvanceMoveAnimation(Time.deltaTime);
                return;
            }

            if (!InputEnabled || _currentLevel == null)
            {
                return;
            }

            if (TryReadCardinalInput(out MoveDirection direction))
            {
                TryMove(direction);
            }
        }

        /// <summary>
        /// Attempts to move one grid cell in the given cardinal direction.
        /// Returns true if the move is valid and started; false if already moving, disabled, out of bounds, or blocked by a wall.
        /// </summary>
        public bool TryMove(MoveDirection direction)
        {
            if (IsMoving || _currentLevel == null)
            {
                return false;
            }

            Vector2Int targetGridPos = MazeLevel.Step(CurrentGridPos, direction);

            // Prevent leaving maze bounds or entering any wall tile.
            if (!_currentLevel.IsInBounds(targetGridPos) ||
                _currentLevel.IsWall(targetGridPos) ||
                !_currentLevel.IsWalkable(targetGridPos))
            {
                TriggerBlockedBump(direction);
                return false;
            }

            _moveFromWorld = _currentLevel.GridToWorld(CurrentGridPos, _tileSize, BaseCenterY);
            _moveToWorld = _currentLevel.GridToWorld(targetGridPos, _tileSize, BaseCenterY);
            Vector3 worldDelta = (_moveToWorld - _moveFromWorld).normalized;
            _moveTiltAxis = Vector3.Cross(Vector3.up, worldDelta);

            CurrentGridPos = targetGridPos;
            IsMoving = true;
            _moveElapsed = 0f;
            _bumpElapsed = -1f;

            if (moveDuration <= 0.0001f)
            {
                FinishCurrentMove();
            }

            return true;
        }

        /// <summary>
        /// Completes an in-progress tile animation immediately (useful for deterministic automated tests).
        /// </summary>
        public void CompleteMoveImmediate()
        {
            if (IsMoving)
            {
                FinishCurrentMove();
            }
        }

        private void AdvanceMoveAnimation(float deltaTime)
        {
            _moveElapsed += Mathf.Max(0f, deltaTime);
            float t = moveDuration > 0.0001f ? Mathf.Clamp01(_moveElapsed / moveDuration) : 1f;
            float smoothT = t * t * (3f - 2f * t);

            Vector3 flatPos = Vector3.Lerp(_moveFromWorld, _moveToWorld, smoothT);
            float arcY = Mathf.Sin(t * Mathf.PI) * hopArcHeight;
            transform.position = flatPos + new Vector3(0f, arcY, 0f);

            if (_visualRoot != null)
            {
                float tilt = Mathf.Sin(t * Mathf.PI) * moveTiltAngle;
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localRotation = Quaternion.AngleAxis(tilt, _moveTiltAxis);
            }

            if (t >= 1f)
            {
                FinishCurrentMove();
            }
        }

        private void FinishCurrentMove()
        {
            IsMoving = false;
            _moveElapsed = 0f;

            transform.SetPositionAndRotation(_moveToWorld, Quaternion.identity);
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localRotation = Quaternion.identity;
            }

            MoveCount++;
            OnMoveCompleted?.Invoke(MoveCount);

            if (_currentLevel != null && _currentLevel.IsExit(CurrentGridPos))
            {
                InputEnabled = false;
                OnExitReached?.Invoke();
            }
        }

        private void TriggerBlockedBump(MoveDirection direction)
        {
            Vector3 dirVec;
            switch (direction)
            {
                case MoveDirection.Up: dirVec = Vector3.forward; break;
                case MoveDirection.Down: dirVec = Vector3.back; break;
                case MoveDirection.Left: dirVec = Vector3.left; break;
                case MoveDirection.Right: dirVec = Vector3.right; break;
                default: dirVec = Vector3.zero; break;
            }

            _bumpDirection = dirVec;
            _bumpElapsed = 0f;
        }

        private void UpdateBumpFeedback()
        {
            if (_bumpElapsed < 0f || _visualRoot == null || IsMoving)
            {
                return;
            }

            _bumpElapsed += Time.deltaTime;
            if (_bumpElapsed >= BumpDuration)
            {
                _bumpElapsed = -1f;
                _visualRoot.localPosition = Vector3.zero;
                return;
            }

            float phase = Mathf.Sin((_bumpElapsed / BumpDuration) * Mathf.PI);
            _visualRoot.localPosition = _bumpDirection * (0.055f * phase);
        }

        /// <summary>
        /// Reads WASD or Arrow keys using Unity Input System and outputs at most ONE cardinal direction.
        /// Simultaneous orthogonal held keys are ignored to prevent unintended diagonal zig-zagging.
        /// </summary>
        private static bool TryReadCardinalInput(out MoveDirection direction)
        {
            direction = MoveDirection.Up;
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return false;
            }

            bool upDownThisFrame = kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            bool downDownThisFrame = kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
            bool leftDownThisFrame = kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame;
            bool rightDownThisFrame = kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;

            int pressedCount = (upDownThisFrame ? 1 : 0) + (downDownThisFrame ? 1 : 0) +
                               (leftDownThisFrame ? 1 : 0) + (rightDownThisFrame ? 1 : 0);

            if (pressedCount == 1)
            {
                if (upDownThisFrame) { direction = MoveDirection.Up; return true; }
                if (downDownThisFrame) { direction = MoveDirection.Down; return true; }
                if (leftDownThisFrame) { direction = MoveDirection.Left; return true; }
                if (rightDownThisFrame) { direction = MoveDirection.Right; return true; }
            }

            bool upHeld = kb.wKey.isPressed || kb.upArrowKey.isPressed;
            bool downHeld = kb.sKey.isPressed || kb.downArrowKey.isPressed;
            bool leftHeld = kb.aKey.isPressed || kb.leftArrowKey.isPressed;
            bool rightHeld = kb.dKey.isPressed || kb.rightArrowKey.isPressed;

            int verticalAxis = (upHeld ? 1 : 0) - (downHeld ? 1 : 0);
            int horizontalAxis = (rightHeld ? 1 : 0) - (leftHeld ? 1 : 0);

            // Reject diagonal hold (both horizontal and vertical held at the same time).
            if (verticalAxis != 0 && horizontalAxis != 0)
            {
                return false;
            }

            if (verticalAxis > 0) { direction = MoveDirection.Up; return true; }
            if (verticalAxis < 0) { direction = MoveDirection.Down; return true; }
            if (horizontalAxis < 0) { direction = MoveDirection.Left; return true; }
            if (horizontalAxis > 0) { direction = MoveDirection.Right; return true; }

            return false;
        }

        private void EnsureVisualHierarchy(Material bodyMaterial, Material topMaterial)
        {
            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider>();
            }
            col.size = Vector3.one * cubeSize;

            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody>();
            }
            rb.isKinematic = true;
            rb.useGravity = false;

            if (_visualRoot == null)
            {
                Transform existing = transform.Find("VisualCube");
                if (existing != null)
                {
                    _visualRoot = existing;
                }
                else
                {
                    GameObject visualObj = new GameObject("VisualCube");
                    visualObj.transform.SetParent(transform, false);
                    _visualRoot = visualObj.transform;

                    GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    body.name = "CubeBody";
                    body.transform.SetParent(_visualRoot, false);
                    body.transform.localScale = Vector3.one * cubeSize;
                    DestroyColliderSafe(body.GetComponent<Collider>());

                    GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cap.name = "CubeHighlightCap";
                    cap.transform.SetParent(_visualRoot, false);
                    cap.transform.localPosition = new Vector3(0f, cubeSize * 0.46f, 0f);
                    cap.transform.localScale = new Vector3(cubeSize * 0.80f, cubeSize * 0.10f, cubeSize * 0.80f);
                    DestroyColliderSafe(cap.GetComponent<Collider>());
                }
            }

            Transform bodyTr = _visualRoot.Find("CubeBody");
            if (bodyTr != null && bodyMaterial != null)
            {
                MeshRenderer mr = bodyTr.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = bodyMaterial;
            }

            Transform capTr = _visualRoot.Find("CubeHighlightCap");
            if (capTr != null && (topMaterial != null || bodyMaterial != null))
            {
                MeshRenderer mr = capTr.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = topMaterial != null ? topMaterial : bodyMaterial;
            }
        }

        private static void DestroyColliderSafe(Collider collider)
        {
            if (collider == null) return;
            if (Application.isPlaying)
            {
                Destroy(collider);
            }
            else
            {
                DestroyImmediate(collider);
            }
        }
    }
}
