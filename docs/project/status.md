# Current implementation and validation status

**Dec 14, 2026 · Steps 1 and 2 implemented and played on PC.** The next [development step](requirements-review.md#솔개마을-후속-작업) covers woodland refinement and integration. The InputOverlay APK passed build and package checks. The most recent Quest 3 playtest used FlightTraining, which predates the new menu and training. [Artifact provenance](#device-artifact-provenance) · [Headset checks](#preflight-and-flight-checks-requiring-a-headset)

## Current milestone

| Entry | Playable scope |
| --- | --- |
| `RescueMission` · Solgae exhibition | Use the room panel to set turning response, starting view, caption size and live input display, or start a fullscreen Tutorial. Follow the 119 briefing and the operations center indicators, choose a kit for the first resident using its purpose card, load both kits, run or skip the station check and complete two witnessed deliveries. The pilot searches for the shed and upper-road house using landmarks after entering the village. [Scenario](scenarios/mountain-dispatch.md) |
| `RescuePractice` · Inje exercises | Combine three choices each for dispatch, route and on-foot handover. Use a preset or rehearse a single stage. [Exercise guide](scenarios/README.md) |
| `Part2Flight` · independent Inje flight | Launch from the hospital, switch first/chase views, use compass and range on approach, and practise landing or retry. The default flight is 824 m. [Flight plan](part2-plan.md) |

[Training flow](part2-plan.md#training-flow) keeps both exercises outside the sortie clock, battery, results and attempt count. Tutorial teaches one action at a time on an empty drone. The loaded station check uses a live monitor and accepts the intermediate actions in any order. The input diagram appears in both. Select **Always** to include it in mission recordings.

The sortie starts at rest with both kits. The 240 s clock starts with deliberate climb input, continues through the first receipt and stops at final stable landing. Flight retry bypasses the station check. A full restart offers it again.

The observation map, primitive input demo and asset trial are separate development entries. [Scenes and controls](development.md#씬과-조작) · [Code and scene ownership](architecture.md)

## Validation

### Current build

Evidence paths are relative to ignored `Artifacts/Diagnostics/`. [PreflightTests](../../Assets/_AirBridge/Tests/PlayMode/PreflightTests.cs) exercise real bindings with simulated devices. [MountainMissionTests](../../Assets/_AirBridge/Tests/PlayMode/MountainMissionTests.cs) include scripted piloting and direct setup for batch runs. Neither simulates headset optics or performance.

| Scope | Observed result |
| --- | --- |
| Linux standalone | A team member play-tested the fullscreen InputOverlay demo and deferred minor polish. The 3072 × 1920 launch and menu were verified separately. See `tutorial-overlay/linux.log`, `player.sha256` and `pc-start.png`. The existing URP warning for `Camera.stereoTargetEye` remains. |
| Tutorial and station | In `tutorial-overlay/`, `TouchTutorial` passed in `split.xml`. The remaining three cases passed in `handoff.xml`. Both input paths covered held input during narration, correction and hints, chase view, braking, the gate, radio, return, two-stage descent, crash retry and menu return. Station tests covered skip cancellation, braking through contact, free-order actions, time and charge isolation, deliberate liftoff and sortie retry. |
| Input overlay | Keyboard and virtual Touch checks covered the setting, labels, rendered mesh and placement on the HUD or station monitor. Mono captures show prompts, actual input and correction. `tutorial-overlay/smoke.xml` covers dispatch, loading and flight coaching. Native stereo and recording checks remain open. |

### Earlier evidence still relevant to the current build

| Scope | Evidence and limits |
| --- | --- |
| Village and dispatch | Desktop Play Mode checked the call, wrong-choice feedback, loading and authored sites after the plot and audio changes. The eight lane dwellings passed ground and yard-clearance checks. Four recordings were regenerated with the full village name. See `solgae-village-detail/playmode-final.xml`. |
| Loading cue | In the Editor, the desktop reticle highlighted the aircraft with each kit and cleared after both loads. The batch test called the scenario method to load. Simulated Touch checked empty hands, pointing away, reacquiring the target and trigger loading. See `loading-outline/load.xml` and captures in that folder. |
| Woodland | The Editor counted 11,569 trees in 100 background patches, 6,892 outside the central 800 m square. Checked root height, site exclusions, corridor waypoints, fewer distant vertices and no new colliders. Captures cover launch, pass, village approach, overhead and slope views. Some slopes still look bare. See `solgae-preflight/views3.xml`. |
| Departure and delivery · before the overlay | In `solgae-training/legs.xml`, both `FlyThePassSearchLandAndWitnessReceipt` and `QuestPresentationFliesBothStops` passed after the station skip. They cover waiting for a fresh lift, both receipts, relaunch, final metrics and replay. Bird, wire, hard-landing and retry checks passed. The separate Touch handoff, skip, lever motion, retry and long-reset test passed in `finalchecks.xml` after waiting for the brake lever to settle before sampling neutral. |
| Dispatch and orbit | Desktop and simulated Touch tests checked the hidden prompt, fresh input, advancing white ring and `SKIP`, cancellation, completion and replay with one kit loaded. Both tested orbit controls, framing and stick recovery. Offscreen renders show the prompt below captions in both layouts. See `solgae-horizon-skip/playmode.xml`. |
| Flight instruments | Desktop and simulated head poses checked the world-level zero row, head tilt, orbit, offscreen clearing, airframe readings and the return arrow. Instrument checks and camera captures passed in `solgae-horizon-skip/orbit.xml`. A local probe used a camera canvas for desktop captures. |
| Lens | `LensSamplesOnceForBothEyesAndClearsAfterRain` passed for the full-lens effect in `solgae-orbit-dispatch/playmode.xml`. Only the lens case from that run is cited here. Captures from `solgae-horizon-skip/orbit.xml` show rain behind instruments on both rigs. Native stereo and frame time remain open. |
| Independent entries · before the overlay | `solgae-training/initial.xml` covers Inje keyboard and Touch controls and all 27 practice combinations. `legs.xml` checks accepted contact, impact failure and the intermediate deadline. Pose stabilization passed in `finalchecks.xml`. Inje flight-only start and retry passed in `inje.xml` after the test waited for the additive scene. The graphical walk-and-click path remains a separate check. |
| Flight coaching and load · Dec 11 | On Quest 3 the operator verified the lift, brake and first-yard precision cues, heavier departure and quicker response after unloading in [FlightTraining](#device-artifact-provenance). Linux play also confirmed heavier handling. Separate 70% input probes after 1 s gave upward speeds of 1.64 and 1.99 m/s and forward speeds of 2.57 and 3.62 m/s at 1.50 and 1.14 kg respectively. See `solgae-flight-training/`. |
| Selection and results · Dec 11 | Linux players were reviewed. Play Mode checked off-axis pickup, supply cards and tracking loss with simulated Touch, and tested failure advice for birds, wires, hard landing and timeout. Both touchdown speeds, frozen time and charge during the final receipt, and reset were checked in the Editor. See `solgae-dispatch-selection/` and `solgae-mission-results/`. |
| Instruments, pickups and crash view · Dec 8 | Quest play covered the heading-anchored ladder, pickup outlines and crash view. The later independent mouse look, roll and recenter controls were checked on Linux. Synthetic HMD and Touch tests covered nose projection, tracking loss, grip clearance, paired controllers and retry. See `solgae-pc-view-parity/`, `solgae-pickup-outline/` and `solgae-failure-view/`. |
| Route and controller regression | Play Mode covered a missed low gate and return, bypass guidance, wind correction, edge clipping and fully offscreen hazards, retry, hold-to-reset, handset tracking loss and head posture at handoffs. See `solgae-road-guidance/`, `solgae-controls-polish/` and `solgae-gravity-handoffs/`. |
| Quest passthrough and casting | During one cable-free session Horizon OS reported passthrough, boundary proximity and tracking transitions while the app process remained alive. The initial trigger is unresolved. See `solgae-passthrough-recovery/`. A separate Linux browser cast was observed at 1280 × 720, 30 fps. [Troubleshooting](development.md#quest에서-실제-방이-보일-때) · [Recording](development.md#quest-시연-화면과-녹화) |
| Inje practice | At `b052261` the operator completed three Quest presets with audio and automation checked all 27 combinations. A later batch keyboard walkthrough could not acquire cursor lock. A graphical recheck remains open. |

### Device artifact provenance

These are local files under ignored `Artifacts/`. The current Linux executable is `Builds/RescueMission/Linux/AirBridge.x86_64`. Its build inputs are recorded in `Diagnostics/tutorial-overlay/input.sha256`. Versioned folders are separate from [standard build output](development.md#자동-테스트와-빌드). Match a shared APK by hash before attributing a play report to it.

| Solgae APK | SHA-256 | Scope and local path |
| --- | --- | --- |
| Tutorial and live controls · Dec 14 | `a05ccc77f08e7f2dd30a72639185d57528e7ed5075fa4e12d22dd76bd0d929f1` | ARM64 IL2CPP development build with local `OptimizeSize`. Verified APK signature, application ID, launch activity and OpenXR loader. No device run. `Builds/RescueMission/InputOverlay/Android/AirBridgeRescueMission.apk`. See `Diagnostics/tutorial-overlay/android.log` and `input.sha256`. |
| Earlier pad drill · Dec 14 | `a3588c7a45215b799c50de9d81e1425934773ec84ce853797bb8de163d3f3dbd` | The folder `Builds/RescueMission/Preflight/Android/` contains the old short drill. It lacks the in-mission check and input overlay. No device run. |
| Flight coaching and payload · Dec 11 | `f317bad50a75ee44e6138366b9ddf8cbbc227f807d4638c7774acf19fc797d9b` | Signed ARM64 IL2CPP build with runtime source matching `2892114`. Unity batch mode and local `OptimizeSize` code generation produced the APK. Installed hash matched. OpenXR reached primary stereo and `FOCUSED` with Touch on both hands. The wearer confirmed coaching and payload response. `Builds/RescueMission/FlightTraining/Android/AirBridgeRescueMission.apk`. [Headset checks](#preflight-and-flight-checks-requiring-a-headset) |
| Heading-anchored instruments · Dec 8 | `cc9f177f1ca7dc09a86abb55fb215ea6c1b259a48535844d8b58a2c568901c74` | A team member play-tested this Quest 3 demo with the heading-anchored ladder and pickup outlines. The clean installation matched the APK and reached OpenXR primary stereo and `FOCUSED`. This build predates the desktop free-look follow-up. `Builds/RescueMission/HeadingAnchoredHud/Android/AirBridgeRescueMission.apk`. |

### Preflight and flight checks requiring a headset

Match the InputOverlay APK hash before testing this revision. Rebuild and record a new hash if the runtime inputs change. [Installation and cable-free handoff](development.md#quest-검증-시점과-연결)

1. Check menu and sign alignment seated and standing. Aim at corners, try left X and compare both caption sizes and turn settings. Compare **Training only** with **Always** in the headset and a 16:9 recording. Check stick direction, trigger and grip strength, and spacing against the transmitter and captions.
2. Complete Tutorial. Hold a stick through a prompt, then release it. Check chase view, gate crossing, replay, nose guidance when looking away, the H and position dot when looking down, the precision cue and crash retry.
3. Check the white skip prompt below large captions. Cancel and complete a right-grip hold during the call, then replay with one kit loaded. Check shelf cards, the wrong first pick and monitor legibility. Fly the loaded check, replay dispatch and test the right grip both before and after contact. On a separate run skip on the ground. Verify the clock waits for a fresh climb. Compare first and chase views, the heading cue when looking away, camera comfort and Touch visibility through both receipts.
4. Confirm the amber markers and warning frames on the route. Check the new houses against the delivery clues. Finish both stops and read the results. On a separate run, deliberately hit the flock, inspect both hands near the ground and retry with A.
5. Try left trigger with right stick in chase view and verify neutral recovery, zero-line alignment while looking up or tilting the head, and steady aircraft pitch and roll readings while orbiting. Check lens alignment between eyes, weather warning and instrument readability. Measure sustained frame times, dropped frames and peak memory at launch, in rain, on slopes and on approach at the same refresh rate. Check tracking, casting and comfort in the assessment room.

## Next work

- **Step 3 · Woodland and integration.** Improve tree distribution and crown clearance on slopes. Preserve route visibility and both yards. Repeat the two deliveries and failure recovery on PC and Quest, including headset performance checks. [Current woodland and exclusions](geodata.md#solgae-mountain-exhibition-course)
- Rehearse the submission from a clean checkout and match the final APK and recordings to the build tested. [Course brief](../course/project.pdf)
- Freely selected inventory, load-dependent power use, battery depletion behavior and reviewed first-aid guidance remain outside the implemented sortie. [Open requirements](requirements-review.md#남아-있는-일)
