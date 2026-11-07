# AGENTS.md

## 1. Project Context

AirBridge is a Unity-based VR educational simulator developed as the final team project for **Seoul National University's Introduction to VR/AR and Practice (001), Fall 2026**.

The project simulates drone-based emergency supply delivery and on-site first-aid guidance using Meta Quest 3.

The original proposal includes:

- Emergency scenario-based supply selection
- Drone payload mass and battery simulation
- VR drone operation from a control station
- Delivery and supply handover
- First-aid instructional guidance and feedback

The primary objective is a functional, demonstrable VR educational experience rather than a production-grade autonomous drone system.

## 2. Repository Context and Reference Materials

Before making significant changes, inspect the relevant project documents.

### Course References

Location: `docs/course/`

- `syllabus.pdf` — Course syllabus
- `orientation.pdf` — Course orientation materials
- `project.pdf` — Official project requirements

These materials provide academic constraints, expected deliverables, and relevant course concepts.

Do not assume that all referenced materials have already been added.

### Project Documentation

Location: `docs/project/`

- `proposal.pdf` — Original AirBridge project proposal
- `requirements.md` — Current project requirements
- `architecture.md` — System design
- `decisions.md` — Accepted architectural decisions
- `status.md` — Current implementation status and pending work

Read only the materials relevant to the current task unless broader context is necessary.

### Source-of-Truth Rules

When information conflicts:

1. Official course requirements govern academic deliverables and evaluation constraints.
2. The current codebase and tests establish what is actually implemented.
3. Accepted project requirements and architectural decisions govern agreed design choices.
4. The original proposal defines the intended baseline scope unless subsequently revised.
5. Agent conversations and historical snapshots are supporting context, not authoritative specifications.

If a conflict cannot be resolved from these sources, describe it explicitly rather than silently choosing an interpretation.

Distinguish confirmed requirements from suggestions, assumptions, and experimental ideas.

## 3. Technical Environment

- Engine: Unity
- Language: C#
- VR target: Meta Quest 3
- Build target: Android
- Rendering pipeline: URP (planned)
- Version control: Git / GitHub

Read `ProjectSettings/ProjectVersion.txt` for the actual Unity Editor version.

Inspect `Packages/manifest.json` before assuming a package or XR framework is installed.

Do not invent existing components, package dependencies, or completed features.

## 4. Code Organization

Project-owned Unity content should normally be placed under `Assets/_AirBridge/`.

Primary feature boundaries:

- `Core/` — Shared interfaces, events, and data models
- `Environment/` — Terrain, buildings, roads, geographic environment
- `Drone/` — Drone movement, payload, energy consumption
- `VR/` — XR input and VR interactions
- `Mission/` — Emergency scenarios, delivery flow, first-aid guidance
- `UI/` — User interface and simulation feedback
- `Scenes/` — Unity scenes
- `Editor/` — Editor-only tooling and asset generation
- `Tests/` — Automated tests

Prefer clear module boundaries over direct dependencies between unrelated features.

Do not introduce unnecessary frameworks or abstractions.

## 5. Unity-Specific Development Rules

- Preserve Unity `.meta` files and GUID references.
- Do not regenerate or delete `.meta` files unnecessarily.
- Prefer Force Text asset serialization.
- Avoid manual YAML modifications to complex scenes or prefabs when Unity Editor tooling is safer.
- Keep scenes and prefabs modular to minimize merge conflicts.
- Avoid modifying shared scenes without coordination.
- Do not modify unrelated assets or project settings.
- Keep Editor-only code separate from runtime code.
- Consider Quest 3 performance constraints when implementing graphics or simulation features.

When implementing a feature, make its dependencies and required scene or prefab setup clear.

A C# script compiling successfully does not prove that the Unity scene or VR integration works correctly.

## 6. Geographic Data and Environment

The team is considering an OSM/DEM-based environment using geographic data from Gangwon Province.

This approach is exploratory and may be adjusted.

If geographic data is used:

- Maintain separation between source data, conversion tools, and Unity runtime assets.
- Prefer reproducible processing pipelines.
- Document coordinate systems and conversion assumptions.
- Record dataset provenance and licensing requirements.
- Avoid committing unnecessarily large generated files.
- Use Git LFS or external storage where appropriate.

Do not expand the geographic simulation scope without considering project deadlines and Quest 3 performance.

## 7. Simulation and Medical Guidance

The simulator is an educational prototype.

- Keep drone physics and battery calculations explicit and documented.
- State simplifying assumptions when using approximate physical models.
- Prefer configurable scenario data over hard-coded behavior.
- Use predefined, reviewed first-aid guidance content.
- Do not generate authoritative medical instructions without an approved reference.
- Do not represent simulation results as clinically or operationally validated.

Prioritize a coherent, working simulation over unnecessary realism.

## 8. Git and Collaboration

- Work on task-specific branches.
- Review the current repository state before editing files.
- Keep changes focused on the assigned task.
- Do not overwrite unrelated work.
- Preserve existing public interfaces unless changes are justified and coordinated.
- Update relevant documentation when architecture or behavior changes.
- Use pull requests for integration when practical.

When reporting completed work, include:

- What changed
- Why it changed
- Relevant files
- Tests or validation performed
- Known limitations and remaining work

Do not claim successful execution, Unity compilation, or Quest 3 testing unless actually verified.

## 9. Agent Sessions and Handoffs

The optional `agent-history/` directory may contain reviewed snapshots of previous agent sessions.

These records can help recover historical reasoning, but they are not automatically authoritative.

- Do not commit Codex credentials, API keys, or private configuration.
- Do not commit the complete local `~/.codex/` directory.
- Inspect exported session logs for sensitive data before sharing.
- Associate exported sessions with relevant Git commits where possible.
- Treat historical sessions as read-only records.
- Do not attempt to merge raw session logs as if they were ordinary source files.

For long-term shared context, update project documentation rather than relying exclusively on conversation history.

## 10. Testing and Validation

For each relevant change:

1. Check the affected code and dependencies.
2. Run available automated tests when possible.
3. Verify Unity serialization and asset references where applicable.
4. Perform Unity Editor testing when accessible.
5. Perform Quest 3 device testing for VR interaction and runtime performance when accessible.

Distinguish automated verification from manual verification.

If Unity Editor or Quest 3 hardware is unavailable, explicitly state that limitation.

## 11. Development Priorities

Follow this general order unless project requirements change:

1. Establish a working Unity and Quest 3 environment.
2. Implement the basic drone control and mission flow.
3. Integrate supply selection, payload effects, and battery simulation.
4. Implement delivery handover and emergency guidance.
5. Complete end-to-end VR integration and testing.
6. Improve geographic detail, visual quality, and performance.
7. Prepare final academic deliverables and demonstration materials.

The final academic deliverables and deadlines are defined by the official course guidelines.

Avoid prioritizing optional visual features at the expense of completing the core scenario.

## 12. General Agent Behavior

- Prefer simple, maintainable solutions appropriate for a four-person student project.
- Explain significant design trade-offs.
- Ask for clarification when a major requirement is genuinely ambiguous and cannot be reasonably resolved.
- Avoid unnecessary large-scale refactoring.
- Do not assume proposed features have been implemented.
- Keep code and documentation consistent.
- Clearly communicate uncertainty and incomplete verification.

The ultimate objective is a complete, reproducible, collaborative Unity VR project that meets the course requirements.

