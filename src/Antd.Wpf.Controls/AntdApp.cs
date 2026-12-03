using System;
using System.Windows;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// Ambient context for controls that need "the current window" but have no visual parent:
    /// Message, Notification and the toast host. Without it the resolution falls back to
    /// <see cref="Application.MainWindow"/>, which puts a toast on the wrong window whenever the
    /// user is working in a secondary one.
    /// </summary>
    public sealed class AntdApp
    {
        private static readonly AntdApp Instance = new AntdApp();

        private AntdApp()
        {
        }

        public static AntdApp Current
        {
            get { return Instance; }
        }

        /// <summary>Explicit owner. Wins over any automatic resolution when it is visible.</summary>
        public Window Owner { get; set; }

        /// <summary>Sets <see cref="Owner"/> for a block and restores the previous value after.</summary>
        public IDisposable Use(Window window)
        {
            Window previous = Owner;
            Owner = window;
            return new Scope(this, previous);
        }

        /// <summary>Window a toast should attach to right now, or null when there is none.</summary>
        public Window ResolveOwner()
        {
            return ToastWindow.Resolve(Owner);
        }

        private sealed class Scope : IDisposable
        {
            private readonly AntdApp _app;
            private readonly Window _previous;
            private bool _done;

            public Scope(AntdApp app, Window previous)
            {
                _app = app;
                _previous = previous;
            }

            public void Dispose()
            {
                if (_done) return;

                _done = true;
                _app.Owner = _previous;
            }
        }
    }
}
