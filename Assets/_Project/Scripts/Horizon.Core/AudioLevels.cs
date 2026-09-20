using UnityEngine;

namespace Horizon.Core
{
    /// <summary>
    /// How loud each family of sound is, as the player asked for it.
    ///
    /// <para><b>Nothing in this game could be turned down.</b> There was no master volume, no mix and
    /// no mute — on a phone game whose engine is a synthesised harmonic stack that runs continuously
    /// from the moment the car is placed. It was reported the way a fault like this is always
    /// reported, which is by somebody who had been listening to it: a headache, not a log line. The
    /// synthesis is not the problem and neither is the level it was tuned at; the problem was that
    /// the number existed nowhere the player could reach.</para>
    ///
    /// <para><b>A static in <c>Horizon.Core</c>, which is the shape this project already uses for
    /// exactly this.</b> The sound is made in <c>Horizon.Vehicle</c> (eleven sources across
    /// <c>EngineAudio</c>, <c>ContactAudio</c> and <c>RainAudio</c>) and in <c>Horizon.Game</c>
    /// (<c>UiAudio</c>); the choice is made in a menu, which is <c>Horizon.Game</c>. A lower module
    /// may not reference a higher one, so the number has to live in the assembly with no dependencies
    /// and be written from above — which is precisely what <c>DriveInput.Current</c> does for the
    /// controls, and what CLAUDE.md names as the pattern to copy rather than invent around.</para>
    ///
    /// <para><b>Why not an <c>AudioMixer</c>, which is the ordinary Unity answer.</b> A mixer is a
    /// GUID-linked asset with no scripting API to create one, and everything in this project is built
    /// from code by <c>PrototypeSetup</c> precisely so that it can be reviewed as a diff. A mixer
    /// would be the first hand-authored asset in the world and the first thing a rebuild could not
    /// reproduce.</para>
    ///
    /// <para><b>Why not push volumes at the sources from a director.</b> Every one of those eleven
    /// sources has its level recomputed from the car's state on the frame it is heard — revs, load,
    /// slip, boost, closing speed, how much roof is overhead. A director writing <c>volume</c> would
    /// be a second writer on a field with one owner, and what shows is an engine that fights its own
    /// mix. So the scale is read at the point where the level is already being written, through
    /// <see cref="SetVehicleVolume"/>, and never anywhere else.</para>
    ///
    /// <para><b>The master is deliberately not here in effect, only in record.</b> What actually
    /// makes the whole game quieter is <c>AudioListener.volume</c>, which is Unity's own global and
    /// needs no cooperation from anything; <c>AudioDirector</c> writes it. This class holds the value
    /// so that all three numbers are in one place and a reader does not have to know that one of them
    /// is spent differently.</para>
    /// </summary>
    public static class AudioLevels
    {
        /// <summary>
        /// Everything, including the menu. Spent on <c>AudioListener.volume</c> by
        /// <c>AudioDirector</c>.
        /// </summary>
        public static float Master { get; set; } = 1f;

        /// <summary>
        /// The car: engine, exhaust, turbo, tyres, impacts, scrape, rumble and the rain on the roof.
        ///
        /// <para>One number for all of it rather than a channel each, because they are one subject.
        /// CLAUDE.md's rule about the mix is that the car <i>is</i> the game and anything that is not
        /// the car is competing with it — the argument that deleted the wind layer and then the whole
        /// ambient bed. Splitting the car into six sliders would invite a player to build a mix in
        /// which the thing they are driving is not the loudest thing on screen.</para>
        /// </summary>
        public static float Vehicle { get; set; } = 1f;

        /// <summary>The menu's two taps. Separate from the car because they are the one sound that
        /// happens while nothing is being driven, and the one a player may want to keep after they
        /// have turned the engine down to nothing.</summary>
        public static float Interface { get; set; } = 1f;

        /// <summary>
        /// Writes a vehicle source's volume, scaled.
        ///
        /// <para><b>Every <c>volume</c> assignment in <c>Horizon.Vehicle</c> goes through here, and
        /// that is checkable rather than a convention:</b> after this change a grep for
        /// <c>.volume =</c> in that assembly returns nothing. A scale applied at nine sites out of ten
        /// is one sound that ignores the slider, which reads as the setting being broken rather than
        /// as a line having been missed — the "one forgotten call" failure this project has recorded
        /// against tagged surfaces, against the wind mask and against the vegetation counters.</para>
        /// </summary>
        public static void SetVehicleVolume(AudioSource source, float volume)
        {
            if (source != null)
            {
                source.volume = volume * Vehicle;
            }
        }

        /// <summary>
        /// Fires a vehicle one-shot, scaled.
        ///
        /// <para><b>This exists because the grep that was supposed to prove the rule could not see
        /// these.</b> The invariant above was written as "no <c>.volume =</c> anywhere in
        /// <c>Horizon.Vehicle</c>", it was true, and it missed four sounds outright: the exhaust bang,
        /// the overrun, the blow-off valve and the impact thud all take their level as an argument to
        /// <c>PlayOneShot</c> and never touch <c>AudioSource.volume</c> at all. So the car could be
        /// turned down to nothing and the first thing it hit still arrived at full level — on a slider
        /// built because somebody had a headache, which is the worst possible exception for it to
        /// have.</para>
        ///
        /// <para><b>The lesson is this project's own, turned on its own check:</b> a test that cannot
        /// reach its subject finds nothing wrong and is indistinguishable from a clean pass. The
        /// invariant is now two greps rather than one — neither <c>.volume =</c> nor
        /// <c>PlayOneShot(</c> may appear in that assembly.</para>
        /// </summary>
        public static void PlayVehicleOneShot(AudioSource source, AudioClip clip, float volume)
        {
            if (source != null && clip != null)
            {
                source.PlayOneShot(clip, volume * Vehicle);
            }
        }
    }
}
