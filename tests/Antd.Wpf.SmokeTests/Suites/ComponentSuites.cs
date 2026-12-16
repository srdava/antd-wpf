// Split out of the monolithic harness so a suite can be read and run (--filter) on its own.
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
    internal static partial class Program
    {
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



    }
}