using UnityEngine;

namespace MagicalCube
{
    /// <summary>
    /// Turns an object around the world Y axis so a chosen local axis faces the main
    /// camera. Used for the "?" and "!" thought marks above the cube.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(1000)]
    public class FaceCameraYaw : MonoBehaviour
    {
        [Tooltip("Extra yaw in degrees. The marks are modelled facing +X, hence -90.")]
        public float yawOffset = -90f;

        void LateUpdate()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return;
            }
            Vector3 toCamera = mainCamera.transform.position - transform.position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude < 1e-6f)
            {
                return;
            }
            transform.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up) * Quaternion.Euler(0f, yawOffset, 0f);
        }
    }
}
