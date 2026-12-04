# Current implementation and validation status

Reviewed 2026-12-04 KST. This page records what contributors can run, which version was checked and what still needs a reviewer. GitHub holds the live branch and PR state.

## Current milestone

| Entry | What works |
| --- | --- |
| `RescueMission` · Solgae exhibition | The operator takes a 119 center order, loads one sealed medicine kit and arms the drone at the console. Rain/fog, crosswind, birds and power lines affect the flight. The world view and contour chart share a curved route to the village. Once inside, the operator finds the roadside red-roof home and waving resident, lands, and watches the resident collect the kit and enter the house. [Scenario](scenarios/mountain-dispatch.md) |
| `RescuePractice` · Inje exercises | Dispatch, route and on-foot handover each have three choices. Three presets and individual practice stages use the same flight controller. The player retrieves and hands over the selected supplies. [Exercise guide](scenarios/README.md) |
| `Part2Flight` · independent Inje flight | Ground launch at the hospital, first/chase views, compass and range on approach, stable pad contact, failure and retry. Default flight is 824 m. [Flight plan](part2-plan.md) |

The observation map, primitive input demo and desktop asset trial remain available for development. The [architecture](architecture.md) identifies their owners and the [development guide](development.md) lists controls and build entry points.

## Validation

| Evidence | Version and result |
| --- | --- |
| Solgae desktop Play Mode · Dec 4 | The broader suite passed 18/18 before the guide and resident revisions. On the revised version all **4/4 Solgae tests passed** in 81.38 s, including flight from dispatch through actual landing and receipt, guide curvature and cutoff, wire clearance, strikes and hard landing, off-axis Touch selection, and pickup with the kit at the resident’s feet. Desktop captures show the approach, right-hand contact and turn toward the door. The walkthrough used staged viewpoints. |
| Corrected Solgae Android build and Quest startup · Dec 4 | ARM64/IL2CPP build succeeded with zero errors and three warnings. APK signature, ZIP integrity and OpenXR libraries were checked. On Quest 3 (Android 14) the installed APK hash matched the local file. Cold start and resume from standby both reached `XR_SESSION_STATE_FOCUSED` in the foreground. |
| Human Quest review · Dec 4 | The operator finished the preceding Solgae build and reported the angular guide and backwards-facing resident. Those observations prompted the corrections. Hands-on feedback on the corrected guide and pickup has not been recorded. |
| Selectable practice | On Nov 27 the operator completed the three recommended missions and confirmed audible playback on Quest at `b052261`. Desktop tests exercised the default physical flight and landing, immediate retrieval and handover. A separate test checked all 27 combinations in handover practice, bypassing the outbound flight. |
| Other retained checks | Standalone flight and synthetic Touch tests cover controls, camera pose, soft landings, hard impacts and retry. Inje conversion tests cover coordinates, clipping, height inference and missing nodes. Device frame times, memory, long-session comfort and teammate fresh-clone execution remain unmeasured. |

### Device artifact provenance

Both Solgae APKs were built locally from work based on `c8329fd` before publication. Use the SHA-256 to match a recording or review to the correct build. APKs and raw evidence live under ignored `Artifacts/`.

| Solgae APK | SHA-256 | Evidence |
| --- | --- | --- |
| Revised guide and pickup, `Builds/RescueMission/Android/AirBridgeRescueMission.apk` | `234c9b0317cb2a5954a74daf57ce05d2beff77e1d94a7edc6c1179e4f3f7b48e` | Local `Diagnostics/solgae-route-resident/` contains the Play Mode results, captures, build report and `quest-launch.json`. |
| Version used for operator feedback | `aa7e47c80319c27155289101c610705a75e0fa494aa4dadddfae5249a4df55e0` | Local `Diagnostics/mountain-dispatch/` and archived `AirBridgeRescueMission-aa7e47c80319.apk`. |

## Next work

- At the next hands-on Quest check, watch the near-cockpit guide and the resident’s approach, pickup and return. Record stereo readability and controller alignment, then measure frame times through forest and rain.
- Mixed-item inventory, load-dependent flight, energy use and reviewed first-aid guidance remain proposal scope. Current aircraft, weather and landing thresholds are educational approximations. [Integration boundary](part2-plan.md#data-boundary-for-later-integration) · [Project proposal](proposal.pdf)
