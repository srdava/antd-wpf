using System;
using System.ComponentModel;
using System.Windows;

namespace Antd.Wpf.Controls.Internal
{
    /// <summary>
    /// Watches a dependency property and calls back on change.
    ///
    /// Why this exists: framework events are not reliable across the controls we wrap. `ComboBox`
    /// does not raise `DropDownClosed` when the popup is closed in code, `Calendar` only raises
    /// `SelectedDateChanged` for user clicks, and `TextBox.TextChanged` fires before the binding has
    /// updated. Three separate defects in this library traced back to listening to the event instead
    /// of the property, so the rule is now: cross-control state observes properties, never events.
    ///
    ///   using (DpObserver.Observe(select, Select.IsDropDownOpenProperty, OnOpenChanged)) { ... }
    /// </summary>
    internal static class DpObserver
    {
        public static IDisposable Observe(DependencyObject target, DependencyProperty property, Action onChanged)
        {
            if (target == null) throw new ArgumentNullException("target");
            if (property == null) throw new ArgumentNullException("property");
            if (onChanged == null) throw new ArgumentNullException("onChanged");

            var descriptor = DependencyPropertyDescriptor.FromProperty(property, target.GetType());
            if (descriptor == null) return new Noop();

            EventHandler handler = delegate { onChanged(); };
            descriptor.AddValueChanged(target, handler);

            return new Subscription(delegate { descriptor.RemoveValueChanged(target, handler); });
        }

        private sealed class Subscription : IDisposable
        {
            private Action _dispose;

            public Subscription(Action dispose)
            {
                _dispose = dispose;
            }

            public void Dispose()
            {
                Action action = _dispose;
                _dispose = null;
                if (action != null) action();
            }
        }

        private sealed class Noop : IDisposable
        {
            public void Dispose() { }
        }
    }
}
