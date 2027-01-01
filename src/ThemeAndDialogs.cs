using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shell;

namespace NvUnlockView
{
    public enum AppTheme { Dark, Light }

    /// <summary>
    /// Authentic TooLLMote theme palettes (Deep Petrol-Green + Gold for Dark; Warm Cream/Beige + Gold for Light)
    /// + TooLLMote font stack, while keeping official NVIDIA Green (#76B900) for tabs, hovers, and unlocked accents.
    /// </summary>
    public sealed class ThemePalette
    {
        public AppTheme Mode;
        public FontFamily FontDisplay;
        public FontFamily FontUi;
        public FontFamily FontMono;

        public Brush BgWindow;
        public Brush BgHeader;
        public Brush BgCard;
        public Brush BgCardAlt;
        public Brush BgSubCard;
        public Brush BgTableHead;
        public Brush BorderCard;
        public Brush BorderStrong;
        public Brush HeadingGold;
        public Brush TextPrimary;
        public Brush TextMuted;

        public Brush AccentGreen;
        public Brush NvGreen;
        public Brush AccentGreenBg;
        public Brush AccentAmber;
        public Brush AccentAmberBg;
        public Brush AccentAmberBd;
        public Brush AccentRed;
        public Brush AccentRedBg;
        public Brush AccentRedBd;
        public Brush AccentBlue;
        public Brush AccentBlueBg;
        public Brush AccentBlueBd;

        public Brush InfoBadgeFg;
        public Brush InfoBadgeBg;
        public Brush InfoBadgeBd;

        public Brush ComboBg;
        public Brush ComboFg;

        // Hex strings for dynamic XAML templates
        public string HoverBgHex;
        public string HoverFgHex;
        public string PressedBgHex;
        public string DisabledBgHex;
        public string DisabledBdHex;
        public string DisabledFgHex;
        public string TabHoverBgHex;
        public string ScrollThumbHex;
        public string ChromeFgHex;
        public string ChromeHoverBgHex;
        public string ComboBgHex;
        public string ComboFgHex;
        public string ComboBdHex;
        public string ComboPopupBgHex;
        public string ComboArrowHex;

        private static SolidColorBrush Freeze(string hex)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            b.Freeze();
            return b;
        }

        public static readonly ThemePalette Dark = new ThemePalette
        {
            Mode          = AppTheme.Dark,
            FontDisplay   = new FontFamily("Orbitron, Bahnschrift, Segoe UI Variable Display, Segoe UI"),
            FontUi        = new FontFamily("Exo 2, Bahnschrift SemiLight, Segoe UI Variable Text, Segoe UI"),
            FontMono      = new FontFamily("JetBrains Mono, Cascadia Mono, Consolas"),

            // TooLLMote Dark: deep teal/petrol green + warm gold borders (glassy surfaces across all 3 tabs)
            BgWindow      = Freeze("#001419"),
            BgHeader      = Freeze("#0A1C24"),
            BgCard        = Freeze("#860A1C24"),
            BgCardAlt     = Freeze("#32112E3B"),
            BgSubCard     = Freeze("#94041922"),
            BgTableHead   = Freeze("#840E2935"),
            BorderCard    = Freeze("#6A5633"),
            BorderStrong  = Freeze("#E8A94F"),
            HeadingGold   = Freeze("#F5C264"),
            TextPrimary   = Freeze("#F3E9E0"),
            TextMuted     = Freeze("#B8B2A4"),

            // Preserved NVIDIA Green accents & glassy semantic banners/pills
            AccentGreen   = Freeze("#8CE000"),
            NvGreen       = Freeze("#76B900"),
            AccentGreenBg = Freeze("#880F2A0B"),
            AccentAmber   = Freeze("#F5C264"),
            AccentAmberBg = Freeze("#8A291E0B"),
            AccentAmberBd = Freeze("#9A6D26"),
            AccentRed     = Freeze("#FF6B78"),
            AccentRedBg   = Freeze("#90301218"),
            AccentRedBd   = Freeze("#8E2430"),
            AccentBlue    = Freeze("#38E8FF"),
            AccentBlueBg  = Freeze("#88082633"),
            AccentBlueBd  = Freeze("#1A667E"),

            InfoBadgeFg   = Freeze("#F5C264"),
            InfoBadgeBg   = Freeze("#B0281E0B"),
            InfoBadgeBd   = Freeze("#E8A94F"),

            ComboBg       = Freeze("#9E041922"),
            ComboFg       = Freeze("#F3E9E0"),

            HoverBgHex       = "#C015320B",
            HoverFgHex       = "#9AE600",
            PressedBgHex     = "#D81F4710",
            DisabledBgHex    = "#8806161C",
            DisabledBdHex    = "#2C3B3E",
            DisabledFgHex    = "#5A6B6E",
            TabHoverBgHex    = "#B0102A0C",
            ScrollThumbHex   = "#94743D",
            ChromeFgHex      = "#D9C9AE",
            ChromeHoverBgHex = "#16330C",
            ComboBgHex       = "#9E041922",
            ComboFgHex       = "#F3E9E0",
            ComboBdHex       = "#6A5633",
            ComboPopupBgHex  = "#F5071A22",
            ComboArrowHex    = "#E8A94F"
        };

