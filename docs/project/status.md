# Current implementation and validation status

Reviewed: 2026-11-19 against source files, user-approved Part 2 scope and recorded validation. Runtime evidence below retains its actual dates; this documentation review did not rerun Unity, builds or device checks. Git and fresh checks establish later state. Laptop validation does not imply physical Quest validation or success on other machines.

## Implemented now

| Area | Current implementation |
| --- | --- |
| Project | Repository-root Unity 6000.3.24f1 LTS project; URP 17.3.0, Input System 1.20.0, OpenXR 1.16.1, XR Management 4.6.1, XR Core Utils 2.6.0, Pipeline 1.0.0-pre.1 |
| Small workflow demo | Primitive geometry, bounded kinematic drone-object movement/reset, live position/time text, desktop and Android XR views |
| Geographic demo | Separate Inje-eup 2×2km map, OSM roads/waterways/buildings, Copernicus GLO-30 surface heights, offline processing and visible attribution |
| Map streaming | Sixteen additive 500m detail tiles, at most nine loaded; coarse backgrounds remain resident; outgoing detail and unused assets are released |
| Map controls | PC WASD translation, left/right-arrow yaw, up/down-arrow desktop pitch, Q/E height, R pose reset, C view; Quest left-stick movement, right-stick X yaw/Y height, right A reset, right B view |
| Map camera and visual | Original first-person default and third-person chase view with desktop pitch/orbit; replaceable primitive `SurveyDrone.prefab`; Quest offsets its tracking origin without overwriting head pose |
| Asset-review experiment | Separate desktop-only AssetReview scene: five CC0 sources, orbit/zoom, primitive comparison, pack-scale toggle, connected road sample and static arms-lowered pose. User approved the asset direction; playable-flight integration and patient clothing/lying pose remain pending. No new flight physics or XRI integration. See [asset-review.md](asset-review.md). |
| Builds | Separate map and primitive Android build entry points; ARM64/IL2CPP, Vulkan, OpenXR/Meta Quest/Touch; minimum SDK 32, automatic target SDK |
| Development tools | Official Unity plugin skills and CLI/Pipeline integration, seven Unity tests, five conversion tests, and a portable workflow-timing tool |

See [architecture.md](architecture.md) for file roles and [development.md](development.md) for scenes, controls, commands, and human/agent handoffs.

## Current milestone and remaining scope

The next agreed milestone is the [Part 2 flight plan](part2-plan.md): a new controlled drone starting on a hospital pad, first/chase views, flight HUD and navigation, a recognizable patient destination, controlled arrival/landing, result and retry. This is planned, not implemented. There is no Part 2 flight scene/mission controller yet; the new drone is only a review model, `WorkflowDemoDrone` still changes a transform directly, and `MapSurveyStatus` still applies its observation-only 20m clearance clamp.

The full proposal remains in scope. Emergency report/loading flow, inventory GUI, mass/payload effects, battery/energy behavior, control-station interaction, delivery/handover, and reviewed first-aid guidance/feedback remain future work. Fixed mission/load data may stand in for Part 1 during flight development; detailed Part 3 behavior is deferred. Final mission location/extent, numeric aircraft/arrival parameters, Quest presentation and measured device budgets remain undecided.

The course references and [proposal.pdf](proposal.pdf) are present. A separate `requirements.md` is not present; do not treat it as an existing approved specification. Use the proposal as the scope baseline, record agreed refinements in [decisions.md](decisions.md), and check [course requirements](../course/project.pdf) for academic deliverables and deadlines.

## Validation

