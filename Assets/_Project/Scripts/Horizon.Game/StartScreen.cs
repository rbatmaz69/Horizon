using Horizon.Atmosphere;
using Horizon.Core;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The screen the game opens on: which car, what colour, where to begin, at what hour, in what
    /// weather, with which controls and how much world drawn.
    ///
    /// <para><b>It previews rather than describes.</b> Every choice is applied to the real world the
    /// moment it is tapped — the car changes shape behind the panel, the sun moves, tapping a place
    /// teleports there and brings the camera with it. The alternative is a menu of words followed by a
    /// surprise, and this game is about how a place looks; asking someone to pick dusk from a slider
    /// they cannot see the effect of is asking the wrong question.</para>
    ///
    /// <para><b>Why the world loads before the screen can do anything.</b> The car does not exist until
    /// <c>GameBootstrap</c> has finished its additive load, so this starts as a panel over an empty
    /// scene and is handed the vehicle by <see cref="OnWorldReady"/> a frame or two later. Everything
    /// that touches the world is behind that call.</para>
    ///
    /// <para><b>And why <c>Time.timeScale</c> is zero but not from the beginning.</b> Pausing during the
    /// load would stop <c>WorldStreamingDriver</c>, which counts down on <c>Time.deltaTime</c> — the
    /// world behind the panel would never stream in. So the pause is applied here in <c>Awake</c>, which
    /// stops the <i>vehicle</i> (all of it lives in <c>FixedUpdate</c>) while leaving the coroutine that
    /// is loading the world to run on unscaled frames. A pleasant side effect: with the clock stopped,
    /// the hour the player picks is exactly the hour they drive off into.</para>
    /// </summary>
    public sealed class StartScreen : MonoBehaviour
    {
        [SerializeField] private PauseMenu pauseMenu;
        [SerializeField] private MenuPanels panels;
        [SerializeField] private QualityDirector quality;

        [Tooltip("Opaque sheet behind the menu pages, covering the world while the start screen is up. "
               + "Switched off when the player drives away, and never shown again — the pause menu is "
               + "deliberately see-through so you keep your bearings.")]
        [SerializeField] private GameObject backdrop;

        [Tooltip("The free camera, borrowed to orbit the parked car while the menu is up.")]
        [SerializeField] private PhotoMode showcase;

        [Tooltip("The sheet that covers a teleport. Cut through when the player picks a different "
               + "place, and when they hand over to the drive.")]
        [SerializeField] private ScreenFade fade;

        [Header("Garage")]
        [Tooltip("Row backgrounds on the car page, tinted to show which one is chosen.")]
        [SerializeField] private Image[] carRows = new Image[0];

        [Tooltip("Swatches on the paint page.")]
        [SerializeField] private Image[] paintSwatches = new Image[0];

        [Tooltip("What each paint is called. Written by the setup tool from CarPaintPalette, which is "
               + "editor-only and so cannot be asked.")]
        [SerializeField] private string[] paintNames = new string[0];

        [Tooltip("Row backgrounds on the place page.")]
        [SerializeField] private Image[] placeRows = new Image[0];

        [Tooltip("The place page's scrolling list, so the chosen place can be brought into view. Null "
               + "on a menu built before there were enough places to need one.")]
        [SerializeField] private ScrollRect placeList;

        [SerializeField] private Image[] weatherRows = new Image[0];
        [SerializeField] private Image[] qualityRows = new Image[0];

        [Header("Labels")]
        [SerializeField] private Text carLabel;
        [SerializeField] private Text paintLabel;
        [SerializeField] private Text placeLabel;
        [SerializeField] private Text weatherLabel;
        [SerializeField] private Text qualityLabel;
        [SerializeField] private GarageScreen garage;

        [Header("Selection tint")]
        [SerializeField] private Color selectedTint = new Color(0.86f, 0.36f, 0.17f, 0.92f);
        [SerializeField] private Color unselectedTint = new Color(1f, 1f, 1f, 0.30f);

        /// <summary>
        /// True once the player has driven off. <see cref="PauseMenu.Start"/> reads it to decide whether
        /// it is allowed to unpause — see the note there.
        /// </summary>
        public bool Finished { get; private set; }

        private VehicleBodySet bodySet;
        private TimeOfDayController timeOfDay;
        private ChaseCamera chaseCamera;
        private bool worldReady;

        private void Awake()
        {
            // In Awake, not Start, and that is the whole ordering argument: every Awake runs before any
            // Start, so this is guaranteed to be in place before PauseMenu.Start asks whether it may
            // unpause. Nothing depends on script execution order.
            Finished = false;

            if (pauseMenu == null)
            {
                pauseMenu = GetComponent<PauseMenu>();
            }

            if (panels == null)
            {
                panels = GetComponent<MenuPanels>();
            }

            pauseMenu?.SetPaused(true);

            if (backdrop != null)
            {
                backdrop.SetActive(true);
            }
        }

        private void Start()
        {
            // Always the front page, whoever the player is. Opening a first-timer on the garage was a
            // nice idea that produced a dead end — see MenuPanels.home — and even with that fixed it is
            // the wrong first impression: the first thing a menu should show is the way out of it.
            CareerBook.Settle();
            panels?.SetHome(CareerBook.State.Begun ? MenuPage.Start : MenuPage.CarChoice);
            panels?.Show(CareerBook.State.Begun ? MenuPage.Start : MenuPage.CarChoice);

            RefreshAll();

            // <b>The car goes to the chosen place now rather than at Drive.</b> It has always been moved
            // there eventually, and SelectPlace has always moved it the moment a different one is
            // picked — so the only state that was ever wrong was the first: the screen opened on
            // whatever corner of the world the saved scene happened to be parked in. Applying it here
            // makes the start screen a preview of the choice rather than a menu in front of one.
            ApplyPlace();

            // And the camera orbits it. The rig is handed back by PauseMenu.SetPaused the moment
            // anything resumes, which includes Drive — see the note on the flag.
            showcase?.SetActive(true, useControls: false);
        }

        /// <summary>
        /// Called by <c>GameBootstrap.WireUpWorld</c> once the world scene is loaded and the camera is
        /// bound. Applies everything the player chose last time, so the panel is sitting over the world
        /// as they left it rather than over a default one.
        /// </summary>
        public void OnWorldReady(VehicleController vehicle)
        {
            worldReady = true;

            if (vehicle != null)
            {
                bodySet = vehicle.GetComponent<VehicleBodySet>();
            }

            timeOfDay = FindFirstObjectByType<TimeOfDayController>();
            chaseCamera = FindFirstObjectByType<ChaseCamera>();

            // Again here as well as from WorldStreamingDriver.Start: the two are not ordered against
            // each other, and both are idempotent. See QualityDirector.ApplyToWorld.
            quality?.ApplyToWorld();

            ApplyCar();
            ApplyConditions();
            ApplyPlace();

            RefreshAll();
        }

        // --- The choices. Each one applies immediately and remembers itself.

        public void SelectCar(int index)
        {
            // Something still to be earned is put on to be looked at, and is taken off again with the garage.
            if (!CareerBook.IsOpen(GiftKind.Car, index))
            {
                tryCar = index;
                ApplyCar();
                RefreshAll();
                return;
            }

            tryCar = tryPaint = tryRim = tryCabin = -1;
            CareerBook.Drive(index);
            ApplyCar();

            // Saved here rather than left to Drive, for the reason PauseMenu.SetTime already gives:
            // there is no leaving event on a phone, where the way out of a game is to stop looking at
            // it. Drive runs once at the start of a session, so a car or a colour chosen from the pause
            // menu afterwards was applied, shown as chosen, and forgotten by the next launch.
            PlayerChoices.Save();

            RefreshAll();
        }

        public void SelectRim(int index)
        {
            if (tryCar >= 0 || !CareerBook.IsOpen(GiftKind.Rim, index))
            {
                tryRim = index;
                bodySet?.SetRim(index);
                RefreshAll();
                return;
            }

            tryRim = -1;
            PlayerChoices.Rim = index;
            CareerBook.Wear(GiftKind.Rim, index);
            bodySet?.SetRim(index);
            PlayerChoices.Save();
            RefreshAll();
        }

        /// <summary>
        /// Shows the car dressed in something that has not been paid for, or in its own things again. Only what is
        /// seen changes: the car is not set down anew, so it can follow a finger on a slider.
        /// </summary>
        public void TryLook(CarLook look)
        {
            tryLook = look;
            if (bodySet == null)
            {
                return;
            }

            bodySet.Wear(look ?? CareerBook.LookOf(CareerBook.CarOf(ShownCar(bodySet.BodyCount))));
            if (shownIn != null)
            {
                shownIn.Show(bodySet);
            }
        }

        private CarLook tryLook;

        /// <summary>The garage page is up. Its own camera takes over from the one on the front page.</summary>
        public void OpenGarage(GarageStage stage)
        {
            if (stage == null || bodySet == null)
            {
                return;
            }

            fade?.Cut();
            showcase?.SetActive(false);
            stage.Enter(bodySet);
            shownIn = stage;
            RefreshAll();
        }

        public void CloseGarage(GarageStage stage)
        {
            if (stage == null || !stage.Active)
            {
                return;
            }

            shownIn = null;
            fade?.Cut();
            if (tryLook != null)
            {
                tryLook = null;
                ApplyCar();
            }

            if (tryCar >= 0 || tryPaint >= 0 || tryRim >= 0 || tryCabin >= 0)
            {
                tryCar = tryPaint = tryRim = tryCabin = -1;
                ApplyCar();
                RefreshAll();
            }

            stage.Leave();
            if (!Finished)
            {
                showcase?.SetActive(true, useControls: false);
            }
        }

        private GarageStage shownIn;

        // What is on the car only to be looked at. Never saved, and never sent to anybody else.
        private int tryCar = -1;
        private int tryPaint = -1;
        private int tryRim = -1;
        private int tryCabin = -1;

        [SerializeField] private Image[] cabinRows = new Image[0];

        private int ShownCabin => tryCabin >= 0 ? tryCabin : PlayerChoices.Cabin;

        /// <summary>What the inside is covered in. To be seen from the driver's seat.</summary>
        public void SelectCabin(int index)
        {
            // On a car that is only being looked at, everything else is only looked at too.
            bool trial = tryCar >= 0 || !CareerBook.IsOpen(GiftKind.Cabin, index);
            tryCabin = trial ? index : -1;
            if (!trial)
            {
                PlayerChoices.Cabin = index;
                CareerBook.Wear(GiftKind.Cabin, index);
                PlayerChoices.Save();
            }

            Cockpit.Cover(ShownCabin);
            RefreshAll();
        }

        private int ShownCar(int count) => tryCar >= 0 && tryCar < count ? tryCar : PlayerChoices.CarIn(count);

        private int ShownPaint(int count) =>
            tryPaint >= 0 && tryPaint < count ? tryPaint : PlayerChoices.PaintIn(count);

        private int ShownRim => tryRim >= 0 ? tryRim : PlayerChoices.Rim;

        private static void Dim(Image[] rows, GiftKind kind)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] != null && rows[i].TryGetComponent(out CanvasGroup group))
                {
                    group.alpha = !CareerBook.IsOpen(kind, i) ? 0.4f : 1f;
                }
            }
        }

        public void SelectPaint(int index)
        {
            if (tryCar >= 0 || !CareerBook.IsOpen(GiftKind.Paint, index))
            {
                tryPaint = index;
                Repaint();
                RefreshAll();
                return;
            }

            tryPaint = -1;
            PlayerChoices.Paint = index;
            CareerBook.Wear(GiftKind.Paint, index);

            Repaint();

            // See SelectCar. This one is also the only choice on the pause menu that does not move the
            // car: a repaint mid-drive leaves you exactly where you were, which is why it is safe to
            // offer there at all.
            PlayerChoices.Save();

            RefreshAll();
        }

        /// <summary>The colour alone. The look goes on again as well, because a mixed colour in it lies over every paint.</summary>
        private void Repaint()
        {
            if (bodySet != null)
            {
                bodySet.Dresser?.Take(LookShown(ShownCar(bodySet.BodyCount)));
                bodySet.SetPaint(ShownPaint(bodySet.PaintCount));
            }
        }

        private CarLook LookShown(int car)
        {
            CarLook look = tryLook ?? (tryCar >= 0 ? null : CareerBook.LookOf(CareerBook.CarOf(car)));
            if (tryLook == null && tryPaint >= 0 && look != null)
            {
                look.Custom = -1;
            }

            return look;
        }

        public void SelectPlace(int index)
        {
            // A different place is a different part of the world, so it gets the cut a respawn gets.
            // Choosing a car or a colour deliberately does not: what you want to see there is the car
            // you just chose, standing where it already was.
            fade?.Cut();

            PlayerChoices.Spawn = index;
            ApplyPlace();
            RefreshAll();
        }

        public void SelectWeather(int index)
        {
            // A guest's sky belongs to the host. The button is not interactable while that is true, so
            // this is belt and braces — but the alternative is one wiring mistake away from a guest
            // being able to change the weather for one frame, until the next roster packet puts it
            // back, which reads as the menu being broken rather than as the room working.
            if (pauseMenu != null && pauseMenu.ConditionsLocked)
            {
                return;
            }

            pauseMenu?.SetWeather(index);
            RefreshAll();
        }

        public void SelectQuality(int index)
        {
            PlayerChoices.Quality = (QualityPreset)Mathf.Clamp(
                index, (int)QualityPreset.Low, (int)QualityPreset.High);

            if (quality != null)
            {
                quality.Apply(PlayerChoices.Quality);
                quality.ApplyToWorld();
            }

            PlayerChoices.Save();
            RefreshAll();
        }

        /// <summary>
        /// Hands over. Everything has already been applied as it was chosen, so this only has to write
        /// the choices down, put the camera behind the car and let the world run.
        /// </summary>
        public void Drive()
        {
            PlayerChoices.WeatherForNow = null;
            Depart(-1, null, null);
        }

        /// <summary>
        /// Sets off from a given place, hour and sky without making any of them the player's own choice.
        /// </summary>
        public void DriveFrom(int place, float? hours, WeatherPreset? weather)
        {
            PlayerChoices.WeatherForNow = weather;
            Depart(place, hours, weather);
        }

        private void Depart(int place, float? hours, WeatherPreset? weather)
        {
            fade?.Cut();
            PlayerChoices.Save();

            // Defensively, in case the world arrived after the last selection was made — which it can,
            // on a slow first load where the player is tapping before OnWorldReady has fired.
            // Before the car is placed, so the rig is live and SnapToTarget inside ApplyPlace lands on
            // the car rather than on a camera still being flown round where it used to be.
            showcase?.SetActive(false);

            ApplyCar();
            if (place < 0)
            {
                ApplyConditions();
                ApplyPlace();
            }
            else
            {
                if (hours.HasValue && timeOfDay != null)
                {
                    timeOfDay.TimeOfDayHours = hours.Value;
                    timeOfDay.Overcast = PlayerChoices.OvercastFor(weather ?? PlayerChoices.WeatherNow);
                    timeOfDay.Apply();
                }

                pauseMenu?.MoveTo(place);
                chaseCamera?.SnapToTarget();
            }

            Finished = true;

            // The sheet comes down here and stays down for the session. Pausing later shows the same
            // pages over the living world, which is what a pause menu should do — you want to see where
            // you left the car.
            if (backdrop != null)
            {
                backdrop.SetActive(false);
            }

            // Hand the fallback over to the pause menu, or the first Back after pausing would take the
            // player to a start screen that is no longer the screen they are on.
            panels?.SetHome(MenuPage.Paused);

            pauseMenu?.Resume();
        }

        // --- Applying.

        private void ApplyCar()
        {
            if (bodySet == null)
            {
                return;
            }

            int car = ShownCar(bodySet.BodyCount);
            CarLook look = LookShown(car);
            bodySet.Dresser?.Take(look);
            ExhaustSmoke.NitroColour = CarLook.FlameColours[look != null ? look.Of[CarLook.Flame] : 0];
            bodySet.Select(car, ShownPaint(bodySet.PaintCount), CareerBook.ConfigOf(car, bodySet.ConfigOf(car)));
            FitBottle(car);
            bodySet.SetRim(ShownRim);
            Cockpit.Cover(ShownCabin);

            // Before ApplyPlace, which snaps the rig to the new framing rather than gliding into it.
            float stood = standing;
            standing = VehicleController.RideHeightOf(bodySet.GetComponent<VehicleController>().Config);
            Bounds hull = bodySet.ActiveHull;
            chaseCamera?.SetBodyExtent(-hull.min.z, hull.max.y, hull.size.y);
            chaseCamera?.SetMounts(bodySet.ActiveBonnetView, bodySet.ActiveDriverView);

            // Put the car back down properly after a body swap: Select has just changed the collider,
            // the mass and the centre of mass, and a taller shell would otherwise start the next
            // physics step with its sills inside the road.
            if (!Finished)
            {
                ApplyPlace();
                return;
            }

            // Changed in the middle of a drive: the car stays where it is and is moved by as much as the new one
            // stands higher or lower. No more than that: a slider calls this at every step with the clock stopped,
            // and what is added each time adds up.
            Transform place = bodySet.transform;
            if (place.up.y > 0.6f)
            {
                place.GetComponent<VehicleController>().Teleport(
                    place.position + place.up * (standing - stood), place.rotation);
                return;
            }

            Vector3 flat = Vector3.ProjectOnPlane(place.forward, Vector3.up);
            place.GetComponent<VehicleController>().Teleport(
                place.position + Vector3.up * 0.5f,
                flat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flat, Vector3.up) : place.rotation);
        }

        /// <summary>How high the origin of the car now on the road stands over it.</summary>
        private float standing;

        private void FitBottle(int car)
        {
            if (!bodySet.TryGetComponent(out NitroSystem nitro))
            {
                return;
            }

            Horizon.Career.OwnedCar owned = CareerBook.CarOf(car);
            CarTuning.Bottle(owned?.Fitted, owned != null ? CareerBook.SettingsOf(owned) : null,
                out float size, out float strength);
            nitro.Size = size;
            nitro.Strength = strength;
        }

        /// <summary>What stands between the player and whatever is on the car only to be looked at.</summary>
        public Horizon.Career.Lock ShownLock =>
            tryCar >= 0 ? CareerBook.LockOf(GiftKind.Car, tryCar)
            : tryPaint >= 0 ? CareerBook.LockOf(GiftKind.Paint, tryPaint)
            : tryRim >= 0 ? CareerBook.LockOf(GiftKind.Rim, tryRim)
            : tryCabin >= 0 ? CareerBook.LockOf(GiftKind.Cabin, tryCabin) : default;

        /// <summary>The car on the turntable that is not owned yet, or -1.</summary>
        public int CarOnTrial => tryCar;

        /// <summary>Buys the car on the turntable, or takes the one the journal owes.</summary>
        public void TakeShownCar()
        {
            int car = tryCar;
            if (car < 0 || !Horizon.Career.CareerRules.TakeCar(CareerBook.State, car, PlayerChoices.VisitedCount))
            {
                return;
            }

            CareerBook.Commit();
            Notices.Post(string.Format(UiText.Of("New in your garage: {0}"), UiText.Of(bodySet.NameOf(car))));
            int paint = tryPaint, rim = tryRim, cabin = tryCabin;
            SelectCar(car);

            // It is bought as it was looked at, as far as that is to be had.
            if (paint >= 0 && CareerBook.IsOpen(GiftKind.Paint, paint))
            {
                SelectPaint(paint);
            }

            if (rim >= 0 && CareerBook.IsOpen(GiftKind.Rim, rim))
            {
                SelectRim(rim);
            }

            if (cabin >= 0 && CareerBook.IsOpen(GiftKind.Cabin, cabin))
            {
                SelectCabin(cabin);
            }
        }

        /// <summary>Shows a car nobody owns yet, for the page the career begins on.</summary>
        public void LookAt(int car)
        {
            tryCar = car;
            tryPaint = car % 5;
            ApplyCar();
            RefreshAll();
        }

        /// <summary>The parts on the car have changed: it is built again and set down again.</summary>
        public void Refit()
        {
            ApplyCar();
            RefreshAll();
        }

        /// <summary>Out of the menu and onto a grid. The race places the car, the hour and the sky.</summary>
        public void EnterRace()
        {
            tryCar = tryPaint = tryRim = tryCabin = -1;
            tryLook = null;
            showcase?.SetActive(false);
            ApplyCar();
            Finished = true;
            if (backdrop != null)
            {
                backdrop.SetActive(false);
            }

            panels?.SetHome(MenuPage.Paused);
        }

        private void ApplyPlace()
        {
            if (pauseMenu == null || pauseMenu.SpawnPoints == null)
            {
                return;
            }

            pauseMenu.MoveTo(PlayerChoices.SpawnIn(pauseMenu.SpawnPoints.Count));
            chaseCamera?.SnapToTarget();
        }

        private void ApplyConditions()
        {
            if (timeOfDay == null)
            {
                return;
            }

            timeOfDay.TimeOfDayHours = Mathf.Repeat(PlayerChoices.Hours, 24f);
            timeOfDay.Overcast = PlayerChoices.OvercastFor(PlayerChoices.WeatherNow);
            timeOfDay.Apply();
        }

        // --- Showing which one is chosen.

        /// <summary>For the preview, where nothing has ever looked for a car.</summary>
        public void ShowFor(VehicleBodySet set)
        {
            bodySet = set;
            RefreshAll();
        }

        public void RefreshAll()
        {
            if (bodySet != null)
            {
                if (shownIn != null)
                {
                    shownIn.Show(bodySet);
                }

                if (garage != null)
                {
                    garage.Describe(bodySet);
                    garage.ShowLock(ShownLock, tryCar >= 0);
                }
            }

            int cars = bodySet != null ? bodySet.BodyCount : carRows.Length;
            int paints = bodySet != null ? bodySet.PaintCount : paintSwatches.Length;
            int places = pauseMenu?.SpawnPoints != null ? pauseMenu.SpawnPoints.Count : placeRows.Length;

            Dim(carRows, GiftKind.Car);
            Dim(paintSwatches, GiftKind.Paint);
            Dim(cabinRows, GiftKind.Cabin);
            Highlight(cabinRows, ShownCabin);
            Highlight(carRows, ShownCar(cars));
            Highlight(placeRows, PlayerChoices.SpawnIn(places));
            Highlight(weatherRows, PlayerChoices.WeatherButton);
            Highlight(qualityRows, (int)PlayerChoices.Quality);

            // The paint swatches carry their own colour, so tinting them to show selection would repaint
            // them. They get an outline instead — see MenuUiSetup — and that outline is the child.
            int chosenPaint = ShownPaint(paints);
            for (int i = 0; i < paintSwatches.Length; i++)
            {
                if (paintSwatches[i] == null || paintSwatches[i].transform.childCount == 0)
                {
                    continue;
                }

                paintSwatches[i].transform.GetChild(0).gameObject.SetActive(i == chosenPaint);
            }

            SetText(carLabel, bodySet != null ? UiText.Of(bodySet.NameOf(PlayerChoices.CarIn(cars))) : "—");
            SetText(paintLabel, chosenPaint < paintNames.Length ? UiText.Of(paintNames[chosenPaint]) : "—");
            SetText(placeLabel, NameOfPlace(PlayerChoices.SpawnIn(places)));
            SetText(weatherLabel, UiText.Of(PlayerChoices.WeatherNames[PlayerChoices.WeatherButton]));
            SetText(qualityLabel, UiText.Of(PlayerChoices.QualityNames[(int)PlayerChoices.Quality]));

            ShowChosenPlace();
        }

        /// <summary>
        /// Scrolls the place list so the chosen place is on the screen.
        ///
        /// <para><b>Because the list is longer than the window it is seen through.</b> A player whose
        /// last start was the ninth place opens the page, sees the first six, and none of them is
        /// highlighted — which reads as "nothing is selected" rather than as "scroll down". The
        /// highlight has to be where the eye lands.</para>
        ///
        /// <para>Public and wired to the two buttons that open the page, as well as being called from
        /// <see cref="RefreshAll"/>. The page is hidden when the screen first refreshes, and a
        /// <c>ScrollRect</c> whose content has never been laid out has nothing to scroll — so doing it
        /// only once, early, does it to a list of height zero.</para>
        ///
        /// <para>The layout is forced first for the same reason: the page is activated and this runs in
        /// the same frame, before the canvas update that the content size fitter lives in.</para>
        ///
        /// <para>Position is set in the list's own normalised terms rather than by moving the content,
        /// so it stays right whatever the row height and the row count turn out to be. Unity measures
        /// vertical position from the bottom, which is why the fraction is subtracted from one.</para>
        /// </summary>
        public void ShowChosenPlace()
        {
            if (placeList == null || placeList.content == null || placeRows.Length < 2)
            {
                return;
            }

            int places = pauseMenu?.SpawnPoints != null ? pauseMenu.SpawnPoints.Count : placeRows.Length;
            int chosen = PlayerChoices.SpawnIn(places);

            LayoutRebuilder.ForceRebuildLayoutImmediate(placeList.content);

            float span = Mathf.Max(1f, placeRows.Length - 1f);
            placeList.verticalNormalizedPosition = 1f - Mathf.Clamp01(chosen / span);
        }

        private string NameOfPlace(int index)
        {
            var places = pauseMenu?.SpawnPoints;
            return places != null && index >= 0 && index < places.Count ? places[index].Name : "—";
        }

        private void Highlight(Image[] rows, int selected)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] != null)
                {
                    rows[i].color = i == selected ? selectedTint : unselectedTint;
                }
            }
        }

        private static void SetText(Text label, string value)
        {
            if (label != null)
            {
                label.text = value;
            }
        }

        /// <summary>
        /// Whether the world has arrived. Exposed for the debug overlay, which is the only thing that
        /// has any business asking.
        /// </summary>
        public bool WorldReady => worldReady;
    }
}
