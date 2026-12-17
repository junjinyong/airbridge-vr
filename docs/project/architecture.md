# Current architecture

This guide maps the saved scenes to their runtime code, authoring tools and tests. See [status](status.md) for verified behavior, [decisions](decisions.md) for design choices and [development](development.md) for commands and controls.

## Project definition and boundaries

The repository root is the Unity project. [ProjectVersion](../../ProjectSettings/ProjectVersion.txt), [manifest](../../Packages/manifest.json), [lockfile](../../Packages/packages-lock.json) and shared settings govern the environment; do not fit them to one developer's installation.

Owned content is under `Assets/_AirBridge/`. `Assets/XR/` is package-generated shared configuration. `RescueMission` is a self-contained, authored mountain course using the shared pilot, input and physics components. `RescuePractice` loads `Part2Flight` additively and opens the exercise selector. Opening `Part2Flight` directly starts the independent flight at its default farmhouse destination. The [Part 2 plan](part2-plan.md) owns the stage boundaries and the [scenario guide](scenarios/README.md) covers content changes.

`VR/FlightInput.cs` and `VR/GroundRescuePlayer.cs` own the mission bindings and create their actions at runtime. The project-wide actions reference in `EditorBuildSettings.asset` points to a template asset absent from the repository.

## Runtime files

Paths start at [`Assets/_AirBridge/`](../../Assets/_AirBridge/). Files listed together share the first file's directory unless another path is shown.

