using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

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
        /// <summary>Applies the shared popup settings and clamps the panel height.</summary>
        public static void Attach(Popup popup, double maxHeight)
        {
            if (popup == null) return;

            popup.StaysOpen = false;
            popup.AllowsTransparency = true;
            popup.PopupAnimation = PopupAnimation.Fade;

            var child = popup.Child as FrameworkElement;
            if (child == null) return;

            if (maxHeight > 0 && !double.IsNaN(maxHeight)) child.MaxHeight = maxHeight;
        }

        /// <summary>
        /// Picks above/below from the anchor's position so the panel never runs off the work area.
        /// Returns the placement actually applied.
        /// </summary>
        public static AntdPlacement SyncPlacement(Popup popup, FrameworkElement anchor, AntdPlacement preferred, double panelHeight)
        {
            if (popup == null || anchor == null) return preferred;

            bool wantsBottom = preferred == AntdPlacement.BottomLeft
                || preferred == AntdPlacement.Bottom
                || preferred == AntdPlacement.BottomRight;

            if (!anchor.IsVisible) return preferred;

            Point origin;
            try
            {
                origin = anchor.PointToScreen(new Point(0, 0));
            }
            catch (InvalidOperationException)
            {
                // Not connected to a presentation source yet; keep the requested placement.
                return preferred;
            }

            Rect work = SystemParameters.WorkArea;
            double spaceBelow = work.Bottom - (origin.Y + anchor.ActualHeight);
            double spaceAbove = origin.Y - work.Top;

            AntdPlacement applied = preferred;

            if (wantsBottom && spaceBelow < panelHeight && spaceAbove > spaceBelow) applied = AntdPlacement.Top;
            else if (!wantsBottom && spaceAbove < panelHeight && spaceBelow > spaceAbove) applied = AntdPlacement.Bottom;

            popup.Placement = applied == AntdPlacement.Top ? PlacementMode.Top : PlacementMode.Bottom;
            popup.VerticalOffset = applied == AntdPlacement.Top ? -4 : 4;

            return applied;
        }
    }
}
