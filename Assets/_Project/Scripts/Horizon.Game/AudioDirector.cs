using Horizon.Core;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// The one owner of how loud this game is.
    ///
    /// <para><b>One owner, four consumers</b> — <c>EngineAudio</c>, <c>ContactAudio</c>,
    /// <c>RainAudio</c> and <c>UiAudio</c>. Four separate reads of <see cref="PlayerChoices"/>, each
    /// with a ramp of its own, would be four things able to disagree about how loud the game is, and
    /// what would show is a menu that clicks at the old level after the engine has gone quiet. It is
    /// <c>WeatherDirector</c>'s shape exactly, and its argument: the needle and the whistle are the
    /// same number.</para>
    ///
    /// <para><b>It polls rather than being told, for <c>WeatherDirector</c>'s reason.</b> Every path
    /// that can change a volume — the slider, a settings page opened mid-drive, a future remote
    /// player taking a host's mix — would otherwise have to remember to call something, and the
    /// failure mode of a forgotten call is a slider that does nothing, which reads as the game being
    /// broken. Polling three floats is free; the native write behind them is not done unless a number
    /// actually moved.</para>
    ///
    /// <para><b>No ramp, deliberately.</b> A volume slider is dragged while the sound it controls is
    /// playing, and the whole point of dragging it is to hear the result under your thumb. Easing
    /// towards the new value would put a lag between the finger and the ear, which on the one control
    /// in this game whose feedback <i>is</i> the thing being controlled reads as the slider being
    /// broken. This is the opposite call from the rain's ramp and for the opposite reason.</para>
    ///
    /// <para><b>In Bootstrap, beside <c>QualityDirector</c>.</b> It has to be alive before the world
    /// scene loads: the car begins making noise on the frame it is placed, and a director that
    /// arrived afterwards would let one second of engine through at full volume for a player who had
    /// set it to nothing. That second is the whole of the complaint this feature exists to answer.</para>
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private float master = -1f;
        private float vehicle = -1f;
        private float ui = -1f;

        private void Awake()
        {
            // PlayerChoices.Load runs in GameBootstrap.Awake, which is not ordered against this one.
            // Applying here as well as in Update costs nothing and removes the race: whichever ran
            // first, the first rendered frame is already at the right volume.
            Apply();
        }

        private void Update()
        {
            Apply();
        }

        /// <summary>
        /// Pushes the saved choices at everything that makes a noise.
        ///
        /// <para>Public because the settings page calls it the moment a slider moves, rather than
        /// waiting for the next frame — the same reason <c>TimeOfDayController.Apply</c> is public
        /// and called straight from the menus.</para>
        /// </summary>
        public void Apply()
        {
            if (Mathf.Approximately(master, PlayerChoices.MasterVolume)
                && Mathf.Approximately(vehicle, PlayerChoices.VehicleVolume)
                && Mathf.Approximately(ui, PlayerChoices.InterfaceVolume))
            {
                return;
            }

            master = PlayerChoices.MasterVolume;
            vehicle = PlayerChoices.VehicleVolume;
            ui = PlayerChoices.InterfaceVolume;

            AudioLevels.Master = master;
            AudioLevels.Vehicle = vehicle;
            AudioLevels.Interface = ui;

            // The master is the only one spent here. The other two are read where a level is already
            // being computed — see AudioLevels for why a director writing AudioSource.volume would be
            // a second writer on a field the car owns.
            AudioListener.volume = master;
        }
    }
}
