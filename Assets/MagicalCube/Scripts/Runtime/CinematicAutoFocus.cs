using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MagicalCube
{
    /// <summary>
    /// Keeps the Depth of Field override focused on the cube while Cinemachine cuts
    /// between shots (play mode only, so the volume profile asset is never modified).
    /// </summary>
    [DefaultExecutionOrder(1100)]
    public class CinematicAutoFocus : MonoBehaviour
    {
        public Volume volume;
        public Transform focusTarget;
        [Tooltip("How fast the focus follows distance changes (1/s).")]
        public float sharpness = 10f;
        public float minDistance = 0.5f;

        DepthOfField depthOfField;
        float focus = 10f;

        void Start()
        {
            if (volume != null && volume.profile != null)
            {
                volume.profile.TryGet(out depthOfField);
            }
        }

        void LateUpdate()
        {
            if (depthOfField == null || focusTarget == null)
            {
                return;
            }
            float distance = Mathf.Max(minDistance, Vector3.Distance(transform.position, focusTarget.position));
            float blend = 1f - Mathf.Exp(-sharpness * Time.deltaTime);
            // Snap on camera cuts (large jumps), ease otherwise.
            focus = Mathf.Abs(distance - focus) > 4f ? distance : Mathf.Lerp(focus, distance, blend);
            depthOfField.focusDistance.Override(focus);
        }
    }
}
