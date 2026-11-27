# Part 2: drone flight implementation plan

Current scope/acceptance plan for refining the integrated PC/Quest milestone. [Status](status.md) records actual checks and limits; [decisions](decisions.md) records accepted choices. The proposal/course material remains the full-project baseline. A planned requirement is not evidence that it has been implemented or tested.

## Training goal and part boundaries

AirBridge is an educational emergency-drone operator prototype in a 119/emergency-response context. The integrated prototype starts on foot at the hospital and ends on foot at the patient after a physical flight.

| Part | Intended start/end | Integrated prototype | Standalone flight substitute |
| --- | --- | --- | --- |
| 1: report and loading | Receive report, choose/load supplies, move to control station | Voice call with subtitles, selectable supply requests, first-person loading and pilot-seat interaction | Preset AED and direct Start Flight |
| 2: flight | Ground takeoff, navigation, safe arrival/landing | Shared physical flight, compass and local approach hints | Same flight with result/retry |
| 3: handover and guidance | Confirm receipt/handover and provide reviewed first-aid guidance | First-person retrieval and delivery to caller, named receiver or marked table | Flight result/retry |

The integrated prototype uses the existing flight scene. It composes three options per stage and supports a preset or a single-stage practice start. `RescueScenario` tracks the requested supply type and quantity through the loop. Mixed-item inventory, payload/energy effects and reviewed medical guidance remain future work. [Scenario content](scenarios/README.md)

## Acceptance checks

| Requirement | Behavior to preserve or establish |
| --- | --- |
| Accepted drone | Use the Innerscene visual separately from control logic. Keep the primitive/review samples runnable; optional old-asset cleanup is not prerequisite work. |
| Controllable physics | Take off from ground, hover, translate, yaw, brake, descend and take off again after a soft intermediate landing in the same timed run. Keep isolated checks before route integration when changing the controller. Imported code alone does not establish realism. |
| Hospital start | Ground spawn on a launch pad with enough hospital/context cues; rise through input. Full interior/city is unnecessary. |
| First/chase views | Both PC and Quest; suitable framing/visibility/clipping as the aircraft tilts. Aircraft pose, camera look and HMD tracking remain distinct. |
| HUD/navigation | Speed, AGL, heading, time and a clue matching the selected route. Destination direction and range appear within 120 m. Keep the Touch Plus briefing and shared controls. Resource displays require an implemented battery/mass model. |
| Destination/handover | A translucent safe landing ring at each location with the selected receiver or drop-off outside the ring. Keep the approach visible without a vertical beacon. |
| Collision/arrival | Ground and major route obstacles collide. Success requires configured contact/position/speed/tilt/dwell; passing overhead does not finish. Defaults are prototype values, not calibrated scenario rules. |
| Failure/result/retry | Complete flight within 420 seconds on the current training courses. Reset physical state and timer on retry. Integrated flight retry preserves the loaded count. Repeat restarts the selected exercise at its designated stage. |

## Implementation constraints

- Refine the saved Part2Flight scene; do not rerun guarded bootstrap authoring. It reuses map assets but has a physical controller instead of the observation transform mover/20m clamp. Do not attach both movement paths to one aircraft.
- The selected source was a legacy Unity 2019 project; Kontrola3 adaptations/limitations and provenance are in [architecture](architecture.md#part-2-physical-flight). Preserve pins and public boundaries; justify a controller replacement rather than assuming an imported package is compatible.
- Keep visual, controller, input, mission and camera responsibilities separate. PC/Touch feed shared commands and consistent instructions. The current Quest choice is direct immersive first/chase with a yaw-stabilized origin, independent HMD pose and head-following HUD; no room/monitor is required.
- Ground site assets using the [terrain-fit rule](geodata.md#flight-site-grounding): slight burial, upright buildings, slope-following pads and small bounded footings only when needed. Moving either site must refit its assets/markers/physical poses without silently relocating its horizontal anchor.
- Resident DSM collision and opt-in streamed building colliders are separate from visible tile meshes. Changing routes/streaming needs collision coverage checks; nine visible/loaded tiles do not establish released memory or Quest budgets.
- Aircraft/site parameters are configurable prototype assumptions, not professional/clinical validation. Require reviewed references for any first-aid/scenario outcome content.

## Data boundary for later integration

**Proposed inputs:** selected items/total payload mass, launch pose, destination/landing area and initial battery. **Proposed outputs:** outcome/reason, delivered items, arrival pose/time and remaining resources. These are responsibilities to preserve, not an approved schema or existing cross-part classes.

The current exercises track a single supply type and a quantity. A mixed-item inventory can extend the loadout and connect it to load-response and energy effects. Supplies can remain abstracted inside the aircraft.

## Next implementation sequence

1. Refine the prototype's route and end-to-end handoff from play feedback.
2. Add multi-item loading, load/energy effects, clear warnings and reviewed scenario guidance.
3. Use the project's nonperiodic Quest policy at substantial flight/input/rendering/integration milestones; routine laptop iteration remains independent of hardware. Record source, automatic/human evidence and limitations. Profile substantial work using the [existing procedure](workflow-profiling.md).

## Deferred or unresolved

- Controller-pose handset tracking, a furnished office and broader city/rural dressing are optional refinements. A few useful landmarks outrank broad realism.
- First completion is outbound safe arrival. Return flight, final region/extent, calibrated aircraft parameters and final scenario tolerances remain open.
- Prefer deliberate, repeatable low-battery behavior over unexplained random wobble/crash. No universal patient-death timer has been accepted; deadlines/outcomes need reviewed scenarios.
- Detailed Quest ergonomics, comfort, extended stability and measured budgets remain follow-up validation. The retained AssetReview scene is a visual tool, not this mission or proof of those results.
