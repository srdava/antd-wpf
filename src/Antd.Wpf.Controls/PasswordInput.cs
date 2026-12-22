using System;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Antd.Wpf.Controls.Internal;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// Ant Design Input.Password. Wraps a native <see cref="PasswordBox"/> (for masked entry) and a
    /// <see cref="TextBox"/> (when revealed) behind a standard two-way bindable <see cref="Password"/>
    /// dependency property with an eye visibility toggle and optional clear button.
    /// </summary>
    public class PasswordInput : Control
    {
        static PasswordInput()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(PasswordInput),
                new FrameworkPropertyMetadata(typeof(PasswordInput)));
        }

        private PasswordBox _passwordBox;
        private TextBox _textBox;
        private System.Windows.Controls.Button _revealButton;
        private System.Windows.Controls.Button _clearButton;
        private bool _syncing;

        public PasswordInput()
        {
            ThemeLink.Attach(this, UpdateVisualState);
            IsEnabledChanged += delegate { UpdateVisualState(); };
            UpdateVisualState();
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new AntdContainerAutomationPeer(this, AutomationControlType.Edit, "PasswordInput");
        }

        // ---------------------------------------------------------------- properties

        public static readonly DependencyProperty PasswordProperty = DependencyProperty.Register(
            "Password", typeof(string), typeof(PasswordInput),
            new FrameworkPropertyMetadata(string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPasswordPropertyChanged));

        /// <summary>Bindable password string, kept in sync across masked and revealed modes.</summary>
        public string Password
        {
            get { return (string)GetValue(PasswordProperty); }
            set { SetValue(PasswordProperty, value); }
        }

        public static readonly DependencyProperty PasswordCharProperty = DependencyProperty.Register(
            "PasswordChar", typeof(char), typeof(PasswordInput),
            new FrameworkPropertyMetadata('\u25CF', OnPasswordCharChanged));

        public char PasswordChar
        {
            get { return (char)GetValue(PasswordCharProperty); }
            set { SetValue(PasswordCharProperty, value); }
        }

        public static readonly DependencyProperty IsPasswordVisibleProperty = DependencyProperty.Register(
            "IsPasswordVisible", typeof(bool), typeof(PasswordInput),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnVisibilityModeChanged));

        /// <summary>When true, displays the plain text in place of password mask dots.</summary>
        public bool IsPasswordVisible
        {
            get { return (bool)GetValue(IsPasswordVisibleProperty); }
            set { SetValue(IsPasswordVisibleProperty, value); }
        }

        public static readonly DependencyProperty VisibilityToggleProperty = DependencyProperty.Register(
            "VisibilityToggle", typeof(bool), typeof(PasswordInput),
            new FrameworkPropertyMetadata(true));

        /// <summary>Shows or hides the eye toggle button (antd's visibilityToggle).</summary>
        public bool VisibilityToggle
        {
            get { return (bool)GetValue(VisibilityToggleProperty); }
            set { SetValue(VisibilityToggleProperty, value); }
        }

        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
            "Size", typeof(AntdSize), typeof(PasswordInput),
            new FrameworkPropertyMetadata(AntdSize.Middle, OnAppearanceChanged));

        public AntdSize Size
        {
            get { return (AntdSize)GetValue(SizeProperty); }
            set { SetValue(SizeProperty, value); }
        }

        public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
            "Status", typeof(AntdStatus), typeof(PasswordInput),
            new FrameworkPropertyMetadata(AntdStatus.None, OnAppearanceChanged));

        public AntdStatus Status
        {
            get { return (AntdStatus)GetValue(StatusProperty); }
            set { SetValue(StatusProperty, value); }
        }

        public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
            "Placeholder", typeof(string), typeof(PasswordInput),
            new FrameworkPropertyMetadata(null, OnAppearanceChanged));

        public string Placeholder
        {
            get { return (string)GetValue(PlaceholderProperty); }
            set { SetValue(PlaceholderProperty, value); }
        }

        public static readonly DependencyProperty AllowClearProperty = DependencyProperty.Register(
            "AllowClear", typeof(bool), typeof(PasswordInput),
            new FrameworkPropertyMetadata(false, OnAppearanceChanged));

        public bool AllowClear
        {
            get { return (bool)GetValue(AllowClearProperty); }
            set { SetValue(AllowClearProperty, value); }
        }

        public static readonly DependencyProperty PrefixProperty = DependencyProperty.Register(
            "Prefix", typeof(object), typeof(PasswordInput),
            new FrameworkPropertyMetadata(null, OnAppearanceChanged));

        public object Prefix
        {
            get { return GetValue(PrefixProperty); }
            set { SetValue(PrefixProperty, value); }
        }

        public static readonly DependencyProperty MaxLengthProperty = DependencyProperty.Register(
            "MaxLength", typeof(int), typeof(PasswordInput),
            new FrameworkPropertyMetadata(0, OnMaxLengthChanged));

        public int MaxLength
        {
            get { return (int)GetValue(MaxLengthProperty); }
            set { SetValue(MaxLengthProperty, value); }
        }

        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius", typeof(CornerRadius), typeof(PasswordInput),
            new FrameworkPropertyMetadata(new CornerRadius(6)));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        private static readonly DependencyPropertyKey PlaceholderBrushKey = DependencyProperty.RegisterReadOnly(
            "PlaceholderBrush", typeof(Brush), typeof(PasswordInput), new FrameworkPropertyMetadata(Brushes.Gray));

        public static readonly DependencyProperty PlaceholderBrushProperty = PlaceholderBrushKey.DependencyProperty;

        public Brush PlaceholderBrush
        {
            get { return (Brush)GetValue(PlaceholderBrushProperty); }
            private set { SetValue(PlaceholderBrushKey, value); }
        }

        private static readonly DependencyPropertyKey IconBrushKey = DependencyProperty.RegisterReadOnly(
            "IconBrush", typeof(Brush), typeof(PasswordInput), new FrameworkPropertyMetadata(Brushes.Gray));

        public static readonly DependencyProperty IconBrushProperty = IconBrushKey.DependencyProperty;

        public Brush IconBrush
        {
            get { return (Brush)GetValue(IconBrushProperty); }
            private set { SetValue(IconBrushKey, value); }
        }

        private static readonly DependencyPropertyKey CanClearKey = DependencyProperty.RegisterReadOnly(
            "CanClear", typeof(bool), typeof(PasswordInput), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty CanClearProperty = CanClearKey.DependencyProperty;

        public bool CanClear
        {
            get { return (bool)GetValue(CanClearProperty); }
            private set { SetValue(CanClearKey, value); }
        }

        private static readonly DependencyPropertyKey ShowPlaceholderKey = DependencyProperty.RegisterReadOnly(
            "ShowPlaceholder", typeof(bool), typeof(PasswordInput), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty ShowPlaceholderProperty = ShowPlaceholderKey.DependencyProperty;

        public bool ShowPlaceholder
        {
            get { return (bool)GetValue(ShowPlaceholderProperty); }
            private set { SetValue(ShowPlaceholderKey, value); }
        }

        private static readonly DependencyPropertyKey HasPrefixKey = DependencyProperty.RegisterReadOnly(
            "HasPrefix", typeof(bool), typeof(PasswordInput), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty HasPrefixProperty = HasPrefixKey.DependencyProperty;

        public bool HasPrefix
        {
            get { return (bool)GetValue(HasPrefixProperty); }
            private set { SetValue(HasPrefixKey, value); }
        }

        private static readonly DependencyPropertyKey IsFocusedStateKey = DependencyProperty.RegisterReadOnly(
            "IsFocusedState", typeof(bool), typeof(PasswordInput), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty IsFocusedStateProperty = IsFocusedStateKey.DependencyProperty;

        public bool IsFocusedState
        {
            get { return (bool)GetValue(IsFocusedStateProperty); }
            private set { SetValue(IsFocusedStateKey, value); }
        }

        private static readonly DependencyPropertyKey HostHeightKey = DependencyProperty.RegisterReadOnly(
            "HostHeight", typeof(double), typeof(PasswordInput), new FrameworkPropertyMetadata(30.0));

        public static readonly DependencyProperty HostHeightProperty = HostHeightKey.DependencyProperty;

        public double HostHeight
        {
            get { return (double)GetValue(HostHeightProperty); }
            private set { SetValue(HostHeightKey, value); }
        }

        /// <summary>Raised whenever <see cref="Password"/> changes.</summary>
        public event RoutedEventHandler PasswordChanged;

        // ---------------------------------------------------------------- template & sync

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_passwordBox != null) _passwordBox.PasswordChanged -= OnInnerPasswordChanged;
            if (_textBox != null) _textBox.TextChanged -= OnInnerTextChanged;
            if (_revealButton != null) _revealButton.Click -= OnRevealClick;
            if (_clearButton != null) _clearButton.Click -= OnClearClick;

            _passwordBox = GetTemplateChild("PART_PasswordBox") as PasswordBox;
            _textBox = GetTemplateChild("PART_TextBox") as TextBox;
            _revealButton = GetTemplateChild("PART_RevealButton") as System.Windows.Controls.Button;
            _clearButton = GetTemplateChild("PART_ClearButton") as System.Windows.Controls.Button;

            if (_passwordBox != null)
            {
                _passwordBox.PasswordChar = PasswordChar;
                _passwordBox.MaxLength = MaxLength;
                _passwordBox.PasswordChanged += OnInnerPasswordChanged;
            }
            if (_textBox != null)
            {
                _textBox.MaxLength = MaxLength;
                _textBox.TextChanged += OnInnerTextChanged;
            }
            if (_revealButton != null) _revealButton.Click += OnRevealClick;
            if (_clearButton != null) _clearButton.Click += OnClearClick;

            PushPasswordToEditors(Password ?? string.Empty);
            UpdateVisualState();
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((PasswordInput)d).UpdateVisualState();
        }

        private static void OnPasswordCharChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctrl = (PasswordInput)d;
            if (ctrl._passwordBox != null) ctrl._passwordBox.PasswordChar = (char)e.NewValue;
        }

        private static void OnMaxLengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctrl = (PasswordInput)d;
            int max = (int)e.NewValue;
            if (ctrl._passwordBox != null) ctrl._passwordBox.MaxLength = max;
            if (ctrl._textBox != null) ctrl._textBox.MaxLength = max;
        }

        private static void OnPasswordPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctrl = (PasswordInput)d;
            if (!ctrl._syncing)
            {
                ctrl.PushPasswordToEditors((e.NewValue as string) ?? string.Empty);
            }

            ctrl.UpdateVisualState();
            RoutedEventHandler handler = ctrl.PasswordChanged;
            if (handler != null) handler(ctrl, new RoutedEventArgs());
        }

        private static void OnVisibilityModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctrl = (PasswordInput)d;
            ctrl.PushPasswordToEditors(ctrl.Password ?? string.Empty);

            if (ctrl.IsKeyboardFocusWithin)
            {
                if ((bool)e.NewValue && ctrl._textBox != null)
                {
                    ctrl._textBox.Focus();
                    ctrl._textBox.CaretIndex = ctrl._textBox.Text.Length;
                }
                else if (!(bool)e.NewValue && ctrl._passwordBox != null)
                {
                    ctrl._passwordBox.Focus();
                }
            }
        }

        private void ScrubPlainTextBox()
        {
            if (_textBox == null) return;
            if (!string.IsNullOrEmpty(_textBox.Text)) _textBox.Text = string.Empty;
            bool wasUndo = _textBox.IsUndoEnabled;
            _textBox.IsUndoEnabled = false;
            _textBox.IsUndoEnabled = wasUndo;
        }

        private void PushPasswordToEditors(string value)
        {
            _syncing = true;
            try
            {
                if (_passwordBox != null && _passwordBox.Password != value) _passwordBox.Password = value;
                if (IsPasswordVisible)
                {
                    if (_textBox != null && _textBox.Text != value) _textBox.Text = value;
                }
                else
                {
                    ScrubPlainTextBox();
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnInnerPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_syncing || _passwordBox == null) return;
            _syncing = true;
            try
            {
                string pwd = _passwordBox.Password ?? string.Empty;
                if (IsPasswordVisible && _textBox != null && _textBox.Text != pwd) _textBox.Text = pwd;
                SetCurrentValue(PasswordProperty, pwd);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnInnerTextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing || _textBox == null || !IsPasswordVisible) return;
            _syncing = true;
            try
            {
                string pwd = _textBox.Text ?? string.Empty;
                if (_passwordBox != null && _passwordBox.Password != pwd) _passwordBox.Password = pwd;
                SetCurrentValue(PasswordProperty, pwd);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnRevealClick(object sender, RoutedEventArgs e)
        {
            SetCurrentValue(IsPasswordVisibleProperty, !IsPasswordVisible);
            e.Handled = true;
        }

        private void OnClearClick(object sender, RoutedEventArgs e)
        {
            SetCurrentValue(PasswordProperty, string.Empty);
            _syncing = true;
            try { ScrubPlainTextBox(); }
            finally { _syncing = false; }
            e.Handled = true;
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            UpdateVisualState();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            UpdateVisualState();
        }

        protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnIsKeyboardFocusWithinChanged(e);
            UpdateVisualState();
        }

        public void UpdateVisualState()
        {
            ThemeSnapshot snapshot = ThemeScope.ResolveSnapshot(this);
            AliasToken t = snapshot.Tokens;

            bool focused = IsKeyboardFocusWithin;
            bool hover = IsMouseOver && IsEnabled;

            string borderKey;
            if (!IsEnabled) borderKey = "colorBorderDisabled";
            else if (Status == AntdStatus.Error) borderKey = focused ? "colorError" : (hover ? "colorErrorHover" : "colorError");
            else if (Status == AntdStatus.Warning) borderKey = focused ? "colorWarning" : (hover ? "colorWarningHover" : "colorWarning");
            else if (focused) borderKey = "colorPrimary";
            else if (hover) borderKey = "colorPrimaryHover";
            else borderKey = "colorBorder";

            double height = Metrics.ControlHeight(t, Size);
            double inline = Metrics.InputPaddingInline(Size);
            double fontSize = Metrics.FontSize(t, Size);

            ThemeSetter.SetIfDefault(this, BackgroundProperty, snapshot.Brush(IsEnabled ? "colorBgContainer" : "colorBgContainerDisabled"));
            ThemeSetter.SetIfDefault(this, ForegroundProperty, snapshot.Brush(IsEnabled ? "colorText" : "colorTextDisabled"));
            ThemeSetter.SetIfDefault(this, BorderBrushProperty, snapshot.Brush(borderKey));
            ThemeSetter.SetIfDefault(this, BorderThicknessProperty, new Thickness(t.LineWidth));
            ThemeSetter.SetIfDefault(this, CornerRadiusProperty, new CornerRadius(Metrics.Radius(t, Size)));
            ThemeSetter.SetIfDefault(this, FontSizeProperty, fontSize);
            ThemeSetter.SetIfDefault(this, MinHeightProperty, height);

            double block = Size == AntdSize.Large ? 6.5 : (Size == AntdSize.Small ? 0 : 4);
            ThemeSetter.SetIfDefault(this, PaddingProperty, new Thickness(inline, block, inline, block));

            SetValue(HostHeightKey, height - 2 * t.LineWidth);
            SetValue(PlaceholderBrushKey, snapshot.Brush("colorTextPlaceholder"));
            SetValue(IconBrushKey, snapshot.Brush(IsEnabled ? "colorTextTertiary" : "colorTextDisabled"));
            SetValue(IsFocusedStateKey, focused && IsEnabled);

            bool empty = string.IsNullOrEmpty(Password);
            SetValue(CanClearKey, AllowClear && !empty && IsEnabled);
            SetValue(ShowPlaceholderKey, !string.IsNullOrEmpty(Placeholder) && empty);
            SetValue(HasPrefixKey, Prefix != null);
        }
    }
}
