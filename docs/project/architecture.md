# Current architecture

Implemented ownership for the standalone Part 2 flight loop and retained development samples. Use [status](status.md) for evidence, [decisions](decisions.md) for rationale and [development](development.md) for commands/controls. The full simulator is not implemented.

## Project definition and boundaries

The repository root is the Unity project. [ProjectVersion](../../ProjectSettings/ProjectVersion.txt), [manifest](../../Packages/manifest.json), [lockfile](../../Packages/packages-lock.json) and shared settings govern the environment; do not fit them to one developer's installation.

Owned content is under `Assets/_AirBridge/`; `Assets/XR/` is package-generated shared configuration. Parts 1/2/3 are training/integration boundaries, not three completed modules or projects: report/loading through control-station handoff; flight through safe arrival; then receipt/handover and reviewed guidance. Standalone Part 2 substitutes preset data/start and result/retry for the outer parts. The [plan](part2-plan.md) owns their detailed boundary. Cross-part interfaces/events are not implemented.

## Runtime files

Paths are relative to `Assets/_AirBridge/`.

| File/directory | Responsibility |
| --- | --- |
| `AirBridge.Runtime.asmdef` | Input System/uGUI runtime assembly; no Editor or agent dependency |
| `Drone/QuadcopterPid.cs` | Fixed-step physical aircraft control and resettable commands |
| `Drone/ThirdParty/UnityDroneControl/` | Original source and licence/provenance notice |
| `Mission/FlightMission.cs` | Ready/flying/success/failure, scenario data, arrival and retry |
| `VR/FlightInput.cs` | Keyboard/Touch commands to the same controller/mission |
| `VR/FlightCamera.cs` | PC gimbal and yaw-stabilized Quest first/chase origin |
| `VR/FlightQuestPresentation.cs` | Platform camera/audio and HUD selection; follower remains active |
| `UI/FlightHud.cs`, `UI/FlightHudOverlay.shader` | Telemetry/navigation/start/result; depth-independent stereo-capable Quest HUD |
| `Environment/Flight/`, `Scenes/Part2Flight.unity` | Flight prefabs/materials, static patient clothing, collision mesh and fictional sites |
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

## Part 2 physical flight

`Part2Flight` reuses map assets/streaming but replaces the observation rig with one Rigidbody/box collider and one `QuadcopterPid`. Neither the legacy transform mover nor the observation 20m clamp drives it. The accepted Innerscene visual is separate from control logic. Fixed AED items are scenario data, not inventory/loading.

The controller adapts upstream `Kontrola3.cs` revision `8f9eb2d057da013aa736a13d5a442d304bad9c90`; original text and the upstream MIT declaration/attribution limitation are in the [source notice](../../Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md). Adaptations replace legacy input/logging, use fixed steps and Unity 6 velocity APIs, add mass-aware gravity bias, bound integrals/tilt/nonnegative rotor forces and reset state. It retains simplified velocity/attitude/yaw loops, rotor mixing and lateral-force yaw approximation. It is velocity-assisted and uncalibrated, without detailed motor/aerodynamic simulation.

Current defaults: 1kg test mass, 8m/s horizontal reference, 3m/s climb, 45°/s yaw, 25° target tilt and 12N per-rotor cap. Precision scales commands to 20%; quadratic horizontal velocity feedback means this is not a promise of 20% top speed. Zero commands request braking/vertical-speed hold, not position lock. Payload/energy effects are absent.

`FlightMission` starts on the hospital pad, enables physical flight on Start, and resets body/controller/pose/timer/contact/result without leaving Play. Success requires destination-pad contact, radius, speed, tilt and dwell; overflight is insufficient. The saved scene sets radius **3.5m** (source default 4m), speed ≤0.8m/s, tilt ≤15° and 1.5s dwell. The saved mission allows 180 simulated seconds from takeoff. Intermediate soft landings keep the timer running. Stable delivery freezes the score and stops the motors until the next climb command. Ground impact above 5m/s fails. RotorAudio uses actual commanded thrust and climb to modulate a looping motor sample. FlightCamera changes the first-person aircraft to ShadowsOnly, preserving the cast shadow. An upward ground contact inside the landing mat volume is also treated as landing support for impact classification, avoiding terrain/pad callback-order dependence. Success still requires actual destination-pad contact. Bounds, excessive height, below-terrain and other collision failures are explicit; source and serialized values govern changes.

