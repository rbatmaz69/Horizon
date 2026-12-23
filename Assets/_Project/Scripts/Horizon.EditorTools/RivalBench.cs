using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>Starts <see cref="RivalBenchRunner"/> in the built world.</summary>
    public static class RivalBench
    {
        private const string PendingKey = "Horizon.RivalBench.Pending";

        [MenuItem("Tools/Horizon/Measure Rivals")]
        public static void Measure()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/World_MountainPass.unity", OpenSceneMode.Single);
            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
            {
                SessionState.SetBool(PendingKey, false);
                new GameObject("RivalBench").AddComponent<RivalBenchRunner>();
            }
        };
    }
}
