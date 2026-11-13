# Current implementation and validation status

Reviewed: 2026-11-13 against the local code, shared settings/assets, saved validation output, and the user's device feedback. This is a current snapshot; Git and fresh checks establish later state. This documentation revision does not rerun Unity, rebuild an APK, or claim validation on every contributor's machine.

## Implemented now

| Area | Current implementation |
| --- | --- |
| Project | Repository-root Unity 6000.3.24f1 LTS project; URP 17.3.0, Input System 1.20.0, OpenXR 1.16.1, XR Management 4.6.1, XR Core Utils 2.6.0, Pipeline 1.0.0-pre.1 |
| Small workflow demo | Primitive geometry, bounded kinematic drone-object movement/reset, live position/time text, desktop and Android XR views |
| Geographic demo | Separate Inje-eup 2×2km map, OSM roads/waterways/buildings, Copernicus GLO-30 surface heights, offline processing and visible attribution |
| Map streaming | Sixteen additive 500m detail tiles, at most nine loaded; coarse backgrounds remain resident; outgoing detail and unused assets are released |
| Map controls | PC WASD translation, left/right-arrow yaw, Q/E height, R pose reset; Quest left-stick movement, right-stick X yaw/Y height, right A reset |
| Builds | Separate map and primitive Android build entry points; ARM64/IL2CPP, Vulkan, OpenXR/Meta Quest/Touch; minimum SDK 32, automatic target SDK |
| Development tools | Official Unity CLI/Pipeline integration, five Unity tests, five conversion tests, and a portable workflow-timing tool |

See [architecture.md](architecture.md) for file roles and [development.md](development.md) for scenes, controls, commands, and human/agent handoffs.

## Scope still to implement

The proposal's emergency scenario flow, supply selection/loading, mass/payload effects, battery/energy model, control-station drone interaction, delivery/handover, and reviewed first-aid guidance/feedback are not implemented. The map rig is an observation viewpoint and has no flight physics or collisions. Final mission location, environment extent, and measured Quest performance budgets remain undecided.

The course references and [proposal.pdf](proposal.pdf) are present. A separate `requirements.md` is not present; do not treat it as an existing approved specification. Use the proposal as the scope baseline, record agreed refinements in [decisions.md](decisions.md), and check [course requirements](../course/project.pdf) for academic deliverables and deadlines.

## Validation

| Check | Latest recorded evidence and limits |
| --- | --- |
| Unity import/compilation and generated assets | Passed during the 2026-11-11 implementation sessions; saved scenes/assets are shared. No new Unity compilation was performed for this documentation review. |
| Unity Play Mode suite | 5 passed: primitive keyboard/reset/view selection; map height sampling, tile replacement/cap, keyboard heading/yaw/reset, and synthetic Touch input/deadzone/reset. Final report: `Artifacts/TestResults/quest-controls-headless.xml`. Headless tests do not validate rendering or native tracking. |
| Conversion pipeline | 5 Python tests passed; cached offline regeneration reproduced processed checksums. Tests cover coordinates, clipping, inferred heights, missing nodes, and height orientation. |
| Live Editor/map rendering | Frame progression and rendered captures inspected; tile eviction/replacement, nine-detail cap, and heading/yaw separation observed. Evidence: `Artifacts/Captures/gangwon-map.png`, `gangwon-map-yaw.png`, and `Artifacts/Geodata/` reports. |
| Android builds | Primitive and map APK builds passed. The latest recorded map APK is 67,423,818 bytes, ARM64/OpenXR, min SDK 32 and resolved target SDK 36. The primitive-only Linux build entry point exists but has not been executed. |
| Physical Quest 3 (2026-11-13) | Map APK installed and launched; native OpenXR session state changes logged. The user explicitly confirmed clear visuals and working controls. This is a basic human device check, not instrumented performance measurement or an exhaustive input matrix. |
| Remaining device checks | Separate stereo/tracking sign-off, comfort, long-session stability, transition frame times, FPS and memory budget measurements remain unrecorded. The primitive APK has not had a separate device test. |
| Other machines | Fresh-clone execution and tool/device setup on other contributors' machines remain unverified. |

