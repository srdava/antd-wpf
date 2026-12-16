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
        private static void CheckRemoteSearch()
        {
            var select = new Select { Filterable = true, FilterLocally = false, Width = 240 };
            select.Items.Add("Paris");
            select.Items.Add("Berlin");

            string lastQuery = null;
            select.SearchTextChanged += delegate(object s, string text) { lastQuery = text; };

            var host = new Window
            {
                Width = 380, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = select
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(80);

            var search = select.Template.FindName("PART_SearchBox", select) as System.Windows.Controls.TextBox;
            if (search != null) search.Text = "pa";
            DoEvents();

            Check("remote search reports the query", lastQuery == "pa", "" + lastQuery);
            Check("remote search leaves filtering to the host",
                select.Items.Count == 2, select.Items.Count.ToString());

            var panel = select.Template.FindName("PART_ItemsView", select) as FrameworkElement;
            Check("select list is virtualised",
                panel != null && System.Windows.Controls.VirtualizingPanel.GetIsVirtualizing(panel),
                panel == null ? "no panel" : "panel ok");

            host.Close();
        }

        private static void CheckSelectRemoteHelpers()
        {
            var select = new Antd.Wpf.Controls.Select
            {
                Width = 240,
                Filterable = true,
                FilterLocally = true,
                SearchDelay = 200,
                ShowLoadMore = true
            };
            select.Items.Add("甲");
            select.Items.Add("乙");

            int loadMoreCalls = 0;
            select.LoadMoreRequested += delegate { loadMoreCalls++; };

            var host = new Window
            {
                Width = 640, Height = 460, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { select } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            // footer
            var host2 = select.Template.FindName("PART_LoadMoreHost", select) as FrameworkElement;
            var button = select.Template.FindName("PART_LoadMore", select) as Antd.Wpf.Controls.Button;
            Check("load more footer appears when enabled",
                host2 != null && host2.Visibility == Visibility.Visible,
                host2 == null ? "missing" : host2.Visibility.ToString());
            Check("load more button is present", button != null, button == null ? "missing" : "ok");

            if (button != null)
            {
                button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
                Pump(120);
            }

            Check("pressing the footer asks the host for more", loadMoreCalls == 1, loadMoreCalls.ToString());
            Check("footer shows a busy state", select.IsLoadingMore, select.IsLoadingMore.ToString());

            select.CompleteLoadMore();
            DoEvents();
            Check("host can release the busy state", !select.IsLoadingMore, select.IsLoadingMore.ToString());

            // search delay
            var box = select.Template.FindName("PART_SearchBox", select) as TextBox;
            Check("search box is available", box != null, box == null ? "missing" : "ok");

            if (box != null)
            {
                box.Text = "zzz";
                DoEvents();
                Check("delayed search does not filter on the keystroke", select.VisibleCount == 2,
                    select.Items.Count.ToString());

                Pump(400);
                Check("delayed search filters after the delay", select.VisibleCount == 0,
                    select.Items.Count.ToString());
            }

            host.Close();
        }

        private static void CheckDropdownOverlay()
        {
            var anchor = new Border { Width = 120, Height = 32, Background = System.Windows.Media.Brushes.Gray };
            var panel = new Border { Width = 160, Height = 300 };

            var host = new Window
            {
                Width = 420, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80, Top = 80,
                Content = new Canvas { Children = { anchor } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var popup = new System.Windows.Controls.Primitives.Popup { Child = panel, PlacementTarget = anchor };
            Antd.Wpf.Controls.DropdownOverlay.Attach(popup, 256);

            Check("attach makes the popup light-dismiss", !popup.StaysOpen, popup.StaysOpen.ToString());
            Check("attach clamps the panel height", Math.Abs(panel.MaxHeight - 256) < 0.1,
                panel.MaxHeight.ToString());

            var applied = Antd.Wpf.Controls.DropdownOverlay.SyncPlacement(
                popup, anchor, Antd.Wpf.Controls.AntdPlacement.Bottom, 300);
            Check("plenty of room below keeps the panel underneath",
                applied == Antd.Wpf.Controls.AntdPlacement.Bottom, applied.ToString());

            // Move the anchor to the bottom of the work area: the panel must flip up.
            host.Top = System.Windows.SystemParameters.WorkArea.Bottom - 200;
            DoEvents();
            Pump(120);

            var flipped = Antd.Wpf.Controls.DropdownOverlay.SyncPlacement(
                popup, anchor, Antd.Wpf.Controls.AntdPlacement.Bottom, 400);
            Check("no room below flips the panel above",
                flipped == Antd.Wpf.Controls.AntdPlacement.Top, flipped.ToString());

            popup.IsOpen = false;
            host.Close();
        }

        private static void CheckRemainingDropdownEdgePlacement()
        {
            var options = new List<string>();
            for (int i = 0; i < 20; i++) options.Add("option " + i);

            CheckDropdownFlipAtEdge("autocomplete",
                new AntdAutoComplete { Width = 220, ItemsSource = options.ToArray() }, false);

            var people = new List<string>();
            for (int i = 0; i < 20; i++) people.Add((i % 2 == 0 ? "Alice " : "Brian ") + i);
            CheckDropdownFlipAtEdge("mentions",
                new Mentions { Width = 220, ItemsSource = people.ToArray() }, true);

            var treeRoot = new TreeItem("Components");
            for (int i = 0; i < 16; i++) treeRoot.Children.Add(new TreeItem("Item " + i));
            CheckDropdownFlipAtEdge("treeselect",
                new TreeSelect { Width = 220, ItemsSource = new[] { treeRoot } }, false);

            var root = new CascaderNode("Zhejiang");
            for (int i = 0; i < 16; i++) root.Children.Add(new CascaderNode("City " + i));
            CheckDropdownFlipAtEdge("cascader",
                new Cascader { Width = 220, ItemsSource = new[] { root } }, false);
        }

        private static void CheckDropdownFlipAtEdge(string label, FrameworkElement field, bool viaEditor)
        {
            var host = new Window
            {
                Width = 460, Height = 205, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80,
                Top = System.Windows.SystemParameters.WorkArea.Bottom - 205,
                Content = new StackPanel
                {
                    Margin = new Thickness(40, 24, 0, 0),
                    Children = { field, new Border { Height = 110 } }
                }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var open = field.GetType().GetProperty("IsDropDownOpen");
            if (viaEditor)
            {
                var editor = ((Control)field).Template.FindName("PART_Editor", field) as TextBox;
                if (editor != null)
                {
                    editor.Focus();
                    DoEvents();
                    editor.Text = "hi @a";
                    editor.CaretIndex = editor.Text.Length;
                }
            }
            else
            {
                open.SetValue(field, true, null);
            }

            DoEvents();
            Pump(350);

            var popup = ((Control)field).Template.FindName("PART_Popup", field) as System.Windows.Controls.Primitives.Popup;

            Check(label + " popup flips above at the screen edge",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                popup == null ? "missing" : popup.Placement.ToString());

            if (popup != null && popup.Child != null)
            {
                var panel = popup.Child as FrameworkElement;
                Point fieldDip = ScreenMetrics.ToDipScreen(field, new Point(0, 0));
                Point panelDip = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));
                Rect work = ScreenMetrics.GetMonitorWorkAreaDip(field, field.PointToScreen(new Point(0, 0)));

                Check(label + " flipped panel ends above the field",
                    panelDip.Y + panel.ActualHeight <= fieldDip.Y + 1.0,
                    "panelBottom=" + (panelDip.Y + panel.ActualHeight).ToString("0.#") + " fieldTop=" + fieldDip.Y.ToString("0.#"));
                Check(label + " flipped panel stays inside the monitor",
                    panelDip.Y >= work.Top - 1.0,
                    "panelTop=" + panelDip.Y.ToString("0.#") + " workTop=" + work.Top.ToString("0.#"));
            }

            open.SetValue(field, false, null);
            DoEvents();
            Pump(120);
            host.Close();
        }
        // ---------------------------------------------------------------- remote search race guard

        private static void CheckRemoteSearchRace()
        {
            var select = new Select { Filterable = true, FilterLocally = false, Width = 240 };
            select.Items.Add("initial");

            var host = new Window
            {
                Width = 380, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = select
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(80);

            var search = ((Control)select).Template.FindName("PART_SearchBox", select) as TextBox;
            if (search == null)
            {
                host.Close();
                return;
            }

            int slowVersion = -1;
            int fastVersion = -1;
            int calls = 0;
            select.SearchTextChanged += delegate
            {
                calls++;
                if (calls == 1) slowVersion = select.SearchVersion;
                if (calls == 2) fastVersion = select.SearchVersion;
            };

            search.Text = "a";
            DoEvents();
            search.Text = "ab";
            DoEvents();

            Check("search version advances per query",
                slowVersion >= 0 && fastVersion > slowVersion, slowVersion + "/" + fastVersion);

            var fresh = new[] { "ab-1", "ab-2" };
            bool appliedFresh = select.TryApplyRemoteResults(fastVersion, fresh);

            var stale = new[] { "a-1" };
            bool appliedStale = select.TryApplyRemoteResults(slowVersion, stale);
            DoEvents();

            Check("latest remote response is applied",
                appliedFresh && ReferenceEquals(select.ItemsSource, fresh), appliedFresh.ToString());
            Check("late stale remote response is dropped",
                !appliedStale && ReferenceEquals(select.ItemsSource, fresh), appliedStale.ToString());

            search.Text = string.Empty;
            DoEvents();

            bool appliedAfterReset = select.TryApplyRemoteResults(fastVersion, stale);
            Check("response arriving after the query changed is dropped", !appliedAfterReset, appliedAfterReset.ToString());

            select.IsDropDownOpen = false;
            DoEvents();
            host.Close();
        }


    }
}