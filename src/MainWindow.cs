using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using Microsoft.Win32;

namespace NvUnlockView
{
    public sealed class MainWindow : Window
    {
        // Active TooLLMote theme palette (Dark = deep petrol green + gold; Light = warm beige + gold)
        private AppTheme _theme = AppTheme.Dark;
        private ThemePalette _p = ThemePalette.Dark;

        private Brush BgWindow      { get { return _p.BgWindow; } }
        private Brush BgCard        { get { return _p.BgCard; } }
        private Brush BgCardAlt     { get { return _p.BgCardAlt; } }
        private Brush BgSubCard     { get { return _p.BgSubCard; } }
        private Brush BgTableHead   { get { return _p.BgTableHead; } }
        private Brush BorderCard    { get { return _p.BorderCard; } }
        private Brush BorderStrong  { get { return _p.BorderStrong; } }
        private Brush HeadingGold   { get { return _p.HeadingGold; } }
        private Brush TextPrimary   { get { return _p.TextPrimary; } }
        private Brush TextMuted     { get { return _p.TextMuted; } }
        private Brush AccentGreen   { get { return _p.AccentGreen; } }
        private Brush NvGreen       { get { return _p.NvGreen; } }
        private Brush AccentGreenBg { get { return _p.AccentGreenBg; } }
        private Brush AccentAmber   { get { return _p.AccentAmber; } }
        private Brush AccentAmberBg { get { return _p.AccentAmberBg; } }
        private Brush AccentAmberBd { get { return _p.AccentAmberBd; } }
        private Brush AccentRed     { get { return _p.AccentRed; } }
        private Brush AccentRedBg   { get { return _p.AccentRedBg; } }
        private Brush AccentRedBd   { get { return _p.AccentRedBd; } }
        private Brush AccentBlue    { get { return _p.AccentBlue; } }
        private Brush AccentBlueBg  { get { return _p.AccentBlueBg; } }
        private Brush AccentBlueBd  { get { return _p.AccentBlueBd; } }

        private enum CellTone { Neutral, Bottleneck, Unlocked, NativeMax, Lost }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly string _appDir;
        private string _customLogPath;
        private List<GpuLiveInfo> _liveGpus = new List<GpuLiveInfo>();
        private LoaderLogSummary _loaderSummary;
        private List<SsdiagGpuReport> _ssdiagReports = new List<SsdiagGpuReport>();
        private List<MergedGpuStatus> _merged = new List<MergedGpuStatus>();
        private List<ReleaseInfo> _releases = new List<ReleaseInfo>();
        private List<UsbDriveCandidate> _eligibleDrives = new List<UsbDriveCandidate>();
        private DrsSnapshot _drsSnapshot;
        private int? _tdrDelaySec;
        private int _selectedGpuIndex;
        private int _activeTabIndex;

        private Grid _rootGrid;
        private ProgressBar _updProgress;
        private TextBlock _updStatusText;
        private Border _updResultBanner;
        private TextBlock _updResultTitle;
        private TextBlock _updResultBody;
        private Button _btnInstall;
        private Button _btnCheckGitHub;
        private ComboBox _cbRelease;
        private ComboBox _cbBootEfi;
        private ComboBox _cbDrive;
        private ComboBox _cbFamily;
        private ComboBox _cbAutoRun;
        private ComboBox _cbConsole;
        private ComboBox _cbChain;
        private CheckBox _chkSsdiag;
        private CheckBox _chkGpc;
        private CheckBox _chkTpc;
        private CheckBox _chkRebar;

        // Install lock & persisted Tab 3 state (survives tab/theme/language rebuilds)
        private bool _isInstalling;
        private bool _isPopulatingUpdater;
        private string _updSelectedDriveRoot;
        private string _updSelectedReleaseTag;
        private string _updSelectedBootEfiName;
        private string _updFamilyKey = "localhost";
        private string _updAutoRunKey = "5";
        private string _updConsoleKey = "quiet";
        private string _updChainKey = "windows";
        private bool _updDownloadSsdiag = true;
        private bool _updGpc;
        private bool _updTpc;
        private bool _updRebar;
        private InstallResult _updLastResult;

        // Live Tensor Core benchmark cache (keyed by normalized PCI BDF — 100% on-demand)
        private readonly Dictionary<string, TensorBenchResult> _tensorBenchByBdf = new Dictionary<string, TensorBenchResult>(StringComparer.OrdinalIgnoreCase);
        private string _tensorBenchRunningBdf;

        public MainWindow()
        {
            _appDir = AppDomain.CurrentDomain.BaseDirectory;
            Title = I18n.T("app.title");
            var work = SystemParameters.WorkArea;
            Width = Math.Min(1162, Math.Max(920, work.Width - 24));
            Height = Math.Min(860, work.Height - 24);
            MinWidth = Math.Min(1000, work.Width - 40);
            MinHeight = Math.Min(700, work.Height - 36);
            Background = BgWindow;
            Foreground = TextPrimary;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = _p.FontUi;
            Closing += (s, e) =>
            {
                if (_isInstalling)
                {
                    e.Cancel = true;
                    ThemedDialog.ShowInfo(this, _p, _brandLogoImage, I18n.T("app.title"), I18n.T("upd.closing_busy"), isWarning: true);
                }
            };

            // Frameless modern window (no classic gray Windows titlebar)
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            BorderBrush = BorderStrong;
            BorderThickness = new Thickness(1.2);
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 76,
                ResizeBorderThickness = new Thickness(6),
                GlassFrameThickness = new Thickness(0),
                CornerRadius = new CornerRadius(10),
                UseAeroCaptionButtons = false
            });
            SourceInitialized += (s, e) => ApplyWindows11RoundedCorners();
            StateChanged += (s, e) =>
            {
                if (_rootGrid != null)
                    _rootGrid.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            };

            ApplyModernThemeResources();
            TryLoadEmbeddedWindowIcon();

            _rootGrid = new Grid();
            Content = _rootGrid;