| Check | Latest recorded evidence and limits |
| --- | --- |
| Unity import/compilation and generated assets | Passed on the current host on 2026-11-18. Camera scene/prefab were saved through Unity APIs; new scripts compiled without errors. |
| Unity Play Mode suite | 7/7 passed in the running GUI Editor on 2026-11-18 (6.15s test execution): primitive input/reset/view; map height/streaming/keyboard; C view switching/hold/pose restoration; Up/Down in both views, pitch limits, orbit targeting and look reset; synthetic Touch movement/yaw/height/B view/A reset. Evidence: `Artifacts/Diagnostics/camera-pitch-20261118T054917Z/tests-final.json`. This does not establish native XR tracking or comfort. |
| Desktop asset-review trial (2026-11-19) | Five candidates rendered with URP materials. Live checks passed for candidate visibility/materials, primitive comparison, 1x/10x scaling, navigation pose restoration, synthetic number-key selection and arrow orbit. The same playing instance advanced frames 944→978. Evidence: `Artifacts/Diagnostics/asset-preview-20261119T070153Z/verify-review-controls-passed.log`. Numeric-key paths were corrected after two failed input checks. Later AED import-axis presentation was corrected and inspected separately; final instance frames 3903→3952 advanced, scene saved/not dirty, and final Console error count was zero. No new full Play Mode suite, Android build or device test was run for this isolated visual trial. |
| Asset follow-up and human review (2026-11-19) | User confirmed all review controls and accepted the development UI; drone appearance accepted, cargo visuals abstracted into planned inventory GUI. Other assets are conditionally positive. Added flat road sample (6 Renderer, 552 triangles, one material); five seam vertex-set checks passed within 0.0001m. House inspected at 10x and close range; no severe texture blur observed at 1280×720, low-poly silhouette/edge aliasing remain. Character arms lowered through existing bones; no clothing or idle animation. Same playing instance advanced frames 4100→4153; final error stream empty. Evidence: `Artifacts/Diagnostics/asset-followup-20261119T073859Z/`, `Artifacts/Captures/asset-followup-*.png`. No Quest performance claim. |
| Conversion pipeline | 5 Python tests passed; cached offline regeneration reproduced processed checksums. Tests cover coordinates, clipping, inferred heights, missing nodes, and height orientation. |
| Live Editor/map rendering | Pitched first/chase captures inspected on 2026-11-18. The same rig instance (55184) advanced from frame 666 to 703 while playing; model visibility and orbit framing were correct. No new errors appeared after Console cursor 37; the pre-existing OpenXR settings-validation exception predates this task, and the final live Console error count was zero. Evidence: `Artifacts/Captures/camera-pitch-first.png`, `camera-pitch-third.png`, and the pitch diagnostics folder. Earlier streaming/yaw evidence remains in `Artifacts/Geodata/`. |
| Android builds | Camera-toggle map APK built successfully in the running Editor on 2026-11-18 (0 errors, 50.069s command span), 67,423,194 bytes, ARM64/OpenXR. SHA-256: `76297c22bef6055ec832317b9a62ce9df7fc9244df5507dd0f42916305c09bb2`. Source baseline `9dbc837` plus uncommitted feature files; source hashes are in the resume diagnostics `build-provenance.json`. It predates the later desktop pitch/orbit change and has not run on a physical Quest. No new Android build was made for that PC camera change. The primitive-only Linux build entry point remains unexecuted. |
| Physical Quest 3 (2026-11-13) | Map APK installed and launched; native OpenXR session state changes logged. The user explicitly confirmed clear visuals and working controls. This is a basic human device check, not instrumented performance measurement or an exhaustive input matrix. |
| Remaining device checks | Separate stereo/tracking sign-off, comfort, long-session stability, transition frame times, FPS and memory budget measurements remain unrecorded. The primitive APK has not had a separate device test. |
| Other machines | Fresh-clone execution and tool/device setup on other contributors' machines remain unverified. |

The map has 86 building footprints (80 heights inferred), 1084 road/waterway segments, and approximately 185–535m sampled elevations. Roofs were generated for all footprints. These counts are dataset/generator checks, not claims of surveyed accuracy or final gameplay readiness. See [geodata.md](geodata.md) for assumptions and memory limitations.

The 2026-11-13 physical check predates camera switching. An earlier recalled manual camera test has unrecorded scope. The later explicit 2026-11-19 confirmation covers the desktop asset-review controls and UI, as recorded above; it does not establish Quest validation of the newer cameras or future flight physics. The third-person view has desktop pitch/orbit and a fixed Quest origin offset, without camera collision avoidance or smoothing. Button actions now queue performed events for `Update`, avoiding missed presses observed during synthetic XR testing.

