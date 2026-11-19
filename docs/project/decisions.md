# Accepted project decisions

Reviewed: 2026-11-19. This document records choices that currently govern implementation and their rationale. Implementation and verification are in [status.md](status.md); Git history retains superseded edits and setup chronology. Do not interpret a decision as a completed feature.

## Project baseline and shared logic

- Use the repository root as the Unity project. Contributors open the existing project instead of reinitializing it. No nested repository or mandatory Unity Cloud service is needed.
- Use Unity 6000.3.24f1 LTS, URP, Input System, and Unity OpenXR. Shared version files, package pins/lockfile, and settings govern the environment; changing them is a team decision rather than a way to match one machine's tools.
- Preserve a small primitive workflow scene alongside the separate map prototype. The primitive scene requires no external art pack; the map deliberately uses bounded, licensed geographic data and generated meshes.
- Feed shared movement and future mission/state logic from PC and VR input paths. Keep desktop Play independent of a headset; initialize XR on Android, with desktop XR disabled in the current configuration. The existing kinematic movement is a development scaffold rather than accepted realistic drone physics.
- Implement a coherent emergency-delivery/first-aid educational experience before expanding visual scope. The proposal is the baseline; scenario detail and physical approximations still need explicit decisions during implementation. Medical guidance must use predefined, reviewed references.

## Development integration and validation

