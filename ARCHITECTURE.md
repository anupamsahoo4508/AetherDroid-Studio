# AetherDroid Studio v3.0 Architecture

## 1. Dual-Channel Low-Latency Input & 360° Rotation Plane

1. **10-Slot QEMU Multi-Touch & Console Bridge (`127.0.0.1:5554`)**
   - `EmulatorTouchClient` maintains an authenticated `TcpClient` (`NoDelay = true`) dispatching rotation-aware `event send EV_ABS:ABS_MT_SLOT:...` events (`Slot 0` WASD, `Slot 1` continuous F1 FPS Aim, `Slot 2` Fire, `Slots 4..7` simultaneous Taps, `Slots 8..9` `Ctrl+Wheel` Pinch Zoom) plus `SendConsoleCommands(...)` for directional `rotate` steps.
   - `KeyboardHookCallback` & `MouseHookCallback` provide `Alt+Click` quick-bind, `Ctrl+Alt+Left/Right` 90° rotation, `Ctrl+Shift+L` Panic Privacy Lock, Smart IME Auto-Typing bypass (`mInputShown=true`), and safe edge-track `PgUp`/`PgDn`/MouseWheel scrolling.

2. **Multi-Target ADB & Physical Phone Plane (`AdbTargetHelper`)**
   - Discovers both local emulators (`emulator-*`) and real physical phones (USB & `adb connect IP:Port` Wi-Fi), guarding emulator-only `emu` commands cleanly.

## 2. Hybrid `AetherAiEngine` (Leaf UI Pruning + 3×3 Sobel Vision)

- **Stage 1 — Framework Classifier + Leaf-Only UI Tree + NMS**:
  - Identifies Flutter/InAppWebView, WebView, Unity/GLES, or Native Android UI; prunes enclosing clickable containers so only leaf nodes survive; suppresses overlaps with IoU > 0.35 NMS.
- **Stage 2 — `LockBits` 3×3 Sobel Gradient + Radial Ring Vision**:
  - Scans bottom/top navigation bars, left-thumb joystick radial symmetry, and right-corner action buttons without injecting spurious FPS reticles into strategy/management apps.

## 3. Crashpad Guardian & 8-Layer Security Fortress

- **`CrashpadGuardian`**: Uses `QueryFullProcessImageName` to strictly scope cleanup to `D:\Android\Sdk\`, purging orphan handlers, bugreports, and stale AVD `.lock` files only when QEMU is stopped.
- **`ApkSecurityScanner` & `AndroidSecurityAuditor`**: Pre-install SHA-256 + zip manifest permission scan, 8-point live security score, DoT Private DNS (`security.cloudflare-dns.com` / `dns.quad9.net`), AppOps privacy lockdown, `/proc/net/tcp` socket inspection, and Panic Lock.
