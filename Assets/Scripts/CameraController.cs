using UnityEngine;

namespace CubeMazeEscape
{
    /// <summary>
    /// Controls the fixed near-vertical (85–90°) orthographic top-down camera
    /// and automatically frames each maze level so the entire layout is clearly visible.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        [Header("Top-Down Framing")]
        [Tooltip("Near-vertical overhead pitch angle in degrees (85-90°).")]
        [Range(85f, 90f)]
        [SerializeField] private float pitchAngle = 85f;

        [Tooltip("Height/distance of the orthographic camera above the maze plane.")]
        [SerializeField] private float cameraDistance = 28f;

        [Tooltip("Extra world-space margin above and below the maze for island border and HUD.")]
        [SerializeField] private float verticalPadding = 2.45f;

        [Tooltip("Extra world-space margin left and right of the maze.")]
        [SerializeField] private float horizontalPadding = 3.1f;

        [Tooltip("Slight Z offset to keep the floating island cliff underside balanced in frame.")]
        [SerializeField] private float focusZOffset = -0.35f;

        [Header("Environment Sky")]
        [SerializeField] private Color skyBackgroundColor = new Color(0.49f, 0.77f, 0.95f, 1f);

        private Camera _camera;
        private int _framedRows = 9;
        private int _framedCols = 9;
        private float _framedTileSize = 1f;
        private int _lastWidth;
        private int _lastHeight;

        public Camera ControlledCamera
        {
            get
            {
                if (_camera == null)
                {
                    _camera = GetComponent<Camera>();
                }
                return _camera;
            }
        }

        public float PitchAngle => pitchAngle;

        private void Awake()
        {
            EnsureCameraConfigured();
        }

        private void LateUpdate()
        {
            if (Screen.width != _lastWidth || Screen.height != _lastHeight)
            {
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
                ApplyFraming();
            }
        }

        /// <summary>
        /// Automatically adjusts the fixed top-down orthographic camera to frame the given MazeLevel.
        /// </summary>
        public void FrameMaze(MazeLevel level, float tileSize = 1f)
        {
            if (level == null)
            {
                return;
            }

            FrameGrid(level.RowCount, level.ColCount, tileSize);
        }

        /// <summary>
        /// Frames an arbitrary grid of rows x cols centered around world origin.
        /// </summary>
        public void FrameGrid(int rows, int cols, float tileSize = 1f)
        {
            _framedRows = Mathf.Max(1, rows);
            _framedCols = Mathf.Max(1, cols);
            _framedTileSize = Mathf.Max(0.1f, tileSize);
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;

            EnsureCameraConfigured();
            ApplyFraming();
        }

        private void EnsureCameraConfigured()
        {
            Camera cam = ControlledCamera;
            if (cam == null)
            {
                return;
            }

            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = skyBackgroundColor;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
        }

        private void ApplyFraming()
        {
            Camera cam = ControlledCamera;
            if (cam == null)
            {
                return;
            }

            float clampedPitch = Mathf.Clamp(pitchAngle, 85f, 90f);
            Quaternion targetRotation = Quaternion.Euler(clampedPitch, 0f, 0f);
            Vector3 focusPoint = new Vector3(0f, 0f, focusZOffset);

            transform.SetPositionAndRotation(
                focusPoint - (targetRotation * Vector3.forward * cameraDistance),
                targetRotation);

            float halfMazeHeight = (_framedRows * _framedTileSize) * 0.5f + verticalPadding;
            float halfMazeWidth = (_framedCols * _framedTileSize) * 0.5f + horizontalPadding;
            float safeAspect = cam.aspect > 0.05f ? cam.aspect : (16f / 9f);

            cam.orthographicSize = Mathf.Max(halfMazeHeight, halfMazeWidth / safeAspect);
        }
    }
}
