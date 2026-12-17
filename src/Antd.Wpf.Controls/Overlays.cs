using System;
using System.Collections;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Antd.Wpf.Controls.Internal;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// Shared plumbing for the floating panels (Tooltip / Popover / Dropdown): where the panel
    /// sits, what opens it, and keeping it glued to the trigger while the page scrolls.
    /// </summary>
    public abstract class OverlayBase : ContentControl
    {
        private Popup _popup;

        protected OverlayBase()
        {
            ThemeLink.Attach(this, UpdateVisualState);
            UpdateVisualState();

            // PreviewMouseUp, not MouseLeftButtonUp: the latter is a Direct event in WPF and
            // never reaches an ancestor, so a click on the trigger would go unnoticed. The
            // preview up tunnels through this element on the way down.
            AddHandler(PreviewMouseUpEvent, new MouseButtonEventHandler(OnOverlayClick), true);
        }

        public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
            "Placement", typeof(AntdPlacement), typeof(OverlayBase),
            new FrameworkPropertyMetadata(AntdPlacement.Bottom, OnPlacementChanged));

        public AntdPlacement Placement
        {
            get { return (AntdPlacement)GetValue(PlacementProperty); }
            set { SetValue(PlacementProperty, value); }
        }

        public static readonly DependencyProperty TriggerProperty = DependencyProperty.Register(
            "Trigger", typeof(AntdTrigger), typeof(OverlayBase),
            new FrameworkPropertyMetadata(AntdTrigger.Hover));

        public AntdTrigger Trigger
        {
            get { return (AntdTrigger)GetValue(TriggerProperty); }
            set { SetValue(TriggerProperty, value); }
        }

        public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
            "IsOpen", typeof(bool), typeof(OverlayBase),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnOpenChanged));

        public bool IsOpen
        {
            get { return (bool)GetValue(IsOpenProperty); }
            set { SetValue(IsOpenProperty, value); }
        }

        /// <summary>Gap between the trigger and the panel, matching antd's 4px margin.</summary>
        protected const double Gap = 4;

        /// <summary>
        /// Shadow room around the panel. A Popup sizes itself to its child, so an effect drawn
        /// outside the child would be clipped; the panel is inset by this much and the placement
        /// offsets give the space back.
        /// </summary>
        protected virtual double ShadowGutter
        {
            get { return 16; }
        }

        private static readonly DropShadowEffect PopupShadow = CreatePopupShadow();

        private static DropShadowEffect CreatePopupShadow()
        {
            var effect = new DropShadowEffect
            {
                BlurRadius = 14,
                ShadowDepth = 3,
                Direction = 270,
                Opacity = 0.16,
                Color = Colors.Black,
                RenderingBias = RenderingBias.Quality
            };
            effect.Freeze();
            return effect;
        }

        /// <summary>Gives the panel a margin for its shadow and attaches the effect.</summary>
        private void ApplyShadowGutter()
        {
            if (_popup == null) return;

            var child = _popup.Child as FrameworkElement;
            if (child == null) return;

            double gutter = ShadowGutter;
            child.Margin = new Thickness(gutter);
            child.Effect = gutter > 0 ? PopupShadow : null;
        }
        /// <summary>UIA role of the bubble; Tooltip narrows it to ControlType.ToolTip.</summary>
        protected virtual AutomationControlType AutomationRole
        {
            get { return AutomationControlType.Pane; }
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new AntdContainerAutomationPeer(this, AutomationRole, GetType().Name);
        }
        protected Popup Popup
        {
            get { return _popup; }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_popup != null) _popup.Closed -= OnPopupClosed;
            _popup = AntdMotion.Configure(GetTemplateChild("PART_Popup") as Popup);
            if (_popup != null)
            {
                PopupAnchor.Attach(_popup, this);
                HookCornerAlign();
                _popup.Closed += OnPopupClosed;
                _popup.IsOpen = IsOpen;
            }

            ApplyShadowGutter();
            ApplyPlacement();
        }

        public static readonly DependencyProperty MouseEnterDelayProperty = DependencyProperty.Register(
            "MouseEnterDelay", typeof(int), typeof(OverlayBase), new FrameworkPropertyMetadata(0));

        /// <summary>Milliseconds before a hover overlay opens. Zero opens immediately.</summary>
        public int MouseEnterDelay
        {
            get { return (int)GetValue(MouseEnterDelayProperty); }
            set { SetValue(MouseEnterDelayProperty, value); }
        }

        public static readonly DependencyProperty MouseLeaveDelayProperty = DependencyProperty.Register(
            "MouseLeaveDelay", typeof(int), typeof(OverlayBase), new FrameworkPropertyMetadata(0));

        /// <summary>Milliseconds before a hover overlay closes; lets the pointer travel to the bubble.</summary>
        public int MouseLeaveDelay
        {
            get { return (int)GetValue(MouseLeaveDelayProperty); }
            set { SetValue(MouseLeaveDelayProperty, value); }
        }

        private System.Windows.Threading.DispatcherTimer _hoverTimer;

        private void ScheduleHover(bool open, int delay)
        {
            if (_hoverTimer == null)
            {
                _hoverTimer = new System.Windows.Threading.DispatcherTimer();
                _hoverTimer.Tick += delegate
                {
                    _hoverTimer.Stop();
                    if (_hoverTargetOpen) SetCurrentValue(IsOpenProperty, true);
                    else if (!IsMouseOver) SetCurrentValue(IsOpenProperty, false);
                };
            }

            _hoverTargetOpen = open;

            if (delay <= 0)
            {
                _hoverTimer.Stop();
                if (open) SetCurrentValue(IsOpenProperty, true);
                else if (!IsMouseOver) SetCurrentValue(IsOpenProperty, false);
                return;
            }

            _hoverTimer.Stop();
            _hoverTimer.Interval = TimeSpan.FromMilliseconds(delay);
            _hoverTimer.Start();
        }

        private bool _hoverTargetOpen;
        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            if (Trigger == AntdTrigger.Hover) ScheduleHover(true, MouseEnterDelay);
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (Trigger == AntdTrigger.Hover && !IsMouseOver) ScheduleHover(false, MouseLeaveDelay);
        }

        /// <summary>
        /// Keyboard control for click-triggered overlays: Enter/Space toggles (Down opens when
        /// closed), Escape closes. Hover overlays are left to the pointer: a user tabbing past
        /// one did not ask for its bubble.
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled) return;

            if (IsOpen && e.Key == Key.Escape)
            {
                SetCurrentValue(IsOpenProperty, false);
                e.Handled = true;
                return;
            }

            if (Trigger != AntdTrigger.Click) return;

            if (e.Key == Key.Enter || e.Key == Key.Space || (e.Key == Key.Down && !IsOpen))
            {
                SetCurrentValue(IsOpenProperty, !IsOpen);
                e.Handled = true;
            }
        }

        private void OnOverlayClick(object sender, MouseButtonEventArgs e)
        {
            if (Trigger != AntdTrigger.Click) return;
            if (e.ChangedButton != MouseButton.Left) return;

            // Open after the click finishes: a StaysOpen=false popup takes capture the moment it
            // opens, and the still-running mouse up would immediately count as an outside click
            // and close it again.
            Dispatcher.BeginInvoke(new System.Action(() => SetCurrentValue(IsOpenProperty, !IsOpen)));
        }

        private void OnPopupClosed(object sender, System.EventArgs e)
        {
            if (IsOpen) SetCurrentValue(IsOpenProperty, false);
        }

        private static void OnOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var overlay = (OverlayBase)d;
            if (overlay._popup != null) overlay._popup.IsOpen = (bool)e.NewValue;
        }

        private static void OnPlacementChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((OverlayBase)d).ApplyPlacement();
        }

        private void ApplyPlacement()
        {
            if (_popup == null) return;

            switch (Placement)
            {
                case AntdPlacement.Top:
                    _popup.CustomPopupPlacementCallback = null;
                    _popup.Placement = PlacementMode.Top;
                    _popup.HorizontalOffset = 0;
                    _popup.VerticalOffset = ShadowGutter - Gap;
                    break;
                case AntdPlacement.Left:
                    _popup.CustomPopupPlacementCallback = null;
                    _popup.Placement = PlacementMode.Left;
                    _popup.HorizontalOffset = ShadowGutter - Gap;
                    _popup.VerticalOffset = 0;
                    break;
                case AntdPlacement.Right:
                    _popup.CustomPopupPlacementCallback = null;
                    _popup.Placement = PlacementMode.Right;
                    _popup.HorizontalOffset = Gap - ShadowGutter;
                    _popup.VerticalOffset = 0;
                    break;
                case AntdPlacement.TopLeft:
                case AntdPlacement.TopRight:
                case AntdPlacement.BottomLeft:
                case AntdPlacement.BottomRight:
                case AntdPlacement.LeftTop:
                case AntdPlacement.LeftBottom:
                case AntdPlacement.RightTop:
                case AntdPlacement.RightBottom:
                    _popup.Placement = PlacementMode.Custom;
                    _popup.CustomPopupPlacementCallback = PlaceAtCorner;
                    _popup.HorizontalOffset = 0;
                    _popup.VerticalOffset = 0;

                    // Switching placement while open has to re-measure, the popup will not re-place itself.
                    if (_popup.IsOpen)
                    {
                        _cornerPass = 0;
                        Dispatcher.BeginInvoke(new Action(delegate { AlignCorner(); }), System.Windows.Threading.DispatcherPriority.Loaded);
                    }
                    return;
                default:
                    _popup.CustomPopupPlacementCallback = null;
                    _popup.Placement = PlacementMode.Bottom;
                    _popup.HorizontalOffset = 0;
                    _popup.VerticalOffset = Gap - ShadowGutter;
                    break;
            }
        }

        /// <summary>
        /// Corner placements: the shadow gutter is part of the popup size, so the content edge is
        /// pulled back by one gutter to line up with the target edge.
        /// </summary>
        private int _cornerPass;

        private void HookCornerAlign()
        {
            if (_popup == null) return;

            _popup.Opened -= OnCornerOpened;
            _popup.Opened += OnCornerOpened;
            _popup.Closed -= OnCornerClosed;
            _popup.Closed += OnCornerClosed;
        }

        private FrameworkElement _cornerPanel;

        private void OnCornerClosed(object sender, EventArgs e)
        {
            if (_cornerPanel != null)
            {
                _cornerPanel.SizeChanged -= OnCornerPanelSized;
                _cornerPanel = null;
            }
        }

        /// <summary>
        /// Tooltip text wraps after the first measure, so the panel grows while it is already visible;
        /// without this the alignment made at open time is stale by a few pixels.
        /// </summary>
        private void OnCornerPanelSized(object sender, SizeChangedEventArgs e)
        {
            if (!IsCorner(Placement)) return;

            _cornerPass = 0;
            AlignCorner();
        }
        private void OnCornerOpened(object sender, EventArgs e)
        {
            if (!IsCorner(Placement)) return;

            _cornerPass = 0;
            Dispatcher.BeginInvoke(new Action(delegate { AlignCorner(); }), System.Windows.Threading.DispatcherPriority.Loaded);

            var panel = _popup.Child as FrameworkElement;
            if (panel != null && !ReferenceEquals(panel, _cornerPanel))
            {
                if (_cornerPanel != null) _cornerPanel.SizeChanged -= OnCornerPanelSized;
                _cornerPanel = panel;
                _cornerPanel.SizeChanged += OnCornerPanelSized;
            }
        }

        private static bool IsCorner(AntdPlacement placement)
        {
            switch (placement)
            {
                case AntdPlacement.TopLeft:
                case AntdPlacement.TopRight:
                case AntdPlacement.BottomLeft:
                case AntdPlacement.BottomRight:
                case AntdPlacement.LeftTop:
                case AntdPlacement.LeftBottom:
                case AntdPlacement.RightTop:
                case AntdPlacement.RightBottom:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Corner placement is measured on open: the shadow gutter and the popup's own placement
        /// make the analytic offset unreliable, so the real gap is read back and folded into the
        /// popup offsets (at most three passes).
        /// </summary>
        private void AlignCorner()
        {
            if (_popup == null || !_popup.IsOpen || !IsCorner(Placement)) return;

            var panel = _popup.Child as FrameworkElement;
            if (panel == null || ActualWidth <= 0) return;

            // Corner alignment runs on DIP coordinates: PointToScreen returns physical pixels,
            // which at 125% scaling do not match ActualWidth/ActualHeight or the popup offsets.
            Point target = ScreenMetrics.ToDipScreen(this, new Point(0, 0));
            Point origin = ScreenMetrics.ToDipScreen(panel, new Point(0, 0));

            double dxWanted = 0;
            double dyWanted = 0;
            double dx;
            double dy;

            switch (Placement)
            {
                case AntdPlacement.TopLeft:
                    dx = origin.X - target.X;
                    dy = origin.Y + panel.ActualHeight - target.Y;
                    dyWanted = -Gap;
                    break;
                case AntdPlacement.TopRight:
                    dx = origin.X + panel.ActualWidth - (target.X + ActualWidth);
                    dy = origin.Y + panel.ActualHeight - target.Y;
                    dyWanted = -Gap;
                    break;
                case AntdPlacement.BottomLeft:
                    dx = origin.X - target.X;
                    dy = origin.Y - (target.Y + ActualHeight);
                    dyWanted = Gap;
                    break;
                case AntdPlacement.BottomRight:
                    dx = origin.X + panel.ActualWidth - (target.X + ActualWidth);
                    dy = origin.Y - (target.Y + ActualHeight);
                    dyWanted = Gap;
                    break;
                case AntdPlacement.LeftTop:
                    dx = origin.X + panel.ActualWidth - target.X;
                    dxWanted = -Gap;
                    dy = origin.Y - target.Y;
                    break;
                case AntdPlacement.LeftBottom:
                    dx = origin.X + panel.ActualWidth - target.X;
                    dxWanted = -Gap;
                    dy = origin.Y + panel.ActualHeight - (target.Y + ActualHeight);
                    break;
                case AntdPlacement.RightTop:
                    dx = origin.X - (target.X + ActualWidth);
                    dxWanted = Gap;
                    dy = origin.Y - target.Y;
                    break;
                default:
                    dx = origin.X - (target.X + ActualWidth);
                    dxWanted = Gap;
                    dy = origin.Y + panel.ActualHeight - (target.Y + ActualHeight);
                    break;
            }

            if (Math.Abs(dx - dxWanted) < 0.5 && Math.Abs(dy - dyWanted) < 0.5) return;

            _popup.HorizontalOffset -= dx - dxWanted;
            _popup.VerticalOffset -= dy - dyWanted;

            if (_cornerPass++ >= 5) return;

            Dispatcher.BeginInvoke(new Action(delegate { AlignCorner(); }), _cornerPass >= 3 ? System.Windows.Threading.DispatcherPriority.Background : System.Windows.Threading.DispatcherPriority.Render);
        }
        private CustomPopupPlacement[] PlaceAtCorner(Size popupSize, Size targetSize, Point offset)
        {
            // First guess per family; AlignCorner then measures and corrects, because the analytic
            // value never accounts for the shadow gutter the way the popup actually lays out.
            bool toLeft = Placement == AntdPlacement.Left || Placement == AntdPlacement.LeftTop || Placement == AntdPlacement.LeftBottom;
            bool toRight = Placement == AntdPlacement.Right || Placement == AntdPlacement.RightTop || Placement == AntdPlacement.RightBottom;
            bool above = Placement == AntdPlacement.Top || Placement == AntdPlacement.TopLeft || Placement == AntdPlacement.TopRight;
            bool rightAligned = Placement == AntdPlacement.TopRight || Placement == AntdPlacement.BottomRight
                               || Placement == AntdPlacement.RightTop || Placement == AntdPlacement.RightBottom;

            double x;
            if (toLeft) x = -popupSize.Width + ShadowGutter - Gap;
            else if (toRight) x = targetSize.Width - ShadowGutter + Gap;
            else x = rightAligned ? targetSize.Width - popupSize.Width + ShadowGutter : -ShadowGutter;

            double y;
            if (above) y = -popupSize.Height + ShadowGutter - Gap;
            else if (Placement == AntdPlacement.Bottom || Placement == AntdPlacement.BottomLeft || Placement == AntdPlacement.BottomRight)
                y = targetSize.Height - ShadowGutter + Gap;
            else if (Placement == AntdPlacement.LeftBottom || Placement == AntdPlacement.RightBottom)
                y = targetSize.Height - popupSize.Height + ShadowGutter;
            else y = -ShadowGutter;

            return new[] { new CustomPopupPlacement(new Point(x, y), PopupPrimaryAxis.Horizontal) };
        }
        public virtual void UpdateVisualState()
        {
            ThemeSnapshot snapshot = ThemeScope.ResolveSnapshot(this);
            AliasToken t = snapshot.Tokens;

            ThemeSetter.SetIfDefault(this, FontSizeProperty, t.FontSize);
            ThemeSetter.SetIfDefault(this, BackgroundProperty, System.Windows.Media.Brushes.Transparent);
            ThemeSetter.SetIfDefault(this, PaddingProperty, new Thickness(0));
        }
    }

    /// <summary>
    /// antd Tooltip: a dark bubble on hover. Measured from antd, the bubble is 14px text on
    /// rgba(0,0,0,0.85), 6 by 8 padding and a 6 radius.
    /// </summary>
    public class Tooltip : OverlayBase
    {
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new AntdContainerAutomationPeer(this, AutomationControlType.ToolTip, "Tooltip");
        }
        static Tooltip()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Tooltip), new FrameworkPropertyMetadata(typeof(Tooltip)));
        }

        public Tooltip()
        {
            Placement = AntdPlacement.Top;
            Trigger = AntdTrigger.Hover;
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            UpdateArrow();
        }

        /// <summary>Keeps the little triangle on the edge that faces the trigger.</summary>
        private void UpdateArrow()
        {
            var arrow = GetTemplateChild("PART_Arrow") as FrameworkElement;
            if (arrow == null) return;

            const double overlap = 4;

            switch (Placement)
            {
                case AntdPlacement.Top:
                    arrow.VerticalAlignment = VerticalAlignment.Bottom;
                    arrow.HorizontalAlignment = HorizontalAlignment.Center;
                    arrow.Margin = new Thickness(0, 0, 0, -overlap);
                    break;
                case AntdPlacement.Left:
                    arrow.HorizontalAlignment = HorizontalAlignment.Right;
                    arrow.VerticalAlignment = VerticalAlignment.Center;
                    arrow.Margin = new Thickness(0, 0, -overlap, 0);
                    break;
                case AntdPlacement.Right:
                    arrow.HorizontalAlignment = HorizontalAlignment.Left;
                    arrow.VerticalAlignment = VerticalAlignment.Center;
                    arrow.Margin = new Thickness(-overlap, 0, 0, 0);
                    break;
                case AntdPlacement.Bottom:
                default:
                    arrow.VerticalAlignment = VerticalAlignment.Top;
                    arrow.HorizontalAlignment = HorizontalAlignment.Center;
                    arrow.Margin = new Thickness(0, -overlap, 0, 0);
                    break;
            }
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == PlacementProperty) UpdateArrow();
        }
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "Text", typeof(string), typeof(Tooltip), new FrameworkPropertyMetadata(string.Empty));

        public string Text
        {
            get { return (string)GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }
    }

    /// <summary>antd Popover: a light card with an optional title, opened on click.</summary>
    public class Popover : OverlayBase
    {
        static Popover()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Popover), new FrameworkPropertyMetadata(typeof(Popover)));
        }

        public Popover()
        {
            Placement = AntdPlacement.Bottom;
            Trigger = AntdTrigger.Click;
        }

        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title", typeof(object), typeof(Popover), new FrameworkPropertyMetadata(null, OnTitleChanged));

        public object Title
        {
            get { return GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        public static readonly DependencyProperty BodyProperty = DependencyProperty.Register(
            "Body", typeof(object), typeof(Popover), new FrameworkPropertyMetadata(null));

        /// <summary>Panel contents. <see cref="ContentControl.Content"/> stays the trigger.</summary>
        public object Body
        {
            get { return GetValue(BodyProperty); }
            set { SetValue(BodyProperty, value); }
        }

        private static readonly DependencyPropertyKey HasTitleKey = DependencyProperty.RegisterReadOnly(
            "HasTitle", typeof(bool), typeof(Popover), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty HasTitleProperty = HasTitleKey.DependencyProperty;

        /// <summary>Drives the head row so an untitled popover has no empty band.</summary>
        public bool HasTitle
        {
            get { return (bool)GetValue(HasTitleProperty); }
            private set { SetValue(HasTitleKey, value); }
        }

        private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var popover = (Popover)d;
            popover.SetValue(HasTitleKey, e.NewValue != null);
        }
    }

    /// <summary>
    /// antd Dropdown: a trigger that opens a menu. Items come from <see cref="ItemsSource"/> and
    /// are rendered with a 5 by 12 row that highlights on hover.
    /// </summary>
    public class Dropdown : OverlayBase
    {
        static Dropdown()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Dropdown), new FrameworkPropertyMetadata(typeof(Dropdown)));
        }

        private ListBox _menu;

        public Dropdown()
        {
            Placement = AntdPlacement.Bottom;
            Trigger = AntdTrigger.Click;
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_menu != null)
            {
                _menu.SelectionChanged -= OnMenuSelectionChanged;
                _menu.PreviewKeyDown -= OnMenuKeyDown;
            }
            _menu = GetTemplateChild("PART_Menu") as ListBox;
            if (_menu != null)
            {
                _menu.SelectionChanged += OnMenuSelectionChanged;
                _menu.PreviewKeyDown += OnMenuKeyDown;
            }

            if (Popup != null)
            {
                Popup.Opened -= OnPopupOpened;
                Popup.Opened += OnPopupOpened;
            }
        }

        private void OnPopupOpened(object sender, System.EventArgs e)
        {
            // Opened fires before the list is measured; focus at Input so the ListBox lives in
            // its popup presentation source by then and can take keyboard input.
            Dispatcher.BeginInvoke(
                new Action(delegate { if (IsOpen && _menu != null) _menu.Focus(); }),
                System.Windows.Threading.DispatcherPriority.Input);
        }

        private bool _movingHighlight;

        private void OnMenuKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (_menu == null) return;

            switch (e.Key)
            {
                case System.Windows.Input.Key.Down:
                    MoveHighlight(1);
                    e.Handled = true;
                    break;
                case System.Windows.Input.Key.Up:
                    MoveHighlight(-1);
                    e.Handled = true;
                    break;
                case System.Windows.Input.Key.Enter:
                    if (_menu.SelectedIndex >= 0)
                    {
                        object item = _menu.SelectedItem;
                        _menu.SelectedIndex = -1;
                        InvokeItem(item);
                        Focus();
                    }
                    e.Handled = true;
                    break;
                case System.Windows.Input.Key.Escape:
                    SetCurrentValue(IsOpenProperty, false);
                    Focus();
                    e.Handled = true;
                    break;
            }
        }

        /// <summary>
        /// Arrows only move the highlight; they must not invoke. The mouse path still invokes
        /// from selection changed, so a programmatic selection is flagged and skipped there.
        /// </summary>
        private void MoveHighlight(int delta)
        {
            if (_menu == null) return;

            int count = _menu.Items.Count;
            if (count == 0) return;

            int index = _menu.SelectedIndex;
            if (index < 0) index = delta > 0 ? 0 : count - 1;
            else index = Math.Max(0, Math.Min(count - 1, index + delta));

            _movingHighlight = true;
            try
            {
                _menu.SelectedIndex = index;
                _menu.ScrollIntoView(_menu.Items[index]);
            }
            finally
            {
                _movingHighlight = false;
            }
        }

        /// <summary>
        /// The menu is a ListBox so hover and keyboard navigation come for free; picking a row
        /// means "invoke the item", so the selection is cleared straight away and never sticks.
        /// </summary>
        private void OnMenuSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_menu == null || _menu.SelectedIndex < 0) return;
            if (_movingHighlight) return;

            object item = _menu.SelectedItem;
            _menu.SelectedIndex = -1;
            InvokeItem(item);
        }

        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            "ItemsSource", typeof(IEnumerable), typeof(Dropdown), new FrameworkPropertyMetadata(null));

        public IEnumerable ItemsSource
        {
            get { return (IEnumerable)GetValue(ItemsSourceProperty); }
            set { SetValue(ItemsSourceProperty, value); }
        }

        public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(
            "ItemTemplate", typeof(DataTemplate), typeof(Dropdown), new FrameworkPropertyMetadata(null));

        public DataTemplate ItemTemplate
        {
            get { return (DataTemplate)GetValue(ItemTemplateProperty); }
            set { SetValue(ItemTemplateProperty, value); }
        }

        /// <summary>Raised with the clicked item as <c>Parameter</c>.</summary>
        public event RoutedPropertyChangedEventHandler<object> ItemInvoked;

        internal void InvokeItem(object item)
        {
            SetCurrentValue(IsOpenProperty, false);
            RoutedPropertyChangedEventHandler<object> handler = ItemInvoked;
            if (handler != null)
            {
                handler(this, new RoutedPropertyChangedEventArgs<object>(null, item));
            }
        }
    }

    /// <summary>
    /// antd Popconfirm. Measured: a 12px padded card (same surface as Popover), title 14/600 with the
    /// description 4 below, and a 24px-tall button row eight further down. antd reserves a 22px icon
    /// slot on the left of the copy, so the title is inset even when no icon is shown.
    /// </summary>
    public class Popconfirm : OverlayBase
    {
        static Popconfirm()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Popconfirm), new FrameworkPropertyMetadata(typeof(Popconfirm)));
        }

        public Popconfirm()
        {
            Placement = AntdPlacement.Bottom;
            Trigger = AntdTrigger.Click;

            ApplyLocale();
            LocaleLink.Attach(this, ApplyLocale);        }


        private string _localizedConfirm;
        private string _localizedCancel;

        /// <summary>Only overwrites the labels while the host has not supplied its own.</summary>
        private void ApplyLocale()
        {
            string confirm = AntdLocale.Current.Ok;
            if (ConfirmText == null || ConfirmText == _localizedConfirm) SetCurrentValue(ConfirmTextProperty, confirm);
            _localizedConfirm = confirm;

            string cancel = AntdLocale.Current.Cancel;
            if (CancelText == null || CancelText == _localizedCancel) SetCurrentValue(CancelTextProperty, cancel);
            _localizedCancel = cancel;
        }
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title", typeof(object), typeof(Popconfirm),
            new FrameworkPropertyMetadata(null, OnTextChanged));

        public object Title
        {
            get { return GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
            "Description", typeof(object), typeof(Popconfirm),
            new FrameworkPropertyMetadata(null, OnTextChanged));

        public object Description
        {
            get { return GetValue(DescriptionProperty); }
            set { SetValue(DescriptionProperty, value); }
        }

        public static readonly DependencyProperty ConfirmTextProperty = DependencyProperty.Register(
            "ConfirmText", typeof(string), typeof(Popconfirm), new FrameworkPropertyMetadata(null));

        public string ConfirmText
        {
            get { return (string)GetValue(ConfirmTextProperty); }
            set { SetValue(ConfirmTextProperty, value); }
        }

        public static readonly DependencyProperty CancelTextProperty = DependencyProperty.Register(
            "CancelText", typeof(string), typeof(Popconfirm), new FrameworkPropertyMetadata(null));

        public string CancelText
        {
            get { return (string)GetValue(CancelTextProperty); }
            set { SetValue(CancelTextProperty, value); }
        }

        public static readonly DependencyProperty ShowCancelProperty = DependencyProperty.Register(
            "ShowCancel", typeof(bool), typeof(Popconfirm), new FrameworkPropertyMetadata(true));

        public bool ShowCancel
        {
            get { return (bool)GetValue(ShowCancelProperty); }
            set { SetValue(ShowCancelProperty, value); }
        }

        public static readonly DependencyProperty ShowIconProperty = DependencyProperty.Register(
            "ShowIcon", typeof(bool), typeof(Popconfirm), new FrameworkPropertyMetadata(false));

        public bool ShowIcon
        {
            get { return (bool)GetValue(ShowIconProperty); }
            set { SetValue(ShowIconProperty, value); }
        }

        public static readonly DependencyProperty IconGeometryProperty = DependencyProperty.Register(
            "IconGeometry", typeof(System.Windows.Media.Geometry), typeof(Popconfirm),
            new FrameworkPropertyMetadata(Antd.Wpf.Icons.AntdIcons.ExclamationCircle));

        public System.Windows.Media.Geometry IconGeometry
        {
            get { return (System.Windows.Media.Geometry)GetValue(IconGeometryProperty); }
            set { SetValue(IconGeometryProperty, value); }
        }

        public static readonly DependencyProperty IconBrushProperty = DependencyProperty.Register(
            "IconBrush", typeof(System.Windows.Media.Brush), typeof(Popconfirm),
            new FrameworkPropertyMetadata(null));

        public System.Windows.Media.Brush IconBrush
        {
            get { return (System.Windows.Media.Brush)GetValue(IconBrushProperty); }
            set { SetValue(IconBrushProperty, value); }
        }

        private static readonly DependencyPropertyKey DescriptionVisibilityKey = DependencyProperty.RegisterReadOnly(
            "DescriptionVisibility", typeof(Visibility), typeof(Popconfirm),
            new FrameworkPropertyMetadata(Visibility.Collapsed));

        public static readonly DependencyProperty DescriptionVisibilityProperty =
            DescriptionVisibilityKey.DependencyProperty;

        public Visibility DescriptionVisibility
        {
            get { return (Visibility)GetValue(DescriptionVisibilityProperty); }
            private set { SetValue(DescriptionVisibilityKey, value); }
        }

        private static readonly DependencyPropertyKey IconVisibilityKey = DependencyProperty.RegisterReadOnly(
            "IconVisibility", typeof(Visibility), typeof(Popconfirm),
            new FrameworkPropertyMetadata(Visibility.Collapsed));

        public static readonly DependencyProperty IconVisibilityProperty = IconVisibilityKey.DependencyProperty;

        public Visibility IconVisibility
        {
            get { return (Visibility)GetValue(IconVisibilityProperty); }
            private set { SetValue(IconVisibilityKey, value); }
        }

        private static readonly DependencyPropertyKey IsConfirmingKey = DependencyProperty.RegisterReadOnly(
            "IsConfirming", typeof(bool), typeof(Popconfirm), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty IsConfirmingProperty = IsConfirmingKey.DependencyProperty;

        /// <summary>True while <see cref="ConfirmAction"/> is running; the bubble stays open.</summary>
        public bool IsConfirming
        {
            get { return (bool)GetValue(IsConfirmingProperty); }
            private set { SetValue(IsConfirmingKey, value); }
        }

        /// <summary>
        /// Async confirmation. When set, pressing confirm keeps the bubble open with a loading
        /// button until the task completes; a fault leaves it open.
        /// </summary>
        public Func<System.Threading.Tasks.Task> ConfirmAction { get; set; }
        /// <summary>Raised when the confirm button is pressed; the bubble closes first.</summary>
        public event EventHandler Confirmed;

        public event EventHandler Canceled;

        private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((Popconfirm)d).UpdateVisualState();
        }

        public override void UpdateVisualState()
        {
            base.UpdateVisualState();

            ThemeSnapshot snapshot = ThemeScope.ResolveSnapshot(this);
            SetValue(DescriptionVisibilityKey,
                Description != null ? Visibility.Visible : Visibility.Collapsed);
            SetValue(IconVisibilityKey, ShowIcon ? Visibility.Visible : Visibility.Collapsed);
            SetCurrentValue(IconBrushProperty, snapshot.Brush("colorWarning"));
        }

        internal void HandleConfirm()
        {
            if (ConfirmAction != null)
            {
                RunConfirmAsync();
                return;
            }

            SetCurrentValue(IsOpenProperty, false);
            EventHandler handler = Confirmed;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private async void RunConfirmAsync()
        {
            if (IsConfirming) return;

            IsConfirming = true;
            try
            {
                await ConfirmAction();
                SetCurrentValue(IsOpenProperty, false);
                EventHandler handler = Confirmed;
                if (handler != null) handler(this, EventArgs.Empty);
            }
            catch (Exception)
            {
                // Keep the bubble open so the failure stays visible.
            }
            finally
            {
                IsConfirming = false;
            }
        }

        internal void HandleCancel()
        {
            SetCurrentValue(IsOpenProperty, false);
            EventHandler handler = Canceled;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            Button ok = GetTemplateChild("PART_Ok") as Button;
            if (ok != null)
            {
                ok.Click -= OnOkClick;
                ok.Click += OnOkClick;
            }

            Button cancel = GetTemplateChild("PART_Cancel") as Button;
            if (cancel != null)
            {
                cancel.Click -= OnCancelClick;
                cancel.Click += OnCancelClick;
            }
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            HandleConfirm();
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            HandleCancel();
        }
    }
}
