using System.Text;
using Horizon.World;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>Prints where every road of the built world begins, ends and passes, for writing a course down.</summary>
    public static class RouteProbe
    {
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
