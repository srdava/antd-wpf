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
        private static void CaptureGallery(string directory)
        {
            Directory.CreateDirectory(directory);

            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            var window = new MainWindow { Width = 1100, Height = 2200, WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0 };
            window.Show();
            DoEvents();
            CaptureCard(FindDescendant<Progress>(window), Path.Combine(directory, "zoom-progress.png"));
            CaptureCard(FindDescendant<Badge>(window), Path.Combine(directory, "zoom-display.png"));
            CaptureCard(FindDescendant<FormItem>(window), Path.Combine(directory, "zoom-form.png"));
            var inputPreview = FindDescendant<AntdInput>(window);
            if (inputPreview != null) RenderElement(inputPreview, Path.Combine(directory, "zoom-input-single.png"), 3.0);
            var treePreview = FindDescendant<Antd.Wpf.Controls.Tree>(window);
            if (treePreview != null) RenderElement(treePreview, Path.Combine(directory, "zoom-tree.png"), 2.0);
            CaptureDatePicker(window, directory);
            CaptureOverlays(window, directory);
            var switchPreview = FindDescendant<Antd.Wpf.Controls.Switch>(window);
            if (switchPreview != null) RenderElement(switchPreview, Path.Combine(directory, "zoom-switch.png"), 6.0);
            var layoutPreview = FindDescendant<Antd.Wpf.Controls.Layout>(window);
            if (layoutPreview != null) RenderElement(layoutPreview, Path.Combine(directory, "zoom-layout.png"), 1.0);
            var pagerShot = window.FindName("DemoPagination") as Pagination;
            if (pagerShot != null) RenderElement(pagerShot, Path.Combine(directory, "zoom-pager.png"), 3.0);
            var qrShot = window.FindName("DemoQr") as QRCode;
            if (qrShot != null) RenderElement(qrShot, Path.Combine(directory, "zoom-qr.png"), 3.0);

            var galleryTabs = window.FindName("DemoTabs") as Tabs;
            if (galleryTabs != null) RenderElement(galleryTabs, Path.Combine(directory, "zoom-tabs.png"), 3.0);

            Render(window, Path.Combine(directory, "gallery-light.png"));
            Console.WriteLine("captured: gallery-light.png");

            var inputCard = window.FindName("InputCard") as FrameworkElement;
            if (inputCard != null)
            {
                RenderElement(inputCard, Path.Combine(directory, "zoom-inputs.png"), 2.0);
                Console.WriteLine("captured: zoom-inputs.png");
            }

            ThemeManager.Current.ApplyDark();
            DoEvents();
            window.UpdateLayout();
            Render(window, Path.Combine(directory, "gallery-dark.png"));
            Console.WriteLine("captured: gallery-dark.png");

            window.Close();
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
        }

        private static void RenderElement(FrameworkElement element, string path, double scale)
        {
            element.UpdateLayout();
            double dpiScale = VisualTreeHelper.GetDpi(element).DpiScaleX;
            if (dpiScale <= 0) dpiScale = 1.0;
            scale = scale * dpiScale;

            int width = (int)Math.Ceiling(element.ActualWidth * scale);
            int height = (int)Math.Ceiling(element.ActualHeight * scale);
            if (width <= 0 || height <= 0) return;

            // A dpi-scaled RenderTargetBitmap does not zoom a visual; paint it through a
            // VisualBrush under a ScaleTransform instead.
            var visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                context.PushTransform(new ScaleTransform(scale, scale));
                context.DrawRectangle(new VisualBrush(element), null,
                    new Rect(0, 0, element.ActualWidth, element.ActualHeight));
                context.Pop();
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream stream = File.Create(path))
            {
                encoder.Save(stream);
            }
        }

        private static void CaptureOverlays(Window window, string directory)
        {
            var popover = FindDescendant<Popover>(window);
            if (popover != null)
            {
                popover.IsOpen = true;
                DoEvents();
                DoEvents();
                var popup = popover.Template.FindName("PART_Popup", popover) as System.Windows.Controls.Primitives.Popup;
                var child = popup == null ? null : popup.Child as FrameworkElement;
                if (child != null)
                {
                    child.UpdateLayout();
                    DoEvents();
                    RenderElement(child, Path.Combine(directory, "zoom-popover.png"), 2.0);
                    Console.WriteLine("captured: zoom-popover.png");
                }
                popover.IsOpen = false;
                DoEvents();
            }

            var dropdown = FindDescendant<Dropdown>(window);
            if (dropdown != null)
            {
                dropdown.IsOpen = true;
                DoEvents();
                DoEvents();
                var popup = dropdown.Template.FindName("PART_Popup", dropdown) as System.Windows.Controls.Primitives.Popup;
                var child = popup == null ? null : popup.Child as FrameworkElement;
                if (child != null)
                {
                    child.UpdateLayout();
                    DoEvents();
                    RenderElement(child, Path.Combine(directory, "zoom-dropdown.png"), 2.0);
                    Console.WriteLine("captured: zoom-dropdown.png");
                }
                dropdown.IsOpen = false;
                DoEvents();
            }
        }

        private static void CaptureDatePicker(Window window, string directory)
        {
            var picker = FindDescendant<AntdDatePicker>(window);
            if (picker == null) return;

            RenderElement(picker, Path.Combine(directory, "zoom-datepicker-field.png"), 2.0);

            picker.IsDropDownOpen = true;
            DoEvents();
            DoEvents();

            var popup = picker.Template.FindName("PART_Popup", picker) as System.Windows.Controls.Primitives.Popup;
            var child = popup == null ? null : popup.Child as FrameworkElement;
            if (child != null)
            {
                child.UpdateLayout();
                DoEvents();
                RenderElement(child, Path.Combine(directory, "zoom-datepicker-panel.png"), 2.0);
                Console.WriteLine("captured: zoom-datepicker-panel.png");
            }

            picker.IsDropDownOpen = false;
            DoEvents();
        }

        private static void CaptureCard(DependencyObject anchor, string path)
        {
            if (anchor == null) return;

            DependencyObject node = System.Windows.Media.VisualTreeHelper.GetParent(anchor);
            FrameworkElement card = null;
            while (node != null)
            {
                var border = node as Border;
                if (border != null && border.ActualWidth > 200)
                {
                    card = border;
                    break;
                }
                node = System.Windows.Media.VisualTreeHelper.GetParent(node);
            }

            if (card != null)
            {
                RenderElement(card, path, 2.0);
                Console.WriteLine("captured: " + Path.GetFileName(path));
            }
        }

        private static void Render(Window window, string path)
        {
            window.UpdateLayout();
            var root = window.Content as FrameworkElement;
            if (root == null) return;

            // A ScrollViewer clips to the viewport; render its content instead so the whole
            // page is captured rather than the first screenful.
            var scroller = root as ScrollViewer;
            if (scroller != null && scroller.Content is FrameworkElement inner)
            {
                root = inner;
            }

            root.UpdateLayout();

            // Layout happens in device independent units at the monitor's DPI. Rendering a
            // 120 DPI layout into a 96 DPI bitmap squeezes every hairline (a 1px divider lands
            // on 0.8px and washes out), so capture at the real scale.
            double dpiScale = VisualTreeHelper.GetDpi(root).DpiScaleX;
            if (dpiScale <= 0) dpiScale = 1.0;

            int width = (int)Math.Ceiling(root.ActualWidth * dpiScale);
            int height = (int)Math.Ceiling(root.ActualHeight * dpiScale);
            if (width <= 0 || height <= 0) return;

            // The window itself is not part of Content, so composite its background first;
            // otherwise dark theme captures come out on a transparent (white looking) page.
            var visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                context.PushTransform(new ScaleTransform(dpiScale, dpiScale));
                context.DrawRectangle(window.Background ?? Brushes.White, null,
                    new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                // Viewbox must be absolute, otherwise VisualBrush crops to the content
                // bounds and the capture loses the page margins.
                var brush = new VisualBrush(root)
                {
                    Stretch = Stretch.Fill,
                    ViewboxUnits = BrushMappingMode.Absolute,
                    Viewbox = new Rect(0, 0, root.ActualWidth, root.ActualHeight),
                    AlignmentX = AlignmentX.Left,
                    AlignmentY = AlignmentY.Top
                };
                context.DrawRectangle(brush, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                context.Pop();
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream stream = File.Create(path))
            {
                encoder.Save(stream);
            }
        }
    }
}