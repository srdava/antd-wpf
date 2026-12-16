// Split out of the monolithic harness so a suite can be read and run (--filter) on its own.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Antd.Wpf.Controls;
using Antd.Wpf.Controls.Internal;
using AntdButton = Antd.Wpf.Controls.Button;
using AntdInput = Antd.Wpf.Controls.Input;
using AntdCalendar = Antd.Wpf.Controls.Calendar;
using AntdAutoComplete = Antd.Wpf.Controls.AutoComplete;
using AntdDatePicker = Antd.Wpf.Controls.DatePicker;
using AntdList = Antd.Wpf.Controls.List;
using AntdMenu = Antd.Wpf.Controls.Menu;
using AntdImage = Antd.Wpf.Controls.Image;
using AntdCard = Antd.Wpf.Controls.Card;
using Antd.Wpf.Icons;
using Antd.Wpf.Gallery;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.SmokeTests
{
    internal static partial class Program
    {
        private static void CheckTree()
        {
            var root = new TreeItem("root");
            var a = new TreeItem("a");
            var b = new TreeItem("b");
            a.Children.Add(new TreeItem("a1"));
            a.Children.Add(new TreeItem("a2"));
            root.Children.Add(a);
            root.Children.Add(b);

            Check("tree sets parent links", a.Parent == root && a.Children[0].Parent == a, "parent missing");

            root.IsChecked = true;
            Check("checking a parent checks descendants",
                a.IsChecked == true && a.Children[0].IsChecked == true && b.IsChecked == true,
                a.IsChecked + "/" + a.Children[0].IsChecked);

            root.IsChecked = false;
            Check("unchecking a parent clears descendants",
                a.IsChecked == false && a.Children[1].IsChecked == false, a.IsChecked.ToString());

            a.Children[0].IsChecked = true;
            Check("a single child makes the parent indeterminate",
                a.IsChecked == null && root.IsChecked == null, a.IsChecked + "/" + root.IsChecked);

            a.Children[1].IsChecked = true;
            Check("all children checked makes the parent checked",
                a.IsChecked == true && root.IsChecked == null, a.IsChecked.ToString());

            b.IsChecked = true;
            Check("ancestors roll up to fully checked",
                root.IsChecked == true, root.IsChecked.ToString());

            var tree = new Tree { ItemsSource = new[] { root } };
            var host = new Window
            {
                Width = 360, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { tree } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            int checkedCount = 0;
            foreach (TreeItem item in tree.GetCheckedItems()) checkedCount++;
            Check("tree lists checked nodes", checkedCount == 5, checkedCount.ToString());

            tree.ExpandAll(true);
            DoEvents();
            Check("expand all opens every parent", a.IsExpanded && root.IsExpanded, a.IsExpanded.ToString());

            tree.ExpandAll(false);
            DoEvents();
            Check("collapse all closes every parent", !a.IsExpanded && !root.IsExpanded, a.IsExpanded.ToString());

            var container = tree.ItemContainerGenerator.ContainerFromItem(root) as TreeViewItem;
            Check("tree applies the antd item container",
                container != null && container.Template != null, container == null ? "missing" : "ok");
            host.Close();
        }

        private static void CheckTreeTable()
        {
            var alpha = new TreeRow("alpha");
            alpha.Children.Add(new TreeRow("alpha-1"));
            alpha.Children.Add(new TreeRow("alpha-2"));

            var beta = new TreeRow("beta");
            var rows = new List<TreeRow> { alpha, beta };

            var table = new Antd.Wpf.Controls.Table
            {
                TreeChildrenPath = "Children",
                TreeTextPath = "Name"
            };
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "Name",
                Binding = new System.Windows.Data.Binding("Name"),
                Width = 180
            });
            table.ItemsSource = rows;
            table.Height = 220;

            var host = new Window
            {
                Width = 520, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = table
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("tree table adds an expander column",
                table.Columns.Count == 2 && table.Columns[0] is DataGridTemplateColumn,
                table.Columns.Count.ToString());
            Check("collapsed tree shows roots only", table.Items.Count == 2, table.Items.Count.ToString());

            table.ToggleNode(alpha);
            DoEvents();
            Check("expanding a node reveals its children", table.Items.Count == 4, table.Items.Count.ToString());

            table.ToggleNode(alpha);
            DoEvents();
            Check("collapsing hides them again", table.Items.Count == 2, table.Items.Count.ToString());

            table.ExpandAllNodes();
            DoEvents();
            Check("expand all opens every node", table.Items.Count == 4, table.Items.Count.ToString());

            // The expander must be keyboard reachable, not a mouse-only glyph.
            var firstRow = table.ItemContainerGenerator.ContainerFromIndex(0) as DataGridRow;
            var toggles = firstRow == null
                ? new List<System.Windows.Controls.Primitives.ButtonBase>()
                : FindVisualChildren<System.Windows.Controls.Primitives.ButtonBase>(firstRow);
            var expander = toggles.FirstOrDefault(b =>
                AutomationProperties.GetName(b) == AntdLocale.Current.Expand
                || AutomationProperties.GetName(b) == AntdLocale.Current.Collapse);
            Check("tree expander is a focusable button",
                expander != null && expander.Focusable,
                "buttons=" + toggles.Count + " named=" + (expander == null ? "none" : AutomationProperties.GetName(expander)));

            if (expander != null)
            {
                expander.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
            }
            Check("invoking the expander collapses the node", table.Items.Count == 2, table.Items.Count.ToString());

            host.Close();
        }

        private static void CheckTreeSelectAndCascader()
        {
            var parent = new TreeItem("Components");
            parent.Children.Add(new TreeItem("Button"));
            parent.Children.Add(new TreeItem("Input"));

            var treeSelect = new TreeSelect { ItemsSource = new[] { parent } };
            var host = new Window
            {
                Width = 360, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { treeSelect } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("tree select starts with the placeholder",
                treeSelect.ShowPlaceholder && !treeSelect.CanClear, treeSelect.DisplayText);

            treeSelect.SelectedItem = parent.Children[1];
            DoEvents();
            Check("tree select shows the picked node",
                treeSelect.DisplayText == "Input" && treeSelect.CanClear, treeSelect.DisplayText);

            var innerTree = treeSelect.Template.FindName("PART_Tree", treeSelect) as Tree;
            Check("tree select hosts a tree", innerTree != null && innerTree.Items.Count == 1,
                innerTree == null ? "missing" : innerTree.Items.Count.ToString());
            host.Close();

            var root = new CascaderNode("Zhejiang");
            var hangzhou = new CascaderNode("Hangzhou");
            hangzhou.Children.Add(new CascaderNode("Xihu"));
            hangzhou.Children.Add(new CascaderNode("Binjiang"));
            root.Children.Add(hangzhou);

            var cascader = new Cascader { ItemsSource = new[] { root } };
            var cHost = new Window
            {
                Width = 420, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { cascader } }
            };
            cHost.Show();
            DoEvents();
            cHost.UpdateLayout();

            cascader.IsDropDownOpen = true;
            DoEvents();
            var columns = cascader.Template.FindName("PART_Columns", cascader) as System.Windows.Controls.StackPanel;
            Check("cascader opens with one column", columns != null && columns.Children.Count == 1,
                columns == null ? "missing" : columns.Children.Count.ToString());

            var first = columns.Children[0] as System.Windows.Controls.ListBox;
            if (first != null) first.SelectedIndex = 0;
            DoEvents();
            Check("picking a parent opens the next column",
                columns.Children.Count == 2 && cascader.DisplayText == "Zhejiang",
                columns.Children.Count + " | " + cascader.DisplayText);

            var second = columns.Children[1] as System.Windows.Controls.ListBox;
            if (second != null) second.SelectedIndex = 0;
            DoEvents();
            var third = columns.Children.Count > 2 ? columns.Children[2] as System.Windows.Controls.ListBox : null;
            if (third != null) third.SelectedIndex = 1;
            DoEvents();

            Check("cascader joins the path",
                cascader.DisplayText == "Zhejiang / Hangzhou / Binjiang", cascader.DisplayText);
            Check("picking a leaf closes the panel", !cascader.IsDropDownOpen, cascader.IsDropDownOpen.ToString());
            cHost.Close();
        }

        private static void CheckTreeExpandEvent()
        {
            var root = new Antd.Wpf.Controls.TreeItem("root");
            var child = new Antd.Wpf.Controls.TreeItem("child");
            root.Children.Add(child);

            var tree = new Antd.Wpf.Controls.Tree { Width = 240 };
            tree.Items.Add(root);

            int fired = 0;
            tree.AddHandler(System.Windows.Controls.TreeViewItem.ExpandedEvent,
                new RoutedEventHandler(delegate { fired++; }), true);

            var host = new Window
            {
                Width = 420, Height = 360, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { tree } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var container = tree.ItemContainerGenerator.ContainerFromItem(root) as TreeViewItem;
            Check("tree builds TreeViewItem containers", container != null,
                container == null ? "missing" : container.GetType().Name);

            if (container != null)
            {
                container.IsExpanded = true;
                DoEvents();
                Pump(200);
                Check("expanding raises the routed Expanded event", fired == 1, fired.ToString());
            }

            host.Close();
        }

        private static void CheckTreeLazyLoading()
        {
            var root = new Antd.Wpf.Controls.TreeItem("root") { HasUnloadedChildren = true };
            var tree = new Antd.Wpf.Controls.Tree { Width = 260 };
            tree.Items.Add(root);

            int loads = 0;
            tree.LoadChildren = delegate(Antd.Wpf.Controls.TreeItem node)
            {
                loads++;
                return System.Threading.Tasks.Task.Factory.StartNew(delegate
                {
                    System.Threading.Thread.Sleep(60);
                    return (System.Collections.Generic.IEnumerable<Antd.Wpf.Controls.TreeItem>)new[]
                    {
                        new Antd.Wpf.Controls.TreeItem("child-1"),
                        new Antd.Wpf.Controls.TreeItem("child-2")
                    };
                });
            };

            var host = new Window
            {
                Width = 480, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { tree } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("lazy node shows a placeholder so it can be expanded",
                root.Children.Count == 1, root.Children.Count.ToString());

            var lazyContainer = tree.ItemContainerGenerator.ContainerFromItem(root) as TreeViewItem;
            if (lazyContainer != null) lazyContainer.IsExpanded = true;
            DoEvents();
            Pump(600);

            Check("expanding a lazy node calls the loader once", loads == 1, loads.ToString());
            Check("loaded children replace the placeholder", root.Children.Count == 2,
                root.Children.Count.ToString());
            Check("node reports itself loaded", root.IsLoaded, root.IsLoaded.ToString());
            Check("node is no longer busy", !root.IsLoading, root.IsLoading.ToString());

            root.IsExpanded = false;
            DoEvents();
            root.IsExpanded = true;
            DoEvents();
            Pump(200);
            Check("re-expanding does not load twice", loads == 1, loads.ToString());

            host.Close();
        }

        private sealed class TreeRow
        {
            public string Name { get; set; }
            public List<TreeRow> Children { get; set; }

            public TreeRow(string name)
            {
                Name = name;
                Children = new List<TreeRow>();
            }
        }
    }
}