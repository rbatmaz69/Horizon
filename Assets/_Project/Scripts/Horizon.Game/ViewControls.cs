using Horizon.Core;
using Horizon.Input;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// The two view controls: which camera, and a look over the shoulder while it is held.
    ///
    /// <para>On the canvas, because the buttons are there. The rig is in the world scene and is found once
    /// that has loaded. C and B on a keyboard, the top face button and a click of the right stick on a
    /// gamepad.</para>
    /// </summary>
    public sealed class ViewControls : MonoBehaviour
    {
        private const float SearchInterval = 0.5f;

        private ChaseCamera rig;
        private float nextSearch;

        /// <summary>Steps to the next camera and remembers it.</summary>
        public void NextView()
        {
            PlayerChoices.View = (CameraView)(((int)PlayerChoices.View + 1) % ChaseCamera.ViewCount);
            PlayerChoices.Save();
        }

        private void Update()
        {
            if (rig == null)
            {
                if (Time.unscaledTime < nextSearch)
                {
                    return;
                }

                nextSearch = Time.unscaledTime + SearchInterval;
                rig = FindFirstObjectByType<ChaseCamera>();
                if (rig == null)
                {
                    return;
                }
            }

            bool driving = Time.timeScale > 0f;
            if (driving && ViewKeys.NextPressed)
            {
                NextView();
            }

            rig.SetSeat(PlayerChoices.SeatMetres, PlayerChoices.SeatDegrees);
            rig.View = PlayerChoices.View;
            rig.LookBack = driving && (TouchControlState.LookBack || ViewKeys.LookBackHeld);
        }
    }
}
