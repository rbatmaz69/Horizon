# Horizon

An Android driving game: free driving through a beautiful open world, and a racing career in it.

## Concept

The player steers a vehicle freely through a large, contiguous open world. Free driving has no fixed
goal and no time limit: the relaxed atmosphere of *Alto's Odyssey* or *Art of Rally*. Beside it stands
a career with a visible ladder: fifty driver levels, ninety events, twelve named rivals, eighteen cars
to earn, to tune and to dress. **Neither may spoil the other.** Nobody is made to race, nothing is lost
by losing, there is no real money and nothing to wait for, and whatever is still locked is shown with
exactly what it asks for.

## World & environments

One seamless world made of zones that flow into each other:

- **Mountain passes** — winding serpentines, elevation change, wide vistas, fog/clouds at altitude
- **Cities** — denser building, traffic, lights and intersections, streets with distinct character
  (old town, modern skyline, suburbs)
- **Country roads** — gently curving roads through fields, forests, small villages
- **Highway** — straight fast sections with traffic, bridges, tunnels

Transitions between zones must feel seamless, so the world reads as one whole.

## Gameplay

- Free driving with no forced objective, and races whenever the player wants one
- Realistic but *accessible* handling — not arcade, not a hardcore simulation
- Day/night cycle and dynamic weather (sunsets, rain, fog) for mood
- Points of interest / viewpoints where the player can stop and enjoy the view
- A career: events, bosses, credits, tuning and looks. See *The career* and *Racing*

## Visual style

Warm, inviting low-poly / stylized. Must perform on mobile yet feel atmospheric and beautiful —
the reference points are *Alto's Odyssey*, *Monument Valley*, *Journey*. Flat-shaded geometry,
strong silhouettes, colour and light doing the heavy lifting rather than texture detail.

---

# Working conventions

## Tech stack

- **Unity 6** (`6000.7.1f1`), **URP**, C#, target **Android** (ARM64, IL2CPP)
- Packages: `com.unity.inputsystem` (Active Input Handling = *Input System Package*),
  `com.unity.splines`, later `com.unity.adaptiveperformance`
- Language for everything — docs, identifiers, commit messages — is **English**

## Guiding principle: feel before beauty

The vehicle and camera get tuned on a grey plane before scenery exists. If driving does not feel
good, no amount of art will fix it. When in doubt, spend the effort on handling and camera.

## Module layout

`Assets/_Project/Scripts/` — one assembly definition per module. **Dependencies point one way only:**

```
Horizon.Core           no dependencies (utilities, ChaseCamera)
Horizon.Input          -> Unity.InputSystem
Horizon.Vehicle        -> Horizon.Core, Horizon.Input (via IDriveInput only)
Horizon.World          -> Horizon.Core
Horizon.World.Splines  -> Horizon.World, Unity.Splines (optional, see below)
Horizon.Atmosphere     -> Horizon.Core
Horizon.Music          no dependencies, not even the engine (the tunes and what plays them)
Horizon.Net            no dependencies (the wire, the LAN transport, a room's race)
Horizon.Career         no dependencies, not even the engine (levels, credits, events, the save file)
Horizon.Racing         -> Core, Career, Input, Vehicle, World (courses, racing line, rivals, rules)
Horizon.Updates        no dependencies (GitHub release feed)
Horizon.Game           -> everything (leaf assembly: scene wiring, debug overlay)
Horizon.EditorTools    -> everything (Editor platform only)
Horizon.Bench          -> everything but the editor tools (compiled in the editor only)
```

Optional package integrations get their own assembly with a `defineConstraints` entry, so the
assembly is skipped entirely when the package is absent rather than erroring on an unresolvable
reference. `Horizon.World.Splines` is the pattern — copy it for any future optional dependency.
Never add an optional package's assembly to a core module's `references`.

**`Horizon.Bench` is the one runtime assembly that never ships, and the reason it exists is that the
handling bench had never once run.** It holds `HandlingBenchRunner`, the Play-mode half of `Tools >
Horizon > Measure Handling`. That runner used to live in `Horizon.EditorTools`, and Unity will not
attach a MonoBehaviour from an Editor-only assembly in Play mode: `AddComponent` leaves an empty
GameObject behind and logs *"Can't add script behaviour … because it is an editor script"*. In the
editor and in a batch run alike, the bench entered Play mode, made its object, found nothing on it, and
waited for a car that was never placed — the batch run spinning at seven thousand frames a second with
the clock never turned up. No report was ever written, which is why none was ever committed. The
history is unambiguous about it: `Horizon.EditorTools` has been Editor-only since its first commit on
2026-08-08, and the runner went straight into it the day the bench was written, 2026-09-02, and never
left. So any claim of tuning *against* the bench describes a measurement that could not have been taken
— `VehicleController`'s tyre-relaxation note says exactly that, and was written twenty-three minutes
after the bench. The fix is the same `defineConstraints` shape as the optional packages above, pointed
at `UNITY_EDITOR` rather than at a package: a runtime assembly Unity is willing to attach, compiled out
of every player. It was proved on a throwaway behaviour first — attached in batch Play mode, `Start`
ran, `FixedUpdate` ticked at 50 Hz — before the runner was moved. Put any future Play-mode rig that
must not ship here.

Never add a reference that points back down this list. If a lower module needs something from a
higher one, that is a signal to introduce an interface in the lower module and wire the
implementation from `Horizon.Game`. `DriveInput.Current` in `Horizon.Input` is the existing
example of this pattern — follow it rather than inventing a new one.

## Content layout

`Assets/_Project/` holds everything we author (the underscore sorts it above imported packages):
`Art/`, `Audio/`, `Prefabs/`, `Scenes/`, `Settings/`, `Scripts/`.

## Authoring Unity assets

Scenes, prefabs, `ScriptableObject` instances and URP assets are GUID-linked YAML — do **not**
hand-write them. Everything the prototype needs is constructed from code by
`Tools > Horizon > Rebuild Prototype Scene` (`Horizon.EditorTools/PrototypeSetup.cs`).
When the prototype scene needs to change, change that tool and re-run it. Keeps setup
reproducible and reviewable in git.

## Input

The four control schemes read their devices directly (`Keyboard.current`, `GravitySensor.current`,
`Touchscreen.current`) rather than going through an `.inputactions` asset. There is no asset to wire
up, and nothing is generated. Introduce an `.inputactions` asset when — and only when — we need
rebinding or non-driving UI navigation; those files are plain JSON and safe to edit by hand.

Sensors are **disabled by default** in the Input System. `InputSystem.EnableDevice(...)` is required
or they read zero, which looks like a broken scheme rather than a missing call.

## Scenes

Two scenes, and the split is deliberate. `Bootstrap.unity` carries only what must survive a zone
change — input router, frame-rate policy, debug overlay — and therefore has **no camera and no
geometry**; opened on its own it looks empty, and that is correct. `World_MountainPass.unity` holds
the road, terrain, sun and car, and is loaded additively at runtime by `GameBootstrap`.

Adding the city or the highway later means another world scene loaded the same way, not restructuring
Bootstrap. `GameBootstrap` skips its additive load when the scene is already open in the editor, so
working with both scenes open behaves the same as a clean Play.

## Data-driven tuning

Tunables live in `ScriptableObject` configs (`VehicleConfig`, `TimeOfDayProfile`), not in
component fields. A new vehicle should be a new asset, not new code. Configs can be edited while
in Play mode and the changes persist — that is the intended tuning loop.

## Performance budget (mid-range Android, 60 fps)

- Forward renderer, SRP Batcher on, GPU instancing on, no static batching (see *What the app weighs*)
- Baked lightmaps + light probes; realtime shadows from the sun only, tight cascade distance
- Post: tonemapping + colour grading always; bloom on Balanced/High only; no realtime reflections, no
  motion blur — see *The frame* for what this specified for years without existing
- **This line used to say "no SSAO", and it was describing the wrong renderer.** SSAO existed the whole
  time, on `PC_Renderer`, which is what the editor runs and the phone never does — so the pictures had
  ambient occlusion and the build did not, in a world whose shared shader writes `occlusion = 1` and
  which bakes no GI at all. `Mobile_Renderer_AO` is a second renderer on the mobile asset and
  `QualityDirector` points the camera at it on **High only**, because a camera choosing a renderer is a
  scene-side call while `ScriptableRendererFeature.SetActive` writes `m_Active` on an asset — the
  working-tree hazard this file keeps naming. It is configured *after* opaques from the depth copy,
  which is the one arrangement whose cost does not scale with geometry: the depth-normals prepass the
  PC renderer uses is a second pass over every triangle in the frame, and geometry is what this budget
  is short of. **It also ran at half resolution with the cheapest normal reconstruction**, and a throwaway
  probe through this asset showed what that does: half-resolution occlusion from normals rebuilt out
  of a 0.8-scaled depth buffer draws dotted, blocky shading along every crease of a car a metre from
  the lens. It is full resolution, high reconstruction and the high blur now; all three are per-pixel
  costs, and none of them scales with triangles. **Its cost is the only number in this area that has
  not been measured** — the frames below say what it looks like, not what it costs. That needs a
  device. The build prints every renderer and its features for both assets, and for an ambient
  occlusion feature every number on it
- **That change was made for the wrong reason, kept for the right one, and did not fix the thing that
  was reported.** The car had been reported pixelated on High in the editor and the report was
  dismissed, on the argument that the editor runs `PC_RPAsset` rather than this asset. That argument
  is true — measured again: build target Android, quality level `PC`, one renderer, so the AO column
  moves nothing in the editor and High and Balanced are the same picture there. **It is also not an
  argument about the report.** Which asset the *editor* selects says nothing about which one the
  person driving had selected, and a bug report is not a claim about a project setting. The three
  things that were changed were all real and none of them was the fault
- **What the fault was: `Samples` at `Low` — four taps — over a `Radius` of 0.55 m, composited after
  opaques at `Intensity` 0.5.** After-opaque is a flat multiply over the *finished* frame, so the
  occlusion darkened bodywork standing in full sunlight, and `DirectLightingStrength` — the one knob
  that exists to stop exactly that — is **inert** in this mode; it is only read on the in-shader path.
  Four taps at half a metre is the dither. On a low-poly hull, normals rebuilt from depth are wrong at
  every facet boundary, which is why it hugged the wing struts and the arches. 8 taps, 0.25 m and 0.28
  now: on the mobile asset, Balanced to High moved 12.3 % of the frame before and 6.0 % after, and
  what is left lands on tree feet, bushes and lamp rims rather than on the boot lid
- **After-opaque stays, and the reason is the world's own shader.** `HorizonVertexTint` declares no
  `_SCREEN_SPACE_OCCLUSION` and writes `occlusion = 1`, so with the composite off the occlusion would
  reach the cars — which are URP/Lit — and nothing else in the world, which is the opposite of what it
  is for. URP would also want a depth prepass over every triangle to run it before opaques, which is
  the cost this arrangement exists to avoid
- **And it is switched off on High, pending a device, because 0.8.4 would not start on the phone.**
  The app died right after the Unity splash, on a player whose saved preset is High. This column is
  the only rendering change in those 45 commits that is new, Android-only and gated on exactly that
  preset: `Mobile_Renderer_AO` did not exist in 0.8.3, `Mobile_RPAsset` carried one renderer there
  and two after, and the second composites SSAO *after opaques* from a depth source on an asset with
  `m_RequireDepthTexture: 0`, through renderers with `m_UseNativeRenderPass: 1`. That is the kind of
  arrangement that kills a tile-GPU driver rather than logging a C# exception, and the sequence fits —
  the preset is applied before the first frame, so a player on High never reaches a menu to escape it.
  **It is a suspicion and not a measurement, which is the whole reason it is one boolean**: nothing
  else is reverted, so the next build answers a single question. If it starts, this was it; if it
  still dies, this was not, and that is worth as much. What was eliminated first, and how: the player
  settings are identical to 0.8.3 bar the version number; the quality settings carry no semantic
  change at all; `Bootstrap` gained four C# components and C# logs rather than killing a process; all
  four JNI call sites are inside `try`/`catch` behind `#if UNITY_ANDROID`, and the multicast lock only
  runs when hosting; the manifest, the launch activity, the permissions and the native libraries are
  byte-identical in shape to 0.8.3; and the uncompressed data payload went from 1468 MB to 1475. One
  logcat would have replaced all of that, and the device was not available
- **For two commits nothing here could photograph it, and that is why it took a driver to find it.**
  Every preview camera is built with a bare `AddComponent<Camera>()` and renders through renderer 0,
  and the renderer that carries this is index 1 of an asset the editor is not even on.
  `DriverPreview_5_NoAmbientOcclusion` and `_6_AmbientOcclusion` are the pair, and taking them means
  switching the quality level and putting it back — a frame that only works when somebody has happened
  to flip a project setting by hand is not an instrument. **A build log naming a feature is not a
  build log reporting it**: `ScreenSpaceAmbientOcclusion` read identically in every build it was
  ruining the car in
- **MSAA is off, and this line used to say 2×.** That was true when it was written and stopped being
  true when the renderer went to `RenderScale 0.8`: MSAA there is antialiasing an image that is about to
  be bilinearly upscaled, and on a tile GPU 2× halves the tile and doubles the bins in a world that is
  geometry-bound rather than fill-bound. They are alternatives, not companions. `ValidatePostStack` prints
  MSAA, render scale and grading mode for both pipeline assets every build, so this line and
  `Mobile_RPAsset.asset` cannot silently disagree again
- **And for the life of the project that added up to no antialiasing at all, in a world made entirely of
  hard facet edges.** The bullet above is correct about MSAA and stops one step short: the camera was
  built with `AntialiasingMode.None` and a comment beside it saying the pipeline's MSAA was the cheap
  answer, which neither pipeline asset has ever provided. The answer is FXAA, on the camera, on
  Balanced and High — a fixed cost on the resolved buffer *after* the upscale, where MSAA's cost scales
  with the geometry that is the budget here. It is a `QualityDirector.Level` column beside `SunShadows`
  and it follows it exactly, because Low is the setting that has already given up on the frame looking
  finished in order to hold 30. `ValidatePostStack` prints the camera's mode beside the assets' now and
  warns when both come out at nothing
- **Every preview frame this project takes was 4× multisampled while the game had none.** Four hundred
  pictures were flattering the world on exactly the axis nobody was looking at, and a facet edge that
  crawls on a phone came back clean in all of them. `PreviewCapture` ties the treatment to what the
  frame is of: a world shot is FXAA at one sample, which is what Bootstrap's camera does, and a canvas
  shot keeps its multisampling because the HUD is composited after all of it
- **The shadow bias is not a shadow setting you may leave alone after moving the distance**, and this
  bullet is under the one below it for that reason. It is expressed in shadow-map *texels*, so widening
  the distance changes what it means in the world — and the two assets were carrying `0.1 / 0.5` and
  `1 / 1`, which is 0.78 / 3.90 cm against 12.70 / 12.70. The under-biased one is what the editor runs.
  See *The car in its own shadow*: it mottled the bodywork of the player's car in every frame of the
  game, was reported from the car, and appeared in no picture this project takes. The build prints both
  biases in world centimetres now
- **Shadow distance is 130 m, and it was 50 against a 600 m far plane.** Everything past a twelfth of
  the view had no shadow in it, which is most of every frame and most of why the middle distance read
  as flat. It is free: the cascade count stays at 1 and the map stays at 1024, so it is one wider
  orthographic projection rather than one more pass, and the whole cost is texel density — 4.9 cm per
  texel became 12.7, on a world whose smallest object is a 0.32 m sign post. A committed edit to the
  RP assets and deliberately not a runtime one, for the reason `QualityDirector` opens with; there is
  nothing to stage per preset anyway, because Low casts no sun shadows at all. The build prints the
  distance, the cascade count and the texel size for both assets
- **No per-frame GC allocation** in driving code. This is the usual cause of mobile stutter:
  cache arrays, avoid LINQ and `foreach` over interfaces in `Update`/`FixedUpdate`, never
  allocate in a physics step.
- Fog does double duty: atmosphere *and* draw-distance hiding. Cull distance should sit inside
  the fog wall.

## Audio

Sound is **synthesised in code**, not shipped as files — see `EngineAudio`. A generated harmonic stack
costs a few kilobytes of source instead of megabytes of APK, has no licensing question attached, and
maps directly onto revs. Keep it that way for engine and tyre noise. Recorded audio is worth it
only for things synthesis genuinely cannot do (music, ambience with real character).

There is deliberately **no wind layer**. One existed, driven by speed, and it put a whoosh over the
engine on every acceleration — see the note on `EngineAudio` for why the obvious variations on it are
worse rather than better.

**And there is deliberately no ambient world audio either, which is the second time that has been
decided here.** A full one was built and removed: wind rising with altitude, water at a shore, birds
in a wood by day and insects in the low country at night, driven by a canopy field baked from the
trees the world had actually planted, by the distance to the nearest body of water, and by the clock.
It was removed after being driven, for two reasons given from the car. Wind and water **together**
were simply irritating — two broadband beds under an engine, however carefully they were separated
from each other. And **birdsong with no bird anywhere in the frame did not read as a place; it read
as a notification arriving.** That second one is the more useful of the two, and it generalises: a
sound with no visible source in a game with a 600 m far plane and no animals in it has nothing to
attach itself to, so the ear files it under "the device", not "the world".

**The rule that comes out of it: this is a driving game and the car is the subject, so anything in
the mix that is not the car is competing with it.** The first wind layer was deleted for masking the
engine; this one was deleted for standing beside it as a second thing to listen to. What conveys the
world is what the car does *in* it — which is exactly why the one part of that work the player liked
was the surface under the tyres, and why that is where the effort went instead. If ambient sound ever
comes back it has to arrive through the car, or be attached to something the driver can see they are
passing.

**Every measurement in that work was correct, and not one of them was the question.** The build check
walked all 75 km of road and found three real faults — a canopy normalisation that put birds on 88 %
of every road, a water range that left the Meerenge corniche hearing the strait on 27 % of a road
whose entire character is running beside it, and a coast road at 0 % that turned out to be 399 m from
the nearest water and correct. A second check measured the synthesised clips and found a fourth: the
wind was a whistle, because a two-pole resonator's gain goes as 1/(1 − r²) and 0.9955 is a gain of a
hundred and eleven, so the moan drowned its own hiss and normalisation finished the job. All four
were found by measurement and by nothing else, exactly as intended — and the feature still had to go.
**A check tells you whether a thing is what you said it was. It can never tell you whether it should
exist.** The only instrument for that is driving it.

Generated loops must close, or the loop point clicks. `EngineSynth` filters round a circle; noise beds get
their tail crossfaded into the head instead.

### What a car sounds like

- **`EngineSynth` builds each voice twice, for low and for high revs, and `EngineAudio` crossfades on revs.** One clip
  played faster moves the pipe's own note along with the firing, which is the sound of a sped-up recording.
- **An engine fires at about two fifths of its real rate at the redline.** It was a fifth, which no phone speaker can
  play: every car was a diesel on one. `IdlePitch` and `RedlinePitch` are multiples of `EngineFundamentalHz`.
- **A pulse train pushes one way, and that push has to come out before anything is measured or shaped.** Left in, it was
  counted as loudness and flattened one half of the wave.
- **It runs on a worker thread** (`RebuildClips`), and uses no Unity type, so it can be measured with `dotnet` alone.
- A held throttle draws the engine back by a third over some seconds. That is the drone at idle and at a cruise.
- Tyres ask each wheel what it is on. They used to squeal on grass.
- **The tunnel is one `AudioReverbZone` round the car** and not a filter on one engine voice, which left the loaded engine
  dry. `VehicleCover.Enclosure` says whether it is a bridge, a gallery or a bore.

`Tools > Horizon > Write Sound Samples` puts nine seconds of every car and every tune by day and by night into
`Logs/sound`, and says how loud they are.

### Music

The one sound here that is not the car. It steps back while the engine works, there is a silence of eighteen to forty
seconds after every tune, and nought on its slider stops the thread.

- **The tunes are written down in `MusicTheme`, one per region and one for Hochstadt**: two phrases, their chords, the
  instruments. `MusicPlayer` draws the order of the phrases, who plays them and what is under them. Dice do not write tunes.
- **It is worked out while it plays**, a few seconds ahead, on a thread of its own. No file, no megabyte, no allocation.
- A new place fades the old tune after six seconds there. A new hour waits for the tune to end.
- `MusicPlaces` marks every road each two hundred metres. `MusicPlace` is baked there as a number: append only.

## Physics

Vehicle uses a **custom raycast-wheel model** on a single `Rigidbody`, deliberately not
`WheelCollider`. All forces are applied in `FixedUpdate` via `AddForceAtPosition`. Note Unity 6
renamed `Rigidbody.velocity` → `linearVelocity` and `drag`/`angularDrag` →
`linearDamping`/`angularDamping`.

Anti-roll bars and speed-dependent downforce are **not optional** — without them the car flips
on the first hairpin.

**Every car stands on its reference car's track, and the centre of mass came down with it.** A car
tips at `track / (2 × CoM height)`, and each one here is held at about 80 % of that by its grip, so
narrowing a track on its own would have put the fast cars past it. Each `CenterOfMass.y` was scaled by
the track's own ratio instead, which keeps the tipping point and the lateral load transfer — and so
every grip figure — exactly where they were; the build's `tips at` lines and the bench's Rollover table
both say so. Roll stiffness goes as track squared, so each `AntiRollStiffness` came up to
`travel × ((k/2 + K/travel) / r − k/2)` to hold the lean. **What does change is left to be driven
rather than tuned away:** fore-and-aft load transfer goes as height over a wheelbase that did not move,
so braking and power shift less weight than they did, and a narrower hull turns and rolls with less
inertia.

## The rev counter

`InstrumentCluster` draws the dial in the top-right corner — the only screen corner nothing else
owns. **Its face is built from the car rather than printed on it.** The ten engines redline anywhere
between 4200 and 8000 rpm, so full scale is the car's own redline rounded up to the next thousand,
the tick labels are written from that, and the red zone starts at the real redline. It re-runs
whenever `VehicleController.Config` is a different object, because `SetConfig` raises no event and
the garage changes car while the game is running.

The needle reads **absolute rpm over full scale**, not the idle-rebased fraction `EngineAudio.Revs`
exposes. That fraction is zero at idle, which is right for a pitch curve and wrong for a dial: a real
tacho sits just above zero when the engine is running, and `EngineRpm` is held at idle whenever the
engine is running. The one case where it is not is an empty tank — see the fuel section — and there
the needle falling all the way to the stop is the point rather than an exception.

Text in a HUD allocates. `label.text = $"{speed:0}"` makes a string every frame the number changes,
which above walking pace is most of them — so the numbers come out of a prebuilt table and are
assigned only when the integer moves. Anything else added to this dial has to do the same.

## Fuel

`FuelTank` lives in `Horizon.Vehicle` because an empty tank has to cut the throttle, and throttle is
consumed inside `VehicleController`. It burns from **work done**, not from a speed table: power is
`EngineTorqueNm × rpm`, so speed, revs and driving style all fall out of one expression instead of
three. `EngineTorqueNm` is published by the controller rather than recomputed — and is cleared on the
three paths that make no torque (mid-shift, on the limiter, off the throttle), or the tank bills the
driver for work they can hear the engine is not doing.

**The burn is scaled by 5, and the number is not a taste.** Honest physics gives a 55-litre tank
about 750 km against a world twenty-five kilometres wide, so at 1 the stations would be scenery. The
world's own clock looks like the obvious reference — `DayLengthMinutes` is 24, so the sun runs at
60 — but 60 does not work for fuel: burn rises with the *cube* of speed through the drag term, so a
compression that is brisk at a cruise is savage flat out, and a tank emptied in ninety seconds.

**20 was the first answer and it was also wrong, in the way worth remembering.** It was calibrated
against a steady 100 km/h, where it gave a comfortable twenty-two minutes — but holding 100 km/h asks
about eight per cent of the engine, and nobody plays this way. Half throttle at 3000 rpm burns five
times as much and emptied a tank in **four minutes**. Calibrate against the driving style the game
actually gets, not against the one that is easy to compute. At 5 that is about 17 minutes, 8 flat
out, and an hour and a half if genuinely cruised; the gentle-to-hard spread is left as the physics
has it, because that spread is the feature. Distance is not compressed, so any l/100 km figure
derived from this would read five times too high — which is why the dial shows a level and nothing on
screen prints that number.

**The tank is never saved, and does not need to be.** Every run begins by placing the car
(`StartScreen.Drive` → `ApplyPlace` → `PauseMenu.MoveTo`), and placing the car fills it. Respawn does
the same, because a respawn that leaves you unable to move is not a recovery.

**A station has to be findable, and three separate things had to be right before it was.** Its sign
face and its canopy luminaires are on a submesh of their own with a plain bright material and no
`TownLights` registration, because every `LitGroup` swaps between a day material and a night one and
these are the two things on a forecourt that look the same at noon as at midnight. Sharing the lit
slot painted them `M_Lane` — road asphalt — all day, since that is what `LitGroup.Lamps` uses so a
street lamp's pool of light can vanish into the carriageway. The board is also *broadside* to the
road: `AddBox`'s half-length runs along its `forward` argument, and getting that the wrong way round
presents a 16 cm edge to the only person who will ever read it. And an advance sign stands 250 m
back, because the totem at the entrance only helps somebody who has already arrived.

**The forecourt says what to do.** Painted aisles between the pump islands — laid-on geometry at the
motorway merge's 2 cm lift, legitimate here only because the slab has no camber, which is the trap
`08aba1f` had to unpick on the town streets. And a line at the top of the screen: pull up, stop,
refuelling, full. `FillingStations` tells them apart with a **rectangle** against the slab's own axes,
not a radius — a circle big enough to hold a 52 × 34 m slab reaches the carriageway, and would prompt
every car that drove past.

A station is a `RoadFeatureKind.FuelStation` on a course, beside the tunnels and the viewpoints —
never a scene object. It is the only feature kind with a `Side`, because the motorway's two
carriageways are one course. Its pad is fed into `MountainField` **before the field is built**; do
that after and the apron comes out perfectly flat, hovering over a hillside, with nothing complaining.
`ValidateFuelStations` measures the longest stretch without a pump and warns past 6 km — it caught a
6.2 km run on the eastbound carriageway on the first build, which is why the motorway services are
paired.

`Tools > Horizon > Render Fuel Station Preview` photographs all of them from the road, day and night,
on the approach past the advance sign, and from under the canopy. **Every fault this feature has had
was found in those pictures and by nothing else** — bushes growing through a forecourt, a lit soffit
that was 240 square metres of pure white over the driver's head, a canopy with no underside at all
(what looked like a dark ceiling was sky), a sign painted with asphalt, and a sign turned edge-on.
The build reported none of them. Look at the pictures.

## The boost gauge

A third dial in the top-right cluster, above the fuel gauge, and it is not there at all on six of the
ten cars.

**The number it draws already existed, and it is not modelled twice.** `EngineAudio` has held plenum
pressure since the turbo arrived — exhaust energy above `TurboSpoolRevs` times throttle, built at
`TurboSpoolRate` and collapsing at four times it — and spent it on a whistle and a dump valve and
nothing else. It is `EngineAudio.Boost01` now. A boost model in the drivetrain or in `Horizon.Game`
would have been a second opinion about one thing, which `UpdateTurbo`'s own comment already forbids:
the needle and the whistle are the same number, so a dial claiming the turbo is on song cannot
disagree with an engine that sounds like it is not. It is **already smoothed**, so the gauge adds none
of its own — unlike the tacho, which needs it because `EngineRpm` steps at 50 Hz. A second chase here
would be lag the car does not have, and collapse is four times as fast as build precisely so that a
lift reads as a lift.

**`VehicleConfig.IsTurbocharged` is one test, because two would have hidden six instruments or shown
four.** `UpdateTurbo` decided it inline from `TurboWhistle` and `BlowOffLevel`, and the gauge asks the
same question to decide whether to exist at all. The Van and the Offroader are what make the obvious
spelling wrong — turbocharged diesels with no throttle plate to shut, so they carry a whistle and no
valve.

**Three states, and all three have to be tellable apart.** No turbocharger is the dial being gone; a
turbo fitted but off boost is the needle on the stop with a white compressor; on boost is the needle
out and the compressor lit in the accent orange. The middle one is what a gauge that only lit up would
lose, and the hole below the spool point is most of the character of a big single turbo — it is
something you should be able to watch.

**It is built active and hidden at run time, never the other way round.** `HudPreviewRenderer`
photographs a saved scene in which no `Update` has run, so anything the build leaves inactive is
invisible in every picture this project takes of its own HUD — and the default car is the naturally
aspirated Fastback. An instrument that no frame can show is exactly the failure the preview tools
exist to catch.

**The first size was 100 units, and the arithmetic was the trap.** 100 + 30 + 170 = 300 made the
column of small dials span the rev counter exactly, top edge to top edge and bottom to bottom — an
answer so tidy it looked like the answer. The picture came back with a compressor that was a smudge,
tick marks that had vanished, and a dial narrower than the one beneath it reading as a stray bauble
rather than as the top of a stack. **A layout can square up on paper and still not be an instrument.**
Both are 170 now and the column overhangs the tacho by 70 at the bottom, which is better: the
alignment that matters is the one at the top, where the eye starts, and equal widths are what make two
circles a column instead of two circles.

**The compressor is solid where the brake disc is a ring, and that is the whole reason the symbol
works.** Those two are the pair most at risk of collapsing into one shape — both are round things with
something off the side — and a wall thickness is not a difference anybody reads at forty units. A blob
with a pinhole against a donut with a hub are opposites at any size. The outlet duct is drawn well
*inside* the housing rather than tangent to its rim: three attempts had it touching, and each came
apart the same way when shrunk, into a spot in the bottom corner with no visible connection to
anything.

Three marks against the fuel dial's five, and it is the only thing on the two faces that differs.
Identically sized dials one above the other need something to tell them apart before the symbol is
read, and a count survives being glanced at. Five would say nothing here anyway: a boost scale has no
quarters worth naming.

**And the picture could not answer the question until it was taught to.** Both small dials place
their own marks on the first frame they get, and `HudPreviewRenderer` photographs a saved scene in
which no `Update` has ever run — so every mark sat stacked at the centre of its dial under the
needle's hub, and both faces came out as a bare ring with a needle across it. The fuel gauge had
been photographed that way for builds, unnoticed, because the dial is correct in the running game.
`FuelGauge.LayOutFace` and `BoostGauge.LayOutFace` are public for the tool to call, which is the
argument `MapGraphic.SetView` and `Minimap.ForwardBias` already make: the alternative is the tool
carrying its own copy of where a mark goes. **The rev counter is deliberately left bare** — its face
is built from the car and there is no car in that scene, so laying it out would mean choosing a
redline, and a picture that invents its subject is worse than one that admits it has none.

`Tools > Horizon > Render HUD Preview` is where every fault above was found. The build reported none
of them, and each build it said nothing about was otherwise clean.

## The Meerenge

The road on from the Ebental is two courses — `KalkgratCourse` climbs a ridge, bores through it and
drops down the Steilufer; `MeerengeCourse` runs the coast, crosses a strait on a suspension bridge and
carries on up the far shore. Twelve kilometres, which is half again what the world had.

**Nothing in this world is revealed from more than about half a kilometre, and the leg was designed as
if it were.** The Kalkgrattunnel was built as a shutter: 280 m of rock, and then the strait, the far
shore and the towers arriving in one frame. The crossing is five kilometres from that portal, the
camera's far plane is 600 m and the fog wall stands inside it. The set-piece was impossible and the
build reported nothing — `WorldPreview_Strait_1_Portal` reported it. Any moment that depends on
distance has this problem. The sea arrives on the corniche and the bridge on the last corner before it.

**The coast road had no coast, and three separate things were hiding it.** This is the one worth
reading before touching any of it again.

- *Distance.* `WaterPlanner` lays a river's spine square to the deck of the bridge it is named for, so
  the strait's axis is fixed by the crossing. A coast road that wanders relative to that axis opens and
  closes its distance to the water by more than a kilometre over its length. Every heading on the
  corniche is held within about fifteen degrees of the channel's own.
- *Height.* Everything here takes its height from the roads, the strait's surface included, so a coast
  road at sea level gets a sea at road level. The descent stops on a shelf about fifty metres up
  instead of running down to the water, and `ChannelFreeboard` is 24 m rather than the 6 a river in a
  valley needs.
- *The bank, twice.* It is a smoothstep and therefore convex in its middle: with the road 300 m back
  and the bank 240 m wide, the line of sight to the waterline passed *below* the bank's own crown and
  the ground hid the water. The bank now reaches past the road. And nothing in this project had ever
  kept a plant off a **shore** — only out of the water — so every bank in the world came up wooded to
  the waterline. `VegetationShape.ShoreTreeClearing` is clamped per body by `MountainField.IsShore`,
  which is why one number reads as "no trees on a bank" for a 1200 m strait and a 70 m tarn alike.

**How steep a hillside comes out is set by the legs, not by the corners.** `MountainField` derives the
mountain from the road, so the slope between two stacked switchback legs is decided by how far apart
they are in plan. The pass turns at 20 m with 250 m legs and stacks them forty metres apart, which is
its 65 % face. The Steilufer keeps open corners — 38 to 70 m — and got its fall from shortening the
legs to 90–140 m. Open corners and a cliff are not the same knob.

`RoadFeatureKind.Suspension` is a kind of its own and `IsBridged` reports it alongside `Bridge`, because
every caller of that predicate is asking one question — is the ground under this stretch the road's
business — and for both the answer is no. The two differ in exactly one place: `BridgeBuilder` plants a
pier pair every forty metres, and a pier pair across a shipping channel is what the other kind exists to
avoid. `SuspensionBridgeBuilder` shares that one's girder and parapet rather than copying them; a deck
is a deck whatever is holding it up.

**The main span is 950 m and not the 1074 of the bridge it is named after, and that number comes from
the renderer.** Past about a kilometre between the towers there is no frame anywhere on the deck that
holds both of them, and a suspension bridge whose shape you cannot see is a road with railings.

The structure's dimensions live on `MeerengeCourse` and are passed to the builder as a
`SuspensionShape`, because three things have to agree about where a tower stands: the course, which puts
the anchorages on land by choosing the structure's length; the channel, whose half-width decides whether
the towers rise out of water or out of a field; and the builder. A constant in the builder would be a
fourth opinion, and the other three are the ones that go wrong silently.

The beacons and the cable beads are on a submesh with a plain bright material and **no `TownLights`
registration**, for the reason already recorded against the filling station signs. A bridge lit along
its cables is most of why anybody photographs one.

`ValidateSuspensionBridges` asks the four questions `ValidateBridges` cannot: is there water under it,
is there enough air over that water to be a shipping channel, does the cable stay above the parapet it
is holding up, and is the deck level. Each failure builds without complaint and shows only in a picture.

Beyond the water is `LandRegion.Anadolu` — warm ground, red earth, and half the trees cypresses (the
avenue's poplar mesh, scattered instead of planted in a row; a spire and a crown are still telling apart
at four pixels, which no ground colour can claim). It hangs off the **same road** as the corniche and
begins at the eastern anchorage, because what separates the two countries is 1250 m of bridge rather
than a different piece of tarmac — that is what `LandRegion.StartAlong` is for.

Traffic reaches it through `TrafficNetworkBuilder.OnwardRoad`: the trunk road runs into the country
road runs into the Kalkgrat runs into the Meerenge, four courses that are one drive, each joining the
previous at a node they share. Past two, chaining them as their own pairs of arguments stopped scaling.

**`CheckLanesFollowTheTrunkRoad` measured every trunk lane against the pass alone, which made it a
check that always failed** — thousands of samples "outside the carriageway" by kilometres, on roads
that were correct — and therefore one nobody would read when it caught the fault it exists for. It now
takes the nearest of every paved road.

The deck is lit: a lamp standard every 48 m and a bead on the cables every 26. Not decoration — it is
the one place in the world with no verge, no hedge and no horizon to judge position against, and at
the first spacing the night shot came back with four lights on a kilometre of cable.

**The side spans were a hundred and fifty metres of carriageway over an open hole, each.**
`BridgeBuilder` takes only `RoadFeatureKind.Bridge`, so a suspension span never got a pier; `AddHangers`
hung off the main cable, so it never reached outside the towers; and `MountainField` had meanwhile carved
its nine metres of headroom under the *whole* structure, both kinds being `IsBridged`. Two correct halves
and nothing between them. They now take piers from `BridgeBuilder.AddPiers` — which is why that takes a
stretch of course rather than a deck somebody already sampled — and hangers off the back-stay, and
`ValidateBridgeSupport` measures the longest bay of deck with nothing under or over it. That check walks
the list the builders fill rather than working out for itself where a pier belongs: a checker with its
own opinion agrees with the builder right up until one of them is wrong.

