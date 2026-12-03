# DroidDesk Studio Architecture

## 1. Dual-Channel Control Plane

1. **Low-Latency Input Injection (`127.0.0.1:5554`)**
   - `EmulatorTouchClient` maintains a persistent `TcpClient` (`NoDelay = true`) authenticated once via `%USERPROFILE%\.emulator_console_auth_token`.
   - Global `WH_KEYBOARD_LL` and `WH_MOUSE_LL` hooks filter strictly on `IsEmulatorForeground()`, keeping Windows typing untouched outside the emulator.
   - Touch events (`event mouse <x> <y> 0 <btn>`) avoid ADB shell spawn overhead (`< 2ms` dispatch).
   - **Multi-Touch Recovery:** When `WASD` movement is held and a `TAP` key (`SPACE`, `E`) fires, the dispatcher taps and immediately restores the active `WASD` drag vector so movement never stalls.

2. **ADB Management & Telemetry Plane**
   - Queries `adb devices`, `dumpsys SurfaceFlinger` (verifying hardware OpenGL vs SwiftShader), `dumpsys window` (per-app auto-profile switching), `pm list packages -3`, `screencap -p`, and `screenrecord`.

## 2. Two-Stage Auto AI Keymapping (`AiKeymapGenerator`)

- **Stage 1 — Android Accessibility Tree (`uiautomator dump`)**:
  - Parses XML node bounds, `clickable`, `scrollable`, `editable`, `content-desc`, and `resource-id` to bind `PgUp`/`PgDn` swipes, `/` search focus, `ESC`/`Back`, `1..5` bottom navigation tabs, and primary FAB actions.
- **Stage 2 — HUD Saliency Vision Fallback**:
  - When OpenGL/Unity/Unreal games expose `<= 3` UI nodes, captures `screencap -p` into a `System.Drawing.Bitmap`, scores a `12x8` right-side grid by local luminance variance + brightness saliency, and places `WASD` + `F1 FPS Aim` + `L-Click Fire` + action keys on detected HUD clusters.

## 3. Safe Device Profile Switching

- Updates `hw.lcd.width`, `hw.lcd.height`, `hw.lcd.density`, `hw.initialOrientation`, `hw.ramSize`, `hw.cpu.ncore`, `hw.device.manufacturer`, and `hw.device.name` in `config.ini` plus `emulator-user.ini` scale/window placement.
- Never deletes `userdata-qemu.img.qcow2`, preserving user accounts, Play Store logins, and installed apps.
