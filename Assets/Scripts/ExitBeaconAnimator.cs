using UnityEngine;

namespace CubeMazeEscape
{
    /// <summary>
    /// Gentle rotation and vertical bobbing for the glowing 3D beacon above the maze exit tile.
    /// </summary>
    public class ExitBeaconAnimator : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 65f;
        [SerializeField] private float bobAmplitude = 0.09f;
        [SerializeField] private float bobFrequency = 2.4f;

        private Vector3 _baseLocalPos;

        private void Start()
        {
            _baseLocalPos = transform.localPosition;
        }

        private void Update()
        {
            float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            transform.localPosition = _baseLocalPos + new Vector3(0f, offsetY, 0f);
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }
    }
}