        public static readonly ThemePalette Light = new ThemePalette
        {
            Mode          = AppTheme.Light,
            FontDisplay   = new FontFamily("Orbitron, Bahnschrift, Segoe UI Variable Display, Segoe UI"),
            FontUi        = new FontFamily("Exo 2, Bahnschrift SemiLight, Segoe UI Variable Text, Segoe UI"),
            FontMono      = new FontFamily("JetBrains Mono, Cascadia Mono, Consolas"),

            // TooLLMote Light: warm cream/beige + brushed deep-gold borders (glassy surfaces across all 3 tabs)
            BgWindow      = Freeze("#F3E9E0"),
            BgHeader      = Freeze("#FAF6F1"),
            BgCard        = Freeze("#90FAF6F1"),
            BgCardAlt     = Freeze("#34D9C6AE"),
            BgSubCard     = Freeze("#9CEAE0D5"),
            BgTableHead   = Freeze("#98E6D7C3"),
            BorderCard    = Freeze("#C9A56B"),
            BorderStrong  = Freeze("#B87A2E"),
            HeadingGold   = Freeze("#8A5311"),
            TextPrimary   = Freeze("#003A4E"),
            TextMuted     = Freeze("#486975"),

            // High-contrast NVIDIA Green & glassy semantic banners/pills on warm cream
            AccentGreen   = Freeze("#437600"),
            NvGreen       = Freeze("#76B900"),
            AccentGreenBg = Freeze("#9AE3F2D0"),
            AccentAmber   = Freeze("#9A5B06"),
            AccentAmberBg = Freeze("#9EFBF0D9"),
            AccentAmberBd = Freeze("#C98E32"),
            AccentRed     = Freeze("#B91C1C"),
            AccentRedBg   = Freeze("#A0FCE6E6"),
            AccentRedBd   = Freeze("#D96B6B"),
            AccentBlue    = Freeze("#005F7A"),
            AccentBlueBg  = Freeze("#9AE0F2F7"),
            AccentBlueBd  = Freeze("#4C98B0"),

            InfoBadgeFg   = Freeze("#8A5311"),
            InfoBadgeBg   = Freeze("#C0F7E6C6"),
            InfoBadgeBd   = Freeze("#B87A2E"),

            ComboBg       = Freeze("#B8FAF6F1"),
            ComboFg       = Freeze("#003A4E"),

            HoverBgHex       = "#D0DCF0C2",
            HoverFgHex       = "#396600",
            PressedBgHex     = "#E0CBE8A5",
            DisabledBgHex    = "#98EAE2D8",
            DisabledBdHex    = "#D1C4B2",
            DisabledFgHex    = "#8A837A",
            TabHoverBgHex    = "#C8E2F2CC",
            ScrollThumbHex   = "#B87A2E",
            ChromeFgHex      = "#003A4E",
            ChromeHoverBgHex = "#DCF0C2",
            ComboBgHex       = "#B4FAF6F1",
            ComboFgHex       = "#003A4E",
            ComboBdHex       = "#C9A56B",
            ComboPopupBgHex  = "#FAF6F1",
            ComboArrowHex    = "#8A5311"
        };

        public static ThemePalette For(AppTheme theme)
        {
            return theme == AppTheme.Light ? Light : Dark;
        }

