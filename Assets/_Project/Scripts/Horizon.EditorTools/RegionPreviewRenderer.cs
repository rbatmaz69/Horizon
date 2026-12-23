using System.Collections.Generic;
using System.IO;
using Horizon.Atmosphere;
using Horizon.Game;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// One picture of each kind of thing a region is known by, from the driver's eye on the road it stands
    /// beside, and the mist, the snow and the rainbow that no other picture has in it.
    ///
    /// <para>The eye was left there by the build that placed the thing, so a picture always has its subject.</para>
    /// </summary>
    public static class RegionPreviewRenderer
    {
        [MenuItem("Tools/Horizon/Render Region Preview", priority = 45)]
        public static void Render()
        {
            UnityEngine.SceneManagement.Scene scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/_Project/Scenes/World_MountainPass.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Additive);
            GameObject root = GameObject.Find(PrototypeSetup.RegionPropsRoot);
            var clock = Object.FindFirstObjectByType<TimeOfDayController>();
            var weather = Object.FindFirstObjectByType<WeatherDirector>();
            if (root == null || clock == null || weather == null)
            {
                Debug.LogError("[Horizon] No region props or no atmosphere in the world scene. Rebuild it first.");
                return;
            }

            float hour = clock.TimeOfDayHours;
            float overcast = clock.Overcast;
            string folder = Directory.GetParent(Application.dataPath).FullName;
            var cameraObject = new GameObject("RegionPreviewCamera");
            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.fieldOfView = 60f;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = BackdropBuilder.MinimumFarPlane;
                camera.enabled = false;

                var seen = new HashSet<string>();
                Transform banks = null;
                Transform farm = null;
                foreach (Transform child in root.transform)
                {
                    Transform eye = child.Find(PrototypeSetup.PropEyeName);
                    string kind = child.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').Replace("Region", string.Empty);
                    if (eye == null)
                    {
                        continue;
                    }

                    banks = kind == "SnowBanks" && eye.position.y > 700f && banks == null ? child : banks;
                    farm = farm == null && kind == "Farm" ? child : farm;

                    // The second of a kind says whether the first was luck.
                    bool first = seen.Add(kind);
                    if (!first && !seen.Add(kind + "B"))
                    {
                        continue;
                    }

                    Shoot(camera, clock, eye, 14f, 0f, $"{folder}/RegionPreview_{kind}{(first ? "" : "_2")}.png");
                }

                if (farm != null)
                {
                    Shoot(camera, clock, farm.Find(PrototypeSetup.PropEyeName), 6.6f, 0f, folder + "/RegionPreview_Mist.png");
                }

                foreach (string evening in new[] { "Farm0", "WhiteFarm0", "MountainHut0", "CoastNeedles0" })
                {
                    Transform at = root.transform.Find("Region" + evening);
                    if (at != null)
                    {
                        Shoot(camera, clock, at.Find(PrototypeSetup.PropEyeName), 18.1f, 0f, $"{folder}/RegionPreview_Evening_{evening}.png");
                        Shoot(camera, clock, at.Find(PrototypeSetup.PropEyeName), 22.5f, 0f, $"{folder}/RegionPreview_Night_{evening}.png");
                    }
                }

                if (banks != null)
                {
                    Snow(camera, clock, weather, banks.Find(PrototypeSetup.PropEyeName), folder + "/RegionPreview_Snowfall.png");
                }

                Rainbow(camera, clock, farm, folder + "/RegionPreview_Rainbow.png");
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
                Shader.SetGlobalFloat("_HorizonRainbow", 0f);
                clock.TimeOfDayHours = hour;
                clock.Overcast = overcast;
                clock.Mood = Color.white;
                clock.Apply();
            }

            Debug.Log("[Horizon] Region previews written to " + folder);
        }

        /// <summary>The boards at the forks and the ramps, each from where its own builder left an eye.</summary>
        [MenuItem("Tools/Horizon/Render Directions Preview", priority = 45)]
        public static void RenderDirections()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/_Project/Scenes/World_MountainPass.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            var clock = Object.FindFirstObjectByType<TimeOfDayController>();
            string folder = Directory.GetParent(Application.dataPath).FullName;
            Camera camera = new GameObject("DirectionsCamera").AddComponent<Camera>();
            camera.fieldOfView = 60f;
            camera.farClipPlane = BackdropBuilder.MinimumFarPlane;
            camera.enabled = false;
            foreach (Transform eye in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                string name = eye.name == PrototypeSetup.PropEyeName ? eye.parent.name : string.Empty;
                if (name.StartsWith("Direction") || name.StartsWith("Jump") || name.StartsWith("SlipRoad"))
                {
                    Shoot(camera, clock, eye, 14f, 0f, $"{folder}/DirectionPreview_{name}.png");
                }
                else if (name.StartsWith("Spot_") || name.StartsWith("Meeting"))
                {
                    Shoot(camera, clock, eye, 14f, 0f, $"{folder}/OpenPreview_{name}.png");
                    if (name.StartsWith("Meeting"))
                    {
                        Shoot(camera, clock, eye, 22.5f, 0f, $"{folder}/OpenPreview_{name}_Night.png");
                    }
                }
            }

            Object.DestroyImmediate(camera.gameObject);
        }

        private static void Shoot(Camera camera, TimeOfDayController clock, Transform eye, float hour, float overcast, string file)
        {
            camera.transform.SetPositionAndRotation(eye.position, eye.rotation);
            clock.TimeOfDayHours = hour;
            clock.Overcast = overcast;
            clock.Apply();
            foreach (TownLights lights in Object.FindObjectsByType<TownLights>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                lights.Refresh();
            }

            PreviewCapture.Shoot(camera, 1280, 720, file);
        }

        private static void Snow(Camera camera, TimeOfDayController clock, WeatherDirector weather, Transform eye, string file)
        {
            GameObject source = GameObject.Find("Snow");
            if (source == null)
            {
                Debug.LogError("[Horizon] No snow under the camera.");
                return;
            }

            GameObject copy = Object.Instantiate(source, camera.transform, false);
            camera.transform.SetPositionAndRotation(eye.position, eye.rotation);
            var particles = copy.GetComponent<ParticleSystem>();
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = weather.MaxFlakesPerSecond * weather.SnowShare(eye.position.y)
                                    * PlayerChoices.SnowFor(WeatherPreset.Overcast);
            particles.Simulate(6f, true, true);
            Shoot(camera, clock, eye, 14f, PlayerChoices.OvercastFor(WeatherPreset.Overcast), file);
            Object.DestroyImmediate(copy);
        }

        private static void Rainbow(Camera camera, TimeOfDayController clock, Transform at, string file)
        {
            Transform eye = at != null ? at.Find(PrototypeSetup.PropEyeName) : null;
            if (eye == null)
            {
                return;
            }

            clock.TimeOfDayHours = 16.8f;
            clock.Overcast = 0.1f;
            clock.Apply();

            // With the sun behind, which is the only place there ever is one.
            Vector3 away = Vector3.ProjectOnPlane(RenderSettings.sun.transform.forward, Vector3.up).normalized;
            var from = new GameObject("RainbowEye");
            from.transform.SetPositionAndRotation(eye.position + Vector3.up * 2f, Quaternion.LookRotation(away + Vector3.up * 0.3f));
            Shader.SetGlobalFloat("_HorizonRainbow", 1f);
            Shoot(camera, clock, from.transform, 16.8f, 0.1f, file);
            Shader.SetGlobalFloat("_HorizonRainbow", 0f);
            Object.DestroyImmediate(from);
        }
    }
}
