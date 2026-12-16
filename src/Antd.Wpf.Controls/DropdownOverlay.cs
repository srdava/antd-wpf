using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Antd.Wpf.Controls.Internal;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// Shared plumbing for the dropdown family (Select, DatePicker, ColorPicker, Cascader…).
    ///
    /// These controls each had their own copy of "stay open? limit the height? flip when the panel
    /// does not fit?". The copies drifted. This helper is the single place for that logic; it does
    /// not own a template, so migrating a control is a two-line change instead of a rewrite.
    /// </summary>
    public static class DropdownOverlay
    {
        /// <summary>The height an <see cref="Attach"/> caller asked for; clamping must not lose it.</summary>
        private static readonly DependencyProperty NaturalMaxHeightProperty = DependencyProperty.RegisterAttached(
            "NaturalMaxHeight", typeof(double), typeof(DropdownOverlay), new PropertyMetadata(double.NaN));

        /// <summary>Applies the shared popup settings and clamps the panel height.</summary>
        public static void Attach(Popup popup, double maxHeight)
        {
            if (popup == null) return;

            popup.StaysOpen = false;
            popup.AllowsTransparency = true;
            popup.PopupAnimation = PopupAnimation.Fade;

            var child = popup.Child as FrameworkElement;
            if (child == null) return;

            if (maxHeight > 0 && !double.IsNaN(maxHeight))
            {
                child.SetValue(NaturalMaxHeightProperty, maxHeight);
                child.MaxHeight = maxHeight;
            }
            else if (double.IsNaN((double)child.GetValue(NaturalMaxHeightProperty)))
            {
                // Remember the panel's own limit so a clamp applied at the screen edge can be
                // undone the next time the dropdown opens with room.
                child.SetValue(NaturalMaxHeightProperty, child.MaxHeight);
            }
        }

        /// <summary>
        /// Picks above/below from the anchor's position so the panel never runs off the work area.
        /// Returns the placement actually applied.
        ///
        /// All arithmetic is in device independent units: the anchor's screen position arrives in
        /// physical pixels and is converted before it meets <c>ActualHeight</c> or the work area,
        /// and the work area comes from the monitor the anchor is on (not the primary one).
        /// </summary>
        public static AntdPlacement SyncPlacement(Popup popup, FrameworkElement anchor, AntdPlacement preferred, double panelHeight)
        {
            if (popup == null || anchor == null) return preferred;

            bool wantsBottom = preferred == AntdPlacement.BottomLeft
                || preferred == AntdPlacement.Bottom
                || preferred == AntdPlacement.BottomRight;

            if (!anchor.IsVisible) return preferred;

            Point originPixels;
            try
            {
                originPixels = anchor.PointToScreen(new Point(0, 0));
            }
            catch (InvalidOperationException)
            {
                // Not connected to a presentation source yet; keep the requested placement.
                return preferred;
            }

            Point origin = ScreenMetrics.PixelsToDip(anchor, originPixels);
            Rect work = ScreenMetrics.GetMonitorWorkAreaDip(anchor, originPixels);

            double spaceBelow = work.Bottom - (origin.Y + anchor.ActualHeight);
            double spaceAbove = origin.Y - work.Top;

            AntdPlacement applied = preferred;

            if (wantsBottom && spaceBelow < panelHeight && spaceAbove > spaceBelow) applied = AntdPlacement.Top;
            else if (!wantsBottom && spaceAbove < panelHeight && spaceBelow > spaceAbove) applied = AntdPlacement.Bottom;

            // Neither side fits the full panel: squeeze it so the content scrolls inside the strip
            // that is actually on screen instead of the panel hanging off the monitor.
            var child = popup.Child as FrameworkElement;
            if (child != null && panelHeight > 0)
            {
                double available = (applied == AntdPlacement.Top ? spaceAbove : spaceBelow) - 8;

                if (available > 0 && available < panelHeight)
                {
                    child.MaxHeight = Math.Max(120, available);
                }
                else
                {
                    double natural = (double)child.GetValue(NaturalMaxHeightProperty);
                    if (!double.IsNaN(natural)) child.MaxHeight = natural;
                }
            }

            popup.Placement = applied == AntdPlacement.Top ? PlacementMode.Top : PlacementMode.Bottom;
            popup.VerticalOffset = applied == AntdPlacement.Top ? -4 : 4;

            return applied;
        }
    }
}
