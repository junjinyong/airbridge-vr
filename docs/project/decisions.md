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
