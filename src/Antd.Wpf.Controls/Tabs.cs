using System.Windows;
using System.Windows.Controls;
using Antd.Wpf.Controls.Internal;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// antd Tabs (line type). Keyboard navigation, selection and content hosting come from
    /// <see cref="TabControl"/>; only the chrome is ours. Measured against real antd: the strip
    /// is 46 tall (12 + 22 + 12 at 14px), labels are 32 apart and the ink bar is 2 thick.
    /// </summary>
    public class Tabs : TabControl
    {
        static Tabs()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Tabs), new FrameworkPropertyMetadata(typeof(Tabs)));
        }

        public Tabs()
        {
            ThemeLink.Attach(this, UpdateVisualState);
            UpdateVisualState();
        }

        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is TabsItem;
        }

        protected override DependencyObject GetContainerForItemOverride()
        {
            return new TabsItem();
        }

        // ---------------------------------------------------------------- closing

        /// <summary>Raised before a tab is removed; set <c>Cancel</c> to keep it.</summary>
        public event System.EventHandler<TabsItemClosingEventArgs> TabClosing;

        /// <summary>Raised after the item has been removed from <see cref="Items"/>.</summary>
        public event System.EventHandler<TabsItemEventArgs> TabClosed;

        internal void RequestClose(TabsItem item)
        {
            if (item == null) return;

            var closing = new TabsItemClosingEventArgs(item);
            System.EventHandler<TabsItemClosingEventArgs> closingHandler = TabClosing;
            if (closingHandler != null)
            {
                closingHandler(this, closing);
                if (closing.Cancel) return;
            }

            // When bound via ItemsSource, mutating Items directly throws InvalidOperationException.
            if (ItemsSource != null)
            {
                var sourceList = ItemsSource as System.Collections.IList;
                if (sourceList != null && !sourceList.IsReadOnly && !sourceList.IsFixedSize)
                {
                    object data = item.DataContext ?? item.Content;
                    if (data != null && sourceList.Contains(data)) sourceList.Remove(data);
                    else if (item.Content != null && sourceList.Contains(item.Content)) sourceList.Remove(item.Content);
                }
            }
            else if (ReferenceEquals(item.Parent, this))
            {
                Items.Remove(item);
            }
            else if (item.Content != null)
            {
                Items.Remove(item.Content);
            }

            System.EventHandler<TabsItemEventArgs> closedHandler = TabClosed;
            if (closedHandler != null) closedHandler(this, new TabsItemEventArgs(item));
        }

        public static readonly DependencyProperty ItemGutterProperty = DependencyProperty.Register(
            "ItemGutter", typeof(double), typeof(Tabs), new FrameworkPropertyMetadata(32.0));

        /// <summary>Space after each tab label; antd uses 32.</summary>
        public double ItemGutter
        {
            get { return (double)GetValue(ItemGutterProperty); }
            set { SetValue(ItemGutterProperty, value); }
        }

        public void UpdateVisualState()
        {
            AliasToken t = ThemeScope.ResolveSnapshot(this).Tokens;
            ThemeSetter.SetIfDefault(this, FontSizeProperty, t.FontSize);
            ThemeSetter.SetIfDefault(this, BackgroundProperty, System.Windows.Media.Brushes.Transparent);
        }
    }

    /// <summary>
    /// One tab label. It has to be its own type: a theme dictionary can only restyle the
    /// assembly's own controls, so the stock <see cref="TabItem"/> would keep the system look.
    /// Colours come from the owning <see cref="Tabs"/> via the resource dictionary, so this
    /// class needs no state of its own.
    /// </summary>
    public class TabsItem : TabItem
    {
        public static readonly DependencyProperty ClosableProperty = DependencyProperty.Register(
            "Closable", typeof(bool), typeof(TabsItem), new FrameworkPropertyMetadata(false));

        /// <summary>Shows a close button on this tab.</summary>
        public bool Closable
        {
            get { return (bool)GetValue(ClosableProperty); }
            set { SetValue(ClosableProperty, value); }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            var close = GetTemplateChild("PART_Close") as System.Windows.Controls.Button;
            if (close == null) return;

            close.Click -= OnCloseClick;
            close.Click += OnCloseClick;
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            var tabs = ItemsControl.ItemsControlFromItemContainer(this) as Tabs;
            if (tabs != null) tabs.RequestClose(this);
        }

        static TabsItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TabsItem), new FrameworkPropertyMetadata(typeof(TabsItem)));
        }
    }
}
