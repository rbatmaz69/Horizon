using UnityEngine;

namespace Horizon.Core
{
    /// <summary>
    /// Where to stand when measuring what a frame costs: the same places the build's draw-call report
    /// counts material slots at, baked so a running game can reach them.
    ///
    /// <para><b>It exists so that the bench and the build report about the same world.</b>
    /// <c>PrototypeSetup.DrawCallStations</c> works these out from the courses — five up the pass,
    /// three through Talheim, three on the motorway, two on Hochstadt's arterial, three up the
    /// Weissjoch, and so on — and they move whenever a course is retuned. A second list typed into the
    /// bench would agree with that one exactly until somebody changed a radius, and then the two would
    /// be measuring different places while printing the same station numbers. That is the second copy
    /// of a number this project keeps paying for; see <c>TrunkForkBuilder.MouthHalfWidth</c>, where the
    /// build reported a fork's width from its own copy of the formula and went on looking right after
    /// the formula had been fixed.</para>
    ///
    /// <para><b>In <c>Horizon.Core</c> because of who reads it.</b> It is written by
    /// <c>Horizon.EditorTools</c> and read by <c>Horizon.Bench</c>, and Bench may not reference
    /// EditorTools — EditorTools creates the bench runners, so a reference back would be a cycle. Core
    /// is the assembly with no dependencies, which makes it the only place a type both of them can see
    /// is allowed to live. <c>GroundSurface</c> and <c>SurfaceRelief</c> are here for the same
    /// reason.</para>
    ///
    /// <para>Plain world positions and no headings. A station is somewhere to stand; which way the car
    /// is pointing when it gets there is the bench's business, and baking a rotation would be a second
    /// opinion about it.</para>
    /// </summary>
    public sealed class BenchStations : ScriptableObject
    {
        [Tooltip("World positions, in the order the draw-call report numbers them. Station 1 in the "
               + "build log is element 0 here, and the two have to stay in step or a report naming "
               + "'station 13' and a bench naming 'station 13' are about different places.")]
        public Vector3[] Positions = new Vector3[0];

        /// <summary>How many places were baked. Zero means the world has not been rebuilt since this
        /// asset was introduced, which is a different thing from a world with nowhere to stand.</summary>
        public int Count => Positions != null ? Positions.Length : 0;
    }
}
