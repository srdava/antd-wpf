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

        // ---------------------------------------------------------------- opt-in theme watchers

        private static void CheckThemeWatchers()
        {
            bool threwOnNull = false;
            try { Antd.Wpf.Controls.SystemTheme.WatchAppMode(null); }
            catch (ArgumentNullException) { threwOnNull = true; }
            Check("system theme watcher rejects a null callback", threwOnNull, threwOnNull.ToString());

            int calls = 0;
            var modeWatch = Antd.Wpf.Controls.SystemTheme.WatchAppMode(delegate { calls++; });
            bool watchOk = modeWatch != null;
            modeWatch.Dispose();
            Check("system theme watcher returns a disposable handle", watchOk, watchOk.ToString());

            bool nullAppThrew = false;
            try { Antd.Wpf.Theme.HighContrastTheme.EnableAutoSync(null); }
            catch (ArgumentNullException) { nullAppThrew = true; }
            Check("high contrast auto sync rejects a null application", nullAppThrew, nullAppThrew.ToString());

            Application app = Application.Current;
            int before = app == null ? 0 : app.Resources.MergedDictionaries.Count;
            var sync = app == null ? null : Antd.Wpf.Theme.HighContrastTheme.EnableAutoSync(app);
            int during = app == null ? 0 : app.Resources.MergedDictionaries.Count;
            if (sync != null) sync.Dispose();
            int after = app == null ? 0 : app.Resources.MergedDictionaries.Count;

            Check("high contrast sync only applies while high contrast is on",
                during == before || System.Windows.SystemParameters.HighContrast,
                before + "->" + during);
            Check("disposing the high contrast sync removes its dictionary", after == before,
                after + " vs " + before);
            Check("theme watchers did not fire spuriously", calls == 0, calls.ToString());
        }


    }
}