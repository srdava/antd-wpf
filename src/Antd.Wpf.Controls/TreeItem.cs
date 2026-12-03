using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// One node of an antd Tree. Holds the presentation state (expanded / checked) and keeps the
    /// tri-state check box consistent across parents and children the way antd does.
    /// </summary>
    public class TreeItem : INotifyPropertyChanged
    {
        private bool _suppressCascade;
        private bool? _isChecked = false;
        private bool _isExpanded;
        private bool _isEnabled = true;

        public TreeItem()
        {
            Children = new ObservableCollection<TreeItem>();
            Children.CollectionChanged += OnChildrenChanged;
        }

        public TreeItem(object header) : this()
        {
            Header = header;
        }

        public object Header { get; set; }

        /// <summary>Optional glyph shown before the label.</summary>
        public object Icon { get; set; }

        /// <summary>Optional stable identity for lookups.</summary>
        public string Key { get; set; }

        public ObservableCollection<TreeItem> Children { get; private set; }

        /// <summary>Set by the collection so check cascades can walk upwards.</summary>
        public TreeItem Parent { get; internal set; }

        private bool _isLoading;
        private bool _isLoaded;
        private bool _canLoad;
        private TreeItem _placeholder;

        /// <summary>True while <see cref="Tree.LoadChildren"/> is running.</summary>
        public bool IsLoading
        {
            get { return _isLoading; }
            internal set
            {
                if (_isLoading == value) return;
                _isLoading = value;
                Raise("IsLoading");
            }
        }

        /// <summary>Children were fetched. Deliberately independent from <see cref="HasChildren"/>:</
        /// a lazy node holds a placeholder child and must still report "not loaded".</summary>
        public bool IsLoaded
        {
            get { return _isLoaded; }
            internal set
            {
                if (_isLoaded == value) return;
                _isLoaded = value;
                Raise("IsLoaded");
            }
        }

        /// <summary>Marks a node whose children only the host can fetch.</summary>
        public bool HasUnloadedChildren
        {
            get { return _canLoad; }
            set
            {
                if (_canLoad == value) return;
                _canLoad = value;

                // Without a child the expander never appears, so the user could never ask for the
                // children. The placeholder keeps the caret visible until the real ones arrive.
                if (value && Children.Count == 0)
                {
                    _placeholder = new TreeItem(Antd.Wpf.Controls.AntdLocale.Current.Loading) { IsPlaceholder = true };
                    Children.Add(_placeholder);
                }
                else if (!value)
                {
                    RemovePlaceholder();
                }

                Raise("HasUnloadedChildren");
            }
        }

        /// <summary>Placeholder row shown while children are being fetched.</summary>
        public bool IsPlaceholder { get; private set; }

        internal void RemovePlaceholder()
        {
            if (_placeholder == null) return;

            Children.Remove(_placeholder);
            _placeholder = null;
        }

        public bool HasChildren
        {
            get { return Children.Count > 0; }
        }

        public bool IsExpanded
        {
            get { return _isExpanded; }
            set
            {
                if (_isExpanded == value) return;
                _isExpanded = value;
                Raise("IsExpanded");
            }
        }

        public bool IsEnabled
        {
            get { return _isEnabled; }
            set
            {
                if (_isEnabled == value) return;
                _isEnabled = value;
                Raise("IsEnabled");
            }
        }

        /// <summary>False / true / null (indeterminate) like antd's checkable tree.</summary>
        public bool? IsChecked
        {
            get { return _isChecked; }
            set
            {
                if (_isChecked == value) return;
                _isChecked = value;
                Raise("IsChecked");

                if (_suppressCascade) return;
                CascadeDown(value);
                CascadeUp();
            }
        }

        internal void SetCheckedSilently(bool value)
        {
            _suppressCascade = true;
            IsChecked = value;
            _suppressCascade = false;
        }

        private void CascadeDown(bool? value)
        {
            if (!value.HasValue) return;

            foreach (TreeItem child in Children)
            {
                child._suppressCascade = true;
                child.IsChecked = value;
                child._suppressCascade = false;
                child.CascadeDown(value);
            }
        }

        private void CascadeUp()
        {
            TreeItem parent = Parent;
            if (parent == null) return;

            bool allChecked = true;
            bool noneChecked = true;
            foreach (TreeItem child in parent.Children)
            {
                if (child.IsChecked == true) noneChecked = false;
                else if (child.IsChecked == false) allChecked = false;
                else { allChecked = false; noneChecked = false; }
            }

            bool? next = allChecked ? true : (noneChecked ? (bool?)false : null);

            parent._suppressCascade = true;
            parent.IsChecked = next;
            parent._suppressCascade = false;
            parent.CascadeUp();
        }

        private void OnChildrenChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (TreeItem child in e.NewItems) child.Parent = this;
            }
            if (e.OldItems != null)
            {
                foreach (TreeItem child in e.OldItems) child.Parent = null;
            }

            Raise("HasChildren");
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void Raise(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }
}
