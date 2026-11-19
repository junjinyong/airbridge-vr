# Current architecture

This is the implemented structure of the standalone Part 2 PC/Quest flight loop, two retained development demos and an isolated asset-review trial. The complete emergency-delivery simulator is not implemented. Implementation and device evidence are in [status.md](status.md); accepted design choices are in [decisions.md](decisions.md).

## Project definition and boundaries

The repository root is the Unity project. `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `Packages/packages-lock.json`, and shared `ProjectSettings/` define the reproducible environment. Current pins are Unity 6000.3.24f1, URP 17.3.0, Input System 1.20.0, OpenXR 1.16.1, XR Management 4.6.1, XR Core Utils 2.6.0, and Pipeline 1.0.0-pre.1.

Project-owned Unity content lives under `Assets/_AirBridge/`. `Assets/XR/` holds package-generated shared XR configuration. `Core/` currently contains rendering assets; the standalone flight mission is in `Mission/`; cross-part interfaces and events are not yet implemented. The proposal describes the target scope; no separate `docs/project/requirements.md` has been added.

## Runtime files

Paths below are relative to `Assets/_AirBridge/`.

| File or directory | Responsibility |
| --- | --- |
| `AirBridge.Runtime.asmdef` | Runtime assembly referencing Input System and uGUI; no Unity Editor or agent dependency |
| `Drone/QuadcopterPid.cs`, `Drone/ThirdParty/UnityDroneControl/` | Adapted upstream Kontrola3 cascaded PID/rotor-force control, original text and licence declaration/provenance |
| `Mission/FlightMission.cs` | Ready/flying/success/failure, fixed AED scenario list, ground launch, collision/arrival dwell, outcomes and reset |
| `VR/FlightInput.cs`, `VR/FlightCamera.cs` | Shared PC/Touch flight commands; PC gimbal and yaw-stabilized Quest first/chase origin, preserving tracked head pose |
| `VR/FlightQuestPresentation.cs` | Selects desktop versus Android XR camera/audio and HUD presentation; keeps the follower active in both modes |
| `UI/FlightHud.cs` | Part 2 telemetry, destination bearing/range, controls, start/result/retry UI |
| `Environment/Geography/FlightMapColliders.cs` | Opt-in building collision on loaded map tiles, only in Part 2 |
| `Environment/Flight/`, `Scenes/Part2Flight.unity` | Flight-specific visual prefabs/materials, static patient clothing, resident collision mesh and hospital-to-patient scene |
| `Drone/WorkflowDemoDrone.cs` | Bounded kinematic translation, yaw, optional heading-relative movement, and initial position/rotation reset |
| `VR/WorkflowDemoInput.cs` | Keyboard and OpenXR actions feeding the shared movement component; separate workflow and survey control profiles |
| `VR/WorkflowDemoView.cs` | Desktop camera selection in Editor/desktop players; XR view selection in Android players |
| `VR/DroneCameraView.cs` | Map first/chase-view switching, bounded desktop pitch/orbit and look reset, XR Origin offset and visual visibility |
| `Drone/SurveyDrone.prefab` | Replaceable primitive drone visual; contains no movement or flight logic |
| `UI/WorkflowDemoReadout.cs` | Primitive-demo position and elapsed-time readout |
| `UI/MapSurveyStatus.cs` | Map readout, platform-specific controls, attribution, and minimum 20m clearance above sampled terrain |
| `UI/AssetReviewController.cs` | Desktop-only selection, orbit/zoom, primitive comparison, pack-scale comparison and reversible navigation handoff in the separate AssetReview experiment |
| `Environment/AssetPreview/`, `Scenes/AssetReview.unity` | Selected third-party visual candidates, licence notices and URP preview materials; excluded from the default Android build scene list |
| `Environment/Geography/MapHeightfield.cs` | Metric heightfield data and interpolated/clamped height sampling |
| `Environment/Geography/MapTileStreamer.cs` | Sequential additive detail-scene loading, eviction, coarse-background visibility, and unused-asset cleanup |
| `Core/Rendering/` | URP pipeline/renderer assets, global settings, and volume profiles |
| `Environment/Geography/InjeDemo/` | Baked heightfield, coarse/detail terrain, road/water/building meshes, and shared materials |
| `Scenes/WorkflowDemo.unity` | Primitive scene: input moves the blue drone object in a small bounded space |
| `Scenes/GangwonMap.unity` | Map root: input moves an observation rig, with desktop and Quest views and the tile catalog |
| `Scenes/GangwonTiles/` | Sixteen 500m detail scenes loaded by the map root |

Input actions call `SetMoveInput`/`SetYawInput`; the movement component applies bounds and updates its transform. The map profile interprets translation relative to the virtual rig heading. HMD tracking changes the camera pose independently and does not redefine that movement heading. The small workflow profile uses world-relative translation and arrow-key movement instead of arrow-key yaw. Controls are listed in [development.md](development.md).

The map starts in its original first-person view. C/right B toggles to chase view and back; the drone visual is shown only in chase view. Desktop Up/Down adjusts pitch at 60 degrees/second, clamped to ±80 degrees. First person rotates in place; third person orbits its look target at a constant distance, starting 9m behind and 3m above the rig. Each mode remembers its pitch; reset restores both default angles while preserving the selected mode. Quest retains the fixed XR Origin offset without writing the tracked camera pose; keyboard pitch only affects the desktop camera. The same rig still owns movement and streaming focus. There is no camera collision avoidance or smoothing, and native Quest comfort/tracking during switching still requires device validation.

The map rig is an inspection viewpoint, not the proposed control-station drone interface. These two retained development demos do not implement thrust, collisions, payload mass, energy consumption, deliveries, or missions; the separate Part 2 scene implements physical flight and a bounded arrival mission. Terrain clearance is a camera-position clamp rather than a collider or flight model.

## Part 2 physical flight

`Part2Flight` copies the saved map root once, replaces its observation rig/status with a physical aircraft, and retains the shared map assets/streamer. The 20m observation clamp is absent. The aircraft has one Rigidbody/box collider and one controller; the legacy transform mover does not drive it. `FlightMission` consumes fixed scenario/launch/destination fields, starts from the ground, requires real destination-pad contact and stable arrival, and resets the body, controller, timer and result without leaving Play. The item list is a scenario preset, not a loading/inventory system.

`FlightCamera` keeps the PC gimbal active while moving only the Quest origin with aircraft yaw and first/chase offsets; HMD local tracking is independent. `FlightQuestPresentation` selects the Android XR camera/audio and reparents the existing HUD as a world-space Canvas at 2m. `FlightHudOverlay.shader` draws it over scene depth so ground/buildings cannot hide controls. The PC Canvas and original materials are restored for desktop use. `ConfigurePart2Quest.cs` explicitly migrates the saved scene without regenerating sites or changing package pins.

The selected source is `mihasm/unity-drone-control` revision `8f9eb2d057da013aa736a13d5a442d304bad9c90`, `Kontrola3.cs`. Its README declares MIT; the revision has no standalone LICENSE/copyright header. Original text and declaration are preserved without inventing an owner/year. Adaptations replace legacy input and logging/UI, use fixed-step timing/Unity 6 APIs and mass-aware gravity bias, bound integrals/tilt/nonnegative rotor forces, and expose resettable command input. Isolated local-physics validation precedes map integration. It is velocity-assisted, uncalibrated flight, including the upstream simplified lateral-force yaw approximation; it does not simulate detailed rotor/motor or aerodynamic behavior.

Current configurable defaults: 1kg control-test mass, 8m/s horizontal command reference, 3m/s climb command, 45°/s yaw command, 25° target tilt and 12N per-rotor cap. These are prototype parameters, not a real drone/AED mass specification. Dynamic payload and energy effects remain future work. Precision input scales commands to 20%; because the inherited horizontal velocity feedback is quadratic, this is not a promise of 20% of top speed. Zero commands request braking/vertical-speed hold, not position lock.

The roughly 209m training route uses fictional hospital/patient sites on the existing DSM. A resident 129×129 collision mesh covers the bounded map and is separate from streamed visual detail. OSM building colliders are added only to loaded Part 2 tiles; unloading those scenes removes them. Hospital/house/pad colliders are authored in the Part 2 scene. The resident collision mesh is an intentional memory cost, not a released tile asset or a measured Quest budget. A blue cap identifies the destination house; the clothed, static face-up patient is outside the landing pad. Clothing is a bone-region mesh overlay derived from the accepted CC0 character; no animation/medical procedure is implemented.

The PC camera uses aircraft yaw and an independent pitch, stabilizes the view against aircraft tilt, hides the visual in first person and sphere-casts the chase offset against obstacles. The scene has PC overlay HUD, not a native XR/HMD rig. New Touch bindings share the controller, but their end-to-end/device validation and final stationary-monitor versus immersive Quest presentation remain pending. Existing observation XR configuration is preserved.

## Rendering and XR

The desktop XR loader is disabled. Android uses ARM64/IL2CPP, Vulkan, OpenXR, Meta Quest support, and the Oculus Touch interaction profile. The XR Origin and tracked-pose camera use serialized Unity XR components. Selecting the Android view does not itself prove tracking or controller behavior; device results are recorded separately.

The map has a small resident heightfield and sixteen coarse terrain backgrounds. The streamer keeps at most nine detailed scenes in a 3×3 window, shifted inward near map edges. It unloads outgoing scenes, releases unused assets when needed, and then loads incoming scenes. Coarse terrain remains available while detail changes. A nine-scene cap is not a measured memory or frame-time budget.

The saved map Quest origin still carries the historical object-name suffix `(unverified on device)`. It is a legacy label, not the current validation state; use [status.md](status.md) for device evidence. No scene rename is required to run the map.

## Editor tooling and build entry points

| File under `Assets/_AirBridge/Editor/` | Responsibility |
| --- | --- |
| `AirBridge.Editor.asmdef` | Editor-only assembly with rendering/XR setup dependencies |
| `WorkflowDemoSetup.cs` | One-time primitive scene/configuration generation, and primitive-scene Android/Linux builds |
| `GangwonMapSetup.cs` | One-time map generation, survey-control migration utility, and map-only Android build |
| `FlightBuild.cs` | Open Part 2 and build its root plus all map tiles; native XR camera and world-space HUD on Android; desktop remains available |
| `MapCameraSetup.cs` | Explicit camera-toggle migration for an existing map; creates/reuses the visual prefab and preserves subsequent edits |
| `GeographicMeshBuilder.cs` | Terrain, draped ribbons, and triangulated building meshes used by map generation |

Generators run only when explicitly invoked and refuse to overwrite an existing root scene. Existing scenes/assets and their GUIDs are the normal starting point. `Apply Survey Controls` is an explicit migration utility; the saved map already has the survey profile, so routine startup does not require it.

There are 20 scene files: primitive/map/Part2Flight roots, sixteen detail tiles and AssetReview. The Editor build list contains the original roots/tiles plus Part2Flight; AssetReview stays excluded. `WorkflowDemoSetup.BuildAndroid`/`BuildLinux` include only the primitive scene. `GangwonMapSetup.BuildAndroid` includes the observation root plus all tiles; `FlightBuild.BuildAndroid` includes Part2Flight plus all tiles. The new Android entry is unexecuted and the flight scene still has PC presentation. Existing Android application identity is shared, so installing a newly built demo can replace the previous demo.

## Data and portable tools

- `tools/geodata/prepare_map.py`: bounded source download/cache verification, coordinate conversion, clipping, DEM sampling, and processed JSON/provenance output.
- `tools/geodata/test_prepare_map.py`: five Python tests for the conversion assumptions.
- `tools/geodata/requirements.txt`: pinned NumPy/Pillow dependencies, needed for regeneration rather than ordinary Unity play.
- `data/processed/inje-demo/{heightmap,features,provenance}.json`: small shared import inputs and provenance; these remain outside `Assets/`.
- `data/raw/`: ignored original source cache and checksum receipts; not needed to run baked scenes.
- `tools/workflow/profile_feedback.py`: local session-timing analysis, activity/retry markers and foreground-command timing, independent of Unity runtime.
- `tools/flight/BuildPart2Flight.cs`: guarded one-time authoring through live Pipeline; `CorrectPatientPose.cs`: explicit initial orientation migration. `ProbeDronePhysics.cs` and `VerifyPart2Route.cs`: isolated physical behavior and test-only external route pilot; no runtime autopilot dependency.

The offline pipeline is source data -> processed JSON -> Editor baking -> shared Unity assets -> runtime additive scenes. Runtime performs no GIS parsing or network requests. See [geodata.md](geodata.md), [data/README.md](../../data/README.md), and [data/NOTICE.md](../../data/NOTICE.md) before changing geographic data.

## Tests and local output

`Tests/PlayMode/AirBridge.PlayModeTests.asmdef` separates test dependencies from runtime. `WorkflowDemoInputTests.cs` verifies the actual primitive scene's keyboard movement/reset and desktop-camera selection. `MapStreamingTests.cs` covers height sampling, real scene-window replacement and the nine-tile cap, keyboard translation/yaw/reset, C view switching/hold behavior/pose preservation, desktop pitch/orbit/limits/look reset, and synthetic Oculus Touch movement/yaw/deadzone/height/B view/A reset. Three `FlightMissionTests.cs` tests add real keyboard/precision/view/reset, overflight versus physical pad contact, hard landing and retry. The ten Unity tests include one synchronous heightfield test. The scene-count assertion excludes the GUI Test Runner's own scene. Synthetic devices do not create a native OpenXR session.

The official Pipeline package enables development commands from the externally installed Unity CLI. Scenes run without those tools. `Artifacts/` contains ignored logs, captures, test XML, APKs, provenance, and timing records; `Library/`, `Temp/`, `Logs/`, and `UserSettings/` are local generated state. Fresh clones do not inherit them or any developer's authentication, SDK installation, or device approvals.

## Next implementation boundary

The first [Part 2 flight milestone](part2-plan.md) is implemented and automatically checked on PC; human flight-feel review is next. Subsequent work adds load/energy behavior, validates the accepted immersive Quest presentation and integrates Part 1 loading and Part 3 handover/guidance. Fixed scenario fields preserve these responsibilities without introducing a cross-part framework. Medical content still requires reviewed references.

The bounded asset-review experiment is described in [asset-review.md](asset-review.md). Its one-time builder is `tools/assets/BuildAssetReview.cs` (outside Assets, executed through Pipeline); `tools/assets/glb_to_obj.py` converts the uncompressed drone GLB offline. These tools do not alter the normal map, runtime input/controller code, package pins or Android build composition.

`tools/assets/ApplyAssetReviewFeedback.cs` explicitly updates only the saved review scene with a flat road-connection sample and a static arms-lowered pose; it performs native-scale seam checks and preserves the normal map scene and runtime controllers.
