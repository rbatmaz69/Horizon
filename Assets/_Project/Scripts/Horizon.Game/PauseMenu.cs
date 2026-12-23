using System.Collections.Generic;
using Horizon.Atmosphere;
using Horizon.Input;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// Pause, and the settings behind it: which steering and which pedals, how sharp the steering is,
    /// and a way to re-zero the tilt.
    ///
    /// <para>This exists because there was no way to change anything on a phone. The only scheme
    /// switcher lived in <c>DriveDebugOverlay</c>, which is compiled out of release builds — so a
    /// player who did not get on with tilt steering had no route to anything else, and no way to fix a
    /// tilt that had calibrated itself wrong.</para>
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private DriveInputRouter router;
        [SerializeField] private TouchControlsHud hud;

        [Tooltip("The free camera. On the canvas with everything else, so it is wired rather than found.")]
        [SerializeField] private PhotoMode photo;

        [Tooltip("The sheet that covers a teleport. Every path here that moves the car by kilometres "
               + "cuts through it rather than snapping.")]
        [SerializeField] private ScreenFade fade;

        [Header("Panels")]
        [Tooltip("Owns which page is up. See MenuPanels for why that is no longer done here.")]
        [SerializeField] private MenuPanels panels;

        [SerializeField] private GameObject pauseButton;

        [Tooltip("The start screen, if there is one. Null in a scene built without it.")]
        [SerializeField] private StartScreen startScreen;

        [Header("Settings widgets")]
        [SerializeField] private Text steeringLabel;
        [SerializeField] private Text pedalLabel;
        [SerializeField] private Text leftHandedLabel;
        [SerializeField] private Text quietHudLabel;
        [SerializeField] private Text languageLabel;
        [SerializeField] private HudLayout layout;
        [SerializeField] private UnityEngine.UI.Button startOver;
        [SerializeField] private Slider sensitivitySlider;

        [Tooltip("The sound page's three sliders and its vibration row. See AudioDirector for "
               + "who owns the numbers these write.")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider vehicleVolumeSlider;
        [SerializeField] private Slider interfaceVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Text hapticsLabel;
        [SerializeField] private Text raceMusicLabel;
        [SerializeField] private Text ghostLabel;
        [SerializeField] private Text frameRateLabel;
        [SerializeField] private Slider seatHeightSlider;
        [SerializeField] private Slider seatLensSlider;
        [SerializeField] private Text driftHelpLabel;
        [SerializeField] private Text gearboxLabel;
        [SerializeField] private GameObject recalibrateButton;

        [Header("Start widgets")]
        [SerializeField] private Slider timeSlider;
        [SerializeField] private Text timeLabel;

        /// <summary>
        /// Where the player may choose to begin, worked out at build time from the courses themselves.
        ///
        /// <para>Baked rather than found at run time because only the setup tool knows where anything
        /// is: a summit is a distance along a course, a city gateway is a node in a layout table, and
        /// neither is discoverable from a finished scene without re-deriving the thing that placed it.
        /// The same reason the spawn point itself has always been computed there.</para>
        /// </summary>
        [SerializeField] private SpawnPoint[] spawnPoints = new SpawnPoint[0];

        [Tooltip("The weather buttons, so they can be switched off while a guest is taking the sky "
               + "from somebody else.")]
        [SerializeField] private UnityEngine.UI.Button[] weatherButtons = new UnityEngine.UI.Button[0];

        [Tooltip("The 'Weather' section heading on the conditions page. Rewritten while a guest, so "
               + "the reason the buttons do nothing is on the screen rather than a mystery.")]
        [SerializeField] private Text weatherHeading;

        [Tooltip("Found in Bootstrap. Only asked one question: is this device taking its weather from "
               + "a host.")]
        [SerializeField] private NetSession session;

        private const string SensitivityKey = "Horizon.SteerSensitivity";

        /// <summary>
        /// What the setting was saved under while it was degrees of phone roll rather than a normalised
        /// sharpness. Read once and converted — a player who had already found the tilt range that suits
        /// them should not be put back to the middle because the setting was generalised underneath
        /// them. Same reasoning as <c>DriveInputRouter</c>'s legacy scheme key.
        /// </summary>
        private const string LegacyTiltRangeKey = "Horizon.TiltRangeDegrees";

        private VehicleController vehicle;
        private Horizon.Vehicle.FuelTank fuel;
        private TimeOfDayController timeOfDay;
        private Horizon.Core.ChaseCamera chaseCamera;
        private Horizon.World.TrafficNetwork routes;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private bool spawnCaptured;

        public bool IsPaused { get; private set; }

        // Taken from the events and not from wasPressedThisFrame. Android has no keyboard until its back key is
        // pressed, and a back gesture is down and up in one go: the press that brought the keyboard was always lost.
        private bool backDown;
        private bool backPressed;

        private void OnEnable() => InputSystem.onEvent += WatchBack;

        private void OnDisable() => InputSystem.onEvent -= WatchBack;

        private void WatchBack(InputEventPtr happened, InputDevice device)
        {
            // A device that comes or goes is an event as well, and there is nothing to read in it.
            if (!happened.IsA<StateEvent>() && !happened.IsA<DeltaStateEvent>())
            {
                return;
            }

            if (device is Keyboard keyboard && keyboard.escapeKey.ReadValueFromEvent(happened, out float value))
            {
                bool down = value > 0.5f;
                backPressed |= down && !backDown;
                backDown = down;
            }
        }

        /// <summary>
        /// Finds the player's car, if it has arrived.
        ///
        /// <para>Called from <see cref="Update"/> and from everything that moves the car, rather than
        /// only from Update. The start screen puts the car at the chosen place from
        /// <c>GameBootstrap.WireUpWorld</c>, which runs inside a coroutine that resumes the moment the
        /// additive load finishes — not necessarily after an Update in which this had already been
        /// found. Depending on that ordering would mean the very first placement silently doing nothing
        /// on a fast load, and working on a slow one.</para>
        /// </summary>
        private VehicleController ResolveVehicle()
        {
            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
            }

            return vehicle;
        }

        /// <summary>
        /// Whether the hour and the weather belong to somebody else.
        ///
        /// <para>True for a guest in a room. The host owns the world's clock and its sky, because two
        /// friends in the same valley at different hours is the first thing anybody would photograph —
        /// see <c>NetSession.ApplyHostConditions</c>.</para>
        /// </summary>
        public bool ConditionsLocked => session != null && session.IsGuest;

        private void Update()
        {
            // A guest's conditions page is read-only, and it says so rather than simply not working. A
            // button that silently does nothing is the menu lying about the world, which is the
            // argument the weather presets themselves were held to when rain was added.
            ApplyConditionsLock();

            // The world arrives a frame or two after Bootstrap, and the spawn has to be captured once
            // it has — Respawn is otherwise a teleport to the origin, five kilometres under the pass.
            if (ResolveVehicle() != null && !spawnCaptured)
            {
                spawnPosition = vehicle.transform.position;
                spawnRotation = vehicle.transform.rotation;
                spawnCaptured = true;
            }

            // Escape on desktop, the hardware back button on Android — a phone player reaches for back
            // before they look for a button.
            if (!backPressed)
            {
                return;
            }

            backPressed = false;

            // On the start screen it means "back a page", never "resume". Resuming from there would
            // unfreeze the world behind the start screen's opaque backdrop, which is still up until the
            // player presses Drive — so the game would be running underneath a sheet nobody can see
            // past. Back always lands somewhere now, so this cannot dead-end either.
            if (startScreen != null && !startScreen.Finished)
            {
                panels?.PressBack();
                return;
            }

            // One page back while there is one, and only then back to the road.
            bool home = panels != null && (panels.Current == (int)MenuPage.Paused || panels.Current == (int)MenuPage.RacePaused);
            if (IsPaused && panels != null && panels.IsOpen && !home)
            {
                // The result of a race has nothing behind it but the road.
                if (!panels.PressBack() && panels.Current == (int)MenuPage.Result)
                {
                    Resume();
                }

                return;
            }

            Toggle();
        }

        public void Toggle()
        {
            if (IsPaused)
            {
                Resume();
                return;
            }

            SetPaused(true);

            // Back's fallback follows whoever is showing pages. Without this, Back from a settings page
            // reached through pause would try to return to the start screen, which is not on screen and
            // has no way to leave itself once the game has begun.
            if (startOver != null)
            {
                // Nobody starts everybody else's race over.
                startOver.interactable = !RaceDirector.KeepsRunning;
            }

            MenuPage page = RaceDirector.IsRacing ? MenuPage.RacePaused : MenuPage.Paused;
            panels?.SetHome(page);
            panels?.Show(page);
        }

        public void Resume()
        {
            SetPaused(false);
            panels?.Hide();
        }

        /// <summary>
        /// Stops or restarts the world.
        ///
        /// <para><b>It no longer decides which panel is up</b>, and that is what lets the start screen
        /// use it. This used to show the PAUSED panel as an inseparable part of pausing, so anything
        /// else that wanted the world stopped got the pause menu whether it wanted it or not. Choosing
        /// the page is the caller's business now — see <see cref="Toggle"/> and
        /// <see cref="StartScreen"/> — and <see cref="MenuPanels"/> owns making one page mean not the
        /// others.</para>
        /// </summary>
        public void SetPaused(bool value)
        {
            IsPaused = value;

            // Zero stops FixedUpdate, and the whole vehicle lives there. The input router and the
            // widgets deliberately run on unscaled time so they keep working while this is zero.
            // A race against other devices does not stop for a menu on one of them.
            bool still = value && !RaceDirector.KeepsRunning;
            Time.timeScale = still ? 0f : 1f;
            AudioListener.pause = still;

            if (pauseButton != null)
            {
                pauseButton.SetActive(!value);
            }

            if (hud != null)
            {
                hud.SetPaused(value);
            }

            // Resuming from anywhere gives the camera back, including from the photo page itself. The
            // pause button is not the only way out — Resume is on the paused page, and a player who
            // opened the photo page and then pressed it would otherwise drive away from a camera left
            // hanging where they parked.
            if (!value)
            {
                photo?.SetActive(false);
            }

            // Whatever a finger was on when the menu opened is not held any more.
            TouchControlState.Clear();
        }

        /// <summary>
        /// Stops the world and puts the full-screen map up. Wired to the minimap.
        ///
        /// <para>Everything <see cref="Toggle"/> does except which page it lands on — including
        /// <c>SetHome</c>, without which Back from here would try to return to a start screen that is
        /// not on the screen and cannot leave itself once the game has begun. It does not toggle,
        /// because the minimap is inside the instrument group and <c>TouchControlsHud</c> has already
        /// hidden that by the time this returns: there is nothing left to press twice.</para>
        /// </summary>
        public void OpenMap()
        {
            SetPaused(true);

            panels?.SetHome(RaceDirector.IsRacing ? MenuPage.RacePaused : MenuPage.Paused);
            panels?.Show(MenuPage.Map);
        }

        /// <summary>
        /// Stops the world and hands the camera to the player.
        ///
        /// <para><b>Not a plain <c>Show</c>, which is why this exists at all.</b> Every other page in
        /// this menu is a panel that appears; this one takes the chase camera over, and something has
        /// to switch it back. Routing both halves through here means the pair cannot come apart —
        /// a Back button wired straight to <c>MenuPanels</c> would leave the rig disabled and the car
        /// driving out from under a camera parked in a field.</para>
        /// </summary>
        public void OpenPhoto()
        {
            panels?.Show(MenuPage.Photo);
            photo?.SetActive(true);
        }

        /// <summary>Gives the camera back and returns to whatever opened the page.</summary>
        public void ClosePhoto()
        {
            photo?.SetActive(false);
            panels?.Back();
        }

        /// <summary>Shows the controls page.</summary>
        public void OpenSettings()
        {
            panels?.Show(MenuPage.Settings);
            RefreshSettings();
        }

        /// <summary>Shows the page for choosing where to begin, and the hour to begin at.</summary>
        public void OpenStart()
        {
            panels?.Show(MenuPage.Trip);
            RefreshStart();
        }

        /// <summary>Back one page. Wired to every Back button.</summary>
        public void CloseSettings()
        {
            panels?.Back();
        }

        /// <summary>The places the setup tool baked in, for anything that needs to list them.</summary>
        public IReadOnlyList<SpawnPoint> SpawnPoints => spawnPoints;

        /// <summary>
        /// Puts the car at one of the chosen starting places, without resuming.
        ///
        /// <para>Split from <see cref="StartAt"/> so the start screen can move the car as the player
        /// taps through the places and let them look at each one. Resuming there would mean choosing
        /// where to begin and being sent off before deciding anything else.</para>
        /// </summary>
        public void MoveTo(int index)
        {
            if (ResolveVehicle() == null || spawnPoints == null
                || index < 0 || index >= spawnPoints.Length)
            {
                return;
            }

            SpawnPoint point = spawnPoints[index];

            // Through the vehicle rather than the transform: Teleport clears the momentum and resets the
            // suspension, and a car dropped somewhere else still carrying 200 km/h of it arrives
            // sideways. It is also what the respawn button has always used.
            vehicle.Teleport(point.Position, point.Rotation);
            FillTank();

            // The new place becomes what the respawn button means, or "put the car back" would send you
            // to a village you left twenty kilometres ago.
            spawnPosition = point.Position;
            spawnRotation = point.Rotation;

            SnapCamera();
        }

        /// <summary>
        /// Puts the car at one of the chosen starting places and resumes.
        ///
        /// <para>Wired to each button with the index baked into the event, so one method serves all of
        /// them and adding a fifth place is a row in the table rather than a method here.</para>
        /// </summary>
        public void StartAt(int index)
        {
            fade?.Cut();
            MoveTo(index);
            PlayerChoices.Spawn = index;
            PlayerChoices.Save();
            Resume();
        }

        /// <summary>
        /// Brims the tank, wherever the car has just been put.
        ///
        /// <para><b>Because a respawn that leaves the tank empty is not a recovery.</b> Every path that
        /// calls this exists to get the player out of a situation they cannot drive out of, and an empty
        /// tank is exactly such a situation — put back on the road, pointing the right way, still unable
        /// to move.</para>
        ///
        /// <para><b>It is also why the fuel level is never saved.</b> A run always begins by placing the
        /// car: <c>StartScreen.Drive</c> calls <c>ApplyPlace</c>, which calls <see cref="MoveTo"/>. So
        /// the tank is full at the start of every session no matter what, and a PlayerPrefs key for it
        /// would be a value written on every quit and overwritten before it could ever be read. A
        /// returning player is never handed a car that will not move and no explanation of why.</para>
        /// </summary>
        private void FillTank()
        {
            if (vehicle == null)
            {
                return;
            }

            if (fuel == null)
            {
                fuel = vehicle.GetComponent<Horizon.Vehicle.FuelTank>();
            }

            if (fuel != null)
            {
                fuel.FillFully();
            }
        }

        /// <summary>
        /// Brings the chase camera with the car.
        ///
        /// <para>Necessary because the camera smooths towards its target in <c>LateUpdate</c>, and a
        /// teleport of several kilometres would otherwise be flown rather than cut — at
        /// <c>timeScale 0</c> it would not even do that, since the smoothing has no time to work in and
        /// the camera simply stays where the car used to be, looking at nothing.</para>
        /// </summary>
        private void SnapCamera()
        {
            if (chaseCamera == null)
            {
                chaseCamera = FindFirstObjectByType<Horizon.Core.ChaseCamera>();
            }

            chaseCamera?.SnapToTarget();
        }

        /// <summary>
        /// Sets the hour of the day.
        ///
        /// <para>The clock keeps running from wherever it is put — this is a way to see the place at
        /// dusk, not a pause button for the sun. <c>TimeOfDayController.DayLengthMinutes</c> is what
        /// decides how long it stays there.</para>
        /// </summary>
        public void OnTimeOfDayChanged(float hours)
        {
            if (timeOfDay == null)
            {
                timeOfDay = FindFirstObjectByType<TimeOfDayController>();
            }

            if (timeOfDay == null)
            {
                return;
            }

            // A guest's slider is not interactable, so this can only be reached by the slider being
            // written from code — and the one thing that does that is RefreshStart, putting the host's
            // hour back on the dial. Taking it as a command would be the guest arguing with the room.
            if (ConditionsLocked)
            {
                return;
            }

            timeOfDay.TimeOfDayHours = Mathf.Repeat(hours, 24f);
            timeOfDay.Apply();

            // Remembered, so the world looks the same the next time the game is opened. Saved on every
            // change rather than on leaving the panel: there is no leaving event on a phone, where the
            // way out of a game is to stop looking at it.
            PlayerChoices.Hours = timeOfDay.TimeOfDayHours;
            PlayerChoices.Save();

            ShowTime(timeOfDay.TimeOfDayHours);
        }

        /// <summary>
        /// Sets how thick the air is. See <see cref="WeatherPreset"/> for what this does and, more to
        /// the point, what it does not.
        /// </summary>
        public void SetWeather(int preset)
        {
            if (timeOfDay == null)
            {
                timeOfDay = FindFirstObjectByType<TimeOfDayController>();
            }

            if (timeOfDay == null)
            {
                return;
            }

            WeatherPreset before = PlayerChoices.WeatherNow;
            PlayerChoices.WeatherForNow = null;
            PlayerChoices.WeatherChanges = preset > (int)WeatherPreset.Rain;
            if (PlayerChoices.WeatherChanges)
            {
                // It goes on from whatever is overhead.
                PlayerChoices.WeatherPassing = before;
            }
            else
            {
                PlayerChoices.Weather = (WeatherPreset)Mathf.Max(preset, (int)WeatherPreset.Clear);
            }


            timeOfDay.Overcast = PlayerChoices.OvercastFor(PlayerChoices.WeatherNow);
            timeOfDay.Apply();

            PlayerChoices.Save();
        }

        /// <summary>
        /// Switches the conditions page between "yours" and "the host's".
        ///
        /// <para>Done every frame rather than on a change, because there is no event to hang it on: a
        /// room can be joined or left from a different page, and the state that decides this lives in
        /// another component. It is four assignments guarded by a comparison.</para>
        /// </summary>
        private void ApplyConditionsLock()
        {
            if (session == null)
            {
                // Lives on the Bootstrap object beside this one, but a scene somebody assembled by
                // hand may not have wired it. Everything else here resolves the same way.
                session = FindFirstObjectByType<NetSession>();
            }

            bool locked = ConditionsLocked;

            if (locked == conditionsLockShown)
            {
                return;
            }

            conditionsLockShown = locked;

            if (timeSlider != null)
            {
                timeSlider.interactable = !locked;
            }

            for (int i = 0; i < weatherButtons.Length; i++)
            {
                if (weatherButtons[i] != null)
                {
                    weatherButtons[i].interactable = !locked;
                }
            }

            if (weatherHeading != null)
            {
                weatherHeading.text = UiText.Of(locked ? "Weather: the host decides" : "Weather");
            }
        }

        private bool conditionsLockShown;

        private void RefreshStart()
        {
            if (timeOfDay == null)
            {
                timeOfDay = FindFirstObjectByType<TimeOfDayController>();
            }

            if (timeOfDay == null)
            {
                return;
            }

            // Without notify: the clock has moved on since the panel was last open, and writing the
            // slider back would otherwise fire the listener and re-set the time to itself.
            timeSlider?.SetValueWithoutNotify(timeOfDay.TimeOfDayHours);
            ShowTime(timeOfDay.TimeOfDayHours);
        }

        private void ShowTime(float hours)
        {
            if (timeLabel == null)
            {
                return;
            }

            int hour = Mathf.FloorToInt(hours) % 24;
            int minute = Mathf.FloorToInt((hours - Mathf.Floor(hours)) * 60f);

            timeLabel.text = $"{hour:00}:{minute:00}";
        }

        /// <summary>Steps through the steering methods. Wired to one button rather than four.</summary>
        public void CycleSteering()
        {
            if (router == null)
            {
                return;
            }

            var next = (SteeringMethod)(((int)router.Steering + 1) % 4);
            router.SetSteering(next);
            RefreshSettings();
        }

        /// <summary>Steps through the throttle methods.</summary>
        public void CyclePedals()
        {
            if (router == null)
            {
                return;
            }

            var next = (PedalMethod)(((int)router.Pedals + 1) % 4);
            router.SetPedals(next);
            RefreshSettings();
        }

        /// <summary>
        /// Re-zeroes the tilt where the phone is being held now.
        ///
        /// The most important button on this screen: neutral is a property of how the player is
        /// sitting, and until this existed a bad calibration could only be escaped by killing the app.
        /// </summary>
        public void RecalibrateTilt()
        {
            router?.Tilt?.Calibrate();
        }

        /// <summary>Puts the car back where it started, upright. For when it is on its roof.</summary>
        /// <summary>
        /// Puts the car back on the road, upright, <b>where it left it</b> — not where it started.
        ///
        /// <para>Going back to the start was the wrong thing twice over. It undid a drive the player had
        /// no wish to undo, and after the world grew to twenty kilometres it could mean being sent from
        /// a city back to a village half an hour away for the crime of clipping a kerb.</para>
        ///
        /// <para>It also did not reliably work. It wrote the <i>transform</i> and left the Rigidbody
        /// where it was; the body is non-kinematic and interpolated, so PhysX kept its own pose and put
        /// the car back where it had been on the next physics step. Sometimes. <c>Teleport</c> moves the
        /// body, the transform and the suspension together, which is why the spawn menu already used
        /// it.</para>
        /// </summary>
        public void Respawn()
        {
            if (ResolveVehicle() == null)
            {
                return;
            }

            if (!TryNearestRoad(vehicle.transform.position, out Vector3 position, out Quaternion rotation))
            {
                // No routes baked — fall back to where the car started, which is what this always did.
                if (!spawnCaptured)
                {
                    return;
                }

                position = spawnPosition;
                rotation = spawnRotation;
            }

            // Behind the sheet. The car moves, the tank fills and the rig snaps in this one frame —
            // which is what a respawn has always done, and what it has always looked like.
            fade?.Cut();

            vehicle.Teleport(position, rotation);
            FillTank();
            SnapCamera();
            Resume();
        }

        /// <summary>
        /// The nearest point on any driveable road, resolving the traffic network on first use.
        ///
        /// <para>The search itself lives in <see cref="RoadRespawn"/>: the water hazard needs the same
        /// answer, and it is not a thing to have two of.</para>
        /// </summary>
        private bool TryNearestRoad(Vector3 from, out Vector3 position, out Quaternion rotation)
        {
            if (routes == null)
            {
                TrafficDirector director = FindFirstObjectByType<TrafficDirector>();
                routes = director != null ? director.Network : null;
            }

            return RoadRespawn.TryNearest(
                routes, from, RoadRespawn.RideHeight(vehicle), out position, out rotation);
        }

        /// <summary>
        /// One sharpness for every steering scheme, 0 to 1. Each scheme reads
        /// <see cref="TouchControlState.SteerSensitivity01"/> and decides for itself what that means in
        /// its own units, so nothing here has to know which one is active.
        /// </summary>
        /// <summary>
        /// The three volume sliders, and the vibration row.
        ///
        /// <para><b>Saved on every move rather than when the page closes.</b> A volume is dragged
        /// and then listened to, and the way out of this page is as often the hardware back button
        /// or the app being switched away from as it is the Back row — so a value held until close
        /// is a value that is sometimes lost. <c>PlayerPrefs.Save</c> touches the disk, which the
        /// performance budget forbids in driving code; this is a menu at <c>timeScale</c> zero,
        /// which is the one place in this game where that rule does not apply.</para>
        ///
        /// <para><b>Nothing here writes a volume at a source.</b> These set the saved choice and
        /// <c>AudioDirector</c> picks it up — polling, so that a path which forgets to tell it
        /// cannot exist. See that class for why it is not told.</para>
        /// </summary>
        public void OnMasterVolumeChanged(float value)
        {
            PlayerChoices.MasterVolume = Mathf.Clamp01(value);
            PlayerChoices.Save();
        }

        /// <summary>See <see cref="OnMasterVolumeChanged"/>.</summary>
        public void OnVehicleVolumeChanged(float value)
        {
            PlayerChoices.VehicleVolume = Mathf.Clamp01(value);
            PlayerChoices.Save();
        }

        /// <summary>See <see cref="OnMasterVolumeChanged"/>.</summary>
        public void OnInterfaceVolumeChanged(float value)
        {
            PlayerChoices.InterfaceVolume = Mathf.Clamp01(value);
            PlayerChoices.Save();
        }

        /// <summary>See <see cref="OnMasterVolumeChanged"/>. <c>MusicDirector</c> reads it.</summary>
        public void OnMusicVolumeChanged(float value)
        {
            PlayerChoices.MusicVolume = Mathf.Clamp01(value);
            PlayerChoices.Save();
        }

        /// <summary>
        /// Turns the phone's vibration on or off.
        ///
        /// <para>A row that reports its own state rather than a checkbox, which is what every
        /// other two-state control in this menu already is — see the steering and throttle rows on
        /// the controls page. One shape of control for one shape of decision.</para>
        /// </summary>
        public void ToggleHaptics()
        {
            PlayerChoices.Haptics = !PlayerChoices.Haptics;
            PlayerChoices.Save();
            RefreshAudio();
        }

        public void ToggleRaceMusic()
        {
            PlayerChoices.RaceMusic = !PlayerChoices.RaceMusic;
            PlayerChoices.Save();
            RefreshAudio();
        }

        /// <summary>Whether the best lap drives along. LapGhost reads it every frame.</summary>
        public void ToggleGhost()
        {
            PlayerChoices.Ghost = !PlayerChoices.Ghost;
            PlayerChoices.Save();
            RefreshAudio();
        }

        public void ToggleHoldFrameRate()
        {
            PlayerChoices.HoldFrameRate = !PlayerChoices.HoldFrameRate;
            PlayerChoices.Save();
            RefreshAudio();
        }

        public void OnSeatHeightChanged(float value)
        {
            PlayerChoices.SeatHeight = Mathf.Clamp01(value);
            PlayerChoices.Save();
        }

        public void OnSeatLensChanged(float value)
        {
            PlayerChoices.SeatLens = Mathf.Clamp01(value);
            PlayerChoices.Save();
        }

        private static readonly string[] SteeringNames =
            { "Keyboard / gamepad", "Tilt to steer", "Steering wheel", "Left / right buttons" };

        private static readonly string[] PedalNames =
            { "Keyboard / gamepad", "Automatic throttle", "Pedals", "Throttle slider" };

        private static string OnOff(bool value) => UiText.Of(value ? "on" : "off");

        private static void Write(Text label, string value)
        {
            if (label != null)
            {
                label.text = value;
            }
        }

        public void ToggleLeftHanded()
        {
            PlayerChoices.LeftHanded = !PlayerChoices.LeftHanded;
            PlayerChoices.Save();
            layout?.Apply();
            RefreshSettings();
        }

        public void ToggleQuietHud()
        {
            PlayerChoices.QuietHud = !PlayerChoices.QuietHud;
            PlayerChoices.Save();
            RefreshSettings();
        }

        public void CycleLanguage()
        {
            UiLanguage next = UiText.Current == UiLanguage.German ? UiLanguage.English : UiLanguage.German;
            PlayerChoices.Language = next;
            PlayerChoices.Save();
            UiText.Use(next);
            GetComponent<UiLocalizer>()?.Apply();
        }

        public void ToggleGearbox()
        {
            PlayerChoices.ManualGears = !PlayerChoices.ManualGears;
            PlayerChoices.Save();
            RefreshSettings();
        }

        public void ToggleDriftHelp()
        {
            PlayerChoices.DriftHelp = !PlayerChoices.DriftHelp;
            PlayerChoices.Save();
            RefreshSettings();
        }

        public void OnSteerSensitivityChanged(float value)
        {
            TouchControlState.SteerSensitivity01 = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SensitivityKey, TouchControlState.SteerSensitivity01);
            PlayerPrefs.Save();
        }

        private void Start()
        {
            if (router == null)
            {
                router = FindFirstObjectByType<DriveInputRouter>();
            }

            LoadSensitivity();

            // Unpausing here is only right when nothing else is going to pause. With a start screen in
            // the scene, that screen has already called SetPaused(true) from its Awake — which always
            // runs before any Start — and unpausing over the top of it would drop the player straight
            // into the world with the menu still drawn on it.
            if (startScreen == null || startScreen.Finished)
            {
                SetPaused(false);
            }

            RefreshSettings();
        }

        private void LoadSensitivity()
        {
            float value = TouchControlState.DefaultSensitivity;

            if (PlayerPrefs.HasKey(SensitivityKey))
            {
                value = PlayerPrefs.GetFloat(SensitivityKey);
            }
            else if (PlayerPrefs.HasKey(LegacyTiltRangeKey))
            {
                // Degrees of roll ran the other way round: a narrow range is a sharp setting.
                value = Mathf.InverseLerp(
                    TiltInput.WidestRange, TiltInput.NarrowestRange,
                    PlayerPrefs.GetFloat(LegacyTiltRangeKey));

                PlayerPrefs.SetFloat(SensitivityKey, value);
                PlayerPrefs.DeleteKey(LegacyTiltRangeKey);
                PlayerPrefs.Save();
            }

            TouchControlState.SteerSensitivity01 = Mathf.Clamp01(value);

            if (sensitivitySlider != null)
            {
                sensitivitySlider.SetValueWithoutNotify(TouchControlState.SteerSensitivity01);
            }
        }

        public void RefreshSettings()
        {
            if (router != null)
            {
                Write(steeringLabel, UiText.Of(SteeringNames[(int)router.Steering]));
                Write(pedalLabel, UiText.Of(PedalNames[(int)router.Pedals]));
            }

            Write(leftHandedLabel, OnOff(PlayerChoices.LeftHanded));
            Write(quietHudLabel, OnOff(PlayerChoices.QuietHud));
            Write(languageLabel, UiText.Of("English"));

            if (gearboxLabel != null)
            {
                gearboxLabel.text = UiText.Of(PlayerChoices.ManualGears ? "Manual" : "Automatic");
            }

            if (driftHelpLabel != null)
            {
                driftHelpLabel.text = OnOff(PlayerChoices.DriftHelp);
            }

            // Only offer to recalibrate the thing that can be calibrated.
            if (recalibrateButton != null && router != null)
            {
                recalibrateButton.SetActive(router.Steering == SteeringMethod.Tilt);
            }

            RefreshAudio();
        }

        /// <summary>
        /// Puts the saved volumes on the sound page's sliders.
        ///
        /// <para><b>Without notifying</b>, which is the whole reason this is a method rather than
        /// an assignment: a slider written normally raises <c>onValueChanged</c>, so seeding it
        /// from the saved value would call the handler, which saves — harmless here, and exactly
        /// the shape of bug that writes a default over a player's choice the first time somebody
        /// adds a clamp. The tilt sensitivity slider beside it is seeded the same way.</para>
        /// </summary>
        private void RefreshAudio()
        {
            masterVolumeSlider?.SetValueWithoutNotify(PlayerChoices.MasterVolume);
            vehicleVolumeSlider?.SetValueWithoutNotify(PlayerChoices.VehicleVolume);
            interfaceVolumeSlider?.SetValueWithoutNotify(PlayerChoices.InterfaceVolume);
            musicVolumeSlider?.SetValueWithoutNotify(PlayerChoices.MusicVolume);

            seatHeightSlider?.SetValueWithoutNotify(PlayerChoices.SeatHeight);
            seatLensSlider?.SetValueWithoutNotify(PlayerChoices.SeatLens);
            Write(frameRateLabel, OnOff(PlayerChoices.HoldFrameRate));

            if (ghostLabel != null)
            {
                ghostLabel.text = OnOff(PlayerChoices.Ghost);
            }

            Write(raceMusicLabel, OnOff(PlayerChoices.RaceMusic));

            if (hapticsLabel != null)
            {
                hapticsLabel.text = OnOff(PlayerChoices.Haptics);
            }
        }
    }
}