`AddPiers` also emitted **no pier at all** for any span under about sixty metres — `Max(1, span/40)` with a
loop over the interior. None of the three authored viaducts is short enough to have shown it.

**One lateral offset was doing the work of three, and it was sized for a cable.** Towers, cables,
hangers and anchor blocks all stood at `OuterHalfWidth + CableOffset` = 7.65 m: right for something half
a metre thick, and for a 4.5 m anchor block it put a seven-metre concrete wall two metres inside the
lane, on both sides, at the entrance and the exit. Six point three metres of clear width on a road that
is thirteen and a half wide. The deck is now `DeckOverhang` wider than the road on it — which is what a
suspension deck is — the towers stand in that margin, the anchor blocks have an axis of their own and sit
behind the abutments, and `AddFootways` lays the slab the widening opened up, without which the gap
between asphalt and parapet is a hole through the bridge. `ValidateSuspensionBridges` asks a fifth
question now: does any of this stand in the road it is carrying. Every other check in the build looks up,
down or along, and none of them looked across.

**Nothing at the edge of any road in this world used to be solid.** Guard rails, delineators, median
barrier, viaduct parapets and the crossing's — all built with `addCollider: false`, and a doc comment
above `BuildBridges` had been asserting the opposite for some time. A doc comment is not a test. They are
solid now, but **not against the mesh you can see**: a `MeshCollider` taken from a rail as drawn is a row
of re-entrant corners every four metres and the car catches on each of them, which is what the original
decision was really objecting to. `GuardRailBuilder.BuildCollision` walks the same `Plan` a second time
and sweeps a smooth wall along it; `BridgeBuilder.AddBarrier` does the same for a parapet. Both go in
through `CreateMeshObject`'s `collisionMesh`, which the tunnels have used since what you can see and what
you can hit first became different questions. Delineators stay soft — a post is a marker.

`Tools > Horizon > Render Strait Preview` photographs all of it, day and night. Every fault above was
found there and by nothing else — including the three above, which needed two shots that did not exist:
`_Entrance` and `_Exit` frame the gap between the anchor blocks, and `_SideSpan` looks under the deck.

## Anadolu

`YalikoyCourse` carries on from the Meerenge: the eastern cape, the bay behind it, the fishing village of
Yalıköy on its shore, and the climb into the dry hills over it. Six kilometres. The bridge now leads
somewhere; before this it ended eleven hundred metres later on a falling straight in the middle of a
hillside, and a threshold with nothing behind it is a long piece of road.

**The bay is not the strait, and they are kept a cape apart.** A `Sea` *sets* the ground under it while
the Boğaz, a corridor river, only caps it — two of them over the same water fight, and the loser leaves a
step across the middle of it. The tunnel through the cape is the only place on this road with water on
neither hand, which is what it is for.

**The seafront is dead straight, and that is structural rather than styling.** Yalıköy hangs off the
driving road, the way Talheim hangs off the pass, so town-local space folds wherever that road bends
towards the town more tightly than the town is deep — `LimitAcross` caps a town at 0.65·R, and 300 m of
`Inland` needs 462 m of radius. The bend *leaving* the village is 520 m and has 120 m of straight in front
of it for exactly that reason; at 240 m `ValidateTownMapping` reported the along-axis squeezed to 0.29.

**A fishing village has its quay against its road.** The first attempt put the waterline 40 m out and the
basin further again, which came back in the picture as a lane through a heath with a lighthouse on the
horizon: two hundred metres of flat dry scrub between the driver and the harbour. `ShoreOffset` and
`BasinAcross` came in together, and they are bound — the basin's landward rim has to clear the
carriageway, and `|BasinAcross| − ShoreOffset` has to stay under `BasinRadius` or the moles spring from
open water instead of from the beach.

**Water only exists where a terrain tile does, and the corridor is 200 m wide.** Without `bayBand` the
bay ran out a couple of hundred metres off the quay — inside the fog and inside the far plane, so it read
as a lagoon with an edge on it. Same fix the Westmeer and the strait already have, same reason.

**The bay has to arrive on a corner.** Running parallel to the front four hundred metres short of the
village keeps the road 270 m from a waterline that one ordinary rise then hides completely — which is what
the viewpoint's first picture was. The road comes in at an angle now and turns onto the front, so the
water arrives with the corner.

**And the layby may not look at the bridge.** It was called *Köprü Manzarası* and placed at the top of the
climb, four kilometres from the crossing against a 600 m far plane — the Kalkgrattunnel's lesson, on
course to be repeated. Moved to the end of the seafront and renamed, it looks back down the village, which
is 560 m and therefore actually there. A viewpoint on the climb has a second problem besides distance: the
mountain is derived from the roads, so the ground between a seafront and the track climbing away from it
is a shoulder, and a viewpoint behind that shoulder is a viewpoint of it.

`HarbourMeshes` was already world-agnostic — a `HarbourSite` is a centre, a radius and a landward vector —
so Yalıköy's harbour is Seeburg's, one climate over. What had to be generalised was `PrototypeSetup`'s
`BuildHarbour`, which had Seeburg's constants written into it.

**`CheckLanesFollowTheirStreets` was measuring Seeburg against Talheim.** The validator's town list had
two entries and the world had three; every Seeburg lane was being held to streets eight kilometres away
and reported as a car on the pavement — 3730 samples of correct road. Exactly the failure its own class
remarks describe, one town later. It now takes all four.

`Tools > Horizon > Render Anadolu Preview` photographs the leg, day and night. Every fault above came out
of those pictures.

## The Stadtfeld

`StadtfeldCourse` runs 3.7 km from Hochstadt's east gate back up to the Ebental, and it is the first
road here that exists for the shape of the network rather than for the ground it crosses. Before it
the world was a thirty-kilometre strand with two dead ends and one fork — the motorway interchange —
so the only decision a driver ever made was whether to turn round. It closes the loop
Talheim → pass → Ebental → Stadtfeld → Hochstadt → motorway, and everything east of the fork (the
Kalkgrat, the Meerenge, Yalıköy) becomes a branch off a ring instead of the far end of a corridor.

**The city's arterial is not a road, and a leg grafted onto its end would have started in a field.**
`HochstadtCourse` is never paved: `PrototypeSetup` builds it as `ArterialPath` and hands it straight
to `PrepareTown`, because a town's trunk road only has to be a coordinate frame and a height datum.
What is driven through Hochstadt is the boulevard in `HochstadtLayout`, which ends at a degree-one
node at `CityEnd` — 120 m short of where the arterial does, and those 120 m are bare datum for the
skirt rings. So the leg hangs off `HochstadtCourse.EastGatePoint` at `CityEnd`, and its first
instruction carries `HochstadtCourse.Grade` rather than a grade of its own, for the reason
`AutobahnCourse.MotorwayGradeAtJunction` gives. `HochstadtLayout`'s `BoulevardStart`/`BoulevardEnd`
were literal copies of `CityStart`/`CityEnd`; they now read the constants, because if those two ever
came apart the country road would arrive where the boulevard is not and nothing would say so.

**24 m over three kilometres is what decided the character.** Every other road here is defined by its
radii and each is the opposite of its neighbour — 20 m hairpins at 9.5 %, nothing under 150 m and
nothing over 3 %, 240–450 m sweepers at 6.6 %, nothing under 850 m. This one physically cannot be a
climb or a descent, so its interest is the profile instead: ordinary 260–320 m corners, and a road
that rises 25 m out of the city, drops 13, climbs 12, drops 10 and climbs 15 again, so a corner exit
is regularly over a rise. That is the Ebental's one crest — "the one genuinely demanding moment on an
otherwise open road" — stated for a whole leg, and it is the only character on the list that stands
being driven in both directions, which the closing side of a ring will be. **No distant set-piece:**
the first crest stands 25 m over Hochstadt and the city is still 2 km away, which is the
Kalkgrattunnel's mistake exactly. The city arrives in the last few hundred metres or not at all.

**Two branches of a fork must agree in *height* while they are close, not merely get apart.** They
have to be close — that is what a fork is — and `MountainField` gives every road a shelf 80 m wide
and a coarse grid reaching 250 m, so near the mouth the two shelves are one whatever the plan says.
The rule that matters is therefore the vertical: 1.1 m apart at 44 m of separation, under 3 m at
100 m. `AutobahnCourse.MergeOffset` records what the alternative looks like — a five-metre ridge
standing through a carriageway. `ForkDeflection` is 32° because below about 29° the two roads are
still inside each other's coarse grid after 500 m, and because the honest bearing to Hochstadt is
only 20° off the Ebental's own, at which angle the junction reads as a road that widens.

**`RoadCourseBuilder.ConnectTo` has a failure mode that reports success.** It takes the shortest of
four Dubins families and `TurnBy` deliberately goes the long way round rather than crossing zero, so
when the authored road above ends in a pose the target does not suit, the shortest family that exists
can be one that turns through 300°. That is a full loop of carriageway in the middle of a country
road: geometrically exact, arriving on the target to the millimetre, logging nothing, and validating
cleanly. It is 359 m here; at four degrees more or less on the corner out of the city it is 2200, and
no radius between 220 and 380 m rescues it. `StadtfeldCourse.ConnectLimit` is the guard, and the
corner is 122° because that sits in the middle of a four-degree plateau rather than on its edge.

The fork is marked on the **Ebental**, 200 m before its end, because `AddJunction` wants straight and
level track and the Kalkgrat's own first instruction climbs at 1.6 % and carries a forecourt. Only two
courses therefore have to agree about it, and `KalkgratCourse` is untouched. The `Ebenkopf` viewpoint
that stood at the Ebental's end is gone: it existed because the road stopped there, and it does not.

`TrunkForkBuilder` lays the mouth — the class three doc comments had been asserting the existence of
for some time. It is a flared throat in the **branch's** frame, because the only line through a fork
that is not already paved is the one turning off; the surface is projected onto the trunk's local
plane at the mouth and blended to the branch's own over one verge width, which is what makes
`AddJunction`'s straight-and-level rule load-bearing rather than advisory. Laid on at
`MotorwayMergeBuilder.Lift` for the reason recorded there. Unmarked, for the reason
`StreetJunctionBuilder.AppendTrunkMouth` gives.

**Traffic uses it now, and the ring is what it is for.** This paragraph used to say the opposite —
`TrafficNetworkBuilder`'s `OnwardRoad` is a chain and a car choosing at a fork needs a node with three
edges — so the leg was drawn, driveable and empty while traffic ran Ebental → Kalkgrat and back. See
*Traffic that can choose*: it took a cut in the Ebental's lane pair at `ForkAlong`, a node there, and
this road's own pair ending on Hochstadt's east gate.

`TrafficRouteValidator`'s `trunkRoads` gained an entry, and the way it gained one matters: Yalıköy's
street network was reaching for `trunkRoads[trunkRoads.Length - 1]`, so appending would have repointed
the whole village onto a road eight kilometres away and reported every lane in it as a car on the
pavement — the same failure this file has already had twice. The path is a named local now.

`Tools > Horizon > Render Stadtfeld Preview` photographs the leg day and night. `_10_ForkPlan` is the
acceptance shot: it is the only frame anywhere that would show a ridge standing between the two
branches of the fork.

## The Weissjoch

`WeissjochCourse` leaves the motorway's western leg at median 1078 m and climbs thirteen kilometres to
a col at **906 m**. Before it the whole world topped out at 196 m and the tree line sat at 160, so only
the top thirty-six metres of anything was above the trees. It is the first winter here, the first
region that decides anything by altitude, and the only road built as a dead end on purpose — the
descent is the drive back.

**The road is the mountain, and that is not a figure of speech.** `MountainField` averages road samples
inside `CoarseReach` (250 m), takes the nearest sample's height verbatim beyond that, and clamps the
boundary value at the edge of its grid; terrain exists only inside a 200 m corridor. There is no ground
anywhere in this world that the roads did not put there. A high pass with long traverses out into open
country therefore does not make a mountain — it makes a **plateau in the sky** at its own height, with
no valley beneath it and no summit above it. Altitude is only visible where a *lower* leg runs within a
couple of hundred metres of a higher one. The climb is one compact stack for that reason and not a
tour, and the first plan for it — three stacks joined by long traverses — was wrong for exactly this.

**The stack advances north, so the face looks south at the motorway.** The ground is steep only *along*
the direction the stack advances; across it the field clamps to leg height and goes flat. That grain is
the mountain's one free decision, and pointing it at the road that leads there means the wall is
visible from the carriageway.

**Hairpins are 176° with a 4° leg sweep, and the two summing to 180 is the whole point.** The pass uses
170 and 14, which sums to 184: it over-rotates four degrees a corner and alternates so the error
cancels over a pair, which is what fans its switchbacks around the summit. Fanning costs advance —
measured over this table, 170/14 spreads the stack 2273 m for the same climb and gives a 39 % face,
while 176/4 spreads it 1850 m and gives 48 %. A mountain is the steeper of those. Face steepness is
`(leg × grade + hairpin arc × 4 %) / (2 × radius)` and it scales without limit, so the stack is
deliberately *wider* than the pass's: 26–36 m hairpins against its 20, because 927 m in the pass's own
40 m footprint would be vertical.

**Length is not a choice.** Legs stay at or under the world's steepest 9.5 %, which gives about 8.5 %
effective once the flattened hairpins are counted, so 938 m of climb costs thirteen kilometres. Four
stages — 420 m legs at 8 %, then 360 at 9 %, then 300 at 9.5 %, then 240 — and the **tree line at 460 m
lands on the top of stage B and the snow line at 650 m on the top of stage C**, so the stages are four
places rather than one corner told twenty-eight times.

**The tree line used to be a fraction of the Passhöhe, and that had to change.**
`VegetationContext.ClimbFraction` normalises elevation against `MountainPassCourse` alone and
`TreeLineHeight` is 0.82 of that span. A mountain four times higher elsewhere clamps to 1 and comes out
**bare rock from the valley floor up**. Stretching the axis to cover both is worse: it would move the
world's tree line past 700 m and wood the pass to its own summit. So `LandRegion` may now carry an
**absolute** `TreeLineElevation` and `SnowLineElevation`, and `VegetationBuilder.ClimbAt` maps a region
that has them onto the same 0..1 axis with its tree line landing exactly on `TreeLineHeight`. Every
constant tuned against that axis — the snag band, the shrink-towards-the-line ramp, `BroadleafBelow`,
the boulder test, the shrub thinning — keeps meaning what it meant; only the elevation it means it at
moves. **The build log must still say "Tree line around 160 m" after any change here.** If it moved,
the axis leaked and the vegetation of the entire world moved with it.

`ScatterShrubs` was given the region for the first time, and only so it can read that line — shrub
appearance is still nobody's business but the shape's.

**Snow is a fourth colour in a comparison the tile builder was already making**, on the one shared
vertex-tinted material, in the slot the shoreline's sand occupies: no material, no draw call, no
vertices, for nine hundred metres of mountain. Two things make it read as snow rather than as paint.
It is **skipped on steep faces**, so the flanks between stacked legs come out bare rock with snow lying
either side of them — uniform white above a height is a cake. And the line is **jittered** by one noise
lookup, because a snow line laid on flat is a contour drawn round a mountain, which is what a map does
and not what weather does. `Snow line: N terrain triangles tinted snow` is in the build log, and it
**warns when nothing comes out** — a winter region with no snow in it builds and validates exactly like
one that works.

**Two pumps and nothing between them, and `ValidateFuelStations` warns about it correctly.** A forecourt
has to be poured flat and plants a level shelf a whole verge width around itself; there is no such
ground on eleven kilometres of switchback, which is the same reason the pass's second station is at its
foot rather than its summit. The col's pad sits 240 m of run-out clear of the last hairpin, because the
pass records a summit platform dropping twenty metres of ground onto the carriageway below it.

**The viewpoint at the col looks down its own road.** Nine hundred metres of altitude buys nothing you
can see: the valley is far outside the 600 m far plane with the fog wall inside it. What is within half
a kilometre is the last four hairpins, directly underneath. This is the Kalkgrattunnel's lesson and
this was the likeliest place in the project to repeat it.

The bore and the avalanche gallery each get **a traverse of their own**, and the arithmetic is why: a
stage-C leg is 300 m of which the straight halves are 143 m each, while a 190 m bore with 60 m of
approach at either end needs 310. `TunnelBuilder` also sweeps its massif 40 m to each side, which the
26–36 m hairpins here clear comfortably where the pass's 20 m ones barely do.

**Traffic drives the climb and joins the motorway at its foot.** `TrafficNetworkBuilder` takes a list of
`Interchange`s now, and this is the second one. Nobody turns *off* the motorway here: the ramp points the way the
traffic goes, so a car leaving it would have to turn round on it. The cars going uphill come into being on the climb.

**The mountain is not visible from the motorway, and the stack was turned for nothing.** Its grain was
aimed south so the wall would face the road that leads to it; the frame taken to check that came back
as flat forest, twice, once yawed straight at the massif. Nine hundred metres of altitude buys no
silhouette from six hundred metres away when the far plane is six hundred and the fog wall is inside
it: the base is at the limit and the summit is 1750 m of slant range. This is the third time the same
lesson has been paid for here — the Kalkgrattunnel's reveal, Köprü Manzarası, and now this — and it is
the first time it was written into a plan as a risk *and then walked into anyway*. The Weissjoch
reveals itself by being climbed. Nothing else was ever going to work, and the orientation is kept only
because it costs nothing.

`Tools > Horizon > Render Weissjoch Preview` photographs the climb day and night. `_2_Valley` and
`_10_Above` are the two that carry it: from the valley floor it reads as arriving at the foot of
something big, and from above the three bands — forest, rock, snow — are unmistakable.

**`_8_Face` does not work yet and is left in deliberately.** It exists to answer the one question the
build cannot — whether the ground between two stacked legs reads as a mountainside or as a staircase of
flat shelves, which `MountainField` produces just as quietly — and three attempts at the camera failed
to frame it: first into the uphill cutting, then over the top of the leg below, then at a downhill face
so deep in its own shadow that terrain and background are the same grey. **So that question is open.**
It is worth more as a frame that admits it than as one quietly deleted.

## The Weissjochring

A closed circuit on the shoulder below the col: **14.6 km**, 810 m down to 560 and back, and the first
road here that is driven for its own sake rather than to get somewhere. It is also the first closed
loop in the project and the longest single piece of road in the world.

**A circuit with a real enclosed area cannot exist here, and that decided the shape before anything
else.** `TerrainShape.CorridorWidth` is 200 m — ground exists only that far from a road — so an oval,
or anything shaped like a modern Grand Prix track, has a hole a kilometre across in the middle of it
and nothing in the build says so. So the lap folds: **six rungs running across the mountain, a
hairpin's own diameter apart, with a long straight down one side joining the two loose ends.** The
furthest point inside the whole loop is **192 m** from tarmac against that 200 m corridor, which
`ValidateInfieldCoverage` measures — and that check exists because a hole in an infield is near no road
at all, so every other check in this build is blind to it.

**A circuit is a footprint, not a line, and that is a placement problem nothing here had before.**
Every other road is positioned relative to the one it leaves, which is safe for a leg carrying on from
somewhere — a leg cannot double back over a world it has not reached yet. This one can. Placed 360 m
off the col it ran its rungs two kilometres south at 810 m, straight over `MountainPassCourse` a
hundred metres above sea level, and the build reported **terrain standing 674 m above the asphalt at
1709 points of the pass**. Note where that was reported: against the road that was there first.
`ValidateRoadClearance` on the circuit itself said nothing. `LineAcross` is now measured against every
other road's plan bounds, and it costs nothing — the footprint lands inside the world's existing
bounds in both axes, so the coarse height grid does not grow.

**A level pad reaches a quarter of a kilometre past its own rim.** The paddock apron went in at a 190 m
radius pushed 150 m towards the ladder, and level samples behave exactly like road samples: the coarse
field averages them out to `CoarseReach`. The build reported terrain **162 m above the asphalt at 699
points** on a rung that ran through the disc. It is 120 m now and centred on the main straight, where
it is levelling ground the carriageway had already levelled — the same rule the forecourts follow,
which is that a pad plants a whole verge width of level ground around itself and has to be given room
for it.

**A clearance breach reported on one road can be another road's fault, and the distance along says
nothing about it.** The access road's closing solve ended 340 m from the pit mouth facing 58° away
from it — two poses that close with a 260 m turning circle is exactly the case `Close` warns about, and
the shortest Dubins family that existed came out **1935 m long**. The road built at 3546 m instead of
1700, looped back through the circuit, and put a carriageway at 810 m within eighty metres of a rung at
649. What the build said was *terrain standing 183 m above the asphalt at 312 points of the
Weissjochring* — a complaint about the circuit, caused by the road that joins it, with nothing anywhere
naming the culprit. `ValidateRoadClearance` now prints the world position as well as the distance
along, because a distance says where to look on this road and a position is what lets the cause be
found on another.

**The fold is also what makes the altitude visible.** `MountainField` derives the ground from the
roads, so two rungs 340 m apart with 170 m of height between them build a real hillside between
themselves — the switchback stack's own mechanism (legs 40 m apart for a 65 % face) opened out by a
factor of eight. From the climb out you look across at the descent below you, which inside a 600 m far
plane is the only way height has ever been visible in this world.

**Consecutive rungs are translates of one another, not mirror images, and that is one line of code.**
Each rung snakes — a rung that did not would be a ruler — and a snake traversed backwards is a snake
mirrored, which pulls two neighbours together by twice the amplitude in the middle. The rung's whole
snake therefore flips sign with each hairpin. Without it the closest approach anywhere on the circuit
was **73 m**; with it, 246. The amplitudes vary (41–55 m) so the rungs differ in character, and what
two neighbours actually vary by is the *difference* of their amplitudes rather than the sum.

**The height table is pinned to the region's bands, not to taste.** `LandRegion.Weissjoch` puts the
tree line at 700 m and the snow line at 600. A lap running 810 → 560 → 810 crosses both twice: snowy
rock at the top, dark spruce on white ground through the middle, green forest on the floor of the
Kesselgrund. `PaddockElevation` is therefore an absolute number and the access road's grade is what
absorbs whatever the climb above it does — which is also why the paddock is **96 m below the col**
rather than level with it. Level with it, the last kilometre of the lap climbs back to 906 m at eleven
per cent, and a main straight that is really a hill climb.

