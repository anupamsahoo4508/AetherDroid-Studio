# DroidDesk Studio v2.0

**An ultra-lightweight, open-source, zero-bloat Android Emulator Control Hub, BlueStacks-Class Keymapper, Auto-AI UI Mapper, and Modern Device Selector for Windows.**

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows .NET 4.8](https://img.shields.io/badge/Windows-.NET%204.8%20WPF-0ea5e9.svg)](#quick-start)
[![Live Showcase](https://img.shields.io/badge/Hugging%20Face-Live%20Space-f59e0b.svg)](https://huggingface.co/spaces/DevAnupam2008/DroidDesk-Studio)

> **Live Interactive Playground & AI Keymap Designer:**
> [Hugging Face Space (`DevAnupam2008/DroidDesk-Studio`)](https://huggingface.co/spaces/DevAnupam2008/DroidDesk-Studio) · Direct: [`devanupam2008-droiddesk-studio.static.hf.space`](https://devanupam2008-droiddesk-studio.static.hf.space)

---

## Why DroidDesk Studio?

Heavy commercial Android players bundle ads, telemetry daemons, and multi-hundred-MB Chromium shells that choke dual-core / 8 GB RAM laptops. **DroidDesk Studio** compiles into a single **`~175 KB` native WPF executable** (`< 45 MB` RAM overhead) and talks directly to the Android Emulator's **QEMU Console TCP channel (`127.0.0.1:5554`)** and **ADB** for sub-2ms keymapping, visual HUD overlays, and one-click phone switching.

### Key Capabilities (v2.0)

- **BlueStacks-Class Keymapping Engine**:
  - **WASD 360° Joystick**, **Tap**, **Directional Swipe**, **FPS Mouse Aim (`F1` lock & look)**, **Left-Click Fire**, and **Multi-Tap Combo Macros**.
  - **Native Mouse Wheel → Smooth Touch Scroll**: Scroll any Android feed, browser, or Play Store page naturally with your laptop trackpad or mouse wheel.
  - **Visual Drag-and-Drop Keymap Studio**: Control palette, draggable swipe start/end handles, mouse-wheel WASD resize, opacity slider, and live lit HUD badges (`F12` instant Typing ↔ Keymap toggle).
  - **Per-App Auto-Profile Switching**: Automatically detects the active Android app and swaps to its dedicated keymap.
- **🤖 Auto AI Keymapping (2-Stage Hybrid Analyzer)**:
  - **Stage 1 (Accessibility UI Tree)**: Runs `uiautomator dump` over ADB to detect scrollable containers, search bars, bottom navigation tabs (`1..5`), back buttons (`ESC`), and primary buttons (`SPACE`, `E`, `Q`, `R`).
  - **Stage 2 (HUD Saliency Vision Fallback)**: For OpenGL/Unity games without UI XML nodes, scans a fast `screencap` bitmap for high-contrast HUD button centroids and binds `WASD` + `F1 FPS Aim` + `L-Click Fire` + action cluster automatically.
- **📱 Modern Phone & Tablet Device Selector**:
  - 1-click switching between **Google Pixel 8 Pro**, **Samsung Galaxy S24 Ultra**, **Compact Phone**, **ROG Gaming Phone 8 (Landscape)**, **Galaxy Tab S9**, **PC Desktop Standard**, and a **Custom Device Builder** (Width, Height, DPI, RAM, CPU Cores) — **100% preserving `userdata-qemu.img.qcow2`**.
- **🎮 Full PC-to-Phone Remote & Dockable Floating Side-Bar**:
  - Hardware keys (`Back`, `Home`, `Recents`, `Power`, `Vol+/-`, `Rotate`), PC-to-Phone keyboard text relay, clipboard paste, MP4 screen recording, virtual GPS coordinates, file push to `/sdcard/Download`, drag-and-drop APK installer, and **1-Click Turbo Boost** (`am kill-all` + `AboveNormal` QEMU priority).

---

## DroidDesk Studio vs. BlueStacks vs. Google Play Games Beta

| Dimension | DroidDesk Studio v2.0 | BlueStacks 5 / 10 | Google Play Games Beta |
| :--- | :--- | :--- | :--- |
| **Control Hub Footprint** | **`~175 KB` binary / `< 45 MB` RAM** | `~350–600 MB` (ads + web shell) | Heavy background launcher |
| **Ads & Bloatware** | **Zero (100% Open Source MIT)** | Sponsored apps & ads | Store-curated catalog only |
| **Min Hardware Target** | **2c/4t CPU, 8 GB RAM, Intel HD 4400** | 4+ cores recommended | 4+ physical cores + SSD + newer GPU |
| **Keymapping & AI Auto-Map** | **QEMU TCP + `uiautomator` + Vision AI** | Proprietary input driver (`vinput`) | Fixed per-game developer bindings |
| **ARM-Only 3D Game Translation** | Uses stock Google `x86_64` image | **Custom `houdini`/binary translator** | Native x86 PC/Android builds |

> **Honest Engineering Note:** DroidDesk beats BlueStacks in lightness, zero ads, open-source transparency, and instant UI/productivity keymapping on modest hardware (like Intel Core i5-4300U + Intel HD 4400). BlueStacks retains an advantage on heavy ARM-only 3D games due to its proprietary binary translator and DirectX/Vulkan graphics wrapper.

---

## Copyright & Open-Source Legal Clarity

- **Your Original Creation:** All original DroidDesk Studio code (`src/DroidDesk.cs`), scripts, keymap formats, and web showcase tools are **MIT-licensed** and safe to publish as your open-source project on GitHub and Hugging Face.
- **What is NOT Included:** Proprietary Google Android SDK binaries, `emulator.exe`, `adb.exe`, and Play Store `.img` files are **excluded** via `.gitignore` and must be installed by users from Google's official Android SDK. See [`NOTICE.md`](NOTICE.md).

---

## Quick Start (Windows + `.NET Framework 4.8`)

1. Install Android SDK + Platform Tools + Emulator (v34+ recommended for Intel HD 4400 OpenGL ES 3.0) and create an AVD (e.g., `PlayStore_PC`).
2. Compile `DroidDesk.cs` with zero external packages using the built-in Windows C# compiler:
   ```cmd
   scripts\build.cmd
   ```
3. Run `DroidDesk.exe`, pick a phone/tablet profile under **Device Profiles**, and click **Launch Emulator**.

---

## Project Structure

```text
DroidDesk-Studio/
├── src/DroidDesk.cs               # Native .NET 4.8 WPF Control Hub, Keymapper & AI Mapper
├── scripts/                       # Zero-dependency build & emulator helper scripts
├── profiles/                      # Built-in keymap presets & device profile templates
├── hf-space/                      # Hugging Face Docker Space (Interactive Showcase + Safeguard WAF)
├── .github/workflows/ci-build.yml # Windows .NET build CI + Node.js security/API test suite
├── ARCHITECTURE.md                # Deep-dive technical architecture
├── NOTICE.md                      # AOSP / Google SDK / QEMU legal notices
└── LICENSE                        # MIT License
```
