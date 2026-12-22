using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// antd Table.
    ///
    /// WPF already ships a virtualising, sortable, resizable grid in DataGrid, so this control
    /// adapts it instead of rebuilding one: the columns API stays DataGrid's, and the antd look
    /// (header fill, hairline borders, hover and selection colours) lives in the item styles.
    /// What is not here yet: fixed columns, tree rows, expandable rows and editing.
    /// </summary>
    public class Table : DataGrid
    {
        static Table()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Table), new FrameworkPropertyMetadata(typeof(Table)));

            // ItemsSourceChanged is not an event on DataGrid: hook the DP metadata instead.
            // CoerceItemsSource wraps non-view enumerables in a Table-owned CollectionViewSource so
            // RowFilter and paging never mutate CollectionViewSource.GetDefaultView(source).
            ItemsControl.ItemsSourceProperty.OverrideMetadata(typeof(Table),
                new FrameworkPropertyMetadata(null, OnSourceReplaced, CoerceItemsSource));
        }

        public Table()
        {
            AutoGenerateColumns = false;
            CanUserAddRows = false;
            CanUserDeleteRows = false;
            CanUserResizeRows = false;
            HeadersVisibility = DataGridHeadersVisibility.Column;
            GridLinesVisibility = DataGridGridLinesVisibility.None;
            SelectionMode = DataGridSelectionMode.Single;
            SelectionUnit = DataGridSelectionUnit.FullRow;
            RowHeaderWidth = 0;
            IsReadOnly = true;
            Sorting += delegate { Dispatcher.BeginInvoke(new System.Action(ApplyPaging), System.Windows.Threading.DispatcherPriority.Background); };

            ApplyLocale();
            LocaleLink.Attach(this, ApplyLocale);


        }

        private string _localizedEmpty;

        /// <summary>Only overwrites the placeholder while the host has not supplied its own.</summary>
        private void ApplyLocale()
        {
            string text = AntdLocale.Current.NoData;
            if (EmptyText == null || EmptyText == _localizedEmpty)
            {
                SetCurrentValue(EmptyTextProperty, text);
            }
            _localizedEmpty = text;
        }
        // ---------------------------------------------------------------- editing

        // ---------------------------------------------------------------- paging

        public static readonly DependencyProperty PageSizeProperty = DependencyProperty.Register(
            "PageSize", typeof(int), typeof(Table),
            new FrameworkPropertyMetadata(0, OnPagingChanged));

        /// <summary>Rows per page; zero disables paging. Pair with the Pagination control.</summary>
        public int PageSize
        {
            get { return (int)GetValue(PageSizeProperty); }
            set { SetValue(PageSizeProperty, value); }
        }

        public static readonly DependencyProperty RowFilterProperty = DependencyProperty.Register(
            "RowFilter", typeof(Predicate<object>), typeof(Table),
            new FrameworkPropertyMetadata(null, OnPagingChanged));

        /// <summary>
        /// Extra row predicate (search / filter) that composes with the paging window instead of
        /// overwriting it: rows failing it are skipped before the page is cut.
        /// </summary>
        public Predicate<object> RowFilter
        {
            get { return (Predicate<object>)GetValue(RowFilterProperty); }
            set { SetValue(RowFilterProperty, value); }
        }

        public static readonly DependencyProperty PageIndexProperty = DependencyProperty.Register(
            "PageIndex", typeof(int), typeof(Table),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnPagingChanged, CoercePageIndex));

        /// <summary>One-based page currently shown.</summary>
        public int PageIndex
        {
            get { return (int)GetValue(PageIndexProperty); }
            set { SetValue(PageIndexProperty, value); }
        }

        private IEnumerable _rawSource;
        private ICollectionView _isolatedView;
        private ICollectionView _observedDefaultView;
        private INotifyCollectionChanged _observedDefaultSorts;
        private bool _updatingPaging;

        private static object CoerceItemsSource(DependencyObject d, object baseValue)
        {
            var table = (Table)d;
            if (table._rebuildingTree) return baseValue;

            if (baseValue == null)
            {
                table._rawSource = null;
                table._isolatedView = null;
                return null;
            }

            var incomingView = baseValue as ICollectionView;
            if (incomingView != null)
            {
                if (!ReferenceEquals(incomingView, table._isolatedView))
                {
                    table._isolatedView = incomingView;
                    table._rawSource = incomingView.SourceCollection ?? incomingView;
                }
                return incomingView;
            }

            var enumerable = baseValue as IEnumerable;
            if (enumerable == null) return baseValue;

            if (ReferenceEquals(enumerable, table._rawSource) && table._isolatedView != null)
            {
                return table._isolatedView;
            }

            table._rawSource = enumerable;
            var cvs = new CollectionViewSource { Source = enumerable };
            table._isolatedView = cvs.View;
            return table._isolatedView;
        }

        private int GetFilteredCount()
        {
            IEnumerable source = _rawSource ?? ItemsSource;
            if (source == null) return 0;

            Predicate<object> rowFilter = RowFilter;
            if (rowFilter == null)
            {
                var col = source as ICollection;
                if (col != null) return col.Count;
                int n = 0;
                foreach (object _ in source) n++;
                return n;
            }

            int count = 0;
            foreach (object item in source)
            {
                if (rowFilter(item)) count++;
            }
            return count;
        }

        /// <summary>Pages the current filtered source can fill at <see cref="PageSize"/>; one when paging is off.</summary>
        public int PageCount
        {
            get
            {
                int size = PageSize;
                if (size <= 0) return 1;

                int filtered = GetFilteredCount();
                return Math.Max(1, (filtered + size - 1) / size);
            }
        }

        /// <summary>Rows in the original source, regardless of filtering or which page is shown.</summary>
        public int TotalCount
        {
            get
            {
                IEnumerable source = _rawSource ?? ItemsSource;
                var collection = source as System.Collections.ICollection;
                if (collection != null) return collection.Count;
                if (source == null) return 0;
                int count = 0;
                foreach (object _ in source) count++;
                return count;
            }
        }

        /// <summary>
        /// Keeps the page inside the available range. Without this, filtering the source down to
        /// fewer pages leaves PageIndex pointing past the end and the table renders empty.
        /// </summary>
        private static object CoercePageIndex(DependencyObject d, object value)
        {
            var table = (Table)d;
            int page = (int)value;
            return Math.Min(table.PageCount, Math.Max(1, page));
        }

        private static void OnPagingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var table = (Table)d;
            if (table._updatingPaging) return;

            table._updatingPaging = true;
            try
            {
                if (e.Property == PageSizeProperty || e.Property == RowFilterProperty)
                {
                    table.CoerceValue(PageIndexProperty);
                }
                table.ApplyPaging();
            }
            finally
            {
                table._updatingPaging = false;
            }
        }

        /// <summary>
        /// Paging and RowFilter run exclusively on the Table's own isolated view so sibling controls
        /// bound to the same collection keep their default view untouched.
        /// </summary>
        private static void OnSourceReplaced(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var table = (Table)d;
            if (table._rebuildingTree) return;

            IEnumerable raw = table._rawSource ?? (e.NewValue as IEnumerable);
            table.ObserveSource(raw as System.Collections.Specialized.INotifyCollectionChanged);
            table.ObserveDefaultViewSorts(raw);
            table.CoerceValue(PageIndexProperty);
            table.ApplyPaging();

            table._treeSource = raw;
            table.RebuildTree();
        }

        private System.Collections.Specialized.INotifyCollectionChanged _observedSource;

        private void ObserveSource(System.Collections.Specialized.INotifyCollectionChanged source)
        {
            if (ReferenceEquals(_observedSource, source)) return;

            if (_observedSource != null) CollectionChangedEventManager.RemoveHandler(_observedSource, OnSourceCollectionChanged);
            _observedSource = source;
            if (_observedSource != null) CollectionChangedEventManager.AddHandler(_observedSource, OnSourceCollectionChanged);
        }

        private void ObserveDefaultViewSorts(IEnumerable raw)
        {
            ICollectionView defView = (raw == null || raw is ICollectionView)
                ? null
                : CollectionViewSource.GetDefaultView(raw);

            if (ReferenceEquals(_observedDefaultView, defView)) return;

            if (_observedDefaultSorts != null)
            {
                CollectionChangedEventManager.RemoveHandler(_observedDefaultSorts, OnDefaultViewSortsChanged);
                _observedDefaultSorts = null;
            }

            _observedDefaultView = defView;
            if (defView != null)
            {
                _observedDefaultSorts = defView.SortDescriptions as INotifyCollectionChanged;
                if (_observedDefaultSorts != null)
                {
                    CollectionChangedEventManager.AddHandler(_observedDefaultSorts, OnDefaultViewSortsChanged);
                }
                MirrorDefaultViewSorts();
            }
        }

        private void OnDefaultViewSortsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            MirrorDefaultViewSorts();
            ApplyPaging();
        }

        private void MirrorDefaultViewSorts()
        {
            if (_observedDefaultView == null || _isolatedView == null || ReferenceEquals(_observedDefaultView, _isolatedView))
            {
                return;
            }

            _isolatedView.SortDescriptions.Clear();
            for (int i = 0; i < _observedDefaultView.SortDescriptions.Count; i++)
            {
                _isolatedView.SortDescriptions.Add(_observedDefaultView.SortDescriptions[i]);
            }
        }

        private void OnSourceCollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CoerceValue(PageIndexProperty);
            ApplyPaging();
        }

        internal void ApplyPaging()
        {
            ICollectionView view = _isolatedView;
            if (view == null && ItemsSource != null)
            {
                view = ItemsSource as ICollectionView;
            }
            if (view == null) return;

            int size = PageSize;
            Predicate<object> rowFilter = RowFilter;

            if (size <= 0)
            {
                view.Filter = rowFilter;
                view.Refresh();
                UpdateHasRows();
                return;
            }

            // Paging follows the sorted order, not the source order: source indices put unrelated
            // rows on page two once a sort is applied. Order first, then filter by a precomputed
            // window so the predicate stays pure.
            IEnumerable source = _rawSource ?? view.SourceCollection ?? ItemsSource;
            if (source == null) return;

            var ordered = new List<object>();
            var collection = source as ICollection;
            if (collection != null) ordered.Capacity = collection.Count;

            foreach (object item in source)
            {
                if (rowFilter != null && !rowFilter(item)) continue;
                ordered.Add(item);
            }

            if (view.SortDescriptions.Count > 0)
            {
                var sorts = new SortDescription[view.SortDescriptions.Count];
                view.SortDescriptions.CopyTo(sorts, 0);
                ordered = SortByDescriptions(ordered, sorts);
            }

            int page = PageIndex < 1 ? 1 : PageIndex;
            int maxPage = Math.Max(1, (ordered.Count + size - 1) / size);
            if (page > maxPage) page = maxPage;
            int skip = (page - 1) * size;

            var window = new HashSet<object>(new RowKeyComparer());
            for (int i = skip; i < ordered.Count && i < skip + size; i++) window.Add(ordered[i]);

            view.Filter = delegate(object item) { return window.Contains(item); };
            view.Refresh();
            UpdateHasRows();
        }

        /// <summary>Orders two rows by the view's sort descriptions.</summary>
        private static List<object> SortByDescriptions(List<object> rows, SortDescription[] sorts)
        {
            int count = rows.Count;
            if (count < 2) return rows;

            // Read each sort key once per row instead of twice per comparison: 10,000 rows drop
            // from ~260k reflection lookups to 10k, which is what made big-table sorting slow.
            var keys = new object[count][];
            for (int i = 0; i < count; i++)
            {
                object item = rows[i];
                var rowKeys = new object[sorts.Length];
                for (int k = 0; k < sorts.Length; k++)
                {
                    rowKeys[k] = Read(item, sorts[k].PropertyName);
                }
                keys[i] = rowKeys;
            }

            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;

            Array.Sort(order, delegate(int x, int y)
            {
                object[] left = keys[x];
                object[] right = keys[y];

                for (int k = 0; k < sorts.Length; k++)
                {
                    int result = CompareValues(left[k], right[k]);
                    if (result == 0) continue;

                    return sorts[k].Direction == ListSortDirection.Descending ? -result : result;
                }

                return 0;
            });

            var sorted = new List<object>(count);
            for (int i = 0; i < count; i++) sorted.Add(rows[order[i]]);
            return sorted;
        }

        private static readonly Dictionary<string, PropertyInfo[]> AccessorCache = new Dictionary<string, PropertyInfo[]>(StringComparer.Ordinal);
        private static readonly object AccessorLock = new object();

        /// <summary>
        /// Total order over possibly-null values. The old version returned 0 whenever the left
        /// value was null, which broke anti-symmetry and made List.Sort throw or scramble rows on
        /// data containing nulls.
        /// </summary>
        private static int CompareValues(object a, object b)
        {
            if (ReferenceEquals(a, b)) return 0;
            if (a == null) return -1;
            if (b == null) return 1;

            var comparable = a as IComparable;
            if (comparable != null)
            {
                try
                {
                    return comparable.CompareTo(b);
                }
                catch (ArgumentException)
                {
                    // Different types (string vs int): fall back to text so the order stays total.
                }
            }

            return StringComparer.Ordinal.Compare(a.ToString(), b.ToString());
        }

        private static object Read(object item, string path)
        {
            if (item == null || string.IsNullOrEmpty(path)) return null;

            PropertyInfo[] chain = GetAccessors(item.GetType(), path);
            if (chain == null) return null;

            object value = item;
            for (int i = 0; i < chain.Length; i++)
            {
                if (value == null) return null;
                value = chain[i].GetValue(value, null);
            }

            return value;
        }

        /// <summary>Cached property chain for a path such as "Owner.Name".</summary>
        private static PropertyInfo[] GetAccessors(Type type, string path)
        {
            string key = type.FullName + "|" + path;

            lock (AccessorLock)
            {
                PropertyInfo[] cached;
                if (AccessorCache.TryGetValue(key, out cached)) return cached;

                string[] parts = path.Split('.');
                var chain = new PropertyInfo[parts.Length];
                Type current = type;

                for (int i = 0; i < parts.Length; i++)
                {
                    if (current == null) { chain = null; break; }

                    PropertyInfo property = current.GetProperty(parts[i], BindingFlags.Public | BindingFlags.Instance);
                    if (property == null) { chain = null; break; }

                    chain[i] = property;
                    current = property.PropertyType;
                }

                AccessorCache[key] = chain;
                return chain;
            }
        }

        /// <summary>Reference identity for objects, value equality for boxed structs.</summary>
        private sealed class RowKeyComparer : IEqualityComparer<object>
        {
            public new bool Equals(object x, object y)
            {
                if (ReferenceEquals(x, y)) return true;
                if (x == null || y == null) return false;

                return x.GetType().IsValueType && x.Equals(y);
            }

            public int GetHashCode(object obj)
            {
                if (obj == null) return 0;

                return obj.GetType().IsValueType
                    ? obj.GetHashCode()
                    : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
            }
        }

        public static readonly DependencyProperty IsEditableProperty = DependencyProperty.Register(
            "IsEditable", typeof(bool), typeof(Table),
            new FrameworkPropertyMetadata(false, OnIsEditableChanged));

        /// <summary>
        /// Turns cell editing on. The table stays read-only by default; when enabled, double click or
        /// F2 starts an edit and <see cref="CellEditCommitted"/> reports the value to the host.
        /// </summary>
        public bool IsEditable
        {
            get { return (bool)GetValue(IsEditableProperty); }
            set { SetValue(IsEditableProperty, value); }
        }

        private static void OnIsEditableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var table = (Table)d;
            table.IsReadOnly = !(bool)e.NewValue;

            if ((bool)e.NewValue) table.CellEditEnding += table.OnCellEditEndingInternal;
            else table.CellEditEnding -= table.OnCellEditEndingInternal;
        }

        private void OnCellEditEndingInternal(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction != DataGridEditAction.Commit) return;

            object item = e.Row == null ? null : e.Row.Item;
            object value = null;

            var box = e.EditingElement as System.Windows.Controls.TextBox;
            if (box != null) value = box.Text;

            var element = e.EditingElement as FrameworkElement;
            if (value == null && element != null) value = element.DataContext;

            EventHandler<TableCellEditEventArgs> handler = CellEditCommitted;
            if (handler != null)
            {
                handler(this, new TableCellEditEventArgs(item, e.Column, value));
            }
        }

        /// <summary>Raised after a cell edit is committed, before the binding pushes the value.</summary>
        public event EventHandler<TableCellEditEventArgs> CellEditCommitted;

        public static readonly DependencyProperty ShowRowDetailsProperty = DependencyProperty.Register(
            "ShowRowDetails", typeof(bool), typeof(Table),
            new FrameworkPropertyMetadata(false, OnShowRowDetailsChanged));

        /// <summary>
        /// antd's expandable row: shows <see cref="System.Windows.Controls.DataGrid.RowDetailsTemplate"/>
        /// under every row. DataGrid keeps the per-row visibility state, this just drives the mode.
        /// </summary>
        public bool ShowRowDetails
        {
            get { return (bool)GetValue(ShowRowDetailsProperty); }
            set { SetValue(ShowRowDetailsProperty, value); }
        }

        public static readonly DependencyProperty TreeChildrenPathProperty = DependencyProperty.Register(
            "TreeChildrenPath", typeof(string), typeof(Table),
            new FrameworkPropertyMetadata(null, OnTreeChanged));

        /// <summary>
        /// Property that returns each row's children. Setting it turns the table into a tree table:
        /// the rows are flattened into a display list, the first column gets an expander, and
        /// collapsed subtrees are filtered out.
        /// </summary>
        public string TreeChildrenPath
        {
            get { return (string)GetValue(TreeChildrenPathProperty); }
            set { SetValue(TreeChildrenPathProperty, value); }
        }

        public static readonly DependencyProperty TreeTextPathProperty = DependencyProperty.Register(
            "TreeTextPath", typeof(string), typeof(Table),
            new FrameworkPropertyMetadata(null, OnTreeChanged));

        /// <summary>Property used for the tree cell label; falls back to ToString().</summary>
        public string TreeTextPath
        {
            get { return (string)GetValue(TreeTextPathProperty); }
            set { SetValue(TreeTextPathProperty, value); }
        }

        public static readonly DependencyProperty TreeIndentProperty = DependencyProperty.Register(
            "TreeIndent", typeof(double), typeof(Table),
            new FrameworkPropertyMetadata(16.0, OnTreeChanged));

        /// <summary>Pixels of indent per level.</summary>
        public double TreeIndent
        {
            get { return (double)GetValue(TreeIndentProperty); }
            set { SetValue(TreeIndentProperty, value); }
        }

        private readonly Dictionary<object, object> _treeParent = new Dictionary<object, object>();
        private readonly Dictionary<object, int> _treeLevel = new Dictionary<object, int>();
        private readonly Dictionary<object, int> _treeChildCount = new Dictionary<object, int>();
        private readonly HashSet<object> _treeExpanded = new HashSet<object>();
        private readonly List<object> _flatRows = new List<object>();
        private DataGridTemplateColumn _treeColumn;
        private IEnumerable _treeSource;
        private bool _rebuildingTree;
        private ICollectionView _treeView;

        private static void OnTreeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((Table)d).RebuildTree();
        }



        /// <summary>Flattens the hierarchy into the grid's item list and re-applies the filter.</summary>
        internal void RebuildTree()
        {
            if (_rebuildingTree) return;

            _rebuildingTree = true;
            try
            {
                _treeParent.Clear();
                _treeLevel.Clear();
                _treeChildCount.Clear();
                _treeExpanded.Clear();
                _flatRows.Clear();

                if (!ReferenceEquals(ItemsSource, _flatRows) && !ReferenceEquals(ItemsSource, _treeView))
                {
                    _treeSource = _rawSource ?? ItemsSource;
                }

                if (string.IsNullOrEmpty(TreeChildrenPath) || _treeSource == null)
                {
                    RemoveTreeColumn();
                    if (_treeView != null) { _treeView.Filter = null; _treeView.Refresh(); _treeView = null; }
                    if (_isolatedView != null)
                    {
                        if (!ReferenceEquals(ItemsSource, _isolatedView)) ItemsSource = _isolatedView;
                    }
                    else if (!ReferenceEquals(ItemsSource, _treeSource))
                    {
                        ItemsSource = _treeSource;
                    }
                    return;
                }

                foreach (object root in _treeSource) IndexNode(root, null, 0);

                EnsureTreeColumn();
                _treeView = new CollectionViewSource { Source = _flatRows }.View;
                ItemsSource = _treeView;

                if (_treeView != null)
                {
                    _treeView.Filter = FilterNode;
                    _treeView.Refresh();
                }
            }
            finally
            {
                _rebuildingTree = false;
            }
        }

        private void IndexNode(object item, object parent, int level)
        {
            if (item == null) return;

            _treeParent[item] = parent;
            _treeLevel[item] = level;
            _flatRows.Add(item);

            List<object> children = GetTreeChildren(item);
            _treeChildCount[item] = children.Count;

            for (int i = 0; i < children.Count; i++) IndexNode(children[i], item, level + 1);
        }

        private List<object> GetTreeChildren(object item)
        {
            var list = new List<object>();
            if (item == null || string.IsNullOrEmpty(TreeChildrenPath)) return list;

            PropertyInfo property = item.GetType().GetProperty(TreeChildrenPath);
            if (property == null) return list;

            var children = property.GetValue(item, null) as IEnumerable;
            if (children == null) return list;

            foreach (object child in children) list.Add(child);
            return list;
        }

        private bool FilterNode(object item)
        {
            object parent;
            if (!_treeParent.TryGetValue(item, out parent) || parent == null) return true;

            object cursor = parent;
            while (cursor != null)
            {
                if (!_treeExpanded.Contains(cursor)) return false;

                object up;
                _treeParent.TryGetValue(cursor, out up);
                cursor = up;
            }
            return true;
        }

        /// <summary>Expands or collapses one node.</summary>
        public void ToggleNode(object item)
        {
            if (item == null || !_treeParent.ContainsKey(item)) return;

            if (_treeExpanded.Contains(item)) _treeExpanded.Remove(item);
            else _treeExpanded.Add(item);

            RefreshTreeView();
        }

        /// <summary>Expands every node so the whole hierarchy is visible.</summary>
        public void ExpandAllNodes()
        {
            foreach (object key in _treeParent.Keys) _treeExpanded.Add(key);
            RefreshTreeView();
        }

        /// <summary>Collapses every node back to the roots.</summary>
        public void CollapseAllNodes()
        {
            _treeExpanded.Clear();
            RefreshTreeView();
        }

        internal bool IsTreeNodeExpanded(object item)
        {
            return _treeExpanded.Contains(item);
        }

        internal int GetTreeLevel(object item)
        {
            int level;
            return _treeLevel.TryGetValue(item, out level) ? level : 0;
        }

        internal bool TreeHasChildren(object item)
        {
            int count;
            return _treeChildCount.TryGetValue(item, out count) && count > 0;
        }

        internal string GetTreeText(object item)
        {
            if (item == null) return string.Empty;
            if (string.IsNullOrEmpty(TreeTextPath)) return item.ToString();

            PropertyInfo property = item.GetType().GetProperty(TreeTextPath);
            if (property == null) return item.ToString();

            object value = property.GetValue(item, null);
            return value == null ? string.Empty : value.ToString();
        }

        private void RefreshTreeView()
        {
            try
            {
                if (_treeView != null) _treeView.Refresh();
                else Items.Refresh();
            }
            catch (InvalidOperationException)
            {
                // No collection view yet; the next rebuild handles it.
            }
        }

        private void EnsureTreeColumn()
        {
            if (_treeColumn != null) return;

#pragma warning disable 618
            var factory = new FrameworkElementFactory(typeof(Internal.TreeCell));
#pragma warning restore 618

            var column = new DataGridTemplateColumn
            {
                Header = string.Empty,
                CanUserSort = false,
                CellTemplate = new DataTemplate { VisualTree = factory }
            };

            _treeColumn = column;
            Columns.Insert(0, column);
        }

        private void RemoveTreeColumn()
        {
            if (_treeColumn == null) return;

            Columns.Remove(_treeColumn);
            _treeColumn = null;
        }
        private static void OnShowRowDetailsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var table = (Table)d;
            table.RowDetailsVisibilityMode = table.ShowRowDetails
                ? DataGridRowDetailsVisibilityMode.Visible
                : DataGridRowDetailsVisibilityMode.Collapsed;
        }
        public static readonly DependencyProperty BorderedProperty = DependencyProperty.Register(
            "Bordered", typeof(bool), typeof(Table), new FrameworkPropertyMetadata(true));

        /// <summary>Draws the outer and horizontal hairlines, antd's default table.</summary>
        public bool Bordered
        {
            get { return (bool)GetValue(BorderedProperty); }
            set { SetValue(BorderedProperty, value); }
        }

        public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
            "EmptyText", typeof(string), typeof(Table), new FrameworkPropertyMetadata(null));

        public string EmptyText
        {
            get { return (string)GetValue(EmptyTextProperty); }
            set { SetValue(EmptyTextProperty, value); }
        }

        private static readonly DependencyPropertyKey HasRowsKey = DependencyProperty.RegisterReadOnly(
            "HasRows", typeof(bool), typeof(Table), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty HasRowsProperty = HasRowsKey.DependencyProperty;

        /// <summary>False when the source is empty; the gallery binds an Empty placeholder to it.</summary>
        public bool HasRows
        {
            get { return (bool)GetValue(HasRowsProperty); }
            private set { SetValue(HasRowsKey, value); }
        }

        protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
        {
            base.OnItemsSourceChanged(oldValue, newValue);

            var oldNotify = oldValue as INotifyCollectionChanged;
            if (oldNotify != null) CollectionChangedEventManager.RemoveHandler(oldNotify, OnCollectionChanged);

            var newNotify = newValue as INotifyCollectionChanged;
            if (newNotify != null) CollectionChangedEventManager.AddHandler(newNotify, OnCollectionChanged);

            UpdateHasRows();
        }

        private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            UpdateHasRows();
        }

        private void UpdateHasRows()
        {
            var items = Items;
            HasRows = items != null && items.Count > 0;
        }
    }
}
