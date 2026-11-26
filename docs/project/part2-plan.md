# Part 2: drone flight implementation plan

Current scope/acceptance plan for refining the integrated PC/Quest milestone. [Status](status.md) records actual checks and limits; [decisions](decisions.md) records accepted choices. The proposal/course material remains the full-project baseline. A planned requirement is not evidence that it has been implemented or tested.

## Training goal and part boundaries

AirBridge is an educational emergency-drone operator prototype in a 119/emergency-response context. The immediate goal is repeatable hospital-to-patient flight and controlled arrival.

| Part | Intended start/end | Standalone flight substitute |
| --- | --- | --- |
| 1: report and loading | Receive report, choose/load supplies, move to control station | Fixed mission/AED data and Start Flight |
| 2: flight | Ground takeoff, navigation, safe arrival/landing | Implemented independent loop, with result/retry |
| 3: handover and guidance | After flight, confirm receipt/handover and provide reviewed first-aid guidance | Completion/result screen only |

These are planning/integration boundaries, not three existing Unity projects/scenes or a replacement for the proposal. Current `FlightMission` starts Ready, enters Flying on Start and ends with success/failure/retry. No actual control-room transition, loading/inventory, patient-state simulation or medical procedure is implemented. A patient model identifies the destination without implying those systems. Office/telephone and scenario details may change while flight logic remains usable.

## Acceptance checks

| Requirement | Behavior to preserve or establish |
| --- | --- |
| Accepted drone | Use the Innerscene visual separately from control logic. Keep the primitive/review samples runnable; optional old-asset cleanup is not prerequisite work. |
| Controllable physics | Take off from ground, hover, translate, yaw, brake, descend and take off again after a soft intermediate landing in the same timed run. Keep isolated checks before route integration when changing the controller. Imported code alone does not establish realism. |
| Hospital start | Ground spawn on a launch pad with enough hospital/context cues; rise through input. Full interior/city is unnecessary. |
| First/chase views | Both PC and Quest; suitable framing/visibility/clipping as the aircraft tilts. Aircraft pose, camera look and HMD tracking remain distinct. |
| HUD/navigation | Speed, AGL, destination direction/range, time remaining and a preflight diagram of the Touch Plus models with their bound controls. Resource displays must match a real implemented model, not fixed values presented as measured battery/mass. |
| Destination/patient | Neutral destination marker and a static clothed lying patient outside a safe landing area. Caller-provided visual clues (for example roof color) depend on a later scenario decision. Detailed animation follows later. |
| Collision/arrival | Ground and major route obstacles collide. Success requires configured contact/position/speed/tilt/dwell; passing overhead does not finish. Defaults are prototype values, not calibrated scenario rules. |
| Failure/result/retry | Complete delivery within the configurable 180-second training window. Preserve the recorded success time during voluntary practice after delivery. On retry, reset body/pose/velocity/controller/contact/timer/outcome and any enabled resource state, then verify a second run without leaving Play. |

## Implementation constraints

- Refine the saved Part2Flight scene; do not rerun guarded bootstrap authoring. It reuses map assets but has a physical controller instead of the observation transform mover/20m clamp. Do not attach both movement paths to one aircraft.
- The selected source was a legacy Unity 2019 project; Kontrola3 adaptations/limitations and provenance are in [architecture](architecture.md#part-2-physical-flight). Preserve pins and public boundaries; justify a controller replacement rather than assuming an imported package is compatible.
- Keep visual, controller, input, mission and camera responsibilities separate. PC/Touch feed shared commands and consistent instructions. The current Quest choice is direct immersive first/chase with a yaw-stabilized origin, independent HMD pose and head-following HUD; no room/monitor is required.
- Ground site assets using the [terrain-fit rule](geodata.md#flight-site-grounding): slight burial, upright buildings, slope-following pads and small bounded footings only when needed. Moving either site must refit its assets/markers/physical poses without silently relocating its horizontal anchor.
- Resident DSM collision and opt-in streamed building colliders are separate from visible tile meshes. Changing routes/streaming needs collision coverage checks; nine visible/loaded tiles do not establish released memory or Quest budgets.
- Aircraft/site parameters are configurable prototype assumptions, not professional/clinical validation. Require reviewed references for any first-aid/scenario outcome content.

## Data boundary for later integration

**Proposed inputs:** selected items/total payload mass, launch pose, destination/landing area and initial battery. **Proposed outputs:** outcome/reason, delivered items, arrival pose/time and remaining resources. These are responsibilities to preserve, not an approved schema or existing cross-part classes.

Current presets substitute Part 1. Later selection/interaction and a separate inventory GUI will represent loading; supplies need not visibly fit in a realistic container. That visual abstraction does not remove the proposal's load-response/energy learning goals. Add meaningful configurable effects after the short loop is stable.

## Next implementation sequence

1. Make small, playable Part 2 refinements from feedback. Preserve current PC/Quest behavior and use change-appropriate checks; the next exact feature is not fixed here.
2. Add load/energy effects and clear warnings/failure feedback, then integrate Part 1 loading and Part 3 handover through the boundary.
3. Use the project's nonperiodic Quest policy at substantial flight/input/rendering/integration milestones; routine laptop iteration remains independent of hardware. Record source, automatic/human evidence and limitations. Profile substantial work using the [existing procedure](workflow-profiling.md).

## Deferred or unresolved

- Telephone-to-ear interaction, furnished office, broader city/rural dressing, trees/livestock and patient animation are later work. A few useful landmarks outrank broad realism.
- First completion is outbound safe arrival. Return flight, final region/extent, calibrated aircraft parameters and final scenario tolerances remain open.
- Prefer deliberate, repeatable low-battery behavior over unexplained random wobble/crash. No universal patient-death timer has been accepted; deadlines/outcomes need reviewed scenarios.
- Detailed Quest ergonomics, comfort, extended stability and measured budgets remain follow-up validation. The retained AssetReview scene is a visual tool, not this mission or proof of those results.
