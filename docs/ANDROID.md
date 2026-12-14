# Android ARM64 prototype (0.1.0)
Separate platform/android worktree based on integrated architecture e9da6ae. Windows remains Forward+ and retains its original export preset and input.
- Godot 4.8 stable .NET, SDK 10.0.404; Android Mobile Vulkan, ARM64 only, debug APK, min SDK 24 and target SDK 36 as emitted by the exporter.
- Landscape touch controls: left drag moves; right drag rotates first-person view; top buttons switch camera, door, window, nudge, clinic. Clinic buttons re-enter village, toggle roof, dialogue. Release/cancel/focus loss clears movement. +/- adjusts isometric zoom.
- 30 FPS cap, 0.80 initial 3D scale, adaptive 0.55–1.00 based on 3-second mean frame time; Forward+-only effects disabled, lower shadow tier. Frame-time heuristic is not a device benchmark.
- Reuse JDK 17 and Android SDK (platform-tools, build-tools 36.1.0, platform 36); install matching official .NET Android export templates and configure SDK/JDK in Godot Editor Settings. Use standard local debug keystore; never commit it or APKs.
- Run scripts/verify.ps1 with pinned Godot console. Build with scripts/build-android.ps1 and absolute local Godot, AndroidSdk, JavaHome paths; the script exports then signs/verifies using Android SDK. Pass a new OutputName for rebuilds.
- Actual tests: Windows smoke/traversal/population suite PASS, mobile checks 8/8 with exit 0 both headless and on RTX 5060 Forward Mobile Vulkan. Mobile renderer warns about unsupported subsurface scattering; no S26 connected over ADB, so installation, touch feel, visual fidelity, temperature and FPS on S26 are not verified.
- Debug builds are for private sideloading, not Play Store publishing. No changes to story, geometry or PC branch.

## Portrait HUD (0.2.0)
- Android handheld orientation locked to portrait; desktop window and input remain unchanged.
- Village: compact location header, circular thumb joystick, swipe-to-look across unobstructed world, stacked door/window/nudge actions, camera switch and zoom, clinic route. The same rectangles drive hit tests and visuals; joystick displacement uses viewport width on both axes.
- Clinic: compact header and bottom action row replace the desktop status overlay; conversation panel uses portrait width. Existing dialogue remains a preview, not an implemented branching quest.
- Isometric framing compensates for narrow aspect ratios. Mobile performance profile is unchanged. Desktop Mobile Vulkan preview: --resolution 480x1040 --rendering-method mobile -- --mobile-preview.
- S26 touch, cutout clearance, thermals and frame rate require actual connected device verification.

- Validation on 2026-12-14: full scripts/verify.ps1 PASS (P00/P01/P02/P02B/ARTINT/P03/P03B/mobile); mobile 9/9. Android v0.2.0 APK signature v2/v3, ARM64, zipalign and manifest screenOrientation=1 verified. Exporter apksigner.bat warning resolved by signing via Java as in build script; themed-icon warning remains. Physical device not connected.
