using UnityEngine;

namespace CubeMazeEscape
{
    /// <summary>
    /// Subtle drifting motion for background floating islands and clouds outside the maze island.
    /// </summary>
    public class BackgroundFloatAnimator : MonoBehaviour
    {
        public float Amplitude = 0.14f;
        public float Frequency = 0.7f;
        public float PhaseOffset;

        private Vector3 _initialLocalPos;

        private void Start()
        {
            _initialLocalPos = transform.localPosition;
        }

        private void Update()
        {
            float dy = Mathf.Sin(Time.time * Frequency + PhaseOffset) * Amplitude;
            transform.localPosition = _initialLocalPos + new Vector3(0f, dy, 0f);
        }
    }
}
