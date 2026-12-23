using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>Starts <see cref="CareerRunRunner"/>: the whole game from its own first scene, with a borrowed career.</summary>
    public static class CareerRun
    {
        private const string PendingKey = "Horizon.CareerRun.Pending";
        private const string FreeKey = "Horizon.FreeRun.Pending";

        [MenuItem("Tools/Horizon/Drive the Career Flow")]
        public static void Drive()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Tools/Horizon/Drive the Open World")]
        public static void DriveFree()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            SessionState.SetBool(FreeKey, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
            {
                SessionState.SetBool(PendingKey, false);
                new GameObject("CareerRun").AddComponent<CareerRunRunner>();
            }

            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(FreeKey, false))
            {
                SessionState.SetBool(FreeKey, false);
                new GameObject("FreeRun").AddComponent<FreeRunRunner>();
            }
        };
    }
}
