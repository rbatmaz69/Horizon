using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Starts <see cref="FlickerBenchRunner"/> in the running game and puts the editor back afterwards. Needs a
    /// Game view, like <see cref="FrameCostBench"/>.
    /// </summary>
    public static class FlickerBench
    {
        private const string PendingKey = "Horizon.FlickerBench.Pending";

        [MenuItem("Tools/Horizon/Measure Flicker", priority = 47)]
        public static void Measure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
            {
                Debug.LogWarning("[Horizon] The flicker bench starts from an editor that is not playing.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(PrototypeSetup.BootstrapScenePath, OpenSceneMode.Single);
            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.playModeStateChanged += change =>
            {
                if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false))
                {
                    return;
                }

                SessionState.SetBool(PendingKey, false);

                // Or the run stands still the moment another window is in front.
                Application.runInBackground = true;
                new GameObject("FlickerBench").AddComponent<FlickerBenchRunner>().MobileQualityLevel =
                    FrameCostBench.FindMobileQualityLevel();
            };
        }
    }
}
