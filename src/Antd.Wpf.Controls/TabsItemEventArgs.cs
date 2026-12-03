using System;

namespace Antd.Wpf.Controls
{
    /// <summary>Carries the tab that is about to close; set <see cref="Cancel"/> to keep it open.</summary>
    public sealed class TabsItemClosingEventArgs : EventArgs
    {
        public TabsItemClosingEventArgs(TabsItem item)
        {
            Item = item;
        }

        public TabsItem Item { get; private set; }

        public bool Cancel { get; set; }
    }

    /// <summary>Carries the tab that was just removed.</summary>
    public sealed class TabsItemEventArgs : EventArgs
    {
        public TabsItemEventArgs(TabsItem item)
        {
            Item = item;
        }

        public TabsItem Item { get; private set; }
    }
}
