# Current implementation and validation status

Use this page to match checks to the source or APK tested. Git and GitHub record publication and merge state.

## Current milestone

| Entry | Playable scope |
| --- | --- |
| `RescueMission` · Solgae exhibition | Follow a fixed 119 order, load the blanket and sealed medicine kits and complete two witnessed deliveries. The pilot searches for the shed and upper-road house using landmarks after entering the village. [Scenario](scenarios/mountain-dispatch.md) |
| `RescuePractice` · Inje exercises | Combine three choices each for dispatch, route and on-foot handover. Use a preset or rehearse a single stage. [Exercise guide](scenarios/README.md) |
| `Part2Flight` · independent Inje flight | Launch from the hospital, switch first/chase views, use compass and range on approach, and practise landing or retry. The default flight is 824 m. [Flight plan](part2-plan.md) |

The Solgae sortie clock allows 240 s from arming to the final stable landing. The red guide follows the road above the first ridge, through the recoverable low checkpoint below the flock, and then toward an upright 30 × 14 m bypass marker to the right of the wires. The second marker guides the detour. Western crosswind acts before the valley gate. The HUD prioritizes hazard text when a flock or wire alert is active. [Flight and landing checks](part2-plan.md#acceptance-checks)

The observation map, primitive input demo and asset trial are separate development entries. [Scenes and controls](development.md#씬과-조작) · [Code and scene ownership](architecture.md)

## Validation

| Scope | Evidence |
| --- | --- |
| Solgae ground track · Editor, Dec 8 | Play Mode verified a hidden cue at rest and near alignment, on-tape alignment across north, and the off-tape bearing and arrow on either side. The PC capture shows the diamond and the simulated Quest capture shows the directional readout. Local `Artifacts/Diagnostics/solgae-track-marker/`. |
| Solgae flight overlays · Editor, Dec 8 | Play Mode verified a centered translucent clock and a larger attitude mesh without backing panels. PC and simulated Quest captures confirmed the layout in clear air and rain. Local `Artifacts/Diagnostics/solgae-hud-overlay/`. |
| Solgae heading and attitude · Editor, Dec 8 | Synthetic Touch Play Mode verified heading wrap across north and stable aircraft readings through a head turn. The current attitude and heading rendered in PC and simulated Quest views, including a bank in rain. Local `Artifacts/Diagnostics/solgae-attitude-heading/`. |
| Solgae controls baseline · Quest 3, Dec 8 | The exclusive-flight-controls APK in the artifact table reached OpenXR primary stereo and `FOCUSED`. The operator played the demo and reported a lighter-feeling crosswind. Source inspection confirmed the same wind band and force coefficients as `074a1cc`. Local `Artifacts/Diagnostics/solgae-exclusive-flight-controls/`. |
| Solgae controls and handoffs · Editor | Synthetic Touch and HMD checks covered exclusive transmitter and controller visibility through takeoff, unloading, relaunch and reset, the offscreen input glyph and compact subtitles. Short A restored the loaded cockpit, and held A restored the opening. The handset test preserved its pose and volume across brief tracking loss. Camera tests preserved eye height at startup and head elevation, roll and world up across transitions. Local `Artifacts/Diagnostics/` runs: `solgae-exclusive-flight-controls`, `solgae-paired-flight-hands`, `solgae-cue-cleanup`, `solgae-gravity-handoffs` and `solgae-controls-polish`. |
| Solgae route and hazards · PC Editor | The two-delivery Play Mode run finished within 240 s. Focused checks covered the road guide, low-gate clearance and recovery after overflight, the right-hand bypass, crosswind correction, and bird, wire and hard-landing failures with retry. The warning frame clipped existing strokes at screen edges and disappeared when fully offscreen. In the synthetic Quest layout, small clipped fragments also hid. [Regression tests](../../Assets/_AirBridge/Tests/PlayMode/MountainMissionTests.cs) · Local `Artifacts/Diagnostics/` runs: `solgae-flight-hands`, `solgae-controls-polish`, `solgae-road-guidance`, `solgae-route-credibility` and `solgae-wide-flock`. |
| Quest browser casting · Linux | The operator confirmed video in the official browser cast. One session streamed at 1280 × 720 and 30 fps. Rehearse on the presentation network to check HUD readability. [Casting and recording](development.md#quest-시연-화면과-녹화) |
| Inje practice | At `b052261` the operator completed three Quest presets with audio and automation checked all 27 handover combinations. A later Editor run passed selectable combinations. The full keyboard walkthrough in that batch run could not acquire cursor lock. Graphical recheck of that walkthrough remains open. |

### Device artifact provenance

APK and raw evidence paths are relative to ignored `Artifacts/`. Use the hash to match a play report to an APK. The current Solgae build used IL2CPP's smaller code generation in an isolated build project to fit the development laptop's memory.

| Solgae APK | SHA-256 | Scope and local path |
| --- | --- | --- |
| Ground-track cue · Dec 8 | `1726d995631a603f1d30d4274421feaff2a28165fc7c70acbf7bcdd215b271c5` | Signed ARM64 build from a working tree based at `c956840`. The clean Quest 3 installation matched the APK and cold launch reached OpenXR primary stereo and `FOCUSED`. Wearer review of the conditional `TRK` cue is pending. `Builds/RescueMission/TrackMarker/Android/AirBridgeRescueMission.apk`. |
| Flight overlays · Dec 8 | `31aa6b65893d95f751fa368b5f08ee1659f1383007aa38c553b61f2f56fd6dbd` | Pre-TRK build with the background-free heading tape, expanded attitude ladder and translucent central clock. The clean Quest 3 installation matched this hash and cold launch reached OpenXR primary stereo and `FOCUSED`. `Builds/RescueMission/HudOverlay/Android/AirBridgeRescueMission.apk`. |
| Heading and attitude · Dec 8 | `c58a095691823c0bbfb198a74aa6e23a7489cd09cb89f520bd6043f6854542d0` | Signed ARM64 build from a working tree based at `c956840`. The clean Quest 3 installation matched the APK and cold launch reached OpenXR primary stereo and `FOCUSED`. The wearer saw both instruments and asked for a wider ladder, background-free overlays and a centered clock. `Builds/RescueMission/FlightInstruments/Android/AirBridgeRescueMission.apk`. |
| Exclusive flight controls · Dec 8 | `9f5c1b144417617ee61d2e34a64f3ea8cb41a548d28c60393d90bae3e598917b` | Signed ARM64 OpenXR build with runtime source matching `68aa647`. Installed and played on Quest 3. `Builds/RescueMission/ExclusiveFlightControls/Android/AirBridgeRescueMission.apk`. |
| Expanded flock strike · Dec 8 | `b4f7811cc3a91d26421b654ad489fe0de1b55af4833495583031f52432047aca` | The operator confirmed playing this earlier build based at `aa800d9`. Deliberate collision and retry were checked in the Editor. `Builds/RescueMission/WideFlock/Android/AirBridgeRescueMission.apk`. |
| Road and bypass · Dec 8 | `d7fa641659d88e84594aa1caae7f7ca4fa1a3d2c093f095cbcb8278a846494c9` | The operator played this earlier route build and requested forward-facing handoffs and controller cues. `Builds/RescueMission/CurrentRoute/Android/AirBridgeRescueMission.apk`. |
| One delivery with printed signs, levers and PC crosshair · Dec 6 | `ebe70be8f0f1d4cb8c99ca98d8c2f9579aa6cd4510292c5a3435f9127a99d30d` | Operator reviewed PC and Quest; startup matched the APK. `Builds/RescueMission/Android/AirBridgeRescueMission.apk`, evidence in `Diagnostics/ops-signs-quest/`. |
| One delivery with handset audio and cattle LOD · Dec 6 | `0c1b26f6891c1e5e98a83415392539a112f09de6e3018094c8ec115b56f6f369` | Operator reviewed the earlier Quest APK and audio. `Diagnostics/ops-signs-quest/previous-AirBridgeRescueMission.apk`, regression and render evidence in `Diagnostics/solgae-cow-radio-flight-20261205213823/`. |

## Next work

- In the final Quest rehearsal, finish both deliveries and check speech, landmarks and the clock. Read the heading, ground-track cue, horizon, both amber markers and hazard frames. Test a deliberate flock strike and retry, and check camera comfort and controller visibility across the handoffs. [APK procedure](development.md#quest-검증-시점과-연결) · [Requirements](requirements-review.md#솔개마을-후속-작업)
- Rehearse from a fresh clone with the intended room and casting setup. Record sustained flight frame times, peak memory and extended-use comfort on Quest. Match the final APK and captures to the version rehearsed. [Casting and recording](development.md#quest-시연-화면과-녹화) · [Course brief](../course/project.pdf)
- Keep proposal work visible. Freely selected inventory, payload-dependent flight, battery depletion behavior and reviewed first-aid guidance remain planned. [Open requirements](requirements-review.md#남아-있는-일) · [Integration boundary](part2-plan.md#data-boundary-for-later-integration)
