using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Antd.Wpf.Controls.Internal;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// antd InputNumber. Derives from TextBox so typing, selection and IME keep working; the
    /// template adds the stepper buttons on the right.
    /// </summary>
    public class InputNumber : TextBox
    {
        static InputNumber()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(InputNumber), new FrameworkPropertyMetadata(typeof(InputNumber)));
        }

        public InputNumber()
        {
            ThemeLink.Attach(this, UpdateVisualState);
            UpdateVisualState();
        }

        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double?), typeof(InputNumber),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, CoerceValueCallbackImpl));

        public double? Value
        {
            get { return (double?)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            "Minimum", typeof(double), typeof(InputNumber),
            new FrameworkPropertyMetadata(double.MinValue, OnValueChanged));

        public double Minimum
        {
            get { return (double)GetValue(MinimumProperty); }
            set { SetValue(MinimumProperty, value); }
        }

        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum", typeof(double), typeof(InputNumber),
            new FrameworkPropertyMetadata(double.MaxValue, OnValueChanged));

        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }

        public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
            "Step", typeof(double), typeof(InputNumber), new FrameworkPropertyMetadata(1.0));

        public double Step
        {
            get { return (double)GetValue(StepProperty); }
            set { SetValue(StepProperty, value); }
        }

        public static readonly DependencyProperty PrecisionProperty = DependencyProperty.Register(
            "Precision", typeof(int), typeof(InputNumber),
            new FrameworkPropertyMetadata(-1, OnValueChanged));

        /// <summary>Decimal places. -1 keeps the parsed representation.</summary>
        public int Precision
        {
            get { return (int)GetValue(PrecisionProperty); }
            set { SetValue(PrecisionProperty, value); }
        }

        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius", typeof(CornerRadius), typeof(InputNumber),
            new FrameworkPropertyMetadata(new CornerRadius(6)));

        /// <summary>
        /// Same radius the Input uses. Driving it from a DP (instead of a markup extension in
        /// the template) keeps every bordered field on one code path, so they cannot drift apart.
        /// </summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
            "Size", typeof(AntdSize), typeof(InputNumber),
            new FrameworkPropertyMetadata(AntdSize.Middle, OnAppearanceChanged));

        public AntdSize Size
        {
            get { return (AntdSize)GetValue(SizeProperty); }
            set { SetValue(SizeProperty, value); }
        }

        private static readonly DependencyPropertyKey StepUpEnabledKey = DependencyProperty.RegisterReadOnly(
            "StepUpEnabled", typeof(bool), typeof(InputNumber), new FrameworkPropertyMetadata(true));

        public static readonly DependencyProperty StepUpEnabledProperty = StepUpEnabledKey.DependencyProperty;

        public bool StepUpEnabled
        {
            get { return (bool)GetValue(StepUpEnabledProperty); }
            private set { SetValue(StepUpEnabledKey, value); }
        }

        private static readonly DependencyPropertyKey StepDownEnabledKey = DependencyProperty.RegisterReadOnly(
            "StepDownEnabled", typeof(bool), typeof(InputNumber), new FrameworkPropertyMetadata(true));

        public static readonly DependencyProperty StepDownEnabledProperty = StepDownEnabledKey.DependencyProperty;

        public bool StepDownEnabled
        {
            get { return (bool)GetValue(StepDownEnabledProperty); }
            private set { SetValue(StepDownEnabledKey, value); }
        }

        private FrameworkElement _spinner;

        private static readonly DependencyPropertyKey HostHeightKey = DependencyProperty.RegisterReadOnly(
            "HostHeight", typeof(double), typeof(InputNumber), new FrameworkPropertyMetadata(30.0));

        public static readonly DependencyProperty HostHeightProperty = HostHeightKey.DependencyProperty;

        /// <summary>
        /// Height of the text host. The TextBox pushes its Padding into this host, so it has to be
        /// the control height minus the border, not the 22px text area, or glyphs get clipped.
        /// </summary>
        public double HostHeight
        {
            get { return (double)GetValue(HostHeightProperty); }
            private set { SetValue(HostHeightKey, value); }
        }
        private bool _syncing;

        internal bool HasInvalidText { get; private set; }

        private static bool IsFiniteNumber(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static object CoerceValueCallbackImpl(DependencyObject d, object baseValue)
        {
            if (baseValue == null) return null;
            double v = (double)baseValue;
            if (!IsFiniteNumber(v)) return null;
            return ((InputNumber)d).Clamp(v);
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((InputNumber)d).UpdateVisualState();
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var input = (InputNumber)d;

            // Re-entrancy: coercing the value below fires this callback again. Sync once, then stop.
            if (input._syncing) return;

            input.HasInvalidText = false;
            input.CoerceToLimits();
            input.SyncTextFromValue();
            input.UpdateVisualState();
        }

        /// <summary>
        /// Pulls <see cref="Value"/> back inside [Minimum, Maximum] and drops non-finite numbers.
        /// </summary>
        private void CoerceToLimits()
        {
            double? current = Value;
            if (!current.HasValue) return;

            if (!IsFiniteNumber(current.Value))
            {
                _syncing = true;
                try { SetCurrentValue(ValueProperty, null); }
                finally { _syncing = false; }
                return;
            }

            double clamped = Clamp(current.Value);
            if (clamped == current.Value) return;

            _syncing = true;
            try
            {
                SetCurrentValue(ValueProperty, clamped);
            }
            finally
            {
                _syncing = false;
            }
        }

        protected override void OnTextChanged(TextChangedEventArgs e)
        {
            base.OnTextChanged(e);
            if (_syncing) return;

            double parsed;
            _syncing = true;
            try
            {
                if (string.IsNullOrWhiteSpace(Text))
                {
                    HasInvalidText = false;
                    SetCurrentValue(ValueProperty, null);
                }
                else if (double.TryParse(Text, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed)
                         && IsFiniteNumber(parsed))
                {
                    HasInvalidText = false;
                    SetCurrentValue(ValueProperty, Clamp(parsed));
                }
                else
                {
                    HasInvalidText = true;
                    SetCurrentValue(ValueProperty, null);
                }
            }
            finally
            {
                _syncing = false;
            }

            UpdateVisualState();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _spinner = GetTemplateChild("PART_Spinner") as FrameworkElement;

            Hook("PART_UpButton", delegate { StepBy(Step); });
            Hook("PART_DownButton", delegate { StepBy(-Step); });
        }

        private void Hook(string partName, RoutedEventHandler handler)
        {
            var button = GetTemplateChild(partName) as System.Windows.Controls.Primitives.ButtonBase;
            if (button == null) return;
            button.Click -= handler;
            button.Click += handler;
            button.Focusable = false;
        }

        private void StepBy(double delta)
        {
            if (!IsEnabled) return;
            HasInvalidText = false;
            double current = (Value.HasValue && IsFiniteNumber(Value.Value)) ? Value.Value : 0;
            SetCurrentValue(ValueProperty, Clamp(current + delta));
            SyncTextFromValue();
            CaretIndex = Text == null ? 0 : Text.Length;
        }

        private double Clamp(double value)
        {
            double min = Minimum;
            double max = Maximum;

            // Tolerate a swapped range instead of returning a value outside both bounds.
            if (max < min)
            {
                double swap = min;
                min = max;
                max = swap;
            }

            if (value < min) value = min;
            if (value > max) value = max;
            return value;
        }

        private void SyncTextFromValue()
        {
            double? value = Value;
            string text = value.HasValue
                ? (Precision >= 0
                    ? value.Value.ToString("F" + Precision.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture)
                    : value.Value.ToString(CultureInfo.CurrentCulture))
                : string.Empty;

            if (Text == text) return;

            _syncing = true;
            try
            {
                Text = text;
            }
            finally
            {
                _syncing = false;
            }
        }

        public void UpdateVisualState()
        {
            ThemeSnapshot snapshot = ThemeScope.ResolveSnapshot(this);
            AliasToken t = snapshot.Tokens;

            double height = Metrics.ControlHeight(t, Size);

            ThemeSetter.SetIfDefault(this, BackgroundProperty, snapshot.Brush(IsEnabled ? "colorBgContainer" : "colorBgContainerDisabled"));
            ThemeSetter.SetIfDefault(this, ForegroundProperty, snapshot.Brush(IsEnabled ? "colorText" : "colorTextDisabled"));
            ThemeSetter.SetIfDefault(this, BorderBrushProperty, snapshot.Brush(IsFocused ? "colorPrimary" : "colorBorder"));
            ThemeSetter.SetIfDefault(this, BorderThicknessProperty, new Thickness(t.LineWidth));
            ThemeSetter.SetIfDefault(this, FontSizeProperty, Metrics.FontSize(t, Size));
            ThemeSetter.SetIfDefault(this, MinHeightProperty, height);
            ThemeSetter.SetIfDefault(this, CornerRadiusProperty, new CornerRadius(Metrics.Radius(t, Size)));
            // The spinner lives in its own column, so padding only needs the inline component plus
        // antd's vertical 4px (0 for small, 6.5 for large).
        double block = Size == AntdSize.Large ? 6.5 : (Size == AntdSize.Small ? 0 : 4);
        ThemeSetter.SetIfDefault(this, PaddingProperty, new Thickness(Metrics.InputPaddingInline(Size), block, 0, block));
        SetValue(HostHeightKey, height - 2 * t.LineWidth);
        if (_spinner != null) _spinner.Margin = new Thickness(0, block + 1, 1, block + 1);
            ThemeSetter.SetIfDefault(this, CaretBrushProperty, snapshot.Brush("colorText"));

            double? value = Value;
            SetValue(StepUpEnabledKey, !value.HasValue || value.Value < Maximum);
            SetValue(StepDownEnabledKey, !value.HasValue || value.Value > Minimum);
        }

        protected override void OnGotKeyboardFocus(System.Windows.Input.KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            UpdateVisualState();
        }

        protected override void OnLostKeyboardFocus(System.Windows.Input.KeyboardFocusChangedEventArgs e)
        {
            base.OnLostKeyboardFocus(e);
            UpdateVisualState();
        }
    }
}
