using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Antd.Wpf.Controls.Internal;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// antd DatePicker: a bordered field that shows the selected date and drops a month panel.
    /// The panel is the existing <see cref="Calendar"/> control, so date maths and styling live
    /// in one place and a future RangePicker can reuse the same building block.
    /// </summary>
    public class DatePicker : Control
    {
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new AntdContainerAutomationPeer(this, AutomationControlType.ComboBox, "DatePicker");
        }
        private Border _field;
        private Popup _popup;
        private Calendar _calendar;
        private Calendar _endCalendar;
        private Calendar _hookedStart;
        private Calendar _hookedEnd;
        private bool _syncingCalendar;

        private static readonly DependencyPropertyDescriptor CalendarDateDescriptor =
            DependencyPropertyDescriptor.FromProperty(Calendar.SelectedDateProperty, typeof(Calendar));
        private Button _clear;
        private Button _today;

        static DatePicker()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DatePicker), new FrameworkPropertyMetadata(typeof(DatePicker)));
        }

        public DatePicker()
        {
            ThemeLink.Attach(this, UpdateVisualState);
            UpdateVisualState();
        }

        public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
            "SelectedDate", typeof(DateTime?), typeof(DatePicker),
            new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedDateChanged));

        public DateTime? SelectedDate
        {
            get { return (DateTime?)GetValue(SelectedDateProperty); }
            set { SetValue(SelectedDateProperty, value); }
        }

        public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
            "Format", typeof(string), typeof(DatePicker),
            new FrameworkPropertyMetadata("yyyy-MM-dd", OnFormatChanged));

        /// <summary>.NET format string used to render the field text.</summary>
        public string Format
        {
            get { return (string)GetValue(FormatProperty); }
            set { SetValue(FormatProperty, value); }
        }

        public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
            "Placeholder", typeof(string), typeof(DatePicker),
            new FrameworkPropertyMetadata("Select date", OnAppearanceChanged));

        public string Placeholder
        {
            get { return (string)GetValue(PlaceholderProperty); }
            set { SetValue(PlaceholderProperty, value); }
        }

        public static readonly DependencyProperty AllowClearProperty = DependencyProperty.Register(
            "AllowClear", typeof(bool), typeof(DatePicker),
            new FrameworkPropertyMetadata(true, OnAppearanceChanged));

        public bool AllowClear
        {
            get { return (bool)GetValue(AllowClearProperty); }
            set { SetValue(AllowClearProperty, value); }
        }

        public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
            "IsDropDownOpen", typeof(bool), typeof(DatePicker),
            new FrameworkPropertyMetadata(false, OnDropDownChanged));

        public bool IsDropDownOpen
        {
            get { return (bool)GetValue(IsDropDownOpenProperty); }
            set { SetValue(IsDropDownOpenProperty, value); }
        }

        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius", typeof(CornerRadius), typeof(DatePicker),
            new FrameworkPropertyMetadata(new CornerRadius(6)));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        public static readonly DependencyProperty DisabledDateProperty = DependencyProperty.Register(
            "DisabledDate", typeof(Func<DateTime, bool>), typeof(DatePicker),
            new FrameworkPropertyMetadata(null, OnDisabledDateChanged));

        /// <summary>Returns true for dates that must not be selectable (weekends, past dates...).</summary>
        public Func<DateTime, bool> DisabledDate
        {
            get { return (Func<DateTime, bool>)GetValue(DisabledDateProperty); }
            set { SetValue(DisabledDateProperty, value); }
        }

        public static readonly DependencyProperty ShowShortcutsProperty = DependencyProperty.Register(
            "ShowShortcuts", typeof(bool), typeof(DatePicker),
            new FrameworkPropertyMetadata(false, OnShortcutsChanged));

        /// <summary>Shows the antd preset column (today / last 7 days / last 30 days) beside the calendar.</summary>
        public bool ShowShortcuts
        {
            get { return (bool)GetValue(ShowShortcutsProperty); }
            set { SetValue(ShowShortcutsProperty, value); }
        }

        private static void OnShortcutsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((DatePicker)d).BuildShortcuts();
        }

        // ---------------------------------------------------------------- month mode

        public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
            "Mode", typeof(DatePickerMode), typeof(DatePicker),
            new FrameworkPropertyMetadata(DatePickerMode.Day, OnModeChanged));

        /// <summary>Day (full calendar) or Month (12-cell grid, antd picker="month").</summary>
        public DatePickerMode Mode
        {
            get { return (DatePickerMode)GetValue(ModeProperty); }
            set { SetValue(ModeProperty, value); }
        }

        private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((DatePicker)d).ApplyMode();
        }

        private ListBox _monthGrid;
        private bool _monthGridHooked;

        private void ApplyMode()
        {
            var host = GetTemplateChild("PART_MonthHost") as FrameworkElement;
            var calendar = GetTemplateChild("PART_Calendar") as Calendar;
            var endCalendar = GetTemplateChild("PART_EndCalendar") as Calendar;
            _monthGrid = GetTemplateChild("PART_MonthGrid") as ListBox;

            bool month = Mode == DatePickerMode.Month;

            if (host != null) host.Visibility = month ? Visibility.Visible : Visibility.Collapsed;
            if (calendar != null) calendar.Visibility = month ? Visibility.Collapsed : Visibility.Visible;

            if (!month || _monthGrid == null) return;

            if (!_monthGridHooked)
            {
                _monthGrid.SelectionChanged += OnMonthPicked;
                _monthGridHooked = true;
            }

            FillMonths(calendar == null ? DateTime.Today.Year : calendar.DisplayDate.Year);
        }

        private void FillMonths(int year)
        {
            if (_monthGrid == null) return;

            _monthGrid.Items.Clear();
            for (int month = 1; month <= 12; month++)
            {
                _monthGrid.Items.Add(year.ToString() + "-" + month.ToString("00"));
            }

            var label = GetTemplateChild("PART_MonthYear") as TextBlock;
            if (label != null) label.Text = year.ToString();

            if (!SelectedDate.HasValue || SelectedDate.Value.Year != year) return;
            _monthGrid.SelectedIndex = SelectedDate.Value.Month - 1;
        }

        private void OnMonthPicked(object sender, SelectionChangedEventArgs e)
        {
            if (Mode != DatePickerMode.Month || _monthGrid == null || _monthGrid.SelectedIndex < 0) return;

            var calendar = GetTemplateChild("PART_Calendar") as Calendar;
            int year = calendar == null ? DateTime.Today.Year : calendar.DisplayDate.Year;
            int month = _monthGrid.SelectedIndex + 1;

            SetCurrentValue(SelectedDateProperty, new DateTime(year, month, 1));
            SetCurrentValue(IsDropDownOpenProperty, false);
        }

        private void BuildShortcuts()
        {
            var host = GetTemplateChild("PART_Shortcuts") as StackPanel;
            if (host == null) return;

            host.Children.Clear();
            host.Visibility = ShowShortcuts ? Visibility.Visible : Visibility.Collapsed;
            if (!ShowShortcuts) return;

            AddShortcut(host, AntdLocale.Current.Today, 0);
            if (IsRange)
            {
                AddShortcut(host, AntdLocale.Current.Last7Days, 6);
                AddShortcut(host, AntdLocale.Current.Last30Days, 29);
            }
        }

        private void AddShortcut(StackPanel host, string text, int daysBack)
        {
            var button = new Button
            {
                Content = text,
                Variant = ButtonVariant.Link,
                Size = AntdSize.Small,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 2)
            };

            button.Click += delegate
            {
                DateTime end = DateTime.Today;
                DateTime start = end.AddDays(-daysBack);

                if (IsRange)
                {
                    SetCurrentValue(RangeStartProperty, start);
                    SetCurrentValue(RangeEndProperty, end);
                }
                else
                {
                    SetCurrentValue(SelectedDateProperty, end);
                }

                SetCurrentValue(IsDropDownOpenProperty, false);
            };

            host.Children.Add(button);
        }
        public static readonly DependencyProperty MinDateProperty = DependencyProperty.Register(
            "MinDate", typeof(DateTime?), typeof(DatePicker),
            new FrameworkPropertyMetadata(null, OnDisabledDateChanged));

        /// <summary>Earliest selectable day; earlier cells render disabled.</summary>
        public DateTime? MinDate
        {
            get { return (DateTime?)GetValue(MinDateProperty); }
            set { SetValue(MinDateProperty, value); }
        }

        public static readonly DependencyProperty MaxDateProperty = DependencyProperty.Register(
            "MaxDate", typeof(DateTime?), typeof(DatePicker),
            new FrameworkPropertyMetadata(null, OnDisabledDateChanged));

        /// <summary>Latest selectable day; later cells render disabled.</summary>
        public DateTime? MaxDate
        {
            get { return (DateTime?)GetValue(MaxDateProperty); }
            set { SetValue(MaxDateProperty, value); }
        }

        /// <summary>DisabledDate combined with the min/max window, so both features compose.</summary>
        private bool IsBlocked(DateTime day)
        {
            if (MinDate.HasValue && day.Date < MinDate.Value.Date) return true;
            if (MaxDate.HasValue && day.Date > MaxDate.Value.Date) return true;

            Func<DateTime, bool> rule = DisabledDate;
            return rule != null && rule(day);
        }

        private void SyncDisabledRule()
        {
            var rule = new Func<DateTime, bool>(IsBlocked);
            if (_calendar != null) _calendar.DisabledDate = rule;
            if (_endCalendar != null) _endCalendar.DisabledDate = rule;
        }
        private static void OnDisabledDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var picker = (DatePicker)d;
            picker.SyncDisabledRule();
        }
        public static readonly DependencyProperty IsRangeProperty = DependencyProperty.Register(
            "IsRange", typeof(bool), typeof(DatePicker),
            new FrameworkPropertyMetadata(false, OnRangeModeChanged));

        /// <summary>Two-month range mode: pick a start and an end instead of one date.</summary>
        public bool IsRange
        {
            get { return (bool)GetValue(IsRangeProperty); }
            set { SetValue(IsRangeProperty, value); }
        }

        public static readonly DependencyProperty RangeStartProperty = DependencyProperty.Register(
            "RangeStart", typeof(DateTime?), typeof(DatePicker),
            new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnRangeValueChanged));

        public DateTime? RangeStart
        {
            get { return (DateTime?)GetValue(RangeStartProperty); }
            set { SetValue(RangeStartProperty, value); }
        }

        public static readonly DependencyProperty RangeEndProperty = DependencyProperty.Register(
            "RangeEnd", typeof(DateTime?), typeof(DatePicker),
            new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnRangeValueChanged));

        public DateTime? RangeEnd
        {
            get { return (DateTime?)GetValue(RangeEndProperty); }
            set { SetValue(RangeEndProperty, value); }
        }
        private static readonly DependencyPropertyKey DisplayTextKey = DependencyProperty.RegisterReadOnly(
            "DisplayText", typeof(string), typeof(DatePicker), new FrameworkPropertyMetadata(string.Empty));

        public static readonly DependencyProperty DisplayTextProperty = DisplayTextKey.DependencyProperty;

        /// <summary>Formatted date, empty when nothing is selected.</summary>
        public string DisplayText
        {
            get { return (string)GetValue(DisplayTextProperty); }
            private set { SetValue(DisplayTextKey, value); }
        }

        private static readonly DependencyPropertyKey ShowPlaceholderKey = DependencyProperty.RegisterReadOnly(
            "ShowPlaceholder", typeof(bool), typeof(DatePicker), new FrameworkPropertyMetadata(true));

        public static readonly DependencyProperty ShowPlaceholderProperty = ShowPlaceholderKey.DependencyProperty;

        public bool ShowPlaceholder
        {
            get { return (bool)GetValue(ShowPlaceholderProperty); }
            private set { SetValue(ShowPlaceholderKey, value); }
        }

        private static readonly DependencyPropertyKey CanClearKey = DependencyProperty.RegisterReadOnly(
            "CanClear", typeof(bool), typeof(DatePicker), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty CanClearProperty = CanClearKey.DependencyProperty;

        public bool CanClear
        {
            get { return (bool)GetValue(CanClearProperty); }
            private set { SetValue(CanClearKey, value); }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_field != null) _field.MouseLeftButtonUp -= OnFieldClick;
            if (_hookedStart != null) CalendarDateDescriptor.RemoveValueChanged(_hookedStart, OnStartCalendarDate);
            if (_hookedEnd != null) CalendarDateDescriptor.RemoveValueChanged(_hookedEnd, OnEndCalendarDate);

            _field = GetTemplateChild("PART_Field") as Border;
            _popup = AntdMotion.Configure(GetTemplateChild("PART_Popup") as Popup);
            Internal.PopupShadow.Apply(_popup, this);
            PopupAnchor.Attach(_popup, this);
            _calendar = GetTemplateChild("PART_Calendar") as Calendar;
            _endCalendar = GetTemplateChild("PART_EndCalendar") as Calendar;
            _clear = GetTemplateChild("PART_ClearButton") as Button;
            _today = GetTemplateChild("PART_Today") as Button;

            if (_today != null) _today.Content = AntdLocale.Current.Today;
            SyncDisabledRule();
            BuildShortcuts();
            ApplyMode();
            if (_endCalendar != null) _endCalendar.Visibility = IsRange ? Visibility.Visible : Visibility.Collapsed;
            if (_field != null) _field.MouseLeftButtonUp += OnFieldClick;
            if (_clear != null) _clear.Click += OnClearClick;
            if (_today != null) _today.Click += OnTodayClick;
            if (_popup != null) _popup.Closed += OnPopupClosed;

            // The calendars' SelectedDateChanged only fires for real user picks, so state changes are
            // observed on the property itself (same trick as Select's IsDropDownOpen).
            _hookedStart = _calendar;
            _hookedEnd = _endCalendar;
            if (_calendar != null) CalendarDateDescriptor.AddValueChanged(_calendar, OnStartCalendarDate);
            if (_endCalendar != null) CalendarDateDescriptor.AddValueChanged(_endCalendar, OnEndCalendarDate);

            SyncCalendars();
            SyncText();
        }

        /// <summary>Pushes the model values into the calendars without re-entering the pick handlers.</summary>
        private void SyncCalendars()
        {
            _syncingCalendar = true;
            try
            {
                if (_calendar != null) _calendar.SelectedDate = IsRange ? RangeStart : SelectedDate;
                if (_endCalendar != null) _endCalendar.SelectedDate = IsRange ? RangeEnd : null;
            }
            finally
            {
                _syncingCalendar = false;
            }
        }
        private void OnFieldClick(object sender, MouseButtonEventArgs e)
        {
            if (!IsEnabled) return;
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
        }

        /// <summary>Clears the selection (both ends in range mode).</summary>
        public void Clear()
        {
            SetCurrentValue(SelectedDateProperty, null);

            if (IsRange)
            {
                SetCurrentValue(RangeStartProperty, (DateTime?)null);
                SetCurrentValue(RangeEndProperty, (DateTime?)null);
            }
        }

        private void OnClearClick(object sender, RoutedEventArgs e)
        {
            Clear();
            SetCurrentValue(IsDropDownOpenProperty, false);
            e.Handled = true;
        }

        private void OnTodayClick(object sender, RoutedEventArgs e)
        {
            if (IsRange)
            {
                SetCurrentValue(RangeStartProperty, (DateTime?)DateTime.Today);
                SetCurrentValue(RangeEndProperty, (DateTime?)DateTime.Today);
            }
            else
            {
                SetCurrentValue(SelectedDateProperty, DateTime.Today);
            }

            SetCurrentValue(IsDropDownOpenProperty, false);
            e.Handled = true;
        }

        private static void OnRangeModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var picker = (DatePicker)d;
            if (picker._endCalendar != null)
            {
                picker._endCalendar.Visibility = picker.IsRange ? Visibility.Visible : Visibility.Collapsed;
                picker._endCalendar.SelectedDate = picker.RangeEnd;
            }

            picker.SyncText();
        }

        private static void OnRangeValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var picker = (DatePicker)d;

            // Setting a start beyond the current end drops the end; the pair stays ordered.
            if (picker.RangeStart.HasValue && picker.RangeEnd.HasValue && picker.RangeEnd.Value < picker.RangeStart.Value)
            {
                picker.SetCurrentValue(RangeEndProperty, (DateTime?)null);
            }

            picker.SyncCalendars();
            picker.SyncText();
        }

        private void OnStartCalendarDate(object sender, EventArgs e)
        {
            if (_syncingCalendar || _calendar == null) return;

            DateTime? picked = _calendar.SelectedDate;
            if (!picked.HasValue) return;

            DateTime value = picked.Value;

            if (!IsRange)
            {
                SetCurrentValue(SelectedDateProperty, (DateTime?)value);
                SetCurrentValue(IsDropDownOpenProperty, false);
                return;
            }

            // First click sets the start; a second, later click closes the range.
            if (RangeStart == null || RangeEnd != null || value < RangeStart.Value)
            {
                SetCurrentValue(RangeStartProperty, (DateTime?)value);
                SetCurrentValue(RangeEndProperty, (DateTime?)null);
            }
            else
            {
                SetCurrentValue(RangeEndProperty, (DateTime?)value);
                SetCurrentValue(IsDropDownOpenProperty, false);
            }

            SyncText();
        }

        private void OnEndCalendarDate(object sender, EventArgs e)
        {
            if (_syncingCalendar || _endCalendar == null) return;

            DateTime? picked = _endCalendar.SelectedDate;
            if (!picked.HasValue) return;

            DateTime value = picked.Value;

            if (RangeStart != null && value >= RangeStart.Value)
            {
                SetCurrentValue(RangeEndProperty, (DateTime?)value);
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
            else
            {
                SetCurrentValue(RangeStartProperty, (DateTime?)value);
                SetCurrentValue(RangeEndProperty, (DateTime?)null);
            }

            SyncText();
        }
        private void OnPopupClosed(object sender, EventArgs e)
        {
            if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false);
        }

        /// <summary>Flips the calendar above the field when the work area ends.</summary>
        private void ApplyEdgePlacement()
        {
            if (_popup == null) return;

            var panel = _popup.Child as FrameworkElement;
            double height = panel == null || panel.ActualHeight <= 0 ? 320 : panel.ActualHeight;

            DropdownOverlay.SyncPlacement(_popup, this, AntdPlacement.Bottom, height);
        }

        private static void OnDropDownChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var picker = (DatePicker)d;

            // Same edge flip as the dropdown family: without it the calendar runs off the screen.
            if (picker.IsDropDownOpen) picker.ApplyEdgePlacement();

            if (picker._popup != null) picker._popup.IsOpen = picker.IsDropDownOpen;
            picker.UpdateVisualState();
        }

        private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var picker = (DatePicker)d;
            picker.SyncCalendars();
            picker.SyncText();
        }

        private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((DatePicker)d).SyncText();
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var picker = (DatePicker)d;
            picker.SyncText();
            picker.UpdateVisualState();
        }

        private void SyncText()
        {
            string pattern = string.IsNullOrEmpty(Format) ? "yyyy-MM-dd" : Format;
            string text;
            bool hasValue;

            if (IsRange)
            {
                string start = RangeStart.HasValue ? RangeStart.Value.ToString(pattern, CultureInfo.CurrentCulture) : string.Empty;
                string end = RangeEnd.HasValue ? RangeEnd.Value.ToString(pattern, CultureInfo.CurrentCulture) : string.Empty;
                text = RangeStart.HasValue || RangeEnd.HasValue ? start + " ~ " + end : string.Empty;
                hasValue = RangeStart.HasValue || RangeEnd.HasValue;
            }
            else
            {
                DateTime? value = SelectedDate;
                text = value.HasValue ? value.Value.ToString(pattern, CultureInfo.CurrentCulture) : string.Empty;
                hasValue = value.HasValue;
            }

            SetValue(DisplayTextKey, text);
            SetValue(ShowPlaceholderKey, string.IsNullOrEmpty(text));
            SetValue(CanClearKey, AllowClear && hasValue && IsEnabled);
        }

        private void UpdateVisualState()
        {
            ThemeSnapshot snapshot = ThemeScope.ResolveSnapshot(this);
            AliasToken t = snapshot.Tokens;

            string borderKey = !IsEnabled ? "colorBorderDisabled"
                : (IsDropDownOpen ? "colorPrimary" : "colorBorder");

            SetCurrentValue(BackgroundProperty, snapshot.Brush(IsEnabled ? "colorBgContainer" : "colorBgContainerDisabled"));
            SetCurrentValue(ForegroundProperty, snapshot.Brush(IsEnabled ? "colorText" : "colorTextDisabled"));
            SetCurrentValue(BorderBrushProperty, snapshot.Brush(borderKey));
            SetCurrentValue(BorderThicknessProperty, new Thickness(t.LineWidth));
            SetCurrentValue(CornerRadiusProperty, new CornerRadius(t.BorderRadius));
            SetCurrentValue(FontSizeProperty, t.FontSize);
            SetCurrentValue(MinHeightProperty, t.ControlHeight);
            SetCurrentValue(PaddingProperty, new Thickness(Metrics.InputPaddingInline(AntdSize.Middle), 4,
                Metrics.InputPaddingInline(AntdSize.Middle), 4));
        }
    }
}
