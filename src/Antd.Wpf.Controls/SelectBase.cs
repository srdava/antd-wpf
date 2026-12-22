using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Antd.Wpf.Controls.Internal;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// Ant Design select engine: single/multiple selection, tag folding, local and debounced
    /// remote search with stale-response protection, grouping, paged load-more footer, keyboard
    /// navigation, and DPI-safe popup placement.
    /// </summary>
    public class SelectBase : SelectCore
    {
        public SelectBase()
        {
            var selected = new ObservableCollection<object>();
            selected.CollectionChanged += OnSelectedItemsChanged;
            SetValue(SelectedItemsKey, selected);

            ThemeLink.Attach(this, UpdateVisualState);
            UpdateVisualState();
        }

        private void ResetSearch()
        {
            if (_searchTimer != null) _searchTimer.Stop();
            _pendingSearch = null;
            _searchVersion++;

            if (_searchBox != null && _searchBox.Text.Length > 0)
            {
                _suppressSearchEvent = true;
                try { _searchBox.Text = string.Empty; }
                finally { _suppressSearchEvent = false; }
            }

            if (_searchWatermark != null) _searchWatermark.Visibility = Visibility.Visible;
            ApplyFilter(string.Empty);
        }

        // ---------------------------------------------------------------- properties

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
        /// display text (<see cref="SelectCore.DisplayMemberPath"/> or <see cref="TextSearch.TextPath"/>).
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

        /// <summary>Attached state on dropdown ListBoxItem containers indicating active/checked selection.</summary>
        public static readonly DependencyProperty IsOptionSelectedProperty = DependencyProperty.RegisterAttached(
            "IsOptionSelected", typeof(bool), typeof(SelectBase), new FrameworkPropertyMetadata(false));

        public static bool GetIsOptionSelected(DependencyObject element)
        {
            return element != null && (bool)element.GetValue(IsOptionSelectedProperty);
        }

        internal static void SetIsOptionSelected(DependencyObject element, bool value)
        {
            if (element != null) element.SetValue(IsOptionSelectedProperty, value);
        }

        /// <summary>Tags currently selected in multiple mode, in click order.</summary>
        public ObservableCollection<object> SelectedItems
        {
            get { return (ObservableCollection<object>)GetValue(SelectedItemsProperty); }
        }

        private Panel _tagHost;
        private ContentPresenter _selectionHost;
        private string _tagSignature;
        private bool _suppressSelection;
        private bool _suppressSearchEvent;
        private int _alignPass;
        private Popup _popup;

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

        /// <summary>Raised when the search query changes (debounced by <see cref="SearchDelay"/> when set).</summary>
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

        private TextBox _searchBox;
        private TextBlock _searchWatermark;

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((SelectBase)d).UpdateVisualState();
        }

        // ---------------------------------------------------------------- display

        private static readonly DependencyPropertyKey DisplayItemKey = DependencyProperty.RegisterReadOnly(
            "DisplayItem", typeof(object), typeof(SelectBase), new FrameworkPropertyMetadata(null));

        public static readonly DependencyProperty DisplayItemProperty = DisplayItemKey.DependencyProperty;

        /// <summary>What the field shows for the current selection.</summary>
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

        private string EffectiveTextPath()
        {
            if (!string.IsNullOrEmpty(DisplayMemberPath)) return DisplayMemberPath;
            return TextSearch.GetTextPath(this);
        }

        private void UpdateDisplayItem()
        {
            if (_selectionHost != null)
            {
                _selectionHost.ContentTemplate = DisplayTemplate ?? ItemTemplate;
            }

            if (IsMultiple || SelectedItem == null)
            {
                SetValue(DisplayItemKey, null);
                return;
            }

            if (DisplayTemplate != null || ItemTemplate != null)
            {
                SetValue(DisplayItemKey, SelectedItem);
                return;
            }

            string path = EffectiveTextPath();
            object display = string.IsNullOrEmpty(path)
                ? SelectedItem
                : ItemPropertyAccessor.ReadText(SelectedItem, path);
            SetValue(DisplayItemKey, display);
        }

        internal override bool ShouldPruneMissingSelection
        {
            get { return FilterLocally; }
        }

        internal override void OnItemsSynced()
        {
            if (IsMultiple && FilterLocally && SelectedItems != null && SelectedItems.Count > 0)
            {
                bool hasValuePath = !string.IsNullOrEmpty(SelectedValuePath);
                for (int i = SelectedItems.Count - 1; i >= 0; i--)
                {
                    object picked = SelectedItems[i];
                    if (Items.Contains(picked)) continue;

                    object replacement = null;
                    if (hasValuePath && picked != null)
                    {
                        object key = ExtractValue(picked);
                        for (int j = 0; j < Items.Count; j++)
                        {
                            if (Equals(ExtractValue(Items[j]), key))
                            {
                                replacement = Items[j];
                                break;
                            }
                        }
                    }

                    if (replacement != null) SelectedItems[i] = replacement;
                    else SelectedItems.RemoveAt(i);
                }
            }

            UpdateDisplayItem();
            SyncOptionChecks();
            UpdateVisualState();
        }

        protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer()
        {
            return new SelectAutomationPeer(this);
        }

        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            UpdateDisplayItem();
            base.OnSelectionChanged(e);

            // Programmatic selection still lands in SelectedItem; in multiple mode it
            // becomes a tag and the single-selection slot is cleared again.
            if (IsMultiple && !_suppressSelection && SelectedItem != null)
            {
                object picked = SelectedItem;
                _suppressSelection = true;
                SetCurrentValue(SelectedIndexProperty, -1);
                _suppressSelection = false;

                if (!SelectedItems.Contains(picked)) SelectedItems.Add(picked);
            }

            SyncOptionChecks();
            UpdateVisualState();
        }

        protected override void OnDropDownOpened(EventArgs e)
        {
            base.OnDropDownOpened(e);
            ApplyEdgePlacement();
            UpdateVisualState();
            _highlightIndex = -1;
            Dispatcher.BeginInvoke(new Action(SyncOptionChecks), System.Windows.Threading.DispatcherPriority.Loaded);

            if (Filterable && _searchBox != null)
            {
                if (_searchBox.Text.Length > 0)
                {
                    _suppressSearchEvent = true;
                    try { _searchBox.Text = string.Empty; }
                    finally { _suppressSearchEvent = false; }
                }
                if (_searchWatermark != null) _searchWatermark.Visibility = Visibility.Visible;

                Dispatcher.BeginInvoke(
                    new Action(delegate { if (IsDropDownOpen) _searchBox.Focus(); }),
                    System.Windows.Threading.DispatcherPriority.Input);
            }

        }

        protected override void OnDropDownClosed(EventArgs e)
        {
            base.OnDropDownClosed(e);
            _highlightIndex = -1;
            ResetSearch();
            UpdateVisualState();
        }

        private void OnPopupClosedReset(object sender, EventArgs e)
        {
            if (IsDropDownOpen)
            {
                SetCurrentValue(IsDropDownOpenProperty, false);
                return;
            }

            ResetSearch();
        }

        private static void OnMultipleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var select = (SelectBase)d;

            if (select.IsMultiple && select.SelectedItem != null)
            {
                select.ToggleItem(select.SelectedItem);
            }

            select.UpdateDisplayItem();
            select.RebuildTags();
            select.SyncOptionChecks();
            select.UpdateVisualState();
        }

        private void OnSelectedItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            _tagSignature = null;
            RebuildTags();
            SyncOptionChecks();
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
            string path = EffectiveTextPath();
            double fontSize = Metrics.FontSize(snapshot.Tokens, Size);

            var sb = new StringBuilder();
            sb.Append(SelectedItems.Count).Append('|')
              .Append(MaxTagCount).Append('|')
              .Append(IsMultiple).Append('|')
              .Append(snapshot.GetHashCode()).Append('|')
              .Append(fontSize).Append('|')
              .Append(path ?? string.Empty);

            int visible = MaxTagCount <= 0 ? SelectedItems.Count : Math.Min(MaxTagCount, SelectedItems.Count);
            for (int i = 0; i < visible; i++)
            {
                sb.Append('|').Append(TagStrip.Describe(SelectedItems[i], path));
            }

            string signature = sb.ToString();
            if (signature == _tagSignature) return;
            _tagSignature = signature;

            TagStrip.Build(_tagHost, SelectedItems, MaxTagCount, RemoveTag, snapshot, fontSize, path);
        }

        private void RemoveTag(object item)
        {
            if (item != null && SelectedItems.Contains(item)) SelectedItems.Remove(item);
        }

        // ---------------------------------------------------------------- popup alignment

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
            bool above = _popup.Placement == PlacementMode.Top;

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
            Items.SetGrouping(path);

            GroupStyle.Clear();
            if (string.IsNullOrEmpty(path))
            {
                if (_itemsView != null) _itemsView.GroupStyle.Clear();
                return;
            }

