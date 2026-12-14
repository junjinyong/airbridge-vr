# Current implementation and validation status

**Dec 14, 2026 · All three [Solgae development steps](requirements-review.md#솔개마을-후속-작업) are implemented.** The saved mission includes the new woodland and fullscreen Tutorial after loading. The last physical Quest 3 playtest used FlightTraining, which predates the current menu, training and woodland. [Builds](#device-artifact-provenance) · [Headset checks](#preflight-and-flight-checks-requiring-a-headset)

## Current milestone

| Entry | Playable scope |
| --- | --- |
| `RescueMission` · Solgae exhibition | Use the room panel to set turn response, starting view, caption size and input display, or start a fullscreen Tutorial. Follow the 119 briefing and the operations center indicators, choose a kit for the first resident using its purpose card, load both kits, complete or skip the fullscreen Tutorial before liftoff and make two witnessed deliveries. The pilot searches for the shed and upper-road house using landmarks after entering the village. [Scenario](scenarios/mountain-dispatch.md) |
| `RescuePractice` · Inje exercises | Combine three choices each for dispatch, route and on-foot handover. Use a preset or rehearse a single stage. [Exercise guide](scenarios/README.md) |
| `Part2Flight` · independent Inje flight | Launch from the hospital, switch first/chase views, use compass and range on approach, and practise landing or retry. The default flight is 824 m. [Flight plan](part2-plan.md) |

The [fullscreen Tutorial](part2-plan.md#training-flow) teaches one action at a time. Standalone practice starts empty and returns to the menu. The mission starts training with both kits. A fresh 1.5 s Space or right-grip hold skips it before practice liftoff. Training never consumes sortie time, battery or attempts. The input diagram is always on during training. Select **Always** to include it in mission recordings.

The sortie starts at rest with both kits. The 240 s clock starts with deliberate climb input, continues through the first receipt and stops at final stable landing. Flight retry bypasses the Tutorial. A full restart offers it again.

The observation map, primitive input demo and asset trial are separate development entries. [Scenes and controls](development.md#씬과-조작) · [Code and scene ownership](architecture.md)

## Validation

### Tutorial pacing and view control

Under `Artifacts/Diagnostics/tutorial-pace/`, `damping.xml` covers the desktop Tutorial and `approach.xml` covers the loaded Tutorial with synthetic Touch before the last contact adjustment. Each finished all 20 steps with one continuous hover over the pad, a downward check and a direct transition to descent. Training left the sortie clock and battery untouched. See `damping.csv` and `approach.csv` for transitions. The camera regression in `lessons.xml` also checked the independent flight scene.

Use real time for narration and physics. Accelerating only physics distorts the brake briefing. For the gate, slide into line before advancing as instructed. The older diagonal test pilot missed the gate from the new starting position.

Both layout tests in `confirm.xml` passed. Seven revised cues per device fit on two lines at both sizes. In the mono Quest preview, the introduction and camera cues auto-fit to the same font size in both modes. Check readability in stereo.

### Shared Solgae touchdown

At the last desktop landing, a tilted hull touched one edge first. The post-contact peak fell from 0.658 to 0.314 m/s with damping. The final run maintained contact with the motors off for the full 1.5 s. See `settle.csv` and `damped.csv` in `tutorial-pace/`. The same revision passed the desktop and synthetic Touch yard check including a deliberately aborted landing (`damping.xml`). The two deliveries, hard landing and bird and wire failures passed before the damping change (`landing.xml`).

The earlier four-site check in `Artifacts/Diagnostics/shared-touchdown/` compared the same precision input with and without cargo. In `match.xml` and `yards.xml`, the approach speeds just before contact were 0.2245 m/s with both kits in training and 0.2241 m/s at the first yard. Only training pauses for a cue at 2 m. Repeat the comparison on the headset.

### Earlier training coverage

Before the pacing update, keyboard and synthetic Touch tests in `Artifacts/Diagnostics/integrated-tutorial/mission.xml` verified ground skip, retry and timer isolation. A scripted desktop sortie reached both receipts. The `views.xml` and `layout.xml` checks covered stale input at handoff, the skip ring and coaching placement at 16:10 and 16:9. `Diagnostics/gate-script/gate.xml` covered the red hazard and orange gate narration, subtitle fit and control lockout.

### Woodland integration before the Tutorial change

Evidence is local under `Artifacts/Diagnostics/solgae-forest-final/`. [PreflightTests](../../Assets/_AirBridge/Tests/PlayMode/PreflightTests.cs) exercise game bindings with a keyboard and simulated Touch. [MountainMissionTests](../../Assets/_AirBridge/Tests/PlayMode/MountainMissionTests.cs) also use scripted flight and direct setup where batch mode lacks pointer lock. Physical controllers, stereo rendering and headset performance need a device run.

All **21 Play Mode tests passed** in `integration.xml` (929 s). The two classes above cover the following.

| Scope | Exercised in this run |
| --- | --- |
| Controls and training | Start menu, Standard and Gentle turns, input diagram and feedback, prompt lockout, free look and orbit. Standalone practice covered the gate, pad return and descent on desktop and simulated Touch. That run predates the loaded Tutorial. |
| Dispatch and deliveries | Call skip, cancellation and replay, wrong-kit feedback, loading, rain layer, payload response and both receipts including relaunch and results. The two scripted flight runs use the desktop and Quest presentation paths. |
| Failure and recovery | Missed checkpoint, bird, wire, hard landing, deadline, retry and full reset. A short R after timeout kept both kits and reset the clock. Holding R returned to the menu with no cargo or attempts. Simulated Touch tests covered right A and controller visibility. |

The Woodland Linux standalone launched fullscreen at 3072 × 1920 with the Solgae Village menu visible. See `linux.log` and `pc-start.png`. The current preview uses URP’s XR setting. The earlier `Camera.stereoTargetEye` warning did not recur in the new captures.

### Woodland measurements

The saved course retains its relief, farm plots, eight lane dwellings, both yards and obstacle colliders. [Placement rules](geodata.md#solgae-background-woodland) apply to decorative vegetation. The same seed produced identical tree records across two Editor runs. Variation in tree counts across 50 m squares rose from 0.54 to 0.70 (standard deviation divided by the mean). The site test casts against the actual relief and checks that silhouettes agree across LODs and the route stays clear.

| Editor measurement | Previous grid | Current stands |
| --- | ---: | ---: |
| Trees in 100 patches | 11,569 | 11,004 |
| Trees on inner slopes, 28–55° | 716 | 972 |
| Near / far triangles across all patches | 92,552 / 46,276 | 90,486 / 44,016 |
| Generated mesh memory | 16.71 MiB | 16.10 MiB |
| Median generation time, five warm runs | 65 ms | 112 ms |
| Estimated visible triangles, median of 24 views | 29,104 | 21,505 |

The inner sample covers X from −180 to 180 m and Z from −280 to 282 m. The near total includes 75 shrubs and 206 outcrops. A 16-direction probe found no terrain intrusion at 35% of pine height and 50% of elm height using a radius of 32% of uncropped width. Low elm shoots at the base can still intersect a bank. Compare `before/` and `stand3/` with `analyse.py`. Views 26–28 force each LOD or disable fog for inspection. Views 29–33 show active-flight guidance, the two gates and the village. The high map overview is excluded from timing.

`paired.xml` and `paired/stats.txt` compare alternating renders in one Linux Editor on Intel Iris Xe at 1152 × 648. Five timed samples per version and view gave mean per-view medians of 13.97 and 13.57 ms. Some views were slower. The timing includes synchronous pixel readback. Visible triangles are estimates from patch bounds and LOD thresholds. Neither measure establishes a Quest frame rate.

### Earlier evidence still relevant to the current build

| Scope | Evidence and limits |
| --- | --- |
| PC review | A team member played the fullscreen Tutorial and input overlay before the woodland change. Minor polish was deferred. See `tutorial-overlay/`. |
| Loading cue | In the Editor, the desktop reticle highlighted the aircraft with each kit and cleared after both loads. The batch test called the scenario method to load. Simulated Touch checked empty hands, pointing away, reacquiring the target and trigger loading. See `loading-outline/load.xml` and captures in that folder. |
| Camera, radio and rain | `solgae-horizon-skip/orbit.xml` and captures cover head tilt, the horizon, free look, offscreen clearing and rain behind instruments. `playmode.xml` and mono captures cover cancelling the hidden call skip and replaying with cargo. |
| Independent Inje entries | `solgae-training/initial.xml` covers keyboard and Touch controls and the 27 combinations. `legs.xml` checks contact, impact failure and deadlines. `inje.xml` covers flight-only start and retry. |
| Flight coaching and load · Dec 11 | On Quest 3 the operator verified the lift, brake and first-yard precision cues, heavier departure and quicker response after unloading in [FlightTraining](#device-artifact-provenance). Linux play also confirmed heavier handling. Separate 70% input probes after 1 s gave upward speeds of 1.64 and 1.99 m/s and forward speeds of 2.57 and 3.62 m/s at 1.50 and 1.14 kg respectively. See `solgae-flight-training/`. |
| Instruments, pickups and crash view · Dec 8 | Quest play covered the heading-anchored ladder, pickup outlines and crash view. The later independent mouse look, roll and recenter controls were checked on Linux. Synthetic HMD and Touch tests covered nose projection, tracking loss, grip clearance, paired controllers and retry. See `solgae-pc-view-parity/`, `solgae-pickup-outline/` and `solgae-failure-view/`. |
| Quest passthrough and casting | During one cable-free session Horizon OS reported passthrough, boundary proximity and tracking transitions while the app process remained alive. The initial trigger is unresolved. See `solgae-passthrough-recovery/`. A separate Linux browser cast was observed at 1280 × 720, 30 fps. [Troubleshooting](development.md#quest에서-실제-방이-보일-때) · [Recording](development.md#quest-시연-화면과-녹화) |
| Inje practice | At `b052261` the operator completed three Quest presets with audio. A later batch keyboard walkthrough could not acquire cursor lock. A graphical recheck remains open. |

### Device artifact provenance

These are local files under ignored `Artifacts/`. The Linux executable is `Builds/RescueMission/Linux/AirBridge.x86_64`. Both current builds use the project inputs in `Diagnostics/tutorial-pace/input.sha256`. The runtime DLL and scene hashes are in `player.sha256` in the same folder. Versioned folders are separate from [standard build output](development.md#자동-테스트와-빌드). Match a shared APK by hash before attributing a play report to it.

| Solgae APK | SHA-256 | Scope and local path |
| --- | --- | --- |
| **Tutorial Pace · Dec 14** | `010d8ddcf7fea9d4b24424af4644218d81fa832392d5697528be1a8044d3c188` | `Builds/RescueMission/TutorialPace/Android/AirBridgeRescueMission.apk`. ARM64 IL2CPP development build with local `OptimizeSize`. Verified signature, app ID, launch activity, scene, OpenXR loader and notices. No install or headset test. |
| Woodland · Dec 14 | `6a3cf819b41d1dd80536d343407fe1fd3b841273dbe5420c287e39d61b66c52c` | `Builds/RescueMission/Woodland/Android/AirBridgeRescueMission.apk`. ARM64 IL2CPP development build with local `OptimizeSize`. Verified signature, app ID, launch activity, OpenXR loader, scene data and updated notices. No install or physical test. See `Diagnostics/solgae-forest-final/android.log`. |
| Earlier input overlay · Dec 14 | `a05ccc77f08e7f2dd30a72639185d57528e7ed5075fa4e12d22dd76bd0d929f1` | `Builds/RescueMission/InputOverlay/Android/` contains the training and live controls with the older forest. No device run. |
| Flight coaching and payload · Dec 11 | `f317bad50a75ee44e6138366b9ddf8cbbc227f807d4638c7774acf19fc797d9b` | Signed ARM64 IL2CPP build with runtime source matching `2892114`. Unity batch mode and local `OptimizeSize` code generation produced the APK. Installed hash matched. OpenXR reached primary stereo and `FOCUSED` with Touch on both hands. The wearer confirmed coaching and payload response. `Builds/RescueMission/FlightTraining/Android/AirBridgeRescueMission.apk`. [Headset checks](#preflight-and-flight-checks-requiring-a-headset) |
| Heading-anchored instruments · Dec 8 | `cc9f177f1ca7dc09a86abb55fb215ea6c1b259a48535844d8b58a2c568901c74` | A team member play-tested this Quest 3 demo with the heading-anchored ladder and pickup outlines. The clean installation matched the APK and reached OpenXR primary stereo and `FOCUSED`. This build predates the desktop free-look follow-up. `Builds/RescueMission/HeadingAnchoredHud/Android/AirBridgeRescueMission.apk`. |

### Preflight and flight checks requiring a headset

Match the installed hash to the Tutorial Pace APK before testing. [Installation and cable-free handoff](development.md#quest-검증-시점과-연결)

1. Check menu and sign alignment seated and standing. Aim at corners, try left X and compare both caption sizes and turn settings. Compare **Training only** with **Always** in the headset and a 16:9 recording. Check stick direction, trigger and grip strength, and spacing against the transmitter and captions.
2. Look around during the introduction and check the nose stays on heading. Check the two longest captions during orientation and camera switching. Check stick release after narration, five seconds of movement in each direction and comfort during both half-turns. After the gate and replay, brake over the pad once. Look down at the dot and confirm the next cue is descent. Check touchdown with both inputs held and crash retry.
3. Check the white skip prompt below large captions. Cancel and complete a right-grip hold during the call, then replay with one kit loaded. Check shelf cards, the wrong first pick and monitor legibility. Fly the loaded Tutorial in fullscreen. Check the gate instructions, practice radio and braking. On a separate run cancel the right-grip hold, then skip before practice liftoff. Verify the clock waits for a fresh climb. Compare first and chase views, the heading cue when looking away, camera comfort and Touch visibility through both receipts.
4. Inspect the grove edges and LOD changes as you climb, bank and descend. Check for floating trees, clipped crowns and occluded warning frames or amber gates. Check the new houses against the delivery clues. Hold precision descent to touchdown in both yards. Check the stop against the loaded Tutorial, try climbing before confirmation, finish both stops and read the results. On a separate run, deliberately hit the flock, inspect both hands near the ground and retry with A.
5. Hold left trigger and raise and lower the chase camera with the right stick. Check neutral recovery, zero-line alignment while looking up or tilting the head, and steady aircraft pitch and roll readings while orbiting. Check lens alignment between eyes, weather warning and instrument readability. Measure sustained frame times, dropped frames and peak memory at launch, in rain, on slopes and on approach at the same refresh rate. Check tracking, casting and comfort in the assessment room.

## Next work

- Complete the [physical headset checks](#preflight-and-flight-checks-requiring-a-headset) and revisit deferred Tutorial and input overlay polish with the team.
- Rehearse the submission from a clean checkout and match the final APK and recordings to the build tested. [Course brief](../course/project.pdf)
- Freely selected inventory, load-dependent power use, battery depletion behavior and reviewed first-aid guidance remain outside the implemented sortie. [Open requirements](requirements-review.md#남아-있는-일)
