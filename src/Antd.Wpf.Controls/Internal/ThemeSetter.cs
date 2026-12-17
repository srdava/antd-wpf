using System.Windows;

namespace Antd.Wpf.Controls.Internal
{
    /// <summary>
    /// Writes theme-computed values only when the property still comes from framework defaults or
    /// the control's own default theme style. Local XAML attributes, explicit Styles, and parent
    /// template setters are preserved across Loaded, hover, focus, and theme changes.
    /// </summary>
    internal static class ThemeSetter
    {
        public static void SetIfDefault(DependencyObject target, DependencyProperty property, object value)
        {
            if (target == null || property == null) return;

            ValueSource source = DependencyPropertyHelper.GetValueSource(target, property);
            if (source.BaseValueSource > BaseValueSource.DefaultStyleTrigger) return;

            target.SetCurrentValue(property, value);
        }
    }
}
