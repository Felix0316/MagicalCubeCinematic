using Unity.Cinemachine;
using UnityEngine;

namespace MagicalCube
{
    /// <summary>
    /// Receives the Timeline signals (via a SignalReceiver) and turns them into
    /// gameplay-side events: camera shakes and the end-of-film menu.
    /// </summary>
    public class CinematicEvents : MonoBehaviour
    {
        public CinemachineImpulseSource smallImpulse;
        public CinemachineImpulseSource bigImpulse;
        public CinematicPlayer player;

        /// <summary>Soft camera shake (cube landings, heel clicks).</summary>
        public void ImpulseSmall()
        {
            if (smallImpulse != null)
            {
                smallImpulse.GenerateImpulse();
            }
        }

        /// <summary>Strong camera shake (power-up burst, final pose, wand swing).</summary>
        public void ImpulseBig()
        {
            if (bigImpulse != null)
            {
                bigImpulse.GenerateImpulse();
            }
        }

        /// <summary>Shows the replay menu.</summary>
        public void CinematicFinished()
        {
            if (player != null)
            {
                player.OnCinematicFinished();
            }
        }
    }
}