For a Solgae bug, first identify the [operator phase and aircraft state](#mountain-exhibition). On foot, trace `GroundRescuePlayer` → `RescueScenario`. In flight, trace `FlightInput` → `QuadcopterPid` for motion and `FlightMission` → `MountainCourse` for landing and delivery rules. Check the state before changing a cue in `MountainHud`. The selectable Inje exercises use `FlightHud` and their own scenario data.

| File/directory | Responsibility |
| --- | --- |
| `AirBridge.Runtime.asmdef` | Input System, uGUI, XR Core Utils and URP runtime APIs. |
| `Drone/QuadcopterPid.cs`, `Drone/RotorAudio.cs`, `Drone/RotorVisuals.cs` | Fixed-step control, payload response and resettable commands. Audio and blade rotation read the same motor state. Each pivot follows its own thrust, spins down on shutdown and limits the angle per frame to reduce aliasing. |
| `Drone/ThirdParty/UnityDroneControl/` | Original source and licence/provenance notice |
| `Mission/FlightMission.cs` | Physical state, launch interlock, landing clearance, contact, deadline, parking and retry |
| `Mission/PilotTraining.cs`, `TutorialFlight.cs`, `TrainingManeuvers.cs`, `PilotTrainingRecovery.cs`, `TrainingMarkers.cs`, `PilotInstructor.cs`, `Resources/PilotTraining/` | Shared fullscreen lesson, recorded guidance and exercise radio. [Dialogue authoring](scenarios/mountain-dispatch.md#구현과-교체) |
| `Mission/RescueScenario.cs`, `Mission/RescueMissionEntry.cs` | `RescueScenario` owns order playback, custody, stage transitions and retry. `RescueMissionEntry` loads `Part2Flight` for the `RescuePractice` entry. |
| `Mission/RescueCatalog.cs`, `Mission/Resources/RescueScenarios/` | Independent dispatch, route and handover data, presets and offline audio |
| `Mission/MountainCourse.cs`, `MountainGuidancePath.cs`, `PowerLineHazard.cs` | Solgae stops and weather, required low gate and advisory bypass, smoothed route and recovery guidance, wire proximity |
| `Mission/MountainLandingArea.cs`, `MountainResident.cs` | Active landing surface highlight and procedural resident pose and movement |
| `Mission/MountainRadio.cs`, `MountainTelemetry.cs` | Prerecorded dispatch and progress-based hints, simulated battery, GPS and station link |
| `Environment/Mountain/`, `Scenes/RescueMission.unity` | Fixed order in `Order.json`, baked terrain and contour chart, controller and scenery assets, and the authored exhibition scene. |
| `VR/TrackedRescueControllers.cs`, `TouchControlMotion.cs` | Grip-pose models, independent right-hand aim and OpenXR contact and movement for the articulated controller meshes. |
| `UI/OperationsGuide.cs` | Phone indicator and shelf work light driven by the active mission phase |
| `Mission/Challenge/` | `FlightChallenge` owns stage transitions and input. `CoinField` shares the mesh, pickup sweep and feedback. `FreeFlightCourse` and `PracticeCoins` manage gates and replenishing groups. `CoinCourse` owns the fixed trail and checkpoints. `PrecisionLanding`, `ChallengeEffects`, `ChallengeScore` and `ChallengeLeaderboard` handle target paint, effects, scoring and local records. |
| `UI/ChallengeHud.cs`, `ChallengeResults.cs`, `ChallengeStar.cs`, `ChallengeKeyboard.cs`, `LeaderboardPanel.cs` | The HUD keyboard and result buttons share the Touch aim ray. The opening menu owns the public board, PIN keypad and final clear confirmation. All three surfaces accept desktop input. |
| `UI/PreflightMenu.cs` | World-space menu, hit areas and feedback. GroundRescuePlayer supplies the mouse or right pointer ray. RescueScenario owns the session options. |
| `Environment/Mountain/WoodlandSites.cs`, `SolgaeWoodland.cs`, `Editor/SolgaeCanopyBake.cs` | The site sampler fits trees and undergrowth to the relief and keeps flight space clear. The renderer groups them by patch and distance. The Editor bakes the shared vegetation and rock atlas. [Placement and cost](geodata.md#solgae-background-woodland) |
| `UI/MountainHud.cs`, `MountainChart.cs`, `MountainHazardFrame.cs`, `CameraRain.cs` | Objective and telemetry, outlined subtitles, terrain chart, projected hazard frames, lens rain and the desktop ground-interaction crosshair |
| `UI/PilotStationLink.cs`, `PilotTrainingPanel.cs`, `TrainingGateCue.cs` | Live mono station preview, fullscreen Tutorial cues and handoff fade. The training arrow follows the camera on a desktop rectangle or a tracked HUD ellipse. Turn hints use aircraft yaw. Release video on leaving the station. |
| `UI/PilotInputOverlay.cs` | Draws live inputs and training cues without recording them. `RescueScenario.Options` holds the [display mode](part2-plan.md#training-flow) for the session. |
| `UI/PilotControlHints.cs` | Transmitter and Touch model switching, button rings, offscreen input glyph and reset hold meter |
| `UI/PilotFlightInstruments.cs` | Heading, airframe pitch and roll, velocity-based ground track and nose cue. Both cameras project the heading-centered ladder along constant-elevation world rays. The chase zero row can extend above the normal tick area to account for the downward orbit angle. |
| `UI/SkipPrompt.cs` | White progress ring and `SKIP`. The ground player owns the phone hold and `PilotTraining` owns the pad hold. Cancellation takes effect before the cue fades. |
| `UI/PilotPanel.cs` | Custom panel mesh and shared HUD layout helpers |
| `UI/PilotTransmitter.cs`, `PilotRadioFace.cs`, `PilotRadio.png` | Flight input drives the two drawn gimbals, camera key and independently moving precision and brake levers. They share desktop and stereo HUD placement. |
| `VR/FlightInput.cs` | Keyboard/Touch commands to the same controller and mission. Mouse and key inputs provide independent desktop camera rotation. |
| `VR/FlightCamera.cs` | First-person and chase views for Solgae and Inje, with independent desktop look or tracked Quest head pose |
| `VR/FlightQuestPresentation.cs` | Platform camera/audio and HUD selection; follower remains active |
| `VR/GroundRescuePlayer.cs` | PC and Quest first-person movement, camera handoff and nearby raycast interactions |
| `VR/RescuePickupOutline.cs`, `VR/Resources/RescuePickupOutline.shader` | Depth-tested, cached silhouettes for the current choices and the one aimed target |
| `VR/ControllerGroundGhost.cs`, `VR/Resources/ControllerGroundGhost.shader` | Ground-only Touch occlusion at the two Solgae receipts |
| `Mission/ResidentHand.cs` | Quaternius wrist frame and finger animation shared by both receivers |
| `UI/FlightHud.cs`, `UI/FlightHudOverlay.shader` | Telemetry/navigation/start/result; depth-independent stereo-capable Quest HUD |
| `Environment/Flight/`, `Scenes/Part2Flight.unity` | Flight prefabs/materials, baked dispatch/arrival sets, collision mesh and fictional sites |
| `Environment/Geography/FlightMapColliders.cs` | Building colliders on loaded Part 2 tiles only |
| `Drone/WorkflowDemoDrone.cs` | Kinematic movement/bounds/reset for retained samples |
| `VR/WorkflowDemoInput.cs`, `VR/WorkflowDemoView.cs` | Sample keyboard/Touch profiles and desktop/Android view selection |
| `VR/DroneCameraView.cs`, `Drone/SurveyDrone.prefab` | Observation-map view/pitch/orbit and replaceable primitive visual |
| `UI/WorkflowDemoReadout.cs`, `UI/MapSurveyStatus.cs` | Primitive readout; map telemetry/credits and 20m observation clearance |
| `UI/AssetReviewController.cs`, `Environment/AssetPreview/` | Desktop candidate inspection, licences and reversible observation-flight handoff |
| `Environment/Geography/MapHeightfield.cs` | Interpolated metric height data |
| `Environment/Geography/MapTileStreamer.cs` | Sequential detail loading/eviction, background visibility and unused-asset cleanup |
| `Environment/Geography/InjeDemo/`, `Core/Rendering/` | Baked geographic meshes/materials and URP configuration |
| `Scenes/WorkflowDemo.unity`, `Scenes/GangwonMap.unity` | Primitive input sample and map observation root |
| `Scenes/GangwonTiles/`, `Scenes/AssetReview.unity` | Sixteen additive detail scenes and separate desktop asset trial |

## Mountain exhibition

The authored scene contains the operations interior, terrain and collision meshes, launch and receiving surfaces, the core village, eight lane dwellings and thirteen outlying farms. It shares the physics, camera and input components with practice. Its heightfield, route, hazards, resident and doorway are local to the scene. The course stays resident during flight. Grove and cattle LOD reduce visible detail with distance. [Solgae authoring](geodata.md#solgae-mountain-exhibition-course)

On foot, the right aim pose selects nearby interactables. The right controller is hidden while the receiver is held. `GroundRescuePlayer` measures the distance to the nearer ear and `RescueScenario` applies the volume curve to the dispatch clip. Completing a fresh 1.5 s hold during the Solgae call cancels the audio sequence and uses the normal transition to supply selection. Replaying the call preserves cargo. The console and replay align the current tracked eye once, then preserve physical head motion.

During `LateUpdate`, `PilotControlHints` (order 10) selects the transmitter or the Quest hand cue. `MountainHud` (order 20) then passes `TrackedRescueControllers.UsesHandModels` to `PilotInputOverlay.Paint`. This flag reflects the interaction phase even when tracking drops out. Using the visible meshes instead would make the diagram flicker in Training only and Auto.

Both grip poses must be valid to show the flight pair. During delivery an unavailable or offscreen button gets a HUD symbol. The Tutorial uses its own coaching panel. Input bindings stay active regardless of model visibility. First-person flight hides cargo attached to the aircraft. Chase and receipt views show it.

`MountainCourse.AdvisoryKind` controls the weather cue independently of its label. `CameraRain` updates up to 22 lens drops once per frame using a private random stream. Both eyes read the same geometry across the full lens. Instruments draw over the drops, including the attitude ladder. Storm intensity controls the dry interval, scale, opacity and chance of larger streaking drops.

In Solgae, `RescuePhase.Flying` covers training, the timed sortie and Flight Challenge. Check `Practicing` and `InChallenge` before applying delivery behavior. `FlightMission.Training` is absent in Inje. During [training](part2-plan.md#training-flow), `MountainCourse` samples input and physical response while suspending navigation, weather, telemetry and deliveries. The instructor observes normal pilot commands. Wrong inputs affect the same PID as in delivery. Only narration temporarily takes over from the pilot to damp velocity. Stalled drills offer a local reset through the station shutter. Recovery clears velocity, PID state, contacts, camera offsets and current effort while retaining completed prerequisites and payload.

`PilotTraining` spans four partial class files. The `Lesson` array in `TutorialFlight.cs` defines the order of all 21 steps. The `PadDrill` enum retains retired values and supplies bit positions for completed steps. `PilotTraining.cs` owns step transitions and the skip hold. `PilotTrainingRecovery.cs` tracks stalled progress and checkpoint recovery. `TrainingManeuvers.cs` evaluates motion and supplies `Recommended` to the diagram, transmitter and coach. Its stopping estimate uses speed, tilt, angular velocity and payload. `TrainingMarkers` draws the ground dot and dashed estimate with one cached mesh.

`PilotTraining.EnterStep` enables landing from `TurnHome` through the descent steps. A safe early landing on the launch pad completes training under the [same stability and impact rules](part2-plan.md#acceptance-checks) as both delivery yards. `RescueScenario.FinishTraining` checks `InMission` and calls `PrepareSortie` with cargo or `FlightChallenge.StartFree` without it.

`OperationsGuide` switches the authored phone and shelf fixtures using the dispatch or selection phase. `PilotStationLink` shows cargo-ready status and the live feed when both kits are loaded. A change of phase rebuilds the eligible orange silhouettes once. Aiming changes the previous and next target through property blocks and drives the purpose card in `MountainHud`. During loading, a hit on the aircraft highlights only `FlightCamera.visual`, excluding cargo already on board. `Order.json` owns candidate purposes and the first-choice correction, while `RescueScenario` enforces custody and the ordered load.

`FlightMission` reports contact, failure and stable landings. `RescueScenario.Update` routes them to the lesson, challenge or delivery handoff. `FlightChallenge` keeps its objects under a separate runtime root. Both coin pools use `Mission/Resources/AirBridgeGold.shader`. Free Flight uses the active camera from `GroundRescuePlayer.Eyes` to protect visible coins. Recovery regenerates the field but keeps practice counts. Score Challenge clears those counts and starts its own fixed course. Race recovery preserves view, time and collected coins. [Rules and tuning](part2-plan.md#flight-challenge)

In Start Mission, the station uses a 512 × 288 mono preview. Entering the Tutorial releases its texture and transfers the pilot to the full aircraft view. Completion or skip restores both kits, original yard, view preference, full charge and a stationary aircraft. `AwaitingLift` requires neutral after the fade and a new climb before starting physics, the attempt counter and the clock. `MountainHud` and `PilotTransmitter` cue lift and first-yard precision descent. In-flight braking remains optional.

Village entry latches visual search until retry or replay. During delivery, use `RescueScenario.Phase` for the operator's view and `FlightMission.State` for the aircraft and clock.

| Handoff | Operator phase | Aircraft and timing |
| --- | --- | --- |
| First stable landing | `Flying` | `ParkedForDelivery` stops the motors. The clock keeps running. |
| Blanket release | `WitnessFirstCollection` | Still parked. `MountainCourse.BeginFirstRelease` removes the blanket mass before the resident picks it up. A timeout can still fail the attempt. |
| First resident walks away | `Flying` | `ContinueSortie` selects the second yard and sets `Flying` with `AwaitingDeparture`. The camera returns immediately. Climb restarts the motors without resetting elapsed time. |
| Final stable landing | `WitnessCollection` | `Succeeded` freezes time and charge. The second pickup removes the medicine mass. The resident reaches the doorway before `ConfirmCollection` sets `Complete`. |

Both residents share the walking and reach solver. `ResidentHand` derives the palm from the knuckles, shares twist with the forearm and closes the fingers over the case seam. Preserve world pose when attaching the case for a continuous lift.

`MountainRadio` plays prebuilt dialogue from the exhibition order and stores one answered clue per stage. The radio and keyboard actions enter the same state machine. `MountainTelemetry` samples simulated sky and station visibility at 2 Hz and supplies the chart with either a sampled fix, an estimate or an unavailable state. Neither component requires a service or head tracking in the desktop path.

`MountainHud` presents the same debrief on the desktop canvas and Quest eye-mounted canvas. It takes the recorded failure cause and accepted touchdown speeds from `FlightMission`, charge at the last timed sample from `MountainTelemetry` and the witnessed count from `MountainCourse`. The touchdown value is the relative collision speed at contact, before the stability hold. The timer and charge stop on the final stable landing, then the final receipt reveals the metrics. The course resets charge and the flight resets the contact measurements on retry.

## Part 2 physical flight

`Part2Flight` uses the Inje map assets and streaming, one Rigidbody/box collider and one `QuadcopterPid`. Standalone flight has a fixed AED cargo label. `RescuePractice` sets the selected cargo and chooses one of three Inje landing colliders. Solgae tracks two different kits and switches the active receiving yard after the first release.

The shared `FlightDroneVisual` prefab contains a fixed airframe, four pivoted propellers and translucent sweeps. To regenerate `Drone/Rotors/` from the imported Innerscene OBJ, use **AirBridge → Rescue Mission → Bake flight rotors** in the Editor. [FlightRotorBake](../../Assets/_AirBridge/Editor/FlightRotorBake.cs) preserves the source model and material assignments. Check all four pivots and both camera modes if the import changes.

The controller adapts upstream `Kontrola3.cs` revision `8f9eb2d057da013aa736a13d5a442d304bad9c90`; original text and the upstream MIT declaration/attribution limitation are in the [source notice](../../Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md). Adaptations replace legacy input/logging, use fixed steps and Unity 6 velocity APIs, add mass-aware gravity bias, bound integrals/tilt/nonnegative rotor forces and reset state. It retains simplified velocity/attitude/yaw loops, rotor mixing and lateral-force yaw approximation. It is velocity-assisted and uncalibrated, without detailed motor/aerodynamic simulation.

`FlightInput` shapes yaw before precision scaling. Standard passes keyboard input and post-deadzone stick displacement through directly. Gentle starts a keyboard turn at 35% and uses smoothstep to reach full input in 0.24 s. For a post-deadzone stick value x, Gentle outputs x × (0.8 + 0.2 × |x|). The controller receives zero on release. Body rotation still settles through the PID.

The flight rig defaults to a 1 kg dry mass, 8 m/s horizontal reference, 3 m/s climb, 45°/s yaw, 25° target tilt and 12 N per-rotor cap. Precision scales commands to 20%, with top speed governed by the quadratic velocity feedback. Neutral commands retain normal coasting. Holding the brake commands up to 23° of tilt against horizontal velocity at 12° per m/s, raises the attitude gain and compensates vertical thrust while banked. The shared rotor model still determines motion.

`MountainCourse` adds 0.36 kg for the blanket kit and 0.14 kg for the medicine kit and removes each mass when the kit leaves the aircraft. The centered-load approximation updates hull inertia and collective hover bias. With cargo aboard, accelerating tilt and increasing climb build with time constants of 0.8 and 0.45 s per loaded kg. Payload smoothing applies to acceleration, leaving the steady speed targets and braking gains unchanged across loads.

`MountainTelemetry.Sample` subtracts 0.265 percentage points of charge per timed second and 0.1 percentage points per metre climbed. Descent gives no credit. This calculation runs on every elapsed-time update, independently of payload and the slower GPS sampling interval. [Planned energy model](part2-plan.md#data-boundary-for-later-integration)

`FlightMission.BeginFlight` enables physics. `ResetAt` resets body, controller, pose, timer, contact and outcome without leaving Play. Precision scaling stays constant through contact. The PID clears the climb integral on supporting contact when no climb is commanded. At a neutral stop it releases [stored braking error](part2-plan.md#training-flow) independently on each horizontal axis. Crossing the speed or tilt threshold or losing the assigned surface restarts the hold. The motors stay on until stable landing is confirmed.

The [landing limits](part2-plan.md#acceptance-checks) come from the saved scenes and active course. An upward terrain contact within the landing mat can supply the impact speed. Only contact with the assigned surface sets `DestinationContact` for the stability hold. Intermediate soft landings keep the timer running. The standalone entry allows more practice after stable delivery. Selectable practice transfers camera and input to the ground operator. `FlightCamera` preserves the aircraft shadow in first person.

Site assets follow the [grounding rule](geodata.md#flight-site-grounding): grouped hospital/destination authoring, shallow footprint footings only where needed and slope-following landing mats; no default site-wide raised box. This is baked Editor content, not a new runtime dependency.

The general 150 m ceiling uses height above ground from a downward raycast with a heightfield fallback. The Solgae Tutorial applies a smaller [practice boundary](part2-plan.md#training-flow) relative to launch. Inje routes share resident 129×129 DSM collision and streamed OSM building colliders. Each 3.5 m landing ring matches the success radius and has its own handover anchors outside the ring. The farmhouse remains the 824 m default course.

## Rendering and XR

First-person pitch and chase elevation are independent. Up looks up onboard and raises the camera in chase view. Both chase anchors start 8 m behind and 3.4 m above the aircraft. The Tutorial starts in chase. The sortie defaults to first person and applies the selection after training, skip and retry. Returning from the first receipt preserves the touchdown view. The camera orbits about the aircraft center, shortening the radius at obstructions. Solgae limits low angles near touchdown.

PC aims at the aircraft unless the pilot looks around. On Quest, left trigger plus right stick moves the eye anchor while preserving world up and the tracked head pose. Both stick axes must return to neutral before piloting resumes on that stick. Tutorial corrections ignore the reserved stick while the input display still shows its motion. Solgae handoffs re-anchor the sampled eye position and adjust yaw around world up.

| Solgae transition | Carry forward | Set on entry |
| --- | --- | --- |
| Walk to cockpit | Tracked head posture and loaded cargo | Seat eye height and monitor bearing |
| Training checkpoint retry | Head posture, cargo, settings and completed prerequisites | Fade to a safe pose for this drill. Clear PID and motion, reset the view and replay the instruction. |
| Loaded Tutorial to departure | Head posture, two kits, selected view | Reset the aircraft at the pad and align yaw north. Await deliberate lift. |
| Witness a delivery and return to flight | Tracked head posture, view selection and mission time through the first receipt | Receiver viewpoint while observing, then the current aircraft anchor and heading on return. Custody changes when the receipt is recorded. |
| Retry or restart | Tracked head posture and settings | A flight retry restores both kits at launch. Restart opens the room menu and clears dispatch and cargo. |

`FlightQuestPresentation` enables the Android XR camera/audio and moves the existing HUD to a head-following world-space Canvas at 2 m. Its overlay shader keeps instruments visible. Physical signs use opaque URP materials on the front face so scenery hides them naturally. Desktop uses a screen-space Canvas. `ConfigurePart2Quest.cs` sets the authored HMD local pose to zero after camera copying and wires the saved scene explicitly.

`MountainHud` positions flight readouts, `PilotFlightInstruments` projects the heading and attitude cues, and `PilotTrainingPanel` wraps longer instructions. Adjust the Quest panels without moving the reference frame for the horizon, nose or warnings. The [Quest layout and inputs](part2-plan.md#acceptance-checks) include both views and the recording overlay.

`TouchControlMotion` reads analog grip travel for the sky-blue highlight and uses the pressed state for engagement. Losing tracking clears the tint. Resting a finger on the grip alone does not trigger it.

Walking turns on Quest rotate the origin about the current eye position. Smooth scales angular speed by stick magnitude and frame time. Snap requires a release before the next step. Neither path changes aircraft control.

For low hands at a receipt, `PilotControlHints` lazily creates a small depth mask at the **visible terrain** height. The invisible landing box sits 25 mm above the soil and the fading guide another 18 mm above that. Neither defines hand occlusion. The two yards are level. Revisit the mask if moving them onto uneven ground. The pass marks exposed soil, draws the nearest occluded Touch surfaces once at 40% alpha, then restores floor depth and clears its two low stencil bits. Keep these bits available in the forward renderer. Opaque scenery and the normally visible parts of each hand retain their depth. Crash clearance remains a separate camera rule.

Solgae ground alignment samples the eye in tracking space and applies the authored eye height through the origin, independent of the package camera offset. The opening and briefing wait for a valid position and rotation after startup, tracking loss or a reference-space reset, then allow normal head movement.

Solgae handles A/R on release. After a training crash, a tap restores the current checkpoint. Otherwise a tap exits the unladen lesson, restarts the current challenge stage, restarts the loaded lesson, retries the sortie at launch or replays dispatch from the result screen. The optional checkpoint prompt uses Enter or left X. A 1.2-second hold returns to the opening screen. All paths keep the session options. The Quest handset keeps the last head-relative grip pose during brief position loss, blends back to the tracked grip, and derives volume from its displayed distance to the ears.

The desktop path uses keyboard and mouse. Android uses ARM64/IL2CPP, Vulkan, OpenXR and Touch. Native XR uses the saved `XROrigin`, tracked-pose components and shared XR assets. The build preloads the XR Management and OpenXR package settings from `ProjectSettings.asset`. The Linux build removes stereoscopic variants from the two affected URP copy shaders for OpenGL Core. [Device verification](status.md#validation)

The observation map uses heading-relative kinematic movement, a fixed Quest chase offset and desktop pitch/orbit. The primitive sample uses world-relative movement. [Controls](development.md#씬과-조작)

The geographic runtime keeps a small heightfield and sixteen coarse backgrounds resident, plus at most nine detail scenes. Eviction/unused-asset cleanup precedes incoming loads; hidden renderers still hold references. Activation/cleanup can hitch. [Geodata design](geodata.md) owns coordinates, baking, memory and expansion limits.

## Editor tooling and build entry points

| Editor file | Responsibility |
| --- | --- |
| `AirBridge.Editor.asmdef` | Editor-only assembly/dependencies |
| `WorkflowDemoSetup.cs` | Guarded primitive generation; primitive Android/Linux builds |
| `GangwonMapSetup.cs` | Guarded map generation/survey migration; observation APK |
| `MountainDispatchSetup.cs`, `MountainLandscape.cs`, `MountainCourseEquipment.cs` | Full exhibition authoring and scoped relief, obstacle and guidance refreshes. The route builder uses the road center and terrain to place the initial guide and aligns the bypass marker to the route tangent. [Authoring menu](geodata.md#solgae-mountain-exhibition-course) |
| `MountainOperatorSetup.cs`, `MountainReceivingYard.cs` | Scoped refreshes for both delivery stops, shelf stock, signage, controller models, village art and weather. [Authoring menu](geodata.md#solgae-mountain-exhibition-course) |
| `FlightBuild.cs` | Open and build the fixed exhibition or the independent Inje flight. `RescuePractice` is opened directly in the Editor. |
| `FlightSitePlacement.cs` | Explicit terrain fitting, grouped site relocation, bounded footprint footings and synchronized pad/launch/arrival placement |
| `RuralFlightSetup.cs` | Authors the Inje flight art and two corridor tiles. The Solgae pasture also uses its fence helper. |
| `MapCameraSetup.cs` | Explicit saved-map view migration and visual prefab |
| `GeographicMeshBuilder.cs` | Terrain, draped ribbons and building meshes |

The project scene list starts with `WorkflowDemo`. [FlightBuild.cs](../../Assets/_AirBridge/Editor/FlightBuild.cs) passes explicit scene lists to Unity. Both exhibition builds (Linux and Android) include only `RescueMission`. `RescuePractice` is a separate Editor entry. Standalone Inje flight and map builds each include their own root plus all sixteen tiles. The Quest APKs share one app identity and replace each other. [Build menus and paths](development.md#자동-테스트와-빌드)

## Data and portable tools

- `tools/geodata/prepare_map.py`, `requirements.txt`, `test_prepare_map.py`: conversion/cache, regeneration dependencies and five conversion checks.
- `tools/geodata/PolishLandscape.cs`: explicit GUID-preserving terrain UV/ribbon update and bounded scenery bake into existing tiles; no runtime generator. Scope/rebake procedure: [geodata](geodata.md#training-landscape-presentation).
- `data/processed/inje-demo/`: shared height/features/provenance inputs outside Assets; ignored `data/raw/` holds optional source cache/receipts.
- `tools/flight/BuildPart2Flight.cs`, `CorrectPatientPose.cs`, `ConfigurePart2Quest.cs`, `AuthorRescueMission.cs`, `AuthorRescueExercise.cs`: guarded initial authoring and explicit saved-scene migrations. Use the saved scenes for routine runs.
- `tools/flight/ProbeDronePhysics.cs`, `VerifyPart2Route.cs`: isolated physics and test-only route pilot; no runtime autopilot dependency.
- `tools/assets/BuildAssetReview.cs`, `glb_to_obj.py`, `ApplyAssetReviewFeedback.cs`: explicit review authoring/conversion/follow-up; [asset review](asset-review.md) owns usage/source details.
- `tools/workflow/` contains the [timing and Linux resource profilers](workflow-profiling.md) and [Quest sync script](development.md#quest-반복-빌드). The script mirrors `Assets`, `Packages` and `ProjectSettings` into an idle Android copy and preserves its own cache.
- `tools/mountain/` contains offline bakes for Solgae relief and chart, signage, controller geometry and pasture cattle. The controller converter imports `read_model` from `tools/rural/render_touch_guide.py`. `bake_dispatch_audio.py` generates the two-voice dialogue from the exhibition order. `tools/rural/build_farm_meshes.py` produces Inje course art. [Solgae art](geodata.md#solgae-mountain-exhibition-course) · [Voice authoring](scenarios/mountain-dispatch.md#구현과-교체)

The Inje converter produces JSON for the Editor to bake into additive tiles. Solgae reuses part of the elevation input in its own single-scene bake. Both run offline. [Data guide](../../data/README.md) · [Notices](../../data/NOTICE.md)

## Tests and local output

[Play Mode tests](../../Assets/_AirBridge/Tests/PlayMode) use a separate assembly. For `RescueMission`, start with `MountainMissionTests`, `SolgaePresentationTests`, `TrainingNavigationTests` and `PreflightTests`. The similarly named `RescueMissionTests` cover `RescuePractice` in Inje. `FlightMissionTests` and `FlightQuestTests` exercise independent flight. `WorkflowDemoInputTests` and `MapStreamingTests` cover the samples. [Filters and commands](development.md#자동-테스트와-빌드) · [Results by build](status.md#validation)

`Artifacts/` contains ignored logs, captures, test output, APKs, provenance and timings. Runtime scenes depend on shared assets and settings. [Shared and local files](development.md#git에-공유하는-것과-각자의-환경)
