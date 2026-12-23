using System.Collections.Generic;
using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>
    /// What is put up beside a road for a race and taken away afterwards: the arch over the line, arrows on the
    /// outside of the sharp bends, and people behind a fence at the start, the finish and the best corners.
    ///
    /// <para>The ground beside a course is only there near the player, so each thing looks for its own ground
    /// when it is about to be seen, and stays away where there is none to stand on.</para>
    /// </summary>
    public sealed class CourseDressing : MonoBehaviour
    {
        [SerializeField] private Material paint;
        [SerializeField] private Mesh arch;
        [SerializeField] private Mesh arrowLeft;
        [SerializeField] private Mesh arrowRight;
        [SerializeField] private Mesh[] crowds = new Mesh[0];

        /// <summary>Half the tarmac the arch was drawn for.</summary>
        public const float ArchHalf = 7f;

        private const float SeenFrom = 260f;
        private const float SharpBend = 1f / 62f;
        private const float CrowdHalf = 4.6f;

        private enum Ground
        {
            Unknown,
            Good,
            None,
        }

        private sealed class Item
        {
            public Transform Body;
            public MeshRenderer Seen;
            public Ground Stands;
            public bool Fixed;
            public Vector3 Room;
        }

        private readonly List<Item> pool = new List<Item>();
        private int used;
        private int next;

        /// <summary>How many there are for this race, and how many of those found ground. For the checks.</summary>
        public int Placed => used;

        public int Standing
        {
            get
            {
                int n = 0;
                for (int i = 0; i < used; i++)
                {
                    n += pool[i].Stands == Ground.Good ? 1 : 0;
                }

                return n;
            }
        }

        public void SetParts(Material newPaint, Mesh newArch, Mesh left, Mesh right, Mesh[] newCrowds)
        {
            paint = newPaint;
            arch = newArch;
            arrowLeft = left;
            arrowRight = right;
            crowds = newCrowds;
        }

        public void Clear()
        {
            for (int i = 0; i < used; i++)
            {
                pool[i].Body.gameObject.SetActive(false);
            }

            used = 0;
        }

        /// <param name="audience">Nought to one: how many of the places where people could stand are taken.</param>
        public void Dress(RaceRoute route, float audience)
        {
            Clear();
            if (arch == null || crowds.Length == 0)
            {
                return;
            }

            PutArch(route, route.StartAt);
            if (!route.Loop)
            {
                PutArch(route, route.FinishAt);
            }

            int crowd = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    PutCrowd(route, route.StartAt - 6f + i * 10.5f, side, ref crowd);
                    if (!route.Loop && audience > 0.3f)
                    {
                        PutCrowd(route, route.FinishAt - 16f + i * 10.5f, side, ref crowd);
                    }
                }
            }

            Bends(route, audience, ref crowd);
        }

        private void PutArch(RaceRoute route, float at)
        {
            Item item = Take(arch, true, Vector3.zero);
            Vector3 forward = route.ForwardAt(at);
            item.Body.SetPositionAndRotation(route.CentreAt(at), Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.z)));
            float wide = (route.HalfAt(at) + 0.9f) / ArchHalf;
            item.Body.localScale = new Vector3(wide, 1f, 1f);
        }

        private void PutCrowd(RaceRoute route, float at, float side, ref int crowd)
        {
            Vector3 forward = route.ForwardAt(at);
            float across = side * (route.HalfAt(at) + 4.4f);
            Item item = Take(crowds[crowd++ % crowds.Length], false, new Vector3(CrowdHalf - 0.4f, 0.7f, 1.0f));
            Vector3 inward = RaceRoute.RightOf(forward) * -side;
            item.Body.SetPositionAndRotation(route.PointAt(at, across), Quaternion.LookRotation(inward));
            item.Body.localScale = Vector3.one;
        }

        private void Bends(RaceRoute route, float audience, ref int crowd)
        {
            float lastArrow = -100f;
            float lastCrowd = -400f;
            int corners = 0;
            int most = Mathf.RoundToInt(Mathf.Lerp(2f, 10f, audience));
            float from = route.Loop ? 0f : route.StartAt;
            float to = route.Loop ? route.Length : route.FinishAt;
            float every = Mathf.Max(11f, (to - from) / 700f);
            int arrows = 0;
            for (float d = from; d < to; d += route.Step)
            {
                float bend = CentreBend(route, d);
                if (Mathf.Abs(bend) < SharpBend || Mathf.Abs(route.Delta(route.StartAt, d)) < 30f)
                {
                    continue;
                }

                float outside = -Mathf.Sign(bend);
                if (d - lastArrow >= every && arrows < 90)
                {
                    lastArrow = d;
                    arrows++;
                    Vector3 forward = route.ForwardAt(d);
                    Item item = Take(bend > 0f ? arrowRight : arrowLeft, false, new Vector3(0.5f, 0.3f, 0.2f));
                    // Turned a little towards whoever is coming.
                    Vector3 face = -forward - RaceRoute.RightOf(forward) * outside * 0.55f;
                    item.Body.SetPositionAndRotation(
                        route.PointAt(d, outside * (route.HalfAt(d) + 1.35f)), Quaternion.LookRotation(face));
                    item.Body.localScale = Vector3.one;
                }

                if (d - lastCrowd > 320f && corners < most && Mathf.Abs(CentreBend(route, d + 18f)) > SharpBend)
                {
                    lastCrowd = d;
                    corners++;
                    // Inside the bend. Nobody stands where a car would go.
                    PutCrowd(route, d + 12f, -outside, ref crowd);
                }
            }
        }

        private static float CentreBend(RaceRoute route, float d)
        {
            Vector3 a = route.ForwardAt(d - 7f), b = route.ForwardAt(d + 7f);
            float cross = a.z * b.x - a.x * b.z;
            return Mathf.Atan2(cross, a.x * b.x + a.z * b.z) / 14f;
        }

        private Item Take(Mesh mesh, bool standing, Vector3 room)
        {
            if (used == pool.Count)
            {
                var made = new GameObject("Dressing" + used);
                made.transform.SetParent(transform, false);
                made.AddComponent<MeshFilter>();
                MeshRenderer seen = made.AddComponent<MeshRenderer>();
                seen.sharedMaterial = paint;
                pool.Add(new Item { Body = made.transform, Seen = seen });
            }

            Item item = pool[used++];
            item.Body.GetComponent<MeshFilter>().sharedMesh = mesh;
            item.Stands = standing ? Ground.Good : Ground.Unknown;
            item.Fixed = standing;
            item.Room = room;
            item.Body.gameObject.SetActive(false);
            return item;
        }

        /// <summary>A few of them each step. Everything for the still picture, where nobody waits.</summary>
        public void Look(Vector3 eye, bool all = false)
        {
            int count = all ? used : Mathf.Min(used, 6);
            for (int i = 0; i < count; i++)
            {
                next = (next + 1) % used;
                Item item = pool[next];
                bool near = (item.Body.position - eye).sqrMagnitude < SeenFrom * SeenFrom;
                if (near && item.Stands == Ground.Unknown)
                {
                    Settle(item);
                }

                bool show = near && item.Stands == Ground.Good;
                if (item.Body.gameObject.activeSelf != show)
                {
                    item.Body.gameObject.SetActive(show);
                }
            }
        }

        private static void Settle(Item item)
        {
            Vector3 at = item.Body.position;
            if (!Physics.Raycast(at + Vector3.up * 2.4f, Vector3.down, out RaycastHit hit, 5.2f, ~0,
                    QueryTriggerInteraction.Ignore))
            {
                // Not loaded yet, or a drop. It is asked again until the player is close enough to be sure.
                return;
            }

            bool level = hit.normal.y > 0.90f && Mathf.Abs(hit.point.y - at.y) < 1.5f;
            Vector3 middle = hit.point + Vector3.up * (item.Room.y + 0.75f);
            bool free = !Physics.CheckBox(middle, item.Room, item.Body.rotation, ~0, QueryTriggerInteraction.Ignore);
            item.Stands = level && free ? Ground.Good : Ground.None;
            item.Body.position = hit.point;
        }
    }
}
