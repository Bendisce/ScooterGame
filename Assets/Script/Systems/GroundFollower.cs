using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Makes the object follow the main camera's X and Z position, keeping its own Y.
    /// Useful for the infinite ground filler.
    /// </summary>
    public class GroundFollower : MonoBehaviour
    {
        private Transform _target;
        
        [Tooltip("Y position to maintain.")]
        public float fixedY = -20f;

        private void LateUpdate()
        {
            if (_target == null)
            {
                if (Camera.main != null)
                {
                    _target = Camera.main.transform;
                }
                else
                {
                    return;
                }
            }

            Vector3 targetPos = _target.position;
            // Snap to X and Z of the camera, keep fixed Y
            transform.position = new Vector3(targetPos.x, fixedY, targetPos.z);
        }
    }
}
