<p align="center">
  <img src="assets/logo-512.png" alt="Logo NV-Unlock View" width="128" />
</p>

# NV-Unlock View

**Créateur / metteur à jour de clé USB bootable clé en main (façon Rufus, zéro script ni CMD), lecteur Avant/Après + Benchmark Tensor en direct et optimiseur IA/CUDA pour [`physicsdolphin/nv-uefi-unlocker`](https://github.com/physicsdolphin/nv-uefi-unlocker).**

> 🌐 **Langues :** Français · [English (README.md)](README.md) · [Guide pas à pas (HOW_TO.md)](HOW_TO.md)

---

## Pourquoi NV-Unlock View ?

`nv-uefi-unlocker` est un outil UEFI exceptionnel, mais préparer la clé USB et vérifier le déblocage impose habituellement de lancer des scripts PowerShell à la main (`Set-ExecutionPolicy`, `make-usbroot.ps1`, vérification `SHA256SUMS`, copie de `BOOTX64.EFI` et `ssdiag`), de décoder des registres hexadécimaux dans `loader.log`, puis de régler le Panneau NVIDIA et le registre Windows pour l'IA/CUDA.

**NV-Unlock View** rend l'opération **aussi simple que Rufus pour une ISO d'OS** — dans **un seul exécutable portable (~700 Ko)** à poser à la racine de votre clé USB FAT32, avec double thème **Sombre (vert pétrole & or)** / **Clair (beige & or)** et détection auto **FR / EN** :

- **🚀 Clé USB bootable clé en main (zéro script / zéro CMD)** — choisissez la clé FAT32, choisissez la version, un clic : téléchargement officiel, vérification SHA-256, création de `\EFI\BOOT\BOOTX64.EFI` + `tx.ini` + `ssdiag` et nettoyage automatique des anciens marqueurs.
- **🔍 Vérification visuelle & Benchmark Tensor en direct** — lecture Avant → Après sans hexa brut, contrôle `ssdiag` intégré et benchmark réel `FP16→FP32` vs `FP16→FP16` qui prouve physiquement le ×2 sur le silicium.
- **⚡ Optimisations IA / CUDA en 1 clic (multi-GPU & hybride)** — presets natifs `nvapi64.dll` (`Force P2 = Off`, `Sysmem Fallback`, `Cache shaders 10 Go`, `TdrDelay`, `RTD3`) + bascule `TCC` sécurisée.

1. **Onglet 1 — État GPU (Avant / Après) sans hexa brut en façade**
   - Lecture instantanée par code couleur (*Ambre bridé → Vert NVIDIA débloqué / Bleu ciel natif*) :
     - **Vitesse Calcul IA / Tensor (`FP16 · BF16 · TF32`)** : Bridé à 50 % usine → Pleine vitesse 100 % (jusqu'à ×2 en IA), avec **bouton `Benchmark` en direct à la demande** (PTX natif via `nvcuda.dll`, zéro CUDA Toolkit) comparant `FP16→FP32` à la référence matérielle `FP16→FP16` directement sur le silicium — jamais exécuté automatiquement au lancement.
     - **Protection matérielle (`PLM`)** : Verrouillée → Ouverte
     - **Cœurs de calcul (`SM · CUDA · Tensor · RT · TPC · GPC`)** : Gain exact Avant → Après (ex. GTX 1650 TU106 : `14 → 36 SM`, `+1 408 CUDA`, Tensor & Ray Tracing réactivés)
     - **Mémoire directe CPU (`ReBAR / BAR1`)** : Taille active vs capacité maximale de la carte (`256 Mo → 16 Go / 32 Go`)
     - **Fonctions Workstation / Pro (`Quadro`)**
     - **Santé du déblocage & pré-requis Windows** : Intégrité depuis le boot (Canary), firmware GSP NVIDIA, mise en veille GPU (`RTD3`), et **téléchargement direct + contrôle en direct `ssdiag`** sans quitter l'onglet.
     - **Fiche matérielle** : Architecture, VRAM (avec indication ECC actif si 1 Go réservé), Pilote, VBIOS, Liaison PCIe (avec état repos `P8`), Limite de puissance, Cache L2.
   - Les détails techniques bruts (`BDF`, `PCI ID`, registres hexadécimaux) restent repliés en bas de fenêtre.
   - **Indépendant de la version** (`v2.2.x`, `v2.3.0-rc7`, futures versions) et **compatible multi-GPU** — vérifié en double Workstation (`2× RTX A4000`) et en **multi-GPU hybride** (`RTX 3060` affichage WDDM + `RTX A4000` headless TCC).

2. **Onglet 2 — Optimisations IA / CUDA clé en main (Panneau NVIDIA + Windows)**
   - Intégration native `nvapi64.dll` (DRS) — **zéro patch de DLL, 100 % réversible** :
     - **Preset IA / CUDA recommandé en 1 clic** :
       - `CUDA - Force P2 State = Off` (`0x50166C5E` — restaure la pleine fréquence VRAM P0 en IA/CUDA)
       - `CUDA - Sysmem Fallback = Strict VRAM / No Sysmem Fallback` (`0x10ECECC9` — zéro effondrement surprise en RAM ; les 3 modes restent choisissables)
       - `Taille du cache de shaders = 10 Go` (`0x00AC8497`)
       - `Optimisation threadée = Activé` (`0x20C1221E`)
       - `Windows TdrDelay / TdrDdiDelay = 60 s` (évite les crashs pilote de 2 s sur gros prompts LLM)
       - `Veille GPU RTD3 = Désactivée` (`EnableRuntimePowerManagement = 0`, préserve le déblocage UEFI)
     - **Options séparées avec infobulles pédagogiques** :
       - **Mode d'alimentation GPU** (`0x1057EB71` — hors preset 1-clic avec note sur la conso au repos)
       - **Mode Compute pur `TCC` vs `WDDM`** (`nvidia-smi -i X -dm 1/0` — proposé uniquement sur GPU Workstation/Quadro/Tesla sans écran branché, avec protection anti-écran noir)
       - **Mode Firmware GSP Turing** (équivalent `enable-turing-unlock.ps1` — affiché **uniquement** si un GPU Turing `10DE:1E02..1FFF` / `2182..21D1` est détecté)
     - Bouton **Tout restaurer par défaut** en 1 clic.

3. **Onglet 3 — Mise à jour clé USB (GitHub)**
   - **Sélecteur de clé USB FAT32** mis en valeur en haut (nom, système de fichiers, espace libre + bouton `↻ Actualiser` + alerte automatique si une clé est encore en `exFAT`/`NTFS`).
   - Liste les releases officielles (stables, pré-versions et correctifs `BOOTX64.EFI`) depuis `physicsdolphin/nv-uefi-unlocker`.
   - **Vérification SHA-256 stricte** via `SHA256SUMS.*` avant toute écriture.
   - Automatise `powershell -ExecutionPolicy Bypass -File make-usbroot.ps1` : boot sans intervention (`i_know_what_i_am_doing = 0 / 5 / 10` dans `tx.ini` ou `.txt` sur anciennes versions), affichage Quiet/Ultrafast, chaîne Windows, options Turing `gpc_unlock`+`tpc_unlock` et `rebar = auto` + `rebar_realloc = best-effort`.
   - Supprime automatiquement les anciens fichiers marqueurs incompatibles avec `tx.ini`, vérifie `\EFI\BOOT\BOOTX64.EFI`, télécharge `ssdiag` si souhaité, et nettoie `%TEMP%`.

---

## Captures d'écran

| Onglet 1 — Déblocage & Benchmark Tensor (Sombre) | Onglet 2 — Multi-GPU Hybride IA / CUDA (Sombre) |
|---|---|
| ![Dashboard Sombre FR Benchmark](docs/screenshots/dashboard-dark-fr.jpg) | ![IA / CUDA Hybride Sombre FR](docs/screenshots/ai-cuda-hybrid-dark-fr.jpg) |

<p align="center">
  <strong>Onglet 3 — Création / Mise à jour clé USB clé en main (Sombre)</strong><br/>
  <img src="docs/screenshots/updater-dark-fr.jpg" alt="Mise à jour USB Sombre FR" width="85%" />
</p>

---

## Confidentialité, Sécurité & Zéro Bloatware

- **Un seul `.exe` portable (~700 Ko)** — Aucune installation, aucun runtime à télécharger (.NET Framework 4.8 intégré à Windows 10/11 et IoT LTSC).
- **Zéro télémétrie, zéro tracking, aucun service en arrière-plan.**
- **Zéro connexion réseau** tant que vous ne cliquez pas volontairement sur **Télécharger ssdiag**, **Rechercher les versions sur GitHub** ou **Télécharger et installer**.
- **Lecture seule côté GPU** — Ne modifie aucun registre GPU, ne flashe aucun VBIOS, ne touche jamais au BIOS/NVRAM et ne formate jamais vos disques.
- **100 % open-source en C#** — Auditable et compilable en 3 secondes sans aucune dépendance externe.

---

## Démarrage rapide

1. Copiez **`NV-Unlock-View.exe`** à la racine de votre clé USB FAT32 `nv-uefi-unlocker` (ou où vous voulez sur Windows).
2. Double-cliquez sur **`NV-Unlock-View.exe`** (langue auto **FR / EN** selon Windows + bascules instantanées **FR / EN** et **☀ / ☾** en haut à droite).
3. Consultez [HOW_TO.md](HOW_TO.md) pour le guide détaillé (y compris première installation sur clé USB vide).

---

## Compiler depuis les sources (Windows 10 / 11 / IoT LTSC)

Aucun Visual Studio ni SDK à installer — utilise le compilateur C# intégré à Windows (`csc.exe` .NET Framework 4.8) :

```cmd
git clone https://github.com/Doc-Brown33/NV-Unlock-View.git
cd NV-Unlock-View
build.cmd
```

Compile `dist\NV-Unlock-View.exe` avec l'icône embarquée `NV / u_V` et lance automatiquement toute la suite de tests.

---

## Avertissement (Disclaimer)

- Ce logiciel open-source est fourni **« en l'état » (AS IS)** sous licence [MIT](LICENSE), sans garantie d'aucune sorte, et son utilisation se fait **entièrement aux risques et périls de l'utilisateur**.
- **NV-Unlock View** est un projet communautaire indépendant, **non affilié, non approuvé et non sponsorisé par NVIDIA Corporation** ni par les mainteneurs du projet amont `physicsdolphin/nv-uefi-unlocker`. Les marques et noms de produits sont cités uniquement à titre descriptif.
- Les auteurs déclinent **toute responsabilité** en cas de dommage matériel, d'instabilité système, de perte de données ou d'impact sur la garantie résultant de l'utilisation de cet outil, des réglages Windows/NVIDIA ou du bootloader UEFI tiers.

---

## Crédits & Licence

- Compagnon graphique open-source pour **[`physicsdolphin/nv-uefi-unlocker`](https://github.com/physicsdolphin/nv-uefi-unlocker)**.
- Publié sous licence [MIT](LICENSE).
