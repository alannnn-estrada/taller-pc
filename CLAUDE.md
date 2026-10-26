# Taller PC – AR game for learning PC maintenance (Unity + Vuforia)

University project (TESI). The previous project (Café La Milpa AR menu, commit `6a84542` on `main`, web prototype in `web/`) was discarded by the professors. This branch (`pc-taller`) is the new one. Proposal: `Propuesta_AR_Mantenimiento_PC.docx` (mobile AR game for non-technical users: diagnose and fix a desktop PC; six levels; hints, score, safety rules; Image Target, Android).

Conventions (user): code and comments in English; user-facing UI text in Spanish; minimal comments; prefix shell commands with `rtk`; terse replies in Spanish ("caveman"); never commit secrets.

## Unity project (`Restaurant Menu/`, Unity 6000.6.7f1, URP, Vuforia 11.4.4, Input System)
Everything lives in `Assets/Taller/`; scene `Assets/Taller/Scenes/Taller.unity` (built by menu `Taller/Build Scene`, materials by `Taller/Build Materials`; rerun both after changing them).
- `Scripts/Core/` (asmdef `Taller.Core`, no Unity dependencies in the rules): `PcSim` (state of the PC, `Evaluate()` boot result, steady temperature), `Levels` (6 levels: dust, no power, no video, beeps, overheating, RAM upgrade), `PartInfo`, `Session` (all rules and scoring: start 100, safety/force/simple-first penalties, hints cost 5/10/15, 3 stars >= 85, 2 >= 60).
- `Tests/` (NUnit, 15 tests): every level is solvable, penalties, hints, panel gating. Run through Test Runner or MCP `run_tests`.
- `Scripts/App/`: `PcView` (the PC built from primitives, procedural textures, cables, fans, monitor; syncs from `PcSim`), `PcPart` (picking and glow), `Gen` (mesh/material helpers), `TallerRig` (cameras, orbit/pinch, tap picking, Table mode and AR mode via Vuforia image target created at runtime from `Resources/Taller/Marker.png`, width 0.15 m), `AudioKit` (procedural sounds), `TallerApp` (screens, progress in PlayerPrefs, actions), `TallerUi*.cs` (uGUI built in code, 1080x1920 reference: Home, Levels, Intro, Play HUD + part sheet, modals, tutorial, result), `UiHelpers`, `UiKit`, `Icons` (SDF-drawn icons).
- Fonts: Space Grotesk (titles/body) and JetBrains Mono in `Resources/Fonts` with OFL licences. No external 3D models: PC is procedural (no free CC0 PC-part models without login; Sketchfab needs an API token, never store it in the repo).
- AR: print `Assets/Resources/Taller/Marker.png` at 15 cm wide; `arScale` in `TallerRig` (0.1) scales the PC onto the card. Vuforia key lives in `Assets/Resources/VuforiaConfiguration.asset` (gitignored; paste the key in each machine). Vuforia tarball is gitignored (copy `Packages/com.ptc.vuforia.engine-11.4.4.tgz` by hand).
- Android: `Taller/Android/1 Switch Platform` then `Taller/Android/2 Build APK` writes `Builds/TallerPC.apk` (gitignored) and `Builds/last-build.txt`. min API 29 (Vuforia). Restart the editor if the Android module was installed while it was open. Real editor log: `Restaurant Menu/Logs/Editor.log`.
- MCP for Unity: `http://127.0.0.1:8080/mcp` (start from `Window > MCP for Unity`); can be driven over HTTP JSON-RPC. `Assets/Editor/UiTestDriver.cs` queues real pointer events (`UiTestDriver.Run(runner, "tap:Name", "wait:s")`, taps match Selectable names such as `Play`, `Level1`, `Start`, `Act_Clean`, `Tool_CompressedAir`, `Power`). Set the Game view to portrait 540x960 before screenshots; AR mode owns the render target so the Game view cannot be captured there.
- Lessons: runtime-created materials miss shader variants (use template assets in `Resources/Taller`); `LayoutElement` + `Image` with sliced sprites and a huge radius give giant preferred sizes (keep radius <= half the height); do not enter play mode before recompiling (domain reload kills Vuforia in play); `Screen` is shadowed by the app enum, so UI uses `AppScreen`.

## Pending
- Test on a real phone: AR tracking of the printed marker, camera permission only when AR is chosen, touch sizes, performance.
- Tune `arScale`, TextMesh label sizes on the PC, boot overlay timings, difficulty and copy with the professor's feedback.
- Optional: better 3D models (Sketchfab CC-BY via token), more levels, confidence/usability survey screen from the proposal's metrics, English/Spanish toggle.
- Regenerate the Sketchfab token (it was pasted in chat once).
- Old web prototype still in `web/` (not part of this project).
