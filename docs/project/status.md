# AirBridge implementation and validation

**Solgae Village · 15 December 2026.** The team played the Linux build and the SpacingHud APK. TutorialHud launched on Quest 3 and reached OpenXR `FOCUSED`. Check readability while wearing the headset and verify both controls in a saved 16:9 clip. Windows playback and the course submission remain unconfirmed.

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

### Shared project check

**TutorialHud.** In an isolated Unity 6000.3.24f1 Linux Editor, 26 project tests and four local checks passed across targeted runs. See `Artifacts/Diagnostics/quest-hud-layout/`. The first checks exposed a floating-point tolerance issue and a subsequent font-size check caught a cropped word. Use the last result per case in `quick.xml`, `bounds.xml`, `lessons.xml`, `finalhud.xml`, `caption.xml` and `widecaption.xml`, in that order.

- The desktop standalone lesson ran with Off and the simulated Touch loaded lesson with Always. Both completed all 21 steps in real time (276 and 305 seconds). Other tests cover defaults, skip, retries, untracked hands and the switch to mission flight.
- The final panel adjustment changed only Quest text layout. The affected checks and Quest renders were repeated. Both caption sizes fit across 21 steps. The left panel sits 42 canvas units lower with an 8-unit gap above the instruments. Simulated 1920 × 1080 framing leaves more than 20 px below both controls.

**Earlier baseline.** A clean import of FramingHud's shared inputs passed [34 selected tests](development.md#솔개마을-pr-검증), including both deliveries, rain and woodland. See `solgae-framing-review/clean-pr.xml`. The [standard build menu](development.md#자동-테스트와-빌드) runs independently of the local Editor helper used to select OptimizeSize.

### Tutorial navigation and stopping checks

