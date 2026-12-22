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
    /// Applies a theme to a subtree.
    ///
    /// Two channels must agree, or a dark panel inside a light window only half-works:
    ///  - XAML reads <c>{DynamicResource Antd.*}</c>, which resolves through this element's
    ///    Resources dictionary;
    ///  - C# state colours (button hover, tag states) call
    ///    <see cref="ResolveSnapshot"/>, which reads the inherited <see cref="SnapshotProperty"/>.
    ///
    /// The snapshot and the resource dictionary are built once from the same token pass.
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

        /// <summary>
        /// Inherited snapshot for code-driven colour lookup. Element property inheritance carries
        /// it through the tree, so a control deep inside the scope (and every child in a popup
        /// attached below it) resolves the scoped tokens instead of the window's.
        /// </summary>
        public static readonly DependencyProperty SnapshotProperty = DependencyProperty.RegisterAttached(
            "Snapshot", typeof(ThemeSnapshot), typeof(ThemeScope),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Reads the ambient snapshot attached by the nearest enclosing scope.</summary>
        public static ThemeSnapshot GetSnapshot(DependencyObject element)
        {
            return element == null ? null : (ThemeSnapshot)element.GetValue(SnapshotProperty);
        }

        /// <summary>Sets the ambient snapshot; prefer driving it through <see cref="Mode"/>.</summary>
        public static void SetSnapshot(DependencyObject element, ThemeSnapshot value)
        {
            if (element == null) throw new ArgumentNullException("element");

            element.SetValue(SnapshotProperty, value);
        }

        /// <summary>The snapshot colours should resolve against for this element.</summary>
        public static ThemeSnapshot ResolveSnapshot(DependencyObject element)
        {
            ThemeSnapshot scoped = GetSnapshot(element);
            return scoped ?? ThemeManager.Current.Snapshot;
        }

        private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((ThemeScope)d).Rebuild();
        }

        private ResourceDictionary _managedThemeDict;

        public ThemeScope()
        {
            Rebuild();
        }

        private void Rebuild()
        {
            ThemeScopeMode mode = Mode;

            if (mode == ThemeScopeMode.Inherit)
            {
                ClearValue(SnapshotProperty);
                if (_managedThemeDict != null && Resources != null)
                {
                    Resources.MergedDictionaries.Remove(_managedThemeDict);
                    _managedThemeDict = null;
                }
                return;
            }

            ThemeConfig config = Resolve(mode) == ThemeScopeMode.Dark
                ? ThemeConfig.CreateDark()
                : ThemeConfig.CreateDefault();

            // One token pass feeds both channels: the C# snapshot and the XAML dictionary.
            ThemeSnapshot snapshot = ThemeManager.CreateSnapshot(config);
            SetValue(SnapshotProperty, snapshot);

            ResourceDictionary nextDict = ThemeManager.BuildResources(snapshot);
            ResourceDictionary hostResources = Resources;
            if (hostResources == null)
            {
                hostResources = new ResourceDictionary();
                Resources = hostResources;
            }

            int idx = _managedThemeDict != null ? hostResources.MergedDictionaries.IndexOf(_managedThemeDict) : -1;
            if (idx >= 0)
            {
                hostResources.MergedDictionaries[idx] = nextDict;
            }
            else
            {
                // Insert at index 0 so host-merged dictionaries and local keys always win.
                hostResources.MergedDictionaries.Insert(0, nextDict);
            }
            _managedThemeDict = nextDict;
        }

        private static ThemeScopeMode Resolve(ThemeScopeMode mode)
        {
            if (mode != ThemeScopeMode.System) return mode;
            return SystemTheme.IsDarkMode ? ThemeScopeMode.Dark : ThemeScopeMode.Light;
        }

        /// <summary>Re-reads the system setting; call after the user switches an app mode.</summary>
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

        /// <summary>
        /// Opt-in: calls <paramref name="onChanged"/> with the new dark flag whenever the
        /// Windows app mode changes. The event is static, so the subscription is released by
        /// disposing the returned handle — call it from window Closed to avoid leaks.
        /// </summary>
        public static IDisposable WatchAppMode(Action<bool> onChanged)
        {
            if (onChanged == null) throw new ArgumentNullException("onChanged");

            return new AppModeWatch(onChanged);
        }

        private sealed class AppModeWatch : IDisposable
        {
            private readonly Action<bool> _changed;
            private bool _disposed;
            private bool _lastDark;

            public AppModeWatch(Action<bool> changed)
            {
                _changed = changed;
                _lastDark = SystemTheme.IsDarkMode;
                Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
            }

            private void OnPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
            {
                if (e.Category != Microsoft.Win32.UserPreferenceCategory.General
                    && e.Category != Microsoft.Win32.UserPreferenceCategory.Color) return;

                bool dark = SystemTheme.IsDarkMode;
                if (dark == _lastDark) return;

                _lastDark = dark;
                _changed(dark);
            }

            public void Dispose()
            {
                if (_disposed) return;

                _disposed = true;
                Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            }
        }
        /// <summary>The config matching the current Windows app mode.</summary>
        public static ThemeConfig Config()
        {
            return IsDarkMode ? ThemeConfig.CreateDark() : ThemeConfig.CreateDefault();
        }
    }
}
