using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Runs the task that was picked in the journal: sets it off through <see cref="ScenicDriveDirector"/>, watches
    /// how the car is driven on the way, and says at the end how it went.
    /// </summary>
    public sealed class TaskDirector : MonoBehaviour
    {
        /// <summary>A kerb brushed in passing is not a knock.</summary>
        private const float KnockSeverity = 0.08f;

        /// <summary>Seconds on loose ground before it counts. A wheel over the edge at a hairpin does not.</summary>
        private const float VergeSeconds = 0.8f;

        [SerializeField] private ScenicDriveDirector route;

        private VehicleController vehicle;
        private int running = -1;
        private int knocks;
        private float shaken;
        private float lastKnock;
        private float onVerge;
        private bool vergeTold;

        public void SetParts(ScenicDriveDirector way)
        {
            route = way;
        }

        public void Begin(int index)
        {
            if (index < 0 || index >= DriveTasks.All.Length)
            {
                return;
            }

            DriveTasks.Entry task = DriveTasks.All[index];
            float? hours = task.Hours >= 0f ? task.Hours : (float?)null;
            bool off = task.IsPicture
                ? route.GoToMotif(task.From, hours, task.Weather, task.Stops[0], task.Name)
                : route.Follow(task.From, hours, task.Weather, task.Stops, Arrived);
            if (!off)
            {
                return;
            }

            Notices.Post(string.Format(UiText.Of(
                task.Kind == TaskKind.Delivery ? "On board: {0}. Drive gently."
                : task.Kind == TaskKind.Clean ? "{0}: touch nothing and keep off the verge."
                : "Take the picture: {0}"), UiText.Of(task.Name)));

            running = task.IsPicture ? -1 : index;
            knocks = 0;
            shaken = 0f;
            onVerge = 0f;
            vergeTold = false;
            lastKnock = Time.time;
            Listen();
        }

        /// <summary>A picture with this region's motif in it has been taken. True if a task was waiting for it.</summary>
        public static bool Photographed(string region, float hour, WeatherPreset weather)
        {
            bool any = false, told = false;
            for (int i = 0; i < DriveTasks.All.Length; i++)
            {
                DriveTasks.Entry task = DriveTasks.All[i];
                if (task.IsPicture && task.Stops[0] == region && task.Suits(hour, weather))
                {
                    int style = CareerBook.State.Current != null ? CareerBook.State.Current.Style : 0;
                    if (style < task.Style)
                    {
                        if (!PlayerChoices.HasVisited(task.Key) && !told)
                        {
                            // One magazine is enough to hear from.
                            told = true;
                            Notices.Post(string.Format(UiText.Of("{0}: they want a car with style {1}. Yours has {2}."),
                                UiText.Of(task.Name), task.Style, style));
                        }

                        continue;
                    }

                    any |= Rewards.Found(task.Key, "Task done: {0}", task.Name);
                }
            }

            return any;
        }

        private void OnDestroy()
        {
            if (vehicle != null)
            {
                vehicle.Impacted -= OnImpacted;
            }
        }

        private void Listen()
        {
            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
                if (vehicle != null)
                {
                    vehicle.Impacted += OnImpacted;
                }
            }
        }

        private void OnImpacted(float severity, Vector3 point)
        {
            // One crash arrives as several contacts.
            if (running < 0 || severity < KnockSeverity || Time.time < lastKnock + 1f)
            {
                return;
            }

            lastKnock = Time.time;
            shaken += severity;
            knocks++;
            if (knocks == 1)
            {
                Notices.Post(UiText.Of(DriveTasks.All[running].Kind == TaskKind.Delivery
                    ? "That shook the load."
                    : "That was a touch. Drive on, or begin again from the journal."));
            }
        }

        private void Update()
        {
            if (running < 0)
            {
                return;
            }

            if (!route.Following)
            {
                running = -1;
                return;
            }

            if (DriveTasks.All[running].Kind != TaskKind.Clean || vehicle == null)
            {
                return;
            }

            bool loose = vehicle.SurfaceRoughness > 0.35f;
            onVerge = loose ? onVerge + Time.deltaTime : 0f;
            if (onVerge > VergeSeconds && !vergeTold)
            {
                vergeTold = true;
                Notices.Post(UiText.Of("That was the verge. Drive on, or begin again from the journal."));
            }
        }

        private void Arrived()
        {
            if (running < 0)
            {
                return;
            }

            DriveTasks.Entry task = DriveTasks.All[running];
            running = -1;
            string name = UiText.Of(task.Name);

            if (task.Kind == TaskKind.Clean && (knocks > 0 || vergeTold))
            {
                Notices.Post(string.Format(UiText.Of("{0}: there, but not clean. It waits in the journal."), name));
                return;
            }

            if (task.Kind == TaskKind.Delivery)
            {
                string how = knocks == 0 ? "{0}: delivered without a scratch."
                    : shaken < 0.6f ? "{0}: delivered, a little shaken." : "{0}: delivered. Better not open it.";
                Notices.Post(string.Format(UiText.Of(how), name));
                Rewards.Found(task.Key, null, task.Name);
                return;
            }

            if (!Rewards.Found(task.Key, "Task done: {0}", task.Name))
            {
                Notices.Post(string.Format(UiText.Of("Task done: {0}"), name));
            }
        }
    }
}