            ReloadHardwareAndLogs();
            BuildUi();
        }

        private void ApplyWindows11RoundedCorners()
        {
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;
                int dark = _theme == AppTheme.Dark ? 1 : 0;
                DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
                int round = 2;
                DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUND
            }
            catch { }
        }

        private void ApplyModernThemeResources()
        {
            _p = ThemePalette.For(_theme);
            Background = _p.BgWindow;
            Foreground = _p.TextPrimary;
            BorderBrush = _p.BorderStrong;
            FontFamily = _p.FontUi;
            try
            {
                var newRd = _p.BuildResourceDictionary();
                Resources.MergedDictionaries.Clear();
                Resources.MergedDictionaries.Add(newRd);
            }
            catch { }
            ApplyWindows11RoundedCorners();
        }

        private void ToggleTheme()
        {
            if (_isInstalling) return;
            _theme = _theme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
            ApplyModernThemeResources();
            BuildUi();
        }

        private ImageSource _brandLogoImage;

        private void TryLoadEmbeddedWindowIcon()
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (var stream = asm.GetManifestResourceStream("logo.png"))
                {
                    if (stream == null) return;
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.StreamSource = stream;
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    _brandLogoImage = bmp;
                    Icon = bmp;
                }
            }
            catch { }
        }

        private void ReloadHardwareAndLogs()
        {
            _liveGpus = HardwareProbe.ProbeAllGpus();
            string logPath = !string.IsNullOrEmpty(_customLogPath) && File.Exists(_customLogPath)
                ? _customLogPath
                : LogParsers.FindLoaderLog(_appDir);
            _loaderSummary = !string.IsNullOrEmpty(logPath) ? LogParsers.ParseLoaderLogFile(logPath) : null;
            _merged = LogParsers.Merge(_liveGpus, _loaderSummary, _ssdiagReports);
            _drsSnapshot = NvApiDrs.ReadGlobalSnapshot();
            _tdrDelaySec = WindowsTweaks.ReadTdrDelaySeconds();
            if (_selectedGpuIndex >= _merged.Count) _selectedGpuIndex = 0;
        }

        private void BuildUi()
        {
            Title = I18n.T("app.title");
            _rootGrid.Children.Clear();
            _rootGrid.RowDefinitions.Clear();
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Tabs
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Content

            var header = BuildHeader();
            Grid.SetRow(header, 0);
            _rootGrid.Children.Add(header);

            var tabBar = BuildTabBar();
            Grid.SetRow(tabBar, 1);
            _rootGrid.Children.Add(tabBar);

            var contentHost = new Grid { ClipToBounds = true };
            if (_brandLogoImage != null)
            {
                var watermark = new Image
                {
                    Source = _brandLogoImage,
                    Width = 460,
                    Height = 460,
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Opacity = _theme == AppTheme.Dark ? 0.34 : 0.28,
                    IsHitTestVisible = false
                };
                RenderOptions.SetBitmapScalingMode(watermark, BitmapScalingMode.HighQuality);
                contentHost.Children.Add(watermark);
            }

            UIElement content = _activeTabIndex == 0
                ? BuildDashboardView()
                : (_activeTabIndex == 1 ? BuildAiOptimizationsView() : BuildUpdaterView());
            contentHost.Children.Add(content);

            Grid.SetRow(contentHost, 2);
            _rootGrid.Children.Add(contentHost);
        }

        private UIElement BuildHeader()
        {
            var border = new Border
            {
                Background = _p.BgHeader,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(8, 2, 16, 2)
            };

            var dock = new DockPanel();

            // Right: Theme switch (Dark/Light) + Language switch (FR/EN) + Frameless Window Controls
            var rightPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(rightPanel, Dock.Right);

            var btnTheme = MakePillButton(_theme == AppTheme.Dark ? I18n.T("theme.to_light") : I18n.T("theme.to_dark"), false);
            btnTheme.Margin = new Thickness(0, 0, 10, 0);
            btnTheme.Foreground = HeadingGold;
            btnTheme.BorderBrush = BorderCard;
            btnTheme.IsEnabled = !_isInstalling;
            AttachTip(btnTheme, I18n.T("tip.theme_toggle"));
            WindowChrome.SetIsHitTestVisibleInChrome(btnTheme, true);
            btnTheme.Click += (s, e) => ToggleTheme();
            rightPanel.Children.Add(btnTheme);

            var btnFr = MakePillButton("FR", I18n.Current == Lang.Fr);
            btnFr.IsEnabled = !_isInstalling;
            WindowChrome.SetIsHitTestVisibleInChrome(btnFr, true);
            btnFr.Click += (s, e) => { if (_isInstalling) return; I18n.Current = Lang.Fr; BuildUi(); };
            var btnEn = MakePillButton("EN", I18n.Current == Lang.En);
            btnEn.Margin = new Thickness(6, 0, 14, 0);
            btnEn.IsEnabled = !_isInstalling;
            WindowChrome.SetIsHitTestVisibleInChrome(btnEn, true);
            btnEn.Click += (s, e) => { if (_isInstalling) return; I18n.Current = Lang.En; BuildUi(); };
            rightPanel.Children.Add(btnFr);
            rightPanel.Children.Add(btnEn);

            var sepChrome = new Border { Width = 1, Height = 20, Background = BorderCard, Margin = new Thickness(0, 0, 10, 0) };
            rightPanel.Children.Add(sepChrome);

            var btnMin = new Button { Content = "—", Style = (Style)TryFindResource("NvChromeBtn") };
            WindowChrome.SetIsHitTestVisibleInChrome(btnMin, true);
            btnMin.Click += (s, e) => WindowState = WindowState.Minimized;

            var btnMax = new Button { Content = WindowState == WindowState.Maximized ? "❐" : "▢", Style = (Style)TryFindResource("NvChromeBtn"), Margin = new Thickness(2, 0, 2, 0) };
            WindowChrome.SetIsHitTestVisibleInChrome(btnMax, true);
            btnMax.Click += (s, e) => { WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; if (!_isInstalling) BuildUi(); };

            var btnClose = new Button { Content = "✕", Style = (Style)TryFindResource("NvChromeCloseBtn") };
            WindowChrome.SetIsHitTestVisibleInChrome(btnClose, true);
            btnClose.Click += (s, e) => Close();

            rightPanel.Children.Add(btnMin);
            rightPanel.Children.Add(btnMax);
            rightPanel.Children.Add(btnClose);
            dock.Children.Add(rightPanel);

            // Left: Brand Logo (NV / u_V) + Title + Subtitle
            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            UIElement logoElement;
            if (_brandLogoImage != null)
            {
                logoElement = new Image
                {
                    Source = _brandLogoImage,
                    Width = 72,
                    Height = 72,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(0, 0, 12, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                RenderOptions.SetBitmapScalingMode(logoElement, BitmapScalingMode.HighQuality);
            }
            else
            {
                var fallbackSp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                fallbackSp.Children.Add(new TextBlock { Text = "NV", Foreground = TextPrimary, FontWeight = FontWeights.Bold, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, LineHeight = 14 });
                fallbackSp.Children.Add(new TextBlock { Text = "u_V", Foreground = AccentGreen, FontWeight = FontWeights.Bold, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, LineHeight = 12 });
                logoElement = new Border
                {
                    Width = 42, Height = 42,
                    CornerRadius = new CornerRadius(8),
                    Background = AccentGreenBg,
                    BorderBrush = AccentGreen,
                    BorderThickness = new Thickness(1.5),
                    Margin = new Thickness(0, 0, 12, 0),
                    Child = fallbackSp
                };
            }
            left.Children.Add(logoElement);

            var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleRow.Children.Add(new TextBlock { Text = "NV-Unlock View", FontFamily = _p.FontDisplay, FontSize = 18.5, FontWeight = FontWeights.Bold, Foreground = TextPrimary });

            var verLink = new TextBlock
            {
                Text = AppMeta.DisplayVersion,
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                FontStyle = FontStyles.Italic,
                Foreground = HeadingGold,
                Margin = new Thickness(8, 0, 0, 2),
                VerticalAlignment = VerticalAlignment.Bottom,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            WindowChrome.SetIsHitTestVisibleInChrome(verLink, true);
            AttachTip(verLink, I18n.T("tip.app_version"));
            verLink.MouseEnter += (s, e) => verLink.Foreground = AccentGreen;
            verLink.MouseLeave += (s, e) => verLink.Foreground = HeadingGold;
            verLink.MouseLeftButtonUp += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo { FileName = AppMeta.ReleasesUrl, UseShellExecute = true }); } catch { }
            };
            titleRow.Children.Add(verLink);

            titles.Children.Add(titleRow);
            titles.Children.Add(new TextBlock { Text = I18n.T("app.subtitle"), FontSize = 12, Foreground = TextMuted });
            left.Children.Add(titles);

            dock.Children.Add(left);
            border.Child = dock;
            return border;
        }

        private UIElement BuildTabBar()
        {
            var bar = new Border
            {
                Background = BgWindow,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(20, 8, 20, 0)
            };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(MakeTabButton(I18n.T("tab.dashboard"), 0));
            sp.Children.Add(MakeTabButton(I18n.T("tab.ai"), 1));
            sp.Children.Add(MakeTabButton(I18n.T("tab.updater"), 2));
            bar.Child = sp;
            return bar;
        }

        private Button MakeTabButton(string label, int idx)
        {
            bool active = _activeTabIndex == idx;
            var btn = new Button
            {
                Content = label,
                Style = (Style)TryFindResource("NvTabButton"),
                Padding = new Thickness(16, 9, 16, 10),
                Margin = new Thickness(0, 0, 8, 0),
                Background = active ? BgCard : Brushes.Transparent,
                Foreground = active ? AccentGreen : TextMuted,
                BorderBrush = active ? NvGreen : Brushes.Transparent,
                BorderThickness = new Thickness(0, 0, 0, active ? 2.5 : 0),
                FontSize = 13.5,
                FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
                IsEnabled = !_isInstalling
            };
            btn.Click += (s, e) => { if (_isInstalling) return; _activeTabIndex = idx; BuildUi(); };
            return btn;
        }

        // =====================================================================
        // TAB 1 : GPU-Z STYLE BEFORE / AFTER DASHBOARD
        // =====================================================================
        private UIElement BuildDashboardView()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(18, 12, 18, 12) };
            var stack = new StackPanel();

            // Top selector bar (GPU picker + loader version badge + actions)
            stack.Children.Add(BuildGpuSelectorBar());

            if (_merged.Count == 0)
            {
                stack.Children.Add(MakeInfoBanner(I18n.T("verdict.unknown"), I18n.T("verdict.unknown.desc"), AccentAmberBg, AccentAmber));
                scroll.Content = stack;
                return scroll;
            }

            var gpu = _merged[_selectedGpuIndex];

            // Verdict Banner
            stack.Children.Add(BuildVerdictBanner(gpu));

            // Main Before -> After comparison table card
            stack.Children.Add(BuildComparisonCard(gpu));

            // Health & Hardware details 2-column row
            var twoCol = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            twoCol.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            twoCol.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            twoCol.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var healthCard = BuildHealthCard(gpu);
            Grid.SetColumn(healthCard, 0);
            twoCol.Children.Add(healthCard);

            var hwCard = BuildHardwareCard(gpu);
            Grid.SetColumn(hwCard, 2);
            twoCol.Children.Add(hwCard);

            stack.Children.Add(twoCol);

            // Collapsed technical expander (raw hex hidden by default!)
            stack.Children.Add(BuildTechExpander(gpu));

            scroll.Content = stack;
            return scroll;
        }

        private UIElement BuildGpuSelectorBar()
        {
            var card = new Border
            {
                Background = BgCard,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 8, 14, 8),
                Margin = new Thickness(0, 0, 0, 10)
            };

            var root = new StackPanel();

            // Row 1: GPU Picker + Stick version badge (plenty of horizontal room — zero clipping!)
            var topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var stickInfo = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (_loaderSummary != null && !string.IsNullOrEmpty(_loaderSummary.LoaderVersion))
            {
                stickInfo.Children.Add(new TextBlock
                {
                    Text = "● ",
                    Foreground = AccentBlue,
                    FontSize = 10,
                    VerticalAlignment = VerticalAlignment.Center
                });
                stickInfo.Children.Add(new TextBlock
                {
                    Text = I18n.T("hdr.stick_ver") + " : ",
                    Foreground = TextMuted,
                    FontSize = 12,
                    VerticalAlignment = VerticalAlignment.Center
                });
                stickInfo.Children.Add(new TextBlock
                {
                    Text = _loaderSummary.LoaderVersion,
                    Foreground = AccentBlue,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            else
            {
                stickInfo.Children.Add(new TextBlock
                {
                    Text = I18n.T("hdr.no_log"),
                    Foreground = TextMuted,
                    FontSize = 12,
                    FontStyle = FontStyles.Italic,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            DockPanel.SetDock(stickInfo, Dock.Right);
            topRow.Children.Add(stickInfo);

            var gpuRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            gpuRow.Children.Add(new TextBlock { Text = I18n.T("hdr.gpu") + " :", Foreground = TextMuted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), FontSize = 12.5, FontWeight = FontWeights.Medium });

            var cbGpu = MakeComboBox(360);
            for (int i = 0; i < _merged.Count; i++)
            {
                var g = _merged[i];
                string lbl = string.Format("GPU {0} — {1}", i, g.Name);
                if (!string.IsNullOrEmpty(g.Bdf)) lbl += "  [" + g.Bdf + "]";
                cbGpu.Items.Add(lbl);
            }
            if (_merged.Count > 0) cbGpu.SelectedIndex = _selectedGpuIndex;
            cbGpu.SelectionChanged += (s, e) =>
            {
                if (cbGpu.SelectedIndex >= 0 && cbGpu.SelectedIndex != _selectedGpuIndex)
                {
                    _selectedGpuIndex = cbGpu.SelectedIndex;
                    BuildUi();
                }
            };
            gpuRow.Children.Add(cbGpu);
            topRow.Children.Add(gpuRow);
            root.Children.Add(topRow);

            // Row 2: Action buttons (clean dark styling, NVIDIA Green hover, zero white disabled boxes)
            var actions = new WrapPanel { Orientation = Orientation.Horizontal };

            var btnRefresh = MakeActionButton(I18n.T("btn.refresh"), false);
            btnRefresh.Margin = new Thickness(0, 0, 8, 0);
            btnRefresh.Click += (s, e) =>
            {
                _tensorBenchByBdf.Clear();
                ReloadHardwareAndLogs();
                BuildUi();
            };
            actions.Children.Add(btnRefresh);

            var btnBrowseLog = MakeActionButton(I18n.T("btn.browse_log"), false);
            btnBrowseLog.Margin = new Thickness(0, 0, 8, 0);
            btnBrowseLog.Click += (s, e) =>
            {
                var dlg = new OpenFileDialog
                {
                    Filter = "nv-uefi-unlocker log (loader.log;*.log)|loader.log;*.log|All files (*.*)|*.*",
                    Title = I18n.T("btn.browse_log")
                };
                if (dlg.ShowDialog(this) == true)
                {
                    _customLogPath = dlg.FileName;
                    ReloadHardwareAndLogs();
                    BuildUi();
                }
            };
            actions.Children.Add(btnBrowseLog);

            string ssPath = LogParsers.FindSsdiagExe(_appDir);
            bool hasSs = !string.IsNullOrEmpty(ssPath);
            var btnSs = MakeActionButton(hasSs ? I18n.T("btn.ssdiag") : I18n.T("btn.ssdiag_missing"), hasSs);
            btnSs.Margin = new Thickness(0, 0, 8, 0);
            if (!hasSs)
            {
                btnSs.Foreground = AccentAmber;
                btnSs.BorderBrush = AccentAmberBd;
                btnSs.Background = AccentAmberBg;
            }
            AttachTip(btnSs, hasSs ? I18n.T("tip.ssdiag_btn") : I18n.T("tip.ssdiag_missing"));
            btnSs.Click += (s, e) =>
            {
                if (hasSs)
                {
                    RunSsdiagLive(ssPath);
                }
                else
                {
                    // Download ssdiag directly into the current app/stick directory via harmonized modal — never leaves Tab 1!
                    ThemedDialog.ShowProgressTask(this, _p, _brandLogoImage, I18n.T("ssdiag.dl_title"),
                        progress => Updater.DownloadLatestSsdiag(_appDir, progress));
                    ReloadHardwareAndLogs();
                    BuildUi();
                }
            };
            actions.Children.Add(btnSs);

            var btnCopy = MakeActionButton(I18n.T("btn.copy_summary"), false);
            btnCopy.Click += (s, e) =>
            {
                if (_merged.Count > 0)
                {
                    try
                    {
                        Clipboard.SetText(BuildPlainTextSummary(_merged[_selectedGpuIndex]));
                        btnCopy.Content = I18n.T("btn.copied");
                    }
                    catch (Exception ex)
                    {
                        ThemedDialog.ShowInfo(this, _p, _brandLogoImage, I18n.T("app.title"), ex.Message, isWarning: true);
                    }
                }
            };
            actions.Children.Add(btnCopy);

            root.Children.Add(actions);
            card.Child = root;
            return card;
        }

        private UIElement BuildVerdictBanner(MergedGpuStatus gpu)
        {
            Brush bg, fg;
            string title, desc;
            switch (gpu.Verdict)
            {
                case UnlockVerdict.Unlocked:
                    bg = AccentGreenBg; fg = AccentGreen;
                    title = "✓  " + I18n.T("verdict.unlocked");
                    desc = I18n.T("verdict.unlocked.desc");
                    break;
                case UnlockVerdict.ResetLost:
                    bg = AccentRedBg; fg = AccentRed;
                    title = "✕  " + I18n.T("verdict.reset");
                    desc = I18n.T("verdict.reset.desc");
                    break;
                case UnlockVerdict.Partial:
                    bg = AccentAmberBg; fg = AccentAmber;
                    title = "!  " + I18n.T("verdict.partial");
                    desc = I18n.T("verdict.partial.desc");
                    break;
                case UnlockVerdict.Stock:
                    bg = BgSubCard; fg = TextMuted;
                    title = "•  " + I18n.T("verdict.stock");
                    desc = I18n.T("verdict.stock.desc");
                    break;
                default:
                    bg = AccentAmberBg; fg = AccentAmber;
                    title = "?  " + I18n.T("verdict.unknown");
                    desc = I18n.T("verdict.unknown.desc");
                    break;
            }
            return MakeInfoBanner(title, desc, bg, fg);
        }

        private UIElement BuildComparisonCard(MergedGpuStatus gpu)
        {
            var card = new Border
            {
                Background = BgCard,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 12, 0, 0)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.3, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.1, GridUnitType.Star) });

            int row = 0;
            AddTableHeader(grid, ref row);

            // Row 1: Tensor / AI Half-Speed (SS0 / SS1) + optional live PTX measurement
            {
                bool isUnlocked = (gpu.Ssdiag != null && gpu.Ssdiag.SsActive.HasValue)
                    ? gpu.Ssdiag.SsActive.Value
                    : (gpu.Loader != null && gpu.Loader.SsUnlocked && gpu.Verdict != UnlockVerdict.ResetLost);
                bool isLost = gpu.Verdict == UnlockVerdict.ResetLost;

                TensorBenchResult bench = null;
                string normBdf = HardwareProbe.NormalizeBdf(gpu.Bdf);
                if (!string.IsNullOrEmpty(normBdf))
                    _tensorBenchByBdf.TryGetValue(normBdf, out bench);

                string before;
                string after;
                string gain;
                Brush badgeColor;
                CellTone bTone;
                CellTone aTone;

                if (bench != null && bench.Success)
                {
                    before = I18n.F("card.tensor.before_measured", bench.StockBaselineTflops);
                    bTone = CellTone.Bottleneck;
                    after = bench.IsFullRate
                        ? I18n.F("card.tensor.after_measured_full", bench.Fp16AccFp32Tflops)
                        : I18n.F("card.tensor.after_measured_capped", bench.Fp16AccFp32Tflops);
                    aTone = isLost ? CellTone.Lost : (bench.IsFullRate ? CellTone.Unlocked : CellTone.Bottleneck);
                    gain = bench.IsFullRate
                        ? I18n.F("card.tensor.gain_measured_full", bench.SpeedupVsStock, bench.Ratio)
                        : I18n.F("card.tensor.gain_measured_capped", bench.Ratio);
                    badgeColor = isLost ? AccentRed : (bench.IsFullRate ? AccentGreen : AccentAmber);
                }
                else
                {
                    before = gpu.Loader != null ? I18n.T("card.tensor.before_capped") : I18n.T("card.tensor.before_unknown");
                    after = isUnlocked ? I18n.T("card.tensor.after_full") : I18n.T("card.tensor.after_locked");
                    gain = isLost
                        ? I18n.T("card.tensor.gain_lost")
                        : (isUnlocked
                            ? (gpu.Ssdiag != null && gpu.Ssdiag.SsActive == true ? I18n.T("card.tensor.gain_verified") : I18n.T("card.tensor.gain_full"))
                            : I18n.T("card.tensor.gain_none"));
                    badgeColor = isLost ? AccentRed : (isUnlocked ? AccentGreen : TextMuted);
                    bTone = gpu.Loader != null ? CellTone.Bottleneck : CellTone.Neutral;
                    aTone = isLost ? CellTone.Lost : (isUnlocked ? CellTone.Unlocked : CellTone.Bottleneck);
                }

                UIElement measureBtn = null;
                if (TensorBench.IsSupportedGpu(gpu) && !string.IsNullOrEmpty(normBdf))
                {
                    bool isRunningThis = !string.IsNullOrEmpty(_tensorBenchRunningBdf) &&
                                         string.Equals(_tensorBenchRunningBdf, normBdf, StringComparison.OrdinalIgnoreCase);
                    bool hasOk = bench != null && bench.Success;
                    string btnLabel = isRunningThis
                        ? I18n.T("card.tensor.btn_running")
                        : (hasOk ? I18n.T("card.tensor.btn_remeasure") : I18n.T("card.tensor.btn_measure"));
                    var btn = MakeActionButton(btnLabel, false);
                    if (!hasOk && !isRunningThis)
                    {
                        btn.Foreground = AccentBlue;
                        btn.Background = AccentBlueBg;
                        btn.BorderBrush = AccentBlueBd;
                    }
                    btn.Padding = new Thickness(9, 4, 9, 4);
                    btn.FontSize = 11.5;
                    btn.IsEnabled = string.IsNullOrEmpty(_tensorBenchRunningBdf);
                    btn.VerticalAlignment = VerticalAlignment.Center;
                    string tipText = I18n.T("card.tensor.btn_tip");
                    if (bench != null && !bench.Success && !string.IsNullOrEmpty(bench.ErrorMessage))
                        tipText += "\n\n" + I18n.F("card.tensor.err_tip", bench.ErrorMessage);
                    AttachTip(btn, tipText);
                    string targetBdf = normBdf;
                    btn.Click += (s, e) => StartTensorBenchAsync(targetBdf);
                    measureBtn = btn;
                }

                AddTableRow(grid, ref row, I18n.T("card.tensor.title"), before, bTone, after, aTone, gain, badgeColor, tooltip: I18n.T("card.tensor.tip"), gainAction: measureBtn);
            }

            // Row 2: Hardware Feature Lock (PLM)
            {
                bool open = (gpu.Ssdiag != null && gpu.Ssdiag.PlmOpen.HasValue)
                    ? gpu.Ssdiag.PlmOpen.Value
                    : (gpu.Loader != null && gpu.Loader.PlmOpen && gpu.Verdict != UnlockVerdict.ResetLost);
                string before = I18n.T("card.plm.locked");
                string after = open ? I18n.T("card.plm.open") : I18n.T("card.plm.locked");
                string gain = open ? (I18n.Current == Lang.Fr ? "Déverrouillée" : "Unlocked") : (I18n.Current == Lang.Fr ? "Verrouillée" : "Locked");
                AddTableRow(grid, ref row, I18n.T("card.plm.title"), before, CellTone.Bottleneck, after, open ? CellTone.Unlocked : CellTone.Bottleneck, gain, open ? AccentGreen : TextMuted);
            }

            // Row 3: Compute Units (SM / CUDA / TPC / GPC)
            {
                bool coresGained = gpu.Loader != null && gpu.Loader.TpcEditRan && gpu.LiveSms > gpu.BeforeSms && gpu.BeforeSms > 0;
                string beforeStr = gpu.BeforeSms > 0
                    ? string.Format("{0} SM ({1:N0} CUDA)", gpu.BeforeSms, gpu.BeforeCudaCores)
                    : "—";
                string afterStr = gpu.LiveSms > 0
                    ? string.Format("{0} SM ({1:N0} CUDA)", gpu.LiveSms, gpu.LiveCudaCores)
                    : "—";
                if (gpu.HasRtAndTensorHardware && gpu.LiveRtCores > 0)
                    afterStr += string.Format("\n{0} Tensor · {1} RT", gpu.LiveTensorCores, gpu.LiveRtCores);

                string gainStr;
                Brush gainColor;
                if (coresGained)
                {
                    int dSm = gpu.LiveSms - gpu.BeforeSms;
                    int dCuda = gpu.LiveCudaCores - gpu.BeforeCudaCores;
                    double pct = (dSm * 100.0) / gpu.BeforeSms;
                    gainStr = I18n.F("card.cores.unlocked_fmt", dSm, dCuda.ToString("N0"), pct);
                    if (gpu.Loader.TpcsAfter > gpu.Loader.TpcsBefore)
                        gainStr += "\n" + I18n.F("card.cores.topo_fmt", gpu.Loader.TpcsBefore, gpu.Loader.TpcsAfter, gpu.Loader.GpcsBefore, gpu.Loader.GpcsAfter);
                    if (gpu.Name.IndexOf("GTX", StringComparison.OrdinalIgnoreCase) >= 0 && gpu.HasRtAndTensorHardware)
                        gainStr += "\n" + I18n.T("card.cores.rtx_bonus");
                    gainColor = AccentGreen;
                }
                else
                {
                    gainStr = (gpu.Loader != null && gpu.Loader.FullDieSms > 0 && gpu.LiveSms == gpu.Loader.FullDieSms)
                        ? I18n.T("card.cores.full_already")
                        : I18n.T("card.cores.unchanged");
                    gainColor = TextMuted;
                }
                AddTableRow(grid, ref row, I18n.T("card.cores.title"), beforeStr, coresGained ? CellTone.Bottleneck : CellTone.Neutral, afterStr, coresGained ? CellTone.Unlocked : CellTone.Neutral, gainStr, gainColor);
            }

            // Row 4: ReBAR / BAR1 Window
            {
                int barBefore = gpu.Loader != null && gpu.Loader.Bar1BeforeMiB > 0 ? gpu.Loader.Bar1BeforeMiB : (gpu.Live != null ? gpu.Live.Bar1TotalMiB : 0);
                int barAfter = (gpu.Ssdiag != null && gpu.Ssdiag.Bar1MiB > 0)
                    ? gpu.Ssdiag.Bar1MiB
                    : (gpu.Live != null && gpu.Live.Bar1TotalMiB > 0 ? gpu.Live.Bar1TotalMiB : (gpu.Loader != null ? gpu.Loader.Bar1AfterMiB : 0));
                int barMax = gpu.Loader != null && gpu.Loader.Bar1MaxSupportedMiB > 0 ? gpu.Loader.Bar1MaxSupportedMiB : Math.Max(barAfter, gpu.Live != null ? gpu.Live.VramMiB : 0);

                string beforeStr = I18n.FormatMiB(barBefore);
                string afterStr = I18n.FormatMiB(barAfter);
                string gainStr;
                Brush gainColor;
                CellTone bTone = CellTone.Neutral;
                CellTone aTone = CellTone.Neutral;
                if (barBefore > 0 && barAfter > barBefore)
                {
                    double mult = (double)barAfter / barBefore;
                    gainStr = I18n.F("card.rebar.upgraded", I18n.FormatMiB(barBefore), I18n.FormatMiB(barAfter), mult);
                    gainColor = AccentGreen;
                    bTone = CellTone.Bottleneck;
                    aTone = CellTone.Unlocked;
                }
                else if (barAfter > 0 && barMax > 0 && barAfter >= barMax)
                {
                    gainStr = I18n.F("card.rebar.already_max", I18n.FormatMiB(barAfter));
                    gainColor = AccentBlue;
                    aTone = CellTone.NativeMax;
                }
                else if (barAfter >= 4096)
                {
                    gainStr = I18n.F("card.rebar.active_vram", I18n.FormatMiB(barAfter));
                    gainColor = AccentBlue;
                    aTone = CellTone.NativeMax;
                }
                else if (barAfter > 0 && barMax > barAfter)
                {
                    gainStr = I18n.F("card.rebar.limited", I18n.FormatMiB(barAfter), I18n.FormatMiB(barMax));
                    gainColor = AccentAmber;
                    bTone = CellTone.Bottleneck;
                    aTone = CellTone.Bottleneck;
                }
                else
                {
                    gainStr = "—";
                    gainColor = TextMuted;
                }
                if (barMax > 0)
                    gainStr += "\n" + I18n.F("card.rebar.max_cap", I18n.FormatMiB(barMax));

                AddTableRow(grid, ref row, I18n.T("card.rebar.title"), beforeStr, bTone, afterStr, aTone, gainStr, gainColor, tooltip: I18n.T("tip.rebar"));
            }

            // Row 5: Quadro / Workstation features
            {
                bool qUnlocked = !gpu.IsWorkstationNative && gpu.Loader != null && gpu.Loader.QuadroDetected;
                string beforeStr = gpu.IsWorkstationNative ? I18n.T("card.quadro.native") : I18n.T("card.quadro.standard");
                string afterStr = gpu.IsWorkstationNative
                    ? I18n.T("card.quadro.native")
                    : (qUnlocked ? I18n.T("card.quadro.enabled") : I18n.T("card.quadro.standard"));
                Brush col = gpu.IsWorkstationNative ? AccentBlue : (qUnlocked ? AccentGreen : TextMuted);
                string gainStr = gpu.IsWorkstationNative
                    ? I18n.T("card.quadro.native")
                    : (qUnlocked ? I18n.T("card.quadro.enabled") : "—");
                CellTone bTone = qUnlocked ? CellTone.Bottleneck : CellTone.Neutral;
                CellTone aTone = gpu.IsWorkstationNative ? CellTone.NativeMax : (qUnlocked ? CellTone.Unlocked : CellTone.Neutral);
                AddTableRow(grid, ref row, I18n.T("card.quadro.title"), beforeStr, bTone, afterStr, aTone, gainStr, col, isLast: true);
            }

            card.Child = grid;
            return card;
        }

        private UIElement BuildHealthCard(MergedGpuStatus gpu)
        {
            var card = MakeSectionCard(I18n.T("card.health.title"));
            var sp = (StackPanel)card.Child;

            // Canary
            string canText; Brush canCol;
            if (gpu.Ssdiag != null && gpu.Ssdiag.CanaryCleared == true) { canText = I18n.T("health.canary.lost"); canCol = AccentRed; }
            else if ((gpu.Ssdiag != null && gpu.Ssdiag.CanaryIntact == true) || (gpu.Loader != null && gpu.Loader.CanaryIntact)) { canText = I18n.T("health.canary.ok"); canCol = AccentGreen; }
            else { canText = I18n.T("health.canary.none"); canCol = TextMuted; }
            sp.Children.Add(MakeKeyValueRow(I18n.T("health.canary"), canText, canCol));

            // GSP Firmware
            string gspVal = gpu.Live != null ? gpu.Live.GspVersion : "";
            bool gspActive = !string.IsNullOrEmpty(gspVal) && !string.Equals(gspVal, "N/A", StringComparison.OrdinalIgnoreCase);
            bool gspRegOn = gpu.Live != null && gpu.Live.RegEnableGpuFirmware.HasValue && gpu.Live.RegEnableGpuFirmware.Value == 1;
            bool isTuring = WindowsTweaks.IsTuringPciId(gpu.PciDeviceId);
            string gspText = gspActive ? I18n.F("health.gsp.on", gspVal) : I18n.T("health.gsp.off");
            var gspRow = MakeKeyValueRow(I18n.T("health.gsp"), gspText, gspActive ? AccentGreen : TextMuted, isTuring ? I18n.T("tweak.gsp.tip_row") : null);
            sp.Children.Add(gspRow);

            // RTD3
            bool rtd3Off = gpu.Live != null && gpu.Live.RegEnableRuntimePowerManagement.HasValue && gpu.Live.RegEnableRuntimePowerManagement.Value == 0;
            var rtd3Row = MakeKeyValueRow(I18n.T("health.rtd3"),
                rtd3Off ? I18n.T("health.rtd3.off") : I18n.T("health.rtd3.on"),
                rtd3Off ? AccentGreen : AccentAmber,
                I18n.T("tweak.rtd3.tip_row"));
            sp.Children.Add(rtd3Row);

            // Live ssdiag check
            string liveCheck = gpu.Ssdiag != null && !string.IsNullOrEmpty(gpu.Ssdiag.Verdict)
                ? gpu.Ssdiag.Verdict
                : I18n.T("health.live_check.pending");
            Brush liveCol = TextMuted;
            if (gpu.Ssdiag != null && !string.IsNullOrEmpty(gpu.Ssdiag.Verdict))
            {
                if (gpu.Ssdiag.Verdict == "UNLOCKED") liveCol = AccentGreen;
                else if (gpu.Ssdiag.Verdict == "NOT_UNLOCKED") liveCol = AccentRed;
                else liveCol = AccentAmber;
            }
            sp.Children.Add(MakeKeyValueRow(I18n.T("health.live_check"), liveCheck, liveCol));

            // Optional reversible Windows prerequisite actions (RTD3 always available; Turing GSP only if Turing GPU matches)
            var tweakSep = new Border
            {
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 8, 0, 6)
            };
            sp.Children.Add(tweakSep);

            var tweakBtns = new WrapPanel { Orientation = Orientation.Horizontal };

            var btnRtd3 = MakeActionButton(rtd3Off ? I18n.T("tweak.rtd3.btn_restore") : I18n.T("tweak.rtd3.btn_disable"), !rtd3Off);
            btnRtd3.Margin = new Thickness(0, 2, 8, 2);
            AttachTip(btnRtd3, rtd3Off ? I18n.T("tweak.rtd3.tip_restore") : I18n.T("tweak.rtd3.tip_disable"));
            btnRtd3.Click += (s, e) => RunWindowsTweakWithConfirm(
                rtd3Off ? "rtd3-restore" : "rtd3-disable",
                rtd3Off ? I18n.T("tweak.confirm_rtd3_on") : I18n.T("tweak.confirm_rtd3_off"));
            tweakBtns.Children.Add(btnRtd3);

            if (isTuring || WindowsTweaks.HasAnyTuringGpu(_merged))
            {
                bool gspCurrentlySet = gspActive || gspRegOn;
                var btnGsp = MakeActionButton(gspCurrentlySet ? I18n.T("tweak.gsp.btn_restore") : I18n.T("tweak.gsp.btn_enable"), !gspCurrentlySet);
                btnGsp.Margin = new Thickness(0, 2, 0, 2);
                AttachTip(btnGsp, gspCurrentlySet ? I18n.T("tweak.gsp.tip_restore") : I18n.T("tweak.gsp.tip_enable"));
                btnGsp.Click += (s, e) => RunWindowsTweakWithConfirm(
                    gspCurrentlySet ? "turing-gsp-off" : "turing-gsp-on",
                    gspCurrentlySet ? I18n.T("tweak.confirm_gsp_off") : I18n.T("tweak.confirm_gsp_on"));
                tweakBtns.Children.Add(btnGsp);
            }

            sp.Children.Add(tweakBtns);

            return card;
        }

        private void RunWindowsTweakWithConfirm(string action, string confirmText)
        {
            if (!ThemedDialog.ShowConfirm(this, _p, _brandLogoImage, I18n.T("tweak.confirm_title"), confirmText))
                return;

            var res = WindowsTweaks.RunElevatedTweak(action);
            ThemedDialog.ShowInfo(this, _p, _brandLogoImage, I18n.T("tweak.confirm_title"), res.Message, isWarning: !res.Success);

            ReloadHardwareAndLogs();
            BuildUi();
        }

        private UIElement BuildHardwareCard(MergedGpuStatus gpu)
        {
            var card = MakeSectionCard(I18n.T("hw.section"));
            var sp = (StackPanel)card.Child;

            sp.Children.Add(MakeKeyValueRow(I18n.T("hw.arch"), gpu.ArchLabel, TextPrimary));
            string vramTxt = gpu.Live != null ? I18n.FormatMiB(gpu.Live.VramMiB) + (gpu.Live.EccEnabled ? I18n.T("hw.ecc_note") : "") : "—";
            sp.Children.Add(MakeKeyValueRow(I18n.T("hw.vram"), vramTxt, TextPrimary));
            sp.Children.Add(MakeKeyValueRow(I18n.T("hw.driver"), gpu.Live != null && !string.IsNullOrEmpty(gpu.Live.DriverVersion) ? gpu.Live.DriverVersion : "—", TextPrimary));
            sp.Children.Add(MakeKeyValueRow(I18n.T("hw.vbios"), gpu.Live != null && !string.IsNullOrEmpty(gpu.Live.Vbios) ? gpu.Live.Vbios : "—", TextPrimary));
            string pcie = "—";
            if (gpu.Live != null && gpu.Live.PcieGenMax > 0)
            {
                string idleNote = (gpu.Live.PcieGenCurrent < gpu.Live.PcieGenMax && !string.IsNullOrEmpty(gpu.Live.PState))
                    ? I18n.F("hw.pcie_idle", gpu.Live.PState) + " · "
                    : "";
                pcie = string.Format("PCIe Gen {0} ×{1}  ({2}max Gen {3} ×{4})", gpu.Live.PcieGenCurrent, gpu.Live.PcieWidthCurrent, idleNote, gpu.Live.PcieGenMax, gpu.Live.PcieWidthMax);
            }
            sp.Children.Add(MakeKeyValueRow(I18n.T("hw.pcie"), pcie, TextPrimary));
            string pwr = gpu.Live != null && !string.IsNullOrEmpty(gpu.Live.PowerLimitW) ? gpu.Live.PowerLimitW : "—";
            sp.Children.Add(MakeKeyValueRow(I18n.T("hw.power"), pwr, TextPrimary));
            if (gpu.Live != null && gpu.Live.L2CacheBytes > 0)
                sp.Children.Add(MakeKeyValueRow(I18n.T("hw.l2"), I18n.FormatMiB(gpu.Live.L2CacheBytes / (1024 * 1024)), TextPrimary));

            return card;
        }

        private UIElement BuildTechExpander(MergedGpuStatus gpu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("GPU: " + gpu.Name + " | PCI ID: " + gpu.PciDeviceId + " | BDF: " + gpu.Bdf);
            if (_loaderSummary != null)
                sb.AppendLine("loader.log: " + _loaderSummary.FilePath + " (" + _loaderSummary.LoaderVersion + ")");
            if (gpu.Loader != null)
            {
                sb.AppendLine(string.Format("Family: {0} | PLM: {1} -> {2} | SS0: {3} -> {4} | SS1: {5} -> {6}",
                    gpu.Loader.AssetFamily, gpu.Loader.PlmBefore, gpu.Loader.PlmAfter,
                    gpu.Loader.Ss0Before, gpu.Loader.Ss0After, gpu.Loader.Ss1Before, gpu.Loader.Ss1After));
            }
            if (gpu.Ssdiag != null && !string.IsNullOrEmpty(gpu.Ssdiag.Verdict))
            {
                string canStr = gpu.Ssdiag.CanaryIntact == true ? "intact" : (gpu.Ssdiag.CanaryCleared == true ? "cleared" : "n/a");
                sb.AppendLine(string.Format("ssdiag: {0} | Canary={1} | BAR1={2}MiB", gpu.Ssdiag.Verdict, canStr, gpu.Ssdiag.Bar1MiB));
            }

            var exp = new Expander
            {
                Header = I18n.T("hw.tech_expander"),
                Foreground = TextMuted,
                Margin = new Thickness(0, 12, 0, 0),
                IsExpanded = false,
                Content = new Border
                {
                    Background = BgCard,
                    BorderBrush = BorderCard,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 6, 0, 0),
                    Child = new TextBox
                    {
                        Text = sb.ToString().Trim(),
                        IsReadOnly = true,
                        Background = Brushes.Transparent,
                        Foreground = TextMuted,
                        BorderThickness = new Thickness(0),
                        FontFamily = new FontFamily("Consolas"),
                        FontSize = 11.5,
                        TextWrapping = TextWrapping.Wrap
                    }
                }
            };
            return exp;
        }

        // =====================================================================
        // TAB 2 (INDEX 1) : AI / CUDA OPTIMIZATIONS (NVIDIA CONTROL PANEL + OS)
        // =====================================================================
        private UIElement BuildAiOptimizationsView()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(18, 12, 18, 12) };
            var stack = new StackPanel();

            // 1. Hero Preset Banner + 1-click Apply / Restore All
            var heroCard = new Border
            {
                Background = AccentGreenBg,
                BorderBrush = AccentGreen,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 14, 16, 14)
            };
            var heroSp = new StackPanel();
            heroSp.Children.Add(new TextBlock { Text = I18n.T("ai.banner.title"), Foreground = AccentGreen, FontSize = 15, FontWeight = FontWeights.Bold });
            heroSp.Children.Add(new TextBlock { Text = I18n.T("ai.banner.scope"), Foreground = HeadingGold, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 0, 2), TextWrapping = TextWrapping.Wrap });
            heroSp.Children.Add(new TextBlock { Text = I18n.T("ai.banner.desc"), Foreground = TextPrimary, FontSize = 12.5, Margin = new Thickness(0, 4, 0, 12), TextWrapping = TextWrapping.Wrap });

            var heroBtns = new WrapPanel { Orientation = Orientation.Horizontal };
            bool presetActive = NvApiDrs.IsAiPresetActive(_drsSnapshot, _tdrDelaySec, _liveGpus);
            if (presetActive)
            {
                var badge = new Border
                {
                    Background = Brushes.Transparent,
                    BorderBrush = NvGreen,
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(0, 0, 12, 4),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = I18n.T("ai.btn.preset_active"),
                        Foreground = AccentGreen,
                        FontSize = 13.5,
                        FontWeight = FontWeights.SemiBold
                    }
                };
                AttachTip(badge, I18n.T("ai.tip.preset_active"));
                heroBtns.Children.Add(badge);
            }
            else
            {
                var btnPreset = MakeActionButton(I18n.T("ai.btn.apply_preset"), true);
                btnPreset.Padding = new Thickness(16, 8, 16, 8);
                btnPreset.FontSize = 13.5;
                btnPreset.Margin = new Thickness(0, 0, 10, 4);
                AttachTip(btnPreset, I18n.T("ai.tip.apply_preset"));
                btnPreset.Click += (s, e) => RunWindowsTweakWithConfirm("preset-ai-all", I18n.T("ai.confirm.preset"));
                heroBtns.Children.Add(btnPreset);
            }

            var btnRestore = MakeActionButton(I18n.T("ai.btn.restore_all"), false);
            btnRestore.Padding = new Thickness(14, 8, 14, 8);
            btnRestore.FontSize = 13;
            btnRestore.Margin = new Thickness(0, 0, 0, 4);
            AttachTip(btnRestore, I18n.T("ai.tip.restore_all"));
            btnRestore.Click += (s, e) => RunWindowsTweakWithConfirm("preset-restore-all", I18n.T("ai.confirm.restore"));
            heroBtns.Children.Add(btnRestore);

            heroSp.Children.Add(heroBtns);
            heroCard.Child = heroSp;
            stack.Children.Add(heroCard);

            // 2. Section A: NVIDIA Control Panel (NvAPI DRS live)
            var drsCard = MakeSectionCard(I18n.T("ai.sec.drs"));
            drsCard.Margin = new Thickness(0, 12, 0, 0);
            var drsSp = (StackPanel)drsCard.Child;

            if (_drsSnapshot == null || !_drsSnapshot.Available)
            {
                drsSp.Children.Add(new TextBlock { Text = I18n.T("ai.drs.unavail"), Foreground = AccentAmber, FontSize = 12.5 });
            }
            else
            {
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.2, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.3, GridUnitType.Star) });

                int r = 0;
                AddAiTableHeader(g, ref r);

                // Row 1: CUDA - Force P2 State
                {
                    uint? cur = _drsSnapshot.CudaForceP2State;
                    bool isOff = cur.HasValue && cur.Value == NvApiDrs.VAL_P2_OFF;
                    string curTxt = isOff ? I18n.T("ai.p2.off") : I18n.T("ai.p2.on");
                    var opts = new[]
                    {
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_P2_OFF, I18n.T("ai.p2.off")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_P2_ON,  I18n.T("ai.p2.on"))
                    };
                    var ctrl = BuildDrsSettingControl(NvApiDrs.ID_CUDA_FORCE_P2_STATE, opts, isOff ? 0 : 1);
                    AddAiRow(g, ref r, I18n.T("ai.p2.name") + " ⓘ", curTxt, isOff ? AccentGreen : AccentAmber, I18n.T("ai.p2.off"), ctrl, I18n.T("ai.p2.tip"));
                }

                // Row 2: CUDA - Sysmem Fallback Policy
                {
                    uint? cur = _drsSnapshot.CudaSysmemFallback;
                    int selIdx = 0;
                    string curTxt = I18n.T("ai.sysmem.def");
                    Brush col = TextMuted;
                    if (cur.HasValue && cur.Value == NvApiDrs.VAL_SYSMEM_NO_FALLBACK) { selIdx = 1; curTxt = I18n.T("ai.sysmem.no"); col = AccentGreen; }
                    else if (cur.HasValue && cur.Value == NvApiDrs.VAL_SYSMEM_PREFER) { selIdx = 2; curTxt = I18n.T("ai.sysmem.yes"); col = AccentBlue; }
                    var opts = new[]
                    {
                        new KeyValuePair<uint?, string>(null, I18n.T("ai.sysmem.def")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_SYSMEM_NO_FALLBACK, I18n.T("ai.sysmem.no")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_SYSMEM_PREFER, I18n.T("ai.sysmem.yes"))
                    };
                    var ctrl = BuildDrsSettingControl(NvApiDrs.ID_CUDA_SYSMEM_FALLBACK, opts, selIdx);
                    AddAiRow(g, ref r, I18n.T("ai.sysmem.name") + " ⓘ", curTxt, col, I18n.T("ai.sysmem.no"), ctrl, I18n.T("ai.sysmem.tip"));
                }

                // Row 3: Shader Cache Size
                {
                    uint? cur = _drsSnapshot.ShaderCacheSize;
                    int selIdx = 0;
                    string curTxt = I18n.T("ai.cache.def");
                    Brush col = TextMuted;
                    if (cur.HasValue && cur.Value == NvApiDrs.VAL_CACHE_4GB) { selIdx = 1; curTxt = I18n.T("ai.cache.4"); }
                    else if (cur.HasValue && cur.Value == NvApiDrs.VAL_CACHE_10GB) { selIdx = 2; curTxt = I18n.T("ai.cache.10"); col = AccentGreen; }
                    else if (cur.HasValue && cur.Value == NvApiDrs.VAL_CACHE_UNLIMITED) { selIdx = 3; curTxt = I18n.T("ai.cache.unlim"); col = AccentGreen; }
                    var opts = new[]
                    {
                        new KeyValuePair<uint?, string>(null, I18n.T("ai.cache.def")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_CACHE_4GB, I18n.T("ai.cache.4")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_CACHE_10GB, I18n.T("ai.cache.10")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_CACHE_UNLIMITED, I18n.T("ai.cache.unlim"))
                    };
                    var ctrl = BuildDrsSettingControl(NvApiDrs.ID_SHADER_CACHE_SIZE, opts, selIdx);
                    AddAiRow(g, ref r, I18n.T("ai.cache.name") + " ⓘ", curTxt, col, I18n.T("ai.cache.10_short"), ctrl, I18n.T("ai.cache.tip"));
                }

                // Row 4: Threaded Optimization
                {
                    uint? cur = _drsSnapshot.ThreadedOptimization;
                    int selIdx = 0;
                    string curTxt = I18n.T("ai.thread.auto");
                    Brush col = TextMuted;
                    if (cur.HasValue && cur.Value == NvApiDrs.VAL_THREADED_ON) { selIdx = 1; curTxt = I18n.T("ai.thread.on"); col = AccentGreen; }
                    else if (cur.HasValue && cur.Value == NvApiDrs.VAL_THREADED_OFF) { selIdx = 2; curTxt = I18n.T("ai.thread.off"); col = AccentAmber; }
                    var opts = new[]
                    {
                        new KeyValuePair<uint?, string>(null, I18n.T("ai.thread.auto")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_THREADED_ON, I18n.T("ai.thread.on")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_THREADED_OFF, I18n.T("ai.thread.off"))
                    };
                    var ctrl = BuildDrsSettingControl(NvApiDrs.ID_THREADED_OPT, opts, selIdx);
                    AddAiRow(g, ref r, I18n.T("ai.thread.name") + " ⓘ", curTxt, col, I18n.T("ai.thread.on"), ctrl, I18n.T("ai.thread.tip"));
                }

                // Row 5 (Separate per user decision): Power Management Mode
                {
                    uint? cur = _drsSnapshot.PowerManagementMode;
                    int selIdx = 0;
                    string curTxt = I18n.T("ai.power.adapt");
                    Brush col = TextMuted;
                    if (cur.HasValue && cur.Value == NvApiDrs.VAL_POWER_MAX_PERF) { selIdx = 1; curTxt = I18n.T("ai.power.max"); col = AccentBlue; }
                    else if (cur.HasValue && cur.Value == NvApiDrs.VAL_POWER_OPTIMAL) { selIdx = 2; curTxt = I18n.T("ai.power.opt"); }
                    var opts = new[]
                    {
                        new KeyValuePair<uint?, string>(null, I18n.T("ai.power.adapt")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_POWER_MAX_PERF, I18n.T("ai.power.max")),
                        new KeyValuePair<uint?, string>(NvApiDrs.VAL_POWER_OPTIMAL, I18n.T("ai.power.opt"))
                    };
                    var ctrl = BuildDrsSettingControl(NvApiDrs.ID_POWER_MGMT_MODE, opts, selIdx);
                    AddAiRow(g, ref r, I18n.T("ai.power.name") + " ⓘ", curTxt, col, I18n.T("ai.power.sep_note"), ctrl, I18n.T("ai.power.tip"), isLast: true);
                }

                drsSp.Children.Add(g);
            }
            stack.Children.Add(drsCard);

            // 3. Section B: Windows System & TCC Mode
            var sysCard = MakeSectionCard(I18n.T("ai.sec.sys"));
            sysCard.Margin = new Thickness(0, 12, 0, 0);
            var sysSp = (StackPanel)sysCard.Child;

            var sg = new Grid();
            sg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.2, GridUnitType.Star) });
            sg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            sg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
            sg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.3, GridUnitType.Star) });

            int sr = 0;
            AddAiTableHeader(sg, ref sr);

            // TDR Delay row
            {
                bool isRaised = _tdrDelaySec.HasValue && _tdrDelaySec.Value >= 10;
                string curTxt = _tdrDelaySec.HasValue ? I18n.F("ai.tdr.custom", _tdrDelaySec.Value) : I18n.T("ai.tdr.def");
                var btnTdr = MakeActionButton(isRaised ? I18n.T("ai.tdr.btn_res") : I18n.T("ai.tdr.btn_set"), !isRaised);
                btnTdr.HorizontalAlignment = HorizontalAlignment.Left;
                AttachTip(btnTdr, I18n.T("ai.tdr.tip"));
                btnTdr.Click += (s, e) => RunWindowsTweakWithConfirm(
                    isRaised ? "tdr-restore" : "tdr-60",
                    isRaised ? I18n.T("ai.tdr.btn_res") + " ?" : I18n.T("ai.tdr.btn_set") + " ?");
                AddAiRow(sg, ref sr, I18n.T("ai.tdr.name") + " ⓘ", curTxt, isRaised ? AccentGreen : AccentAmber, "60 s", btnTdr, I18n.T("ai.tdr.tip"));
            }

            // RTD3 row
            {
                bool rtd3Off = _liveGpus.Count > 0 && _liveGpus.All(g => g.RegEnableRuntimePowerManagement.HasValue && g.RegEnableRuntimePowerManagement.Value == 0);
                var btnRtd3 = MakeActionButton(rtd3Off ? I18n.T("tweak.rtd3.btn_restore") : I18n.T("tweak.rtd3.btn_disable"), !rtd3Off);
                btnRtd3.HorizontalAlignment = HorizontalAlignment.Left;
                AttachTip(btnRtd3, rtd3Off ? I18n.T("tweak.rtd3.tip_restore") : I18n.T("tweak.rtd3.tip_disable"));
                btnRtd3.Click += (s, e) => RunWindowsTweakWithConfirm(
                    rtd3Off ? "rtd3-restore" : "rtd3-disable",
                    rtd3Off ? I18n.T("tweak.confirm_rtd3_on") : I18n.T("tweak.confirm_rtd3_off"));
                AddAiRow(sg, ref sr, I18n.T("health.rtd3") + " ⓘ",
                    rtd3Off ? I18n.T("health.rtd3.off") : I18n.T("health.rtd3.on"),
                    rtd3Off ? AccentGreen : AccentAmber,
                    I18n.T("tweak.rtd3.btn_disable"), btnRtd3, I18n.T("tweak.rtd3.tip_row"));
            }

            // Optional Turing GSP row (ONLY if Turing GPU present)
            if (WindowsTweaks.HasAnyTuringGpu(_merged))
            {
                bool gspOn = _liveGpus.Any(x => (x.RegEnableGpuFirmware.HasValue && x.RegEnableGpuFirmware.Value == 1) ||
                                                (!string.IsNullOrEmpty(x.GspVersion) && !string.Equals(x.GspVersion, "N/A", StringComparison.OrdinalIgnoreCase)));
                var btnGsp = MakeActionButton(gspOn ? I18n.T("tweak.gsp.btn_restore") : I18n.T("tweak.gsp.btn_enable"), !gspOn);
                btnGsp.HorizontalAlignment = HorizontalAlignment.Left;
                AttachTip(btnGsp, gspOn ? I18n.T("tweak.gsp.tip_restore") : I18n.T("tweak.gsp.tip_enable"));
                btnGsp.Click += (s, e) => RunWindowsTweakWithConfirm(
                    gspOn ? "turing-gsp-off" : "turing-gsp-on",
                    gspOn ? I18n.T("tweak.confirm_gsp_off") : I18n.T("tweak.confirm_gsp_on"));
                AddAiRow(sg, ref sr, I18n.T("health.gsp") + " (Turing) ⓘ",
                    gspOn ? "GSP ON" : I18n.T("health.gsp.off"),
                    gspOn ? AccentGreen : TextMuted,
                    I18n.T("ai.gsp.opt_label"), btnGsp, I18n.T("tweak.gsp.tip_row"));
            }

            // Per-GPU TCC vs WDDM rows
            for (int i = 0; i < _liveGpus.Count; i++)
            {
                var lg = _liveGpus[i];
                bool isLast = (i == _liveGpus.Count - 1);
                bool eligible = WindowsTweaks.IsTccEligibleGpu(lg);
                bool isTcc = string.Equals(lg.DriverModelCurrent, "TCC", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(lg.DriverModelPending, "TCC", StringComparison.OrdinalIgnoreCase);

                string dmCur = string.IsNullOrEmpty(lg.DriverModelCurrent) ? "WDDM" : lg.DriverModelCurrent;
                if (!string.IsNullOrEmpty(lg.DriverModelPending) && !string.Equals(lg.DriverModelPending, lg.DriverModelCurrent, StringComparison.OrdinalIgnoreCase))
                    dmCur = I18n.F("ai.tcc.pending", lg.DriverModelCurrent, lg.DriverModelPending);

                UIElement actionCtrl;
                Brush col;
                if (!eligible)
                {
                    actionCtrl = new TextBlock { Text = I18n.T("ai.tcc.unsupported"), Foreground = TextMuted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
                    col = TextMuted;
                }
                else if (lg.DisplayActive && !isTcc)
                {
                    actionCtrl = new TextBlock { Text = I18n.T("ai.tcc.display_locked"), Foreground = TextMuted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
                    col = AccentBlue;
                }
                else
                {
                    int gpuIdx = lg.Index;
                    string gpuName = lg.Name;
                    var btnTcc = MakeActionButton(isTcc ? I18n.T("ai.tcc.btn_off") : I18n.T("ai.tcc.btn_on"), !isTcc);
                    btnTcc.HorizontalAlignment = HorizontalAlignment.Left;
                    AttachTip(btnTcc, I18n.T("ai.tcc.tip"));
                    btnTcc.Click += (s, e) => RunWindowsTweakWithConfirm(
                        (isTcc ? "tcc-disable:" : "tcc-enable:") + gpuIdx,
                        I18n.F(isTcc ? "ai.tcc.confirm_off" : "ai.tcc.confirm_on", gpuIdx, gpuName));
                    actionCtrl = btnTcc;
                    col = isTcc ? AccentGreen : AccentAmber;
                }

                string rowName = string.Format("TCC / WDDM — GPU {0} ({1}) ⓘ", lg.Index, lg.Name);
                string targetStr = (eligible && !lg.DisplayActive) ? "TCC (Compute)" : "WDDM";
                AddAiRow(sg, ref sr, rowName, dmCur, col, targetStr, actionCtrl, I18n.T("ai.tcc.tip"), isLast: isLast);
            }

            sysSp.Children.Add(sg);
            stack.Children.Add(sysCard);
            stack.Children.Add(MakeDisclaimerLine());

            scroll.Content = stack;
            return scroll;
        }

        private TextBlock MakeDisclaimerLine()
        {
            return new TextBlock
            {
                Text = I18n.T("ui.disclaimer"),
                Foreground = HeadingGold,
                FontSize = 11.2,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(4, 10, 4, 2)
            };
        }

        private UIElement BuildDrsSettingControl(uint settingId, KeyValuePair<uint?, string>[] options, int selectedIndex)
        {
            var dock = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
            var btn = MakeActionButton(I18n.T("ai.btn.active"), false);
            btn.Padding = new Thickness(10, 4, 10, 4);
            btn.Margin = new Thickness(6, 0, 0, 0);
            btn.IsEnabled = false;
            DockPanel.SetDock(btn, Dock.Right);

            var cb = MakeComboBox(0);
            cb.Height = 28;
            foreach (var o in options) cb.Items.Add(o.Value);
            int activeIdx = Math.Max(0, Math.Min(selectedIndex, options.Length - 1));
            cb.SelectedIndex = activeIdx;
            cb.SelectionChanged += (s, e) =>
            {
                bool changed = cb.SelectedIndex != activeIdx;
                btn.IsEnabled = changed;
                btn.Content = changed ? I18n.T("ai.btn.apply") : I18n.T("ai.btn.active");
                btn.Background = changed ? AccentGreenBg : BgSubCard;
                btn.BorderBrush = changed ? NvGreen : BorderCard;
                btn.Foreground = changed ? AccentGreen : TextPrimary;
            };

            btn.Click += (s, e) =>
            {
                if (cb.SelectedIndex < 0 || cb.SelectedIndex >= options.Length) return;
                uint? val = options[cb.SelectedIndex].Key;
                var res = NvApiDrs.SetGlobalSettings(new Dictionary<uint, uint?> { { settingId, val } });
                if (!res.Success)
                {
                    // Retry elevated via UAC if NVIDIA driver profile requires Admin rights
                    string act = val.HasValue
                        ? string.Format("drs-set:{0:X8}:{1:X8}", settingId, val.Value)
                        : string.Format("drs-restore:{0:X8}", settingId);
                    res = WindowsTweaks.RunElevatedTweak(act);
                }
                if (!res.Success)
                    ThemedDialog.ShowInfo(this, _p, _brandLogoImage, I18n.T("tweak.confirm_title"), res.Message, isWarning: true);
                ReloadHardwareAndLogs();
                BuildUi();
            };

            dock.Children.Add(btn);
            dock.Children.Add(cb);
            return dock;
        }

        private void AddAiTableHeader(Grid grid, ref int row)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var headBg = new Border
            {
                Background = BgTableHead,
                BorderBrush = BorderStrong,
                BorderThickness = new Thickness(0, 0, 0, 1.5),
                CornerRadius = new CornerRadius(6, 6, 0, 0),
                Margin = new Thickness(0, 0, 0, 4)
            };
            Grid.SetRow(headBg, row); Grid.SetColumnSpan(headBg, 4);
            grid.Children.Add(headBg);

            string[] cols = { I18n.T("ai.col.setting"), I18n.T("ai.col.current"), I18n.T("ai.col.target"), I18n.T("ai.col.control") };
            for (int c = 0; c < 4; c++)
            {
                var tb = new TextBlock
                {
                    Text = cols[c].ToUpperInvariant(),
                    FontFamily = _p.FontDisplay,
                    Foreground = c == 2 ? AccentGreen : HeadingGold,
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(10, 9, 10, 10)
                };
                Grid.SetRow(tb, row); Grid.SetColumn(tb, c);
                grid.Children.Add(tb);
            }
            row++;
        }

        private void AddAiRow(Grid grid, ref int row, string label, string current, Brush curColor, string target, UIElement control, string tooltip, bool isLast = false)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var sep = new Border
            {
                Background = (row % 2 == 0) ? BgCardAlt : Brushes.Transparent,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(4, 8, 4, isLast ? 2 : 8)
            };
            Grid.SetRow(sep, row); Grid.SetColumnSpan(sep, 4);
            grid.Children.Add(sep);

            string cleanLabel = (label ?? "").Replace(" ⓘ", "").Trim();
            var tLbl = MakeLabelWithInfo(cleanLabel, tooltip, FontWeights.SemiBold, 12.5, TextPrimary);
            tLbl.Margin = new Thickness(8, 8, 8, 8);
            var tCur = new TextBlock { Text = current, Foreground = curColor, FontWeight = FontWeights.Medium, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 8, 8, 8) };
            var tTgt = new TextBlock { Text = target, Foreground = TextMuted, FontSize = 12, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 8, 8, 8) };
            var cWrap = new Border { Margin = new Thickness(4, 6, 4, 6), VerticalAlignment = VerticalAlignment.Center, Child = control };

            if (!string.IsNullOrEmpty(tooltip))
                AttachTip(tCur, tooltip);

            Grid.SetRow(tLbl, row);  Grid.SetColumn(tLbl, 0);
            Grid.SetRow(tCur, row);  Grid.SetColumn(tCur, 1);
            Grid.SetRow(tTgt, row);  Grid.SetColumn(tTgt, 2);
            Grid.SetRow(cWrap, row); Grid.SetColumn(cWrap, 3);
            grid.Children.Add(tLbl); grid.Children.Add(tCur); grid.Children.Add(tTgt); grid.Children.Add(cWrap);
            row++;
        }

        // =====================================================================
        // TAB 3 (INDEX 2) : TURNKEY GITHUB UPDATER & USB STICK INSTALLER
        // =====================================================================
        private UIElement BuildUpdaterView()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(18, 12, 18, 12) };
            var stack = new StackPanel();

            // Intro + Prominent Isolated USB Drive Selection right inside the top "Mise à jour clé USB" card
            var allDrives = Updater.DetectAllUsbAndFat32Drives();
            _eligibleDrives = allDrives.Where(d => d.IsEligibleFat32).ToList();
            var nonFat32Usb = allDrives.Where(d => !d.IsEligibleFat32 && d.IsRemovable).ToList();

            var introBanner = MakeInfoBanner(
                I18n.T("tab.updater"),
                I18n.T("upd.intro"),
                AccentBlueBg, AccentBlue);
            var introSp = (StackPanel)introBanner.Child;

            introSp.Children.Add(new Border
            {
                BorderBrush = AccentBlueBd,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 12, 0, 10)
            });

            var usbHdr = MakeLabelWithInfo(I18n.T("upd.target_drive"), I18n.T("tip.upd_drive"), FontWeights.Bold, 14, HeadingGold);
            ((TextBlock)usbHdr.Children[0]).FontFamily = _p.FontDisplay;
            usbHdr.Margin = new Thickness(0, 0, 0, 7);
            introSp.Children.Add(usbHdr);

            var driveRow = new DockPanel();
            var btnRefDrv = MakeActionButton(I18n.T("upd.btn_refresh_drives"), false);
            btnRefDrv.Height = 34;
            btnRefDrv.Padding = new Thickness(14, 0, 14, 0);
            btnRefDrv.Margin = new Thickness(10, 0, 0, 0);
            btnRefDrv.IsEnabled = !_isInstalling;
            btnRefDrv.Click += (s, e) => { if (!_isInstalling) BuildUi(); };
            DockPanel.SetDock(btnRefDrv, Dock.Right);
            driveRow.Children.Add(btnRefDrv);

            _isPopulatingUpdater = true;
            try
            {
                _cbDrive = MakeComboBox(0);
                _cbDrive.Height = 34;
                _cbDrive.FontSize = 13.5;
                _cbDrive.FontWeight = FontWeights.SemiBold;
                string appRoot = Path.GetPathRoot(_appDir) ?? "";
                if (_eligibleDrives.Count == 0)
                {
                    _cbDrive.Items.Add(I18n.T("upd.no_drive"));
                    _cbDrive.SelectedIndex = 0;
                    _cbDrive.IsEnabled = false;
                }
                else
                {
                    int selDrv = 0;
                    for (int i = 0; i < _eligibleDrives.Count; i++)
                    {
                        _cbDrive.Items.Add(_eligibleDrives[i].DisplayLabel(I18n.Current));
                        if (!string.IsNullOrEmpty(_updSelectedDriveRoot))
                        {
                            if (string.Equals(_eligibleDrives[i].RootPath, _updSelectedDriveRoot, StringComparison.OrdinalIgnoreCase)) selDrv = i;
                        }
                        else if (string.Equals(_eligibleDrives[i].RootPath, appRoot, StringComparison.OrdinalIgnoreCase))
                        {
                            selDrv = i;
                        }
                    }
                    _cbDrive.SelectedIndex = selDrv;
                    _updSelectedDriveRoot = _eligibleDrives[selDrv].RootPath;
                    _cbDrive.SelectionChanged += (s, e) =>
                    {
                        if (_isPopulatingUpdater) return;
                        if (_cbDrive.SelectedIndex >= 0 && _cbDrive.SelectedIndex < _eligibleDrives.Count)
                            _updSelectedDriveRoot = _eligibleDrives[_cbDrive.SelectedIndex].RootPath;
                    };
                }
                driveRow.Children.Add(_cbDrive);
                introSp.Children.Add(driveRow);

                if (nonFat32Usb.Count > 0)
                {
                    string badList = string.Join(", ", nonFat32Usb.Select(d => d.RootPath + " (" + d.FileSystem + ")"));
                    var warn = new Border
                    {
                        Background = AccentAmberBg,
                        BorderBrush = AccentAmberBd,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(6),
                        Padding = new Thickness(10, 7, 10, 7),
                        Margin = new Thickness(0, 8, 0, 0),
                        Child = new TextBlock { Text = I18n.F("upd.non_fat32_warn", badList), Foreground = AccentAmber, FontSize = 12, TextWrapping = TextWrapping.Wrap }
                    };
                    introSp.Children.Add(warn);
                }

                stack.Children.Add(introBanner);

                // Release fetch bar
                var topCard = MakeSectionCard(I18n.T("upd.current_stick") + " " + (_loaderSummary != null && !string.IsNullOrEmpty(_loaderSummary.LoaderVersion) ? _loaderSummary.LoaderVersion : "—"));
                topCard.Margin = new Thickness(0, 12, 0, 0);
                var topSp = (StackPanel)topCard.Child;

                var fetchRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 8) };
                _btnCheckGitHub = MakeActionButton(I18n.T("upd.btn_check"), true);
                _btnCheckGitHub.IsEnabled = !_isInstalling;
                _btnCheckGitHub.Click += async (s, e) => await LoadGitHubReleasesAsync();
                fetchRow.Children.Add(_btnCheckGitHub);

                _updStatusText = new TextBlock
                {
                    Text = _releases.Count > 0 ? BuildVersionDeltaText() : I18n.T("upd.status_ready"),
                    Foreground = TextMuted,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(12, 0, 0, 0),
                    FontSize = 12.5
                };
                fetchRow.Children.Add(_updStatusText);
                topSp.Children.Add(fetchRow);

                // Form grid (Release + Options)
                var form = new Grid { Margin = new Thickness(0, 6, 0, 6) };
                form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(285) });
                form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                int r = 0;
                _cbRelease = MakeComboBox(0);
                int selRel = 0;
                for (int i = 0; i < _releases.Count; i++)
                {
                    _cbRelease.Items.Add(_releases[i].DisplayLabel(I18n.Current));
                    if (!string.IsNullOrEmpty(_updSelectedReleaseTag) && string.Equals(_releases[i].TagName, _updSelectedReleaseTag, StringComparison.OrdinalIgnoreCase))
                        selRel = i;
                }
                if (_releases.Count > 0)
                {
                    _cbRelease.SelectedIndex = selRel;
                    _updSelectedReleaseTag = _releases[selRel].TagName;
                }
                _cbRelease.SelectionChanged += (s, e) =>
                {
                    if (_isPopulatingUpdater) return;
                    if (_cbRelease.SelectedIndex >= 0 && _cbRelease.SelectedIndex < _releases.Count)
                        _updSelectedReleaseTag = _releases[_cbRelease.SelectedIndex].TagName;
                    _updSelectedBootEfiName = null;
                    PopulateBootEfiCombo();
                };
                AddFormRow(form, ref r, I18n.T("upd.target_release"), _cbRelease, I18n.T("tip.upd_release"));

                _cbBootEfi = MakeComboBox(0);
                PopulateBootEfiCombo();
                _cbBootEfi.SelectionChanged += (s, e) =>
                {
                    if (_isPopulatingUpdater) return;
                    var item = _cbBootEfi.SelectedItem as ChoiceItem;
                    _updSelectedBootEfiName = (_cbBootEfi.SelectedIndex > 0 && item != null) ? item.Key : null;
                };
                AddFormRow(form, ref r, I18n.T("upd.boot_efi"), _cbBootEfi, I18n.T("tip.upd_bootefi"));

                _cbFamily = MakeComboBox(0);
                _cbFamily.Items.Add(new ChoiceItem("localhost", I18n.T("upd.fam_auto")));
                _cbFamily.Items.Add(new ChoiceItem("all", I18n.T("upd.fam_all")));
                _cbFamily.Items.Add(new ChoiceItem("40", "RTX 40 (Ada AD10x)"));
                _cbFamily.Items.Add(new ChoiceItem("30", "RTX 30 / A-series (Ampere GA10x)"));
                _cbFamily.Items.Add(new ChoiceItem("30,40", "RTX 30 + RTX 40"));
                _cbFamily.Items.Add(new ChoiceItem("20", "RTX 20 (Turing TU10x)"));
                _cbFamily.Items.Add(new ChoiceItem("16", "GTX 16 / CMP 30HX (TU11x)"));
                SelectComboByKey(_cbFamily, _updFamilyKey);
                _cbFamily.SelectionChanged += (s, e) =>
                {
                    var item = _cbFamily.SelectedItem as ChoiceItem;
                    if (_isPopulatingUpdater || item == null) return;
                    _updFamilyKey = item.Key;
                };
                AddFormRow(form, ref r, I18n.T("upd.family"), _cbFamily, I18n.T("tip.upd_family"));

                _cbAutoRun = MakeComboBox(0);
                _cbAutoRun.Items.Add(new ChoiceItem("5", I18n.T("upd.ar_5")));
                _cbAutoRun.Items.Add(new ChoiceItem("0", I18n.T("upd.ar_0")));
                _cbAutoRun.Items.Add(new ChoiceItem("10", I18n.T("upd.ar_10")));
                _cbAutoRun.Items.Add(new ChoiceItem("off", I18n.T("upd.ar_off")));
                SelectComboByKey(_cbAutoRun, _updAutoRunKey);
                _cbAutoRun.SelectionChanged += (s, e) =>
                {
                    var item = _cbAutoRun.SelectedItem as ChoiceItem;
                    if (_isPopulatingUpdater || item == null) return;
                    _updAutoRunKey = item.Key;
                };
                AddFormRow(form, ref r, I18n.T("upd.autorun"), _cbAutoRun, I18n.T("tip.upd_autorun"));

                _cbConsole = MakeComboBox(0);
                _cbConsole.Items.Add(new ChoiceItem("quiet", I18n.T("upd.con_quiet")));
                _cbConsole.Items.Add(new ChoiceItem("ultrafast", I18n.T("upd.con_ultra")));
                _cbConsole.Items.Add(new ChoiceItem("normal", I18n.T("upd.con_norm")));
                SelectComboByKey(_cbConsole, _updConsoleKey);
                _cbConsole.SelectionChanged += (s, e) =>
                {
                    var item = _cbConsole.SelectedItem as ChoiceItem;
                    if (_isPopulatingUpdater || item == null) return;
                    _updConsoleKey = item.Key;
                };
                AddFormRow(form, ref r, I18n.T("upd.console"), _cbConsole, I18n.T("tip.upd_console"));

                _cbChain = MakeComboBox(0);
                _cbChain.Items.Add(new ChoiceItem("windows", I18n.T("upd.chain_win")));
                _cbChain.Items.Add(new ChoiceItem("off", I18n.T("upd.chain_auto")));
                SelectComboByKey(_cbChain, _updChainKey);
                _cbChain.SelectionChanged += (s, e) =>
                {
                    var item = _cbChain.SelectedItem as ChoiceItem;
                    if (_isPopulatingUpdater || item == null) return;
                    _updChainKey = item.Key;
                };
                AddFormRow(form, ref r, I18n.T("upd.chain"), _cbChain, I18n.T("tip.upd_chain"));

                topSp.Children.Add(form);

                // Checkboxes with large colored Gold ⓘ info badges
                _chkSsdiag = MakeCheckWithInfo(I18n.T("upd.opt_ssdiag"), _updDownloadSsdiag, I18n.T("tip.upd_ssdiag"));
                _chkGpc    = MakeCheckWithInfo(I18n.T("upd.opt_gpc"), _updGpc, I18n.T("tip.upd_gpc"));
                _chkTpc    = MakeCheckWithInfo(I18n.T("upd.opt_tpc"), _updTpc, I18n.T("tip.upd_tpc"));
                _chkRebar  = MakeCheckWithInfo(I18n.T("upd.opt_rebar"), _updRebar, I18n.T("tip.upd_rebar"));
                _chkSsdiag.Checked += (s, e) => { if (!_isPopulatingUpdater) _updDownloadSsdiag = true; };
                _chkSsdiag.Unchecked += (s, e) => { if (!_isPopulatingUpdater) _updDownloadSsdiag = false; };
                _chkGpc.Checked += (s, e) => { if (!_isPopulatingUpdater) { _updGpc = true; _updTpc = true; _chkTpc.IsChecked = true; } };
                _chkGpc.Unchecked += (s, e) => { if (!_isPopulatingUpdater) _updGpc = false; };
                _chkTpc.Checked += (s, e) => { if (!_isPopulatingUpdater) _updTpc = true; };
                _chkTpc.Unchecked += (s, e) => { if (!_isPopulatingUpdater) _updTpc = false; };
                _chkRebar.Checked += (s, e) => { if (!_isPopulatingUpdater) _updRebar = true; };
                _chkRebar.Unchecked += (s, e) => { if (!_isPopulatingUpdater) _updRebar = false; };
                topSp.Children.Add(_chkSsdiag);
                UpdateSsdiagCheckboxLabel();
                topSp.Children.Add(_chkGpc);
                topSp.Children.Add(_chkTpc);
                topSp.Children.Add(_chkRebar);

                // Install button + progress bar
                _btnInstall = MakeActionButton(I18n.T("upd.btn_install"), true);
                _btnInstall.Margin = new Thickness(0, 14, 0, 8);
                _btnInstall.Padding = new Thickness(20, 10, 20, 10);
                _btnInstall.FontSize = 14;
                _btnInstall.IsEnabled = !_isInstalling && _releases.Count > 0 && _eligibleDrives.Count > 0;
                _btnInstall.Click += async (s, e) => await ExecuteInstallAsync();
                topSp.Children.Add(_btnInstall);

                _updProgress = new ProgressBar { Height = 10, Minimum = 0, Maximum = 100, Value = _updLastResult != null ? 100 : 0, Background = BgSubCard, Foreground = AccentGreen };
                topSp.Children.Add(_updProgress);

                stack.Children.Add(topCard);

                // Result banner (restored from _updLastResult if available)
                _updResultTitle = new TextBlock { FontSize = 14, FontWeight = FontWeights.Bold };
                _updResultBody = new TextBlock { FontSize = 12.5, Foreground = TextPrimary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
                var resSp = new StackPanel();
                resSp.Children.Add(_updResultTitle);
                resSp.Children.Add(_updResultBody);
                _updResultBanner = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(14),
                    Margin = new Thickness(0, 12, 0, 0),
                    Visibility = Visibility.Collapsed,
                    Child = resSp
                };
                if (_updLastResult != null)
                    RenderInstallResult(_updLastResult);
                stack.Children.Add(_updResultBanner);
                stack.Children.Add(MakeDisclaimerLine());
            }
            finally
            {
                _isPopulatingUpdater = false;
            }

            scroll.Content = stack;
            if (_updLastResult != null)
                scroll.Loaded += (s, e) => scroll.ScrollToBottom();
            return scroll;
        }

        private sealed class ChoiceItem
        {
            public readonly string Key;
            public readonly string Label;

            public ChoiceItem(string key, string label)
            {
                Key = key;
                Label = label;
            }

            public override string ToString()
            {
                return Label;
            }
        }

        private static void SelectComboByKey(ComboBox cb, string key)
        {
            if (cb == null || cb.Items.Count == 0) return;
            for (int i = 0; i < cb.Items.Count; i++)
            {
                var item = cb.Items[i] as ChoiceItem;
                if (item != null && string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
            cb.SelectedIndex = 0;
        }

        private void RenderInstallResult(InstallResult result)
        {
            if (_updResultBanner == null || result == null) return;
            _updResultBanner.Visibility = Visibility.Visible;
            if (result.Success)
            {
                bool warn = result.DefenderWarningOnSsdiag;
                _updResultBanner.Background = warn ? AccentAmberBg : AccentGreenBg;
                _updResultBanner.BorderBrush = warn ? AccentAmber : AccentGreen;
                _updResultTitle.Foreground = warn ? AccentAmber : AccentGreen;
                _updResultTitle.Text = "✓  " + result.Headline;
                _updResultBody.Text = result.Details;
                if (_updStatusText != null)
                {
                    _updStatusText.Text = I18n.T("upd.success");
                    _updStatusText.Foreground = warn ? AccentAmber : AccentGreen;
                }
            }
            else
            {
                _updResultBanner.Background = AccentRedBg;
                _updResultBanner.BorderBrush = AccentRed;
                _updResultTitle.Foreground = AccentRed;
                _updResultTitle.Text = "✕  " + result.Headline;
                _updResultBody.Text = result.Details;
                if (_updStatusText != null)
                {
                    _updStatusText.Text = I18n.T("upd.failed");
                    _updStatusText.Foreground = AccentRed;
                }
            }
        }

        private void PopulateBootEfiCombo()
        {
            if (_cbBootEfi == null) return;
            bool prevGuard = _isPopulatingUpdater;
            _isPopulatingUpdater = true;
            try
            {
                _cbBootEfi.Items.Clear();
                ReleaseInfo rel = null;
                if (_cbRelease != null && _cbRelease.SelectedIndex >= 0 && _cbRelease.SelectedIndex < _releases.Count)
                    rel = _releases[_cbRelease.SelectedIndex];

                string defLabel = rel != null
                    ? I18n.F("upd.boot_efi_default_ver", rel.TagName)
                    : I18n.T("upd.boot_efi_default");
                _cbBootEfi.Items.Add(new ChoiceItem("", defLabel));

                int selIdx = 0;
                if (rel != null)
                {
                    for (int i = 0; i < rel.BootEfiAssets.Count; i++)
                    {
                        var b = rel.BootEfiAssets[i];
                        string hLabel = b.UpdatedAtUtc.Year > 2000
                            ? string.Format("[Hotfix · {0:yyyy-MM-dd}] {1}", b.UpdatedAtUtc, b.Name)
                            : ("[Hotfix] " + b.Name);
                        _cbBootEfi.Items.Add(new ChoiceItem(b.Name, hLabel));
                        if (!string.IsNullOrEmpty(_updSelectedBootEfiName) && string.Equals(b.Name, _updSelectedBootEfiName, StringComparison.OrdinalIgnoreCase))
                            selIdx = i + 1;
                    }
                }
                _cbBootEfi.SelectedIndex = selIdx;
                UpdateSsdiagCheckboxLabel();
            }
            finally
            {
                _isPopulatingUpdater = prevGuard;
            }
        }

        private void UpdateSsdiagCheckboxLabel()
        {
            if (_chkSsdiag == null) return;
            var sp = _chkSsdiag.Content as StackPanel;
            if (sp == null || sp.Children.Count == 0) return;
            var tb = sp.Children[0] as TextBlock;
            if (tb == null) return;

            string text = I18n.T("upd.opt_ssdiag");
            if (_cbRelease != null && _cbRelease.SelectedIndex >= 0 && _cbRelease.SelectedIndex < _releases.Count)
            {
                var rel = _releases[_cbRelease.SelectedIndex];
                if (rel.SsdiagAssets.Count > 0)
                    text += "  [" + rel.SsdiagAssets[0].Name + "]";
            }
            tb.Text = text;
        }

        private string BuildVersionDeltaText()
        {
            if (_releases.Count == 0) return I18n.T("upd.status_ready");
            string latest = _releases[0].TagName;
            string cur = _loaderSummary != null ? _loaderSummary.LoaderVersion : "";
            if (!string.IsNullOrEmpty(cur) && string.Equals(cur, latest, StringComparison.OrdinalIgnoreCase))
                return I18n.F("upd.up_to_date", cur);
            if (!string.IsNullOrEmpty(cur))
                return I18n.F("upd.update_avail", cur, latest);
            return latest;
        }

        private async Task LoadGitHubReleasesAsync()
        {
            _btnCheckGitHub.IsEnabled = false;
            _updStatusText.Text = "GitHub...";
            try
            {
                _releases = await Task.Run(() => Updater.FetchReleases());
                bool prevGuard = _isPopulatingUpdater;
                _isPopulatingUpdater = true;
                try
                {
                    _cbRelease.Items.Clear();
                    foreach (var rel in _releases) _cbRelease.Items.Add(rel.DisplayLabel(I18n.Current));
                    if (_releases.Count > 0)
                    {
                        _cbRelease.SelectedIndex = 0;
                        _updSelectedReleaseTag = _releases[0].TagName;
                        _updSelectedBootEfiName = null;
                    }
                    PopulateBootEfiCombo();
                }
                finally
                {
                    _isPopulatingUpdater = prevGuard;
                }
                _updStatusText.Text = BuildVersionDeltaText();
                _updStatusText.Foreground = AccentGreen;
                _btnInstall.IsEnabled = !_isInstalling && _releases.Count > 0 && _eligibleDrives.Count > 0;
            }
            catch (Exception ex)
            {
                _updStatusText.Text = ex.Message;
                _updStatusText.Foreground = AccentRed;
            }
            finally
            {
                _btnCheckGitHub.IsEnabled = true;
            }
        }

        private async Task ExecuteInstallAsync()
        {
            if (_isInstalling || _cbRelease.SelectedIndex < 0 || _cbDrive.SelectedIndex < 0 || _cbDrive.SelectedIndex >= _eligibleDrives.Count) return;
            var rel = _releases[_cbRelease.SelectedIndex];
            string drive = _eligibleDrives[_cbDrive.SelectedIndex].RootPath;

            if (!ThemedDialog.ShowConfirm(this, _p, _brandLogoImage, I18n.T("upd.confirm_title"), I18n.F("upd.confirm_msg", rel.TagName, drive)))
                return;

            ReleaseAssetInfo overrideBoot = null;
            if (_cbBootEfi.SelectedIndex > 0 && _cbBootEfi.SelectedIndex - 1 < rel.BootEfiAssets.Count)
                overrideBoot = rel.BootEfiAssets[_cbBootEfi.SelectedIndex - 1];

            var opts = new InstallOptions
            {
                Release = rel,
                SelectedBootEfi = overrideBoot,
                SelectedSsdiag = rel.SsdiagAssets.Count > 0 ? rel.SsdiagAssets[0] : null,
                TargetDrive = drive,
                Family = _updFamilyKey,
                AutoRun = _updAutoRunKey,
                ConsoleProfile = _updConsoleKey,
                ChainTarget = _updChainKey,
                DownloadSsdiag = _updDownloadSsdiag,
                EnableTuringGpcUnlock = _updGpc,
                EnableTuringTpcUnlock = _updTpc,
                EnableRebarArm = _updRebar
            };

            _isInstalling = true;
            _updLastResult = null;
            BuildUi();
            _updResultBanner.Visibility = Visibility.Collapsed;
            _updStatusText.Text = I18n.T("upd.running");
            _updStatusText.Foreground = AccentBlue;
            _updProgress.Value = 4;

            InstallResult result;
            try
            {
                result = await Task.Run(() => Updater.RunInstall(opts, (pct, msg) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (_updProgress != null) _updProgress.Value = pct;
                        if (_updStatusText != null) _updStatusText.Text = msg;
                    });
                }));
            }
            catch (Exception ex)
            {
                result = new InstallResult
                {
                    Success = false,
                    Headline = I18n.T("upd.failed"),
                    Details = ex.Message
                };
            }
            finally
            {
                _isInstalling = false;
            }

            _updLastResult = result;
            BuildUi();
        }

        private void RunSsdiagLive(string ssdiagPath)
        {
            List<SsdiagGpuReport> parsedReports = null;
            ThemedDialog.ShowProgressTask(this, _p, _brandLogoImage, I18n.T("ssdiag.run_title"), report =>
            {
                var res = new InstallResult();
                string tmpOut = Path.Combine(Path.GetTempPath(), "nvuv_ssdiag_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".txt");
                try
                {
                    report(15, I18n.T("ssdiag.run_uac"));
                    // Run ssdiag elevated via cmd redirect so we capture full stdout even across UAC
                    var psi = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = string.Format("/c \"set NO_COLOR=1 && \"{0}\" > \"{1}\" 2>&1\"", ssdiagPath, tmpOut),
                        Verb = "runas",
                        UseShellExecute = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    int exitCode = -1;
                    bool exited = false;
                    using (var proc = Process.Start(psi))
                    {
                        if (proc != null)
                        {
                            report(45, I18n.T("ssdiag.run_uac"));
                            exited = proc.WaitForExit(60000);
                            if (exited) exitCode = proc.ExitCode;
                        }
                    }

                    report(85, "Parsing ssdiag...");
                    string raw = File.Exists(tmpOut) ? File.ReadAllText(tmpOut, Encoding.UTF8) : "";
                    parsedReports = LogParsers.ParseSsdiagOutput(raw);

                    var withVerdict = parsedReports.Where(r => !string.IsNullOrEmpty(r.Verdict)).ToList();
                    if (withVerdict.Count > 0)
                    {
                        var sb = new StringBuilder();
                        foreach (var rep in withVerdict)
                        {
                            string canStr = rep.CanaryIntact == true ? "intact" : (rep.CanaryCleared == true ? "cleared" : "n/a");
                            string bdfLbl = !string.IsNullOrEmpty(rep.Bdf) ? rep.Bdf : (rep.PciDeviceId ?? "GPU");
                            sb.AppendLine(string.Format("GPU {0}: {1} (Canary: {2})", bdfLbl, rep.Verdict, canStr));
                        }
                        res.Success = true;
                        res.Headline = I18n.T("ssdiag.run_ok");
                        res.Details = sb.ToString().Trim();
                    }
                    else
                    {
                        var nonEmpty = raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(l => l.Trim())
                            .Where(l => l.Length > 0)
                            .ToList();
                        int start = Math.Max(0, nonEmpty.Count - 10);
                        string tail = nonEmpty.Count > 0
                            ? string.Join("\n", nonEmpty.Skip(start).ToArray())
                            : ("exit=" + exitCode + (exited ? "" : " (timeout)"));
                        res.Success = false;
                        res.Headline = I18n.T("ssdiag.run_empty");
                        res.Details = tail;
                    }
                }
                catch (System.ComponentModel.Win32Exception wex)
                {
                    res.Success = false;
                    res.Headline = I18n.T("ssdiag.run_empty");
                    res.Details = wex.NativeErrorCode == 1223 ? I18n.T("tweak.uac_cancelled") : I18n.F("ssdiag.err", wex.Message);
                }
                catch (Exception ex)
                {
                    res.Success = false;
                    res.Headline = I18n.T("ssdiag.run_empty");
                    res.Details = I18n.F("ssdiag.err", ex.Message);
                }
                finally
                {
                    try { if (File.Exists(tmpOut)) File.Delete(tmpOut); } catch { }
                }
                return res;
            });

            if (parsedReports != null && parsedReports.Any(r => !string.IsNullOrEmpty(r.Verdict)))
            {
                _ssdiagReports = parsedReports;
                ReloadHardwareAndLogs();
                BuildUi();
            }
        }

        private void StartTensorBenchAsync(string bdf)
        {
            string normBdf = HardwareProbe.NormalizeBdf(bdf);
            if (string.IsNullOrEmpty(normBdf)) return;
            if (!string.IsNullOrEmpty(_tensorBenchRunningBdf)) return;

            _tensorBenchRunningBdf = normBdf;
            BuildUi();

            Task.Factory.StartNew(() => TensorBench.RunForBdf(normBdf))
                .ContinueWith(t =>
                {
                    TensorBenchResult result;
                    if (t.IsFaulted || t.IsCanceled)
                    {
                        string msg = (t.Exception != null && t.Exception.GetBaseException() != null)
                            ? t.Exception.GetBaseException().Message
                            : "Benchmark cancelled";
                        result = new TensorBenchResult { Bdf = normBdf, Success = false, ErrorMessage = msg };
                    }
                    else
                    {
                        result = t.Result ?? new TensorBenchResult { Bdf = normBdf, Success = false, ErrorMessage = "No result" };
                    }

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _tensorBenchRunningBdf = null;
                        _tensorBenchByBdf[normBdf] = result;
                        if (IsLoaded) BuildUi();
                    }));
                });
        }

        private string BuildPlainTextSummary(MergedGpuStatus gpu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("NV-Unlock View " + AppMeta.DisplayVersion + " Summary");
            sb.AppendLine("GPU: " + gpu.Name + " (" + gpu.ArchLabel + ")");
            sb.AppendLine("Verdict: " + gpu.Verdict);
            if (_loaderSummary != null) sb.AppendLine("Loader: " + _loaderSummary.LoaderVersion);
            sb.AppendLine(string.Format("Cores: {0} SM ({1} CUDA) -> {2} SM ({3} CUDA)",
                gpu.BeforeSms, gpu.BeforeCudaCores, gpu.LiveSms, gpu.LiveCudaCores));
            TensorBenchResult bench;
            string normBdf = HardwareProbe.NormalizeBdf(gpu.Bdf);
            if (!string.IsNullOrEmpty(normBdf) && _tensorBenchByBdf.TryGetValue(normBdf, out bench) && bench.Success)
            {
                sb.AppendLine(string.Format("Tensor FP16->FP32: {0:0.0} TFLOPS | FP16->FP16 ref: {1:0.0} TFLOPS | Ratio: {2:0.00}x | Stock ref: ~{3:0.0} TFLOPS",
                    bench.Fp16AccFp32Tflops, bench.Fp16AccFp16Tflops, bench.Ratio, bench.StockBaselineTflops));
            }
            if (gpu.Live != null)
                sb.AppendLine(string.Format("BAR1: {0} | VRAM: {1} | Driver: {2}",
                    I18n.FormatMiB(gpu.Live.Bar1TotalMiB), I18n.FormatMiB(gpu.Live.VramMiB), gpu.Live.DriverVersion));
            return sb.ToString();
        }

        // =====================================================================
        // UI HELPERS (TooLLMote theme-reactive + Gold Info Badges)
        // =====================================================================
        private Border MakeInfoBanner(string title, string desc, Brush bg, Brush accent)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontFamily = _p.FontDisplay, Foreground = accent, FontSize = 14.5, FontWeight = FontWeights.Bold });
            sp.Children.Add(new TextBlock { Text = desc, Foreground = TextPrimary, FontSize = 12.5, Margin = new Thickness(0, 3, 0, 0), TextWrapping = TextWrapping.Wrap });
            return new Border
            {
                Background = bg,
                BorderBrush = accent,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 12, 16, 12),
                Child = sp
            };
        }

        private Border MakeSectionCard(string title)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = _p.FontDisplay,
                Foreground = HeadingGold,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 10)
            });
            return new Border
            {
                Background = BgCard,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(1.1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 12, 16, 12),
                Child = sp
            };
        }

        private Border MakeInfoBadge(string tooltip)
        {
            // Pure vector "i" (dot + stem) centered mathematically inside a 20x20 gold circle — pixel-perfect at every DPI!
            var glyph = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            glyph.Children.Add(new System.Windows.Shapes.Ellipse
            {
                Width = 2.6,
                Height = 2.6,
                Fill = _p.InfoBadgeFg,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 1.8)
            });
            glyph.Children.Add(new System.Windows.Shapes.Rectangle
            {
                Width = 2.4,
                Height = 6.8,
                RadiusX = 1.0,
                RadiusY = 1.0,
                Fill = _p.InfoBadgeFg,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            var badge = new Border
            {
                Width = 20,
                Height = 20,
                CornerRadius = new CornerRadius(10),
                Background = _p.InfoBadgeBg,
                BorderBrush = _p.InfoBadgeBd,
                BorderThickness = new Thickness(1.2),
                Margin = new Thickness(7, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                SnapsToDevicePixels = true,
                Cursor = System.Windows.Input.Cursors.Help,
                Child = glyph
            };
            AttachTip(badge, tooltip);
            return badge;
        }

        private StackPanel MakeLabelWithInfo(string text, string tooltip, FontWeight weight, double fontSize, Brush fg)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var tb = new TextBlock
            {
                Text = text,
                Foreground = fg,
                FontWeight = weight,
                FontSize = fontSize,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(tb);
            if (!string.IsNullOrEmpty(tooltip))
            {
                sp.Children.Add(MakeInfoBadge(tooltip));
                AttachTip(tb, tooltip);
            }
            return sp;
        }

        private FrameworkElement MakeKeyValueRow(string k, string v, Brush valColor, string tooltip = null)
        {
            var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });
            FrameworkElement tk = !string.IsNullOrEmpty(tooltip)
                ? (FrameworkElement)MakeLabelWithInfo(k, tooltip, FontWeights.Normal, 12.5, TextMuted)
                : new TextBlock { Text = k, Foreground = TextMuted, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
            var tv = new TextBlock { Text = v, Foreground = valColor, FontSize = 12.5, FontWeight = FontWeights.Medium, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Right, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(tk, 0); Grid.SetColumn(tv, 1);
            g.Children.Add(tk); g.Children.Add(tv);
            return g;
        }

        private void AttachTip(FrameworkElement el, string text)
        {
            if (el == null || string.IsNullOrEmpty(text)) return;
            var tip = new ToolTip
            {
                Background = _p.BgHeader,
                Foreground = TextPrimary,
                BorderBrush = BorderStrong,
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(11, 9, 11, 9),
                MaxWidth = 430,
                Content = new TextBlock
                {
                    Text = text,
                    FontFamily = _p.FontUi,
                    Foreground = TextPrimary,
                    FontSize = 12.2,
                    TextWrapping = TextWrapping.Wrap
                }
            };
            el.ToolTip = tip;
            ToolTipService.SetInitialShowDelay(el, 200);
            ToolTipService.SetShowDuration(el, 25000);
        }

        private void AddTableHeader(Grid grid, ref int row)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var headBg = new Border
            {
                Background = BgTableHead,
                BorderBrush = BorderStrong,
                BorderThickness = new Thickness(0, 0, 0, 1.5),
                CornerRadius = new CornerRadius(6, 6, 0, 0),
                Margin = new Thickness(0, 0, 0, 2)
            };
            Grid.SetRow(headBg, row); Grid.SetColumnSpan(headBg, 4);
            grid.Children.Add(headBg);

            string[] cols = { I18n.T("col.feature"), I18n.T("col.before"), I18n.T("col.after"), I18n.T("col.gain") };
            Brush[] colColors = { HeadingGold, AccentAmber, AccentGreen, HeadingGold };
            for (int c = 0; c < 4; c++)
            {
                var tb = new TextBlock
                {
                    Text = cols[c].ToUpperInvariant(),
                    FontFamily = _p.FontDisplay,
                    Foreground = colColors[c],
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(10, 9, 10, 10)
                };
                Grid.SetRow(tb, row); Grid.SetColumn(tb, c);
                grid.Children.Add(tb);
            }
            row++;
        }

        private UIElement BuildToneBadge(string text, CellTone tone, bool withArrow)
        {
            string display = withArrow ? "→  " + text : text;
            Brush fg, bar;
            switch (tone)
            {
                case CellTone.Neutral:
                    fg = TextMuted; bar = TextMuted;
                    break;
                case CellTone.Bottleneck:
                    fg = AccentAmber; bar = AccentAmber;
                    break;
                case CellTone.Unlocked:
                    fg = AccentGreen; bar = NvGreen;
                    break;
                case CellTone.NativeMax:
                    fg = AccentBlue; bar = AccentBlue;
                    break;
                default: // Lost
                    fg = AccentRed; bar = AccentRed;
                    break;
            }

            return new Border
            {
                Background = Brushes.Transparent,
                BorderBrush = bar,
                BorderThickness = new Thickness(3, 0, 0, 0),
                Padding = new Thickness(8, 2, 4, 2),
                Margin = new Thickness(10, 6, 8, 6),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = display,
                    Foreground = fg,
                    FontSize = 12.2,
                    FontWeight = tone == CellTone.Unlocked ? FontWeights.SemiBold : (tone == CellTone.Neutral ? FontWeights.Normal : FontWeights.Medium),
                    TextWrapping = TextWrapping.Wrap
                }
            };
        }

        private void AddTableRow(Grid grid, ref int row, string feature, string before, CellTone beforeTone, string after, CellTone afterTone, string gain, Brush gainColor, bool isLast = false, string tooltip = null, UIElement gainAction = null)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var rowBg = new Border
            {
                Background = (row % 2 == 0) ? BgCardAlt : Brushes.Transparent,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(0, 1, 0, 0),
                CornerRadius = isLast ? new CornerRadius(0, 0, 6, 6) : new CornerRadius(0)
            };
            Grid.SetRow(rowBg, row); Grid.SetColumnSpan(rowBg, 4);
            grid.Children.Add(rowBg);

            FrameworkElement c0 = !string.IsNullOrEmpty(tooltip)
                ? (FrameworkElement)MakeLabelWithInfo(feature, tooltip, FontWeights.SemiBold, 13, TextPrimary)
                : new TextBlock
                {
                    Text = feature,
                    Foreground = TextPrimary,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
            c0.Margin = new Thickness(10, 7, 10, 7);

            var c1 = BuildToneBadge(before, beforeTone, withArrow: false);
            var c2 = BuildToneBadge(after, afterTone, withArrow: (afterTone == CellTone.Unlocked || afterTone == CellTone.Lost));
            var c3Text = new TextBlock
            {
                Text = gain,
                Foreground = gainColor,
                FontSize = 12.2,
                FontWeight = gainColor == TextMuted ? FontWeights.Normal : FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            var c3Bar = new Border
            {
                Background = Brushes.Transparent,
                BorderBrush = gainColor == AccentGreen ? NvGreen : gainColor,
                BorderThickness = new Thickness(3, 0, 0, 0),
                Padding = new Thickness(8, 2, 4, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = c3Text
            };
            FrameworkElement c3;
            if (gainAction != null)
            {
                var dp = new DockPanel
                {
                    Margin = new Thickness(10, 6, 10, 6),
                    VerticalAlignment = VerticalAlignment.Center,
                    LastChildFill = true
                };
                var actionFe = gainAction as FrameworkElement;
                if (actionFe != null)
                {
                    actionFe.Margin = new Thickness(8, 0, 0, 0);
                    actionFe.VerticalAlignment = VerticalAlignment.Center;
                }
                DockPanel.SetDock(gainAction, Dock.Right);
                dp.Children.Add(gainAction);
                dp.Children.Add(c3Bar);
                c3 = dp;
            }
            else
            {
                c3Bar.Margin = new Thickness(10, 6, 8, 6);
                c3 = c3Bar;
            }
            var cells = new FrameworkElement[] { c0, (FrameworkElement)c1, (FrameworkElement)c2, c3 };
            for (int c = 0; c < 4; c++)
            {
                if (c > 0 && !string.IsNullOrEmpty(tooltip))
                    AttachTip(c == 3 && gainAction != null ? (FrameworkElement)c3Text : cells[c], tooltip);
                Grid.SetRow(cells[c], row); Grid.SetColumn(cells[c], c);
                grid.Children.Add(cells[c]);
            }
            row++;
        }

        private void AddFormRow(Grid grid, ref int row, string label, UIElement ctrl, string tooltip = null)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            FrameworkElement lbl = !string.IsNullOrEmpty(tooltip)
                ? (FrameworkElement)MakeLabelWithInfo(label, tooltip, FontWeights.Medium, 12.5, TextPrimary)
                : new TextBlock { Text = label, Foreground = TextMuted, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
            lbl.Margin = new Thickness(0, 6, 12, 6);
            var wrap = new Border { Margin = new Thickness(0, 4, 0, 4), Child = ctrl };
            Grid.SetRow(lbl, row); Grid.SetColumn(lbl, 0);
            Grid.SetRow(wrap, row); Grid.SetColumn(wrap, 1);
            grid.Children.Add(lbl); grid.Children.Add(wrap);
            row++;
        }

        private ComboBox MakeComboBox(double minWidth)
        {
            var cb = new ComboBox
            {
                Style = (Style)TryFindResource("NvComboBox"),
                Height = 30,
                VerticalContentAlignment = VerticalAlignment.Center,
                FontSize = 12.5,
                Foreground = _p.ComboFg,
                Background = _p.ComboBg,
                BorderBrush = BorderCard
            };
            if (minWidth > 0) cb.MinWidth = minWidth;
            return cb;
        }

        private CheckBox MakeCheckWithInfo(string text, bool isChecked, string tooltip)
        {
            var contentPanel = MakeLabelWithInfo(text, tooltip, FontWeights.Normal, 12.5, TextPrimary);
            var chk = new CheckBox
            {
                Content = contentPanel,
                IsChecked = isChecked,
                Foreground = TextPrimary,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 7, 0, 0)
            };
            return chk;
        }

        private Button MakePillButton(string text, bool active)
        {
            return new Button
            {
                Content = text,
                Style = (Style)TryFindResource("NvButton"),
                Padding = new Thickness(10, 4, 10, 4),
                Background = active ? AccentGreenBg : BgSubCard,
                Foreground = active ? AccentGreen : TextMuted,
                BorderBrush = active ? NvGreen : BorderCard,
                BorderThickness = new Thickness(1),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            };
        }

        private Button MakeActionButton(string text, bool primary)
        {
            return new Button
            {
                Content = text,
                Style = (Style)TryFindResource("NvButton"),
                Padding = new Thickness(12, 6, 12, 6),
                Background = primary ? AccentGreenBg : BgSubCard,
                Foreground = primary ? AccentGreen : TextPrimary,
                BorderBrush = primary ? NvGreen : BorderCard,
                BorderThickness = new Thickness(1),
                FontSize = 12.5,
                FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal
            };
        }
    }
}
