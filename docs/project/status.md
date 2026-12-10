# Current implementation and validation status

Use this page to match checks to the source or APK tested. Git and GitHub record publication and merge state.

## Current milestone

| Entry | Playable scope |
| --- | --- |
| `RescueMission` · Solgae exhibition | Follow the 119 briefing and the operations center indicators, choose a kit for the first resident using its purpose card, load the two kits and complete two witnessed deliveries. The pilot searches for the shed and upper-road house using landmarks after entering the village. [Scenario](scenarios/mountain-dispatch.md) |
| `RescuePractice` · Inje exercises | Combine three choices each for dispatch, route and on-foot handover. Use a preset or rehearse a single stage. [Exercise guide](scenarios/README.md) |
| `Part2Flight` · independent Inje flight | Launch from the hospital, switch first/chase views, use compass and range on approach, and practise landing or retry. The default flight is 824 m. [Flight plan](part2-plan.md) |

The Solgae sortie clock allows 240 s from arming to the final stable landing. The red guide follows the road above the first ridge, through the recoverable low checkpoint below the flock, and then toward an upright 30 × 14 m bypass marker to the right of the wires. The second marker guides the detour. Western crosswind acts before the valley gate. The HUD prioritizes hazard text when a flock or wire alert is active. [Flight and landing checks](part2-plan.md#acceptance-checks)

The observation map, primitive input demo and asset trial are separate development entries. [Scenes and controls](development.md#씬과-조작) · [Code and scene ownership](architecture.md)

## Validation

| Scope | Evidence |
| --- | --- |
| Solgae dispatch selection · PC Editor, Linux Player and simulated Quest, Dec 11 | A Play Mode mouse run checked the call and shelf lights, rejected the wrong kit, loaded both kits and reached the console without arming. A simulated Touch run selected the handset with the head turned away, checked both supply cards and cleared them on tracking loss. A team member verified the fullscreen Linux demo from `Artifacts/Builds/RescueMission/DispatchSelection/Linux/`. The latest native Quest APK in the table predates these changes. Local evidence is in `Artifacts/Diagnostics/solgae-dispatch-selection/`. |
| Solgae flight HUD · Linux Player and Editor, Dec 8 | A team member play-tested `ViewParity/Linux`. The Play Mode regression exercised independent PC mouse look, camera roll and recentering, plus simulated Quest head turns, pitch and roll. It checked the heading-anchored ladder, offscreen nose arrow and aircraft readouts in both modes. Earlier regressions covered heading wrap, the ground-track cue and the translucent clock. Local build `Artifacts/Builds/RescueMission/ViewParity/Linux/` and evidence `Artifacts/Diagnostics/solgae-pc-view-parity/`. |
| Solgae passthrough · Quest 3, Dec 8 | After USB disconnect, Horizon OS reported passthrough, detected the headset at the stationary boundary edge and recorded mount and tracking transitions. AirBridge remained in the same process. The exact initial trigger is unresolved. The same view-projected HUD APK was clean-installed again and reached OpenXR primary stereo and `FOCUSED`. Recheck from a newly confirmed boundary. Local `Artifacts/Diagnostics/solgae-passthrough-recovery/`. |
| Solgae pickup outlines · Editor, Dec 8 | Synthetic right Touch input highlighted the handset while the head faced away. The outline cleared after pickup or tracking loss, switched between shelf kits and cleared on reset. Captures show the rendered handset and both kits. Local `Artifacts/Diagnostics/solgae-pickup-outline/`. |
| Solgae crash view · Editor, Dec 8 | With the aircraft at ground level in first person, synthetic HMD and Touch Play Mode verified eye and grip clearance, unchanged head tracking, both rendered controllers and right A retry. Local `Artifacts/Diagnostics/solgae-failure-view/`. |
| Solgae controls baseline · Quest 3, Dec 8 | The exclusive-flight-controls APK in the artifact table reached OpenXR primary stereo and `FOCUSED`. The operator played the demo and reported a lighter-feeling crosswind. Source inspection confirmed the same wind band and force coefficients as `074a1cc`. Local `Artifacts/Diagnostics/solgae-exclusive-flight-controls/`. |
| Solgae controls and handoffs · Editor | Synthetic Touch and HMD checks covered exclusive transmitter and controller visibility through takeoff, unloading, relaunch and reset, the offscreen input glyph and compact subtitles. Short A restored the loaded cockpit, and held A restored the opening. The handset test preserved its pose and volume across brief tracking loss. Camera tests preserved eye height at startup and head elevation, roll and world up across transitions. Local `Artifacts/Diagnostics/` runs: `solgae-exclusive-flight-controls`, `solgae-paired-flight-hands`, `solgae-cue-cleanup`, `solgae-gravity-handoffs` and `solgae-controls-polish`. |
| Solgae route and hazards · PC Editor | The two-delivery Play Mode run finished within 240 s. Focused checks covered the road guide, low-gate clearance and recovery after overflight, the right-hand bypass, crosswind correction, and bird, wire and hard-landing failures with retry. The warning frame clipped existing strokes at screen edges and disappeared when fully offscreen. In the synthetic Quest layout, small clipped fragments also hid. [Regression tests](../../Assets/_AirBridge/Tests/PlayMode/MountainMissionTests.cs) · Local `Artifacts/Diagnostics/` runs: `solgae-flight-hands`, `solgae-controls-polish`, `solgae-road-guidance`, `solgae-route-credibility` and `solgae-wide-flock`. |
| Quest browser casting · Linux | The operator confirmed video in the official browser cast. One session streamed at 1280 × 720 and 30 fps. Rehearse on the presentation network to check HUD readability. [Casting and recording](development.md#quest-시연-화면과-녹화) |
| Inje practice | At `b052261` the operator completed three Quest presets with audio and automation checked all 27 handover combinations. A later Editor run passed selectable combinations. The full keyboard walkthrough in that batch run could not acquire cursor lock. Graphical recheck of that walkthrough remains open. |

### Device artifact provenance

APK and raw evidence paths are relative to ignored `Artifacts/`. Use the hash to match a play report to an APK. The current Solgae build used IL2CPP's smaller code generation in an isolated build project to fit the development laptop's memory.

| Solgae APK | SHA-256 | Scope and local path |
| --- | --- | --- |
| Heading-anchored instruments · Dec 8 | `cc9f177f1ca7dc09a86abb55fb215ea6c1b259a48535844d8b58a2c568901c74` | A team member play-tested this Quest 3 demo with the heading-anchored ladder and pickup outlines. The clean installation matched the APK and reached OpenXR primary stereo and `FOCUSED`. This build predates the desktop free-look follow-up. `Builds/RescueMission/HeadingAnchoredHud/Android/AirBridgeRescueMission.apk`. |
| Passthrough investigation · Dec 8 | `155a2ac9fcc877dacd0a1c9c437246ff1b854141ee76ae73b8cd0110dd19545c` | Earlier HUD APK associated with the passthrough report above. `Builds/RescueMission/ViewHud/Android/AirBridgeRescueMission.apk`. |
| Pickup outlines · Dec 8 | `0ff34cf460f28a021f4e61c1fc0445e33238e0795226db5cbcb376aa6eec5e74` | Build with the Vulkan pickup outline based on `028a2f5`. The clean Quest 3 installation matched the APK and reached OpenXR primary stereo and `FOCUSED`. The operator confirmed testing this demo in the headset. `Builds/RescueMission/PickupOutline/Android/AirBridgeRescueMission.apk`. |
| Crash view · Dec 8 | `e9397666e3d6bf7b2843b91f3f5b400b63952e5da95f118f6382a8a6a221da6f` | Build with the crash camera correction based on `5acbf97`. The clean Quest 3 installation matched the APK and reached OpenXR primary stereo and `FOCUSED`. The operator accepted the change after deployment. `Builds/RescueMission/FailureView/Android/AirBridgeRescueMission.apk`. |
| Exclusive flight controls · Dec 8 | `9f5c1b144417617ee61d2e34a64f3ea8cb41a548d28c60393d90bae3e598917b` | Signed ARM64 OpenXR build with runtime source matching `68aa647`. Installed and played on Quest 3. `Builds/RescueMission/ExclusiveFlightControls/Android/AirBridgeRescueMission.apk`. |
| Expanded flock strike · Dec 8 | `b4f7811cc3a91d26421b654ad489fe0de1b55af4833495583031f52432047aca` | The operator confirmed playing this earlier build based at `aa800d9`. Deliberate collision and retry were checked in the Editor. `Builds/RescueMission/WideFlock/Android/AirBridgeRescueMission.apk`. |

## Next work

- Rehearse the final submission APK on Quest. Finish both deliveries and check speech, landmarks, the clock, both amber markers and hazard-frame readability. Look away from the nose and confirm the heading cue, then check camera comfort and controller visibility at the handoffs. Deliberately strike the flock, look down to check that both grips clear the ground and retry with right A. [APK procedure](development.md#quest-검증-시점과-연결) · [Requirements](requirements-review.md#솔개마을-후속-작업)
- Rehearse from a fresh clone with the intended room and casting setup. Record sustained flight frame times, peak memory and extended-use comfort on Quest. Match the final APK and captures to the version rehearsed. [Casting and recording](development.md#quest-시연-화면과-녹화) · [Course brief](../course/project.pdf)
- Keep proposal work visible. Freely selected inventory, payload-dependent flight, battery depletion behavior and reviewed first-aid guidance remain planned. [Open requirements](requirements-review.md#남아-있는-일) · [Integration boundary](part2-plan.md#data-boundary-for-later-integration)
