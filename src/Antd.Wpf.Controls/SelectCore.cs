using System;
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Antd.Wpf.Controls.Internal;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// What this library actually used from ComboBox: an item list, an ItemsSource bridge with
    /// live INotifyCollectionChanged tracking, SelectedItem/SelectedIndex/SelectedValue sync,
    /// a dropdown flag and layout knobs.
    ///
    /// Single-view rule (learned the hard way): filtering and grouping must both act on
    /// <see cref="ItemsView"/>, the one view the dropdown is bound to.
    /// </summary>
    public abstract class SelectCore : Control
    {
        private bool _syncingSelection;

        protected SelectCore()
        {
            Items = new SelectItemCollection();
            Items.CollectionChanged += OnDirectItemsChanged;
            GroupStyle = new System.Collections.ObjectModel.ObservableCollection<GroupStyle>();
        }

        private bool _replacingItems;

        /// <summary>
        /// True when local collection edits should clear/rebind removed selections; remote paging
        /// overrides this to false so switching pages keeps the user's pick intact.
        /// </summary>
        internal virtual bool ShouldPruneMissingSelection
        {
            get { return true; }
        }

        /// <summary>Notifies subclasses (e.g. SelectBase multi-select tags) after source items change.</summary>
        internal virtual void OnItemsSynced()
        {
        }

        private void OnDirectItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (_replacingItems) return;
            SyncSelectionAfterItemsChanged();
        }

        // ---------------------------------------------------------------- items

        public SelectItemCollection Items { get; private set; }

        /// <summary>The single view over <see cref="Items"/>; filtering and grouping live here.</summary>
        public ICollectionView ItemsView
        {
            get { return Items.View; }
        }

        public System.Collections.ObjectModel.ObservableCollection<GroupStyle> GroupStyle { get; private set; }

        /// <summary>Options the dropdown currently shows (filter applied).</summary>
        public int VisibleCount
        {
            get
            {
                int count = 0;
                foreach (object item in ItemsView) count++;
                return count;
            }
        }

        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            "ItemsSource", typeof(IEnumerable), typeof(SelectCore),
            new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

        public IEnumerable ItemsSource
        {
            get { return (IEnumerable)GetValue(ItemsSourceProperty); }
            set { SetValue(ItemsSourceProperty, value); }
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var core = (SelectCore)d;

            var oldNotify = e.OldValue as INotifyCollectionChanged;
            if (oldNotify != null) CollectionChangedEventManager.RemoveHandler(oldNotify, core.OnSourceCollectionChanged);

            var newNotify = e.NewValue as INotifyCollectionChanged;
            if (newNotify != null) CollectionChangedEventManager.AddHandler(newNotify, core.OnSourceCollectionChanged);

            core._replacingItems = true;
            try { core.Items.ReplaceAll(e.NewValue as IEnumerable); }
            finally { core._replacingItems = false; }
            core.SyncSelectionAfterItemsChanged();
        }

        private void OnSourceCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            _replacingItems = true;
            try { Items.ReplaceAll(ItemsSource); }
            finally { _replacingItems = false; }
            SyncSelectionAfterItemsChanged();
        }

        private void SyncSelectionAfterItemsChanged()
        {
            if (_syncingSelection) return;

            // If SelectedValue was bound before ItemsSource populated, resolve SelectedItem now.
            if (SelectedItem == null && SelectedValue != null)
            {
                SelectByValue(SelectedValue);
                OnItemsSynced();
                return;
            }

            if (SelectedItem != null)
            {
                if (Items.Contains(SelectedItem))
                {
                    _syncingSelection = true;
                    try
                    {
                        SetCurrentValue(SelectedIndexProperty, IndexInView(SelectedItem));
                    }
                    finally
                    {
                        _syncingSelection = false;
                    }
                }
                else if (ShouldPruneMissingSelection)
                {
                    object oldItem = SelectedItem;
                    object replacement = null;

                    if (!string.IsNullOrEmpty(SelectedValuePath) && SelectedValue != null)
                    {
                        for (int i = 0; i < Items.Count; i++)
                        {
                            object candidate = Items[i];
                            if (Equals(ExtractValue(candidate), SelectedValue))
                            {
                                replacement = candidate;
                                break;
                            }
                        }
                    }

                    _syncingSelection = true;
                    try
                    {
                        SetCurrentValue(SelectedItemProperty, replacement);
                        SetCurrentValue(SelectedIndexProperty, IndexInView(replacement));
                        SetCurrentValue(SelectedValueProperty, replacement == null ? null : ExtractValue(replacement));
                    }
                    finally
                    {
                        _syncingSelection = false;
                    }

                    if (!Equals(oldItem, replacement))
                    {
                        RaiseSelectionChanged(oldItem, replacement);
                    }
                }
                else
                {
                    _syncingSelection = true;
                    try
                    {
                        SetCurrentValue(SelectedIndexProperty, IndexInView(SelectedItem));
                    }
                    finally
                    {
                        _syncingSelection = false;
                    }
                }
            }

            OnItemsSynced();
        }

        public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(
            "ItemTemplate", typeof(DataTemplate), typeof(SelectCore),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public DataTemplate ItemTemplate
        {
            get { return (DataTemplate)GetValue(ItemTemplateProperty); }
            set { SetValue(ItemTemplateProperty, value); }
        }

        public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(
            "DisplayMemberPath", typeof(string), typeof(SelectCore),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public string DisplayMemberPath
        {
            get { return (string)GetValue(DisplayMemberPathProperty); }
            set { SetValue(DisplayMemberPathProperty, value); }
        }

        public static readonly DependencyProperty ItemContainerStyleProperty = DependencyProperty.Register(
            "ItemContainerStyle", typeof(Style), typeof(SelectCore), new FrameworkPropertyMetadata(null));

        public Style ItemContainerStyle
        {
            get { return (Style)GetValue(ItemContainerStyleProperty); }
            set { SetValue(ItemContainerStyleProperty, value); }
        }

        public static readonly DependencyProperty MaxDropDownHeightProperty = DependencyProperty.Register(
            "MaxDropDownHeight", typeof(double), typeof(SelectCore),
            new FrameworkPropertyMetadata(256.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public double MaxDropDownHeight
        {
            get { return (double)GetValue(MaxDropDownHeightProperty); }
            set { SetValue(MaxDropDownHeightProperty, value); }
        }

        // ---------------------------------------------------------------- selection

        public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
            "SelectedItem", typeof(object), typeof(SelectCore),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedItemChanged));

        public object SelectedItem
        {
            get { return GetValue(SelectedItemProperty); }
            set { SetValue(SelectedItemProperty, value); }
        }

        private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var core = (SelectCore)d;
            if (core._syncingSelection) return;

            core._syncingSelection = true;
            try
            {
                core.SetCurrentValue(SelectedIndexProperty, core.IndexInView(e.NewValue));
                core.SetCurrentValue(SelectedValueProperty, core.ExtractValue(e.NewValue));
            }
            finally
            {
                core._syncingSelection = false;
            }

            core.RaiseSelectionChanged(e.OldValue, e.NewValue);
        }

        public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
            "SelectedIndex", typeof(int), typeof(SelectCore),
            new FrameworkPropertyMetadata(-1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedIndexChanged));

        public int SelectedIndex
        {
            get { return (int)GetValue(SelectedIndexProperty); }
            set { SetValue(SelectedIndexProperty, value); }
        }

        private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var core = (SelectCore)d;
            if (core._syncingSelection) return;

            int index = (int)e.NewValue;
            object oldItem = core.SelectedItem;
            object newItem = core.ItemAtViewIndex(index);

            core._syncingSelection = true;
            try
            {
                core.SetCurrentValue(SelectedItemProperty, newItem);
                core.SetCurrentValue(SelectedValueProperty, core.ExtractValue(newItem));
            }
            finally
            {
                core._syncingSelection = false;
            }

            if (!Equals(oldItem, newItem))
            {
                core.RaiseSelectionChanged(oldItem, newItem);
            }
        }

        public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
            "SelectedValue", typeof(object), typeof(SelectCore),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

        public object SelectedValue
        {
            get { return GetValue(SelectedValueProperty); }
            set { SetValue(SelectedValueProperty, value); }
        }

        public static readonly DependencyProperty SelectedValuePathProperty = DependencyProperty.Register(
            "SelectedValuePath", typeof(string), typeof(SelectCore),
            new FrameworkPropertyMetadata(null, OnSelectedValuePathChanged));

        public string SelectedValuePath
        {
            get { return (string)GetValue(SelectedValuePathProperty); }
            set { SetValue(SelectedValuePathProperty, value); }
        }

        private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var core = (SelectCore)d;
            if (core._syncingSelection) return;

            core.SelectByValue(e.NewValue);
        }

        private static void OnSelectedValuePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var core = (SelectCore)d;
            if (core._syncingSelection) return;

            if (core.SelectedItem != null)
            {
                core._syncingSelection = true;
                try
                {
                    core.SetCurrentValue(SelectedValueProperty, core.ExtractValue(core.SelectedItem));
                }
                finally
                {
                    core._syncingSelection = false;
                }
            }
            else if (core.SelectedValue != null)
            {
                core.SelectByValue(core.SelectedValue);
            }
        }

        private void SelectByValue(object targetValue)
        {
            object oldItem = SelectedItem;
            object match = null;

            if (targetValue != null)
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    object candidate = Items[i];
                    if (Equals(ExtractValue(candidate), targetValue))
                    {
                        match = candidate;
                        break;
                    }
                }
            }

            _syncingSelection = true;
            try
            {
                SetCurrentValue(SelectedItemProperty, match);
                SetCurrentValue(SelectedIndexProperty, IndexInView(match));
            }
            finally
            {
                _syncingSelection = false;
            }

            if (!Equals(oldItem, match))
            {
                RaiseSelectionChanged(oldItem, match);
            }
        }

        internal object ExtractValue(object item)
        {
            if (item == null) return null;
            string path = SelectedValuePath;
            return string.IsNullOrEmpty(path) ? item : ItemPropertyAccessor.ReadValue(item, path);
        }

        internal void SyncSelectedIndexToView()
        {
            if (_syncingSelection) return;

            _syncingSelection = true;
            try
            {
                SetCurrentValue(SelectedIndexProperty, IndexInView(SelectedItem));
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        internal int IndexInView(object item)
        {
            if (item == null) return -1;

            int index = 0;
            foreach (object candidate in ItemsView)
            {
                if (Equals(candidate, item)) return index;
                index++;
            }
            return -1;
        }

        internal object ItemAtViewIndex(int index)
        {
            if (index < 0) return null;

            int seen = 0;
            foreach (object candidate in ItemsView)
            {
                if (seen++ == index) return candidate;
            }
            return null;
        }

        public event SelectionChangedEventHandler SelectionChanged;

        private void RaiseSelectionChanged(object oldItem, object newItem)
        {
            IList removed = oldItem == null ? (IList)new object[0] : new[] { oldItem };
            IList added = newItem == null ? (IList)new object[0] : new[] { newItem };

            var args = new SelectionChangedEventArgs(
                System.Windows.Controls.Primitives.Selector.SelectionChangedEvent,
                removed, added);

            OnSelectionChanged(args);

            SelectionChangedEventHandler handler = SelectionChanged;
            if (handler != null) handler(this, args);
        }

        protected virtual void OnSelectionChanged(SelectionChangedEventArgs e)
        {
        }

        // ---------------------------------------------------------------- popup

        public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
            "IsDropDownOpen", typeof(bool), typeof(SelectCore),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsDropDownOpenChanged));

        public bool IsDropDownOpen
        {
            get { return (bool)GetValue(IsDropDownOpenProperty); }
            set { SetValue(IsDropDownOpenProperty, value); }
        }

        private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var core = (SelectCore)d;
            if ((bool)e.NewValue) core.OnDropDownOpened(EventArgs.Empty);
            else core.OnDropDownClosed(EventArgs.Empty);
        }

        protected virtual void OnDropDownOpened(EventArgs e)
        {
        }

        protected virtual void OnDropDownClosed(EventArgs e)
        {
        }
    }

    /// <summary>Item list with a single view; the only place filtering and grouping may be applied.</summary>
    public sealed class SelectItemCollection : IList, INotifyCollectionChanged
    {
        private readonly System.Collections.Generic.List<object> _items = new System.Collections.Generic.List<object>();
        private ListCollectionView _view;

        public event NotifyCollectionChangedEventHandler CollectionChanged;

        public ListCollectionView View
        {
            get
            {
                if (_view == null) _view = new ListCollectionView(this);
                return _view;
            }
        }

        public void SetFilter(Predicate<object> filter)
        {
            View.Filter = filter;
            View.Refresh();
        }

        public void SetGrouping(string path)
        {
            View.GroupDescriptions.Clear();
            if (!string.IsNullOrEmpty(path)) View.GroupDescriptions.Add(new PropertyGroupDescription(path));
            View.Refresh();
        }

        public object this[int index]
        {
            get { return _items[index]; }
            set { _items[index] = value; Raise(); }
        }

        public int Count { get { return _items.Count; } }
        public bool IsReadOnly { get { return false; } }
        public bool IsFixedSize { get { return false; } }
        public object SyncRoot { get { return _items; } }
        public bool IsSynchronized { get { return false; } }

        public int Add(object value)
        {
            _items.Add(value);
            Raise();
            return _items.Count - 1;
        }

        public void Clear()
        {
            _items.Clear();
            Raise();
        }

        public bool Contains(object value) { return _items.Contains(value); }
        public int IndexOf(object value) { return _items.IndexOf(value); }

        public void Insert(int index, object value)
        {
            _items.Insert(index, value);
            Raise();
        }

        public void Remove(object value)
        {
            _items.Remove(value);
            Raise();
        }

        public void RemoveAt(int index)
        {
            _items.RemoveAt(index);
            Raise();
        }

        public void CopyTo(Array array, int index) { ((ICollection)_items).CopyTo(array, index); }
        public IEnumerator GetEnumerator() { return _items.GetEnumerator(); }

        internal void ReplaceAll(IEnumerable source)
        {
            _items.Clear();
            if (source != null)
            {
                foreach (object item in source) _items.Add(item);
            }

            Raise();
        }

        private void Raise()
        {
            if (_view != null) _view.Refresh();

            NotifyCollectionChangedEventHandler handler = CollectionChanged;
            if (handler != null) handler(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }
}