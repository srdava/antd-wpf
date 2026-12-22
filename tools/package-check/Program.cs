using System;
using System.Linq;
using System.Windows;
using Antd.Wpf.Controls;
using Antd.Wpf.Icons;
using Antd.Wpf.Theme;

namespace Verify
{
    /// <summary>
    /// Installs the packed Antd.Wpf.Controls candidate, loads its resource dictionary through the pack
    /// URI and exercises the theme, Tier 1 controls (including 2.0.1 stability fixes), and the icon set.
    /// If any of that is missing from the package, this fails instead of reaching a consumer.
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static int Main()
        {
            var app = new Application();

            var framework = new ResourceDictionary
            {
                Source = new Uri(
                    "pack://application:,,,/Antd.Wpf.Controls;component/Themes/Framework.xaml",
                    UriKind.Absolute)
            };
            app.Resources.MergedDictionaries.Add(framework);

            ThemeManager.Current.Attach(app.Resources);
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());

            var button = new Button { Content = "ok", Variant = ButtonVariant.Primary };
            var input = new Input { Text = "hello", MaxLength = 20, ShowCount = true, AddonBefore = "https://" };
            var num = new InputNumber { Minimum = 0, Maximum = 100, Value = 5 };
            num.Text = "abc";
            var numItem = new FormItem { Required = true, Content = num };
            bool rejectsInvalidNum = !numItem.Validate();

            var pwd = new PasswordInput { Password = "secret", AllowClear = true };
            var select = new Select { IsMultiple = true, SelectedValuePath = "Id" };
            var scope = new ThemeScope { Mode = ThemeScopeMode.Light };
            scope.Resources["ConsumerKey"] = "kept";
            scope.Mode = ThemeScopeMode.Dark;
            bool keepsHostKey = Equals(scope.Resources["ConsumerKey"], "kept");

            var modal = new Modal { Title = "t" };
            var icons = AntdIcons.Names.Count();
            string controlsVersion = typeof(Button).Assembly.GetName().Version.ToString();

            Console.WriteLine("controls version: " + controlsVersion);
            Console.WriteLine("resources: " + app.Resources.MergedDictionaries.Count);
            Console.WriteLine("colorPrimary: " + ThemeManager.Current.Snapshot.Tokens.ColorPrimary);
            Console.WriteLine("button background: " + Describe(button.Background));
            Console.WriteLine("input countText: " + input.CountText + " addonBefore: " + input.HasAddonBefore);
            Console.WriteLine("inputNumber rejects invalid: " + rejectsInvalidNum);
            Console.WriteLine("passwordInput: " + pwd.Password.Length + " chars");
            Console.WriteLine("select decoupled: " + (!typeof(System.Windows.Controls.ComboBox).IsInstanceOfType(select))
                + " optionCheckDp: " + (SelectBase.IsOptionSelectedProperty != null));
            Console.WriteLine("themeScope mode: " + scope.Mode + " keepsHostKey: " + keepsHostKey);
            Console.WriteLine("modal ok text: " + modal.OkText);
            Console.WriteLine("icons: " + icons);
            Console.WriteLine("icons star-filled: " + (AntdIcons.ByName("star-filled") != null));

            bool ok = app.Resources.MergedDictionaries.Count >= 1
                      && !string.IsNullOrEmpty(ThemeManager.Current.Snapshot.Tokens.ColorPrimary.ToString())
                      && button.Background != null
                      && input.CountText == "5 / 20"
                      && input.HasAddonBefore
                      && rejectsInvalidNum
                      && pwd.Password == "secret"
                      && !typeof(System.Windows.Controls.ComboBox).IsInstanceOfType(select)
                      && SelectBase.IsOptionSelectedProperty != null
                      && keepsHostKey
                      && icons >= 800
                      && AntdIcons.ByName("star-filled") != null;

            Console.WriteLine(ok ? "VERIFY: PASS" : "VERIFY: FAIL");
            return ok ? 0 : 1;
        }

        private static string Describe(System.Windows.Media.Brush brush)
        {
            var solid = brush as System.Windows.Media.SolidColorBrush;
            return solid == null ? "null" : solid.Color.ToString();
        }
    }
}
