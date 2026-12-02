using System;
using System.Windows;
using System.Windows.Controls;
using Antd.Wpf.Controls.Internal;
using Antd.Wpf.Theme;

namespace Antd.Wpf.Controls
{
    /// <summary>How a <see cref="ThemeScope"/> picks its tokens.</summary>
    public enum ThemeScopeMode
    {
        /// <summary>Inherit from the ambient theme (no local dictionary).</summary>
        Inherit = 0,

        Light = 1,

        Dark = 2,

        /// <summary>Follow the Windows "app mode" setting.</summary>
        System = 3
    }

    /// <summary>
    /// Applies a theme to a subtree by publishing the token dictionary on this element: every
    /// <c>{DynamicResource Antd.*}</c> below it resolves locally, so a dark panel can live inside a
    /// light window.
    ///
    /// Known limit: colours computed in C# (button hover, tag states) still read the global
    /// <see cref="ThemeManager.Current"/> snapshot, so they do <b>not</b> follow a scope yet.
    /// </summary>
    public class ThemeScope : ContentControl
    {
        protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer()
        {
            return new AntdContainerAutomationPeer(this, System.Windows.Automation.Peers.AutomationControlType.Group, "ThemeScope");
        }

        public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
            "Mode", typeof(ThemeScopeMode), typeof(ThemeScope),
            new FrameworkPropertyMetadata(ThemeScopeMode.Inherit, OnModeChanged));

        public ThemeScopeMode Mode
        {
            get { return (ThemeScopeMode)GetValue(ModeProperty); }
            set { SetValue(ModeProperty, value); }
        }

        private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((ThemeScope)d).Rebuild();
        }

        public ThemeScope()
        {
            Rebuild();
        }

        private void Rebuild()
        {
            ThemeScopeMode mode = Mode;

            if (mode == ThemeScopeMode.Inherit)
            {
                Resources = null;
                return;
            }

            ThemeConfig config = Resolve(mode) == ThemeScopeMode.Dark
                ? ThemeConfig.CreateDark()
                : ThemeConfig.CreateDefault();

            Resources = ThemeManager.ResourcesFor(config);
        }

        private static ThemeScopeMode Resolve(ThemeScopeMode mode)
        {
            if (mode != ThemeScopeMode.System) return mode;
            return SystemTheme.IsDarkMode ? ThemeScopeMode.Dark : ThemeScopeMode.Light;
        }

        /// <summary>Re-reads the system setting; call after the user switches app mode.</summary>
        public void RefreshSystemMode()
        {
            if (Mode == ThemeScopeMode.System) Rebuild();
        }
    }

    /// <summary>Windows "app mode" (light/dark) reader.</summary>
    public static class SystemTheme
    {
        private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        /// <summary>True when Windows is set to dark app mode. Returns false on any read failure.</summary>
        public static bool IsDarkMode
        {
            get
            {
                try
                {
                    using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(PersonalizeKey))
                    {
                        if (key == null) return false;

                        object value = key.GetValue("AppsUseLightTheme");
                        return value is int && (int)value == 0;
                    }
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>The config matching the current Windows app mode.</summary>
        public static ThemeConfig Config()
        {
            return IsDarkMode ? ThemeConfig.CreateDark() : ThemeConfig.CreateDefault();
        }
    }
}
