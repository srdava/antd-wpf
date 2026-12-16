using System;
using System.Windows;
using Antd.Wpf.Theme;

namespace Antd.Wpf.Controls.Internal
{
    /// <summary>
    /// Keeps a control in sync with the active theme. Subscribes on Loaded and releases on
    /// Unloaded so no control leaks the static theme event.
    ///
    /// A control inside a <see cref="ThemeScope"/> also has to react when the scope flips: that
    /// snapshot is inherited, so watching the attached property covers any ancestor scope
    /// (mode switched Dark → Light → Inherit) without having to find the scope manually.
    /// </summary>
    internal static class ThemeLink
    {
        public static void Attach(FrameworkElement element, Action onThemeChanged)
        {
            if (element == null) throw new ArgumentNullException("element");
            if (onThemeChanged == null) throw new ArgumentNullException("onThemeChanged");

            EventHandler themeHandler = delegate { onThemeChanged(); };
            IDisposable scopeWatch = null;

            RoutedEventHandler loadedHandler = null;
            RoutedEventHandler unloadedHandler = null;

            loadedHandler = delegate
            {
                ThemeManager.Current.ThemeChanged += themeHandler;

                // The global event covers ThemeManager.Apply; the inherited snapshot covers a
                // ThemeScope ancestor changing its Mode.
                if (scopeWatch == null)
                {
                    scopeWatch = DpObserver.Watch(element, ThemeScope.SnapshotProperty, onThemeChanged);
                }

                onThemeChanged();
            };

            unloadedHandler = delegate
            {
                ThemeManager.Current.ThemeChanged -= themeHandler;

                if (scopeWatch != null)
                {
                    scopeWatch.Dispose();
                    scopeWatch = null;
                }
            };

            element.Loaded += loadedHandler;
            element.Unloaded += unloadedHandler;
        }
    }
}