Use the [Play Mode tests](development.md#자동-테스트와-빌드) to reproduce the checks. Evidence paths below refer to local `Artifacts/Diagnostics/` output. Simulated Touch tests exercise routing and mission state. Only a headset run can establish stereo readability, tracking and comfort.

- **Training.** Run the [21-step lesson](../../Assets/_AirBridge/Tests/PlayMode/PreflightTests.cs) in real time. Earlier runs covered all four combinations of input and load. The empty simulated Touch run in `solgae-auto-hud/` also completed with active braking. Nominal gate approaches cleared tree crowns by at least 12.48 m in `tutorial-navigation/`. Detours can leave that corridor.
- **HUD and controls.** The wearer found the corner text hard to read on SpacingHud. Across 239 flight frames of the supplied 1080p recording, the minimum bottom margins were 78 px under the input diagram and 94 px under the transmitter. Lowering both another 2.5° for FramingHud left about 25 px and 42 px in a **simulated** crop. See `solgae-hud-framing/` for the framing checks and `solgae-quest-spacing/` for grip and layout comparisons.
- **Receipts.** Earlier mono renders in `solgae-clarity/` covered both yards, landings near the edge, different approach headings, the wave and carry, and low hands partly hidden by soil. Check the ground boundary in both eyes.

**Active brake.** At about 5 m/s in straight, still-air Editor runs, the aircraft stopped in 4.9–5.1 m under braking versus 10.7 m on release (zero or two kits, `Diagnostics/solgae-brake/curve.log`). The updated marker uses the same physics. In `Artifacts/Diagnostics/solgae-auto-hud/`, `brake-sample.log` and `score.py` compare horizontal displacement after 200 simulation steps for 0, 0.36 and 0.50 kg payloads, including turns. Fit on 450 stops, the new estimate reduced mean horizontal error on 150 held-out stops from 0.252 m to 0.125 m and the 95th percentile from 0.613 m to 0.283 m. These simulated samples do not bound errors in play. Landing checks use actual motion.

### Woodland measurements

The benchmark in `Artifacts/Diagnostics/solgae-forest-final/` predates the expanded launch clearing. Replacing the uniform grid with stands raised tree-count variation across 50 m squares from 0.54 to 0.70 and the inner 28–55° slope count from 716 to 972. Mesh memory fell from 16.71 to 16.10 MiB. The near and far LODs share silhouettes. Low elm shoots can still intersect steep banks. [Placement rules](geodata.md#solgae-background-woodland)

Paired Editor renders at 1152 × 648 averaged 13.97 and 13.57 ms across view medians, including synchronous readback. Use these as historical desktop comparisons only. The current Quest frame time and peak memory remain unmeasured.

### Device artifact provenance

A clone includes the project inputs. [Build locally](development.md#자동-테스트와-빌드) or request a particular artifact from the team. A fresh build can have a different hash. Compare the installed APK with the chosen file since every demo shares an app ID.

- **Linux.** The team tested `Artifacts/Builds/RescueMission/Linux/AirBridge.x86_64` fullscreen at 3072 × 1920 with the stopping estimate. Runtime DLL SHA-256 `4649d0ed73d32a6aacff3aa5e96f5008320ff3f871e86790370d141e38442446`. See `solgae-auto-hud/`. The Quest layout changed afterward.
- **Quest 3.** The table identifies local ARM64 IL2CPP development builds with `OptimizeSize` under `Artifacts/Builds/RescueMission/<folder>/Android/AirBridgeRescueMission.apk`. The regular build menu uses `Artifacts/Builds/RescueMission/Android/` and the project's code generation setting.

| APK folder | SHA-256 | Evidence and limits |
| --- | --- | --- |
| TutorialHud | `1d1c30f97fc59438e5936f5091f501ca1f7efb7e78e64fdaac949eff55790728` | Verified signature, sole RescueMission scene, ARM64 IL2CPP, OpenXR loader, ZIP and both notices. Clean install, matching device hash and OpenXR `FOCUSED`. Wearer and recording checks pending. See `quest-hud-layout/`. |
| FramingHud | `844e2600fdc781227e9aae06da50a91ba056f04a3a4499501b17befad9e3cb90` | Verified APK signature, sole RescueMission scene, OpenXR loader and notices. Clean install, matching device hash and OpenXR `FOCUSED`. See `solgae-framing-quest/`. |
| SpacingHud | `8a53795eccd8009dc8490be47f374136e602f6eb8df4bc2ea272b84d4633a21b` | Last wearer comparison for heading, objective text and controller margins. See `solgae-spacing-quest/`. |
| AutoHud | `e48a34320c24497c8133d5a19dc563c05eff06452f51cfd7e38023f103f284f7` | Same source inputs as the tested Linux demo. OpenXR reached `FOCUSED`. See `solgae-auto-hud-quest/`. |

The separate Inje exercise build at `b052261` completed three Quest presets with audio. The Inje desktop pointer-lock walkthrough still needs a graphical recheck. For the unresolved passthrough report and the tested Linux browser cast, see [headset troubleshooting](development.md#quest에서-실제-방이-보일-때) and [casting](development.md#quest-시연-화면과-녹화).

### Preflight and flight checks requiring a headset

Use the [cable-free handoff and feedback checklist](development.md#quest-검증-시점과-연결). Record the APK hash and which checks the wearer actually completed. Compare Training only with Off, Auto and Always. Check grip brightness, the first caption and the lower controls in both flights and a saved 16:9 crop.

1. Check menu reach seated and standing, captions and Smooth versus Snap 30° on foot. Compare Standard and Gentle in flight. Check phone volume, skip cancellation, replay and shelf selection.
2. Fly the empty Tutorial. Look away and return to the white marker without steering. Check the chase anchor and optional orbit. Release both axes. Accelerate to the chime and stop with right grip. Compare right-grip braking with releasing the stick. Check view comfort during both half-turns, narration timing, wrong inputs, the optional X retry and A after a crash.
3. Fly the loaded lesson through all three gates. Look behind and tilt your head. Check that the orange pointer remains readable, disappears on finding the frame and leaves aircraft turn guidance intact. Test a reverse crossing. Tap the right trigger once for the return order. Check for a single confirmation, compare the fixed dashed circle with the ground dot while braking, release the right grip and try a low hover or a direct gentle landing with the left grip. On another run skip before liftoff. Verify the chosen starting view, preserved head tilt and a fresh climb to start the clock.
4. Check forest transitions, rain in both eyes, hazards, search clues and both receipts. Approach each yard with left grip and partial or full right-stick descent. Check drift, abort a landing by climbing, then keep precision held through confirmation. Check that the first receipt restores the touchdown view and heading before relaunch. Ask about the wave, grip and carry. Test a failed sortie and retry with A.
5. Measure frame times, dropped frames and peak memory at a fixed refresh rate during launch, rain, slopes and approach. Check stereo readability, comfort, tracking and casting in the demonstration room.

## Next work

- Check the fixed Tutorial panel, shared lower controls and the default handoff to diagram-free flight using the [headset checklist](#preflight-and-flight-checks-requiring-a-headset). Identify the submitted APK by hash and use it on the exhibition headset.
- Prepare and test the [Windows archive](development.md#windows-보관본) from the same source. The verified desktop executable is for Linux. A Windows build and run have yet to be confirmed.
- Track the [graded submission, separate slide delivery and booth rehearsal](evaluation.md). Verify that the video and report describe the submitted build. Neither a local build nor a successful installation proves submission.
- Open scope includes free inventory selection, load-dependent energy use, battery depletion behavior and reviewed first-aid guidance. [Requirements and deferred proposals](requirements-review.md#남아-있는-일)
