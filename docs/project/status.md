# Current implementation and validation status

Reviewed 2026-12-06 KST against the working tree. Use Git and GitHub for current branch, publication and merge state. Use this page to match checks to the source or APK that was tested.

## Current milestone

| Entry | What works |
| --- | --- |
| `RescueMission` · Solgae exhibition | Receive a 119 order and load one sealed kit in the operations center. Check the live video at the console, fly the mountain pass, search the village using the road, red roof and waving resident, then land and witness collection. [Scenario](scenarios/mountain-dispatch.md) |
| `RescuePractice` · Inje exercises | Dispatch, route and on-foot handover each have three choices. Three presets and individual practice stages use the same flight controller. The player retrieves and hands over the selected supplies. [Exercise guide](scenarios/README.md) |
| `Part2Flight` · independent Inje flight | Ground launch at the hospital, first/chase views, compass and range on approach, stable pad contact, failure and retry. Default flight is 824 m. [Flight plan](part2-plan.md) |

The observation map, primitive input demo and desktop asset trial remain available for development. The [architecture](architecture.md) identifies their owners and the [development guide](development.md) lists controls and build entry points.

### Current Solgae revision

- Dispatch uses proximity-based handset volume on Quest and retains the `Solgae` subtitle spelling with corrected English pronunciation. The right Touch model gives way to the handset. Supplies sit on the shelf with the AED facing the aisle. The supply sign, wall board and desk nameplates are printed surfaces with normal occlusion.
- The console sets the seated eye position and initial view toward the monitor. A live downlink, connection tone and fade lead into ground takeoff. Full replay resets eye height, view, flight, cargo and sortie state. A failed sortie can be retried at the console with the loaded kit.
- Ground controls show tracking, contact, button movement and contextual cues. In flight, a panel at the bottom shows the two moving sticks, precision and brake levers, and camera input. Desktop shows a high-contrast crosshair during ground interaction and flight. The payload is hidden in first-person flight and visible in chase or receipt.
- Flight displays cruise and approach instruments, crosswind direction and a curved guide that ends at the village boundary. Rain beads on both views, gusts displace and disturb the aircraft, and the flock and wires require opposing detours. The expanded settlement includes LOD-managed woodland, additional farmhouses, the terrain-following receiving yard and a fenced cattle pasture away from the road.
- The scene supports Editor Play, a standalone Linux build and a native Quest APK. The Linux build keeps the mono paths for the affected URP copy shaders. Linux spectators use the official browser cast. Follow the [build and viewing instructions](development.md#quest-검증-시점과-연결) for each environment.

## Validation

| Evidence | Scope and result |
| --- | --- |
| Latest Solgae · human review, Dec 6 | The operator reported checking the demo on both the laptop and Quest 3. This is a demo-level confirmation. See the rows below for individually checked behaviors. |
| Latest Solgae · Quest deployment, Dec 6 | A fresh APK built from the working tree, the installed copy matched its SHA-256 and the cold launch reached OpenXR `FOCUSED`. Automated startup is recorded separately from the operator’s review. |
| Latest Solgae · Unity Editor, Dec 6 | PC Play confirmed crosshair centering and visibility on foot and in flight. The simulated Quest presentation hid it. Scene renders verified the three printed room signs and wall-board occlusion behind an opaque object. The focused Play Mode test passed in 37.07 s and covered the nameplate, monitor handoff, help and synthetic grip-to-lever movement and release. Local evidence is under `Artifacts/Diagnostics/` in `pc-crosshair/`, `ops-signs/` and `transmitter-levers/`. |
| Earlier Solgae regression, Dec 6 | The cow/radio/audio revision passed **6/6** Play Mode tests. That run covered handset gain, captions, hidden flight hands, retry, hazards, landing and collection. Its distant cow mesh had no open edges and at least 97.88% overlap with the near silhouette in nine projected views. The operator also reviewed that earlier APK on Quest. |
| Earlier cast and performance samples | An operator confirmed browser casting on Linux over 5 GHz Wi-Fi. One sender sample was 1280 × 720 at 30 encoded fps, about 4.6 Mbps. An earlier standalone build launched on Intel Iris Xe/OpenGL. An earlier Quest sample showed 72–73 FPS at a 72 Hz target and 454 MiB PSS in an unidentified phase. Treat those numbers as observations of those sessions. |
| Selectable practice · Nov 27 | The operator completed three recommended missions and confirmed audio on Quest at `b052261`. Desktop regression covered default flight, landing and retrieval. Automated checks traversed all 27 combinations by starting at the handover practice stage. |

### Device artifact provenance

Use the SHA-256 to match a recording or review to an APK. These builds include working-tree changes, so a Git base alone is insufficient to identify the package. APKs and raw evidence live under local, ignored `Artifacts/`.

| Solgae APK | SHA-256 | Evidence |
| --- | --- | --- |
| Latest · printed signs, transmitter levers and PC crosshair in the shared source | `ebe70be8f0f1d4cb8c99ca98d8c2f9579aa6cd4510292c5a3435f9127a99d30d` | `Builds/RescueMission/Android/AirBridgeRescueMission.apk`. `Diagnostics/ops-signs-quest/` holds deployment timing and the hash. The crosshair displays in PC mode. |
| Distant cattle, flight transmitter and receiver audio | `0c1b26f6891c1e5e98a83415392539a112f09de6e3018094c8ec115b56f6f369` | Archived locally at `Diagnostics/ops-signs-quest/previous-AirBridgeRescueMission.apk`. `Diagnostics/solgae-cow-radio-flight-20261205213823/` holds Play Mode results, the silhouette comparison, renders and device startup checks. |
| Handset, cargo views, next-action cues and pasture | `1438861a65cd49137b393e28ce2d2843e969af6e04a444a210ed2222cf223958` | `Diagnostics/solgae-props-and-cast/` holds the earlier cast and build checks. |
| Operator replay, seat, interactive controls and revised pass | `25cb56d4f214432a9d8e018f882f5c8bfcd5c0031e46a43d00a96fac397fe8c3` | `Diagnostics/solgae-operator-revision/` holds the previous APK checks, captures and native startup record. |
| Pilot monitor, hand hints and flight instruments | `5a450805243120bcd3feb7b6c5b37f3e4eb66f6b545d6ad954bca4f744e2d52a` | Archived locally as `AirBridgeRescueMission-5a4508052431.apk`. `Diagnostics/solgae-pilot-deck/` holds the original checks. |
| Revised guide and pickup, Dec 4 | `234c9b0317cb2a5954a74daf57ce05d2beff77e1d94a7edc6c1179e4f3f7b48e` | Local `Diagnostics/solgae-route-resident/` records the flight, collision and resident tests, plus Quest cold start and resume. |
| Version used for operator feedback | `aa7e47c80319c27155289101c610705a75e0fa494aa4dadddfae5249a4df55e0` | Local `Diagnostics/mountain-dispatch/` and archived `AirBridgeRescueMission-aa7e47c80319.apk`. |

## Next work

- Before the final demonstration, check readability and casting in the intended room, rehearse with a teammate from a fresh clone, and record sustained flight frame times, peak memory and extended-use comfort on Quest. The development guide covers build, viewing and recording. [Quest workflow](development.md#quest-검증-시점과-연결)
- Track course deliverables separately from demo validation. Follow the official report, slides, videos and APK requirements and match the submitted APK to the version rehearsed. [Course project brief](../course/project.pdf)
- Mixed-item inventory, load-dependent flight, energy use and reviewed first-aid guidance remain proposal scope. Current aircraft, weather and landing thresholds are educational approximations. [Integration boundary](part2-plan.md#data-boundary-for-later-integration) · [Project proposal](proposal.pdf)
