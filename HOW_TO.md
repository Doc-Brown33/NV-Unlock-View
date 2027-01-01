# HOW TO / GUIDE D'UTILISATION — NV-Unlock View

[🇬🇧 English Guide](#-english-guide) · [🇫🇷 Guide en Français](#-guide-en-français)

---

## 🇬🇧 English Guide

> [!IMPORTANT]
> **Disclaimer:** Open-source software provided **"AS IS"** under the [MIT License](LICENSE), without warranty of any kind. Independent tool (not affiliated with NVIDIA Corporation or `physicsdolphin/nv-uefi-unlocker`). You use this tool, Windows/NVIDIA settings, and third-party UEFI bootloaders **entirely at your own risk**; the authors accept no liability for hardware damage, instability, data loss, or warranty impact.

### 1. First-Time Setup on an Empty USB Stick (or Existing Stick)
- **No legacy MBR boot sector or flashing tool is needed!** UEFI boots **any FAT32 partition** that contains `\EFI\BOOT\BOOTX64.EFI`.
- If your USB stick is brand-new and formatted as `exFAT` or `NTFS` (common on 64 GB+ drives), format it as **FAT32** first (500 MB is plenty).
- Copy **`NV-Unlock-View.exe`** to the root of your USB stick (e.g. `G:\NV-Unlock-View.exe`) and double-click it.
  - Auto-selects **EN** on non-French Windows (instant **FR / EN** & **☀ Light / ☾ Dark** switches in the top-right header).

### 2. Tab 1 — Reading the "Before / After" Dashboard
Boot Windows through your `nv-uefi-unlocker` USB stick, then open `NV-Unlock-View.exe`:
- **Amber vertical bars** in *Before (Stock)* highlight factory caps/locks (`Capped at 50%`, `Locked`, `256 MB`).
- **NVIDIA Green vertical bars (`→`)** in *After (Active Now)* confirm what was unlocked (`→ Full speed 100%`, `→ Open`, `+SM / +CUDA`).
- **Sky-Blue vertical bars** indicate native or already-maxed features (`32 GB ReBAR`, `Native Workstation`).
- **On-demand Tensor Core `Benchmark` (~0.05s)**: click **`⚡ Benchmark`** on Row 1 to run a live PTX micro-benchmark (`nvcuda.dll`, zero CUDA Toolkit required, **never runs at startup**). It compares `FP16→FP32` (factory-capped AI path) against uncapped `FP16→FP16` on the same GPU (`ratio ~1.00×` confirms full rate; the `~50% stock` figure is **estimated** as `FP16→FP16 ÷ 2`, not measured on a locked boot).
- **Live Windows Register Check (`ssdiag`)**:
  - If `ssdiag-*.exe` is missing, click **Download ssdiag (↓)** — a progress popup downloads the latest official binary and verifies its published `SHA256SUMS.*` entry (when listed) right onto your stick without leaving Tab 1.
  - Once present, click **Verify Live (ssdiag)** (accept UAC) to confirm live GPU registers inside Windows.

### 3. Tab 2 — AI / CUDA Optimizations (NVIDIA Control Panel + Windows)
- Click **⚡ Apply Recommended AI / CUDA Preset** to configure in one shot (100% reversible via **↺ Restore All Defaults**):
  - `CUDA - Force P2 State = Off` (full P0 VRAM frequency)
  - `CUDA - Sysmem Fallback = Strict VRAM (No Sysmem)` (all 3 options stay selectable individually)
  - `Shader Cache Size = 10 GB` & `Threaded Optimization = On`
  - `Windows TdrDelay / TdrDdiDelay = 60s` & `GPU RTD3 Sleep = Disabled`
- **Separate optional controls** (never forced by the 1-click preset):
  - **Power Management Mode** (with explicit idle power draw note).
  - **Pure Compute `TCC` vs `WDDM`** per GPU — automatically locked on any GPU driving a monitor (anti-black-screen guard) and offered only on headless Workstation/Quadro/Tesla cards. *(Note: the NVIDIA driver may restart live immediately — a brief 1–2s black screen / flicker is normal; save open 3D/AI work first.)*
  - **Turing GSP Firmware (`EnableGpuFirmware`)** — shown only when a Turing GPU (`RTX 20 / GTX 16`) is detected.

### 4. Tab 3 — Updating or Creating Your USB Stick from GitHub
1. Verify your **Target FAT32 USB Drive** in the top banner (click **↻ Refresh** if you just plugged it in).
2. Click **Check GitHub Releases** and pick your release (e.g. `v2.3.0-rc7`) + optional hotfix `BOOTX64.EFI`.
3. Choose **Unattended auto-boot** (`i_know_what_i_am_doing = 5` or `0` in `tx.ini` on `v2.3.0+`, or the empty `i_know_what_i_am_doing.txt` marker on older releases; pressing any key during boot still aborts cleanly).
4. Optionally tick **Download ssdiag**, **Turing GPC/TPC unlock**, or **ReBAR** (only if your BIOS lacks Resizable BAR — leaving it enabled on a card whose BIOS already exposes 32 GB BAR1 can resize it down to match VRAM).
5. Click **Download & Install to USB Stick** and confirm. Wait for the green **INSTALLATION SUCCEEDED** banner, then reboot from the USB stick.

> **Hardware scope & transparency:** Live-tested on Dual **RTX A4000** and Hybrid **RTX 3060 (WDDM display) + RTX A4000 (TCC headless)**. Turing (`RTX 20 / GTX 16`, `sm_75` PTX) and Ada (`RTX 40`) paths are not yet hardware-tested by the author. Developed with AI assistance, reviewed and live-tested on hardware.

---

## 🇫🇷 Guide en Français

> [!IMPORTANT]
> **Avertissement :** Logiciel open-source fourni **« en l'état »** sous licence [MIT](LICENSE), sans garantie d'aucune sorte. Outil indépendant (non affilié à NVIDIA Corporation ni à `physicsdolphin/nv-uefi-unlocker`). L'utilisation de cet outil, des réglages Windows/NVIDIA et du bootloader UEFI tiers s'effectue **entièrement sous votre responsabilité** ; les auteurs déclinent toute responsabilité en cas de dommage matériel, d'instabilité, de perte de données ou d'impact sur la garantie.

### 1. Première installation sur clé USB vide (ou mise à jour d'une clé existante)
- **Aucun secteur de boot MBR ni outil de flashage n'est nécessaire !** Un PC UEFI démarre sur **n'importe quelle partition FAT32** contenant `\EFI\BOOT\BOOTX64.EFI`.
- Si votre clé USB neuve est en `exFAT` ou `NTFS` (fréquent sur 64 Go+), formatez-la d'abord en **FAT32** (500 Mo suffisent).
- Copiez **`NV-Unlock-View.exe`** à la racine de la clé (ex. `G:\NV-Unlock-View.exe`) et lancez-le.
  - Langue auto (**FR** sur Windows français, **EN** sinon) + bascules instantanées **FR / EN** et **☀ Clair / ☾ Sombre** en haut à droite.

### 2. Onglet 1 — Lire le tableau de bord « Avant / Après »
Démarrez Windows via votre clé USB `nv-uefi-unlocker`, puis ouvrez `NV-Unlock-View.exe` :
- **Filets verticaux ambres** (*Avant*) : brides ou verrous usine (`Bridé à 50 %`, `Verrouillée`, `256 Mo`).
- **Filets verticaux vert NVIDIA (`→`)** (*Après*) : déblocages actifs (`→ Pleine vitesse 100 %`, `→ Ouverte`, `+SM / +CUDA`).
- **Filets verticaux bleu ciel** : fonctions déjà natives ou au maximum (`32 Go ReBAR`, `Natif Workstation`).
- **Benchmark Tensor Core à la demande (~0,05 s)** : cliquez sur **`⚡ Benchmark`** en ligne 1 pour lancer un micro-benchmark PTX en direct (`nvcuda.dll`, zéro CUDA Toolkit, **jamais exécuté au lancement**). Il compare `FP16→FP32` (chemin IA bridé) à `FP16→FP16` (référence non bridée) sur la même carte (`ratio ~1,00×` = pleine vitesse ; la valeur `~50 % stock est.` est **estimée** via `FP16→FP16 ÷ 2`, non mesurée sur un boot stock).
- **Contrôle registres Windows (`ssdiag`)** :
  - Si `ssdiag-*.exe` est absent, cliquez sur **Télécharger ssdiag (↓)** : une fenêtre d'avancement télécharge le dernier binaire officiel et vérifie son empreinte `SHA256SUMS.*` publiée (si présente) sans quitter l'onglet 1.
  - Une fois présent, cliquez sur **Vérifier en direct (ssdiag)** (validez l'UAC) pour vérifier les registres matériels en direct.

### 3. Onglet 2 — Optimisations IA / CUDA (Panneau NVIDIA + Windows)
- Cliquez sur **⚡ Appliquer le Preset IA / CUDA recommandé** pour tout configurer en 1 clic (100 % réversible via **↺ Tout restaurer par défaut**) :
  - `CUDA - Force P2 State = Off` (pleine fréquence VRAM P0)
  - `CUDA - Sysmem Fallback = Strict VRAM (No Sysmem)` (les 3 modes restent réglables séparément)
  - `Cache de shaders = 10 Go` & `Optimisation threadée = Activée`
  - `Windows TdrDelay / TdrDdiDelay = 60 s` & `Veille GPU RTD3 = Désactivée`
- **Réglages séparés (jamais forcés par le preset 1-clic)** :
  - **Mode d'alimentation GPU** (avec note sur la consommation au repos).
  - **Mode Compute pur `TCC` vs `WDDM`** par GPU — protégé contre l'écran noir sur tout GPU relié à un écran, proposé uniquement sur les cartes Workstation/Quadro/Tesla sans écran. *(Note : le pilote NVIDIA peut redémarrer à chaud immédiatement — un bref scintillement / écran noir de 1–2 s est normal ; sauvegardez vos travaux 3D/IA en cours.)*
  - **Mode Firmware GSP Turing (`EnableGpuFirmware`)** — affiché uniquement si une carte Turing (`RTX 20 / GTX 16`) est détectée.

### 4. Onglet 3 — Créer ou mettre à jour la clé USB depuis GitHub
1. Vérifiez votre **Clé USB / Partition FAT32 cible** dans le bandeau supérieur (cliquez sur **↻ Actualiser** si vous venez de la brancher).
2. Cliquez sur **Rechercher les versions sur GitHub**, choisissez la version (ex. `v2.3.0-rc7`) et éventuellement un hotfix `BOOTX64.EFI`.
3. Choisissez **Boot sans intervention** (`i_know_what_i_am_doing = 5` ou `0` dans `tx.ini` sur `v2.3.0+`, ou le fichier marqueur vide `i_know_what_i_am_doing.txt` sur les anciennes versions ; une touche au boot annule toujours).
4. Cochez si besoin **ssdiag**, **GPC/TPC (Turing)** ou **ReBAR** (uniquement si votre BIOS ne propose pas Resizable BAR — le laisser coché sur une carte dont le BIOS expose déjà 32 Go de BAR1 peut la redimensionner à la taille de la VRAM).
5. Cliquez sur **Télécharger et installer sur la clé USB** et confirmez. Attendez le bandeau vert **INSTALLATION RÉUSSIE**, puis redémarrez sur la clé USB.

> **Périmètre matériel & transparence :** Testé en réel sur double **RTX A4000** et en hybride **RTX 3060 (WDDM affichage) + RTX A4000 (TCC headless)**. Les chemins Turing (`RTX 20 / GTX 16`, PTX `sm_75`) et Ada (`RTX 40`) ne sont pas encore testés sur silicium par l'auteur. Développé avec assistance IA, relu et testé sur matériel réel.
