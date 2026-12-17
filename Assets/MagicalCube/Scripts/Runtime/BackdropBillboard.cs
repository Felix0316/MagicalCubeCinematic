using UnityEngine;

namespace MagicalCube
{
    /// <summary>
    /// Keeps a large quad (the light rays of the transformation space) behind a target
    /// as seen from the main camera, so the rays always radiate around the cube.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(1000)]
    public class BackdropBillboard : MonoBehaviour
    {
        public Transform target;
        public Vector3 targetOffset = new Vector3(0f, 3f, 0f);
        public float distance = 40f;

        [Tooltip("Roll around the view axis in degrees (animated by Timeline).")]
        public float roll;

        void LateUpdate()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null || target == null)
            {
                return;
            }
            Vector3 focus = target.position + targetOffset;
            Vector3 direction = focus - mainCamera.transform.position;
            if (direction.sqrMagnitude < 1e-6f)
            {
                return;
            }
            direction.Normalize();
            transform.position = focus + direction * distance;
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
        }
    }
}