Site assets follow the [grounding rule](geodata.md#flight-site-grounding): grouped hospital/destination authoring, shallow footprint footings only where needed and slope-following landing mats; no default site-wide raised box. This is baked Editor content, not a new runtime dependency.

AGL raycasts to the nearest collidable surface with DSM fallback; the 150m training ceiling uses that estimate. It is not a calibrated sensor/geodetic altitude. The ~209m fictional route has authored hospital/house/pad colliders, a resident 129×129 DSM collision mesh and opt-in OSM building colliders removed with streamed tiles. Visual unloading does not release the resident collision mesh. The destination uses a neutral label and translucent landing ring matching the 3.5m success radius; the static clothed face-up patient stays outside the safe pad. Clothing is a derived mesh overlay, not a new animation/medical system.

## Rendering and XR

PC uses aircraft yaw and independent pitch; first-person default is 0°, chase 18°. It hides the drone in first person and sphere-casts an 8m chase offset. Quest moves the origin by aircraft yaw and first/chase offsets (chase: 8m back, 3m above a target 0.4m above the aircraft), shortening for obstacles. Neither aircraft roll/pitch nor desktop look overwrites HMD local tracking.

`FlightQuestPresentation` enables the Android XR camera/audio and moves the existing HUD to a head-following world-space Canvas at 2m. Its overlay shader prevents ground/buildings hiding controls; desktop restores original materials/overlay. `ConfigurePart2Quest.cs` sets the authored HMD local pose to zero after camera copying and wires the saved scene explicitly.

Desktop XR is disabled; Android uses ARM64/IL2CPP, Vulkan, OpenXR, Meta Quest support and Touch. Native XR uses serialized `XROrigin`/tracked-pose components without runtime agent tools or XRI. Platform selection is not proof of native tracking/comfort; status owns the actual checks.

The observation map retains kinematic heading-relative movement, fixed Quest chase offset and desktop pitch/orbit; its primitive sample uses world-relative movement. Neither has Part 2 physics/camera collision. The historical Quest object-name suffix `(unverified on device)` is a label, not current evidence. Controls belong in [development](development.md).

The geographic runtime keeps a small heightfield and sixteen coarse backgrounds resident, plus at most nine detail scenes. Eviction/unused-asset cleanup precedes incoming loads; hidden renderers still hold references. Activation/cleanup can hitch. [Geodata design](geodata.md) owns coordinates, baking, memory and expansion limits.

## Editor tooling and build entry points

| Editor file | Responsibility |
| --- | --- |
| `AirBridge.Editor.asmdef` | Editor-only assembly/dependencies |
| `WorkflowDemoSetup.cs` | Guarded primitive generation; primitive Android/Linux builds |
| `GangwonMapSetup.cs` | Guarded map generation/survey migration; observation APK |
| `FlightBuild.cs` | Open Part 2; build its root plus all detail tiles |
| `FlightSitePlacement.cs` | Explicit terrain fitting, grouped site relocation, bounded footprint footings and synchronized pad/launch/arrival placement |
| `MapCameraSetup.cs` | Explicit saved-map view migration and visual prefab |
| `GeographicMeshBuilder.cs` | Terrain, draped ribbons and building meshes |

Saved scenes/GUIDs are authoritative. Generators run only explicitly and refuse to overwrite roots; existing scenes need no bootstrap/import hook. The 20 scene files are four roots (primitive/map/flight/review) and sixteen tiles. Part 2 and observation builds include their own root plus all tiles; primitive builds include only WorkflowDemo; AssetReview is excluded. All three Android entry points share one app identity and replace each other. Menus/output paths are in [development](development.md#자동-테스트와-빌드).

## Data and portable tools

- `tools/geodata/prepare_map.py`, `requirements.txt`, `test_prepare_map.py`: conversion/cache, regeneration dependencies and five conversion checks.
- `tools/geodata/PolishLandscape.cs`: explicit GUID-preserving terrain UV/ribbon update and bounded scenery bake into existing tiles; no runtime generator. Scope/rebake procedure: [geodata](geodata.md#training-landscape-presentation).
- `data/processed/inje-demo/`: shared height/features/provenance inputs outside Assets; ignored `data/raw/` holds optional source cache/receipts.
- `tools/flight/BuildPart2Flight.cs`, `CorrectPatientPose.cs`, `ConfigurePart2Quest.cs`: guarded initial authoring and explicit saved-scene migrations. No ordinary-startup requirement.
- `tools/flight/ProbeDronePhysics.cs`, `VerifyPart2Route.cs`: isolated physics and test-only route pilot; no runtime autopilot dependency.
- `tools/assets/BuildAssetReview.cs`, `glb_to_obj.py`, `ApplyAssetReviewFeedback.cs`: explicit review authoring/conversion/follow-up; [asset review](asset-review.md) owns usage/source details.
- `tools/workflow/profile_feedback.py`: local timing/session summaries, independent of runtime.

Geodata flows source → processed JSON → Editor baking → shared assets → additive scenes, with no runtime GIS/network dependency. Read the [data guide](../../data/README.md) and [notices](../../data/NOTICE.md) before changing sources or redistribution.

## Tests and local output

`Tests/PlayMode/AirBridge.PlayModeTests.asmdef` separates tests from runtime. `WorkflowDemoInputTests.cs` checks the primitive sample; `MapStreamingTests.cs` checks height/window/keyboard/view and synthetic Touch behavior; four `FlightMissionTests.cs` checks cover takeoff/precision/views/reset, contact versus overflight hard landing/retry and intermediate landing/relaunch/expiry; two `FlightQuestTests.cs` checks cover Touch controls, authored/tracked pose, horizon and presentation restoration. The thirteen tests include one synchronous heightfield check. Synthetic devices do not initialize native XR. Execution results belong in status rather than this file map.

`Artifacts/` contains ignored logs, captures, test output, APKs/provenance and timings. Library/Temp/Logs/UserSettings, SDK/tool installations, authentication and USB approval are local; another clone does not inherit them. Runtime scenes depend on shared assets/settings, not these tools or diagnostics.
