<p align="center">
  <img src="assets/logo-512.png" alt="NV-Unlock View Logo" width="128" />
</p>

# NV-Unlock View

**A sleek, portable Before/After GPU dashboard, AI/CUDA optimizer & turnkey GitHub USB updater for [`physicsdolphin/nv-uefi-unlocker`](https://github.com/physicsdolphin/nv-uefi-unlocker).**

> 🌐 **Languages:** English · [Français (README.fr.md)](README.fr.md) · [Step-by-Step Guide (HOW_TO.md)](HOW_TO.md)

---

## Why NV-Unlock View?

`nv-uefi-unlocker` is a remarkable UEFI tool, but checking what actually got unlocked usually requires decoding raw hex registers inside `loader.log`, running PowerShell scripts manually (`Set-ExecutionPolicy`, `make-usbroot.ps1`, matching `SHA256SUMS`, placing `BOOTX64.EFI` and `ssdiag`), and hunting through NVIDIA Profile Inspector & Windows Registry for AI/CUDA tweaks.

**NV-Unlock View** brings everything together in a **single portable `.exe` (~625 KB)** you can drop directly on the root of your boot USB stick — with a frameless modern UI, **Dark (Deep Petrol-Green & Gold)** and **Light (Warm Cream & Gold)** themes, **auto EN / FR** detection (French OS → FR, all others → EN), and a centered watermark:

1. **Tab 1 — Before / After GPU Dashboard (Zero raw hex in your face)**
   - Color-coded Before (Amber stock bottleneck) → After (NVIDIA Green unlocked / Sky-Blue native max) comparison for everything `nv-uefi-unlocker` affects:
     - **AI / Tensor Speed (`FP16 · BF16 · TF32`)**: Stock 50% cap → 100% full speed (up to 2× AI throughput), with an **on-demand live `Benchmark` button** (native PTX via `nvcuda.dll`, zero CUDA Toolkit required) comparing `FP16→FP32` vs uncapped `FP16→FP16` directly on silicon — never runs automatically at startup.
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
       - `CUDA - Sysmem Fallback = Strict VRAM / Prefer No Sysmem Fallback` (`0x10ECECC9` — zero surprise RAM crawl; all 3 modes selectable individually)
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
   - **Fail-closed SHA-256 verification** against official `SHA256SUMS.*` before writing to your stick.
   - Automates `powershell -ExecutionPolicy Bypass -File make-usbroot.ps1` with unattended auto-boot (`i_know_what_i_am_doing = 0 / 5 / 10` in `tx.ini` or `.txt` on older versions), Quiet/Ultrafast console, Windows chainload, optional Turing `gpc_unlock`+`tpc_unlock` and `rebar = auto` + `rebar_realloc = best-effort`.
   - Automatically removes stale legacy marker files when `tx.ini` is present (prevents mixed-config boot refusals), verifies `\EFI\BOOT\BOOTX64.EFI`, optionally downloads `ssdiag`, and cleans `%TEMP%`.

---

## Screenshots

| Tab 1 — GPU Status (Light) | Tab 2 — AI / CUDA Optimizations (Dark) |
|---|---|
| ![Dashboard Light EN](docs/screenshots/dashboard-light-en.jpg) | ![AI / CUDA Dark EN](docs/screenshots/ai-cuda-dark-en.jpg) |

<p align="center">
  <strong>Tab 3 — USB Stick Updater (Light)</strong><br/>
  <img src="docs/screenshots/updater-light-en.jpg" alt="USB Updater Light EN" width="85%" />
</p>

---

## Privacy, Security & Zero Bloat

- **Single portable `.exe` (~625 KB)** — No installer, no runtime download (uses built-in Windows .NET Framework 4.8).
- **Zero telemetry, zero analytics, zero background services.**
- **Zero network activity** unless you explicitly click **Download ssdiag**, **Check GitHub Releases**, or **Download & Install** (only contacts `api.github.com` / `github.com` for `physicsdolphin/nv-uefi-unlocker`).
- **Read-only on your GPU** — Never writes GPU registers, never flashes VBIOS, never touches BIOS/NVRAM, never formats drives.
- **100% open-source C#** — Auditable and builds locally in 3 seconds with zero external dependencies.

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
