using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Antd.Wpf.Theme
{
    /// <summary>
    /// Maps the token names the library actually draws with onto Windows system colours, so the
    /// controls stay legible when high contrast is on. Mapping is deliberately explicit: guessing
    /// from the token name produced unreadable pairs (e.g. a "primary" that matched the background).
    /// </summary>
    public static class HighContrastTheme
    {
        private static readonly Dictionary<string, Func<Brush>> Table = new Dictionary<string, Func<Brush>>(StringComparer.Ordinal)
        {
            { "colorBgContainer", () => SystemColors.WindowBrush },
            { "colorBgElevated", () => SystemColors.WindowBrush },
            { "colorBgLayout", () => SystemColors.WindowBrush },
            { "colorBgSpotlight", () => SystemColors.WindowTextBrush },
            { "colorBgMask", () => SystemColors.WindowTextBrush },

            { "colorText", () => SystemColors.WindowTextBrush },
            { "colorTextHeading", () => SystemColors.WindowTextBrush },
            { "colorTextSecondary", () => SystemColors.WindowTextBrush },
            { "colorTextTertiary", () => SystemColors.WindowTextBrush },
            { "colorTextQuaternary", () => SystemColors.GrayTextBrush },
            { "colorTextDescription", () => SystemColors.WindowTextBrush },
            { "colorTextPlaceholder", () => SystemColors.GrayTextBrush },
            { "colorTextDisabled", () => SystemColors.GrayTextBrush },
            { "colorTextLightSolid", () => SystemColors.HighlightTextBrush },

            { "colorBorder", () => SystemColors.WindowTextBrush },
            { "colorBorderSecondary", () => SystemColors.WindowTextBrush },
            { "colorSplit", () => SystemColors.WindowTextBrush },

            { "colorPrimary", () => SystemColors.HighlightBrush },
            { "colorPrimaryHover", () => SystemColors.HighlightBrush },
            { "colorPrimaryActive", () => SystemColors.HighlightBrush },
            { "colorPrimaryBg", () => SystemColors.WindowBrush },
            { "colorPrimaryBorder", () => SystemColors.HighlightBrush },

            { "colorSuccess", () => SystemColors.HighlightBrush },
            { "colorWarning", () => SystemColors.HighlightBrush },
            { "colorError", () => SystemColors.HighlightBrush },
            { "colorInfo", () => SystemColors.HighlightBrush },
            { "colorLink", () => SystemColors.HotTrackBrush },

            { "colorFillSecondary", () => SystemColors.ControlBrush },
            { "colorFillTertiary", () => SystemColors.ControlBrush },
            { "colorFillQuaternary", () => SystemColors.ControlBrush },
            { "colorFillAlter", () => SystemColors.ControlBrush },
            { "colorIcon", () => SystemColors.WindowTextBrush },

            { "controlItemBgActive", () => SystemColors.HighlightBrush },
            { "controlItemBgHover", () => SystemColors.ControlBrush },
            { "controlOutline", () => SystemColors.HighlightBrush }
        };

        /// <summary>True when Windows is running in a high-contrast theme.</summary>
        public static bool IsActive
        {
            get { return SystemParameters.HighContrast; }
        }

        /// <summary>System brush for a token, or null when the token has no mapping.</summary>
        public static Brush Map(string token)
        {
            Func<Brush> factory;
            return token != null && Table.TryGetValue(token, out factory) ? factory() : null;
        }

        /// <summary>Every mapped token as an <c>Antd.*</c> resource dictionary.</summary>
        public static ResourceDictionary Build()
        {
            var dictionary = new ResourceDictionary();

            foreach (KeyValuePair<string, Func<Brush>> pair in Table)
            {
                Brush brush = pair.Value();
                if (brush == null) continue;

                if (brush.CanFreeze) brush.Freeze();
                dictionary[ThemeManager.ResourcePrefix + pair.Key] = brush;
            }

            dictionary[ThemeManager.ResourcePrefix + "IsDark"] = false;
            return dictionary;
        }

        /// <summary>
        /// Puts the mapping into application resources so every <c>{DynamicResource Antd.*}</c> picks
        /// it up. Call it when high contrast turns on; remove the dictionary when it turns off.
        /// </summary>
        public static ResourceDictionary Apply(Application application)
        {
            if (application == null) throw new ArgumentNullException("application");

            ResourceDictionary dictionary = Build();
            application.Resources.MergedDictionaries.Add(dictionary);
            return dictionary;
        }

        /// <summary>
        /// Opt-in: watches SystemParameters.HighContrast and applies / removes the mapping while
        /// the returned handle lives. WPF exposes high contrast only as a static property-changed
        /// event, so subscribing without a way to release it would leak; the caller disposes.
        /// </summary>
        public static IDisposable EnableAutoSync(Application app)
        {
            if (app == null) throw new ArgumentNullException("app");

            return new HighContrastSync(app);
        }

        private sealed class HighContrastSync : IDisposable
        {
            private readonly Application _app;
            private ResourceDictionary _active;
            private bool _disposed;

            public HighContrastSync(Application app)
            {
                _app = app;
                SystemParameters.StaticPropertyChanged += OnSystemPropertyChanged;
                Sync();
            }

            private void OnSystemPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
            {
                if (e.PropertyName != "HighContrast") return;
                Sync();
            }

            private void Sync()
            {
                if (_disposed) return;

                if (SystemParameters.HighContrast)
                {
                    if (_active == null) _active = Apply(_app);
                }
                else if (_active != null)
                {
                    Remove(_app, _active);
                    _active = null;
                }
            }

            public void Dispose()
            {
                if (_disposed) return;

                _disposed = true;
                SystemParameters.StaticPropertyChanged -= OnSystemPropertyChanged;
                if (_active != null)
                {
                    Remove(_app, _active);
                    _active = null;
                }
            }
        }

        /// <summary>Removes a dictionary previously returned by <see cref="Apply"/>.</summary>
        public static void Remove(Application application, ResourceDictionary dictionary)
        {
            if (application == null || dictionary == null) return;

            application.Resources.MergedDictionaries.Remove(dictionary);
        }
    }
}