**`RoadPath.isLoop` already existed and had never once been passed `true`.** The arc-length table
closes on segment zero, `NormalizeDistance` repeats rather than clamps, and the Catmull-Rom neighbours
wrap — so a course marked closed is paved, railed, sampled for terrain and drawn on the map with no
seam at all. That is strictly better than butting two ends together under the line, which gives a
duplicate ring and a curve straightened at both ends by extrapolation. `RoadCourseBuilder.Close` is
the only way to set it, because three things have to happen together: the guard against the
three-hundred-degree Dubins family, the guard against a **self**-closure degenerating and emitting
nothing at all (the target is the walk's own start, so the two turning circles can be concentric), and
the trim of the final control point the solve lands on.

**Kerbs are the cheapest thing in this project that changes what a road *is*.** Sixteen metres of
asphalt with no centre line is a wide road; the same ribbon with kerbs is a race track and nobody has
to be told. Two vertex-tinted submeshes on the existing `RoadTint` material — one draw call, no new
material. Which side is the inside is asked per sample, not per corner, because the rungs snake and a
kerb laid on one hand throughout spends half the lap on the wrong side. No collider: a kerb is meant
to be driven over, and a `MeshCollider` on one would be the row of re-entrant corners
`GuardRailBuilder.BuildCollision` exists to avoid.

**No centre line costs nothing.** `RoadTextureBuilder.BuildSurface` paints `laneCount − 1` interior
lines, so the atlas is asked for with **one** lane. `RoadShape.Circuit`'s `MaxBankDegrees` is 3 and not
6: the camber drops the inner edge by `HalfWidth × sin(bank)` and that has to stay under
`TerrainShape.RoadShelfDrop`, and this carriageway is a quarter wider than the pass's, so every degree
costs a quarter more.

**Two checks that nothing else in the build can stand in for.** `ValidateCircuitClosure` asks whether
the lap meets itself, and whether it meets itself *facing the same way* — a closure that misses by a
metre still paves, still carries rails and kerbs, still passes the clearance sweep and still draws on
the map. `ValidateInfieldCoverage` samples the ground inside the loop against `DistanceToRoad`: every
other check here looks along a road or across it, and a hole in an infield is near no road at all,
which is exactly why they are all blind to it.

**`ValidateFuelStations` was taught what a loop is rather than switched off for one.** On an open road
the two ends count, because the start of a road is somewhere a driver can be; on a circuit there are no
ends and the gap wraps past the line. One pump, in the paddock: a lap is inside a tank driven hard, and
three filling stations round a race track to satisfy a rule written for a country road would be the
check wearing the costume of a feature.

**A null tint is not a mistake here, it is an instruction.** `VegetationMeshBuffer.MergeTinted` folds
*every* slot carrying a tint into the first one and bakes the colour into its vertices — which is why
the kerbs are one draw call carrying two colours, and it is exactly wrong for the two things in the
paddock that exist because they need a material of their own: the start/finish board, which must not
swap at dusk, and the road paint, which wants asphalt smoothness rather than a building's. Tinting
them merged the lot onto one material and the build said nothing louder than `1 of 4`. So the rule that
goes with this mechanism is not "never a null tint" — it is that a tint means "fold me in" and a null
means "keep me, I have my own material", and every slot has to mean one of the two on purpose.

**What it costs: +256 terrain tiles and +2.0 M world triangles, and the heaviest tile does not move.**
It is still `Terrain_-16_-6` at 27 052, which is a Weissjoch tile and was already the heaviest before
this existed. Growing the world costs streaming; growing a tile costs frame time, and only the second
is a budget. That is what `LandRegion.Weissjochring`'s lower density bought.

**The starting grid is data, not paint.** Twelve slots, staggered either side, six rows — and the
poses come out of the same `CircuitMeshes.GridSlot` table the boxes are painted from. Two copies of
that arithmetic would be twelve cars parked beside their boxes rather than on them: obvious in a
picture and impossible to attribute, because each half looks right on its own.
`StartingGrid` exists because deriving those places later, off a finished mesh, would be guesswork —
the argument `RoadCourse` already makes for carrying its features rather than re-reading them.

**The crown rises towards the middle of the road; it does not fall away from it.** `AppendRing`'s
section is +`Crown` on the centreline, three quarters of it at the quarter points and zero at the
asphalt edges — a shallow ridge, not a shallow dish. The start line and all twelve grid boxes were laid
with that sign inverted *and* at the merge's 2 cm lift rather than on top of the ribbon's own 8, so
they sat eleven centimetres inside the tarmac down the middle of the lane and broke the surface only at
the very edge. Built, counted correctly in the log at fifty triangles, and completely invisible.

This is the specific shape of the trap already recorded as "laid-on paving only sits flush where the
surface under it has no camber to follow", and getting the camber's *sign* wrong is worse than ignoring
it: ignoring it leaves the paint floating at the edges, where it can at least be seen. It also took
three passes to find, because the triangle count was right every time — the failure mode every laid-on
thing here has is that the number says it is there and only a picture says where.

**And getting the sign right was not enough: the shape has to be followed too.** The start line and all
six sector gates span the full width of the carriageway, and each was laid as a **single quad**. The
crown is a parabola across the road; a quad spanning both edges is a chord drawn under it, so the band
met the tarmac at the two kerbs and sat the whole `Crown` — eleven centimetres — *below* it down the
middle. Both circuits' start lines and all twelve gates were invisible, on the road, in daylight, with
every log line about them reading correctly and the grid boxes beside them showing perfectly (they are
0.16 m rails, too narrow to sag). `CircuitMeshes.AddStripe` lays a full-width band in eight spans now,
which leaves a third of a millimetre of sag. **The player's report was that none of the gates were
visible, and no build, check or preview frame had said a word.**

**The grid staggers by half a row, and the first version did not.** Advancing a row every two slots put
pole and second line abreast — six pairs of cars, not a grid. The build said it in one number and
nothing else would have: `0 m ahead of it`.

**The order along the main straight is the whole design of it: mouth, pumps, grid, line, turn one.**
The first version had the line at distance zero with the pit mouth 180 m after it, which put the grid on
the *far* side of the line — on the closure's climbing approach, and behind a car arriving from the col.
Reaching pole meant turning round, and the grid sat on a five per cent slope. A start you have to drive
backwards to is not a start. `LineDistance` is 530 m now and everything that has to agree about the line
reads it: the paint, the grid poses, the timing plane, the spawn point and the preview cameras. It is a
sum of the table above it rather than a number, so it cannot drift.

**The circuit's start place is on pole, not on the line.** Astride the timing line there is nothing to
say which way round the lap goes or where it begins. Sixteen metres back, in the first painted box,
with eleven more behind it, the road answers both. `BuildSpawnTable`'s `Add` now takes
`NormalizeDistance` rather than a clamp, because a grid slot can be at a negative distance and a clamp
put all twelve on the line.

**A lap only counts if it was driven.** Without gates the fastest possible time is: cross the line, turn
round, cross it again — four seconds, and it would sit at the top of the board forever. Six gates,
every 2.1 km, and they have to be passed **in order** — in order, not merely all of them, because any
weaker rule is satisfied by driving back and forth over one gate. Crossing the line always *restarts*
the lap whether or not it counted, which is the gentler of the two designs and the right one here:
nothing is refused, the clock simply starts again. They are **painted** — a pair of white bands, two of
them so a gate is not mistaken for the line — because a rule the player cannot see reads as the game
being broken, and the HUD carries a `GATES n/6` row so a lap that will not count says so while it is
still being driven rather than at the line.

**Whether a lap can pass them at all is now measured rather than assumed.** A gate is a plane with a
window in it, and every part of that can be true of the geometry and false of the drive: a circuit that
doubles back can leave the car already on a gate's positive side when the lap begins, and a gate laid
across a tight enough corner can be crossed outside its own window. The consequence is a readout stuck
on `0/6` with nothing anywhere saying why. `ValidateLapGates` walks the path from the line, once round,
running exactly the test the runtime runs. A driver does not follow the centreline — but a centreline
that cannot pass the gates is a circuit no line can. `LapTiming.SetGates` also flattens and normalises
the gate directions, which its own tooltip had claimed since the day it was written and which only
`SetCircuit` actually did for the line.

**No traffic, and that is a decision rather than an omission** — a race track with ambient cars
pottering round it is not a race track, and the fork machinery *would* now reach it (see *Traffic that
can choose*), which is what makes this a decision rather than a limitation. `TrunkForkBuilder` gained a name for its mesh asset at the same time, for
exactly the reason `BuildMotorwayMerge` already had one: the second call was overwriting the first.

`Tools > Horizon > Render Weissjochring Preview` photographs the lap day and night. **`_2_Line` and
`_8_Infield` are the two that carry it** — the first contains the closure seam at the fastest point on
the circuit, the second looks square across the middle of the ladder, and neither fault appears in any
log. Both come back clean: unbroken tarmac under the gantry, and ground all the way across the infield.

**Two things the pictures say are not right yet, recorded rather than hidden.**

- ~~There is almost no snow on it~~ — **and this entry was wrong by a factor of nine, which is worth
  more than the entry was.** It reasoned that `TerrainTileBuilder` skips snow past `RockSlopeThreshold`,
  that the detail noise is 5 m of amplitude at a 33 m wavelength, and that *open* ground is therefore
  locally steep almost everywhere — so a circuit with 340 m between its legs would come out rock. Every
  step of that is plausible and the conclusion is false: **90 % of the ground above a snow line in this
  world is painted snow**, measured, and the pictures agree — `_4_Descent` and `_8_Infield` are
  snowfields with boulders and spruce standing in them, and `_6_Kessel` two hundred metres lower is
  green forest. The three bands work.

  It sat here as a known fault across several features because it was **reasoned rather than measured**,
  in a file whose entire argument is that only measurement settles anything. The build now prints the
  share as well as the count — what was eligible against what was painted — and warns under 40 %, so
  the next person to move `RockSlopeThreshold` or `DetailAmplitude` is told rather than left to
  calculate. A region-level slope threshold is not needed and is not coming.
- **`_3_Fork` photographs the filling station instead of the fork.** The yaw sends the camera down the
  forecourt frontage and the pit mouth is off frame, so the one question it exists for — is there a
  ridge standing between the branch and the trunk — is still unanswered. It is worth more as a frame
  that admits it than as one quietly deleted, which is the same call `_8_Face` on the Weissjoch got.

What the pictures do say is right: the kerbs read as kerbs at any distance, the closure is invisible,
the tree line lands where 700 m says it does (bare rock and snags above it in `_4_Descent`, dense
spruce below it in `_6_Kessel`), and the infield is ground rather than a hole.

## The Bahçe Ring

A second closed circuit, five and a third kilometres, in the empty quadrant beyond the end of
Yalıköy — and the first road here whose shape came from somewhere else. It is **Istanbul Park**,
measured rather than remembered.

**The layout was traced, and the trace checked itself.** The reference plan was decoded to a
centreline, chained out of its twelve drawn segments, scaled so the lap comes to the real circuit's
5338 m, and reduced to fourteen corners. Two things then fell out that nobody put in: the net turn
came to **−360.0°**, and the corners split **eight left and six right**, which is exactly the count
the real circuit publishes. Neither was a target. That is the whole argument that the shape is the
place rather than an impression of it, and it is why the angles in `BahceRingCourse.Corners` are not
to be edited casually.

**An enclosed circuit was supposed to be impossible here, and measuring it is what said otherwise.**
`TerrainShape.CorridorWidth` is 200 m, which is why the Weissjochring is folded into a ladder instead
of being shaped like a race track. But Istanbul Park is not an oval — it doubles back on itself
twice — so at full scale the furthest point inside the loop is 281 m from tarmac and, far more to the
point, **every terrain tile the loop encloses is one `TerrainTileBuilder.ListTiles` already asks
for**: a tile is kept when its *centre* is within the corridor plus most of a tile, which reaches
319 m. There is no hole.

**Which exposed that `ValidateInfieldCoverage` was measuring a proxy.** It compared distance-to-road
against the corridor and errored past it — and would therefore have condemned a circuit that has
ground under all of it. It now builds the same tile list the builder is about to build and asks
whether the point lands on one, which is the rule this file states elsewhere: *a checker with an
opinion of its own agrees with the builder right up until one of them is wrong.* The corridor
distance is still measured and still printed, because how much of an infield is ground the roads
shaped and how much is ground the tile grid merely reached is worth knowing. It is a line in the log
now, not an error.

**The angles are the measurement; the radii and the straights are a fit.** A traced polyline carries
a few per cent of drift, and a few per cent over five kilometres is a lap that ends **431 m from
where it began, facing a hundred degrees wrong**. Every radius and every straight was solved as a
constrained least-squares against its measured value, so none of them moved far, until the walk ends
300 m short of the line. **Change an angle and the fit has to be redone**, and `CloseLimit` is what
stands there to catch it not having been.

**The table sums to exactly −360°, and the first version did not.** It stopped at the fourteenth
corner and left the last 36° for `Close` to lay. `TurnBy` goes the long way round rather than
crossing zero, so the shortest family that *existed* took the road most of the way round a 260 m
circle: the closure came out **1965 m**, the lap built at **6.99 km instead of 5.37**, and the spare
loop of carriageway ran through the access road's own corridor — which the build then reported as
*terrain standing 12 m above the asphalt of the Bahçe Ring*, a complaint about the circuit caused by
the shape of the circuit's own closure. `CloseLimit` was the only thing that named it. **A closure
asked to change the heading is a closure asked to gamble; asked only to cover ground, it is a
straight line.**

**Thirty metres of valley, and the main straight is level.** The real circuit falls about forty
metres into Turn 1 and climbs back over its last sector; here everything after Turn 1 drops to 30 m
by the exit of the eighth corner and the 730 m back straight climbs it all back. The straight itself
is 0 % over its whole authored length, and that is not taste: the fork mouth, the start line and
twelve grid boxes are all laid *on* it, and laid-on paving only sits flush where the surface under it
has no camber to follow.

**The access road comes in from outside, and that is not a free choice.** North of the start line
there is no circuit at all — the closure arrives from the south-east — so a road down the west side
reaches the pit mouth without crossing tarmac. The infield is on the other hand, and anything wanting
to be *in* it would have to go under the track.

Placement follows `WeissjochringCourse.LineAcross`'s rule to the letter: measured against every other
road's **plan bounds**, not against the pose of the road it hangs off. The footprint is
x 12090…13170, z −2250…−410 — inside the world's existing extent in both axes, so it costs streaming
and not a wider height grid; the nearest carriageway is the Yalıköy leg 1.8 km north and the nearest
water another two kilometres past that.

**Five builders were wired to one circuit, and it took a second one to find out.** `BuildPaddock`,
`BuildLapTiming`, `BuildSectorGates`, `BuildStartingGrid` and `AddPaddockSamples` all read
`WeissjochringCourse` directly and all wrote mesh assets under fixed names, so a second call would
have built one circuit's furniture over the other's and left one of them with no paddock, no kerbs
and no timing — silently, with a correct triangle count logged each time. `CircuitBuild` carries the
name, the label the assets are stemmed from, the line distance, the infield hand and the apron. It is
the same trap `BuildMotorwayMerge` and `TrunkForkBuilder` have each already been through.

**A corner too short to hold control points is worse than no corner at all, and closing a lap
cleanly is what produces one.** With the heading right, `Close`'s Dubins solve came out as two arcs
of a fifth of a degree either side of a 300 m straight — and `RoadCourseBuilder.Turn` has a floor of
two steps, so a one-metre arc emitted two control points half a metre apart between ten-metre
neighbours. A Catmull-Rom through that is not a road: across the short span the parameterisation
stops resembling arc length, the tangent swings, and every reader of the curve believes there is a
corner there. `GetRadiusAtDistance` read **1.6 m**, on the start line, on the fastest part of the
lap — and `RoadShape`'s banking would have rolled the carriageway over on the strength of it. `Turn`
now carries the pose across an arc shorter than 0.4 of a point's spacing and emits nothing. The only
thing that ever reported this was `ReportCourse`'s "tightest radius"; `ValidateCircuitClosure` said
0.3 m and 0.2°, which is to say it said the closure was excellent.

**`LapTimer` resolved its `LapTiming` with `FindFirstObjectByType`, which two circuits turn into a
coin toss** — half the time the readout would sit blank on the circuit being driven while faithfully
timing the other one four hundred kilometres away. It finds them all once and reads whichever reports
`OnCircuit`.

**A closed road has no start, so it has no entry fade.** `LandRegion.Weight` ramps a region in over
the first 400 m of its road, which is right where two regions share one — and wrong on a lap, where
`along` runs back to zero at the start line. It was thinning both circuits' regions over the main
straight and the paddock, the one stretch of either that anybody looks at closely. `RoadProximity`
now carries `IsLoop` and the fade is skipped; the Weissjochring's paddock gets it back too.

**The valley is in flower, and that is a region rather than a colour.** `LandRegion.Bahce` is farmed
— orchard rows, walled boundaries, cut meadows — with a fresh spring green under it and pale warm
stone rather than either mountain's rock. `BlossomChance` mirrors `SpireChance` exactly and does two
jobs from one number: it picks the wild trees and it puts the orchard rows into blossom instead of
the Ebental's rust, because a region with pink woods and rust orchards would be two places. The
fourth parcel — the slot the Ebental ploughs — is petal drift, which is the honest way to get blossom
on the ground: `LandRegion.Parcel` already does the work, and it costs no triangle, no draw call and
no new mechanism. It is counted in the build log for the reason the snow line is.

**Whatever is not in flower here is a broadleaf, and never a spruce.** Left to fall through to the
world's own coin, about one tree in five of the orchard valley came out alpine conifer:
`ClimbFraction` is normalised against the mountain pass, so down at 40 m it is nought, `coniferBias`
with it, and the spruce probability sits at its floor of 0.45. A dark five-tiered conifer standing in
a cherry orchard is the one thing in the frame that says this is the same mountain as everywhere
else, which is exactly what a region exists to deny. It is the argument `AutumnCanopy` already makes
one region along — and **the log was correct throughout; only `_5_Blossom` and `_7_Infield` showed
it.**

**The cherry is a mesh of its own where the cypress was only a repaint.** Tone sorts a wood at
distance and shape is what survives when the fog has taken the tone — the argument the spruce and the
fir already make against each other. `AddCherry` is squat, twice as wide as its stem is tall, and
lumpy on top: two blobs, because one wide one came out a mushroom (the jitter is a fraction of the
radius, so a wider crown is a smoother outline, and a cherry is the opposite of smooth). The two
blossom tints are the only pale cool colours anywhere in this world, which is most of why the place
reads as somewhere else.

**The blossom branch goes *after* `SpireChance` and `AutumnCanopy`, not before.** Every draw from a
plant's random stream shifts every draw after it, so a new `random.Next()` in front of those two
would have moved every tree on the far shore of the Meerenge by a species — a change to a region
nobody touched, reported nowhere.

**No altitude bands, deliberately.** The lap runs between 30 and 60 m and the world's tree line is at
160, so every metre of this region is below it by construction. Setting one anyway is the trap
`VegetationBuilder.ClimbAt` exists to make visible. **The build log must still read "Tree line around
160 m" after any change here.**

**The pit road meets the track at 18°, where every other fork in this world uses 32.** At 32 the
branch arrives pointing *across* the carriageway and its last twenty-five metres of paving lie over
the racing line — which is how it was reported: a road that does not meet the track flush but runs
straight into the middle of it. `StadtfeldCourse`'s 32° is not a rule about forks, it is a rule about
**height**: two branches close together share one shelf whatever the plan says, so a shallow angle
keeps them near each other for longer and a disagreement about elevation becomes a ridge. Here they
agree by construction — the main straight is level at `PaddockElevation` and the access road arrives on
it — so the reason for the wider angle is absent and the cost of it is not. It cannot go much below 18
either: `TrunkForkBuilder.ThroatLength` is 70 m and a branch at eighteen degrees crosses a 19 m
carriageway over 61 m of its own length.

**And the mouth was sized from the wrong road.** `TrunkForkBuilder` computed its widest half-width as
`branchShape.OuterHalfWidth + MouthOverlap` — the branch alone, with no reference to what it opens
onto. On this world's first two forks that is the same number written twice, so nothing showed; a
circuit is 6.5 m of asphalt inside a 9.5 m half-width, and the same expression still returned 6.8, a
bell **narrower at its widest than the road it opens onto**. The junction pinched shut exactly where it
should have been at its most open. `AppendFillets` had always taken its reach from the trunk's own
edge; this is the same fact and it belonged there too.

**The build had been reporting that number from its own second copy of the formula**, printing
`branchShape.OuterHalfWidth` and calling it "at the mouth". It was right by coincidence for as long as
both forks joined two roads of one class, and it went on being right-looking for the first build after
the fix — the one line anybody would have read to check. `TrunkForkBuilder.MouthHalfWidth` is the
number now, and the log asks for it.

**The one pump has no advance sign, and that is accepted rather than fixed.** `ValidateFuelStations`
wants 250–600 m of road behind a station clear of bores, spans and bends under 90 m; on a lap that
wraps into the closing corners there is no such stretch, and there does not need to be. Nobody is
looking for this forecourt from a distance — it is thirty metres past the pit mouth, on the way in.

**No traffic**, like the Weissjochring, and for that circuit's reason rather than for the
Stadtfeld's — the branching-traffic job is done and this lap is left empty on purpose.

`Tools > Horizon > Render Bahçe Ring Preview` photographs the lap day and night. **`_2_Line`,
`_7_Infield` and `_5_Blossom` are the three that carry it** — the closure seam at the fastest point
on the lap, the ground square across the middle of the loop, and the only frame anywhere that says
whether a valley meant to be in flower reads as one. `_3_Fork` is aimed at the throat rather than
along the road, which is the fault the Weissjochring's own `_3_Fork` still has.

## The woods

**A wood in one colour is a texture, not a wood.** Every conifer in the world shared one green, every
broadleaf another and every bush a third — so a hillside of four hundred trees was four hundred copies
of the same three tones. The trees already varied in height by nearly a factor of two and it made no
difference: what the eye sorts a forest by at distance is **tone before shape**, and there was one tone
per species.

There are now three greens for conifers, three for broadleaves and two for undergrowth, each drawn from
the plant's own seed. **It costs nothing.** A submesh with an entry in `PlantMeshes.FoliageTints` is
merged into the same draw call as the rest — `PlantMaterials` hands everything but `RockSubmesh` the
same tinted material — so the rebuild came back with the identical triangle count, the identical tile
count and the identical draw calls, and a different-looking world. The one rule is the one already
written down: never add a slot with a null tint.

**The tones are further apart than looks sensible written down.** On a flat-shaded low-poly tree under
one directional light the canopy is a handful of facets, so a subtle difference between two greens is
no difference at all by forty metres — which is where nearly every tree here is seen from.

**Two conifer silhouettes, because shape is what survives when tone has gone grey in the fog.** The
spruce is tall, narrow and five-tiered against the fir's broad three; a stand of both reads as a mixed
wood where one read as wallpaper. Same triangle order, chosen by seed.

**The autumn canopy and the orchard keep their single palettes on purpose.** Those two *are* a
signature — the Ebental reads as one country precisely because its gold does not vary — so
`AddBroadleaf`'s explicit-slot overload is left alone and only the wild scatter picks a tone.

**Two density changes, and they are the only part of this that costs anything.** `TreeClearance` 14 m →
11: fourteen left four metres of shoulder and then seven of nothing before the first trunk, which reads
as a mown verge on both sides of every road in the world — the wood stood back from the road instead of
the road being cut through the wood. And `ClumpThreshold` 0.42 → 0.34, which is the fraction of hillside
that is clearing rather than wood; at 0.42 the stands were real and everything between them was bare.

That pair is +20 % on the world total and **+3 % on the heaviest tile, which is the same tile it has
always been**. Growing the world costs streaming; growing a tile costs frame time, and only the second
is a budget. `ClumpThreshold` is the knob to pull back on if `MaxTrianglesPerTile` ever starts naming a
tile other than Terrain_8_6.

**A region may now ask for a forest rather than a scatter, and the Weissjoch does.** Three things were
keeping a nine-hundred-metre mountain bald and only the first was obvious:

- Its tree line was at 460 m of a 906 m summit, so three quarters of the climb had nothing growing on
  it by construction. It is 700 m now, and the **snow line at 600 sits below it on purpose** — the band
  where dark spruce stands on white ground is the whole picture a winter region is for.
- **`TreeMaxSlopeDegrees` was rejecting every tree on every face.** The world's 30° was chosen against a
  pass whose face is 63 % — but that is the *mean*, and `MountainField` blends between stacked legs with
  an inverse-fifth power, so the middle of a face is far steeper than its average. On a twenty-eight
  hairpin stack that kept the trees on the flat shelves and nowhere else, which is a hillside with
  stripes on it. The region carries 44°.
- Density and clearing share are global, so the mountain was as open as the farmland. `TreeDensity` 2.4
  and a `ClumpThreshold` of 0.10 are the region's own.

`TreeDensity` divides `TreeCellSize` by its square root, and it has to be applied **to the candidate
grid** — everything after that only ever removes candidates, so no amount of relaxing filters can plant
more trees than the grid offered.

**The undergrowth follows the region's clearings but deliberately not its density.** Multiplying the
shrub count too was the obvious next line: it cost 0.44 M triangles and five thousand off the heaviest
tile to say nothing, because a two-metre bush under a twelve-metre canopy is not visible. Density there
buys nothing and is paid for per tile.

**And `FarDensity` cannot help on a mountain like this.** It thins what stands more than 100 m from a
carriageway; a switchback stack puts its legs 52–72 m apart, so there is no ground on that mountain far
from a road and nothing for the falloff to thin. A stacked climb is all near field — which is exactly
why its tiles are the heaviest in the world, and why `LandRegion.TreeDensity` is the knob rather than
`FarDensity`.

## Near and far

A baked tree is paid for everywhere it stands, so it could never have more than forty triangles. The world
is now drawn twice over with a seam between: the merged tile meshes are the **far** version, and
`NearFieldRenderer` draws the plants round the camera **instanced**, from thirty prototypes
(`NearPlantMeshes`), at 80 m on Balanced.

**One circle decides both halves, per plant.** Every baked vertex carries its own trunk
(`TEXCOORD0`), so the shared shader folds a plant away as a whole when that trunk is
inside `_HorizonNearCentre`, and the renderer asks the same question of the same trunk before drawing the
detailed one. No tile pops and nothing is drawn twice. Anything that is not a plant says so. `VegetationMeshBuffer.Finish` ends a plant and does all of it: wind, offset, shade and
the record. **A plant added without it stands inside its own detailed copy.**

**It carries the trunk and never the way to it.** Each corner used to add an offset to its own rounded place, and the
corners of one plant came out three millimetres apart. Whenever the edge of the circle passed between them, some
corners folded away and the rest did not, and one triangle lay across the whole screen for one frame. The driver
reported it as fragments flickering; no still picture could. `ToFarMesh` writes the same bits to every corner,
`ValidateFarPlants` counts triangles that disagree, and `Tools > Horizon > Measure Flicker` drives a camera through
three woods and counts what differs from both the frame before and the one after: 29 in 6000 pictures, and then none.

**The record's size is measured off the baked plant, never drawn again from the seed.** Two copies of a
random sequence agree until one is retuned, and what shows is a tree that changes height as you drive up.

**Grass has no far version at all.** It was a million baked triangles nobody could see past sixty metres.
It costs 24 bytes a tuft, so there is three times as much of it.

**A still picture cannot show an instanced draw**, because a draw queued at edit time stays queued for every
other camera in the same editor frame. `PreviewCapture` asks `NearFieldRenderer.BuildStill` for the same
plants as objects: which stand, how big and in what colour is still the game's code, and only the draw call
is not. So the instanced path itself has to be looked at in Play mode.

`Render Plant Preview` and `Render Building Preview` need no world. Look there first; a rebuild is minutes.

## What the app weighs

Meshes were nineteen twentieths of the app: 1.3 GB unpacked, and the baked plants were a gigabyte of it, with
24 bytes a corner and three corners to every facet. They are 454 MB now, and the pictures are the same. The APK went from 583 MB to 278.

- **`Horizon/FarPlant` works a facet's normal out from the pixels next to it**, so a baked plant carries none and its
  corners are shared. A corner is 16 bytes: a place as a share of the tile's own box, a colour, its trunk.
  The object is therefore scaled by the box (`VegetationBuilder.BuildTile`'s `frame`). Anything that needs a normal of
  its own does not belong in that mesh.
- `HorizonAssetUtility.PackNormals` puts every other tile's normals into four bytes. Its places stay whole floats,
  because a collider is cooked from nothing else.
- `DropCpuCopy` marks a mesh as never read again. **Never on a mesh with a collider or one the game reads.** A readable
  mesh is in a phone's memory twice.
- **Static batching is off**, in `AndroidBuild.Configure`. It writes every static mesh into the scene a second time.
- `com.unity.ai.inference` was in the manifest, unused, and put its compute shaders into the app. It had also brought
  `com.unity.modules.androidjni` along, which the multicast lock needs and the manifest now names itself.

A phone with less than four gigabytes starts on Low until somebody chooses (`PlayerChoices.FirstQuality`).

## The ground and the water have shaders of their own

`Horizon/Ground` draws roads, verges, streets, terrain, rock and laid stone; `Horizon/Water` draws every body
of water. Detail comes from one tiling texture sampled in **world metres**, so nothing needed new coordinates
and no seam between two tiles shows. `PrototypeSetup.DressGround` moves the existing materials onto them each
rebuild and keeps their colour, map and smoothness: hand retints survive.

**Terrain vertex alpha 0 is rock.** Terrain never sways, so the wind's channel was free there. The strata, and
the crags `TerrainTileBuilder.AddCrag` stands on steep faces, are in the tile's own mesh and draw call.

**The ground shader takes the environment cubemap out and puts the sky's own colours in.** That cubemap is
rebuilt on a throttle and knows nothing about a roof, so a wet road at dusk, or in a tunnel, was blue.

`RetainingWallBuilder` is the guard rail's question asked the other way: has the ground risen past the verge.
It has to look 17 m out, because `MountainField` levels a shelf beside every road and at 5 m there was no bank
in the world. It stays low behind a bake, whose board starts at a metre. Coordinates are metres along and up;
`_Masonry` lays courses by them, on tunnel faces too, and a quarter turn makes voussoirs.

**Terrain is drawn from both sides.** The world is a strip along each road, so from a lake shore the mountain
across it is seen from behind, and one-sided it was trees and boulders hanging in the air. Rays with
`queriesHitBackfaces` settled it; the first explanation written here was a guess and wrong.

## What a region is known by

`PrototypeSetup.RegionWishes` says what belongs along which stretch of road; `TryPlaceProp` finds the spot, by
measuring the ground every eleven metres along and five across. Nothing is given a coordinate, so a retuned
road keeps its farms. **Places are found before the terrain is built and the things are built after it**: the
wood has to leave room, and a farm has to know the finished ground. `PropPlan.Clearings` is what connects them.

A wish that finds nowhere is named in a warning. Read it: a region without its trait builds like one with it.

**`GroundProbe` is there because the search took most of ten minutes.** `MountainField.HeightAt` walks every road
sample in reach, and a search asks after the same ground hundreds of times.

Everything is drawn by `RegionPropMeshes` with forward towards the road, folded into one mesh and one draw call
per group, and stands on `PropSketch.Solids`, boxes, rather than on a mesh collider.

- Snow banks replace the retaining walls above `WeissjochCourse.SnowLineElevation`, and stay low behind a bend
  board for the walls' reason.
- The chairlift's line is searched too. A rope wants five metres over open ground and eight and a half over a road.
- Boats go round an oval that `BuildBoat` shrinks until all of it is over two metres of water.

`Tools > Horizon > Render Region Preview` takes two of each kind, from an eye the build left on the road.

## The air over a region

- **Evenings** have a colour per road: `Backdrop.moods`, blended by the ranges' own distances, and carried to
  `TimeOfDayController.Mood` by `RegionMood`. It counts only while the sun is low.
- **Mist** is `_HorizonMist`, in `HorizonCommon.hlsl`, from about five until ten. It is measured from the eye's
  height and not from sea level, because the valleys here are at eight hundred metres and at none.
- **Snow** takes over from rain between 530 and 620 m, in `WeatherDirector`, a few flakes of it under any sky.
- **A rainbow** stands for two minutes after rain, opposite the sun, so there is none at noon.

**Overcast ambient was dimmed as far as the sun.** On an overcast afternoon every side turned from the light came
out nearly black. It was first taken for a snow bank wound inside out; printing the ambient probe said otherwise.

## Shade that is baked

`VegetationMeshBuffer.Occlude` multiplies light into the vertex colour a mesh already carries, and
`MergeTinted` multiplies the tint over it. It is all the ambient occlusion the phone gets and costs a frame
nothing. The alpha is the wind's and is left alone.

## The houses

`BuildingStyle` is per town: Talheim is `ChaletMeshes`, Seeburg `HanseMeshes`, Hochstadt `CityMeshes`, Yalıköy
`AegeanMeshes`. A style draws from the plot's own seed and never from the planner's stream, so no plot moves.

**`TownHouse.Measure` is the only place that says how big a house is**, and the mesh and its collider both ask it.
Until it existed, towers and blocks had fallen through to a cottage's collider: a car could drive into the lobby.

Everything is drawn with `Facade` (a wall, in metres along it, up it and out of it) and `BuildingKit` (boxes, roofs,
drums). `StreetLifeMeshes` puts cafés, benches, trees and shelters on the pavement, from a stream of its own.

**Glass is `Horizon/Glass`, one slot for lit and dark.** `VegetationMeshBuffer.Glaze` folds the dark panes into the lit
slot with vertex alpha 0 and gives each lit one a tone. `TownLights` swaps the same two materials it always did, and
anything that uses `WindowDay` without calling `Glaze` still works: white vertices are plain lit panes. Below the
skyline a pane reflects the houses opposite and not the road, or every tower is black to its tenth floor.

A tone looks far paler on the screen than it is written: over 1 it clips, and three warm tones came out as one cream.

Hochstadt's landmarks are plots like any other (`HochstadtLayout`), so nothing is planted or parked through them.
Parked cars are the traffic's own bodies, copied into the tile by `AddMesh` and painted through one vertex mark.

`AddForecourt` paves the strip the planner leaves between a house and the footway. It was grass, and a row of
cafés stood on a lawn in the middle of the city.

`Render Building Preview` shows every style, tower and landmark in two seconds and without a rebuild.
`Render Town Preview` stands in the driver's lane of each built town, by day and by night. The lamp puddles and
the lawn were both found there and in no picture taken before it.

**No window of any house was ever visible until now.** The panes sat sixteen centimetres behind the façade
in a recess that was drawn but never cut, because the wall is a closed box. The lit-glass count was right
in every build. `AddFramedWindow` stands the pane on the wall.

## The modelled cars

`Tools/Blender/cars/` builds all eighteen player cars from scripts and the dimensions `Export Car Dimensions`
writes out of `CarProfile`, so wheelbase, track and hull cannot drift from the physics. `CarModels` uses
the FBX where one exists and `CarMeshBuilder` where none does; traffic has models of its own, below. Submesh order is
`CarMeshBuilder`'s, with the interior and the black trim appended after it. Paint is `Horizon/CarPaint`,
which reflects the sky's own globals.

**A two-tone paint is one material and one draw call.** `CarModels.MarkRoof` writes into the first texture
coordinate which vertices are roof, and `_RoofColor` paints them. The roof is found by what it is joined to:
it is the one piece of sheet metal with windows cut into it. A height would have caught a raised bonnet. The
paints are fifteen plain and eleven two-tone in `CarPaintPalette`, **appended and never inserted**, because a
save and a snapshot both hold the index. `Render Paint Preview` shows all of them by daylight; the saved
scene is at dusk, where a blue car is purple.

`fastback.py` came first and stands alone. The others are `kit.py` plus what makes each one itself. The last three are
gifts: the camper stands on the van's stations and the rally car on the hatchback's, so only the roadster has a table of
its own. It is open, and `OPEN` in its script is what makes `remote.py` keep the cabin.
Faces and tails are built flat and bent round in plan by `Kit.finish`, last of all, because a lamp is easy
to place on a plane.

**Ambient traffic is `traffic.py`: thirteen shapes, one mesh, one material, one draw call each.** It runs
each player car's own `build` through a kit that throws most of it away, and adds a delivery van, a lorry and
a bus. `CarModels.TrafficBody` flattens the slots into vertices: colour and baked shade in the rgb, what the
part *is* in the alpha, the axle it turns about in the UV. `Horizon/Traffic` reads them, and reads what the car
is *doing* from `MeshRenderer.SetShaderUserValue`: wheel angle, brake, left, right. That is per-object data
the SRP batcher already sends, where a `MaterialPropertyBlock` would have dropped all ninety-six out of it. It
took 288 slots off the budget report. The part list is in two files, `CarModels.TrafficPart` and the shader.
`CarPreview_Traffic_<name>_Front.png` and `_Rear.png` show the lamps lit; nothing else outside Play mode does.

**`ContactShade` is the dark under a car.** The sun's shadow starts a hand's width from a tyre because of its bias, and
at dusk there is hardly any, so every car hung over the road. It is laid on the plane of the four wheels, for the
player's car and the remote ones, and goes when two wheels are off the ground.

**Blender draws both sides of a face and the game draws one.** Every tyre and every round headlamp was
wound inside out, on the approved Fastback too, and no Blender render said so: the wheels came out as rims
with no tyre round them. The preview materials cull now. `Part.revolve` states which way a profile has to
run, and anything new wants looking at in `CarPreview_Front_<body>` before it is believed.

**The tail slot is a lamp, not a red.** A red tow hook and a red grille line were put on it because it was
the right colour, and they would have lit up at the front of the car under braking. `CheckFit`'s "lamps at"
line is what said so: a tail lamp whose centre is at -0.05 is not at the tail.

`Render Car Drive Preview` found its bodies with a scene search, and a remote car in Bootstrap has a
`VehicleBodySet` as well, so it photographed the default car ten times. It asks the player's car now.

The Pickup and the Offroader have their sills lowered and arches tightened in the model alone
(`arch_drop`); nothing in `CarProfile` moved.

## How wide a road is

Every carriageway in the world is a quarter wider than it was authored at, and the reason is not that
the roads were wrong. **The cars grew a quarter in plan** — the widest collider went from 2.26 m to
2.92 m, and the offroader is 3.00 m across its tyres — so the roads followed, because what a driver
reads is not the width of the road but **how much of it the car fills**. Hold the roads still and the
world quietly becomes a tighter game than it was. `RoadShape.Default`, `Autobahn` and `Circuit` all took
the same factor, shoulders and hard shoulder included; `TownStreetShape` took it on the carriageways and
not on the footways, because a pavement is sized for people.

**The numbers were written out, not scaled at a gate, and that is the opposite of what the cars got.**
`CarMeshBuilder.PlanScale` exists because the ten station tables are *measurements* of real cars and
multiplying them in place would destroy the only thing that makes them checkable. A road width is not a
measurement of anything — "two 5.25 m lanes, wider than a real pass, deliberately" is a decision — so a
permanent scale factor here would leave every comment in the file claiming a width the builder does not
produce, which is the stale-doc failure this file has already paid for four times.

**`RoadShape`'s own comment says widening is "close to free because everything that needs the number
takes it from here". That is true of about forty call sites and false of a dozen, and two of the dozen
break in silence.**

- **`TerrainShape.RoadShelfDrop`.** The camber lowers the inner edge of a carriageway by
  `HalfWidth × sin(bank)` and the terrain shelf has to sit below *that*. At the old 0.45 the widened
  motorway wanted 0.49 and the widened pass 0.46 — so the hillside comes up through the asphalt on the
  inside of every corner in the world, on a build that says nothing. It is 0.57 now. **Widen a road
  again and this moves with it.** `ValidateRoadClearance` is the only thing that reports it.
- **`AutobahnCourse.CarriagewayOffset`.** It was the literal `10.5`, which is a 7.5 m half-width plus a
  3 m median written down as a number with no reference to the shape it came from. At a 9.4 m
  half-width the two carriageways' asphalt *overlaps*, and nothing in the build asks whether a
  motorway's two halves are on top of each other because every check there walks one road at a time. It
  is derived, and `MergeOffset` — four widths in a trench coat — with it.

The rest are loud, or merely wrong-looking: `TrafficNetworkBuilder.HighwayLaneWidth` (four lanes bunched
down the middle of a carriageway, reported as correct by every check that exists),
`VegetationShape.TuftClearance` (grass in the shoulder — its own comment already stated the rule, which
is why it is read rather than restated now), `TunnelBuilder.MoundHalfWidthFor` (forty metres of massif
is sized against how far apart a switchback's legs are, and says nothing about the motorway's
fifty-metre bore), `TrunkForkBuilder.ThroatLength` (`RibbonTrim` is three widths over a sine),
the grid box length (a painted box shorter than the car standing in it — it went short again when the
pickup became a 7.36 m F-150, and is the longest car plus `CircuitMeshes.GridBoxMargin` now, as the
traffic's stop gap and junction box are), and the two spawn places that were typed as `4f` where `4` was
half of a boulevard half-width.

**And one check had become narrower than its own subject.** `ValidateDriveableCorridor` sweeps a box
along every road asking whether anything solid stands in it, and that box *is the car* — 1.3 m of
half-width, chosen when the widest car was 2.26 m across. A check that cannot reach its subject finds
nothing wrong and is indistinguishable from a clean pass, which is the argument `ValidateSurfaces`
already makes about its own rays missing. It is `DriverBoxHalfWidth` now, and it is 1.5.

**What it cost, measured against a build of the same world at the old widths.** Everything else in
the log is unchanged, and these four are the whole of the difference:

- **Talheim's street graph stopped being planar**, and that is the failure this widening was always
  going to have somewhere. The clearance the check wants is the two streets' paved half-widths added
  together, so it grows with them: the avenue leaving the housing row and the market square's north
  edge went from 14.9 m of paving between their centrelines to 17.2, against 15.7 m of ground. The
  housing row already bulges around the square for exactly this reason, one widening ago; it bulges
  8 m further now. **The warning named the pair and no distance, which would have sent anybody reading
  the whole layout table** — it prints the measured separation and the clearance it needed now, and
  that turned it into one line of the table.
- **The interchange's seam was measured against a tyre nobody drives.** `ValidateMergeSeam`'s
  tolerance is "a tenth of the tyre's radius", and it was the literal `0.04` — a tenth of the 0.40 the
  hatchback's wheel was before `5bd7396` grew every wheel by 15 %. A rule about the car, spelt as a
  number, in a file the car does not pass through. The step itself went from 38 mm to 43 mm because
  the ramp stands further out; the frame there is banked 0.05°, so the bank explains none of it. It is
  read off the smallest wheel in the garage now.
- **Two twenty-metre stretches of the pass have no ground under the outside of their verge** — 1750
  and 2470 m along, both hairpin exteriors in the switchback stack, worst 3.71 m. That ground was
  always like that; the shoulder now reaches 1.75 m closer to it, and `MountainField` averages
  stacked legs, so a shelf just outside a 20 m hairpin is being pulled towards the leg forty metres
  below. A guard rail already stands at both, because the drop is past `GuardRailBuilder`'s 3 m. It is
  recorded rather than tuned away: the alternative is a check that agrees with whatever it is shown.
  `ValidateRoadSupport` reports stretches rather than a bare count now, because one number cannot tell
  a hole beside one hairpin from half a kilometre of road in the air.
- **Ten streets have their junction trims scaled back rather than five**, worst 0.79. Four of them are
  the market quarter's high street, where both ends sit at `StreetJunctionBuilder.MaximumTrimFactor`'s
  cap — 2.5 × a half-outer that grew 15 % against segments that did not. The scaling is the designed
  degradation and every network still validates as planar, convex and flush, so it is accepted; the
  fix, if it ever matters, is to lengthen the market quarter rather than to narrow the street.

**What did not scale, and why.** Guard-rail and parapet *heights*, kerb rise, tunnel headroom: those are
answerable to the car behind them rather than to the width of the road, and the cars grew 15 % in height
against 25 % in plan. Dash and gap lengths: a dash is read against the speed it goes past at, and no
speed changed — only the line *widths* moved, because a line is read against the road under it. Corner
radii, grades and course lengths: nothing about a centreline moved, so the world footprint, the terrain
tile list and the per-tile triangle counts are exactly what they were.

**The cars have since come back in, and the roads were left where they are.** Each car is its reference
car's width now — 1.68 to 2.03 m, where one shared track had held them all at 2.06 to 2.10 — so the
argument above runs the other way. The roads stay: a road width is a decision rather than a measurement,
and a narrower car on the same road is room rather than a fault. `DriverBoxHalfWidth` is measured off the
widest car every build instead of being written down, which it had been twice.

**And they have gone back out again since, track and body together** — see *The stance*. The widest
car is a little over 3 m across its arches now against a 13.2 m carriageway, so the roads are still
not the binding constraint and are still left alone; what binds a width factor in this world is
`SurfaceRelief.ShortWavelength`, not the tarmac.

## The stance

The cars read as long and flat on small wheels, and it was arithmetic rather than taste.
`CarMeshBuilder.PlanScale` is 1.25 and `HeightScale` is 1.15, and **`WheelRadius` hangs off the
vertical one** — so every car is a quarter longer and wider than the real vehicle it was measured
from while its wheel is only 15 % bigger, which is 8 % smaller in plan than the reference car's.
`TrackScale` and `WheelScale` are 1.20 each: the track goes out a fifth and the wheels grow with it,
and the station tables are untouched, so the bodies keep the widths they were measured at.

**The widening goes into the station table, and it took two wrong answers to get there.** Both were
invisible to every number the build prints and obvious in a picture, and both are worth keeping.

- *Folded into `FlareWidth`.* `BuildRing` gives its flank points the whole flare and its rocker only
  a third of it — "so the arch does not look pinched underneath" — which is right for a sculpted
  blister of five to sixteen centimetres and wrong for twenty-two of track. The widest point of the
  section tracked the tyre exactly while the rocker fell from 31 cm inboard of the tread to 45, and
  the cars came back **standing on visible spacers**: correct from dead astern, where the flank
  covers the tyre, and wrong from every angle that sees past it.
- *Given a term of its own, but still carrying the flare's smoothstep.* That reaches `FlareReach`
  either side of an axle and no further, so the arches stood 22 cm proud of doors and a tail that
  had not moved — a 44 cm step over a metre of car. It was reported from the garage as **a narrow
  rear between enormous arches**, which is exactly what it was.

What is left is the simple thing, and it should have been the first thing: **a wider track makes a
wider car.** `Scaled` adds the widening to every station's `HalfWidth` and `TopHalfWidth` as the
table is scaled, so the nose, the doors, the tail and the roof all move out together and only the
authored flare is still a blister. Measured against the same build with both gates at 1.0, every
car's arch-to-door and arch-to-tail step is back within 0.3 cm of where it was while the body is
21 cm wider a side.

**It is in the table rather than at each reader because a flank is read in eight places** — the
mirrors, the door handles, the nose and tail faces, the tail glass, the roof rails, the section
itself — and a widening applied at some of them is a car that disagrees with itself. `HullBounds`
proved that the hard way: it read `FlareWidth` directly, so while the widening was a separate term it
gave the fastback a **2.25 m collider around a 2.67 m car**, a hull the world can be driven through
and one that appears in no picture this project takes.

**`TyreProud` is the invariant and it held through all three attempts, which is the point and also
the warning.** It is exactly how far the tread's outer face moved, so the body keeps the relationship
to its own wheels that it was drawn with, and `ReportBodies` prints it per axle unmoved on all ten to
the millimetre. It also read as perfectly healthy while the cars were on spacers and while the rear
was pinched, because it measures the widest point of the section and the wheel is 20 to 28 cm below
that, at the arch lip. A check that cannot reach its subject finds nothing wrong, which is the
argument `ValidateSurfaces` already makes about its own rays.

**Three numbers in `VehicleConfigPresets` are derivations off the reference car's track and radius
rather than measurements**, and they are scaled at a gate of their own rather than in the table, for
the reason `PlanScale` gives about the station tables. `FinalDrive` by the radius ratio, or every car
gains 20 km/h of top speed it was never tuned for — the fastback reads 235 km/h before and after,
which is what says the compensation landed. `WheelInertia` by its square. `AntiRollStiffness` by the
expression this file's own numbers were derived with when the tracks came *down* to their
references', run the other way; it reproduces the estate's committed 47910 to three newtons.
`Apply` is a wrapper now, because every case of the switch it wraps ends in `return` and a
compensation appended after it would have run for no car at all.

**`CenterOfMass.y` is deliberately not compensated, and what that did is the opposite of what was
predicted — the bench is what said so.** The plan for this change reasoned that a car tips at
`track / (2 × CoM height)`, so a fifth more track would raise the whole fleet's tipping point by a
fifth and drop its lateral load transfer with it. That is wrong, and the mistake is in the second
term: `VehicleConfig.TippingPoint` measures the height **from the road** —
`WheelRadius + SuspensionRestLength − sag + CenterOfMass.y` — so the wheel is inside it. Growing the
wheel raised every centre of mass by 7.6 to 9.7 cm, which outweighs the wider track. Measured on the
fastback: 27.0 cm over the road on a 1.837 m track, tipping at 3.40 g, against 34.6 cm on 2.205 m
tipping at **3.19**. `h / track` went *up* 7 %, so load transfer rose rather than fell — the bench's
inside-wheel figure fell from 80–89 % of static to 71–84 and peak skid g slipped about half a per
cent.

**It is accepted rather than tuned away, because it is what the car actually is.** A body on bigger
wheels sits higher and its centre of mass goes with it; holding the number would mean asserting the
car did not rise when it did. Nothing lifts a wheel and nothing rolls over in any of the bench's
manoeuvres — every `off` column is still zero on all ten — and top speeds, 0–100 and braking
distances are unchanged to the decimal, which is what says the three compensations landed. What is
left is a fleet a few per cent closer to its own limit and a lot wider, which is a thing to drive
rather than a number to fix.

**The ceiling is not the road.** A carriageway is 13.2 m wide against a widest car of 3.04 m; what
binds is `SurfaceRelief.ShortWavelength`, which has to stay above the fleet's widest twice-track or
that car rides the road as a standing wave. The pickup's went from 4.33 m to 5.19 against a 5.8 m
octave — 34 % of clearance down to 12 — so about 1.34 is the most a global factor can ever be, and
the rule there is to move the octave rather than a track. `ReportBodies` prints the margin and errors
when it goes.

**The cars stand 7.6 to 9.7 cm taller, and that is the wheel rather than a decision.**
`SuspensionRestLength` is suspension travel, which `VehicleConfig` reads and `AntiRollStiffness` is
normalised against, so shrinking it to hold the ride height would have been a handling change
smuggled in behind a styling one. `ArchGap` is left alone for the opposite reason: it is an absolute
number of centimetres of daylight, so held while the wheel grows a fifth the opening reads tighter
for nothing. Every bumper clearance went up with it, which the kerb check likes.

**`ReportBodies`' fastback collider literal had been firing on every build for a fortnight and nobody
answered it.** Its figures were written on 2026-08-19 and `PlanScale` arrived on 2026-09-02, so from
that day the check was correctly reporting a silhouette that had moved by a quarter — and its own
text says "correct if the station table changed and a bug if it did not". A question nobody answers
is a check nobody reads. The date is written beside the numbers now.

## Where roads meet

Fourteen courses, four towns, two circuits and one motorway, and until now **nothing in this project
measured or photographed a junction.** `ValidateMergeSeam` asked the question of the single motorway
on-ramp; eighteen other checks walk *along* a road or measure the ground under it, and a seam is the
gap between two of those. Every fault below built without a word, validated cleanly, and was reported
from the car.

**A branch's course ends on the centreline of the road it joins, and its ribbon must not.** `ConnectTo`
is aimed at the trunk's own published pose, which is right — that is what makes a fork one place rather
than two. But a cross-section is square to the branch, so a ribbon walked all the way there lays its
last one *across* the carriageway: 5.25 m of asphalt and 1.5 m of gravel shoulder, most of it past the
centre line, ending in a square cap with a 0.5 m drop off its edge. On the Weissjochring the throat then
reached **5.2 m past the centreline of a 6.5 m half-width** — nearly the whole of the far side of the
racing surface — on the fastest part of the lap. `RoadMeshBuilder.BuildRoad` now takes a trim and
`TrunkForkBuilder.RibbonTrim` says where — twenty-odd metres on the Stadtfeld and the Weissjochring
and roughly twice that on the Bahçe Ring, the difference being the fork angle. It is computed from the
two shapes rather than tabulated, and it is what `ThroatLength` has to stay ahead of: the trims grew
with the carriageways when the roads were widened for the cars, and the throat had to grow with them.

**The throat is clipped to the trunk's paved edge, and that line is not a taste.** `AppendRing` puts the
camber at exactly zero at the asphalt-to-shoulder edge, so a surface cut off there is flush with the
carriageway to the millimetre and offset from it only by the two centimetres of `MotorwayMergeBuilder.Lift`
every laid-on thing here carries. Anywhere else it would be a step. This also **removes** the throat's
original reason to exist — it was there to cover two ribbons fighting for the depth buffer, and with the
branch trimmed there is nothing left to cover — so what is left is a bell mouth that opens off the edge
of a road that keeps its own markings, its own camber and, on a circuit, its own kerbs. Laying a flat
plane over a cambered carriageway is the trap already recorded against the start line and the grid boxes,
and the fork had been walking into it.

**Where the throat touches the trunk it has to be at the trunk's height, and that is not the same as
where it was clipped.** The clip line runs *along* the carriageway for forty metres or so of branch,
and over that run the throat's own section is blending off the trunk's plane onto the branch's grade —
so carrying the row's height across the cut walked the seam open at the difference of the two grades:
19 cm on the Stadtfeld fork, 15 on the Weissjochring, **62 on the Bahçe Ring**, against a tolerance of
four. The cut end takes its height from the trunk and the blend stays on the far edge, which makes the
quad between them the ruled apron `AppendFillets` already builds one road class further out. The
overhang was zero on the first build and this was still wrong, which is the point: **two things had to
be right and only one of them was measurable by looking at the plan.**

**`AddJunction` has to be on both courses, and it was on one.** Guard rails, delineator posts and kerbs
all read `RoadCourse.IsJunction` off the course they are building, so a mark on the trunk protects the
trunk. `GuardRailBuilder`'s own comment describes the failure exactly — *"a rail there stands across the
road the branch exists to reach"* — and the branch is the road whose end is **at** the junction, which is
precisely where the drop test beside a mouth fires every time. Three roads, both pit lanes among them.
`AddJunction` also takes a `reach` now, because the motorway's two termini are junctions two hundred
metres long rather than points.

**The motorway ended in a wall, at both ends.** `AutobahnCourse` hands over to Hochstadt's boulevard in
the east and the coast road in the west, and both of them begin on the **median line** — that is the axis
the whole road is measured against. The carriageways are `OffsetRoadPath`s at ±`CarriagewayOffset`, so
each one finished a dozen metres to the side of the road it was handing to, with six metres of unpaved
median between them and `GuardRailBuilder.BuildMedian`, whose `present[step]` was the literal `true` with
a comment saying that not even a bore breaks the run, standing down the middle of it. **The last post
stood on the city gate.** There was no way out of Hochstadt and no way onto the coast road.

`MotorwayTerminusBuilder` is the two carriageways coming together over 200 m, and it **replaces** them
rather than covering them: the ribbons are trimmed and the terminus carries a cross-section that is
theirs at one end and the onward road's at the other — two crowns becoming one, `offset + HalfWidth`
becoming the onward half-width, the shoulder and its drop going with them. Laid over instead, the two
would disagree by a whole `Crown` at each carriageway's centreline, which is 12 cm against a 4 cm
tolerance. The east end reads its narrow width off `TownStreetShape.For(Boulevard)` rather than typing
16 m, for the reason this file gives about every second copy of a number.

**`ValidateRoadSupport` is the missing sign of `ValidateRoadClearance`.** That check measures terrain
standing *above* the asphalt and nothing measured the other way — which is a gap rather than an
oversight, because `MountainField` averages: wherever two roads at different heights come within reach
of one another the lower gets ground on its carriageway, *which is reported*, and the higher loses the
ground under it, which was not. Every breach that check has ever printed had a silent twin. It sampled
at the shoulder's outer edge, and on the first run it found the thing the player had reported and
nobody could locate.

**The Meerenge corniche was standing on a ledge for most of two kilometres.** `MountainField.UnderWater`
eases the ground up from a waterline over `BankEase`, and the Boğaz's bank is wider than the corniche's
distance from it — so the ease was dragging the ground down towards the water *underneath the
carriageway itself*, 54 m of it at the worst point. The road had no verge at all: its shoulder edge was
the top of a cliff. Nothing had ever asked, because `ValidateRoadClearance` only ever asked whether the
ground was too high. `MountainField.BankFloor` keeps a carriageway's own shelf out to its verge and lets
the bank take over past that, so there is still a fall to the water — it starts where a verge ends
rather than where the asphalt does. It is deliberately **carriageways only**: `DistanceToRoad` excludes
the level samples a town or a paddock lays, and a harbour basin and a bay are dug to meet their town on
purpose.

The support check skips bridged and covered stretches with `MountainField.BridgeCorridor` of margin,
which is the distance a deck's carve eases back over. Without it, it reported 128 points on each
motorway carriageway and 68 on the Kalkgrat — every one an abutment doing exactly what it is drawn to
do. `linkPath` and `coastPath` are on both lists now; they were on neither.

**`ValidateTownEntry` asks the question `CountUnreachable` is handed the answer to.** That walk is seeded
with the town's gateway node as a given — its own remarks say so — so it reported Hochstadt as reachable
because it assumed it, through a solid barrier, across ten and a half metres of grass, for as long as the
city has existed. This measures how far the nearest street node is from the *paving* of the road that
actually arrives, how far apart they are in height, and whether anything solid stands on the line between
them. For Hochstadt that road is the eastbound carriageway and not the arterial, which is a coordinate
axis with no asphalt on it; for Seeburg it is the coast road and not the town's own axis.

`Tools > Horizon > Render Junction Preview` photographs all thirteen joins day and night — the three
forks, the two motorway termini, the on-ramp, the six places one course hands to the next, and
Seeburg's gate. A fork gets four frames: down the branch at the mouth, the road it joins from both
directions, and straight down from a hundred and sixty metres. **The plan frame is the one that carries
it.** Asphalt laid across a carriageway, a ridge standing between two branches and a barrier across a
mouth are all things you look straight past at eye level and cannot miss from above — which is the same
lesson the `_ForkPlan` shot on the Stadtfeld already stands for, generalised to every junction in the
world.

**`2_WeissjochringPit_4_Plan` looks like a photograph of bare hillside and is not one — and how that
was settled is worth more than the frame.** It was read at a glance as a junction missing from its own
frame and written up as broken. A thirty-line throwaway `[MenuItem]` then measured where each fork's
`JunctionPoint` actually falls: **0.1 m from both roads on the Stadtfeld, 0.0 and 1.4 on the
Weissjochring, 0.0 and 4.1 on the Bahçe.** Every junction point is on both of its roads, so nothing
about the aim could be wrong — which meant the fault had to be in the reading. Pushed through a
contrast stretch, the frame is unambiguous: the circuit's main straight down the middle, the access
road curving in from the lower right, and the throat where they meet in the centre with no ridge
between them.

**What is actually true is that these frames are low-contrast, not mis-aimed**, and the circuit is the
worst of them for a reason this file already records: `RoadTextureBuilder` is asked for one lane on a
circuit, so a race track has no centre line — and a centre line is the one high-contrast mark that
tells asphalt from hillside at a hundred and sixty metres in a low sun. If anybody wants these easier
to read, the knob is the frame's *hour*, not its aim.

**The lesson is the one this file keeps paying for from the other side.** Every entry here about a
frame that lies was found by looking; this is the first about a frame *judged* to lie without
measuring, and the judgement was wrong. A picture is the instrument for whether something looks right.
It is not the instrument for whether a camera is pointed where it was told to be, and thirty lines
that print a distance answer that in forty seconds.

**The eye-level frames stand at forty-five metres, and the first version stood at ninety.** At ninety a
mouth three metres wider than the road it opens off is a few pixels of dark asphalt against dark
asphalt, and every fork frame came back as a photograph of an ordinary road — which is exactly the
fault already recorded against the two `_3_Fork` shots these replace. A frame that cannot resolve its
subject is worse than no frame, because it looks like an answer.

## What the car is touching

Two things the world has never told the driver: that they hit something, and what they are standing
on. There was **no `OnCollisionEnter` anywhere in this project**. Guard rails, the median, viaduct
parapets and the crossing's have been solid since `f9c6c86`, ambient traffic carries a `BoxCollider`,
and hitting any of it at any speed produced no sound, no shake and no consequence whatever. Grip was
one scalar with one writer, so the verge, a ploughed field and the carriageway were the same road.

**A surface is asked of the wheel's own raycast, never of the road network.** `RoadRespawn.TryNearest`
is the search that answers "where is the nearest road", and its own remarks say why it runs on a
button press and not per frame: a lane can be a kilometre long and there are three hundred of them.
Meanwhile `UpdateWheel` already casts four rays a physics step and already knows exactly what it hit.
`GroundSurface` makes that answer readable, and the whole mechanism costs a reference comparison per
wheel — the collider is cached and only re-resolved when it changes.

**`GroundSurface` lives in `Horizon.Core`, and that is the module layout rather than a preference.**
`Horizon.Vehicle` is the reader and may not reference `Horizon.World`. Core is the assembly with no
dependencies, so it is the only place a type both of them can see is allowed to be.

**Untagged geometry drives like asphalt, and that is the safe direction to be wrong in.** Something
nobody remembered to tag then behaves as it always did, which is invisible; the other way round, one
forgotten call puts the car on grass in the middle of a carriageway and reads as the handling model
having broken. So the build counts what it tagged and **warns when either kind comes out empty** — a
world with no surfaces in it builds, validates and drives exactly like one that works, which is the
argument the snow line already makes.

**Three kinds, because three is what the world can actually tell apart.** A terrain tile carries
grass, rock, sand and snow as *vertex tints on one material in one mesh*, so no amount of asking the
collider separates a snowfield from a meadow — they are the same triangles. A carriageway genuinely
does carry its shoulders as a submesh of their own (`RoadMeshBuilder.ShoulderSubmesh`), which is why
that one distinction exists and the others do not. Adding `Gravel` or `Ice` here before giving them
geometry of their own would be a kind nothing could ever return.

**The runs are measured off the collision mesh, never the rendered one.** `RaycastHit.triangleIndex`
counts triangles across the whole mesh in submesh order, so a submesh is a contiguous run and the
boundaries are prefix sums — but the tunnels are deliberately built with what you can see and what
you can hit as different meshes, and taking the counts from the visible one puts the asphalt-to-gravel
boundary at a triangle number that means nothing in the mesh being asked.

**Two grip multipliers, and they mean different things.** `GripScale` is what the world has done to
the car and applies to all four wheels at once — `WaterHazard` is its one writer today and rain will
be its second. The surface multiplies *per wheel*, inside `UpdateWheel`. Folding them into one number
was the first version and it lost the thing worth having: dropping two wheels onto the verge pulls the
car towards it, where a single car-wide scalar just makes the whole car slippery. It also means the
two cannot fight — a car climbing out of a lake onto grass does not get full grip back because
`WaterHazard.Dry` set the number it owns to 1.

**Neither is a cliff.** A verge at half grip would be a wall the car bounces off, which is worse than
having no surfaces at all: the shoulder is under two metres wide and a driver clips it on nearly
every hairpin exit. 0.78 and 0.62 are tuned so that going wide is a moment the driver feels and
corrects, not a moment the car is taken away from them.

**Severity is the closing speed along the contact normal, not the speed of the car.** A car leaning
on the Meerenge parapet through a fast corner is doing 160 km/h and hitting nothing — almost all of
that velocity is *along* the wall. Taking the magnitude reports every graze as the hardest crash in
the game, which is the one reading that would make this feature worse than not having it. The wheels
are raycasts, so the body's collider does not touch the road in ordinary driving: a vertical contact
means the car has bottomed out or landed, and that thud is deliberately not filtered out.

**Placing the car is not a crash.** A car put down on a road is put down *inside* whatever it lands
touching, and PhysX reports the push-out as a contact — so every start, every `MoveTo`, every respawn
out of the water opened with a bang and a shaken camera. `Teleport` suppresses impacts for a third of
a second, which covers the settle and nothing else.

**A scrape is a state and an impact is an event, and they are delivered differently.** `Impacted` is
an event with a severity; `ScrapeSpeed` is a number. A car leaning on a barrier through a long corner
is one continuous noise, and delivering that as a stream of events would be a stream of bangs. It is
collected in `OnCollisionStay` and published once at the head of the next `FixedUpdate`, because that
callback runs after the step, may run several times, and may not run at all on a step where the
contact happened to lapse — read straight from it, the level drops to zero at 50 Hz and buzzes.

**The camera kick is pushed in, and it is a separate cue from the buffeting tremor.** `Horizon.Core`
has no references, so `ChaseCamera` cannot ask a car whether it has crashed; `Horizon.Vehicle` may not
know a camera exists. `ImpactEffects` in `Horizon.Game` is the join, which is `SpeedAtmosphere`'s
shape exactly. Folding the kick into `highSpeedShake` would have put a crash through
`shakeOnsetSpeedFraction` — so hitting a wall at 30 km/h, below the onset, would shake the camera by
nothing at all. **The impact offset rolls the horizon where the tremor deliberately does not**: that
comment says roll at speed reads as a crash rather than as velocity, which is exactly the reading
wanted when there has been one. The strongest hit wins rather than accumulating, or a long scrape
rings the camera harder the longer it goes on.

**`ContactAudio` is one component with three layers, and it is not in `EngineAudio`.** That class
re-synthesises its clips whenever the player changes car, because a diesel and a turbocharged six are
different notes. None of these three depend on the car at all — a wing hitting a barrier sounds like a
wing hitting a barrier — so putting them there would mean rebuilding three clips that cannot change
every time somebody opened the garage. They are one component rather than three because they read one
car and are shaped by one speed, and the thud and the scrape are two readings of a single contact.

**The scrape and the rumble are separated by register, not by level.** They are the pair most at risk
of collapsing into one noise — both are filtered white — and they occur together, so level could never
have told them apart. Metal on steel sits above a kilohertz through a resonator; tyres on loose ground
sit under two hundred hertz through a two-pole lowpass. A resonator on the rumble gives a hum, which
reads as engine and fights the one already playing.

**The thud is two resonators and pitches *down* with severity.** Two, because a body hitting a barrier
is a shell booming around 80 Hz and a panel ringing five times higher; one gives either a boom with no
edge or a clank with no weight. The high partial decays several times faster, and that difference is
the impression of mass. Down rather than up because a light tap is a panel and a heavy one is the
whole structure — pitched up with severity, a big crash sounds like a small one played loudly. The
loop rule applies to the other two and not to this one: it is a one-shot, so there is no loop point to
click. The scrape and the rumble get their tails crossfaded into their heads, as the squeal does.

**The rumble is roughness times speed, and it has to be the product.** Roughness alone rumbles at a
standstill on grass, which is a car that has broken; speed alone rumbles on the motorway.

**Gravel and grass were one clip played at two volumes, and that was the plainest fault this had.**
Two surfaces separated only by level is one surface at two distances — which is exactly the mistake
recorded a paragraph above about the scrape and the rumble, and again about the wind and the water,
and it was sitting inside this feature the whole time. There are two loops now, crossfaded by
`VehicleController.SurfaceGrit` on **one** level and **one** pitch, the way the engine's two voices
already are: two levels would be two sounds that happened to be playing, and they would disagree
every time the car had wheels on both, which is every verge exit. Loose stone is a scatter of
individual strikes through a band at 900 Hz — the rain's two-layer construction one register down,
because what the ear picks gravel out by is that it can very nearly count the stones. Soft ground
keeps the filtered boom, because earth and grass absorb the top and chippings do not.

**And the two volumes were the wrong way round.** `RoughnessOf` read 0.72 for the shoulder against 1
for open ground, on the reasoning that open ground is the rougher ride — which it is. But that number
is read by exactly one thing and that thing is the level of a sound, and a gravel verge is far the
louder of the two. Written as a ride-quality figure and spent as a volume.

**`SurfaceGrit` is weighted by roughness rather than by wheel count.** It is spent crossfading two
clips whose shared level is `SurfaceRoughness`, so the share that matters is the share of the *noise*
— by wheel count, a wheel still on the tarmac and contributing nothing to either clip would get a
vote on what the other three sound like. It is also held rather than reset when the car is back on
tarmac: at zero level the blend is inaudible, so moving it would be a decision nobody can hear, right
up until the car reaches the next verge and the blend snaps under a level that is already rising.

**This is the one feature here that a picture cannot check, and it gets a measurement instead.** Every
other system in this project is verified by photographing it, because what goes wrong is visible and
silent. A surface is the opposite — invisible and silent. A carriageway whose gravel run starts down
the middle of the road looks identical to a correct one in every frame this project can take, day or
night, and the only symptom is a car that is mysteriously slippery on the crown. So `ValidateSurfaces`
**casts rays at the finished scene** and asks what the wheel will be told, on all twelve carriageways.
It asks the scene rather than the data on purpose — three things have to line up before a wheel gets
the right answer, the submesh order, the triangle counts and the collider being the mesh that was
measured, and only a real raycast tests all three at once. It also warns when **its own rays miss**,
because a check that cannot reach its subject finds nothing wrong and is indistinguishable from a
clean pass. Off the road is deliberately not probed: at 25 m from a carriageway the honest answer is
sometimes a bridge deck, a forecourt or the next road over, and a check that called any of those a
fault is a check nobody reads.

**The crown is an error and the verge is a measurement, and that asymmetry is what the check found.**
The first version failed both the same way and reported all eleven roads as broken — 2 crown samples
out of 2268 and several hundred verge samples. The crown figure is a fault. The verge figure is the
world: **`ShoulderDrop` is 0.63 m against a `TerrainShape.RoadShelfDrop` of 0.57**, so the gravel
already hangs below the shelf on level ground, and the camber on the inside of a corner takes it a
further `sin(bank)` down — the hillside stands over the outer half of the verge there, and a wheel
running wide genuinely touches terrain rather than gravel. Reporting the terrain it touches is
correct. `RoadShape.ShoulderDrop`'s own comment states this arithmetic for the **asphalt edge** and
stops there; nothing had ever measured what becomes of the gravel behind it, because
`ValidateRoadClearance` asks about the carriageway and `ValidateRoadSupport` asks whether the ground
is too *low*. So the verge is one counted line in the build log, and only a **majority** failing is an
error — a majority is the shape of a submesh boundary in the wrong place, where a scattering is the
shape of banked corners.

**And the crown warning prints the world position, not only the distance along.** That is
`ValidateRoadClearance`'s own lesson: a distance says where to look on this road, and a position is
what lets a cause on another road be found. It is also what separated the two possible causes the
first time it fired — the motorway reported `Ground at 37 m along`, on both carriageways, which is
the **western terminus**: `MotorwayTerminusBuilder` replaces 200 m of both ribbons with one converging
surface, so a probe on a carriageway's own centreline drops through where the road used to be. The
check now skips junction spans, using `RoadCourse.IsJunction` — **the same predicate the guard rails
and the kerbs read**, rather than a rule of its own about where a ribbon ends. `BuildBranchRoad` trims
a branch back by twenty to forty metres at a fork for the same reason, and `AddJunction` is on both
courses, so one predicate covers both cases. Distances line up on a carriageway because
`OffsetRoadPath.Length` is deliberately the centreline's, not its own.

`DriveDebugOverlay` prints the surface grip, the roughness and the scrape speed, because a surface
moves no pixel and makes only a noise — driving one wheel onto the verge should take that number off
1.00, and nothing else in the game would say whether it did.

## Rain

`PlayerChoices.WeatherPreset` used to carry a comment saying there was no rain in this project — no
particles, no wet road, no audio, nothing the car knew about — and that **a "Rain" button which only
made the fog heavier would be the menu lying about the world, and the fix for that is a rain system
rather than a different word.** So the button arrived with the four things that make it true: water
falling past the camera, a noise that stops under a bridge, a darker sky, and tyres that let go
earlier.

**Appended to the enum, never inserted, and the clamp moves in two places.** The preset is written to
PlayerPrefs as a bare integer, so a value added in the middle silently changes what every returning
player chose. `PlayerChoices.Load` clamps and so does `PauseMenu.SetWeather` — the second one is the
easy one to miss, and missing it leaves the new button dead rather than broken.

**One owner, four consumers.** `WeatherDirector` reads the preset and pushes it to the drops, the
road, the tyres and the sound. Four separate reads of `PlayerChoices.Weather`, each with a ramp of its
own, would be four things able to disagree about whether it is raining — and what would show is a road
drying while the sound is still falling. It is the boost gauge's argument again: the needle and the
whistle are the same number.

**The sky is the one thing it does not push, and that is deliberate.** `StartScreen.ApplyConditions`
and `PauseMenu.SetWeather` have written `TimeOfDayController.Overcast` since long before there was
rain, and they have to — both call `Apply()` immediately so the player watches the light change behind
the open menu. A second writer ramping the same field would fight them, and what shows is the sky
snapping to the new weather and then sliding back off it. The rain's own ramp is short (under a
second) for the same reason: the light it arrives under changes in one frame, so a long fade would
have water still building after the scene had finished darkening.

**Rain's `Overcast` is 0.80 against the Overcast preset's 0.90, which looks backwards written down.**
The rain itself takes light out of the frame on top of the sky, and a rain preset that also asked for
the heaviest cloud came back as a grey wall with nothing readable in it. The sky is the setting; the
rain is the weather.

**Three grip factors now, each with exactly one owner.** `GripScale` is what the world has done to the
car (`WaterHazard`), `WeatherGrip` is what the sky is doing (`WeatherDirector`), and `SurfaceGrip` is
what one wheel is standing on — applied per wheel rather than car-wide. That is not new machinery, it
is the rule already written on `GripScale`: *whatever sets it owns putting it back*. Two owners cannot
both honour it, and the failure is concrete — `WaterHazard.Dry` writes 1 when the car leaves the
water, so a shared number would hand full grip back to a car climbing out of a lake in a downpour.

**0.82 in the wet, and it is gentler than the real number.** Wet asphalt takes more than that, but the
car is steered with a thumb on a phone: past about a fifth the pass stops being a road and becomes a
punishment, and the driver has no seat to feel the back stepping out from. What this is tuned for is a
corner taken at the dry speed running a little wide — something the player can learn.

**It does not rain inside the mountain, and that had to be reasoned about rather than seen.** The
emitter box hangs fourteen metres over the camera, which inside a bore is fourteen metres of solid
rock — so drops were being born in the massif and falling through it into the tunnel. The build would
never have mentioned it and neither would any existing frame. The drop rate is scaled by
`1 − VehicleCover.CoverAmount`, which is the probe that already answers this question for the sound
and for the engine's reverb rather than a second test with its own opinion; being eased, the rain
fades back in across a portal instead of switching.

**The rain stops under a bridge, and that detail is free.** `VehicleCover` is the single upward ray
that already fades the engine's reverb in a tunnel, and it is on the car, which is why `RainAudio` is
too. Not to silence, though — a tunnel silences the sky and not the tyres, and cutting the whole layer
at the portal reads as the sound breaking rather than as shelter. It goes quieter *and duller*: what a
roof takes away first is the top of the spectrum, and level alone reads as the rain having moved into
the distance.

**No speed term on the rain, deliberately.** The obvious next line is to make it louder as the car
goes faster, and the note against `EngineAudio`'s deleted wind layer is exactly why not: a broadband
noise that rises with the throttle sits over the engine on every acceleration. Rain sounds like rain
whether the car is moving or not.

**The rain clip is two layers, because rain is not a hiss.** The bed is the many-drops-at-a-distance
wash, which on its own is indistinguishable from static or from wind; what makes it read as water is a
sparse foreground of individual drops close enough to have an attack, laid down at about sixty a
second through a high resonator. Drop the second layer and it is a noise generator; drop the first and
it is a leaking tap. It sits above two kilohertz and `ContactAudio`'s rumble sits below two hundred
hertz, for the reason recorded there: the two play at once, so level could never separate them.

**The road is swapped, never repainted.** Darkening the asphalt by writing `_BaseColor` on the shared
material is one line — and Unity does not roll asset edits back when Play mode ends, so a player who
tried the rain once would leave `M_RoadSurface.mat` modified in the working tree. That is the trap
`QualityDirector` and `TownLights` both document. A `MaterialPropertyBlock` is the other obvious
answer and it breaks the SRP batcher across every carriageway in the world. So there are two finished
assets and the renderer is pointed at one or the other, exactly as `TownLights` does at dusk.

**Wet is dark first and shiny second, and the first version had that backwards.** Smoothness 0.80
turned every carriageway in the world into a mirror of the sky: the lane markings vanished under it
completely, the motorway came back looking like a canal, and — the frame that settled it — **the bore
of the Kehrtunnel had a blue river running through it**. There are no reflection probes in this world
by budget, so URP's environment reflection is the skybox itself, and past about half smoothness the
asphalt stops being asphalt and becomes whatever the dome above it is. 0.46 against a dry 0.34 is a
garnish on top of the darkening, which is what actually says "wet". The verge barely moves at all —
gravel holds water in it rather than on it, and a shoulder shining like the carriageway reads as a
second lane.

**And nothing in this project had ever changed the sky.** `TimeOfDayController` writes the sun, the
ambient and the fog; the skybox is a material on `RenderSettings` that only ever read the sun's
*direction*. So `Overcast` had been dimming the light and thickening the air under an unchanged blue
dome since the day it was written — for Hazy and for Overcast as much as for rain, and nobody had
noticed until there was a photograph of a downpour falling out of a clear blue afternoon.
`M_SkyOvercast` is a second procedural sky, grey and thick and dim, swapped in above an `Overcast` of
0.6 with hysteresis for the reason `TownLights` gives about dusk. **It is also half of the wet-road
fix**, and that connection is worth keeping in mind: with no probes, the sky is what every smooth
surface reflects, so greying it greys the reflection in the same stroke.

**`WetVariant` writes the tint *after* the asset is created and only when it creates it.**
`LoadOrCreateMaterial` forces `_BaseColor` to white whenever a base map is given, and for a dry road
that is right — the tint multiplies the marking atlas and anything but white darkens the paint. Here
darkening is the point. Only on creation, because that helper deliberately returns an existing asset
untouched so hand-retints survive a rebuild.

**The registry is found by material identity, not by threading a flag through a dozen builders.** The
ribbons, the town streets, the forecourt aprons, the fork throats, the motorway merges and termini and
the bridge decks are all painted by different code, and a "you are a road" argument on each is a dozen
places to forget one — with no symptom but a stretch of tarmac that stays dry. `BuildWetSurfaces`
sweeps the finished world once and records every renderer slot holding a known dry road material. That
is not a checker forming an opinion of its own: the test is the exact asset the builder assigned.

**Town streets can be wetted now, and the fix was one asset.** They were painted `M_TerrainTint` — the
one vertex-tinted material that also carries grass, rock, sand and snow — so a shower darkened twelve
kilometres of carriageway and left four towns bone dry, because `WetSurfaces` swaps by material identity
and wetting that one would have wetted every hillside in the world. `M_TownStreet` is the same shader at
the same 0.08 smoothness, so **the dry world is pixel-identical** and only a wet state was added.

**The wet twin's two numbers are derived rather than picked, and the reason is what shares the mesh.**
The tint is the carriageway's `(0.52, 0.53, 0.57)`, because darkening is what reads as wet and asphalt,
kerb and footway all darken. The smoothness is not: `MergeTinted` folds surface, kerb, footway, marking
**and a grass verge** into one material, so a single number has to cover paved and unpaved together.
0.38 sits between the carriageway's 0.46 and the shoulder's 0.22 in about the proportion the
cross-section does — verge, footway, kerb, surface, surface, kerb, footway, verge. Giving the verge a
null tint would buy it the right gloss and cost every town tile in the world another draw call for two
metres of grass.

**And there was no frame that could show any of it.** `WeatherPreviewRenderer` stood on the pass, the
motorway and a tunnel mouth; `_4_Town` is new. The first version of it was taken from
`WorldPreview_Town_Street`'s station — the driver's eye on the pass's own carriageway where it runs
*through* Talheim — and came back showing a wet road while answering nothing at all, because that
carriageway has been wettable since the day rain was built. It stands on the `TownWorstJunction` marker
now, which is the one place in a town where surface, kerb, footway, markings and verge are all in shot
at once. A frame that cannot resolve its subject is worse than no frame, because it looks like an
answer.

**The drops hang off the camera and are simulated in world space.** The grit in `SpeedAtmosphere` is
placed ahead of the *car* because the whole point of it is the car passing it; rain only has to be
everywhere the frame is, so the emitter box travels with the rig while the drops, once emitted, belong
to the world and fall straight down. Simulated in local space they would lean into every corner, which
reads as rain stuck to the windscreen.

**The streak comes from velocity, not from a fixed length**, because a drop is a streak *because it is
moving* — and a fixed length makes standing rain look like falling rain in a still frame, which is
exactly the frame every preview tool here takes.

**Quality thins the rain rather than switching it off**, which is the opposite of what it does to the
grit, the tailpipe smoke and the tyre smoke. Those three are decoration. Rain is a state the world is
in — the road is slippery and there is a noise on the roof — so a phone that showed none of it while
both were true would be telling the player something false. Low draws a third of the drops; the sky,
the sound and the grip never scale.

**`WeatherDirector` held a reference to the atmosphere for a while — wired, asserted, never read.**
Once the sky went back to the menus there was nothing left for it to do, and a `[SerializeField]` with
an `AssertReferenceAssigned` on it looks exactly like a dependency while being a decoration. It is
gone. The same pass moved the sweep's log line onto `WetSurfaces.GroupCount` instead of counting the
builder's own local list, which is `TrunkForkBuilder.MouthHalfWidth`'s lesson: the build reported a
fork's width from its own second copy of the formula and went on looking right after the formula had
been fixed.

`Tools > Horizon > Render Weather Preview` photographs three places dry, in the rain, and in the rain
at night. **Three questions have no other answer.** Are the drops visible at all — they are stretched
billboards whose length comes from *velocity* rather than from a constant, precisely so that standing
rain does not look like falling rain, and a still frame is exactly where that decision can come back
empty. Does the carriageway actually darken — the swap is counted in the build log, and a count says
the material was assigned, never that it looks any different. And does it stay out of the tunnels.
`_2_Motorway_Rain` is the one that has to carry the sheen, because it is the only frame with a low sun
down a long straight and smoothness with nothing to reflect looks like nothing at all.

The tool drives the weather itself, because `WeatherDirector` does not run at edit time — the same
reason `HudPreviewRenderer` has to call `LayOutFace` on the gauges. What it must not do is carry its
own idea of what "wet" means, so it calls `WetSurfaces.SetWet`, reads the drop rate off
`WeatherDirector.MaxDropsPerSecond` rather than typing one, and asks `VehicleCover.RoofedAt` — the
same probe the running game uses — whether the camera is under a roof. **The first version wrote a
flat rate instead**, which meant `_3_Portal_Rain` showed rain falling through a mountain and would
have gone on showing it after the fix, because the tool was bypassing the very thing under test. A
frame that cannot fail is not a check. `VehicleCover.RoofedAt` is static for exactly this caller: a
frame claiming to show that rain stops under a roof has to be produced by the code that stops it. It also **simulates** the emitter before each shot: nothing ticks outside Play mode, so
an unsimulated system is an empty one and every rain frame would come back looking exactly like rain
that does not draw. The rain lives under the chase rig and is reparented to the preview camera and put
back afterwards, or it would rain wherever the saved scene happens to have parked the car.

## The map

A minimap in the top-left corner, and the whole world behind a tap on it (`MenuPage.Map`). Both are one
`MapGraphic`, drawing a `WorldMap` — an asset baked by `Rebuild Prototype Scene` holding every paved road,
every body of water, every town outline and every name, as flat arrays of world XZ.

**Not a second camera, and the reason is not performance.** `WorldStreamer` disables chunks by distance, so
an orthographic camera over the world photographs a few hundred metres of loaded terrain surrounded by
nothing — which is what the player can already see out of the windscreen. A second full render pass would
also not fit the budget, but the streaming settles it on its own.

**Not the three baked sources that already existed either.** `TrafficNetwork` holds every drivable road as
world-space polylines, `WaterHazard` every water body's spine, `FillingStations` every forecourt — and none
can be drawn as a map without undoing what it is for. The routes carry *two lanes per street* plus a
connector for every legal turn through every junction: drawn directly, doubled roads and a spider at each
crossroads, with no names, no water and no features. Meanwhile the forty-odd `RoadFeature`s the courses
carry are baked nowhere at all, so something had to be.

**`WorldMapBuilder` is handed what it draws.** The world scene holds 199 `RoadPath` components and nine of
them are roads. `MotorwayPath` is the median the carriageways are offset from; `SeeburgAxis` and
`ArterialPath` are the frames `TownShape.ToWorld` maps a town against. Nothing about a path says which it
is, and a builder that enumerated the scene would put a road down the middle of two towns and a third
carriageway down the motorway. Town outlines are the convex hull of the street junctions rather than
`StreetNetwork.Footprint`, because no town here is square to the world axes and a box reads as a town twice
the size of the streets inside it.

**`[RequireComponent(typeof(CanvasRenderer))]` on `MapGraphic` is not boilerplate.** `Graphic` declares one
and it did not carry down: built by `AddComponent`, the object came up with no `CanvasRenderer`, and
`Graphic.Rebuild` opens with `if (canvasRenderer == null || canvasRenderer.cull) return;`. Every rebuild
returned on its first line — no error, no warning, a map that drew nothing, and labels that sat in exactly
the right places because they are separate objects. `MapGraphic.LastVertexCount` starts at −1 so that "drew
nothing" is tellable from "never ran"; the preview prints it.

**Segments are mitred, not extended.** Closing the notch on the outside of a corner by extending every
segment by its own half-width works on a straight and fails on a hairpin: the pass turns at 20 m with
samples 12 m apart, so each joint swings some thirty-four degrees and the rectangle's corner lands well
clear of the road. The stack came back serrated, one tooth per sample, on the one thing the driver reads at
speed. `half · tan(θ/2)` is exact, costs no vertices, and needs no trigonometry — `|cross| / (1 + dot)`.

**The minimap is round and clips its own geometry.** No `Mask`, no `RectMask2D`: `MapGraphic` clips every
polygon it emits against a 32-sided approximation of the frame, which costs a distance test per shape
because almost everything is wholly inside. A stencil `Mask` is the ordinary way to do this and was the
first way it was done — it would not clip in any frame this project can take, so what it did in a running
game was going to be a matter of trust, and geometry the tool can photograph is worth more than a
component that cannot be checked. It also costs no extra pass on a tile GPU, which is the argument
`TouchUiSetup.ScrollList` already makes against stencils.

**The clip stops at the rim's inner edge, not the rect's.** `UI_Dial.png` has its hole at 0.8 of its
radius, so a map clipped to the full half-width spends its last thirty units under a ring drawn at 30 %
alpha — and shows through it. That reads exactly like a clip that is not working. It cost three rounds to
tell apart from one, through two real but unrelated faults in the preview itself (a render target with no
stencil, then one with no sRGB, which had been miscolouring every frame). **Twice the picture was wrong in
a way that impersonated the fault it was being used to diagnose.** Fix the instrument before trusting the
reading.

Heading-up on the minimap, because the only question asked of it at speed is which way the next corner
goes; the full-screen map is north-up, because it answers a different one and a world that spins under the
reader answers it badly.

**And the car does not sit in the middle of it.** A heading-up map centred on the car spends half of
itself on road already driven, which is worth almost nothing — the mirror is not the instrument for
that. The widget is 300 units across and clips to the inner 80 %, so at the original 340 m span a
driver could see **136 m** of road ahead: five seconds at a hundred kilometres an hour, which is not
enough to read a corner off a map. The span is 440 m now and `Minimap.ForwardBias` slides the car 40 %
of the half-height down the disc while the view is pushed the same distance forward, which buys another
half again of forward reach at no zoom cost — about 260 m ahead, still inside the 600 m far plane, so
it is not telling the player about ground they could not otherwise know. That constant is `public` for
one reason: this component shifts the view and `TouchUiSetup` places the marker, and two copies of it
would agree until the first retune and then put the car beside the road it is drawn over.

**The full-screen map carries a key**, and every swatch in it is read off the `MapGraphic` beside it
through `ColourOf`. A palette typed out a second time in `MenuUiSetup` would agree until the first time
somebody retuned one of them, and a key that quietly lies is worse than no key.

**Street lines and feature marks are dropped past a zoom.** Not tidiness: one canvas mesh holds 65 535
vertices, and the four towns are 189 street lines that at a zoom where a town is forty units wide are not
streets but hatching.

**A new `MapLineKind` broke the entire map, and the way it broke is the lesson.** `MapGraphic` bins the
segments it is about to draw into one bucket per kind, and those buckets were `new int[4][]` — a
literal. Adding `Circuit` made that an index out of range on the first segment of the new kind, thrown
inside `OnPopulateMesh`, which Unity catches per frame. So there was no broken map and no error the
player could see: every road, every town, both views simply drew **nothing**, including everything that
had worked the day before. The only place it was visible was `MapPreview_World.png: 0 vertices, 4305
segments` — which is exactly the distinction `LastVertexCount` starting at −1 was put there to make.
`MapLine.KindCount` lives beside the enum now, and anything sizing an array by kind reads it. A kind
also has to be added to `OnPopulateMesh`'s emit list or it is collected and never drawn, which is the
quieter half of the same mistake.

**And a colour has to be chosen against the palette, not in isolation.** The circuit's first one was
0.88/0.55/0.28 against the motorway's 0.96/0.55/0.28 — so the one closed loop in the world came back
reading as another stretch of motorway, which is the exact impression a kind of its own exists to
avoid. It is red now. The key beside the full-screen map reads its swatch off `MapGraphic.ColourOf`, so
that half looked after itself.

**Marks are silhouettes, not four colours of the same diamond.** A square is a filling station, a
triangle a viewpoint, a hollow diamond a start place, a solid one a tunnel or a bridge — one `AddNgon`
covers all of them, and the rotation is what turns a diamond into a square without a second case. A
shape needs no legend to be told apart, it survives being four pixels across (which is the size a mark
is read at on the minimap), and it does not fail for anyone who cannot separate the green from the
orange. Colour still carries the meaning; the shape is what makes it legible. Every mark also sits on a
dark backing, because it stands over roads, water, town blocks and bare ground by turns and a flat
silhouette disappears against whichever is under it.

**The car marker is its own sprite, and the shape of it is the whole point.** It was the arrows' glyph
rotated ninety degrees — a near equilateral triangle, so at 34 units across which way it points is a
guess, on a heading-up minimap whose only job is to answer that. It is 0.62 wide against 1.8 long now,
with a notched tail and a dark rim.

**Whatever the map draws, the key has to draw too.** `LegendMark` gained `Square` and `Triangle` the
same day `AddMarker` did, and `MapMarkerKind.Place` is a hollow *diamond* rather than the ring it wanted
to be for exactly that reason: a shape family the key cannot show is a key that quietly lies, which this
file already says is worse than no key.

**A place that shares a town's name gets no mark.** The picture came back with "Seeburg" printed twice over
itself — the start place at the waterfront and the town at its centroid, a hundred metres apart.

`Tools > Horizon > Render Map Preview` photographs the world, each town, and a minimap-sized crop, and
reports what each frame actually drew. `Tools > Horizon > Render HUD Preview` photographs the canvas
itself — the first thing in this project ever to do so, and it found both the unclipped map and the fact
that a saved scene has every control scheme active at once. Both run at the end of `Rebuild`. **Every fault
this feature has had was found in those two pictures.** The build reported none of them.

## The frame

There was no post-processing at all, for the life of the project, while the budget above specified a
tone map and a colour grade from the beginning. `DefaultVolumeProfile` was Unity's stock file with
every override neutral, neither scene held a `Volume`, and the `ChaseCamera` object carried no
`UniversalAdditionalCameraData` — so `renderPostProcessing` sat at its default of `false`. Meanwhile
`VehicleLights` drives its lens colours to 2.4 and 3.2 with a comment saying that *"reads as a lit
lamp and blooms"*, and the forecourt signs, the tower beacons and the circuit boards are all
deliberately bright unlit materials. Every one of those values was clipping flat to white.

**Both pipeline assets were also pointed at Unity's leftover `SampleSceneProfile`**, which carries an
active bloom at 0.25 and an active vignette at 0.2 that nobody here authored. That is the
*quality-default* layer, underneath every scene volume, so the Low tier would have gone on blooming
after the tier switch was built and the switch would have looked broken rather than overridden.

**Two volumes rather than one, because a `VolumeProfile` is an asset.** Switching bloom by writing
`active` on a component inside a shared profile edits that asset, and Unity does not roll asset edits
back when Play mode ends — the hazard `TownLights` and `WetSurfaces` both document. Bloom gets a
volume of its own and `PostProcessing` turns its `weight` down, which is exactly what
`QualityDirector`'s own remarks call for: *everything there is a runtime value on a component*.

**Neutral rather than ACES.** ACES skews saturated hues towards yellow as they brighten, and this
world's identity is in the Ebental's unvarying gold, the Bahçe's two blossom tints — *"the only pale
cool colours anywhere in this world"* — and Anadolu's red earth. Neutral moves mid grey by about one
per cent, which on a flat-shaded world that is mostly mid tones is the tone mapper that keeps the art.

**`postExposure` is +0.5 and leaving it at zero would have made the whole change a regression.**
Neutral maps linear 1.0 to 0.63 and 2.4 to 0.89, so a tone map with no lift takes every value in the
world *down* — and the lamps, which clip to flat white today, would have come back dimmer than they
are. The comment on `VehicleLights` is only made true by the tone map and the bloom together.

**A tone mapper is one curve over the whole world, so the answer to it is one number.** Dozens of
tints in this file were chosen against an untone-mapped frame and every one of them moves. The
compensation is `postExposure`, `contrast` and `saturation`, and **not** a pass over the world's
colours: fifty changes each of which looks right alone and none of which can be attributed is the
failure shape already recorded against the paddock's null tints.

`ValidatePostStack` prints the stack and both pipeline assets by name every build and fails if post is
off or a quality-default profile returns. Its first version reported `render scale 1.00` against a
mobile asset that says 0.80, because `UniversalRenderPipeline.asset` is whichever level the *editor*
is on — which is `PC_RPAsset`. It names what it read now.

**And every preview frame this project takes had to be fixed before any of it could be trusted.** All
five capture paths built their camera with a bare `AddComponent<Camera>()`, so post was off in every
picture; turning it on for the game without them would have left four hundred PNGs quietly showing a
world the player never sees. `PreviewCapture` is the one place a frame is taken now — which also
carried the map preview's two hard-won fixes to the other four, neither of which had ever reached
them.

**The HUD and map previews keep post off on purpose, and so does the car thumbnail.** The game's canvas
is `ScreenSpaceOverlay`, which URP composites *after* the post stack, so a tone-mapped HUD preview
would show a HUD that does not exist. The thumbnail clears to alpha zero for the garage sprite and post
does not preserve that alpha.

**The world shots keep the plain `GetTemporary` target they have always used.** Moving them onto the
descriptor blew the overcast sky from (139,152,132) to pure white in every overcast and rain frame,
day and night, while leaving the clear sky and the road pixel-identical. Three quarters of the frames
unchanged is the shape of a regression that ships. The dome it was measured against is gone — see
*The sky* — but the hazard is live and the frames that found it are still taken.

**The one thing the pictures said and was not fixed here — the overcast sky not dimming — is closed,
and not by the fix this paragraph proposed.** It read the same at midnight as at noon because it was a
painted grey gradient at `_Exposure: 1`, and the answer written down was to drive that exposure from
the clock. What it actually took was replacing both skies with one shader whose every colour comes from
the hour: a per-asset fix would have made the rain sky dim while leaving Hazy — which sat below the
material swap's threshold and had never touched the sky at all — exactly as wrong as before. See
*The sky*.

## What the road feels like

The terrain has `TerrainShape.DetailAmplitude` and the asphalt had nothing. A suspension with four
raycasts, a spring, a damper, two anti-roll bars and a load-dependent grip curve had nothing whatever
to work against until the car reached a verge — the whole model stood still on the one surface the
game is played on.

**`SurfaceRelief` changes no mesh.** It is a world-space height field sampled at the contact point and
subtracted from what the wheel measures. Displacing the geometry instead would cost vertices on the
heaviest tiles in the world, would break every piece of laid-on paving this file has already paid four
times to get flush, and would put bumps in the shadow map.

In `Horizon.Core` beside `GroundSurface` for the reason that class already gives: `Horizon.Vehicle`
reads it, `Horizon.EditorTools` checks it, and Core is the only assembly both can reach. It is a pure
function of a position — no state, no seed, no time — so a parked car is perfectly still.

**The noise is hand-rolled rather than `Mathf.PerlinNoise`, and this is the one place in the project
where that choice reverses.** `MountainField`, `TerrainTileBuilder` and `VegetationBuilder` are right
to use Unity's: they bake a mesh once, so a changed implementation would move the world and nothing
else. Here the function runs at 50 Hz on the device and its *derivative* is spent as a damper force,
so a quintic fade being C2 — continuous in the second derivative — is load-bearing rather than tidy.

**The short octave is 5.8 m, and it is chosen against the car rather than against taste.** It has
to sit between the fleet's widest twice-track and its shortest twice-wheelbase, or some car rides it as
a standing wave. Argued when all ten shared a 3.375 m wheelbase and a 2.475 m track, it cleared them by
17 % and 14 %; with each car on its own wheelbase the short end is the hatchback's, and it clears that
by about 6 %. That narrowing is why it is now a check rather than a sentence — `ReportBodies` prints
the window every build and names the car at each end — and if a car ever falls outside it, the number
to move is the octave, never a wheelbase.

**The per-surface gain is eased, never read raw.** `GainOf` is a step function in space, and a step in
a height field is a step in the distance a wheel measures — which is exactly the kerb
`MaxDamperSpeed` exists to survive, arriving on every verge exit.

**The binding limit is the wheel load, not the damper clamp.** `MaxDamperSpeed` is 4 m/s, which at
3800 N·s/m is over six times the Hatchback's static wheel load; the field reaches 1.3 % of it. Sizing
the amplitude against the clamp means sizing against the wrong number and arriving at a car whose
wheels leave the ground on a straight.

`ValidateSurfaceRelief` measures it, because **this is the one feature here a picture cannot check at
all**: the road is pixel-identical with the field and without it. Peak 4.0–4.4 mm, shaft speed
1.2–1.4 % of the clamp, peak load 10.2–11.8 % of static, and a differential of about half a millimetre
of pitch and a third of roll.

**That check reported two faults of its own before it reported none, and both are the lesson.** It
measured a front-to-rear correlation and got exactly −1.00 on every road, because subtracting the
four-wheel mean makes the rear pair identically minus the front. Fixed to a real Pearson coefficient it
got +0.74 to +0.95 — also wrong to warn about, since two of the three octaves are deliberately longer
than the wheelbase and a car riding a swell *should* have its wheels in phase, and the roll figure is
always the higher of the two because a car is narrower than it is long. It measures differential travel
in millimetres now, which is a length rather than an opinion.

**What it will not do is move a wheel visibly in its arch.** 2.7 mm of travel against 57 mm of static
sag is five per cent. Visible wheel motion needs about four times the amplitude, which is 45 % load
swing, which reopens ten commits of grip work. If a drive reports that it cannot be felt, the answer is
**one scale factor on the three amplitudes** and then reading what the check prints — not a fourth
octave and not a special case.

## What the rig knows about the car

The camera knew about speed and about being hit. It knew nothing about a corner or a crest.

**Cornering and pitch are measured in `ChaseCamera` itself rather than pushed in**, which is that
class's own stated design: it takes a bare `Transform` and `Rigidbody` so it can follow anything, and
it already differentiates the velocity it reads. The sideways component is one more subtraction, where
importing `VehicleController.LateralG` would need an interface, a push and a component to own it.
Measured across the *direction of travel* and not across the car's own right, so a car sideways in a
drift is not reported as cornering hard — a slide is the path going straight while the nose does not.

**The roll argues with something already written down, so it is the smallest number here.** The
buffeting tremor deliberately has no roll because roll at speed reads as a crash, and the impact kick
rolls for exactly that reason. The claim that a corner is different — sub-hertz, smooth, caused by the
driver and of a sign they know — is an argument rather than a measurement. `corneringRoll` is 0.6° and
it is the first thing to set to zero if a bend starts reading as an accident.

**Nothing in this project read `GroundedWheelCount`.** It has been published since the wheel model was
written and every consumer ignored it, while the Stadtfeld leg was designed around crests, the pass has
its own and the Weissjoch's stack is nothing but them. A landing is also *not* an impact: the wheels
are raycasts, so a clean one never touches the body collider and the existing thud only catches a car
putting its floor on the road. `DriveFeel` watches the wheel count and reuses `ChaseCamera.Shake`,
because a landing and a knock are the same thing happening to the rig.

One wheel may still be down and the car still count as flying — a car leaving a crest lifts its nose
first and trails a rear wheel for a good part of the jump, which is the half the driver is looking at.

**And now it knows how big the car is.** Distance, height and aim were tuned on the fastback and all hang
off the target's origin, which is mid-wheelbase — so they were right for that one car. When the pickup
became a 7.36 m F-150 its tail stood a metre nearer the lens and its lamps were off the bottom of the
frame, and the van's roof had always hidden the road ahead; `CarPreview_Drive_<body>` showed both and
nothing else could have. `ChaseCamera.SetBodyExtent` scales the default car's framing — camera and aim
together — about each body's tail-top corner by how much taller its hull is, so the back of any car comes
out the size the fastback's does, the pitch does not move, and the fastback's frame is the same numbers.
The reference is written by the setup tool from that car's hull, and the push comes from `StartScreen`
after every swap and from the drive preview, which would otherwise photograph a framing the game no
longer uses.

**The first version translated rather than scaled, and the pictures said so at once.** It kept the
reference offset from the tail and the roof and raised the aim with the roof — which lifts the whole view,
so the pickup's lamps stayed on the bottom edge and the van and the off-roader went off it. A translation
cannot hold a picture when the thing in it is a different size.

## The driver's side of it

- **`BodyMotion` leans the shell and nothing else.** It moves the "Bodies" parent on a spring; the hull, the
  wheels and every number the bench measures stay where they were. These cars corner at 2.6 g, so a degree of
  roll per g is already a lot.
- **`DriftHelp` is nought on the controller and set from `DriveFeel`**, so the bench measures the bare car. It
  adds opposite lock, and it leans on a slide that is still opening. The lock alone did nothing: a second of
  handbrake at 100 km/h went round to 88 degrees with it and without it, and stops at 52 now.
- **A lifted wheel is held near the road's speed** (`HoldLiftedWheels`). Across a verge one wheel can hang, and
  it ran up to 110 m/s, traction control cut the engine for all four, and the car crept under full throttle.
  A loaded wheel never passes through it.
- **`TyreMarks` is one ring mesh and `WheelSpray` two emitters.** Puffs are lit by the fog's colour, because the
  particle shader is unlit and smoke glowed at midnight, and are spread over the ground covered since the last
  frame, or at speed they are beads on a string.
- **How a control is shaped is `SteerCurve`, per method.** Views are `CameraView`, saved by index: append only.

`CarPreview_View_<body>_{Far,Bonnet,Driver,Back,Lean}.png` come out of `Render Car Drive Preview`.

### The cockpit

- **Every car has its own**, built by `Tools/Blender/cars/cockpit.py` from a style in the car's own script. The body is
  hollowed out first; it used to be a closed box with a lid at the window line, and that lid was all a driver saw.
- **The eye is found and not placed.** `cockpit.py` stops with an error unless the road shows from twelve metres, forty-five
  per cent of the picture is glass and the rim is under the horizon. It writes the eye, the dials and the wipers to
  `<Car>.cockpit.json`, and `CabinModels` reads them from there.
- **One mesh and one material** (`Horizon/Cabin`): colour and baked shade in the rgb, what it is made of in the alpha.
  Between 0.80 and 0.97 the alpha is the shade of cloth, which is what `_HorizonCabinTint` puts another colour on.
- The hands, the wheel and the wipers are parts of their own, moved by `Cockpit`. `CockpitDirector` tells it whether
  anybody sits there, how much it rains, and shuts the doors on the sound.
- Rain on the glass is kept off the dashboard by a stencil the cabin writes.
- A part shared by all cars still needs an asset per car: `ReplaceAsset` on one path thirteen times took the hands out of
  the twelve cars before.

### The frame rate

`FrameGovernor` gives things up one at a time while frames come late: grass, plants, traffic, bloom, and the resolution
last. It waits longer each time a step back up did not hold. **It writes the render scale in a player only**; in the
editor that is the asset. `DriveDebugOverlay` says how much has been given up.

## What the phone feels

This is played on a phone and the phone was never used as an output: no `Handheld.Vibrate`, no gamepad
rumble, nothing, while `Impacted`, `IsShifting` and `SurfaceRoughness` were all published and read only
by sound.

**Not `Handheld.Vibrate`.** It is a fixed half-second buzz with no amplitude — long enough to still be
running when the next corner arrives, and identical for a kerb and for a parapet at speed. The whole
value here is that a graze and a crash feel different, which needs a duration and an amplitude, so it
goes through `VibrationEffect` over JNI.

**Events only, never a continuous rumble.** That is `ContactAudio`'s distinction and it is right twice
over: a scrape is a state and belongs to sound, which can hold a level, where a motor asked to hold one
drains the battery and arrives as a buzz that swamps the moments worth feeling. Three of them — hitting
something, the next gear taking the load, and the tyres finding the verge.

**Wheelspin is deliberately not one, and it is the interesting omission.** It was on the list and it is
a state: a wheel lit up for two seconds out of a hairpin is either one tick that says nothing about the
two seconds, or a stream of them, which is the buzz again. It already has a voice, and the tyre squeal
is driven off exactly that number.

**There is no `PlayerSettings` property for VIBRATE** the way there is `forceInternetPermission`. Unity
infers it from whether `Handheld.Vibrate` survives stripping, and this calls the vibrator through JNI,
so the inference has nothing to find. `AndroidManifestPermissions` edits the *generated* manifest rather
than dropping one into `Assets/Plugins/Android` — that file **replaces** Unity's main manifest rather
than merging with it, so a file holding one permission is a file holding no activity, and the app
installs and will not launch.

**None of it is observable outside a device**, which is the cost structure this file already records
for `REQUEST_INSTALL_PACKAGES`. So `HapticsDirector` publishes what the last pulse asked for and
`DriveDebugOverlay` prints it: the tuning happens at a desk and only the last step needs a phone.

## The wind

Nothing in this world moved on its own. The complete list was the sun, the traffic, four material swaps
every sixteen seconds at the lights, two a day at the windows, and two particle systems — park at noon
in clear weather with no traffic in frame and the picture was perfectly still.

**The sway rides on the vertex colour's alpha, which was free.** This project has exactly one custom
shader and all of the vegetation and all of the water go through it, and it had only ever read
`colour.rgb`. So a wind mask costs no extra vertex attribute, no second material, no draw call and no
triangle, and it reaches every plant in the world at once. The rebuild comes back with the identical
triangle count and the identical heaviest tile.

**The channel is inverted: the shader reads `1 - alpha`.** Everything here writes 255, which under that
reading is rigid, so terrain, buildings, roads and anything anybody forgets to mark stay still. The
other way round, one missed call sets a hillside swaying. That is `GroundSurface`'s rule about untagged
geometry — being wrong has to be invisible rather than catastrophic.

**`MergeTinted` had to stop writing the whole `Color32`.** It assigned the tint over all four channels,
so every tree in the world would have been flattened back to rigid at the moment it was given its
green — and the count in the log would have said so while the picture said nothing.

**The sway is in all three passes.** Left out of `ShadowCaster` the wind moves a canopy and leaves its
shadow standing, which is worse than no wind; left out of `DepthOnly` the depth disagrees with what was
drawn.

**Shrubs and grass move less than trees, and not for the reason it looks.** A real bush moves more than
a spruce — but a bush here is two metres of four facets, and the same absolute push that reads as a
canopy breathing reads on a shrub as the whole plant sliding along the ground.

**`WindDirector` is the one wind.** The moment more than one thing sways they have to agree, and trees
leaning north-east over a lake rippling south is two weathers in one frame. Global rather than per
material because the vegetation is merged into terrain tiles by the thousand and shares a material with
the ground it stands on.

**The water's swell fades out in the shallows.** This world's water meets its land as a mesh edge with
no foam behind it, so every centimetre the surface moves horizontally is a centimetre the waterline
moves across the beach.

**Both are counted in the build log and warned about at zero**, because this is the one thing here a
picture cannot check at all: a still frame of a swaying wood and a still frame of a dead one are the
same photograph. **The swell count came back zero twice, and the feature was fine both times.** First
the report sat beside `Water: N bodies`, which counts *plans* — the tiles are built thousands of lines
of work later, so it ran before a single water vertex existed. Then the fix for that silently failed to
apply because the anchor it matched spanned two lines. The instrument was wrong twice and the thing it
measures never was, which is why the counter is worth more than the swell.

**The clouds and the windmill are both done now.** Clouds did mean authoring a sky rather than
rotating one, which is what *The sky* is; they drift on `_HorizonSkyDrift`, written by this same
director, because a sky moving one way while the trees lean another is two weathers in one frame. The
sails did need a transform of their own, exactly as this paragraph used to say — `Spinner` reads the
same `_HorizonWind` global the vegetation does, so the mill and the trees cannot disagree about the
weather. See *Things that move* for what pulling them out of the tile mesh cost and for the fault in
their geometry it exposed.

## Traffic that says what it is doing

The traffic has braked for the player since `GapAhead` learned to treat them as an obstacle, and it
showed it with nothing at all. The tail lamps were a single binary day/night material swap on a
`TownLights` group, so a car stopping dead at a signal looked exactly like one cruising past it, at
every hour.

**The lamps are a number on the renderer now, not materials.** See *The modelled cars*. Night is the global
`_HorizonHeadlights`, which `TownLights` writes for its `Headlights` group. What follows about when they are
lit still holds; what follows about slots and material arrays is how it was.

**The lamps left the group, because that mechanism cannot answer this question.** A `LitGroup` swaps a
whole set at once between a day material and a night one, which is right for a window and wrong for a
lamp that also has to know about a brake pedal — and two writers on one material slot is the failure
this file keeps naming.

**The braking flag is taken at the line that already decides between the acceleration and the braking
rate.** Anywhere downstream would be a second opinion about whether the car is slowing, and the lamps
could disagree with the speed being integrated on the next line.

**Not any deceleration at all.** These agents ease off constantly — for a limit, for a corner, for a
gap closing slightly — and lighting up for all of it is a motorway where every car brakes forever,
which reads as broken rather than as busy.

**The material array is cached per car and assigned only on a change.** `Renderer.sharedMaterials`
allocates a fresh array on every read, so the obvious spelling is ninety-six allocations a frame in
driving code.

**Night is on `VehicleLights`' thresholds and not the group's**, which differed by a quarter of a stop:
the traffic used to light up a full minute of game time before the player's car did, which is a road
that looks like it knows something you do not.

**The player's car has a reversing light, and it is a lens of its own rather than a colour.** The
cheap version — turning the tail cluster white while the car backs up — reads as the lamps having
failed, because what says "reverse" is white *beside or inside* red and the contrast is the whole
signal. `CarMeshBuilder.ReverseSubmesh` is carved out of each tail-light unit, and which piece of it
depends on the unit: the white centre of the innermost ring on a round cluster (the R34's and the
Supra's), the inboard end of the lowest block (the 190E's, the E30's, the G-Klasse's), a band across
an upright lamp (the F-150's), the lower third of the innermost bar on the fastback.

**It used to be two free-standing white squares emitted after the style switch**, on the argument
that every real car puts the lamp in the same place whatever the red lenses look like. They do not —
a reversing lens is part of the tail-light unit — and switched off, which is how the player sees it
nearly all the time, the squares were grey and read from the chase camera as two lamps missing from
the middle of the tail. It was reported from the car. `ReportBodies` now prints each body's lens area
and **its distance from the red lens on the same side**, and warns past a centimetre. Not a bounding
box: the two clusters are mirrored, so the red together spans the whole tail, and "is the white inside
the red's bounds" passes for a lens anywhere between them — the old squares included.

**Driven off `VehicleController.IsReversing` and never off the pedal**, which is the fault recorded a
few lines above about the brake lamps waiting in the same place: the brake pedal doubles as reverse
below walking pace, so a lamp on the pedal lights every time anybody stops.

**Player bodies only.** Traffic bodies go through the compacted path and there are up to ninety-six of
them — a slot each for a lamp nobody can see them reverse with is ninety-six draw calls for nothing.
A remote car gets the slot but nothing drives it: **nothing on the wire says whether somebody else is
backing up, and a lamp guessing would be a lamp that lies.** It needs the slot all the same, because a
materials array shorter than a mesh's submesh count draws the remainder in Unity's magenta — which is
also why both of `CarPreviewRenderer`'s two tables gained a sixth entry.

**And the lamp can be photographed lit now, which it could not before.** `VehicleLights` lights it off
`IsReversing`, which needs Play mode, so every picture of it was of the lamp off. `CarPreviewRenderer`
takes `CarPreview_Tail_<body>_Reverse.png` with the two lamp slots swapped to `M_TailNight` and
`M_HeadLampLit` for one frame — the materials the game itself swaps to — close and nearly straight
behind, because the subject is a lens a few centimetres across. A lamp that can only be judged unlit is
judged wrong.

**The player's indicators and horn** are `VehicleSignals`, with `SignalControls` for thumb and keys. The lenses are two
slots at the end of the player's own bodies, carved out of the lamps by `indicators.py`; a remote car has neither, since
nothing on the wire says it. One goes off by itself once the car has turned and is straight again, read off its heading.
The horn makes the nearest car ahead hurry and move over (`TrafficDirector.Honk`), at most once in four seconds.

**Traffic indicates too.** The turn is chosen forty-five metres out, or three
seconds, and read from the road left to the road joined. Never from the connector's own ends: a turn is cut
across the junction, so its curve starts and stops at angles of its own.

**A Play-mode run that measures found four faults no build check could**, all of them older than the models:

- *Cars inside one another.* A new place was tested against the rearmost car of its lane only.
  `TrafficDirector.Clear` asks the whole pool, once, for a spot about to be taken.
- *Cars through the tail of a queue.* The look-ahead was 22 m and stopping from motorway speed takes a hundred.
  `SafeSpeed` is what a car can still brake from, given how fast the one in front is going.
- *Cars on grass.* The motorway's lanes ran on at the carriageway's offset where `MotorwayTerminusBuilder` has
  brought the carriageways together, and the on-ramp's lane eased across the verge beside its wedge, seventy
  centimetres too low. Each surface's own builder says where a lane on it is now: `LanePoint`, `LaneAcross`.
- *Three in four turned round at the city gate*, because only the sibling lane counted as the way back.

A connector bends about where its two lanes would meet, not about the node. The node is on the centreline and
the lanes are not, so a car carrying straight on used to swerve towards the oncoming side and back.

## Traffic that can choose

Fourteen courses and one shape of road network: **a chain**. `OnwardRoad` hangs each road off the end
of the one before it, which is what makes the pass, the Ebental, the Kalkgrat, the Meerenge and Yalıköy
one drive — and it means a car in this world has never once made a decision. Everything it can do at
the end of a lane is carry on, or, at a dead end, turn round. The Stadtfeld leg has been tarmac since
it was built, closes the only ring in the world, and had never had a car on it.

**Nothing had to be invented, and this file said otherwise for a long time.** A lane already carries an
entry node and an exit node; `AddConnectors` already builds one turn for every pair of lanes meeting at
a node they share. So a fork is three things that already existed: a cut in the parent's lane pair, a
node at the cut, and the branch's own pair ending there. That is the realisation
`AddInterchangeLanes` recorded about the on-ramp — *"The file used to say this could not be done
without inventing something; it could"* — applied a second time, and the second time it was cheaper
than the first.

**A fork is a town entrance as far as the cut loop is concerned**, which is why `TrunkCut` exists.
`AddTrunkLanes` already broke a road wherever a settlement hung a junction on it, sorted by distance
along; a fork produces the same triple and goes through the same insertion. The alternative is a second
cut loop with its own sort, agreeing with the first until one of them is changed.

**The gap at the mouth is `TrunkForkBuilder.MouthHalfWidth`, read from the builder that laid the
throat.** A lane has to stop short of a junction so the connector *is* the turn rather than a swerve at
the end of a straight, and how far short is how wide the bell is — a number that class already computes
from both shapes. `MouthHalf` answers exactly this question for a town entrance from the street graph;
this is the same question with the fork's own answer, not a constant beside it.

**The parent is named by reference, not by an index into the chain.** Every road arrives at `Build` as
an `IRoadPath` and the caller holds the same object, so identity cannot be got wrong — where an index
into a list that has grown to five entries would silently cut the road next to the one meant, and the
symptom would be a mouth in open country a kilometre from the tarmac. `Build` keeps the set of roads it
actually laid lanes on and errors when a branch names one that is not in it, because a fork off a road
with no lanes is a branch hanging off a node no lane ever reaches: it builds, it validates, and no car
can get to it.

**The far end is Hochstadt's own gate node and not a synthetic one**, which is the whole of how the
branch joins the city — the same single fact `joinsATown` already turns on for the motorway. With a
node of its own there, the Stadtfeld's traffic would have nothing to do at the end of the road but turn
round, three hundred metres short of a boulevard. `HochstadtLayout.EastGateNode` is derived as the node
after the gateway rather than written down, for the reason `GatewayNode` is.

**And no settlement is handed to the branch's own `AddTrunkLanes` call, even though there is one at its
end.** A town's `AlongTrunk` is a distance measured along *the road that town sits on*, and Hochstadt
sits on its arterial — so cutting the Stadtfeld road at those distances would break it at five places
that mean nothing on it. That is the fault `AddTrunkLanes`' own remarks describe and the reason the
parameter may be null.

**`ReportForks` is the instrument, and what it measures is whether anybody gets a choice.** Every number
about this feature can be right — the branch's lanes laid, the node allocated, the parent cut in the
right place, the log printing a length — and if the cut landed where no connector could be built, what
ships is a road with cars on it that all carry straight on. That is indistinguishable from the fork not
being wired, in a picture and from the driver's seat. So the check counts the ways on out of each driven
lane that *ends* at a mouth: **three lanes arrive at the Ebental fork and the least-served of them has
two ways on**, which is the least a fork can mean — carry on, or turn off. Under two is an error, not a
warning: a fork with one exit is a road that widens.

**This is one of the few features here a picture cannot check at all**, and it gets measurement instead,
the way the surfaces and the wind do. Nothing ticks outside Play mode, so a saved scene has the whole
traffic pool parked wherever it was left; there is no frame anywhere that distinguishes a wired fork
from an unwired one. What the numbers say: 34 trunk lanes over 66.5 km against 32 before, **all 1366
lanes lead somewhere**, all 34 are inside their carriageway, and every connector is flush to 0.0 mm.
That last pair is what says the new lanes were baked against the right `RoadShape` — the fault
`CheckLanesFollowTheTrunkRoad` exists for, on a road that had been in its list, uselessly, since before
it carried anything.

**Both circuits are empty of traffic on purpose.** The Weissjoch has its lanes from `Interchange`, not from a fork.

## The car in its own shadow

**The bodywork was mottled with hard-edged dark patches, and it was reported from the car.** Not from
a build log, not from a check, and not from any of the four hundred and sixty pictures this project
takes of itself — because none of them is of the thing that went wrong.

**This project photographs its world, its HUD and its cars, and had never once photographed the frame
the game is played from.** The world previews stand on the carriageway at eye height and look along
it: a camera where a car would be, with no car in it. The car previews are a studio — a turntable
against a flat colour with post deliberately off, because that image is also the garage thumbnail. So
the one object that is in every frame of the shipping game, nearest to the camera, at the highest
pixel density and carrying the only above-one materials in the near field, appeared in no picture
taken through the pipeline that draws it. A whole class of fault was invisible here: **anything whose
artefacts scale with how close a thing is to the camera.**

**It was shadow acne, and four frames differing by one setting each is what said so.** A single
picture of a blotchy frame says the frame is blotchy and nothing about why; shadow-map stepping, a
quarter-resolution bloom pyramid and an edge filter all read as "fragments near the car" in a still.
`DriverPreviewRenderer` takes the same frame as shipped, with the shadow distance back at 50 m, with
the bloom volume at zero, and with no sun shadow at all. Bloom made no difference. **No sun shadow was
clean.** And the shipped and the 50 m frames were both blotchy *in different shapes* — which is the
tell that settles it: a real shadow is the same shape at any distance and merely coarser, so a shape
that changes when the cascade does is the map undersampling its own subject.

**The two pipeline assets had disagreed about the shadow bias since they were written, and the number
they disagreed in is not the number that matters.** PC carried `0.1 / 0.5` against mobile's `1 / 1`,
which reads as a small difference. URP's bias is in **shadow-map texels**, so it is only comparable
once multiplied by the texel: 0.78 / 3.90 cm on PC against 12.70 / 12.70 on mobile. A normal bias
three times too small, on **the asset the editor runs** — which is why the phone has never shown this
and why the only person who could see it was somebody driving in the editor.

PC's normal bias is 1.5 now, and that number is not "the smallest that looked clean". It is 11.7 cm,
which is where mobile has always been. **The two assets agree in world space rather than in texels**,
which is the unit the artefact happens in — and it is the smallest tested value that clears the
bodywork, because peter-panning grows with the bias and the frames confirm the change is doing one
thing: measured against the same frame at the old bias, the difference is 4 % of pixels on the car,
1.3 % on the verge and **zero on the carriageway ahead**.

**The depth biases still disagree by a factor of sixteen — 0.78 cm against 12.70 — and nothing has
measured it.** It is left alone rather than tidied: the fix above is one verified change, and a second
unverified one in the same commit is the "fifty changes each of which looks right alone and none of
which can be attributed" failure the tone map's own notes record. It is written down here so the next
person finds a named question rather than a silent disagreement.

`ValidatePostStack` prints both biases every build, **in world centimetres and not in the texels the
asset stores**, for exactly the reason they were able to disagree in silence.

**One measurement in this hunt was worthless and is worth recording.** A patch of the boot lid was
sampled for local variance on the theory that acne is high-frequency detail on a surface that should
be smooth. It returned 16.0 for the shipped frame, 16.0 for the fixed one and 15.9 for the frame with
no sun shadow at all — a metric that cannot separate the presence of a shadow from its absence is
measuring something else, and quoting it would have dressed a broken instrument as a result. The
pictures were unambiguous and were used instead. *Fix the instrument before trusting the reading*, and
where it cannot be fixed cheaply, say which instrument actually answered.

**What the driver's frame is for from now on.** `Tools > Horizon > Render Driver Preview` shoots at
1920 × 1080 and not the other tools' 1280 × 720, and that is load-bearing rather than tidy: every
fault it exists to catch is measured in pixels against a fixed world size — a shadow texel, a bloom
mip, an FXAA span — so photographing them at two thirds of the resolution the game runs at makes every
one of them look two thirds as bad, which is the direction that ships. The pose comes from
`ChaseCamera.SnapToTarget`, the method that already places the rig after a respawn, for the reason
`PhotoMode.ShowcaseAt` and the gauges' `LayOutFace` are public: a tool carrying its own copy of a
distance, a height and a look-ahead photographs a framing the game does not use.

**It is a menu item and deliberately not part of `Rebuild`.** The HUD and map previews run at the end
of every build because a canvas is cheap and its faults are structural; three diagnostic variants of a
world frame are a hunt, and a hunt belongs where somebody asks for it.

**Two of the six frames go through the mobile pipeline now, and it took a second fault to put them
there.** Frames 1 to 4 are `PC_RPAsset`, because that is what the editor runs and the shadow fault was
PC-only. Frames 5 and 6 switch the quality level to reach `Mobile_RPAsset`'s ambient occlusion
renderer and put it back — the one thing on the High preset that no camera in this project could
reach, which is how it came to stain the player's car for two commits with every log line reading
correctly. See the ambient occlusion entries under the performance budget. What is still not
photographed is the *cost* of any of it; that needs a device.

## The light in the shade

`TimeOfDayController` set `AmbientMode.Flat`, which is one colour for every face of every mesh in the
world. Under a single directional light on flat-shaded geometry, ambient is most of what a surface
facing away from the sun has — so a rock cliff was one slab, a plan view of the terrain was one colour,
and a low-poly canopy in shadow had no form in it whatever. It is Trilight now: sky above, fog at the
horizon, a warm bounce from below.

**It costs nothing, and that is verified rather than assumed.** Unity fills the same seven `unity_SH*`
vectors whichever mode is set — Flat writes the constant term and leaves the linear one zero, Trilight
writes both — and `SAMPLE_GI` runs the same instructions either way. No pass, no variant, no keyword, no
memory. Nothing in this project bakes GI (no lighting settings asset, no lightmaps, no probe groups), so
that branch is the one every renderer in the world already takes. Only `AmbientMode.Skybox` would have
needed a convolution.

**The three colours are derived, not authored.** The equator is `RenderSettings.fogColor`, already
computed and already weather-desaturated; the sky is the same ambient the flat mode used, pushed towards
that fog; the ground is the one new field, `TimeOfDayProfile.GroundBounce`. A colour and not a gradient,
because the world's albedo does not change with the hour — the light on it does, and `AmbientColor` is
already that.

**The mean must not move, and it took four attempts to make it not move.** Every colour in this
project was chosen against the flat ambient; if the average changed, all of them would want looking at
again, and a world uniformly a tenth brighter simply looks like a world. Each of the four failed
differently and not one of them would have shown in a frame.

- **Sum the three gains to three.** 1.30 / 1.15 / 0.55 averages to exactly one on paper and measured
  **4.0 % bright**. Unity convolves the three rather than averaging them, and the equator band covers far
  more of the sphere than either cap — so the gain above one happened to be sitting on the band that
  counts.
- **`RenderSettings.ambientLight` is not a fourth field. It is `ambientSkyColor` under another name.**
  Writing it after the three, to leave a tidy record of what the flat value would have been, overwrote
  the sky band with the equator's colour: sky and equator printed as the same three numbers, a facet
  facing up gained **nought** per cent, and the world came out **12.8 % dark**.
- **Which then broke the check itself.** With nothing writing the flat value, there is no flat value left
  in the scene to read — so the validator captured the sky band and compared Trilight against its own
  sky, reporting the world **44 % dark** on a build where the gains were nearly right. The controller
  publishes `FlatAmbient` for it now: once the three bands are written, only the code that computed the
  flat colour still knows it.
- **And the gains were in the wrong space the whole time.** `RenderSettings`' ambient colours are gamma
  and the probe is built from their linear values, so scaling a gamma colour by *g* scales the light by
  *g*². A pair of gains chosen to cancel does not cancel. Applied in linear instead, the same shape reads
  within one per cent of neutral, and the parametrisation falls out of it: **leave the equator alone and
  let the two caps deviate about it.** 1.45 and 0.50, measured rather than chosen — about +25 % on a
  facet facing the sky against −25 % on one facing the ground.

All four were found by `ValidateAmbient`, each on the build that introduced it. It sets Flat, reads
`RenderSettings.ambientProbe` back and evaluates it up, sideways and down; sets Trilight and does it
again; prints all six and the mean drift, and warns past five per cent. It asks the engine rather than
this file's arithmetic about what Unity does with three colours — the rule `ValidateSurfaces` states for
itself — and it warns when both readings come back identical, because a probe that did not refresh is a
measurement of nothing and reads exactly like a pass.

**A throwaway bench found three of the four in about a minute each.** The full rebuild is twenty minutes
and this question needs none of the world: a `[MenuItem]` that sets the two modes, evaluates the probe
and prints the ratio is thirty lines. It is not kept — the check that ships is `ValidateAmbient`, which
measures the real controller against the real profile — but the sweep it ran is what turned "the gains
look wrong" into "the gains are in gamma".

## The ground

The woods were given three greens per species and it cost nothing, because a colour on a vertex is free.
The ground never got the same treatment, and it is far more of the frame than the trees are: every
meadow was one flat tone from the verge to the fog wall and every rock face was one slab.

**One call site, and everything already flows through it.** `TerrainTileBuilder.AddTriangle` picks
grass, rock, a region's own ground, a parcel, snow or sand, and then writes the colour three times. The
wander goes on the line before that, so it covers all six without knowing about any of them — the same
argument `SandTint` and `SnowTint` are already justified by. No triangles, no draw calls, no materials.

**Three terms, because they do three different jobs.** *Patch* moves value over about two hundred
metres, which is what makes one meadow a different meadow from the next. *Warmth* moves red against blue
on a **differently scaled** lookup, so a field can go yellower without also going lighter — one lookup
driving both gives a single light-to-dark axis, which reads as shading rather than as ground. *Facet* is
per triangle, and it is the one that makes flat-shaded terrain read as crafted rather than as a solid.
That last is the whole visual idiom of the reference art and this world had none of it.

Rock leans on the facet term and snow leans away from all three: stone is faceted by nature, and snow is
the brightest thing in the world, where variation reads as dirt rather than as drift. A parcel keeps only
a fifth of the patch term, because a ploughed field is uniform and that uniformity is exactly what makes
it read as a field — the share is the region weight that already decided its colour, so nothing new is
measured. The facet term still applies, so a field is a field with texture in it.

**It broke three build counters, and the fix was to stop counting by colour.** `CountTinted` read
`mesh.colors32` back at stride three and matched exact rgb; it is what printed the shoreline, the snow
line and the Bahçe's blossom drift, two of which warn at zero. Every tint now wanders, so all three would
have come back nought on a world with nothing wrong with it. **A tolerance would not have rescued it
either** — the petal and the snow sit about forty levels apart in a world where either may wander thirty,
so the distance telling them apart would not have been reliably smaller than their separation. The tile
builder counts them as it chooses them, before anything has wandered, and the numbers came back
identical to the build before: 23 756 sand, 69 728 snow, 2 884 petal. It is also three fewer whole-array
allocations per tile across nineteen hundred tiles.

## Woods that end

`LandRegion.Weight` faded a region *in* over `EntryFade` and never faded it out, so a region ran from
`StartAlong` to wherever its road finished. That is right for a country — the far shore of the Meerenge
is Anadolu for the rest of the drive — and exactly wrong for a wood, which is a thing you come out of.
`EndAlong` is what makes "here and not there" expressible at all, and the exit reuses the entry's fade
length rather than carrying one of its own: a belt soft on one side and sharp on the other reads as a
fault rather than as an edge.

**The along test had to go into `Reaches` as well, and that is the quiet half.** That predicate decides
*which* region a tile gets — `PrototypeSetup.RegionFor` takes the first entry in its list that reaches —
so a belt still claiming tiles past its own end would shadow whatever lies behind it. The Ebental would
have lost its parcels, its orchards, its bales and its avenue wherever a wood overlapped, and the build
would not have said a word: the tiles would simply have come out as somebody else's country. For the
same reason the two belts are listed **first**. Neither of them overlaps a region that exists today, and
they are written in the position a belt has to be in because the next one will.

**Two woods, on the two roads that had no region at all.** The Talwald is two kilometres on the pass's
lower slopes, so the climb begins inside a forest and drives out of it; its bounds hang off
`MountainPassCourse.TownEndDistance` rather than being typed, so retuning the arrival moves the wood with
the town instead of leaving it standing over the last houses. The Kalkgratwald runs up to three hundred
metres short of the tunnel portal and is there for what is on the far side of the bore rather than for
itself — the class note on that road already records that its reveal was designed for a distance this
world does not have, and the contrast either side of 280 m of rock is what it does have.

Both use the three knobs the Weissjoch is woody by, and they are three rather than one: `TreeDensity`
divides the candidate grid and is therefore the only one that can put down *more* trees than were
offered; `ClumpThreshold` is the share of hillside that is clearing, and at the world's 0.34 two thirds
of a forest is a gap; `TreeMaxSlopeDegrees` is the one nobody expects, because the world's 30° was chosen
against a mean face angle and `MountainField` blends between legs with an inverse-fifth power, so the
middle of a slope is far steeper than its average and a wood on one comes out in stripes.

**What it cost: a tenth of the world total, and nothing at all on the heaviest tile.** 12.67 M
vegetation triangles to 14.01 M, and `Terrain_-16_-6` stayed at 26 284 — the record is held by the
Weissjoch's switchback stack and neither belt is anywhere near it. Growing the world costs streaming;
growing a tile costs frame time, and only the second is a budget. The tree line still reads 160 m, which
is the line that says the elevation axis did not leak.

**No woodlots in the Ebental, and the obstacle is not the one it first looked like.** The avenue was
the visible half: `PlantAvenue` sat inside the `tileRegion.Farmed` block with the orchards and the
bales, so a belt between the fields silently deleted the poplars standing beside it. That was an
accident of the four having been written together — an avenue is planted along a *road*, its stations
are walked off one carriageway, and the list is empty unless a road was handed in, so it can never
plant a poplar the Ebental's own road did not ask for. It is out of that block now and a woodlot no
longer costs the avenue — **and the gate turns out to have been costing twenty poplars already**, on
tiles at the region's own edge that `RegionFor` did not quite award to it. 447 to 467. Nothing had ever
reported that, because a count only means something against another count.

**What actually stops it is that a region is resolved per tile.** `RegionFor` returns one region for a
168 m tile and `TerrainTileBuilder` then asks it for a weight per triangle — so the *strength* of a
region varies smoothly across a tile while its *identity* does not. A belt inside farmland therefore
takes whole tiles away from the Ebental, and those tiles lose the parcel palette, the orchard rows, the
bales and the walls outright rather than fading out of them: a square edge across a patchwork valley,
which is worse than no wood at all. Nothing else in the world has hit this, because every region here
borders `None`.

The two honest ways out are per-point region resolution in the tile builders, or letting a belt inherit
its host's `Farmed` and field palette. Both are their own change, and the second is probably wrong —
a wood with a ploughed field showing through it is not a wood.

**Wildflowers ride on the grass rather than on a scatter of their own.** `ScatterTufts` was the only
scatter the region had never been given, and it is already banded between `TuftClearance` and
`TuftMaxDistance` — a strip about twenty metres wide beside the carriageway, which is the only place a
thirty-centimetre plant can be seen from a car at all. A grid of its own would have had to be told the
same thing twice and would have planted flowers across hillsides nobody can resolve them on. Two head
colours and not one, for the reason there are three conifer greens, and both tinted so they fold into the
one merged draw call. 5 683 of them among 130 551 tufts, counted on their own line and warned at zero:
they replace grass rather than adding to it, so a share that never fires moves no other number in the log.

**The far-field falloff is a region knob now, and the reason is that the global is right for a
mountain.** `VegetationShape.FarDensity` thins what stands more than a hundred metres from a carriageway,
and its own remarks already record that a switchback stack has no such ground and nothing to thin. The
reverse is what made open country look empty: a road across a valley floor has almost nothing *but* far
field, so half of everything past that line was removed and the middle distance came out bare between the
verge and the horizon. The Ebental and the Bahçe keep three quarters of theirs. It is a region knob and
not a global one because the two mountains own the world's heaviest tiles and this is the one setting
that would grow exactly those.

## The sky

There were two, and neither was driven. The fair sky was Unity's stock `Skybox/Procedural`, which reads
the sun's direction and nothing else this project decides; the bad one was a fixed grey ramp on a 64×32
texture, swapped in above `Overcast` 0.60 with hysteresis. So **Hazy, at 0.45, had never changed the sky
by a single pixel**, and the grey one read exactly the same at midnight as at noon — the bug this file
recorded under *The frame* and proposed to fix by driving that texture's exposure. That fix would have
made the rain sky dim and left Hazy as wrong as before.

`Horizon/Sky` is one material for every hour and every weather. A horizon-to-zenith dome, a cloud layer,
a sun disc, and `Overcast` thickening the cloud and flattening the dome. There is nothing left to swap,
so the hysteresis is gone with it.

**`Bootstrap.unity` is the scene that renders, and nothing here had ever written its sky.** `GameBootstrap`
loads the world additively and never calls `SetActiveScene`; `RenderSettings` is per-scene; both scene
files carried `m_SkyboxMaterial: {fileID: 10304}`, Unity's built-in default. The game looked right only
because `TimeOfDayController` rewrote the skybox into whatever was active every frame — and
`PrototypeSetup` had only ever *read* `RenderSettings.skybox`, to capture the default and hand it back to
a `clearSky` field that `AssertReferenceAssigned` was happy with. **It is also the only fault in this
feature that a picture actively hides**: `Rebuild` leaves the editor with Bootstrap active, so every
preview frame this project takes already uses those settings. Bake the sky into the world scene alone and
the pictures come back perfect while the build ships a stock blue dome. Both scenes are written now, and
the build names both.

**Everything the clock drives is a global uniform, declared outside `UnityPerMaterial`.** A skybox has no
renderer, so `MaterialPropertyBlock` is not available; writing the material would leave `M_Sky` modified
in a player's working tree the moment they tried the rain, which is the hazard `TownLights`,
`WetSurfaces` and `QualityDirector` all document. The project already had the pattern in `_HorizonWind`.
If one of those names ever appears in `Properties` as well, the serialized value shadows the global and
the sky renders a plausible static dome — which reads as a wiring fault and sends the reader to the wrong
file, so `ValidateSky` asserts that none of them do.

**The horizon is the fog colour and that is forced, not chosen.** Fog is exponential-squared against a
600 m far plane, so every distant ridge resolves to exactly `RenderSettings.fogColor` — and a skybox is
not fogged. Any other colour at the skyline is a seam under every horizon in the game, and the overview
frames that turn fog off are where it would show first. The zenith cannot be had the same way: at dusk
the fog is a warm gold and the sky overhead is a deep violet, and no darken-and-shift produces violet
from gold. That one is a gradient of its own, and it is the only new field the profile gained.

**The cloud is a plane projection, not a lat-long lookup and not noise in the fragment shader.** Two taps
of one 256² texture at `dir.xz / max(dir.y, floor)`, and the reason that matters most is not the ALU
count: perspective foreshortening falls out of the projection for free, so cloud cells converge towards
the skyline exactly as they do overhead, which is what reads as sky at a 60° field of view. Composited to
three flat tones through narrow `smoothstep`s — never `step`, which crawls on a mipped minified field
once the sky is moving. The drift is `WindDirector`'s, not the clock's: trees leaning north-east under a
sky sliding south-west is two weathers in one frame, and `Horizon.Atmosphere` cannot see that class
anyway. Wrapped in texture UV, and play mode only, so preview frames stay comparable.

**The field is flattened to a uniform distribution before it is written, and the log is what said it had
to be.** An octave stack sums to something roughly Gaussian about a half, so almost all of its values sit
in a narrow band: measured on the first bake, a clear sky covered 12 % of the dome and Hazy — one notch
along — covered **73 %**. Equalising is a monotonic remap, so it moves no cloud and changes no shape, only
the spacing; what it buys is that a coverage threshold now means very nearly the share of sky above it,
which is what makes the two constants choosable rather than guessed at. The report thresholds the
**mixed** field rather than the broad channel, because two fields lerped together are narrower than
either and the shader mixes them.

Two more taps came later: a slow one that gathers the clouds into banks with clear sky between, and one a step
towards the sun that gives a cloud a lit side. At night there are stars, and a moon opposite the sun; under
`Overcast` a cloud's base is lifted to near the horizon's colour, or a wet afternoon is white holes in a black
ceiling. `Sky_Moon` is the frame for it.

The noise is hand-rolled, and that reverses `SurfaceRelief`'s rule for a different reason than that one
gives. This bakes once, so Unity's Perlin ought to be right — except that it cannot be made to tile: its
permutation repeats with period 256, so the only sample range that wraps exactly spans 256 lattice cells,
which at 256 pixels is one cell per texel. That is white noise. A tiling failure shows in the frame as a
hard vertical line in the sky at one bearing, which reads as a rendering bug rather than a texture one,
so the generator measures its own seam.

**The sun disc is the only additive term, and that is what keeps the sky out of the bloom.** Bloom's
linear threshold is about 1.26 with the knee opening at 0.63; everything else the shader produces is a
chain of lerps between pushed colours, and a lerp cannot exceed its inputs — the brightest of which is
the noon fog at about 0.75. So the sky cannot bloom by construction rather than by discipline. The halo
is a lerp for the same reason: written as an add, a halo on a bright afternoon lifts the whole sunset
quadrant over the knee. The disc is the light's intensity times 3.2, which puts it above the headlamp
lens at 2.4, and it carries `sunDim` and a `(1 - alpha)` term, so a cloud drifting across it puts it out
and full overcast removes it without a second knob. It uses the **chord** and not `1 - dot`: for a disc
under a degree across the dot form is about 1e-4, which is under `half`'s useful resolution — correct in
the editor and blocky or missing on a phone.

**The environment reflection has to be told, and nothing in this project had ever told it.** There are no
reflection probes here by budget, so the skybox *is* `unity_SpecCube0` — which is why greying the sky was
the fix for a wet road reflecting blue in a rainstorm. Assigning a skybox material is a change Unity
notices; changing what a global makes that material *draw* is not. Left out, the dome would dim perfectly
while every wet carriageway went on reflecting whichever hour the cubemap was last built at: the recorded
bug, moved from the sky into the road. `DynamicGI.UpdateEnvironment` is throttled in play mode and
immediate at edit time, and the reflection dropped to 64 px because it is now rebuilt as the clock moves
rather than once at load.

**`WetSurfaces`' smoothness is deliberately not touched.** 0.46 against 0.34 was tuned against the
painted grey dome, and by day the new rain sky lands within noise of it. At night the reflection
collapses, which is correct — a wet road at night *is* dark except where a lamp hits it. Raising
smoothness to put the sheen back would be tuning a material to compensate for the sky, which is the
"fifty changes each of which looks right alone and none of which can be attributed" failure the tone map's
own notes record.

**The rain sky came back gold, and the term that was missing is the one worth remembering.** A cloud
lit by `lerp(ambient, sun, 0.7)` is a cloud lit by the *sun's hue* whatever `sunDim` has done to its
intensity — so a rainstorm at four in the afternoon came out ochre, which reads as a sunset with drops
falling through it. The share of sun reaching a cloud now falls to nothing as `Overcast` rises, because
under thin cloud you are looking at tops the sun is on and under a rain deck you are looking at a base
it never reaches; and the result is desaturated by the same `Overcast × 0.7` the fog already uses, so
the sky and the air cannot come to different conclusions about how grey the day is. That second term is
the fog's own lesson, restated one system up.

**One thing the pictures say and is recorded rather than tuned: at a grazing angle a wet carriageway
reads as water.** `WeatherPreview_1_Pass_Rain` is right — dark asphalt, a sheen, the markings still
legible — and `_2_Motorway_Rain`, taken nearly level down a long straight, is a mirror. That is Fresnel
doing what Fresnel does and it was true before this existed; what is new is that the mirror now has a
structured sky in it rather than a flat grey dome, and that an up-facing surface gains about a quarter
more ambient under Trilight. Both are correct on their own. The temptation is to pull
`WetSurfaces`' smoothness back, and this file already says why not: that would be tuning a material to
compensate for the sky, which is the failure the tone map's notes record. It wants a drive, not a
number.

**The profile heals itself on a version bump.** `LoadOrCreate` returns an existing asset untouched — that
is what lets a hand-tuned gradient survive a rebuild — so a field added later arrives empty on every
existing checkout, and an empty `Gradient` is black. The sky would still dim, through its horizon, and
still be wrong overhead: half-working, which is worse than not working because nothing reports it. Same
mechanism `VehicleConfigReset` exists for, and for the same reason: a button nobody presses is not a
guard.

**And the first cloud field came back as speckle rather than as cloud.** Three octaves at 4/8/16 with a
weight of 0.15 on the finest, which looks reasonable written down and is not, because equalising
afterwards stretches exactly the middle of the histogram those fine octaves live in. Coarser periods,
more weight on the first, and a `_CloudScale` less than half what it was. The build could not have said
this: the seam was 0.000 and the coverage percentages were correct in every frame it was wrong in.

`Tools > Horizon > Render Sky Preview` photographs four hours against four weathers from one place with a
low horizon, plus two frames aimed by `LookRotation(-sun.transform.forward)` — the only frames anywhere
that would show the disc sitting somewhere the shadows do not come from, and aiming them from
`SunAzimuth` instead would be the second copy of the formula the arrangement exists to avoid.

**Those two are taken at half past two and not at the default hour, because at the default hour the
frame could not answer its own question.** `SunElevation` puts 17.6 h six degrees above the horizon, and
a camera aimed straight at a sun six degrees up from a road in a valley is a camera aimed at the
hillside in front of it: it came back as a warm glow spilling off one edge with the disc nowhere in it,
which is indistinguishable from a disc drawn in the wrong place. A frame that cannot resolve its subject
is worse than no frame, because it looks like an answer — the same lesson the junction previews learned
at ninety metres.
**`Sky_23h0h_Rain` and `Sky_17h6h_Hazy` are the two that carry it**: the first must be dark, which is the
recorded bug, and the second must have cloud in it, which is the setting that had never had any. The
clear frame at 17.6 h is deliberately *not* an acceptance shot — that is the one hour where the old
procedural dome already looked much like this, and a reviewer who opens only that one concludes nothing
shipped.

## The horizon

The world had no background, and it was structural rather than an oversight.
`TerrainShape.CorridorWidth` is 200 m — ground exists only that far from a road — so the whole world
is a ribbon of hillside hanging in an empty plane, which is exactly what `WorldPreview_Overview` is a
picture of. Fog hides the edge from the car, so nobody ever saw the corridor stop. What they saw
instead was that no straight in this game ended in anything: the road ran into a flat wall of fog
colour, and behind it there was never a distance. Half the concept this project is written against is
*wide vistas*.

`BackdropBuilder` is three concentric curtains of faceted ridge, 96 segments each, **1728 triangles and
one draw call for every view from every road in the game.** It is not terrain and it deliberately
meets none of the machinery terrain goes through: no `WorldChunk`, so it is never streamed out from
under a driver; no collider; and above all no level sample, so `MountainField` never hears of it and
cannot lift the ground under a road towards a mountain that does not exist.

**The profile is a sum of integer harmonics, and that is the whole reason there is no seam.** A ridge
line drawn round a circle has to close on itself exactly. Sampling any noise field along that circle
does not close — it leaves one vertical crack at a single bearing, which reads as a rendering fault
rather than a texture one and is invisible from every other direction. `cos(k·θ)` for whole-number `k`
is periodic over the circle by construction. It is the sky's cloud-field lesson arrived at from the
other side: there the wrap had to be measured, here it can be had for free, so it is. The three
harmonics are 3, 11 and 29 — coprime and spread wide, because sharing a factor lines the small shapes
up with the large ones at every repeat and a range with a rhythm in it reads as wallpaper.

**The obvious build does not work, and no picture would have explained why.** A `Background` queue with
`ZWrite Off` — so the ring can never occlude anything — is the safe-looking answer and it produces
nothing at all: URP draws the skybox *after* the opaque queues, filling wherever depth was never
written, so a backdrop that writes no depth is painted over by the sky in its entirety, every frame.
What ships is a feature that builds, logs its triangle count and cannot be seen. It is ordinary opaque
geometry at the far end of the queue, and it writes depth. That it can then occlude is paid for by
where it stands: past 640 m the fog has taken better than nine tenths of anything real, and by
construction there is nothing real out there at all.

**It is placed at 640–760 m and not at three kilometres, and the constraint comes from both sides.**
Geometry beyond the far plane is clipped, so an honest three-kilometre range simply is not drawn;
nearer than about six hundred metres it starts occluding hillside the fog has not finished taking; and
further out the curtain's own hem leaves the plane and is cut off along a hard horizontal line. What a
mountain's distance actually reads as is its angular size, so there is nothing to gain by pushing it
out. The camera's far plane went from 600 m to 900 — free, because this world has no geometry beyond
about three hundred metres from a road — and every camera in the project, the seven preview renderers
included, reads `BackdropBuilder.MinimumFarPlane` rather than carrying its own copy of the number.

**Each curtain hangs 260 m below its own ridge line, and that hem is not decoration.** Over the strait,
or looking out from the col, there is no terrain at all below the horizon for the backdrop to hide
behind — a ring that simply stopped would draw a hard horizontal line across open water. It fades into
the air on the way down instead, and the colour it fades to is exactly `RenderSettings.fogColor`, which
is what the sky already is at the skyline and what every ridge at the edge of the corridor already
resolves to. Anything authored there instead would be a seam along the horizon. That is the sky
shader's own argument for taking its horizon from the fog rather than from a gradient, one object
further out.

**Each road has its own range.** `Backdrop.places` holds, per road, how high the summits stand and how far down
the snow comes, and the shader blends them by distance. Weissjoch is white, the Stadtfeld is low hills.

**All three colours are derived and none of them is a new thing to tune.** The far ring is the air; the
near ring is the same colour pulled 30 % towards the zenith and darkened 16 %; a summit takes a third of
the cloud's own lit colour, so it turns gold at the hour the cloud tops do. Not darkened towards black:
distance in air is a wash towards the sky, and a range darkened instead comes out as a hole in the
picture at dusk, when the sky behind it is the brightest thing in the frame. They are **globals written
by `PushSky`**, for the reason that method already gives at length — the backdrop has no renderer state
to hang a `MaterialPropertyBlock` on, and writing the material would leave `M_Backdrop` modified in a
player's working tree the moment they drove at dusk. `ValidateSky` asserts none of the three is also
declared in the material, because a serialized value shadows the push and what ships is a range that
keeps one colour from noon to midnight while the sky behind it moves.

**The vertical follow is deliberately incomplete.** Followed exactly in Y the rings behave as a skybox
does: correct, and completely inert. Not followed at all, a 640 m ring seen from a col 900 m up sits
more than fifty degrees below the horizon. So the drop is 12 % of the altitude with a hard ceiling of
70 m — climbing the Weissjoch sinks the range by about seven degrees, which reads as having got above
something, and no amount of further climbing can turn it into a hole in the sky.

**It is not `[ExecuteAlways]`, which is the obvious attribute.** It writes a transform every frame, so
it would leave both scenes permanently dirty and hand the author a modified working tree for having
looked at the world — the hazard this file documents against materials and asset writes, met in the one
place where the fix is simply not to.

**And it would have been in no picture this project takes.** Every frame here is rendered from a saved
scene in which no `Update` has ever run, by a tool that builds a camera of its own — so the ring would
have sat around the parked car in all of them, and the one thing built to fix an empty horizon would
have been absent from every photograph of that horizon. `PreviewCapture` calls `Backdrop.PlaceFor`,
which is the argument `VehicleCover.RoofedAt` and the gauges' `LayOutFace` already make.

**It is shown only where the fog is, and that one test does two jobs honestly rather than by
coincidence.** The shots that switch the fog off are the plan views, the overviews and the course
diagrams — cameras hundreds of metres up looking down, which the ring follows and would then draw as a
wall of rock across the middle of the subject. Both the fog and the backdrop answer *what is beyond the
far distance*, and a diagram of the world in plan is not asking it.

**The first ridge line was too low, and only one kind of frame said so.** Looking along a valley the
ring was right at the first try — the ranges behind Seeburg's water read as a far shore immediately. On
the open flat of Anadolu the terrain fills the frame to the skyline and occludes everything but the
summits, and a typical summit stood three degrees over the horizon, which is a bump. **The number that
mattered was the typical rise and not the maximum**: three cosines average a half and the sharpening
power took that to a third, so the ceiling was reached almost nowhere and raising it alone would have
sharpened a few peaks and left the skyline as flat as it was. The exponent came down with it.

`Tools > Horizon > Render World Preview` and the leg previews are where all of this was settled, and
**`WorldPreview_Seeburg_Harbour`, `WorldPreview_Strait_6_Deck` and `WorldPreview_Weissjoch_9_Col` are
the three that carry it** — a far shore across open water, a hem that must not show against a sea, and
a range that must sink rather than clip when the camera is nine hundred metres up. The build log says
`Backdrop: 3 rings, 1728 triangles` and errors at zero, because a world with no horizon in it builds,
validates and drives exactly like one that has one.

## The light on the road

Street lamps have thrown a pool of light on the carriageway since the towns were built, and the pool
was **exactly as bright as the lantern above it**. Both were `LampLitSubmesh` on `M_LampNight`, which
saves a submesh and was written down as reading fine. The night frames disagree: a 20 cm lantern box
that clips to white reads as a bulb, and the same white spread over three metres of tarmac reads as a
sheet of paper lying in the road. They are one thing physically and two things to look at, and the
whole difference is level — which is a material, which is a group.

`LitGroup.LampPools` is that group and `BuildingMeshes.LampPoolSubmesh` is the submesh.

**The light is added to the road now rather than laid over it.** `Horizon/LightPool` is additive, bright in the
middle and nothing at the rim, and reads how much from the vertex colour. The disc before it wore the road's
own asphalt by day, which held until `Horizon/Ground` repainted the road and every lamp in four towns had a
dark puddle under it. By day the material is black and the shader collapses the vertices, so it costs no pixel.
The same shader is the light under a filling station's canopy and, always on, what a tunnel's lamps throw on
the road and the lining.

A pool is never wider than half the carriageway: a polygon across the crown is a chord under the road.
**An unshaded vertex is white**, which here means full light: a mesh whose last part was never passed to
`Occlude` once came out as hard orange discs in every tunnel, with an error in the log as the only word.

**`WorldPreview_Town_Night_Square` and `WorldPreview_Town_Night_Street` are the two that carry it.**
Nothing in the build log distinguishes a pool that is the right brightness from one that is not; the
count is identical either way.

## What the shore does

`WaterTileBuilder` bakes depth into the vertex colour and puts a foam band under the last half-metre,
which is what makes a waterline read as a line rather than as a gradient that stops. It was a
**constant** half-metre, so the band came out exactly as wide everywhere and followed every wiggle of
the bank at a fixed offset — which is what a contour line does, and not what a beach does.

One Perlin lookup at the sample's own position now widens and narrows it by half its own depth, so the
foam pools in some places and thins to nothing in others. It costs a call per water vertex at build
time and **nothing at all at run time** — no triangle, no draw call, no material, because the mechanism
it rides on was already there.

Unity's Perlin rather than a hand-rolled one, which is the rule `SurfaceRelief` states from the other
side: this bakes once, so a changed implementation would move the foam and nothing else. `SurfaceRelief`
reverses it because its *derivative* is spent as a damper force at 50 Hz.

## Signs

**There was exactly one sign in this world** — the filling station's advance board — across
seventy-five kilometres of road, four towns, nine bores and something over fifty hairpins. A road
with no signs on it does not read as a quiet road. It reads as a road nobody has finished building,
which is most of what "it looks like a beta" meant.

**Everything but the boards at a fork is a pictogram, and that is a constraint rather than a style.**
Text rendering would mean a font atlas, a second material and a per-sign mesh; a place name is drawn in
strokes instead, see *The rings and the race city*. A silhouette costs six triangles, survives being twenty pixels wide and needs no
language — the argument `MapGraphic` already makes for drawing its marks as shapes rather than as four
colours of one diamond.

**The placement is `FuelStationBuilder.ResolveSign`'s, not a second opinion.** Foot off the road's own
line rather than off a terrain sample, standoff measured from `RoadShape.OuterHalfWidth`, and the same
three keep-outs — a bore, a span, a forecourt's open frontage. That method worked all of it out for
one sign on ten stations and none of it needed changing for three hundred.

**What is different is which way the walk runs.** The station's sign hunts *backwards* for a clear
spot, because a warning that arrives late is no warning. Nothing here does: a place-name board marks
where the houses start and a bake marks a corner already under the wheels, so a sign that shuffled up
the road to find easier ground would be marking somewhere else. Where the spot is not clear they are
dropped, and the count is in the log.

**Three kinds here, and the boards that point are made somewhere else.** Which side a branch leaves on is the one
thing about a fork `RoadCourse` does not record, so `PrototypeSetup.Directions.cs` measures it off the roads' own
paths, fork by fork, and nobody has to say it. **Portal boards are bores only**: the pictogram is an arch and a viaduct is not one.

**A bake points at the centre of the curve, which is why one board does for both directions.** The
inside of a bend is in the same place whichever way you drive through it, so the pointer is a
direction in the *world* rather than on a screen — and the symbol is therefore drawn identically on
both faces. Mirroring it for the back is the thing that looks right and puts one of the two faces on
a lie.

**`RoadSignBuilder.BakeRadius` is 48 m.** It catches the pass's 20 m hairpins, the Weissjoch's 26–36
and the tighter of the Steilufer's, and leaves the Ebental — nothing under 150 — and the motorway
alone. A road where every corner is marked is a road where no corner is.

**`ValidateSigns` caught a real fault on the first build it ran, and nothing else could have.** A sign
carries no collider, so `ValidateDriveableCorridor` sweeps its box straight through one and reports a
clean pass — the failure shape this file records against a check that cannot reach its subject. And
the way it goes wrong is not the way it looks: a post is placed off *its own* road's half-width, so on
that road it is right by construction. What no builder here can know is that a hairpin's outside verge
is, forty metres below, the carriageway of the leg the stack has already laid. So it is measured
against the nearest of **every** paved road, which is `CheckLanesFollowTheTrunkRoad`'s own fix. It
reported **four motorway portal boards standing 0.6 m inside the asphalt of the carriageway
alongside** — the median side of a divided road is not a verge, it is the road coming the other way.
`RoadSignBuilder`'s `nearSide` is the answer, and it takes the −1/+1 `ValidateFuelStations` already
names for those two carriageways.

**`RoadFeatureKind.Village` had one user and a village.** It is marked on the pass for Talheim and now
on `YalikoyCourse` too, and it suppresses nothing — `IsCovered` tests Tunnel and Gallery by name and
`VegetationBuilder` skips it — so adding one moved no other number in the build. **Seeburg and
Hochstadt get no place-name board**, and the reason is structural: both towns are mapped against an
axis that is not the road you drive in on (`SeeburgAxis`, `ArterialPath`), so there is no
along-distance on a driven road to hang the sign from. Inventing one would be a second opinion about
where a town begins.

**`VegetationMeshBuffer.AddBox` moved down from `FuelStationMeshes`**, where it had been private, when
this turned out to be made of almost nothing else. The buffer already owns `AddQuadFacing` and
`AddDoubleSided`; a box is the third member of that family rather than a fuel station's private
business.

`Tools > Horizon > Render Sign Preview` photographs six places day and night. **Two of the six were
wrong before they were right, and one of those took four attempts.** `_4_TalheimEntry` stood at a
hundred metres, where a 2 m board is nine pixels and the picture says a sign exists and nothing about
whether three houses on it read as a village.

`_6_PortalBoard` is the instructive one. The board stands 45 m clear of the bore on the nearside, and
the pass arrives at that tunnel *through a bend* — so at fifteen metres the sign is 35° off an axis a
60° camera sees 30 either side of, and at fifty and at ninety-five it is behind the hillside the road
is turning round. Three photographs of a tunnel with no sign in them, each indistinguishable from a
build that had placed none. **The log said four portal boards throughout, and the number was never the
thing that was wrong.** The exit is straight: ninety metres beyond the far portal and turned about,
the board sits 13° off the axis with the bore ninety metres behind it, which is the only geometry on
this road that holds an arch pictogram and the hole it means in one picture.

The corners the other frames stand at are *found* by walking the path for `BakeRadius`, which is
`public` for that caller: a camera aimed at a hand-typed distance goes on photographing the same piece
of tarmac after the road under it has moved.

## What stands between the towns

Benches, hedges, fences, market stalls, parked cars, fountains and bollards were all built and every
one of them stood inside one of the four towns. On sixty kilometres of country road there was
vegetation and nothing else — no object of known size at a known spacing anywhere in the middle
distance, which is the specific reason a valley here read as a wall of hillside forty metres away
rather than as a valley.

**A utility pole is thirty triangles and is the strongest sense of distance anything in this project
can buy.** The delineator posts already make this argument for the near field and their own remarks
record what the world was like without them; this is the same argument at ten times the range, where
a post is already a blur. What a line does that a row of posts cannot is that the **wire** turns two
objects into one structure crossing ground, and the eye reads the sag as depth without being told. It
costs four quads a span.

**Which roads carry a line is authored, and it is the one thing here a region must not decide.**
Everything else the scatter does is settled per tile by what the ground is, which is right for plants
— but a line follows a road for kilometres, and a region would put poles on the half of a road inside
it and nothing on the half outside, which is a line that stops in a field. It is a list at the call
site, the way `avenueRoad` already is: the four country roads, and deliberately not the pass, the
motorway or the mountain. A switchback stack has nowhere to put a line, and a motorway carries pylons
rather than creosoted timber.

**The successor travels with the pole**, because a wire is a span rather than a point: the tile
holding the near end draws the whole thing, so a line crossing a tile seam is drawn once and by the
side that knows where it is going. And **the span is drawn only when both ends stand** — a pole
refused for water, a town keep-out or a carriageway leaves its neighbour with nothing to string to,
and a wire carrying on to where a pole would have been is a line hanging in the air. That costs one
extra surface sample per span and is what makes the two counts in the log mean what they say.

**`EbentalMeshes.AddWaysideCross` had been dead code since the day it was written.** Three blocks — a
plinth, a shaft, an arm — never once called. It stands on the outside of the pass's and the
Weissjoch's tighter bends now, one per 420 m of road *measured along the road* rather than in plan,
because a switchback stack folds two kilometres into four hundred metres of hillside and a plan rule
would allow one per hairpin. Twenty-eight of them in the world, which is sparse on purpose: a cross at
every hairpin is a theme park.

**Three counters went in without a line in `VegetationStats.Add`, and the build reported nought over a
world that had built all of them.** That method's own comment predicts this exactly — *"Every field on
this class has to be listed here, and forgetting one is silent"* — recorded after Cypresses did the
same thing. The warning beside the new log line fired correctly and pointed at the placer, which was
fine. **A comment that names a trap does not stop anybody walking into it; the counter that fires is
what does.**

**And the flip counter earned its keep twice in one feature.** It has read nought for the life of the
project. The first build with poles in it reported **8538 faces wound backwards**: a quarter of them
were the wire, whose first version mixed the across and up offsets inside a single quad — which is not
a face at all but a twisted saddle. Fixing that left **3370**, and 3370 is exactly 337 poles times the
ten triangles of one taper. `VegetationMeshBuffer.AddBox`'s winding assumes its two lateral axes are
handed so that forward × outward points up, which is what every other caller passes it — a road
direction and a road right — and the pole's shaft was passing them the other way round. **Neither
fault would have appeared in any picture**, because `AddQuadFacing` turns a backwards face round and
draws it correctly. The geometry was right both times and the code that wrote it was not.

**What it cost:** 14.009 M vegetation triangles to 14.044 M, the heaviest tile unchanged at
`Terrain_-16_-6` 26 284, and the draw calls unchanged at 873 over 100 chunks — everything lands in
`PlantMeshes.BarkSubmesh`, which is merged into the tile's one tinted material. Creosoted timber is
close enough to bark that a slot of its own would be a draw call for a colour.

`WorldPreview_Stadtfeld_2_Leaving` is the frame that carries the poles: the same stretch of open
country that was an empty ribbon a build ago now has a line of them marching into the fog beside it.

**Wood stacks and bus shelters are done too. Alpine huts are not**, and that is the last of what the
plan asked for here.

A **wood stack** is 448 of the cheapest things in the world: a bark block with three log ends proud
of its near face, inside the same `Farmed` gate as the orchards and the bales, on a grid of its own
at 58 m with three cells in ten firing. **Ends outward is the whole of why it reads.** A cord of wood
seen from the side is a brown box and could be anything; seen from the end it is a grid of circles,
and nothing else in this world has that pattern. Three ends and not two or four — two is a pair of
eyes and four is a texture. All of it in `PlantMeshes.BarkSubmesh`, which is what makes it free:
creosoted timber and cut spruce are the same colour, and a slot of its own would be a draw call
spent on a tint that already exists.

**It is 13 m clear of a carriageway where a bale is further, and that is the placement decision.**
Wood is stacked where a cart can reach it, and a stack nobody drives past is a stack nobody sees. Its
own grid rather than a branch inside the bales' is the other half of the same argument: a bale is
what is left after a field is cut and belongs on stubble, so sharing a walk would have tied the wood
to the hay's parcel test for the sake of one loop.

**The count alone could not say whether anybody would ever see one, so the log reports the share that
is near a road as well.** A wood stack is three metres wide and the farmland gate is a great deal of
ground with a thin ribbon through it that a car ever passes — a scatter can honestly report hundreds
and put every one of them out in the middle of a field, which builds, validates and photographs
exactly like a scatter that was never called. 98 of the 448 stand within 60 m of a carriageway, and
the build warns when that figure is nought while the count is not. Sixty because what decides this is
angular size rather than draw distance: past it a low-poly silhouette stops being a shape and becomes
a smudge with a colour.

A **shelter** is not a scatter. It is walked off `RoadFeatureKind.Village` — the same two spans the
place-name boards hang from, so the shelter and the board announcing the village cannot end up at
different ends of it — 26 m inside each end and on opposite hands, because a pair on the same side of
a road is a pair going the same way, which is one shelter too many and one direction short. Four in
the world. The two towns with no `Village` span get nothing, and that is visible rather than hidden.
It takes only the plot keep-out and not the tall one, because 2.25 m belongs among the last houses of
a village where a tree would not.

**Three posts and not four**: the open corner is what a shelter is, and the fourth makes it a shed.
The two submeshes are arguments rather than constants, for the reason `FigureMeshes` records at
length — a helper that names one builder's slots can only be called from inside that builder, and
this one runs in the plant buffer where `BuildingMeshes`' indices do not exist.

**Its open side faces the road, and the first version had it backwards. The source said so and the
source was not believed until there was a picture.** `ShelterStations` wrote the offset's own
direction into the station and explained that the back faced the road so whoever was waiting looked
away from the traffic; `AddShelter`, thirty lines away in another file, called the back wall "the
side a road is not on". Only one of those can be true of one `Vector4`, and neither is checkable by
reading — a yaw is right or wrong only against the thing it points at. `SignPreview_8_Shelter` came
back as a dark slab with a roof on it, which is precisely what a shelter presents to a driver when it
is turned round, and is also the only side of one any frame this project takes will ever see. **Two
comments that contradict each other are a measurement waiting to be taken, not a documentation
problem.**

**That frame is aimed rather than yawed, and it is the first one here that is.** Every other station
in this tool is an angle off a carriageway, which works for a sign standing at the verge; a shelter
is twelve metres off the centreline, so on the road's own axis it is 22° out at thirty metres and 37°
at sixteen — the first inside a 60° frame by a margin not worth spending and the second outside it
altogether. Looking straight at the thing puts the road across a corner instead, which answers the
question the offset exists for: whether it reads as standing beside a road or as dropped in a field.
**Sixteen metres and not thirty, after the first version** — at thirty it came back ninety pixels
wide with two spruces in front of it, resolvable only by cropping, which is the trap: a frame you
have to zoom into to identify its subject is one that looks like an answer. The verge is planted up
to the shelter's own clearing, so distance here buys trees rather than context.

`VegetationContext.ShelterStations` is public for that one caller, exactly as `WaysideStations`
already is and for the same reason: four shelters over seventy-five kilometres is sparse enough that
no frame this project already takes contains one, and a camera carrying its own copy of the inset and
the offset would agree until the first retune and then photograph bare verge.

**What it cost:** 14.044 M vegetation triangles to 14.062 M, the heaviest tile unchanged at
`Terrain_-16_-6` 26 284, the draw calls unchanged at 875 over 100 chunks, and the tree line still
reading 160 m. Both props land in submeshes the tile mesh already merges, so neither is a draw call.

## Houses that are not the same house

Three wall colours and three roof colours is nine houses, and a street has more than nine. The
argument is the woods': what the eye sorts a row of buildings by at distance is tone before shape, and
three tones over a hundred plots is three tones. It is five and four now — twenty combinations, which
is past the point where a walk down a street shows you the same house twice.

**It is free, and that is measured rather than assumed.** Every wall and roof submesh carries a tint
and `MergeTinted` folds the lot into one slot with the colours in the vertices, so the rebuild came
back with the identical triangle count, the identical heaviest tile (`Terrain_-16_-6` at 26 284) and
the identical draw calls — 873 over 100 chunks, the same number as the build before. Adding a colour
costs a colour.

**And it is safe to extend, which a palette here is not always.** The variant is picked with
`place.Seed % WallVariants` and never from the plot's random stream, so lengthening the arrays
repaints the town and moves nothing else — where an extra `random.Next()` would have shifted every
draw after it and rebuilt the whole layout. That is the trap recorded against the Bahçe's blossom
branch, avoided here by construction rather than by care.

Four roofs against five walls on purpose: equal counts make the pairing cycle, so every fifth house
would carry the same combination as the last. The two new renders are a cool grey-green and a chalky
pink, and the new roof is slate — the one roof colour a warm palette has no other way of reaching.
All three are further from their neighbours than looks sensible written down, for the reason the
conifer greens are.

## Places that count

Twenty places were named, cleared of trees, given a lay-by and drawn on the map, and driving to one
did **nothing whatever**. `VegetationShape.ViewpointClearing` is 38 m, so the build has been cutting a
hole in the forest at each of them since the day they were authored — which is to say the world
already treated them as somewhere to look from and the game did not.

**`Viewpoints` reads the baked map rather than baking a list of its own, and that is the whole
design.** `WorldMap` already holds every viewpoint as a marker with a name and a plan position, walked
off the same `RoadFeature`s the courses carry. A second bake would be a second opinion about where a
viewpoint is and what it is called, and the two would agree until somebody moved one. It also means
the mark on the map and the place you stop at cannot be different places — which matters more than it
sounds, because the mark is the only thing that tells you the place is there.

Measured **in plan**, because a viewpoint is a place on a road and the car is on that road, so height
carries no information — and the map's marker is a `Vector2`, which is the same fact from the other
side. No trigger volume, for the reason `FillingStations` gives at length.

**The notice line was `FuelNotice` and the rename is the point.** The viewpoints wanted a line at the
top of the screen too, and the obvious build — a second component with a second panel — puts two
sentences in the same forty pixels and lets the loser be decided by which one ran last. There is one
strip and it needs one owner, so the ladder grew a rung rather than a rival. The viewpoint rung sits
**under everything about fuel**: a driver who is dry needs to know it more than they need the name of
the place they stopped at, and the two are simultaneously true exactly where it matters — a car that
has coasted to a halt at a viewpoint on the last of its tank.

**Names and not a bitmask, which is a deliberate deviation from the plan.** A mask indexed by position
in the baked list is four bytes and breaks the first time anybody inserts a viewpoint into the middle
of a course: every one after it shifts, and a player who had stood at twelve places would find a
different twelve marked. That is the hazard this file already records against `WeatherPreset`, where
the answer was "appended, never inserted" — a discipline that works for four enum values does not
survive twenty places spread over fourteen courses that get edited for other reasons. A name is the
identity the player already sees, and it costs a few hundred bytes.

**Visited and the lap times are written the moment they change, not at the next `Save`.** Both are
things the player earned rather than chose, and a choice lost costs one tap where an earned thing lost
costs the drive that earned it. `LapTiming.Best` was best *of the session* until now, which made it a
number that could only ever go down and never mean anything — a lap driven a week ago was worth
exactly as much as no lap at all. The comparison lives in `PlayerChoices.SetBestLap` so there is one
place that decides what better means.

**On the map a viewpoint is hollow until it has been stood at, and that is the whole of the
progression this world has.** No new `MapMarkerKind` and no new `MapLineKind` — adding a kind is what
once made the entire map draw nothing, and there is nothing to add anyway: visited and not are one
thing in two states, which is exactly what a hole in a shape says. That it is the *opposite* way round
from `MapMarkerKind.Place`, which is hollow because it is somewhere you go to, is not an
inconsistency: a start place is never collected, so its hole means something a viewpoint's does not.

**And the filled state was unphotographable, which took two attempts to fix.** `MapPreviewRenderer`
runs at edit time where `PlayerChoices.Load` has never been called, so every mark comes out hollow and
the half a player earns would have shipped in no picture at all — the failure the boost gauge's notes
are about. `PlayerChoices.SeedVisited` marks one in memory and writes nothing, because a tool that
wrote a developer's registry to take a picture would be the working-tree hazard moved somewhere git
cannot see it.

**The first version of that pair was taken on the world frame and came back pixel-identical.**
`EmitMarkers` drops every mark but a start place past `markerZoomLimit`, so at a zoom holding sixteen
kilometres there is no viewpoint on the map to be hollow or filled. Two identical pictures read
exactly like a feature that does nothing. `MapPreview_Viewpoint` and `MapPreview_Viewpoint_Visited`
are cropped to the minimap's own zoom instead, which is also the size the mark is really read at.

The build prints how many of the map's markers are viewpoints and errors at zero: `Viewpoints` walks
that array to know where the car may stop, so a map with none would make nothing in the world
reachable — and would look exactly like a player who has not been anywhere yet.

## Photo mode

`CLAUDE.md` has listed this under "later" since the concept was written, and the reason to build it now
is that the world finally earns it. A photo mode is a claim that the game is worth looking at from an
angle the chase camera never offers — and until there was a horizon, a sky driven by the hour, signs
on the roads and a line of poles going into the fog, the honest answer to that claim was no.

**It takes the rig over rather than adding a camera.** A second camera would need its own
`UniversalAdditionalCameraData`, its own antialiasing mode, its own renderer index and its own far
plane — four settings that would agree with the game's until somebody changed one, and the symptom
would be a photograph of a world the player never sees. `ChaseCamera` is switched off and its transform
is driven directly, so the picture goes through the same post stack, the same FXAA and the same
backdrop as the frame it was taken from.

**Everything runs on unscaled time**, because the whole of this happens at `timeScale` zero — a drag
integrated against `Time.deltaTime` would move the camera by exactly nothing. Same rule the input
router and the menu widgets already follow.

**The shutter drops the canvas for one frame and puts it back.** `ScreenCapture` photographs the
composited frame and this game's canvas is `ScreenSpaceOverlay`, which URP composites *after* the post
stack — so the sliders would be in the picture. Toggling `Canvas.enabled` rather than the GameObject
leaves every layout and every selection untouched, which is what makes it safe to do sixty times a
session.

**`PauseMenu` owns both halves of opening it, and that is why it is not a plain `Show`.** Every other
page in this menu is a panel that appears; this one takes the camera over, and something has to switch
it back. A Back button wired straight to `MenuPanels` would leave the rig disabled and the car driving
out from under a camera parked in a field — so `SetPaused(false)` gives the camera back too, because
Resume is not the only way out and neither is the pause button.

**The page is the whole screen with a strip down one edge, and it has no background.** The world *is*
the page; a panel across the middle would hide the only thing anybody opened this to look at. The drag
surface is a fully transparent `Image` rather than nothing at all, because uGUI delivers a drag to a
`Graphic` and there has to be one to hit — and it is the first child, so every button drawn after it
wins the raycast.

**It is therefore skipped by `ValidatePageHeights`, like the map and for the same reason**, and that
exemption has a price worth saying out loud: the control strip is the tallest stack in this menu and
nothing measures it. `HudPreview_Photo` is what stands in for that — a picture of the strip over
nothing, which is the frame that says whether it laid out and fits.

**The gallery has not been seen on a device.** See *The photo page* for how a picture gets there.

## Things that move

The complete list of what moved in this world was: the sun, the traffic, four material swaps at the
lights, two a day at the windows, the wind through the vegetation, the clouds, the rain and two
particle systems. Park at noon in clear weather with no traffic in frame and the picture was a
photograph — which is what the *wind* section already says, and which the wind fixed for the trees and
for nothing else.

**Anything that moves has to leave the merged tile mesh and carry a transform, and that is a draw
call.** It is the whole reason this world has so little motion in it, and it is why this wave is small
on purpose.

**The windmill's sails turn, and that one was worth a draw call because a stopped mill is *visibly*
wrong.** `MillMeshes` has carried a note saying the sails would need a transform since the day the wind
arrived. There is exactly one windmill in the world, in Talheim, so it costs exactly one call — and it
lands on a tile nowhere near the worst station, which is Hochstadt. `Spinner` reads the wind through
the `_HorizonWind` shader global rather than through `WindDirector`, which lives an assembly up and
cannot be referenced from `Horizon.World`: a global is readable from anywhere, and it is what keeps
this from being a second opinion about the weather. A mill turning while the trees are still is two
weathers in one frame.

**Pulling the sails out is also what let them be built properly, and the old ones were wrong.** They
were five boxes a metre long *in X*, stepped along each arm's direction — which is a continuous spar
for the two arms that happen to point along X and a ladder of loose rungs for the two that do not. It
survived because the cross bars are the opposite shape and cover for it by symmetry, and the result
photographs as a spider rather than as a sail. A mesh baked at a world pose has no frame to build in;
one built in its own frame can lay a spar along the arm. **The only thing that said so was the picture
that exists because the sails now move**, and the frame is deliberately of *stopped* sails — nothing
ticks outside Play mode, so what it settles is that they exist, hang square to the cap and are the same
timber as the mill under them.

**A hundred and twelve people, and they cost nothing.** Figures ride in the buffer of the thing they
belong to — a market stall's, a promenade's — so they are triangles inside a merged mesh and not a
draw call. Ninety-five at the stalls in four towns, seventeen at the two harbour rails.

**Standing, and never walking, and it is the ambient audio's argument from the other side.** The note
against `EngineAudio` says a sound with no visible source reads as the device rather than as the
world; a person with no collision, no sound and no reason to be walking where they are walking is the
same fault seen the other way. A figure at a stall is furniture that happens to be a person. It cannot
walk through a wall because it does not walk.

**Boxes and not silhouettes, unlike every sign in this world.** A sign is read flat-on from a car at a
known angle; a figure is walked round, and a billboard seen edge-on disappears — which is worse than
no figure. Five boxes have a front and a back from every side, and the arms are what stop it reading as
a bollard.

**`FigureMeshes` named one builder's submeshes and the rebuild threw.** The first version wrote into
`BuildingMeshes.TrimSubmesh` and `AccentSubmesh` directly, which makes it usable inside a town buffer
and nowhere else — and the promenade builds into `HarbourMeshes`' five-slot scheme, where slot 11 does
not exist. It came out as an `IndexOutOfRangeException` from inside `AddQuadFacing`, halfway through the
world, having already built four towns' worth of figures correctly. **A mesh helper that names one
builder's submeshes belongs to that builder**; the two slots are arguments now.

**Both counts are warned about at zero**, because both are the kind of thing that vanishes silently: a
figure is thirty triangles inside forty thousand, and the town line says "1 windmill" whether or not
anything hangs off it.

**The boats are not done, and the reason is the ratio rather than the work.** A moored boat that bobs
is a draw call each, out of a budget standing at 873 against a warning threshold of 400 — and its
motion is invisible in every frame this project can take, which is the same problem the wind has and
the reason the wind is *counted* rather than photographed. So the cost is certain and the benefit
cannot be checked. The mill is the opposite: a stopped mill is wrong in a still, which is why it was
the one thing here worth the call. A boat crossing the strait is a better version of the idea than
twelve bobbing at a pontoon, and it is its own change.

## The menu

**Every page is a column down the left and the world to the right of it.** `MenuUiSetup.Page` draws the shade
and hands back the column; a page is what is shown, so `Register` takes the column's parent. The title and the way
back stand in the same place everywhere, which is why Back is not in the column. A column has 880 units, and
`ValidatePageHeights` lays out every tab in turn to measure it. The map, the photo page and the layout page have
no column and are measured by nothing; their pictures stand in.

`MenuTint` is far thinner than `ControlTint`. Blending is linear, so a tenth of a pale colour over a dark page is
already a light brown, and at 0.30 the lettering was white on beige.

**`Tools > Horizon > Rebuild Menus Only` takes twenty seconds.** It rebuilds Bootstrap over the world as it was last
built, and reads the start places back out of the scene it replaces. Anything baked into `WorldMap` still needs the
whole rebuild.

- **A label a unit too low for its font used to vanish.** `Text` truncates by the line, and Barlow is a fifth taller
  than its size. `TouchUiSetup.Label` lets it overflow. The clock on the trip page was missing for that reason, with
  the right text in it.
- **The font is Barlow**, OFL, with its licence beside it. It has every letter of the four languages on the map, and
  none of the arrows: check `Horizon.ttf` before writing a symbol into a caption.
- **Switch the object the runtime switches.** The full map's names were built with their holder off, `MapScreen` turned
  on the label inside it, and no place on that map ever had its name. Only the running page showed it.
- **The component goes on the group, not on the panel it hides.** `MenuPanels` switches pages off, and a switched-off
  behaviour is not updated. `GarageScreen` is on its page because it wants exactly that.

**The start screen films the place that is chosen.** `PhotoMode.Film` takes turns between an orbit of the car and a
glide along the nearest traffic lane, with a dip between them, and keeps out of tunnels.

**Two languages, one table.** `UiText` maps the English a caption is written in to German. `BuildLocalizer` sweeps the
finished canvas for captions it knows and warns about any it does not; a label a screen writes for itself goes
through `UiText.Of` there. Place names are not translated.

### The garage

The car on the turntable is a copy: its shell from `VehicleBodySet.ActiveRoot`, and four wheels hung where the
springs would hold them. The real one stays parked in the world.

- **The room is four kilometres under the world**, so `WorldStreamingDriver.Hold` stops the streamer while the camera
  is there. Without it every chunk is unloaded and has to come back when the page is closed.
- **`TimeOfDayController.Studio` is the light**, because that class writes the sun, the ambient and the sky globals,
  and a second writer would lose to it every frame. The paint reflects those globals, so the light wall and dark
  ceiling in them are what draws the line down a flank.
- **A rim is another car's wheel scaled to this car's size.** Nothing about the physics moves. Rims are saved as a
  body index plus one, so bodies are appended and never inserted.

### What is on the screen while driving

- **`HudLayout` owns where the controls stand**, as offsets from a home, kept separately for each hand. Left-handed
  mirrors the homes and the order of the buttons inside a unit. A new control is one more `Movable` in
  `TouchUiSetup`, given the rectangle it takes up; without that it stays put when everything round it moves.
- **`HudFader` never takes a control away.** It thins what has not been touched for a while and brings it back at a
  touch. Fuel comes back by itself when it is low.
- **A destination is a point and not a route.** Tapping the map sets it, and the pin rides the rim of the minimap when
  the place is off it. `Destination` is static and is not saved.
- **`DriveHints` is eight lines and leaves by itself.** A step already done is skipped, and it never stops the car.

## Before it starts

**The game had no icon.** Not a placeholder one — `ProjectSettings.asset` carried `m_Textures: []` in
all eighteen Android icon slots for the life of the project, so on a home screen this was Unity's grey
robot, launching through Unity's stock splash on Unity's stock background, published by
`DefaultCompany`. It is the first thing anybody ever sees, and **it is the one thing in this project no
frame photographed.** Every renderer here stands a camera in the world, in the HUD or in the garage.

**It is drawn rather than authored, and `AndroidBuild.Configure` is where it is written down.** That
class exists to keep player settings in code — *a setting nobody wrote down is a setting nobody can
review* — and it had the application id, the architecture, the orientation and the permissions while
saying nothing about how the app looks before any of them matter.
`HorizonAssetUtility.LoadOrCreateAppIcon` is the same per-pixel machinery the touch glyphs and the car
marker already use, and it hands an existing file back untouched, so a retouched icon survives a
rebuild exactly as a hand-tuned config does.

**The car on it is the real one**, from `CarPreviewRenderer.RenderIconCar`, laid over the drawn sky, peaks and road. It
has to stay inside the circle a launcher cuts, which `IconPreview_Adaptive.png` shows and the source does not.

`Tools > Horizon > Render Store Pictures` writes eight pictures and the wide one into `Store/`, which is committed. They
are taken in the finished world, so none can show what the game does not have.

**The kinds are asked for, never named.** `PlayerSettings.GetSupportedIconKinds` returns Adaptive,
Round and Legacy; `AndroidPlatformIconKind` lives in an Android-only editor assembly whose members
move between versions, and the only thing this has to know is each icon’s own `maxLayerCount`. Two
layers gets the background and the foreground, one gets the flattened picture. The obsolete
`GetSupportedIconKindsForPlatform` is the spelling the first version found and the one every older
example uses; the compiler is what said so, which is the argument for reading its warnings rather
than the error list alone.

**An adaptive icon and a legacy one are not the same picture, and that is the trap.** Android's layers
are 108 dp of which only the middle 72 survives the launcher's mask, so a composition drawn to fill the
canvas loses its horizon and puts its sun on the rim. `AppIconLayer` carries a content scale for this
— two thirds for the adaptive pair, one for the flattened — and the painter simply keeps drawing past
its own edge, which is what a mask should be free to eat.

**The background is a bare vertical ramp on purpose.** It is the one part a launcher may shift and
scale for its parallax, so anything with a feature in it slides under the foreground. A ramp cannot.

**`Tools > Horizon > Render Icon Preview` is the instrument, and it earns its place twice over.** What
a phone draws is a fourth image that exists nowhere on disk: the foreground over the background,
cropped to the guaranteed two thirds, masked. `IconPreview_Thumb.png` is that frame resampled to
**48 pixels** and blown back up without smoothing, because 48 is the size an icon is read at and at 432
every icon looks fine — `DriverPreviewRenderer`'s argument for shooting at 1920, run the other way.

**Both faults this feature has had were found there, and one of them was in the instrument.** The sun
came back with a hard ring round it, because the halo was scaled to 0.55 where the disc inside it was
1 — a step in alpha at exactly the disc's edge, invisible in the source PNG and obvious the moment the
layers were composited. And every diagonal came back with a staircase on it while the icon was
perfectly smooth: cropping 512 to its middle two thirds leaves 341, writing that at 432 is an
*upscale*, and a box filter whose footprint is under a pixel wide is nearest-neighbour. *Fix the
instrument before trusting the reading.*

**The build counts the slots and errors at zero**, reading the settings back rather than counting what
it just assigned — `TrunkForkBuilder.MouthHalfWidth`'s lesson. An app with no icon builds, installs,
launches and runs exactly like one that has one, and no other number anywhere would move.

**What cannot be done from here:** `showUnitySplashLogo` is licensed and a Personal licence may not
turn it off. The background, the logo beside Unity's and the style of Unity's own are available, and
that is the difference between a launch that looks like this game and one that looks like any Unity
project. The log says which of the two it is rather than leaving it to be assumed.

`companyName` is not cosmetic either: it is the second component of `Application.persistentDataPath`,
which is where the photo mode writes and where the file name it prints on screen is rooted.

## Cuts

**Nothing in this project faded anything.** Pressing Drive, choosing a different start place, pressing
Respawn and being fished out of a lake all move the car by kilometres and snap the camera after it in
the same frame. So did the launch, where `Bootstrap` carries no camera of its own and the world arrives
from an additive load — until it lands there is nothing to render at all, and what is on screen is
whatever the device last had in its buffer. Five hard cuts, and a hard cut is what a game does when it
has not been finished.

**`ScreenFade` covers rather than gates, and that is a deliberate limit on what it may do.** The
obvious build is a coroutine that fades out, moves the car and fades back in, and it cannot be had here
without rewriting the callers: `PauseMenu.MoveTo` is synchronous and `StartScreen.ApplyPlace` calls
`ChaseCamera.SnapToTarget` on the line after it, so a deferred teleport snaps the rig to a car that has
not moved yet. The move therefore happens exactly when it always did and the sheet goes opaque in the
same frame, which hides the identical thing. What the player sees is a cut and a reveal, which is what
a cut is supposed to look like.

**Unscaled time throughout**, because all of this happens at `timeScale` zero and a ramp integrated
against `Time.deltaTime` there moves by exactly nothing. `PhotoMode` and `NetSession` already follow
this rule and for the same reason.

**Not black.** Every surface in this world is warm, and a neutral cut reads as the application having
gone away rather than as the game moving you. The sheet is the menu's own `PanelTint` and the class
does not know that — it writes an alpha onto whatever colour the setup tool painted, so there is one
copy of the number.

**Which transitions get one is a decision, not a hook on `MoveTo`.** A place, a respawn, a recovery
and handing over to the drive all cut. **Choosing a car or a paint deliberately does not**, although
`ApplyCar` calls `ApplyPlace` too: what you want to see there is the car you just chose, standing where
it already was, and blacking the screen to show it to you is the opposite of the feature.

**It is revealed by `GameBootstrap` and not by the start screen, and that is the failure mode rather
than a preference.** `WireUpWorld` returns early when it finds no `VehicleController` — so hanging the
reveal off `StartScreen.OnWorldReady` would leave a player staring at a covered screen over an error
message they cannot see. The reveal is unconditional, after the load, whatever came of it: showing
somebody a broken world is strictly better than showing them nothing and calling it a loading screen.

**`WaterHazard` finds the sheet instead of being wired to it**, because it is built into the world
scene and the canvas is in `Bootstrap`, and Unity has no serialized reference across two scenes. It
resolves once, on the first recovery, exactly as it already resolves the traffic network. It also cuts
only *inside* the branch that found a road — cutting first and then finding none would black the screen
out over a car still sinking, which reads as the game having crashed.

**The sheet takes no raycast and is switched off when it is clear.** A full-screen graphic that takes
one is a menu in which nothing can be pressed, and an invisible one is that with no explanation. At
alpha zero it is still a full-screen transparent quad in the canvas mesh, which on a tile GPU is a
screen of overdraw for something nobody can see.

**It is built outside the safe area, and last.** Outside, because a phone's notch is part of the
screen and a sheet inset from it leaves a bright strip of world down one edge of every transition —
which reads as the fade being broken rather than as a fade. Last, because it has to be over every page,
the notice line and the driving controls alike, and `MenuUiSetup.Build` is what runs after all of them.

**It is serialized clear, and the preview drives it by hand.** `HudPreviewRenderer` photographs a saved
scene in which no `Awake` has run, so a sheet serialized opaque would make every picture of this HUD a
picture of a rectangle — and one left to itself appears in no picture at all, which is the failure the
boost gauge's own notes are about. `HudPreview_Fade` sets it to **half**: full says nothing about what
is underneath, where half comes back with the wheel, the pedals and the minimap visibly dimmed, which
is what says the sheet is over the instruments rather than under them.

**That frame cannot answer the notch, and saying so is the point.** A preview is 1920 × 1080 with no
cut-out in it and `SafeAreaPanel` insets nothing at that aspect, so whether the sheet reaches into a
phone's bezel is settled by where it is parented and by nothing in any picture here. It was written up
as something the frame showed before the frame was looked at; it is not, and a frame credited with an
answer it cannot give is worse than one that admits it — which is the same call `_8_Face` on the
Weissjoch and `_3_Fork` on the two circuits already got.

## A menu that answers

**Every button in this game was silent.** `Assets/_Project/Audio/` is empty and the only `AudioSource`s
in the project are the eleven on the car, so sixty-odd controls across fourteen pages made no sound at
all — on a game played by touching glass, where a tap gives no travel, no click and no resistance. A
control that answers nothing reads as one that did not register, which is why people press it twice.

**Synthesised, like everything else audible here**, and the rule about loop points does not apply: a
one-shot is over before it can meet its own tail. What does apply is that it has to *end* at silence,
or `PlayOneShot` cuts it into a click of its own — the note against the exhaust bang, which is the
only other one-shot in the project.

**Two sounds and not three, and that is an argument rather than a shortcut.** The obvious third is a
confirmation on Drive and Resume, and those already have one: the screen cuts. `ScreenFade` is the
answer to *did that commit to something*, so a sound saying it again is the second opinion this project
keeps refusing. What a sound can say that the picture cannot is **which way you moved** — so: forward,
and back.

**They are told apart by register and by shape, never by level.** Fourth time this has been paid for
here, after the scrape against the rumble, the wind against the water and gravel against grass. Forward
is a noise transient and two decaying partials a fifth apart, the upper dying several times faster —
which is the impact thud's construction two registers up, and it is what makes a tap sound struck
rather than beeped. Back **inverts the interval**, putting the second partial *under* the first, and
has no transient at all: a contact is what says something was struck, and going back is not a
commitment to anything. Dropping the pitch alone would have given a tap on a bigger button.

**They are swept on rather than wired one at a time.** Sixty buttons built by a dozen helpers is a
dozen places to forget one, and what that produces is a single silent control nobody can account for.
`MenuUiSetup.WireSounds` takes every `Button` under the canvas, so a page added later is covered by
having been built.

**Which buttons go back is recorded where that decision is already made, not matched on a name.**
`BindBack` calls `GoesBack`, and so do the two buttons that close a page through `PauseMenu` rather
than through `MenuPanels` — `photo.Back` and the settings page's. Matching on the name "Back" would
have been a rule about a string where this is a rule about what a button does, and the two agree right
up until somebody renames one. The list is static and therefore **cleared at the top of `Build`**: an
editor session outlives a rebuild, and the second run would have been wiring sounds onto buttons the
first one destroyed.

**On the canvas and not on the car.** `EngineAudio` re-synthesises its clips whenever the player
changes car, because a diesel and a turbocharged six are different notes; a button does not care what
is in the garage, so putting these there would mean rebuilding two clips that cannot change every time
somebody opened it. The source is 2D, because a button is not anywhere and the only `AudioListener` in
this game is on the chase camera out in the world.

**No picture can check any of this**, so the build counts what it wired and warns at nought — the same
argument the wind, the forks and the tagged surfaces each make for their own counter. A menu that has
gone silent looks exactly like one that has not, in every frame this project takes.

**A haptic tick on the same tap is deliberately not here.** It would be nearly free through
`HapticsDirector`, and it is a second thing the player may want to turn off on its own; that is a
setting and a decision, not a line appended to this one.

## How loud it is

**This game could not be turned down.** No master volume, no mix, no mute, no way to stop the phone
buzzing — on a game whose engine is a synthesised harmonic stack that starts on the frame the car is
placed and never stops, with rain, impacts, tyre scrape and sixty menu taps layered over it. Every
other decision in the audio section of this file is about what the mix *should* be, argued carefully,
and not one of them is worth anything to somebody who wants it quieter.

**It was reported as a headache.** Not by a check, not by a log line, and not by any of the four
hundred and sixty pictures this project takes of itself — by the person listening to it. That is the
same instrument that reported the car in its own shadow, the reversing lamps that read as two lamps
missing, and the sector gates nobody could see: *a check tells you whether a thing is what you said it
was, and it can never tell you whether it should exist.* Nothing here was broken. The number simply
existed nowhere a player could reach.

**Three sliders, and both of the obvious alternatives are worse.** One master alone cannot answer the
complaint — somebody who wants the engine quieter rarely wants the menu to stop answering them, and a
single slider makes that trade on their behalf. One per source family would be six, and would invite a
mix in which the car is not the loudest thing in the frame, which is the arrangement the audio section
above spends three paragraphs arriving at. Overall, the car, and the menu is the smallest set in which
the actual complaint is expressible.

**`AudioLevels` is in `Horizon.Core`, and that is the module layout rather than a preference.** The
sound is made in `Horizon.Vehicle` — eleven sources across `EngineAudio`, `ContactAudio` and
`RainAudio` — and the choice is made in a menu, which is `Horizon.Game`. A lower module may not
reference a higher one, so the number lives in the assembly with no dependencies and is written from
above. `DriveInput.Current` is the existing example and this follows it rather than inventing a
second shape. `GroundSurface` and `SurfaceRelief` are there for the same reason.

**Not an `AudioMixer`, which is the ordinary Unity answer.** A mixer is a GUID-linked asset with no
scripting API to create one, and everything here is built from code by `PrototypeSetup` precisely so
that it can be reviewed as a diff. It would be the first hand-authored asset in the world and the
first thing a rebuild could not reproduce.

**And not a director pushing volumes at the sources.** Every one of those eleven has its level
recomputed from the car's state on the frame it is heard — revs, load, slip, boost, closing speed, how
much roof is overhead. A director writing `volume` would be a second writer on a field with one owner,
and what shows is an engine fighting its own mix. The scale is read where the level is already being
written, through `AudioLevels.SetVehicleVolume`, and nowhere else.

**That last rule is checkable rather than a convention, and the first version of the check was wrong
in the way this file keeps writing down.** The invariant was stated as *no `.volume =` anywhere in
`Horizon.Vehicle`*. It was true the moment it was written, it was quoted as proof, and it missed four
sounds outright: the exhaust bang, the overrun, the blow-off valve and the impact thud take their
level as an argument to `PlayOneShot` and never touch `AudioSource.volume` at all. So the car could be
turned down to nothing and the first thing it hit still arrived at full level — the worst exception a
slider built for a headache could have, and invisible to the grep that was standing in for a test.

**A check that cannot reach its subject finds nothing wrong and is indistinguishable from a clean
pass.** That sentence is already in this file three times — about `ValidateSurfaces`' rays, about
`ValidateDriveableCorridor`'s box being narrower than the cars, about `TyreProud` reading healthy while
the cars stood on spacers — and it was written *by the grep's own author, in the same commit*. The
invariant is two greps now: neither `.volume =` nor `PlayOneShot(` may appear in that assembly, and
`AudioLevels.PlayVehicleOneShot` is the second door. A scale applied at ten sites out of fourteen is
one sound that ignores the slider, which reads as the setting being broken rather than as a line having
been missed — the "one forgotten call" failure already recorded against tagged surfaces, against the
wind mask and against `VegetationStats.Add`.

**The haptics switch is one test in `HapticsDirector.Pulse`**, the single point every pulse passes
through. Tested at the three callers instead, it would be three chances for a fourth caller to be added
without it — and what ships then is a phone that still buzzes after buzzing was turned off, which is the
setting failing at the only thing it does. `LastPulse` still records what was *asked* for, so
`DriveDebugOverlay` shows the suppression rather than an absence: a haptics line that simply stopped
updating would read as the director having died.

**`AudioDirector` polls rather than being told, for `WeatherDirector`'s reason.** Every path that can
change a volume would otherwise have to remember to call it, and a forgotten call is a slider that does
nothing. Three float comparisons a frame is free, and the native write behind them happens only when a
number actually moved.

**No ramp, which is the opposite call from the rain's and for the opposite reason.** A volume slider is
dragged while the sound it controls is playing, and hearing the result under your thumb is the entire
point. Easing towards the new value puts lag between the finger and the ear on the one control in this
game whose feedback *is* the thing being controlled, and that reads as the slider being broken.

**The defaults are all 1, and that is deliberate restraint.** What was asked for was a control, not a
new mix. If the level the engine was tuned at is itself too much — and it may well be — that is a
separate judgement and it wants driving rather than a number nudged on the strength of one report. The
control is what makes the question answerable at all.

**It is the third tab of the settings page**, and music has since got a fourth slider there: 0.6 to begin with, under the
car.

**`HudPreview_Sound` drives its own sliders to three different values before the shot.** The page is
built with all three at 1 and `PauseMenu.RefreshAudio` has never run in a saved scene, so left alone the
frame comes back as three identical full bars — a legitimate state that answers nothing, because it
cannot show where a handle sits at a middling value, which is the only thing about a slider a picture
can check. Driven rather than serialized, for the reason `PlayerChoices.SeedVisited` gives.

**And the thing that produced the report was this project's own bench.** `FrameCostBenchRunner` holds
Play mode for the better part of ten minutes with a car at idle, out of a batch process nobody watched
start, and `EngineAudio` is a one-second loop — so what it made was an unbroken drone. It takes
`AudioListener.volume` to zero for the length of the run and gives it back on every exit, including both
early ones. A tool that measures frames has no business making a noise, and every number it prints is
correct either way. `AudioListener.volume` is a runtime global and touches no asset, so unlike most of
what this project mutes or points elsewhere for the length of a measurement, there is nothing here to
leave modified in a working tree.

**And that bench cannot be run in batch mode at all, which took two hung runs and a table of zeros to
establish.** First it waited on `WaitForEndOfFrame`, which Unity never signals under `-batchmode` — so
the coroutine stopped at the first station, at full CPU, with no exception and no log line, looking
exactly like a bench being thorough. Fixed to a plain frame wait it then ran to completion and reported
**every station drawing nothing**, because `UnityStats` reports the *Game view's* last frame and a batch
editor has no Game view. It refuses batch mode now rather than pretending, and the per-station "drew
nothing" error is what stands between that mistake and a table of confident noughts — the shape of an
answer, which is the thing this project fears more than a missing one.

## What you have done

Everything a player can find, photograph or finish is one entry in one set, `PlayerChoices`' visited names, and the
number that matters is how many there are. A view, a find, a motif and a drive count the same, so nobody has to do the
part they do not care for.

**The map holds two lists, and the journal reads the other one.** `WorldMap`'s markers are what is drawn, and a marker
is dropped where a start place already carries its name. The viewpoints were counted from them, so three of nineteen
could never be reached. The stops (`StopAt`, `StopKeyOf`) come from the courses' own features and nothing drops them.
`Viewpoints`, the journal and the scenic drives all read the stops.

- **A viewpoint's key is its bare name**, as in every save so far. Finds are `Find.<English name>`, motifs
  `Motif.<region>`, drives `Drive.<id>`. Renaming one takes it away from whoever had it.
- **Finds** are `PropWish`es with a `Find` name (`PrototypeSetup.Discoveries.cs`), drawn by `DiscoveryMeshes`. Each has
  a stretch of road to itself. They count while driving past under 55 km/h, are on the map once found, and the journal
  says only that there is something. `Render Discovery Preview` shows all of them in a second and without a world.
- **Motifs**, one per region: `PhotoMode.MotifInView` asks for it in the frame, within 400 m, with nothing in the way.
- **Scenic drives** set one `Destination` after another. Taking the pin away ends one, and nothing says so. Their sky
  is `PlayerChoices.WeatherForNow`, which is never saved; **anything that acts on the weather reads `WeatherNow`.**
- **Tasks** (`DriveTasks`, key `Task.<id>`) are deliveries, clean drives and photo jobs. No clock and no failing: a knock
  makes a delivery worse and not undone, and a drive that was not clean waits in the journal. The first two run on
  `ScenicDriveDirector.Follow`. A photo job counts whenever its picture is taken, picked or not.
- **Gifts** are the table in `Rewards`. Bodies, paints and rims are appended to their own lists and never inserted. What
  was free before the journal stays free. A locked one can be tried on in the garage: `StartScreen.tryCar` and its two
  neighbours are never saved and are taken off when the page closes.
- **`Notices`** runs on the game's clock, so what is earned on a paused page is still there to be read afterwards.
- **The ghost** is ten poses a second in `ghost_<hash>.bin`, with no controller, collider or sound. Without a file the
  first counted lap is kept, or a best time from before there were ghosts would have to be beaten to see one.

**The odometer integrates speed and never position.** Every start, respawn and recovery moves the car by kilometres in
one frame. It runs on scaled time, so a paused game adds nothing, and is written every five hundred metres, because
`PlayerPrefs.Save` touches the disk.

An undriven lap is a dash and not a zero: nought seconds is the fastest lap there could be.

### The photo page

The filters and the blur are a volume of their own at priority 50, a copy of `PostProfile_Photo`. **Everything in that
asset is switched on because the build strips the shaders of any effect it finds in no profile**: made at run time only,
the blur would work in the editor and do nothing on a phone. The first filter repeats the grade of `PostProfile_Base`, so
the two have to be changed together.

Pictures go to the gallery through `MediaStore` from Android 10, which needs no permission; before that, and in the
editor, to `persistentDataPath`.

## The career

- **`Horizon.Career` holds every rule and no picture**, and knows no engine, so `Tools/CareerSim` can play a
  thousand careers in a second: `dotnet run --project Tools/CareerSim`. It says how many hours each kind of player
  needs, whether anybody gets stuck and how often a race has to be driven twice. **Run it after touching a price, a
  reward or `LevelCurve`.** `Validate Career` asks the built world the rest: does every course exist, is every bonus
  within reach, has every text a German one.
- **Reputation is never spent and never lost.** It makes the level, and a level opens things. Credits buy them.
- `CareerBook` is the only door to it for the running game. The save is `career.json` in `persistentDataPath`, written
  beside itself and moved into place, with the one before kept. `PlayerPrefs` keeps settings and the journal.
- **An unknown version is refused and not guessed at.** A new field needs a default that means "as before".
- Everything a save holds by index is appended to and never inserted into: cars, paints, rims, parts, looks. Events,
  spots and chapters are held by their id.
- What is still locked can be tried on. `StartScreen`'s `try…` fields are what is on the car only to be looked at;
  nothing in the save may change while one is set, and a race clears all of them.

## Racing

- **A course is authored as pieces of roads** in `PrototypeSetup.Racing.cs` and baked by `RaceRouteBuilder` into
  arrays at one even spacing: centre, width, racing line, curvature. An event names a course by id.
  `Rebuild Race Courses Only` takes half a minute.
- **Rivals are cars with the player's own physics**, driven by `RivalDriver` along `SpeedProfile`. Past 170 m from the
  player they run along the line on rails, because the road under them may not be loaded. They are helped or slowed by
  at most four per cent for the player's sake, and not at all on hard.
- `RaceSession` is the rules and moves nobody, so a dead heat or a lost packet can be tried without a world.
- **`RaceDirector.GiveBack` returns whatever a race borrowed**: hour, sky, traffic, gears, fuel, configuration. Anything
  new a race changes is given back there, or it leaks into free driving.
- **`Measure Rivals` drives every course with every class it is raced in** and says who arrived, who had to be put back
  and where. A road, a mouth or a tyre that changes wants it run again. Several copies of the project can share it with
  `-benchPart 1/3`.
- `BuildSlipRoads` paves the corner wherever a course turns off at speed. Rivals took off over the verge there.
- The class is worked out from the configuration by `PerformanceIndex`: D to 439, C to 539, B to 649, A to 779, then S.
  A car too good for an event is throttled to its ceiling on a copy (`CarTuning.BringTo`).

### Nitro, tow and gears

`NitroSystem` fills by driving well: a slide, a tow, a close pass. Most of the push is torque and goes through the tyres.
`DrivingSkills` is what stands between the thumb and it. Gears by hand are a choice, and given in a drag race.

## Tuning and looks

- **`CarTuning.Build` works on a copy; the asset is never touched.** More grip brings the centre of mass down with it, so
  no part brings a car nearer to tipping. `Validate Tuning` builds every car at every stage and asks that, whether it
  sits on its floor, and whether it stays within two classes.
- **Bolted-on parts come out of one Blender script, `parts.py`, which knows no car by name.** It feels along the finished
  bodywork, so a new car gets its parts by existing. `CarDresser` joins what is chosen into one mesh of three materials.
- Vinyls are `VinylPainter`: three masks and a number in one texture, coloured in the shader.
- `Render Look Sheets` shows every car with every part. Raise `CarLooks.Version` when the painter changes.
- A mixed colour lies over every paint, so whoever sets a paint has to hand the dresser the look again.

## The rings and the race city

- **The Nordabfahrt closes the western half and the Ostschnellstraße the eastern one**, so the map is two rings that
  share Hochstadt. Both hang off existing roads through `PrototypeSetup.NewRoads.cs`, one `AddedRoad` each.
- Hochstadt has a ring of four-lane streets round its grid, a freight yard with a drift course in the south, and an
  airfield with a runway for drag races beside the Schnellstraße.
- **Place names on boards are strokes** (`RoadLettering`, over `Core.StrokeFont`): bars in the sign's own mesh, with no font
  and no draw call.
- Neon is window glass with a mark in its vertices (`AddNeon`), so a street of it costs no draw call either.

## The open world

- `SpotCatalog` lists forty cameras, drift zones, timed stretches and ramps. Driving through is taking part; three stars
  each. `SpotDirector` watches them while nobody races.
- **The five rivals' cars are the same five a race uses.** `FreeRoam` parks four at the nearest meeting point and sends one
  out to be met; flash the lamps behind it (F, or the button) and it is a duel. A race takes all of them first.

## Racing together

`RaceRoom` in `Horizon.Net` is one race as a picture that is sent again and again, like the rest of a room: which race,
how long until green, how far everybody is. A lost packet is a fifth of a second and never a lost start.

- **Everybody times themselves.** The host only collects, and the result is the same on every device because it is one list.
- The cars stay ghosts for one another, and such a race pays nothing: it could be given away between friends.
- **Peer numbers are given out again**, so a race's row can belong to somebody who has left. Only a row still waiting for
  the lights begins a race on this device.
- `Validate Shared Races` runs eight devices with up to two fifths of the packets lost; `Drive a Shared Race` goes through the
  pages as host and as guest. None of it has been driven on two real phones.
- The protocol is at version 2. A build with another version is told so and cannot join.

## Trying it without a phone

- `Drive the Career Flow`, `Drive the Open World` and `Drive a Shared Race` play the game through its own pages in Play mode and
  end with a count of what was wrong. In batch they take one to four minutes and `-only` picks a part.
- `Measure a Race's Frames` wants under a hundred bytes of garbage a frame, with a full field on the road.

## A connection that stopped short

**`ConnectTo` promises in its own remarks that "the tangent points are exact, so the walk ends on the
target rather than near it", and since `Turn` learned to skip a micro-arc that had not been true.** The
Bahçe Ring's pit road ended **2.651 m** from the junction mark on the circuit it leaves, against 0.000
for the Stadtfeld's fork and 0.000 for the Weissjochring's. `BuildTrunkFork` reported it — that check
exists because a fork is the one feature two courses have to agree about — and the fix took a
measurement to find, not a reading.

**The mechanism is the guard doing exactly what it was built to do.** A Dubins solve is arc, straight,
arc, so a connection always *ends* on an arc; `Turn` emits nothing for an arc under `PointSpacing × 0.4`
and carries the pose across it instead, which is what stops a two-point corner half a metre wide
appearing between ten-metre neighbours. So the builder's `position` arrives and the last control point
does not, and **the better the road above it is aimed, the smaller that last arc is and the more likely
it is to be skipped.** A well-authored approach is what triggers this.

**The arithmetic closes exactly, which is what turned a suspicion into a cause.** 2.651 m of arc at the
320 m radius that connection asks for is 0.4747°, and the probe measured the emitted heading 0.476° off
the one it was aiming at. The Weissjochring's final arc is 1.087° at 260 m — 4.93 m, a metre clear of
the 4 m threshold — so it emits and lands exactly. **One of the two was right by luck**, and nothing
about either course said which.

**The last point is moved onto the target, never a new one appended.** Appending would put a control
point two and a half metres from a ten-metre neighbour, which is precisely the spacing `Turn`'s
threshold exists to prevent — the Catmull-Rom's parameterisation stops resembling arc length across a
span that short, and `GetRadiusAtDistance` then reports centimetres to a `RoadShape` that banks on the
strength of it. Moving it stretched one span from 9.91 m to 12.56 m and bent it by half a degree; the
other two forks came back identical to the digit.

**`Close` is unaffected, and that was measured rather than argued.** It calls `ConnectTo` and then
removes the last control point, because a looping `RoadPath` draws the segment back to `points[0]`
itself — so whether that removed point sat on the target or two metres short of it, the surviving
geometry is the same. The reasoning says so and the build agrees: both circuits report their closure
identically to the digit either side of the change, 9.4 m and 1.3° on the Weissjochring and 10.6 m and
0.3° on the Bahçe.

**What it cost, against the same world built the day before:** the access road grew 2345 m to 2348, its
ribbon trim 50.7 m to 51.3, and the throat's seam against the paved edge got *better*, 29 mm to 26. The
vegetation moved by one grass tuft and four wildflowers, which is three metres of extra road shifting a
scatter grid. The heaviest tile, the draw calls, the tree line and both other forks are unchanged, and
the build has no `LogError` in it at all.

**`ArriveOn` errors past one point spacing rather than nudging.** A gap of a couple of metres is a
carried arc; a gap of twenty is the solve not having done what it reported, and moving a point that far
would paper over it.

## Two things nothing was watching

**The coast road had no roadside furniture at all, and it is the only driven road that did not.** It
was paved, validated, given a filling station, drawn on the map and checked for clearance, support and
surfaces — and then left with no delineator posts, no guard rail, no bakes and no board at either end.
Nothing reported it, and the reason is structural: **every check here walks one road asking whether
what is there is right, and not one asks whether anything is there.** The list of roads that got
furniture and the list that got checked were maintained separately, and the second is the one anybody
reads.

**What it turned out to want was one of the four, which is worth recording because it contradicts the
reasoning that found it.** The argument for looking was that this road runs beside the Westmeer, so it
is where a rail matters most — and `GuardRailBuilder`'s drop test says *nothing is exposed enough*,
because the ground there does not fall away. It has 648 triangles of delineator post now, no rail, no
signs (nothing under 48 m, no bore, no village) and no covered section. **The measurement was the
answer and the reasoning was only what made anybody take it.**

**A page height that does not move after a layout change is the change not having happened.** The garage page stood
at 1098 units for a fortnight; moving its list into `ScrollList` changed nothing, because the cap was a number of
rows and that list had exactly so many. It caps on a height now.

## How long a rebuild takes

Three minutes and twenty seconds, and it was ten and a half. That matters because **this project's only
instrument is a picture**, and a picture costs a rebuild — so the length of the loop is the length of
every argument in this file.

**Nine tenths of it was one phase, and the phase was not doing what it looked like.** "Terrain,
vegetation and buildings" was 589 of 615 seconds; everything else in the world put together was
twenty-five. That loop builds 1894 tiles of a few hundred triangles each, so 311 ms a tile is absurd for
the geometry — which means it was never the geometry.

**The first answer was wrong, and it is worth recording because it was so plausible.**
`HorizonAssetUtility.Reload` called `AssetDatabase.SaveAssets()` once per asset written — a flush of
every dirty object in the project, four thousand times in a build that writes four thousand meshes.
Removing it changed the phase from 589 s to 616 s: noise. **A cause you can tell a good story about is
not a measurement**, and the fix for that is to stop reasoning and instrument. `AssetIoMilliseconds`
exists because of this, and it answered immediately: 547 of the 589 seconds were inside `ReplaceAsset`.

Then, in order:

- **The per-asset `ImportAsset(ForceSynchronousImport)` was never needed.** `AssetDatabase.CreateAsset`
  makes the object it is handed *be* the asset at that path, so there was nothing to load back and
  `LoadAssetAtPath` was returning the same reference the caller already held. 589 s → 481 s.
- **The `DeleteAsset` before it was redundant, and it cost far more than itself.** `CreateAsset` removes
  whatever is at the path before writing, so the explicit delete was asking the database a question it
  was about to answer and then doing the work twice. Split three ways the method measured 182 s deciding
  and deleting against 257 s writing — and taking the delete out did not save 182 s, it saved 323 s,
  because **`CreateAsset` on a path that was just deleted is twice as expensive as overwriting one that
  is still there.** 481 s → 161 s. Validation fell from 17 s to 3.6 s as well, on no change of its own.

**The scene is what says the world survived it, and it is also what said one thing had not.** It is
15 720 095 bytes against 15 720 419 before, holds 5624 mesh references and **zero embedded meshes**, and
every count in the build log is identical — 1894 tiles, 643 664 terrain triangles, 14 008 920 of
vegetation, 467 poplars. Had `CreateAsset` stopped persisting these meshes they would have been
serialised into the scene instead, which would have shown as a scene several times the size and as
`ReportOrphanedAssets` naming every one of them.

**But the draw-call budget came back at 1418 resident material slots over 243 chunks, against 819 over
100.** Nothing about the geometry had moved; what had was `WorldChunk.RecalculateBounds`, which unions
`Renderer.bounds` — **a cached value, and not always a fresh one when an editor script asks for it.** It
had been correct only because the import round trip forced every mesh through the pipeline first, so
taking that out left a minority of chunks holding a stale figure: median radius unchanged at 123 m,
mean 124 → 408, largest 525 m → **6.4 km**, and a chunk that believes it is kilometres wide is never
out of streaming range.

The fix is not to put the round trip back. Chunk bounds are taken from `MeshFilter.sharedMesh.bounds`
now — serialised with the mesh, so it cannot be stale — transformed by the renderer's own transform,
which is what `Renderer.bounds` is supposed to be anyway. 819 over 100 chunks again, and the radius
distribution is identical to before, number for number.

**The lesson is the one that keeps recurring here.** A ninefold speedup was not free; it was free *and*
it broke something two systems away, in a value nothing looked at directly. What found it was a report
that exists for a completely different reason, printing a number every build whether or not anybody has
asked a question about it. That is the argument for printing them.

**The 718 orphans that warning does report are older than any of this** and were in every build measured
here: derived output from world layouts that no longer exist. Deleting them is safe, which is what it
says.

`StartAssetEditing`/`StopAssetEditing` around the tile loop is the next lever and is not pulled. What
remains is 117 s of `CreateAsset` across 3751 assets — 31 ms each — and batching them defers every import
to the end of the block, which is a change to when things exist rather than to how long they take. At
three minutes the loop is short enough to argue with.

## Updating

The game is sideloaded, so nothing tells a player that a release happened. `Horizon.Updates` asks
`api.github.com/.../releases/latest` once per app start and `UpdateScreen` puts the answer on the
start screen: a version row, and behind it a page with the release notes and a download button.

It only ever **offers**. The button hands the APK URL to `Application.OpenURL`, and the browser plus
Android's own installer do the rest. An in-app download would need `REQUEST_INSTALL_PACKAGES`, a
FileProvider in a `.androidlib` manifest and an install intent through `AndroidJavaObject` — every
failed attempt at which costs a twenty-minute IL2CPP build to observe.

`ReleaseVersion.TryParse` encodes a version the same way `AndroidBuild.TryVersionCode` does
(`major*10000 + minor*100 + patch`) **on purpose**: that is the `bundleVersionCode` Android compares
when deciding whether an APK may install over the running one, so a release the game calls newer is
one the installer will accept. The copy exists because `AndroidBuild` is Editor-only; change one and
change the other.

`AndroidBuild.Configure` sets `forceInternetPermission`. Unity's "Auto" infers INTERNET from what
survives IL2CPP stripping, and when it guesses wrong the symptom is a transport error on the phone
against a check that works in the editor.

## Driving together

Up to eight people in one world, over the local network. `Horizon.Net` is the wire and the transport;
`NetSession` in `Horizon.Game` is everything above it. Before this the project had no networking code
at all — the only network I/O in it was `ReleaseFeed` asking GitHub once a run whether there was a new
release.

**Three things about this world made it far cheaper than it sounds.** The geometry is *baked*, so two
devices on the same build have the same mountains down to the triangle and nothing about the world has
to be sent — only a handshake saying the builds match. `VehicleController.SetInput` and
`ChaseCamera.SetTarget` were already written against interfaces rather than against the one car. And
`WeatherDirector` *polls* `PlayerChoices.Weather` rather than being told, so a guest taking the host's
sky is one value written in one place, and the rain, the wet road, the grip and the noise on the roof
all follow with no second ramp to fight the first.

**LAN first, behind a transport interface, and the relay is a second class rather than a rewrite.**
The choice was between a game that needs no infrastructure and one that needs a server; `INetTransport`
is what makes the first not be a dead end. It is seven members and knows nothing about cars, rooms or
weather. Two things will defeat LAN and neither is a bug: most routers and effectively every public
network have client isolation on, and Android drops broadcast frames unless something holds a multicast
lock. **That is why joining by typed address sits beside the discovered list rather than behind it.**

**There is no reliability layer, and that is the design.** Joining, leaving, changing car, moving the
clock and changing the weather are differences between two pictures of one state, so the host sends the
whole roster once a second and a guest takes the newest it has. Nothing is acknowledged, re-sent or
numbered; a lost packet costs a second of staleness. The alternative is several hundred lines whose
failure mode is a room that disagrees with itself and no way to tell which end is wrong. It is the
`Room` message that buys this, and every other decision in the protocol leans on it.

**A remote car has no `VehicleController`, and that is the single most important thing about it.**
It would be simulated, which the next paragraph rules out. Rivals do have one, so **the player's car is
`PlayerVehicle.Current` and never a scene search**: a search hands back whichever controller it meets first,
and that is a rev counter reading somebody else's engine.

**Nor does it simulate.** Feeding one through `SetInput` with the sender's pedals is the tempting design
because that seam already exists — and two devices integrating the same car from the same inputs come
apart within seconds: different frame times, different traffic in the way (which is solid and is not
synchronised), different surface under the wheels, and floating point that does not agree between an ARM
phone and an x86 editor. What arrives is where the car *is*, which is the one thing that cannot be wrong.

**`VehicleBodySet` checks `controller`, `lights`, `hull` and `engineAudio` separately, and that is what
made the whole feature cheap.** A remote car carries one with only bodies, wheels and paints filled in:
it swaps a mesh, a tyre and a paint and touches no physics, no beams and no engine it does not have. Ten
shells per slot is seventy inactive GameObjects across the pool, sharing ten bodies and ten wheels.

**Those are lighter builds of the garage's cars, and not a second set of models.** `remote.py` runs each
car's own script over building blocks that spend less (no bevels, fewer sides, no cabin, wheels with one
face), so an edit to a car reaches both. `CarModels.RemoteBody` folds nine materials into four: paint, the
two lamps that are swapped, and one for the rest, which says what it is on its vertices the way the traffic
does. The left-hand wheel pivots are mirrored with a negative scale, because the wheel has no inner face.

**No `Light` components, no collider, no audio.** The lamps are material swaps on the body's own
submeshes, which is what makes eight cars affordable against a budget that allows realtime shadows from
the sun and nothing else. The collider is absent because a snapshot-driven body is kinematic and wins
every exchange — you would be shoved aside by a car that, on its owner's screen, never touched you, and
`Impacted` already has three subscribers so a phantom contact is felt three ways. And the silence is the
note against `EngineAudio` applied honestly: the car is the subject of this game and a second engine at a
distance is exactly the "second thing to listen to" that got the ambient world audio deleted.

**A snapshot is thirty-two bytes and position is three plain floats.** The world is sixteen kilometres by
ten and a float32 carries about a millimetre at thirteen kilometres out — `Validate Wire Format` measures
it at **0.00 mm**, which is the point of measuring rather than reasoning. Rotation is the whole quaternion
as four int16 rather than a smallest-three: that saves four bytes and costs a class of bug that shows as a
car occasionally upside down. Body and paint ride along in every snapshot so a car that appears before its
roster row is not a fastback in the first paint for a second. A full room is 264 bytes a tick, **3960 bytes
a second** down to each guest.

**Nothing allocates once it is running, and on the host that took two tricks.** A guest `Connect`s its
socket so it can `Receive` and `Send` with no endpoint at all; a host cannot, so `FastEndPoint` caches its
own `SocketAddress` and returns itself from `Create`. Both of those methods are virtual and both stock
implementations allocate — an `IPEndPoint` per datagram received and a `SocketAddress` per one sent, which
at fifteen hertz across seven guests is a couple of kilobytes a second of garbage in a game whose budget
forbids any.

**A guest's `Hello` repeats for ever, and stopping it at the join was a real bug.** It was sent once a
second only until the roster came back with the guest's own token in it — a name delivered as an
*event*, in a protocol whose entire argument is that identity, like everything else here, is state
that gets resent. What that produced was an asymmetry visible from the car: `ExpirePeers` rewrites the
**host's** own roster row from `PlayerChoices` every frame, so the host's nickname changed live, while
a guest who typed theirs after joining — which is when anybody types one, because that is when you see
everybody else's — was stuck under `Driver n` for the rest of the session. Changing car or paint
mid-session had the same hole, hidden only because a snapshot carries body and paint too. It costs
forty-six bytes a second and it makes the join stop being a special case: the packet that introduces a
guest and the packet that keeps it current are the same packet. The build string that rides along is
compared as bytes now rather than decoded, since it arrives once a second per peer for ever.

**The name field is on both room pages, and that is not duplication.** Once a guest is in a room,
`MultiplayerScreen.Open` sends them to the room page and the page carrying the field is unreachable —
so a nickname could only be set before joining, which is before anybody knows they want one. The two
fields are written through one method for the reason the map's key reads its swatches off the graphic:
two boxes showing one value that could disagree is the menu lying about the world.

**A channel that speaks is admitted, whether or not it introduced itself.** A guest whose `Hello` was
dropped would otherwise send snapshots into a host that never draws them, for ever, because the thing that
would fix it is the packet that went missing. It is also what makes `LoopbackTransport` work with no
protocol knowledge at all — so the rule is exercised every time anybody tests.

**A guest does not get to say which peer it is, and it does not get to say how many.** On the host the
channel decides the peer id, and exactly *one* snapshot is read out of a guest's datagram however many it
claims. The second half of that is not paranoia: `LoopbackTransport` hands the host's own bundle back, and
reading it all would stamp every row in it with the same channel and leave the ghost jittering between its
own stale position and the host's.

**A sprint through a valley is not a manoeuvre.** `MoveTo`, `Respawn` and every start place move a car by
kilometres, and an interpolator handed two positions a valley apart slides it through the landscape at two
hundred metres a second. The flag for it is *measured* rather than hooked into every placement — a car that
has moved twenty-five metres since the last snapshot was placed, not driven — which is one test instead of
a list of call sites to keep in step.

**A guest's own weather and hour are put back when it leaves.** The sky is written through
`PauseMenu.SetWeather`, which is the one place a preset becomes an `Overcast` value — and that method also
calls `PlayerChoices.Save`. Without the restore, an evening in somebody else's rainstorm quietly becomes
what this player had chosen, and they find out the next time they launch alone. The clock is nudged rather
than set: it runs an hour a minute, so a snap once a second would be a visible step in the shadows.

**The trip page goes read-only for a guest and says why.** A button that silently does nothing is
the menu lying about the world, which is the rule rain was held to. The "Weather" heading is rewritten
rather than a row added, because that costs the page no height.

**Two menu pages and not one, and the reason is measured.** A page had about a thousand
units; a single page holding both the join state and the room state comes to thirteen hundred — its top and
bottom rows off the screen, on a menu with nothing to scroll with. The front page and the pause menu each
gained an entry by *widening a row that already existed* rather than adding one, for the same reason: both
have stood within twenty units of the limit since the garage reached ten cars.

**The room page carries the Drive button, and it did not at first.** Two people got into a room, both
looked at a page saying they were in it, and neither could start: the way on was Back and then Drive
from the front page. That reads as the game not being ready rather than as the button being one screen
away. It cannot simply call `StartScreen.Drive` either — that applies the car, the conditions *and the
start place*, which is right on the way in and would teleport a car back to the beginning of the
session when pressed from a pause. After the start screen has finished, the same button is a resume.
Leave and Back moved onto one row to pay for it, because the page was at 930 units against the
thousand `ValidatePageHeights` allows.

**`MapLine.KindCount` is untouched, deliberately.** Another player is not a `MapMarkerKind` — those are
baked into the `WorldMap` asset by the setup tool and somebody who joined two minutes ago is not in it. They
get sprites, the way the driver's own car marker already does, and the key gained one row reading the same
constant the marker is tinted with. Adding a kind is what once made the entire map draw nothing.

**Every list row and every marker is built *inactive*, which is the opposite of the boost gauge's rule and
is right here.** That rule exists because an instrument left inactive appears in no picture this project
takes. A row in a list of discovered hosts is not an instrument: it exists because somebody was found, and
in a saved scene nobody ever is. Left active, the previews came back showing two blank grey slabs where the
host list is and four where the player list is — which is what a player sees for the first second of every
visit, and reads as broken buttons rather than as an empty list. The full-screen map's own forty-eight name
labels have always been built this way.

**A room is opened from a paused menu, and that broke the interpolator in a way no picture would
show.** `NetSession` runs on unscaled time throughout — it has to, because the whole of joining
happens at `timeScale` zero — and `RemoteCar` was stamping its snapshots with `Time.time`. So every
packet that arrived while the menu was up carried the same instant, the interpolator found every pair
zero apart, and the first thing anybody would have seen on pressing Drive was their friend's car
snapping between two positions. One clock or the other, never both.

**`Validate LAN Transport` opens a real host and two real guests on the loopback, and it exists for
one assumption.** A host reads with `ReceiveFrom` and hands it a `FastEndPoint` that caches its own
`SocketAddress` and returns `this` from `Create` — which removes an allocation per datagram and rests
entirely on the runtime calling those two virtual methods. If it ever stops, every sender's address
reads as zero, **every guest maps to channel zero**, and what shows is a room where the second person
to join replaces the first: no exception, no warning, nothing in any log. Reading the code cannot
settle that; two sockets can, in about a second. It reports channels 0 and 1, and that a reply
addressed to one reaches only that one.

**A guest that cannot reach anything looks exactly like a guest that is being slow.** UDP to an
address with nothing listening produces no error on most platforms, so a wrong number, a router with
client isolation on and a host that has just quit are all the same silence. `JoinPatience` is eight
seconds, after which the page says so and names the two things worth checking — without it the screen
says "Joining..." for ever and there is nothing to act on.

**`Validate Wire Format` and `Render Multiplayer Preview` between them cover the two halves.** The byte
layout is the one part of this a picture cannot check at all — a quantisation a hair too coarse draws a
perfectly good car a few centimetres off somebody else's road, and no frame anywhere distinguishes that from
the network being slow. Everything else is the ordinary case here, and the pictures found four faults the
build reported nothing about: cars sunk into the road because the tool used a flat ride height instead of the
body's own; tail lamps lit at four in the afternoon because the tool set the headlight flag in the day
frames, which is a state the game cannot be in; the nearest car half outside the frame; and — the one worth
remembering — **every one of the first four frames was taken from behind, and a car's headlights are on the
front of it.** The lit-lens material is the whole reason another player is visible at night, and it appeared
in none of them. A frame that cannot resolve its subject is worse than no frame, because it looks like an
answer.

**`LoopbackTransport` is thirty lines and is the most valuable thing here.** It holds what this device sends
for a third of a second and hands it straight back, so the snapshot buffer, the interpolation, the wheels,
the lamps, the name tag, the mark on the map and a car timing out can all be built and *looked at* in the
editor on one machine with no build, no second device and no network. You drive along behind a ghost of
yourself.

**What is not done, and is said rather than hidden.** There is no relay, so this is one Wi-Fi only. Traffic
is not synchronised and cannot cheaply be — `TrafficDirector` recycles cars around where the local player is
standing and looking, integrates over `Time.deltaTime` and runs 24, 56 or 96 of them depending on a local
quality setting, so two devices diverge within seconds; it stays local and non-authoritative. Remote cars are
ghosts, and the gentle mutual push-apart is a later change and a room setting. And none of the network path
has been driven on two real devices yet: the editor as host with a development build over USB as guest is the
fast loop, and a release build is only needed at the end.

## Commits

Imperative mood, English, one logical change per commit. Do not commit `Library/`, builds, or
`UserSettings/`.
