# AirBridge implementation and validation

**15 December 2026 · Tutorial Recovery.** A team member reviewed the current Linux demo. Desktop and simulated Touch runs each completed the two-stop exhibition mission in Play Mode. **Quest 3 validation is pending** for the new launch site, flight response and Tutorial. The last headset run used the earlier Tutorial Pace build.

[Controls and setup](development.md#구조-임무-데모) · [Build identity](#device-artifact-provenance) · [Quest checklist](#preflight-and-flight-checks-requiring-a-headset) · [Open requirements](requirements-review.md#남아-있는-일)

## Current milestone

**Open `RescueMission` for the Solgae Village exhibition.** The fixed scenario trains a 119 drone operator to select cargo, navigate a mountain pass and confirm two deliveries. The three [development milestones](requirements-review.md#솔개마을-후속-작업) are implemented. The wider proposal still has [open work](#next-work).

| Mission stage | What the operator can do |
| --- | --- |
| 1 · Dispatch and loading | Take the 119 call, identify the blanket from the shelf cards, load it and the specified sealed medicine kit, then take the pilot seat. |
| 2 · Flight | Complete or skip loaded training. Follow the road, counter the gust, fly under the flock and bypass the power lines. Find the shed, land, release the blanket and relaunch. Find the waving resident on the upper road. |
| 3 · Final receipt | After a stable landing, watch the resident collect the medicine. Review delivery count, flight time, remaining battery and both touchdown speeds. |

**Training and timing.** Menu **Tutorial** flies empty and returns to the menu. **Start Mission** runs the same 21 steps with both kits after boarding. Hold Space or right grip for 1.5 s before practice liftoff to skip. Both paths use the same controls, inertia and landing logic as delivery. Training costs no mission time, charge or attempts. The 240 s clock starts on a fresh climb command, includes the first receipt and stops at the second stable landing. [Lesson and retry rules](part2-plan.md#training-flow) · [Scenario](scenarios/mountain-dispatch.md)

**Other scenes.** `RescuePractice` combines three dispatches, three routes and three handovers in Inje. `Part2Flight` isolates flight on the default 824 m Inje route. The observation map, input prototype and asset trial are separate [development scenes](development.md#씬과-조작).

## Validation

### Tutorial recovery and flight response

The current Linux standalone opened fullscreen (3072 × 1920 window, 1920 × 1200 render viewport). The step-level evidence below comes from automated Unity checks. Evidence files are local under `Artifacts/Diagnostics/tutorial-recovery/`.

| Scope | Result |
| --- | --- |
| [Tutorial](../../Assets/_AirBridge/Tests/PlayMode/PreflightTests.cs) · `integrated.xml` | Six checks passed including the two full runs. Desktop completed empty training and returned to the menu. Simulated Touch completed loaded training, launched and retried. Both exercised narration lockout, wrong inputs, retained progress, stall help, checkpoint selection, three gates, replay, hover and sustained precision descent. |
| [Mission](../../Assets/_AirBridge/Tests/PlayMode/MountainMissionTests.cs) · `regression.xml` | Twelve checks passed in an isolated project with matching source and scene hashes. Scripted desktop and Touch presentations each completed both deliveries. Coverage included skip, weather, hazards, payload response, neutral braking, landing abort, retry and full reset. Some cases set up states directly where batch mode lacks pointer lock. |
| Field and camera | Moving the pad to Z −285 and the center to Z −305 left room for five-second movement drills. Both chase poses cleared the building at eight rim positions × 16 headings. Inspected four field directions, gates, approach, departure and two caption sizes in mono. [Placement and regeneration](geodata.md#solgae-mountain-exhibition-course) |
| Local diagnostic probes | Simulated Touch counted motion at ±14° and rejected ±17° in `extra.xml`. The original boundary probe started inside a hillside. The corrected run in `recovery.xml` started above terrain and passed boundary retry, all 21 checkpoint mappings in both views and six active route views. |

To repeat the two full runs, use the [Play Mode filters](development.md#자동-테스트와-빌드) `PreflightTests.DesktopTutorial` and `PreflightTests.TouchMissionTutorial`. Keep real time for the lesson because narration uses unscaled time. The mono render and numerical probes were local diagnostics. They are separate from the shared test classes.

**Flight comparison with `32bff23`.** With two kits and no wind, hold full forward for 5 s and release for 20 s. Both versions matched through 9.9 s, reaching 7.94 m/s at release and coasting 13.6 m in the next 5 s. The older aircraft then reversed 11.72 m. Clearing the accumulated braking error on each neutral axis near rest prevented reversal. The revised aircraft coasted another 1.14 m. Both precision descent runs from the same height reached contact at 3.70 s and confirmation at 5.20 s. See `comparison.txt` and the shared `NeutralStopPreservesCoastWithoutReversing` regression.

### Woodland measurements

The benchmark in `Artifacts/Diagnostics/solgae-forest-final/` predates the expanded launch clearing. Replacing the uniform grid with stands raised tree-count variation across 50 m squares from 0.54 to 0.70 and the inner 28–55° slope count from 716 to 972. Mesh memory fell from 16.71 to 16.10 MiB. The near and far LODs share silhouettes. Low elm shoots can still intersect steep banks. [Placement rules](geodata.md#solgae-background-woodland)

Paired Editor renders at 1152 × 648 averaged 13.97 and 13.57 ms across view medians, including synchronous readback. Use these as historical desktop comparisons only. The current Quest frame time and peak memory remain unmeasured.

### Device artifact provenance

Builds, diagnostics and hashes refer to the team's local `Artifacts/` directory. A clone contains the project inputs. [Build locally](development.md#자동-테스트와-빌드) or obtain the exact package from the team. Check its SHA-256 before applying a test report, since the demo packages share one app ID. A fresh build can have a different hash.

- Linux Player — `Builds/RescueMission/Linux/AirBridge.x86_64`. The current runtime assembly, scene and source manifests are `player.sha256` and `input.sha256` under `Diagnostics/tutorial-recovery/`.
- Quest — the versioned builds below use `Builds/RescueMission/<folder>/Android/AirBridgeRescueMission.apk`. The regular build menu writes to `Builds/RescueMission/Android/`.

| APK folder | SHA-256 | Evidence and limits |
| --- | --- | --- |
| **TutorialRecovery** | `a22bc127ef6f51f3c751c8c7b3555ecb416eafd4a05100b645260b8cad3eb0ea` | ARM64 IL2CPP development build with local `OptimizeSize`. Verified signature, activity, package, scene, OpenXR loader and notices. Awaiting installation and headset review. |
| TutorialPace | `010d8ddcf7fea9d4b24424af4644218d81fa832392d5697528be1a8044d3c188` | Quest 3, `42ac561`. OpenXR reached `FOCUSED` with both Touch devices. The wearer reported a level chase view and sliding close to the ground. The new camera and controller still need comparison on device. |
| FlightTraining | `f317bad50a75ee44e6138366b9ddf8cbbc227f807d4638c7774acf19fc797d9b` | Quest 3, `2892114`. Confirmed heavier handling with both kits and faster response after unloading. Braking is now taught during training. |
| HeadingAnchoredHud | `cc9f177f1ca7dc09a86abb55fb215ea6c1b259a48535844d8b58a2c568901c74` | Earlier Quest check of the nose-aligned horizon, pickup outlines and crash controls. Predates the current orbit and launch site. |

The separate Inje exercise build at `b052261` completed three Quest presets with audio. The desktop pointer-lock walkthrough still needs a graphical recheck. For the unresolved passthrough report and the tested Linux browser cast, see [headset troubleshooting](development.md#quest에서-실제-방이-보일-때) and [casting](development.md#quest-시연-화면과-녹화).

### Preflight and flight checks requiring a headset

Use the [cable-free handoff](development.md#quest-검증-시점과-연결) and record which APK ran.

1. Check menu reach and alignment seated and standing, caption sizes, both turn settings, input overlay and a 16:9 recording. Check phone volume, skip cancellation, replay and shelf selection.
2. Fly the empty Tutorial. Look around without steering, test the 8 m rear and 3.4 m high chase anchor, try orbit and release both axes. Check view comfort during both half-turns, narration timing, wrong inputs, the optional X retry and A after a crash.
3. Fly the loaded lesson through all three gates. Check first-person visibility, return to chase, pad alignment without bending the neck, the one-second hover and transition to precision descent. On another run skip before liftoff. Verify the chosen starting view, preserved head tilt and a fresh climb to start the clock.
4. Check forest transitions, rain in both eyes, hazards, search clues and both receipts. Approach each yard with left grip and partial or full right-stick descent. Check drift, abort a landing by climbing, then keep precision held through confirmation. Test a failed sortie and retry with A.
5. Measure frame times, dropped frames and peak memory at a fixed refresh rate during launch, rain, slopes and approach. Check stereo readability, comfort, tracking and casting in the demonstration room.

## Next work

- Complete the headset checks and review any remaining Tutorial and input overlay polish with the team.
- Rehearse from a clean checkout. Match the submission APK and recordings to the tested build. [Course brief](../course/project.pdf)
- Open scope includes free inventory selection, load-dependent energy use, battery depletion behavior and reviewed first-aid guidance. [Requirements and deferred proposals](requirements-review.md#남아-있는-일)
