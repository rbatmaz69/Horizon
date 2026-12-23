using Horizon.Core;
using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// The bottle's voice: gas under pressure, with a low burn beneath it. A loop, because it is held open, and
    /// it closes for the reason every loop here does.
    /// </summary>
    public sealed class NitroAudio : MonoBehaviour
    {
        [SerializeField] private NitroSystem nitro;
        [SerializeField] private AudioSource source;

        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.34f;

        private const int Rate = 22050;

        private void Awake()
        {
            if (source == null)
            {
                return;
            }

            source.clip = Build();
            source.loop = true;
            AudioLevels.SetVehicleVolume(source, 0f);
        }

        private void OnDisable()
        {
            if (source != null)
            {
                source.Stop();
            }
        }

        private void Update()
        {
            if (nitro == null || source == null)
            {
                return;
            }

            float level = nitro.Level;
            if (level <= 0.001f)
            {
                if (source.isPlaying)
                {
                    source.Stop();
                }

                return;
            }

            if (!source.isPlaying)
            {
                source.Play();
            }

            AudioLevels.SetVehicleVolume(source, volume * level);
            source.pitch = Mathf.Lerp(0.8f, 1.08f, level) + 0.12f * (1f - nitro.Charge);
        }

        private static AudioClip Build()
        {
            const int fade = 3072;
            var raw = new float[Rate + fade];
            uint state = 0x5D2F91C3u;
            float low = 0f, lower = 0f, band = 0f, hold = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                float white = state / (float)uint.MaxValue * 2f - 1f;

                // The gas: noise between about one and four kilohertz. The burn: the same noise far below.
                band += (white - band) * 0.62f;
                hold += (band - hold) * 0.22f;
                low += (white - low) * 0.05f;
                lower += (low - lower) * 0.05f;
                float flutter = 0.86f + 0.14f * Mathf.Sin(i * (2f * Mathf.PI * 31f / Rate));
                raw[i] = (band - hold) * 0.5f + lower * 4.2f * flutter;
            }

            var samples = new float[Rate];
            float peak = 0.0001f;
            for (int i = 0; i < Rate; i++)
            {
                float t = i / (float)fade;
                samples[i] = i < fade ? raw[i] * t + raw[Rate + i] * (1f - t) : raw[i];
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }

            for (int i = 0; i < Rate; i++)
            {
                samples[i] *= 0.8f / peak;
            }

            AudioClip clip = AudioClip.Create("Nitro", Rate, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
