# Current architecture

Implemented ownership for the integrated rescue prototype, standalone flight and development samples. Use [status](status.md) for evidence, [decisions](decisions.md) for rationale and [development](development.md) for commands/controls.

## Project definition and boundaries

The repository root is the Unity project. [ProjectVersion](../../ProjectSettings/ProjectVersion.txt), [manifest](../../Packages/manifest.json), [lockfile](../../Packages/packages-lock.json) and shared settings govern the environment; do not fit them to one developer's installation.

Owned content is under `Assets/_AirBridge/`. `Assets/XR/` is package-generated shared configuration. `RescueMission` is a self-contained, authored mountain course using the shared pilot, input and physics components. `RescuePractice` loads `Part2Flight` additively and opens the exercise selector. Opening `Part2Flight` directly starts the independent flight at its default farmhouse destination. The [Part 2 plan](part2-plan.md) owns the stage boundaries and the [scenario guide](scenarios/README.md) covers content changes.

For mission control changes, edit the runtime bindings in `VR/FlightInput.cs` and `VR/GroundRescuePlayer.cs`. The Project Settings entry for project-wide actions still points to Unity’s template `InputSystem_Actions.inputactions`, which is absent from the repository. Both components create their own actions at runtime.

## Runtime files

Paths are relative to `Assets/_AirBridge/`.

| File/directory | Responsibility |
| --- | --- |
| `AirBridge.Runtime.asmdef` | Input System, uGUI and XR Core Utils runtime assembly. |
| `Drone/QuadcopterPid.cs` | Fixed-step physical aircraft control and resettable commands |
| `Drone/ThirdParty/UnityDroneControl/` | Original source and licence/provenance notice |
| `Mission/FlightMission.cs` | Ready/flying/success/failure, scenario data, arrival and retry |
| `Mission/RescueScenario.cs`, `Mission/RescueMissionEntry.cs` | `RescueScenario` owns order playback, custody, stage transitions and retry. `RescueMissionEntry` loads `Part2Flight` for the `RescuePractice` entry. |
| `Mission/RescueCatalog.cs`, `Mission/Resources/RescueScenarios/` | Independent dispatch, route and handover data, presets and offline audio |
| `Mission/MountainCourse.cs`, `PowerLineHazard.cs`, `MountainGuidancePath.cs`, `MountainResident.cs` | Weather and obstacles, route cutoff on village entry, shared sampled curve, and the resident’s approach, pickup at the aircraft and return to the door. |
| `Environment/Mountain/`, `Scenes/RescueMission.unity` | Fixed order in `Order.json`, baked terrain and contour chart, controller and scenery assets, and the authored exhibition scene. |
| `VR/TrackedRescueControllers.cs` | Grip-pose models and independent right-hand aim-space selection in the exhibition. |
| `UI/MountainHud.cs`, `MountainChart.cs` | Phase card, flight instruments, controller reference and terrain-derived chart. |
| `VR/FlightInput.cs` | Keyboard/Touch commands to the same controller/mission |
| `VR/FlightCamera.cs` | PC gimbal and yaw-stabilized Quest first/chase origin |
| `VR/FlightQuestPresentation.cs` | Platform camera/audio and HUD selection; follower remains active |
| `VR/GroundRescuePlayer.cs` | PC and Quest first-person movement, camera handoff and nearby raycast interactions |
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

The authored scene contains the operations interior, terrain/collision mesh, launch and receiving surfaces, eight neighbouring houses and the open-front red-roof home. It shares the physics, camera and input component types with practice. Its heightfield, route, hazards, resident and doorway are local to the scene. The entire course is resident during flight.

The operator loads one sealed kit and arms the aircraft at the console. Center voice segments and captions use the order data. Village entry latches visual search for the entire sortie; only low-speed contact at the correct yard starts the resident sequence. Reset restores the bird formation, weather, navigation and resident state. A procedural pose drives the character’s skinned clothing, arm and gait. Handover transfers the visible payload to the actual hand. The compact controller reference stays on the HUD while the separate grip-pose models follow tracked hands. The right aim pose controls the ground ray independently of the head.

## Part 2 physical flight

