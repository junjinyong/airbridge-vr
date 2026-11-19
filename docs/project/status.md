# Current implementation and validation status

Reviewed: 2026-11-18 against the local camera-toggle/pitch work, shared settings/assets, fresh Editor checks, and earlier device evidence. This is a dated snapshot; Git and fresh checks establish later state. Laptop validation below does not imply new physical Quest testing or success on every contributor's machine.

## Implemented now

| Area | Current implementation |
| --- | --- |
| Project | Repository-root Unity 6000.3.24f1 LTS project; URP 17.3.0, Input System 1.20.0, OpenXR 1.16.1, XR Management 4.6.1, XR Core Utils 2.6.0, Pipeline 1.0.0-pre.1 |
| Small workflow demo | Primitive geometry, bounded kinematic drone-object movement/reset, live position/time text, desktop and Android XR views |
| Geographic demo | Separate Inje-eup 2×2km map, OSM roads/waterways/buildings, Copernicus GLO-30 surface heights, offline processing and visible attribution |
| Map streaming | Sixteen additive 500m detail tiles, at most nine loaded; coarse backgrounds remain resident; outgoing detail and unused assets are released |
| Map controls | PC WASD translation, left/right-arrow yaw, up/down-arrow desktop pitch, Q/E height, R pose reset, C view; Quest left-stick movement, right-stick X yaw/Y height, right A reset, right B view |
| Map camera and visual | Original first-person default and third-person chase view with desktop pitch/orbit; replaceable primitive `SurveyDrone.prefab`; Quest offsets its tracking origin without overwriting head pose |
| Builds | Separate map and primitive Android build entry points; ARM64/IL2CPP, Vulkan, OpenXR/Meta Quest/Touch; minimum SDK 32, automatic target SDK |
| Development tools | Official Unity plugin skills and CLI/Pipeline integration, seven Unity tests, five conversion tests, and a portable workflow-timing tool |

See [architecture.md](architecture.md) for file roles and [development.md](development.md) for scenes, controls, commands, and human/agent handoffs.

## Scope still to implement

The proposal's emergency scenario flow, supply selection/loading, mass/payload effects, battery/energy model, control-station drone interaction, delivery/handover, and reviewed first-aid guidance/feedback are not implemented. The map rig is an observation viewpoint and has no flight physics or collisions. Final mission location, environment extent, and measured Quest performance budgets remain undecided.

The course references and [proposal.pdf](proposal.pdf) are present. A separate `requirements.md` is not present; do not treat it as an existing approved specification. Use the proposal as the scope baseline, record agreed refinements in [decisions.md](decisions.md), and check [course requirements](../course/project.pdf) for academic deliverables and deadlines.

## Validation

| Check | Latest recorded evidence and limits |
| --- | --- |
| Unity import/compilation and generated assets | Passed on the current host on 2026-11-18. Camera scene/prefab were saved through Unity APIs; new scripts compiled without errors. |
| Unity Play Mode suite | 7/7 passed in the running GUI Editor on 2026-11-18 (6.15s test execution): primitive input/reset/view; map height/streaming/keyboard; C view switching/hold/pose restoration; Up/Down in both views, pitch limits, orbit targeting and look reset; synthetic Touch movement/yaw/height/B view/A reset. Evidence: `Artifacts/Diagnostics/camera-pitch-20261118T054917Z/tests-final.json`. This does not establish native XR tracking or comfort. |
| Conversion pipeline | 5 Python tests passed; cached offline regeneration reproduced processed checksums. Tests cover coordinates, clipping, inferred heights, missing nodes, and height orientation. |
| Live Editor/map rendering | Pitched first/chase captures inspected on 2026-11-18. The same rig instance (55184) advanced from frame 666 to 703 while playing; model visibility and orbit framing were correct. No new errors appeared after Console cursor 37; the pre-existing OpenXR settings-validation exception predates this task, and the final live Console error count was zero. Evidence: `Artifacts/Captures/camera-pitch-first.png`, `camera-pitch-third.png`, and the pitch diagnostics folder. Earlier streaming/yaw evidence remains in `Artifacts/Geodata/`. |
| Android builds | Camera-toggle map APK built successfully in the running Editor on 2026-11-18 (0 errors, 50.069s command span), 67,423,194 bytes, ARM64/OpenXR. SHA-256: `76297c22bef6055ec832317b9a62ce9df7fc9244df5507dd0f42916305c09bb2`. Source baseline `9dbc837` plus uncommitted feature files; source hashes are in the resume diagnostics `build-provenance.json`. It predates the later desktop pitch/orbit change and has not run on a physical Quest. No new Android build was made for that PC camera change. The primitive-only Linux build entry point remains unexecuted. |
| Physical Quest 3 (2026-11-13) | Map APK installed and launched; native OpenXR session state changes logged. The user explicitly confirmed clear visuals and working controls. This is a basic human device check, not instrumented performance measurement or an exhaustive input matrix. |
| Remaining device checks | Separate stereo/tracking sign-off, comfort, long-session stability, transition frame times, FPS and memory budget measurements remain unrecorded. The primitive APK has not had a separate device test. |
| Other machines | Fresh-clone execution and tool/device setup on other contributors' machines remain unverified. |

