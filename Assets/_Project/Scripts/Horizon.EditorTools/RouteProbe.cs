using System.Text;
using Horizon.World;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>Prints where every road of the built world begins, ends and passes, for writing a course down.</summary>
    public static class RouteProbe
    {
        /// <summary>Line height, road height under it and curvature every five metres: -route name -from m -to m.</summary>
        public static void Profile()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/World_MountainPass.unity", OpenSceneMode.Single);
            var world = Object.FindFirstObjectByType<Horizon.Racing.RaceWorld>(FindObjectsInactive.Include);
            foreach (string part in Argument("-stretch").Split(','))
            {
                string[] bits = part.Split(':');
                Horizon.Racing.RaceRoute route = world.Routes.Find(bits[0]);
                var text = new StringBuilder($"[Profile] {part}\n");
                for (float d = float.Parse(bits[1]); d < float.Parse(bits[2]); d += 5f)
                {
                    Vector3 at = route.PointAt(d, route.LineAt(d));
                    bool there = Physics.Raycast(at + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 12f);
                    text.Append($"{d:0} line {at.y:0.00} road {(there ? hit.point.y : -999f):0.00} {(there ? hit.collider.name : "nothing")} "
                                + $"bend {route.BendAt(d) * 1000f:0.0} ({at.x:0}, {at.z:0})\n");
                }

                Debug.Log(text);
            }
        }

        private static string Argument(string name)
        {
            string[] all = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(all, name);
            return at >= 0 ? all[at + 1] : string.Empty;
        }

        public static void Print()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/World_MountainPass.unity", OpenSceneMode.Single);
            var text = new StringBuilder("[Horizon] Roads\n");
            foreach (RoadPath path in Object.FindObjectsByType<RoadPath>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (path.Length < 400f)
                {
                    continue;
                }

                text.Append(path.name).Append(" length ").Append(path.Length.ToString("0")).Append(path.IsLoop ? " loop:" : ":");
                for (float d = 0f; ; d += 500f)
                {
                    float at = Mathf.Min(d, path.Length);
                    Vector3 p = path.GetPositionAtDistance(at);
                    float heading = Quaternion.LookRotation(path.GetDirectionAtDistance(at)).eulerAngles.y;
                    text.Append($" {at:0}({p.x:0},{p.y:0},{p.z:0};{heading:0})");
                    if (at >= path.Length)
                    {
                        break;
                    }
                }

                text.Append('\n');
            }

            Debug.Log(text);
        }
    }
}
