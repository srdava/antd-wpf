using System;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using Antd.Wpf.Controls.Internal;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// antd Pagination: previous/next arrows plus numbered pages with an ellipsis when the range
    /// is too long. Pages beyond the first/last two collapse into "…", same rule as antd.
    /// </summary>
    public class Pagination : Control
    {
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new AntdContainerAutomationPeer(this, AutomationControlType.Pane, "Pagination");
        }
        private Panel _host;

        static Pagination()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Pagination), new FrameworkPropertyMetadata(typeof(Pagination)));
        }

        public Pagination()
        {
            ThemeLink.Attach(this, UpdateVisualState);
            UpdateVisualState();
        }

        public static readonly DependencyProperty TotalProperty = DependencyProperty.Register(
            "Total", typeof(int), typeof(Pagination), new FrameworkPropertyMetadata(0, OnRangeChanged));

        public int Total
        {
            get { return (int)GetValue(TotalProperty); }
            set { SetValue(TotalProperty, value); }
        }

        public static readonly DependencyProperty PageSizeProperty = DependencyProperty.Register(
            "PageSize", typeof(int), typeof(Pagination), new FrameworkPropertyMetadata(10, OnRangeChanged));

        public int PageSize
        {
            get { return (int)GetValue(PageSizeProperty); }
            set { SetValue(PageSizeProperty, value); }
        }

        public static readonly DependencyProperty CurrentProperty = DependencyProperty.Register(
            "Current", typeof(int), typeof(Pagination),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnRangeChanged, CoerceCurrent));

        /// <summary>One-based page number.</summary>
        public int Current
        {
            get { return (int)GetValue(CurrentProperty); }
            set { SetValue(CurrentProperty, value); }
        }

        public int PageCount
        {
            get
            {
                int size = Math.Max(1, PageSize);
                return Math.Max(1, (Total + size - 1) / size);
            }
        }

        /// <summary>Raised when the user picks a page; <c>NewValue</c> is the one-based page.</summary>
        public event RoutedPropertyChangedEventHandler<int> PageChanged;

        // ---------------------------------------------------------------- size changer + jumper

        public static readonly DependencyProperty ShowSizeChangerProperty = DependencyProperty.Register(
            "ShowSizeChanger", typeof(bool), typeof(Pagination),
            new FrameworkPropertyMetadata(false, OnRangeChanged));

        /// <summary>Shows the "rows per page" selector to the left of the page buttons.</summary>
        public bool ShowSizeChanger
        {
            get { return (bool)GetValue(ShowSizeChangerProperty); }
            set { SetValue(ShowSizeChangerProperty, value); }
        }

        public static readonly DependencyProperty ShowQuickJumperProperty = DependencyProperty.Register(
            "ShowQuickJumper", typeof(bool), typeof(Pagination),
            new FrameworkPropertyMetadata(false, OnRangeChanged));

        /// <summary>Shows a "jump to page" box to the right of the page buttons.</summary>
        public bool ShowQuickJumper
        {
            get { return (bool)GetValue(ShowQuickJumperProperty); }
            set { SetValue(ShowQuickJumperProperty, value); }
        }

        private int[] _sizes = { 10, 20, 50, 100 };

        private void AddSizeChanger()
        {
            if (_host == null) return;

            var box = new ComboBox
            {
                Name = "PART_SizeChanger",
                Width = 88,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            foreach (int size in _sizes) box.Items.Add(size);
            box.SelectedItem = PageSize;

            if (box.SelectedItem == null)
            {
                box.Items.Add(PageSize);
                box.SelectedItem = PageSize;
            }

            box.SelectionChanged += delegate
            {
                if (box.SelectedItem == null) return;
                int size = (int)box.SelectedItem;
                if (size == PageSize) return;

                SetCurrentValue(PageSizeProperty, size);
                SetCurrentValue(CurrentProperty, 1);
            };

            _host.Children.Insert(0, box);
        }

        private void AddQuickJumper()
        {
            if (_host == null) return;

            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };

            panel.Children.Add(new TextBlock
            {
                Text = AntdLocale.Current.JumpTo,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });

            var input = new TextBox { Name = "PART_QuickJumper", Width = 44, VerticalContentAlignment = VerticalAlignment.Center };
            input.KeyDown += delegate(object sender, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key != System.Windows.Input.Key.Enter) return;

                int page;
                if (int.TryParse(input.Text, out page)) GoTo(page);

                e.Handled = true;
            };

            input.LostFocus += delegate
            {
                int page;
                if (int.TryParse(input.Text, out page)) GoTo(page);
            };

            panel.Children.Add(input);
            panel.Children.Add(new TextBlock { Text = AntdLocale.Current.PageSuffix, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });

            _host.Children.Add(panel);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _host = GetTemplateChild("PART_Host") as Panel;
            Rebuild();
        }

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var pagination = (Pagination)d;
            pagination.CoerceValue(CurrentProperty);
            pagination.Rebuild();
        }

        private static object CoerceCurrent(DependencyObject d, object value)
        {
            var pagination = (Pagination)d;
            int page = (int)value;
            return Math.Min(pagination.PageCount, Math.Max(1, page));
        }

        private void GoTo(int page)
        {
            int target = Math.Min(PageCount, Math.Max(1, page));
            if (target == Current)
            {
                Rebuild();
                return;
            }

            int previous = Current;
            SetCurrentValue(CurrentProperty, target);

            RoutedPropertyChangedEventHandler<int> handler = PageChanged;
            if (handler != null)
            {
                handler(this, new RoutedPropertyChangedEventArgs<int>(previous, target));
            }
        }

        private void Rebuild()
        {
            if (_host == null) return;

            _host.Children.Clear();
            int pages = PageCount;
            int current = Math.Min(pages, Math.Max(1, Current));

            _host.Children.Add(CreateButton("\u2039", current - 1, current <= 1, false));

            int last = 0;
            for (int page = 1; page <= pages; page++)
            {
                bool near = page <= 2 || page > pages - 2 || Math.Abs(page - current) <= 1;
                if (!near)
                {
                    // Collapse the middle into a single ellipsis.
                    if (last != -1)
                    {
                        _host.Children.Add(CreateEllipsis());
                        last = -1;
                    }
                    continue;
                }

                _host.Children.Add(CreateButton(page.ToString(), page, false, page == current));
                last = page;
            }

            _host.Children.Add(CreateButton("\u203A", current + 1, current >= pages, false));

            if (ShowSizeChanger) AddSizeChanger();
            if (ShowQuickJumper) AddQuickJumper();
        }

        private PaginationPageButton CreateButton(string text, int page, bool disabled, bool active)
        {
            var button = new PaginationPageButton
            {
                Content = text,
                IsActive = active,
                IsEnabled = !disabled
            };
            button.Click += delegate { GoTo(page); };
            return button;
        }

        private PaginationPageButton CreateEllipsis()
        {
            return new PaginationPageButton { Content = "\u2026", IsEnabled = false, IsEllipsis = true };
        }

        public void UpdateVisualState()
        {
            AliasToken t = ThemeScope.ResolveSnapshot(this).Tokens;
            ThemeSetter.SetIfDefault(this, FontSizeProperty, t.FontSize);
            ThemeSetter.SetIfDefault(this, BackgroundProperty, System.Windows.Media.Brushes.Transparent);
            ThemeSetter.SetIfDefault(this, PaddingProperty, new Thickness(0));
        }
    }

    /// <summary>Square page button; the active one gets the primary outline antd uses.</summary>
    public class PaginationPageButton : Button
    {
        static PaginationPageButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(PaginationPageButton),
                new FrameworkPropertyMetadata(typeof(PaginationPageButton)));
        }

        public PaginationPageButton()
        {
            Width = 32;
            Height = 32;
            Margin = new Thickness(4, 0, 0, 0);
            Padding = new Thickness(0);
            MinHeight = 0;
            Variant = ButtonVariant.Text;
        }

        public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
            "IsActive", typeof(bool), typeof(PaginationPageButton), new FrameworkPropertyMetadata(false));

        public bool IsActive
        {
            get { return (bool)GetValue(IsActiveProperty); }
            set { SetValue(IsActiveProperty, value); }
        }

        public static readonly DependencyProperty IsEllipsisProperty = DependencyProperty.Register(
            "IsEllipsis", typeof(bool), typeof(PaginationPageButton), new FrameworkPropertyMetadata(false));

        public bool IsEllipsis
        {
            get { return (bool)GetValue(IsEllipsisProperty); }
            set { SetValue(IsEllipsisProperty, value); }
        }
    }
}
