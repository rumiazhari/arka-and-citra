# Android ARM64 prototype (0.1.0)
Separate platform/android worktree based on integrated architecture e9da6ae. Windows remains Forward+ and retains its original export preset and input.
- Godot 4.8 stable .NET, SDK 10.0.404; Android Mobile Vulkan, ARM64 only, debug APK, min SDK 24 and target SDK 36 as emitted by the exporter.
- Landscape touch controls: left drag moves; right drag rotates first-person view; top buttons switch camera, door, window, nudge, clinic. Clinic buttons re-enter village, toggle roof, dialogue. Release/cancel/focus loss clears movement. +/- adjusts isometric zoom.
- 30 FPS cap, 0.80 initial 3D scale, adaptive 0.55–1.00 based on 3-second mean frame time; Forward+-only effects disabled, lower shadow tier. Frame-time heuristic is not a device benchmark.
- Reuse JDK 17 and Android SDK (platform-tools, build-tools 36.1.0, platform 36); install matching official .NET Android export templates and configure SDK/JDK in Godot Editor Settings. Use standard local debug keystore; never commit it or APKs.
- Run scripts/verify.ps1 with pinned Godot console. Build with scripts/build-android.ps1 and absolute local Godot, AndroidSdk, JavaHome paths; the script exports then signs/verifies using Android SDK. Pass a new OutputName for rebuilds.
- Actual tests: Windows smoke/traversal/population suite PASS, mobile checks 8/8 with exit 0 both headless and on RTX 5060 Forward Mobile Vulkan. Mobile renderer warns about unsupported subsurface scattering; no S26 connected over ADB, so installation, touch feel, visual fidelity, temperature and FPS on S26 are not verified.
- Debug builds are for private sideloading, not Play Store publishing. No changes to story, geometry or PC branch.
