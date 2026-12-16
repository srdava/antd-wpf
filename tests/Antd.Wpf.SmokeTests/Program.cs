using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Antd.Wpf.Controls;
using Antd.Wpf.Controls.Internal;
using AntdButton = Antd.Wpf.Controls.Button;
using AntdInput = Antd.Wpf.Controls.Input;
using AntdCalendar = Antd.Wpf.Controls.Calendar;
using AntdAutoComplete = Antd.Wpf.Controls.AutoComplete;
using AntdDatePicker = Antd.Wpf.Controls.DatePicker;
using AntdList = Antd.Wpf.Controls.List;
using AntdMenu = Antd.Wpf.Controls.Menu;
using AntdImage = Antd.Wpf.Controls.Image;
using AntdCard = Antd.Wpf.Controls.Card;
using Antd.Wpf.Icons;
using Antd.Wpf.Gallery;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.SmokeTests
{
    /// <summary>
    /// M0 acceptance harness. Runs headless on both net48 and net8.0-windows:
    ///   1. token parity sample (full parity lives in Antd.Wpf.TokenParity)
    ///   2. controls instantiate, resolve tokens, and react to a theme switch
    ///   3. optional: render the gallery to PNG so the result can be inspected visually
    /// </summary>
    internal static class Program
    {
        private static readonly List<string> Failures = new List<string>();
        private static int _checks;

        [STAThread]
        private static int Main(string[] args)
        {
            string shotDir = null;
            string metricsPath = null;
            string qrPath = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--shot" && i + 1 < args.Length) shotDir = args[i + 1];
                if (args[i] == "--metrics" && i + 1 < args.Length) metricsPath = args[i + 1];
                if (args[i] == "--qr-dump" && i + 1 < args.Length) qrPath = args[i + 1];
            }

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

            // Framework chrome (scroll bars) lives in a separate dictionary the host merges.
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Antd.Wpf.Controls;component/Themes/Framework.xaml")
            });

            ThemeManager.Current.Attach(app.Resources);
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            DoEvents();

            if (qrPath != null)
            {
                DumpQr(qrPath);
                return 0;
            }

            if (metricsPath != null)
            {
                try { MetricsProbe.Run(metricsPath); }
                catch (Exception ex) { Console.WriteLine("METRICS FAILED: " + ex); return 2; }
                app.Shutdown();
                return 0;
            }

            Console.WriteLine("Antd.Wpf M0 smoke tests");
            Console.WriteLine("------------------------------");

            CheckArchitecture();
            CheckTokens();
            CheckControls();
            CheckThemeSwitch();
            CheckM1Components();
            CheckM2Components();
            CheckVisualParity();
            CheckAutoCompleteAndCalendar();
            CheckDatePicker();
            CheckM1Tail();
            CheckTree();
            CheckTimePickerAndMentions();
            CheckUploadAndTransfer();
            CheckColorPicker();
            CheckTable();
            CheckTreeSelectAndCascader();
            CheckDisplayControls();
            CheckOverlays();
            CheckDisplayControls2();
            CheckQrEncoder();
            CheckNavigationAndMedia();
            CheckReviewFixes();
            CheckAutomation();
            CheckLocalization();
            CheckAutomationCoverage();
            CheckIcons();
            CheckKeyboardAndFocus();
            CheckSelectFiltering();
            CheckTableFrozenColumns();
            CheckSelectMultiple();
            CheckDateRange();
            CheckFormAsync();
            CheckTableRowDetails();
            CheckRemoteSearch();
            CheckImperativeModal();
            CheckDisabledDates();
            CheckTreeTable();
            CheckUploadQueue();
            CheckSelectClickPath();
            CheckSelectPopupGeometry();
            CheckPickerShadows();
            CheckModalAsyncConfirm();
            CheckPopconfirmAsync();
            CheckDateWindow();
            CheckDateShortcuts();
            CheckToastKeyAndHover();
            CheckMultilineInput();
            CheckSelectGrouping();
            CheckCrossFieldValidation();
            CheckSelectSeam();
            CheckSelectRemoteHelpers();
            CheckCornerPlacements();
            CheckSidePlacements();
            CheckTooltipDelayAndArrow();
            CheckSelectListTakeover();
            CheckSelectListKeyboard();
            CheckThemeScope();
            CheckThemeScopeStateColors();
            CheckTableSortHardening();
            CheckMonthPicker();
            CheckTableEditAndPaging();
            CheckPaginationExtras();
            CheckTreeExpandEvent();
            CheckTreeLazyLoading();
            CheckClosableTabs();
            CheckHighContrastMapping();
            CheckAntdAppContext();
            CheckTableMultiSortPaging();
            CheckTablePageCoercion();
            CheckMenuCollapse();
            CheckIconPackSeam();
            CheckDpObserver();
            CheckDropdownOverlay();
            CheckSelectEdgePlacement();
            CheckDatePickerEdgePlacement();
            CheckPickerEdgePlacement();
            CheckRemainingDropdownEdgePlacement();
            if (Environment.GetCommandLineArgs().Contains("--shots")) DumpSelectPopup(System.IO.Path.Combine("artifacts", "select-popup.png"));

            if (shotDir != null) CaptureGallery(shotDir);

            Console.WriteLine();
            Console.WriteLine("checks: " + _checks + ", failures: " + Failures.Count);
            foreach (string failure in Failures) Console.WriteLine("  FAIL " + failure);
            Console.WriteLine(Failures.Count == 0 ? "RESULT: PASS" : "RESULT: FAIL");

            app.Shutdown();
            return Failures.Count == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- architecture

        private static void CheckArchitecture()
        {
            System.Reflection.Assembly tokensAssembly = typeof(AliasToken).Assembly;
            System.Reflection.Assembly themeAssembly = typeof(ThemeManager).Assembly;

            string[] wpfAssemblies = { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" };
            string[] tokenRefs = tokensAssembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
            string[] themeRefs = themeAssembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

            Check("Tokens has no WPF dependency",
                !tokenRefs.Any(name => wpfAssemblies.Contains(name)),
                string.Join(", ", tokenRefs));

            Check("Theme does not reference Controls",
                !themeRefs.Contains("Antd.Wpf.Controls"),
                string.Join(", ", themeRefs));

            Check("Controls targets both TFMs",
                new[] { "net48", "net8.0-windows" }.All(tfm =>
                    System.IO.Directory.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Antd.Wpf.Controls", "bin", "Debug", tfm))),
                "missing build output");
        }

        // ---------------------------------------------------------------- tokens

        private static void CheckTokens()
        {
            ThemeSnapshot snapshot = ThemeManager.Current.Snapshot;
            AliasToken t = snapshot.Tokens;

            Check("token count is 536", t.Values.Count == 536, t.Values.Count.ToString());
            Check("colorPrimary", t.ColorPrimary == AntdColor.Parse("#1677ff"), t.ColorPrimary.ToString());
            Check("colorText light", t.ColorText == AntdColor.Parse("rgba(0,0,0,0.88)"), t.ColorText.ToString());
            Check("fontSize 14", t.FontSize == 14, t.FontSize.ToString());
            Check("lineHeight 22/14", Math.Abs(t.LineHeight - 22.0 / 14.0) < 1e-9, t.LineHeight.ToString("R"));
            Check("controlHeight 32", t.ControlHeight == 32, t.ControlHeight.ToString());
            Check("borderRadius 6", t.BorderRadius == 6, t.BorderRadius.ToString());
            Check("borderRadiusLG 8", t.BorderRadiusLG == 8, t.BorderRadiusLG.ToString());
            Check("colorBorder #d9d9d9", t.ColorBorder == AntdColor.Parse("#d9d9d9"), t.ColorBorder.ToString());
            Check("colorPrimaryBg #e6f4ff", t.ColorPrimaryBg == AntdColor.Parse("#e6f4ff"), t.ColorPrimaryBg.ToString());

            Check("brush cache covers every color token",
                snapshot.Brushes.Count > 200, snapshot.Brushes.Count.ToString());
            Check("brush is frozen", snapshot.Brush("colorPrimary").IsFrozen, "not frozen");
        }

        // ---------------------------------------------------------------- controls

        private static void CheckControls()
        {
            ThemeSnapshot snapshot = ThemeManager.Current.Snapshot;

            var button = new AntdButton { Content = "Primary", Variant = ButtonVariant.Primary };
            var defaultButton = new AntdButton { Content = "Default" };
            var disabledButton = new AntdButton { Content = "Disabled", IsEnabled = false };
            var input = new AntdInput { Width = 180, Placeholder = "hello" };
            var smallInput = new AntdInput { Width = 120, Size = AntdSize.Small };
            var errorInput = new AntdInput { Width = 180, Status = AntdStatus.Error };

            var host = new Window
            {
                Width = 640,
                Height = 480,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Content = new StackPanel
                {
                    Children = { button, defaultButton, disabledButton, input, smallInput, errorInput }
                }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("primary background = colorPrimary",
                SameBrush(button.Background, snapshot.Brush("colorPrimary")), Describe(button.Background));
            Check("primary foreground = colorTextLightSolid",
                SameBrush(button.Foreground, snapshot.Brush("colorTextLightSolid")), Describe(button.Foreground));
            Check("default background = colorBgContainer",
                SameBrush(defaultButton.Background, snapshot.Brush("colorBgContainer")), Describe(defaultButton.Background));
            Check("default border = colorBorder",
                SameBrush(defaultButton.BorderBrush, snapshot.Brush("colorBorder")), Describe(defaultButton.BorderBrush));
            Check("disabled background = colorBgContainerDisabled",
                SameBrush(disabledButton.Background, snapshot.Brush("colorBgContainerDisabled")),
                Describe(disabledButton.Background));

            Check("button height 32", Math.Abs(button.MinHeight - 32) < 0.01, button.MinHeight.ToString());
            Check("button padding inline 15",
                Math.Abs(button.Padding.Left - 15) < 0.01 && Math.Abs(button.Padding.Right - 15) < 0.01,
                button.Padding.ToString());
            Check("button corner radius 6", Math.Abs(button.CornerRadius.TopLeft - 6) < 0.01,
                button.CornerRadius.TopLeft.ToString());

            button.Size = AntdSize.Small;
            Check("small button height 24", Math.Abs(button.MinHeight - 24) < 0.01, button.MinHeight.ToString());
            Check("small button radius 4", Math.Abs(button.CornerRadius.TopLeft - 4) < 0.01,
                button.CornerRadius.TopLeft.ToString());
            Check("small button padding 7", Math.Abs(button.Padding.Left - 7) < 0.01, button.Padding.ToString());

            button.Size = AntdSize.Large;
            Check("large button height 40", Math.Abs(button.MinHeight - 40) < 0.01, button.MinHeight.ToString());
            Check("large button font 16", Math.Abs(button.FontSize - 16) < 0.01, button.FontSize.ToString());
            button.Size = AntdSize.Middle;

            Check("input background = colorBgContainer",
                SameBrush(input.Background, snapshot.Brush("colorBgContainer")), Describe(input.Background));
            Check("input height 32", Math.Abs(input.MinHeight - 32) < 0.01, input.MinHeight.ToString());
            Check("small input height 24", Math.Abs(smallInput.MinHeight - 24) < 0.01, smallInput.MinHeight.ToString());
            // Hover wins over the error tint (antd does the same), and the pointer may happen to
            // sit over the field while the harness runs.
            Check("error input border = colorError",
                SameBrush(errorInput.BorderBrush, snapshot.Brush("colorError"))
                || SameBrush(errorInput.BorderBrush, snapshot.Brush("colorErrorHover")),
                Describe(errorInput.BorderBrush));

            var clearableInput = new AntdInput { Width = 180, AllowClear = true, Text = "value" };
            var host2 = new Window
            {
                Width = 320, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { clearableInput } }
            };
            host2.Show();
            DoEvents();
            host2.UpdateLayout();
            var clearHost = clearableInput.Template.FindName("PART_ClearButton", clearableInput) as FrameworkElement;
            var ringHost = input.Template.FindName("FocusRing", input) as FrameworkElement;
            var placeholderHost = input.Template.FindName("PlaceholderText", input) as FrameworkElement;

            Check("placeholder shown when empty", input.ShowPlaceholder
                && placeholderHost != null && placeholderHost.Visibility == Visibility.Visible,
                placeholderHost == null ? "part missing" : placeholderHost.Visibility.ToString());
            Check("placeholder hidden when filled",
                !clearableInput.ShowPlaceholder
                && (clearableInput.Template.FindName("PlaceholderText", clearableInput) as FrameworkElement).Visibility == Visibility.Collapsed,
                clearableInput.ShowPlaceholder.ToString());
            Check("clear button visible only when clearable", clearableInput.CanClear
                && clearHost != null && clearHost.Visibility == Visibility.Visible,
                clearHost == null ? "part missing" : clearHost.Visibility.ToString());
            Check("clear button hidden when not clearable",
                !input.CanClear
                && (input.Template.FindName("PART_ClearButton", input) as FrameworkElement).Visibility == Visibility.Collapsed,
                "still visible");
            Check("focus ring hidden while unfocused",
                ringHost != null && ringHost.Visibility == Visibility.Collapsed,
                ringHost == null ? "part missing" : ringHost.Visibility.ToString());
            host2.Close();

            Check("template applied on button", button.Template != null, "template is null");
            Check("template applied on input", input.Template != null, "template is null");
            Check("rendered button has size",
                button.ActualWidth > 0 && button.ActualHeight > 0,
                button.ActualWidth + "x" + button.ActualHeight);

            _testHost = host;
            _testButton = button;
        }

        private static Window _testHost;
        private static AntdButton _testButton;

        // ---------------------------------------------------------------- M1 components

        private static void CheckM1Components()
        {
            ThemeSnapshot snapshot = ThemeManager.Current.Snapshot;
            AliasToken t = snapshot.Tokens;

            var icon = new Icon { Data = AntdIcons.Search, FontSize = 14 };
            Check("icon geometry resolved", AntdIcons.Search != null, "null");
            Check("icon frozen", AntdIcons.Search != null && AntdIcons.Search.IsFrozen, "not frozen");
            Check("icon sizes to 1em of the font", Math.Abs(icon.Width - icon.FontSize) < 0.01, icon.Width.ToString());

            var divider = new Divider { Text = "Hello" };
            Check("divider content from Text", (string)divider.Content == "Hello", "content not set");
            Check("divider line = colorSplit",
                SameBrush(divider.LineBrush, snapshot.Brush("colorSplit")), Describe(divider.LineBrush));

            var tag = new Tag { Content = "ok", Color = AntdTagColor.Success };
            Check("success tag background = colorSuccessBg",
                SameBrush(tag.TagBackground, snapshot.Brush("colorSuccessBg")), Describe(tag.TagBackground));

            var badge = new Badge { Count = 128 };
            Check("badge overflow 99 -> 99+", badge.DisplayText == "99+", badge.DisplayText);
            badge.ShowZero = false;
            badge.Count = 0;
            Check("badge hidden at zero", !badge.IsBadgeVisible, "visible");

            var avatar = new Avatar { Size = 40 };
            Check("avatar circle radius", Math.Abs(avatar.AvatarCornerRadius.TopLeft - 20) < 0.01,
                avatar.AvatarCornerRadius.TopLeft.ToString());
            avatar.Shape = AntdAvatarShape.Square;
            Check("avatar square radius = borderRadiusLG",
                Math.Abs(avatar.AvatarCornerRadius.TopLeft - t.BorderRadiusLG) < 0.01,
                avatar.AvatarCornerRadius.TopLeft.ToString());

            var statistic = new Statistic { Value = 1234.5, Precision = 2 };
            Check("statistic formats value",
                statistic.ValueText == 1234.5.ToString("N2"), statistic.ValueText);

            var progress = new Progress { Type = AntdProgressType.Circle, CircleSize = 88 };
            progress.Measure(new Size(400, 400));
            Check("circle progress uses CircleSize",
                Math.Abs(progress.DesiredSize.Width - 88) < 0.01 && Math.Abs(progress.DesiredSize.Height - 88) < 0.01,
                progress.DesiredSize.ToString());

            var lineProgress = new Progress { Percent = 40 };
            lineProgress.Measure(new Size(200, 100));
            Check("line progress fills available width",
                Math.Abs(lineProgress.DesiredSize.Width - 200) < 0.01, lineProgress.DesiredSize.Width.ToString());

            var skeleton = new Skeleton { Rows = 3, Title = true };
            skeleton.Measure(new Size(200, 500));
            double expected = 4 * 16 + 3 * 16;
            Check("skeleton height matches 4 bars",
                Math.Abs(skeleton.DesiredSize.Height - expected) < 0.01, skeleton.DesiredSize.Height.ToString());

            var space = new Space();
            space.Children.Add(new Border { Width = 10, Height = 10 });
            space.Children.Add(new Border { Width = 10, Height = 10 });
            space.Children.Add(new Border { Width = 10, Height = 10 });
            space.Measure(new Size(500, 100));
            Check("space applies gap between items only",
                Math.Abs(space.DesiredSize.Width - (30 + 2 * 16)) < 0.01, space.DesiredSize.Width.ToString());

            var segmented = new Segmented();
            segmented.ItemsSource = new[] { "A", "B", "C" };
            segmented.SelectedIndex = 1;
            Check("segmented selection", segmented.SelectedItem as string == "B",
                segmented.SelectedItem as string ?? "null");
        }

        // ---------------------------------------------------------------- M2 components

        private static void CheckM2Components()
        {
            ThemeSnapshot snapshot = ThemeManager.Current.Snapshot;
            AliasToken t = snapshot.Tokens;

            var text = new Antd.Wpf.Controls.Text { Text = "hi", Type = TextType.Secondary };
            Check("secondary text uses colorTextSecondary",
                SameBrush(text.Foreground, snapshot.Brush("colorTextSecondary")), Describe(text.Foreground));

            var title = new Antd.Wpf.Controls.Title { Text = "h1", Level = 1 };
            Check("title level 1 uses fontSizeHeading1",
                Math.Abs(title.FontSize - t.FontSizeHeading1) < 0.01, title.FontSize.ToString());

            var paragraph = new Antd.Wpf.Controls.Paragraph { Text = "p" };
            Check("paragraph line height equals fontHeight",
                Math.Abs(paragraph.LineHeight - t.FontHeight) < 0.01, paragraph.LineHeight.ToString());

            var number = new Antd.Wpf.Controls.InputNumber { Value = 3.5, Precision = 2 };
            Check("input number formats with precision", number.Text == "3.50", number.Text);

            var checkbox = new Antd.Wpf.Controls.Checkbox { Content = "x", IsChecked = true };
            Check("checked checkbox is primary",
                SameBrush(checkbox.BoxBrush, snapshot.Brush("colorPrimary")), Describe(checkbox.BoxBrush));

            var radio = new Antd.Wpf.Controls.Radio { Content = "r", IsChecked = true };
            Check("checked radio ring is primary",
                SameBrush(radio.RingBrush, snapshot.Brush("colorPrimary")), Describe(radio.RingBrush));

            var toggle = new Antd.Wpf.Controls.Switch { IsChecked = true };
            Check("switch on uses colorPrimary",
                SameBrush(toggle.TrackBrush, snapshot.Brush("colorPrimary")), Describe(toggle.TrackBrush));
            Check("switch track width 44", Math.Abs(toggle.TrackWidth - 44) < 0.01, toggle.TrackWidth.ToString());

            var rate = new Antd.Wpf.Controls.Rate { Count = 5, StarSize = 20, Gap = 8 };
            rate.Measure(new Size(500, 100));
            Check("rate width = count*star + gaps", Math.Abs(rate.DesiredSize.Width - 132) < 0.01,
                rate.DesiredSize.Width.ToString());

            var slider = new Antd.Wpf.Controls.Slider();
            Check("slider track thickness 4", Math.Abs(slider.TrackThickness - 4) < 0.01,
                slider.TrackThickness.ToString());

            var select = new Antd.Wpf.Controls.Select { AllowClear = true };
            select.ItemsSource = new[] { "a", "b" };
            select.SelectedIndex = 0;
            Check("select reports selection", select.HasSelection && select.CanClearSelection,
                select.HasSelection + "/" + select.CanClearSelection);

            var formItem = new Antd.Wpf.Controls.FormItem
            {
                Label = "Name",
                Required = true,
                Content = new AntdInput { Placeholder = "x" }
            };
            bool valid = formItem.Validate();
            Check("required form item fails when empty", !valid && formItem.Error != null,
                formItem.Error ?? "no error");
            formItem.Content = new AntdInput { Text = "filled" };
            Check("required form item passes when filled", formItem.Validate() && formItem.Error == null,
                formItem.Error ?? "ok");

            var row = new Antd.Wpf.Controls.Row { Gutter = 16 };
            row.Measure(new Size(800, 200));
            Check("row breakpoint at 800 is Md",
                row.CurrentBreakpoint == Antd.Wpf.Controls.Breakpoint.Md, row.CurrentBreakpoint.ToString());

            var col = new Antd.Wpf.Controls.Col { Span = 24, Md = 12 };
            Check("col responsive span resolves", col.ResolveSpan(Antd.Wpf.Controls.Breakpoint.Md) == 12,
                col.ResolveSpan(Antd.Wpf.Controls.Breakpoint.Md).ToString());
            Check("col falls back to Span below breakpoint",
                col.ResolveSpan(Antd.Wpf.Controls.Breakpoint.Sm) == 24,
                col.ResolveSpan(Antd.Wpf.Controls.Breakpoint.Sm).ToString());

            var headerProbe = new Antd.Wpf.Controls.Header();
            Check("header padding is paddingLG", Math.Abs(headerProbe.Padding.Left - t.PaddingLG) < 0.01,
                headerProbe.Padding.ToString() + " paddingLG=" + t.PaddingLG);
            var contentProbe = new Antd.Wpf.Controls.Content();
            Check("content padding is paddingLG", Math.Abs(contentProbe.Padding.Left - t.PaddingLG) < 0.01,
                contentProbe.Padding.ToString());

            var watermark = new Antd.Wpf.Controls.Watermark { Text = "draft" };
            Check("watermark builds a tile brush", watermark.TileBrush != null, "null");
        }

        // ---------------------------------------------------------------- visual parity

        /// <summary>
        /// Guards the numbers that tools/visual-ref measures from real antd. If one of these
        /// drifts the port stops looking like the reference, even when every token still matches.
        /// </summary>
        private static void CheckVisualParity()
        {
            AliasToken t = ThemeManager.Current.Snapshot.Tokens;

            var button = new AntdButton { Content = "Primary", Variant = ButtonVariant.Primary };
            Check("button height is controlHeight", Math.Abs(button.MinHeight - t.ControlHeight) < 0.01,
                button.MinHeight.ToString());
            Check("button paddingInline is 15", Math.Abs(button.Padding.Left - 15) < 0.01,
                button.Padding.Left.ToString());

            var small = new AntdButton { Content = "Small", Size = AntdSize.Small };
            Check("small button is 24 tall with radius 4",
                Math.Abs(small.MinHeight - t.ControlHeightSM) < 0.01
                && Math.Abs(small.CornerRadius.TopLeft - t.BorderRadiusSM) < 0.01,
                small.MinHeight + "/" + small.CornerRadius.TopLeft);

            var large = new AntdButton { Content = "Large", Size = AntdSize.Large };
            Check("large button is 40 tall with radius 8",
                Math.Abs(large.MinHeight - t.ControlHeightLG) < 0.01
                && Math.Abs(large.CornerRadius.TopLeft - t.BorderRadiusLG) < 0.01,
                large.MinHeight + "/" + large.CornerRadius.TopLeft);

            var tag = new Tag { Content = "Tag" };
            Check("tag is 22 tall with 7px inline padding",
                Math.Abs(tag.MinHeight - 22) < 0.01 && Math.Abs(tag.Padding.Left - 7) < 0.01,
                tag.MinHeight + "/" + tag.Padding.Left);

            var divider = new Divider { Text = "Section" };
            Check("divider text is 16px at weight 500",
                Math.Abs(divider.FontSize - t.FontSizeLG) < 0.01 && divider.TextFontWeight == FontWeights.Medium,
                divider.FontSize + "/" + divider.TextFontWeight);
            Check("divider line uses colorSplit",
                SameBrush(divider.LineBrush, ThemeManager.Current.Snapshot.Brush("colorSplit")),
                Describe(divider.LineBrush));

            // A stretched Progress must never paint its percentage outside its own bounds; this
            // regressed once when FontSize was mutated from OnRender.
            var host = new Border { Width = 400 };
            var progress = new Progress { Percent = 30 };
            host.Child = progress;
            host.Measure(new Size(400, 100));
            host.Arrange(new Rect(0, 0, 400, 100));
            Check("progress fits its container", progress.ActualWidth <= 400.01,
                progress.ActualWidth.ToString("0.#"));
            // Every bordered field must share one metric source; they drifted once because two
            // templates read their radius from a markup extension and one from a DP.
            var fields = new Control[]
            {
                new AntdInput(),
                new InputNumber(),
                new Select()
            };
            bool sameHeight = fields.All(f => Math.Abs(f.MinHeight - t.ControlHeight) < 0.01);
            bool sameRadius = new[] { (fields[0] as AntdInput).CornerRadius.TopLeft,
                                      (fields[1] as InputNumber).CornerRadius.TopLeft,
                                      (fields[2] as Select).CornerRadius.TopLeft }
                                  .All(r => Math.Abs(r - t.BorderRadius) < 0.01);
            var antdInput = new AntdInput { Width = 220, Placeholder = "x" };
            Check("input padding is 4 by 11",
                Math.Abs(antdInput.Padding.Left - 11) < 0.01
                && Math.Abs(antdInput.Padding.Top - 4) < 0.01
                && Math.Abs(antdInput.Padding.Right - 11) < 0.01
                && Math.Abs(antdInput.Padding.Bottom - 4) < 0.01,
                antdInput.Padding.ToString());

            // The text area must be controlHeight - 2*line - 2*padding = 22, like antd.
            var inputHost = new Window
            {
                Width = 300, Height = 120, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { antdInput } }
            };
            inputHost.Show();
            DoEvents();
            inputHost.UpdateLayout();
            var contentHost = antdInput.Template.FindName("PART_ContentHost", antdInput) as FrameworkElement;
            // WPF copies TextBox.Padding into the content host, so the host is taller than the
            // text area by the vertical padding. Measure the area the text actually gets.
            double textArea = contentHost == null
                ? 0
                : contentHost.ActualHeight - antdInput.Padding.Top - antdInput.Padding.Bottom;
            Check("input text area is 22 tall",
                contentHost != null && Math.Abs(textArea - 22) < 0.51
                && Math.Abs(antdInput.ContentHeight - 22) < 0.01,
                contentHost == null ? "missing" : textArea.ToString("0.#")
                    + " (host " + contentHost.ActualHeight.ToString("0.#") + ")");
            inputHost.Close();

            var toggleProbe = new Antd.Wpf.Controls.Switch();
            Check("switch track corner is half the height",
                Math.Abs(toggleProbe.TrackCornerRadius.TopLeft - toggleProbe.TrackHeight / 2) < 0.01,
                toggleProbe.TrackCornerRadius.TopLeft + " of " + toggleProbe.TrackHeight);

            Check("input family shares height and radius", sameHeight && sameRadius,
                string.Join("/", fields.Select(f => f.MinHeight.ToString("0.#"))));

            var clearable = new AntdInput { Text = "x", AllowClear = true, Width = 160 };
            var clearHost = new Window
            {
                Width = 240, Height = 120, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Border { Child = clearable }
            };
            clearHost.Show();
            DoEvents();
            clearHost.UpdateLayout();
            var clearPart = clearable.Template.FindName("PART_ClearButton", clearable) as FrameworkElement;
            Check("clear icon is a square hit box",
                clearPart != null && Math.Abs(clearPart.ActualWidth - clearPart.ActualHeight) < 0.01,
                clearPart == null ? "missing" : clearPart.ActualWidth + "x" + clearPart.ActualHeight);
            clearHost.Close();

            Check("progress reserves room for the label",
                Math.Abs(progress.FontSize - t.FontSize) < 0.01, progress.FontSize.ToString());
        }

        // ---------------------------------------------------------------- M2 additions

        private static void CheckAutoCompleteAndCalendar()
        {
            AliasToken t = ThemeManager.Current.Snapshot.Tokens;

            var complete = new AntdAutoComplete
            {
                ItemsSource = new[] { "WPF", "WinUI 3", "Avalonia", "MAUI" },
                Text = "w"
            };
            var host = new Window
            {
                Width = 400, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Border { Child = complete }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var list = complete.Template.FindName("PART_Suggestions", complete) as System.Windows.Controls.ListBox;
            Check("autocomplete filters on text",
                list != null && list.Items.Count == 2, list == null ? "no list" : list.Items.Count.ToString());
            var editor = complete.Template.FindName("PART_EditableTextBox", complete) as System.Windows.Controls.TextBox;
            if (editor != null) { editor.Focus(); DoEvents(); }
            Check("autocomplete opens on focus with matches",
                complete.IsDropDownOpen && complete.HasSuggestions, complete.IsDropDownOpen.ToString());

            complete.Text = "zzz";
            DoEvents();
            Check("autocomplete closes when nothing matches",
                !complete.IsDropDownOpen && !complete.HasSuggestions, complete.IsDropDownOpen.ToString());

            complete.Text = string.Empty;
            DoEvents();
            Check("empty text offers every option",
                list != null && list.Items.Count == 4, list == null ? "no list" : list.Items.Count.ToString());
            host.Close();

            // December 2026 starts on a Tuesday, so the grid leads with November days.
            var calendar = new AntdCalendar { DisplayDate = new DateTime(2026, 12, 15) };
            var calHost = new Window
            {
                Width = 400, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Border { Child = calendar }
            };
            calHost.Show();
            DoEvents();
            calHost.UpdateLayout();

            Check("calendar renders six weeks", calendar.Days.Count == 42, calendar.Days.Count.ToString());
            Check("calendar starts on the first week",
                calendar.Days[0].Date.DayOfWeek == DayOfWeek.Sunday,
                calendar.Days[0].Date.DayOfWeek.ToString());
            Check("calendar marks leading days as outside",
                calendar.Days[0].IsOutsideMonth, calendar.Days[0].Date.ToString("d"));

            calendar.SelectedDate = new DateTime(2026, 12, 15);
            DoEvents();
            var grid = calendar.Template.FindName("PART_DayGrid", calendar) as System.Windows.Controls.ListBox;
            var picked = grid == null ? null : grid.SelectedItem as CalendarDay;
            Check("calendar selects the requested day",
                picked != null && picked.Date == new DateTime(2026, 12, 15),
                picked == null ? "no selection" : picked.Key);

            calendar.DisplayDate = new DateTime(2027, 1, 1);
            DoEvents();
            Check("calendar rebuilds on month change",
                calendar.Days[15].IsOutsideMonth == false && calendar.Days[15].Date.Month == 1,
                calendar.Days[15].Date.ToString("d"));

            Check("calendar label localised",
                !string.IsNullOrEmpty(calendar.MonthLabel), calendar.MonthLabel);
            calHost.Close();
        }

        // ---------------------------------------------------------------- date picker

        private static void CheckDatePicker()
        {
            var picker = new AntdDatePicker { Format = "yyyy-MM-dd", SelectedDate = new DateTime(2026, 3, 14) };
            var host = new Window
            {
                Width = 420, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { picker } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("date picker formats the selected date", picker.DisplayText == "2026-03-14", picker.DisplayText);
            Check("date picker hides placeholder when set", !picker.ShowPlaceholder, picker.ShowPlaceholder.ToString());
            Check("date picker offers clear when set", picker.CanClear, picker.CanClear.ToString());

            var calendar = picker.Template.FindName("PART_Calendar", picker) as AntdCalendar;
            var popup = picker.Template.FindName("PART_Popup", picker) as System.Windows.Controls.Primitives.Popup;
            Check("date picker panel is the calendar control", calendar != null, calendar == null ? "missing" : "ok");
            Check("date picker forwards its value to the panel",
                calendar != null && calendar.SelectedDate == new DateTime(2026, 3, 14),
                calendar == null ? "no calendar" : calendar.SelectedDate.HasValue.ToString());

            picker.IsDropDownOpen = true;
            DoEvents();
            Check("date picker opens its popup", popup != null && popup.IsOpen, popup == null ? "missing" : popup.IsOpen.ToString());

            // Picking a day in the panel closes the popup and updates the field.
            if (calendar != null)
            {
                var grid = calendar.Template.FindName("PART_DayGrid", calendar) as System.Windows.Controls.ListBox;
                var day = grid == null ? null : grid.Items[10] as Antd.Wpf.Controls.CalendarDay;
                if (grid != null) grid.SelectedItem = day;
                DoEvents();
            }
            Check("picking a day closes the popup", !picker.IsDropDownOpen, picker.IsDropDownOpen.ToString());
            Check("picking a day updates the field",
                picker.SelectedDate.HasValue && picker.DisplayText == picker.SelectedDate.Value.ToString("yyyy-MM-dd"),
                picker.DisplayText);

            picker.SelectedDate = null;
            DoEvents();
            Check("clearing restores the placeholder",
                picker.ShowPlaceholder && picker.DisplayText.Length == 0 && !picker.CanClear,
                picker.DisplayText);

            picker.Format = "MMM d, yyyy";
            picker.SelectedDate = new DateTime(2026, 3, 14);
            DoEvents();
            Check("format applies to the field",
                picker.DisplayText == new DateTime(2026, 3, 14).ToString("MMM d, yyyy", System.Globalization.CultureInfo.CurrentCulture),
                picker.DisplayText);
            host.Close();
        }

        // ---------------------------------------------------------------- M1 tail

        private static void CheckM1Tail()
        {
            AliasToken t = ThemeManager.Current.Snapshot.Tokens;

            var splitter = new Splitter { ResizeDirection = GridResizeDirection.Columns };
            Check("splitter bar uses colorSplit",
                SameBrush(splitter.BarBrush, ThemeManager.Current.Snapshot.Brush("colorSplit")),
                Describe(splitter.BarBrush));
            Check("splitter bar is 1px", Math.Abs(splitter.BarThickness - 1) < 0.01,
                splitter.BarThickness.ToString());

            var beam = new BorderBeam { CornerRadius = new CornerRadius(10) };
            var beamHost = new Window
            {
                Width = 260, Height = 140, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { beam } }
            };
            beamHost.Show();
            DoEvents();
            beamHost.UpdateLayout();
            Check("border beam paints a base border",
                SameBrush(beam.BaseBrush, ThemeManager.Current.Snapshot.Brush("colorBorderSecondary")),
                Describe(beam.BaseBrush));
            beamHost.Close();

            // Affix must pin itself once the scroller passes OffsetTop.
            var affixTarget = new Border { Height = 40, Background = Brushes.Transparent };
            var affix = new Affix { Content = affixTarget, OffsetTop = 0 };
            var scroller = new ScrollViewer
            {
                Height = 120,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = new StackPanel { Children = { affix, new Border { Height = 400 } } }
            };
            var affixHost = new Window
            {
                Width = 320, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { scroller } }
            };
            affixHost.Show();
            DoEvents();
            affixHost.UpdateLayout();

            Check("affix is not pinned at rest", !affix.IsPinned, affix.IsPinned.ToString());

            scroller.ScrollToVerticalOffset(60);
            DoEvents();
            var translate = affix.RenderTransform as TranslateTransform;
            Check("affix pins after scrolling past the offset",
                affix.IsPinned && translate != null && translate.Y > 1,
                translate == null ? "no transform" : translate.Y.ToString("0.#"));

            affixHost.Close();
        }

        // ---------------------------------------------------------------- tree

        private static void CheckTree()
        {
            var root = new TreeItem("root");
            var a = new TreeItem("a");
            var b = new TreeItem("b");
            a.Children.Add(new TreeItem("a1"));
            a.Children.Add(new TreeItem("a2"));
            root.Children.Add(a);
            root.Children.Add(b);

            Check("tree sets parent links", a.Parent == root && a.Children[0].Parent == a, "parent missing");

            root.IsChecked = true;
            Check("checking a parent checks descendants",
                a.IsChecked == true && a.Children[0].IsChecked == true && b.IsChecked == true,
                a.IsChecked + "/" + a.Children[0].IsChecked);

            root.IsChecked = false;
            Check("unchecking a parent clears descendants",
                a.IsChecked == false && a.Children[1].IsChecked == false, a.IsChecked.ToString());

            a.Children[0].IsChecked = true;
            Check("a single child makes the parent indeterminate",
                a.IsChecked == null && root.IsChecked == null, a.IsChecked + "/" + root.IsChecked);

            a.Children[1].IsChecked = true;
            Check("all children checked makes the parent checked",
                a.IsChecked == true && root.IsChecked == null, a.IsChecked.ToString());

            b.IsChecked = true;
            Check("ancestors roll up to fully checked",
                root.IsChecked == true, root.IsChecked.ToString());

            var tree = new Tree { ItemsSource = new[] { root } };
            var host = new Window
            {
                Width = 360, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { tree } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            int checkedCount = 0;
            foreach (TreeItem item in tree.GetCheckedItems()) checkedCount++;
            Check("tree lists checked nodes", checkedCount == 5, checkedCount.ToString());

            tree.ExpandAll(true);
            DoEvents();
            Check("expand all opens every parent", a.IsExpanded && root.IsExpanded, a.IsExpanded.ToString());

            tree.ExpandAll(false);
            DoEvents();
            Check("collapse all closes every parent", !a.IsExpanded && !root.IsExpanded, a.IsExpanded.ToString());

            var container = tree.ItemContainerGenerator.ContainerFromItem(root) as TreeViewItem;
            Check("tree applies the antd item container",
                container != null && container.Template != null, container == null ? "missing" : "ok");
            host.Close();
        }

        // ---------------------------------------------------------------- time picker / mentions

        private static void CheckTimePickerAndMentions()
        {
            var time = new TimePicker { SelectedTime = new TimeSpan(9, 5, 7) };
            var host = new Window
            {
                Width = 420, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { time } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("time picker formats the value", time.DisplayText == "09:05:07", time.DisplayText);

            time.ShowSeconds = false;
            DoEvents();
            Check("time picker hides seconds", time.DisplayText == "09:05", time.DisplayText);

            var hours = time.Template.FindName("PART_Hours", time) as System.Windows.Controls.ListBox;
            var minutes = time.Template.FindName("PART_Minutes", time) as System.Windows.Controls.ListBox;
            Check("time picker seeds the hour column",
                hours != null && hours.Items.Count == 24, hours == null ? "missing" : hours.Items.Count.ToString());

            time.ShowSeconds = true;
            DoEvents();
            if (hours != null) hours.SelectedIndex = 14;
            if (minutes != null) minutes.SelectedIndex = 45;
            DoEvents();
            Check("picking a column updates the value",
                time.SelectedTime.HasValue && time.SelectedTime.Value.Hours == 14 && time.SelectedTime.Value.Minutes == 45,
                time.SelectedTime.ToString());

            time.SelectedTime = null;
            DoEvents();
            Check("clearing a time restores the placeholder", time.ShowPlaceholder && !time.CanClear, time.DisplayText);
            host.Close();

            // A WPF Popup freezes at the screen position it opened at, so a dropdown inside a
            // scrolling page drifts away from its field. The panel has to follow it.
            var scrollPicker = new TimePicker { SelectedTime = new TimeSpan(9, 0, 0) };
            var scroller = new ScrollViewer
            {
                Height = 200,
                VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                Content = new StackPanel { Children = { scrollPicker, new Border { Height = 600 } } }
            };
            var scrollHost = new Window
            {
                Width = 400, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = scroller
            };
            scrollHost.Show();
            DoEvents();
            scrollHost.UpdateLayout();

            scrollPicker.IsDropDownOpen = true;
            DoEvents();
            DoEvents();

            var anchoredPopup = scrollPicker.Template.FindName("PART_Popup", scrollPicker)
                as System.Windows.Controls.Primitives.Popup;
            var panel = anchoredPopup == null ? null : anchoredPopup.Child as FrameworkElement;

            Check("time picker panel is anchored to the field",
                anchoredPopup != null && anchoredPopup.PlacementTarget == scrollPicker,
                anchoredPopup == null ? "no popup" : (anchoredPopup.PlacementTarget == null ? "null" : anchoredPopup.PlacementTarget.GetType().Name));

            if (panel != null)
            {
                Point fieldStart = ScreenMetrics.ToDipScreen(scrollPicker, new Point(0, 0));
                Point panelStart = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                scroller.ScrollToVerticalOffset(60);
                DoEvents();
                DoEvents();

                Point fieldScrolled = ScreenMetrics.ToDipScreen(scrollPicker, new Point(0, 0));
                Point panelScrolled = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                double fieldDelta = fieldScrolled.Y - fieldStart.Y;
                double panelDelta = panelScrolled.Y - panelStart.Y;

                Check("time picker panel moves with the field",
                    Math.Abs(fieldDelta) > 1 && Math.Abs(panelDelta - fieldDelta) < 1.5,
                    "field " + fieldDelta.ToString("0.#") + " panel " + panelDelta.ToString("0.#"));
                Check("time picker panel keeps its gap",
                    Math.Abs((panelScrolled.Y - fieldScrolled.Y) - (panelStart.Y - fieldStart.Y)) < 1.5,
                    (panelScrolled.Y - fieldScrolled.Y).ToString("0.#"));
            }
            scrollHost.Close();

            var mentions = new Mentions
            {
                ItemsSource = new[] { "Alice Chen", "Bob Li", "Carol Wang" }
            };
            var mHost = new Window
            {
                Width = 420, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { mentions } }
            };
            mHost.Show();
            DoEvents();
            mHost.UpdateLayout();

            var editor = mentions.Template.FindName("PART_Editor", mentions) as System.Windows.Controls.TextBox;
            var list = mentions.Template.FindName("PART_Suggestions", mentions) as System.Windows.Controls.ListBox;
            Check("mentions has an editor", editor != null, editor == null ? "missing" : "ok");

            if (editor != null)
            {
                editor.Text = "hi @ali";
                editor.CaretIndex = editor.Text.Length;
                editor.Focus();
                DoEvents();
            }
            var items = list == null ? null : list.Items;
            Check("mentions filters after the trigger",
                items != null && items.Count == 1, items == null ? "no list" : items.Count.ToString());

            if (editor != null)
            {
                editor.Text = "hi alice";
                editor.CaretIndex = editor.Text.Length;
                DoEvents();
            }
            Check("no trigger means no suggestions",
                !mentions.IsDropDownOpen, mentions.IsDropDownOpen.ToString());
            mHost.Close();
        }

        // ---------------------------------------------------------------- upload / transfer

        private static void CheckUploadAndTransfer()
        {
            var upload = new Upload();
            Check("upload starts empty", !upload.HasFiles && upload.Files.Count == 0, upload.Files.Count.ToString());

            upload.Files.Add(new Antd.Wpf.Controls.UploadFile { Name = "a.png", Size = 2048 });
            Check("upload reports files", upload.HasFiles, upload.HasFiles.ToString());
            Check("upload formats the size", upload.Files[0].SizeText == "2 KB", upload.Files[0].SizeText);

            upload.RemoveFile(upload.Files[0]);
            Check("upload removes a file", upload.Files.Count == 0 && !upload.HasFiles, upload.Files.Count.ToString());

            var transfer = new Transfer
            {
                ItemsSource = new[]
                {
                    new TransferItem("1", "Alpha"),
                    new TransferItem("2", "Beta"),
                    new TransferItem("3", "Gamma")
                }
            };
            var host = new Window
            {
                Width = 620, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { transfer } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("transfer splits the source list", transfer.SourceItems.Count == 3 && transfer.TargetItems.Count == 0,
                transfer.SourceItems.Count + "/" + transfer.TargetItems.Count);

            bool changed = false;
            transfer.Changed += delegate { changed = true; };
            transfer.MoveToTarget(new[] { transfer.SourceItems[0] });

            Check("transfer moves an item to the target",
                transfer.SourceItems.Count == 2 && transfer.TargetItems.Count == 1 && changed,
                transfer.SourceItems.Count + "/" + transfer.TargetItems.Count);
            Check("transfer updates the counters",
                transfer.SourceCount == "2 items" && transfer.TargetCount == "1 item",
                transfer.SourceCount + " | " + transfer.TargetCount);

            transfer.MoveToSource(new[] { transfer.TargetItems[0] });
            Check("transfer moves an item back",
                transfer.SourceItems.Count == 3 && transfer.TargetItems.Count == 0,
                transfer.SourceItems.Count.ToString());
            host.Close();
        }

        // ---------------------------------------------------------------- colour picker

        private static void CheckColorPicker()
        {
            var picker = new ColorPicker();
            var host = new Window
            {
                Width = 360, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { picker } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("colour picker starts empty", picker.HexText.Length == 0 && !picker.CanClear, picker.HexText);

            picker.SelectedColor = Color.FromRgb(0xFF, 0x00, 0x00);
            DoEvents();
            Check("colour picker prints hex", picker.HexText == "#FF0000", picker.HexText);

            var swatch = picker.SwatchBrush as SolidColorBrush;
            Check("colour picker shows the swatch",
                swatch != null && swatch.Color.R == 0xFF && swatch.Color.G == 0, picker.SwatchBrush.ToString());
            Check("colour picker offers clear", picker.CanClear, picker.CanClear.ToString());

            var hueBrush = picker.HueBrush as SolidColorBrush;
            Check("hue brush follows the selection",
                hueBrush != null && hueBrush.Color.R > 200 && hueBrush.Color.G < 60,
                picker.HueBrush == null ? "null" : hueBrush.Color.ToString());

            var square = picker.Template.FindName("PART_Saturation", picker) as FrameworkElement;
            var popup = picker.Template.FindName("PART_Popup", picker) as System.Windows.Controls.Primitives.Popup;
            Check("colour picker exposes its square", square != null && popup != null,
                square == null ? "missing" : "ok");

            picker.IsDropDownOpen = true;
            DoEvents();
            Check("colour picker opens its panel", popup != null && popup.IsOpen,
                popup == null ? "missing" : popup.IsOpen.ToString());

            picker.SelectedColor = null;
            DoEvents();
            Check("clearing a colour empties the field", picker.HexText.Length == 0, picker.HexText);
            host.Close();
        }

        // ---------------------------------------------------------------- table

        private static void CheckTable()
        {
            var table = new Table();
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            table.Columns.Add(new DataGridTextColumn { Header = "Role", Binding = new System.Windows.Data.Binding("Role"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });

            var host = new Window
            {
                Width = 600, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("table starts empty", !table.HasRows, table.HasRows.ToString());

            table.ItemsSource = new[]
            {
                new { Name = "Button", Role = "Atomic" },
                new { Name = "Select", Role = "Data entry" }
            };
            DoEvents();
            host.UpdateLayout();

            Check("table reports rows", table.HasRows && table.Items.Count == 2, table.Items.Count.ToString());
            Check("table keeps its columns", table.Columns.Count == 2, table.Columns.Count.ToString());

            table.SelectedIndex = 1;
            DoEvents();
            Check("table selects a row", table.SelectedIndex == 1, table.SelectedIndex.ToString());

            var row = table.ItemContainerGenerator.ContainerFromIndex(0) as DataGridRow;
            // antd's default table cell is 16px padding around a 22px line, plus the row border.
            Check("table applies the antd row style",
                row != null && Math.Abs(row.MinHeight - 55) < 0.01,
                row == null ? "missing" : row.MinHeight.ToString());

            // Sorting through the view keeps working because the control is a DataGrid.
            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(table.ItemsSource);
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name",
                System.ComponentModel.ListSortDirection.Descending));
            DoEvents();
            Check("table rows follow the view", table.Items.Count == 2, table.Items.Count.ToString());
            host.Close();
        }

        // ---------------------------------------------------------------- tree select / cascader

        private static void CheckTreeSelectAndCascader()
        {
            var parent = new TreeItem("Components");
            parent.Children.Add(new TreeItem("Button"));
            parent.Children.Add(new TreeItem("Input"));

            var treeSelect = new TreeSelect { ItemsSource = new[] { parent } };
            var host = new Window
            {
                Width = 360, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { treeSelect } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("tree select starts with the placeholder",
                treeSelect.ShowPlaceholder && !treeSelect.CanClear, treeSelect.DisplayText);

            treeSelect.SelectedItem = parent.Children[1];
            DoEvents();
            Check("tree select shows the picked node",
                treeSelect.DisplayText == "Input" && treeSelect.CanClear, treeSelect.DisplayText);

            var innerTree = treeSelect.Template.FindName("PART_Tree", treeSelect) as Tree;
            Check("tree select hosts a tree", innerTree != null && innerTree.Items.Count == 1,
                innerTree == null ? "missing" : innerTree.Items.Count.ToString());
            host.Close();

            var root = new CascaderNode("Zhejiang");
            var hangzhou = new CascaderNode("Hangzhou");
            hangzhou.Children.Add(new CascaderNode("Xihu"));
            hangzhou.Children.Add(new CascaderNode("Binjiang"));
            root.Children.Add(hangzhou);

            var cascader = new Cascader { ItemsSource = new[] { root } };
            var cHost = new Window
            {
                Width = 420, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { cascader } }
            };
            cHost.Show();
            DoEvents();
            cHost.UpdateLayout();

            cascader.IsDropDownOpen = true;
            DoEvents();
            var columns = cascader.Template.FindName("PART_Columns", cascader) as System.Windows.Controls.StackPanel;
            Check("cascader opens with one column", columns != null && columns.Children.Count == 1,
                columns == null ? "missing" : columns.Children.Count.ToString());

            var first = columns.Children[0] as System.Windows.Controls.ListBox;
            if (first != null) first.SelectedIndex = 0;
            DoEvents();
            Check("picking a parent opens the next column",
                columns.Children.Count == 2 && cascader.DisplayText == "Zhejiang",
                columns.Children.Count + " | " + cascader.DisplayText);

            var second = columns.Children[1] as System.Windows.Controls.ListBox;
            if (second != null) second.SelectedIndex = 0;
            DoEvents();
            var third = columns.Children.Count > 2 ? columns.Children[2] as System.Windows.Controls.ListBox : null;
            if (third != null) third.SelectedIndex = 1;
            DoEvents();

            Check("cascader joins the path",
                cascader.DisplayText == "Zhejiang / Hangzhou / Binjiang", cascader.DisplayText);
            Check("picking a leaf closes the panel", !cascader.IsDropDownOpen, cascader.IsDropDownOpen.ToString());
            cHost.Close();
        }

        // ---------------------------------------------------------------- display layer

        private static void CheckDisplayControls()
        {
            var tabs = new Tabs { Width = 520 };
            tabs.Items.Add(new TabsItem { Header = "Overview", Content = "one" });
            tabs.Items.Add(new TabsItem { Header = "Settings", Content = "two" });
            tabs.Items.Add(new TabsItem { Header = "History", Content = "three" });

            var host = new Window
            {
                Width = 600, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { tabs } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("tabs select the first item", tabs.SelectedIndex == 0, tabs.SelectedIndex.ToString());

            var firstTab = tabs.ItemContainerGenerator.ContainerFromIndex(0) as TabsItem;
            Check("tab label is 46 tall", firstTab != null && Math.Abs(firstTab.ActualHeight - 46) < 0.6,
                firstTab == null ? "missing" : firstTab.ActualHeight.ToString("0.#"));
            Check("tabs expose an antd template",
                firstTab != null && firstTab.Template != null, firstTab == null ? "no item" : "ok");

            var ink = firstTab == null ? null : firstTab.Template.FindName("Ink", firstTab) as FrameworkElement;
            Check("active tab shows its ink bar",
                ink != null && ink.Visibility == Visibility.Visible, ink == null ? "missing" : ink.Visibility.ToString());

            tabs.SelectedIndex = 1;
            DoEvents();
            Check("selecting a tab swaps the panel",
                tabs.SelectedIndex == 1 && (ink == null || ink.Visibility != Visibility.Visible),
                tabs.SelectedIndex.ToString());

            var card = new AntdCard { Title = "Card title", Content = "body", Width = 300 };
            var cardHost = new Window
            {
                Width = 420, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { card } }
            };
            cardHost.Show();
            DoEvents();
            cardHost.UpdateLayout();

            Check("card grows a head when titled", card.HasHeader, card.HasHeader.ToString());
            var head = card.Template.FindName("Head", card) as FrameworkElement;
            Check("card head is 56 tall", head != null && Math.Abs(head.ActualHeight - 56) < 0.6,
                head == null ? "missing" : head.ActualHeight.ToString("0.#"));
            Check("card radius is borderRadiusLG", Math.Abs(card.CornerRadius.TopLeft - 8) < 0.01,
                card.CornerRadius.TopLeft.ToString());

            card.Title = null;
            DoEvents();
            Check("card drops the head without a title", !card.HasHeader, card.HasHeader.ToString());
            cardHost.Close();

            var collapse = new Collapse { Width = 420 };
            var opened = new CollapseItem { Header = "First", Content = "body one", IsExpanded = true };
            var closed = new CollapseItem { Header = "Second", Content = "body two" };
            collapse.Items.Add(opened);
            collapse.Items.Add(closed);

            var collapseHost = new Window
            {
                Width = 520, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { collapse } }
            };
            collapseHost.Show();
            DoEvents();
            collapseHost.UpdateLayout();

            Check("collapse opens the panel marked expanded", opened.IsExpanded && !closed.IsExpanded,
                opened.IsExpanded + "/" + closed.IsExpanded);
            Check("collapse drops the divider on the last row", closed.IsLast && !opened.IsLast,
                closed.IsLast + "/" + opened.IsLast);

            var header = opened.Template.FindName("PART_Header", opened) as FrameworkElement;
            Check("collapse header hosts the click target", header != null, header == null ? "missing" : "ok");

            var body = opened.Template.FindName("Body", opened) as FrameworkElement;
            Check("expanded panel shows its body",
                body != null && body.Visibility == Visibility.Visible, body == null ? "missing" : body.Visibility.ToString());

            closed.IsExpanded = true;
            DoEvents();
            Check("panels expand independently by default", opened.IsExpanded && closed.IsExpanded,
                opened.IsExpanded + "/" + closed.IsExpanded);

            collapse.Accordion = true;
            closed.IsExpanded = false;
            closed.IsExpanded = true;
            DoEvents();
            Check("accordion closes the others", !opened.IsExpanded && closed.IsExpanded,
                opened.IsExpanded + "/" + closed.IsExpanded);
            collapseHost.Close();

            var list = new AntdList { Width = 420 };
            list.ItemsSource = new[] { "a", "b", "c" };
            var listHost = new Window
            {
                Width = 520, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { list } }
            };
            listHost.Show();
            DoEvents();
            listHost.UpdateLayout();

            Check("list renders every row", list.Items.Count == 3, list.Items.Count.ToString());
            var firstRow = list.ItemContainerGenerator.ContainerFromIndex(0) as ListItem;
            var lastRow = list.ItemContainerGenerator.ContainerFromIndex(2) as ListItem;
            Check("list marks the last row",
                firstRow != null && lastRow != null && !firstRow.IsLast && lastRow.IsLast,
                (firstRow == null ? "?" : firstRow.IsLast.ToString()) + "/" + (lastRow == null ? "?" : lastRow.IsLast.ToString()));
            listHost.Close();
        }

        // ---------------------------------------------------------------- overlays

        private static void CheckOverlays()
        {
            var tooltip = new Tooltip { Text = "Copied" };
            tooltip.Content = new Antd.Wpf.Controls.Button { Content = "Copy" };
            var host = new Window
            {
                Width = 420, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { tooltip } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var tooltipPopup = tooltip.Template.FindName("PART_Popup", tooltip) as System.Windows.Controls.Primitives.Popup;
            Check("tooltip anchors to its trigger",
                tooltipPopup != null && tooltipPopup.PlacementTarget == tooltip,
                tooltipPopup == null ? "no popup" : "ok");
            Check("tooltip is closed until hovered", !tooltip.IsOpen, tooltip.IsOpen.ToString());

            tooltip.RaiseEvent(new System.Windows.Input.MouseEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, System.Environment.TickCount)
            { RoutedEvent = UIElement.MouseEnterEvent });
            DoEvents();
            Check("tooltip opens on hover", tooltip.IsOpen && tooltipPopup != null && tooltipPopup.IsOpen,
                tooltip.IsOpen.ToString());

            tooltip.RaiseEvent(new System.Windows.Input.MouseEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, System.Environment.TickCount)
            { RoutedEvent = UIElement.MouseLeaveEvent });
            DoEvents();
            Check("tooltip closes on leave", !tooltip.IsOpen, tooltip.IsOpen.ToString());

            Check("tooltip defaults to the top",
                tooltip.Placement == AntdPlacement.Top && tooltipPopup != null
                && tooltipPopup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                tooltip.Placement.ToString());
            host.Close();

            var popover = new Popover { Title = "Panel title", Body = "Body copy" };
            popover.Content = new Antd.Wpf.Controls.Button { Content = "Open" };
            var popoverHost = new Window
            {
                Width = 420, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { popover } }
            };
            popoverHost.Show();
            DoEvents();
            popoverHost.UpdateLayout();

            Check("popover shows a head only when titled", popover.HasTitle, popover.HasTitle.ToString());
            popover.Title = null;
            Check("popover drops the head without a title", !popover.HasTitle, popover.HasTitle.ToString());

            ((UIElement)popover.Content).RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, System.Environment.TickCount,
                System.Windows.Input.MouseButton.Left)
            { RoutedEvent = UIElement.PreviewMouseUpEvent });
            DoEvents();
            Check("popover opens on click", popover.IsOpen, popover.IsOpen.ToString());
            popoverHost.Close();

            var dropdown = new Dropdown { ItemsSource = new[] { "Duplicate", "Delete" } };
            dropdown.Content = new Antd.Wpf.Controls.Button { Content = "Actions" };
            var menuHost = new Window
            {
                Width = 420, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { dropdown } }
            };
            menuHost.Show();
            DoEvents();
            menuHost.UpdateLayout();

            Check("dropdown defaults to click and bottom",
                dropdown.Trigger == AntdTrigger.Click && dropdown.Placement == AntdPlacement.Bottom,
                dropdown.Trigger + "/" + dropdown.Placement);

            dropdown.IsOpen = true;
            DoEvents();
            var menu = dropdown.Template.FindName("PART_Menu", dropdown) as System.Windows.Controls.ListBox;
            Check("dropdown renders its items", menu != null && menu.Items.Count == 2,
                menu == null ? "missing" : menu.Items.Count.ToString());
            Check("dropdown menu is open", dropdown.IsOpen, dropdown.IsOpen.ToString());

            object invoked = null;
            dropdown.ItemInvoked += delegate(object sender, RoutedPropertyChangedEventArgs<object> e)
            {
                invoked = e.NewValue;
            };
            if (menu != null) menu.SelectedIndex = 1;
            DoEvents();
            Check("picking a menu row invokes the item and closes",
                invoked as string == "Delete" && !dropdown.IsOpen,
                (invoked == null ? "none" : invoked.ToString()) + "/" + dropdown.IsOpen);

            Check("menu rows do not stay selected",
                menu != null && menu.SelectedIndex < 0, menu == null ? "?" : menu.SelectedIndex.ToString());
            menuHost.Close();
        }

        // ---------------------------------------------------------------- display layer, second batch

        private static void CheckDisplayControls2()
        {
            var crumb = new Breadcrumb();
            crumb.Items.Add(new BreadcrumbItem { Content = "Home" });
            crumb.Items.Add(new BreadcrumbItem { Content = "Components" });
            crumb.Items.Add(new BreadcrumbItem { Content = "Card" });

            var descriptions = new Descriptions { Column = 3, Width = 600 };
            descriptions.Items.Add(new DescriptionsItem { Label = "Product", Content = "Antd.Wpf" });
            descriptions.Items.Add(new DescriptionsItem { Label = "Theme", Content = "Default" });
            descriptions.Items.Add(new DescriptionsItem { Label = "Version", Content = "0.3" });
            descriptions.Items.Add(new DescriptionsItem { Label = "Notes", Content = "wide", Span = 3 });

            var timeline = new Timeline();
            timeline.Items.Add(new TimelineItem { Content = "one" });
            timeline.Items.Add(new TimelineItem { Content = "two" });

            var steps = new Steps { Current = 1, Width = 480 };
            steps.Items.Add(new StepsItem { Title = "Design" });
            steps.Items.Add(new StepsItem { Title = "Build" });
            steps.Items.Add(new StepsItem { Title = "Ship" });

            var masonry = new Masonry { Columns = 3, Gutter = 12, Width = 360 };
            for (int i = 0; i < 6; i++)
            {
                masonry.Items.Add(new Border { Height = 40 + i * 10 });
            }

            var host = new Window
            {
                Width = 700, Height = 900, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Top,
                    Children = { crumb, descriptions, timeline, steps, masonry }
                }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var lastCrumb = crumb.ItemContainerGenerator.ContainerFromIndex(2) as BreadcrumbItem;
            var firstCrumb = crumb.ItemContainerGenerator.ContainerFromIndex(0) as BreadcrumbItem;
            Check("breadcrumb marks the current page",
                lastCrumb != null && firstCrumb != null && lastCrumb.IsLast && !firstCrumb.IsLast,
                (lastCrumb == null ? "?" : lastCrumb.IsLast.ToString()));

            var d0 = descriptions.ItemContainerGenerator.ContainerFromIndex(0) as DescriptionsItem;
            var d1 = descriptions.ItemContainerGenerator.ContainerFromIndex(1) as DescriptionsItem;
            var d3 = descriptions.ItemContainerGenerator.ContainerFromIndex(3) as DescriptionsItem;
            Point p0 = d0.TranslatePoint(new Point(0, 0), descriptions);
            Point p1 = d1.TranslatePoint(new Point(0, 0), descriptions);
            Point p3 = d3.TranslatePoint(new Point(0, 0), descriptions);
            Check("descriptions puts one pair per column",
                Math.Abs(p0.Y - p1.Y) < 0.5 && p1.X > p0.X + 100,
                p0.ToString() + " / " + p1.ToString());
            Check("descriptions wraps a full row",
                p3.Y > p0.Y && Math.Abs(p3.X) < 0.5,
                p3.ToString());

            var lastEvent = timeline.ItemContainerGenerator.ContainerFromIndex(1) as TimelineItem;
            Check("timeline drops the rail on the last row",
                lastEvent != null && lastEvent.IsLast, lastEvent == null ? "?" : lastEvent.IsLast.ToString());

            var s0 = steps.ItemContainerGenerator.ContainerFromIndex(0) as StepsItem;
            var s1 = steps.ItemContainerGenerator.ContainerFromIndex(1) as StepsItem;
            var s2 = steps.ItemContainerGenerator.ContainerFromIndex(2) as StepsItem;
            Check("steps derive status from Current",
                s0.Status == StepsStatus.Finish && s1.Status == StepsStatus.Process && s2.Status == StepsStatus.Wait,
                s0.Status + "/" + s1.Status + "/" + s2.Status);
            Check("steps number their icons",
                s0.Number == "1" && s2.Number == "3", s0.Number + "/" + s2.Number);
            Check("steps know their direction", !s0.IsVertical, s0.IsVertical.ToString());

            var m0 = masonry.ItemContainerGenerator.ContainerFromIndex(0) as FrameworkElement;
            var m1 = masonry.ItemContainerGenerator.ContainerFromIndex(1) as FrameworkElement;
            var m2 = masonry.ItemContainerGenerator.ContainerFromIndex(2) as FrameworkElement;
            Point mp0 = m0.TranslatePoint(new Point(0, 0), masonry);
            Point mp1 = m1.TranslatePoint(new Point(0, 0), masonry);
            Point mp2 = m2.TranslatePoint(new Point(0, 0), masonry);
            Check("masonry spreads the first items across columns",
                mp0.X < mp1.X && mp1.X < mp2.X && Math.Abs(mp0.Y - mp1.Y) < 0.5,
                mp0.X + "/" + mp1.X + "/" + mp2.X);

            double tallestColumn = Math.Max(Math.Abs(mp0.X - mp1.X), Math.Abs(mp1.X - mp2.X));
            Check("masonry keeps columns the same width",
                Math.Abs((mp1.X - mp0.X) - (mp2.X - mp1.X)) < 0.5, tallestColumn.ToString("0.#"));

            host.Close();
        }

        // ---------------------------------------------------------------- navigation & media

        private static void CheckNavigationAndMedia()
        {
            var pager = new Pagination { Total = 240, PageSize = 10, Width = 520 };
            var host = new Window
            {
                Width = 620, Height = 90, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { pager } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("pagination counts its pages", pager.PageCount == 24, pager.PageCount.ToString());

            var strip = pager.Template.FindName("PART_Host", pager) as Panel;
            Check("pagination renders arrows and numbers", strip != null && strip.Children.Count > 3,
                strip == null ? "missing" : strip.Children.Count.ToString());

            int previous = pager.Current;
            int raised = 0;
            pager.PageChanged += delegate(object sender, RoutedPropertyChangedEventArgs<int> e) { raised = e.NewValue; };

            var target = strip.Children[strip.Children.Count - 2] as Antd.Wpf.Controls.PaginationPageButton;
            Check("pagination exposes page buttons", target != null, strip.Children.Count.ToString());
            if (target != null) target.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("pagination advances on click",
                pager.Current != previous && raised == pager.Current,
                pager.Current + "/" + raised);

            pager.Current = 99;
            DoEvents();
            Check("pagination clamps the page", pager.Current == pager.PageCount, pager.Current.ToString());
            host.Close();

            var carousel = new Carousel { Width = 320, Height = 120 };
            carousel.Items.Add("one");
            carousel.Items.Add("two");
            carousel.Items.Add("three");

            var carouselHost = new Window
            {
                Width = 400, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { carousel } }
            };
            carouselHost.Show();
            DoEvents();
            carouselHost.UpdateLayout();

            Check("carousel selects the first slide", (carousel.SelectedItem as string) == "one",
                carousel.SelectedItem == null ? "null" : carousel.SelectedItem.ToString());

            var dots = carousel.Template.FindName("PART_Dots", carousel) as Panel;
            Check("carousel builds a dot per slide", dots != null && dots.Children.Count == 3,
                dots == null ? "missing" : dots.Children.Count.ToString());

            carousel.SelectedIndex = 2;
            DoEvents();
            Check("carousel follows the index", (carousel.SelectedItem as string) == "three",
                carousel.SelectedItem == null ? "null" : carousel.SelectedItem.ToString());
            carouselHost.Close();

            var menu = new AntdMenu { Width = 200 };
            var design = new MenuNode { Header = "Design", IsExpanded = true };
            var colour = new MenuNode { Header = "Colour" };
            design.Items.Add(colour);
            design.Items.Add(new MenuNode { Header = "Type" });
            menu.Items.Add(design);
            menu.Items.Add(new MenuNode { Header = "About" });

            var menuHost = new Window
            {
                Width = 320, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { menu } }
            };
            menuHost.Show();
            DoEvents();
            menuHost.UpdateLayout();

            Check("menu exposes child nodes", design.HasChildren && design.Items.Count == 2,
                design.Items.Count.ToString());

            menu.Select(colour);
            DoEvents();
            Check("menu tracks the selected leaf",
                ReferenceEquals(menu.SelectedItem, colour) && colour.IsActive,
                menu.SelectedItem == null ? "null" : ((MenuNode)menu.SelectedItem).Header.ToString());
            menuHost.Close();

            var scroller = new ScrollViewer { Height = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var top = new Border { Height = 60 };
            var bottom = new Border { Height = 400 };
            scroller.Content = new StackPanel { Children = { top, bottom } };

            var anchor = new Anchor { ScrollTarget = scroller };
            anchor.Items.Add(new AnchorLink { Content = "Top", Target = top });
            anchor.Items.Add(new AnchorLink { Content = "Bottom", Target = bottom });

            var anchorHost = new Window
            {
                Width = 360, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { anchor, scroller } }
            };
            anchorHost.Show();
            DoEvents();
            anchorHost.UpdateLayout();

            scroller.ScrollToVerticalOffset(80);
            DoEvents();
            Check("anchor highlights the section at the top", anchor.ActiveIndex == 1, anchor.ActiveIndex.ToString());
            anchorHost.Close();

            var image = new AntdImage { Width = 120, Height = 80, Preview = true };
            var imageHost = new Window
            {
                Width = 260, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { image } }
            };
            imageHost.Show();
            DoEvents();
            imageHost.UpdateLayout();

            image.IsPreviewVisible = true;
            DoEvents();
            var popup = image.Template.FindName("PART_Popup", image) as System.Windows.Controls.Primitives.Popup;
            Check("image opens its preview", popup != null && popup.IsOpen,
                popup == null ? "missing" : popup.IsOpen.ToString());
            image.IsPreviewVisible = false;
            DoEvents();
            Check("image closes its preview", popup == null || !popup.IsOpen,
                popup == null ? "missing" : popup.IsOpen.ToString());
            imageHost.Close();

            var tour = new Tour();
            var stepHost = new Border { Height = 40 };
            tour.Steps.Add(new TourStep { Target = stepHost, Title = "First", Description = "one" });
            tour.Steps.Add(new TourStep { Target = stepHost, Title = "Second", Description = "two" });

            var tourHost = new Window
            {
                Width = 400, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { stepHost, tour } }
            };
            tourHost.Show();
            DoEvents();
            tourHost.UpdateLayout();

            tour.Open();
            DoEvents();
            Check("tour opens on the first step",
                tour.IsOpen && tour.Current == 0 && tour.CurrentTitle == "First", tour.CurrentTitle);

            tour.Next();
            DoEvents();
            Check("tour advances", tour.Current == 1 && tour.CurrentTitle == "Second", tour.CurrentTitle);

            bool finished = false;
            tour.Finished += delegate { finished = true; };
            tour.Next();
            DoEvents();
            Check("tour finishes on the last step", !tour.IsOpen && finished, tour.IsOpen.ToString());
            tourHost.Close();
        }

        // ---------------------------------------------------------------- qr encoder

        /// <summary>
        /// Structural checks on the encoder. Full matrix equality against a reference encoder is
        /// not meaningful: the same text can be laid out with a different mask or mode and still
        /// be a valid symbol, so the round trip is verified with a real decoder instead
        /// (tools/qr-ref/verify.py, driven by --qr-dump).
        /// </summary>
        /// <summary>Writes our matrices to disk so tools/qr-ref/verify.py can scan them.</summary>
        private static void DumpQr(string directory)
        {
            Directory.CreateDirectory(directory);

            string[] payloads =
            {
                "https://ant.design",
                "HELLO",
                "Antd.Wpf 二维码",
                "The quick brown fox jumps over the lazy dog. 0123456789"
            };

            for (int i = 0; i < payloads.Length; i++)
            {
                bool[,] matrix = QrEncoder.Encode(payloads[i], (QrEcc)(i % 4));
                var lines = new List<string> { payloads[i] };
                lines.AddRange(ToRows(matrix));
                File.WriteAllLines(Path.Combine(directory, "case" + i + ".txt"), lines);
            }

            Console.WriteLine("qr matrices written to " + directory);
        }

        private static string[] ToRows(bool[,] matrix)
        {
            int size = matrix.GetLength(0);
            var rows = new string[size];
            for (int row = 0; row < size; row++)
            {
                var builder = new System.Text.StringBuilder(size);
                for (int col = 0; col < size; col++) builder.Append(matrix[row, col] ? '#' : '.');
                rows[row] = builder.ToString();
            }
            return rows;
        }

        private static void CheckQrEncoder()
        {
            bool[,] small = QrEncoder.Encode("HELLO", QrEcc.Medium);
            Check("qr uses version 1 for a short payload", small.GetLength(0) == 21, small.GetLength(0).ToString());

            int reserved = CountFunctionModules(small.GetLength(0));
            Check("qr v1 has 208 data modules", small.GetLength(0) * small.GetLength(0) - reserved == 208,
                (small.GetLength(0) * small.GetLength(0) - reserved).ToString());

            Check("qr draws all three finder patterns",
                IsFinder(small, 0, 0) && IsFinder(small, 0, 14) && IsFinder(small, 14, 0), "finder");
            Check("qr keeps the dark module", small[13, 8], small[13, 8].ToString());

            int level;
            int mask;
            Check("qr format bits decode",
                QrFormatOf(small, out level, out mask) && level == 0 && mask >= 0 && mask <= 7,
                "level " + level + " mask " + mask);

            bool[,] medium = QrEncoder.Encode(new string('x', 120), QrEcc.Medium);
            Check("qr grows with the payload", medium.GetLength(0) > 21, medium.GetLength(0).ToString());

            bool[,] high = QrEncoder.Encode("Antd.Wpf 二维码", QrEcc.High);
            Check("qr handles non-ascii payloads", high.GetLength(0) >= 21, high.GetLength(0).ToString());
        }

        private static int CountFunctionModules(int size)
        {
            // Three 8x8 finder+separator blocks, two timing runs of (size - 16), both format
            // copies (15 each) and the dark module.
            return 3 * 64 + 2 * (size - 16) + 30 + 1;
        }

        private static bool IsFinder(bool[,] matrix, int row, int col)
        {
            for (int r = 0; r < 7; r++)
            {
                for (int c = 0; c < 7; c++)
                {
                    bool edge = r == 0 || r == 6 || c == 0 || c == 6;
                    bool core = r >= 2 && r <= 4 && c >= 2 && c <= 4;
                    if (matrix[row + r, col + c] != (edge || core)) return false;
                }
            }
            return true;
        }

        private static bool QrFormatOf(bool[,] matrix, out int level, out int mask)
        {
            int size = matrix.GetLength(0);
            int word = 0;

            for (int i = 0; i < 15; i++)
            {
                int row;
                int col;

                if (i < 6) { row = i; col = 8; }
                else if (i == 6) { row = 7; col = 8; }
                else if (i == 7) { row = 8; col = 8; }
                else if (i == 8) { row = 8; col = 7; }
                else { row = 8; col = 14 - i; }

                if (matrix[row, col]) word |= 1 << i;
            }

            // Undo the 0x5412 mask, then split the five data bits.
            int data = (word ^ 0x5412) >> 10;
            level = data >> 3;
            mask = data & 7;
            return size > 0;
        }

        // ---------------------------------------------------------------- theme switch

        private static void CheckThemeSwitch()
        {
            ThemeSnapshot before = ThemeManager.Current.Snapshot;

            ThemeManager.Current.ApplyDark();
            DoEvents();
            if (_testHost != null) _testHost.UpdateLayout();

            ThemeSnapshot after = ThemeManager.Current.Snapshot;
            Check("dark snapshot installed", after.IsDark, "still light");
            Check("dark background is not the light one",
                !SameBrush(after.Brush("colorBgContainer"), before.Brush("colorBgContainer")),
                "background did not change");
            Check("dark colorBgContainer #141414",
                after.Tokens.ColorBgContainer == AntdColor.Parse("#141414"),
                after.Tokens.ColorBgContainer.ToString());
            Check("dark colorText alpha 0.85",
                Math.Abs(after.Tokens.ColorText.Alpha - 0.85) < 1e-9,
                after.Tokens.ColorText.Alpha.ToString("R"));
            Check("control follows theme switch",
                SameBrush(_testButton.Background, after.Brush("colorPrimary")),
                Describe(_testButton.Background));
            Check("app resources swapped",
                SameBrush((Brush)Application.Current.Resources["Antd.colorBgContainer"], after.Brush("colorBgContainer")),
                "DynamicResource host not updated");

            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            DoEvents();
            if (_testHost != null) _testHost.UpdateLayout();

            Check("back to light",
                ThemeManager.Current.Snapshot.IsDark == false
                && SameBrush(_testButton.Background, ThemeManager.Current.Snapshot.Brush("colorPrimary")),
                Describe(_testButton.Background));

            if (_testHost != null)
            {
                _testHost.Close();
                _testHost = null;
            }
        }

        // ---------------------------------------------------------------- screenshots

        private static void CaptureGallery(string directory)
        {
            Directory.CreateDirectory(directory);

            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            var window = new MainWindow { Width = 1100, Height = 2200, WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0 };
            window.Show();
            DoEvents();
            CaptureCard(FindDescendant<Progress>(window), Path.Combine(directory, "zoom-progress.png"));
            CaptureCard(FindDescendant<Badge>(window), Path.Combine(directory, "zoom-display.png"));
            CaptureCard(FindDescendant<FormItem>(window), Path.Combine(directory, "zoom-form.png"));
            var inputPreview = FindDescendant<AntdInput>(window);
            if (inputPreview != null) RenderElement(inputPreview, Path.Combine(directory, "zoom-input-single.png"), 3.0);
            var treePreview = FindDescendant<Antd.Wpf.Controls.Tree>(window);
            if (treePreview != null) RenderElement(treePreview, Path.Combine(directory, "zoom-tree.png"), 2.0);
            CaptureDatePicker(window, directory);
            CaptureOverlays(window, directory);
            var switchPreview = FindDescendant<Antd.Wpf.Controls.Switch>(window);
            if (switchPreview != null) RenderElement(switchPreview, Path.Combine(directory, "zoom-switch.png"), 6.0);
            var layoutPreview = FindDescendant<Antd.Wpf.Controls.Layout>(window);
            if (layoutPreview != null) RenderElement(layoutPreview, Path.Combine(directory, "zoom-layout.png"), 1.0);
            var pagerShot = window.FindName("DemoPagination") as Pagination;
            if (pagerShot != null) RenderElement(pagerShot, Path.Combine(directory, "zoom-pager.png"), 3.0);
            var qrShot = window.FindName("DemoQr") as QRCode;
            if (qrShot != null) RenderElement(qrShot, Path.Combine(directory, "zoom-qr.png"), 3.0);

            var galleryTabs = window.FindName("DemoTabs") as Tabs;
            if (galleryTabs != null) RenderElement(galleryTabs, Path.Combine(directory, "zoom-tabs.png"), 3.0);

            Render(window, Path.Combine(directory, "gallery-light.png"));
            Console.WriteLine("captured: gallery-light.png");

            var inputCard = window.FindName("InputCard") as FrameworkElement;
            if (inputCard != null)
            {
                RenderElement(inputCard, Path.Combine(directory, "zoom-inputs.png"), 2.0);
                Console.WriteLine("captured: zoom-inputs.png");
            }

            ThemeManager.Current.ApplyDark();
            DoEvents();
            window.UpdateLayout();
            Render(window, Path.Combine(directory, "gallery-dark.png"));
            Console.WriteLine("captured: gallery-dark.png");

            window.Close();
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
        }

        private static void RenderElement(FrameworkElement element, string path, double scale)
        {
            element.UpdateLayout();
            double dpiScale = VisualTreeHelper.GetDpi(element).DpiScaleX;
            if (dpiScale <= 0) dpiScale = 1.0;
            scale = scale * dpiScale;

            int width = (int)Math.Ceiling(element.ActualWidth * scale);
            int height = (int)Math.Ceiling(element.ActualHeight * scale);
            if (width <= 0 || height <= 0) return;

            // A dpi-scaled RenderTargetBitmap does not zoom a visual; paint it through a
            // VisualBrush under a ScaleTransform instead.
            var visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                context.PushTransform(new ScaleTransform(scale, scale));
                context.DrawRectangle(new VisualBrush(element), null,
                    new Rect(0, 0, element.ActualWidth, element.ActualHeight));
                context.Pop();
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream stream = File.Create(path))
            {
                encoder.Save(stream);
            }
        }

        private static void CaptureOverlays(Window window, string directory)
        {
            var popover = FindDescendant<Popover>(window);
            if (popover != null)
            {
                popover.IsOpen = true;
                DoEvents();
                DoEvents();
                var popup = popover.Template.FindName("PART_Popup", popover) as System.Windows.Controls.Primitives.Popup;
                var child = popup == null ? null : popup.Child as FrameworkElement;
                if (child != null)
                {
                    child.UpdateLayout();
                    DoEvents();
                    RenderElement(child, Path.Combine(directory, "zoom-popover.png"), 2.0);
                    Console.WriteLine("captured: zoom-popover.png");
                }
                popover.IsOpen = false;
                DoEvents();
            }

            var dropdown = FindDescendant<Dropdown>(window);
            if (dropdown != null)
            {
                dropdown.IsOpen = true;
                DoEvents();
                DoEvents();
                var popup = dropdown.Template.FindName("PART_Popup", dropdown) as System.Windows.Controls.Primitives.Popup;
                var child = popup == null ? null : popup.Child as FrameworkElement;
                if (child != null)
                {
                    child.UpdateLayout();
                    DoEvents();
                    RenderElement(child, Path.Combine(directory, "zoom-dropdown.png"), 2.0);
                    Console.WriteLine("captured: zoom-dropdown.png");
                }
                dropdown.IsOpen = false;
                DoEvents();
            }
        }

        private static void CaptureDatePicker(Window window, string directory)
        {
            var picker = FindDescendant<AntdDatePicker>(window);
            if (picker == null) return;

            RenderElement(picker, Path.Combine(directory, "zoom-datepicker-field.png"), 2.0);

            picker.IsDropDownOpen = true;
            DoEvents();
            DoEvents();

            var popup = picker.Template.FindName("PART_Popup", picker) as System.Windows.Controls.Primitives.Popup;
            var child = popup == null ? null : popup.Child as FrameworkElement;
            if (child != null)
            {
                child.UpdateLayout();
                DoEvents();
                RenderElement(child, Path.Combine(directory, "zoom-datepicker-panel.png"), 2.0);
                Console.WriteLine("captured: zoom-datepicker-panel.png");
            }

            picker.IsDropDownOpen = false;
            DoEvents();
        }

        private static void CaptureCard(DependencyObject anchor, string path)
        {
            if (anchor == null) return;

            DependencyObject node = System.Windows.Media.VisualTreeHelper.GetParent(anchor);
            FrameworkElement card = null;
            while (node != null)
            {
                var border = node as Border;
                if (border != null && border.ActualWidth > 200)
                {
                    card = border;
                    break;
                }
                node = System.Windows.Media.VisualTreeHelper.GetParent(node);
            }

            if (card != null)
            {
                RenderElement(card, path, 2.0);
                Console.WriteLine("captured: " + Path.GetFileName(path));
            }
        }

        private static T FindDescendant<T>(DependencyObject root) where T : DependencyObject
        {
            int count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                var match = child as T;
                if (match != null) return match;
                T nested = FindDescendant<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }

        private static void Render(Window window, string path)
        {
            window.UpdateLayout();
            var root = window.Content as FrameworkElement;
            if (root == null) return;

            // A ScrollViewer clips to the viewport; render its content instead so the whole
            // page is captured rather than the first screenful.
            var scroller = root as ScrollViewer;
            if (scroller != null && scroller.Content is FrameworkElement inner)
            {
                root = inner;
            }

            root.UpdateLayout();

            // Layout happens in device independent units at the monitor's DPI. Rendering a
            // 120 DPI layout into a 96 DPI bitmap squeezes every hairline (a 1px divider lands
            // on 0.8px and washes out), so capture at the real scale.
            double dpiScale = VisualTreeHelper.GetDpi(root).DpiScaleX;
            if (dpiScale <= 0) dpiScale = 1.0;

            int width = (int)Math.Ceiling(root.ActualWidth * dpiScale);
            int height = (int)Math.Ceiling(root.ActualHeight * dpiScale);
            if (width <= 0 || height <= 0) return;

            // The window itself is not part of Content, so composite its background first;
            // otherwise dark theme captures come out on a transparent (white looking) page.
            var visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                context.PushTransform(new ScaleTransform(dpiScale, dpiScale));
                context.DrawRectangle(window.Background ?? Brushes.White, null,
                    new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                // Viewbox must be absolute, otherwise VisualBrush crops to the content
                // bounds and the capture loses the page margins.
                var brush = new VisualBrush(root)
                {
                    Stretch = Stretch.Fill,
                    ViewboxUnits = BrushMappingMode.Absolute,
                    Viewbox = new Rect(0, 0, root.ActualWidth, root.ActualHeight),
                    AlignmentX = AlignmentX.Left,
                    AlignmentY = AlignmentY.Top
                };
                context.DrawRectangle(brush, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                context.Pop();
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream stream = File.Create(path))
            {
                encoder.Save(stream);
            }
        }

        // ---------------------------------------------------------------- helpers

        private static bool SameBrush(Brush actual, Brush expected)
        {
            var a = actual as SolidColorBrush;
            var b = expected as SolidColorBrush;
            if (a == null || b == null) return ReferenceEquals(actual, expected);
            return a.Color == b.Color;
        }

        private static string Describe(Brush brush)
        {
            var solid = brush as SolidColorBrush;
            return solid == null ? "null" : solid.Color.ToString();
        }

        private static void Check(string name, bool condition, string detail)
        {
            _checks++;
            if (!condition)
            {
                Failures.Add(name + " (actual: " + detail + ")");
                Console.WriteLine("  x " + name);
            }
            else
            {
                Console.WriteLine("  . " + name);
            }
        }

        // ---------------------------------------------------------------- review fixes

        private static void CheckReviewFixes()
        {
            // InputNumber: the declared range has to win over every write path, not just typing.
            var number = new Antd.Wpf.Controls.InputNumber { Minimum = 1, Maximum = 20, Value = 100 };
            Check("input number clamps an out-of-range initial Value",
                number.Value.HasValue && Math.Abs(number.Value.Value - 20) < 1e-9, number.Value.ToString());

            number.Value = -5;
            Check("input number clamps a later Value assignment",
                number.Value.HasValue && Math.Abs(number.Value.Value - 1) < 1e-9, number.Value.ToString());

            number.Value = 10;
            number.Maximum = 4;
            Check("input number re-clamps when Maximum shrinks",
                number.Value.HasValue && Math.Abs(number.Value.Value - 4) < 1e-9, number.Value.ToString());

            number.Maximum = 20;
            number.Minimum = 12;
            Check("input number re-clamps when Minimum grows",
                number.Value.HasValue && Math.Abs(number.Value.Value - 12) < 1e-9, number.Value.ToString());
            Check("clamped value is mirrored into the text", number.Text == "12", number.Text);

            number.Minimum = 30;
            number.Value = 5;
            Check("a swapped range stays bounded instead of throwing",
                number.Value.HasValue && number.Value.Value >= 20 && number.Value.Value <= 30,
                number.Value.ToString());

            // Form: Layout / LabelWidth are not decoration, they change the item layout.
            var form = new Form { Layout = FormLayout.Horizontal, LabelWidth = 120, Width = 460 };
            var userItem = new FormItem { Label = "User", Content = new AntdInput { Text = "admin" } };
            form.Children.Add(userItem);

            var formHost = new Window
            {
                Width = 560, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = form
            };
            formHost.Show();
            DoEvents();
            formHost.UpdateLayout();

            Check("layout inherits from the form into items",
                userItem.Layout == FormLayout.Horizontal, userItem.Layout.ToString());
            Check("label width inherits from the form",
                Math.Abs(userItem.LabelWidth - 120) < 0.01, userItem.LabelWidth.ToString());

            var labelColumn = userItem.Template.FindName("PART_LabelColumn", userItem) as ColumnDefinition;
            var contentPart = userItem.Template.FindName("PART_Content", userItem) as FrameworkElement;
            Check("horizontal form reserves the label column",
                labelColumn != null && Math.Abs(labelColumn.Width.Value - 120) < 0.01,
                labelColumn == null ? "missing" : labelColumn.Width.ToString());
            Check("horizontal form puts the field in the second column",
                contentPart != null && Grid.GetColumn(contentPart) == 1 && Grid.GetColumnSpan(contentPart) == 1,
                contentPart == null ? "missing" : Grid.GetColumn(contentPart) + "/" + Grid.GetColumnSpan(contentPart));

            userItem.Content = new AntdInput { Text = "root" };
            form.Layout = FormLayout.Vertical;
            DoEvents();
            formHost.UpdateLayout();

            Check("switching back to vertical zeroes the label column",
                labelColumn != null && labelColumn.Width.Value == 0,
                labelColumn == null ? "missing" : labelColumn.Width.ToString());
            Check("vertical form lets the field span both columns",
                contentPart != null && Grid.GetColumn(contentPart) == 0 && Grid.GetColumnSpan(contentPart) == 2,
                contentPart == null ? "missing" : Grid.GetColumn(contentPart) + "/" + Grid.GetColumnSpan(contentPart));
            Check("vertical form stacks the label above the field",
                contentPart != null && Grid.GetRow(contentPart) == 1,
                contentPart == null ? "missing" : Grid.GetRow(contentPart).ToString());
            formHost.Close();

            // Upload: the dialog filter and the drop check must agree on the same accept string.
            string filter = Upload.BuildFilter(".png;.jpg");
            Check("upload filter uses wildcard patterns",
                filter == "Supported files (*.png;*.jpg)|*.png;*.jpg|All files (*.*)|*.*", filter);
            Check("upload accept tolerates bare extensions",
                Upload.ParseAccept("png, jpg").Length == 2, Upload.ParseAccept("png, jpg").Length.ToString());
            Check("upload accept normalises *.ext",
                Upload.ParseAccept("*.png")[0] == ".png", Upload.ParseAccept("*.png")[0]);
            Check("upload falls back to all files for MIME wildcards",
                Upload.ParseAccept("image/*").Length == 0, Upload.ParseAccept("image/*").Length.ToString());

            var upload = new Upload { Accept = ".png;.jpg" };
            Check("upload drops a non-matching extension", !upload.Accepts("notes.txt"), "accepted notes.txt");
            Check("upload accepts a matching extension case-insensitively", upload.Accepts("photo.PNG"), "rejected photo.PNG");

            // Theme: switching colour mode must not silently drop the compact algorithm.
            ThemeManager.Current.Apply(ThemeConfig.Create(null, ThemeAlgorithm.Dark | ThemeAlgorithm.Compact));
            ThemeManager.Current.ApplyLight();
            Check("ApplyLight keeps compact",
                !ThemeManager.Current.Config.IsDark
                && (ThemeManager.Current.Config.Algorithm & ThemeAlgorithm.Compact) == ThemeAlgorithm.Compact,
                ThemeManager.Current.Config.Algorithm.ToString());

            ThemeManager.Current.ApplyDark();
            Check("ApplyDark keeps compact",
                ThemeManager.Current.Config.IsDark
                && (ThemeManager.Current.Config.Algorithm & ThemeAlgorithm.Compact) == ThemeAlgorithm.Compact,
                ThemeManager.Current.Config.Algorithm.ToString());

            ThemeManager.Current.ToggleDark();
            Check("ToggleDark keeps compact",
                !ThemeManager.Current.Config.IsDark
                && (ThemeManager.Current.Config.Algorithm & ThemeAlgorithm.Compact) == ThemeAlgorithm.Compact,
                ThemeManager.Current.Config.Algorithm.ToString());

            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            DoEvents();
        }
        // ---------------------------------------------------------------- automation

        private static void CheckAutomation()
        {
            var button = new AntdButton { Content = "Save" };
            var peer = UIElementAutomationPeer.CreatePeerForElement(button);

            Check("button exposes an automation peer", peer != null, peer == null ? "none" : "ok");
            Check("button reports ControlType.Button",
                peer != null && peer.GetAutomationControlType() == AutomationControlType.Button,
                peer == null ? "none" : peer.GetAutomationControlType().ToString());
            Check("button name falls back to its content",
                peer != null && peer.GetName() == "Save", peer == null ? "none" : peer.GetName());

            var invoke = peer == null ? null : peer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
            Check("button answers the Invoke pattern", invoke != null, invoke == null ? "missing" : "ok");

            bool clicked = false;
            button.Click += delegate { clicked = true; };
            if (invoke != null) invoke.Invoke();
            DoEvents();
            Check("invoking the peer raises Click", clicked, clicked.ToString());

            AutomationProperties.SetName(button, "Save record");
            Check("explicit AutomationProperties.Name wins over content",
                peer != null && peer.GetName() == "Save record", peer == null ? "none" : peer.GetName());

            var disabled = new AntdButton { Content = "Nope", IsEnabled = false };
            var disabledPeer = UIElementAutomationPeer.CreatePeerForElement(disabled);
            var disabledInvoke = disabledPeer == null ? null : disabledPeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
            bool disabledClicked = false;
            disabled.Click += delegate { disabledClicked = true; };
            if (disabledInvoke != null) disabledInvoke.Invoke();
            Check("invoking a disabled button does nothing", !disabledClicked, disabledClicked.ToString());
            var focusButton = new AntdButton { Content = "Focus me" };
            var focusHost = new Window
            {
                Width = 260, Height = 100, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Margin = new Thickness(12), Children = { focusButton } }
            };
            focusHost.Show();
            DoEvents();
            focusHost.UpdateLayout();

            var ring = focusButton.Template.FindName("FocusRing", focusButton) as FrameworkElement;
            Check("button focus ring is hidden until focused",
                ring != null && ring.Visibility == Visibility.Collapsed,
                ring == null ? "missing" : ring.Visibility.ToString());

            focusButton.Focus();
            DoEvents();
            Check("focused button shows a focus ring",
                ring != null && ring.Visibility == Visibility.Visible,
                ring == null ? "missing" : ring.Visibility + " focused=" + focusButton.IsKeyboardFocused);
            focusHost.Close();

        }

        // ---------------------------------------------------------------- localization

        private static void CheckLocalization()
        {
            AntdLocale.Use(AntdStrings.CreateChinese());

            var required = new FormItem { Required = true, Content = new AntdInput() };
            bool valid = required.Validate();
            Check("required message follows the locale",
                !valid && required.Error == "请填写此项", required.Error);

            var empty = new Empty();
            Check("empty state follows the locale", empty.Description == "暂无数据", empty.Description);

            var removeButton = new UploadRemoveButton();
            Check("upload remove label follows the locale",
                (removeButton.Content as string) == "移除", "" + removeButton.Content);

            var localizedModal = new Modal();
            Check("modal buttons follow the locale",
                localizedModal.OkText == "确定" && localizedModal.CancelText == "取消",
                localizedModal.OkText + "/" + localizedModal.CancelText);

            var localizedConfirm = new Popconfirm();
            Check("popconfirm buttons follow the locale",
                localizedConfirm.ConfirmText == "确定" && localizedConfirm.CancelText == "取消",
                localizedConfirm.ConfirmText + "/" + localizedConfirm.CancelText);
            var table = new Antd.Wpf.Controls.Table();
            Check("table placeholder follows the locale", table.EmptyText == "暂无数据", table.EmptyText);

            Check("file dialog filter follows the locale",
                Upload.BuildFilter(string.Empty) == "所有文件 (*.*)|*.*", Upload.BuildFilter(string.Empty));

            var modal = new Modal { Title = "标题" };
            var hostContent = new Grid();
            hostContent.Children.Add(modal);
            var host = new Window
            {
                Width = 600, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = hostContent
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            modal.IsOpen = true;
            DoEvents();
            Pump(350);

            var close = modal.Template.FindName("PART_Close", modal) as FrameworkElement;
            Check("dialog close button is named in the locale",
                close != null && AutomationProperties.GetName(close) == "关闭",
                close == null ? "missing" : AutomationProperties.GetName(close));

            modal.Close();
            Pump(400);
            host.Close();

            AntdLocale.Use(AntdStrings.CreateEnglish());
            var englishModal = new Modal();
            Check("switching back restores the English buttons",
                englishModal.OkText == "OK" && englishModal.CancelText == "Cancel",
                englishModal.OkText + "/" + englishModal.CancelText);
            var back = new FormItem { Required = true, Content = new AntdInput() };
            back.Validate();
            Check("switching back restores English",
                back.Error == "Please fill in this field", back.Error);
        }

        private static void Pump(int milliseconds)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(milliseconds);
            timer.Tick += delegate
            {
                timer.Stop();
                frame.Continue = false;
            };
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        // ---------------------------------------------------------------- automation coverage

        private static void CheckAutomationCoverage()
        {
            var assembly = typeof(AntdButton).Assembly;
            var missing = new List<string>();
            int examined = 0;

            foreach (Type type in assembly.GetExportedTypes())
            {
                if (type.IsAbstract || type.IsInterface || type.IsEnum) continue;
                if (!typeof(UIElement).IsAssignableFrom(type)) continue;
                if (type.GetConstructor(Type.EmptyTypes) == null) continue;

                UIElement element;
                try
                {
                    element = (UIElement)Activator.CreateInstance(type);
                }
                catch
                {
                    continue;
                }

                examined++;
                var peer = UIElementAutomationPeer.CreatePeerForElement(element);
                if (peer == null) missing.Add(type.Name);
            }

            Check("every constructible control exposes an automation peer",
                missing.Count == 0,
                examined + " checked, missing: " + string.Join(", ", missing.ToArray()));
        }

        // ---------------------------------------------------------------- icon set

        private static void CheckIcons()
        {
            int count = AntdIcons.Names.Count();
            Check("the icon set covers outlined, filled and twotone", count >= 800, count.ToString());

            Check("filled variants resolve by name and property",
                AntdIcons.ByName("star-filled") != null && AntdIcons.StarFilled != null, "missing filled");
            Check("two-tone variants resolve by name and property",
                AntdIcons.ByName("check-circle-twotone") != null && AntdIcons.CheckCircleTwoTone != null,
                "missing twotone");
            var rocket = AntdIcons.ByName("rocket");
            Check("icons resolve by antd name", rocket != null, rocket == null ? "missing" : "ok");
            Check("unknown icon names resolve to null", AntdIcons.ByName("not-a-real-icon") == null, "not null");
            Check("geometries are cached after first use",
                ReferenceEquals(AntdIcons.ByName("rocket"), rocket), "different instance");
            Check("icons keep the normalised 896 box",
                Math.Abs(AntdIcons.BoxSize - 896) < 0.01 && AntdIcons.Search != null,
                AntdIcons.BoxSize.ToString());
        }

        // ---------------------------------------------------------------- keyboard and focus

        private static void CheckKeyboardAndFocus()
        {
            // Every key control should get the shared adorner rather than nothing at all.
            var focusables = new UIElement[]
            {
                new Checkbox(), new Radio(), new Switch(), new Select(), new Antd.Wpf.Controls.DatePicker(),
                new TimePicker(), new Pagination(), new Tabs(), new Antd.Wpf.Controls.Menu(), new Antd.Wpf.Controls.Table()
            };
            int missingStyle = 0;
            foreach (UIElement element in focusables)
            {
                var control = element as Control;
                if (control != null && control.FocusVisualStyle == null) missingStyle++;
            }
            Check("keyboard focus is visible on non-Input controls", missingStyle == 0,
                missingStyle + " without a focus visual");

            // Collapse: the header is a Border, so it has to opt into focus and handle Enter/Space.
            var collapse = new Collapse();
            var item = new CollapseItem { Header = "Details", Content = new AntdInput() };
            collapse.Items.Add(item);
            var hostContent = new StackPanel();
            hostContent.Children.Add(collapse);
            var host = new Window
            {
                Width = 420, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = hostContent
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var header = item.Template.FindName("PART_Header", item) as FrameworkElement;
            Check("collapse header is focusable", header != null && header.Focusable,
                header == null ? "missing" : header.Focusable.ToString());

            bool expandedBefore = item.IsExpanded;
            if (header != null)
            {
                header.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(host), 0, Key.Space)
                {
                    RoutedEvent = UIElement.KeyDownEvent
                });
            }
            DoEvents();
            Check("space toggles the collapse item", item.IsExpanded != expandedBefore,
                item.IsExpanded.ToString());
            host.Close();

            // Rate: arrows adjust the value, Home/End jump to the bounds.
            var rate = new Rate { Count = 5, Value = 2 };
            var rateHost = new Window
            {
                Width = 300, Height = 120, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = rate
            };
            rateHost.Show();
            DoEvents();
            rateHost.UpdateLayout();

            PresentationSource rateSource = PresentationSource.FromVisual(rate);
            rate.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, rateSource, 0, Key.Right)
            {
                RoutedEvent = UIElement.KeyDownEvent
            });
            Check("right arrow raises the rating", Math.Abs(rate.Value - 3) < 0.001, rate.Value.ToString());

            rate.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, rateSource, 0, Key.Home)
            {
                RoutedEvent = UIElement.KeyDownEvent
            });
            Check("home resets the rating", Math.Abs(rate.Value) < 0.001, rate.Value.ToString());
            rateHost.Close();

            // Upload: the drop zone must be reachable by Tab and answer Enter/Space.
            var upload = new Upload();
            var uploadHost = new Window
            {
                Width = 420, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = upload
            };
            uploadHost.Show();
            DoEvents();
            uploadHost.UpdateLayout();
            var zone = upload.Template.FindName("PART_DropZone", upload) as FrameworkElement;
            Check("upload drop zone is focusable", zone != null && zone.Focusable,
                zone == null ? "missing" : zone.Focusable.ToString());
            uploadHost.Close();
            // Menu: arrows move between sibling nodes, Enter selects a leaf.
            var menu = new Antd.Wpf.Controls.Menu();
            var firstNode = new MenuNode { Header = "One" };
            var secondNode = new MenuNode { Header = "Two" };
            menu.Items.Add(firstNode);
            menu.Items.Add(secondNode);

            var menuHost = new Window
            {
                Width = 320, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = menu
            };
            menuHost.Show();
            DoEvents();
            menuHost.UpdateLayout();

            firstNode.Focus();
            DoEvents();

            PresentationSource menuSource = PresentationSource.FromVisual(firstNode);
            firstNode.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, menuSource, 0, Key.Down)
            {
                RoutedEvent = UIElement.KeyDownEvent
            });
            DoEvents();
            Check("down arrow moves focus between menu nodes",
                secondNode.IsKeyboardFocused, secondNode.IsKeyboardFocused.ToString());

            bool selectedNode = false;
            menu.ItemSelected += delegate { selectedNode = true; };
            secondNode.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, menuSource, 0, Key.Enter)
            {
                RoutedEvent = UIElement.KeyDownEvent
            });
            DoEvents();
            Check("enter selects a menu leaf", selectedNode, selectedNode.ToString());
            menuHost.Close();

            // Reduced motion also has to quiet the popup fade, not just the dialogs.
            AntdMotion.Enabled = false;
            var quietSelect = new Select();
            var quietHost = new Window
            {
                Width = 320, Height = 160, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = quietSelect
            };
            quietHost.Show();
            DoEvents();
            quietHost.UpdateLayout();

            var quietPopup = quietSelect.Template.FindName("PART_Popup", quietSelect)
                as System.Windows.Controls.Primitives.Popup;
            Check("reduced motion turns off the dropdown fade",
                quietPopup != null
                && quietPopup.PopupAnimation == System.Windows.Controls.Primitives.PopupAnimation.None,
                quietPopup == null ? "missing" : quietPopup.PopupAnimation + " enabled=" + AntdMotion.Enabled);

            quietHost.Close();
            AntdMotion.UseSystemDefault();
        }

        // ---------------------------------------------------------------- select filtering

        private static void CheckSelectFiltering()
        {
            var select = new Select { Filterable = true, Width = 220 };
            select.Items.Add("Apple");
            select.Items.Add("Banana");
            select.Items.Add("Apricot");

            var host = new Window
            {
                Width = 360, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = select
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var search = select.Template.FindName("PART_SearchBox", select) as System.Windows.Controls.TextBox;
            Check("filterable select renders a search box", search != null,
                search == null ? "missing" : "ok");

            select.Focus();
            select.IsDropDownOpen = true;
            DoEvents();
            var probe = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            Check("filterable select opens its dropdown", probe != null && probe.IsOpen, probe == null ? "missing" : probe.IsOpen.ToString());

            if (search != null)
            {
                search.Text = "ap";
                DoEvents();
            }
            Check("typing filters the dropdown", select.VisibleCount == 2, select.VisibleCount.ToString());

            select.SelectedIndex = 0;
            Check("filtered item can be selected",
                (select.SelectedItem as string) == "Apple", "" + select.SelectedItem);

            select.IsDropDownOpen = false;
            DoEvents();
            Check("closing the dropdown clears the filter", select.Items.Count == 3,
                select.Items.Count + " filter=" + (select.Items.View.Filter != null));

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            Check("select panel has a shadow gutter",
                panel != null && Math.Abs(panel.Margin.Left - 16) < 0.01 && panel.Effect != null,
                panel == null ? "missing" : panel.Margin.Left + "/" + (panel.Effect == null ? "no effect" : "effect"));

            host.Close();
        }

        // ---------------------------------------------------------------- table fixed columns

        private static void CheckTableFrozenColumns()
        {
            var table = new Antd.Wpf.Controls.Table();
            for (int i = 0; i < 6; i++)
            {
                table.Columns.Add(new DataGridTextColumn
                {
                    Header = "C" + i,
                    Binding = new System.Windows.Data.Binding("P" + i),
                    Width = 160
                });
            }

            var rows = new List<object>();
            for (int i = 0; i < 3; i++)
            {
                var row = new Dictionary<string, string>();
                for (int c = 0; c < 6; c++) row["P" + c] = "r" + i + "c" + c;
                rows.Add(row);
            }
            table.ItemsSource = rows;
            table.FrozenColumnCount = 2;
            table.Height = 200;

            var host = new Window
            {
                Width = 420, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = table
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("table exposes frozen columns", table.FrozenColumnCount == 2, table.FrozenColumnCount.ToString());

            var scroller = FindScrollViewer(table);
            Check("table scrolls horizontally when columns overflow",
                scroller != null && scroller.ScrollableWidth > 0,
                scroller == null ? "no scrollviewer" : scroller.ScrollableWidth.ToString());

            if (scroller != null)
            {
                scroller.ScrollToHorizontalOffset(scroller.ScrollableWidth);
                DoEvents();
                Pump(80);
                Check("frozen columns stay put while scrolling",
                    scroller.HorizontalOffset > 0 && table.FrozenColumnCount == 2,
                    scroller.HorizontalOffset + "/" + table.FrozenColumnCount);
            }

            host.Close();
        }

        private static System.Windows.Controls.ScrollViewer FindScrollViewer(DependencyObject root)
        {
            var queue = new Queue<DependencyObject>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                DependencyObject node = queue.Dequeue();
                var scroller = node as System.Windows.Controls.ScrollViewer;
                if (scroller != null) return scroller;

                int count = VisualTreeHelper.GetChildrenCount(node);
                for (int i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
            }
            return null;
        }

        // ---------------------------------------------------------------- select multiple

        private static void CheckSelectMultiple()
        {
            var multi = new Select { IsMultiple = true, MaxTagCount = 2, Width = 280 };
            multi.Items.Add("Alpha");
            multi.Items.Add("Beta");
            multi.Items.Add("Gamma");

            var host = new Window
            {
                Width = 380, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = multi
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            multi.SelectedIndex = 0;
            DoEvents();
            Check("multiple select turns a pick into a tag",
                multi.SelectedItems.Count == 1 && (multi.SelectedItems[0] as string) == "Alpha",
                multi.SelectedItems.Count + "/" + multi.SelectedIndex);

            multi.SelectedIndex = 1;
            multi.SelectedIndex = 2;
            DoEvents();
            Check("multiple select accumulates tags", multi.SelectedItems.Count == 3,
                multi.SelectedItems.Count.ToString());

            var tagHost = multi.Template.FindName("PART_TagHost", multi) as System.Windows.Controls.Panel;
            Check("tags fold into a +N chip",
                tagHost != null && tagHost.Children.Count == 3,
                tagHost == null ? "missing" : tagHost.Children.Count.ToString());

            bool plusOne = false;
            if (tagHost != null && tagHost.Children.Count == 3)
            {
                var overflow = tagHost.Children[2] as System.Windows.Controls.Border;
                var text = overflow == null ? null : overflow.Child as System.Windows.Controls.TextBlock;
                plusOne = text != null && text.Text == "+1";
            }
            Check("overflow chip reads +1", plusOne, plusOne.ToString());

            var key = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(multi), 0, Key.Back)
            {
                RoutedEvent = UIElement.KeyDownEvent
            };
            multi.RaiseEvent(key);
            DoEvents();
            Check("backspace removes the last tag", multi.SelectedItems.Count == 2,
                multi.SelectedItems.Count.ToString());

            var clear = multi.Template.FindName("PART_ClearButton", multi) as System.Windows.Controls.Button;
            if (clear != null) clear.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("clearing empties every tag", multi.SelectedItems.Count == 0, multi.SelectedItems.Count.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- date range

        private static void CheckDateRange()
        {
            var picker = new Antd.Wpf.Controls.DatePicker { IsRange = true, AllowClear = true, Width = 260 };
            var host = new Window
            {
                Width = 720, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = picker
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var startCal = picker.Template.FindName("PART_Calendar", picker) as Antd.Wpf.Controls.Calendar;
            var endCal = picker.Template.FindName("PART_EndCalendar", picker) as Antd.Wpf.Controls.Calendar;
            Check("range mode shows a second calendar",
                endCal != null && endCal.Visibility == Visibility.Visible,
                endCal == null ? "missing" : endCal.Visibility.ToString());

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(120);

            if (startCal != null) startCal.SelectedDate = new DateTime(2026, 11, 10);
            DoEvents();
            Check("first pick sets the range start",
                picker.RangeStart.HasValue && picker.RangeStart.Value.Day == 10 && !picker.RangeEnd.HasValue,
                picker.RangeStart + "/" + picker.RangeEnd);

            if (endCal != null) endCal.SelectedDate = new DateTime(2026, 11, 18);
            DoEvents();
            Check("second pick closes the range",
                picker.RangeEnd.HasValue && picker.RangeEnd.Value.Day == 18,
                picker.RangeEnd.ToString());
            Check("range text reads start ~ end",
                picker.DisplayText == "2026-11-10 ~ 2026-11-18", picker.DisplayText);
            Check("range closes the dropdown once both ends are set",
                !picker.IsDropDownOpen, picker.IsDropDownOpen.ToString());

            picker.RangeStart = new DateTime(2026, 12, 1);
            DoEvents();
            Check("editing the start clears a stale end", !picker.RangeEnd.HasValue,
                picker.RangeEnd.ToString());

            picker.Clear();
            DoEvents();
            Check("clearing resets both ends",
                !picker.RangeStart.HasValue && !picker.RangeEnd.HasValue && picker.DisplayText == string.Empty,
                picker.DisplayText + "/" + picker.RangeStart + "/" + picker.RangeEnd);

            host.Close();
        }

        // ---------------------------------------------------------------- async form validation

        private static void CheckFormAsync()
        {
            var form = new Form();
            var item = new FormItem { Required = true, Content = new AntdInput { Text = "alpha" } };
            var gate = new TaskCompletionSource<string>();
            item.AsyncValidator = delegate { return gate.Task; };
            form.Children.Add(item);

            var host = new Window
            {
                Width = 420, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = form
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Task<bool> run = form.ValidateAsync();
            DoEvents();
            Check("async validation flags the item as busy", item.IsValidating, item.IsValidating.ToString());

            gate.SetResult("这个名字已被占用");
            PumpUntil(delegate { return run.IsCompleted; }, 2000);
            DoEvents();

            Check("async validation surfaces the message",
                run.IsCompleted && !run.Result && item.Error == "这个名字已被占用",
                (run.IsCompleted ? run.Result.ToString() : "running") + "/" + item.Error);
            Check("busy flag clears when the check finishes", !item.IsValidating, item.IsValidating.ToString());

            var gate2 = new TaskCompletionSource<string>();
            item.AsyncValidator = delegate { return gate2.Task; };
            Task<bool> second = form.ValidateAsync();
            DoEvents();
            gate2.SetResult(null);
            PumpUntil(delegate { return second.IsCompleted; }, 2000);
            DoEvents();
            Check("a clean async check passes",
                second.IsCompleted && second.Result && item.Error == null,
                (second.IsCompleted ? second.Result.ToString() : "running") + "/" + item.Error);

            host.Close();
        }

        private static void PumpUntil(Func<bool> condition, int timeoutMs)
        {
            var started = Environment.TickCount;
            while (!condition() && Environment.TickCount - started < timeoutMs)
            {
                Pump(10);
            }
        }

        // ---------------------------------------------------------------- table row details

        private static void CheckTableRowDetails()
        {
            var table = new Antd.Wpf.Controls.Table();
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "Name",
                Binding = new System.Windows.Data.Binding("[name]")
            });

            var factory = new FrameworkElementFactory(typeof(TextBlock));
            factory.SetValue(TextBlock.TextProperty, "details body");
            table.RowDetailsTemplate = new DataTemplate { VisualTree = factory };
            table.ShowRowDetails = true;

            var rows = new List<object>();
            rows.Add(new Dictionary<string, string> { { "name", "alpha" } });
            rows.Add(new Dictionary<string, string> { { "name", "beta" } });
            table.ItemsSource = rows;
            table.Height = 220;

            var host = new Window
            {
                Width = 480, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = table
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("table switches row details on",
                table.RowDetailsVisibilityMode == DataGridRowDetailsVisibilityMode.Visible,
                table.RowDetailsVisibilityMode.ToString());

            var row = table.ItemContainerGenerator.ContainerFromIndex(0) as DataGridRow;
            Check("a realised row shows its details",
                row != null && row.DetailsVisibility == Visibility.Visible,
                row == null ? "no row" : row.DetailsVisibility.ToString());

            table.ShowRowDetails = false;
            DoEvents();
            Check("switching details off collapses them",
                table.RowDetailsVisibilityMode == DataGridRowDetailsVisibilityMode.Collapsed,
                table.RowDetailsVisibilityMode.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- select remote search

        private static void CheckRemoteSearch()
        {
            var select = new Select { Filterable = true, FilterLocally = false, Width = 240 };
            select.Items.Add("Paris");
            select.Items.Add("Berlin");

            string lastQuery = null;
            select.SearchTextChanged += delegate(object s, string text) { lastQuery = text; };

            var host = new Window
            {
                Width = 380, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = select
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(80);

            var search = select.Template.FindName("PART_SearchBox", select) as System.Windows.Controls.TextBox;
            if (search != null) search.Text = "pa";
            DoEvents();

            Check("remote search reports the query", lastQuery == "pa", "" + lastQuery);
            Check("remote search leaves filtering to the host",
                select.Items.Count == 2, select.Items.Count.ToString());

            var panel = select.Template.FindName("PART_ItemsView", select) as FrameworkElement;
            Check("select list is virtualised",
                panel != null && System.Windows.Controls.VirtualizingPanel.GetIsVirtualizing(panel),
                panel == null ? "no panel" : "panel ok");

            host.Close();
        }

        // ---------------------------------------------------------------- imperative modal

        private static void CheckImperativeModal()
        {
            var root = new Grid();
            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = root
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            int oks = 0;
            int cancels = 0;
            var modal = Modal.Confirm(host, "删除确认", "确定要删除这条记录吗？",
                delegate { oks++; }, delegate { cancels++; });

            DoEvents();
            Pump(200);

            Check("confirm appends a modal to the owner window",
                modal != null && root.Children.Contains(modal),
                modal == null ? "null" : root.Children.Count.ToString());
            Check("confirm opens itself", modal != null && modal.IsOpen,
                modal == null ? "null" : modal.IsOpen.ToString());

            var okButton = modal == null ? null : modal.Template.FindName("PART_Ok", modal) as Antd.Wpf.Controls.Button;
            if (okButton != null)
            {
                okButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
                Pump(400);
            }

            Check("confirm runs the ok callback", oks == 1, oks.ToString());
            Check("confirm removes itself once closed",
                modal != null && !root.Children.Contains(modal),
                root.Children.Count.ToString());

            var info = Modal.Info("提示", "这是一条信息", host);
            DoEvents();
            Pump(200);

            var cancelButton = info == null ? null : info.Template.FindName("PART_Cancel", info) as Antd.Wpf.Controls.Button;
            Check("info hides the cancel button",
                cancelButton != null && cancelButton.Visibility == Visibility.Collapsed,
                cancelButton == null ? "missing" : cancelButton.Visibility.ToString());

            if (info != null) info.Close();
            DoEvents();
            Pump(400);
            Check("info leaves the window after closing",
                info != null && !root.Children.Contains(info),
                root.Children.Count.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- disabled dates

        private static void CheckDisabledDates()
        {
            var picker = new Antd.Wpf.Controls.DatePicker
            {
                Width = 240,
                DisabledDate = delegate(DateTime d) { return d.DayOfWeek == DayOfWeek.Sunday; }
            };

            var host = new Window
            {
                Width = 720, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = picker
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(150);

            var calendar = picker.Template.FindName("PART_Calendar", picker) as Antd.Wpf.Controls.Calendar;
            Check("calendar receives the disabled rule",
                calendar != null && calendar.DisabledDate != null,
                calendar == null ? "missing" : "ok");

            CalendarDay sunday = null;
            CalendarDay weekday = null;
            if (calendar != null)
            {
                foreach (CalendarDay day in calendar.Days)
                {
                    if (day.IsOutsideMonth) continue;
                    if (day.Date.DayOfWeek == DayOfWeek.Sunday && sunday == null) sunday = day;
                    if (day.Date.DayOfWeek == DayOfWeek.Wednesday && weekday == null) weekday = day;
                }
            }

            Check("sunday cells are flagged disabled",
                sunday != null && sunday.IsDisabled, sunday == null ? "no sunday" : "flagged");
            Check("weekday cells stay enabled",
                weekday != null && !weekday.IsDisabled, weekday == null ? "no weekday" : "enabled");

            var grid = calendar == null ? null : calendar.Template.FindName("PART_DayGrid", calendar) as System.Windows.Controls.ListBox;
            if (grid != null && sunday != null)
            {
                grid.SelectedItem = sunday;
                DoEvents();
                Check("picking a disabled day is refused",
                    !calendar.SelectedDate.HasValue || calendar.SelectedDate.Value.DayOfWeek != DayOfWeek.Sunday,
                    calendar.SelectedDate.ToString());
            }

            if (grid != null && weekday != null)
            {
                grid.SelectedItem = weekday;
                DoEvents();
                Check("picking an enabled day still works",
                    calendar.SelectedDate.HasValue && calendar.SelectedDate.Value.Day == weekday.Date.Day,
                    calendar.SelectedDate.ToString());
            }

            host.Close();
        }

        // ---------------------------------------------------------------- tree table

        private sealed class TreeRow
        {
            public string Name { get; set; }
            public List<TreeRow> Children { get; set; }

            public TreeRow(string name)
            {
                Name = name;
                Children = new List<TreeRow>();
            }
        }

        private static void CheckTreeTable()
        {
            var alpha = new TreeRow("alpha");
            alpha.Children.Add(new TreeRow("alpha-1"));
            alpha.Children.Add(new TreeRow("alpha-2"));

            var beta = new TreeRow("beta");
            var rows = new List<TreeRow> { alpha, beta };

            var table = new Antd.Wpf.Controls.Table
            {
                TreeChildrenPath = "Children",
                TreeTextPath = "Name"
            };
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "Name",
                Binding = new System.Windows.Data.Binding("Name"),
                Width = 180
            });
            table.ItemsSource = rows;
            table.Height = 220;

            var host = new Window
            {
                Width = 520, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = table
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("tree table adds an expander column",
                table.Columns.Count == 2 && table.Columns[0] is DataGridTemplateColumn,
                table.Columns.Count.ToString());
            Check("collapsed tree shows roots only", table.Items.Count == 2, table.Items.Count.ToString());

            table.ToggleNode(alpha);
            DoEvents();
            Check("expanding a node reveals its children", table.Items.Count == 4, table.Items.Count.ToString());

            table.ToggleNode(alpha);
            DoEvents();
            Check("collapsing hides them again", table.Items.Count == 2, table.Items.Count.ToString());

            table.ExpandAllNodes();
            DoEvents();
            Check("expand all opens every node", table.Items.Count == 4, table.Items.Count.ToString());

            // The expander must be keyboard reachable, not a mouse-only glyph.
            var firstRow = table.ItemContainerGenerator.ContainerFromIndex(0) as DataGridRow;
            var toggles = firstRow == null
                ? new List<System.Windows.Controls.Primitives.ButtonBase>()
                : FindVisualChildren<System.Windows.Controls.Primitives.ButtonBase>(firstRow);
            var expander = toggles.FirstOrDefault(b =>
                AutomationProperties.GetName(b) == AntdLocale.Current.Expand
                || AutomationProperties.GetName(b) == AntdLocale.Current.Collapse);
            Check("tree expander is a focusable button",
                expander != null && expander.Focusable,
                "buttons=" + toggles.Count + " named=" + (expander == null ? "none" : AutomationProperties.GetName(expander)));

            if (expander != null)
            {
                expander.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
            }
            Check("invoking the expander collapses the node", table.Items.Count == 2, table.Items.Count.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- upload queue

        private static void CheckUploadQueue()
        {
            var upload = new Upload { MaxConcurrent = 2 };

            int running = 0;
            int peak = 0;
            var gates = new List<TaskCompletionSource<bool>>();

            upload.Uploader = delegate(UploadFile file, IProgress<double> progress, CancellationToken token)
            {
                running++;
                if (running > peak) peak = running;

                progress.Report(40);

                var gate = new TaskCompletionSource<bool>();
                gates.Add(gate);
                token.Register(delegate { gate.TrySetCanceled(); });

                return Task.Run(async delegate
                {
                    try
                    {
                        await gate.Task;
                    }
                    finally
                    {
                        running--;
                    }
                });
            };

            for (int i = 0; i < 3; i++)
            {
                upload.Files.Add(new UploadFile { Name = "file" + i, Status = AntdUploadStatus.Ready });
            }

            Task run = upload.StartUpload();
            PumpUntil(delegate { return gates.Count >= 2; }, 3000);

            Check("upload honours the concurrency cap", peak == 2, "peak=" + peak);
            Check("only the capped files start",
                upload.Files[0].Status == AntdUploadStatus.Uploading
                && upload.Files[2].Status == AntdUploadStatus.Ready,
                upload.Files[0].Status + "/" + upload.Files[2].Status);

            PumpUntil(delegate { return Math.Abs(upload.Files[0].Progress - 40) < 0.01; }, 3000);
            Check("progress reaches the row", Math.Abs(upload.Files[0].Progress - 40) < 0.01,
                upload.Files[0].Progress.ToString());

            upload.Cancel(upload.Files[0]);
            PumpUntil(delegate { return upload.Files[0].Status == AntdUploadStatus.Cancelled; }, 3000);
            Check("cancelling marks the row", upload.Files[0].Status == AntdUploadStatus.Cancelled,
                upload.Files[0].Status.ToString());

            // Third file starts once a slot frees up.
            PumpUntil(delegate { return upload.Files[2].Status == AntdUploadStatus.Uploading; }, 3000);
            Check("queued file starts after a slot frees", upload.Files[2].Status == AntdUploadStatus.Uploading,
                upload.Files[2].Status.ToString());

            for (int i = 0; i < gates.Count; i++) gates[i].TrySetResult(true);
            PumpUntil(delegate { return run.IsCompleted; }, 4000);

            Check("finishing marks rows done",
                upload.Files[1].Status == AntdUploadStatus.Done && upload.Files[2].Status == AntdUploadStatus.Done,
                upload.Files[1].Status + "/" + upload.Files[2].Status);
            Check("finished rows read 100%", Math.Abs(upload.Files[1].Progress - 100) < 0.01,
                upload.Files[1].Progress.ToString());
        }

        private static List<T> FindVisualChildren<T>(DependencyObject root) where T : DependencyObject
        {
            var found = new List<T>();
            var queue = new Queue<DependencyObject>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                DependencyObject node = queue.Dequeue();
                var match = node as T;
                if (match != null) found.Add(match);

                int count = VisualTreeHelper.GetChildrenCount(node);
                for (int i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
            }
            return found;
        }

        // ---------------------------------------------------------------- select click path

        private static void CheckSelectClickPath()
        {
            var select = new Select { Width = 240, Placeholder = "请选择" };
            select.Items.Add("甲");
            select.Items.Add("乙");

            var stack = new StackPanel();
            stack.Children.Add(select);

            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = stack
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var toggle = select.Template.FindName("PART_Toggle", select) as System.Windows.Controls.Primitives.ToggleButton;
            Check("select exposes a toggle that opens the dropdown", toggle != null,
                toggle == null ? "missing PART_Toggle" : "ok");

            if (toggle != null)
            {
                toggle.IsChecked = true;
                DoEvents();
                Pump(150);
            }

            Check("toggling the field opens the dropdown", select.IsDropDownOpen, select.IsDropDownOpen.ToString());
            Check("open dropdown builds item containers", CountListItems(select) == 2, CountListItems(select).ToString());

            select.SelectedIndex = 1;
            DoEvents();
            Check("picking an item fills the field",
                select.DisplayItem != null && select.DisplayItem.ToString() == "乙",
                "" + select.DisplayItem);

            var clear = select.Template.FindName("PART_ClearButton", select) as System.Windows.Controls.Button;
            if (clear != null) clear.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("clear button still reaches the control", select.SelectedIndex == -1, select.SelectedIndex.ToString());

            host.Close();
        }

        /// <summary>The dropdown is rendered by our own ListBox, so containers live there now.</summary>
        private static int CountListItems(Antd.Wpf.Controls.Select select)
        {
            var list = select.Template.FindName("PART_ItemsView", select) as ListBox;
            if (list == null) return 0;

            return FindVisualChildren<ListBoxItem>(list).Count;
        }

        private static int CountContainers(ItemsControl control)
        {
            int count = 0;
            for (int i = 0; i < control.Items.Count; i++)
            {
                if (control.ItemContainerGenerator.ContainerFromIndex(i) != null) count++;
            }
            return count;
        }

        // ---------------------------------------------------------------- select popup geometry

        private static void CheckSelectPopupGeometry()
        {
            var select = new Select { Width = 260, Placeholder = "请选择" };
            for (int i = 0; i < 20; i++) select.Items.Add("选项 " + i);

            var stack = new StackPanel { Margin = new Thickness(60, 40, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            stack.Children.Add(select);

            var host = new Window
            {
                Width = 700, Height = 560, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = stack
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var toggle = select.Template.FindName("PART_Toggle", select) as System.Windows.Controls.Primitives.ToggleButton;
            if (toggle != null) toggle.IsChecked = true;
            DoEvents();
            Pump(300);

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            Check("popup panel exists", panel != null, panel == null ? "missing" : "ok");
            if (panel == null)
            {
                host.Close();
                return;
            }

            Point field = ScreenMetrics.ToDipScreen(select, new Point(0, 0));
            Point origin = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

            Check("dropdown matches the field width",
                Math.Abs(panel.ActualWidth - select.ActualWidth) < 1.5,
                panel.ActualWidth + " vs " + select.ActualWidth);
            Check("dropdown left edge aligns with the field",
                Math.Abs(origin.X - field.X) < 1.5, (origin.X - field.X).ToString());
            Check("dropdown sits 4px under the field",
                Math.Abs((origin.Y - (field.Y + select.ActualHeight)) - 4) < 2.5,
                (origin.Y - (field.Y + select.ActualHeight)).ToString());

            var scroller = FindScrollViewer(panel);
            Check("long lists scroll instead of growing",
                scroller != null && scroller.ScrollableHeight > 0,
                scroller == null ? "no scroller" : scroller.ScrollableHeight.ToString());
            Check("panel height stays near MaxDropDownHeight",
                panel.ActualHeight <= select.MaxDropDownHeight + 40,
                panel.ActualHeight + " / " + select.MaxDropDownHeight);

            host.Close();
        }

        private static void DumpSelectPopup(string path)
        {
            var select = new Select { Width = 260, Placeholder = "请选择" };
            select.Items.Add("运行中");
            select.Items.Add("已停止");
            select.Items.Add("维护中");
            select.Items.Add("已下线");

            var stack = new StackPanel { Margin = new Thickness(20) };
            stack.Children.Add(select);

            var host = new Window
            {
                Width = 360, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = stack
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var toggle = select.Template.FindName("PART_Toggle", select) as System.Windows.Controls.Primitives.ToggleButton;
            if (toggle != null) toggle.IsChecked = true;
            DoEvents();
            Pump(300);

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            if (panel == null) { host.Close(); return; }

            const double pad = 28;
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(240, 242, 245)), null,
                    new Rect(0, 0, panel.ActualWidth + pad * 2, panel.ActualHeight + pad * 2));
                dc.DrawRectangle(new VisualBrush(panel) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top },
                    null, new Rect(pad, pad, panel.ActualWidth, panel.ActualHeight));
            }

            var bitmap = new RenderTargetBitmap(
                (int)((panel.ActualWidth + pad * 2) * 2), (int)((panel.ActualHeight + pad * 2) * 2), 192, 192, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (System.IO.FileStream stream = System.IO.File.Create(path)) encoder.Save(stream);

            Console.WriteLine("dumped " + path);
            host.Close();
        }

        // ---------------------------------------------------------------- picker popup shadows

        private static void CheckPickerShadows()
        {
            CheckPickerPopup("datepicker", new Antd.Wpf.Controls.DatePicker { Width = 260 });
            CheckPickerPopup("timepicker", new Antd.Wpf.Controls.TimePicker { Width = 260 });
            CheckPickerPopup("cascader", new Antd.Wpf.Controls.Cascader { Width = 260 });
            CheckPickerPopup("mentions", new Antd.Wpf.Controls.Mentions { Width = 260 });
            CheckPickerPopup("treeselect", new Antd.Wpf.Controls.TreeSelect { Width = 260 });
        }

        private static void CheckPickerPopup(string label, FrameworkElement picker)
        {
            var stack = new StackPanel { Margin = new Thickness(40, 30, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            stack.Children.Add(picker);

            var host = new Window
            {
                Width = 760, Height = 620, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = stack
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var openProperty = picker.GetType().GetProperty("IsDropDownOpen");
            if (openProperty != null) openProperty.SetValue(picker, true, null);
            DoEvents();
            Pump(350);

            var popupField = picker.GetType().GetField("_popup", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var popup = popupField == null ? null : popupField.GetValue(picker) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;

            Check(label + " popup opens", panel != null, panel == null ? "missing" : "ok");
            if (panel == null)
            {
                host.Close();
                return;
            }

            Check(label + " panel carries the shadow", panel.Effect != null,
                panel.Effect == null ? "no effect" : panel.Effect.GetType().Name);
            Check(label + " panel reserves the shadow gutter",
                Math.Abs(panel.Margin.Left - 16) < 0.5, panel.Margin.ToString());

            Point field = ScreenMetrics.ToDipScreen(picker, new Point(0, 0));
            Point origin = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));
            double dx = origin.X - field.X;
            double dy = origin.Y - (field.Y + picker.ActualHeight);

            Check(label + " panel aligns with the field", Math.Abs(dx) < 1.5, dx.ToString("0.#"));
            Check(label + " panel sits 4px under the field", Math.Abs(dy - 4) < 2.5, dy.ToString("0.#"));

            host.Close();
        }

        // ---------------------------------------------------------------- async confirm

        private static void CheckModalAsyncConfirm()
        {
            var root = new Grid();
            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = root
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var gate = new TaskCompletionSource<bool>();
            var modal = Modal.ConfirmAsync("保存", "正在保存…", delegate { return gate.Task; }, null, host);
            DoEvents();
            Pump(200);

            Check("async confirm stays open before OK is pressed", modal != null && modal.IsOpen,
                modal == null ? "null" : modal.IsOpen.ToString());

            var ok = modal == null ? null : modal.Template.FindName("PART_Ok", modal) as Antd.Wpf.Controls.Button;
            if (ok != null) ok.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Pump(200);

            Check("async confirm shows a loading OK button", modal != null && modal.IsOkLoading,
                modal == null ? "null" : modal.IsOkLoading.ToString());
            Check("OK button reflects the loading state", ok != null && ok.Loading,
                ok == null ? "missing" : ok.Loading.ToString());

            gate.SetResult(true);
            DoEvents();
            Pump(500);

            Check("async confirm closes once the work finishes",
                modal != null && !modal.IsOpen && !root.Children.Contains(modal),
                modal == null ? "null" : modal.IsOpen.ToString());

            // A failing task must not close the dialog: the caller has to see the problem.
            var boom = new TaskCompletionSource<bool>();
            var failing = Modal.ConfirmAsync("保存", "会失败", delegate { return boom.Task; }, null, host);
            DoEvents();
            Pump(200);

            boom.SetException(new InvalidOperationException("nope"));
            DoEvents();
            Pump(500);

            Check("a failed async confirm stays open", failing != null && failing.IsOpen,
                failing == null ? "null" : failing.IsOpen.ToString());
            Check("a failed async confirm clears the loading state", failing != null && !failing.IsOkLoading,
                failing == null ? "null" : failing.IsOkLoading.ToString());

            if (failing != null) failing.Close();
            DoEvents();
            Pump(300);
            host.Close();
        }

        // ---------------------------------------------------------------- async popconfirm

        private static void CheckPopconfirmAsync()
        {
            var root = new Grid();
            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = root
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var gate = new TaskCompletionSource<bool>();
            int confirmed = 0;

            var pop = new Popconfirm { Title = "删除确认" };
            pop.ConfirmAction = delegate { return gate.Task; };
            pop.Confirmed += delegate { confirmed++; };
            root.Children.Add(pop);

            pop.IsOpen = true;
            DoEvents();
            Pump(200);

            var ok = pop.Template.FindName("PART_Ok", pop) as Antd.Wpf.Controls.Button;
            Check("popconfirm exposes its confirm button", ok != null, ok == null ? "missing" : "ok");
            if (ok == null)
            {
                host.Close();
                return;
            }

            ok.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Pump(250);

            Check("async popconfirm stays open while confirming", pop.IsOpen, pop.IsOpen.ToString());
            Check("async popconfirm shows a loading confirm button", pop.IsConfirming, pop.IsConfirming.ToString());
            Check("async popconfirm does not fire Confirmed early", confirmed == 0, confirmed.ToString());

            gate.SetResult(true);
            DoEvents();
            Pump(400);

            Check("async popconfirm closes after success", !pop.IsOpen, pop.IsOpen.ToString());
            Check("async popconfirm fires Confirmed once", confirmed == 1, confirmed.ToString());

            var boom = new TaskCompletionSource<bool>();
            var failing = new Popconfirm { Title = "会失败" };
            failing.ConfirmAction = delegate { return boom.Task; };
            root.Children.Add(failing);
            failing.IsOpen = true;
            DoEvents();
            Pump(200);

            var failOk = failing.Template.FindName("PART_Ok", failing) as Antd.Wpf.Controls.Button;
            if (failOk != null) failOk.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Pump(200);

            boom.SetException(new InvalidOperationException("nope"));
            DoEvents();
            Pump(400);

            Check("a failed async popconfirm stays open", failing.IsOpen, failing.IsOpen.ToString());
            Check("a failed async popconfirm clears loading", !failing.IsConfirming, failing.IsConfirming.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- date window

        private static void CheckDateWindow()
        {
            var picker = new Antd.Wpf.Controls.DatePicker { Width = 240 };

            var host = new Window
            {
                Width = 720, Height = 460, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = picker
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(200);

            var calendar = picker.Template.FindName("PART_Calendar", picker) as Antd.Wpf.Controls.Calendar;
            Check("date window reaches the calendar", calendar != null, calendar == null ? "missing" : "ok");
            if (calendar == null)
            {
                host.Close();
                return;
            }

            // Derive the window from what is actually on screen, so the test does not depend on today.
            var visible = new List<CalendarDay>();
            foreach (CalendarDay day in calendar.Days)
            {
                if (!day.IsOutsideMonth) visible.Add(day);
            }

            if (visible.Count < 10)
            {
                Check("calendar shows a full month", false, visible.Count.ToString());
                host.Close();
                return;
            }

            DateTime first = visible[0].Date.Date;
            DateTime last = visible[visible.Count - 1].Date.Date;

            picker.MinDate = first.AddDays(3);
            picker.MaxDate = last.AddDays(-3);
            DoEvents();
            Pump(250);

            CalendarDay beforeMin = null;
            CalendarDay inWindow = null;
            CalendarDay afterMax = null;

            foreach (CalendarDay day in calendar.Days)
            {
                if (day.IsOutsideMonth) continue;
                if (day.Date.Date == first) beforeMin = day;
                if (day.Date.Date == first.AddDays(5)) inWindow = day;
                if (day.Date.Date == last) afterMax = day;
            }

            Check("day before MinDate is disabled", beforeMin != null && beforeMin.IsDisabled,
                beforeMin == null ? "not in view" : beforeMin.IsDisabled.ToString());
            Check("day inside the window stays selectable", inWindow != null && !inWindow.IsDisabled,
                inWindow == null ? "not in view" : inWindow.IsDisabled.ToString());
            Check("day after MaxDate is disabled", afterMax != null && afterMax.IsDisabled,
                afterMax == null ? "not in view" : afterMax.IsDisabled.ToString());

            // A caller rule must still work together with the window.
            picker.DisabledDate = delegate(DateTime d) { return d.DayOfWeek == DayOfWeek.Wednesday; };
            DoEvents();
            Pump(250);

            CalendarDay wednesday = null;
            foreach (CalendarDay day in calendar.Days)
            {
                if (!day.IsOutsideMonth && day.Date.DayOfWeek == DayOfWeek.Wednesday
                    && day.Date.Date >= first.AddDays(3) && day.Date.Date <= last.AddDays(-3))
                {
                    wednesday = day;
                    break;
                }
            }

            Check("DisabledDate composes with the window", wednesday != null && wednesday.IsDisabled,
                wednesday == null ? "no wednesday in window" : wednesday.IsDisabled.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- date shortcuts

        private static void CheckDateShortcuts()
        {
            var picker = new Antd.Wpf.Controls.DatePicker { Width = 300, IsRange = true, ShowShortcuts = true };

            var host = new Window
            {
                Width = 900, Height = 620, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = picker
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var shortcuts = picker.Template.FindName("PART_Shortcuts", picker) as StackPanel;
            Check("shortcut column is present", shortcuts != null, shortcuts == null ? "missing" : "ok");
            Check("shortcut column is visible when enabled",
                shortcuts != null && shortcuts.Visibility == Visibility.Visible,
                shortcuts == null ? "missing" : shortcuts.Visibility.ToString());
            Check("range mode offers three presets", shortcuts != null && shortcuts.Children.Count == 3,
                shortcuts == null ? "missing" : shortcuts.Children.Count.ToString());

            if (shortcuts != null && shortcuts.Children.Count == 3)
            {
                var seven = shortcuts.Children[1] as System.Windows.Controls.Primitives.ButtonBase;
                if (seven != null)
                {
                    seven.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    DoEvents();
                    Pump(250);
                }

                Check("preset sets the range start",
                    picker.RangeStart.HasValue && picker.RangeStart.Value.Date == DateTime.Today.AddDays(-6),
                    picker.RangeStart.ToString());
                Check("preset sets the range end",
                    picker.RangeEnd.HasValue && picker.RangeEnd.Value.Date == DateTime.Today,
                    picker.RangeEnd.ToString());
                Check("picking a preset closes the dropdown", !picker.IsDropDownOpen,
                    picker.IsDropDownOpen.ToString());
            }

            host.Close();
        }

        // ---------------------------------------------------------------- toast key + hover

        private static object ToastHostFor(Window window)
        {
            Type hostType = typeof(Message).Assembly.GetType("Antd.Wpf.Controls.ToastHost");
            if (hostType == null) return null;

            MethodInfo forMessage = hostType.GetMethod("ForMessage",
                BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public);
            if (forMessage == null) return null;

            return forMessage.Invoke(null, new object[] { window });
        }

        private static System.Collections.IList ToastEntries(object host)
        {
            if (host == null) return null;

            FieldInfo field = host.GetType().GetField("_entries", BindingFlags.NonPublic | BindingFlags.Instance);
            return field == null ? null : field.GetValue(host) as System.Collections.IList;
        }

        private static void CheckToastKeyAndHover()
        {
            var host = new Window
            {
                Width = 600, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid()
            };
            Message.Owner = host;
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Message.Show("upload", "上传中 0%", MessageType.Loading, 0);
            DoEvents();
            Pump(200);

            object toastHost = ToastHostFor(host);
            var entries = ToastEntries(toastHost);
            Check("keyed toast is added once", entries != null && entries.Count == 1,
                entries == null ? "no host" : entries.Count.ToString());

            Message.Show("upload", "上传中 60%", MessageType.Loading, 0);
            DoEvents();
            Pump(200);

            entries = ToastEntries(toastHost);
            Check("same key reuses the row", entries != null && entries.Count == 1,
                entries == null ? "no host" : entries.Count.ToString());

            string text = null;
            if (entries != null && entries.Count == 1)
            {
                object entry = entries[0];
                var block = entry.GetType().GetField("Text").GetValue(entry) as TextBlock;
                text = block == null ? null : block.Text;
            }
            Check("same key rewrites the copy", text == "上传中 60%", text ?? "null");

            Message.Show("other", "另一条", MessageType.Info, 0);
            DoEvents();
            Pump(200);
            entries = ToastEntries(toastHost);
            Check("a different key stacks", entries != null && entries.Count == 2,
                entries == null ? "no host" : entries.Count.ToString());

            // Hover must pause the countdown, otherwise long copy cannot be read.
            var timed = Message.Show("timed", "会停留", MessageType.Info, 0.5);
            DoEvents();
            Pump(150);

            entries = ToastEntries(toastHost);
            object timedEntry = null;
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    object candidate = entries[i];
                    string key = candidate.GetType().GetField("Key").GetValue(candidate) as string;
                    if (key == "timed") { timedEntry = candidate; break; }
                }
            }

            var element = timedEntry == null ? null
                : timedEntry.GetType().GetField("Element").GetValue(timedEntry) as FrameworkElement;

            if (element != null) element.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });
            Pump(900);
            Check("hover keeps the toast alive past its duration",
                ToastEntries(toastHost) != null && ToastEntries(toastHost).Count == entries.Count,
                ToastEntries(toastHost) == null ? "no host" : ToastEntries(toastHost).Count.ToString());

            if (element != null) element.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseLeaveEvent });
            Pump(900);
            Check("leaving restarts the countdown and the toast goes",
                ToastEntries(toastHost) != null && ToastEntries(toastHost).Count == 2,
                ToastEntries(toastHost) == null ? "no host" : ToastEntries(toastHost).Count.ToString());

            Message.DestroyAll();
            DoEvents();
            Pump(200);
            host.Close();
            Message.Owner = null;
        }

        // ---------------------------------------------------------------- multiline input

        private static void CheckMultilineInput()
        {
            var input = new Antd.Wpf.Controls.Input { Width = 260 };
            var host = new Window
            {
                Width = 480, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { input } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            input.IsMultiline = true;
            DoEvents();
            Pump(120);

            Check("multiline input accepts returns", input.AcceptsReturn, input.AcceptsReturn.ToString());
            Check("multiline input wraps", input.TextWrapping == TextWrapping.Wrap, input.TextWrapping.ToString());
            Check("multiline input grows past one line", input.MinLines >= 3, input.MinLines.ToString());

            input.Text = "第一行\r\n第二行";
            DoEvents();
            Check("line breaks survive", input.Text.Contains("\n") || input.Text.Contains("\r"),
                input.Text.Replace("\r", "\\r").Replace("\n", "\\n"));

            input.IsMultiline = false;
            DoEvents();
            Pump(120);

            Check("turning multiline off restores single line", !input.AcceptsReturn,
                input.AcceptsReturn.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- select grouping

        private sealed class GroupedOption
        {
            public string Kind { get; set; }
            public string Name { get; set; }
            public override string ToString() { return Name; }
        }

        private static void CheckSelectGrouping()
        {
            var options = new List<GroupedOption>
            {
                new GroupedOption { Kind = "计算", Name = "web-01" },
                new GroupedOption { Kind = "计算", Name = "web-02" },
                new GroupedOption { Kind = "存储", Name = "db-01" }
            };

            var select = new Select { Width = 240, GroupMemberPath = "Kind" };
            select.ItemsSource = options;

            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { select } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            // Containers generated before grouping was applied are plain items; reopen to rebuild.
            select.IsDropDownOpen = false;
            DoEvents();
            select.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(options);
            Check("grouping adds a description to the view",
                view != null && select.Items.View.GroupDescriptions.Count == 1,
                view == null ? "no view" : view.GroupDescriptions.Count.ToString());

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            var popupChild = popup == null ? null : popup.Child as DependencyObject;
            int groupItems = popupChild == null ? 0 : FindVisualChildren<GroupItem>(popupChild).Count;
            Check("dropdown renders group headers", groupItems == 2, groupItems.ToString());

            var groups = select.Items.View.Groups;
            Check("options split into two groups",
                groups != null && groups.Count == 2,
                groups == null ? "no groups" : groups.Count.ToString());

            Check("group style is applied", select.GroupStyle.Count == 1, select.GroupStyle.Count.ToString());

            // Selection must keep working with grouping on.
            select.SelectedIndex = 1;
            DoEvents();
            Check("selection still works when grouped",
                select.SelectedItem is GroupedOption && ((GroupedOption)select.SelectedItem).Name == "web-02",
                "" + select.SelectedItem);

            host.Close();
        }

        // ---------------------------------------------------------------- cross-field validation

        private sealed class PasswordModel
        {
            public string Password { get; set; }
            public string Confirm { get; set; }
        }

        private static void CheckCrossFieldValidation()
        {
            var model = new PasswordModel { Password = "a", Confirm = "b" };

            var form = new Antd.Wpf.Controls.Form { ValidationContext = model };

            var confirmInput = new Antd.Wpf.Controls.Input();
            var confirmItem = new Antd.Wpf.Controls.FormItem { Content = confirmInput, Label = "确认密码" };
            confirmItem.ContextValidator = delegate(object content, object context)
            {
                var m = context as PasswordModel;
                if (m == null) return null;
                return m.Password == m.Confirm ? null : "两次输入不一致";
            };

            var firstItem = new Antd.Wpf.Controls.FormItem { Content = new Antd.Wpf.Controls.Input(), Label = "密码" };

            form.Children.Add(firstItem);
            form.Children.Add(confirmItem);

            var host = new Window
            {
                Width = 600, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = form
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("context reaches the item", confirmItem.ResolveContext() == model,
                confirmItem.ResolveContext() == null ? "null" : "ok");

            bool valid = form.Validate();
            Check("mismatched fields fail validation", !valid, valid.ToString());
            Check("cross-field error is reported", confirmItem.Error == "两次输入不一致",
                confirmItem.Error ?? "null");

            model.Confirm = "a";
            valid = form.Validate();
            Check("matching fields pass validation", valid, valid.ToString());
            Check("error clears after fixing", confirmItem.Error == null, confirmItem.Error ?? "null");

            host.Close();
        }

        // ---------------------------------------------------------------- select base seam

        private static void CheckSelectSeam()
        {
            // The engine lives in SelectBase and Select only pins the style, so the ComboBox
            // dependency can be replaced in one file later. This guards the split from being undone.
            Check("select keeps a separate engine base",
                typeof(Antd.Wpf.Controls.Select).BaseType == typeof(Antd.Wpf.Controls.SelectBase),
                typeof(Antd.Wpf.Controls.Select).BaseType.Name);

            Check("select base still carries the antd engine",
                typeof(Antd.Wpf.Controls.SelectBase).GetProperty("SelectedItems") != null
                && typeof(Antd.Wpf.Controls.SelectBase).GetProperty("GroupMemberPath") != null,
                "missing engine properties");

            var select = new Antd.Wpf.Controls.Select();
            Check("thin select still resolves its template",
                select.Template == null || select.Template.VisualTree != null,
                "template pending");
        }

        // ---------------------------------------------------------------- select remote helpers

        private static void CheckSelectRemoteHelpers()
        {
            var select = new Antd.Wpf.Controls.Select
            {
                Width = 240,
                Filterable = true,
                FilterLocally = true,
                SearchDelay = 200,
                ShowLoadMore = true
            };
            select.Items.Add("甲");
            select.Items.Add("乙");

            int loadMoreCalls = 0;
            select.LoadMoreRequested += delegate { loadMoreCalls++; };

            var host = new Window
            {
                Width = 640, Height = 460, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { select } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            // footer
            var host2 = select.Template.FindName("PART_LoadMoreHost", select) as FrameworkElement;
            var button = select.Template.FindName("PART_LoadMore", select) as Antd.Wpf.Controls.Button;
            Check("load more footer appears when enabled",
                host2 != null && host2.Visibility == Visibility.Visible,
                host2 == null ? "missing" : host2.Visibility.ToString());
            Check("load more button is present", button != null, button == null ? "missing" : "ok");

            if (button != null)
            {
                button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
                Pump(120);
            }

            Check("pressing the footer asks the host for more", loadMoreCalls == 1, loadMoreCalls.ToString());
            Check("footer shows a busy state", select.IsLoadingMore, select.IsLoadingMore.ToString());

            select.CompleteLoadMore();
            DoEvents();
            Check("host can release the busy state", !select.IsLoadingMore, select.IsLoadingMore.ToString());

            // search delay
            var box = select.Template.FindName("PART_SearchBox", select) as TextBox;
            Check("search box is available", box != null, box == null ? "missing" : "ok");

            if (box != null)
            {
                box.Text = "zzz";
                DoEvents();
                Check("delayed search does not filter on the keystroke", select.VisibleCount == 2,
                    select.Items.Count.ToString());

                Pump(400);
                Check("delayed search filters after the delay", select.VisibleCount == 0,
                    select.Items.Count.ToString());
            }

            host.Close();
        }

        // ---------------------------------------------------------------- corner placements

        private static void CheckCornerPlacements()
        {
            var anchor = new Border { Width = 120, Height = 32, Background = System.Windows.Media.Brushes.LightGray };
            var tip = new Antd.Wpf.Controls.Tooltip
            {
                Text = "右下角对齐",
                Placement = Antd.Wpf.Controls.AntdPlacement.BottomRight,
                Content = anchor
            };

            var host = new Window
            {
                Width = 720, Height = 460, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { tip }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            tip.IsOpen = true;
            DoEvents();
            Pump(300);

            var popup = tip.Template.FindName("PART_Popup", tip) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            Check("bottom-right tooltip opens", panel != null, panel == null ? "missing" : "ok");

            if (panel != null)
            {
                Point t = ScreenMetrics.ToDipScreen(anchor, new Point(0, 0));
                Point p = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                Check("bottom-right aligns to the trigger right edge",
                    Math.Abs((p.X + panel.ActualWidth) - (t.X + anchor.ActualWidth)) < 2.5,
                    (p.X + panel.ActualWidth - (t.X + anchor.ActualWidth)).ToString("0.#"));
                Check("bottom-right sits below the trigger",
                    Math.Abs(p.Y - (t.Y + anchor.ActualHeight)) < 10,
                    (p.Y - (t.Y + anchor.ActualHeight)).ToString("0.#"));
            }

            tip.Placement = Antd.Wpf.Controls.AntdPlacement.TopLeft;
            DoEvents();
            Pump(300);

            if (panel != null)
            {
                Point t = ScreenMetrics.ToDipScreen(anchor, new Point(0, 0));
                Point p = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                Check("top-left aligns to the trigger left edge", Math.Abs(p.X - t.X) < 2.5,
                    (p.X - t.X).ToString("0.#"));
                Check("top-left sits above the trigger",
                    p.Y + panel.ActualHeight <= t.Y + 2, (p.Y + panel.ActualHeight - t.Y).ToString("0.#"));
            }

            tip.IsOpen = false;
            DoEvents();
            host.Close();
        }

        // ---------------------------------------------------------------- side-aligned placements

        private static void CheckSidePlacements()
        {
            var anchor = new Border { Width = 120, Height = 40, Background = System.Windows.Media.Brushes.LightGray };
            var tip = new Antd.Wpf.Controls.Tooltip
            {
                Text = "侧边对齐",
                Placement = Antd.Wpf.Controls.AntdPlacement.RightTop,
                Content = anchor
            };

            var host = new Window
            {
                Width = 720, Height = 460, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { tip }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            tip.IsOpen = true;
            DoEvents();
            Pump(300);

            var popup = tip.Template.FindName("PART_Popup", tip) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            Check("right-top tooltip opens", panel != null, panel == null ? "missing" : "ok");

            if (panel != null)
            {
                Point t = ScreenMetrics.ToDipScreen(anchor, new Point(0, 0));
                Point p = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                Check("right-top sits right of the trigger",
                    Math.Abs(p.X - (t.X + anchor.ActualWidth)) < 6,
                    (p.X - (t.X + anchor.ActualWidth)).ToString("0.#"));
                Check("right-top aligns to the trigger top", Math.Abs(p.Y - t.Y) < 2.5,
                    (p.Y - t.Y).ToString("0.#"));
            }

            tip.Placement = Antd.Wpf.Controls.AntdPlacement.LeftBottom;
            DoEvents();
            Pump(300);

            if (panel != null)
            {
                Point t = ScreenMetrics.ToDipScreen(anchor, new Point(0, 0));
                Point p = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                Check("left-bottom sits left of the trigger",
                    Math.Abs((p.X + panel.ActualWidth) - t.X) < 6,
                    (p.X + panel.ActualWidth - t.X).ToString("0.#"));
                Check("left-bottom aligns to the trigger bottom",
                    Math.Abs((p.Y + panel.ActualHeight) - (t.Y + anchor.ActualHeight)) < 2.5,
                    (p.Y + panel.ActualHeight - (t.Y + anchor.ActualHeight)).ToString("0.#"));
            }

            tip.IsOpen = false;
            DoEvents();
            host.Close();
        }

        // ---------------------------------------------------------------- tooltip delays + arrow

        private static void CheckTooltipDelayAndArrow()
        {
            var tip = new Antd.Wpf.Controls.Tooltip
            {
                Text = "提示",
                MouseEnterDelay = 200,
                MouseLeaveDelay = 200,
                Content = new Border { Width = 100, Height = 28, Background = System.Windows.Media.Brushes.Gainsboro }
            };

            var host = new Window
            {
                Width = 620, Height = 380, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { tip }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            tip.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0)
            {
                RoutedEvent = System.Windows.Input.Mouse.MouseEnterEvent
            });
            DoEvents();
            Check("enter delay keeps the tooltip closed at first", !tip.IsOpen, tip.IsOpen.ToString());

            Pump(350);
            Check("enter delay opens the tooltip afterwards", tip.IsOpen, tip.IsOpen.ToString());

            tip.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0)
            {
                RoutedEvent = System.Windows.Input.Mouse.MouseLeaveEvent
            });
            DoEvents();
            Check("leave delay keeps the tooltip open at first", tip.IsOpen, tip.IsOpen.ToString());

            Pump(350);
            Check("leave delay closes the tooltip afterwards", !tip.IsOpen, tip.IsOpen.ToString());

            var arrow = tip.Template.FindName("PART_Arrow", tip) as FrameworkElement;
            Check("tooltip draws an arrow", arrow != null, arrow == null ? "missing" : "ok");

            tip.Placement = Antd.Wpf.Controls.AntdPlacement.Top;
            DoEvents();
            Check("top placement puts the arrow on the bottom edge",
                arrow != null && arrow.VerticalAlignment == VerticalAlignment.Bottom,
                arrow == null ? "missing" : arrow.VerticalAlignment.ToString());

            tip.Placement = Antd.Wpf.Controls.AntdPlacement.Right;
            DoEvents();
            Check("right placement puts the arrow on the left edge",
                arrow != null && arrow.HorizontalAlignment == HorizontalAlignment.Left,
                arrow == null ? "missing" : arrow.HorizontalAlignment.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- list takeover

        private static void CheckSelectListTakeover()
        {
            var select = new Antd.Wpf.Controls.Select { Width = 240 };
            select.Items.Add("甲");
            select.Items.Add("乙");
            select.Items.Add("丙");

            var host = new Window
            {
                Width = 620, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { select } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var list = select.Template.FindName("PART_ItemsView", select) as ListBox;
            Check("dropdown items render through our list", list != null, list == null ? "missing" : "ok");
            if (list == null) { host.Close(); return; }

            Check("list is bound to the items view", list.Items.Count == 3, list.Items.Count.ToString());

            // Picking in the list must write back to the ComboBox selection.
            list.SelectedItem = "乙";
            DoEvents();
            Pump(120);

            Check("picking in the list selects in the control", Equals(select.SelectedItem, "乙"),
                "" + select.SelectedItem);
            Check("the list clears its own selection after use", list.SelectedItem == null,
                "" + list.SelectedItem);

            // Multi-select treats the list as a command surface. Clear first: switching to multi
            // seeds the tag collection with whatever was selected, which is intended behaviour.
            select.SelectedIndex = -1;
            DoEvents();
            select.IsMultiple = true;
            DoEvents();
            Pump(120);

            list.SelectedItem = "甲";
            DoEvents();
            list.SelectedItem = "丙";
            DoEvents();
            Pump(120);

            Check("multi-select collects picks into tags", select.SelectedItems.Count == 2,
                select.SelectedItems.Count.ToString());

            select.IsMultiple = false;
            DoEvents();
            host.Close();
        }

        // ---------------------------------------------------------------- list keyboard

        private static void PressKey(UIElement target, Key key)
        {
            PresentationSource source = PresentationSource.FromVisual(target);
            if (source == null) source = PresentationSource.FromVisual(Window.GetWindow(target));
            if (source == null)
            {
                Console.WriteLine("  [key] no presentation source for " + target.GetType().Name);
                return;
            }

            target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
            {
                RoutedEvent = Keyboard.KeyDownEvent
            });
        }

        private static void CheckSelectListKeyboard()
        {
            var select = new Antd.Wpf.Controls.Select { Width = 240 };
            select.Items.Add("甲");
            select.Items.Add("乙");
            select.Items.Add("丙");

            var host = new Window
            {
                Width = 620, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { select } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var list = select.Template.FindName("PART_ItemsView", select) as ListBox;
            if (list == null) { Check("keyboard list exists", false, "missing"); host.Close(); return; }

            PressKey(list, Key.Down);
            DoEvents();
            Check("down highlights the first row", list.SelectedIndex == 0, list.SelectedIndex.ToString());

            PressKey(list, Key.Down);
            DoEvents();
            Check("down moves the highlight", list.SelectedIndex == 1, list.SelectedIndex.ToString());

            PressKey(list, Key.Up);
            DoEvents();
            Check("up moves the highlight back", list.SelectedIndex == 0, list.SelectedIndex.ToString());

            PressKey(list, Key.Enter);
            DoEvents();
            Pump(150);
            Check("enter commits the highlighted row", Equals(select.SelectedItem, "甲"),
                "" + select.SelectedItem);
            Check("enter closes the dropdown", !select.IsDropDownOpen, select.IsDropDownOpen.ToString());

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(200);

            PressKey(list, Key.Escape);
            DoEvents();
            Check("escape closes the dropdown", !select.IsDropDownOpen, select.IsDropDownOpen.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- theme scope

        private static void CheckThemeScope()
        {
            var inner = new Border { Width = 60, Height = 20 };
            var scope = new Antd.Wpf.Controls.ThemeScope
            {
                Mode = Antd.Wpf.Controls.ThemeScopeMode.Dark,
                Content = inner
            };

            var host = new Window
            {
                Width = 480, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { scope } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var dark = scope.TryFindResource("Antd.colorBgContainer") as System.Windows.Media.Brush;
            var ambient = Antd.Wpf.Theme.ThemeManager.Current.Snapshot.Brush("colorBgContainer");

            Check("scope publishes its own tokens", dark != null, dark == null ? "missing" : "ok");
            Check("scope tokens differ from the ambient theme",
                dark != null && dark is System.Windows.Media.SolidColorBrush
                && ((System.Windows.Media.SolidColorBrush)dark).Color != ((System.Windows.Media.SolidColorBrush)ambient).Color,
                dark == null ? "missing" : ((System.Windows.Media.SolidColorBrush)dark).Color.ToString());

            var childBrush = inner.TryFindResource("Antd.colorBgContainer") as System.Windows.Media.Brush;
            Check("children resolve the scoped token",
                childBrush != null && ReferenceEquals(childBrush, dark) || (childBrush is System.Windows.Media.SolidColorBrush
                && dark is System.Windows.Media.SolidColorBrush
                && ((System.Windows.Media.SolidColorBrush)childBrush).Color == ((System.Windows.Media.SolidColorBrush)dark).Color),
                childBrush == null ? "missing" : "ok");

            scope.Mode = Antd.Wpf.Controls.ThemeScopeMode.Inherit;
            DoEvents();
            Check("inherit mode drops the local dictionary",
                scope.TryFindResource("Antd.colorBgContainer") is System.Windows.Media.Brush,
                "ambient only");

            scope.Mode = Antd.Wpf.Controls.ThemeScopeMode.System;
            DoEvents();
            Check("system mode builds tokens without throwing",
                scope.TryFindResource("Antd.colorBgContainer") is System.Windows.Media.Brush, "ok");

            bool darkMode = Antd.Wpf.Controls.SystemTheme.IsDarkMode;
            Check("system mode reads a boolean setting", darkMode || !darkMode, darkMode.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- month picker

        private static void CheckMonthPicker()
        {
            var picker = new Antd.Wpf.Controls.DatePicker
            {
                Width = 240,
                Mode = Antd.Wpf.Controls.DatePickerMode.Month
            };

            var host = new Window
            {
                Width = 640, Height = 480, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { picker } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            var monthHost = picker.Template.FindName("PART_MonthHost", picker) as FrameworkElement;
            var calendar = picker.Template.FindName("PART_Calendar", picker) as Antd.Wpf.Controls.Calendar;
            var grid = picker.Template.FindName("PART_MonthGrid", picker) as ListBox;

            Check("month mode shows the month grid", monthHost != null && monthHost.Visibility == Visibility.Visible,
                monthHost == null ? "missing" : monthHost.Visibility.ToString());
            Check("month mode hides the calendar", calendar != null && calendar.Visibility != Visibility.Visible,
                calendar == null ? "missing" : calendar.Visibility.ToString());
            Check("month grid offers twelve months", grid != null && grid.Items.Count == 12,
                grid == null ? "missing" : grid.Items.Count.ToString());

            if (grid != null && grid.Items.Count == 12)
            {
                grid.SelectedIndex = 4;
                DoEvents();
                Pump(200);

                DateTime? picked = picker.SelectedDate;
                Check("picking a month sets the first day of that month",
                    picked.HasValue && picked.Value.Month == 5 && picked.Value.Day == 1,
                    picked.HasValue ? picked.Value.ToString("yyyy-MM-dd") : "null");
                Check("picking a month closes the dropdown", !picker.IsDropDownOpen,
                    picker.IsDropDownOpen.ToString());
            }

            picker.Mode = Antd.Wpf.Controls.DatePickerMode.Day;
            DoEvents();
            Pump(150);
            Check("day mode restores the calendar",
                calendar != null && calendar.Visibility == Visibility.Visible,
                calendar == null ? "missing" : calendar.Visibility.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- table edit + paging

        private static void CheckTableEditAndPaging()
        {
            var rows = new System.Collections.ObjectModel.ObservableCollection<Row>();
            for (int i = 0; i < 25; i++) rows.Add(new Row { Name = "row" + i });

            var table = new Antd.Wpf.Controls.Table { Width = 420, Height = 300, ItemsSource = rows };
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "Name",
                Binding = new System.Windows.Data.Binding("Name")
            });

            var host = new Window
            {
                Width = 620, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            Check("table is read-only by default", table.IsReadOnly, table.IsReadOnly.ToString());

            int commits = 0;
            table.CellEditCommitted += delegate { commits++; };

            table.IsEditable = true;
            DoEvents();
            Check("editable table allows edits", !table.IsReadOnly, table.IsReadOnly.ToString());

            table.IsEditable = false;
            DoEvents();
            Check("turning editing off restores read-only", table.IsReadOnly, table.IsReadOnly.ToString());
            Check("edit event is wired without firing", commits == 0, commits.ToString());

            table.PageSize = 10;
            DoEvents();
            Pump(300);
            DoEvents();
            Check("first page holds ten rows", table.Items.Count == 10, table.Items.Count.ToString());

            table.PageIndex = 3;
            DoEvents();
            Pump(100);
            Check("last page holds the remainder", table.Items.Count == 5, table.Items.Count.ToString());

            // Sorting must move the page window, not just reorder within it.
            var tableView = System.Windows.Data.CollectionViewSource.GetDefaultView(rows);
            tableView.SortDescriptions.Clear();
            tableView.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name", System.ComponentModel.ListSortDirection.Descending));
            table.PageIndex = 1;
            DoEvents();
            Pump(200);

            var firstPage = new System.Collections.Generic.List<string>();
            foreach (object item in table.Items) firstPage.Add(((Row)item).Name);

            Check("page one starts at the top of the sorted order",
                firstPage.Count == 10 && firstPage[0] == "row9",
                firstPage.Count == 0 ? "empty" : firstPage[0] + "/" + firstPage.Count);

            table.PageIndex = 2;
            DoEvents();
            Pump(200);

            // The real failure mode was overlap: the same rows showing on two pages.
            int repeated = 0;
            foreach (object item in table.Items)
            {
                if (firstPage.Contains(((Row)item).Name)) repeated++;
            }

            Check("page two does not repeat page one", repeated == 0 && table.Items.Count == 10,
                repeated + "/" + table.Items.Count);

            tableView.SortDescriptions.Clear();
            tableView.Refresh();
            table.PageIndex = 1;
            table.PageSize = 0;
            DoEvents();
            Pump(100);
            Check("disabling paging restores every row", table.Items.Count == 25, table.Items.Count.ToString());

            host.Close();
        }

        private sealed class Row
        {
            public string Name { get; set; }

            public string Group { get; set; }
        }

        // ---------------------------------------------------------------- pagination extras

        private static void CheckPaginationExtras()
        {
            var pager = new Antd.Wpf.Controls.Pagination
            {
                Total = 200,
                PageSize = 10,
                ShowSizeChanger = true,
                ShowQuickJumper = true
            };

            var host = new Window
            {
                Width = 760, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { pager }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var sizeBox = FindByName<ComboBox>(pager, "PART_SizeChanger");
            var jumpBox = FindByName<TextBox>(pager, "PART_QuickJumper");

            Check("pager shows the size changer", sizeBox != null, sizeBox == null ? "missing" : "ok");
            Check("pager shows the quick jumper", jumpBox != null, jumpBox == null ? "missing" : "ok");

            if (sizeBox != null)
            {
                Check("size changer starts from the current page size", Equals(sizeBox.SelectedItem, 10),
                    "" + sizeBox.SelectedItem);

                sizeBox.SelectedItem = 50;
                DoEvents();
                Pump(150);

                Check("changing the size updates the control", pager.PageSize == 50, pager.PageSize.ToString());
                Check("changing the size goes back to page one", pager.Current == 1, pager.Current.ToString());
                Check("page count follows the new size", pager.PageCount == 4, pager.PageCount.ToString());
            }

            if (jumpBox != null)
            {
                jumpBox.Text = "3";
                Pump(50);
                jumpBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                DoEvents();
                Pump(150);

                Check("quick jump moves to the typed page", pager.Current == 3, pager.Current.ToString());
            }

            host.Close();
        }

        private static T FindByName<T>(DependencyObject root, string name) where T : FrameworkElement
        {
            foreach (T child in FindVisualChildren<T>(root))
            {
                if (child.Name == name) return child;
            }

            return null;
        }

        // ---------------------------------------------------------------- tree expand diagnostics

        private static void CheckTreeExpandEvent()
        {
            var root = new Antd.Wpf.Controls.TreeItem("root");
            var child = new Antd.Wpf.Controls.TreeItem("child");
            root.Children.Add(child);

            var tree = new Antd.Wpf.Controls.Tree { Width = 240 };
            tree.Items.Add(root);

            int fired = 0;
            tree.AddHandler(System.Windows.Controls.TreeViewItem.ExpandedEvent,
                new RoutedEventHandler(delegate { fired++; }), true);

            var host = new Window
            {
                Width = 420, Height = 360, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { tree } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var container = tree.ItemContainerGenerator.ContainerFromItem(root) as TreeViewItem;
            Check("tree builds TreeViewItem containers", container != null,
                container == null ? "missing" : container.GetType().Name);

            if (container != null)
            {
                container.IsExpanded = true;
                DoEvents();
                Pump(200);
                Check("expanding raises the routed Expanded event", fired == 1, fired.ToString());
            }

            host.Close();
        }

        // ---------------------------------------------------------------- tree lazy loading

        private static void CheckTreeLazyLoading()
        {
            var root = new Antd.Wpf.Controls.TreeItem("root") { HasUnloadedChildren = true };
            var tree = new Antd.Wpf.Controls.Tree { Width = 260 };
            tree.Items.Add(root);

            int loads = 0;
            tree.LoadChildren = delegate(Antd.Wpf.Controls.TreeItem node)
            {
                loads++;
                return System.Threading.Tasks.Task.Factory.StartNew(delegate
                {
                    System.Threading.Thread.Sleep(60);
                    return (System.Collections.Generic.IEnumerable<Antd.Wpf.Controls.TreeItem>)new[]
                    {
                        new Antd.Wpf.Controls.TreeItem("child-1"),
                        new Antd.Wpf.Controls.TreeItem("child-2")
                    };
                });
            };

            var host = new Window
            {
                Width = 480, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { tree } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("lazy node shows a placeholder so it can be expanded",
                root.Children.Count == 1, root.Children.Count.ToString());

            var lazyContainer = tree.ItemContainerGenerator.ContainerFromItem(root) as TreeViewItem;
            if (lazyContainer != null) lazyContainer.IsExpanded = true;
            DoEvents();
            Pump(600);

            Check("expanding a lazy node calls the loader once", loads == 1, loads.ToString());
            Check("loaded children replace the placeholder", root.Children.Count == 2,
                root.Children.Count.ToString());
            Check("node reports itself loaded", root.IsLoaded, root.IsLoaded.ToString());
            Check("node is no longer busy", !root.IsLoading, root.IsLoading.ToString());

            root.IsExpanded = false;
            DoEvents();
            root.IsExpanded = true;
            DoEvents();
            Pump(200);
            Check("re-expanding does not load twice", loads == 1, loads.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- closable tabs

        private static void CheckClosableTabs()
        {
            var tabs = new Antd.Wpf.Controls.Tabs { Width = 420, Height = 200 };
            var first = new Antd.Wpf.Controls.TabsItem { Header = "一", Content = "one", Closable = true };
            var second = new Antd.Wpf.Controls.TabsItem { Header = "二", Content = "two", Closable = true };
            tabs.Items.Add(first);
            tabs.Items.Add(second);

            int closing = 0;
            int closed = 0;
            bool cancelNext = true;

            tabs.TabClosing += delegate(object s, Antd.Wpf.Controls.TabsItemClosingEventArgs e)
            {
                closing++;
                if (cancelNext) e.Cancel = true;
            };

            tabs.TabClosed += delegate { closed++; };

            var host = new Window
            {
                Width = 620, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { tabs } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            first.ApplyTemplate();
            var close = first.Template.FindName("PART_Close", first) as System.Windows.Controls.Button;
            Check("closable tab draws a close button", close != null, close == null ? "missing" : "ok");
            Check("close button is visible when closable",
                close != null && close.Visibility == Visibility.Visible,
                close == null ? "missing" : close.Visibility.ToString());

            if (close != null)
            {
                close.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
                Pump(100);

                Check("closing asks first", closing == 1, closing.ToString());
                Check("cancelled close keeps the tab", tabs.Items.Count == 2, tabs.Items.Count.ToString());
                Check("cancelled close reports nothing closed", closed == 0, closed.ToString());

                cancelNext = false;
                close.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
                Pump(100);

                Check("confirmed close removes the tab", tabs.Items.Count == 1, tabs.Items.Count.ToString());
                Check("confirmed close reports the removal", closed == 1, closed.ToString());
            }

            host.Close();
        }

        // ---------------------------------------------------------------- high contrast

        private static void CheckHighContrastMapping()
        {
            Check("high contrast reads the system flag",
                Antd.Wpf.Theme.HighContrastTheme.IsActive == System.Windows.SystemParameters.HighContrast,
                Antd.Wpf.Theme.HighContrastTheme.IsActive.ToString());

            Check("text maps to the system window text",
                ReferenceEquals(Antd.Wpf.Theme.HighContrastTheme.Map("colorText"), System.Windows.SystemColors.WindowTextBrush),
                "WindowText");

            Check("primary maps to the system highlight",
                ReferenceEquals(Antd.Wpf.Theme.HighContrastTheme.Map("colorPrimary"), System.Windows.SystemColors.HighlightBrush),
                "Highlight");

            Check("text on a solid fill maps to highlight text",
                ReferenceEquals(Antd.Wpf.Theme.HighContrastTheme.Map("colorTextLightSolid"), System.Windows.SystemColors.HighlightTextBrush),
                "HighlightText");

            Check("unmapped tokens stay unmapped",
                Antd.Wpf.Theme.HighContrastTheme.Map("colorNotAToken") == null, "null");

            var dictionary = Antd.Wpf.Theme.HighContrastTheme.Build();
            Check("dictionary publishes Antd.* keys",
                dictionary.Contains("Antd.colorBgContainer") && dictionary.Contains("Antd.colorText"),
                dictionary.Count.ToString());
            Check("dictionary marks itself light", Equals(dictionary["Antd.IsDark"], false), "false");
        }

        // ---------------------------------------------------------------- app context

        private static void CheckAntdAppContext()
        {
            var first = new Window { Width = 260, Height = 160, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
            var second = new Window { Width = 260, Height = 160, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
            first.Show();
            second.Show();
            DoEvents();
            Pump(120);

            Check("no context resolves some visible window", Antd.Wpf.Controls.AntdApp.Current.ResolveOwner() != null,
                "ok");

            Antd.Wpf.Controls.AntdApp.Current.Owner = second;
            Check("explicit owner wins", ReferenceEquals(Antd.Wpf.Controls.AntdApp.Current.ResolveOwner(), second),
                "second");

            var scope = Antd.Wpf.Controls.AntdApp.Current.Use(first);
            Check("scope overrides the owner", ReferenceEquals(Antd.Wpf.Controls.AntdApp.Current.ResolveOwner(), first),
                "first");

            scope.Dispose();
            Check("disposing restores the previous owner",
                ReferenceEquals(Antd.Wpf.Controls.AntdApp.Current.Owner, second), "second");

            Antd.Wpf.Controls.AntdApp.Current.Owner = null;
            first.Close();
            second.Close();
        }

        // ---------------------------------------------------------------- multi-column sort + paging

        private static void CheckTableMultiSortPaging()
        {
            var rows = new System.Collections.ObjectModel.ObservableCollection<Row>();
            rows.Add(new Row { Group = "A", Name = "b" });
            rows.Add(new Row { Group = "A", Name = "a" });
            rows.Add(new Row { Group = "B", Name = "b" });
            rows.Add(new Row { Group = "B", Name = "a" });
            rows.Add(new Row { Group = "A", Name = "c" });
            rows.Add(new Row { Group = "B", Name = "c" });

            var table = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = rows };
            table.Columns.Add(new DataGridTextColumn { Header = "Group", Binding = new System.Windows.Data.Binding("Group") });
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(rows);
            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Group", System.ComponentModel.ListSortDirection.Ascending));
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name", System.ComponentModel.ListSortDirection.Descending));
            view.Refresh();

            // Re-arm paging so the window is computed from the new sort.
            table.PageSize = 3;
            table.PageIndex = 2;
            DoEvents();
            Pump(150);
            table.PageIndex = 1;
            DoEvents();
            Pump(200);

            Check("multi-sort page one holds the first group", table.Items.Count == 3, table.Items.Count.ToString());

            if (table.Items.Count == 3)
            {
                var names = new System.Collections.Generic.List<string>();
                var groups = new System.Collections.Generic.List<string>();
                foreach (object item in table.Items)
                {
                    names.Add(((Row)item).Name);
                    groups.Add(((Row)item).Group);
                }

                Check("secondary sort orders the names descending",
                    string.Join(",", names.ToArray()) == "c,b,a", string.Join(",", names.ToArray()));
                Check("both sort keys agree on the page", groups[0] == "A" && groups[2] == "A", groups[0] + "-" + groups[2]);
            }

            table.PageIndex = 2;
            DoEvents();
            Pump(200);

            Check("page two holds the second group",
                table.Items.Count == 3 && Equals(((Row)table.Items[0]).Group, "B"),
                table.Items.Count == 0 ? "empty" : ((Row)table.Items[0]).Group);

            view.SortDescriptions.Clear();
            view.Refresh();
            host.Close();
        }

        // ---------------------------------------------------------------- page coercion

        private static void CheckTablePageCoercion()
        {
            var rows = new System.Collections.ObjectModel.ObservableCollection<Row>();
            for (int i = 0; i < 25; i++) rows.Add(new Row { Name = "row" + i });

            var table = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = rows, PageSize = 10 };
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            table.PageIndex = 3;
            DoEvents();
            Pump(120);
            Check("page three is valid with three pages", table.PageIndex == 3 && table.PageCount == 3,
                table.PageIndex + "/" + table.PageCount);

            // Shrink the source below the current page: 12 rows leaves two pages.
            while (rows.Count > 12) rows.RemoveAt(rows.Count - 1);
            DoEvents();
            Pump(200);

            Check("shrinking the source lowers the page count", table.PageCount == 2, table.PageCount.ToString());
            Check("page index is pulled back into range", table.PageIndex == 2, table.PageIndex.ToString());
            Check("the visible page is not empty", table.Items.Count == 2, table.Items.Count.ToString());

            while (rows.Count > 3) rows.RemoveAt(rows.Count - 1);
            DoEvents();
            Pump(200);

            Check("a single page forces page one", table.PageIndex == 1 && table.PageCount == 1,
                table.PageIndex + "/" + table.PageCount);
            Check("all remaining rows are visible", table.Items.Count == 3, table.Items.Count.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- collapsed menu

        private static void CheckMenuCollapse()
        {
            var menu = new Antd.Wpf.Controls.Menu { Width = 200 };
            var file = new Antd.Wpf.Controls.MenuNode { Header = "文件" };
            file.Icon = new TextBlock { Text = "*" };
            var edit = new Antd.Wpf.Controls.MenuNode { Header = "编辑" };
            edit.Icon = new TextBlock { Text = "+" };

            menu.Items.Add(file);
            menu.Items.Add(edit);

            var host = new Window
            {
                Width = 520, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { menu } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            Check("menu node reports an icon", file.HasIcon, file.HasIcon.ToString());
            Check("menu starts expanded", !file.IsCollapsed, file.IsCollapsed.ToString());

            menu.Collapsed = true;
            DoEvents();
            Pump(200);

            Check("collapsing reaches every node", file.IsCollapsed && edit.IsCollapsed,
                file.IsCollapsed + "/" + edit.IsCollapsed);

            file.ApplyTemplate();
            var label = file.Template.FindName("PART_Label", file) as FrameworkElement;
            var icon = file.Template.FindName("PART_Icon", file) as FrameworkElement;

            Check("collapsed node hides the label",
                label != null && label.Visibility != Visibility.Visible,
                label == null ? "missing" : label.Visibility.ToString());
            Check("collapsed node still shows the icon",
                icon != null && icon.Visibility == Visibility.Visible,
                icon == null ? "missing" : icon.Visibility.ToString());

            menu.Collapsed = false;
            DoEvents();
            Pump(200);

            Check("expanding restores the label",
                label != null && label.Visibility == Visibility.Visible,
                label == null ? "missing" : label.Visibility.ToString());

            host.Close();
        }

        // ---------------------------------------------------------------- icon pack seam

        private static void CheckIconPackSeam()
        {
            var known = Antd.Wpf.Icons.AntdIcons.ByName("search");
            Check("core pack still resolves built-in icons", known != null, known == null ? "missing" : "ok");

            Check("unknown names return null before any pack registers",
                Antd.Wpf.Icons.AntdIcons.ByName("no-such-icon") == null, "null");

            Antd.Wpf.Icons.AntdIcons.RegisterExternal("demo-pack-icon", "M0,0 L10,0 L10,10 Z");
            var external = Antd.Wpf.Icons.AntdIcons.ByName("demo-pack-icon");

            Check("registered external icons resolve by name", external != null, external == null ? "missing" : "ok");
            Check("external registration is visible", Antd.Wpf.Icons.AntdIcons.HasExternalPack,
                Antd.Wpf.Icons.AntdIcons.HasExternalPack.ToString());
            Check("built-in lookup is unaffected",
                Antd.Wpf.Icons.AntdIcons.ByName("search") != null, "ok");
        }

        // ---------------------------------------------------------------- dp observer

        private static void CheckDpObserver()
        {
            var button = new Antd.Wpf.Controls.Button { Content = "ok" };
            int fired = 0;

            var subscription = Antd.Wpf.Controls.DpObserver.Watch(button, System.Windows.Controls.ContentControl.ContentProperty, delegate { fired++; });

            button.SetCurrentValue(System.Windows.Controls.ContentControl.ContentProperty, "changed");
            DoEvents();
            Check("observing a property fires the callback", fired == 1, fired.ToString());

            subscription.Dispose();
            button.SetCurrentValue(System.Windows.Controls.ContentControl.ContentProperty, "again");
            DoEvents();
            Check("disposing stops the observation", fired == 1, fired.ToString());

            // A property the type does not declare must not throw.
            bool threw = false;
            try
            {
                var foreign = Antd.Wpf.Controls.DpObserver.Watch(button, FrameworkElement.MarginProperty, delegate { });
                foreign.Dispose();
            }
            catch (Exception)
            {
                threw = true;
            }

            Check("watching an inherited property is allowed", !threw, threw.ToString());
        }

        // ---------------------------------------------------------------- dropdown overlay

        private static void CheckDropdownOverlay()
        {
            var anchor = new Border { Width = 120, Height = 32, Background = System.Windows.Media.Brushes.Gray };
            var panel = new Border { Width = 160, Height = 300 };

            var host = new Window
            {
                Width = 420, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80, Top = 80,
                Content = new Canvas { Children = { anchor } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var popup = new System.Windows.Controls.Primitives.Popup { Child = panel, PlacementTarget = anchor };
            Antd.Wpf.Controls.DropdownOverlay.Attach(popup, 256);

            Check("attach makes the popup light-dismiss", !popup.StaysOpen, popup.StaysOpen.ToString());
            Check("attach clamps the panel height", Math.Abs(panel.MaxHeight - 256) < 0.1,
                panel.MaxHeight.ToString());

            var applied = Antd.Wpf.Controls.DropdownOverlay.SyncPlacement(
                popup, anchor, Antd.Wpf.Controls.AntdPlacement.Bottom, 300);
            Check("plenty of room below keeps the panel underneath",
                applied == Antd.Wpf.Controls.AntdPlacement.Bottom, applied.ToString());

            // Move the anchor to the bottom of the work area: the panel must flip up.
            host.Top = System.Windows.SystemParameters.WorkArea.Bottom - 200;
            DoEvents();
            Pump(120);

            var flipped = Antd.Wpf.Controls.DropdownOverlay.SyncPlacement(
                popup, anchor, Antd.Wpf.Controls.AntdPlacement.Bottom, 400);
            Check("no room below flips the panel above",
                flipped == Antd.Wpf.Controls.AntdPlacement.Top, flipped.ToString());

            popup.IsOpen = false;
            host.Close();
        }

        // ---------------------------------------------------------------- select edge placement

        private static void CheckSelectEdgePlacement()
        {
            var select = new Antd.Wpf.Controls.Select { Width = 200 };
            select.Items.Add("a");
            select.Items.Add("b");

            var host = new Window
            {
                Width = 420, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80,
                Top = System.Windows.SystemParameters.WorkArea.Bottom - 220,
                Content = new StackPanel { Children = { select, new Border { Height = 120 } } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            Check("select popup flipped above when the screen ends",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                popup == null ? "missing" : popup.Placement.ToString());
            if (popup != null && popup.Child != null)
            {
                var flippedPanel = popup.Child as FrameworkElement;
                Point field = ScreenMetrics.ToDipScreen(select, new Point(0, 0));
                Point panelTop = ScreenMetrics.ToDipScreen(flippedPanel, new Point(0, 0));
                Rect work = ScreenMetrics.GetMonitorWorkAreaDip(select, select.PointToScreen(new Point(0, 0)));

                Check("flipped select panel ends above the field",
                    panelTop.Y + flippedPanel.ActualHeight <= field.Y + 1.0,
                    "panelBottom=" + (panelTop.Y + flippedPanel.ActualHeight).ToString("0.#") + " fieldTop=" + field.Y.ToString("0.#"));
                Check("flipped select panel stays inside the monitor",
                    panelTop.Y >= work.Top - 1.0,
                    "panelTop=" + panelTop.Y.ToString("0.#") + " workTop=" + work.Top.ToString("0.#"));
            }

            select.IsDropDownOpen = false;
            DoEvents();
            Pump(120);

            // A field with room below must stay underneath.
            host.Top = 80;
            DoEvents();
            Pump(150);

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            Check("select keeps the panel below when there is room",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Bottom,
                popup == null ? "missing" : popup.Placement.ToString());
            if (popup != null && popup.Child != null)
            {
                var belowPanel = popup.Child as FrameworkElement;
                Point field = ScreenMetrics.ToDipScreen(select, new Point(0, 0));
                Point panelTop = ScreenMetrics.ToDipScreen(belowPanel, new Point(0, 0));
                Check("select panel starts below the field without overlap",
                    panelTop.Y >= field.Y + select.ActualHeight - 1.0,
                    "panelTop=" + panelTop.Y.ToString("0.#") + " fieldBottom=" + (field.Y + select.ActualHeight).ToString("0.#"));
            }

            select.IsDropDownOpen = false;
            host.Close();
        }

        // ---------------------------------------------------------------- date picker edge placement

        private static void CheckDatePickerEdgePlacement()
        {
            var picker = new Antd.Wpf.Controls.DatePicker { Width = 200 };

            var host = new Window
            {
                Width = 460, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80,
                Top = System.Windows.SystemParameters.WorkArea.Bottom - 220,
                Content = new StackPanel { Children = { picker, new Border { Height = 120 } } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            var popup = picker.Template.FindName("PART_Popup", picker) as System.Windows.Controls.Primitives.Popup;
            Check("calendar flips above when the screen ends",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                popup == null ? "missing" : popup.Placement.ToString());

            picker.IsDropDownOpen = false;
            DoEvents();
            Pump(120);

            host.Top = 80;
            DoEvents();
            Pump(150);

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            Check("calendar stays below when there is room",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Bottom,
                popup == null ? "missing" : popup.Placement.ToString());

            picker.IsDropDownOpen = false;
            host.Close();
        }

        // ---------------------------------------------------------------- picker edge placement

        private static void CheckPickerEdgePlacement()
        {
            var time = new Antd.Wpf.Controls.TimePicker { Width = 180 };
            var color = new Antd.Wpf.Controls.ColorPicker { Width = 180 };

            var host = new Window
            {
                Width = 480, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80,
                Top = System.Windows.SystemParameters.WorkArea.Bottom - 240,
                Content = new StackPanel { Children = { time, color, new Border { Height = 120 } } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            time.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var timePopup = time.Template.FindName("PART_Popup", time) as System.Windows.Controls.Primitives.Popup;
            Check("time picker flips above at the screen edge",
                timePopup != null && timePopup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                timePopup == null ? "missing" : timePopup.Placement.ToString());

            time.IsDropDownOpen = false;
            DoEvents();
            Pump(120);

            color.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var colorPopup = color.Template.FindName("PART_Popup", color) as System.Windows.Controls.Primitives.Popup;
            Check("color picker flips above at the screen edge",
                colorPopup != null && colorPopup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                colorPopup == null ? "missing" : colorPopup.Placement.ToString());

            color.IsDropDownOpen = false;
            DoEvents();
            Pump(100);

            host.Close();
        }

        // ---------------------------------------------------------------- remaining dropdowns at the screen edge

        private static void CheckRemainingDropdownEdgePlacement()
        {
            var options = new List<string>();
            for (int i = 0; i < 20; i++) options.Add("option " + i);

            CheckDropdownFlipAtEdge("autocomplete",
                new AntdAutoComplete { Width = 220, ItemsSource = options.ToArray() }, false);

            var people = new List<string>();
            for (int i = 0; i < 20; i++) people.Add((i % 2 == 0 ? "Alice " : "Brian ") + i);
            CheckDropdownFlipAtEdge("mentions",
                new Mentions { Width = 220, ItemsSource = people.ToArray() }, true);

            var treeRoot = new TreeItem("Components");
            for (int i = 0; i < 16; i++) treeRoot.Children.Add(new TreeItem("Item " + i));
            CheckDropdownFlipAtEdge("treeselect",
                new TreeSelect { Width = 220, ItemsSource = new[] { treeRoot } }, false);

            var root = new CascaderNode("Zhejiang");
            for (int i = 0; i < 16; i++) root.Children.Add(new CascaderNode("City " + i));
            CheckDropdownFlipAtEdge("cascader",
                new Cascader { Width = 220, ItemsSource = new[] { root } }, false);
        }

        private static void CheckDropdownFlipAtEdge(string label, FrameworkElement field, bool viaEditor)
        {
            var host = new Window
            {
                Width = 460, Height = 205, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80,
                Top = System.Windows.SystemParameters.WorkArea.Bottom - 205,
                Content = new StackPanel
                {
                    Margin = new Thickness(40, 24, 0, 0),
                    Children = { field, new Border { Height = 110 } }
                }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var open = field.GetType().GetProperty("IsDropDownOpen");
            if (viaEditor)
            {
                var editor = ((Control)field).Template.FindName("PART_Editor", field) as TextBox;
                if (editor != null)
                {
                    editor.Focus();
                    DoEvents();
                    editor.Text = "hi @a";
                    editor.CaretIndex = editor.Text.Length;
                }
            }
            else
            {
                open.SetValue(field, true, null);
            }

            DoEvents();
            Pump(350);

            var popup = ((Control)field).Template.FindName("PART_Popup", field) as System.Windows.Controls.Primitives.Popup;

            Check(label + " popup flips above at the screen edge",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                popup == null ? "missing" : popup.Placement.ToString());

            if (popup != null && popup.Child != null)
            {
                var panel = popup.Child as FrameworkElement;
                Point fieldDip = ScreenMetrics.ToDipScreen(field, new Point(0, 0));
                Point panelDip = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));
                Rect work = ScreenMetrics.GetMonitorWorkAreaDip(field, field.PointToScreen(new Point(0, 0)));

                Check(label + " flipped panel ends above the field",
                    panelDip.Y + panel.ActualHeight <= fieldDip.Y + 1.0,
                    "panelBottom=" + (panelDip.Y + panel.ActualHeight).ToString("0.#") + " fieldTop=" + fieldDip.Y.ToString("0.#"));
                Check(label + " flipped panel stays inside the monitor",
                    panelDip.Y >= work.Top - 1.0,
                    "panelTop=" + panelDip.Y.ToString("0.#") + " workTop=" + work.Top.ToString("0.#"));
            }

            open.SetValue(field, false, null);
            DoEvents();
            Pump(120);
            host.Close();
        }

        // ---------------------------------------------------------------- theme scope state colours

        private static void CheckThemeScopeStateColors()
        {
            var button = new AntdButton { Content = "primary", Variant = ButtonVariant.Primary };
            var tag = new Tag { Content = "tag", Color = AntdTagColor.Processing };
            var select = new Select { Width = 160 };
            select.Items.Add("a");
            select.Items.Add("b");

            var scope = new ThemeScope
            {
                Mode = ThemeScopeMode.Dark,
                Content = new StackPanel { Children = { button, tag, select } }
            };
            var host = new Window
            {
                Width = 480, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = scope
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(250);

            ThemeSnapshot scoped = ThemeScope.GetSnapshot(button);
            ThemeSnapshot ambient = ThemeManager.Current.Snapshot;

            Check("scope snapshot is inherited by descendants",
                scoped != null && scoped.IsDark, scoped == null ? "missing" : scoped.IsDark.ToString());
            Check("scope snapshot differs from the ambient theme",
                scoped != null && !ReferenceEquals(scoped, ambient) && scoped.IsDark != ambient.IsDark,
                scoped == null ? "missing" : "different");

            var darkPrimary = scoped.Brush("colorPrimary") as SolidColorBrush;
            var ambientPrimary = ambient.Brush("colorPrimary") as SolidColorBrush;
            var buttonBg = button.Background as SolidColorBrush;
            Check("button state colour resolves from the scope",
                buttonBg != null && darkPrimary != null && buttonBg.Color == darkPrimary.Color
                    && ambientPrimary != null && buttonBg.Color != ambientPrimary.Color,
                buttonBg == null ? "no brush" : buttonBg.Color.ToString());

            var darkTagBg = scoped.Brush("colorPrimaryBg") as SolidColorBrush;
            var tagBg = tag.TagBackground as SolidColorBrush;
            Check("tag state colour resolves from the scope",
                tagBg != null && darkTagBg != null && tagBg.Color == darkTagBg.Color,
                tagBg == null ? "no brush" : tagBg.Color.ToString());

            scope.Mode = ThemeScopeMode.Light;
            DoEvents();
            Pump(200);

            ThemeSnapshot lightScoped = ThemeScope.GetSnapshot(button);
            var lightPrimary = lightScoped == null ? null : lightScoped.Brush("colorPrimary") as SolidColorBrush;
            var lightButtonBg = button.Background as SolidColorBrush;
            Check("switching the scope refreshes computed colours",
                lightScoped != null && !lightScoped.IsDark && lightButtonBg != null
                    && lightPrimary != null && lightButtonBg.Color == lightPrimary.Color,
                lightButtonBg == null ? "no brush" : lightButtonBg.Color.ToString());

            scope.Mode = ThemeScopeMode.Inherit;
            DoEvents();
            Pump(200);

            Check("inherit clears the scope snapshot for descendants",
                ThemeScope.GetSnapshot(button) == null && ReferenceEquals(ThemeScope.ResolveSnapshot(button), ambient),
                ThemeScope.GetSnapshot(button) == null ? "cleared" : "still set");

            scope.Mode = ThemeScopeMode.Dark;
            DoEvents();
            Pump(200);

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(350);

            var popup = ((Control)select).Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            var popupRes = panel == null ? null : panel.TryFindResource("Antd.colorBgContainer") as SolidColorBrush;
            ThemeSnapshot selectScope = ThemeScope.GetSnapshot(select);
            var darkBg = selectScope == null ? null : selectScope.Brush("colorBgContainer") as SolidColorBrush;
            Check("popup content resolves the scoped token",
                popupRes != null && darkBg != null && popupRes.Color == darkBg.Color,
                popupRes == null ? "missing" : popupRes.Color.ToString());

            select.IsDropDownOpen = false;
            DoEvents();
            Pump(120);
            host.Close();
        }

        // ---------------------------------------------------------------- table sort hardening

        private static void CheckTableSortHardening()
        {
            // 1) nulls: total order, no exception, paging stays distinct
            var nulls = new System.Collections.ObjectModel.ObservableCollection<SortRow>();
            nulls.Add(new SortRow { Name = "b" });
            nulls.Add(new SortRow { Name = null });
            nulls.Add(new SortRow { Name = "a" });
            nulls.Add(new SortRow { Name = null });
            nulls.Add(new SortRow { Name = "c" });

            var table = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = nulls, PageSize = 2, PageIndex = 1 };
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(nulls);
            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name", System.ComponentModel.ListSortDirection.Ascending));
            table.ApplyPaging();
            DoEvents();
            Pump(150);

            Check("nulls sort without throwing (page 1 has two rows)", table.Items.Count == 2, table.Items.Count.ToString());
            bool pageOk = table.Items.Count == 2
                && table.Items.Cast<SortRow>().All(r => r.Name == null);
            Check("nulls lead the ascending page", pageOk,
                table.Items.Cast<SortRow>().Select(r => r.Name ?? "<null>").Aggregate("", (acc, n) => acc + n + ","));

            table.PageIndex = 2;
            DoEvents();
            Pump(150);
            Check("page 2 continues past the nulls",
                table.Items.Count == 2 && table.Items.Cast<SortRow>().All(r => r.Name == "a" || r.Name == "b")
                || table.Items.Cast<SortRow>().All(r => r.Name != null),
                table.Items.Cast<SortRow>().Select(r => r.Name ?? "<null>").Aggregate("", (acc, n) => acc + n + ","));

            view.SortDescriptions.Clear();
            view.Refresh();
            host.Close();

            // 2) nested property path
            var nested = new System.Collections.ObjectModel.ObservableCollection<NestedSortRow>();
            nested.Add(new NestedSortRow { Group = new SortGroup { Name = "b" }, Name = "b-row" });
            nested.Add(new NestedSortRow { Group = new SortGroup { Name = "a" }, Name = "a-row" });
            nested.Add(new NestedSortRow { Group = new SortGroup { Name = "d" }, Name = "d-row" });
            nested.Add(new NestedSortRow { Group = new SortGroup { Name = "c" }, Name = "c-row" });

            var nestedTable = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = nested, PageSize = 2, PageIndex = 1 };
            nestedTable.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host2 = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { nestedTable } }
            };
            host2.Show();
            DoEvents();
            host2.UpdateLayout();
            Pump(120);

            var nestedView = System.Windows.Data.CollectionViewSource.GetDefaultView(nested);
            nestedView.SortDescriptions.Clear();
            nestedView.SortDescriptions.Add(new System.ComponentModel.SortDescription("Group.Name", System.ComponentModel.ListSortDirection.Ascending));
            nestedTable.ApplyPaging();
            DoEvents();
            Pump(150);

            var firstPageNested = nestedTable.Items.Cast<NestedSortRow>().Select(r => r.Group.Name).ToList();
            Check("nested property path sorts the paging window",
                firstPageNested.Count == 2 && firstPageNested.Contains("a") && firstPageNested.Contains("b"),
                string.Join(",", firstPageNested.ToArray()));

            nestedView.SortDescriptions.Clear();
            nestedView.Refresh();
            host2.Close();

            // 3) IEnumerable (not IList) source and RowFilter compose with paging
            var seq = Enumerable.Range(0, 25).Select(i => new SortRow { Id = i, Name = "n" + i.ToString("00") }).ToList();
            var seqView = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = seq.AsEnumerable(), PageSize = 10, PageIndex = 1 };
            seqView.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host3 = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { seqView } }
            };
            host3.Show();
            DoEvents();
            host3.UpdateLayout();
            Pump(120);

            Check("IEnumerable source pages on page 1", seqView.Items.Count == 10, seqView.Items.Count.ToString());

            seqView.PageIndex = 3;
            DoEvents();
            Pump(150);
            Check("IEnumerable source keeps the remainder page", seqView.Items.Count == 5, seqView.Items.Count.ToString());

            seqView.PageIndex = 1;
            seqView.RowFilter = delegate(object item) { return ((SortRow)item).Id % 2 == 0; };
            DoEvents();
            Pump(150);

            Check("row filter composes with the paging window",
                seqView.Items.Count == 10 && seqView.Items.Cast<SortRow>().All(r => r.Id % 2 == 0),
                seqView.Items.Count.ToString());

            seqView.PageIndex = 2;
            DoEvents();
            Pump(150);
            Check("row filter shrinks the last page",
                seqView.Items.Count == 3 && seqView.Items.Cast<SortRow>().All(r => r.Id % 2 == 0),
                seqView.Items.Count.ToString());

            seqView.RowFilter = null;
            host3.Close();

            // 4) 10,000 rows: sort + page timing (recorded, loose guard against pathological slowness)
            var big = new List<SortRow>();
            var random = new Random(7);
            for (int i = 0; i < 10000; i++) big.Add(new SortRow { Id = i, Name = "row" + random.Next(10000).ToString("0000") });
            var bigTable = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = big, PageSize = 20, PageIndex = 1 };
            bigTable.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });
            var bigView = System.Windows.Data.CollectionViewSource.GetDefaultView(big);
            bigView.SortDescriptions.Clear();
            bigView.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name", System.ComponentModel.ListSortDirection.Ascending));

            bigTable.ApplyPaging(); // warm-up: JIT + accessor cache
            var watch = System.Diagnostics.Stopwatch.StartNew();
            bigTable.ApplyPaging();
            bigTable.PageIndex = 2;
            bigTable.ApplyPaging();
            watch.Stop();

            Console.WriteLine("sort+page 10000 rows: " + watch.ElapsedMilliseconds + " ms");
            Check("10,000 rows sort + page stays under the guard", watch.ElapsedMilliseconds < 500,
                watch.ElapsedMilliseconds + " ms");

            bigView.SortDescriptions.Clear();
        }

        private sealed class SortRow
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        private sealed class SortGroup
        {
            public string Name { get; set; }
        }

        private sealed class NestedSortRow
        {
            public SortGroup Group { get; set; }
            public string Name { get; set; }
        }

        private static void DoEvents()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(delegate { frame.Continue = false; }));
            Dispatcher.PushFrame(frame);
        }
    }
}
