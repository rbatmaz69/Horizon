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

        private const string CostKey = "Horizon.RaceCost.Pending";

        [MenuItem("Tools/Horizon/Measure a Race's Frames")]
        public static void MeasureCost()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            SessionState.SetBool(CostKey, true);
            EditorApplication.EnterPlaymode();
        }

        private const string RoomKey = "Horizon.RoomRun.Pending";

        [MenuItem("Tools/Horizon/Drive a Shared Race")]
        public static void DriveRoom()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            SessionState.SetBool(RoomKey, true);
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

            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(CostKey, false))
            {
                SessionState.SetBool(CostKey, false);
                new GameObject("RaceCost").AddComponent<RaceCostRunner>();
            }

            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(RoomKey, false))
            {
                SessionState.SetBool(RoomKey, false);
                new GameObject("RoomRun").AddComponent<RoomRunRunner>();
            }

            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(FreeKey, false))
            {
                SessionState.SetBool(FreeKey, false);
                new GameObject("FreeRun").AddComponent<FreeRunRunner>();
            }
        };
    }
}
