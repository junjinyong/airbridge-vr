# Current architecture

This is the implemented structure of two development demos, not a completed emergency-delivery simulator. Implementation and device evidence are in [status.md](status.md); accepted design choices are in [decisions.md](decisions.md).

## Project definition and boundaries

The repository root is the Unity project. `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `Packages/packages-lock.json`, and shared `ProjectSettings/` define the reproducible environment. Current pins are Unity 6000.3.24f1, URP 17.3.0, Input System 1.20.0, OpenXR 1.16.1, XR Management 4.6.1, XR Core Utils 2.6.0, and Pipeline 1.0.0-pre.1.

Project-owned Unity content lives under `Assets/_AirBridge/`. `Assets/XR/` holds package-generated shared XR configuration. `Core/` currently contains rendering assets; shared mission interfaces and events are not yet implemented. `Mission/` is a planned boundary and does not exist yet. The proposal describes the target scope; no separate `docs/project/requirements.md` has been added.

## Runtime files

Paths below are relative to `Assets/_AirBridge/`.

| File or directory | Responsibility |
| --- | --- |
| `AirBridge.Runtime.asmdef` | Runtime assembly referencing Input System and uGUI; no Unity Editor or agent dependency |
| `Drone/WorkflowDemoDrone.cs` | Bounded kinematic translation, yaw, optional heading-relative movement, and initial position/rotation reset |
| `VR/WorkflowDemoInput.cs` | Keyboard and OpenXR actions feeding the shared movement component; separate workflow and survey control profiles |
| `VR/WorkflowDemoView.cs` | Desktop camera selection in Editor/desktop players; XR view selection in Android players |
| `VR/DroneCameraView.cs` | Map first/chase-view switching, bounded desktop pitch/orbit and look reset, XR Origin offset and visual visibility |
| `Drone/SurveyDrone.prefab` | Replaceable primitive drone visual; contains no movement or flight logic |
| `UI/WorkflowDemoReadout.cs` | Primitive-demo position and elapsed-time readout |
| `UI/MapSurveyStatus.cs` | Map readout, platform-specific controls, attribution, and minimum 20m clearance above sampled terrain |
| `Environment/Geography/MapHeightfield.cs` | Metric heightfield data and interpolated/clamped height sampling |
| `Environment/Geography/MapTileStreamer.cs` | Sequential additive detail-scene loading, eviction, coarse-background visibility, and unused-asset cleanup |
| `Core/Rendering/` | URP pipeline/renderer assets, global settings, and volume profiles |
| `Environment/Geography/InjeDemo/` | Baked heightfield, coarse/detail terrain, road/water/building meshes, and shared materials |
| `Scenes/WorkflowDemo.unity` | Primitive scene: input moves the blue drone object in a small bounded space |
| `Scenes/GangwonMap.unity` | Map root: input moves an observation rig, with desktop and Quest views and the tile catalog |
| `Scenes/GangwonTiles/` | Sixteen 500m detail scenes loaded by the map root |

Input actions call `SetMoveInput`/`SetYawInput`; the movement component applies bounds and updates its transform. The map profile interprets translation relative to the virtual rig heading. HMD tracking changes the camera pose independently and does not redefine that movement heading. The small workflow profile uses world-relative translation and arrow-key movement instead of arrow-key yaw. Controls are listed in [development.md](development.md).

The map starts in its original first-person view. C/right B toggles to chase view and back; the drone visual is shown only in chase view. Desktop Up/Down adjusts pitch at 60 degrees/second, clamped to ±80 degrees. First person rotates in place; third person orbits its look target at a constant distance, starting 9m behind and 3m above the rig. Each mode remembers its pitch; reset restores both default angles while preserving the selected mode. Quest retains the fixed XR Origin offset without writing the tracked camera pose; keyboard pitch only affects the desktop camera. The same rig still owns movement and streaming focus. There is no camera collision avoidance or smoothing, and native Quest comfort/tracking during switching still requires device validation.

The map rig is an inspection viewpoint, not the proposed control-station drone interface. Neither demo implements thrust, collisions, payload mass, energy consumption, deliveries, or missions. Terrain clearance is a camera-position clamp rather than a collider or flight model.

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
| `MapCameraSetup.cs` | Explicit camera-toggle migration for an existing map; creates/reuses the visual prefab and preserves subsequent edits |
| `GeographicMeshBuilder.cs` | Terrain, draped ribbons, and triangulated building meshes used by map generation |

Generators run only when explicitly invoked and refuse to overwrite an existing root scene. Existing scenes/assets and their GUIDs are the normal starting point. `Apply Survey Controls` is an explicit migration utility; the saved map already has the survey profile, so routine startup does not require it.

There are 18 shared scenes: the two roots and sixteen tiles. The Editor build list includes all of them for scene loading/tests. `WorkflowDemoSetup.BuildAndroid`/`BuildLinux` explicitly include only the primitive scene. `GangwonMapSetup.BuildAndroid` explicitly includes the map root plus all sixteen tiles. Use these entry points rather than assuming a generic Build/Run produces the intended demo. Both Android demos use `edu.snu.airbridge.workflowdemo`; installing one replaces the other.

## Data and portable tools

- `tools/geodata/prepare_map.py`: bounded source download/cache verification, coordinate conversion, clipping, DEM sampling, and processed JSON/provenance output.
- `tools/geodata/test_prepare_map.py`: five Python tests for the conversion assumptions.
- `tools/geodata/requirements.txt`: pinned NumPy/Pillow dependencies, needed for regeneration rather than ordinary Unity play.
- `data/processed/inje-demo/{heightmap,features,provenance}.json`: small shared import inputs and provenance; these remain outside `Assets/`.
- `data/raw/`: ignored original source cache and checksum receipts; not needed to run baked scenes.
- `tools/workflow/profile_feedback.py`: local session-timing analysis and foreground-command timing, independent of Unity runtime.

The offline pipeline is source data -> processed JSON -> Editor baking -> shared Unity assets -> runtime additive scenes. Runtime performs no GIS parsing or network requests. See [geodata.md](geodata.md), [data/README.md](../../data/README.md), and [data/NOTICE.md](../../data/NOTICE.md) before changing geographic data.

## Tests and local output

`Tests/PlayMode/AirBridge.PlayModeTests.asmdef` separates test dependencies from runtime. `WorkflowDemoInputTests.cs` verifies the actual primitive scene's keyboard movement/reset and desktop-camera selection. `MapStreamingTests.cs` covers height sampling, real scene-window replacement and the nine-tile cap, keyboard translation/yaw/reset, C view switching/hold behavior/pose preservation, and synthetic Oculus Touch movement/yaw/deadzone/height/B view/A reset. The six Unity tests include one synchronous heightfield test. The scene-count assertion excludes the GUI Test Runner's own scene. Synthetic devices do not create a native OpenXR session.

The official Pipeline package enables development commands from the externally installed Unity CLI. Scenes run without those tools. `Artifacts/` contains ignored logs, captures, test XML, APKs, provenance, and timing records; `Library/`, `Temp/`, `Logs/`, and `UserSettings/` are local generated state. Fresh clones do not inherit them or any developer's authentication, SDK installation, or device approvals.

## Next implementation boundary

Build a minimal mission flow with configurable scenario/supply data and explicit drone mass/battery assumptions before increasing geographic scope. Share mission/state logic across PC and VR input paths. Medical content requires reviewed references. Mission interfaces, control-station interactions, delivery/handover, and medical guidance are future work, not existing components to depend on.