`Part2Flight` uses the Inje map assets and streaming, one Rigidbody/box collider and one `QuadcopterPid`. The Innerscene visual is separate from control. Standalone flight has a fixed AED cargo label. `RescuePractice` sets the selected cargo and chooses one of three Inje landing colliders. Solgae binds its own kit and receiving yard.

The controller adapts upstream `Kontrola3.cs` revision `8f9eb2d057da013aa736a13d5a442d304bad9c90`; original text and the upstream MIT declaration/attribution limitation are in the [source notice](../../Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md). Adaptations replace legacy input/logging, use fixed steps and Unity 6 velocity APIs, add mass-aware gravity bias, bound integrals/tilt/nonnegative rotor forces and reset state. It retains simplified velocity/attitude/yaw loops, rotor mixing and lateral-force yaw approximation. It is velocity-assisted and uncalibrated, without detailed motor/aerodynamic simulation.

Current defaults: 1kg test mass, 8m/s horizontal reference, 3m/s climb, 45°/s yaw, 25° target tilt and 12N per-rotor cap. Precision scales commands to 20%; quadratic horizontal velocity feedback means this is not a promise of 20% top speed. Zero commands request braking/vertical-speed hold, not position lock. Payload/energy effects are absent.

`FlightMission` starts on the hospital pad, enables physical flight on Start, and resets body/controller/pose/timer/contact/result without leaving Play. Success requires contact within **3.5 m**, speed ≤0.8 m/s and tilt ≤15° for 1.5 s. The saved mission allows 420 seconds from start. Intermediate soft landings keep the timer running. After stable delivery the standalone entry allows more practice, and the selectable practice transfers camera and input to the ground operator. Ground impact above 5 m/s fails. RotorAudio uses commanded thrust and climb. FlightCamera preserves the aircraft shadow in first person. An upward ground contact inside the landing mat counts as support for impact classification. Success requires actual pad contact.