        public ResourceDictionary BuildResourceDictionary()
        {
            string xaml = string.Format(@"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

  <!-- Slim modern ScrollBar (gold track thumb -> NVIDIA Green on hover) -->
  <Style TargetType='{{x:Type ScrollBar}}'>
    <Setter Property='Width' Value='7'/>
    <Setter Property='MinWidth' Value='7'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Margin' Value='2,4,2,4'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='{{x:Type ScrollBar}}'>
          <Grid Background='Transparent'>
            <Track x:Name='PART_Track' IsDirectionReversed='True'>
              <Track.DecreaseRepeatButton>
                <RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/>
              </Track.DecreaseRepeatButton>
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType='{{x:Type Thumb}}'>
                      <Border x:Name='thumbBd' Background='{0}' CornerRadius='3.5' Margin='1,0,1,0'/>
                      <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                          <Setter TargetName='thumbBd' Property='Background' Value='#76B900'/>
                        </Trigger>
                        <Trigger Property='IsDragging' Value='True'>
                          <Setter TargetName='thumbBd' Property='Background' Value='#8CE000'/>
                        </Trigger>
                      </ControlTemplate.Triggers>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
              <Track.IncreaseRepeatButton>
                <RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/>
              </Track.IncreaseRepeatButton>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Action / Pill Button with NVIDIA Green hover -->
  <Style x:Key='NvButton' TargetType='{{x:Type Button}}'>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='{{x:Type Button}}'>
          <Border x:Name='bd'
                  Background='{{TemplateBinding Background}}'
                  BorderBrush='{{TemplateBinding BorderBrush}}'
                  BorderThickness='{{TemplateBinding BorderThickness}}'
                  CornerRadius='6'
                  Padding='{{TemplateBinding Padding}}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='{1}'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='#76B900'/>
              <Setter Property='Foreground' Value='{2}'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='{3}'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='#76B900'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter TargetName='bd' Property='Background' Value='{4}'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='{5}'/>
              <Setter Property='Foreground' Value='{6}'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Tab Button with NVIDIA Green hover -->
  <Style x:Key='NvTabButton' TargetType='{{x:Type Button}}'>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='{{x:Type Button}}'>
          <Border x:Name='bd'
                  Background='{{TemplateBinding Background}}'
                  BorderBrush='{{TemplateBinding BorderBrush}}'
                  BorderThickness='{{TemplateBinding BorderThickness}}'
                  CornerRadius='6,6,0,0'
                  Padding='{{TemplateBinding Padding}}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='{7}'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='#76B900'/>
              <Setter Property='Foreground' Value='{2}'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Frameless window controls -->
  <Style x:Key='NvChromeBtn' TargetType='{{x:Type Button}}'>
    <Setter Property='Width' Value='34'/>
    <Setter Property='Height' Value='28'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Foreground' Value='{8}'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='{{x:Type Button}}'>
          <Border x:Name='bd' Background='{{TemplateBinding Background}}' CornerRadius='5'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='{9}'/>
              <Setter Property='Foreground' Value='{2}'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='NvChromeCloseBtn' TargetType='{{x:Type Button}}' BasedOn='{{StaticResource NvChromeBtn}}'>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='{{x:Type Button}}'>
          <Border x:Name='bd' Background='{{TemplateBinding Background}}' CornerRadius='5'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#B91C1C'/>
              <Setter Property='Foreground' Value='#FFFFFF'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Glassy TooLLMote ComboBox (no opaque white Windows bars) -->
  <Style TargetType='{{x:Type ComboBoxItem}}'>
    <Setter Property='Foreground' Value='{11}'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Padding' Value='10,6,10,6'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='{{x:Type ComboBoxItem}}'>
          <Border x:Name='bd' Background='{{TemplateBinding Background}}' Padding='{{TemplateBinding Padding}}'>
            <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsHighlighted' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='{1}'/>
              <Setter Property='Foreground' Value='{2}'/>
            </Trigger>
            <Trigger Property='IsSelected' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='{7}'/>
              <Setter Property='Foreground' Value='{2}'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='NvComboBox' TargetType='{{x:Type ComboBox}}'>
    <Setter Property='Foreground' Value='{11}'/>
    <Setter Property='Background' Value='{10}'/>
    <Setter Property='BorderBrush' Value='{12}'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='{{x:Type ComboBox}}'>
          <Grid>
            <ToggleButton x:Name='ToggleButton'
                          Focusable='False'
                          ClickMode='Press'
                          IsChecked='{{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={{RelativeSource TemplatedParent}}}}'>
              <ToggleButton.Template>
                <ControlTemplate TargetType='{{x:Type ToggleButton}}'>
                  <Border x:Name='cbBd'
                          Background='{10}'
                          BorderBrush='{12}'
                          BorderThickness='1'
                          CornerRadius='6'>
                    <Grid>
                      <Grid.ColumnDefinitions>
                        <ColumnDefinition Width='*'/>
                        <ColumnDefinition Width='26'/>
                      </Grid.ColumnDefinitions>
                      <Path Grid.Column='1'
                            HorizontalAlignment='Center'
                            VerticalAlignment='Center'
                            Data='M 0 0 L 4.5 5 L 9 0 Z'
                            Fill='{14}'/>
                    </Grid>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'>
                      <Setter TargetName='cbBd' Property='BorderBrush' Value='#76B900'/>
                    </Trigger>
                    <Trigger Property='IsChecked' Value='True'>
                      <Setter TargetName='cbBd' Property='BorderBrush' Value='#76B900'/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter x:Name='ContentSite'
                              IsHitTestVisible='False'
                              Content='{{TemplateBinding SelectionBoxItem}}'
                              ContentTemplate='{{TemplateBinding SelectionBoxItemTemplate}}'
                              ContentTemplateSelector='{{TemplateBinding ItemTemplateSelector}}'
                              ContentStringFormat='{{TemplateBinding SelectionBoxItemStringFormat}}'
                              Margin='10,0,28,0'
                              VerticalAlignment='Center'
                              HorizontalAlignment='Left'/>
            <Popup x:Name='Popup'
                   Placement='Bottom'
                   IsOpen='{{TemplateBinding IsDropDownOpen}}'
                   AllowsTransparency='True'
                   Focusable='False'
                   PopupAnimation='Slide'>
              <Border Margin='0,2,0,0'
                      MinWidth='{{TemplateBinding ActualWidth}}'
                      MaxHeight='{{TemplateBinding MaxDropDownHeight}}'
                      Background='{13}'
                      BorderBrush='{12}'
                      BorderThickness='1.2'
                      CornerRadius='6'>
                <ScrollViewer VerticalScrollBarVisibility='Auto'>
                  <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Contained'/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>",
                ScrollThumbHex, HoverBgHex, HoverFgHex, PressedBgHex,
                DisabledBgHex, DisabledBdHex, DisabledFgHex,
                TabHoverBgHex, ChromeFgHex, ChromeHoverBgHex,
                ComboBgHex, ComboFgHex, ComboBdHex, ComboPopupBgHex, ComboArrowHex);

            return (ResourceDictionary)XamlReader.Parse(xaml);
        }
    }

    /// <summary>
    /// Harmonized frameless TooLLMote-styled dialogs (Confirm, Info/Alert, and Live Progress Modal)
    /// replacing all ugly native Windows MessageBox popups.
    /// </summary>
    public static class ThemedDialog
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private static Window CreateShell(Window owner, ThemePalette p, string title, double width)
        {
            var w = new Window
            {
                Owner = owner,
                Title = title,
                Width = width,
                SizeToContent = SizeToContent.Height,
                MaxHeight = 560,
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                Background = p.BgWindow,
                Foreground = p.TextPrimary,
                FontFamily = p.FontUi,
                BorderBrush = p.BorderStrong,
                BorderThickness = new Thickness(1.5)
            };
            WindowChrome.SetWindowChrome(w, new WindowChrome
            {
                CaptionHeight = 42,
                ResizeBorderThickness = new Thickness(0),
                GlassFrameThickness = new Thickness(0),
                CornerRadius = new CornerRadius(10),
                UseAeroCaptionButtons = false
            });
            w.Resources.MergedDictionaries.Add(p.BuildResourceDictionary());
            w.SourceInitialized += (s, e) =>
            {
                try
                {
                    var hwnd = new WindowInteropHelper(w).Handle;
                    if (hwnd == IntPtr.Zero) return;
                    int round = 2;
                    DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
                }
                catch { }
            };
            return w;
        }

        private static Border BuildDialogHeader(Window dlg, ThemePalette p, ImageSource logo, string title, bool allowClose)
        {
            var head = new Border
            {
                Background = p.BgCard,
                BorderBrush = p.BorderCard,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(16, 10, 12, 10)
            };
            var dock = new DockPanel();
            if (allowClose)
            {
                var btnX = new Button { Content = "✕", Style = (Style)dlg.TryFindResource("NvChromeCloseBtn") };
                WindowChrome.SetIsHitTestVisibleInChrome(btnX, true);
                btnX.Click += (s, e) => { dlg.DialogResult = false; dlg.Close(); };
                DockPanel.SetDock(btnX, Dock.Right);
                dock.Children.Add(btnX);
            }

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (logo != null)
            {
                var img = new Image { Source = logo, Width = 24, Height = 24, Margin = new Thickness(0, 0, 10, 0), Stretch = Stretch.Uniform };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                left.Children.Add(img);
            }
            left.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = p.FontDisplay,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = p.HeadingGold,
                VerticalAlignment = VerticalAlignment.Center
            });
            dock.Children.Add(left);
            head.Child = dock;
            return head;
        }

        private static Button MakeDlgBtn(Window dlg, ThemePalette p, string text, bool primary)
        {
            return new Button
            {
                Content = text,
                Style = (Style)dlg.TryFindResource("NvButton"),
                MinWidth = 94,
                Padding = new Thickness(16, 7, 16, 7),
                Background = primary ? p.AccentGreenBg : p.BgSubCard,
                Foreground = primary ? p.AccentGreen : p.TextPrimary,
                BorderBrush = primary ? p.NvGreen : p.BorderCard,
                BorderThickness = new Thickness(1.2),
                FontSize = 12.5,
                FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal
            };
        }

        public static bool ShowConfirm(Window owner, ThemePalette p, ImageSource logo, string title, string message)
        {
            var dlg = CreateShell(owner, p, title, 500);
            var root = new StackPanel();
            root.Children.Add(BuildDialogHeader(dlg, p, logo, title, allowClose: true));

            var body = new ScrollViewer
            {
                MaxHeight = 320,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(18, 16, 18, 14),
                Content = new TextBlock
                {
                    Text = message,
                    Foreground = p.TextPrimary,
                    FontSize = 13,
                    LineHeight = 20,
                    TextWrapping = TextWrapping.Wrap
                }
            };
            root.Children.Add(body);

            var footer = new Border
            {
                Background = p.BgCard,
                BorderBrush = p.BorderCard,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(16, 11, 16, 11)
            };
            var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var btnNo = MakeDlgBtn(dlg, p, I18n.T("dlg.no"), primary: false);
            btnNo.Margin = new Thickness(0, 0, 10, 0);
            btnNo.IsCancel = true;
            btnNo.Click += (s, e) => { dlg.DialogResult = false; dlg.Close(); };

            var btnYes = MakeDlgBtn(dlg, p, I18n.T("dlg.yes"), primary: true);
            btnYes.IsDefault = true;
            btnYes.Click += (s, e) => { dlg.DialogResult = true; dlg.Close(); };

            btns.Children.Add(btnNo);
            btns.Children.Add(btnYes);
            footer.Child = btns;
            root.Children.Add(footer);

            dlg.Content = root;
            return dlg.ShowDialog() == true;
        }

        public static void ShowInfo(Window owner, ThemePalette p, ImageSource logo, string title, string message, bool isWarning)
        {
            var dlg = CreateShell(owner, p, title, 500);
            var root = new StackPanel();
            root.Children.Add(BuildDialogHeader(dlg, p, logo, title, allowClose: true));

            var accent = isWarning ? p.AccentAmber : p.AccentGreen;
            var accentBg = isWarning ? p.AccentAmberBg : p.AccentGreenBg;
            var bodyWrap = new Border
            {
                Margin = new Thickness(16, 14, 16, 14),
                Padding = new Thickness(14, 12, 14, 12),
                Background = accentBg,
                BorderBrush = accent,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Child = new ScrollViewer
                {
                    MaxHeight = 300,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = new TextBlock
                    {
                        Text = message,
                        Foreground = p.TextPrimary,
                        FontSize = 12.8,
                        LineHeight = 19,
                        TextWrapping = TextWrapping.Wrap
                    }
                }
            };
            root.Children.Add(bodyWrap);

            var footer = new Border
            {
                Background = p.BgCard,
                BorderBrush = p.BorderCard,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(16, 10, 16, 10)
            };
            var btnOk = MakeDlgBtn(dlg, p, I18n.T("dlg.ok"), primary: true);
            btnOk.HorizontalAlignment = HorizontalAlignment.Right;
            btnOk.IsDefault = true;
            btnOk.IsCancel = true;
            btnOk.Click += (s, e) => { dlg.DialogResult = true; dlg.Close(); };
            footer.Child = btnOk;
            root.Children.Add(footer);

            dlg.Content = root;
            dlg.ShowDialog();
        }

        public static InstallResult ShowProgressTask(Window owner, ThemePalette p, ImageSource logo, string title, Func<Action<int, string>, InstallResult> work)
        {
            var dlg = CreateShell(owner, p, title, 520);
            InstallResult finalResult = null;
            bool finished = false;

            var root = new StackPanel();
            root.Children.Add(BuildDialogHeader(dlg, p, logo, title, allowClose: false));

            var body = new StackPanel { Margin = new Thickness(18, 16, 18, 16) };
            var statusLbl = new TextBlock
            {
                Text = I18n.T("ssdiag.dl_start"),
                Foreground = p.TextPrimary,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            var bar = new ProgressBar
            {
                Height = 10,
                Minimum = 0,
                Maximum = 100,
                Value = 8,
                Background = p.BgSubCard,
                Foreground = p.NvGreen,
                BorderBrush = p.BorderCard,
                BorderThickness = new Thickness(1)
            };
            var resultBox = new Border
            {
                Visibility = Visibility.Collapsed,
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 12, 0, 0)
            };
            var resTitle = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.Bold };
            var resDetail = new TextBlock { FontSize = 12.2, Foreground = p.TextPrimary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
            var resSp = new StackPanel();
            resSp.Children.Add(resTitle);
            resSp.Children.Add(resDetail);
            resultBox.Child = resSp;

            body.Children.Add(statusLbl);
            body.Children.Add(bar);
            body.Children.Add(resultBox);
            root.Children.Add(body);

            var footer = new Border
            {
                Background = p.BgCard,
                BorderBrush = p.BorderCard,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(16, 10, 16, 10)
            };
            var btnOk = MakeDlgBtn(dlg, p, I18n.T("dlg.ok"), primary: true);
            btnOk.HorizontalAlignment = HorizontalAlignment.Right;
            btnOk.IsEnabled = false;
            btnOk.IsDefault = true;
            btnOk.Click += (s, e) => { dlg.DialogResult = true; dlg.Close(); };
            footer.Child = btnOk;
            root.Children.Add(footer);

            dlg.Content = root;
            dlg.Closing += (s, e) => { if (!finished) e.Cancel = true; };

            dlg.Loaded += async (s, e) =>
            {
                try
                {
                    finalResult = await Task.Run(() => work((pct, msg) =>
                    {
                        dlg.Dispatcher.Invoke(() =>
                        {
                            bar.Value = pct;
                            statusLbl.Text = msg;
                        });
                    }));
                }
                catch (Exception ex)
                {
                    finalResult = new InstallResult
                    {
                        Success = false,
                        Headline = I18n.T("ssdiag.dl_fail"),
                        Details = ex.Message
                    };
                }
                finally
                {
                    finished = true;
                    bar.Value = 100;
                    resultBox.Visibility = Visibility.Visible;
                    if (finalResult != null && finalResult.Success)
                    {
                        resultBox.Background = finalResult.DefenderWarningOnSsdiag ? p.AccentAmberBg : p.AccentGreenBg;
                        resultBox.BorderBrush = finalResult.DefenderWarningOnSsdiag ? p.AccentAmber : p.NvGreen;
                        resTitle.Foreground = finalResult.DefenderWarningOnSsdiag ? p.AccentAmber : p.AccentGreen;
                        resTitle.Text = "✓  " + finalResult.Headline;
                        resDetail.Text = finalResult.Details;
                    }
                    else
                    {
                        resultBox.Background = p.AccentRedBg;
                        resultBox.BorderBrush = p.AccentRed;
                        resTitle.Foreground = p.AccentRed;
                        resTitle.Text = "✕  " + (finalResult != null ? finalResult.Headline : I18n.T("ssdiag.dl_fail"));
                        resDetail.Text = finalResult != null ? finalResult.Details : "";
                    }
                    btnOk.IsEnabled = true;
                    btnOk.Focus();
                }
            };

            dlg.ShowDialog();
            return finalResult;
        }
    }
}
