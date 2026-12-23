using System.Collections.Generic;
using Horizon.World;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The journal: what there is in every region, what has been found of it, and what comes next.
    ///
    /// <para>It counts the stops of the baked map and nothing of its own, so a viewpoint added to a road is in
    /// it at the next build. What has not been found keeps its row and says so: a list that grows as you
    /// collect cannot show you what is left.</para>
    /// </summary>
    public sealed class JourneyScreen : MonoBehaviour
    {
        [SerializeField] private WorldMap map;
        [SerializeField] private MenuTabs tabs;
        [SerializeField] private Text heading;
        [SerializeField] private RectTransform bar;
        [SerializeField] private Text nextGift;

        [Header("Regions")]
        [SerializeField] private Image[] regionRows = new Image[0];
        [SerializeField] private Text[] regionNames = new Text[0];
        [SerializeField] private Text[] regionCounts = new Text[0];
        [SerializeField] private Text cardTitle;
        [SerializeField] private RawImage cardPicture;
        [SerializeField] private Text cardEmpty;
        [SerializeField] private Text cardMotif;
        [SerializeField] private Image[] stopMarks = new Image[0];
        [SerializeField] private Text[] stopNames = new Text[0];
        [SerializeField] private Sprite viewMark;
        [SerializeField] private Sprite findMark;

        [Header("Drives")]
        [SerializeField] private Text[] driveNames = new Text[0];
        [SerializeField] private Text[] driveWays = new Text[0];
        [SerializeField] private Image[] driveMarks = new Image[0];

        [Header("Tasks")]
        [SerializeField] private Text[] taskNames = new Text[0];
        [SerializeField] private Text[] taskWays = new Text[0];
        [SerializeField] private Image[] taskMarks = new Image[0];

        [Header("Photographs")]
        [SerializeField] private RawImage[] pictures = new RawImage[0];
        [SerializeField] private Text[] pictureNames = new Text[0];

        [Header("Records")]
        [SerializeField] private Text[] recordNames = new Text[0];
        [SerializeField] private Text[] recordValues = new Text[0];

        [SerializeField] private Color chosenTint = Color.white;
        [SerializeField] private Color otherTint = Color.white;

        private static readonly Color Waiting = new Color(1f, 0.88f, 0.74f, 0.22f);

        private readonly List<Texture2D> loaded = new List<Texture2D>();
        private Texture2D[] thumbs = new Texture2D[0];
        private int region;

        private void OnEnable()
        {
            Open();
        }

        private void OnDisable()
        {
            for (int i = 0; i < loaded.Count; i++)
            {
                Destroy(loaded[i]);
            }

            loaded.Clear();
            thumbs = new Texture2D[0];
        }

        /// <summary>Fills every tab. Public for the preview, where nothing is ever enabled.</summary>
        public void Open()
        {
            if (map == null)
            {
                return;
            }

            if (thumbs.Length != map.MotifCount)
            {
                thumbs = new Texture2D[map.MotifCount];
                for (int i = 0; i < thumbs.Length; i++)
                {
                    if (PlayerChoices.HasVisited(PhotoAlbum.KeyOf(map.RegionNameOf(i))))
                    {
                        thumbs[i] = PhotoAlbum.LoadThumb(i);
                    }

                    if (thumbs[i] != null)
                    {
                        loaded.Add(thumbs[i]);
                    }
                }
            }

            FillHead();
            FillRegions();
            FillDrives();
            FillTasks();
            FillPictures();
            FillRecords();
        }

        public void OpenRegions()
        {
            tabs.Show(0);
        }

        public void OpenDrives()
        {
            tabs.Show(1);
        }

        public void SelectRegion(int index)
        {
            region = Mathf.Clamp(index, 0, map.RegionCount - 1);
            FillRegions();
        }

        private void FillHead()
        {
            int done = PlayerChoices.VisitedCount;
            heading.text = string.Format(UiText.Of("{0} of {1} discoveries"), done, Rewards.TotalOf(map));

            int before = 0;
            for (int i = 0; i < Rewards.All.Length && Rewards.All[i].At <= done; i++)
            {
                before = Rewards.All[i].At;
            }

            bool more = Rewards.TryNext(out Rewards.Gift gift);
            nextGift.text = more
                ? string.Format(UiText.Of("{0} more until the next gift: {1}"), gift.At - done, UiText.Of(gift.Name))
                : UiText.Of("Every gift is in your garage.");
            bar.anchorMax = new Vector2(
                more ? Mathf.Lerp(0.02f, 1f, Mathf.InverseLerp(before, gift.At, done)) : 1f, 1f);
        }

        private void FillRegions()
        {
            for (int i = 0; i < regionRows.Length; i++)
            {
                int all = 1;
                int done = PlayerChoices.HasVisited(PhotoAlbum.KeyOf(map.RegionNameOf(i))) ? 1 : 0;
                for (int stop = 0; stop < map.StopCount; stop++)
                {
                    if (map.StopRegionOf(stop) == i)
                    {
                        all++;
                        done += PlayerChoices.HasVisited(map.StopKeyOf(stop)) ? 1 : 0;
                    }
                }

                regionNames[i].text = UiText.Of(map.RegionNameOf(i));
                regionCounts[i].text = $"{done}/{all}";
                regionCounts[i].color = i != region && done == all ? Destination.Tint : Color.white;
                regionRows[i].color = i == region ? chosenTint : otherTint;
            }

            cardTitle.text = UiText.Of(map.RegionNameOf(region));
            ShowPicture(cardPicture, region);
            cardEmpty.enabled = !cardPicture.enabled;
            cardMotif.text = string.Format(UiText.Of("Photo motif: {0}"), UiText.Of(map.MotifNameOf(region)));

            int row = 0;
            for (int stop = 0; stop < map.StopCount && row < stopNames.Length; stop++)
            {
                if (map.StopRegionOf(stop) != region)
                {
                    continue;
                }

                bool view = map.StopKindOf(stop) == MapStopKind.View;
                bool been = PlayerChoices.HasVisited(map.StopKeyOf(stop));

                // A view is on the map already, so its name gives nothing away. A find is to be found.
                stopNames[row].text = view ? map.StopNameOf(stop)
                    : been ? UiText.Of(map.StopNameOf(stop)) : UiText.Of("Something beside the road");
                stopNames[row].color = new Color(1f, 1f, 1f, been ? 0.95f : 0.5f);
                stopMarks[row].sprite = view ? viewMark : findMark;
                stopMarks[row].transform.localRotation = Quaternion.Euler(0f, 0f, view ? 90f : 0f);
                stopMarks[row].color = been ? Destination.Tint : Waiting;
                stopMarks[row].enabled = true;
                row++;
            }

            for (; row < stopNames.Length; row++)
            {
                stopNames[row].text = string.Empty;
                stopMarks[row].enabled = false;
            }
        }

        private void FillDrives()
        {
            for (int i = 0; i < driveNames.Length && i < ScenicDrives.All.Length; i++)
            {
                ScenicDrives.Drive drive = ScenicDrives.All[i];
                driveNames[i].text = UiText.Of(drive.Name);
                int minutes = Mathf.RoundToInt(drive.Hours * 60f);
                driveWays[i].text = $"{drive.From} – {drive.Stops[drive.Stops.Length - 1]}\n"
                                    + $"{minutes / 60:00}:{minutes % 60:00}  ·  "
                                    + UiText.Of(PlayerChoices.WeatherNames[(int)drive.Weather]);
                driveMarks[i].color = PlayerChoices.HasVisited(drive.Key) ? Destination.Tint : Waiting;
            }
        }

        private static readonly string[] KindNames = { "Delivery", "Clean drive", "Photo job", "Magazine cover" };

        private void FillTasks()
        {
            for (int i = 0; i < taskNames.Length && i < DriveTasks.All.Length; i++)
            {
                DriveTasks.Entry task = DriveTasks.All[i];
                taskNames[i].text = UiText.Of(task.Name);
                taskWays[i].text = UiText.Of(KindNames[(int)task.Kind]) + "\n"
                    + (task.IsPicture ? task.From + (task.Style > 0 ? $"  ·  {UiText.Of("Style")} {task.Style}" : string.Empty) : $"{task.From} – {task.Stops[task.Stops.Length - 1]}");
                taskMarks[i].color = PlayerChoices.HasVisited(task.Key) ? Destination.Tint : Waiting;
            }
        }

        private void FillPictures()
        {
            for (int i = 0; i < pictures.Length; i++)
            {
                ShowPicture(pictures[i], i);
                bool taken = PlayerChoices.HasVisited(PhotoAlbum.KeyOf(map.RegionNameOf(i)));
                pictureNames[i].text = UiText.Of(taken ? map.MotifNameOf(i) : map.RegionNameOf(i));
                pictureNames[i].color = new Color(1f, 1f, 1f, taken ? 0.95f : 0.5f);
            }
        }

        private void ShowPicture(RawImage image, int index)
        {
            Texture2D picture = index < thumbs.Length ? thumbs[index] : null;
            image.texture = picture;
            image.enabled = picture != null;
        }

        private void FillRecords()
        {
            int row = 0;

            void Add(string name, string value)
            {
                if (row < recordNames.Length)
                {
                    recordNames[row].text = name;
                    recordValues[row].text = value;
                    row++;
                }
            }

            Add(UiText.Of("Driven"), $"{PlayerChoices.Distance / 1000f:0.0} km");
            Add(UiText.Of("Pictures taken"), PlayerChoices.PhotoCount.ToString());

            int views = 0, allViews = 0, finds = 0, allFinds = 0, drives = 0;
            for (int i = 0; i < map.StopCount; i++)
            {
                bool been = PlayerChoices.HasVisited(map.StopKeyOf(i));
                if (map.StopKindOf(i) == MapStopKind.View)
                {
                    allViews++;
                    views += been ? 1 : 0;
                }
                else
                {
                    allFinds++;
                    finds += been ? 1 : 0;
                }
            }

            for (int i = 0; i < ScenicDrives.All.Length; i++)
            {
                drives += PlayerChoices.HasVisited(ScenicDrives.All[i].Key) ? 1 : 0;
            }

            Add(UiText.Of("Viewpoints"), $"{views}/{allViews}");
            Add(UiText.Of("Things beside the road"), $"{finds}/{allFinds}");
            Add(UiText.Of("Scenic drives"), $"{drives}/{ScenicDrives.All.Length}");

            int tasks = 0;
            for (int i = 0; i < DriveTasks.All.Length; i++)
            {
                tasks += PlayerChoices.HasVisited(DriveTasks.All[i].Key) ? 1 : 0;
            }

            Add(UiText.Of("Tasks"), $"{tasks}/{DriveTasks.All.Length}");

            // The circuits are asked rather than listed, so a third one is on this page by being built.
            foreach (LapTiming circuit in FindObjectsByType<LapTiming>(FindObjectsSortMode.None))
            {
                float best = PlayerChoices.BestLap(circuit.CircuitName);
                Add(string.Format(UiText.Of("Best lap, {0}"), circuit.CircuitName), best > 0f ? Clock(best) : "—");
            }

            for (; row < recordNames.Length; row++)
            {
                recordNames[row].text = string.Empty;
                recordValues[row].text = string.Empty;
            }
        }

        /// <summary>Minutes, seconds and hundredths.</summary>
        public static string Clock(float seconds)
        {
            int hundredths = Mathf.FloorToInt(seconds * 100f);
            return $"{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}";
        }
    }
}
