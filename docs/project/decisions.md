# Accepted project decisions

Reviewed: 2026-11-27 KST. Choices and rationale only; [status](status.md) records implementation/evidence, [architecture](architecture.md) records ownership. The proposal/course material remains the scope baseline; no approved standalone requirements document exists.

## Project baseline

- Use the repository root and shared Unity/URP/Input System/OpenXR pins. Opening a clone must not recreate the project or change versions to match one machine.
- Keep shared PC/Quest flight/mission logic, with desktop Play independent of a headset and native Android XR for Quest. Kinematic primitive/observation samples remain development scaffolds, not the physical flight model.
- Build a coherent educational emergency-delivery experience in playable increments before broad scenery expansion. Aircraft approximation and medical guidance must not imply operational/clinical validation; guidance requires reviewed sources.

## Part 2 first

The accepted first integrated milestone is hospital ground launch → first/chase flight with HUD/navigation → safe arrival beside a recognizable destination/patient → result/retry. Part 1 ends after report/loading and the control-station handoff; Part 3 begins with receipt/handover and reviewed guidance. Standalone Part 2 substitutes fixed mission/load data/start and a result screen, allowing flight iteration while scenario details change. The [Part 2 plan](part2-plan.md) owns boundaries/acceptance, not three speculative implementation frameworks.

The longer prototype uses a compass and a farm-road clue beyond 120 m. Within that range it displays bearing and distance to support the approach. The vertical marker was removed and a waiting caller identifies the delivery site. Exact narrative details remain scenario choices.

The current Quest demo uses **direct immersive first/chase views**, chosen by the user, rather than requiring a furnished room/monitor. Preserve HMD local tracking and separate aircraft tilt from camera look; use a yaw-stabilized origin and head-following world-space HUD. A future control-station output can reuse camera logic, but no room/monitor is required now. Comfort and measured performance remain validation work.

Evaluate/adapt the nominated unity-drone-control source rather than assuming an imported controller is realistic. The implemented approximation, parameters and provenance belong in architecture/source notices. Stabilize the short loop before adding configurable load/energy effects and broader integration.

## Asset and cargo representation

- Use the accepted Innerscene drone in normal Part 2 flight. Primitive visuals may remain in development samples; optional cleanup follows reference checks and must not displace milestone work.
- Reuse the positively reviewed assets where useful. Review-scene approval is not proof of completed mission integration/device performance; the [asset review](asset-review.md) owns candidate-specific findings and pending modifications.
- Use nearby selection to load the requested type and quantity, then retrieve the cargo after landing. Supplies remain abstracted inside the drone. A mixed-item inventory and cargo effects on mass and battery remain planned.
- Keep dispatch, flight and handover options independent so team members can edit or replace one stage without rewriting the other stages. Use a handset call with subtitles before loading, and an explicit in-world pilot-seat interaction before immersive flight. [Scenario guide](scenarios/README.md)
- Keep useful development inspection UI; the user accepted detailed readouts. Do not remove diagnostic value merely to reduce visual density.
- Detailed modular-road replacement is **proposed, not accepted/implemented**: retain OSM as geographic source, use pieces only in useful bounded areas and remove overlapping old surfaces there. Flat seam tests do not establish slope fitting or Quest budgets.

## Geographic environment

Retain the accepted low-poly Kenney style while improving the current flight corridor with muted ground variation, clustered trees and a few grounded homes. Reuse selected cached CC0 models; bake detail into the existing tile lifecycle rather than adding a runtime world generator. Preserve route/mission behaviour and leave approaches clear. Added vegetation, fields and homes are fictional scenery, separately identified from OSM/DEM truth. Exact bounds and rebake safeguards belong in [geodata](geodata.md#training-landscape-presentation); expand only after useful visual/device feedback.

Place site assets against sampled terrain with slight burial first. Keep buildings upright; follow gentle slopes for thin landing mats and the static patient. Use only footprint-sized shallow foundations when terrain variation would over-bury assets; do not create a tall, site-wide platform by default. Preserve horizontal site coordinates during terrain fitting. Future relocation must refit support, markers, collision and launch/arrival poses together.

Use the offline Inje-eup 2×2km OSM/GLO-30 sample as a reversible prototype, not a final mission location or province-wide open world. Keep provenance/licences, coordinate assumptions and separation of sources, conversion and baked runtime assets. Sixteen packaged tiles, a nine-detail-scene window and coarse background limit scope; this is not a measured memory budget. Expansion needs a mission reason and device measurements. The [geodata design](geodata.md) owns the technical contract.

## Development and integration

- Official Unity plugin skills plus CLI/pinned Pipeline are the standard agent path; runtime stays independent. This reuses maintained procedures while preserving manual Unity use and human/agent handoffs.
- Meta VR Agentic Tools with `metavr` is planned, not verified installed. Avoid duplicate/overlapping community Editor-control plugins or skill copies unless a concrete unmet need warrants an exception. Complementary tools are allowed; hooks, servers and persisted state can affect the same Editor even when another skill is selected. Setup/verification belongs in [development](development.md#agent-plugins-and-skills).
- Iterate primarily on laptop with relevant checks. Quest sessions occur at substantial updates/integration milestones and before final demonstration; ordinary changes do not wait for hardware. Distinguish compilation, PC rendering, synthetic input, Android/native XR and physical user/performance evidence.
- Prefer the existing Editor and coordinate active human work; repeated restarts, same-project batch instances or lock bypasses are not the normal loop. Host/CLI workarounds remain local tooling facts, not runtime dependencies. Commands/recovery are in development; latency evidence is in [profiling](workflow-profiling.md).
- Use focused, short-lived branches because small reviewed increments are easier to understand and integrate. Complete applicable validation, PR/review/merge, verify inclusion and retire both local/remote completed branches while preserving unique work. Exact authorization/safety rules are in [AGENTS](../../AGENTS.md) and the [Git workflow](development.md#github-협업); age alone does not justify deletion.

## Documentation and sharing

Agent instructions/architecture/decisions/status use English; contributor guides may mix Korean/English. Keep instructions and conditional index concise, procedures in their canonical guides, source/evidence in appropriate notices/status. Preserve purpose, triggers, exceptions and handoff details when compressing; do not turn specific safeguards into generic friendliness. [AGENTS](../../AGENTS.md) governs these rules.

Share source, required baked assets/metas, pins/settings, portable tools and docs. Keep caches, builds/raw diagnostics, credentials, host paths and personal installs local; choose LFS/external storage deliberately for large deliverables. This lets another contributor reproduce the project without inheriting personal state. The [sharing guide](development.md#git에-공유하는-것과-각자의-환경) owns the checklist.
