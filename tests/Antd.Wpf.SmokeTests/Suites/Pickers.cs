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
        private static void CheckDatePicker()
        {
            var picker = new AntdDatePicker { Format = "yyyy-MM-dd", SelectedDate = new DateTime(2026, 3, 14) };
            var host = new Window
            {
                Width = 420, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { picker } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("date picker formats the selected date", picker.DisplayText == "2026-03-14", picker.DisplayText);
            Check("date picker hides placeholder when set", !picker.ShowPlaceholder, picker.ShowPlaceholder.ToString());
            Check("date picker offers clear when set", picker.CanClear, picker.CanClear.ToString());

            var calendar = picker.Template.FindName("PART_Calendar", picker) as AntdCalendar;
            var popup = picker.Template.FindName("PART_Popup", picker) as System.Windows.Controls.Primitives.Popup;
            Check("date picker panel is the calendar control", calendar != null, calendar == null ? "missing" : "ok");
            Check("date picker forwards its value to the panel",
                calendar != null && calendar.SelectedDate == new DateTime(2026, 3, 14),
                calendar == null ? "no calendar" : calendar.SelectedDate.HasValue.ToString());

            picker.IsDropDownOpen = true;
            DoEvents();
            Check("date picker opens its popup", popup != null && popup.IsOpen, popup == null ? "missing" : popup.IsOpen.ToString());

            // Picking a day in the panel closes the popup and updates the field.
            if (calendar != null)
            {
                var grid = calendar.Template.FindName("PART_DayGrid", calendar) as System.Windows.Controls.ListBox;
                var day = grid == null ? null : grid.Items[10] as Antd.Wpf.Controls.CalendarDay;
                if (grid != null) grid.SelectedItem = day;
                DoEvents();
            }
            Check("picking a day closes the popup", !picker.IsDropDownOpen, picker.IsDropDownOpen.ToString());
            Check("picking a day updates the field",
                picker.SelectedDate.HasValue && picker.DisplayText == picker.SelectedDate.Value.ToString("yyyy-MM-dd"),
                picker.DisplayText);

            picker.SelectedDate = null;
            DoEvents();
            Check("clearing restores the placeholder",
                picker.ShowPlaceholder && picker.DisplayText.Length == 0 && !picker.CanClear,
                picker.DisplayText);

            picker.Format = "MMM d, yyyy";
            picker.SelectedDate = new DateTime(2026, 3, 14);
            DoEvents();
            Check("format applies to the field",
                picker.DisplayText == new DateTime(2026, 3, 14).ToString("MMM d, yyyy", System.Globalization.CultureInfo.CurrentCulture),
                picker.DisplayText);
            host.Close();
        }

        private static void CheckDateRange()
        {
            var picker = new Antd.Wpf.Controls.DatePicker { IsRange = true, AllowClear = true, Width = 260 };
            var host = new Window
            {
                Width = 720, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = picker
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var startCal = picker.Template.FindName("PART_Calendar", picker) as Antd.Wpf.Controls.Calendar;
            var endCal = picker.Template.FindName("PART_EndCalendar", picker) as Antd.Wpf.Controls.Calendar;
            Check("range mode shows a second calendar",
                endCal != null && endCal.Visibility == Visibility.Visible,
                endCal == null ? "missing" : endCal.Visibility.ToString());

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(120);

            if (startCal != null) startCal.SelectedDate = new DateTime(2026, 11, 10);
            DoEvents();
            Check("first pick sets the range start",
                picker.RangeStart.HasValue && picker.RangeStart.Value.Day == 10 && !picker.RangeEnd.HasValue,
                picker.RangeStart + "/" + picker.RangeEnd);

            if (endCal != null) endCal.SelectedDate = new DateTime(2026, 11, 18);
            DoEvents();
            Check("second pick closes the range",
                picker.RangeEnd.HasValue && picker.RangeEnd.Value.Day == 18,
                picker.RangeEnd.ToString());
            Check("range text reads start ~ end",
                picker.DisplayText == "2026-11-10 ~ 2026-11-18", picker.DisplayText);
            Check("range closes the dropdown once both ends are set",
                !picker.IsDropDownOpen, picker.IsDropDownOpen.ToString());

            picker.RangeStart = new DateTime(2026, 12, 1);
            DoEvents();
            Check("editing the start clears a stale end", !picker.RangeEnd.HasValue,
                picker.RangeEnd.ToString());

            picker.Clear();
            DoEvents();
            Check("clearing resets both ends",
                !picker.RangeStart.HasValue && !picker.RangeEnd.HasValue && picker.DisplayText == string.Empty,
                picker.DisplayText + "/" + picker.RangeStart + "/" + picker.RangeEnd);

            host.Close();
        }

        private static void CheckDisabledDates()
        {
            var picker = new Antd.Wpf.Controls.DatePicker
            {
                Width = 240,
                DisabledDate = delegate(DateTime d) { return d.DayOfWeek == DayOfWeek.Sunday; }
            };

            var host = new Window
            {
                Width = 720, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = picker
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(150);

            var calendar = picker.Template.FindName("PART_Calendar", picker) as Antd.Wpf.Controls.Calendar;
            Check("calendar receives the disabled rule",
                calendar != null && calendar.DisabledDate != null,
                calendar == null ? "missing" : "ok");

            CalendarDay sunday = null;
            CalendarDay weekday = null;
            if (calendar != null)
            {
                foreach (CalendarDay day in calendar.Days)
                {
                    if (day.IsOutsideMonth) continue;
                    if (day.Date.DayOfWeek == DayOfWeek.Sunday && sunday == null) sunday = day;
                    if (day.Date.DayOfWeek == DayOfWeek.Wednesday && weekday == null) weekday = day;
                }
            }

            Check("sunday cells are flagged disabled",
                sunday != null && sunday.IsDisabled, sunday == null ? "no sunday" : "flagged");
            Check("weekday cells stay enabled",
                weekday != null && !weekday.IsDisabled, weekday == null ? "no weekday" : "enabled");

            var grid = calendar == null ? null : calendar.Template.FindName("PART_DayGrid", calendar) as System.Windows.Controls.ListBox;
            if (grid != null && sunday != null)
            {
                grid.SelectedItem = sunday;
                DoEvents();
                Check("picking a disabled day is refused",
                    !calendar.SelectedDate.HasValue || calendar.SelectedDate.Value.DayOfWeek != DayOfWeek.Sunday,
                    calendar.SelectedDate.ToString());
            }

            if (grid != null && weekday != null)
            {
                grid.SelectedItem = weekday;
                DoEvents();
                Check("picking an enabled day still works",
                    calendar.SelectedDate.HasValue && calendar.SelectedDate.Value.Day == weekday.Date.Day,
                    calendar.SelectedDate.ToString());
            }

            host.Close();
        }

        private static void CheckDateWindow()
        {
            var picker = new Antd.Wpf.Controls.DatePicker { Width = 240 };

            var host = new Window
            {
                Width = 720, Height = 460, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = picker
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(200);

            var calendar = picker.Template.FindName("PART_Calendar", picker) as Antd.Wpf.Controls.Calendar;
            Check("date window reaches the calendar", calendar != null, calendar == null ? "missing" : "ok");
            if (calendar == null)
            {
                host.Close();
                return;
            }

            // Derive the window from what is actually on screen, so the test does not depend on today.
            var visible = new List<CalendarDay>();
            foreach (CalendarDay day in calendar.Days)
            {
                if (!day.IsOutsideMonth) visible.Add(day);
            }

            if (visible.Count < 10)
            {
                Check("calendar shows a full month", false, visible.Count.ToString());
                host.Close();
                return;
            }

            DateTime first = visible[0].Date.Date;
            DateTime last = visible[visible.Count - 1].Date.Date;

            picker.MinDate = first.AddDays(3);
            picker.MaxDate = last.AddDays(-3);
            DoEvents();
            Pump(250);

            CalendarDay beforeMin = null;
            CalendarDay inWindow = null;
            CalendarDay afterMax = null;

            foreach (CalendarDay day in calendar.Days)
            {
                if (day.IsOutsideMonth) continue;
                if (day.Date.Date == first) beforeMin = day;
                if (day.Date.Date == first.AddDays(5)) inWindow = day;
                if (day.Date.Date == last) afterMax = day;
            }

            Check("day before MinDate is disabled", beforeMin != null && beforeMin.IsDisabled,
                beforeMin == null ? "not in view" : beforeMin.IsDisabled.ToString());
            Check("day inside the window stays selectable", inWindow != null && !inWindow.IsDisabled,
                inWindow == null ? "not in view" : inWindow.IsDisabled.ToString());
            Check("day after MaxDate is disabled", afterMax != null && afterMax.IsDisabled,
                afterMax == null ? "not in view" : afterMax.IsDisabled.ToString());

            // A caller rule must still work together with the window.
            picker.DisabledDate = delegate(DateTime d) { return d.DayOfWeek == DayOfWeek.Wednesday; };
            DoEvents();
            Pump(250);

            CalendarDay wednesday = null;
            foreach (CalendarDay day in calendar.Days)
            {
                if (!day.IsOutsideMonth && day.Date.DayOfWeek == DayOfWeek.Wednesday
                    && day.Date.Date >= first.AddDays(3) && day.Date.Date <= last.AddDays(-3))
                {
                    wednesday = day;
                    break;
                }
            }

            Check("DisabledDate composes with the window", wednesday != null && wednesday.IsDisabled,
                wednesday == null ? "no wednesday in window" : wednesday.IsDisabled.ToString());

            host.Close();
        }

        private static void CheckDateShortcuts()
        {
            var picker = new Antd.Wpf.Controls.DatePicker { Width = 300, IsRange = true, ShowShortcuts = true };

            var host = new Window
            {
                Width = 900, Height = 620, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = picker
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var shortcuts = picker.Template.FindName("PART_Shortcuts", picker) as StackPanel;
            Check("shortcut column is present", shortcuts != null, shortcuts == null ? "missing" : "ok");
            Check("shortcut column is visible when enabled",
                shortcuts != null && shortcuts.Visibility == Visibility.Visible,
                shortcuts == null ? "missing" : shortcuts.Visibility.ToString());
            Check("range mode offers three presets", shortcuts != null && shortcuts.Children.Count == 3,
                shortcuts == null ? "missing" : shortcuts.Children.Count.ToString());

            if (shortcuts != null && shortcuts.Children.Count == 3)
            {
                var seven = shortcuts.Children[1] as System.Windows.Controls.Primitives.ButtonBase;
                if (seven != null)
                {
                    seven.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    DoEvents();
                    Pump(250);
                }

                Check("preset sets the range start",
                    picker.RangeStart.HasValue && picker.RangeStart.Value.Date == DateTime.Today.AddDays(-6),
                    picker.RangeStart.ToString());
                Check("preset sets the range end",
                    picker.RangeEnd.HasValue && picker.RangeEnd.Value.Date == DateTime.Today,
                    picker.RangeEnd.ToString());
                Check("picking a preset closes the dropdown", !picker.IsDropDownOpen,
                    picker.IsDropDownOpen.ToString());
            }

            host.Close();
        }

        private static void CheckTimePickerAndMentions()
        {
            var time = new TimePicker { SelectedTime = new TimeSpan(9, 5, 7) };
            var host = new Window
            {
                Width = 420, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { time } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("time picker formats the value", time.DisplayText == "09:05:07", time.DisplayText);

            time.ShowSeconds = false;
            DoEvents();
            Check("time picker hides seconds", time.DisplayText == "09:05", time.DisplayText);

            var hours = time.Template.FindName("PART_Hours", time) as System.Windows.Controls.ListBox;
            var minutes = time.Template.FindName("PART_Minutes", time) as System.Windows.Controls.ListBox;
            Check("time picker seeds the hour column",
                hours != null && hours.Items.Count == 24, hours == null ? "missing" : hours.Items.Count.ToString());

            time.ShowSeconds = true;
            DoEvents();
            if (hours != null) hours.SelectedIndex = 14;
            if (minutes != null) minutes.SelectedIndex = 45;
            DoEvents();
            Check("picking a column updates the value",
                time.SelectedTime.HasValue && time.SelectedTime.Value.Hours == 14 && time.SelectedTime.Value.Minutes == 45,
                time.SelectedTime.ToString());

            time.SelectedTime = null;
            DoEvents();
            Check("clearing a time restores the placeholder", time.ShowPlaceholder && !time.CanClear, time.DisplayText);
            host.Close();

            // A WPF Popup freezes at the screen position it opened at, so a dropdown inside a
            // scrolling page drifts away from its field. The panel has to follow it.
            var scrollPicker = new TimePicker { SelectedTime = new TimeSpan(9, 0, 0) };
            var scroller = new ScrollViewer
            {
                Height = 200,
                VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                Content = new StackPanel { Children = { scrollPicker, new Border { Height = 600 } } }
            };
            var scrollHost = new Window
            {
                Width = 400, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = scroller
            };
            scrollHost.Show();
            DoEvents();
            scrollHost.UpdateLayout();

            scrollPicker.IsDropDownOpen = true;
            DoEvents();
            DoEvents();

            var anchoredPopup = scrollPicker.Template.FindName("PART_Popup", scrollPicker)
                as System.Windows.Controls.Primitives.Popup;
            var panel = anchoredPopup == null ? null : anchoredPopup.Child as FrameworkElement;

            Check("time picker panel is anchored to the field",
                anchoredPopup != null && anchoredPopup.PlacementTarget == scrollPicker,
                anchoredPopup == null ? "no popup" : (anchoredPopup.PlacementTarget == null ? "null" : anchoredPopup.PlacementTarget.GetType().Name));

            if (panel != null)
            {
                Point fieldStart = ScreenMetrics.ToDipScreen(scrollPicker, new Point(0, 0));
                Point panelStart = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                scroller.ScrollToVerticalOffset(60);
                DoEvents();
                DoEvents();

                Point fieldScrolled = ScreenMetrics.ToDipScreen(scrollPicker, new Point(0, 0));
                Point panelScrolled = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

                double fieldDelta = fieldScrolled.Y - fieldStart.Y;
                double panelDelta = panelScrolled.Y - panelStart.Y;

                Check("time picker panel moves with the field",
                    Math.Abs(fieldDelta) > 1 && Math.Abs(panelDelta - fieldDelta) < 1.5,
                    "field " + fieldDelta.ToString("0.#") + " panel " + panelDelta.ToString("0.#"));
                Check("time picker panel keeps its gap",
                    Math.Abs((panelScrolled.Y - fieldScrolled.Y) - (panelStart.Y - fieldStart.Y)) < 1.5,
                    (panelScrolled.Y - fieldScrolled.Y).ToString("0.#"));
            }
            scrollHost.Close();

            var mentions = new Mentions
            {
                ItemsSource = new[] { "Alice Chen", "Bob Li", "Carol Wang" }
            };
            var mHost = new Window
            {
                Width = 420, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { mentions } }
            };
            mHost.Show();
            DoEvents();
            mHost.UpdateLayout();

            var editor = mentions.Template.FindName("PART_Editor", mentions) as System.Windows.Controls.TextBox;
            var list = mentions.Template.FindName("PART_Suggestions", mentions) as System.Windows.Controls.ListBox;
            Check("mentions has an editor", editor != null, editor == null ? "missing" : "ok");

            if (editor != null)
            {
                editor.Text = "hi @ali";
                editor.CaretIndex = editor.Text.Length;
                editor.Focus();
                DoEvents();
            }
            var items = list == null ? null : list.Items;
            Check("mentions filters after the trigger",
                items != null && items.Count == 1, items == null ? "no list" : items.Count.ToString());

            if (editor != null)
            {
                editor.Text = "hi alice";
                editor.CaretIndex = editor.Text.Length;
                DoEvents();
            }
            Check("no trigger means no suggestions",
                !mentions.IsDropDownOpen, mentions.IsDropDownOpen.ToString());
            mHost.Close();
        }

        private static void CheckColorPicker()
        {
            var picker = new ColorPicker();
            var host = new Window
            {
                Width = 360, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { picker } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("colour picker starts empty", picker.HexText.Length == 0 && !picker.CanClear, picker.HexText);

            picker.SelectedColor = Color.FromRgb(0xFF, 0x00, 0x00);
            DoEvents();
            Check("colour picker prints hex", picker.HexText == "#FF0000", picker.HexText);

            var swatch = picker.SwatchBrush as SolidColorBrush;
            Check("colour picker shows the swatch",
                swatch != null && swatch.Color.R == 0xFF && swatch.Color.G == 0, picker.SwatchBrush.ToString());
            Check("colour picker offers clear", picker.CanClear, picker.CanClear.ToString());

            var hueBrush = picker.HueBrush as SolidColorBrush;
            Check("hue brush follows the selection",
                hueBrush != null && hueBrush.Color.R > 200 && hueBrush.Color.G < 60,
                picker.HueBrush == null ? "null" : hueBrush.Color.ToString());

            var square = picker.Template.FindName("PART_Saturation", picker) as FrameworkElement;
            var popup = picker.Template.FindName("PART_Popup", picker) as System.Windows.Controls.Primitives.Popup;
            Check("colour picker exposes its square", square != null && popup != null,
                square == null ? "missing" : "ok");

            picker.IsDropDownOpen = true;
            DoEvents();
            Check("colour picker opens its panel", popup != null && popup.IsOpen,
                popup == null ? "missing" : popup.IsOpen.ToString());

            picker.SelectedColor = null;
            DoEvents();
            Check("clearing a colour empties the field", picker.HexText.Length == 0, picker.HexText);
            host.Close();
        }

        private static void CheckMonthPicker()
        {
            var picker = new Antd.Wpf.Controls.DatePicker
            {
                Width = 240,
                Mode = Antd.Wpf.Controls.DatePickerMode.Month
            };

            var host = new Window
            {
                Width = 640, Height = 480, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { picker } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            var monthHost = picker.Template.FindName("PART_MonthHost", picker) as FrameworkElement;
            var calendar = picker.Template.FindName("PART_Calendar", picker) as Antd.Wpf.Controls.Calendar;
            var grid = picker.Template.FindName("PART_MonthGrid", picker) as ListBox;

            Check("month mode shows the month grid", monthHost != null && monthHost.Visibility == Visibility.Visible,
                monthHost == null ? "missing" : monthHost.Visibility.ToString());
            Check("month mode hides the calendar", calendar != null && calendar.Visibility != Visibility.Visible,
                calendar == null ? "missing" : calendar.Visibility.ToString());
            Check("month grid offers twelve months", grid != null && grid.Items.Count == 12,
                grid == null ? "missing" : grid.Items.Count.ToString());

            if (grid != null && grid.Items.Count == 12)
            {
                grid.SelectedIndex = 4;
                DoEvents();
                Pump(200);

                DateTime? picked = picker.SelectedDate;
                Check("picking a month sets the first day of that month",
                    picked.HasValue && picked.Value.Month == 5 && picked.Value.Day == 1,
                    picked.HasValue ? picked.Value.ToString("yyyy-MM-dd") : "null");
                Check("picking a month closes the dropdown", !picker.IsDropDownOpen,
                    picker.IsDropDownOpen.ToString());
            }

            picker.Mode = Antd.Wpf.Controls.DatePickerMode.Day;
            DoEvents();
            Pump(150);
            Check("day mode restores the calendar",
                calendar != null && calendar.Visibility == Visibility.Visible,
                calendar == null ? "missing" : calendar.Visibility.ToString());

            host.Close();
        }

        private static void CheckPickerShadows()
        {
            CheckPickerPopup("datepicker", new Antd.Wpf.Controls.DatePicker { Width = 260 });
            CheckPickerPopup("timepicker", new Antd.Wpf.Controls.TimePicker { Width = 260 });
            CheckPickerPopup("cascader", new Antd.Wpf.Controls.Cascader { Width = 260 });
            CheckPickerPopup("mentions", new Antd.Wpf.Controls.Mentions { Width = 260 });
            CheckPickerPopup("treeselect", new Antd.Wpf.Controls.TreeSelect { Width = 260 });
        }

        private static void CheckPickerPopup(string label, FrameworkElement picker)
        {
            var stack = new StackPanel { Margin = new Thickness(40, 30, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            stack.Children.Add(picker);

            var host = new Window
            {
                Width = 760, Height = 620, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = stack
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            var openProperty = picker.GetType().GetProperty("IsDropDownOpen");
            if (openProperty != null) openProperty.SetValue(picker, true, null);
            DoEvents();
            Pump(350);

            var popupField = picker.GetType().GetField("_popup", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var popup = popupField == null ? null : popupField.GetValue(picker) as System.Windows.Controls.Primitives.Popup;
            var panel = popup == null ? null : popup.Child as FrameworkElement;

            Check(label + " popup opens", panel != null, panel == null ? "missing" : "ok");
            if (panel == null)
            {
                host.Close();
                return;
            }

            Check(label + " panel carries the shadow", panel.Effect != null,
                panel.Effect == null ? "no effect" : panel.Effect.GetType().Name);
            Check(label + " panel reserves the shadow gutter",
                Math.Abs(panel.Margin.Left - 16) < 0.5, panel.Margin.ToString());

            Point field = ScreenMetrics.ToDipScreen(picker, new Point(0, 0));
            Point origin = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));
            double dx = origin.X - field.X;
            double dy = origin.Y - (field.Y + picker.ActualHeight);

            Check(label + " panel aligns with the field", Math.Abs(dx) < 1.5, dx.ToString("0.#"));
            Check(label + " panel sits 4px under the field", Math.Abs(dy - 4) < 2.5, dy.ToString("0.#"));

            host.Close();
        }

        private static void CheckDatePickerEdgePlacement()
        {
            var picker = new Antd.Wpf.Controls.DatePicker { Width = 200 };

            var host = new Window
            {
                Width = 460, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80,
                Top = System.Windows.SystemParameters.WorkArea.Bottom - 220,
                Content = new StackPanel { Children = { picker, new Border { Height = 120 } } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            var popup = picker.Template.FindName("PART_Popup", picker) as System.Windows.Controls.Primitives.Popup;
            Check("calendar flips above when the screen ends",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                popup == null ? "missing" : popup.Placement.ToString());

            picker.IsDropDownOpen = false;
            DoEvents();
            Pump(120);

            host.Top = 80;
            DoEvents();
            Pump(150);

            picker.IsDropDownOpen = true;
            DoEvents();
            Pump(300);

            Check("calendar stays below when there is room",
                popup != null && popup.Placement == System.Windows.Controls.Primitives.PlacementMode.Bottom,
                popup == null ? "missing" : popup.Placement.ToString());

            picker.IsDropDownOpen = false;
            host.Close();
        }

        private static void CheckPickerEdgePlacement()
        {
            var time = new Antd.Wpf.Controls.TimePicker { Width = 180 };
            var color = new Antd.Wpf.Controls.ColorPicker { Width = 180 };

            var host = new Window
            {
                Width = 480, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Left = 80,
                Top = System.Windows.SystemParameters.WorkArea.Bottom - 240,
                Content = new StackPanel { Children = { time, color, new Border { Height = 120 } } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(150);

            time.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var timePopup = time.Template.FindName("PART_Popup", time) as System.Windows.Controls.Primitives.Popup;
            Check("time picker flips above at the screen edge",
                timePopup != null && timePopup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                timePopup == null ? "missing" : timePopup.Placement.ToString());

            time.IsDropDownOpen = false;
            DoEvents();
            Pump(120);

            color.IsDropDownOpen = true;
            DoEvents();
            Pump(250);

            var colorPopup = color.Template.FindName("PART_Popup", color) as System.Windows.Controls.Primitives.Popup;
            Check("color picker flips above at the screen edge",
                colorPopup != null && colorPopup.Placement == System.Windows.Controls.Primitives.PlacementMode.Top,
                colorPopup == null ? "missing" : colorPopup.Placement.ToString());

            color.IsDropDownOpen = false;
            DoEvents();
            Pump(100);

            host.Close();
        }

        private static void CheckAutoCompleteAndCalendar()
        {
            AliasToken t = ThemeManager.Current.Snapshot.Tokens;

            var complete = new AntdAutoComplete
            {
                ItemsSource = new[] { "WPF", "WinUI 3", "Avalonia", "MAUI" },
                Text = "w"
            };
            var host = new Window
            {
                Width = 400, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Border { Child = complete }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var list = complete.Template.FindName("PART_Suggestions", complete) as System.Windows.Controls.ListBox;
            Check("autocomplete filters on text",
                list != null && list.Items.Count == 2, list == null ? "no list" : list.Items.Count.ToString());
            var editor = complete.Template.FindName("PART_EditableTextBox", complete) as System.Windows.Controls.TextBox;
            if (editor != null) { editor.Focus(); DoEvents(); }
            Check("autocomplete opens on focus with matches",
                complete.IsDropDownOpen && complete.HasSuggestions, complete.IsDropDownOpen.ToString());

            complete.Text = "zzz";
            DoEvents();
            Check("autocomplete closes when nothing matches",
                !complete.IsDropDownOpen && !complete.HasSuggestions, complete.IsDropDownOpen.ToString());

            complete.Text = string.Empty;
            DoEvents();
            Check("empty text offers every option",
                list != null && list.Items.Count == 4, list == null ? "no list" : list.Items.Count.ToString());
            host.Close();

            // December 2026 starts on a Tuesday, so the grid leads with November days.
            var calendar = new AntdCalendar { DisplayDate = new DateTime(2026, 12, 15) };
            var calHost = new Window
            {
                Width = 400, Height = 400, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Border { Child = calendar }
            };
            calHost.Show();
            DoEvents();
            calHost.UpdateLayout();

            Check("calendar renders six weeks", calendar.Days.Count == 42, calendar.Days.Count.ToString());
            Check("calendar starts on the first week",
                calendar.Days[0].Date.DayOfWeek == DayOfWeek.Sunday,
                calendar.Days[0].Date.DayOfWeek.ToString());
            Check("calendar marks leading days as outside",
                calendar.Days[0].IsOutsideMonth, calendar.Days[0].Date.ToString("d"));

            calendar.SelectedDate = new DateTime(2026, 12, 15);
            DoEvents();
            var grid = calendar.Template.FindName("PART_DayGrid", calendar) as System.Windows.Controls.ListBox;
            var picked = grid == null ? null : grid.SelectedItem as CalendarDay;
            Check("calendar selects the requested day",
                picked != null && picked.Date == new DateTime(2026, 12, 15),
                picked == null ? "no selection" : picked.Key);

            calendar.DisplayDate = new DateTime(2027, 1, 1);
            DoEvents();
            Check("calendar rebuilds on month change",
                calendar.Days[15].IsOutsideMonth == false && calendar.Days[15].Date.Month == 1,
                calendar.Days[15].Date.ToString("d"));

            Check("calendar label localised",
                !string.IsNullOrEmpty(calendar.MonthLabel), calendar.MonthLabel);
            calHost.Close();
        }
    }
}