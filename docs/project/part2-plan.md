# Part 2 flight and mission boundaries

## Training goal and part boundaries

Train a 119 drone operator to prepare a sortie, fly in changing conditions, identify a destination from clues and make a controlled landing. The player uses the same aircraft controls on PC and Quest across the three flight entries.

| Stage | Fixed exhibition · `RescueMission` | Selectable Inje practice · `RescuePractice` |
| --- | --- | --- |
| Part 1 · dispatch | Receive a 119 center order, load one specified sealed kit, interact with the pilot console. | Hear a caller, confirm the requested supplies, load the required count and take the pilot seat. |
| Part 2 · flight | The pilot sees the real downlink at the station. Arming fades into the same aircraft view and releases the monitor camera. Fly the pass, manage hazards, search the village, then land safely in the receiving yard. | Fly from the hospital to the site selected for the exercise and land on its pad. `Part2Flight` opens this stage alone with the default farmhouse route and fixed cargo. |
| Part 3 · receipt | Starts after the stable landing. The operator observes the resident retrieve the kit and enter the house. | After landing, the player returns to the ground view, unloads the supplies and completes the chosen handover. |

The [exhibition scenario](scenarios/mountain-dispatch.md) defines the fixed order and clues. The [practice guide](scenarios/README.md) owns the selectable content. Reviewed first-aid instruction remains part of the broader proposal.

## Acceptance checks

| What to check | Expected behavior |
| --- | --- |
| Aircraft and input | The Innerscene visual follows the physical aircraft. PC and Touch inputs command the same controller for takeoff, hover, translation, yaw, braking and precision descent. First/chase views preserve independent head tracking on Quest. |
| Solgae handoff and replay | Selecting the seat aligns the initial view to the live monitor. Enter or left X connects and arms the aircraft, then the operator lifts off. A failed sortie returns to the console with cargo. After successful receipt, replay from dispatch or return to the start screen restores initial eye height, view, cargo and mission state. |
| Solgae guidance and hazards | The curved red guide follows the mountain corridor in the world and on the chart. Crossing into the 108 m village circle, before the last route sample, hides both guides for the rest of that sortie. Rain beads are visible in both views. Uncorrected gusts cause lateral drift, roll and loss of lift; the brake or an upwind stick correction helps steady the aircraft. The flock enters from the right before the wires require a detour on the right. The player identifies the house from visual clues. |
| Solgae arrival | Time limit 260 s. Require contact inside the 4.25 m receiving area, speed at most 0.65 m/s and tilt at most 15° for 1.5 s. An impact above 1.95 m/s fails. The resident faces the kit, reaches it, then turns and carries it through the doorway. A flight retry keeps the loaded kit. |
| Inje arrival | Time limit 420 s. The HUD adds bearing and range inside 120 m. Require pad contact inside 3.5 m, speed at most 0.8 m/s and tilt at most 15° for 1.5 s. The Inje ground-impact threshold is 5 m/s. Soft intermediate landings allow takeoff again. Integrated practice then uses its selected handover. |
| Verification | Exercise the normal controller and actual pad contact in Play. Use native Quest checks at substantial rendering, input or integration changes and before the final demonstration. Record the exact artifact and human observations. [Validation](status.md#validation) |

## Implementation constraints

Keep visual, physical controller, input, camera and mission state separate. `QuadcopterPid` adapts the upstream Kontrola3 loops. The training thresholds and weather forces are prototype parameters. [Flight implementation and source](architecture.md#part-2-physical-flight)

Open the saved scenes for normal work. Solgae has its own relief and collision mesh. Inje practice uses a resident terrain collider and streamed building collision. When moving a site, refit its visible assets, collision, launch/arrival pose and handover anchors together, preserving the chosen horizontal position. [Grounding procedure](geodata.md#flight-site-grounding)

## Data boundary for later integration

The current exercise tracks one supply type and a count. Proposed inputs for a mixed loadout are the selected items, total mass, initial battery and site poses. Proposed results include delivered items, elapsed time, outcome and remaining energy. Use these responsibilities when agreeing a data format.

Next work includes load-dependent flight and energy, readable low-battery warnings, and scenario guidance based on reviewed sources. Return flight and calibrated aircraft or patient-outcome models require separate design decisions. Device frame times and comfort are tracked in [status](status.md#next-work).
