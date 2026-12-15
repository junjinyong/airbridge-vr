# AirBridge implementation and validation

**15 December 2026 · Solgae braking and approach guidance.** The operator confirmed playing the fullscreen Linux build with active braking, a dashed stopping estimate and revised radio and landing cues. The last physical Quest 3 check used **TutorialNavigation**. New Touch results are simulated.

[Controls and setup](development.md#구조-임무-데모) · [Build identity](#device-artifact-provenance) · [Quest checklist](#preflight-and-flight-checks-requiring-a-headset) · [Open requirements](requirements-review.md#남아-있는-일)

## Current milestone

**Open `RescueMission` for the Solgae Village exhibition.** The fixed scenario trains a 119 drone operator to select cargo, navigate a mountain pass and confirm two deliveries. See the [feature checklist](requirements-review.md#솔개마을-후속-작업) for implementation coverage. The wider proposal still has [open work](#next-work).

| Mission stage | What the operator can do |
| --- | --- |
| 1 · Dispatch and loading | Take the 119 call, use the shelf cards to choose the blanket, load both requested kits and take the pilot seat. Eligible objects glow orange. The aimed object turns green. |
| 2 · Flight | Complete or skip loaded training. Launch in first person by default. Follow the road, counter the gust, fly under the flock and bypass the power lines. Find the shed, land, release the blanket and relaunch. Find the waving resident on the upper road. |
| 3 · Final receipt | After a stable landing, watch the resident collect the medicine. Review delivery count, flight time, remaining battery and both touchdown speeds. |

**Training and timing.** Menu **Tutorial** flies empty and returns to the menu. **Start Mission** runs the same 21 steps with both kits after boarding. Hold Space or right grip for 1.5 s before practice liftoff to skip. Both paths use the same controls, inertia and landing logic as delivery. Training costs no mission time, charge or attempts. The 240 s clock starts on a fresh climb command, includes the first receipt and stops at the second stable landing. [Lesson and retry rules](part2-plan.md#training-flow) · [Scenario](scenarios/mountain-dispatch.md)

**Other scenes.** `RescuePractice` combines three dispatches, three routes and three handovers in Inje. `Part2Flight` isolates flight on the default 824 m Inje route. The observation map, input prototype and asset trial are separate [development scenes](development.md#씬과-조작).

## Validation

### Interaction, HUD and receipt checks

The following Linux Editor [Play Mode tests](development.md#자동-테스트와-빌드) cover the presentation baseline **before active braking**. The 31 distinct passes and local captures are under `Artifacts/Diagnostics/solgae-clarity/`. See [stopping checks](#tutorial-navigation-and-stopping-checks) for the newer tests.

| Scope | Evidence |
| --- | --- |
| [Mission regression](../../Assets/_AirBridge/Tests/PlayMode/MountainMissionTests.cs) | 26/26 passed in an isolated copy (`regression.xml`). The 16 mission tests cover dispatch, both deliveries with desktop and simulated Touch, relaunch, payload, braking, weather hazards, retries and reset. Eight [navigation tests](../../Assets/_AirBridge/Tests/PlayMode/TrainingNavigationTests.cs) and the woodland and rain checks also passed. |
| [Training](../../Assets/_AirBridge/Tests/PlayMode/PreflightTests.cs) | At the interface milestone, the empty desktop and loaded simulated Touch runs both completed the 21-step lesson in real time (`tutorial3.xml`). They cover settings, input display, handoff and clock isolation. |
| [Controls and presentation](../../Assets/_AirBridge/Tests/PlayMode/SolgaePresentationTests.cs) | Eye-pivot turns at 30 and 90 steps per second, snap release, both palm frames and desktop instrument clearance passed. Inspected the centered transmitter in both views, departure HUD and the Touch diagram. After a narrow-window spacing adjustment, rechecked desktop and Touch coaching and captured 16:9, 16:10 and 4:3 layouts (`finishchecks.xml`, `wide.xml`). |
| Tracking and receipt visuals | Inspected both yards from above and near the ground, including partially and fully hidden hands, offset camera samples and an opaque blocker. Both handovers completed at center and near the edge with different headings. Inspected close, side, approach and carry views (`refine.xml`, `finishchecks.xml`). These are mono renders. |
| Cost probe | After warm-up, 500 steady and 500 changed aim calls and 30 below-ground hand submissions measured zero managed bytes on the calling thread. Mean submission time was 22 µs in this Editor run (`cost.log`). This excludes GPU work, headset rendering and the rest of the frame. |

### Tutorial navigation and stopping checks

Run the full lesson in real time to keep physics, speech and recovery synchronized. Earlier tests covered all four combinations of platform and load. The nominal practice legs had at least 12.48 m horizontal clearance to tree crowns (`Artifacts/Diagnostics/tutorial-navigation/`). Free detours can leave that corridor.

**Coaching regression.** In `Artifacts/Diagnostics/solgae-brake/`, 15 distinct project tests passed across `focus.xml`, `edge.xml`, `touch.xml` and `landing.xml`, counting the latest result per test. Register virtual keyboards before scene load. Checks cover holding T through playback, tapping it again during confirmation, right versus left grip, low hover and ring exit. The loaded simulated Touch run passed all 21 steps before final refinements to the stationary cue, brake release and immediate descent. The last four landing tests include desktop Space → Q → Shift + Q without waiting for the next briefing, simulated low-hover recovery, early gentle contact and hard contact. See [navigation tests](../../Assets/_AirBridge/Tests/PlayMode/TrainingNavigationTests.cs) and [Touch bindings](../../Assets/_AirBridge/Tests/PlayMode/FlightQuestTests.cs). Desktop and simulated headset renders show the ground dot, estimated stop and confirmation with the replay cue cleared. Look down in chase view to see the ground markers.

**Active brake.** In Linux Editor probes in `Artifacts/Diagnostics/solgae-brake/curve.log`, straight runs accelerating through about 5 m/s took 4.9–5.1 m to stop under braking versus 10.7 m on release with no wind (zero or two kits). The dashed estimate was fitted to 168 straight and diagonal samples across three loads. Its mean absolute along-track error on those same samples was 0.085 m, maximum 0.43 m. These figures do not establish accuracy on arbitrary manoeuvres. The estimate never changes landing eligibility.

**Coast regression.** `NeutralStopPreservesCoastWithoutReversing` checks that a loaded aircraft still coasts after 5 s of full forward input, then settles without reversing out of the ring.

### Woodland measurements

The benchmark in `Artifacts/Diagnostics/solgae-forest-final/` predates the expanded launch clearing. Replacing the uniform grid with stands raised tree-count variation across 50 m squares from 0.54 to 0.70 and the inner 28–55° slope count from 716 to 972. Mesh memory fell from 16.71 to 16.10 MiB. The near and far LODs share silhouettes. Low elm shoots can still intersect steep banks. [Placement rules](geodata.md#solgae-background-woodland)

Paired Editor renders at 1152 × 648 averaged 13.97 and 13.57 ms across view medians, including synchronous readback. Use these as historical desktop comparisons only. The current Quest frame time and peak memory remain unmeasured.

### Device artifact provenance

Builds, diagnostics and hashes refer to the team's local `Artifacts/` directory. A clone contains the project inputs. [Build locally](development.md#자동-테스트와-빌드) or obtain the exact package from the team. Check its SHA-256 before applying a test report, since the demo packages share one app ID. A fresh build can have a different hash.

- Linux Player — `Builds/RescueMission/Linux/AirBridge.x86_64`. Verified a single 3072 × 1920 fullscreen window and the Solgae Village menu. The operator confirmed PC play without reporting individual test results. Runtime DLL SHA-256 `95ab0ab3e7a6422f74dc61195aa09b2aa767ece172fccf95cb9c39628217fbf9`. See `player.sha256`, `input.sha256`, `window.txt` and `menu.jpg` in `Diagnostics/solgae-brake/`.
- Quest — the versioned builds below use `Builds/RescueMission/<folder>/Android/AirBridgeRescueMission.apk`. The regular build menu writes to `Builds/RescueMission/Android/`.

| APK folder | SHA-256 | Evidence and limits |
| --- | --- | --- |
| TutorialNavigation | `57d273b26638b2e5dd96b14e2d614ca488383af9f6853e193cb62ab44b2929dc` | ARM64 IL2CPP development build with local `OptimizeSize` from the prior Tutorial Navigation inputs. Predates the presentation and active braking changes. Verified signature, activity, scene, OpenXR loader and notices. Clean-installed on Quest 3, matched the installed APK hash and confirmed OpenXR `FOCUSED`. See `Diagnostics/tutorial-navigation-quest/`. |
| TutorialPace | `010d8ddcf7fea9d4b24424af4644218d81fa832392d5697528be1a8044d3c188` | Quest 3, `42ac561`. OpenXR reached `FOCUSED` with both Touch devices. The wearer reported a level chase view and sliding near the ground on this older build. Check those symptoms when comparing camera and landing changes. |
| FlightTraining | `f317bad50a75ee44e6138366b9ddf8cbbc227f807d4638c7774acf19fc797d9b` | Quest 3, `2892114`. Confirmed heavier handling with both kits and faster response after unloading. Braking is now taught during training. |
| HeadingAnchoredHud | `cc9f177f1ca7dc09a86abb55fb215ea6c1b259a48535844d8b58a2c568901c74` | Earlier Quest check of the nose-aligned horizon, pickup outlines and crash controls. Predates the current orbit and launch site. |

The separate Inje exercise build at `b052261` completed three Quest presets with audio. The Inje desktop pointer-lock walkthrough still needs a graphical recheck. For the unresolved passthrough report and the tested Linux browser cast, see [headset troubleshooting](development.md#quest에서-실제-방이-보일-때) and [casting](development.md#quest-시연-화면과-녹화).

### Preflight and flight checks requiring a headset

Use the [cable-free handoff and feedback checklist](development.md#quest-검증-시점과-연결). Record the APK hash and individual results. Ask the wearer how Smooth turns feel after stepping off center, whether the hands remain easy to read where they cross the soil, and whether the input diagram fits in the saved 16:9 video.

1. Check menu reach seated and standing, captions and Smooth versus Snap 30° on foot. Compare Standard and Gentle in flight. Check phone volume, skip cancellation, replay and shelf selection.
2. Fly the empty Tutorial. Look away and return to the white marker without steering. Check the chase anchor and optional orbit. Release both axes. Accelerate to the chime and stop with right grip. Compare right-grip braking with releasing the stick. Check view comfort during both half-turns, narration timing, wrong inputs, the optional X retry and A after a crash.
3. Fly the loaded lesson through all three gates. Look behind and tilt your head. Check that the orange pointer remains readable, disappears on finding the frame and leaves aircraft turn guidance intact. Test a reverse crossing. Tap the right trigger once for the return order. Check for a single confirmation, look down at the dashed estimate, brake, release the right grip and try a low hover or a direct gentle landing with the left grip. On another run skip before liftoff. Verify the chosen starting view, preserved head tilt and a fresh climb to start the clock.
4. Check forest transitions, rain in both eyes, hazards, search clues and both receipts. Approach each yard with left grip and partial or full right-stick descent. Check drift, abort a landing by climbing, then keep precision held through confirmation. Check that the first receipt restores the touchdown view and heading before relaunch. Ask about the wave, grip and carry. Test a failed sortie and retry with A.
5. Measure frame times, dropped frames and peak memory at a fixed refresh rate during launch, rain, slopes and approach. Check stereo readability, comfort, tracking and casting in the demonstration room.

## Next work

- Build a new APK and check it on Quest 3 using the [headset checklist](#preflight-and-flight-checks-requiring-a-headset). Record comfort, stereo readability and performance during a full rehearsal.
- Rehearse from a clean checkout. Match the submission APK and recordings to the tested build. [Course brief](../course/project.pdf)
- Open scope includes free inventory selection, load-dependent energy use, battery depletion behavior and reviewed first-aid guidance. [Requirements and deferred proposals](requirements-review.md#남아-있는-일)
