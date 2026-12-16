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
        private static void CheckOverlays()
        {
            var tooltip = new Tooltip { Text = "Copied" };
            tooltip.Content = new Antd.Wpf.Controls.Button { Content = "Copy" };
            var host = new Window
            {
                Width = 420, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { tooltip } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var tooltipPopup = tooltip.Template.FindName("PART_Popup", tooltip) as System.Windows.Controls.Primitives.Popup;
            Check("tooltip anchors to its trigger",
                tooltipPopup != null && tooltipPopup.PlacementTarget == tooltip,
                tooltipPopup == null ? "no popup" : "ok");
            Check("tooltip is closed until hovered", !tooltip.IsOpen, tooltip.IsOpen.ToString());

            tooltip.RaiseEvent(new System.Windows.Input.MouseEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, System.Environment.TickCount)
            { RoutedEvent = UIElement.MouseEnterEvent });
            DoEvents();
            Check("tooltip opens on hover", tooltip.IsOpen && tooltipPopup != null && tooltipPopup.IsOpen,
                tooltip.IsOpen.ToString());

            tooltip.RaiseEvent(new System.Windows.Input.MouseEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, System.Environment.TickCount)
            { RoutedEvent = UIElement.MouseLeaveEvent });
            DoEvents();
            Check("tooltip closes on leave", !tooltip.IsOpen, tooltip.IsOpen.ToString());

            Check("tooltip defaults to the top",
                tooltip.Placement == AntdPlacement.Top && tooltipPopup != null
                && tooltipPopup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                tooltip.Placement.ToString());
            host.Close();

            var popover = new Popover { Title = "Panel title", Body = "Body copy" };
            popover.Content = new Antd.Wpf.Controls.Button { Content = "Open" };
            var popoverHost = new Window
            {
                Width = 420, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { popover } }
            };
            popoverHost.Show();
            DoEvents();
            popoverHost.UpdateLayout();

            Check("popover shows a head only when titled", popover.HasTitle, popover.HasTitle.ToString());
            popover.Title = null;
            Check("popover drops the head without a title", !popover.HasTitle, popover.HasTitle.ToString());

            ((UIElement)popover.Content).RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, System.Environment.TickCount,
                System.Windows.Input.MouseButton.Left)
            { RoutedEvent = UIElement.PreviewMouseUpEvent });
            DoEvents();
            Check("popover opens on click", popover.IsOpen, popover.IsOpen.ToString());
            popoverHost.Close();

            var dropdown = new Dropdown { ItemsSource = new[] { "Duplicate", "Delete" } };
            dropdown.Content = new Antd.Wpf.Controls.Button { Content = "Actions" };
            var menuHost = new Window
            {
                Width = 420, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { dropdown } }
            };
            menuHost.Show();
            DoEvents();
            menuHost.UpdateLayout();

            Check("dropdown defaults to click and bottom",
                dropdown.Trigger == AntdTrigger.Click && dropdown.Placement == AntdPlacement.Bottom,
                dropdown.Trigger + "/" + dropdown.Placement);

            dropdown.IsOpen = true;
            DoEvents();
            var menu = dropdown.Template.FindName("PART_Menu", dropdown) as System.Windows.Controls.ListBox;
            Check("dropdown renders its items", menu != null && menu.Items.Count == 2,
                menu == null ? "missing" : menu.Items.Count.ToString());
            Check("dropdown menu is open", dropdown.IsOpen, dropdown.IsOpen.ToString());

            object invoked = null;
            dropdown.ItemInvoked += delegate(object sender, RoutedPropertyChangedEventArgs<object> e)
            {
                invoked = e.NewValue;
            };
            if (menu != null) menu.SelectedIndex = 1;
            DoEvents();
            Check("picking a menu row invokes the item and closes",
                invoked as string == "Delete" && !dropdown.IsOpen,
                (invoked == null ? "none" : invoked.ToString()) + "/" + dropdown.IsOpen);

            Check("menu rows do not stay selected",
                menu != null && menu.SelectedIndex < 0, menu == null ? "?" : menu.SelectedIndex.ToString());
            menuHost.Close();
        }

        private static void CheckModalAsyncConfirm()
        {
            var root = new Grid();
            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = root
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var gate = new TaskCompletionSource<bool>();
            var modal = Modal.ConfirmAsync("保存", "正在保存…", delegate { return gate.Task; }, null, host);
            DoEvents();
            Pump(200);

            Check("async confirm stays open before OK is pressed", modal != null && modal.IsOpen,
                modal == null ? "null" : modal.IsOpen.ToString());

            var ok = modal == null ? null : modal.Template.FindName("PART_Ok", modal) as Antd.Wpf.Controls.Button;
            if (ok != null) ok.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Pump(200);

            Check("async confirm shows a loading OK button", modal != null && modal.IsOkLoading,
                modal == null ? "null" : modal.IsOkLoading.ToString());
            Check("OK button reflects the loading state", ok != null && ok.Loading,
                ok == null ? "missing" : ok.Loading.ToString());

            gate.SetResult(true);
            DoEvents();
            Pump(500);

            Check("async confirm closes once the work finishes",
                modal != null && !modal.IsOpen && !root.Children.Contains(modal),
                modal == null ? "null" : modal.IsOpen.ToString());

            // A failing task must not close the dialog: the caller has to see the problem.
            var boom = new TaskCompletionSource<bool>();
            var failing = Modal.ConfirmAsync("保存", "会失败", delegate { return boom.Task; }, null, host);
            DoEvents();
            Pump(200);

            boom.SetException(new InvalidOperationException("nope"));
            DoEvents();
            Pump(500);

            Check("a failed async confirm stays open", failing != null && failing.IsOpen,
                failing == null ? "null" : failing.IsOpen.ToString());
            Check("a failed async confirm clears the loading state", failing != null && !failing.IsOkLoading,
                failing == null ? "null" : failing.IsOkLoading.ToString());

            if (failing != null) failing.Close();
            DoEvents();
            Pump(300);
            host.Close();
        }

        private static void CheckPopconfirmAsync()
        {
            var root = new Grid();
            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = root
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var gate = new TaskCompletionSource<bool>();
            int confirmed = 0;

            var pop = new Popconfirm { Title = "删除确认" };
            pop.ConfirmAction = delegate { return gate.Task; };
            pop.Confirmed += delegate { confirmed++; };
            root.Children.Add(pop);

            pop.IsOpen = true;
            DoEvents();
            Pump(200);

            var ok = pop.Template.FindName("PART_Ok", pop) as Antd.Wpf.Controls.Button;
            Check("popconfirm exposes its confirm button", ok != null, ok == null ? "missing" : "ok");
            if (ok == null)
            {
                host.Close();
                return;
            }

            ok.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Pump(250);

            Check("async popconfirm stays open while confirming", pop.IsOpen, pop.IsOpen.ToString());
            Check("async popconfirm shows a loading confirm button", pop.IsConfirming, pop.IsConfirming.ToString());
            Check("async popconfirm does not fire Confirmed early", confirmed == 0, confirmed.ToString());

            gate.SetResult(true);
            DoEvents();
            Pump(400);

            Check("async popconfirm closes after success", !pop.IsOpen, pop.IsOpen.ToString());
            Check("async popconfirm fires Confirmed once", confirmed == 1, confirmed.ToString());

            var boom = new TaskCompletionSource<bool>();
            var failing = new Popconfirm { Title = "会失败" };
            failing.ConfirmAction = delegate { return boom.Task; };
            root.Children.Add(failing);
            failing.IsOpen = true;
            DoEvents();
            Pump(200);

            var failOk = failing.Template.FindName("PART_Ok", failing) as Antd.Wpf.Controls.Button;
            if (failOk != null) failOk.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Pump(200);

            boom.SetException(new InvalidOperationException("nope"));
            DoEvents();
            Pump(400);

            Check("a failed async popconfirm stays open", failing.IsOpen, failing.IsOpen.ToString());
            Check("a failed async popconfirm clears loading", !failing.IsConfirming, failing.IsConfirming.ToString());

            host.Close();
        }

        private static void CheckImperativeModal()
        {
            var root = new Grid();
            var host = new Window
            {
                Width = 640, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = root
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            int oks = 0;
            int cancels = 0;
            var modal = Modal.Confirm(host, "删除确认", "确定要删除这条记录吗？",
                delegate { oks++; }, delegate { cancels++; });

            DoEvents();
            Pump(200);

            Check("confirm appends a modal to the owner window",
                modal != null && root.Children.Contains(modal),
                modal == null ? "null" : root.Children.Count.ToString());
            Check("confirm opens itself", modal != null && modal.IsOpen,
                modal == null ? "null" : modal.IsOpen.ToString());

            var okButton = modal == null ? null : modal.Template.FindName("PART_Ok", modal) as Antd.Wpf.Controls.Button;
            if (okButton != null)
            {
                okButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
                Pump(400);
            }

            Check("confirm runs the ok callback", oks == 1, oks.ToString());
            Check("confirm removes itself once closed",
                modal != null && !root.Children.Contains(modal),
                root.Children.Count.ToString());

            var info = Modal.Info("提示", "这是一条信息", host);
            DoEvents();
            Pump(200);

            var cancelButton = info == null ? null : info.Template.FindName("PART_Cancel", info) as Antd.Wpf.Controls.Button;
            Check("info hides the cancel button",
                cancelButton != null && cancelButton.Visibility == Visibility.Collapsed,
                cancelButton == null ? "missing" : cancelButton.Visibility.ToString());

            if (info != null) info.Close();
            DoEvents();
            Pump(400);
            Check("info leaves the window after closing",
                info != null && !root.Children.Contains(info),
                root.Children.Count.ToString());

            host.Close();
        }

        private static void CheckToastKeyAndHover()
        {
            var host = new Window
            {
                Width = 600, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid()
            };
            Message.Owner = host;
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Message.Show("upload", "上传中 0%", MessageType.Loading, 0);
            DoEvents();
            Pump(200);

            object toastHost = ToastHostFor(host);
            var entries = ToastEntries(toastHost);
            Check("keyed toast is added once", entries != null && entries.Count == 1,
                entries == null ? "no host" : entries.Count.ToString());

            Message.Show("upload", "上传中 60%", MessageType.Loading, 0);
            DoEvents();
            Pump(200);

            entries = ToastEntries(toastHost);
            Check("same key reuses the row", entries != null && entries.Count == 1,
                entries == null ? "no host" : entries.Count.ToString());

            string text = null;
            if (entries != null && entries.Count == 1)
            {
                object entry = entries[0];
                var block = entry.GetType().GetField("Text").GetValue(entry) as TextBlock;
                text = block == null ? null : block.Text;
            }
            Check("same key rewrites the copy", text == "上传中 60%", text ?? "null");

            Message.Show("other", "另一条", MessageType.Info, 0);
            DoEvents();
            Pump(200);
            entries = ToastEntries(toastHost);
            Check("a different key stacks", entries != null && entries.Count == 2,
                entries == null ? "no host" : entries.Count.ToString());

            // Hover must pause the countdown, otherwise long copy cannot be read.
            var timed = Message.Show("timed", "会停留", MessageType.Info, 0.5);
            DoEvents();
            Pump(150);

            entries = ToastEntries(toastHost);
            object timedEntry = null;
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    object candidate = entries[i];
                    string key = candidate.GetType().GetField("Key").GetValue(candidate) as string;
                    if (key == "timed") { timedEntry = candidate; break; }
                }
            }

            var element = timedEntry == null ? null
                : timedEntry.GetType().GetField("Element").GetValue(timedEntry) as FrameworkElement;

            if (element != null) element.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });
            Pump(900);
            Check("hover keeps the toast alive past its duration",
                ToastEntries(toastHost) != null && ToastEntries(toastHost).Count == entries.Count,
                ToastEntries(toastHost) == null ? "no host" : ToastEntries(toastHost).Count.ToString());

            if (element != null) element.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseLeaveEvent });
            Pump(900);
            Check("leaving restarts the countdown and the toast goes",
                ToastEntries(toastHost) != null && ToastEntries(toastHost).Count == 2,
                ToastEntries(toastHost) == null ? "no host" : ToastEntries(toastHost).Count.ToString());

            Message.DestroyAll();
            DoEvents();
            Pump(200);
            host.Close();
            Message.Owner = null;
        }

        private static void CheckTooltipDelayAndArrow()
        {
            var tip = new Antd.Wpf.Controls.Tooltip
            {
                Text = "提示",
                MouseEnterDelay = 200,
                MouseLeaveDelay = 200,
                Content = new Border { Width = 100, Height = 28, Background = System.Windows.Media.Brushes.Gainsboro }
            };

            var host = new Window
            {
                Width = 620, Height = 380, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { tip }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            tip.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0)
            {
                RoutedEvent = System.Windows.Input.Mouse.MouseEnterEvent
            });
            DoEvents();
            Check("enter delay keeps the tooltip closed at first", !tip.IsOpen, tip.IsOpen.ToString());

            Pump(350);
            Check("enter delay opens the tooltip afterwards", tip.IsOpen, tip.IsOpen.ToString());

            tip.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0)
            {
                RoutedEvent = System.Windows.Input.Mouse.MouseLeaveEvent
            });
            DoEvents();
            Check("leave delay keeps the tooltip open at first", tip.IsOpen, tip.IsOpen.ToString());

            Pump(350);
            Check("leave delay closes the tooltip afterwards", !tip.IsOpen, tip.IsOpen.ToString());

            var arrow = tip.Template.FindName("PART_Arrow", tip) as FrameworkElement;
            Check("tooltip draws an arrow", arrow != null, arrow == null ? "missing" : "ok");

            tip.Placement = Antd.Wpf.Controls.AntdPlacement.Top;
            DoEvents();
            Check("top placement puts the arrow on the bottom edge",
                arrow != null && arrow.VerticalAlignment == VerticalAlignment.Bottom,
                arrow == null ? "missing" : arrow.VerticalAlignment.ToString());

            tip.Placement = Antd.Wpf.Controls.AntdPlacement.Right;
            DoEvents();
            Check("right placement puts the arrow on the left edge",
                arrow != null && arrow.HorizontalAlignment == HorizontalAlignment.Left,
                arrow == null ? "missing" : arrow.HorizontalAlignment.ToString());

            host.Close();
        }

        private static void CheckCornerPlacements()
        {
            var anchor = new Border { Width = 120, Height = 32, Background = System.Windows.Media.Brushes.LightGray };
            var tip = new Antd.Wpf.Controls.Tooltip
            {
                Text = "右下角对齐",
                Placement = Antd.Wpf.Controls.AntdPlacement.BottomRight,
                Content = anchor
            };

            var host = new Window
            {
                Width = 720, Height = 460, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { tip }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            tip.IsOpen = true;
            DoEvents();
            Pump(300);

            var popup = tip.Template.FindName("PART_Popup", tip) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            Check("bottom-right tooltip opens", panel != null, panel == null ? "missing" : "ok");

            if (panel != null)
            {
                Point t = ScreenMetrics.ToDipScreen(anchor, new Point(0, 0));
                Point p = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                Check("bottom-right aligns to the trigger right edge",
                    Math.Abs((p.X + panel.ActualWidth) - (t.X + anchor.ActualWidth)) < 2.5,
                    (p.X + panel.ActualWidth - (t.X + anchor.ActualWidth)).ToString("0.#"));
                Check("bottom-right sits below the trigger",
                    Math.Abs(p.Y - (t.Y + anchor.ActualHeight)) < 10,
                    (p.Y - (t.Y + anchor.ActualHeight)).ToString("0.#"));
            }

            tip.Placement = Antd.Wpf.Controls.AntdPlacement.TopLeft;
            DoEvents();
            Pump(300);

            if (panel != null)
            {
                Point t = ScreenMetrics.ToDipScreen(anchor, new Point(0, 0));
                Point p = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                Check("top-left aligns to the trigger left edge", Math.Abs(p.X - t.X) < 2.5,
                    (p.X - t.X).ToString("0.#"));
                Check("top-left sits above the trigger",
                    p.Y + panel.ActualHeight <= t.Y + 2, (p.Y + panel.ActualHeight - t.Y).ToString("0.#"));
            }

            tip.IsOpen = false;
            DoEvents();
            host.Close();
        }

        private static void CheckSidePlacements()
        {
            var anchor = new Border { Width = 120, Height = 40, Background = System.Windows.Media.Brushes.LightGray };
            var tip = new Antd.Wpf.Controls.Tooltip
            {
                Text = "侧边对齐",
                Placement = Antd.Wpf.Controls.AntdPlacement.RightTop,
                Content = anchor
            };

            var host = new Window
            {
                Width = 720, Height = 460, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { tip }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            tip.IsOpen = true;
            DoEvents();
            Pump(300);

            var popup = tip.Template.FindName("PART_Popup", tip) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;
            Check("right-top tooltip opens", panel != null, panel == null ? "missing" : "ok");

            if (panel != null)
            {
                Point t = ScreenMetrics.ToDipScreen(anchor, new Point(0, 0));
                Point p = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                Check("right-top sits right of the trigger",
                    Math.Abs(p.X - (t.X + anchor.ActualWidth)) < 6,
                    (p.X - (t.X + anchor.ActualWidth)).ToString("0.#"));
                Check("right-top aligns to the trigger top", Math.Abs(p.Y - t.Y) < 2.5,
                    (p.Y - t.Y).ToString("0.#"));
            }

            tip.Placement = Antd.Wpf.Controls.AntdPlacement.LeftBottom;
            DoEvents();
            Pump(300);

            if (panel != null)
            {
                Point t = ScreenMetrics.ToDipScreen(anchor, new Point(0, 0));
                Point p = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                Check("left-bottom sits left of the trigger",
                    Math.Abs((p.X + panel.ActualWidth) - t.X) < 6,
                    (p.X + panel.ActualWidth - t.X).ToString("0.#"));
                Check("left-bottom aligns to the trigger bottom",
                    Math.Abs((p.Y + panel.ActualHeight) - (t.Y + anchor.ActualHeight)) < 2.5,
                    (p.Y + panel.ActualHeight - (t.Y + anchor.ActualHeight)).ToString("0.#"));
            }

            tip.IsOpen = false;
            DoEvents();
            host.Close();
        }

        private static void CheckClosableTabs()
        {
            var tabs = new Antd.Wpf.Controls.Tabs { Width = 420, Height = 200 };
            var first = new Antd.Wpf.Controls.TabsItem { Header = "一", Content = "one", Closable = true };
            var second = new Antd.Wpf.Controls.TabsItem { Header = "二", Content = "two", Closable = true };
            tabs.Items.Add(first);
            tabs.Items.Add(second);

            int closing = 0;
            int closed = 0;
            bool cancelNext = true;

            tabs.TabClosing += delegate(object s, Antd.Wpf.Controls.TabsItemClosingEventArgs e)
            {
                closing++;
                if (cancelNext) e.Cancel = true;
            };

            tabs.TabClosed += delegate { closed++; };

            var host = new Window
            {
                Width = 620, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { tabs } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            first.ApplyTemplate();
            var close = first.Template.FindName("PART_Close", first) as System.Windows.Controls.Button;
            Check("closable tab draws a close button", close != null, close == null ? "missing" : "ok");
            Check("close button is visible when closable",
                close != null && close.Visibility == Visibility.Visible,
                close == null ? "missing" : close.Visibility.ToString());

            if (close != null)
            {
                close.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
                Pump(100);

                Check("closing asks first", closing == 1, closing.ToString());
                Check("cancelled close keeps the tab", tabs.Items.Count == 2, tabs.Items.Count.ToString());
                Check("cancelled close reports nothing closed", closed == 0, closed.ToString());

                cancelNext = false;
                close.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                DoEvents();
                Pump(100);

                Check("confirmed close removes the tab", tabs.Items.Count == 1, tabs.Items.Count.ToString());
                Check("confirmed close reports the removal", closed == 1, closed.ToString());
            }

            host.Close();
        }

        private static void CheckMenuCollapse()
        {
            var menu = new Antd.Wpf.Controls.Menu { Width = 200 };
            var file = new Antd.Wpf.Controls.MenuNode { Header = "文件" };
            file.Icon = new TextBlock { Text = "*" };
            var edit = new Antd.Wpf.Controls.MenuNode { Header = "编辑" };
            edit.Icon = new TextBlock { Text = "+" };

            menu.Items.Add(file);
            menu.Items.Add(edit);

            var host = new Window
            {
                Width = 520, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Grid { Children = { menu } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            Check("menu node reports an icon", file.HasIcon, file.HasIcon.ToString());
            Check("menu starts expanded", !file.IsCollapsed, file.IsCollapsed.ToString());

            menu.Collapsed = true;
            DoEvents();
            Pump(200);

            Check("collapsing reaches every node", file.IsCollapsed && edit.IsCollapsed,
                file.IsCollapsed + "/" + edit.IsCollapsed);

            file.ApplyTemplate();
            var label = file.Template.FindName("PART_Label", file) as FrameworkElement;
            var icon = file.Template.FindName("PART_Icon", file) as FrameworkElement;

            Check("collapsed node hides the label",
                label != null && label.Visibility != Visibility.Visible,
                label == null ? "missing" : label.Visibility.ToString());
            Check("collapsed node still shows the icon",
                icon != null && icon.Visibility == Visibility.Visible,
                icon == null ? "missing" : icon.Visibility.ToString());

            menu.Collapsed = false;
            DoEvents();
            Pump(200);

            Check("expanding restores the label",
                label != null && label.Visibility == Visibility.Visible,
                label == null ? "missing" : label.Visibility.ToString());

            host.Close();
        }

        private static void CheckPaginationExtras()
        {
            var pager = new Antd.Wpf.Controls.Pagination
            {
                Total = 200,
                PageSize = 10,
                ShowSizeChanger = true,
                ShowQuickJumper = true
            };

            var host = new Window
            {
                Width = 760, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { pager }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            var sizeBox = FindByName<ComboBox>(pager, "PART_SizeChanger");
            var jumpBox = FindByName<TextBox>(pager, "PART_QuickJumper");

            Check("pager shows the size changer", sizeBox != null, sizeBox == null ? "missing" : "ok");
            Check("pager shows the quick jumper", jumpBox != null, jumpBox == null ? "missing" : "ok");

            if (sizeBox != null)
            {
                Check("size changer starts from the current page size", Equals(sizeBox.SelectedItem, 10),
                    "" + sizeBox.SelectedItem);

                sizeBox.SelectedItem = 50;
                DoEvents();
                Pump(150);

                Check("changing the size updates the control", pager.PageSize == 50, pager.PageSize.ToString());
                Check("changing the size goes back to page one", pager.Current == 1, pager.Current.ToString());
                Check("page count follows the new size", pager.PageCount == 4, pager.PageCount.ToString());
            }

            if (jumpBox != null)
            {
                jumpBox.Text = "3";
                Pump(50);
                jumpBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                DoEvents();
                Pump(150);

                Check("quick jump moves to the typed page", pager.Current == 3, pager.Current.ToString());
            }

            host.Close();
        }
    }
}