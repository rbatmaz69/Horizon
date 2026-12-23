using System.Collections.Generic;
using Horizon.Core;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// What the weather is doing.
    ///
    /// <para><b>The first three are the whole of the sky and nothing else.</b> They set
    /// <c>TimeOfDayController.Overcast</c>, which dims the sun by up to three quarters and thickens the
    /// fog by up to 2.6×. Those three names describe exactly that and promise nothing more.</para>
    ///
    /// <para><b><see cref="Rain"/> was added last and it is a system rather than a word.</b> This
    /// enum's remarks used to say there was no rain here — no particles, no wet road, no audio, nothing
    /// the car knew about — and that a button claiming otherwise would be the menu lying about the
    /// world. So the button arrived with the four things that make it true: water falling past the
    /// camera, a noise on the roof that stops under a bridge, a darker sky, and tyres that let go
    /// earlier. <c>WeatherDirector</c> owns all four.</para>
    ///
    /// <para><b>Appended, never inserted.</b> The value is written to PlayerPrefs as a bare integer, so
    /// a preset added in the middle would silently change what every returning player had chosen. The
    /// clamp in <see cref="Load"/> has to move with it — that is the one line to check when the next
    /// one arrives.</para>
    /// </summary>
    public enum WeatherPreset
    {
        Clear = 0,
        Hazy = 1,
        Overcast = 2,
        Rain = 3,
    }

    /// <summary>How much world to draw. See <see cref="QualityDirector"/> for what each one moves.</summary>
    public enum QualityPreset
    {
        Low = 0,
        Balanced = 1,
        High = 2,
    }

    /// <summary>
    /// What the player chose on the start screen, and the only thing that remembers it between runs.
    ///
    /// <para><b>Static, in the shape of <c>Horizon.Input.TouchControlState</c>.</b> A MonoBehaviour would
    /// mean the start screen, the pause menu and <c>GameBootstrap</c> each doing a
    /// <c>FindFirstObjectByType</c> for it, and one of them getting there before it existed. There is
    /// exactly one player and exactly one set of choices, so a static bag is what this is.</para>
    ///
    /// <para><b>What it deliberately does not own: the controls.</b> Steering method, pedal method and
    /// <c>Horizon.SteerSensitivity</c> stay with <c>DriveInputRouter</c> and <c>TouchControlState</c>.
    /// The router reads its own preferences in its own <c>Awake</c>, before anything in
    /// <c>Horizon.Game</c> is alive, and <c>Horizon.Input</c> may not reference this assembly. The
    /// controls page just calls the methods <c>PauseMenu</c> already has.</para>
    ///
    /// <para><b>Everything is clamped on read, never on write.</b> These indices come off disk and the
    /// things they index are rebuilt from code — remove a body from <c>CarMeshBuilder.PlayerProfiles</c>
    /// and a saved 4 is suddenly out of range. Clamping at the point of use means that costs a returning
    /// player the wrong car for one launch instead of an exception on the first frame, which is the sort
    /// of bug only the people who have played longest ever see.</para>
    /// </summary>
    public static class PlayerChoices
    {
        private const string CarKey = "Horizon.Car";
        private const string PaintKey = "Horizon.Paint";
        private const string SpawnKey = "Horizon.Spawn";
        private const string HoursKey = "Horizon.TimeOfDay";
        private const string WeatherKey = "Horizon.Weather";
        private const string WeatherChangesKey = "Horizon.WeatherChanges";
        private const string QualityKey = "Horizon.Quality";
        private const string NameKey = "Horizon.Name";

        /// <summary>
        /// The three volumes and the haptics switch.
        ///
        /// <para>Floats 0..1, stored under their own keys rather than packed, for the reason this
        /// class records against <c>WeatherPreset</c>: a value whose meaning depends on its
        /// position is one that breaks silently the first time the list changes. A key per setting
        /// costs a few bytes and cannot be renumbered.</para>
        /// </summary>
        private const string MasterVolumeKey = "Horizon.Volume.Master";
        private const string VehicleVolumeKey = "Horizon.Volume.Vehicle";
        private const string InterfaceVolumeKey = "Horizon.Volume.Interface";
        private const string MusicVolumeKey = "Horizon.Volume.Music";
        private const string RaceMusicKey = "Horizon.RaceMusic";
        private const string HapticsKey = "Horizon.Haptics";
        private const string HoldFrameRateKey = "Horizon.HoldFrameRate";
        private const string SeatHeightKey = "Horizon.Seat.Height";
        private const string SeatLensKey = "Horizon.Seat.Lens";

        /// <summary>
        /// The viewpoints this player has stood at, one name per line.
        ///
        /// <para><b>Names and not a bitmask, and the deviation is deliberate.</b> A mask indexed by
        /// position in the baked viewpoint list is four bytes and breaks the first time anybody inserts
        /// a viewpoint into the middle of a course — every one after it shifts, and a player who had
        /// stood at twelve places would find a different twelve marked after an update, silently. That
        /// is the same hazard this file already records against <see cref="WeatherPreset"/>, where the
        /// answer was "appended, never inserted"; a discipline that works for four enum values does not
        /// survive twenty places spread over fourteen courses that are edited for other reasons.</para>
        ///
        /// <para>A name is the identity the player already sees — it is what the map prints and what
        /// the notice says — and it costs a few hundred bytes. Newline-separated because a viewpoint
        /// name cannot contain one, where it can and does contain commas, spaces and non-ASCII.</para>
        /// </summary>
        private const string ViewKey = "Horizon.View";
        private const string DriftHelpKey = "Horizon.DriftHelp";
        private const string ManualGearsKey = "Horizon.ManualGears";

        private const string RimKey = "Horizon.Rim";
        private const string CabinKey = "Horizon.Cabin";
        private const string LanguageKey = "Horizon.Language";
        private const string LeftHandedKey = "Horizon.LeftHanded";
        private const string QuietHudKey = "Horizon.QuietHud";
        private const string TutorialKey = "Horizon.TutorialDone";
        private const string VisitedKey = "Horizon.Visited";

        /// <summary>
        /// Prefix for a circuit's best lap, in seconds, one key per circuit.
        ///
        /// <para>Per circuit rather than one number, because there are two of them and a single best
        /// would mean the Bahçe Ring's five kilometres competing with the Weissjochring's fifteen. Keyed
        /// by the circuit's own name for the reason above: a circuit added later must not renumber the
        /// one that was there first.</para>
        /// </summary>
        private const string BestLapPrefix = "Horizon.Best.";

        /// <summary>
        /// How far this player has driven, in metres.
        ///
        /// <para>A float and not a double: at a hundred thousand kilometres a float32 still resolves
        /// about eight metres, and this is written in five-hundred-metre steps.</para>
        /// </summary>
        private const string DistanceKey = "Horizon.Distance";

        private const string PhotoCountKey = "Horizon.PhotoCount";
        private const string GhostKey = "Horizon.Ghost";
        private const string DifficultyKey = "Horizon.Difficulty";

        /// <summary>
        /// Where a viewpoint's name is stored, and the one thing that has to survive a launch here.
        ///
        /// <para>A set rather than a list, because the only two questions asked of it are "has this one
        /// been stood at" and "add this one" — and a viewpoint is visited or it is not.</para>
        /// </summary>
        private static readonly HashSet<string> visited = new HashSet<string>();

        /// <summary>
        /// The hour the world starts at when nothing is saved.
        ///
        /// <para>17.6 rather than a round number, because that is what <c>TimeOfDayController</c> has
        /// always been serialized at: low sun, long shadows, the light this game is at its best in. Two
        /// defaults that disagreed would mean the first launch looked different from every one after
        /// it.</para>
        /// </summary>
        public const float DefaultHours = 17.6f;

        public static int Car { get; set; }

        public static int Paint { get; set; }

        public static int Spawn { get; set; }

        public static float Hours { get; set; } = DefaultHours;

        public static WeatherPreset Weather { get; set; } = WeatherPreset.Clear;

        /// <summary>
        /// Balanced until a phone says otherwise. Guessing Low from
        /// <c>SystemInfo</c> would be a guess, and the player is one tap from the answer.
        /// </summary>
        public static QualityPreset Quality { get; set; } = QualityPreset.Balanced;

        /// <summary>
        /// What other players see over this car's roof.
        ///
        /// <para>Here rather than in <c>NetSession</c> for the reason this class already gives about
        /// the car and the paint: it is a thing the player chose that has to survive being closed, and
        /// there is exactly one player. It is also read before any transport exists — the multiplayer
        /// page shows it on the way in — so a session component would be a thing to find before it was
        /// alive.</para>
        ///
        /// <para><b>Trimmed and capped on read like every other value here.</b> The wire has sixteen
        /// bytes for it (<c>NetProtocol.NameBytes</c>) and truncates on a byte boundary, so a name that
        /// arrives too long comes back with its last character possibly missing. Capping here means
        /// what the player typed and what their friends read are the same string.</para>
        /// </summary>
        public static string Name { get; set; } = string.Empty;

        /// <summary>How many viewpoints this player has stood at. For the map's key and the log.</summary>
        /// <summary>
        /// The sky a scenic drive has asked for, for as long as that drive lasts. Never saved: the player did
        /// not choose it for themselves, and the next launch should not find it.
        /// </summary>
        public static WeatherPreset? WeatherForNow { get; set; }

        /// <summary>What is overhead now. Everything that acts on the weather reads this one.</summary>
        public static WeatherPreset WeatherNow => WeatherForNow ?? (WeatherChanges ? WeatherPassing : Weather);

        /// <summary>The sky is left to itself. <see cref="WeatherDrift"/> decides what comes next.</summary>
        public static bool WeatherChanges { get; set; }

        /// <summary>What it has come to by itself. Not saved.</summary>
        public static WeatherPreset WeatherPassing { get; set; }

        /// <summary>Which weather button is the one in force.</summary>
        public static int WeatherButton =>
            WeatherForNow == null && WeatherChanges ? WeatherNames.Length - 1 : (int)WeatherNow;

        /// <summary>Whether the best lap drives along on a circuit.</summary>
        public static bool Ghost { get; set; } = true;

        /// <summary>How hard the rivals drive.</summary>
        public static Horizon.Racing.RaceDifficulty Difficulty { get; set; } = Horizon.Racing.RaceDifficulty.Normal;

        public static readonly string[] DifficultyNames = { "Easy", "Normal", "Hard" };

        public static int PhotoCount { get; private set; }

        public static void AddPhoto()
        {
            PhotoCount++;
            PlayerPrefs.SetInt(PhotoCountKey, PhotoCount);
            PlayerPrefs.Save();
        }

        public static int VisitedCount => visited.Count;

        /// <summary>Whether this viewpoint has been stood at. Called per marker while the map draws.</summary>
        public static bool HasVisited(string viewpoint)
        {
            return !string.IsNullOrEmpty(viewpoint) && visited.Contains(viewpoint);
        }

        /// <summary>
        /// Records a viewpoint as stood at, and writes it out immediately.
        ///
        /// <para>Written on the spot rather than at the next <see cref="Save"/>, because the whole of
        /// this is a thing the player did once and would have to do again if the app were killed before
        /// the next pause. It returns whether it was new, so a caller can put a line on the screen for a
        /// place that has just been reached and stay quiet about one being passed for the tenth
        /// time.</para>
        /// </summary>
        public static bool MarkVisited(string viewpoint)
        {
            if (string.IsNullOrEmpty(viewpoint) || !visited.Add(viewpoint))
            {
                return false;
            }

            PlayerPrefs.SetString(VisitedKey, string.Join("\n", visited));
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>
        /// Marks a viewpoint visited in memory and writes nothing.
        ///
        /// <para><b>For the preview tools, and for nothing else.</b> A viewpoint drawn filled is a
        /// state no picture this project takes could otherwise reach: the map preview runs at edit
        /// time, where <see cref="Load"/> has never been called, so every mark comes out hollow and the
        /// other half of the feature is never photographed — which is the failure the boost gauge's
        /// notes are about. <c>MapPreviewRenderer</c> seeds the set, takes a second frame and clears
        /// it.</para>
        ///
        /// <para>It does not persist, deliberately: a tool that wrote a developer's registry to take a
        /// picture would be the working-tree hazard this project documents against materials, moved
        /// somewhere git cannot see it. The running game always goes through
        /// <see cref="MarkVisited"/>.</para>
        /// </summary>
        public static void SeedVisited(string viewpoint)
        {
            if (!string.IsNullOrEmpty(viewpoint))
            {
                visited.Add(viewpoint);
            }
        }

        /// <summary>Empties the in-memory set. The other half of <see cref="SeedVisited"/>.</summary>
        public static void ClearVisited()
        {
            visited.Clear();
        }

        /// <summary>
        /// How far this player has driven, metres.
        ///
        /// <para>Earned rather than chosen, like the visited set and the lap times, so it is written
        /// when it changes rather than at the next <c>Save</c>. <c>Odometer</c> is the only writer and
        /// it batches, so what an app kill costs is the last few hundred metres.</para>
        /// </summary>
        /// <summary>
        /// Everything, the menu included. Spent on <c>AudioListener.volume</c>.
        ///
        /// <para><b>This game had no volume control of any kind</b> — no master, no mix, no mute —
        /// while the engine is a synthesised stack that runs from the moment the car is placed and
        /// never stops. See <c>Horizon.Core.AudioLevels</c> for why the numbers live there and are
        /// only stored here.</para>
        /// </summary>
        public static float MasterVolume { get; set; } = 1f;

        /// <summary>The car: engine, exhaust, turbo, tyres, impacts and the rain on the roof.</summary>
        public static float VehicleVolume { get; set; } = 1f;

        /// <summary>The menu's two taps.</summary>
        public static float InterfaceVolume { get; set; } = 1f;

        /// <summary>The music. Under the car to begin with, and at nought it is not even worked out.</summary>
        public static float MusicVolume { get; set; } = DefaultMusicVolume;

        public const float DefaultMusicVolume = 0.6f;

        /// <summary>
        /// Whether the phone is allowed to buzz.
        ///
        /// <para>A setting rather than a constant because haptics is the one output here that
        /// cannot be ignored — a sound can be left playing quietly in a pocket, a vibration cannot
        /// — and because on a phone it is the setting most likely to be wanted off for a reason
        /// that has nothing to do with the game.</para>
        /// </summary>
        public static bool Haptics { get; set; } = true;

        /// <summary>Whether a race has music of its own. Off, the country's tune plays on.</summary>
        public static bool RaceMusic { get; set; } = true;

        /// <summary>Whether FrameGovernor may draw less than the preset says when the phone falls behind.</summary>
        public static bool HoldFrameRate { get; set; } = true;

        /// <summary>The driver's seat, 0 at the bottom of its travel and 1 at the top.</summary>
        public static float SeatHeight { get; set; } = 0.5f;

        /// <summary>How wide the driver sees, 0 narrow and 1 wide.</summary>
        public static float SeatLens { get; set; } = 0.5f;

        /// <summary>What the two mean: metres over where the car puts the eye, and degrees more than it asks for.</summary>
        public static float SeatMetres => Mathf.Lerp(-0.04f, 0.04f, SeatHeight);

        public static float SeatDegrees => Mathf.Lerp(-12f, 12f, SeatLens);

        /// <summary>Which camera the drive is watched from.</summary>
        public static CameraView View { get; set; } = CameraView.Near;

        /// <summary>Whether the car adds opposite lock of its own in a slide.</summary>
        public static bool DriftHelp { get; set; } = true;

        /// <summary>The driver changes gear.</summary>
        public static bool ManualGears { get; set; }

        /// <summary>0 is the car's own wheel, n is the wheel of body n - 1.</summary>
        public static int Rim { get; set; }

        /// <summary>What the seats and the doors are covered in: 0 as the car came.</summary>
        public static int Cabin { get; set; }

        /// <summary>Null until the player has picked one, and then the phone's own language decides.</summary>
        public static UiLanguage? Language { get; set; }

        /// <summary>Pedals on the left and steering on the right.</summary>
        public static bool LeftHanded { get; set; }

        /// <summary>Controls and dials nobody is using step back.</summary>
        public static bool QuietHud { get; set; } = true;

        public static bool TutorialDone { get; set; }

        public static float Distance { get; private set; }

        /// <summary>
        /// Adds to the odometer and writes it out.
        ///
        /// <para><b>Metres rather than a position delta, and that is the whole reason this takes a
        /// number rather than reading the car itself.</b> Every start, every respawn and every recovery
        /// from the water moves the car by kilometres, and an odometer fed positions would bill the
        /// driver for all of them — a player who spent an afternoon tapping through the start places
        /// would have driven further than one who crossed the world.</para>
        /// </summary>
        public static void AddDistance(float metres)
        {
            if (metres <= 0f || float.IsNaN(metres))
            {
                return;
            }

            Distance += metres;
            PlayerPrefs.SetFloat(DistanceKey, Distance);
            PlayerPrefs.Save();
        }

        /// <summary>The best lap on this circuit, seconds, or zero where none has been driven.</summary>
        public static float BestLap(string circuit)
        {
            return string.IsNullOrEmpty(circuit)
                ? 0f
                : PlayerPrefs.GetFloat(BestLapPrefix + circuit, 0f);
        }

        /// <summary>
        /// Records a best lap, and only when it is one.
        ///
        /// <para>The comparison is here rather than at the caller so that there is one place that
        /// decides what "better" means — <c>LapTiming</c> already holds a session best and would
        /// otherwise be the second opinion.</para>
        /// </summary>
        public static void SetBestLap(string circuit, float seconds)
        {
            if (string.IsNullOrEmpty(circuit) || seconds <= 0f)
            {
                return;
            }

            float existing = BestLap(circuit);

            if (existing > 0f && existing <= seconds)
            {
                return;
            }

            PlayerPrefs.SetFloat(BestLapPrefix + circuit, seconds);
            PlayerPrefs.Save();
        }

        /// <summary>Sixteen bytes of UTF-8 is what the roster row holds, so this is where it is cut.</summary>
        public const int MaxNameLength = 16;

        /// <summary>
        /// The name, guaranteed to be something. Falls back to the device's own name rather than to
        /// "Player", because in a room of four the useful default is the one nobody has to explain.
        /// </summary>
        public static string DisplayName()
        {
            string chosen = Name != null ? Name.Trim() : string.Empty;

            if (chosen.Length > 0)
            {
                return chosen.Length > MaxNameLength ? chosen.Substring(0, MaxNameLength) : chosen;
            }

            string device = SystemInfo.deviceName;

            if (string.IsNullOrEmpty(device) || device == SystemInfo.unsupportedIdentifier)
            {
                return "Driver";
            }

            return device.Length > MaxNameLength ? device.Substring(0, MaxNameLength) : device;
        }

        /// <summary>
        /// Reads everything back. Called once, from <c>GameBootstrap.Awake</c>, before the world scene
        /// is asked to load.
        ///
        /// <para>There are no legacy keys to migrate yet. When the first one appears, the shape to copy
        /// is <c>DriveInputRouter.LoadPreferences</c>: try the current key, else read the old one,
        /// convert it, write the new one and delete the old — so a player who had already chosen
        /// something is not quietly put back to the default underneath them.</para>
        /// </summary>
        public static void Load()
        {
            Car = PlayerPrefs.GetInt(CarKey, 0);
            Paint = PlayerPrefs.GetInt(PaintKey, 0);
            Spawn = PlayerPrefs.GetInt(SpawnKey, 0);
            Hours = PlayerPrefs.GetFloat(HoursKey, DefaultHours);

            Weather = (WeatherPreset)Mathf.Clamp(
                PlayerPrefs.GetInt(WeatherKey, (int)WeatherPreset.Clear),
                (int)WeatherPreset.Clear, (int)WeatherPreset.Rain);
            WeatherChanges = PlayerPrefs.GetInt(WeatherChangesKey, 0) != 0;
            WeatherPassing = Weather;

            Quality = (QualityPreset)Mathf.Clamp(
                PlayerPrefs.GetInt(QualityKey, (int)FirstQuality),
                (int)QualityPreset.Low, (int)QualityPreset.High);

            Name = PlayerPrefs.GetString(NameKey, string.Empty);

            // Clamped on read like everything else here, because these come off disk and a file
            // edited by hand — or written by a build that once had a different range — must cost
            // one launch at the wrong volume rather than an AudioListener at minus three.
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
            VehicleVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VehicleVolumeKey, 1f));
            InterfaceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(InterfaceVolumeKey, 1f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume));
            Haptics = PlayerPrefs.GetInt(HapticsKey, 1) != 0;
            RaceMusic = PlayerPrefs.GetInt(RaceMusicKey, 1) != 0;
            HoldFrameRate = PlayerPrefs.GetInt(HoldFrameRateKey, 1) != 0;
            SeatHeight = Mathf.Clamp01(PlayerPrefs.GetFloat(SeatHeightKey, 0.5f));
            SeatLens = Mathf.Clamp01(PlayerPrefs.GetFloat(SeatLensKey, 0.5f));
            View = (CameraView)Mathf.Clamp(PlayerPrefs.GetInt(ViewKey, 0), 0, ChaseCamera.ViewCount - 1);
            DriftHelp = PlayerPrefs.GetInt(DriftHelpKey, 1) != 0;
            ManualGears = PlayerPrefs.GetInt(ManualGearsKey, 0) != 0;

            Rim = Mathf.Max(0, PlayerPrefs.GetInt(RimKey, 0));
            Cabin = Mathf.Max(0, PlayerPrefs.GetInt(CabinKey, 0));
            LeftHanded = PlayerPrefs.GetInt(LeftHandedKey, 0) != 0;
            QuietHud = PlayerPrefs.GetInt(QuietHudKey, 1) != 0;
            TutorialDone = PlayerPrefs.GetInt(TutorialKey, 0) != 0;

            int language = PlayerPrefs.GetInt(LanguageKey, -1);
            Language = language == 0 || language == 1 ? (UiLanguage?)(UiLanguage)language : null;
            UiText.Use(Language ?? UiText.OfDevice());

            Distance = PlayerPrefs.GetFloat(DistanceKey, 0f);
            PhotoCount = Mathf.Max(0, PlayerPrefs.GetInt(PhotoCountKey, 0));
            Ghost = PlayerPrefs.GetInt(GhostKey, 1) != 0;
            Difficulty = (Horizon.Racing.RaceDifficulty)Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, 2);
            WeatherForNow = null;

            visited.Clear();
            string stored = PlayerPrefs.GetString(VisitedKey, string.Empty);

            if (!string.IsNullOrEmpty(stored))
            {
                string[] names = stored.Split('\n');

                for (int i = 0; i < names.Length; i++)
                {
                    if (names[i].Length > 0)
                    {
                        visited.Add(names[i]);
                    }
                }
            }
        }

        /// <summary>
        /// Writes everything back. Called when the player drives off, and after each change made from
        /// the pause menu, so quitting from a paused game does not lose the last thing they did.
        ///
        /// <para>The visited set and the lap times are deliberately not here: both are written the
        /// moment they change, because both are things the player earned rather than chose, and a
        /// choice that is lost costs one tap where an earned thing lost costs the drive that earned
        /// it.</para>
        /// </summary>
        public static void Save()
        {
            PlayerPrefs.SetInt(CarKey, Car);
            PlayerPrefs.SetInt(PaintKey, Paint);
            PlayerPrefs.SetInt(SpawnKey, Spawn);
            PlayerPrefs.SetFloat(HoursKey, Hours);
            PlayerPrefs.SetInt(WeatherKey, (int)Weather);
            PlayerPrefs.SetInt(WeatherChangesKey, WeatherChanges ? 1 : 0);
            PlayerPrefs.SetInt(QualityKey, (int)Quality);
            PlayerPrefs.SetString(NameKey, Name != null ? Name : string.Empty);
            PlayerPrefs.SetFloat(MasterVolumeKey, MasterVolume);
            PlayerPrefs.SetFloat(VehicleVolumeKey, VehicleVolume);
            PlayerPrefs.SetFloat(InterfaceVolumeKey, InterfaceVolume);
            PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
            PlayerPrefs.SetInt(HapticsKey, Haptics ? 1 : 0);
            PlayerPrefs.SetInt(RaceMusicKey, RaceMusic ? 1 : 0);
            PlayerPrefs.SetInt(HoldFrameRateKey, HoldFrameRate ? 1 : 0);
            PlayerPrefs.SetFloat(SeatHeightKey, SeatHeight);
            PlayerPrefs.SetFloat(SeatLensKey, SeatLens);
            PlayerPrefs.SetInt(ViewKey, (int)View);
            PlayerPrefs.SetInt(DriftHelpKey, DriftHelp ? 1 : 0);
            PlayerPrefs.SetInt(ManualGearsKey, ManualGears ? 1 : 0);
            PlayerPrefs.SetInt(RimKey, Rim);
            PlayerPrefs.SetInt(CabinKey, Cabin);
            PlayerPrefs.SetInt(LeftHandedKey, LeftHanded ? 1 : 0);
            PlayerPrefs.SetInt(QuietHudKey, QuietHud ? 1 : 0);
            PlayerPrefs.SetInt(TutorialKey, TutorialDone ? 1 : 0);
            PlayerPrefs.SetInt(GhostKey, Ghost ? 1 : 0);
            PlayerPrefs.SetInt(DifficultyKey, (int)Difficulty);
            if (Language.HasValue)
            {
                PlayerPrefs.SetInt(LanguageKey, (int)Language.Value);
            }
            PlayerPrefs.Save();
        }

        /// <summary>
        /// The saved car index, made safe against a garage that has changed size since it was written.
        /// </summary>
        public static int CarIn(int count) => count > 0 ? Mathf.Clamp(Car, 0, count - 1) : 0;

        public static int PaintIn(int count) => count > 0 ? Mathf.Clamp(Paint, 0, count - 1) : 0;

        public static int SpawnIn(int count) => count > 0 ? Mathf.Clamp(Spawn, 0, count - 1) : 0;

        /// <summary>
        /// What each weather preset means to <c>TimeOfDayController.Overcast</c>.
        ///
        /// <para>0.9 rather than 1.0 at the top: at full overcast the sun contributes almost nothing and
        /// the scene is lit by ambient alone, which reads less like bad weather than like a bug.</para>
        ///
        /// <para><b>Rain sits just below Overcast rather than above it, and that is not a mistake.</b>
        /// It is the darker of the two to look at, because the rain itself takes light out of the frame
        /// on top of this — a rain preset that also asked for the heaviest sky came out as a grey wall
        /// with nothing readable in it. The sky is the setting; the rain is the weather.</para>
        /// </summary>
        public static float OvercastFor(WeatherPreset preset)
        {
            switch (preset)
            {
                case WeatherPreset.Hazy:
                    return 0.45f;
                case WeatherPreset.Overcast:
                    return 0.90f;
                case WeatherPreset.Rain:
                    return 0.80f;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// How hard it is raining, 0 to 1. One number for all four consumers.
        ///
        /// <para>Falling water, the noise, the wet road and the grip are the same weather, so they read
        /// the same figure — the argument the boost gauge already makes about the needle and the
        /// whistle. Four constants would be four things able to disagree about whether it is raining.
        /// </para>
        /// </summary>
        public static float RainFor(WeatherPreset preset) => preset == WeatherPreset.Rain ? 1f : 0f;

        /// <summary>
        /// How hard it snows where it is cold enough to. A few flakes even under a clear sky: that is what
        /// says, on the mountain, that this is the winter part of the world.
        /// </summary>
        public static float SnowFor(WeatherPreset preset)
        {
            switch (preset)
            {
                case WeatherPreset.Rain: return 1f;
                case WeatherPreset.Overcast: return 0.6f;
                case WeatherPreset.Hazy: return 0.32f;
                default: return 0.14f;
            }
        }

        /// <summary>What the weather buttons say. Index matches <see cref="WeatherPreset"/>, and the last leaves it to the sky.</summary>
        public static readonly string[] WeatherNames = { "Clear", "Hazy", "Overcast", "Rain", "Changing" };

        /// <summary>
        /// The quality a phone starts on before anybody has chosen one. A phone sold with four gigabytes reports
        /// about three and a half, and those are the ones that cannot hold sixty here.
        /// </summary>
        private static QualityPreset FirstQuality =>
            SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3900
                ? QualityPreset.Low
                : QualityPreset.Balanced;

        /// <summary>What the quality buttons say. Index matches <see cref="QualityPreset"/>.</summary>
        public static readonly string[] QualityNames = { "Low", "Balanced", "High" };
    }
}
