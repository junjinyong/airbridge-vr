# Part 2 flight and mission boundaries

## Training goal and part boundaries

Train a 119 drone operator to prepare a sortie, fly in changing conditions, identify a destination from clues and make a controlled landing. The player uses the same aircraft controls on PC and Quest across the three flight entries.

| Stage | Fixed exhibition · `RescueMission` | Selectable Inje practice · `RescuePractice` |
| --- | --- | --- |
| Part 1 · dispatch | Receive a 119 center order, load the blanket and sealed medicine kits, and take the pilot seat. | Hear a caller, confirm the requested supplies, load the required count and take the pilot seat. |
| Part 2 · flight | Arm from the live downlink, fly the pass, manage hazards and search the village. Land and release the blanket kit at the farmyard, then take off and land at the second yard. | Fly from the hospital to the site selected for the exercise and land on its pad. `Part2Flight` opens this stage alone with the default farmhouse route and fixed cargo. |
| Part 3 · receipt | Starts after stable landing at the final yard. The operator observes the resident retrieve the sealed medicine kit and enter the house. | After landing, the player returns to the ground view, unloads the supplies and completes the chosen handover. |

The [exhibition scenario](scenarios/mountain-dispatch.md) defines the fixed order and clues. The [practice guide](scenarios/README.md) owns the selectable content. Reviewed first-aid instruction remains part of the broader proposal.

## Acceptance checks

| What to check | Expected behavior |
| --- | --- |
| Aircraft and input | The Innerscene visual follows the physical aircraft. PC and Touch inputs command the same controller for takeoff, hover, translation, yaw, braking and precision descent. Solgae first/chase views share stabilized camera mounts. Free look changes view yaw, pitch and roll independently of the aircraft through the mouse and keys on PC or head tracking on Quest. |
| Solgae handoff and replay | Enter or left X connects and arms the aircraft. The Quest seat, downlink and receipt handoffs reset the eye anchor and horizontal bearing while preserving head elevation, roll and world up. The first downlink faces north. At the first yard, X unloads and the right stick relaunches after the witness view. Tap A/R to return to the console with cargo. Hold it for 1.2 seconds to return to the opening screen. After success, a tap repeats dispatch, and X/Enter also returns to the opening screen. |
| Solgae flight coaching | The monitor previews lift and brake. The real flight highlights lift until airborne, then brake until used or the aircraft leaves the launch area. Near the first yard, the precision-descent cue clears on a precision down command. The cues leave the sortie clock and route available. The Quest transmitter highlights the active stick direction or grip. |
| Solgae Quest flight controls | Active flight shows only the transmitter. Unload, relaunch, failure and a held reset switch to both Touch models and highlight the active input. The failure view holds the eye anchor at least 1.64 m above the crash surface. If the grip pose is lost or the active control is out of view, show the cue beside the objective. |
| Solgae guidance and hazards | Follow the road guide and descend through the low checkpoint. Its center is 10 m above the valley floor, with 2 m lateral and 1 m vertical tolerance beyond each edge. The flock strike region begins above 19.5 m relative to the valley floor at the checkpoint. There, a bird within an ellipsoid of 16 m horizontally and 6 m vertically from the hull counts as a strike. A clear overflight retains return guidance and blocks landing until a low outbound crossing. The guide leads toward the right-hand bypass and hides in the 108 m village circle after clearance. Rain appears in both views. The western gust causes drift, roll and loss of lift when uncorrected. Hazard frames hide offscreen and clip their existing strokes at the PC or Quest display boundary. |
| Solgae arrival | The 240 s deadline runs from arm to final landing acceptance and includes radio and the first resident pickup. The first yard has a 9.75 m radius and the roadside yard has a 6.65 m radius. Both require calm contact at speed at most 0.65 m/s and tilt at most 15° for 1.5 s. An impact above 1.95 m/s fails. Retry restores both loaded kits and the initial yard, clock and telemetry. |
| Solgae payload response | The 1 kg dry rig leaves with 1.50 kg total and relaunches with 1.14 kg after blanket release. In identical 1 s stick-input probes, the lighter aircraft should build more climb and forward speed. Both stages retain the same assisted targets and precision inputs. Retry restores the full first-leg mass. |
| Solgae debrief | The PC and Quest HUD show the recorded failure cause and one action for the next attempt. The final receipt shows the delivered count, arm-to-stable-landing time, remaining charge at that landing and the relative speed at touchdown for each accepted landing. Warnings carry no score penalty. Retry and replay clear the saved contact speeds and dismiss the result. |
| Solgae simulated instruments | The heading tape wraps through north. The ground-track cue appears under sufficient speed and heading divergence as a diamond on the tape or as an off-tape directional readout. The first-person 5° ladder is centered on aircraft heading. Looking away moves the marks toward the edge until they leave the view. Outside the HUD area the nose symbol becomes an arrow and `P`/`R` hide. The heading tape and clock stay readable. Chase view has a compact body-relative ladder with `P`/`R`. Time and altitude gain spend battery. Occlusion affects satellite count and radio signal. A weak link slows map updates, and poor fixes show an estimated area or hide the marker. |
| Inje arrival | Time limit 420 s. The HUD adds bearing and range inside 120 m. Require pad contact inside 3.5 m, speed at most 0.8 m/s and tilt at most 15° for 1.5 s. The Inje ground-impact threshold is 5 m/s. Soft intermediate landings allow takeoff again. Integrated practice then uses its selected handover. |
| Verification | Exercise the normal controller and actual pad contact in Play. Use native Quest checks at substantial rendering, input or integration changes and before the final demonstration. Record the exact artifact and human observations. [Validation](status.md#validation) |

## Implementation constraints

Keep visual, physical controller, input, camera and mission state separate. `QuadcopterPid` adapts the upstream Kontrola3 loops. The training thresholds and weather forces are prototype parameters. [Flight implementation and source](architecture.md#part-2-physical-flight)

Open the saved scenes for normal work. Solgae has its own relief and collision mesh. Inje practice uses a resident terrain collider and streamed building collision. When moving a site, refit its visible assets, collision, launch/arrival pose and handover anchors together, preserving the chosen horizontal position. [Grounding procedure](geodata.md#flight-site-grounding)

## Data boundary for later integration

Solgae tracks two prescribed supply types and their ordered custody. Inje practice tracks one supply type and a count. Proposed inputs for a freely selected mixed loadout are the selected items, total mass, initial battery and site poses. Proposed results include delivered items, elapsed time, outcome and remaining energy.

The fixed sortie implements kit-dependent handling, battery level and low-charge warnings. Load-dependent power consumption, depletion behavior and first-aid guidance based on reviewed sources remain planned. Return flight and calibrated aircraft or patient-outcome models require separate design decisions. [Requirements](requirements-review.md#남아-있는-일) · [Device validation](status.md#next-work)
