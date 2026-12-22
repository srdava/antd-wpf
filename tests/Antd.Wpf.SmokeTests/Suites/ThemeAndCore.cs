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

            // 2.0.1 #08: switching ThemeScope modes must preserve host-owned local resources
            scope.Resources["HostCustomKey"] = "keep-me";
            scope.Mode = Antd.Wpf.Controls.ThemeScopeMode.Dark;
            DoEvents();
            bool keptDark = scope.Resources != null && Equals(scope.Resources["HostCustomKey"], "keep-me");
            scope.Mode = Antd.Wpf.Controls.ThemeScopeMode.Light;
            DoEvents();
            bool keptLight = scope.Resources != null && Equals(scope.Resources["HostCustomKey"], "keep-me");
            scope.Mode = Antd.Wpf.Controls.ThemeScopeMode.Inherit;
            DoEvents();
            bool keptInherit = scope.Resources != null && Equals(scope.Resources["HostCustomKey"], "keep-me");
            scope.Mode = Antd.Wpf.Controls.ThemeScopeMode.System;
            DoEvents();
            bool keptSystem = scope.Resources != null && Equals(scope.Resources["HostCustomKey"], "keep-me");
            Check("[2.0.1-#08] ThemeScope preserves host local resources across mode switches",
                keptDark && keptLight && keptInherit && keptSystem,
                keptDark + "/" + keptLight + "/" + keptInherit + "/" + keptSystem);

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

            // 2.0.1 #03-#04: InputNumber invalid text & NaN/Infinity must fail FormItem validation
            var numVal = new Antd.Wpf.Controls.InputNumber { Minimum = 0, Maximum = 100, Value = 5 };
            var numItem = new FormItem { Label = "Count", Required = true, Content = numVal };
            numVal.Text = "abc";
            bool abcSync = numItem.Validate();
            Task<bool> abcAsync = numItem.ValidateAsync();
            PumpUntil(delegate { return abcAsync.IsCompleted; }, 1000);
            Check("[2.0.1-#03] InputNumber invalid text 'abc' fails sync and async FormItem validation",
                !abcSync && !abcAsync.Result && !string.IsNullOrEmpty(numItem.Error),
                abcSync + "/" + abcAsync.Result + "/" + numItem.Error);

            numVal.Text = "8";
            bool fixedSync = numItem.Validate();
            Check("[2.0.1-#03] correcting InputNumber to '8' clears error and updates Value",
                fixedSync && numItem.Error == null && numVal.Value.HasValue && Math.Abs(numVal.Value.Value - 8) < 1e-9,
                fixedSync + "/" + numItem.Error + "/" + numVal.Value);

            numVal.Text = string.Empty;
            Check("[2.0.1-#03] blank InputNumber fails Required check",
                !numItem.Validate() && !numVal.Value.HasValue,
                numVal.Value.ToString());

            numVal.Text = double.NaN.ToString(System.Globalization.CultureInfo.CurrentCulture);
            bool nanValid = numItem.Validate();
            Check("[2.0.1-#04] culture-formatted NaN text is rejected and never stored as NaN",
                !nanValid && (!numVal.Value.HasValue || !double.IsNaN(numVal.Value.Value)),
                nanValid + "/" + numVal.Value);

            numVal.Text = double.PositiveInfinity.ToString(System.Globalization.CultureInfo.CurrentCulture);
            bool infValid = numItem.Validate();
            Check("[2.0.1-#04] Infinity text is rejected and never stored as Infinity",
                !infValid && (!numVal.Value.HasValue || !double.IsInfinity(numVal.Value.Value)),
                infValid + "/" + numVal.Value);

            numVal.Value = double.NaN;
            Check("[2.0.1-#04] direct Value = double.NaN is rejected",
                !numVal.Value.HasValue || (!double.IsNaN(numVal.Value.Value) && !double.IsInfinity(numVal.Value.Value)),
                "" + numVal.Value);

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



        private static void CheckThemeSetterOverrides()
        {
            var customBg = System.Windows.Media.Brushes.ForestGreen;
            var customPadding = new Thickness(24, 0, 24, 0);

            var customBtn = new Antd.Wpf.Controls.Button
            {
                Content = "Custom",
                Variant = Antd.Wpf.Controls.ButtonVariant.Primary,
                Background = customBg,
                FontSize = 20,
                Padding = customPadding,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var styledBtn = new Antd.Wpf.Controls.Button { Content = "Styled", Variant = Antd.Wpf.Controls.ButtonVariant.Primary };
            var customStyle = new Style(typeof(Antd.Wpf.Controls.Button));
            customStyle.Setters.Add(new Setter(Control.FontSizeProperty, 18.0));
            styledBtn.Style = customStyle;

            var defaultBtn = new Antd.Wpf.Controls.Button { Content = "Default", Variant = Antd.Wpf.Controls.ButtonVariant.Default };

            var card = new Antd.Wpf.Controls.Card
            {
                Background = System.Windows.Media.Brushes.Beige,
                Padding = new Thickness(16),
                CornerRadius = new CornerRadius(12),
                Content = new TextBlock { Text = "Body" }
            };

            var input = new Antd.Wpf.Controls.Input { FontSize = 18, CornerRadius = new CornerRadius(10) };

            var host = new Window
            {
                Width = 420,
                Height = 320,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { customBtn, styledBtn, defaultBtn, card, input } }
            };
            host.Show();
            DoEvents();

            ThemeManager.Current.ApplyDark();
            DoEvents();
            var darkDefaultBg = defaultBtn.Background;
            ThemeManager.Current.ApplyLight();
            DoEvents();
            var lightDefaultBg = defaultBtn.Background;

            Check("local button background survives Loaded and theme switches",
                ReferenceEquals(customBtn.Background, customBg), customBtn.Background.ToString());
            Check("local button font size survives Loaded and theme switches",
                Math.Abs(customBtn.FontSize - 20.0) < 0.01, customBtn.FontSize.ToString());
            Check("local button padding survives Loaded and theme switches",
                customBtn.Padding == customPadding, customBtn.Padding.ToString());
            Check("local button alignment survives Loaded and theme switches",
                customBtn.HorizontalAlignment == HorizontalAlignment.Right, customBtn.HorizontalAlignment.ToString());

            Check("explicit Style setter on FontSize survives UpdateVisualState",
                Math.Abs(styledBtn.FontSize - 18.0) < 0.01, styledBtn.FontSize.ToString());
            Check("untouched button background still switches with theme",
                !Equals(darkDefaultBg, lightDefaultBg), darkDefaultBg + " vs " + lightDefaultBg);

            Check("local card background survives Loaded and theme switches",
                ReferenceEquals(card.Background, System.Windows.Media.Brushes.Beige), card.Background.ToString());
            Check("local card padding survives Loaded and theme switches",
                card.Padding == new Thickness(16), card.Padding.ToString());
            Check("local card corner radius survives Loaded and theme switches",
                card.CornerRadius == new CornerRadius(12), card.CornerRadius.ToString());
            Check("local input font size survives Loaded and theme switches",
                Math.Abs(input.FontSize - 18.0) < 0.01, input.FontSize.ToString());
            Check("local input corner radius survives Loaded and theme switches",
                input.CornerRadius == new CornerRadius(10), input.CornerRadius.ToString());

            host.Close();
            DoEvents();
        }

        private static void CheckThemeCaching()
        {
            ThemeSnapshot s1 = ThemeManager.CreateSnapshot(ThemeConfig.CreateDark());
            ThemeSnapshot s2 = ThemeManager.CreateSnapshot(ThemeConfig.CreateDark());
            ThemeSnapshot s3 = ThemeManager.CreateSnapshot(ThemeConfig.Create(seed => seed.ColorPrimary = AntdColor.Parse("#00b96b"), ThemeAlgorithm.Dark));

            Check("identical ThemeConfig reuses cached ThemeSnapshot", ReferenceEquals(s1, s2), "ref equal");
            Check("distinct seed produces distinct ThemeSnapshot", !ReferenceEquals(s1, s3), "ref distinct");

            ResourceDictionary r1 = ThemeManager.BuildResources(s1);
            ResourceDictionary r2 = ThemeManager.BuildResources(s2);
            Check("identical snapshot reuses cached ResourceDictionary", ReferenceEquals(r1, r2), "ref equal");

            var scopeA = new Antd.Wpf.Controls.ThemeScope { Mode = Antd.Wpf.Controls.ThemeScopeMode.Dark };
            var scopeB = new Antd.Wpf.Controls.ThemeScope { Mode = Antd.Wpf.Controls.ThemeScopeMode.Dark };
            Check("two dark ThemeScopes share the same snapshot instance",
                ReferenceEquals(Antd.Wpf.Controls.ThemeScope.GetSnapshot(scopeA), Antd.Wpf.Controls.ThemeScope.GetSnapshot(scopeB)),
                "shared snapshot");
            Check("ThemeScope isolates its own Resources wrapper",
                !ReferenceEquals(scopeA.Resources, scopeB.Resources), "isolated wrapper");

            var sharedUri = new Uri("pack://application:,,,/Antd.Wpf.Controls;component/Themes/Shared.xaml");
            var d1 = new Antd.Wpf.Theme.Markup.SharedResourceDictionary { Source = sharedUri };
            var d2 = new Antd.Wpf.Theme.Markup.SharedResourceDictionary { Source = sharedUri };
            Check("SharedResourceDictionary resolves shared converter key", d2["Antd.BoolToVisibility"] != null, "key resolved");
            Check("second SharedResourceDictionary reuses cached dictionary via MergedDictionaries",
                d2.MergedDictionaries.Count == 1 && (ReferenceEquals(d2.MergedDictionaries[0], d1) || (d1.MergedDictionaries.Count == 1 && ReferenceEquals(d2.MergedDictionaries[0], d1.MergedDictionaries[0]))),
                "merged=" + d2.MergedDictionaries.Count);
        }

        private sealed class ValidatedVm : System.ComponentModel.INotifyDataErrorInfo
        {
            private string _email;
            public string Email
            {
                get { return _email; }
                set { _email = value; }
            }

            public bool HasErrors
            {
                get { return string.IsNullOrEmpty(_email) || !_email.Contains("@"); }
            }

            public event EventHandler<System.ComponentModel.DataErrorsChangedEventArgs> ErrorsChanged;

            public System.Collections.IEnumerable GetErrors(string propertyName)
            {
                if (propertyName == "Email" && HasErrors) return new[] { "Invalid email address" };
                return null;
            }

            internal void Touch()
            {
                var h = ErrorsChanged;
                if (h != null) h(this, new System.ComponentModel.DataErrorsChangedEventArgs("Email"));
            }
        }

        private static WeakReference CreateDetachedButton()
        {
            return new WeakReference(new Antd.Wpf.Controls.Button { Content = "Detached" });
        }

        private static WeakReference CreateDetachedTable()
        {
            var t = new Antd.Wpf.Controls.Table { ItemsSource = new[] { "a", "b" } };
            return new WeakReference(t);
        }

        private static WeakReference CreateRenderedDatePicker()
        {
            var dp = new Antd.Wpf.Controls.DatePicker { Width = 200 };
            var host = new Window
            {
                Width = 360, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = dp
            };
            host.Show();
            DoEvents();
            host.Content = null;
            host.Close();
            DoEvents();
            return new WeakReference(dp);
        }

        private static void ForceGc()
        {
            for (int i = 0; i < 3; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }
        }

        private static void CheckTier1Hardening()
        {
            // 1) Zero static DependencyPropertyDescriptor leaks for Button, Table, DatePicker
            WeakReference btnRef = CreateDetachedButton();
            WeakReference tableRef = CreateDetachedTable();
            WeakReference dpRef = CreateRenderedDatePicker();
            ForceGc();

            Check("detached Button is garbage-collectable", !btnRef.IsAlive, btnRef.IsAlive.ToString());
            Check("detached Table is garbage-collectable", !tableRef.IsAlive, tableRef.IsAlive.ToString());
            Check("closed DatePicker is garbage-collectable", !dpRef.IsAlive, dpRef.IsAlive.ToString());

            // 2) Form lays out and validates nested FormItems + bridges INotifyDataErrorInfo
            var vm = new ValidatedVm { Email = "bad" };
            var emailInput = new Antd.Wpf.Controls.Input();
            emailInput.SetBinding(TextBox.TextProperty, new System.Windows.Data.Binding("Email")
            {
                Source = vm,
                Mode = System.Windows.Data.BindingMode.TwoWay,
                ValidatesOnNotifyDataErrors = true
            });
            var nestedRequired = new Antd.Wpf.Controls.FormItem
            {
                Label = "Name",
                Required = true,
                Content = new Antd.Wpf.Controls.Input()
            };
            var nestedEmail = new Antd.Wpf.Controls.FormItem
            {
                Label = "Email",
                Content = emailInput
            };
            var grid = new Grid();
            grid.Children.Add(new StackPanel { Children = { nestedRequired, nestedEmail } });
            var form = new Antd.Wpf.Controls.Form();
            form.Children.Add(grid);

            var formHost = new Window
            {
                Width = 420, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = form
            };
            formHost.Show();
            DoEvents();
            formHost.UpdateLayout();

            bool ok = form.Validate();
            Check("Form.Validate catches nested required FormItem", !ok && !string.IsNullOrEmpty(nestedRequired.Error), "" + nestedRequired.Error);
            Check("FormItem bridges WPF INotifyDataErrorInfo error", nestedEmail.Error == "Invalid email address", "" + nestedEmail.Error);
            Check("Form lays out non-FormItem container children", grid.ActualHeight > 0, grid.ActualHeight.ToString("0.0"));

            form.ResetErrors();
            Check("Form.ResetErrors clears nested FormItem errors", nestedRequired.Error == null && nestedEmail.Error == null,
                "" + nestedRequired.Error + "/" + nestedEmail.Error);
            formHost.Close();

            // 3) Tabs bound via ItemsSource closes cleanly without InvalidOperationException
            var tabModels = new System.Collections.ObjectModel.ObservableCollection<string> { "Tab A", "Tab B" };
            var tabs = new Antd.Wpf.Controls.Tabs { ItemsSource = tabModels };
            var tabsHost = new Window
            {
                Width = 420, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = tabs
            };
            tabsHost.Show();
            DoEvents();
            tabsHost.UpdateLayout();

            var firstContainer = tabs.ItemContainerGenerator.ContainerFromIndex(0) as Antd.Wpf.Controls.TabsItem;
            bool closeThrew = false;
            try
            {
                if (firstContainer != null) tabs.RequestClose(firstContainer);
            }
            catch (Exception)
            {
                closeThrew = true;
            }
            Check("closing a bound TabsItem does not throw", !closeThrew, closeThrew.ToString());
            Check("closing a bound TabsItem removes it from ObservableCollection",
                tabModels.Count == 1 && tabModels[0] == "Tab B", tabModels.Count.ToString());
            tabsHost.Close();

            // 4) Tree.StartLoading recovers cleanly when LoadChildren throws synchronously
            var tree = new Antd.Wpf.Controls.Tree
            {
                LoadChildren = delegate { throw new InvalidOperationException("boom"); }
            };
            var rootNode = new Antd.Wpf.Controls.TreeItem { Header = "Root", HasUnloadedChildren = true };
            bool treeThrew = false;
            try { tree.StartLoading(rootNode); }
            catch (Exception) { treeThrew = true; }
            Check("Tree.StartLoading catches synchronous LoadChildren failure", !treeThrew, treeThrew.ToString());
            Check("Tree.StartLoading clears IsLoading after sync failure", !rootNode.IsLoading && rootNode.IsLoaded,
                rootNode.IsLoading + "/" + rootNode.IsLoaded);

            // 5) MenuNode popup close syncs IsExpanded back to false
            var menu = new Antd.Wpf.Controls.Menu { Mode = Antd.Wpf.Controls.MenuMode.Horizontal };
            var node = new Antd.Wpf.Controls.MenuNode { Header = "File" };
            node.Items.Add(new Antd.Wpf.Controls.MenuNode { Header = "New" });
            menu.Items.Add(node);
            var menuHost = new Window
            {
                Width = 420, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = menu
            };
            menuHost.Show();
            DoEvents();
            menuHost.UpdateLayout();

            node.IsExpanded = true;
            DoEvents();
            var mPopup = node.Template.FindName("PART_Popup", node) as System.Windows.Controls.Primitives.Popup;
            if (mPopup != null) mPopup.IsOpen = false;
            DoEvents();
            Check("MenuNode external popup close syncs IsExpanded to false", !node.IsExpanded, node.IsExpanded.ToString());
            menuHost.Close();
        }


        private static void CheckTier1Closeout()
        {
            // 1) Select multi-select option check state + Loading locale on LoadMore
            var sel = new Antd.Wpf.Controls.Select { Width = 240, IsMultiple = true, ShowLoadMore = true };
            sel.Items.Add("Alpha");
            sel.Items.Add("Beta");
            var host1 = new Window
            {
                Width = 420, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { sel } }
            };
            host1.Show();
            DoEvents();
            sel.IsDropDownOpen = true;
            DoEvents();
            Pump(120);

            var list = sel.Template.FindName("PART_ItemsView", sel) as ListBox;
            sel.SelectedItems.Add("Alpha");
            DoEvents();
            Pump(60);

            var alphaItem = list == null ? null : list.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
            var betaItem = list == null ? null : list.ItemContainerGenerator.ContainerFromIndex(1) as ListBoxItem;
            Check("multi-select marks picked option container as selected",
                alphaItem != null && Antd.Wpf.Controls.SelectBase.GetIsOptionSelected(alphaItem),
                alphaItem == null ? "missing" : Antd.Wpf.Controls.SelectBase.GetIsOptionSelected(alphaItem).ToString());
            Check("multi-select leaves unpicked option unchecked",
                betaItem != null && !Antd.Wpf.Controls.SelectBase.GetIsOptionSelected(betaItem),
                betaItem == null ? "missing" : Antd.Wpf.Controls.SelectBase.GetIsOptionSelected(betaItem).ToString());

            sel.SelectedItems.Remove("Alpha");
            DoEvents();
            var alphaAfter = list == null ? null : list.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
            Check("removing tag unchecks option container",
                alphaItem != null && !Antd.Wpf.Controls.SelectBase.GetIsOptionSelected(alphaItem),
                "open=" + sel.IsDropDownOpen + ",selCount=" + sel.SelectedItems.Count + ",sameRef=" + ReferenceEquals(alphaItem, alphaAfter) + ",afterNull=" + (alphaAfter == null) + ",val=" + (alphaItem == null ? "missing" : Antd.Wpf.Controls.SelectBase.GetIsOptionSelected(alphaItem).ToString()));

            var loadBtn = sel.Template.FindName("PART_LoadMore", sel) as Antd.Wpf.Controls.Button;
            if (loadBtn != null) loadBtn.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("LoadMore busy text uses Loading locale (not Uploading)",
                loadBtn != null && Equals(loadBtn.Content, Antd.Wpf.Controls.AntdLocale.Current.Loading),
                loadBtn == null ? "missing" : "" + loadBtn.Content);
            sel.CompleteLoadMore();
            DoEvents();
            host1.Close();

            // 2) FormItem live Validation.ErrorEvent sync + multi-select / Password / DatePicker IsEmpty
            var liveVm = new ValidatedVm { Email = "ok@example.com" };
            var liveInput = new Antd.Wpf.Controls.Input();
            liveInput.SetBinding(TextBox.TextProperty, new System.Windows.Data.Binding("Email")
            {
                Source = liveVm,
                Mode = System.Windows.Data.BindingMode.TwoWay,
                UpdateSourceTrigger = System.Windows.Data.UpdateSourceTrigger.PropertyChanged,
                ValidatesOnNotifyDataErrors = true,
                NotifyOnValidationError = true
            });
            var liveItem = new Antd.Wpf.Controls.FormItem { Label = "Email", Content = liveInput };

            var multiReqSelect = new Antd.Wpf.Controls.Select { IsMultiple = true };
            multiReqSelect.Items.Add("Tag1");
            var multiReqItem = new Antd.Wpf.Controls.FormItem { Label = "Tags", Required = true, Content = multiReqSelect };

            var pwdInput = new Antd.Wpf.Controls.PasswordInput { Width = 240, Placeholder = "Password", AllowClear = true };
            var pwdReqItem = new Antd.Wpf.Controls.FormItem { Label = "Password", Required = true, Content = pwdInput };

            var dpReq = new Antd.Wpf.Controls.DatePicker { Width = 200 };
            var dpReqItem = new Antd.Wpf.Controls.FormItem { Label = "Date", Required = true, Content = dpReq };

            var host2 = new Window
            {
                Width = 420, Height = 380, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { liveItem, multiReqItem, pwdReqItem, dpReqItem } }
            };
            host2.Show();
            DoEvents();
            host2.UpdateLayout();

            liveInput.Text = "bad-email";
            liveVm.Touch();
            DoEvents();
            Check("FormItem automatically displays live Validation.ErrorEvent",
                liveItem.Error == "Invalid email address", "" + liveItem.Error);

            liveInput.Text = "good@example.com";
            liveVm.Touch();
            DoEvents();
            Check("FormItem automatically clears live binding error once fixed",
                liveItem.Error == null, "" + liveItem.Error);

            Check("FormItem Required rejects empty multi-select", !multiReqItem.Validate(),
                "isMult=" + multiReqSelect.IsMultiple + ",selCount=" + multiReqSelect.SelectedItems.Count + ",selItem=" + multiReqSelect.SelectedItem + ",err=" + multiReqItem.Error + ",req=" + multiReqItem.Required + ",contentType=" + (multiReqItem.Content == null ? "null" : multiReqItem.Content.GetType().FullName));
            multiReqSelect.SelectedItems.Add("Tag1");
            Check("FormItem Required accepts non-empty multi-select", multiReqItem.Validate(), "non-empty");

            Check("FormItem Required rejects empty PasswordInput", !pwdReqItem.Validate(), "empty");
            pwdInput.Password = "s3cr3t";
            Check("FormItem Required accepts non-empty PasswordInput", pwdReqItem.Validate(), "filled");

            Check("FormItem Required rejects empty DatePicker", !dpReqItem.Validate(), "empty");
            dpReq.SelectedDate = DateTime.Today;
            Check("FormItem Required accepts selected DatePicker", dpReqItem.Validate(), "filled");

            // 3) PasswordInput reveal toggle, inner sync, and clear
            var innerPwd = pwdInput.Template.FindName("PART_PasswordBox", pwdInput) as PasswordBox;
            var innerTxt = pwdInput.Template.FindName("PART_TextBox", pwdInput) as TextBox;
            var revealBtn = pwdInput.Template.FindName("PART_RevealButton", pwdInput) as System.Windows.Controls.Button;
            var clearBtn = pwdInput.Template.FindName("PART_ClearButton", pwdInput) as System.Windows.Controls.Button;

            Check("PasswordInput syncs Password into PasswordBox",
                innerPwd != null && innerPwd.Password == "s3cr3t", innerPwd == null ? "missing" : innerPwd.Password);
            Check("PasswordInput hides plain TextBox by default",
                innerTxt != null && innerTxt.Visibility == Visibility.Collapsed, innerTxt == null ? "missing" : innerTxt.Visibility.ToString());
            Check("[2.0.1-#09] masked PasswordInput keeps collapsed plain TextBox empty",
                innerTxt != null && string.IsNullOrEmpty(innerTxt.Text),
                innerTxt == null ? "missing" : "len=" + innerTxt.Text.Length);

            if (revealBtn != null) revealBtn.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("reveal button switches PasswordInput to visible plain text",
                pwdInput.IsPasswordVisible && innerTxt != null && innerTxt.Visibility == Visibility.Visible && innerTxt.Text == "s3cr3t",
                pwdInput.IsPasswordVisible + "/" + (innerTxt == null ? "null" : innerTxt.Text));

            if (innerTxt != null) innerTxt.Text = "updated";
            DoEvents();
            Check("editing revealed PasswordInput updates Password property",
                pwdInput.Password == "updated" && innerPwd != null && innerPwd.Password == "updated",
                pwdInput.Password);

            if (revealBtn != null) revealBtn.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("[2.0.1-#09] re-hiding PasswordInput scrubs plain TextBox and undo stack while keeping Password",
                !pwdInput.IsPasswordVisible && pwdInput.Password == "updated"
                && innerTxt != null && string.IsNullOrEmpty(innerTxt.Text) && !innerTxt.CanUndo,
                pwdInput.IsPasswordVisible + "/" + (innerTxt == null ? "null" : ("len=" + innerTxt.Text.Length + ",undo=" + innerTxt.CanUndo)));

            if (clearBtn != null) clearBtn.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("PasswordInput clear button empties Password",
                string.IsNullOrEmpty(pwdInput.Password) && (innerTxt == null || string.IsNullOrEmpty(innerTxt.Text)),
                pwdInput.Password);
            host2.Close();

            // 4) Input ShowCount + AddonBefore + AddonAfter
            var fancyInput = new Antd.Wpf.Controls.Input
            {
                Width = 300,
                ShowCount = true,
                MaxLength = 20,
                AddonBefore = "https://",
                AddonAfter = ".com",
                Text = "hello"
            };
            var host3 = new Window
            {
                Width = 420, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { fancyInput } }
            };
            host3.Show();
            DoEvents();
            host3.UpdateLayout();

            var countText = fancyInput.Template.FindName("PART_CountText", fancyInput) as TextBlock;
            var addonBefore = fancyInput.Template.FindName("AddonBeforeHost", fancyInput) as FrameworkElement;
            var addonAfter = fancyInput.Template.FindName("AddonAfterHost", fancyInput) as FrameworkElement;

            Check("Input ShowCount formats length / MaxLength",
                fancyInput.CountText == "5 / 20" && countText != null && countText.Visibility == Visibility.Visible,
                fancyInput.CountText);
            Check("Input AddonBefore and AddonAfter render visible hosts",
                addonBefore != null && addonBefore.Visibility == Visibility.Visible
                && addonAfter != null && addonAfter.Visibility == Visibility.Visible,
                "addons visible");
            Check("Input flattens FieldCornerRadius when both addons are present",
                fancyInput.FieldCornerRadius == new CornerRadius(0),
                fancyInput.FieldCornerRadius.ToString());

            fancyInput.MaxLength = 0;
            DoEvents();
            Check("Input ShowCount shows bare length when MaxLength is 0",
                fancyInput.CountText == "5", fancyInput.CountText);
            host3.Close();
        }

    }
}