The map has 86 building footprints (80 heights inferred), 1084 road/waterway segments, and approximately 185–535m sampled elevations. Roofs were generated for all footprints. These counts are dataset/generator checks, not claims of surveyed accuracy or final gameplay readiness. See [geodata.md](geodata.md) for assumptions and memory limitations.

### Device artifact provenance

The tested APK is `Artifacts/Builds/Gangwon/Android/AirBridgeGangwon.apk`, SHA-256 `163d30a7b6badac1acfed5e306d5aa9275c6ec00b1fab5426c4cfc1b106a4a47`. The device reported Quest 3, Android 14 / API 34; these values do not identify the complete Horizon OS release.

Its build provenance records a dirty tree based on `a8cefbb`, before the controller correction was committed as `1392468`. The APK was reused for the device check, not freshly rebuilt from the latest PR commit. Identify that check by artifact hash; it is not exact-commit device certification. The user accepted this scope for initial integration. More detailed QA is follow-up work rather than a new merge prerequisite.

The app was stopped and its process exit confirmed. The user subsequently reported disconnecting the headset. Routine development has returned to the laptop; do not assume a connected device or a particular Editor state from this record.

Local evidence: `Artifacts/Diagnostics/quest-device-smoke.json`, `Artifacts/Logs/quest-map-device.log`, APK provenance, and `Artifacts/Diagnostics/feedback-timing.jsonl`. These ignored files may be absent in another clone. Raw logs, account data, and device identifiers are not shared project dependencies.

## Repository integration

Verified through authenticated GitHub CLI and Git fetch on 2026-11-13.

- Repository: [junjinyong/airbridge-vr](https://github.com/junjinyong/airbridge-vr). [PR #1](https://github.com/junjinyong/airbridge-vr/pull/1) is `MERGED` into `main`, with merge commit `44a53aac28494f38b66997cf7c2e8bbed073650b` and merge timestamp 2026-11-13 02:39:26 UTC. This supersedes the earlier user-reported-only integration status.
- The map/controller commit `1392468` and bootstrap commit `d556947` are ancestors of verified `origin/main`. The merge commit has the same source tree as `1392468`; it is not a new build or test run.
- Local `main` and the current working branch `chore/docs-and-workflow` now both point to `44a53aa`. Existing documentation/profiling edits and untracked files were backed up/hash-checked and preserved while the references advanced. These edits still await their own commit/PR at this pre-publication snapshot.
- Completed local branch refs have been retired. The two completed remote feature branches were deleted after confirming containment in `main`, using exact expected-tip checks to protect against concurrent updates. A fresh remote-head query confirmed only `main` remains on GitHub; locally, `main` and the active documentation/tooling branch remain.
- Authentication is local machine state and is not committed. Refresh remote state before future integration/cleanup rather than assuming this dated snapshot still describes every clone or remote branch. Preserve uncommitted work and account for squash/rebase merges.

## Next work

1. Commit and publish the reviewed documentation/tooling changes from `chore/docs-and-workflow` through a focused PR, verify its integration, and retire that task branch after preserving remaining work. Follow the short-lived branch procedure in [development.md](development.md).
2. Select and implement one minimal end-to-end mission from the proposal, clarifying scenario/supplies, payload/battery assumptions, handover criteria, and reviewed medical content. Prioritize this over larger maps or optional visual detail.
3. Continue laptop/Editor development and relevant tests/builds. Schedule nonperiodic Quest checks for substantial updates or major integration milestones and complete a device rehearsal before final evaluation. Record the applicable checks and artifact/commit for each session.
4. Keep academic deliverables aligned with `docs/course/project.pdf`, including the final report, presentation materials, and demonstration video. Consult the official PDF for dates and detailed requirements rather than inferring them from old conversation plans.
