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
- [README.md](README.md) — Human-facing introduction and quick start (Korean/English permitted); read when explaining the project or helping a new contributor start.
- [development.md](docs/project/development.md) — Human-facing onboarding, human-agent control handoffs, commands, GitHub workflow, and troubleshooting (Korean/English permitted); read before environment setup, Editor automation, tests, builds, or contributor onboarding.
- [architecture.md](docs/project/architecture.md) — Shared technical context for agents and maintainers (English); read before changing component boundaries or dependencies.
- [decisions.md](docs/project/decisions.md) — Accepted decisions and agent context (English); read before proposing or revising a design choice.
- [status.md](docs/project/status.md) — Implementation, verification, and repository-sharing context for agents and maintainers (English); read before planning work or reporting what is complete or shared.
- [geodata.md](docs/project/geodata.md) — Geographic data, coordinates, tile streaming, and limitations for agents and maintainers (English); read before changing map data or loading behavior. [data/README.md](data/README.md) is the human-facing regeneration guide (Korean/English permitted); [data/NOTICE.md](data/NOTICE.md) contains English data licence notices.

Read only the materials relevant to the current task unless broader context is necessary.

### Documentation Language

- Write LLM-facing instructions and context documents in English. This includes `AGENTS.md`, any extracted agent instructions, and the current architecture, decisions, and status documents.
- Human-facing documents such as `README.md` and `development.md` may use Korean, English, or a mixture, choosing clear wording for the team. Classify a document by its primary audience and purpose; an agent reading a human-facing guide does not make that guide English-only.
- For new or extracted documents, identify the audience and language in the index above. Preserve actual code identifiers, commands, paths, UI labels, source quotations, and original reference materials where translation would change their meaning.
- This policy governs repository documentation. Continue user-facing conversation and handoff instructions in the user's preferred language.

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
- Rendering pipeline: URP
- Version control: Git / GitHub

Read `ProjectSettings/ProjectVersion.txt` for the actual Unity Editor version.

Inspect `Packages/manifest.json` before assuming a package or XR framework is installed.

Do not invent existing components, package dependencies, or completed features.

### Human-Agent Unity Development Workflow

The user continues to give natural-language instructions in **Codex CLI** and can open **Unity Editor** alongside it to inspect, edit, and play the project. The agent uses **Unity CLI** as an execution tool; the user does not need to move the conversation to Unity CLI or routinely run its commands themselves.

Tool roles:

- **Codex CLI**: The conversation and coding agent that reads project context, edits files, invokes tools, and interprets results.
- **Official Unity CLI**: A separate command-line program that the agent uses to manage projects and send commands to Unity.
- **Unity Pipeline package**: The project-side integration that lets Unity CLI communicate with a running Unity Editor.
- **Unity Editor**: The shared environment in which changes take effect and the user can inspect scenes and play the simulator.

Prefer the official Unity CLI and Unity Pipeline integration for interactive development with a running Editor. MCP is an optional connection protocol, not a requirement for this workflow. Evaluate additional integrations or custom tooling only when the official tools do not cover a concrete need.

Distinguish Unity CLI commands such as `unity command` from launching the Unity Editor executable with arguments such as `-batchmode` and `-executeMethod`. The former can target an already running Editor through Pipeline; the latter starts a separate Editor process.

### Implementation and Feedback Loop

1. Inspect the repository state, relevant requirements, Unity version, and package manifest. If the Unity project has not been created yet, explicitly identify setup as pending rather than assuming it exists.
2. Check the installed Unity CLI's `--help` and connection status. Verify that commands target this project and the intended Editor instance. Discover the commands actually exposed by that connection instead of assuming a tool or capability is available.
3. Implement the requested change in code and assets. Use supported Editor commands or Unity Editor APIs for scene and prefab changes, preserving `.meta` files and GUID references.
4. Wait for asset import and script compilation to finish, then perform the relevant checks: automated tests, Play Mode execution, scene or component inspection, and rendered image capture when visual behavior matters. Run the project through Unity where accessible rather than stopping at source inspection.
5. Inspect logs and results, correct issues, and repeat the affected checks. If a check cannot be automated or a required connection is unavailable, state the limitation and provide a concrete manual verification procedure.
6. Hand the result back to the user with the scene or asset location, how to run it, controls, expected behavior, and what was actually verified. Incorporate the user's direct playtesting feedback into the next iteration.

