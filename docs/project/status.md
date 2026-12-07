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

| Scope | What was verified |
| --- | --- |
| Solgae expanded flock strike · Dec 8 | In the Editor, proximity at roughly 12 m from the leading bird interrupted the sortie, stopped the motors and caused a fall. The warning appeared first. The collision/retry suite, clear overflight and low-gate recovery, and the full two-delivery flight passed. The signed APK matched the Quest 3 installation, and the operator confirmed testing that build on Quest 3. Specific wearer checks are recorded separately when reported. Local `Artifacts/Diagnostics/solgae-wide-flock/`. |
| Solgae opening eye height · Editor, Dec 8 | With synthetic HMD data, the opening maintained its 1.64 m eye height across a late camera offset and a rotation-only pose, then aligned with the banner once position tracking arrived. The briefing preserved deliberate head movement and restored the opening height after tracking loss and recovery. The cockpit and flight-handoff regressions also passed. Local `Artifacts/Diagnostics/solgae-quest-start-eye/`. |
| Solgae opening eye height APK · Quest 3, Dec 8 | The signed APK matched the USB installation. Cold launch reached OpenXR primary stereo and `FOCUSED`. The updated opening height remains to be checked by the wearer. Local `Artifacts/Diagnostics/solgae-quest-start-eye/`. |
| Solgae handoffs and controls · Editor, Dec 8 | The PC regression finished both deliveries. With synthetic Touch input and an off-axis head pose, connecting and returning after the first receipt faced the aircraft heading. Head motion remained independent. The left X unloaded, the right stick restarted flight and hid the model, and the right A retried. These are Editor checks. Local `Artifacts/Diagnostics/solgae-quest-handoff-cues/`. |
| Solgae handoff cues APK · Quest 3, Dec 8 | The installed APK matched the signed ARM64 build. Cold launch reached OpenXR primary stereo and `FOCUSED`. The wearer still needs to check directional alignment and cue legibility at the two handoffs. Local `Artifacts/Diagnostics/solgae-quest-handoff-cues/`. |
| Current Solgae scene · PC Editor, Dec 7 | The automatic flight finished both deliveries within the sortie clock. The early guide stayed within 1.5 m of the road center horizontally and cleared the terrain. Render checks covered takeoff, ridge and valley approach. The operator confirmed the updated PC demo. [Regression tests](../../Assets/_AirBridge/Tests/PlayMode/MountainMissionTests.cs) · Local `Artifacts/Diagnostics/solgae-road-guidance/` |
| Solgae pass component checks · PC Editor, Dec 7 | Focused runs verified low-gate edge acceptance, overflight recovery, clearance at nine points in the rotated right-hand marker, crosswind drift and correction, and bird strike, wire strike and hard-landing retry. PC warning fragments clipped at the screen edge and fully offscreen hazards disappeared. In the simulated Quest layout tiny fragments also hid. Local `Artifacts/Diagnostics/solgae-gate-alignment/`, `solgae-bypass-tuning/` and `solgae-route-credibility/`. |
| Solgae road and bypass APK · Quest 3, Dec 8 | USB install matched the signed ARM64 APK hash. Cold startup reached OpenXR primary stereo and `FOCUSED`. The operator reported playing without major errors and asked for a forward-facing handoff and controller cues. Warning readability and deliberate collision/retry remain separate wearer checks. Local `Artifacts/Diagnostics/solgae-final-quest-prep/`. |
| Quest evidence for older Solgae builds | The initial two-delivery APK installed over USB and reached OpenXR stereo and `FOCUSED`. The first two-ridge APK passed build and signature checks. The operator's earlier Quest play reports cover one-delivery builds. See the artifact table for exact scope. |
| Inje practice | At `b052261` the operator completed three Quest presets with audio and automation checked all 27 handover combinations. A later Editor run passed selectable combinations. The full keyboard walkthrough in that batch run could not acquire cursor lock. Graphical recheck of that walkthrough remains open. |

### Device artifact provenance

APK and raw evidence paths are relative to ignored `Artifacts/`. Match each review to the APK hash. Builds can include working-tree changes.

