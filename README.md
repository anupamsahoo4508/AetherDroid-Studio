# AetherDroid Studio v3.0

**An ultra-lightweight, open-source, cyber-immune Android PC Wrapper, Next-Gen Sobel AI Keymapper, 360° Smart-Fit Controller, Crashpad Guardian & Device Security Fortress for Windows.**

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows .NET 4.8](https://img.shields.io/badge/Windows-.NET%204.8%20WPF-0ea5e9.svg)](#quick-start)
[![Live Showcase](https://img.shields.io/badge/Hugging%20Face-Live%20Space-f59e0b.svg)](https://huggingface.co/spaces/DevAnupam2008/AetherDroid-Studio)

> **Live Interactive Playground & AI Keymap Lab:**
> [Hugging Face Space (`DevAnupam2008/AetherDroid-Studio`)](https://huggingface.co/spaces/DevAnupam2008/AetherDroid-Studio) · Direct: [`devanupam2008-aetherdroid-studio.static.hf.space`](https://devanupam2008-aetherdroid-studio.static.hf.space)

---

## What's New in AetherDroid Studio v3.0?

- **360° Directional Rotation & Smart Screen-Fit (`ScreenFitAndRotationEngine`)**:
  - Instant **`↺ 90° Left (CCW)`** (`Ctrl+Alt+Left`), **`↻ 90° Right (CW)`** (`Ctrl+Alt+Right`), **`0° / 90° / 180° / 270°`**, Auto-Rotate sensor toggle, **`📐 Max Screen-Fit`**, and **`🪟 Side-by-Side Dock`** measuring real window chrome and monitor work area.
- **Zero-Confusion Smart Scroll & 1:1 Visual Studio (`KeymapEditorWindow`)**:
  - Clean full-bleed `1:1` overlay canvas with **zero Y-offset** and floating control bar.
  - Native **PC-Standard Page Keys** (`PgDn` scrolls down along a safe right track, `PgUp` scrolls up, plus `Invert` toggle), Mouse Wheel swipe, `Ctrl+Wheel` Pinch Zoom, **Smart Auto-Typing Shield** (auto-pauses keymap when Android keyboard opens), and **`Alt+Click` Instant Live Quick-Bind**.
- **Next-Gen Hybrid AI Engine (`AetherAiEngine`)**:
  - Detects Flutter/InAppWebView/Unity/Native engines, prunes UI XML trees to **leaf-only nodes** with IoU Non-Maximum Suppression (NMS), and runs a **3×3 Sobel Gradient + Radial Ring Vision (`LockBits`)** scanner so strategy/tycoon games never get spurious FPS Aim overlays.
- **Futuristic AI Flows & Time-Machine Snapshots**:
  - Live **Macro Recorder & Loop Runner**, **Hands-Free Auto-Scroll Reader**, **1-Click `aether_quick` Save/Restore Snapshots**, and **AI Auto-Tune**.
- **Crashpad & Lock Guardian (`CrashpadGuardian`)**:
  - Automatically terminates orphaned `D:\Android\Sdk\` crashpad handlers (strictly sparing Google Drive / Gemini crashpad processes), clears bugreport/temp bloat, and heals stale AVD `.lock` files when stopped.
- **8-Layer Cyber-Immune Device Security Fortress (`AndroidSecurityAuditor` + `ApkSecurityScanner`)**:
  - **Pre-Install Static APK Malware & Permission Gate** (SHA-256 + `ZipFile` signature/manifest scan).
  - Live **8-Point Device Security Score (`0–100`)**, 1-click **Cloudflare / Quad9 DoT Private DNS**, **Per-App AppOps Lockdown**, **`/proc/net/tcp` Live Socket Monitor**, **Network Kill-Switch**, **15s Clipboard Auto-Wipe**, and **`🚨 Panic Privacy Lock (Ctrl+Shift+L)`**.

---

## Copyright & Open-Source Legal Clarity

- **Your Original Creation (MIT License):** All code in `src/AetherDroid.cs`, `scripts/*.cmd`, `profiles/*`, and `hf-space/*` is original open-source software authored by Anupam Sahoo.
- **External Google / QEMU Components:** Proprietary Google Android SDK binaries (`emulator.exe`, `adb.exe`) and Play Store `.img` system images are **never** bundled — excluded via `.gitignore` and documented in [`NOTICE.md`](NOTICE.md).

---

## Quick Start (Windows + `.NET Framework 4.8`)

```cmd
git clone https://github.com/anupamsahoo4508/AetherDroid-Studio
cd AetherDroid-Studio
scripts\build.cmd
```