The agent handles routine commands and debugging within the authorized task. Human involvement is appropriate for account sign-in or license prompts, direct assessment of usability and control feel, and physical Quest testing when those steps are needed.

### Editor Coordination and Verification Limits

- The user and agent work with the same project sources and assets. Coordinate scene edits and Play Mode control so they do not interfere with each other, and preserve the user's unsaved work.
- Make control handoffs explicit in commentary: say when automated verification starts, whether it will operate Play Mode or restart the Editor, and when the Editor is handed back. Routine work within the authorized task does not require approval for every command, but the user must be able to tell whose turn it is.
- After handing the Editor back, the user may explore, test, and edit independently; do not imply they must wait for agent instructions. The agent does not monitor or operate the Editor between requests.
- When requesting a human playtest, give the scene, steps, expected behavior, and useful feedback to return. Until the user finishes or hands control back, avoid Play/Stop, scene changes, Editor shutdown, and source edits that trigger a disruptive reload. Continue independent documentation or other non-interfering work where useful.
- Prefer the already open Editor for the next task. Before an operation that interrupts an active human session, coordinate completion and protect unsaved work. Announcing an interruption does not establish that an actively testing user has finished. Explain why a restart or batch run is needed; repeated opening and closing is not the normal iteration loop.
- With Pipeline connected, keep using the running Editor where practical; it does not need to be closed for each agent action. Agent access does not imply desktop mouse or keyboard control: rely on the commands and APIs actually available.
- A separate batch Editor cannot open the same project while its GUI Editor has it open. For batch tests or builds, coordinate a saved-and-closed Editor or use an isolated working copy. Do not bypass the project lock or discard unsaved work.
- Retain batch execution for reproducible tests, builds, and suitable rendering tasks. Graphics-disabled execution (`-nographics`) does not verify rendered output or visual quality.
- Distinguish host tool installation, project package configuration, a working Editor connection, successful compilation, runtime behavior, and device validation. An installed CLI or a successful temporary-project probe does not prove AirBridge integration works.
- Keep shared setup instructions reproducible. Avoid hard-coding a developer's absolute installation paths or credentials in committed files; obtain project versions from project settings and document any required local configuration.

### Development without a Headset

- Keep a documented PC-playable scene and controls so both the user and agent can exercise the core scenario without Quest hardware. Share drone, payload, battery, and mission logic between PC and VR input paths.
- Use XR input simulation when supported by the installed packages and development platform. Do not assume a particular simulator supports the host operating system.
- Report PC and simulated-input checks separately from physical Quest 3 checks. Headset tracking, VR comfort, on-device performance, and the Android build's behavior still require device validation.

Official integration references:

