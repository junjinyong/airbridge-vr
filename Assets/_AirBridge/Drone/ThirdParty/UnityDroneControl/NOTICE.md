# Unity Drone Control source

Source: https://github.com/mihasm/unity-drone-control
Revision: `8f9eb2d057da013aa736a13d5a442d304bad9c90`
Retrieved: 2026-11-19 UTC. Upstream README explicitly declares MIT; that revision has no standalone LICENSE file or copyright header. Preserve the original source and README declaration; no copyright owner/year has been invented.

`Kontrola3.cs.txt` is the unmodified upstream text (UTF-8 BOM removed). `../../QuadcopterPid.cs` is the adapted runtime controller: namespaced, shared command input, fixed-step timing, mass-aware gravity bias, bounded integrals/tilt/thrust, resettable state, Unity 6 velocity API, and no per-step logging/debug UI. Its cascaded velocity/attitude/yaw loops, rotor force mixer and force-at-position approach derive from Kontrola3. This is an educational, uncalibrated model, not aircraft certification.