| Solgae APK | SHA-256 | Scope and local path |
| --- | --- | --- |
| Expanded flock strike · Dec 8 | `b4f7811cc3a91d26421b654ad489fe0de1b55af4833495583031f52432047aca` | Built from a working tree based at `aa800d9`. Matched the Quest 3 installation for standalone play. `Builds/RescueMission/WideFlock/Android/AirBridgeRescueMission.apk`. |
| Opening eye height · Dec 8 | `e76bcdfc2d93a61bc636dae3843570e28c3cfa919dcc9fd9dc503ad2bb62008c` | Built from a working tree based at `aa800d9`. Matched the version installed for the opening eye-height review. `Builds/RescueMission/QuestStartEye/Android/AirBridgeRescueMission.apk`. |
| Handoff cues · Dec 8 | `9ce5eb5c19638587414c9f8b50b0f7627e158b2ee5450367164d56301af66a55` | Built from a working tree based at `aa800d9`. Matched the version installed for the pilot-view and controller review. `Builds/RescueMission/QuestHandoffCues/Android/AirBridgeRescueMission.apk`. |
| Road and bypass · Dec 8 | `d7fa641659d88e84594aa1caae7f7ca4fa1a3d2c093f095cbcb8278a846494c9` | Built from a working tree based at `aa800d9`. Matched the file installed on Quest 3 for the operator's route check. `Builds/RescueMission/CurrentRoute/Android/AirBridgeRescueMission.apk`. |
| First two-ridge course · Dec 7 | `9d4d40dc3d9ed328b701aae8ca16c25c135b203bfcc21f03edff74d0e58ee827` | ARM64 IL2CPP build and signature checked. Earlier obstacle and guide layout. `Builds/RescueMission/ValleyPass/Android/AirBridgeRescueMission.apk`. |
| Two-delivery baseline · Dec 7 | `b96b8867be1d127f6de40434166599b8e38fe97ffe96846355e249a04856d72c` | USB install and native stereo startup checked. `Builds/RescueMission/TwoDeliveries/Android/AirBridgeRescueMission.apk`. Deployment and Linux baseline evidence in `Diagnostics/solgae-two-deliveries/`. |
| One delivery with printed signs, levers and PC crosshair · Dec 6 | `ebe70be8f0f1d4cb8c99ca98d8c2f9579aa6cd4510292c5a3435f9127a99d30d` | Operator reviewed PC and Quest; startup matched the APK. `Builds/RescueMission/Android/AirBridgeRescueMission.apk`, evidence in `Diagnostics/ops-signs-quest/`. |
| One delivery with handset audio and cattle LOD · Dec 6 | `0c1b26f6891c1e5e98a83415392539a112f09de6e3018094c8ec115b56f6f369` | Operator reviewed the earlier Quest APK and audio. `Diagnostics/ops-signs-quest/previous-AirBridgeRescueMission.apk`, regression and render evidence in `Diagnostics/solgae-cow-radio-flight-20261205213823/`. |

The two-delivery APKs used IL2CPP's smaller code generation in an isolated build project to fit the development laptop's memory.

## Next work

- Wear-test the current Solgae APK before merging the mission. Check that the 119 instruction and both amber markers read naturally, hazard frames stay legible at the edge and disappear outside view, and a deliberate flock strike allows a retry. Finish both deliveries and check speech, landmarks and the clock. [APK procedure](development.md#quest-검증-시점과-연결) · [Requirements](requirements-review.md#솔개마을-후속-작업)
- Rehearse from a fresh clone with the intended room and casting setup. Record sustained flight frame times, peak memory and extended-use comfort on Quest. Match the final APK and captures to the version rehearsed. [Casting and recording](development.md#quest-시연-화면과-녹화) · [Course brief](../course/project.pdf)
- Keep proposal work visible. Freely selected inventory, payload-dependent flight, battery depletion behavior and reviewed first-aid guidance remain planned. [Open requirements](requirements-review.md#남아-있는-일) · [Integration boundary](part2-plan.md#data-boundary-for-later-integration)
