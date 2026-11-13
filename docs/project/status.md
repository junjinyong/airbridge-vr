# Implementation status

Updated: 2026-11-11. Results below describe local bootstrap and geographic-prototype checks, not all contributors' environments.

## Implemented

- Unity 6000.3.24f1 LTS project in the repository root.
- URP 17.3.0, Input System 1.20.0, OpenXR 1.16.1, XR Management 4.6.1, XR Core Utils 2.6.0, and Pipeline 1.0.0-pre.1 pinned in the package manifest.
- Primitive-only workflow scene with bounded demo movement, reset input, world-space instructions and a live position/time readout.
- Shared movement code with PC keyboard and Quest controller bindings; desktop and Android XR views in the same scene.
- Android ARM64/IL2CPP configuration with OpenXR, Meta Quest support, Touch profile, and Vulkan.
- Reproducible build entry points and a Play Mode input integration test.
- A separate 2×2km Inje-eup OSM/DEM map prototype with offline conversion, data provenance/licence notices, 16 geographic tiles, a nine-tile detail window, coarse terrain backgrounds, and a map-specific build entry point. See [geodata.md](geodata.md).

## Bootstrap verification

| Check | Result |
| --- | --- |
| Source import, C# compilation and scene generation | Passed |
| Automated Play Mode keyboard movement/reset test | Passed: 1 integration test |
| Live Editor connection through official Unity CLI/Pipeline | Passed: one ready Editor; scene open, code recompile, state queries, capture and normal shutdown |
| Play Mode frame advancement and rendered screenshot | Passed: frame 1 → 22 in the same running scene instance, Console errors 0; 1280×720 Game view capture inspected |
| Android APK build | Passed: 49,097,029-byte development APK; ARM64 only, min SDK 32, target SDK 36; OpenXR libraries, VR activity category and Quest 3 metadata confirmed |
| Linux desktop executable build | Entry point provided; not run in this session |
| Physical Quest 3 execution, tracking, input and performance | Not tested: headset unavailable |
| Other contributors' machines / supported host OS | Not tested |

Local setup findings: failed Android attempts were terminated by the laptop's `earlyoom` memory monitor, confirmed in system logs. Task-owned orphan compiler processes were cleaned up and the user freed other apps; the subsequent Android build completed with zero build errors in about five minutes using `-job-worker-count 2`. A GUI audio-initialization crash was bypassed locally with `-force-glcore -noaudio -job-worker-count 2`; this does not validate audio. A stale project lock was held by Hub/helper processes after an earlier Editor failure; restarting those confirmed lock holders released it without deleting the lock file. See the development guide for recovery steps.

Local evidence is under ignored `Artifacts/`: `TestResults/playmode.xml`, `Diagnostics/workflow-check.json`, `Captures/workflow-demo.png`, and `Builds/Android/AirBridgeDemo.apk`. At the end of bootstrap validation, the Editor was left connected in edit mode with the saved demo scene open. These checks were performed on the working tree subsequently recorded in bootstrap commit `d556947`; they were not rerun merely because the commit was pushed.

## Repository sharing

