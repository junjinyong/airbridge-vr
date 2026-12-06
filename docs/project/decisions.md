# Accepted project decisions

## Project baseline

AirBridge trains emergency-supply delivery in playable increments. The course PDFs govern academic deliverables and the [proposal](proposal.pdf) sets the wider scope. Use reviewed sources for first-aid content. Aircraft and weather behavior are educational approximations. Current implementation and evidence belong in [status](status.md).

## Fixed exhibition mission

- Keep the player in the role of the drone operator. A 119 dispatcher gives a predefined order, the operator delivers one sealed kit and watches the resident collect it. The console interaction marks the handoff to piloting.
- Use the same mountain pass, weather zones, flock and transmission crossing on each sortie so peers can repeat the exercise. Both the world guide and chart lead only to the village. The pilot must use the road, red roof and waving resident to identify the yard.
- On foot, show the tracked Quest controllers and attach hints to the relevant hand. The receiver replaces the right model during dispatch. In flight, show the drone transmitter and recall its controls with left Y. Desktop displays the corresponding key. Use one immediate objective on the HUD. On Quest the right controller points at ground objects independently of head direction. Direct first/chase flight preserves HMD local tracking with a yaw-stabilized origin. [Exhibition scenario](scenarios/mountain-dispatch.md)
- Print permanent room lettering on world surfaces so it reads as part of the operations center and obeys occlusion. Keep live instructions on the monitor, the controller cues and the HUD.

## Standalone flight and selectable practice

Keep the three dispatch, route and handover choices independent in `RescuePractice` so one stage can change without rewriting the other two. The practice operator retrieves supplies on foot. The independent `Part2Flight` entry keeps the hospital-to-farmhouse sortie runnable while other stages change. Its compass and final 120 m range assist apply to these Inje exercises. [Stage boundaries](part2-plan.md) · [Practice content](scenarios/README.md)

Reuse the accepted Innerscene aircraft and adapted Kontrola3 controller. Separate input, mission state, visual model and physics to support the same flight logic on laptop and Quest. The fixed course carries a visible kit. A mixed-item inventory with mass and energy effects remains planned. The primitive drone and candidate models remain available in the development samples. [Asset review](asset-review.md) · [Controller provenance](../../Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md)

## Geographic environment

Use the bounded fictional Solgae valley for the exhibition so visibility, obstacle placement and search clues can be authored together. Keep the offline 2×2 km Inje OSM/GLO-30 map for observation and practice, with source data, conversion tools, baked assets and attribution kept distinct. Inje keeps at most nine detail scenes loaded. Before expanding either map, identify the training need and measure memory and frame times on the device. [Geodata](geodata.md)

Ground site assets with slight burial, upright buildings and slope-following pads. Use a shallow, footprint-sized foundation where the slope would bury too much of a building. Preserve horizontal anchors and refit markers, collision and supporting surfaces together when sites move.

## Development and integration

- Use the pinned Unity project, URP and OpenXR with shared PC/Quest gameplay. Develop on the laptop and use the native Quest APK at major integration milestones and before the final demonstration. Keep human observations tied to the artifact tested.
- Use the official Unity plugin and CLI/Pipeline for agent-assisted work. Contributors can use the same Editor manually. Agree on control before Play, Stop, reloads or scene changes. Meta VR Agentic Tools with `metavr` remains an optional installation planned by the team. Avoid duplicate Editor-control plugins unless they fill an identified gap. [Tool setup](development.md#agent-plugins-and-skills)
- Use one short-lived branch per reviewable change. Merge after applicable checks, verify inclusion, then retire the completed branches while preserving unique work. GitHub owns PR history. [Team workflow](development.md#github-협업)

## Documentation and sharing

Keep project-wide agent rules and the document index in English. Contributor guides may use Korean and English. Keep design rationale here, run instructions in the development guide, verification by version in status and request coverage in the requirements review. Share source, required baked assets with their metadata, package pins and portable tools. Personal configuration, credentials, build output and diagnostics stay local. [Agent index](../../AGENTS.md) · [Sharing guide](development.md#git에-공유하는-것과-각자의-환경)
