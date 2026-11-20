# Current implementation and validation status

Reviewed: 2026-11-20 KST. This is the current capability/evidence snapshot. Git supplies live branch/commit facts; the [Part 2 plan](part2-plan.md) defines scope and [architecture](architecture.md) defines ownership. A build, automated test, user smoke test and performance measurement are separate evidence.

## Current milestone

The standalone **Part 2 PC/Quest flight loop is integrated and ready for small refinements**. It covers hospital ground takeoff, first/chase views, HUD/navigation, physical safe arrival beside a patient, result and retry. The user gave positive PC feedback and confirmed that the Quest demo appeared to work; no exhaustive physical control/comfort/performance matrix was supplied.

Part 1 (report, supply selection/loading and control-station handoff) and Part 3 (receipt/handover and reviewed first-aid guidance) remain unimplemented. Fixed AED data/start replace Part 1; result/retry replaces Part 3. Inventory, dynamic payload/mass, battery/energy and patient-state/medical procedures are future work. See [part boundaries](part2-plan.md#training-goal-and-part-boundaries).

Aircraft parameters, training sites and the added vegetation/fields/homes are prototype choices, not real-aircraft, surveyed land-use or clinical validation. Terrain colours and bounded Kenney scenery now improve the flight corridor; road/water ribbons follow terrain triangles and water is masked inside the fictional hospital footprint. Quest performance of this landscape update has not been measured.

## Implemented now

| Area | Current behavior |
| --- | --- |
| Shared environment | Repository-root Unity 6000.3.24f1; URP 17.3.0, Input System 1.20.0, OpenXR 1.16.1, XR Management 4.6.1, Core Utils 2.6.0, Pipeline 1.0.0-pre.1. Manifest/lock/settings govern the exact setup. |
| Physical flight | Adapted upstream Kontrola3 PID/rotor-force controller, accepted Innerscene visual, ground launch and ~209m fictional hospital-to-patient route. No legacy transform mover/observation height clamp drives this aircraft. |
| Mission | Ready/flying/success/failure; destination-pad contact, low speed/tilt and dwell; collision/bounds/height failures; reset without leaving Play. Static clothed face-up patient outside the safe pad. |
| Presentation/input | PC gimbal and immersive Android XR first/chase views; yaw-stabilized origin preserves HMD local pose. Telemetry/bearing/range, keyboard/Touch commands, head-following depth-independent Quest HUD. [Controls/builds](development.md#part-2-비행-데모). |
| Geographic environment | Offline Inje-eup 2×2km OSM/GLO-30 sample. Sixteen additive 500m detail tiles, at most nine resident, coarse background and unused-asset cleanup; Part 2 adds resident terrain and streamed building collision. Shared ground-colour texture and a bounded corridor with ten combined tree groves / three extra homes; no new GIS download. Final location/extent and Quest budgets are not fixed. |
| Development samples | Separate GangwonMap observation, primitive WorkflowDemo and desktop AssetReview remain runnable. Their kinematic movement is not the physical Part 2 controller. |
| Visual assets | Drone/house/character reused in flight; other candidates remain in the review scene. Cargo representation and remaining AED/road/character issues are in [asset review](asset-review.md). No XRI integration. |
| Builds/tools | Separate Part 2, observation and primitive Android entry points; ARM64/IL2CPP/Vulkan/OpenXR/Touch. Primitive Linux entry exists but is unexecuted. Official Unity CLI/Pipeline, twelve Unity tests, five conversion tests and local timing helper. |

## Validation

| Check | Evidence and limits |
| --- | --- |
| Landscape presentation (2026-11-20 KST) | Reused four additional cached CC0 Kenney FBXs: two trees / two home variants. Baked 162 trees in ten groves plus three grounded homes into two existing tiles; preserved flight root/poses, terrain heights and mesh GUIDs. PC renders inspected; **12/12 Play Mode tests passed**, 19.17s. Existing test-only pilot completed hospital takeoff → actual route → safe patient-pad arrival: 82.6 simulated seconds / 27.2 wall seconds at 3×, then restored settings/reset. No new Android/physical Quest run or device FPS/memory measurement. Evidence: `Artifacts/Diagnostics/landscape-polish/`; route sample in `Artifacts/Diagnostics/flight-route/full-route.json`. |
| Terrain-fitted flight sites (2026-11-20 KST) | Horizontal anchors retained: launch (-300, -650), destination (-240, -450). Large 3m-thick forecourt/clearing boxes removed. Buildings embed up to 0.25m with footprint-only supports (observed exposure 0.55–0.82m); landing mats follow ~2.7°/3.5° slopes without grey supports. Flat/sloped/excessive-slope and repeat-fit probes passed (largest repeat shift 0.000225m); 162 resident-collision samples confirmed pad clearance 0.026–0.250m. After correcting near-ground impact classification and physics synchronization in the XR fixture, **12/12 Play Mode tests passed**, 19.08s. No new Android/device run. Evidence: `Artifacts/Diagnostics/terrain-site-placement/`. |
| Neutral destination presentation (2026-11-20 KST) | Removed the added blue roof board; saved scene label, HUD and start outcome now use Destination. Compiled and checked the existing scene/reference readback plus hospital/destination PC renders; same playing mission instance advanced frames 779→1987. Full mission tests and Android/physical Quest were not rerun for this presentation change; earlier evidence below retains its source/artifact limits. |
| Part 2 automated checks (2026-11-19/20 KST) | Full Play Mode suite **12/12 passed**, 21.91s; after final camera-local-pose/HUD changes, affected Quest checks **2/2 passed**, 3.21s. Covers retained primitive/map behavior, keyboard takeoff/precision/views/reset, overflight versus stable pad contact, hard landing/retry, synthetic Touch start/sticks/grips/B/A and origin/head-pose preservation. The final two tests are not a claim that the whole suite was rerun after those fixes. |
| Physical route/PC rendering (2026-11-19/20 KST) | Isolated takeoff/hover/translation/braking/yaw/descent and retry checked before map integration. Test-only external pilot completed the actual route in 82.7 simulated seconds (27.7 wall seconds at 3x); settings restored. First/chase and face-up patient rendered; final Quest-style mono HUD remained readable at ground level. Same-instance Play frame progression and zero final Console errors verified; normal focus routing/ticking restored. Positive human PC feedback; no aircraft calibration. |
| Part 2 Android/native XR (2026-11-20 KST) | Successful live-Editor build: **134.802s**, **80,740,287 bytes**. Installed/launched on authorized Quest 3; OpenXR reached `FOCUSED`, app process present and selected fatal/managed/shader exception scan empty. Three optional OpenXR configuration warnings remained. Captures alone did not prove native gameplay: one caught splash, another was empty after pause. |
| Part 2 physical Quest review (2026-11-20 KST) | User reported the demo appeared to work. This is a basic human smoke test, not item-by-item stereo/tracking/control verification, an extended comfort/stability test or measured FPS/memory evidence. |
| Asset trial/follow-up (2026-11-19) | Five candidates rendered with working review controls; user approved reuse. House 10x/close-range inspection, five flat-road seam checks (0.0001m tolerance), arms-lowered review pose and later clothed face-up flight patient. Detailed findings/remaining visual work belong in [asset review](asset-review.md). No separate Quest performance certification of the review scene. |
| Conversion pipeline | Five Python checks passed and cached offline regeneration reproduced processed checksums: coordinates, clipping, inferred heights, missing nodes and height orientation. These are data checks, not surveyed geometry accuracy. |

Detailed device input/comfort/transition frame times, long-session stability, FPS/memory budgets and fresh-clone execution on teammates' machines remain unrecorded. Earlier map-only checks do not establish those results for Part 2. Routine laptop changes need relevant checks; hardware is used at agreed substantial milestones, not every PR.

### Device artifact provenance

Most recent device-tested Part 2 artifact (predates the current destination, terrain-fit and landscape presentation changes): `Artifacts/Builds/Part2/Android/AirBridgePart2.apk`, SHA-256 `13964fc1e9fb84ea1a3585e397daf4631ad699d5d75375a21a8bd5ffa7bd865b`.

Built on `d9ee197` plus XR changes later committed as `560a85d`. Recorded changed runtime/scene/settings files match that commit; build-time XR preload entries were cleaned afterward, while the Unity-generated buffer-discard setting migration is included. PR #4's merge tree matches `560a85d`; commit/push/merge were not new test runs.

Current evidence is under ignored `Artifacts/Diagnostics/part2-quest-d9ee197/` and `Artifacts/Diagnostics/part2-flight-20261119T092621Z/`. Source/APK hashes, results and timing summaries are local evidence, not required clone contents. Older map-only artifact hashes and detailed setup/cleanup chronology remain in Git history/local diagnostics rather than the current runbook. Never share raw account/device/session data. Inspect present Editor/device state before acting; past handoff state is not a live monitor.

## Repository integration

[PR #4](https://github.com/junjinyong/airbridge-vr/pull/4) merged into main as `bb4ceb0e7e128ae3a539260aebe2e244e5f5751b` at `2026-11-19T19:30:04Z`, including asset-review `6a1ff13`, Part 2 PC `d9ee197` and Quest `560a85d`. Inclusion, matching source tree and absence of unique work/open PRs were verified before deleting completed `feat/asset-preview` and `feat/part2-flight` branches remotely and locally. Local main was fast-forwarded without changing project file contents. This is a dated integration check; refresh Git/GitHub when current refs matter.

## Next work

1. Refine the playable Part 2 loop from feedback; choose a focused increment before creating its branch. The next exact feature is not fixed by this document.
2. Add meaningful configurable payload/energy behavior, then connect Part 1 loading/inventory and Part 3 handover through the [planned boundary](part2-plan.md#data-boundary-for-later-integration). Medical content needs reviewed references.
3. At appropriate device milestones, follow up detailed controls/comfort and measured budgets. Preserve the laptop path and separate prototype behavior from operational validation.

The [proposal](proposal.pdf) and [course requirements](../course/project.pdf) remain the full-project baseline. No approved `requirements.md` exists. Optional scenery/old-asset cleanup is not a prerequisite for flight refinements.