### Device artifact provenance

The APK tested on the physical device is preserved locally at `Artifacts/Builds/Gangwon/Android/archive/163d30a7b6ba/AirBridgeGangwon.apk`, SHA-256 `163d30a7b6badac1acfed5e306d5aa9275c6ec00b1fab5426c4cfc1b106a4a47`. It was archived before rebuilding the normal output path for the camera feature. The device reported Quest 3, Android 14 / API 34; these values do not identify the complete Horizon OS release.

Its build provenance records a dirty tree based on `a8cefbb`, before the controller correction was committed as `1392468`. The APK was reused for the device check, not freshly rebuilt from the latest PR commit. Identify that check by artifact hash; it is not exact-commit device certification. The user accepted this scope for initial integration. More detailed QA is follow-up work rather than a new merge prerequisite.

The app was stopped and its process exit confirmed. The user subsequently reported disconnecting the headset. Routine development has returned to the laptop; do not assume a connected device or a particular Editor state from this record.

Local evidence: `Artifacts/Diagnostics/quest-device-smoke.json`, `Artifacts/Logs/quest-map-device.log`, APK provenance, and `Artifacts/Diagnostics/feedback-timing.jsonl`. These ignored files may be absent in another clone. Raw logs, account data, and device identifiers are not shared project dependencies.

## Repository integration

The following are dated integration checks, not continuously live remote facts. The most recent recorded authenticated fetch/PR lookup was on 2026-11-19 during asset-review setup; remote state was not refreshed for this documentation review.

- Repository: [junjinyong/airbridge-vr](https://github.com/junjinyong/airbridge-vr). [PR #1](https://github.com/junjinyong/airbridge-vr/pull/1) is `MERGED` into `main`, with merge commit `44a53aac28494f38b66997cf7c2e8bbed073650b` and merge timestamp 2026-11-13 02:39:26 UTC. This supersedes the earlier user-reported-only integration status.
- The map/controller commit `1392468` and bootstrap commit `d556947` are ancestors of verified `origin/main`. The merge commit has the same source tree as `1392468`; it is not a new build or test run.
- [PR #2](https://github.com/junjinyong/airbridge-vr/pull/2) integrated the documentation/profiling/plugin-policy work as `9dbc837`. Its source branch `chore/docs-and-workflow` was verified and deleted locally and remotely on 2026-11-13; the remote-head query then showed only `main`.
- On 2026-11-19, authenticated fetch/PR lookup found camera commit `fb41cc0` on `feat/drone-camera-toggle` with PR #3 still OPEN into `main`. This supersedes the earlier uncommitted/unpublished camera-work snapshot. The new uncommitted asset trial is on `feat/asset-preview`, based on that camera commit; settle its branch base after the camera PR integrates. No commit, push or merge was performed for the asset trial.
- Authentication is local machine state and is not committed. Refresh remote state before future integration/cleanup rather than assuming this dated snapshot still describes every clone or remote branch. Preserve uncommitted work and account for squash/rebase merges.

## Next work

1. Preserve and finish the current unpublished asset/docs work, then implement the focused [Part 2 milestone](part2-plan.md). Evaluate the nominated flight source in isolation and establish a short repeatable hospital-to-patient route; do not mistake the current observation/asset demo for flight physics.
2. Connect the accepted drone to the normal flight path and complete the needed launch/destination visuals. Keep primitive/development references intact until replacements are verified; optional old-asset cleanup is authorized but not urgent.
3. Recheck camera PR #3 and remote state before integration/cleanup. The asset/docs branch depends on camera commit `fb41cc0`; preserve unpublished work when changing its base or retiring completed branches. No publication/merge is authorized by this documentation task.
4. Add payload/energy behavior after the flight loop is stable, then integrate Part 1 loading and Part 3 handover/guidance through the planned data boundary. Continue laptop checks and nonperiodic Quest validation at substantial integration milestones, with a final device rehearsal.
5. Keep academic deliverables aligned with [course project requirements](../course/project.pdf) and the full proposal. Check original sources for deadlines; medical content requires reviewed references.