#pragma warning disable 618
            var header = new FrameworkElementFactory(typeof(TextBlock));
#pragma warning restore 618

            header.SetBinding(TextBlock.TextProperty, new Binding("Name"));
            header.SetValue(TextBlock.FontSizeProperty, 12.0);
            header.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            header.SetValue(TextBlock.MarginProperty, new Thickness(4, 6, 4, 2));
            header.SetResourceReference(TextBlock.ForegroundProperty, "Antd.colorTextTertiary");

            var style = new GroupStyle { HeaderTemplate = new DataTemplate { VisualTree = header } };
            GroupStyle.Add(style);

            if (_itemsView != null)
            {
                _itemsView.GroupStyle.Clear();
                _itemsView.GroupStyle.Add(new GroupStyle { HeaderTemplate = new DataTemplate { VisualTree = header } });
            }
        }

        // ---------------------------------------------------------------- keyboard

        protected override void OnKeyDown(KeyEventArgs e)
        {
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;

            if (!IsDropDownOpen)
            {
                if (key == Key.Down || key == Key.Up || key == Key.Enter || key == Key.Space)
                {
                    SetCurrentValue(IsDropDownOpenProperty, true);
                    e.Handled = true;
                    return;
                }
            }
            else if (!Filterable)
            {
                if (HandleListKey(key))
                {
                    e.Handled = true;
                    return;
                }
            }

            if (IsMultiple && key == Key.Back && SelectedItems.Count > 0)
            {
                bool editingSearch = _searchBox != null && _searchBox.IsKeyboardFocusWithin && _searchBox.Text.Length > 0;
                if (!editingSearch)
                {
                    SelectedItems.RemoveAt(SelectedItems.Count - 1);
                    e.Handled = true;
                    return;
                }
            }

            base.OnKeyDown(e);
        }

        // ---------------------------------------------------------------- remote search & paging

        public static readonly DependencyProperty SearchDelayProperty = DependencyProperty.Register(
            "SearchDelay", typeof(int), typeof(SelectBase),
            new FrameworkPropertyMetadata(0));

        /// <summary>
        /// Milliseconds to wait before applying a keystroke. Zero filters and notifies immediately;
        /// set this when <see cref="FilterLocally"/> is false so each character does not fire a request.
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

        /// <summary>True while the host is fetching the next page; the footer shows a busy state.</summary>
        public bool IsLoadingMore
        {
            get { return (bool)GetValue(IsLoadingMoreProperty); }
            private set { SetValue(IsLoadingMoreKey, value); }
        }

        /// <summary>Raised when the footer button is pressed; the host loads more items and calls CompleteLoadMore.</summary>
        public event EventHandler LoadMoreRequested;

        internal void RaiseLoadMore()
        {
            if (IsLoadingMore) return;

            SetValue(IsLoadingMoreKey, true);
            RefreshLoadMoreUi();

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
                    RefreshLoadMoreUi();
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
            RefreshLoadMoreUi();
        }

        private System.Windows.Threading.DispatcherTimer _loadMoreReset;

        private void OnLoadMoreClick(object sender, RoutedEventArgs e)
        {
            RaiseLoadMore();
        }

        private void RefreshLoadMoreUi()
        {
            UpdateLoadMore(GetTemplateChild("PART_LoadMoreHost") as FrameworkElement,
                GetTemplateChild("PART_LoadMore") as Button);
        }

        private void UpdateLoadMore(FrameworkElement host, Button button)
        {
            if (host != null) host.Visibility = ShowLoadMore ? Visibility.Visible : Visibility.Collapsed;
            if (button == null) return;

            button.Content = IsLoadingMore ? AntdLocale.Current.Loading : AntdLocale.Current.LoadMore;
            button.IsEnabled = !IsLoadingMore;
        }

        // ---------------------------------------------------------------- dropdown list

        private ListBox _itemsView;
        private bool _suppressViewSync;

        private void AttachItemsView()
        {
            var list = GetTemplateChild("PART_ItemsView") as ListBox;
            if (ReferenceEquals(list, _itemsView))
            {
                SyncItemsView();
                return;
            }

            if (_itemsView != null)
            {
                _itemsView.SelectionChanged -= OnItemsViewSelectionChanged;
                _itemsView.PreviewKeyDown -= OnItemsViewKeyDown;
                _itemsView.KeyDown -= OnItemsViewKeyDown;
                _itemsView.ItemContainerGenerator.StatusChanged -= OnContainersStatusChanged;
                _itemsView.RemoveHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnItemsViewScrolled));
            }
            _itemsView = list;

            if (list == null) return;

            list.IsSynchronizedWithCurrentItem = false;
            list.SelectionChanged += OnItemsViewSelectionChanged;
            list.PreviewKeyDown += OnItemsViewKeyDown;
            list.KeyDown += OnItemsViewKeyDown;
            list.ItemContainerGenerator.StatusChanged += OnContainersStatusChanged;
            list.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnItemsViewScrolled));
            SyncItemsView();
        }

        private void SyncItemsView()
        {
            if (_itemsView == null) return;

            _highlightIndex = -1;
            _suppressViewSync = true;
            try
            {
                _itemsView.IsSynchronizedWithCurrentItem = false;
                _itemsView.ItemsSource = ItemsView;
                _itemsView.ItemTemplate = ItemTemplate;
                _itemsView.DisplayMemberPath = ItemTemplate == null ? DisplayMemberPath : null;

                if (ItemContainerStyle != null && ItemContainerStyle.TargetType != null
                    && typeof(ListBoxItem).IsAssignableFrom(ItemContainerStyle.TargetType))
                {
                    _itemsView.ItemContainerStyle = ItemContainerStyle;
                }
            }
            finally
            {
                _suppressViewSync = false;
            }

            SyncViewSelection();
            SyncOptionChecks();
        }

        private void OnContainersStatusChanged(object sender, EventArgs e)
        {
            if (_itemsView != null && _itemsView.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
            {
                SyncOptionChecks();
            }
        }

        private void OnItemsViewScrolled(object sender, ScrollChangedEventArgs e)
        {
            SyncOptionChecks();
        }

        internal void SyncOptionChecks()
        {
            if (_itemsView == null) return;

            int count = _itemsView.Items.Count;
            for (int i = 0; i < count; i++)
            {
                var container = _itemsView.ItemContainerGenerator.ContainerFromIndex(i) as ListBoxItem;
                if (container == null) continue;

                object data = _itemsView.Items[i];
                bool isPicked = IsMultiple
                    ? (data != null && SelectedItems.Contains(data))
                    : (SelectedItem != null && Equals(data, SelectedItem));
                SetIsOptionSelected(container, isPicked);
            }
        }

        private void OnItemsViewSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressViewSync || _itemsView == null) return;

            object item = _itemsView.SelectedItem;

            // Reset immediately: the list acts as a command surface while SelectCore owns selection.
            _suppressViewSync = true;
            try { _itemsView.SelectedItem = null; }
            finally { _suppressViewSync = false; }

            if (item == null) return;

            if (IsMultiple)
            {
                ToggleItem(item);
            }
            else
            {
                SetCurrentValue(SelectedItemProperty, item);
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
        }

        private void SyncViewSelection()
        {
            if (_itemsView == null) return;

            // A keyboard highlight must survive selection churn while the list is open.
            if (_highlightIndex >= 0 && IsDropDownOpen) return;

            _suppressViewSync = true;
            try { _itemsView.SelectedItem = IsMultiple ? null : SelectedItem; }
            finally { _suppressViewSync = false; }
        }

        // ---------------------------------------------------------------- list keyboard

        private int _highlightIndex = -1;
        private string _typeAhead = string.Empty;
        private System.Windows.Threading.DispatcherTimer _typeAheadTimer;

        private void OnItemsViewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Handled) return;
            if (HandleListKey(e.Key)) e.Handled = true;
        }

        private bool HandleListKey(Key key)
        {
            if (_itemsView == null) return false;

            if (key == Key.Escape)
            {
                SetCurrentValue(IsDropDownOpenProperty, false);
                return true;
            }

            int count = _itemsView.Items.Count;
            if (count == 0) return false;

            switch (key)
            {
                case Key.Down:
                    MoveHighlight(1);
                    return true;
                case Key.Up:
                    MoveHighlight(-1);
                    return true;
                case Key.Enter:
                    CommitHighlight();
                    return true;
                case Key.Home:
                    SetHighlight(0);
                    return true;
                case Key.End:
                    SetHighlight(count - 1);
                    return true;
                default:
                    string text = KeyText(key);
                    if (text != null)
                    {
                        JumpTo(text);
                        return true;
                    }
                    return false;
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
            if (count == 0) return;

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

            if (IsMultiple)
            {
                ToggleItem(item);
            }
            else
            {
                SetCurrentValue(SelectedItemProperty, item);
                _highlightIndex = -1;
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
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

            string path = EffectiveTextPath();
            for (int i = 0; i < _itemsView.Items.Count; i++)
            {
                string value = DescribeItem(_itemsView.Items[i], path);
                if (value == null) continue;
                if (!value.StartsWith(_typeAhead, StringComparison.CurrentCultureIgnoreCase)) continue;

                SetHighlight(i);
                return;
            }
        }

        private static string KeyText(Key key)
        {
            if (key >= Key.A && key <= Key.Z) return key.ToString();
            if (key >= Key.D0 && key <= Key.D9) return ((char)('0' + (key - Key.D0))).ToString();
            return null;
        }

        private void ScheduleFilter(string text)
        {
            _searchVersion++;
            int delay = SearchDelay;
            if (delay <= 0)
            {
                ApplyFilter(text);
                RaiseSearchTextChanged(text);
                return;
            }

            if (_searchTimer == null)
            {
                _searchTimer = new System.Windows.Threading.DispatcherTimer();
                _searchTimer.Tick += delegate
                {
                    _searchTimer.Stop();
                    string query = _pendingSearch == null ? string.Empty : _pendingSearch;
                    ApplyFilter(query);
                    RaiseSearchTextChanged(query);
                };
            }

            _pendingSearch = text;
            _searchTimer.Stop();
            _searchTimer.Interval = TimeSpan.FromMilliseconds(delay);
            _searchTimer.Start();
        }

        private void RaiseSearchTextChanged(string text)
        {
            EventHandler<string> handler = SearchTextChanged;
            if (handler != null) handler(this, text);
        }

        private string _pendingSearch;

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            string text = _searchBox == null ? string.Empty : _searchBox.Text;

            if (_searchWatermark != null)
            {
                _searchWatermark.Visibility = string.IsNullOrEmpty(text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            if (_suppressSearchEvent) return;

            ScheduleFilter(text);

            if (!IsDropDownOpen && !string.IsNullOrEmpty(text)) SetCurrentValue(IsDropDownOpenProperty, true);
        }

        /// <summary>Keeps keyboard operation while focus sits in the search box.</summary>
        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Down:
                    MoveHighlight(1);
                    break;
                case Key.Up:
                    MoveHighlight(-1);
                    break;
                case Key.Enter:
                    if (_highlightIndex >= 0)
                    {
                        CommitHighlight();
                    }
                    else if (_itemsView != null && _itemsView.Items.Count > 0)
                    {
                        SetHighlight(0);
                        CommitHighlight();
                    }
                    else
                    {
                        SetCurrentValue(IsDropDownOpenProperty, false);
                    }
                    break;
                case Key.Escape:
                    ResetSearch();
                    SetCurrentValue(IsDropDownOpenProperty, false);
                    break;
                default:
                    return;
            }

            e.Handled = true;
        }

        private void ApplyFilter(string text)
        {
            _highlightIndex = -1;

            if (!Filterable)
            {
                Items.SetFilter(null);
                SyncSelectedIndexToView();
                return;
            }

            string needle = text == null ? string.Empty : text.Trim();
            if (!FilterLocally) { Items.SetFilter(null); return; }
            if (needle.Length == 0)
            {
                Items.SetFilter(null);
                SyncSelectedIndexToView();
                return;
            }

            string path = EffectiveTextPath();
            Items.SetFilter(delegate(object item)
            {
                string value = DescribeItem(item, path);
                return value != null && value.IndexOf(needle, StringComparison.CurrentCultureIgnoreCase) >= 0;
            });
            SyncSelectedIndexToView();
        }

        private static string DescribeItem(object item, string path)
        {
            if (item == null) return null;
            return ItemPropertyAccessor.ReadText(item, path);
        }

        /// <summary>
        /// Reacts to dependency property changes without leaving entries in the static
        /// DependencyPropertyDescriptor table, so closed Selects stay garbage-collectable.
        /// </summary>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.Property == ItemsSourceProperty)
            {
                ApplyGrouping();
                UpdateDisplayItem();
            }
            else if (e.Property == DisplayMemberPathProperty)
            {
                SyncItemsView();
                UpdateDisplayItem();
                _tagSignature = null;
                RebuildTags();
            }
            else if (e.Property == ItemTemplateProperty || e.Property == DisplayTemplateProperty)
            {
                SyncItemsView();
                UpdateDisplayItem();
            }
            else if (e.Property == ItemContainerStyleProperty)
            {
                SyncItemsView();
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            var popup = AntdMotion.Configure(GetTemplateChild("PART_Popup") as Popup);

            _selectionHost = GetTemplateChild("SelectionHost") as ContentPresenter;
            AttachItemsView();
            ApplyGrouping();
            UpdateDisplayItem();

            var loadMoreHost = GetTemplateChild("PART_LoadMoreHost") as FrameworkElement;
            var loadMore = GetTemplateChild("PART_LoadMore") as Button;
            if (loadMore != null)
            {
                loadMore.Click -= OnLoadMoreClick;
                loadMore.Click += OnLoadMoreClick;
            }

            UpdateLoadMore(loadMoreHost, loadMore);
            PopupAnchor.Attach(popup, this);

            if (_popup != null)
            {
                _popup.Closed -= OnPopupClosedReset;
                _popup.Opened -= OnPopupOpenedAlign;
            }
            _popup = popup;
            if (_popup != null)
            {
                _popup.Closed += OnPopupClosedReset;
                _popup.Opened += OnPopupOpenedAlign;
            }

            _tagHost = GetTemplateChild("PART_TagHost") as Panel;
            _tagSignature = null;
            RebuildTags();

            if (_searchBox != null)
            {
                _searchBox.TextChanged -= OnSearchTextChanged;
                _searchBox.PreviewKeyDown -= OnSearchKeyDown;
            }

            _searchWatermark = GetTemplateChild("PART_SearchWatermark") as TextBlock;
            _searchBox = GetTemplateChild("PART_SearchBox") as TextBox;
            if (_searchBox != null)
            {
                _suppressSearchEvent = true;
                try { _searchBox.Text = string.Empty; }
                finally { _suppressSearchEvent = false; }

                _searchBox.TextChanged += OnSearchTextChanged;
                _searchBox.PreviewKeyDown += OnSearchKeyDown;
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

            bool hasSelection = IsMultiple ? SelectedItems.Count > 0 : SelectedItem != null;

            ThemeSetter.SetIfDefault(this, BackgroundProperty, snapshot.Brush(IsEnabled ? "colorBgContainer" : "colorBgContainerDisabled"));
            ThemeSetter.SetIfDefault(this, ForegroundProperty, snapshot.Brush(IsEnabled ? "colorText" : "colorTextDisabled"));
            ThemeSetter.SetIfDefault(this, BorderBrushProperty, snapshot.Brush(borderKey));
            ThemeSetter.SetIfDefault(this, BorderThicknessProperty, new Thickness(t.LineWidth));
            ThemeSetter.SetIfDefault(this, FontSizeProperty, Metrics.FontSize(t, Size));
            ThemeSetter.SetIfDefault(this, MinHeightProperty, Metrics.ControlHeight(t, Size));

            if (_searchBox != null)
            {
                _searchBox.FontSize = t.FontSize;
                _searchBox.Foreground = snapshot.Brush("colorText");
                _searchBox.CaretBrush = snapshot.Brush("colorPrimary");
                _searchBox.Background = Brushes.Transparent;
                _searchBox.BorderThickness = new Thickness(0);
                _searchBox.Padding = new Thickness(4, 6, 4, 6);
            }

            if (_searchWatermark != null)
            {
                _searchWatermark.Foreground = snapshot.Brush("colorTextPlaceholder");
                _searchWatermark.FontSize = t.FontSize;
                _searchWatermark.Text = AntdLocale.Current.Search;
            }
            ThemeSetter.SetIfDefault(this, CornerRadiusProperty, new CornerRadius(Metrics.Radius(t, Size)));
            double block = Size == AntdSize.Large ? 6.5 : (Size == AntdSize.Small ? 0 : 4);
            ThemeSetter.SetIfDefault(this, PaddingProperty, new Thickness(Metrics.InputPaddingInline(Size), block,
                Metrics.InputPaddingInline(Size), block));

            RebuildTags();
            SetValue(HasSelectionKey, hasSelection);
            SetValue(CanClearSelectionKey, AllowClear && hasSelection && IsEnabled);
            SetValue(PlaceholderBrushKey, snapshot.Brush("colorTextPlaceholder"));
            SetValue(ArrowBrushKey, snapshot.Brush(IsEnabled ? "colorTextTertiary" : "colorTextDisabled"));

            RefreshLoadMoreUi();
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            UpdateVisualState();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            UpdateVisualState();
        }
    }
}
