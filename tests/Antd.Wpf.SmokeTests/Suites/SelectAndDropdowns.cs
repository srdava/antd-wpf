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
        private static void CheckSelectFiltering()
        {
            var select = new Select { Filterable = true, Width = 220 };
            select.Items.Add("Apple");
            select.Items.Add("Banana");
            select.Items.Add("Apricot");

            var host = new Window
            {
                Width = 360, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = select
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var search = select.Template.FindName("PART_SearchBox", select) as System.Windows.Controls.TextBox;
            Check("filterable select renders a search box", search != null,
                search == null ? "missing" : "ok");

            select.Focus();
            select.IsDropDownOpen = true;
            DoEvents();
            var probe = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            Check("filterable select opens its dropdown", probe != null && probe.IsOpen, probe == null ? "missing" : probe.IsOpen.ToString());

            if (search != null)
            {
                search.Text = "ap";
                DoEvents();
            }
            Check("typing filters the dropdown", select.VisibleCount == 2, select.VisibleCount.ToString());

            select.SelectedIndex = 0;
            Check("filtered item can be selected",
                (select.SelectedItem as string) == "Apple", "" + select.SelectedItem);

            select.IsDropDownOpen = false;
            DoEvents();
            Check("closing the dropdown clears the filter", select.Items.Count == 3,
                select.Items.Count + " filter=" + (select.Items.View.Filter != null));

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            Check("select panel has a shadow gutter",
                panel != null && Math.Abs(panel.Margin.Left - 16) < 0.01 && panel.Effect != null,
                panel == null ? "missing" : panel.Margin.Left + "/" + (panel.Effect == null ? "no effect" : "effect"));

            host.Close();
        }

        private static void CheckSelectMultiple()
        {
            var multi = new Select { IsMultiple = true, MaxTagCount = 2, Width = 280 };
            multi.Items.Add("Alpha");
            multi.Items.Add("Beta");
            multi.Items.Add("Gamma");

            var host = new Window
            {
                Width = 380, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = multi
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            multi.SelectedIndex = 0;
            DoEvents();
            Check("multiple select turns a pick into a tag",
                multi.SelectedItems.Count == 1 && (multi.SelectedItems[0] as string) == "Alpha",
                multi.SelectedItems.Count + "/" + multi.SelectedIndex);

            multi.SelectedIndex = 1;
            multi.SelectedIndex = 2;
            DoEvents();
            Check("multiple select accumulates tags", multi.SelectedItems.Count == 3,
                multi.SelectedItems.Count.ToString());

            var tagHost = multi.Template.FindName("PART_TagHost", multi) as System.Windows.Controls.Panel;
            Check("tags fold into a +N chip",
                tagHost != null && tagHost.Children.Count == 3,
                tagHost == null ? "missing" : tagHost.Children.Count.ToString());

            bool plusOne = false;
            if (tagHost != null && tagHost.Children.Count == 3)
            {
                var overflow = tagHost.Children[2] as System.Windows.Controls.Border;
                var text = overflow == null ? null : overflow.Child as System.Windows.Controls.TextBlock;
                plusOne = text != null && text.Text == "+1";
            }
            Check("overflow chip reads +1", plusOne, plusOne.ToString());

            var key = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(multi), 0, Key.Back)
            {
                RoutedEvent = UIElement.KeyDownEvent
            };
            multi.RaiseEvent(key);
            DoEvents();
            Check("backspace removes the last tag", multi.SelectedItems.Count == 2,
                multi.SelectedItems.Count.ToString());

            var clear = multi.Template.FindName("PART_ClearButton", multi) as System.Windows.Controls.Button;
            if (clear != null) clear.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("clearing empties every tag", multi.SelectedItems.Count == 0, multi.SelectedItems.Count.ToString());

            host.Close();
        }

        private static void CheckSelectClickPath()
        {
            var select = new Select { Width = 240, Placeholder = "请选择" };
            select.Items.Add("甲");
            select.Items.Add("乙");

            var stack = new StackPanel();
            stack.Children.Add(select);

            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = stack
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var toggle = select.Template.FindName("PART_Toggle", select) as System.Windows.Controls.Primitives.ToggleButton;
            Check("select exposes a toggle that opens the dropdown", toggle != null,
                toggle == null ? "missing PART_Toggle" : "ok");

            if (toggle != null)
            {
                toggle.IsChecked = true;
                DoEvents();
                Pump(150);
            }

            Check("toggling the field opens the dropdown", select.IsDropDownOpen, select.IsDropDownOpen.ToString());
            Check("open dropdown builds item containers", CountListItems(select) == 2, CountListItems(select).ToString());

            select.SelectedIndex = 1;
            DoEvents();
            Check("picking an item fills the field",
                select.DisplayItem != null && select.DisplayItem.ToString() == "乙",
                "" + select.DisplayItem);

            var clear = select.Template.FindName("PART_ClearButton", select) as System.Windows.Controls.Button;
            if (clear != null) clear.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("clear button still reaches the control", select.SelectedIndex == -1, select.SelectedIndex.ToString());

            host.Close();
        }

        private static void CheckSelectPopupGeometry()
        {
            var select = new Select { Width = 260, Placeholder = "请选择" };
            for (int i = 0; i < 20; i++) select.Items.Add("选项 " + i);

            var stack = new StackPanel { Margin = new Thickness(60, 40, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            stack.Children.Add(select);

            var host = new Window
            {
                Width = 700, Height = 560, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = stack
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var toggle = select.Template.FindName("PART_Toggle", select) as System.Windows.Controls.Primitives.ToggleButton;
            if (toggle != null) toggle.IsChecked = true;
            DoEvents();
            Pump(300);

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            Check("popup panel exists", panel != null, panel == null ? "missing" : "ok");
            if (panel == null)
            {
                host.Close();
                return;
            }

            Point field = ScreenMetrics.ToDipScreen(select, new Point(0, 0));
            Point origin = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

            Check("dropdown matches the field width",
                Math.Abs(panel.ActualWidth - select.ActualWidth) < 1.5,
                panel.ActualWidth + " vs " + select.ActualWidth);
            Check("dropdown left edge aligns with the field",
                Math.Abs(origin.X - field.X) < 1.5, (origin.X - field.X).ToString());
            Check("dropdown sits 4px under the field",
                Math.Abs((origin.Y - (field.Y + select.ActualHeight)) - 4) < 2.5,
                (origin.Y - (field.Y + select.ActualHeight)).ToString());

            var scroller = FindScrollViewer(panel);
            Check("long lists scroll instead of growing",
                scroller != null && scroller.ScrollableHeight > 0,
                scroller == null ? "no scroller" : scroller.ScrollableHeight.ToString());
            Check("panel height stays near MaxDropDownHeight",
                panel.ActualHeight <= select.MaxDropDownHeight + 40,
                panel.ActualHeight + " / " + select.MaxDropDownHeight);

            host.Close();
        }

        private static void DumpSelectPopup(string path)
        {
            var select = new Select { Width = 260, Placeholder = "请选择" };
            select.Items.Add("运行中");
            select.Items.Add("已停止");
            select.Items.Add("维护中");
            select.Items.Add("已下线");

            var stack = new StackPanel { Margin = new Thickness(20) };
            stack.Children.Add(select);

            var host = new Window
            {
                Width = 360, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = stack
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var toggle = select.Template.FindName("PART_Toggle", select) as System.Windows.Controls.Primitives.ToggleButton;
            if (toggle != null) toggle.IsChecked = true;
            DoEvents();
            Pump(300);

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            if (panel == null) { host.Close(); return; }

            const double pad = 28;
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(240, 242, 245)), null,
                    new Rect(0, 0, panel.ActualWidth + pad * 2, panel.ActualHeight + pad * 2));
                dc.DrawRectangle(new VisualBrush(panel) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top },
                    null, new Rect(pad, pad, panel.ActualWidth, panel.ActualHeight));
            }

            var bitmap = new RenderTargetBitmap(
                (int)((panel.ActualWidth + pad * 2) * 2), (int)((panel.ActualHeight + pad * 2) * 2), 192, 192, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (System.IO.FileStream stream = System.IO.File.Create(path)) encoder.Save(stream);

            Console.WriteLine("dumped " + path);
            host.Close();
        }

        private static void CheckSelectGrouping()
        {
            var options = new List<GroupedOption>
            {
                new GroupedOption { Kind = "计算", Name = "web-01" },
                new GroupedOption { Kind = "计算", Name = "web-02" },
                new GroupedOption { Kind = "存储", Name = "db-01" }
            };

            var select = new Select { Width = 240, GroupMemberPath = "Kind" };
            select.ItemsSource = options;

            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { select } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            // Containers generated before grouping was applied are plain items; reopen to rebuild.
            select.IsDropDownOpen = false;
            DoEvents();
            select.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(options);
            Check("grouping adds a description to the view",
                view != null && select.Items.View.GroupDescriptions.Count == 1,
                view == null ? "no view" : view.GroupDescriptions.Count.ToString());

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            var popupChild = popup == null ? null : popup.Child as DependencyObject;
            int groupItems = popupChild == null ? 0 : FindVisualChildren<GroupItem>(popupChild).Count;
            Check("dropdown renders group headers", groupItems == 2, groupItems.ToString());

            var groups = select.Items.View.Groups;
            Check("options split into two groups",
                groups != null && groups.Count == 2,
                groups == null ? "no groups" : groups.Count.ToString());

            Check("group style is applied", select.GroupStyle.Count == 1, select.GroupStyle.Count.ToString());

            // Selection must keep working with grouping on.
            select.SelectedIndex = 1;
            DoEvents();
            Check("selection still works when grouped",
                select.SelectedItem is GroupedOption && ((GroupedOption)select.SelectedItem).Name == "web-02",
                "" + select.SelectedItem);

            host.Close();
        }

        private static void CheckSelectSeam()
        {
            // The engine lives in SelectBase and Select only pins the style, so the ComboBox
            // dependency can be replaced in one file later. This guards the split from being undone.
            Check("select keeps a separate engine base",
                typeof(Antd.Wpf.Controls.Select).BaseType == typeof(Antd.Wpf.Controls.SelectBase),
                typeof(Antd.Wpf.Controls.Select).BaseType.Name);

            Check("select base still carries the antd engine",
                typeof(Antd.Wpf.Controls.SelectBase).GetProperty("SelectedItems") != null
                && typeof(Antd.Wpf.Controls.SelectBase).GetProperty("GroupMemberPath") != null,
                "missing engine properties");

            var select = new Antd.Wpf.Controls.Select();
            Check("thin select still resolves its template",
                select.Template == null || select.Template.VisualTree != null,
                "template pending");
        }


        private static void CheckSelectListTakeover()
        {
            var select = new Antd.Wpf.Controls.Select { Width = 240 };
            select.Items.Add("甲");
            select.Items.Add("乙");
            select.Items.Add("丙");

            var host = new Window
            {
                Width = 620, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { select } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var list = select.Template.FindName("PART_ItemsView", select) as ListBox;
            Check("dropdown items render through our list", list != null, list == null ? "missing" : "ok");
            if (list == null) { host.Close(); return; }

            Check("list is bound to the items view", list.Items.Count == 3, list.Items.Count.ToString());

            // Picking in the list must write back to the ComboBox selection.
            list.SelectedItem = "乙";
            DoEvents();
            Pump(120);

            Check("picking in the list selects in the control", Equals(select.SelectedItem, "乙"),
                "" + select.SelectedItem);
            Check("the list clears its own selection after use", list.SelectedItem == null,
                "" + list.SelectedItem);

            // Multi-select treats the list as a command surface. Clear first: switching to multi
            // seeds the tag collection with whatever was selected, which is intended behaviour.
            select.SelectedIndex = -1;
            DoEvents();
            select.IsMultiple = true;
            DoEvents();
            Pump(120);

            list.SelectedItem = "甲";
            DoEvents();
            list.SelectedItem = "丙";
            DoEvents();
            Pump(120);

            Check("multi-select collects picks into tags", select.SelectedItems.Count == 2,
                select.SelectedItems.Count.ToString());

            select.IsMultiple = false;
            DoEvents();
            host.Close();
        }

        private static void CheckSelectListKeyboard()
        {
            var select = new Antd.Wpf.Controls.Select { Width = 240 };
            select.Items.Add("甲");
            select.Items.Add("乙");
            select.Items.Add("丙");

            var host = new Window
            {
                Width = 620, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { select } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var list = select.Template.FindName("PART_ItemsView", select) as ListBox;
            if (list == null) { Check("keyboard list exists", false, "missing"); host.Close(); return; }

            PressKey(list, Key.Down);
            DoEvents();
            Check("down highlights the first row", list.SelectedIndex == 0, list.SelectedIndex.ToString());

            PressKey(list, Key.Down);
            DoEvents();
            Check("down moves the highlight", list.SelectedIndex == 1, list.SelectedIndex.ToString());

            PressKey(list, Key.Up);
            DoEvents();
            Check("up moves the highlight back", list.SelectedIndex == 0, list.SelectedIndex.ToString());

            PressKey(list, Key.Enter);
            DoEvents();
            Pump(150);
            Check("enter commits the highlighted row", Equals(select.SelectedItem, "甲"),
                "" + select.SelectedItem);
            Check("enter closes the dropdown", !select.IsDropDownOpen, select.IsDropDownOpen.ToString());

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(200);

            PressKey(list, Key.Escape);
            DoEvents();
            Check("escape closes the dropdown", !select.IsDropDownOpen, select.IsDropDownOpen.ToString());

            host.Close();
        }


        private static void CheckSelectEdgePlacement()
        {
            var select = new Antd.Wpf.Controls.Select { Width = 200 };
            select.Items.Add("a");
            select.Items.Add("b");

            var host = new Window
            {
                Width = 420, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80,
                Top = System.Windows.SystemParameters.WorkArea.Bottom - 220,
                Content = new StackPanel { Children = { select, new Border { Height = 120 } } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            var popup = select.Template.FindName("PART_Popup", select) as System.Windows.Controls.Primitives.Popup;
            Check("select popup flipped above when the screen ends",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                popup == null ? "missing" : popup.Placement.ToString());
            if (popup != null && popup.Child != null)
            {
                var flippedPanel = popup.Child as FrameworkElement;
                Point field = ScreenMetrics.ToDipScreen(select, new Point(0, 0));
                Point panelTop = ScreenMetrics.ToDipScreen(flippedPanel, new Point(0, 0));
                Rect work = ScreenMetrics.GetMonitorWorkAreaDip(select, select.PointToScreen(new Point(0, 0)));

                Check("flipped select panel ends above the field",
                    panelTop.Y + flippedPanel.ActualHeight <= field.Y + 1.0,
                    "panelBottom=" + (panelTop.Y + flippedPanel.ActualHeight).ToString("0.#") + " fieldTop=" + field.Y.ToString("0.#"));
                Check("flipped select panel stays inside the monitor",
                    panelTop.Y >= work.Top - 1.0,
                    "panelTop=" + panelTop.Y.ToString("0.#") + " workTop=" + work.Top.ToString("0.#"));
            }

            select.IsDropDownOpen = false;
            DoEvents();
            Pump(120);

            // A field with room below must stay underneath.
            host.Top = 80;
            DoEvents();
            Pump(150);

            select.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            Check("select keeps the panel below when there is room",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Bottom,
                popup == null ? "missing" : popup.Placement.ToString());
            if (popup != null && popup.Child != null)
            {
                var belowPanel = popup.Child as FrameworkElement;
                Point field = ScreenMetrics.ToDipScreen(select, new Point(0, 0));
                Point panelTop = ScreenMetrics.ToDipScreen(belowPanel, new Point(0, 0));
                Check("select panel starts below the field without overlap",
                    panelTop.Y >= field.Y + select.ActualHeight - 1.0,
                    "panelTop=" + panelTop.Y.ToString("0.#") + " fieldBottom=" + (field.Y + select.ActualHeight).ToString("0.#"));
            }

            select.IsDropDownOpen = false;
            host.Close();
        }




        private static int CountListItems(Antd.Wpf.Controls.Select select)
        {
            var list = select.Template.FindName("PART_ItemsView", select) as ListBox;
            if (list == null) return 0;

            return FindVisualChildren<ListBoxItem>(list).Count;
        }

        private static int CountContainers(ItemsControl control)
        {
            int count = 0;
            for (int i = 0; i < control.Items.Count; i++)
            {
                if (control.ItemContainerGenerator.ContainerFromIndex(i) != null) count++;
            }
            return count;
        }

        private static void CheckSelectItemsSourceLeak()
        {
            WeakReference weak = CreateClosedSelect();

            for (int pass = 0; pass < 4; pass++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                DoEvents();
            }

            Check("closed Select is collectable after ItemsSource was set", !weak.IsAlive,
                weak.IsAlive ? "still rooted" : "collected");
        }

        /// <summary>
        /// Built in its own frame so no local stays on the test stack, then closed and dropped:
        /// the old DependencyPropertyDescriptor subscription kept every templated Select alive.
        /// </summary>
        private static WeakReference CreateClosedSelect()
        {
            var select = new Select { Width = 200 };
            select.ItemsSource = new[] { "a", "b" };

            var host = new Window
            {
                Width = 260,
                Height = 140,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Content = select
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            host.Content = null;
            host.Close();
            DoEvents();

            return new WeakReference(select);
        }
        private sealed class GroupedOption
        {
            public string Kind { get; set; }
            public string Name { get; set; }
            public override string ToString() { return Name; }
        }

        private sealed class SelectModel
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Group { get; set; }
        }

        private static void CheckSelectMvvmContract()
        {
            // 1) Filtered pick of an item whose source index >= VisibleCount must stick and close
            var s = new Select { Width = 220, Filterable = true };
            s.Items.Add("apple");
            s.Items.Add("banana");
            s.Items.Add("cherry");
            var host = new Window
            {
                Width = 420, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { s } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            s.IsDropDownOpen = true;
            DoEvents();
            Pump(80);
            var list = s.Template.FindName("PART_ItemsView", s) as ListBox;
            var search = s.Template.FindName("PART_SearchBox", s) as TextBox;
            if (search != null) search.Text = "ch";
            DoEvents();
            if (list != null) list.SelectedItem = "cherry";
            DoEvents();
            Pump(80);

            Check("filtered pick of high-index item survives", Equals(s.SelectedItem, "cherry"), "" + s.SelectedItem);
            Check("filtered pick closes single-select dropdown", !s.IsDropDownOpen, s.IsDropDownOpen.ToString());
            Check("closing filter re-syncs SelectedIndex to full list", s.SelectedIndex == 2, s.SelectedIndex.ToString());

            // 2) External popup close syncs IsDropDownOpen back to false
            s.IsDropDownOpen = true;
            DoEvents();
            var popup = s.Template.FindName("PART_Popup", s) as System.Windows.Controls.Primitives.Popup;
            if (popup != null) popup.IsOpen = false;
            DoEvents();
            Check("external popup close syncs IsDropDownOpen", !s.IsDropDownOpen, s.IsDropDownOpen.ToString());
            host.Close();

            // 3) Model objects + DisplayMemberPath + SelectedValue/Path + ObservableCollection + TagStrip
            var p1 = new SelectModel { Id = 10, Name = "Alice", Group = "Eng" };
            var p2 = new SelectModel { Id = 20, Name = "Bob", Group = "Ops" };
            var obs = new System.Collections.ObjectModel.ObservableCollection<SelectModel> { p1, p2 };
            var ms = new Select
            {
                Width = 240,
                ItemsSource = obs,
                DisplayMemberPath = "Name",
                SelectedValuePath = "Id",
                Filterable = true
            };
            var host2 = new Window
            {
                Width = 420, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { ms } }
            };
            host2.Show();
            DoEvents();
            host2.UpdateLayout();

            ms.SelectedValue = 20;
            DoEvents();
            Check("SelectedValue selects matching model", ReferenceEquals(ms.SelectedItem, p2), "" + ms.SelectedItem);
            Check("DisplayMemberPath formats DisplayItem", Equals(ms.DisplayItem, "Bob"), "" + ms.DisplayItem);

            ms.IsDropDownOpen = true;
            DoEvents();
            var mSearch = ms.Template.FindName("PART_SearchBox", ms) as TextBox;
            if (mSearch != null) mSearch.Text = "Alice";
            DoEvents();
            Check("local filter matches DisplayMemberPath", ms.VisibleCount == 1, ms.VisibleCount.ToString());
            ms.IsDropDownOpen = false;
            DoEvents();

            obs.Add(new SelectModel { Id = 30, Name = "Carol", Group = "Eng" });
            DoEvents();
            Check("ObservableCollection.Add updates Select.Items", ms.Items.Count == 3, ms.Items.Count.ToString());

            ms.IsMultiple = true;
            DoEvents();
            ms.SelectedItems[0] = p1;
            DoEvents();
            var tagHost = ms.Template.FindName("PART_TagHost", ms) as Panel;
            string tagText = tagHost != null && tagHost.Children.Count > 0 ? ReadFirstText(tagHost.Children[0]) : "";
            Check("multi-select tag uses DisplayMemberPath and updates on replace", tagText == "Alice", tagText);
            host2.Close();

            // 4) Remote SearchDelay truly debounces SearchTextChanged
            var remote = new Select { Width = 220, Filterable = true, FilterLocally = false, SearchDelay = 200 };
            int remoteCalls = 0;
            string lastRemote = null;
            remote.SearchTextChanged += delegate(object sender, string q) { remoteCalls++; lastRemote = q; };
            var host3 = new Window
            {
                Width = 420, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { remote } }
            };
            host3.Show();
            DoEvents();
            remote.IsDropDownOpen = true;
            DoEvents();
            remoteCalls = 0;
            var rSearch = remote.Template.FindName("PART_SearchBox", remote) as TextBox;
            if (rSearch != null) { rSearch.Text = "a"; rSearch.Text = "ab"; rSearch.Text = "abc"; }
            DoEvents();
            Check("remote SearchDelay does not fire immediately", remoteCalls == 0, remoteCalls.ToString());
            Pump(320);
            Check("remote SearchDelay fires once with latest query", remoteCalls == 1 && lastRemote == "abc",
                remoteCalls + ":" + lastRemote);
            host3.Close();

            // 5) CompleteLoadMore re-enables footer button
            var paged = new Select { Width = 220, ShowLoadMore = true };
            paged.Items.Add("x");
            var host4 = new Window
            {
                Width = 420, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { paged } }
            };
            host4.Show();
            DoEvents();
            paged.IsDropDownOpen = true;
            DoEvents();
            var loadBtn = paged.Template.FindName("PART_LoadMore", paged) as Antd.Wpf.Controls.Button;
            if (loadBtn != null) loadBtn.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            paged.CompleteLoadMore();
            DoEvents();
            Check("CompleteLoadMore re-enables the LoadMore button", loadBtn != null && loadBtn.IsEnabled,
                loadBtn == null ? "missing" : loadBtn.IsEnabled.ToString());
            host4.Close();

            // 6) SelectionChanged never emits [null] ghost items
            var ev = new Select();
            ev.Items.Add("one");
            int firstRemoved = -1;
            int clearAdded = -1;
            int step = 0;
            ev.SelectionChanged += delegate(object sender, SelectionChangedEventArgs args)
            {
                step++;
                if (step == 1) firstRemoved = args.RemovedItems.Count;
                if (step == 2) clearAdded = args.AddedItems.Count;
            };
            ev.SelectedItem = "one";
            ev.SelectedItem = null;
            Check("SelectionChanged RemovedItems empty on first pick", firstRemoved == 0, firstRemoved.ToString());
            Check("SelectionChanged AddedItems empty on clear", clearAdded == 0, clearAdded.ToString());

            // 7) GroupMemberPath works with Items.Add (without ItemsSource)
            var grp = new Select { GroupMemberPath = "Group" };
            grp.Items.Add(p1);
            grp.Items.Add(p2);
            Check("GroupMemberPath groups Items.Add without ItemsSource",
                grp.ItemsView.GroupDescriptions.Count == 1, grp.ItemsView.GroupDescriptions.Count.ToString());

            // 8) Keyboard Enter/Space opens dropdown when closed
            var kb = new Select { Width = 220 };
            kb.Items.Add("alpha");
            var host5 = new Window
            {
                Width = 420, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { kb } }
            };
            host5.Show();
            DoEvents();
            PressKey(kb, Key.Down);
            DoEvents();
            Check("Down key opens closed Select dropdown", kb.IsDropDownOpen, kb.IsDropDownOpen.ToString());
            host5.Close();

            // 9) 2.0.1 #05: removing selected item from local source clears SelectedItem/SelectedValue and fails Required
            var localSource = new System.Collections.ObjectModel.ObservableCollection<string> { "alpha", "beta", "gamma" };
            var localSel = new Select { ItemsSource = localSource, SelectedItem = "beta" };
            var selFormItem = new FormItem { Label = "Pick", Required = true, Content = localSel };
            localSource.Remove("beta");
            Check("[2.0.1-#05] removing selected item clears SelectedItem, SelectedValue, and fails Required",
                localSel.SelectedIndex == -1 && localSel.SelectedItem == null && localSel.SelectedValue == null && !selFormItem.Validate(),
                localSel.SelectedIndex + "/" + localSel.SelectedItem + "/" + localSel.SelectedValue);

            // Same-key object replacement rebinds SelectedItem to the new instance
            var oldObj = new SelectModel { Id = 2, Name = "Bob", Group = "A" };
            var newObj = new SelectModel { Id = 2, Name = "Bob v2", Group = "A" };
            var objSrc = new System.Collections.ObjectModel.ObservableCollection<SelectModel>
            {
                new SelectModel { Id = 1, Name = "Alice", Group = "A" },
                oldObj
            };
            var keyedSel = new Select { ItemsSource = objSrc, SelectedValuePath = "Id", SelectedValue = 2 };
            objSrc[1] = newObj;
            Check("[2.0.1-#05] same-key object replacement rebinds SelectedItem to new instance",
                ReferenceEquals(keyedSel.SelectedItem, newObj) && Equals(keyedSel.SelectedValue, 2),
                keyedSel.SelectedItem == null ? "null" : ((SelectModel)keyedSel.SelectedItem).Name);

            // Multi-select removes deleted items and Clear empties selection
            var multiSrc = new System.Collections.ObjectModel.ObservableCollection<string> { "x", "y", "z" };
            var multiDelSel = new Select { IsMultiple = true, ItemsSource = multiSrc };
            multiDelSel.SelectedItems.Add("x");
            multiDelSel.SelectedItems.Add("y");
            multiSrc.Remove("y");
            bool afterOneDel = multiDelSel.SelectedItems.Count == 1 && Equals(multiDelSel.SelectedItems[0], "x");
            multiSrc.Clear();
            Check("[2.0.1-#05] multi-select drops removed items and clears on collection Clear",
                afterOneDel && multiDelSel.SelectedItems.Count == 0,
                afterOneDel + "/" + multiDelSel.SelectedItems.Count);

            // Remote paging (FilterLocally = false) preserves current selection when page swaps
            var remoteSel = new Select { FilterLocally = false, ItemsSource = new[] { "p1-a", "p1-b" }, SelectedItem = "p1-b" };
            remoteSel.ItemsSource = new[] { "p2-a", "p2-b" };
            Check("[2.0.1-#05] remote page swap preserves existing selection",
                Equals(remoteSel.SelectedItem, "p1-b"),
                "" + remoteSel.SelectedItem);
        }

        private static string ReadFirstText(DependencyObject root)
        {
            if (root == null) return string.Empty;
            var tb = root as TextBlock;
            if (tb != null) return tb.Text ?? string.Empty;
            int count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                string found = ReadFirstText(System.Windows.Media.VisualTreeHelper.GetChild(root, i));
                if (!string.IsNullOrEmpty(found)) return found;
            }
            return string.Empty;
        }

    }
}
