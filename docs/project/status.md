# AirBridge implementation and validation

**Solgae Village · 17 December 2026.** Flight Challenge is a post-submission addition. The team played the earlier Linux and standalone Quest 3 demos. The course APK matches the **TutorialHud** build tested before submission. The [Flight Challenge](#flight-challenge) APK has since launched on Quest 3. The [short demo](../../README.en.md#reading-the-flight-display) shows the Quest HUD in flight. Windows playback and on-device performance measurements remain unconfirmed.

[Controls and setup](development.md#구조-임무-데모) · [Build identity](#device-artifact-provenance) · [Quest checklist](#preflight-and-flight-checks-requiring-a-headset) · [Open requirements](requirements-review.md#남아-있는-일)

## Current milestone

**Open `RescueMission` for the exhibition.** The fixed scenario trains a 119 drone operator to select cargo, navigate a mountain pass and confirm two deliveries. Use the [feature checklist](requirements-review.md#솔개마을-후속-작업) to locate source and tests, the [runtime map](architecture.md#mountain-exhibition) to trace state changes and the [flight plan](part2-plan.md#acceptance-checks) to check expected behavior.

| Mission stage | What the operator can do |
| --- | --- |
| 1 · Dispatch and loading | Take the 119 call, use the shelf cards to choose the blanket, load both requested kits and take the pilot seat. Eligible objects glow orange. The aimed object turns green. |
| 2 · Flight | Complete or skip loaded training. Launch in first person by default. Follow the road, counter the gust, fly under the flock and bypass the power lines. Find the shed, land, release the blanket and relaunch. Find the waving resident on the upper road. |
| 3 · Final receipt | After a stable landing, watch the resident collect the medicine. Review delivery count, flight time, remaining battery and both touchdown speeds. |

**Training and timing.** **Flight Challenge** uses an empty aircraft for the Tutorial, then offers untimed Free Flight and a scored run to a single village bullseye. [Rules and transitions](part2-plan.md#flight-challenge) **Start Mission** runs the same 21 steps with both kits after boarding. Hold Space or right grip for 1.5 s before practice liftoff to skip. Both paths use the same controls, inertia and landing logic as delivery. Training costs no mission time, charge or attempts. The 240 s clock starts on a fresh climb command, includes the first receipt and stops at the second stable landing. [Lesson and retry rules](part2-plan.md#training-flow) · [Scenario](scenarios/mountain-dispatch.md)

**Other scenes.** `RescuePractice` combines three dispatches, three routes and three handovers in Inje. `Part2Flight` isolates flight on the default 824 m Inje route. The observation map, input prototype and asset trial are separate [development scenes](development.md#씬과-조작).

## Validation

### Flight Challenge

The local Linux player under `Artifacts/Builds/RescueMission/FlightChallenge/Linux/` includes both modes. It opened at the Solgae menu in one 3072 × 1920 fullscreen window. The SHA-256 of `AirBridge_Data/Managed/AirBridge.Runtime.dll` is `56fab45eaa74669db3087264595103b84b9e0b0c9fa0f5248e152ed2eba6716d`. The submitted Quest APK and earlier videos cover the delivery version only. The new game still needs a human balance check.

**Flight Challenge on Quest 3.** Unity 6000.3.24f1 built the updated gates and name entry in the isolated Android project (ARM64 IL2CPP, OptimizeSize). After clean installation, the on-device APK matched `Artifacts/Builds/RescueMission/FlightChallenge/Android/AirBridgeRescueMission.apk` (SHA-256 `aa4b208ef2870094b391d898ba324fa4e6cd2b18833d4d46679b1b5b8718caa0`). OpenXR reached `FOCUSED`. See local `Artifacts/Diagnostics/flight-challenge-quest/`.

Startup logged four missing `SphereCollider` errors when [TouchControlMotion](../../Assets/_AirBridge/VR/TouchControlMotion.cs) created the finger indicators. The code immediately discards those colliders. Check the indicators, actual Touch input, gameplay and saved names after an app restart on the headset.

**Gate and leaderboard update.** On Unity 6000.3.24f1 for Linux, two gate tests and ten input, scoring and regression tests passed (`Artifacts/Diagnostics/challenge-names/gate-check.xml` and `result-check.xml`). The tests check 25 m in both directions at all 16 sites, existing anonymous records, ties, name entry, deletion, saving, skipping, retry and delivery reset. PC and simulated Touch captures show a full board at 1920 × 1080. Physical pointing and headset comfort remain unverified.

**Initial game on Unity 6000.3.24f1, Linux.** Before the gate and leaderboard update, 61 distinct Play Mode tests passed across targeted runs. Local evidence is in `Artifacts/Diagnostics/challenge/`. Use `lesson.xml` (empty desktop Tutorial), `missionlesson2.xml` (loaded simulated Touch Tutorial), `regression.xml` (57 cases including both delivery handoffs), `polish.xml` and then `flight-run.xml`. The last two runs wrote complete Unity XML despite their command wrappers exiting early.

- Scripted keyboard and Touch inputs covered skips, lift, scoring, result choices and return to the other mode. The tests exercise a temporary local score key, reload and deletion. They use controlled poses for repeatable crossings, impacts, recovery and scoring boundaries. The desktop and simulated Touch captures exercise both HUD layouts at 1920 × 1080. The latter uses the earlier recording's optical center and focal length in a mono camera.
- A separate controller-driven run used continuous physics at 4× simulation speed. It reached the green ring by coasting (2.80 m). The pilot test then braked before descending and finished with 94 coins, 125.6 s, 0.36 m error and no crashes for 879 points. The landing rules did not change between runs. This verifies reachability. A visitor's score distribution remains unknown.

### Shared project check

**TutorialHud.** In an isolated Unity 6000.3.24f1 Linux Editor, 26 project tests and four local checks passed across targeted runs. For a new checkout, use the [shared Play Mode checks](development.md#솔개마을-pr-검증). The local evidence under `Artifacts/Diagnostics/quest-hud-layout/` uses the last result per case in `quick.xml`, `bounds.xml`, `lessons.xml`, `finalhud.xml`, `caption.xml` and `widecaption.xml`, in that order.

- The desktop standalone lesson ran with Off and the simulated Touch loaded lesson with Always. Both completed all 21 steps in real time (276 and 305 seconds). Other tests cover defaults, skip, retries, untracked hands and the switch to mission flight.
- The final panel adjustment changed only Quest text layout. The affected checks and Quest renders were repeated. Both caption sizes fit across 21 steps. The left panel sits 42 canvas units lower with an 8-unit gap above the instruments. Simulated 1920 × 1080 framing leaves more than 20 px below both controls.

**Earlier baseline.** A clean import of FramingHud's shared inputs passed 34 selected tests, including both deliveries, rain and woodland. See `solgae-framing-review/clean-pr.xml`. The [current PR filter](development.md#솔개마을-pr-검증) also covers the newer HUD checks.

### Tutorial navigation and stopping checks

Use the [Play Mode tests](development.md#자동-테스트와-빌드) to reproduce the checks. Evidence paths below refer to local `Artifacts/Diagnostics/` output. Simulated Touch tests exercise routing and mission state. Only a headset run can establish stereo readability, tracking and comfort.

- **Training.** Run the [21-step lesson](../../Assets/_AirBridge/Tests/PlayMode/PreflightTests.cs) in real time. Earlier runs covered all four combinations of input and load. The empty simulated Touch run in `solgae-auto-hud/` also completed with active braking. Nominal gate approaches cleared tree crowns by at least 12.48 m in `tutorial-navigation/`. Detours can leave that corridor.
- **HUD and controls.** At [1:47 in the submitted 1920 × 1080 recording](../images/solgae-hud.jpg), the heading tape, Touch diagram and transmitter all fit. This single delivery frame cannot establish comfort, stereo readability or margins throughout training. The earlier 239-frame measurement in `solgae-hud-framing/` used SpacingHud, before both controls moved down another 2.5°.
- **Receipts.** Earlier mono renders in `solgae-clarity/` covered both yards, landings near the edge, different approach headings, the wave and carry, and low hands partly hidden by soil. Check the ground boundary in both eyes.

**Active brake.** At about 5 m/s in straight, still-air Editor runs, the aircraft stopped in 4.9–5.1 m under braking versus 10.7 m on release (zero or two kits, `Diagnostics/solgae-brake/curve.log`). The updated marker uses the same physics. In `Artifacts/Diagnostics/solgae-auto-hud/`, `brake-sample.log` and `score.py` compare horizontal displacement after 200 simulation steps for 0, 0.36 and 0.50 kg payloads, including turns. Fit on 450 stops, the new estimate reduced mean horizontal error on 150 held-out stops from 0.252 m to 0.125 m and the 95th percentile from 0.613 m to 0.283 m. These simulated samples do not bound errors in play. Landing checks use actual motion.

### Woodland measurements

The benchmark in `Artifacts/Diagnostics/solgae-forest-final/` predates the expanded launch clearing. Replacing the uniform grid with stands raised tree-count variation across 50 m squares from 0.54 to 0.70 and the inner 28–55° slope count from 716 to 972. Mesh memory fell from 16.71 to 16.10 MiB. The near and far LODs share silhouettes. Low elm shoots can still intersect steep banks. [Placement rules](geodata.md#solgae-background-woodland)

Paired Editor renders at 1152 × 648 averaged 13.97 and 13.57 ms across view medians, including synchronous readback. Use these as historical desktop comparisons only. The current Quest frame time and peak memory remain unmeasured.

### Device artifact provenance

A clone includes the project inputs. [Build locally](development.md#자동-테스트와-빌드) or request a particular artifact from the team. A fresh build can have a different hash. Compare the installed APK with the chosen file since every demo shares an app ID.

- **Linux.** The team tested `Artifacts/Builds/RescueMission/Linux/AirBridge.x86_64` fullscreen at 3072 × 1920 with the stopping estimate. Runtime DLL SHA-256 `4649d0ed73d32a6aacff3aa5e96f5008320ff3f871e86790370d141e38442446`. See `solgae-auto-hud/`. The Quest layout changed afterward.
- **Quest 3.** `AirBridge_VR_Quest3.apk` is a byte-for-byte copy of `Artifacts/Builds/RescueMission/TutorialHud/Android/AirBridgeRescueMission.apk`. Its SHA-256 matches both the team's submission record and the device copy checked after clean installation in `quest-hud-layout/installed.sha256`.

```text
1d1c30f97fc59438e5936f5091f501ca1f7efb7e78e64fdaac949eff55790728  AirBridge_VR_Quest3.apk
```

The signed ARM64 IL2CPP development APK contains only `RescueMission`. OpenXR reached `FOCUSED` after launch. The isolated build used `OptimizeSize`. The [regular menu](development.md#자동-테스트와-빌드) writes to `Artifacts/Builds/RescueMission/Android/` with the project's code generation setting. See the [build comparison](workflow-profiling.md#quest-빌드-비교) for earlier variants.

Both [bundled notices](../../Assets/StreamingAssets/AirBridgeLicenses/) were present in the APK. The additional [Copernicus disclaimer](../../data/NOTICE.md#copernicus-worlddem-30) is in the repository only. Include it with any redistribution and review the [controller source notice](../../Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md).

The separate Inje exercise build at `b052261` completed three Quest presets with audio. The Inje desktop pointer-lock walkthrough still needs a graphical recheck. For the unresolved passthrough report and the tested Linux browser cast, see [headset troubleshooting](development.md#quest에서-실제-방이-보일-때) and [casting](development.md#quest-시연-화면과-녹화).

### Preflight and flight checks requiring a headset

Use the [cable-free handoff and feedback checklist](development.md#quest-검증-시점과-연결). Record the APK hash and which checks the wearer actually completed. Compare Training only with Off, Auto and Always. Check grip brightness, the first caption and the lower controls in both flights and a saved 16:9 crop.

1. Check menu reach seated and standing, captions and Smooth versus Snap 30° on foot. Compare Standard and Gentle in flight. Check phone volume, skip cancellation, replay and shelf selection.
2. Fly the empty Tutorial. Look away and return to the white marker without steering. Check the chase anchor and optional orbit. Release both axes. Accelerate to the chime and stop with right grip. Compare right-grip braking with releasing the stick. Check view comfort during both half-turns, narration timing, wrong inputs, the optional X retry and A after a crash.
3. Fly the loaded lesson through all three gates. Look behind and tilt your head. Check that the orange pointer remains readable, disappears on finding the frame and leaves aircraft turn guidance intact. Test a reverse crossing. Tap the right trigger once for the return order. Check for a single confirmation, compare the fixed dashed circle with the ground dot while braking, release the right grip and try a low hover or a direct gentle landing with the left grip. On another run skip before liftoff. Verify the chosen starting view, preserved head tilt and a fresh climb to start the clock.
4. Check forest transitions, rain in both eyes, hazards, search clues and both receipts. Approach each yard with left grip and partial or full right-stick descent. Check drift, abort a landing by climbing, then keep precision held through confirmation. Check that the first receipt restores the touchdown view and heading before relaunch. Ask about the wave, grip and carry. Test a failed sortie and retry with A.
5. In Flight Challenge, check both skips, both directions through the rear gate, the first-person coin trail and checkpoint recovery. On a top-five finish, check right-trigger typing, Delete, Save, Skip, and the transition to left-stick selection. Check the 16:9 crop and the headset separately.
6. Measure frame times, dropped frames and peak memory at a fixed refresh rate during launch, rain, slopes and approach. Check stereo readability, comfort, tracking and casting in the demonstration room.

## Next work

- For the [course handoff](evaluation.md), keep the submitted APK separate from any new Challenge build, verify room casting and check the [Windows archive](development.md#windows-보관본) on Windows. Keep the team's submission report separate from independent receipt confirmation.
- Use the [headset checklist](#preflight-and-flight-checks-requiring-a-headset) for changes affecting stereo layout, tracking, comfort or performance.
- Open scope includes free inventory selection, load-dependent energy use, battery depletion behavior and reviewed first-aid guidance. [Requirements and deferred proposals](requirements-review.md#남아-있는-일)
