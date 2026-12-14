# Current implementation and validation status

**Current build · Dec 14, 2026.** The Preflight build adds the room menu, an optional pad drill, early Solgae Village calls, eight houses and background woodland. It was checked in the Editor and built for Linux and Android. **The most recent headset play report covers the earlier FlightTraining build.** [APK identifiers](#device-artifact-provenance) · [Open headset checks](#preflight-and-flight-checks-requiring-a-headset)

## Current milestone

| Entry | Playable scope |
| --- | --- |
| `RescueMission` · Solgae exhibition | Use the room panel to set turning response, first/chase view and caption size, or practise on the pad. Follow the 119 briefing and the operations center indicators, choose a kit for the first resident using its purpose card, load the two kits and complete two witnessed deliveries. The pilot searches for the shed and upper-road house using landmarks after entering the village. [Scenario](scenarios/mountain-dispatch.md) |
| `RescuePractice` · Inje exercises | Combine three choices each for dispatch, route and on-foot handover. Use a preset or rehearse a single stage. [Exercise guide](scenarios/README.md) |
| `Part2Flight` · independent Inje flight | Launch from the hospital, switch first/chase views, use compass and range on approach, and practise landing or retry. The default flight is 824 m. [Flight plan](part2-plan.md) |

In Solgae, `Practice` returns to the menu. The live monitor previews the launch. Arming switches to the aircraft and starts the 240 s clock. During flight the HUD cues lift, braking and precision descent. The clock includes the first pickup and stops at the final stable landing. The planned Tutorial and in-mission Pre-flight Check are separate follow-up work. [Flight checks](part2-plan.md#acceptance-checks) · [Accepted next steps](requirements-review.md#솔개마을-후속-작업)

The observation map, primitive input demo and asset trial are separate development entries. [Scenes and controls](development.md#씬과-조작) · [Code and scene ownership](architecture.md)

## Validation

### Current build

Evidence paths below are relative to local `Artifacts/Diagnostics/`. See [PreflightTests](../../Assets/_AirBridge/Tests/PlayMode/PreflightTests.cs) and [MountainMissionTests](../../Assets/_AirBridge/Tests/PlayMode/MountainMissionTests.cs) for repeatable checks.

| Scope | Observed result |
| --- | --- |
| Village and dispatch | Desktop Play Mode checked the call, wrong-choice feedback, loading and authored sites after the plot and audio changes. The eight lane dwellings passed ground and yard-clearance checks. Four recordings were regenerated with the full village name. See `solgae-village-detail/playmode-final.xml`. |
| Menu and pad drill | Mouse and simulated Touch changed all three settings and started practice. The tests checked the stationary panel, 60% yaw input, chase view and large caption size setting. Lift, brake, precision descent and stable landing returned to the menu with no kits, receipts, attempts or elapsed time. Early exit, pointer start and Enter or left X also passed. See `solgae-preflight/views2.xml`. |
| Woodland | The Editor counted 11,569 trees in 100 background patches, 6,892 outside the central 800 m square. Checked root height, site exclusions, corridor waypoints, fewer distant vertices and no new colliders. Captures cover launch, pass, village approach, overhead and slope views. Some slopes still look bare. See `solgae-preflight/views3.xml`. |
| Two deliveries and retry | A scripted pilot flew both legs in desktop and simulated Quest views, including both receipts, E or simulated right-stick relaunch, results and replay. Batch tests connect the station directly. Coaching and simulated right A retry passed. Of seven cases in `solgae-preflight/missions.xml`, six passed. The desktop R retry in `HintReplaysAsTextAndDeadlineContinues` failed, then passed alone after the test bound the virtual keyboard before the tap (`desktopRetry.xml`). |
| Players | Linux opened fullscreen at 3072 × 1920 with the room menu. The operator reported sluggish turning and visible repetition in the forest and rain. Android passed offline package checks. The station preview sets `allowXRRendering = false` and still logs a URP warning for `stereoTargetEye`. |

### Earlier evidence still relevant to the current build

| Scope | Evidence and limits |
| --- | --- |
| Flight coaching and load · Dec 11 | On Quest 3 the operator verified the lift, brake and first-yard precision cues, heavier departure and quicker response after unloading in [FlightTraining](#device-artifact-provenance). Linux play also confirmed heavier handling. Separate 70% input probes after 1 s gave upward speeds of 1.64 and 1.99 m/s and forward speeds of 2.57 and 3.62 m/s at 1.50 and 1.14 kg respectively. See `solgae-flight-training/`. |
| Selection and results · Dec 11 | Linux players were reviewed. Play Mode checked off-axis pickup, supply cards and tracking loss with simulated Touch, and tested failure advice for birds, wires, hard landing and timeout. Both touchdown speeds, frozen time and charge during the final receipt, and reset were checked in the Editor. See `solgae-dispatch-selection/` and `solgae-mission-results/`. |
| Instruments, pickups and crash view · Dec 8 | Quest play covered the heading-anchored ladder, pickup outlines and crash view. The later independent mouse look, roll and recenter controls were checked on Linux. Synthetic HMD and Touch tests covered nose projection, tracking loss, grip clearance, paired controllers and retry. See `solgae-pc-view-parity/`, `solgae-pickup-outline/` and `solgae-failure-view/`. |
| Route and controller regression | Play Mode covered a missed low gate and return, bypass guidance, wind correction, edge clipping and fully offscreen hazards, retry, hold-to-reset, handset tracking loss and head posture at handoffs. See `solgae-road-guidance/`, `solgae-controls-polish/` and `solgae-gravity-handoffs/`. |
| Quest passthrough and casting | During one cable-free session Horizon OS reported passthrough, boundary proximity and tracking transitions while the app process remained alive. The initial trigger is unresolved. See `solgae-passthrough-recovery/`. A separate Linux browser cast was observed at 1280 × 720, 30 fps. [Troubleshooting](development.md#quest에서-실제-방이-보일-때) · [Recording](development.md#quest-시연-화면과-녹화) |
| Inje practice | At `b052261` the operator completed three Quest presets with audio and automation checked all 27 combinations. A later batch keyboard walkthrough could not acquire cursor lock. A graphical recheck remains open. |

### Device artifact provenance

These are local files under ignored `Artifacts/`. The Preflight Linux executable is `Builds/RescueMission/Preflight/Linux/AirBridge.x86_64`. Versioned folders are separate from [standard build output](development.md#자동-테스트와-빌드). Match a shared APK by hash before attributing a play report to it.

| Solgae APK | SHA-256 | Scope and local path |
| --- | --- | --- |
| Solgae preflight and woodland · Dec 14 | `a3588c7a45215b799c50de9d81e1425934773ec84ce853797bb8de163d3f3dbd` | Signed ARM64 IL2CPP development build from the preflight working tree based on `32bff23`. The input manifest is `Diagnostics/solgae-preflight/final-inputs.sha256`. Verified package ID `edu.snu.airbridge.workflowdemo`, signature, launch activity and OpenXR loader. Built using local `OptimizeSize`. No headset install or wearer check. `Builds/RescueMission/Preflight/Android/AirBridgeRescueMission.apk`. [Device checks](#preflight-and-flight-checks-requiring-a-headset) |
| Flight coaching and payload · Dec 11 | `f317bad50a75ee44e6138366b9ddf8cbbc227f807d4638c7774acf19fc797d9b` | Signed ARM64 IL2CPP build with runtime source matching `2892114`. Unity batch mode and local `OptimizeSize` code generation produced the APK. Installed hash matched. OpenXR reached primary stereo and `FOCUSED` with Touch on both hands. The wearer confirmed coaching and payload response. `Builds/RescueMission/FlightTraining/Android/AirBridgeRescueMission.apk`. [Headset checks](#preflight-and-flight-checks-requiring-a-headset) |
| Heading-anchored instruments · Dec 8 | `cc9f177f1ca7dc09a86abb55fb215ea6c1b259a48535844d8b58a2c568901c74` | A team member play-tested this Quest 3 demo with the heading-anchored ladder and pickup outlines. The clean installation matched the APK and reached OpenXR primary stereo and `FOCUSED`. This build predates the desktop free-look follow-up. `Builds/RescueMission/HeadingAnchoredHud/Android/AirBridgeRescueMission.apk`. |

### Preflight and flight checks requiring a headset

Run these checks on the Dec 14 APK or record the replacement build and its hash. [Installation and cable-free handoff](development.md#quest-검증-시점과-연결)

1. Check the menu from seated and standing positions. Aim at the corners, try left X, compare both subtitle sizes and both turn settings, finish a pad drill and exit another with A.
2. Check the revised calls, shelf cards, mistaken first pick, loading and monitor legibility. Compare first and chase views, the heading cue when looking away, camera comfort and Touch visibility through both receipts.
3. Confirm the amber markers and warning frames on the route. Check the new houses against the delivery clues. Finish both stops and read the results. On a separate run, deliberately hit the flock, inspect both hands near the ground and retry with A.
4. Measure sustained frame times, dropped frames and peak memory at launch, in rain, across the slopes and on approach at the same refresh rate. Check tracking, casting readability and comfort in the assessment room.

## Next work

- Follow the [accepted work list](requirements-review.md#솔개마을-후속-작업) and keep current controls distinct from planned changes.
- Rehearse the submission from a clean checkout and match the final APK and recordings to the build tested. [Course brief](../course/project.pdf)
- Freely selected inventory, load-dependent power use, battery depletion behavior and reviewed first-aid guidance remain outside the implemented sortie. [Open requirements](requirements-review.md#남아-있는-일)