- Repository: [junjinyong/airbridge-vr](https://github.com/junjinyong/airbridge-vr).
- Bootstrap baseline: [d556947](https://github.com/junjinyong/airbridge-vr/commit/d5569471eb75b4b19268f767341ead69f7e3c376), `feat: bootstrap Unity project with PC demo and Quest build setup`, on `feat/unity-demo-bootstrap`.
- Evidence checked on 2026-11-11: local `HEAD` and `origin/feat/unity-demo-bootstrap` matched that commit; the remote-tracking reflog recorded `update by push` at 03:30:27 KST. The working tree was clean before subsequent documentation updates.
- The committed bootstrap includes source, scene/material assets and `.meta` files, package pins, project settings, tests, and documentation. Caches, personal settings, credentials, logs, and APK/build output are excluded from the shared content.
- Live remote verification was attempted on 2026-11-11 but could not authenticate in the agent's terminal. PR creation and merge into `main` remain unverified. The recorded push evidence does not establish their current state; check authenticated GitHub or remote refs before reporting integration as complete.
- The subsequent local/upstream map baseline was `a8cefbb` (`feat: add tiled Gangwon map with survey controls`). The user reported opening a PR and asking a teammate to validate on Quest 3 before merging. This is a user-reported review state, not a live GitHub query. That baseline has keyboard yaw only; the controller-yaw correction and its tests postdate it. Reviewers must receive the correction before checking controller rotation.

## Geographic prototype verification

The geographic prototype is subsequent work; the bootstrap sharing evidence above applies only to `d556947`. Consult Git history for publication of later changes.

| Check | Result |
| --- | --- |
| Actual bounded source acquisition | Passed: approximately 19MB DEM and 1.4MB OSM; no full-province download |
| Coordinate, clipping, height-inference, and missing-node Python tests | Passed: 5 tests |
| Offline regeneration and processed checksums | Passed: byte-identical output; about 255KB shared JSON |
| Unity compilation and scene/mesh generation | Passed: 16 tiles, 86 building footprints, 0 skipped roofs; generated asset folder about 3.9MB |
| Live Editor frame progression and tile eviction | Passed: frame 44 → 75 in one Play session; southwest detail unloaded, northeast loaded; peak 9 detail scenes, unused-asset release performed |
| Rendered Game view | Passed: terrain, OSM roads/buildings, tile status and attribution visually inspected |
| Survey translation/yaw separation and pose reset | Passed: keyboard arrows turn in place, W follows the changed heading, and R restores position and rotation |
| Interactive survey yaw and updated controls display | Passed: frame 60 → 93, yaw 0 → 27.0 degrees, unchanged position; rendered capture inspected |
| Full Unity Play Mode test suite | Passed: 5 tests, including keyboard and synthetic Touch-controller input, height sampling and actual tile replacement |
| Touch-layout synthetic controller follow-up | Passed: movement, right-stick yaw/deadzone, height, and right A pose reset; no native OpenXR session is simulated |
| Map-specific Android APK | Passed after controller-yaw fix: 67,423,818-byte APK, ARM64/OpenXR, minimum SDK 32 and target SDK 36; not executed on Quest |
| Final GUI handoff after batch validation | Passed: saved map root open in edit mode, input enabled, 16 catalog entries, no missing scripts, Console errors 0 |
| Quest memory, transition frame times, tracking and comfort | Not tested: headset unavailable |

Evidence: ignored `Artifacts/Geodata/generation.json`, `live-streaming.json`, `Artifacts/Captures/gangwon-map.png`, `Artifacts/TestResults/gangwon-playmode.xml`, and `Artifacts/Builds/Gangwon/Android/AirBridgeGangwon.apk`. Caches, raw downloads, and build/test output are local. The map has schematic widths, inferred building heights, a surface-model terrain, no colliders, and no mission integration; scene activation and asset cleanup may hitch. A nine-scene limit does not establish an on-device memory or frame-time budget. The APK uses the bootstrap app identifier and replaces that demo when installed on the same device.

The follow-up control suite is recorded in `Artifacts/TestResults/survey-controls-playmode.xml` (4 passed). The saved map scene and one-time generator both enable the survey input profile; geographic meshes were reused rather than regenerated.

Interactive follow-up evidence is in `Artifacts/Geodata/survey-yaw.json` and `Artifacts/Captures/gangwon-map-yaw.png`. Pipeline HTTP response errors occurred during Play/domain-reload requests; the raw Editor log was retained locally, the connection recovered, and those known tool errors were cleared from the Console before handoff. See the development guide. These errors were separate from the passing keyboard integration test and Android build.

The missing right-stick X/yaw binding is corrected after the shared map baseline. Android-specific controller instructions and a human Quest PR checklist are included in the follow-up. Configured bindings, synthetic controller events, a successful Android build, and actual headset operation are separate validation levels. The final passing controller suite is `Artifacts/TestResults/quest-controls-headless.xml` (5 passed); earlier fixture/debugging reports are not the final result. Directly constructing only the managed Touch class omitted the runtime XR descriptor layout, and a float delta was invalid for the bit-packed A control; the test now uses XR descriptor-based device creation and a correctly encoded state event. An intervening graphical batch run stalled before tests started and was terminated; the rerun used `-nographics -noaudio -job-worker-count 2`. This headless pass does not validate rendered output.

## Not implemented

Emergency scenarios, supply selection and handover, reviewed first-aid guidance, payload/battery simulation, validated drone physics, and a mission-ready geographic environment are not implemented. The geographic work is a bounded inspection prototype.

## Next milestones

1. Confirm the PR/`main` integration state and integrate the bootstrap if still pending; have another teammate follow the onboarding instructions from a fresh clone of the shared project branch.
2. Install the APKs on a borrowed Quest 3 and test tracking, controls, stereo rendering, readability, map memory/transition frame times, and comfort before expanding the geographic scope.
3. Establish a minimal end-to-end mission before increasing environment detail or simulation scope.
