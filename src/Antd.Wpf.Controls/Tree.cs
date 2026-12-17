using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// antd Tree. Built on TreeView so expansion, keyboard navigation and selection come from the
    /// framework; the antd look lives in the TreeViewItem template and the item data template.
    /// </summary>
    public class Tree : TreeView
    {
        static Tree()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Tree), new FrameworkPropertyMetadata(typeof(Tree)));
        }

        // ---------------------------------------------------------------- lazy children

        /// <summary>Called the first time a node with <c>HasUnloadedChildren</c> is expanded.</summary>
        public System.Func<TreeItem, System.Threading.Tasks.Task<System.Collections.Generic.IEnumerable<TreeItem>>> LoadChildren { get; set; }

        public Tree()
        {
            AddHandler(TreeViewItem.ExpandedEvent, new RoutedEventHandler(OnNodeExpanded), true);
        }

        private void OnNodeExpanded(object sender, RoutedEventArgs e)
        {
            var container = e.OriginalSource as TreeViewItem;
            if (container == null) return;

            StartLoading(container.DataContext as TreeItem);
        }

        /// <summary>Starts a fetch when the node asked for one and still has none.</summary>
        public void StartLoading(TreeItem node)
        {
            if (node == null || LoadChildren == null) return;
            if (node.IsLoaded || node.IsLoading) return;

            // A node that already carries real children needs no fetch; only a placeholder qualifies.
            foreach (TreeItem child in node.Children)
            {
                if (!child.IsPlaceholder) return;
            }

            node.IsLoading = true;

            System.Threading.Tasks.Task<System.Collections.Generic.IEnumerable<TreeItem>> pending;
            try
            {
                pending = LoadChildren(node);
            }
            catch (System.Exception)
            {
                node.IsLoading = false;
                node.RemovePlaceholder();
                node.IsLoaded = true;
                return;
            }

            if (pending == null)
            {
                node.IsLoading = false;
                node.RemovePlaceholder();
                node.IsLoaded = true;
                return;
            }

            pending.ContinueWith(delegate(System.Threading.Tasks.Task<System.Collections.Generic.IEnumerable<TreeItem>> task)
            {
                System.Exception observed = task.Exception;
                if (observed != null) { /* observed to prevent UnobservedTaskException */ }

                Dispatcher.BeginInvoke(new System.Action(delegate
                {
                    node.IsLoading = false;
                    node.RemovePlaceholder();

                    if (task.Status == System.Threading.Tasks.TaskStatus.RanToCompletion && task.Result != null)
                    {
                        foreach (TreeItem child in task.Result) node.Children.Add(child);
                    }

                    // Even an empty or failed load must stop the busy state.
                    node.IsLoaded = true;
                }));
            });
        }

        public static readonly DependencyProperty CheckableProperty = DependencyProperty.Register(
            "Checkable", typeof(bool), typeof(Tree),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>Shows a tri-state check box on every node.</summary>
        public bool Checkable
        {
            get { return (bool)GetValue(CheckableProperty); }
            set { SetValue(CheckableProperty, value); }
        }

        public static readonly DependencyProperty ShowIconProperty = DependencyProperty.Register(
            "ShowIcon", typeof(bool), typeof(Tree), new FrameworkPropertyMetadata(false));

        public bool ShowIcon
        {
            get { return (bool)GetValue(ShowIconProperty); }
            set { SetValue(ShowIconProperty, value); }
        }

        /// <summary>Nodes whose check box is fully checked, in document order.</summary>
        public IEnumerable<TreeItem> GetCheckedItems()
        {
            var result = new List<TreeItem>();
            CollectChecked(Items, result);
            return result;
        }

        private static void CollectChecked(ItemCollection items, List<TreeItem> result)
        {
            foreach (object entry in items)
            {
                var node = entry as TreeItem;
                if (node == null) continue;
                if (node.IsChecked == true) result.Add(node);
                CollectChecked(node.Children, result);
            }
        }

        private static void CollectChecked(IEnumerable<TreeItem> nodes, List<TreeItem> result)
        {
            foreach (TreeItem node in nodes)
            {
                if (node.IsChecked == true) result.Add(node);
                CollectChecked(node.Children, result);
            }
        }

        /// <summary>Expands or collapses every node that has children.</summary>
        public void ExpandAll(bool expanded)
        {
            foreach (object entry in Items)
            {
                SetExpanded(entry as TreeItem, expanded);
            }
        }

        private static void SetExpanded(TreeItem node, bool expanded)
        {
            if (node == null) return;
            if (node.HasChildren) node.IsExpanded = expanded;
            foreach (TreeItem child in node.Children) SetExpanded(child, expanded);
        }
    }
}
