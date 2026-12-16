using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace Antd.Wpf.Controls.Internal
{
    /// <summary>
    /// Screen geometry in the one coordinate system overlays can compare safely.
    ///
    /// WPF's <c>PointToScreen</c> and the Win32 monitor APIs answer in physical pixels, while
    /// layout, <see cref="SystemParameters.WorkArea"/> and <c>Popup.*Offset</c> are device
    /// independent units. Subtracting one from the other is correct only at 100% scaling; at
    /// 125% it is off by a quarter of every distance and the panel lands on the field. Everything
    /// that positions a popup goes through this class so the mix cannot come back.
    /// </summary>
    internal static class ScreenMetrics
    {
        private const uint MonitorDefaultToNearest = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public int Size;
            public NativeRect Monitor;
            public NativeRect Work;
            public uint Flags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

        /// <summary>Physical pixel position of a point relative to <paramref name="visual"/>.</summary>
        public static Point ToScreenPixels(Visual visual, Point relative)
        {
            if (visual == null) return relative;

            try
            {
                return visual.PointToScreen(relative);
            }
            catch (InvalidOperationException)
            {
                // Not connected to a presentation source yet.
                return relative;
            }
        }

        /// <summary>Device independent screen position of a point relative to the visual.</summary>
        public static Point ToDipScreen(Visual visual, Point relative)
        {
            return PixelsToDip(visual, ToScreenPixels(visual, relative));
        }

        /// <summary>Converts a physical screen point to DIP using the visual's composition target.</summary>
        public static Point PixelsToDip(Visual visual, Point pixels)
        {
            Matrix matrix = DeviceToDip(visual);
            return matrix.IsIdentity ? pixels : matrix.Transform(pixels);
        }

        private static Matrix DeviceToDip(Visual visual)
        {
            if (visual == null) return Matrix.Identity;

            PresentationSource source = PresentationSource.FromVisual(visual);
            if (source == null || source.CompositionTarget == null) return Matrix.Identity;

            return source.CompositionTarget.TransformFromDevice;
        }

        /// <summary>
        /// Work area of the monitor that contains <paramref name="screenPixels"/>, in DIP.
        /// SystemParameters.WorkArea only knows the primary monitor, so a panel on a secondary
        /// screen flipped against the wrong rectangle. Falls back to WorkArea if Win32 refuses.
        /// </summary>
        public static Rect GetMonitorWorkAreaDip(Visual visual, Point screenPixels)
        {
            try
            {
                var point = new NativePoint
                {
                    X = (int)Math.Round(screenPixels.X),
                    Y = (int)Math.Round(screenPixels.Y)
                };

                IntPtr monitor = MonitorFromPoint(point, MonitorDefaultToNearest);
                if (monitor != IntPtr.Zero)
                {
                    var info = new MonitorInfo();
                    info.Size = Marshal.SizeOf(typeof(MonitorInfo));

                    if (GetMonitorInfo(monitor, ref info))
                    {
                        Point topLeft = PixelsToDip(visual, new Point(info.Work.Left, info.Work.Top));
                        Point bottomRight = PixelsToDip(visual, new Point(info.Work.Right, info.Work.Bottom));
                        return new Rect(topLeft, bottomRight);
                    }
                }
            }
            catch (Exception)
            {
                // Fall through to the WPF primary monitor work area.
            }

            return SystemParameters.WorkArea;
        }
    }
}
