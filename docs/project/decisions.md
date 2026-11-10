# Accepted initial decisions

## 2026-11-11: Unity workflow bootstrap

- Use the existing repository root as the Unity project and preserve its documents and Git history. Do not introduce a nested Git repository or require Unity Cloud.
- Start with Unity **6000.3.24f1 LTS**, URP, Input System, and Unity OpenXR. `ProjectVersion.txt` and the package manifest/lockfile are authoritative for the exact versions.
- Use package versions compatible with the installed Editor's package requirements. The bundled URP template's older package numbers are not copied blindly.
- Build one lightweight shared scene with primitive geometry and generated materials. No external art, fonts, terrain datasets, or Asset Store content are needed.
- Share movement logic between PC and Quest inputs. Keep desktop Play available without a headset; enable OpenXR on Android rather than requiring an XR runtime on every contributor's desktop.
- Prefer the official Unity CLI and Pipeline for agent interaction with an open Editor, while preserving manual Editor use and batch tests/builds. Pin the resolved Pipeline dependency in Git; CLI installation and authentication remain local.
- Commit the generated scene, materials, project settings, package pins, tests, and `.meta` files. New contributors open the existing project rather than rerunning the bootstrap generator.
- Treat PC validation, Android APK construction, and physical Quest validation as separate milestones. Require early device validation before investing in expensive graphics or substantial XR-specific interactions.

Known trade-offs: the official Unity CLI is beta and Pipeline is prerelease; local Editor automation is therefore not a runtime dependency. The first host runs Ubuntu 26.04, outside Unity 6.3's documented Linux OS support list; success on that host does not establish support on all machines.

## 2026-11-11: Documentation language and GitHub reporting

- Write LLM-facing instructions and context documents in English. Human-facing onboarding and run guides, including `README.md` and `development.md`, may use Korean, English, or both. The index and language policy in [AGENTS.md](../../AGENTS.md) identify the current documents' roles.
- Keep reusable instructions in the root `AGENTS.md` while it remains readable. If detailed agent instructions are extracted, keep them in English and index their links, audience, language, and reading conditions in the root.
- Distinguish commits, pushes, PRs, and merges. Record sharing milestones and their evidence in [status.md](status.md); local push history does not substitute for live remote or PR verification. Document uncertainty when authentication prevents those checks.

## 2026-11-11: Bounded Gangwon geographic prototype

- The user authorized selecting a first 2×2km region and Editor verification. Use Inje-eup as a reversible sample, keeping the original workflow scene. Do not infer that all of Gangwon or this particular location is required by the course or final mission.
- Combine a small cached OSM extract with public Copernicus GLO-30 surface heights through an offline, reproducible conversion pipeline. Keep source/processed/runtime data separate, record hashes and coordinate assumptions, and preserve data licence notices and visible attribution.
- Start with 16 locally packaged additive tiles, a nine-tile detail window, coarse resident terrain, and explicit unused-asset cleanup. Avoid runtime data downloads, full-province imports, textures, or a new streaming package until a concrete need and Quest measurements justify them. The trade-off is simple bounded loading with possible activation/cleanup hitches, not a proven open-world framework.
- For the map survey, use WASD for heading-relative translation and left/right arrows for yaw; reset both position and rotation with R. Keep the original workflow scene's input profile, and apply control updates through Unity APIs without regenerating geographic assets.
