<p align="center">
  <img src="assets/banner.png" alt="NV-Unlock View" width="780" />
</p>

# NV-Unlock View

**The 1-click turnkey bootable USB creator/updater, live Before/After GPU unlock viewer + Tensor benchmark, and AI/CUDA optimizer for [`physicsdolphin/nv-uefi-unlocker`](https://github.com/physicsdolphin/nv-uefi-unlocker) — zero scripts, zero PowerShell, zero CMD.**

> 🌐 **Languages:** English · [Français (README.fr.md)](README.fr.md) · [Step-by-Step Guide (HOW_TO.md)](HOW_TO.md)

---

## Why NV-Unlock View?

`nv-uefi-unlocker` is a remarkable UEFI tool, but setting up the USB stick and verifying the unlock usually means running PowerShell scripts manually (`Set-ExecutionPolicy`, `make-usbroot.ps1`, checking `SHA256SUMS`, placing `BOOTX64.EFI` and `ssdiag`), decoding raw hex registers in `loader.log`, and hunting through NVIDIA Profile Inspector & Windows Registry for AI/CUDA tweaks.

**NV-Unlock View** makes it **completely turnkey** — all inside a **single portable `.exe` (~700 KB)** you drop on your FAT32 boot USB stick, with **Dark (Deep Petrol-Green & Gold)** and **Light (Warm Cream & Gold)** themes and **auto EN / FR** detection:

- **🚀 Turnkey Bootable USB Creator & Updater (zero scripts / zero CMD)** — pick your FAT32 USB stick, pick a release, and click once: NV-Unlock View downloads official files, verifies published SHA-256 checksums, builds `\EFI\BOOT\BOOTX64.EFI` + `tx.ini` + `ssdiag`, and cleans conflicting legacy markers automatically.
- **🔍 Live Unlock Viewer & On-Demand Tensor Benchmark** — instant Before → After comparison in plain English/French (no raw hex required), live `ssdiag` check, and real `FP16→FP32` vs `FP16→FP16` Tensor Core benchmark (~0.05s, confirming `1.00×` full rate on silicon; stock 50% figure is estimated as `FP16→FP16 ÷ 2`).
- **⚡ 1-Click AI / CUDA Optimizer (multi-GPU & hybrid aware)** — native `nvapi64.dll` presets (`Force P2 = Off`, `Sysmem Fallback`, `10 GB Shader Cache`, `TdrDelay`, `RTD3`) + safe headless `TCC` toggle.

## Features

1. **Tab 1 — Before / After GPU Dashboard (Zero raw hex in your face)**
   - Color-coded Before (Amber stock bottleneck) → After (NVIDIA Green unlocked / Sky-Blue native max) comparison for everything `nv-uefi-unlocker` affects:
     - **AI / Tensor Speed (`FP16 · BF16 · TF32`)**: Stock 50% cap → 100% full speed (up to 2× AI throughput), with an **on-demand live `Benchmark` button** (~0.05s, native PTX via `nvcuda.dll`, zero CUDA Toolkit required) comparing `FP16→FP32` vs uncapped `FP16→FP16` directly on silicon — never runs automatically at startup. The displayed `~50% stock` baseline is estimated as `FP16→FP16 ÷ 2` (not measured on a locked boot).
     - **Hardware Feature Lock (`PLM`)**: Locked → Open
     - **Compute Units (`SM · CUDA · Tensor · RT · TPC · GPC`)**: Exact Before → After gain (e.g. GTX 1650 TU106 `14 → 36 SM`, `+1,408 CUDA`, Tensor & RT revived)
     - **Direct CPU VRAM Window (`ReBAR / BAR1`)**: Active size vs card maximum (`256 MB → 16 GB / 32 GB`)
     - **Workstation / Pro Features (`Quadro`)**
     - **Unlock Health & Windows Prerequisites**: Boot Integrity (Canary), NVIDIA GSP Firmware, Windows GPU Sleep (`RTD3`), plus **one-click inline `ssdiag` download & live register verification** right from Tab 1.
     - **Hardware Details**: Architecture, VRAM (with automatic ECC reservation note), Driver, VBIOS, PCIe link (with idle P-state context), Power Limit, L2 Cache.
   - Raw technical details (`BDF`, `PCI ID`, `PLM/SS0/SS1` hex registers) stay neatly tucked inside a collapsed expander.
   - **Version-independent** (`v2.2.x`, `v2.3.0-rc7`, and future releases) & **multi-GPU aware** — verified on both dual Workstation (`2× RTX A4000`) and **hybrid multi-GPU** rigs (display GeForce `RTX 3060` WDDM + headless Workstation `RTX A4000` TCC).

2. **Tab 2 — Turnkey AI / CUDA Optimizations (NVIDIA Control Panel + Windows)**
   - Native `nvapi64.dll` (DRS) integration — **zero DLL patching, 100% reversible**:
     - **One-click Recommended AI / CUDA Preset**:
       - `CUDA - Force P2 State = Off` (`0x50166C5E` — restores full P0 VRAM clocks during AI/CUDA)
       - `CUDA - Sysmem Fallback = Strict VRAM (No Sysmem)` (`0x10ECECC9` — zero surprise RAM crawl; all 3 modes selectable individually)
       - `Shader Cache Size = 10 GB` (`0x00AC8497`)
       - `Threaded Optimization = On` (`0x20C1221E`)
       - `Windows TdrDelay / TdrDdiDelay = 60s` (prevents 2s WDDM timeouts on heavy LLM prompts)
       - `GPU RTD3 Sleep = Disabled` (`EnableRuntimePowerManagement = 0`, keeps volatile UEFI unlock alive)
     - **Separate user-controlled options** with pedagogical hover tooltips:
       - **GPU Power Management Mode** (`0x1057EB71` — separate from 1-click preset with idle power note)
       - **Pure Compute `TCC` vs `WDDM` mode** (`nvidia-smi -i X -dm 1/0` — only enabled on headless Workstation/Quadro/Tesla GPUs with hard anti-black-screen protection)
       - **Turing GSP Firmware mode** (`enable-turing-unlock.ps1` equivalent — shown **only** when a Turing GPU `10DE:1E02..1FFF` / `2182..21D1` is detected)
     - **One-click Restore All Defaults** button.

3. **Tab 3 — Turnkey GitHub USB Stick Updater**
   - Prominent top **FAT32 USB Drive selector** (label, filesystem, free space + refresh + automatic warning if a removable stick is still `exFAT`/`NTFS`).
   - Fetches official releases (stable, pre-releases & hotfix `BOOTX64.EFI` binaries) directly from `physicsdolphin/nv-uefi-unlocker`.
   - **SHA-256 verification** against official `SHA256SUMS.*` entries before writing to your stick (fail-closed for release `.zip` when `SHA256SUMS.*` is present and whenever an entry is listed, plus post-copy hash verification on `BOOTX64.EFI` and `ssdiag`).
   - Automates `powershell -ExecutionPolicy Bypass -File make-usbroot.ps1` with unattended auto-boot (`i_know_what_i_am_doing = 0 / 5 / 10` in `tx.ini` on `v2.3.0+`, or the empty `i_know_what_i_am_doing.txt` marker on older releases), Quiet/Ultrafast console, Windows chainload, optional Turing `gpc_unlock`+`tpc_unlock`, and `rebar = auto` + `rebar_realloc = best-effort`.
   - Automatically removes conflicting legacy marker files when `tx.ini` is present, verifies `\EFI\BOOT\BOOTX64.EFI`, optionally downloads `ssdiag`, and cleans `%TEMP%`.

---

## Screenshots

| Tab 1 — Live Unlock & Tensor Benchmark (Dark, FR UI) | Tab 2 — Hybrid Multi-GPU AI / CUDA (Dark, FR UI) |
|---|---|
| ![Dashboard Dark Live Benchmark (FR UI)](docs/screenshots/dashboard-dark-fr.jpg) | ![AI / CUDA Hybrid Multi-GPU (FR UI)](docs/screenshots/ai-cuda-hybrid-dark-fr.jpg) |

| Tab 1 — GPU Status (Light) | Tab 2 — AI / CUDA Optimizations (Dark EN) |
|---|---|
| ![Dashboard Light EN](docs/screenshots/dashboard-light-en.jpg) | ![AI / CUDA Dark EN](docs/screenshots/ai-cuda-dark-en.jpg) |

<p align="center">
  <strong>Tab 3 — Turnkey Bootable USB Creator / Updater (Light)</strong><br/>
  <img src="docs/screenshots/updater-light-en.jpg" alt="USB Updater Light EN" width="85%" />
</p>

---

## Privacy, Security & Zero Bloat

- **Single portable `.exe` (~700 KB)** — No installer, no runtime download (uses built-in Windows 10/11 / IoT LTSC .NET Framework 4.8).
- **Zero telemetry, zero analytics, zero background services.**
- **Zero network activity** unless you explicitly click **Download ssdiag**, **Check GitHub Releases**, **Download & Install to USB Stick** (contacts `api.github.com` / `github.com` for `physicsdolphin/nv-uefi-unlocker`, while upstream `make-usbroot.ps1` fetches required GSP firmware blobs), or click the header version link (opens `releases/latest` in your browser).
- **Never modifies GPU registers or firmware** — Never writes GPU MMIO registers, never flashes VBIOS, never touches BIOS/NVRAM, and never formats drives. *(Tab 1's on-demand `Benchmark` runs read-only PTX compute kernels; Tab 2 applies user-requested DRS/Registry/TCC settings.)*
- **100% open-source C#** — Auditable and builds locally in 3 seconds with zero external dependencies.

---

## Hardware Testing Scope & Transparency

- **Live-tested on hardware:** Dual **RTX A4000** (`2× 10de:24b0`) and Hybrid **GeForce RTX 3060** (`10de:2487`, WDDM display) + **RTX A4000** (`10de:24b0`, TCC headless).
- **Unit-tested only (not yet hardware-tested by the author):** **Turing** (`RTX 20 / GTX 16` GPC/TPC unlock, GSP toggle, `sm_75` Tensor benchmark PTX) and **Ada** (`RTX 40`). Community test reports are welcome!
- **AI-assisted development:** Built with AI assistance, then reviewed, audited, and live-tested on hardware by the author.

---

## Quick Start

1. Copy **`NV-Unlock-View.exe`** to the root of your FAT32 `nv-uefi-unlocker` USB stick (or anywhere on Windows).
2. Double-click **`NV-Unlock-View.exe`** (auto-detects OS language: French OS → **FR**, all others → **EN**; instant **FR / EN** & **☀ / ☾** toggles in the top-right header).
3. See [HOW_TO.md](HOW_TO.md) for the complete beginner-friendly walkthrough (including first-time setup on an empty USB stick).

---

## Build from Source (Windows 10 / 11 / IoT LTSC)

No Visual Studio or SDK download required — uses the built-in Windows `.NET Framework 4.8` C# compiler (`csc.exe`):

```cmd
git clone https://github.com/Doc-Brown33/NV-Unlock-View.git
cd NV-Unlock-View
build.cmd
```

Compiles `dist\NV-Unlock-View.exe` with the embedded `NV / u_V` icon and runs the full automated test suite.

---

## Disclaimer

- This open-source software is provided **"AS IS"** under the [MIT License](LICENSE), without warranty of any kind, and is used **entirely at your own risk**.
- **NV-Unlock View** is an independent community project and is **not affiliated with, endorsed by, or sponsored by NVIDIA Corporation** or the upstream `physicsdolphin/nv-uefi-unlocker` maintainers. Product and trademark names are cited for identification purposes only.
- The authors accept **no liability** for any hardware damage, system instability, data loss, or warranty impact arising from the use of this tool, Windows/NVIDIA settings, or third-party UEFI bootloaders.

---

## Credits & License

- Companion GUI for **[`physicsdolphin/nv-uefi-unlocker`](https://github.com/physicsdolphin/nv-uefi-unlocker)** — all UEFI unlocking engineering, firmware safety guards, and `make-usbroot.ps1` belong to the upstream project.
- Licensed under the [MIT License](LICENSE). Use at your own discretion.