Site assets follow the [grounding rule](geodata.md#flight-site-grounding): grouped hospital/destination authoring, shallow footprint footings only where needed and slope-following landing mats; no default site-wide raised box. This is baked Editor content, not a new runtime dependency.

AGL raycasts to the nearest collidable surface with DSM fallback; the 150 m training ceiling uses that estimate. The fictional routes share resident 129×129 DSM collision and streamed OSM building colliders. Each 3.5 m landing ring matches the success radius and has its own handover anchors outside the ring. The farmhouse remains the 824 m default course.

## Rendering and XR

PC uses aircraft yaw and independent pitch; first-person default is 0°, chase 18°. It hides the drone in first person and sphere-casts an 8m chase offset. Quest moves the origin by aircraft yaw and first/chase offsets (chase: 8m back, 3m above a target 0.4m above the aircraft), shortening for obstacles. Neither aircraft roll/pitch nor desktop look overwrites HMD local tracking.

`FlightQuestPresentation` enables the Android XR camera/audio and moves the existing HUD to a head-following world-space Canvas at 2m. Its overlay shader prevents ground/buildings hiding controls; desktop restores original materials/overlay. `ConfigurePart2Quest.cs` sets the authored HMD local pose to zero after camera copying and wires the saved scene explicitly.

Desktop XR is disabled; Android uses ARM64/IL2CPP, Vulkan, OpenXR, Meta Quest support and Touch. Native XR uses serialized `XROrigin`/tracked-pose components without runtime agent tools or XRI. Platform selection is not proof of native tracking/comfort; status owns the actual checks.

The observation map uses heading-relative kinematic movement, a fixed Quest chase offset and desktop pitch/orbit. The primitive sample uses world-relative movement. [Controls](development.md#씬과-조작)

The geographic runtime keeps a small heightfield and sixteen coarse backgrounds resident, plus at most nine detail scenes. Eviction/unused-asset cleanup precedes incoming loads; hidden renderers still hold references. Activation/cleanup can hitch. [Geodata design](geodata.md) owns coordinates, baking, memory and expansion limits.

## Editor tooling and build entry points

| Editor file | Responsibility |
| --- | --- |
| `AirBridge.Editor.asmdef` | Editor-only assembly/dependencies |
| `WorkflowDemoSetup.cs` | Guarded primitive generation; primitive Android/Linux builds |
| `GangwonMapSetup.cs` | Guarded map generation/survey migration; observation APK |
| `MountainDispatchSetup.cs`, `MountainLandscape.cs`, `MountainCourseEquipment.cs` | Explicit exhibition scene authoring and packing of fixed scenery. Normal play opens the saved scene. |
| `FlightBuild.cs` | Open and build the fixed exhibition or the independent Inje flight. `RescuePractice` is opened directly in the Editor. |
| `FlightSitePlacement.cs` | Explicit terrain fitting, grouped site relocation, bounded footprint footings and synchronized pad/launch/arrival placement |
| `tools/flight/AuthorRescueExercise.cs` | Explicit bake of the saved dispatch, carried-item and alternate-arrival sets |
| `MapCameraSetup.cs` | Explicit saved-map view migration and visual prefab |
| `GeographicMeshBuilder.cs` | Terrain, draped ribbons and building meshes |

Saved scenes/GUIDs are authoritative. The exhibition APK contains `RescueMission` alone. Its dedicated relief and village need no additive OSM tiles. `RescuePractice` is an independent Editor entry. The standalone flight and map builds each include their own root plus all tiles. The primitive build includes `WorkflowDemo`. The Quest APKs share one app identity and replace each other. Menus and paths are in [development](development.md#자동-테스트와-빌드).

## Data and portable tools

- `tools/geodata/prepare_map.py`, `requirements.txt`, `test_prepare_map.py`: conversion/cache, regeneration dependencies and five conversion checks.
- `tools/geodata/PolishLandscape.cs`: explicit GUID-preserving terrain UV/ribbon update and bounded scenery bake into existing tiles; no runtime generator. Scope/rebake procedure: [geodata](geodata.md#training-landscape-presentation).
- `data/processed/inje-demo/`: shared height/features/provenance inputs outside Assets; ignored `data/raw/` holds optional source cache/receipts.
- `tools/flight/BuildPart2Flight.cs`, `CorrectPatientPose.cs`, `ConfigurePart2Quest.cs`, `AuthorRescueMission.cs`: guarded initial authoring and explicit saved-scene migrations. Use the saved scenes for routine runs.
- `tools/flight/ProbeDronePhysics.cs`, `VerifyPart2Route.cs`: isolated physics and test-only route pilot; no runtime autopilot dependency.
- `tools/assets/BuildAssetReview.cs`, `glb_to_obj.py`, `ApplyAssetReviewFeedback.cs`: explicit review authoring/conversion/follow-up; [asset review](asset-review.md) owns usage/source details.
- `tools/workflow/profile_feedback.py`: local timing/session summaries, independent of runtime.
- `tools/mountain/bake_landscape.py` and `bake_controllers.py` generate the Solgae relief, chart, textures and Touch assets. The controller converter imports `read_model` from `tools/rural/render_touch_guide.py`. `tools/rural/build_farm_meshes.py` produces art for the Inje course. [Authoring inputs and procedure](geodata.md#solgae-mountain-exhibition-course)

The Inje converter produces JSON for the Editor to bake into additive tiles. Solgae reuses part of the elevation input in its own single-scene bake. Both run offline. [Data guide](../../data/README.md) · [Notices](../../data/NOTICE.md)

## Tests and local output

`Tests/PlayMode/AirBridge.PlayModeTests.asmdef` separates tests from runtime. `MountainMissionTests.cs` exercises the mountain departure, weather, navigation cutoff, obstacle/landing failures, resident receipt and off-axis Touch selection. `RescueMissionTests.cs` exercises selectable practice using simulated desktop movement/aim/click and supplies automated commands to the physical aircraft to exercise the complete mission. `WorkflowDemoInputTests.cs` and `MapStreamingTests.cs` check development samples. `FlightMissionTests.cs` and `FlightQuestTests.cs` check independent flight controls, landing/failure/retry and XR presentation with synthetic input. Execution results belong in status.

`Artifacts/` contains ignored logs, captures, test output, APKs/provenance and timings. Library/Temp/Logs/UserSettings, SDK/tool installations, authentication and USB approval are local; another clone does not inherit them. Runtime scenes depend on shared assets/settings, not these tools or diagnostics.