- [Unity CLI reference](https://docs.unity.com/en-us/unity-cli/reference)
- [Unity Pipeline package](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package)

### Existing Project and Workflow Demo

- This repository root is the Unity project. Read [development.md](docs/project/development.md) for onboarding, commands, output paths, and troubleshooting, and [status.md](docs/project/status.md) for the actual verification state. Read [architecture.md](docs/project/architecture.md) and [decisions.md](docs/project/decisions.md) before changing the bootstrap design.
- New contributors clone and open the existing project; do not create another project or rerun initialization. The committed demo is `Assets/_AirBridge/Scenes/WorkflowDemo.unity`. The one-time `WorkflowDemoSetup.Initialize` generator refuses to overwrite it and must not be made to run automatically on import.
- The demo uses primitives and generated materials. Do not download heavy sample projects, art packs, or geographic data to validate the development workflow. Required code/rendering/XR packages are distinct from optional content downloads.
- Keep the runtime independent of agent commands. PC keyboard and OpenXR controller bindings feed the same movement component; desktop XR initialization is disabled, while Android is configured for Quest. `Assets/XR/` is package-managed shared configuration; project-owned code and assets belong under `Assets/_AirBridge/`.
- Discover live commands for the installed Pipeline version. Before automated Play verification, enable background ticking when available, wait for domain-reload reconnection, prove that frames advance within the same Play session and test actual behavior, inspect Console errors, and inspect a rendered capture. Check that both samples are playing and refer to the same scene instance; a counter reset after stopping or reloading is not evidence of a frozen runtime. Restore temporary ticking settings afterward. A static screenshot or a Play-state flag alone is not runtime proof.
- Frame ticking and input focus are separate. For virtual-input tests in an unfocused Editor, use temporary Input System routing overrides and restore them afterward; do not make normal gameplay consume keyboard input from other application windows.
- Use `Artifacts/` for local logs, captures, test reports, and builds; it is ignored by Git. Do not commit caches, transient Editor connection descriptors, personal tool configuration, or credentials.
- Keep Android builds working from the beginning, even without a headset. Record a built APK separately from real Quest execution. Obtain an early Quest test before substantial environment or XR interaction work; do not claim tracking, comfort, controller behavior or device performance from PC tests.
- When changing controls, audit the PC and Quest bindings together and update each platform's instructions. Add relevant input tests, distinguishing synthetic XR devices from a native OpenXR session and physical controllers. The current VR validation path is an Android APK on Quest; desktop Editor/Link VR is not configured. Give reviewers the map-specific build entry point and ensure they test the same commit being reviewed.
- On CLI failures, distinguish C# compilation/Safe Mode, a wrong project target, a reload in progress, sandbox/cache/IPC restrictions, and missing local SDK modules before rebuilding the project or introducing replacement tooling. Preserve manual Editor operation if agent integration is unavailable.
- For unexplained process termination, inspect host memory and system termination logs. The initial laptop's `earlyoom` killed Android build Editors; this was a local resource failure. Clean up only helper processes proven to belong to the current failed task, coordinate any cleanup of the user's other apps, and do not disable system protection or commit host-specific workarounds as shared project requirements.
- A stale project lock can be inherited by Hub/helper processes even after an Editor failure. Verify the actual lock owners and protect unsaved work; restart only the confirmed stale owners instead of deleting the lock or repeatedly launching more Editors. Keep verified host-only launch workarounds in the troubleshooting guide, separate from shared build settings.
- Unity launch logs can include account identifiers or access tokens. Inspect and redact logs before quoting or sharing them; keep raw logs under ignored local output and report only the relevant sanitized evidence.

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

An initial bounded Inje-eup prototype exists; the final mission location and extent remain exploratory. Read [geodata.md](docs/project/geodata.md) before extending it. Preserve the offline pipeline, source provenance, attribution, and the distinction between coarse backgrounds, detailed tile residency, and actual measured device memory. Do not treat LOD or object visibility as automatic memory streaming.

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

### GitHub Sharing and Verification

- Distinguish a local commit, a push to a remote branch, a pull request, and a merge into the integration branch. Explain these stages when helping inexperienced contributors; pushing a feature branch does not establish that `main` contains it.
- Discover the remote and branch from Git rather than assuming a repository URL or branch state. Verify live remote refs and PR/merge state through available authenticated tools when needed. Local remote-tracking refs and an `update by push` reflog entry provide evidence of an earlier push, not a fresh remote query or PR/merge verification.
- Record meaningful sharing milestones in `status.md` with the baseline commit, branch, verification date, evidence, and unresolved checks. Replace obsolete setup statements such as "not committed or pushed" once the evidence changes. Keep historical validation results tied to the code that was tested; a push alone is not a new test run.
- If remote authentication is unavailable, report what local evidence establishes and what remains unverified. Keep credentials local and do not ask contributors to paste tokens into chat or documentation.
- Follow the user's existing authorization for commits, pushes, and merges. A documentation-update or status-check request alone does not establish publication authorization. Report local edits and remaining publication steps clearly.

### Supporting Team Members with Different Experience

- Expect different levels of familiarity with the project, Git, Unity, and agent-assisted development. Do not assume that another contributor has read this conversation, knows the terminology, or has completed the same local setup.
- Use a friendly, patient tone. When experience is unknown, give enough context for a beginner to follow, briefly explain unfamiliar terms on first use, and adapt as the contributor becomes comfortable. Treat questions and unexpected results as useful feedback; do not make someone feel at fault for unfamiliar tools.
- Explain the purpose of a change, why the proposed approach helps, its trade-offs, and its effect on teammates in clear, respectful language. Distinguish project requirements from recommendations and optional conveniences; build agreement through concrete reasoning rather than treating an agent's preference as authoritative.
- Adjust the level of explanation to the contributor. When human action is needed, say who acts next, name the application and relevant window or menu, give a short sequence of manageable steps, describe the expected result, and explain what feedback to return. Make clear whether the user should act or wait while the agent continues. Avoid unexplained jargon or repeatedly teaching basics to an experienced teammate.
- Keep users informed during long operations and before visible Editor changes, following the control handoffs in Section 3. Explain whether opening, closing, recompiling, or restarting is planned verification or recovery from a problem. At handoff, state the current Editor state and the user's next step so a beginner does not have to guess.
- Perform routine tool operations and checks within the authorized task rather than passing avoidable setup or debugging work to the user. Request human help for steps that need their account, judgment, device, or active editing session, and explain why their involvement is needed.
- The Codex CLI workflow in Section 3 is the default for this agent's collaboration with the user. Other contributors may work manually in Unity or use another compatible agent or editor; do not require everyone to adopt the same AI client or personal tooling.
- Put reusable onboarding, run instructions, controls, and troubleshooting in the README or relevant project documentation. Preserve team knowledge in the repository rather than relying on individual chats or one developer's memory.

### Shared Repository Content and Local Environment

Classify files by their role and contents before adding, modifying, staging, or committing them. A file being generated, hidden, or located inside the repository does not by itself determine whether it belongs in Git.

| Category | Examples and handling |
| --- | --- |
| Shared project content | Track project source and required assets with their `.meta` files, scenes and prefabs, `Packages/manifest.json`, `Packages/packages-lock.json`, and relevant `ProjectSettings/` files. Also track project documentation, portable tooling, and sanitized configuration templates. |
| Personal or machine-specific state | Keep installed Editor/CLI binaries, SDK/NDK/JDK installations, absolute installation paths, account sessions, license data, credentials, signing keys, device identifiers, transient connection ports, and personal Codex/Unity CLI/MCP settings local. Do not copy this state into shared project configuration. |
| Reproducible caches and working output | Normally exclude `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, IDE-generated files, build output, and routine test reports or captures. Required runtime assets are shared project content even when produced by a generator. |
| Large source data and deliverables | Choose Git, Git LFS, or external storage deliberately according to size, licensing, and team needs. Document provenance, retrieval, and generation steps; do not add large datasets or build/video artifacts to ordinary Git history by default. |

- Treat the committed Editor version, package manifest and lockfile, and shared project settings as the reproducible project definition. Do not change them merely to match one developer's installed tools; explain and coordinate changes that affect the team.
- Treat project package configuration and each person's tool installation, authentication, and Editor connection as separate setup steps. A fresh clone does not inherit another developer's working local environment. Check the current machine and connection instead of assuming prior validation applies to everyone.
- Prefer repository-relative paths and portable tool discovery. When local overrides are necessary, document them, provide a sanitized example where useful, and ensure the actual local override is excluded from Git. Never put real secrets in example files.
- Share project-scoped agent or MCP configuration only when its contents are portable, non-secret, and intended for the team. Review its contents rather than copying an entire personal configuration directory or assuming every agent configuration file must be shared.
- Review the tracked files, diff, and actual ignore behavior before staging or committing. `.gitignore` does not stop tracking a file already in Git. Identify accidental machine-specific changes and keep unrelated user work intact; avoid indiscriminate staging.
- In setup and handoff reports, distinguish changes committed or intended for Git from local environment changes and remaining per-user actions. State which machine, platform, and execution mode were verified without presenting local success as team-wide validation.

### Completion Reports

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

### Maintaining These Instructions

- Prefer a single root `AGENTS.md` while it remains reasonably readable. Do not split it merely because another section is added or an arbitrary line count is reached. Consider splitting when substantial specialized procedures or repetition make the shared rules difficult to find.
- If splitting helps, keep project context, essential rules that apply to every task, source-of-truth priorities, collaboration expectations, and a document index in the root `AGENTS.md`. Move detailed guidance by topic into clearly named Markdown files under `docs/project/`, reusing existing guides such as `development.md` where appropriate.
- In the same change, update the Project Documentation index in Section 2 with a repository-relative Markdown link, a short description, its audience and language, and an explicit condition for when each extracted document must be read. A file path alone is not a sufficient handoff. Agents must open the applicable linked documents before that work; do not assume linked files are loaded automatically with `AGENTS.md`.
- Move detailed instructions rather than maintaining duplicate copies. Leave a concise summary and reading trigger in the root, state the extracted document's scope, and preserve the meaning and priority of the original rules. Keep onboarding and procedures consistent with the code and other shared documents.
- After reorganizing, check that links resolve, applicable rules remain discoverable from the root, and no requirements were lost or contradicted. Report what moved and where contributors should look.

The ultimate objective is a complete, reproducible, collaborative Unity VR project that meets the course requirements.