- Use the official Unity plugin for Codex as the standard source of task-specific agent guidance, with official Unity CLI and the pinned Pipeline package as the execution path. Reuse maintained procedures to reduce command discovery and recovery mistakes. Users may work manually in Unity or use another compatible client. Runtime has no dependency on agent commands.
- Plan Meta VR Agentic Tools together with `metavr` for relevant Quest work; this is an adoption decision, not evidence of completed installation. Avoid redundant community editor-control plugins and duplicate skill copies unless an unmet need justifies an exception: overlapping instructions, hooks and shared state can add ambiguity or side effects. Complementary capabilities remain acceptable. The [development guide](development.md#agent-plugins-and-skills) owns installation and verification instructions.
- Preserve human/agent control handoffs and saved work. Prefer the existing Editor; use separate batch execution only with a saved/closed project or a suitable isolated copy. Do not bypass project locks.
- Use laptop-first iteration with relevant Editor/PC checks, automated tests, and Android builds when warranted. Treat compilation, rendered behavior, synthetic input, native OpenXR operation, and physical device measurements as distinct evidence.
- Quest checks are nonperiodic at substantial updates or major integration milestones, and before final demonstration. Ordinary changes/PRs do not wait for the next headset session. Apply the relevant device checklist when a device session is scheduled, rather than making the full checklist a universal merge gate.
- The initial map-device check is complete with user-confirmed visuals/controls; performance and more detailed QA remain follow-up work. Preserve the tested APK/commit distinction in [status.md](status.md).
- CLI/Pipeline prerelease behavior and host-specific workarounds are development-tool limitations, not runtime design requirements. Keep recovery guidance in [development.md](development.md) and measured latency analysis in [workflow-profiling.md](workflow-profiling.md).

## Geographic environment

- Use the Inje-eup 2×2km sample as a reversible geographic prototype. The final mission place and extent are not fixed by this implementation. Avoid province-wide open-world scope unless the mission and measured device budget justify it.
- Combine cached OSM features and Copernicus GLO-30 surface heights through an offline, reproducible pipeline. Separate original sources, processed JSON, conversion tools, and baked runtime assets; preserve coordinate assumptions, hashes, licences, and visible attribution.
- Keep sixteen locally packaged detail scenes, a nine-tile residency window, coarse resident backgrounds, and explicit unused-asset cleanup. This is bounded loading with possible activation/cleanup hitches, not a measured open-world framework. Additional streaming infrastructure requires a concrete need.
- Keep map survey controls separate from the primitive profile: heading-relative WASD/left-stick translation, left/right-arrow or right-stick X yaw, Q/E or right-stick Y height, and R/right A pose reset. Physical head orientation is independent of virtual rig heading. Scene edits use Unity APIs and preserve existing geographic asset GUIDs.
- Keep the map's existing first-person view as default and provide C/right B to toggle third-person chase view. PC Up/Down adjusts camera pitch (±80 degrees); chase mode orbits its target to keep the drone visible. Preserve yaw-based movement and Q/E height. Quest retains a fixed tracking-origin offset and independent HMD pose; desktop look must not rotate the tracked camera. Keep the replaceable drone visual separate from movement/input; this demo does not introduce flight physics or imply device comfort validation.

## Current milestone: Part 2 flight

- Implement the middle flight segment first: hospital ground launch, drone first/chase views, HUD/destination guidance, recognizable destination and a lying patient, controlled arrival/landing, result and retry. The detailed scope, acceptance checks and integration gaps are in [part2-plan.md](part2-plan.md); implementation status is separate.
- Part 1 ends after loading/control-station transition; Part 3 starts after successful flight and handles handover/guidance. For standalone Part 2, fixed mission/load data and a start button replace Part 1, and a result screen replaces Part 3. Preserve data boundaries without inventing existing interfaces.
- Initially build the drone-view experience on PC without requiring a furnished control room. Keep aircraft motion, camera output and HMD tracking separable; final Quest presentation remains to be chosen/validated. A stable short flight loop precedes dynamic payload/energy behavior and broader scenario integration.

## Asset review and cargo representation

- The user accepted the Innerscene drone's appearance on 2026-11-19 and subsequently chose it for the normal playable flight path, retiring the primitive visual there. Optional retention/isolation/removal of old assets is authorized after checking references; the separate primitive development test may remain. The accepted visual is now used in Part2Flight; primitive visuals remain in the retained observation/development samples. Optional cleanup is not required for this milestone. Cargo selection/loading will use controller selection plus an interaction action and a separate inventory GUI. Visible objects fitting inside a realistic drone container are not required. This abstracts cargo presentation, not the proposal's mass/battery behavior; inventory/loading and those systems remain unimplemented.
- The user approved continuing with the reviewed asset direction and active reuse of the other assets. Remaining presentation/integration work includes a portable AED/case, scale adaptation, OSM/slope road integration, and richer clothing/poses for people. Part2Flight now includes a simple clothed static face-up patient; animation remains deferred. Later review-scene checks of house enlargement, flat road seams and an arms-lowered pose are recorded in status. This approval is not proof of completed mission integration or device performance.
- The user confirmed that the asset-review controls work and the development UI is acceptable. Preserve that usable review path; do not polish away useful inspection information merely to simplify its appearance.
- Proposed road integration (not yet accepted): keep OSM geometry/coordinates as the map's geographic source, use selected modular pieces in bounded mission areas, and replace overlapping old road surfaces only where a detailed substitute is installed. Province-wide prefab tiling is not the default. Flat modular seam checks do not establish slope conformity or Quest performance.

## Short-lived branches and sharing

- Keep `main` as the long-lived integration baseline. Start a focused task branch from its updated state, including the task's related tests/documentation, and integrate reviewable increments promptly rather than accumulating unrelated work.
- At major milestones, perform the agreed Quest check before integrating that milestone. For routine changes, complete relevant laptop validation, then PR/review/merge without waiting for hardware.
- After merge, verify integration, preserve unique commits and uncommitted/untracked work, and retire the completed remote and local branches. Start the next task on a fresh branch. Account for squash/rebase merges and coordinate branches still used by teammates; do not bypass unexplained deletion safety checks.
- At handoffs, identify remaining unpublished work and the next integration/cleanup step. Use completion-based cleanup rather than an arbitrary age limit. Follow existing authorization for publication/merge; a documentation review does not authorize those actions.
- Distinguish commit, push, PR, merge, and branch deletion. Use live remote evidence when available and mark user-reported milestones honestly when authentication prevents verification. Never request or commit shared credentials.

## Documentation and reproducibility

- Write agent instructions, architecture, decisions, and status in English. Human-facing onboarding, data regeneration, and timing guides may use Korean/English. The [AGENTS.md](../../AGENTS.md) index defines audience and reading triggers.
- Keep `AGENTS.md` as a readable operating contract and conditional document index within the default instruction budget. Preserve each rule's purpose, trigger, required action, exceptions, and authorization boundary when merging wording; keep procedural detail in its existing canonical guide. Index any extracted guidance by purpose, audience/language, and explicit reading condition. Check links, source-to-destination coverage, and representative handoff/validation cases when reorganizing. Open existing guides on demand rather than preloading all documentation. This retains team-specific behavior without duplicated procedures or a per-developer budget override.
- Shared project content includes required generated assets and `.meta` files, portable tools, project settings, package pins, and documentation. Personal installs/authentication, raw downloads, caches, logs, captures, builds, and device identifiers remain local or use deliberately selected external storage/LFS. Git history is not the default store for large source data or videos.
