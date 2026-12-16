using System;
using System.ComponentModel;
using System.Windows;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// Watches a dependency property without subscribing to the owning element's events.
    ///
    /// Why this exists: a control that reacts to a child by handling <c>Changed</c> events keeps a
    /// handler alive for the child's lifetime and silently breaks when the template is replaced.
    /// Observing the property value has neither problem, and it is the pattern the contribution
    /// guide asks for.
    /// </summary>
    public static class DpObserver
    {
        /// <summary>Invokes <paramref name="changed"/> whenever <paramref name="property"/> changes.</summary>
        public static IDisposable Watch(DependencyObject target, DependencyProperty property, Action changed)
        {
            if (target == null) throw new ArgumentNullException("target");
            if (property == null) throw new ArgumentNullException("property");
            if (changed == null) throw new ArgumentNullException("changed");

            var descriptor = DependencyPropertyDescriptor.FromProperty(property, target.GetType());
            descriptor = DependencyPropertyDescriptor.FromProperty(property, property.OwnerType);
            if (descriptor == null) return new Subscription(null, null, null);

            EventHandler handler = delegate { changed(); };
            descriptor.AddValueChanged(target, handler);
            return new Subscription(target, descriptor, handler);
        }

        private sealed class Subscription : IDisposable
        {
            private readonly DependencyObject _target;
            private readonly DependencyPropertyDescriptor _descriptor;
            private readonly EventHandler _handler;

            public Subscription(DependencyObject target, DependencyPropertyDescriptor descriptor, EventHandler handler)
            {
                _target = target;
                _descriptor = descriptor;
                _handler = handler;
            }

            public void Dispose()
            {
                if (_descriptor == null || _target == null || _handler == null) return;

                _descriptor.RemoveValueChanged(_target, _handler);
            }
        }
    }
}
