using Horizon.Core;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Tells the cabin what it cannot know: that somebody is sitting in it, and that it rains. And takes the
    /// top off everything outside while they are, because there is a door between.
    ///
    /// <para>On the chase camera, beside the listener whose filter it turns. The music and the menu are played
    /// past that filter.</para>
    /// </summary>
    [RequireComponent(typeof(AudioLowPassFilter))]
    public sealed class CockpitDirector : MonoBehaviour
    {
        [Tooltip("What is left of the sound outside with the doors shut, in hertz.")]
        [SerializeField] private float shutCutoff = 3400f;

        private const float OpenCutoff = 20000f;

        private ChaseCamera rig;
        private AudioLowPassFilter filter;
        private WeatherDirector weather;
        private VehicleCover cover;
        private VehicleBodySet bodies;
        private Cockpit cockpit;
        private int body = -1;
        private float cutoff = OpenCutoff;

        private void Start()
        {
            rig = GetComponent<ChaseCamera>();
            filter = GetComponent<AudioLowPassFilter>();
            filter.enabled = false;

            var vehicle = FindFirstObjectByType<VehicleController>();
            bodies = vehicle != null ? vehicle.GetComponentInChildren<VehicleBodySet>() : null;
            cover = vehicle != null ? vehicle.GetComponentInChildren<VehicleCover>() : null;
            weather = FindFirstObjectByType<WeatherDirector>();
        }

        private void LateUpdate()
        {
            if (bodies == null)
            {
                return;
            }

            if (body != bodies.ActiveBody)
            {
                body = bodies.ActiveBody;
                cockpit = bodies.ActiveRoot != null ? bodies.ActiveRoot.GetComponent<Cockpit>() : null;
            }

            if (cockpit == null)
            {
                return;
            }

            bool inside = rig.View == CameraView.Driver && rig.enabled;
            cockpit.Driven = inside;

            float rain = weather != null ? weather.Rain01 : 0f;
            float snow = weather != null ? weather.SnowShare(transform.position.y) : 0f;
            cockpit.Rain = rain * (1f - 0.7f * snow) * (1f - (cover != null ? cover.CoverAmount : 0f));

            float wanted = inside && !cockpit.Open ? shutCutoff : OpenCutoff;
            cutoff = Mathf.Lerp(cutoff, wanted, 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
            bool shut = cutoff < OpenCutoff * 0.95f;
            if (filter.enabled != shut)
            {
                filter.enabled = shut;
            }

            if (shut)
            {
                filter.cutoffFrequency = cutoff;
            }
        }
    }
}
