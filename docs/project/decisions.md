# Accepted project decisions

## Project baseline

AirBridge trains emergency-supply delivery in playable increments. The course PDFs govern academic deliverables and the [proposal](proposal.pdf) sets the wider scope. Use reviewed sources for first-aid content. Aircraft and weather behavior are educational approximations. Current implementation and evidence belong in [status](status.md).

## Fixed exhibition mission

- Keep the player in the role of the drone operator. The center briefing precedes the phone call. Dispatch gives the need for warmth so the operator interprets the shelf cards, then specifies the second kit. Let the operator correct a wrong choice before loading. Report the cause and a recovery action on failure, and the delivery count, time, charge and touchdown speeds on success. At the first stop, the pilot watches the resident collect the kit and head into the shed. Flight controls return after the resident starts walking away. The last landing hands off to the medicine pickup as the sortie ends.
- Anchor the entry menu in the operations center. Keep settings for the session. Teach one action at a time in the same fullscreen [Tutorial](part2-plan.md#training-flow) that pilots will see after boarding with cargo. Use the monitor only for preview. Allow a pre-liftoff skip in both modes. Continue empty training into [Flight Challenge](part2-plan.md#flight-challenge) for short exhibition turns. Keep arcade scores, routes and retries separate from delivery. Keep training outside the delivery score, restore the preferred view at launch and default the input diagram to Training only on both platforms. [Requirements](requirements-review.md#b-조종-인계와-pcquest-조작)
- Keep one flight model for the Tutorial and the sortie so pilots learn how cargo affects acceleration, coasting and braking. Assess individual controls in basic drills, then assess the result in free flight. Derive guidance from the actual pose without steering or scaling the pilot's input. Only spoken instruction may temporarily damp motion. Let pilots approach a frame from either side and accept a safe early landing without requiring a climb back to a teaching altitude. Preserve progress through mistakes and offer checkpoint recovery.
- Use a repeatable pass and obstacle layout for peer review. The world guide and chart lead to the village so the pilot searches using actual landmarks. Require a recoverable low crossing under the flock. Use an upright marker aligned with the approach to teach the right-hand transmission bypass. Keep the first yard tied to the red-roof equipment shed and the second yard to the upper road and waving resident.
- Signal which objects can be selected without revealing the correct kit. Show all eligible supplies in orange and reserve green for the aimed target. On Quest, aim with the right hand independently of head direction. The handset replaces the right controller during dispatch.
- Keep walking turns independent of flight sensitivity. Rotate around the tracked eye so a physical step does not cause an unwanted orbit. Default to Smooth and offer Snap 30°.
- Teach movement in chase view, then use the onboard view by default for delivery. Honor the selected starting view on retry and preserve the landing view between deliveries. The tracked headset retains pitch and roll when the origin realigns in yaw.
- Center the transmitter during flight. When an action needs the tracked Touch models, show both and highlight the relevant control. In Training only and Auto, hide the diagram throughout those phases so tracking loss cannot make it flicker. Off hides just the diagram. Allow overlap in Always for recordings. Show grip travel and engagement on the squeeze surface because OpenXR supplies no separate grip-touch signal on Touch. At a receipt, preserve the eye and hand poses. Fade only hand surfaces hidden by exposed soil to keep buttons legible without making them appear in front of the ground.
- Keep the ladder on aircraft heading and its zero line at world level. Orbit and head motion change the projection. Only the aircraft determines pitch and roll readings. Use a separate ground-track cue for drift and one immediate objective on the HUD. [Exhibition scenario](scenarios/mountain-dispatch.md)
- Print permanent room lettering on world surfaces so it reads as part of the operations center and obeys occlusion. Keep live instructions on the monitor, the controller cues and the HUD. Separate independent readouts with vertical rules, use arrows for input actions and keep fractions and compound units intact. Drive behavior from simulation state so copy changes cannot disable alerts.

## Standalone flight and selectable practice

Keep the three dispatch, route and handover choices independent in `RescuePractice` so one stage can change without rewriting the other two. The practice operator retrieves supplies on foot. The independent `Part2Flight` entry keeps the hospital-to-farmhouse sortie runnable while other stages change. Its compass and final 120 m range assist apply to these Inje exercises. [Stage boundaries](part2-plan.md) · [Practice content](scenarios/README.md)

## Shared aircraft and payload

Reuse the accepted Innerscene aircraft and adapted Kontrola3 controller. Separate input, mission state, visual model and physics to support the same flight logic on laptop and Quest. Keep active braking distinct from coasting and precision control. The primitive drone and candidate models remain available in the development samples. [Asset review](asset-review.md) · [Controller provenance](../../Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md)

Solgae uses two centered kit masses so pilots can compare first-leg handling with relaunch. Keep the assisted speed targets and approach controls the same in both legs. Approximate battery drain with elapsed sortie time and climb. A freely selected inventory and payload-dependent power consumption remain planned. [Model and assumptions](architecture.md#part-2-physical-flight)

## Geographic environment

Use the bounded fictional Solgae valley for the exhibition so visibility, obstacle placement and search clues can be authored together. Keep the offline 2×2 km Inje OSM/GLO-30 map for observation and practice, with source data, conversion tools, baked assets and attribution kept distinct. Inje keeps at most nine detail scenes loaded. Before expanding either map, identify the training need and measure memory and frame times on the device. [Geodata](geodata.md)

Ground site assets with slight burial, upright buildings and slope-following pads. Use a shallow, footprint-sized foundation where the slope would bury too much of a building. Preserve horizontal anchors and refit markers, collision and supporting surfaces together when sites move.

## Development and integration

- Use the pinned Unity project, URP and OpenXR with shared PC/Quest gameplay. Develop on the laptop and use the native Quest APK at major integration milestones and before the final demonstration. Keep human observations tied to the artifact tested.
- Use the official Unity plugin and CLI/Pipeline for agent-assisted work. Contributors can use the same Editor manually. Agree on control before Play, Stop, reloads or scene changes. Meta VR Agentic Tools with `metavr` remains an optional installation planned by the team. Avoid duplicate Editor-control plugins unless they fill an identified gap. [Tool setup](development.md#agent-plugins-and-skills)
- Use one short-lived branch per reviewable change. Merge after applicable checks, verify inclusion, then retire the completed branches while preserving unique work. GitHub owns PR history. [Team workflow](development.md#github-협업)

## Documentation and sharing

Keep project-wide agent rules and the document index in English. Contributor guides may use Korean and English. Keep design rationale here, run instructions in the development guide, verification by version in status and request coverage in the requirements review. Share source, required baked assets with their metadata, package pins and portable tools. Personal configuration, credentials, build output and diagnostics stay local. [Agent index](../../AGENTS.md) · [Sharing guide](development.md#git에-공유하는-것과-각자의-환경)
