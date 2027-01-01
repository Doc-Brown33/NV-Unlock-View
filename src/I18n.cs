using System;
using System.Collections.Generic;
using System.Globalization;

namespace NvUnlockView
{
    public static class I18n
    {
        public static Lang Current { get; set; }

        static I18n()
        {
            Current = DetectLanguage(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        }

        public static Lang DetectLanguage(string twoLetterIso)
        {
            return string.Equals(twoLetterIso, "fr", StringComparison.OrdinalIgnoreCase) ? Lang.Fr : Lang.En;
        }

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // App chrome
            { "app.title", new[] { "NV-Unlock View — État & Mise à jour GPU", "NV-Unlock View — GPU Unlock Status & Updater" } },
            { "app.subtitle", new[] { "Interface Avant / Après pour nv-uefi-unlocker (multi-versions)", "Before / After interface for nv-uefi-unlocker (version-independent)" } },
            { "tab.dashboard", new[] { "État GPU (Avant / Après)", "GPU Status (Before / After)" } },
            { "tab.ai", new[] { "Optimisations IA / CUDA", "AI / CUDA Optimizations" } },
            { "tab.updater", new[] { "Mise à jour clé USB (GitHub)", "USB Stick Updater (GitHub)" } },

            // Header & actions
            { "hdr.gpu", new[] { "Carte graphique", "Graphics Card" } },
            { "hdr.stick_ver", new[] { "Clé USB", "USB Stick" } },
            { "hdr.no_log", new[] { "Aucun loader.log détecté", "No loader.log detected" } },
            { "btn.refresh", new[] { "Actualiser", "Refresh" } },
            { "btn.ssdiag", new[] { "Vérifier en direct (ssdiag)", "Verify Live (ssdiag)" } },
            { "btn.ssdiag_missing", new[] { "Télécharger ssdiag (↓)", "Download ssdiag (↓)" } },
            { "tip.ssdiag_btn", new[] {
                "Lance ssdiag (outil officiel nv-uefi-unlocker) avec élévation Administrateur pour lire directement les registres matériels du GPU dans Windows et confirmer qu'aucune veille n'a annulé le déblocage.",
                "Runs ssdiag (official nv-uefi-unlocker verifier) elevated to read live GPU hardware registers inside Windows and confirm no sleep reset cleared the unlock." } },
            { "tip.ssdiag_missing", new[] {
                "ssdiag-*.exe n'est pas encore présent sur la clé USB.\nCliquez ici pour télécharger directement la dernière version officielle depuis GitHub (empreinte SHA-256 vérifiée) sans quitter cet onglet.",
                "ssdiag-*.exe is not on your USB stick yet.\nClick here to download the latest official release directly from GitHub (SHA-256 verified) without leaving this tab." } },
            { "ssdiag.dl_title", new[] { "Téléchargement de ssdiag (GitHub)", "Downloading ssdiag (GitHub)" } },
            { "ssdiag.dl_start", new[] { "Connexion à GitHub en cours...", "Connecting to GitHub..." } },
            { "ssdiag.dl_ok", new[] { "ssdiag téléchargé et prêt !", "ssdiag downloaded and ready!" } },
            { "ssdiag.dl_av_title", new[] { "ssdiag bloqué par Windows Defender", "ssdiag blocked by Windows Defender" } },
            { "ssdiag.dl_fail", new[] { "Échec du téléchargement de ssdiag", "ssdiag download failed" } },
            { "dlg.yes", new[] { "Oui", "Yes" } },
            { "dlg.no", new[] { "Non", "No" } },
            { "dlg.ok", new[] { "OK", "OK" } },
            { "theme.to_light", new[] { "☀ Clair", "☀ Light" } },
            { "theme.to_dark", new[] { "☾ Sombre", "☾ Dark" } },
            { "tip.theme_toggle", new[] { "Basculer entre le thème Sombre (vert pétrole & or) et le thème Clair (beige & or).", "Switch between Dark theme (deep teal & gold) and Light theme (warm cream & gold)." } },
            { "upd.btn_refresh_drives", new[] { "↻ Actualiser", "↻ Refresh" } },
            { "upd.non_fat32_warn", new[] { "Clé(s) USB détectée(s) mais NON en FAT32 : {0}. Pour une première installation bootable UEFI, formatez d'abord la clé en FAT32 (aucun secteur de boot MBR requis — 500 Mo suffisent).", "USB drive(s) detected but NOT FAT32: {0}. For a first UEFI bootable install, format the stick as FAT32 first (no MBR boot sector needed — 500 MB is enough)." } },
            { "tip.upd_release", new[] { "Choisissez la version officielle à installer (ex. v2.3.0-rc7). Les pré-versions incluent les derniers correctifs Turing/ReBAR.", "Select the official release to install (e.g. v2.3.0-rc7). Pre-releases include the latest Turing/ReBAR fixes." } },
            { "tip.upd_bootefi", new[] { "Laissez le binaire standard du pack (.zip), ou choisissez un correctif (hotfix) BOOTX64.EFI plus récent publié sur cette release.", "Keep the standard release (.zip) binary, or pick a newer BOOTX64.EFI hotfix published on this release." } },
            { "tip.upd_drive", new[] { "Choisissez la clé USB ou partition FAT32 cible (C:\\ est toujours protégé).\n• Clé vide déjà en FAT32 : fonctionne directement en 1 clic !\n• Clé neuve en exFAT/NTFS : formatez-la en FAT32 d'abord (l'UEFI ne lit que FAT32, aucun secteur de boot MBR n'est nécessaire).", "Pick the target FAT32 USB stick or partition (C:\\ is always protected).\n• Empty FAT32 stick: works immediately in 1 click!\n• Brand-new exFAT/NTFS stick: format as FAT32 first (UEFI only boots FAT32; no legacy MBR boot sector is needed)." } },
            { "tip.upd_family", new[] { "Détection automatique (recommandé) ne télécharge que les blobs firmware nécessaires aux GPU présents sur ce PC.", "Auto-detect (recommended) only downloads firmware blobs needed for the GPUs installed in this PC." } },
            { "tip.upd_autorun", new[] {
                "Active le boot automatique sans intervention utilisateur (marqueur i_know_what_i_am_doing) :\n• Sur v2.3.0+ : écrit automatiquement i_know_what_i_am_doing = 0 / 5 / 10 dans \\tx.ini (et nettoie l'ancien .txt pour éviter tout refus de boot pour config mixte).\n• Sur v2.2.x et avant : crée \\i_know_what_i_am_doing.txt à la racine de la clé.\n• Appuyer sur une touche pendant le compte à rebours annule toujours proprement (zéro écriture GPU).",
                "Arms unattended auto-boot (the i_know_what_i_am_doing setting):\n• On v2.3.0+: writes i_know_what_i_am_doing = 0 / 5 / 10 inside \\tx.ini (and cleans legacy .txt files to prevent mixed-config boot refusal).\n• On v2.2.x and earlier: writes \\i_know_what_i_am_doing.txt on the stick root.\n• Pressing any key during the countdown still safely aborts (zero GPU writes)." } },
            { "tip.upd_console", new[] { "Quiet affiche uniquement le verdict ; Ultrafast accélère le boot sur un PC déjà vérifié ; Complet affiche tout le diagnostic.", "Quiet shows only the verdict; Ultrafast speeds up boot on verified rigs; Full prints full diagnostics." } },
            { "tip.upd_chain", new[] { "Système d'exploitation à démarrer automatiquement juste après le déblocage GPU.", "Operating system to chainload automatically right after GPU unlock completes." } },
            { "hw.ecc_note", new[] { " (ECC actif : -1 Go réservé)", " (ECC on: -1 GB reserved)" } },
            { "hw.pcie_idle", new[] { "repos {0}", "idle {0}" } },
            { "btn.copy_summary", new[] { "Copier le résumé", "Copy Summary" } },
            { "btn.copied", new[] { "Résumé copié !", "Summary copied!" } },
            { "btn.browse_log", new[] { "Ouvrir un autre loader.log...", "Open another loader.log..." } },

            // Verdicts
            { "verdict.unlocked", new[] { "DÉBLOQUÉ", "UNLOCKED" } },
            { "verdict.unlocked.desc", new[] { "Le déblocage UEFI a réussi et est actif dans Windows.", "UEFI unlock succeeded and is active in Windows." } },
            { "verdict.partial", new[] { "PARTIEL / À VÉRIFIER", "PARTIAL / CHECK" } },
            { "verdict.partial.desc", new[] { "Certains déblocages sont actifs ; cliquez sur « Vérifier en direct » pour confirmer les registres.", "Some unlocks are active; click 'Verify Live' to confirm live registers." } },
            { "verdict.stock", new[] { "STOCK (NON DÉBLOQUÉ)", "STOCK (LOCKED)" } },
            { "verdict.stock.desc", new[] { "Démarrez sur votre clé USB nv-uefi-unlocker pour activer le déblocage.", "Boot from your nv-uefi-unlocker USB stick to apply the unlock." } },
            { "verdict.reset", new[] { "RÉINITIALISÉ APRÈS BOOT", "RESET AFTER BOOT" } },
            { "verdict.reset.desc", new[] { "Un reset GPU (veille S3 ou RTD3) a annulé le déblocage après le démarrage.", "A GPU reset (S3 sleep or RTD3) cleared the unlock after boot." } },
            { "verdict.unknown", new[] { "ÉTAT INCONNU", "UNKNOWN" } },
            { "verdict.unknown.desc", new[] { "Aucune carte NVIDIA compatible ou journal de démarrage trouvé.", "No supported NVIDIA GPU or boot log found." } },

            // Column headers
            { "col.feature", new[] { "Fonctionnalité", "Feature" } },
            { "col.before", new[] { "Avant (Origine / Stock)", "Before (Stock)" } },
            { "col.after", new[] { "Après (Actif maintenant)", "After (Active Now)" } },
            { "col.gain", new[] { "Bénéfice / Statut", "Gain / Status" } },

            // Card 1: Tensor / AI
            { "card.tensor.title", new[] { "Vitesse Calcul IA / Tensor (FP16 · BF16 · TF32)", "AI / Tensor Speed (FP16 · BF16 · TF32)" } },
            { "card.tensor.before_capped", new[] { "Bridé à 50 % (demi-vitesse usine)", "Capped at 50% (factory half-speed)" } },
            { "card.tensor.before_unknown", new[] { "Origine (non journalisé)", "Stock (not logged)" } },
            { "card.tensor.after_full", new[] { "Pleine vitesse (100 %)", "Full speed (100%)" } },
            { "card.tensor.after_locked", new[] { "Bridé à 50 % (mode origine)", "Capped at 50% (stock mode)" } },
            { "card.tensor.gain_full", new[] { "Débloqué · jusqu'à ×2 en IA", "Unlocked · up to 2× AI throughput" } },
            { "card.tensor.gain_verified", new[] { "Confirmé en direct · jusqu'à ×2 en IA", "Live-verified · up to 2× AI throughput" } },
            { "card.tensor.gain_lost", new[] { "Perdu après veille / reset GPU", "Lost after sleep / GPU reset" } },
            { "card.tensor.gain_none", new[] { "Inchangé (boot normal)", "Unchanged (normal boot)" } },
            { "card.tensor.tip", new[] {
                "Mesure réelle sur les Tensor Cores via nvcuda.dll (~0,05 s, zéro CUDA Toolkit requis).\nCompare le débit IA FP16→FP32 (bridé à 50 % en usine) à la référence matérielle FP16→FP16 (100 % non bridée) sur la même carte.\n• Ratio ~1,00× → déblocage actif sur le silicium.\n• Ratio ~0,50× → bridage usine encore présent.\n\nNote : la référence stock (~50 %) est estimée à partir de FP16→FP16 ÷ 2 (non mesurée sur boot stock).",
                "Real Tensor Core measurement via nvcuda.dll (~0.05s, zero CUDA Toolkit required).\nCompares the AI FP16→FP32 path (factory-capped at 50%) against the uncapped FP16→FP16 hardware baseline on the same GPU.\n• Ratio ~1.00× → unlock live on silicon.\n• Ratio ~0.50× → factory cap still active.\n\nNote: the stock baseline (~50%) is derived as FP16→FP16 ÷ 2 (not measured on a locked boot)." } },
            { "card.tensor.btn_measure", new[] { "⚡ Benchmark", "⚡ Benchmark" } },
            { "card.tensor.btn_remeasure", new[] { "↻ Benchmark", "↻ Benchmark" } },
            { "card.tensor.btn_running", new[] { "Benchmark...", "Benchmark..." } },
            { "card.tensor.btn_tip", new[] {
                "Lance un mini-benchmark Tensor Core à la demande (~0,05 s) sur la carte sélectionnée (FP16→FP32 vs référence FP16→FP16). Rien n'est exécuté automatiquement au lancement.",
                "Runs an on-demand Tensor Core benchmark (~0.05s) on the selected GPU (FP16→FP32 vs FP16→FP16 baseline). Nothing runs automatically at startup." } },
            { "card.tensor.before_measured", new[] { "~{0:0.0} TFLOPS (50 % stock est.)", "~{0:0.0} TFLOPS (est. 50% stock)" } },
            { "card.tensor.after_measured_full", new[] { "{0:0.0} TFLOPS (100 %)", "{0:0.0} TFLOPS (100%)" } },
            { "card.tensor.after_measured_capped", new[] { "{0:0.0} TFLOPS (50 %)", "{0:0.0} TFLOPS (50%)" } },
            { "card.tensor.gain_measured_full", new[] { "✓ ~×{0:0.00} vs stock\n(ratio {1:0.00}× vs FP16 mesuré)", "✓ ~{0:0.00}× vs stock\n(measured {1:0.00}× vs FP16)" } },
            { "card.tensor.gain_measured_capped", new[] { "⚠ Bridé 50 % mesuré\n(ratio {0:0.00}× vs FP16)", "⚠ 50% cap measured\n(ratio {0:0.00}× vs FP16)" } },
            { "card.tensor.err_tip", new[] { "Échec de la mesure CUDA : {0}", "CUDA measurement failed: {0}" } },
            { "card.plm.title", new[] { "Protection matérielle des réglages (PLM)", "Hardware Feature Lock (PLM)" } },
            { "card.plm.locked", new[] { "Verrouillée (usine)", "Locked (factory)" } },
            { "card.plm.open", new[] { "Ouverte (autorise les réglages)", "Open (allows live adjustments)" } },

            // Card 2: Compute Units (SM / CUDA / TPC / GPC)
            { "card.cores.title", new[] { "Cœurs de calcul (SM · CUDA · Tensor · RT)", "Compute Units (SM · CUDA · Tensor · RT)" } },
            { "card.cores.full_already", new[] { "Puce complète active (aucun cœur bridé)", "Full active silicon (no locked cores)" } },
            { "card.cores.unchanged", new[] { "Inchangé (déblocage cœurs non activé)", "Unchanged (core unlock not armed)" } },
            { "card.cores.unlocked_fmt", new[] { "+{0} SM (+{1} CUDA · +{2:0}%)", "+{0} SMs (+{1} CUDA · +{2:0}%)" } },
            { "card.cores.topo_fmt", new[] { "Blocs GPU : {0} → {1} TPC · {2} → {3} GPC", "GPU Blocks: {0} → {1} TPC · {2} → {3} GPC" } },
            { "card.cores.rtx_bonus", new[] { "Tensor Cores & Ray Tracing matériels réactivés !", "Hardware Tensor Cores & Ray Tracing revived!" } },

            // Card 3: ReBAR / BAR1
            { "card.rebar.title", new[] { "Mémoire directe CPU (ReBAR / BAR1)", "Direct CPU VRAM Window (ReBAR / BAR1)" } },
            { "card.rebar.already_max", new[] { "Déjà au maximum ({0})", "Already at maximum ({0})" } },
            { "card.rebar.active_vram", new[] { "ReBAR actif ({0} · couvre 100 % VRAM)", "ReBAR active ({0} · covers 100% VRAM)" } },
            { "card.rebar.upgraded", new[] { "Débloqué · {0} → {1} (×{2:0.#})", "Unlocked · {0} → {1} ({2:0.#}×)" } },
            { "card.rebar.limited", new[] { "Fenêtre réduite ({0} sur {1} max)", "Small window ({0} of {1} max)" } },
            { "card.rebar.max_cap", new[] { "Capacité max supportée : {0}", "Max card capability: {0}" } },

            // Card 4: Pro Mode & Stability
            { "card.quadro.title", new[] { "Fonctions Workstation / Pro (Quadro)", "Workstation / Pro Features (Quadro)" } },
            { "card.quadro.native", new[] { "Natif (carte Workstation)", "Native (Workstation GPU)" } },
            { "card.quadro.enabled", new[] { "Activé par le déblocage", "Enabled by unlock" } },
            { "card.quadro.standard", new[] { "Standard (GeForce)", "Standard (GeForce)" } },

            { "card.health.title", new[] { "Santé du déblocage & Pré-requis Windows", "Unlock Health & Windows Prerequisites" } },
            { "health.canary", new[] { "Intégrité depuis le boot", "Boot Integrity (Canary)" } },
            { "health.canary.ok", new[] { "Intacte (aucun reset GPU)", "Intact (no GPU reset)" } },
            { "health.canary.lost", new[] { "Effacée (reset GPU détecté)", "Cleared (GPU reset detected)" } },
            { "health.canary.none", new[] { "Non testé (boot sans clé USB)", "Not tested (booted without USB)" } },
            { "health.gsp", new[] { "Firmware GSP NVIDIA", "NVIDIA GSP Firmware" } },
            { "health.gsp.on", new[] { "Actif ({0})", "Active ({0})" } },
            { "health.gsp.off", new[] { "Désactivé (mode classique)", "Disabled (legacy mode)" } },
            { "health.rtd3", new[] { "Mise en veille GPU (RTD3)", "GPU Sleep (RTD3)" } },
            { "health.rtd3.off", new[] { "Désactivée (recommandé — garde le déblocage)", "Disabled (recommended — keeps unlock)" } },
            { "health.rtd3.on", new[] { "Active par défaut (risque de perte en veille)", "Default / Active (may reset on idle/sleep)" } },
            { "health.live_check", new[] { "Contrôle registres Windows", "Live Windows Register Check" } },
            { "health.live_check.pending", new[] { "Non lancé (optionnel)", "Not run yet (optional)" } },

            // Hardware info strip
            { "hw.section", new[] { "Fiche matérielle de la carte", "Graphics Card Hardware Details" } },
            { "hw.vram", new[] { "Mémoire VRAM", "VRAM Memory" } },
            { "hw.driver", new[] { "Pilote NVIDIA", "NVIDIA Driver" } },
            { "hw.vbios", new[] { "Version VBIOS", "VBIOS Version" } },
            { "hw.pcie", new[] { "Liaison PCIe", "PCIe Link" } },
            { "hw.power", new[] { "Limite de puissance", "Power Limit" } },
            { "hw.arch", new[] { "Architecture", "Architecture" } },
            { "hw.l2", new[] { "Cache L2", "L2 Cache" } },
            { "hw.tech_expander", new[] { "Afficher les détails techniques bruts (BDF, PCI ID, registres)", "Show raw technical details (BDF, PCI ID, registers)" } },

            // Updater Tab
            { "upd.intro", new[] { "Télécharge la version officielle depuis GitHub (physicsdolphin/nv-uefi-unlocker), vérifie les empreintes SHA-256 publiées, exécute la procédure officielle make-usbroot.ps1 et met à jour \\EFI\\BOOT\\BOOTX64.EFI + ssdiag sur la clé.", "Downloads the official release from GitHub (physicsdolphin/nv-uefi-unlocker), verifies published SHA-256 checksums, runs the official make-usbroot.ps1 procedure, and updates \\EFI\\BOOT\\BOOTX64.EFI + ssdiag on your USB stick." } },
            { "upd.btn_check", new[] { "Rechercher les versions sur GitHub", "Check GitHub Releases" } },
            { "upd.current_stick", new[] { "Version actuelle sur la clé :", "Current version on stick:" } },
            { "upd.target_release", new[] { "Version à installer :", "Version to install:" } },
            { "upd.target_drive", new[] { "Clé USB / Partition FAT32 cible :", "Target USB Stick / FAT32 Drive:" } },
            { "upd.boot_efi", new[] { "Binaire BOOTX64.EFI :", "BOOTX64.EFI binary:" } },
            { "upd.boot_efi_default", new[] { "Standard inclus dans le pack (.zip) — recommandé", "Standard binary from release (.zip) — recommended" } },
            { "upd.boot_efi_default_ver", new[] { "Standard {0} (inclus dans le pack .zip) — recommandé", "Standard {0} (included in .zip) — recommended" } },
            { "upd.family", new[] { "Famille GPU :", "GPU Family:" } },
            { "upd.fam_auto", new[] { "Détection automatique de ce PC (recommandé)", "Auto-detect this PC's GPUs (recommended)" } },
            { "upd.fam_all", new[] { "Toutes les familles (RTX 40 + 30 + 20 + GTX 16)", "All families (RTX 40 + 30 + 20 + GTX 16)" } },
            { "upd.autorun", new[] { "Boot sans intervention :", "Unattended auto-boot:" } },
            { "upd.ar_0", new[] { "Automatique immédiat (0 s — i_know_what_i_am_doing = 0)", "Auto immediate (0s — i_know_what_i_am_doing = 0)" } },
            { "upd.ar_5", new[] { "Automatique après 5 s (i_know_what_i_am_doing = 5 · recommandé)", "Auto after 5s (i_know_what_i_am_doing = 5 · recommended)" } },
            { "upd.ar_10", new[] { "Automatique après 10 s (i_know_what_i_am_doing = 10)", "Auto after 10s (i_know_what_i_am_doing = 10)" } },
            { "upd.ar_off", new[] { "Confirmation manuelle (touche Espace / Entrée requise)", "Manual confirm (Space / Enter keypress required)" } },
            { "upd.console", new[] { "Affichage au boot :", "Boot display:" } },
            { "upd.con_quiet", new[] { "Silencieux — résumé seul (Quiet)", "Quiet — verdict only" } },
            { "upd.con_ultra", new[] { "Ultra-rapide (PC déjà vérifié)", "Ultrafast (verified PC)" } },
            { "upd.con_norm", new[] { "Complet (diagnostics à l'écran)", "Full (diagnostic output)" } },
            { "upd.chain", new[] { "Système à lancer ensuite :", "OS to chainload next:" } },
            { "upd.chain_win", new[] { "Windows (bootmgfw.efi)", "Windows (bootmgfw.efi)" } },
            { "upd.chain_auto", new[] { "Détection automatique", "Auto-detect" } },
            { "upd.opt_ssdiag", new[] { "Télécharger aussi ssdiag (vérification en direct sous Windows)", "Also download ssdiag (live Windows register verifier)" } },
            { "upd.opt_gpc", new[] { "Activer déblocage GPC (Turing RTX 20 / GTX 16 TU106 uniquement)", "Enable whole-GPC unlock (Turing RTX 20 / GTX 16 TU106 only)" } },
            { "upd.opt_tpc", new[] { "Activer déblocage TPC (Turing RTX 20 / GTX 16 uniquement)", "Enable TPC core unlock (Turing RTX 20 / GTX 16 only)" } },
            { "upd.opt_rebar", new[] { "Activer le redimensionnement ReBAR au boot (si désactivé dans le BIOS)", "Arm ReBAR resize at boot (if disabled in BIOS)" } },
            { "upd.btn_install", new[] { "Télécharger et installer sur la clé USB", "Download & Install to USB Stick" } },
            { "upd.running", new[] { "Installation en cours — ne retirez pas la clé USB...", "Installing — do not remove the USB stick..." } },
            { "upd.status_ready", new[] { "Prêt. Cliquez sur « Rechercher les versions sur GitHub » pour charger la liste.", "Ready. Click 'Check GitHub Releases' to load available versions." } },
            { "upd.update_avail", new[] { "Mise à jour disponible ({0} → {1})", "Update available ({0} → {1})" } },
            { "upd.up_to_date", new[] { "Votre clé est à jour ({0})", "Your stick is up to date ({0})" } },
            { "upd.success", new[] { "INSTALLATION RÉUSSIE", "INSTALLATION SUCCEEDED" } },
            { "upd.failed", new[] { "ÉCHEC DE L'INSTALLATION", "INSTALLATION FAILED" } },
            { "upd.ssdiag_av", new[] { "Note : Windows Defender a bloqué ssdiag.exe (faux positif connu lié au pilote de lecture bas niveau). Le bootloader UEFI sur la clé est 100 % intact et prêt.", "Note: Windows Defender blocked ssdiag.exe (known false positive due to its low-level read driver). The UEFI bootloader on your USB stick is 100% intact and ready." } },
            { "upd.no_drive", new[] { "Aucune clé USB / partition FAT32 détectée.", "No FAT32 USB drive detected." } },
            { "upd.closing_busy", new[] { "Une installation est en cours sur la clé USB. Veuillez patienter jusqu'à la fin avant de fermer l'application.", "A USB stick installation is currently running. Please wait until it finishes before closing." } },
            { "upd.confirm_msg", new[] { "Installer {0} sur {1} ?\n\n• Vos fichiers personnels (dont NV-Unlock-View.exe) sont conservés.\n• Les empreintes SHA-256 publiées sont vérifiées avant écriture.\n• Aucun formatage ni modification du BIOS/NVRAM.", "Install {0} to {1}?\n\n• Your personal files (including NV-Unlock-View.exe) are preserved.\n• Published SHA-256 checksums are verified before writing.\n• No reformatting and no BIOS/NVRAM changes." } },
            { "upd.confirm_title", new[] { "Confirmer la mise à jour de la clé", "Confirm USB Stick Update" } },
            { "ssdiag.err", new[] { "Échec de la vérification ssdiag : {0}", "ssdiag check failed: {0}" } },
            { "ssdiag.run_title", new[] { "Vérification des registres GPU (ssdiag)", "Live GPU Register Check (ssdiag)" } },
            { "ssdiag.run_uac", new[] { "Exécution élevée de ssdiag en cours (validez l'UAC si demandé)...", "Running elevated ssdiag probe (accept UAC if prompted)..." } },
            { "ssdiag.run_ok", new[] { "Vérification ssdiag terminée", "ssdiag verification complete" } },
            { "ssdiag.run_empty", new[] { "Aucun verdict GPU détecté dans la sortie ssdiag", "No GPU verdict parsed from ssdiag output" } },

            // Windows prerequisite tweaks (official enable-turing-unlock.ps1 & disable-rtd3.ps1 equivalents)
            { "tweak.rtd3.btn_disable", new[] { "Désactiver RTD3", "Disable RTD3" } },
            { "tweak.rtd3.btn_restore", new[] { "Restaurer RTD3", "Restore RTD3" } },
            { "tweak.rtd3.tip_row", new[] {
                "RTD3 (Runtime D3cold) est la mise en veille profonde automatique du GPU par le pilote Windows.\n• Pourquoi c'est important : sur certains PC (portables, multi-GPU, cartes sans écran), Windows met le GPU hors tension au repos et EFFACE le déblocage UEFI volatil.\n• Équivalent officiel : tools/disable-rtd3.ps1 (clé registre EnableRuntimePowerManagement = 0).\n• Effet secondaire : légère hausse de la consommation au repos (le GPU ne s'endort plus).\n• 100 % réversible en un clic (à revérifier après une mise à jour de pilote NVIDIA).",
                "RTD3 (Runtime D3cold) is Windows driver-initiated deep GPU sleep on idle.\n• Why it matters: on laptops, multi-GPU rigs, or headless cards, Windows can power-gate the GPU and WIPE the volatile UEFI unlock.\n• Official equivalent: tools/disable-rtd3.ps1 (registry key EnableRuntimePowerManagement = 0).\n• Trade-off: slightly higher idle power draw since the GPU stays awake.\n• 100% reversible in one click (re-check after NVIDIA driver updates)." } },
            { "tweak.rtd3.tip_disable", new[] {
                "Écrit EnableRuntimePowerManagement = 0 (DWORD) sur chaque GPU NVIDIA actif (élévation Administrateur demandée).\nEmpêche le pilote Windows de couper le GPU et de perdre le déblocage.\nNécessite un redémarrage pour prendre effet.",
                "Writes EnableRuntimePowerManagement = 0 (DWORD) on every active NVIDIA GPU (requests Admin UAC).\nPrevents the Windows driver from parking the GPU and losing the unlock.\nRequires a reboot to take effect." } },
            { "tweak.rtd3.tip_restore", new[] {
                "Supprime la clé EnableRuntimePowerManagement pour rétablir la gestion d'énergie d'origine du pilote NVIDIA (élévation Administrateur demandée).",
                "Removes EnableRuntimePowerManagement to restore default NVIDIA driver runtime power management (requests Admin UAC)." } },
            { "tweak.gsp.btn_enable", new[] { "Activer GSP (Turing)", "Enable GSP (Turing)" } },
            { "tweak.gsp.btn_restore", new[] { "Revenir stock (GSP)", "Revert Stock (GSP)" } },
            { "tweak.gsp.tip_row", new[] {
                "Mode Firmware GSP-RM pour cartes Turing (RTX 20 / GTX 16 uniquement — équivalent de tools/windows/enable-turing-unlock.ps1).\n• Depuis v2.2.0 (small-WPR), ce réglage n'est PLUS obligatoire sur Turing : le mode classique (legacy) fonctionne aussi.\n• Utile si : vous utilisez une ancienne version (< v2.2.0), le mode wpr = big, ou si le pilote legacy fait un TDR/Code 43 après déblocage.\n• Important : nécessite un REDÉMARRAGE complet (pas de veille prolongée ni démarrage rapide).",
                "GSP-RM Firmware mode for Turing GPUs (RTX 20 / GTX 16 only — equivalent to tools/windows/enable-turing-unlock.ps1).\n• Since v2.2.0 (small-WPR), this is NO LONGER mandatory on Turing: legacy mode works too.\n• Useful if: you run an older release (< v2.2.0), wpr = big, or hit legacy driver TDR/Code 43 after unlock.\n• Important: requires a FULL Restart (not Hibernate/Fast Startup)." } },
            { "tweak.gsp.tip_enable", new[] {
                "Écrit EnableGpuFirmware = 1 (DWORD) sur les cartes NVIDIA Turing détectées (RTX 20 / GTX 16).\nÉquivalent exact du script officiel enable-turing-unlock.ps1.\n100 % réversible · Redémarrage complet requis.",
                "Writes EnableGpuFirmware = 1 (DWORD) on detected NVIDIA Turing adapters (RTX 20 / GTX 16).\nExact equivalent of the official enable-turing-unlock.ps1 script.\n100% reversible · Full Restart required." } },
            { "tweak.gsp.tip_restore", new[] {
                "Supprime EnableGpuFirmware sur vos cartes Turing pour revenir au mode pilote NVIDIA d'origine (équivalent de enable-turing-unlock.ps1 -Remove).",
                "Removes EnableGpuFirmware on Turing adapters to restore stock NVIDIA driver mode (equivalent to enable-turing-unlock.ps1 -Remove)." } },
            { "tweak.confirm_title", new[] { "Confirmation — Réglage Windows", "Confirm — Windows Setting" } },
            { "tweak.confirm_rtd3_off", new[] { "Désactiver la veille GPU RTD3 (EnableRuntimePowerManagement = 0) pour tous les GPU NVIDIA actifs ?\n\nUne demande Administrateur (UAC) va s'afficher. Réversible à tout moment.", "Disable GPU RTD3 sleep (EnableRuntimePowerManagement = 0) for all active NVIDIA GPUs?\n\nAn Administrator (UAC) prompt will appear. Reversible at any time." } },
            { "tweak.confirm_rtd3_on", new[] { "Supprimer EnableRuntimePowerManagement et restaurer la mise en veille GPU par défaut ?", "Remove EnableRuntimePowerManagement and restore default GPU sleep behavior?" } },
            { "tweak.confirm_gsp_on", new[] { "Activer le mode firmware GSP (EnableGpuFirmware = 1) sur les GPU Turing détectés ?\n\nNote : facultatif depuis nv-uefi-unlocker v2.2.0+. Nécessite un redémarrage complet.", "Enable GSP firmware mode (EnableGpuFirmware = 1) on detected Turing GPUs?\n\nNote: optional since nv-uefi-unlocker v2.2.0+. Requires a full Restart." } },
            { "tweak.confirm_gsp_off", new[] { "Supprimer EnableGpuFirmware sur les GPU Turing et revenir au mode pilote d'origine ?", "Remove EnableGpuFirmware on Turing GPUs and restore stock driver mode?" } },
            { "tweak.uac_cancelled", new[] { "Opération annulée (droits Administrateur refusés).", "Operation cancelled (Administrator permission denied)." } },
            { "tweak.reboot_note", new[] { "Redémarrez Windows puis relancez le boot sur votre clé USB pour appliquer le réglage.", "Restart Windows and boot via your USB stick for the setting to take effect." } },
            { "tweak.turing_reboot_note", new[] { "Effectuez un REDÉMARRAGE complet (pas de veille prolongée) puis bootez sur votre clé USB.", "Perform a FULL Restart (do not hibernate/resume), then boot from your USB stick." } },
            { "tweak.no_nv_gpu", new[] { "Aucune carte graphique NVIDIA active détectée dans le registre.", "No active NVIDIA display adapter found in the registry." } },
            { "tweak.no_turing_gpu", new[] { "Aucune carte NVIDIA Turing (RTX 20 / GTX 16) détectée sur ce PC.", "No NVIDIA Turing (RTX 20 / GTX 16) adapter detected on this PC." } },

            // Pedagogical tooltips for ReBAR & Updater options
            { "tip.rebar", new[] {
                "ReBAR / BAR1 contrôle la taille de VRAM que le CPU peut lire/écrire directement d'un bloc (256 Mo par défaut sans ReBAR → jusqu'à 16/32 Go avec ReBAR).\n• Si votre BIOS active déjà Above 4G Decoding + Resizable BAR, c'est déjà au maximum.\n• Sinon, nv-uefi-unlocker NE l'active PAS tout seul par défaut : cochez l'option ReBAR dans l'onglet Mise à jour pour écrire rebar = auto dans tx.ini.",
                "ReBAR / BAR1 controls how much GPU VRAM the CPU can access directly at once (256 MB default without ReBAR → up to 16/32 GB with ReBAR).\n• If your motherboard BIOS already enables Above 4G Decoding + Resizable BAR, it is already maxed out.\n• Otherwise, nv-uefi-unlocker does NOT arm it automatically by default: check the ReBAR option in the Updater tab to write rebar = auto in tx.ini." } },
            { "tip.upd_rebar", new[] {
                "Écrit rebar = auto et rebar_realloc = best-effort dans tx.ini.\nUtile uniquement si votre carte mère ne propose pas Resizable BAR dans le BIOS (si votre BAR1 est déjà égal à votre VRAM, laissez décoché).",
                "Writes rebar = auto and rebar_realloc = best-effort to tx.ini.\nOnly needed if your motherboard BIOS lacks a Resizable BAR toggle (if your BAR1 already matches VRAM, leave unchecked)." } },
            { "tip.upd_gpc", new[] {
                "Écrit gpc_unlock = all-off + tpc_unlock = all-off dans tx.ini.\nRéservé aux cartes Turing (RTX 20 / GTX 16 TU106) dont des blocs GPC sains ont été bridés en usine. Ne pas cocher sur RTX 30 / 40.",
                "Writes gpc_unlock = all-off + tpc_unlock = all-off to tx.ini.\nOnly for Turing GPUs (RTX 20 / GTX 16 TU106) with healthy factory-disabled GPCs. Leave unchecked on RTX 30 / 40." } },
            { "tip.upd_tpc", new[] {
                "Écrit tpc_unlock = all-off dans tx.ini pour réactiver les unités TPC/SM saines bridées en usine sur cartes Turing (protège automatiquement les unités défectueuses).",
                "Writes tpc_unlock = all-off to tx.ini to re-enable healthy factory-disabled TPC/SM units on Turing GPUs (automatically skips defective blocks)." } },
            { "tip.upd_ssdiag", new[] {
                "Télécharge l'utilitaire officiel ssdiag sur la clé USB pour vérifier en direct les registres matériels depuis Windows (vérifie qu'aucune veille n'a réinitialisé le GPU).",
                "Downloads the official ssdiag verifier onto your USB stick to inspect live GPU hardware registers inside Windows (confirms no sleep reset wiped the unlock)." } },

            // Tab 3: AI / CUDA Optimizations (NVIDIA Control Panel DRS + Windows)
            { "ai.banner.title", new[] { "Preset IA / CUDA clé en main (Panneau NVIDIA + Windows)", "Turnkey AI / CUDA Preset (NVIDIA Control Panel + Windows)" } },
            { "ai.banner.scope", new[] { "Réglages globaux — s'applique à tous les GPU du PC (indépendant de la carte choisie en onglet 1)", "Global settings — applies to all GPUs in this PC (independent of the GPU selected in Tab 1)" } },
            { "ai.banner.desc", new[] { "Injecte directement les réglages recommandés dans le Panneau de configuration NVIDIA (via nvapi64.dll natif, zéro patch de DLL) et Windows. 100 % réversible à tout moment.", "Injects recommended AI/CUDA settings directly into the NVIDIA Control Panel (via native nvapi64.dll, zero DLL patching) and Windows. 100% reversible at any time." } },
            { "ai.btn.apply_preset", new[] { "⚡ Appliquer le Preset IA / CUDA recommandé", "⚡ Apply Recommended AI / CUDA Preset" } },
            { "ai.btn.preset_active", new[] { "✓ Preset IA / CUDA actif", "✓ AI / CUDA Preset Active" } },
            { "ai.btn.restore_all", new[] { "↺ Tout restaurer par défaut", "↺ Restore All Defaults" } },
            { "ai.tip.apply_preset", new[] {
                "Applique en un clic les réglages IA/CUDA recommandés :\n• CUDA Force P2 State → Off (pleine vitesse VRAM P0)\n• CUDA Sysmem Fallback → Strict VRAM (No Sysmem Fallback)\n• Cache de shaders → 10 Go\n• Optimisation threadée → Activé\n• Windows TdrDelay → 60 s (évite les crashs pilote sur gros prompts LLM)\n• Veille GPU RTD3 → Désactivée\n\nNote : Mode d'alimentation (Perf max) et Mode TCC restent volontairement séparés pour votre contrôle.",
                "One-click application of recommended AI/CUDA settings:\n• CUDA Force P2 State → Off (full P0 VRAM frequency)\n• CUDA Sysmem Fallback → Strict VRAM (Prefer No Sysmem Fallback)\n• Shader Cache Size → 10 GB\n• Threaded Optimization → On\n• Windows TdrDelay → 60 s (prevents driver timeout on heavy LLM prompts)\n• GPU RTD3 Sleep → Disabled\n\nNote: Power Management (Max Perf) and TCC Mode stay separate so you remain in full control." } },
            { "ai.tip.preset_active", new[] {
                "Tous les réglages du Preset IA / CUDA recommandé sont déjà actifs. Utilisez « Tout restaurer par défaut » pour revenir aux valeurs usine.",
                "All recommended AI / CUDA Preset settings are already active. Use 'Restore All Defaults' to revert to factory settings." } },
            { "ai.tip.restore_all", new[] {
                "Restaure tous les paramètres du Panneau NVIDIA (y compris Alimentation), supprime TdrDelay (retour à 2 s) et rétablit la veille RTD3 d'origine.",
                "Restores all NVIDIA Control Panel settings (including Power Management), removes TdrDelay (back to 2s), and restores default RTD3 sleep." } },
            { "ai.confirm.preset", new[] { "Appliquer le Preset IA / CUDA recommandé ?\n\n• Panneau NVIDIA : Force P2 = Off, Sysmem Fallback = Strict VRAM, Cache Shaders = 10 Go, Optimisation threadée = Activé\n• Windows : TdrDelay = 60 s, RTD3 = Désactivé\n\nUne demande Administrateur (UAC) va s'afficher. 100 % réversible.", "Apply the recommended AI / CUDA Preset?\n\n• NVIDIA Control Panel: Force P2 = Off, Sysmem Fallback = Strict VRAM, Shader Cache = 10 GB, Threaded Opt = On\n• Windows: TdrDelay = 60s, RTD3 = Disabled\n\nAn Administrator (UAC) prompt will appear. 100% reversible." } },
            { "ai.confirm.restore", new[] { "Restaurer tous les paramètres IA / CUDA (Panneau NVIDIA + TdrDelay + RTD3) aux valeurs usine ?", "Restore all AI / CUDA settings (NVIDIA Control Panel + TdrDelay + RTD3) to factory defaults?" } },
            { "ai.sec.drs", new[] { "Panneau de configuration NVIDIA (NvAPI DRS en direct)", "NVIDIA Control Panel (Live NvAPI DRS)" } },
            { "ai.sec.sys", new[] { "Système Windows & Mode Compute pur (TDR · RTD3 · TCC · GSP)", "Windows System & Pure Compute Mode (TDR · RTD3 · TCC · GSP)" } },
            { "ai.col.setting", new[] { "Paramètre", "Setting" } },
            { "ai.col.current", new[] { "État actuel", "Current State" } },
            { "ai.col.target", new[] { "Preset IA", "AI Preset" } },
            { "ai.col.control", new[] { "Action / Réglage", "Action / Control" } },
            { "ai.drs.unavail", new[] { "nvapi64.dll indisponible (pilote NVIDIA non détecté).", "nvapi64.dll unavailable (NVIDIA driver not detected)." } },
            { "ai.btn.apply", new[] { "Appliquer", "Apply" } },
            { "ai.btn.active", new[] { "✓ Actif", "✓ Active" } },

            // Individual DRS rows + pedagogical tooltips
            { "ai.p2.name", new[] { "CUDA – Force P2 State", "CUDA – Force P2 State" } },
            { "ai.p2.off", new[] { "Off (Pleine vitesse VRAM P0)", "Off (Full P0 VRAM clock)" } },
            { "ai.p2.on", new[] { "On (Bridé P2 — défaut)", "On (P2 capped — default)" } },
            { "ai.p2.tip", new[] {
                "Réglage caché du Panneau NVIDIA (ID 0x50166C5E).\n• Par défaut (On), le pilote bride la fréquence VRAM en état P2 (-200 à -800 MHz) dès qu'un calcul CUDA/IA tourne.\n• Sur Off, la VRAM tourne à sa pleine fréquence P0 → gain direct en bande passante pour LLM, Stable Diffusion et PyTorch.",
                "Hidden NVIDIA Control Panel setting (ID 0x50166C5E).\n• By default (On), the driver drops VRAM clocks to P2 state (-200 to -800 MHz) during CUDA/AI workloads.\n• Setting Off keeps full P0 VRAM speed → direct bandwidth gain for LLMs, Stable Diffusion, and PyTorch." } },

            { "ai.sysmem.name", new[] { "CUDA – Débordement RAM (Sysmem)", "CUDA – Sysmem Fallback Policy" } },
            { "ai.sysmem.def", new[] { "Défaut pilote", "Driver Default" } },
            { "ai.sysmem.no", new[] { "Strict VRAM (No Sysmem)", "Strict VRAM (No Sysmem)" } },
            { "ai.sysmem.yes", new[] { "Débordement RAM (Prefer Sysmem)", "RAM Overflow (Prefer Sysmem)" } },
            { "ai.sysmem.tip", new[] {
                "Contrôle ce qui se passe quand un modèle IA dépasse la VRAM physique (ID 0x10ECECC9).\n• Strict VRAM (recommandé Preset) : vitesse maximale constante, zéro effondrement brutal en RAM système (renvoie une erreur OOM propre si trop gros).\n• Débordement RAM : permet de charger un modèle plus gros que la VRAM sans crash, mais beaucoup plus lent.",
                "Controls what happens when an AI model exceeds physical VRAM (ID 0x10ECECC9).\n• Strict VRAM (Preset recommended): consistent peak speed, zero sudden crawl into system RAM (returns clean OOM if too large).\n• RAM Overflow: lets oversized models load without crashing, at much slower speed." } },

            { "ai.cache.name", new[] { "Taille du cache de shaders", "Shader Cache Size" } },
            { "ai.cache.def", new[] { "Défaut pilote (4 Go)", "Driver Default (4 GB)" } },
            { "ai.cache.4", new[] { "4 Go", "4 GB" } },
            { "ai.cache.10", new[] { "10 Go (Recommandé)", "10 GB (Recommended)" } },
            { "ai.cache.10_short", new[] { "10 Go", "10 GB" } },
            { "ai.cache.unlim", new[] { "Illimité", "Unlimited" } },
            { "ai.cache.tip", new[] {
                "Taille maximale du cache disque des shaders et kernels compilés (ID 0x00AC8497).\nPasser à 10 Go ou Illimité évite les recompilations répétitives lorsque vous alternez entre plusieurs outils IA/3D.",
                "Max disk cache for compiled shaders & GPU kernels (ID 0x00AC8497).\nSetting 10 GB or Unlimited avoids repeated kernel recompilations when switching between AI/3D apps." } },

            { "ai.thread.name", new[] { "Optimisation threadée", "Threaded Optimization" } },
            { "ai.thread.auto", new[] { "Auto (défaut)", "Auto (default)" } },
            { "ai.thread.on", new[] { "Activée (On)", "On" } },
            { "ai.thread.off", new[] { "Désactivée (Off)", "Off" } },
            { "ai.thread.tip", new[] {
                "Autorise le pilote NVIDIA à répartir la soumission des tâches sur plusieurs cœurs CPU (ID 0x20C1221E). Utile sur les pipelines IA/3D multi-threads.",
                "Allows the NVIDIA driver to offload command submission across multiple CPU cores (ID 0x20C1221E). Helpful for multi-threaded AI/3D pipelines." } },

            { "ai.power.name", new[] { "Mode d'alimentation GPU (Optionnel)", "GPU Power Management (Optional)" } },
            { "ai.power.adapt", new[] { "Normal / Adaptive (défaut)", "Normal / Adaptive (default)" } },
            { "ai.power.max", new[] { "Performances maximales", "Prefer Maximum Performance" } },
            { "ai.power.opt", new[] { "Puissance optimale", "Optimal Power" } },
            { "ai.power.sep_note", new[] { "Séparé (conso repos ↑)", "Separate (higher idle draw)" } },
            { "ai.power.tip", new[] {
                "Réglage proposé SÉPARÉMENT du Preset 1-clic (ID 0x1057EB71).\n• Performances maximales : empêche les chutes de fréquences entre deux requêtes IA.\n• Contrepartie : consommation électrique au repos plus élevée (le GPU reste à des fréquences hautes).",
                "Offered SEPARATELY from the 1-click preset (ID 0x1057EB71).\n• Prefer Maximum Performance: prevents clock dips between AI inference bursts.\n• Trade-off: noticeably higher idle power draw since clocks stay elevated." } },

            // System rows: TDR & TCC
            { "ai.tdr.name", new[] { "Délai anti-crash pilote (TdrDelay)", "Driver Watchdog Timeout (TdrDelay)" } },
            { "ai.tdr.def", new[] { "2 s (défaut Windows)", "2s (Windows default)" } },
            { "ai.tdr.custom", new[] { "{0} s (optimisé IA)", "{0}s (AI optimized)" } },
            { "ai.tdr.btn_set", new[] { "Passer à 60 s", "Set to 60s" } },
            { "ai.tdr.btn_res", new[] { "Restaurer (2 s)", "Restore (2s)" } },
            { "ai.gsp.opt_label", new[] { "Optionnel", "Optional" } },
            { "ai.tdr.tip", new[] {
                "Clé registre officielle Microsoft (HKLM\\...\\Control\\GraphicsDrivers\\TdrDelay & TdrDdiDelay).\n• Par défaut (2 s), si un gros prompt LLM ou lot CUDA occupe le GPU plus de 2 secondes, Windows tue le pilote (écran noir / erreur TDR).\n• Passer à 60 s supprime ces faux crashs sous charge lourde. Nécessite un redémarrage.",
                "Official Microsoft registry key (HKLM\\...\\Control\\GraphicsDrivers\\TdrDelay & TdrDdiDelay).\n• By default (2s), if a heavy LLM prompt eval or CUDA batch blocks the GPU >2 seconds, Windows kills the driver (black screen / TDR reset).\n• Raising to 60s eliminates false timeouts under heavy compute. Reboot required." } },

            { "ai.tcc.tip", new[] {
                "Mode TCC (Tesla Compute Cluster via nvidia-smi -i X -dm 1) réservé aux cartes Workstation / Quadro / Tesla SANS écran branché.\n• Avantages : 0 Mo de VRAM pris par le bureau Windows, latence CUDA réduite et watchdog TDR complètement supprimé.\n• Sécurité : bloqué automatiquement sur tout GPU qui affiche un écran (impossible de provoquer un écran noir). Nécessite un redémarrage.",
                "TCC mode (Tesla Compute Cluster via nvidia-smi -i X -dm 1) for headless Workstation / Quadro / Tesla GPUs with NO monitor attached.\n• Benefits: 0 MB VRAM used by Windows desktop, lower CUDA launch latency, and zero TDR watchdog.\n• Safety: automatically blocked on any GPU driving an active display (cannot cause a black screen). Reboot required." } },
            { "ai.tcc.btn_on", new[] { "Activer TCC (Compute pur)", "Enable TCC (Pure Compute)" } },
            { "ai.tcc.btn_off", new[] { "Revenir WDDM", "Revert to WDDM" } },
            { "ai.tcc.display_locked", new[] { "Écran actif — WDDM obligatoire (protégé)", "Active display — WDDM required (protected)" } },
            { "ai.tcc.unsupported", new[] { "Non supporté (GeForce — WDDM uniquement)", "Not supported (GeForce — WDDM only)" } },
            { "ai.tcc.pending", new[] { "{0} (→ {1} au redémarrage)", "{0} (→ {1} after reboot)" } },
            { "ai.tcc.blocked_display", new[] { "Sécurité : ce GPU alimente un écran actif. Impossible d'activer le mode TCC dessus.", "Safety guard: this GPU has an active display attached. Refusing to enable TCC." } },
            { "ai.tcc.confirm_on", new[] { "Passer GPU {0} ({1}) en mode TCC (Compute pur) ?\n\nAucun écran n'est branché sur cette carte.\n• 0 Mo VRAM pris par Windows · latence CUDA réduite · plus de TDR.\n• Le pilote NVIDIA peut redémarrer à chaud immédiatement (bref écran noir / scintillement normal de 1–2 s ; sauvegardez vos travaux 3D/IA en cours).\n• Si la bascule reste en attente, un redémarrage Windows l'appliquera (100 % réversible vers WDDM).", "Switch GPU {0} ({1}) to TCC (Pure Compute) mode?\n\nNo monitor is attached to this card.\n• 0 MB VRAM used by Windows · lower CUDA latency · no TDR watchdog.\n• The NVIDIA driver may restart live immediately (a brief 1–2s screen flicker / black screen is normal; save open 3D/AI work first).\n• If pending, a Windows reboot completes the switch (100% reversible back to WDDM)." } },
            { "ai.tcc.confirm_off", new[] { "Revenir en mode WDDM (graphique standard) sur GPU {0} ({1}) ?\n\n• Le pilote NVIDIA peut redémarrer à chaud immédiatement (bref écran noir / scintillement normal de 1–2 s ; sauvegardez vos travaux 3D/IA en cours).\n• Si la bascule reste en attente, un redémarrage Windows l'appliquera.", "Revert GPU {0} ({1}) back to standard WDDM mode?\n\n• The NVIDIA driver may restart live immediately (a brief 1–2s screen flicker / black screen is normal; save open 3D/AI work first).\n• If pending, a Windows reboot completes the switch." } },
            { "ui.disclaimer", new[] { "⚠ Avertissement : logiciel open-source (licence MIT) fourni « en l'état », sans garantie. Outil indépendant (non affilié à NVIDIA ni à nv-uefi-unlocker). Utilisation et réglages entièrement sous votre responsabilité.", "⚠ Disclaimer: open-source software (MIT license) provided \"as is\" without warranty. Independent tool (not affiliated with NVIDIA or nv-uefi-unlocker). Use and system changes entirely at your own risk." } },
            { "tip.app_version", new[] { "Ouvrir la page des versions GitHub (Doc-Brown33/NV-Unlock-View) pour vérifier manuellement s'il existe une nouvelle version.", "Open the GitHub Releases page (Doc-Brown33/NV-Unlock-View) to manually check for newer versions." } },
        };

        public static string T(string key)
        {
            string[] pair;
            if (Table.TryGetValue(key, out pair))
                return Current == Lang.Fr ? pair[0] : pair[1];
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        public static string FormatMiB(int mib)
        {
            if (mib <= 0) return "—";
            if (mib >= 1024 && (mib % 1024 == 0 || mib >= 4096))
            {
                double gib = mib / 1024.0;
                string unit = Current == Lang.Fr ? "Go" : "GB";
                return Math.Abs(gib - Math.Round(gib)) < 0.05
                    ? string.Format("{0:0} {1}", Math.Round(gib), unit)
                    : string.Format("{0:0.#} {1}", gib, unit);
            }
            return string.Format("{0} {1}", mib, Current == Lang.Fr ? "Mo" : "MB");
        }
    }
}
