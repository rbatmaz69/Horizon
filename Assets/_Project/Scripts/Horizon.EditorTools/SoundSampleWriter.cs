using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Horizon.Music;
using Horizon.Vehicle;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Writes every engine and every tune to a WAV file and measures them, because no picture this project
    /// takes says anything about a sound.
    ///
    /// <para>An engine sample is the same nine seconds for every car: ticking over, a pull to the redline, a
    /// gear change, and a lift. They go to <c>Logs/sound</c> and are for listening to.</para>
    /// </summary>
    public static class SoundSampleWriter
    {
        [MenuItem("Tools/Horizon/Write Sound Samples", priority = 44)]
        public static void Write()
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "sound");
            Directory.CreateDirectory(folder);
            var report = new StringBuilder("[Horizon] Sound samples:");

            foreach ((string profile, string path) in VehicleConfigPresets.All)
            {
                var config = AssetDatabase.LoadAssetAtPath<VehicleConfig>(path);
                if (config == null)
                {
                    continue;
                }

                EngineVoiceSpec spec = EngineAudio.SpecOf(config);
                float[] drive = Drive(spec, out float seam);
                Save(Path.Combine(folder, $"Engine_{profile}.wav"), drive, drive.Length, EngineSynth.SampleRate, 1);
                report.Append($"\n  {profile}: {spec.IdleHz:0}-{spec.RedlineHz:0} Hz, {Loudness(drive, drive.Length):0.0} dB");

                // A loop whose ends miss each other by more than its own steepest step ticks.
                if (seam > 1f)
                {
                    Debug.LogError($"[Horizon] The engine loop of '{profile}' does not close: {seam:0.0} times its steepest step.");
                }
            }

            // One thread each. The editor works out a tune in several seconds where a build needs a fraction of one.
            const int longest = MusicPlayer.SampleRate * 180;
            var hours = new[] { MusicHour.Day, MusicHour.Night };
            var lines = new string[MusicTheme.Count * hours.Length];
            Parallel.For(0, lines.Length, index =>
            {
                var place = (MusicPlace)(index / hours.Length);
                MusicHour hour = hours[index % hours.Length];
                var player = new MusicPlayer((uint)((int)place * 97 + (int)hour + 13));
                var tune = new float[longest * 2];
                player.Ask(place, hour);
                int at = 0;
                do
                {
                    player.Render(tune, at * 2, 1024);
                    at += 1024;
                }
                while (player.IsSounding && at + 1024 <= longest);

                Save(Path.Combine(folder, $"Music_{place}_{hour}.wav"), tune, at * 2, MusicPlayer.SampleRate, 2);
                lines[index] = $"\n  {place} {hour}: {at / (float)MusicPlayer.SampleRate:0} s, {Loudness(tune, at * 2):0.0} dB";
            });

            for (int place = 0; place < MusicTheme.Count; place++)
            {
                CheckTune((MusicPlace)place);
            }

            for (int i = 0; i < Game.RaceAudio.CueCount; i++)
            {
                float[] cue = Game.RaceAudio.Build((Game.RaceAudio.Cue)i);
                Save(Path.Combine(folder, $"Cue_{(Game.RaceAudio.Cue)i}.wav"), cue, cue.Length, 32000, 1);
                report.Append($"\n  Cue {(Game.RaceAudio.Cue)i}: {cue.Length / 32000f:0.00} s, {Loudness(cue, cue.Length):0.0} dB");
            }

            report.Append(string.Concat(lines));
            Debug.Log(report.ToString());
        }

        /// <summary>A phrase that is short of its four bars plays on, half a bar out.</summary>
        private static void CheckTune(MusicPlace place)
        {
            MusicTheme theme = MusicTheme.For(place);
            if (theme.IsRace && (theme.Kick.Length != 16 || theme.Snare.Length != 16 || theme.Hat.Length != 16 || theme.BassLine.Length != 16))
            {
                Debug.LogError($"[Horizon] A drum line of '{place}' is not sixteen steps long.");
            }

            foreach (int[] phrase in new[] { theme.PhraseA, theme.PhraseB })
            {
                int eighths = 0;
                for (int i = 1; i < phrase.Length; i += 2)
                {
                    eighths += phrase[i];
                }

                if (eighths != theme.Bar * 4 || theme.FigurePattern.Length != theme.Bar)
                {
                    Debug.LogError($"[Horizon] A phrase of '{place}' is {eighths} eighths long and not {theme.Bar * 4}.");
                }
            }
        }

        private static float[] Drive(in EngineVoiceSpec spec, out float seam)
        {
            var clips = new float[6][];
            seam = 0f;
            for (int i = 0; i < clips.Length; i++)
            {
                float[] clip = EngineSynth.Build(spec, (EngineSynth.Voice)(i / 2), (i & 1) != 0);
                float steepest = 1e-6f;
                for (int n = 1; n < clip.Length; n++)
                {
                    steepest = Mathf.Max(steepest, Mathf.Abs(clip[n] - clip[n - 1]));
                }

                seam = Mathf.Max(seam, Mathf.Abs(clip[0] - clip[clip.Length - 1]) / steepest);
                clips[i] = clip;
            }

            const int rate = EngineSynth.SampleRate;
            var heard = new float[rate * 9];
            float low = EngineSynth.ClipFiring(spec, false);
            float high = EngineSynth.ClipFiring(spec, true);
            double lowAt = 0.0;
            double highAt = 0.0;
            float revs = 0f;
            float load = 0f;

            for (int i = 0; i < heard.Length; i++)
            {
                float t = i / (float)rate;
                float target = t < 2f ? 0f
                    : t < 5f ? (t - 2f) / 3f * 0.95f
                    : t < 5.3f ? 0.6f
                    : t < 7f ? 0.6f + (t - 5.3f) * 0.2f : Mathf.Max(0f, 0.95f - (t - 7f) * 0.6f);
                revs += (target - revs) * 6f / rate;
                load += ((t > 2f && t < 7f ? 1f : 0f) - load) * 8f / rate;

                float firing = EngineSynth.FiringAt(spec, revs);
                lowAt = (lowAt + firing / low) % EngineSynth.Length;
                highAt = (highAt + firing / high) % EngineSynth.Length;
                float share = EngineSynth.HighShare(revs);
                float level = 0.24f + 0.52f * load;

                heard[i] = Pair(clips, 0, lowAt, highAt, share) * level * (1f - load)
                           + Pair(clips, 2, lowAt, highAt, share) * level * load
                           + Pair(clips, 4, lowAt, highAt, share) * 0.34f * (0.3f + 0.7f * load);
            }

            return heard;
        }

        private static float Pair(float[][] clips, int first, double lowAt, double highAt, float share) =>
            clips[first][(int)lowAt] * (1f - share) + clips[first + 1][(int)highAt] * share;

        private static double Loudness(float[] samples, int count)
        {
            double energy = 0.0;
            for (int i = 0; i < count; i++)
            {
                energy += samples[i] * (double)samples[i];
            }

            return 20.0 * Math.Log10(Math.Max(1e-6, Math.Sqrt(energy / count)));
        }

        private static void Save(string path, float[] samples, int count, int rate, int channels)
        {
            using (var file = new BinaryWriter(File.Create(path)))
            {
                file.Write(Encoding.ASCII.GetBytes("RIFF"));
                file.Write(36 + count * 2);
                file.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                file.Write(16);
                file.Write((short)1);
                file.Write((short)channels);
                file.Write(rate);
                file.Write(rate * channels * 2);
                file.Write((short)(channels * 2));
                file.Write((short)16);
                file.Write(Encoding.ASCII.GetBytes("data"));
                file.Write(count * 2);
                for (int i = 0; i < count; i++)
                {
                    file.Write((short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
                }
            }
        }
    }
}