The map has 86 building footprints (80 heights inferred), 1084 road/waterway segments, and approximately 185–535m sampled elevations. Roofs were generated for all footprints. These counts are dataset/generator checks, not claims of surveyed accuracy or final gameplay readiness. See [geodata.md](geodata.md) for assumptions and memory limitations.

The 2026-11-13 physical check predates camera switching. The user recalled a successful manual test of the later work, but its exact scope was not recorded; a fresh human review is planned after this agent handoff. The third-person view has desktop pitch/orbit and a fixed Quest origin offset, without camera collision avoidance or smoothing. Button actions now queue performed events for `Update`, avoiding missed presses observed during synthetic XR testing.

### Device artifact provenance

The APK tested on the physical device is preserved locally at `Artifacts/Builds/Gangwon/Android/archive/163d30a7b6ba/AirBridgeGangwon.apk`, SHA-256 `163d30a7b6badac1acfed5e306d5aa9275c6ec00b1fab5426c4cfc1b106a4a47`. It was archived before rebuilding the normal output path for the camera feature. The device reported Quest 3, Android 14 / API 34; these values do not identify the complete Horizon OS release.

Its build provenance records a dirty tree based on `a8cefbb`, before the controller correction was committed as `1392468`. The APK was reused for the device check, not freshly rebuilt from the latest PR commit. Identify that check by artifact hash; it is not exact-commit device certification. The user accepted this scope for initial integration. More detailed QA is follow-up work rather than a new merge prerequisite.

The app was stopped and its process exit confirmed. The user subsequently reported disconnecting the headset. Routine development has returned to the laptop; do not assume a connected device or a particular Editor state from this record.

Local evidence: `Artifacts/Diagnostics/quest-device-smoke.json`, `Artifacts/Logs/quest-map-device.log`, APK provenance, and `Artifacts/Diagnostics/feedback-timing.jsonl`. These ignored files may be absent in another clone. Raw logs, account data, and device identifiers are not shared project dependencies.

## Repository integration

Verified through authenticated GitHub CLI and Git fetch on 2026-11-13.

- Repository: [junjinyong/airbridge-vr](https://github.com/junjinyong/airbridge-vr). [PR #1](https://github.com/junjinyong/airbridge-vr/pull/1) is `MERGED` into `main`, with merge commit `44a53aac28494f38b66997cf7c2e8bbed073650b` and merge timestamp 2026-11-13 02:39:26 UTC. This supersedes the earlier user-reported-only integration status.
- The map/controller commit `1392468` and bootstrap commit `d556947` are ancestors of verified `origin/main`. The merge commit has the same source tree as `1392468`; it is not a new build or test run.
- [PR #2](https://github.com/junjinyong/airbridge-vr/pull/2) integrated the documentation/profiling/plugin-policy work as `9dbc837`. Its source branch `chore/docs-and-workflow` was verified and deleted locally and remotely on 2026-11-13; the remote-head query then showed only `main`.
- Current local camera work is uncommitted on `feat/drone-camera-toggle`, based on `9dbc837`; local `main` remains that baseline. Its runtime, prefab, tests and documentation are not yet published. Remote state was not queried again for the 2026-11-18 validation.
- Authentication is local machine state and is not committed. Refresh remote state before future integration/cleanup rather than assuming this dated snapshot still describes every clone or remote branch. Preserve uncommitted work and account for squash/rebase merges.

## Next work

1. Review the camera-toggle demo, then commit/publish `feat/drone-camera-toggle` through a focused PR when authorized. Verify integration and retire its branch after preserving remaining work. The earlier documentation/tooling branch is already integrated and retired.
2. Select and implement one minimal end-to-end mission from the proposal, clarifying scenario/supplies, payload/battery assumptions, handover criteria, and reviewed medical content. Prioritize this over larger maps or optional visual detail.
3. Continue laptop/Editor development and relevant tests/builds. Schedule nonperiodic Quest checks for substantial updates or major integration milestones and complete a device rehearsal before final evaluation. Record the applicable checks and artifact/commit for each session.
4. Keep academic deliverables aligned with `docs/course/project.pdf`, including the final report, presentation materials, and demonstration video. Consult the official PDF for dates and detailed requirements rather than inferring them from old conversation plans.
