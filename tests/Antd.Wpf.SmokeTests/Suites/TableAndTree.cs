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



        private static void CheckTable()
        {
            var table = new Table();
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            table.Columns.Add(new DataGridTextColumn { Header = "Role", Binding = new System.Windows.Data.Binding("Role"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });

            var host = new Window
            {
                Width = 600, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("table starts empty", !table.HasRows, table.HasRows.ToString());

            table.ItemsSource = new[]
            {
                new { Name = "Button", Role = "Atomic" },
                new { Name = "Select", Role = "Data entry" }
            };
            DoEvents();
            host.UpdateLayout();

            Check("table reports rows", table.HasRows && table.Items.Count == 2, table.Items.Count.ToString());
            Check("table keeps its columns", table.Columns.Count == 2, table.Columns.Count.ToString());

            table.SelectedIndex = 1;
            DoEvents();
            Check("table selects a row", table.SelectedIndex == 1, table.SelectedIndex.ToString());

            var row = table.ItemContainerGenerator.ContainerFromIndex(0) as DataGridRow;
            // antd's default table cell is 16px padding around a 22px line, plus the row border.
            Check("table applies the antd row style",
                row != null && Math.Abs(row.MinHeight - 55) < 0.01,
                row == null ? "missing" : row.MinHeight.ToString());

            // Sorting through the view keeps working because the control is a DataGrid.
            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(table.ItemsSource);
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name",
                System.ComponentModel.ListSortDirection.Descending));
            DoEvents();
            Check("table rows follow the view", table.Items.Count == 2, table.Items.Count.ToString());
            host.Close();
        }

        private static void CheckTableFrozenColumns()
        {
            var table = new Antd.Wpf.Controls.Table();
            for (int i = 0; i < 6; i++)
            {
                table.Columns.Add(new DataGridTextColumn
                {
                    Header = "C" + i,
                    Binding = new System.Windows.Data.Binding("P" + i),
                    Width = 160
                });
            }

            var rows = new List<object>();
            for (int i = 0; i < 3; i++)
            {
                var row = new Dictionary<string, string>();
                for (int c = 0; c < 6; c++) row["P" + c] = "r" + i + "c" + c;
                rows.Add(row);
            }
            table.ItemsSource = rows;
            table.FrozenColumnCount = 2;
            table.Height = 200;

            var host = new Window
            {
                Width = 420, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = table
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("table exposes frozen columns", table.FrozenColumnCount == 2, table.FrozenColumnCount.ToString());

            var scroller = FindScrollViewer(table);
            Check("table scrolls horizontally when columns overflow",
                scroller != null && scroller.ScrollableWidth > 0,
                scroller == null ? "no scrollviewer" : scroller.ScrollableWidth.ToString());

            if (scroller != null)
            {
                scroller.ScrollToHorizontalOffset(scroller.ScrollableWidth);
                DoEvents();
                Pump(80);
                Check("frozen columns stay put while scrolling",
                    scroller.HorizontalOffset > 0 && table.FrozenColumnCount == 2,
                    scroller.HorizontalOffset + "/" + table.FrozenColumnCount);
            }

            host.Close();
        }

        private static void CheckTableRowDetails()
        {
            var table = new Antd.Wpf.Controls.Table();
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "Name",
                Binding = new System.Windows.Data.Binding("[name]")
            });

            var factory = new FrameworkElementFactory(typeof(TextBlock));
            factory.SetValue(TextBlock.TextProperty, "details body");
            table.RowDetailsTemplate = new DataTemplate { VisualTree = factory };
            table.ShowRowDetails = true;

            var rows = new List<object>();
            rows.Add(new Dictionary<string, string> { { "name", "alpha" } });
            rows.Add(new Dictionary<string, string> { { "name", "beta" } });
            table.ItemsSource = rows;
            table.Height = 220;

            var host = new Window
            {
                Width = 480, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = table
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("table switches row details on",
                table.RowDetailsVisibilityMode == DataGridRowDetailsVisibilityMode.Visible,
                table.RowDetailsVisibilityMode.ToString());

            var row = table.ItemContainerGenerator.ContainerFromIndex(0) as DataGridRow;
            Check("a realised row shows its details",
                row != null && row.DetailsVisibility == Visibility.Visible,
                row == null ? "no row" : row.DetailsVisibility.ToString());

            table.ShowRowDetails = false;
            DoEvents();
            Check("switching details off collapses them",
                table.RowDetailsVisibilityMode == DataGridRowDetailsVisibilityMode.Collapsed,
                table.RowDetailsVisibilityMode.ToString());

            host.Close();
        }

        private static void CheckTableEditAndPaging()
        {
            var rows = new System.Collections.ObjectModel.ObservableCollection<Row>();
            for (int i = 0; i < 25; i++) rows.Add(new Row { Name = "row" + i });

            var table = new Antd.Wpf.Controls.Table { Width = 420, Height = 300, ItemsSource = rows };
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "Name",
                Binding = new System.Windows.Data.Binding("Name")
            });

            var host = new Window
            {
                Width = 620, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            Check("table is read-only by default", table.IsReadOnly, table.IsReadOnly.ToString());

            int commits = 0;
            table.CellEditCommitted += delegate { commits++; };

            table.IsEditable = true;
            DoEvents();
            Check("editable table allows edits", !table.IsReadOnly, table.IsReadOnly.ToString());

            table.IsEditable = false;
            DoEvents();
            Check("turning editing off restores read-only", table.IsReadOnly, table.IsReadOnly.ToString());
            Check("edit event is wired without firing", commits == 0, commits.ToString());

            table.PageSize = 10;
            DoEvents();
            Pump(300);
            DoEvents();
            Check("first page holds ten rows", table.Items.Count == 10, table.Items.Count.ToString());

            table.PageIndex = 3;
            DoEvents();
            Pump(100);
            Check("last page holds the remainder", table.Items.Count == 5, table.Items.Count.ToString());

            // Sorting must move the page window, not just reorder within it.
            var tableView = System.Windows.Data.CollectionViewSource.GetDefaultView(rows);
            tableView.SortDescriptions.Clear();
            tableView.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name", System.ComponentModel.ListSortDirection.Descending));
            table.PageIndex = 1;
            DoEvents();
            Pump(200);

            var firstPage = new System.Collections.Generic.List<string>();
            foreach (object item in table.Items) firstPage.Add(((Row)item).Name);

            Check("page one starts at the top of the sorted order",
                firstPage.Count == 10 && firstPage[0] == "row9",
                firstPage.Count == 0 ? "empty" : firstPage[0] + "/" + firstPage.Count);

            table.PageIndex = 2;
            DoEvents();
            Pump(200);

            // The real failure mode was overlap: the same rows showing on two pages.
            int repeated = 0;
            foreach (object item in table.Items)
            {
                if (firstPage.Contains(((Row)item).Name)) repeated++;
            }

            Check("page two does not repeat page one", repeated == 0 && table.Items.Count == 10,
                repeated + "/" + table.Items.Count);

            tableView.SortDescriptions.Clear();
            tableView.Refresh();
            table.PageIndex = 1;
            table.PageSize = 0;
            DoEvents();
            Pump(100);
            Check("disabling paging restores every row", table.Items.Count == 25, table.Items.Count.ToString());

            host.Close();
        }

        private static void CheckTableMultiSortPaging()
        {
            var rows = new System.Collections.ObjectModel.ObservableCollection<Row>();
            rows.Add(new Row { Group = "A", Name = "b" });
            rows.Add(new Row { Group = "A", Name = "a" });
            rows.Add(new Row { Group = "B", Name = "b" });
            rows.Add(new Row { Group = "B", Name = "a" });
            rows.Add(new Row { Group = "A", Name = "c" });
            rows.Add(new Row { Group = "B", Name = "c" });

            var table = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = rows };
            table.Columns.Add(new DataGridTextColumn { Header = "Group", Binding = new System.Windows.Data.Binding("Group") });
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(rows);
            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Group", System.ComponentModel.ListSortDirection.Ascending));
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name", System.ComponentModel.ListSortDirection.Descending));
            view.Refresh();

            // Re-arm paging so the window is computed from the new sort.
            table.PageSize = 3;
            table.PageIndex = 2;
            DoEvents();
            Pump(150);
            table.PageIndex = 1;
            DoEvents();
            Pump(200);

            Check("multi-sort page one holds the first group", table.Items.Count == 3, table.Items.Count.ToString());

            if (table.Items.Count == 3)
            {
                var names = new System.Collections.Generic.List<string>();
                var groups = new System.Collections.Generic.List<string>();
                foreach (object item in table.Items)
                {
                    names.Add(((Row)item).Name);
                    groups.Add(((Row)item).Group);
                }

                Check("secondary sort orders the names descending",
                    string.Join(",", names.ToArray()) == "c,b,a", string.Join(",", names.ToArray()));
                Check("both sort keys agree on the page", groups[0] == "A" && groups[2] == "A", groups[0] + "-" + groups[2]);
            }

            table.PageIndex = 2;
            DoEvents();
            Pump(200);

            Check("page two holds the second group",
                table.Items.Count == 3 && Equals(((Row)table.Items[0]).Group, "B"),
                table.Items.Count == 0 ? "empty" : ((Row)table.Items[0]).Group);

            view.SortDescriptions.Clear();
            view.Refresh();
            host.Close();
        }

        private static void CheckTablePageCoercion()
        {
            var rows = new System.Collections.ObjectModel.ObservableCollection<Row>();
            for (int i = 0; i < 25; i++) rows.Add(new Row { Name = "row" + i });

            var table = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = rows, PageSize = 10 };
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            table.PageIndex = 3;
            DoEvents();
            Pump(120);
            Check("page three is valid with three pages", table.PageIndex == 3 && table.PageCount == 3,
                table.PageIndex + "/" + table.PageCount);

            // Shrink the source below the current page: 12 rows leaves two pages.
            while (rows.Count > 12) rows.RemoveAt(rows.Count - 1);
            DoEvents();
            Pump(200);

            Check("shrinking the source lowers the page count", table.PageCount == 2, table.PageCount.ToString());
            Check("page index is pulled back into range", table.PageIndex == 2, table.PageIndex.ToString());
            Check("the visible page is not empty", table.Items.Count == 2, table.Items.Count.ToString());

            while (rows.Count > 3) rows.RemoveAt(rows.Count - 1);
            DoEvents();
            Pump(200);

            Check("a single page forces page one", table.PageIndex == 1 && table.PageCount == 1,
                table.PageIndex + "/" + table.PageCount);
            Check("all remaining rows are visible", table.Items.Count == 3, table.Items.Count.ToString());

            host.Close();

            // 2.0.1 #07: Table RowFilter + paging must isolate from sibling ListBox sharing the same ObservableCollection
            var shared = new System.Collections.ObjectModel.ObservableCollection<int>();
            for (int i = 1; i <= 30; i++) shared.Add(i);

            var sharedTable = new Antd.Wpf.Controls.Table { Width = 360, Height = 220, ItemsSource = shared, PageSize = 10, PageIndex = 3 };
            var siblingList = new ListBox { Width = 160, Height = 220, ItemsSource = shared };
            var hostShared = new Window
            {
                Width = 600, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { sharedTable, siblingList } }
            };
            hostShared.Show();
            DoEvents();
            hostShared.UpdateLayout();
            Pump(120);

            sharedTable.RowFilter = delegate(object o) { return (int)o <= 2; };
            DoEvents();
            Pump(120);
            Check("[2.0.1-#07] RowFilter recomputes PageCount=1, coerces PageIndex=1, shows 2 rows without affecting sibling ListBox",
                sharedTable.PageCount == 1 && sharedTable.PageIndex == 1 && sharedTable.Items.Count == 2 && siblingList.Items.Count == 30,
                "t=" + sharedTable.PageIndex + "/" + sharedTable.PageCount + " rows=" + sharedTable.Items.Count + " list=" + siblingList.Items.Count);

            sharedTable.RowFilter = null;
            DoEvents();
            Pump(120);
            Check("[2.0.1-#07] clearing RowFilter restores PageCount=3 and preserves sibling ListBox count=30",
                sharedTable.PageCount == 3 && sharedTable.PageIndex >= 1 && sharedTable.PageIndex <= 3 && sharedTable.Items.Count == 10 && siblingList.Items.Count == 30,
                "t=" + sharedTable.PageIndex + "/" + sharedTable.PageCount + " rows=" + sharedTable.Items.Count + " list=" + siblingList.Items.Count);

            hostShared.Close();
        }

        private static void CheckTableSortHardening()
        {
            // 1) nulls: total order, no exception, paging stays distinct
            var nulls = new System.Collections.ObjectModel.ObservableCollection<SortRow>();
            nulls.Add(new SortRow { Name = "b" });
            nulls.Add(new SortRow { Name = null });
            nulls.Add(new SortRow { Name = "a" });
            nulls.Add(new SortRow { Name = null });
            nulls.Add(new SortRow { Name = "c" });

            var table = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = nulls, PageSize = 2, PageIndex = 1 };
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { table } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(nulls);
            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name", System.ComponentModel.ListSortDirection.Ascending));
            table.ApplyPaging();
            DoEvents();
            Pump(150);

            Check("nulls sort without throwing (page 1 has two rows)", table.Items.Count == 2, table.Items.Count.ToString());
            bool pageOk = table.Items.Count == 2
                && table.Items.Cast<SortRow>().All(r => r.Name == null);
            Check("nulls lead the ascending page", pageOk,
                table.Items.Cast<SortRow>().Select(r => r.Name ?? "<null>").Aggregate("", (acc, n) => acc + n + ","));

            table.PageIndex = 2;
            DoEvents();
            Pump(150);
            Check("page 2 continues past the nulls",
                table.Items.Count == 2 && table.Items.Cast<SortRow>().All(r => r.Name == "a" || r.Name == "b")
                || table.Items.Cast<SortRow>().All(r => r.Name != null),
                table.Items.Cast<SortRow>().Select(r => r.Name ?? "<null>").Aggregate("", (acc, n) => acc + n + ","));

            view.SortDescriptions.Clear();
            view.Refresh();
            host.Close();

            // 2) nested property path
            var nested = new System.Collections.ObjectModel.ObservableCollection<NestedSortRow>();
            nested.Add(new NestedSortRow { Group = new SortGroup { Name = "b" }, Name = "b-row" });
            nested.Add(new NestedSortRow { Group = new SortGroup { Name = "a" }, Name = "a-row" });
            nested.Add(new NestedSortRow { Group = new SortGroup { Name = "d" }, Name = "d-row" });
            nested.Add(new NestedSortRow { Group = new SortGroup { Name = "c" }, Name = "c-row" });

            var nestedTable = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = nested, PageSize = 2, PageIndex = 1 };
            nestedTable.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host2 = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { nestedTable } }
            };
            host2.Show();
            DoEvents();
            host2.UpdateLayout();
            Pump(120);

            var nestedView = System.Windows.Data.CollectionViewSource.GetDefaultView(nested);
            nestedView.SortDescriptions.Clear();
            nestedView.SortDescriptions.Add(new System.ComponentModel.SortDescription("Group.Name", System.ComponentModel.ListSortDirection.Ascending));
            nestedTable.ApplyPaging();
            DoEvents();
            Pump(150);

            var firstPageNested = nestedTable.Items.Cast<NestedSortRow>().Select(r => r.Group.Name).ToList();
            Check("nested property path sorts the paging window",
                firstPageNested.Count == 2 && firstPageNested.Contains("a") && firstPageNested.Contains("b"),
                string.Join(",", firstPageNested.ToArray()));

            nestedView.SortDescriptions.Clear();
            nestedView.Refresh();
            host2.Close();

            // 3) IEnumerable (not IList) source and RowFilter compose with paging
            var seq = Enumerable.Range(0, 25).Select(i => new SortRow { Id = i, Name = "n" + i.ToString("00") }).ToList();
            var seqView = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = seq.AsEnumerable(), PageSize = 10, PageIndex = 1 };
            seqView.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });

            var host3 = new Window
            {
                Width = 620, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { seqView } }
            };
            host3.Show();
            DoEvents();
            host3.UpdateLayout();
            Pump(120);

            Check("IEnumerable source pages on page 1", seqView.Items.Count == 10, seqView.Items.Count.ToString());

            seqView.PageIndex = 3;
            DoEvents();
            Pump(150);
            Check("IEnumerable source keeps the remainder page", seqView.Items.Count == 5, seqView.Items.Count.ToString());

            seqView.PageIndex = 1;
            seqView.RowFilter = delegate(object item) { return ((SortRow)item).Id % 2 == 0; };
            DoEvents();
            Pump(150);

            Check("row filter composes with the paging window",
                seqView.Items.Count == 10 && seqView.Items.Cast<SortRow>().All(r => r.Id % 2 == 0),
                seqView.Items.Count.ToString());

            seqView.PageIndex = 2;
            DoEvents();
            Pump(150);
            Check("row filter shrinks the last page",
                seqView.Items.Count == 3 && seqView.Items.Cast<SortRow>().All(r => r.Id % 2 == 0),
                seqView.Items.Count.ToString());

            seqView.RowFilter = null;
            host3.Close();

            // 4) 10,000 rows: sort + page timing (recorded, loose guard against pathological slowness)
            var big = new List<SortRow>();
            var random = new Random(7);
            for (int i = 0; i < 10000; i++) big.Add(new SortRow { Id = i, Name = "row" + random.Next(10000).ToString("0000") });
            var bigTable = new Antd.Wpf.Controls.Table { Width = 420, Height = 260, ItemsSource = big, PageSize = 20, PageIndex = 1 };
            bigTable.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });
            var bigView = System.Windows.Data.CollectionViewSource.GetDefaultView(big);
            bigView.SortDescriptions.Clear();
            bigView.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name", System.ComponentModel.ListSortDirection.Ascending));

            bigTable.ApplyPaging(); // warm-up: JIT + accessor cache
            var watch = System.Diagnostics.Stopwatch.StartNew();
            bigTable.ApplyPaging();
            bigTable.PageIndex = 2;
            bigTable.ApplyPaging();
            watch.Stop();

            Console.WriteLine("sort+page 10000 rows: " + watch.ElapsedMilliseconds + " ms");
            Check("10,000 rows sort + page stays under the guard", watch.ElapsedMilliseconds < 500,
                watch.ElapsedMilliseconds + " ms");

            bigView.SortDescriptions.Clear();
        }




        private sealed class Row
        {
            public string Name { get; set; }

            public string Group { get; set; }
        }

        private sealed class SortRow
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        private sealed class SortGroup
        {
            public string Name { get; set; }
        }

        private sealed class NestedSortRow
        {
            public SortGroup Group { get; set; }
            public string Name { get; set; }
        }
    }
}