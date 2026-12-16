using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Antd.Wpf.Controls.Internal;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// antd Select. Built on ComboBox so ItemsSource, selection, keyboard handling and
    /// popup placement come from the framework; only the visual tree is antd's.
    /// Multi-select and remote search are not covered yet (see M2 notes).
    /// </summary>
    public class SelectBase : SelectCore
    {
        private readonly DependencyPropertyDescriptor _openDescriptor;
        private DependencyPropertyDescriptor _itemsSourceHook;

        public SelectBase()
        {
            ThemeLink.Attach(this, UpdateVisualState);
            UpdateVisualState();

            // DropDownClosed is not raised when the dropdown is closed programmatically, so the
            // filter is reset from the property itself. Same trick Button uses for IsPressed.
            _openDescriptor = DependencyPropertyDescriptor.FromProperty(IsDropDownOpenProperty, typeof(SelectBase));
            _openDescriptor.AddValueChanged(this, OnOpenStateChanged);

            var selected = new ObservableCollection<object>();
            selected.CollectionChanged += OnSelectedItemsChanged;
            SetValue(SelectedItemsKey, selected);
        }

        private void OnOpenStateChanged(object sender, EventArgs e)
        {
            if (!IsDropDownOpen) ResetSearch();
        }

        private void ResetSearch()
        {
            _searchVersion++;
            if (_searchBox != null && _searchBox.Text.Length > 0) _searchBox.Text = string.Empty;
            ApplyFilter(string.Empty);
        }

        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius", typeof(CornerRadius), typeof(SelectBase),
            new FrameworkPropertyMetadata(new CornerRadius(6)));

        /// <summary>
        /// Same radius the Input uses. Driving it from a DP (instead of a markup extension in
        /// the template) keeps every bordered field on one code path, so they cannot drift apart.
        /// </summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
            "Size", typeof(AntdSize), typeof(SelectBase),
            new FrameworkPropertyMetadata(AntdSize.Middle, OnAppearanceChanged));

        public AntdSize Size
        {
            get { return (AntdSize)GetValue(SizeProperty); }
            set { SetValue(SizeProperty, value); }
        }

        public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
            "Status", typeof(AntdStatus), typeof(SelectBase),
            new FrameworkPropertyMetadata(AntdStatus.None, OnAppearanceChanged));

        public AntdStatus Status
        {
            get { return (AntdStatus)GetValue(StatusProperty); }
            set { SetValue(StatusProperty, value); }
        }

        public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
            "Placeholder", typeof(string), typeof(SelectBase),
            new FrameworkPropertyMetadata("Please select"));

        public string Placeholder
        {
            get { return (string)GetValue(PlaceholderProperty); }
            set { SetValue(PlaceholderProperty, value); }
        }

        public static readonly DependencyProperty AllowClearProperty = DependencyProperty.Register(
            "AllowClear", typeof(bool), typeof(SelectBase),
            new FrameworkPropertyMetadata(false, OnAppearanceChanged));

        public bool AllowClear
        {
            get { return (bool)GetValue(AllowClearProperty); }
            set { SetValue(AllowClearProperty, value); }
        }

        private static readonly DependencyPropertyKey HasSelectionKey = DependencyProperty.RegisterReadOnly(
            "HasSelection", typeof(bool), typeof(SelectBase), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty HasSelectionProperty = HasSelectionKey.DependencyProperty;

        public bool HasSelection
        {
            get { return (bool)GetValue(HasSelectionProperty); }
            private set { SetValue(HasSelectionKey, value); }
        }

        private static readonly DependencyPropertyKey CanClearSelectionKey = DependencyProperty.RegisterReadOnly(
            "CanClearSelection", typeof(bool), typeof(SelectBase),
            new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty CanClearSelectionProperty = CanClearSelectionKey.DependencyProperty;

        public bool CanClearSelection
        {
            get { return (bool)GetValue(CanClearSelectionProperty); }
            private set { SetValue(CanClearSelectionKey, value); }
        }

        private static readonly DependencyPropertyKey PlaceholderBrushKey = DependencyProperty.RegisterReadOnly(
            "PlaceholderBrush", typeof(Brush), typeof(SelectBase), new FrameworkPropertyMetadata(Brushes.Gray));

        public static readonly DependencyProperty PlaceholderBrushProperty = PlaceholderBrushKey.DependencyProperty;

        public Brush PlaceholderBrush
        {
            get { return (Brush)GetValue(PlaceholderBrushProperty); }
            private set { SetValue(PlaceholderBrushKey, value); }
        }

        private static readonly DependencyPropertyKey ArrowBrushKey = DependencyProperty.RegisterReadOnly(
            "ArrowBrush", typeof(Brush), typeof(SelectBase), new FrameworkPropertyMetadata(Brushes.Gray));

        public static readonly DependencyProperty ArrowBrushProperty = ArrowBrushKey.DependencyProperty;

        public Brush ArrowBrush
        {
            get { return (Brush)GetValue(ArrowBrushProperty); }
            private set { SetValue(ArrowBrushKey, value); }
        }

        public static readonly DependencyProperty FilterableProperty = DependencyProperty.Register(
            "Filterable", typeof(bool), typeof(SelectBase),
            new FrameworkPropertyMetadata(false, OnAppearanceChanged));

        /// <summary>
        /// antd's showSearch: a search box at the top of the dropdown filters the items by their
        /// display text (or <see cref="System.Windows.Controls.TextSearch.TextPath"/> when set).
        /// </summary>
        public bool Filterable
        {
            get { return (bool)GetValue(FilterableProperty); }
            set { SetValue(FilterableProperty, value); }
        }

        public static readonly DependencyProperty IsMultipleProperty = DependencyProperty.Register(
            "IsMultiple", typeof(bool), typeof(SelectBase),
            new FrameworkPropertyMetadata(false, OnMultipleChanged));

        /// <summary>antd's mode="multiple": picks accumulate as tags and the dropdown stays open.</summary>
        public bool IsMultiple
        {
            get { return (bool)GetValue(IsMultipleProperty); }
            set { SetValue(IsMultipleProperty, value); }
        }

        public static readonly DependencyProperty MaxTagCountProperty = DependencyProperty.Register(
            "MaxTagCount", typeof(int), typeof(SelectBase),
            new FrameworkPropertyMetadata(0, OnMultipleChanged));

        /// <summary>How many tags stay visible before folding into "+N". 0 shows them all.</summary>
        public int MaxTagCount
        {
            get { return (int)GetValue(MaxTagCountProperty); }
            set { SetValue(MaxTagCountProperty, value); }
        }

        private static readonly DependencyPropertyKey SelectedItemsKey = DependencyProperty.RegisterReadOnly(
            "SelectedItems", typeof(ObservableCollection<object>), typeof(SelectBase),
            new FrameworkPropertyMetadata(null));
        public static readonly DependencyProperty SelectedItemsProperty = SelectedItemsKey.DependencyProperty;

        /// <summary>Tags currently selected in multiple mode, in click order.</summary>
        public ObservableCollection<object> SelectedItems
        {
            get { return (ObservableCollection<object>)GetValue(SelectedItemsProperty); }
        }

        private System.Windows.Controls.Panel _tagHost;
        private string _tagSignature;
        private bool _suppressSelection;
        private int _alignPass;
        public static readonly DependencyProperty FilterLocallyProperty = DependencyProperty.Register(
            "FilterLocally", typeof(bool), typeof(SelectBase), new FrameworkPropertyMetadata(true));

        /// <summary>
        /// When false the search box only reports text: the host listens to
        /// <see cref="SearchTextChanged"/> and swaps ItemsSource itself (remote search).
        /// </summary>
        public bool FilterLocally
        {
            get { return (bool)GetValue(FilterLocallyProperty); }
            set { SetValue(FilterLocallyProperty, value); }
        }

        /// <summary>Raised on every keystroke in the search box (remote search hook).</summary>
        public event EventHandler<string> SearchTextChanged;

        private int _searchVersion;

        /// <summary>
        /// Incremented every time the query changes. A host that answers
        /// <see cref="SearchTextChanged"/> asynchronously captures this before awaiting, then
        /// hands the results to <see cref="TryApplyRemoteResults"/>: a slower earlier response
        /// that arrives after a newer query is dropped instead of overwriting fresher results.
        /// </summary>
        public int SearchVersion
        {
            get { return _searchVersion; }
        }

        /// <summary>
        /// Installs remote results only if no newer search was issued since
        /// <paramref name="version"/>. Returns false when the results are stale.
        /// </summary>
        public bool TryApplyRemoteResults(int version, System.Collections.IEnumerable items)
        {
            if (version != _searchVersion) return false;

            SetCurrentValue(ItemsSourceProperty, items);
            return true;
        }
        private System.Windows.Controls.TextBox _searchBox;
        private FrameworkElement _searchHost;
        private System.Windows.Controls.TextBlock _searchWatermark;
        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((SelectBase)d).UpdateVisualState();
        }

        // ---------------------------------------------------------------- display

        private static readonly DependencyPropertyKey DisplayItemKey = DependencyProperty.RegisterReadOnly(
            "DisplayItem", typeof(object), typeof(SelectBase), new FrameworkPropertyMetadata(null));

        public static readonly DependencyProperty DisplayItemProperty = DisplayItemKey.DependencyProperty;

        /// <summary>What the field shows for the current selection; the template binds this instead</summary>
        /// <summary>of the ComboBox-only SelectionBoxItem.</summary>
        public object DisplayItem
        {
            get { return GetValue(DisplayItemProperty); }
            private set { SetValue(DisplayItemKey, value); }
        }

        public static readonly DependencyProperty DisplayTemplateProperty = DependencyProperty.Register(
            "DisplayTemplate", typeof(DataTemplate), typeof(SelectBase),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public DataTemplate DisplayTemplate
        {
            get { return (DataTemplate)GetValue(DisplayTemplateProperty); }
            set { SetValue(DisplayTemplateProperty, value); }
        }

        private void UpdateDisplayItem()
        {
            SetValue(DisplayItemKey, IsMultiple ? null : SelectedItem);
        }

        protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer()
        {
            return new SelectAutomationPeer(this);
        }

        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            UpdateDisplayItem();
            base.OnSelectionChanged(e);

            // Programmatic or keyboard selection still lands in SelectedItem; in multiple mode it
            // becomes a tag and the single-selection slot is cleared again.
            if (IsMultiple && !_suppressSelection && SelectedItem != null)
            {
                object picked = SelectedItem;
                _suppressSelection = true;
                SetCurrentValue(SelectedIndexProperty, -1);
                _suppressSelection = false;

                if (!SelectedItems.Contains(picked)) SelectedItems.Add(picked);
            }

            UpdateVisualState();
        }

        protected override void OnDropDownOpened(System.EventArgs e)
        {
            base.OnDropDownOpened(e);
            ApplyEdgePlacement();
            UpdateVisualState();

            if (!Filterable || _searchBox == null) return;

            _searchBox.Text = string.Empty;
            Dispatcher.BeginInvoke(
                new Action(delegate { if (IsDropDownOpen) _searchBox.Focus(); }),
                System.Windows.Threading.DispatcherPriority.Input);
        }

        protected override void OnDropDownClosed(System.EventArgs e)
        {
            base.OnDropDownClosed(e);

            if (_searchBox != null) _searchBox.Text = string.Empty;
            ApplyFilter(string.Empty);
        }

        private System.Windows.Controls.Primitives.Popup _popup;

        private void OnPopupClosedReset(object sender, EventArgs e)
        {
            if (_searchBox != null && _searchBox.Text.Length > 0) _searchBox.Text = string.Empty;
            ApplyFilter(string.Empty);
        }
        private static void OnMultipleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var select = (Select)d;

            if (select.IsMultiple && select.SelectedItem != null)
            {
                select.ToggleItem(select.SelectedItem);
            }

            select.RebuildTags();
            select.UpdateVisualState();
        }

        private void OnSelectedItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            RebuildTags();
            UpdateVisualState();
        }

        private void ToggleItem(object item)
        {
            if (item == null) return;

            if (SelectedItems.Contains(item)) SelectedItems.Remove(item);
            else SelectedItems.Add(item);
        }

        private void RebuildTags()
        {
            if (_tagHost == null) return;

            var snapshot = ThemeScope.ResolveSnapshot(this);
            string signature = SelectedItems.Count + "|" + MaxTagCount + "|" + IsMultiple + "|"
                               + snapshot.GetHashCode() + "|" + Metrics.FontSize(snapshot.Tokens, Size);

            if (signature == _tagSignature) return;
            _tagSignature = signature;

            TagStrip.Build(_tagHost, SelectedItems, MaxTagCount, RemoveTag, snapshot, Metrics.FontSize(snapshot.Tokens, Size));
        }

        private void RemoveTag(object item)
        {
            if (item != null && SelectedItems.Contains(item)) SelectedItems.Remove(item);
        }

        /// <summary>Clicking a row toggles it and keeps the dropdown open, like antd's multiple mode.</summary>
        /// <summary>Hooks the popup content once it exists (Child is not ready during ApplyTemplate).</summary>
        /// <summary>
        /// The panel reserves 16px on every side for its shadow and WPF's placement ignores that,
        /// so the panel ends up shifted. Instead of guessing the correction, the first open
        /// measures the real offset and folds it back into the popup offsets.
        /// </summary>
        /// <summary>Flips the panel above the field when there is no room below it.</summary>
        private void ApplyEdgePlacement()
        {
            if (_popup == null) return;

            var panel = _popup.Child as FrameworkElement;
            double height = panel == null || panel.ActualHeight <= 0 ? MaxDropDownHeight : panel.ActualHeight;

            DropdownOverlay.SyncPlacement(_popup, this, AntdPlacement.Bottom, height);
        }

        private void AlignPopupToField()
        {
            if (_popup == null || _popup.Child == null) return;

            var panel = _popup.Child as FrameworkElement;
            if (panel == null || ActualHeight <= 0) return;

            const double targetGap = 4;
            bool above = _popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top;

            // Both sides are read in DIP: PointToScreen answers in physical pixels and would be
            // off by the display scale against ActualHeight and the popup offsets.
            Point fieldOrigin = ScreenMetrics.ToDipScreen(this, new Point(0, 0));
            Point panelOrigin = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

            double dx = panelOrigin.X - fieldOrigin.X;
            double targetTop = above
                ? fieldOrigin.Y - targetGap - panel.ActualHeight
                : fieldOrigin.Y + ActualHeight + targetGap;
            double dy = panelOrigin.Y - targetTop;

            if (Math.Abs(dx) < 0.5 && Math.Abs(dy) < 0.5) return;

            _popup.HorizontalOffset -= dx;
            _popup.VerticalOffset -= dy;

            // The residual is not linear (the shadow bounds are recomputed), so measure once more.
            if (++_alignPass < 3)
            {
                Dispatcher.BeginInvoke(new Action(AlignPopupToField), System.Windows.Threading.DispatcherPriority.Render);
            }
        }

        private void OnPopupOpenedAlign(object sender, EventArgs e)
        {
            _alignPass = 0;
            Dispatcher.BeginInvoke(new Action(AlignPopupToField), System.Windows.Threading.DispatcherPriority.Loaded);
        }
        // ---------------------------------------------------------------- grouping

        public static readonly DependencyProperty GroupMemberPathProperty = DependencyProperty.Register(
            "GroupMemberPath", typeof(string), typeof(SelectBase),
            new FrameworkPropertyMetadata(null, OnGroupMemberPathChanged));

        /// <summary>
        /// Property name used to group the options (antd's Select.OptGroup). The dropdown grows a
        /// header per group; filtering and multi-select keep working because only the view changes.
        /// </summary>
        public string GroupMemberPath
        {
            get { return (string)GetValue(GroupMemberPathProperty); }
            set { SetValue(GroupMemberPathProperty, value); }
        }

        private static void OnGroupMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((SelectBase)d).ApplyGrouping();
        }

        private void ApplyGrouping()
        {
            string path = GroupMemberPath;

            if (ItemsSource != null)
            {
                ICollectionView view = ItemsView;
                if (view != null)
                {
                    view.GroupDescriptions.Clear();
                    if (!string.IsNullOrEmpty(path)) view.GroupDescriptions.Add(new PropertyGroupDescription(path));
                                        view.Refresh();
                    
                                        // The dropdown binds Items, not ItemsSource, so that view needs grouping too.
                                        ICollectionView itemsView = ItemsView;
                                        if (itemsView != null)
                                        {
                                            itemsView.GroupDescriptions.Clear();
                                            if (!string.IsNullOrEmpty(path)) itemsView.GroupDescriptions.Add(new PropertyGroupDescription(path));
                                            itemsView.Refresh();
                                        }
                    view.Refresh();
                }
            }

            GroupStyle.Clear();
            if (string.IsNullOrEmpty(path))
            {
                GroupStyle.Clear();
                return;
            }

#pragma warning disable 618
            var header = new FrameworkElementFactory(typeof(TextBlock));
#pragma warning restore 618

            header.SetBinding(TextBlock.TextProperty, new Binding("Name"));
            header.SetValue(TextBlock.FontSizeProperty, 12.0);
            header.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            header.SetValue(TextBlock.MarginProperty, new Thickness(4, 6, 4, 2));
            header.SetValue(TextBlock.ForegroundProperty, ThemeScope.ResolveSnapshot(this).Brush("colorTextTertiary"));

            var style = new GroupStyle { HeaderTemplate = new DataTemplate { VisualTree = header } };
                        GroupStyle.Clear();
                        GroupStyle.Add(style);
            
                        if (_itemsView != null)
                        {
                            _itemsView.GroupStyle.Clear();
                            _itemsView.GroupStyle.Add(new GroupStyle { HeaderTemplate = new DataTemplate { VisualTree = header } });
                        }
        }
        private void OnPopupOpenedHookClicks(object sender, EventArgs e)
        {
            if (_popup == null) return;

            var child = _popup.Child as UIElement;
            if (child == null) return;

            child.PreviewMouseLeftButtonDown -= OnPopupItemMouseDown;
            child.PreviewMouseLeftButtonDown += OnPopupItemMouseDown;
        }

        private void OnPopupItemMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!IsMultiple) return;

            var container = FindComboBoxItem(e.OriginalSource as DependencyObject);
            if (container == null) return;

            ToggleItem(container.Content ?? container.DataContext);
            e.Handled = true;
        }

        private static ComboBoxItem FindComboBoxItem(DependencyObject node)
        {
            while (node != null)
            {
                var item = node as ComboBoxItem;
                if (item != null) return item;
                node = System.Windows.Media.VisualTreeHelper.GetParent(node);
            }
            return null;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (IsMultiple)
            {
                if ((e.Key == Key.Enter || e.Key == Key.Space) && IsDropDownOpen)
                {
                    int index = SelectedIndex;
                    if (index >= 0 && index < Items.Count)
                    {
                        ToggleItem(Items[index]);
                        e.Handled = true;
                        return;
                    }
                }

                if (e.Key == Key.Back && SelectedItems.Count > 0)
                {
                    SelectedItems.RemoveAt(SelectedItems.Count - 1);
                    e.Handled = true;
                    return;
                }
            }

            base.OnKeyDown(e);
        }
        // ---------------------------------------------------------------- remote search

        public static readonly DependencyProperty SearchDelayProperty = DependencyProperty.Register(
            "SearchDelay", typeof(int), typeof(SelectBase),
            new FrameworkPropertyMetadata(0));

        /// <summary>
        /// Milliseconds to wait before applying a keystroke. Zero filters immediately; set this when
        /// <see cref="FilterLocally"/> is false so each character does not fire a request.
        /// </summary>
        public int SearchDelay
        {
            get { return (int)GetValue(SearchDelayProperty); }
            set { SetValue(SearchDelayProperty, value); }
        }

        private System.Windows.Threading.DispatcherTimer _searchTimer;

        public static readonly DependencyProperty ShowLoadMoreProperty = DependencyProperty.Register(
            "ShowLoadMore", typeof(bool), typeof(SelectBase),
            new FrameworkPropertyMetadata(false, OnAppearanceChanged));

        /// <summary>Shows a footer button in the dropdown for paged loading.</summary>
        public bool ShowLoadMore
        {
            get { return (bool)GetValue(ShowLoadMoreProperty); }
            set { SetValue(ShowLoadMoreProperty, value); }
        }

        private static readonly DependencyPropertyKey IsLoadingMoreKey = DependencyProperty.RegisterReadOnly(
            "IsLoadingMore", typeof(bool), typeof(SelectBase), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty IsLoadingMoreProperty = IsLoadingMoreKey.DependencyProperty;

        /// <summary>True while the host is fetching the next page; the footer shows a spinner text.</summary>
        public bool IsLoadingMore
        {
            get { return (bool)GetValue(IsLoadingMoreProperty); }
            private set { SetValue(IsLoadingMoreKey, value); }
        }

        /// <summary>Raised when the footer button is pressed; the host loads more items and clears IsLoadingMore.</summary>
        public event EventHandler LoadMoreRequested;

        internal void RaiseLoadMore()
        {
            if (IsLoadingMore) return;

            SetValue(IsLoadingMoreKey, true);
            EventHandler handler = LoadMoreRequested;
            if (handler != null) handler(this, EventArgs.Empty);

            // Hosts that do not reset the flag would otherwise stay disabled forever.
            if (_loadMoreReset == null)
            {
                _loadMoreReset = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromSeconds(8)
                };
                _loadMoreReset.Tick += delegate
                {
                    _loadMoreReset.Stop();
                    SetValue(IsLoadingMoreKey, false);
                };
            }

            _loadMoreReset.Stop();
            _loadMoreReset.Start();
        }

        /// <summary>Called by the host when the page has arrived.</summary>
        public void CompleteLoadMore()
        {
            if (_loadMoreReset != null) _loadMoreReset.Stop();
            SetValue(IsLoadingMoreKey, false);
        }

        private System.Windows.Threading.DispatcherTimer _loadMoreReset;

        private void OnLoadMoreClick(object sender, RoutedEventArgs e)
        {
            RaiseLoadMore();
            UpdateLoadMore(GetTemplateChild("PART_LoadMoreHost") as System.Windows.FrameworkElement,
                GetTemplateChild("PART_LoadMore") as Button);
        }

        private void UpdateLoadMore(System.Windows.FrameworkElement host, Button button)
        {
            if (host != null) host.Visibility = ShowLoadMore ? Visibility.Visible : Visibility.Collapsed;
            if (button == null) return;

            button.Content = IsLoadingMore ? AntdLocale.Current.Uploading : AntdLocale.Current.LoadMore;
            button.IsEnabled = !IsLoadingMore;
        }

        // ---------------------------------------------------------------- dropdown list

        private System.Windows.Controls.ListBox _itemsView;
        private bool _suppressViewSync;

        /// <summary>
        /// The dropdown renders through our own ListBox so filtering, grouping and the pager footer
        /// all act on one view. ComboBox keeps owning the selection model; this list is a command
        /// surface that writes back and never holds a selection of its own.
        /// </summary>
        private void AttachItemsView()
        {
            var list = GetTemplateChild("PART_ItemsView") as System.Windows.Controls.ListBox;
            if (ReferenceEquals(list, _itemsView))
            {
                SyncItemsView();
                return;
            }

            if (_itemsView != null) _itemsView.SelectionChanged -= OnItemsViewSelectionChanged;
            _itemsView = list;

            if (list == null) return;

            list.SelectionChanged += OnItemsViewSelectionChanged;
            list.KeyDown -= OnItemsViewKeyDown;
            list.KeyDown += OnItemsViewKeyDown;
            SyncItemsView();
        }

        private void SyncItemsView()
        {
            if (_itemsView == null) return;

            _highlightIndex = -1;
            _itemsView.ItemsSource = ItemsView;
            // The container style comes from the template: the ComboBoxItem style cannot apply here.
            _itemsView.ItemTemplate = ItemTemplate;
            _itemsView.DisplayMemberPath = DisplayMemberPath;

            SyncViewSelection();
        }

        private void OnItemsViewSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_suppressViewSync || _itemsView == null) return;

            object item = _itemsView.SelectedItem;

            // Reset immediately: the list is a command surface, the highlight comes from ComboBox.
            _suppressViewSync = true;
            try { _itemsView.SelectedItem = null; }
            finally { _suppressViewSync = false; }

            if (item == null) return;

            if (IsMultiple) ToggleItem(item);
            else SetCurrentValue(SelectedItemProperty, item);
        }

        private void SyncViewSelection()
        {
            if (_itemsView == null) return;

            // A keyboard highlight must survive ComboBox selection churn while the list is open.
            if (_highlightIndex >= 0 && IsDropDownOpen) return;

            _suppressViewSync = true;
            try { _itemsView.SelectedItem = IsMultiple ? null : SelectedItem; }
            finally { _suppressViewSync = false; }
        }

        // ---------------------------------------------------------------- list keyboard

        private int _highlightIndex = -1;
        private string _typeAhead = string.Empty;
        private System.Windows.Threading.DispatcherTimer _typeAheadTimer;

        /// <summary>
        /// The dropdown is our own list now, so it owns the keyboard: arrows move a highlight that is
        /// deliberately kept out of the selection model, Enter commits it, Escape closes, typing jumps.
        /// </summary>
        private void OnItemsViewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (_itemsView == null) return;

            int count = _itemsView.Items.Count;
            if (count == 0) return;

            switch (e.Key)
            {
                case System.Windows.Input.Key.Down:
                    MoveHighlight(1);
                    e.Handled = true;
                    break;
                case System.Windows.Input.Key.Up:
                    MoveHighlight(-1);
                    e.Handled = true;
                    break;
                case System.Windows.Input.Key.Enter:
                    CommitHighlight();
                    e.Handled = true;
                    break;
                case System.Windows.Input.Key.Escape:
                    SetCurrentValue(IsDropDownOpenProperty, false);
                    e.Handled = true;
                    break;
                case System.Windows.Input.Key.Home:
                    SetHighlight(0);
                    e.Handled = true;
                    break;
                case System.Windows.Input.Key.End:
                    SetHighlight(count - 1);
                    e.Handled = true;
                    break;
                default:
                    string text = KeyText(e.Key);
                    if (text != null)
                    {
                        JumpTo(text);
                        e.Handled = true;
                    }
                    break;
            }
        }

        private void SetHighlight(int index)
        {
            if (_itemsView == null || index < 0 || index >= _itemsView.Items.Count) return;

            _highlightIndex = index;

            _suppressViewSync = true;
            try
            {
                _itemsView.SelectedIndex = index;
                _itemsView.ScrollIntoView(_itemsView.Items[index]);
            }
            finally { _suppressViewSync = false; }
        }

        private void MoveHighlight(int delta)
        {
            if (_itemsView == null) return;

            int count = _itemsView.Items.Count;
            int next = _highlightIndex < 0
                ? (delta > 0 ? 0 : count - 1)
                : Math.Max(0, Math.Min(count - 1, _highlightIndex + delta));

            SetHighlight(next);
        }

        private void CommitHighlight()
        {
            if (_itemsView == null) return;

            object item = _highlightIndex >= 0 && _highlightIndex < _itemsView.Items.Count
                ? _itemsView.Items[_highlightIndex]
                : null;

            if (item == null) return;

            if (IsMultiple) ToggleItem(item);
            else SetCurrentValue(SelectedItemProperty, item);

            _highlightIndex = -1;
            SetCurrentValue(IsDropDownOpenProperty, false);
        }

        private void JumpTo(string text)
        {
            if (_itemsView == null) return;

            if (_typeAheadTimer == null)
            {
                _typeAheadTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
                _typeAheadTimer.Tick += delegate
                {
                    _typeAheadTimer.Stop();
                    _typeAhead = string.Empty;
                };
            }

            _typeAhead += text;
            _typeAheadTimer.Stop();
            _typeAheadTimer.Start();

            string path = System.Windows.Controls.TextSearch.GetTextPath(this);
            for (int i = 0; i < _itemsView.Items.Count; i++)
            {
                string value = DescribeItem(_itemsView.Items[i], path);
                if (value == null) continue;
                if (!value.StartsWith(_typeAhead, StringComparison.CurrentCultureIgnoreCase)) continue;

                SetHighlight(i);
                return;
            }
        }

        private static string KeyText(System.Windows.Input.Key key)
        {
            if (key >= System.Windows.Input.Key.A && key <= System.Windows.Input.Key.Z) return key.ToString();
            if (key >= System.Windows.Input.Key.D0 && key <= System.Windows.Input.Key.D9) return ((char)('0' + (key - System.Windows.Input.Key.D0))).ToString();
            return null;
        }

        private void ScheduleFilter(string text)
        {
            _searchVersion++;
            int delay = SearchDelay;
            if (delay <= 0)
            {
                ApplyFilter(text);
                return;
            }

            if (_searchTimer == null)
            {
                _searchTimer = new System.Windows.Threading.DispatcherTimer();
                _searchTimer.Tick += delegate
                {
                    _searchTimer.Stop();
                    ApplyFilter(_pendingSearch == null ? string.Empty : _pendingSearch);
                };
            }

            _pendingSearch = text;
            _searchTimer.Stop();
            _searchTimer.Interval = TimeSpan.FromMilliseconds(delay);
            _searchTimer.Start();
        }

        private string _pendingSearch;
        private void OnSearchTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            ScheduleFilter(_searchBox.Text);

            EventHandler<string> handler = SearchTextChanged;
            if (handler != null) handler(this, _searchBox.Text);

            if (_searchWatermark != null)
            {
                _searchWatermark.Visibility = string.IsNullOrEmpty(_searchBox.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            if (!IsDropDownOpen && !string.IsNullOrEmpty(_searchBox.Text)) IsDropDownOpen = true;
        }

        /// <summary>Keeps keyboard operation while focus sits in the search box.</summary>
        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Down:
                    MoveSelection(1);
                    break;
                case Key.Up:
                    MoveSelection(-1);
                    break;
                case Key.Enter:
                    SetCurrentValue(IsDropDownOpenProperty, false);
                    break;
                case Key.Escape:
                    _searchBox.Text = string.Empty;
                    SetCurrentValue(IsDropDownOpenProperty, false);
                    break;
                default:
                    return;
            }

            e.Handled = true;
        }

        private void MoveSelection(int delta)
        {
            int count = Items.Count;
            if (count == 0) return;

            int next = SelectedIndex + delta;
            if (next < 0) next = 0;
            if (next >= count) next = count - 1;

            SetCurrentValue(SelectedIndexProperty, next);
        }

        private void ApplyFilter(string text)
        {
            if (!Filterable)
            {
                Items.SetFilter(null);
                return;
            }

            string needle = text == null ? string.Empty : text.Trim();
            if (!FilterLocally) { Items.SetFilter(null); return; }
            if (needle.Length == 0)
            {
                Items.SetFilter(null);
                return;
            }

            string path = System.Windows.Controls.TextSearch.GetTextPath(this);
            Items.SetFilter(delegate(object item)
            {
                string value = DescribeItem(item, path);
                return value != null && value.IndexOf(needle, StringComparison.CurrentCultureIgnoreCase) >= 0;
            });
        }

        private static string DescribeItem(object item, string path)
        {
            if (item == null) return null;
            if (string.IsNullOrEmpty(path)) return item.ToString();

            var property = item.GetType().GetProperty(path);
            if (property == null) return item.ToString();
            object value = property.GetValue(item, null);
            return value == null ? string.Empty : value.ToString();
        }


        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            var popup = AntdMotion.Configure(GetTemplateChild("PART_Popup") as System.Windows.Controls.Primitives.Popup);
            // ItemsSource usually arrives after GroupMemberPath in XAML, so grouping is re-applied
            // whenever the source changes.
            if (_itemsSourceHook == null)
            {
                _itemsSourceHook = DependencyPropertyDescriptor.FromProperty(ItemsSourceProperty, typeof(SelectBase));
                _itemsSourceHook.AddValueChanged(this, delegate { ApplyGrouping(); });
            AttachItemsView();
            }

            ApplyGrouping();

            var loadMoreHost = GetTemplateChild("PART_LoadMoreHost") as System.Windows.FrameworkElement;
            var loadMore = GetTemplateChild("PART_LoadMore") as Button;
            if (loadMore != null)
            {
                loadMore.Click -= OnLoadMoreClick;
                loadMore.Click += OnLoadMoreClick;
            }

            UpdateLoadMore(loadMoreHost, loadMore);
            PopupAnchor.Attach(popup, this);

            // The popup closes through several paths (selection, click-away, programmatic). Clearing
            // the filter on the popup itself is the only hook all of them go through.
            if (_popup != null) _popup.Closed -= OnPopupClosedReset;
            _popup = popup;
            if (_popup != null) _popup.Closed += OnPopupClosedReset;

            if (_popup != null)
            {
                _popup.Opened -= OnPopupOpenedHookClicks;
                _popup.Opened += OnPopupOpenedHookClicks;
                _popup.Opened -= OnPopupOpenedAlign;
                _popup.Opened += OnPopupOpenedAlign;
            }

            _tagHost = GetTemplateChild("PART_TagHost") as System.Windows.Controls.Panel;
            RebuildTags();

            if (_searchBox != null)
            {
                _searchBox.TextChanged -= OnSearchTextChanged;
                _searchBox.PreviewKeyDown -= OnSearchKeyDown;
            }

            _searchHost = GetTemplateChild("SearchHost") as FrameworkElement;
            _searchWatermark = GetTemplateChild("PART_SearchWatermark") as System.Windows.Controls.TextBlock;
            _searchBox = GetTemplateChild("PART_SearchBox") as System.Windows.Controls.TextBox;
            if (_searchBox != null)
            {
                _searchBox.TextChanged += OnSearchTextChanged;
                _searchBox.PreviewKeyDown += OnSearchKeyDown;
                _searchBox.Text = string.Empty;
            }

            ApplyFilter(string.Empty);

            var clear = GetTemplateChild("PART_ClearButton") as System.Windows.Controls.Button;
            if (clear != null)
            {
                clear.Click -= OnClearClicked;
                clear.Click += OnClearClicked;
            }
        }

        private void OnClearClicked(object sender, RoutedEventArgs e)
        {
            if (IsMultiple)
            {
                SelectedItems.Clear();
                SetCurrentValue(SelectedIndexProperty, -1);
            }
            else
            {
                SetCurrentValue(SelectedIndexProperty, -1);
            }

            e.Handled = true;
        }

        public void UpdateVisualState()
        {
            ThemeSnapshot snapshot = ThemeScope.ResolveSnapshot(this);
            AliasToken t = snapshot.Tokens;

            bool focused = IsKeyboardFocusWithin || IsDropDownOpen;
            string borderKey;
            if (!IsEnabled) borderKey = "colorBorderDisabled";
            else if (Status == AntdStatus.Error) borderKey = "colorError";
            else if (Status == AntdStatus.Warning) borderKey = "colorWarning";
            else if (focused) borderKey = "colorPrimary";
            else if (IsMouseOver) borderKey = "colorPrimaryHover";
            else borderKey = "colorBorder";

            bool hasSelection = IsMultiple ? SelectedItems.Count > 0 : SelectedIndex >= 0;

            SetCurrentValue(BackgroundProperty, snapshot.Brush(IsEnabled ? "colorBgContainer" : "colorBgContainerDisabled"));
            SetCurrentValue(ForegroundProperty, snapshot.Brush(IsEnabled ? "colorText" : "colorTextDisabled"));
            SetCurrentValue(BorderBrushProperty, snapshot.Brush(borderKey));
            SetCurrentValue(BorderThicknessProperty, new Thickness(t.LineWidth));
            SetCurrentValue(FontSizeProperty, Metrics.FontSize(t, Size));
            SetCurrentValue(MinHeightProperty, Metrics.ControlHeight(t, Size));

            if (_searchBox != null)
            {
                _searchBox.FontSize = t.FontSize;
                _searchBox.Foreground = snapshot.Brush("colorText");
                _searchBox.CaretBrush = snapshot.Brush("colorPrimary");
                _searchBox.Background = System.Windows.Media.Brushes.Transparent;
                _searchBox.BorderThickness = new Thickness(0);
                _searchBox.Padding = new Thickness(4, 6, 4, 6);
            }

            if (_searchWatermark != null)
            {
                _searchWatermark.Foreground = snapshot.Brush("colorTextPlaceholder");
                _searchWatermark.FontSize = t.FontSize;
                _searchWatermark.Text = AntdLocale.Current.Search;
            }
            SetCurrentValue(CornerRadiusProperty, new CornerRadius(Metrics.Radius(t, Size)));
            double block = Size == AntdSize.Large ? 6.5 : (Size == AntdSize.Small ? 0 : 4);
            SetCurrentValue(PaddingProperty, new Thickness(Metrics.InputPaddingInline(Size), block,
                Metrics.InputPaddingInline(Size), block));

            RebuildTags();
            SetValue(HasSelectionKey, hasSelection);
            SetValue(CanClearSelectionKey, AllowClear && hasSelection && IsEnabled);
            SetValue(PlaceholderBrushKey, snapshot.Brush("colorTextPlaceholder"));
            SetValue(ArrowBrushKey, snapshot.Brush(IsEnabled ? "colorTextTertiary" : "colorTextDisabled"));

            UpdateLoadMore(GetTemplateChild("PART_LoadMoreHost") as System.Windows.FrameworkElement,
                GetTemplateChild("PART_LoadMore") as Button);
        }

        protected override void OnMouseEnter(System.Windows.Input.MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            UpdateVisualState();
        }

        protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            UpdateVisualState();
        }
    }
}
