# Part 2: drone flight implementation plan

Agreed milestone: 2026-11-19. The first PC flight loop has now been implemented; this document remains the agreed scope/acceptance plan, not evidence that the full proposal or Quest integration is complete. Read [status.md](status.md) for actual code and validation, and [decisions.md](decisions.md) for accepted scope. The original proposal and course requirements remain the full-project baseline.

## Training goal and part boundaries

AirBridge is an educational emergency-drone operator prototype, in the context of 119/emergency response. The immediate goal is a repeatable flight from a hospital launch pad to a recognizable destination beside a patient, with enough feedback to practise controlled arrival.

| Part | Intended responsibility | Boundary for the first flight milestone |
| --- | --- | --- |
| 1: report and loading | Receive the report, select/load supplies, move to the control station | Substitute fixed mission/load data and a Start Flight button |
| 2: flight | Ground takeoff, navigation, controlled arrival/landing, result and retry | Implement this independently first |
| 3: handover and guidance | Confirm receipt and provide reviewed first-aid guidance | Substitute a completion/result screen; do not implement medical procedures in Part 2 |

Full office/telephone interaction, physical item grabbing and the detailed emergency scenario can change without replacing flight logic. A displayed patient identifies the destination; it does not imply implemented diagnosis, patient-state simulation or first-aid behavior.

## First milestone and acceptance checks

| Requirement | Minimum implementation and evidence |
| --- | --- |
| New drone in the playable flight path | Use the accepted Innerscene visual on the controlled aircraft, preserving the PC baseline. It is now connected in Part2Flight; the review trial remains independently runnable. Retire the primitive visual from the normal flight/demo path when the replacement works; it may remain in the separate development sample or be isolated/removed after reference checks. Cleanup is optional, not the next milestone's main task. |
| Stable flight behavior | Evaluate the nominated [unity-drone-control](https://github.com/mihasm/unity-drone-control) source first. Prove ground takeoff, hover, translation, turn, braking and descent on a small flat test route before integration into the geographic environment. Imported code is not evidence of flight accuracy. |
| Hospital ground start | A hospital exterior, a few contextual buildings and a launch pad are sufficient. Spawn the aircraft on the pad and rise through input; do not start the mission in midair. Hospital interior and a complete city are deferred. |
| First/chase views | Support both drone views, reusing existing controls where practical. Check framing, visibility, clipping and behavior as the physical aircraft tilts. Keep aircraft pose, camera look and HMD tracking distinct. |
| Flight HUD and guidance | Show speed, height above ground, destination direction/distance and useful run state/time. Reuse the current heightfield where appropriate. Payload and battery displays must match implemented behavior; do not present fixed placeholder values as a validated energy model. |
| Recognizable destination and patient | Use a distinctive building/landmark, such as a blue roof, and a clothed patient in a static lying pose. Keep the patient location separate from the drone's safe landing/handover area. Detailed animation can follow. Part2Flight now derives simple clothing and a static face-up pose from the accepted character; the review scene retains its own comparison pose. |
| Collision and arrival | Provide ground/major-obstacle collision for the chosen route. Success requires the configured arrival/landing conditions, including position, height and sufficiently low speed/stopped state; merely passing above the patient is insufficient. Initial prototype thresholds are now configured and checked; see development/architecture for defaults. Final scenario calibration remains open. |
| Failure, result and retry | Collision/crash or other implemented failure conditions produce an explicit result and permit retry without leaving Play mode. Reset aircraft pose/velocity, mission outcome, timer and any enabled resource state; verify a second run. Record success/failure reason and time. |

## Integration constraints and remaining gaps

- `WorkflowDemoDrone` still directly changes a transform in the retained development demos. Part2Flight instead uses the accepted visual with an adapted upstream Kontrola3 controller; physics and visual ownership remain separate.
- `MapSurveyStatus` retains its 20m clamp in the observation demo and is absent from Part2Flight. Keep it from fighting physical flight when reusing scenes.
- Existing map/chase cameras follow an observation rig. Do not let old transform movement and a new physical controller drive the same aircraft simultaneously. Route PC/OpenXR input through one flight-command path; adapt legacy key bindings instead of layering them on top of current C/R/arrow actions.
- The nominated repository was a Unity 2019.3.13f1 project with legacy input. The selected Kontrola3 revision, adaptations, licence declaration and isolated/route checks are recorded in architecture/status. Shared Unity/package pins were preserved. Future controller replacement still requires explaining limitations and agreeing on an alternative.
- Part2Flight has explicit resident terrain and opt-in streamed building collisions. Keep verifying collision coverage when changing the route/streaming; visual terrain and tile counts alone are insufficient. Current evidence is bounded to the checked route/tests, not exhaustive geography or device budgets.
- This is an educational prototype. Document the simplified physical model, parameters and limits; do not claim real-aircraft calibration or professional/clinical validation without evidence.

## Data boundary for later integration

Proposed Part 2 inputs: loaded item list and total payload mass, launch pose, destination/landing area and initial battery. Proposed outputs: outcome/reason, delivered items, arrival pose/time and remaining resource state. These are responsibilities to preserve, not existing classes or an approved schema.

For the first milestone use fixed presets. Add meaningful payload/battery behavior after the flight loop is stable, retaining the proposal's learning goal of comparing load-dependent response and energy use. Cargo need not visibly fit inside a container: selection/action and a separate inventory GUI are the accepted loading presentation. Part 1 loading and that GUI remain future work.

## Implementation sequence

1. Check the nominated controller in isolation and establish a controllable, resettable flight baseline; connect the new visual without expanding scenery.
2. Build the short hospital-to-patient route with ground spawn, both views, collision, HUD, controlled arrival, result and retry. Keep the existing observation and primitive test paths runnable.
3. Add load/energy effects and warnings, then integrate Part 1/3 through the data boundary. Validate the relevant flight/input/rendering milestone on Quest under the project's nonperiodic device-check policy.

Keep increments focused and runnable. Profile substantial implementation using the existing workflow helper; distinguish source review, compilation, PC behavior, Android build and physical-device results.

## Deferred work and open choices

- Telephone-to-ear detection, a furnished office, full city/rural dressing, trees/livestock and sophisticated patient animations are later work. A small number of useful landmarks has higher immediate value than broad visual realism.
- Part 2 can initially show only the drone camera full-screen on PC. A future VR control-station display can reuse that output. For the current Quest demo, the user chose direct immersive first/chase views on 2026-11-20 KST. Move a yaw-stabilized XR origin while preserving tracked head pose; use a head-following world-space HUD and shared Touch flight commands. No room/monitor implementation is required. Controller ergonomics, comfort and device budgets still require physical checks.
- First completion is the outbound safe arrival. Return-flight requirements, aircraft parameters, numeric tolerances and detailed scenario/location are not finalized by this plan.
- Prefer clear, repeatable low-battery states and feedback over an unexplained random-wobble/crash effect. Define any modeled failure behavior deliberately. Patient outcomes/deadlines must come from reviewed scenarios; a universal death timer has not been accepted.

The current review scene remains a visual evaluation tool, not the new Part 2 flight scene. Do not mark this milestone complete because the review model can be selected or the observation camera can move.
