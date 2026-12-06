# Current implementation and validation status

Reviewed 2026-12-07 KST against the working tree. Use Git and GitHub for current branch, publication and merge state. Use this page to match checks to the source or APK that was tested.

## Current milestone

| Entry | What works |
| --- | --- |
| `RescueMission` · Solgae exhibition | Receive two ordered deliveries from 119. Load the blanket and sealed medicine kits, arm at the console, navigate the pass and search the village. Watch the first resident collect the blanket, lift off, then witness the medicine handover at the second yard. [Scenario](scenarios/mountain-dispatch.md) |
| `RescuePractice` · Inje exercises | Dispatch, route and on-foot handover each have three choices. Three presets and individual practice stages use the same flight controller. The player retrieves and hands over the selected supplies. [Exercise guide](scenarios/README.md) |
| `Part2Flight` · independent Inje flight | Ground launch at the hospital, first/chase views, compass and range on approach, stable pad contact, failure and retry. Default flight is 824 m. [Flight plan](part2-plan.md) |

The observation map, primitive input demo and desktop asset trial remain available for development. The [architecture](architecture.md) identifies their owners and the [development guide](development.md) lists controls and build entry points.

### Current Solgae revision

- The start view faces the operations banner. Starting the briefing and ringing the dispatch phone preserve the current gaze. The English dialogue uses prerecorded Kokoro voices with different voices for operator and dispatcher. Handset distance adjusts volume on Quest. A flight-specific radio action repeats the current order or requests the next stage clue.
- The live console view leads into ground takeoff. A translucent marker shows the active landing radius over the existing ground. The first and second yards use 9.75 m and 6.65 m radii. Both kits sit side by side on the aircraft body. After landing at the farmyard, `Enter` or `X` releases the blanket kit on the shed side of the aircraft. A resident carries it through the open door and 119 acknowledges receipt. Flight controls and the aircraft view return after the resident starts walking away. The resident continues walking while the operator prepares to climb. The 240 s deadline continues through both views. The final resident's receipt produces the large success display. A retry restores both kits and the first yard.
- The HUD places the clock and current objective toward the center. The transmitter is translucent during flight. Simulated battery, satellite visibility and station link drive warnings and reduced map precision or refresh. The guide ends at the village. Mist, similar red roofs and a red-roof shed complicate the visual search.
- Rain beads appear in both views. The current guide includes a climb, a dip and a second climb along the existing terrain. Approaching the flock or crossing shows a red frame around all birds or the full pylon-and-wire span. Corner brackets stay near the visible region when the hazard extends past the screen. Close proximity can end the sortie. Making the two ridges distinct in the terrain and retuning obstacle placement and warning lead time remain open.
- The scene supports Editor Play, a standalone Linux build and a native Quest APK. The Linux build keeps the mono paths for the affected URP copy shaders. Linux spectators use the official browser cast. Follow the [build and viewing instructions](development.md#quest-검증-시점과-연결) for each environment.

## Validation

| Evidence | Scope and result |
| --- | --- |
| Current source · Unity Editor, Dec 7 | The normal two-delivery walkthrough passed. PC Enter and the phone ring preserved heading, the rain advisory was centered, and the flock frame enclosed all nine birds. The wire frame covered both pylons and the cable span with brackets inside PC and simulated Quest margins. Two first-yard landings at 9.55 m completed the handoff. The corresponding evidence is in `Artifacts/Diagnostics/solgae-hazard-display/`. |
| First-stop and landing checks · Unity Editor, Dec 7 | Synthetic left X started the briefing from the silent start screen. Four aircraft headings placed the kit on the shed side with 0.68–0.70 m clearance from the hull. The resident continued into the shed while the operator could return to flight and climb immediately. The second yard accepted a scripted landing 6.49 m from its center. These checks preceded the latest hazard display and first-yard adjustment. Evidence is under `Artifacts/Diagnostics/` in `solgae-departure/` and `solgae-site-polish/`. |
| Two deliveries · Linux and Quest artifacts, Dec 7 | The Linux executable ran with OpenGL on Intel Iris Xe and rendered the 1920×1080 opening scene. The signed ARM64 APK installed over USB, its installed hash matched, and a cold launch selected OpenXR primary stereo and reached `FOCUSED`. The headset later suspended. Gameplay and lens readability during wear are separate checks. |
| Two deliveries · Unity Editor, Dec 7 | The graphical Play Mode run passed six checks, including synthetic Touch interaction, radio and timer, and bird/wire/hard landing with retry. The full two-delivery flight passed its follow-up after widening the test pilot's initial alignment tolerance within the intended receiving area. FHD PC and simulated Quest layout renders were reviewed. Evidence is under `Artifacts/Diagnostics/solgae-two-deliveries/`. |
| Inje regression · Unity Editor, Dec 7 | The selectable combinations test passed. The desktop walkthrough could not trigger its first keyboard action with cursor lock in batch mode. The normal graphical input check is still open. |
| Printed signs·levers revision · PC and Quest 3, Dec 6 | The operator reported checking the demonstration on both devices. The installed APK matched its hash and reached OpenXR `FOCUSED`. These results apply to the prior one-delivery artifact. |
| Printed signs·levers revision · Unity Editor, Dec 6 | PC play verified the crosshair. Simulated Quest presentation hid it. Renders verified the printed signs and occlusion. Automated checks covered monitor handoff, help and synthetic grip-to-lever movement. Local evidence is under `Artifacts/Diagnostics/` in `pc-crosshair/`, `ops-signs/` and `transmitter-levers/`. |
| Earlier Solgae regression, Dec 6 | The cow/radio/audio revision passed **6/6** Play Mode tests. That run covered handset gain, captions, hidden flight hands, retry, hazards, landing and collection. Its distant cow mesh had no open edges and at least 97.88% overlap with the near silhouette in nine projected views. The operator also reviewed that earlier APK on Quest. |
| Earlier cast and performance samples | An operator confirmed browser casting on Linux over 5 GHz Wi-Fi. One sender sample was 1280 × 720 at 30 encoded fps, about 4.6 Mbps. An earlier standalone build launched on Intel Iris Xe/OpenGL. An earlier Quest sample showed 72–73 FPS at a 72 Hz target and 454 MiB PSS in an unidentified phase. Treat those numbers as observations of those sessions. |
| Selectable practice · Nov 27 | The operator completed three recommended missions and confirmed audio on Quest at `b052261`. Desktop regression covered default flight, landing and retrieval. Automated checks traversed all 27 combinations by starting at the handover practice stage. |

### Device artifact provenance

Use the SHA-256 to match a recording or review to an APK. These builds include working-tree changes, so a Git base alone is insufficient to identify the package. APKs and raw evidence live under local, ignored `Artifacts/`.

| Solgae APK | SHA-256 | Evidence |
| --- | --- | --- |
| Two deliveries · Dec 7 | `b96b8867be1d127f6de40434166599b8e38fe97ffe96846355e249a04856d72c` | `Builds/RescueMission/TwoDeliveries/Android/AirBridgeRescueMission.apk`. This test APK used Unity's smaller IL2CPP code generation locally after memory pressure. Shared settings retain their usual defaults. The corresponding desktop folder is `Builds/RescueMission/TwoDeliveries/Linux/`. Exact Linux file hashes, Quest startup and installation evidence are in `Diagnostics/solgae-two-deliveries/`. |
| Printed signs, transmitter levers and PC crosshair | `ebe70be8f0f1d4cb8c99ca98d8c2f9579aa6cd4510292c5a3435f9127a99d30d` | `Builds/RescueMission/Android/AirBridgeRescueMission.apk`. `Diagnostics/ops-signs-quest/` holds deployment timing and the hash. |
| Distant cattle, flight transmitter and receiver audio | `0c1b26f6891c1e5e98a83415392539a112f09de6e3018094c8ec115b56f6f369` | Archived locally at `Diagnostics/ops-signs-quest/previous-AirBridgeRescueMission.apk`. `Diagnostics/solgae-cow-radio-flight-20261205213823/` holds Play Mode results, the silhouette comparison, renders and device startup checks. |
| Handset, cargo views, next-action cues and pasture | `1438861a65cd49137b393e28ce2d2843e969af6e04a444a210ed2222cf223958` | `Diagnostics/solgae-props-and-cast/` holds the earlier cast and build checks. |
| Operator replay, seat, interactive controls and revised pass | `25cb56d4f214432a9d8e018f882f5c8bfcd5c0031e46a43d00a96fac397fe8c3` | `Diagnostics/solgae-operator-revision/` holds the previous APK checks, captures and native startup record. |
| Pilot monitor, hand hints and flight instruments | `5a450805243120bcd3feb7b6c5b37f3e4eb66f6b545d6ad954bca4f744e2d52a` | Archived locally as `AirBridgeRescueMission-5a4508052431.apk`. `Diagnostics/solgae-pilot-deck/` holds the original checks. |
| Revised guide and pickup, Dec 4 | `234c9b0317cb2a5954a74daf57ce05d2beff77e1d94a7edc6c1179e4f3f7b48e` | Local `Diagnostics/solgae-route-resident/` records the flight, collision and resident tests, plus Quest cold start and resume. |
| Version used for operator feedback | `aa7e47c80319c27155289101c610705a75e0fa494aa4dadddfae5249a4df55e0` | Local `Diagnostics/mountain-dispatch/` and archived `AirBridgeRescueMission-aa7e47c80319.apk`. |

## Next work

- Finish the two terrain ridges and the obstacle placement and warning timing on the normal flight path. [Open demo feedback](requirements-review.md#최근-pc-데모-피드백-5개)
- Rebuild and verify the current two-delivery mission on Quest before the final demonstration. Check visual identification of the first yard, both handovers, speech intelligibility, HUD legibility and hazard avoidance. The operator accepted the 240 s deadline for first-time players. Near-flock failure and retry still need manual checking.
- Before the final demonstration, check readability and casting in the intended room, rehearse with a teammate from a fresh clone, and record sustained flight frame times, peak memory and extended-use comfort on Quest. The development guide covers build, viewing and recording. [Quest workflow](development.md#quest-검증-시점과-연결)
- Track course deliverables separately from demo validation. Follow the official report, slides, videos and APK requirements and match the submitted APK to the version rehearsed. [Course project brief](../course/project.pdf)
- Freely selected inventory, load-dependent flight, battery depletion behavior and reviewed first-aid guidance remain proposal scope. Current aircraft, weather, telemetry and landing thresholds are educational approximations. [Integration boundary](part2-plan.md#data-boundary-for-later-integration) · [Project proposal](proposal.pdf)
