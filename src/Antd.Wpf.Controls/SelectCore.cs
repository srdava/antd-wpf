using System;
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// What this library actually used from ComboBox: an item list, an ItemsSource bridge, a
    /// selection, a dropdown flag and a couple of layout knobs.
    ///
    /// Single-view rule (learned the hard way): filtering and grouping must both act on
    /// <see cref="ItemsView"/>, the one view the dropdown is bound to. Creating a second view via
    /// CollectionViewSource.GetDefaultView silently split them and grouping headers disappeared.
    /// </summary>
    public abstract class SelectCore : Control
    {
        protected SelectCore()
        {
            Items = new SelectItemCollection();
            GroupStyle = new System.Collections.ObjectModel.ObservableCollection<GroupStyle>();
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
            ((SelectCore)d).Items.ReplaceAll(e.NewValue as IEnumerable);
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
            core.SetCurrentValue(SelectedIndexProperty, core.Items.IndexOf(e.NewValue));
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
            int index = (int)e.NewValue;
            // Index refers to what the user sees, matching ComboBox behaviour under a filter.
            object item = null;
            if (index >= 0)
            {
                int seen = 0;
                foreach (object candidate in core.ItemsView)
                {
                    if (seen++ != index) continue;
                    item = candidate;
                    break;
                }
            }

            core.SetCurrentValue(SelectedItemProperty, item);
        }

        public event SelectionChangedEventHandler SelectionChanged;

        private void RaiseSelectionChanged(object oldItem, object newItem)
        {
            var args = new SelectionChangedEventArgs(
                System.Windows.Controls.Primitives.Selector.SelectionChangedEvent,
                new[] { oldItem }, new[] { newItem });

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
