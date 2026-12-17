using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Antd.Wpf.Controls;
using Antd.Wpf.Theme;
using Button = Antd.Wpf.Controls.Button;
using Checkbox = Antd.Wpf.Controls.Checkbox;
using DatePicker = Antd.Wpf.Controls.DatePicker;
using Input = Antd.Wpf.Controls.Input;
using Progress = Antd.Wpf.Controls.Progress;
using Select = Antd.Wpf.Controls.Select;
using Switch = Antd.Wpf.Controls.Switch;
using Tag = Antd.Wpf.Controls.Tag;

namespace Shots
{
    /// <summary>
    /// Renders the README screenshots from the live controls and Gallery window. Run from the repo root:
    ///   dotnet run --project tools/shots -c Release
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static int Main()
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

            var framework = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Antd.Wpf.Controls;component/Themes/Framework.xaml", UriKind.Absolute)
            };
            app.Resources.MergedDictionaries.Add(framework);

            ThemeManager.Current.Attach(app.Resources);
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            AntdLocale.UseCulture("zh-CN");
            AntdMotion.Enabled = false;

            string dir = Path.Combine("docs", "assets");
            Directory.CreateDirectory(dir);

            // 1. Core 2.0 components showcase (Light & Dark)
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            RenderOffscreen(BuildShowcase(false), 1200, 868, 1.5, Path.Combine(dir, "readme-components.png"));

            ThemeManager.Current.Apply(ThemeConfig.CreateDark());
            RenderOffscreen(BuildShowcase(true), 1200, 868, 1.5, Path.Combine(dir, "readme-components-dark.png"));

            // 2. Live 2.0 Gallery showcase (Light & Dark)
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            RenderGallery(Path.Combine(dir, "gallery-light.png"), Path.Combine(dir, "gallery-dark.png"));

            Console.WriteLine("shots -> " + dir);
            app.Shutdown();
            return 0;
        }

        private static void RenderGallery(string lightPath, string darkPath)
        {
            var window = new Antd.Wpf.Gallery.MainWindow
            {
                Width = 1240,
                Height = 820,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -6000,
                Top = 0,
                ShowInTaskbar = false
            };

            window.Show();
            DoEvents();
            DoEvents();
            CaptureWindow(window, 1.5, lightPath);

            ThemeManager.Current.Apply(ThemeConfig.CreateDark());
            DoEvents();
            DoEvents();
            CaptureWindow(window, 1.5, darkPath);

            window.Close();
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
        }

        private static void DoEvents()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.ApplicationIdle,
                new DispatcherOperationCallback(delegate(object arg)
                {
                    ((DispatcherFrame)arg).Continue = false;
                    return null;
                }),
                frame);
            Dispatcher.PushFrame(frame);
        }

        private static FrameworkElement BuildShowcase(bool dark)
        {
            ThemeSnapshot theme = ThemeManager.Current.Snapshot;

            var root = new Border
            {
                Width = 1200,
                Height = 868,
                Background = theme.Brush("colorBgLayout"),
                Padding = new Thickness(28)
            };

            var column = new StackPanel { Orientation = Orientation.Vertical };

            // Header bar
            var header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 16) };
            var titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "Antd.Wpf 2.0",
                FontSize = 22,
                FontWeight = FontWeights.SemiBold,
                Foreground = theme.Brush("colorTextHeading"),
                VerticalAlignment = VerticalAlignment.Center
            });
            titleStack.Children.Add(new Tag
            {
                Content = dark ? "Dark Theme" : "Light Theme",
                Color = AntdTagColor.Processing,
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            titleStack.Children.Add(new Tag
            {
                Content = "Tier 1 · 生产核心",
                Color = AntdTagColor.Success,
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            DockPanel.SetDock(titleStack, Dock.Left);
            header.Children.Add(titleStack);

            var metaText = new TextBlock
            {
                Text = "75 组件 · 536 Tokens · net48 & net8 · 零第三方依赖",
                FontSize = 13,
                Foreground = theme.Brush("colorTextTertiary"),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(metaText, Dock.Right);
            header.Children.Add(metaText);
            column.Children.Add(header);

            // Section 1: Button, Tag, Segmented
            var segmented = new Segmented();
            segmented.ItemsSource = new[] { "日", "周", "月" };
            segmented.SelectedIndex = 1;

            column.Children.Add(Section("通用与状态  Button · Tag · Segmented", Row(
                new Button { Content = "主要按钮", Variant = ButtonVariant.Primary },
                new Button { Content = "默认按钮" },
                new Button { Content = "虚线按钮", Variant = ButtonVariant.Dashed },
                new Button { Content = "危险按钮", Danger = true, Variant = ButtonVariant.Primary },
                new Button { Content = "加载中", Loading = true, Variant = ButtonVariant.Primary },
                new Tag { Content = "运行中", Color = AntdTagColor.Success },
                new Tag { Content = "部署中", Color = AntdTagColor.Processing },
                new Tag { Content = "告警", Color = AntdTagColor.Warning },
                new Tag { Content = "异常", Color = AntdTagColor.Error },
                segmented
            )));

            // Section 2: Input, PasswordInput, InputNumber, Select, DatePicker, TimePicker
            var multi = new Select { Width = 290, IsMultiple = true, MaxTagCount = 2, Placeholder = "多选（+N 折叠）" };
            multi.Items.Add("华东一区");
            multi.Items.Add("华北二区");
            multi.Items.Add("华南三区");
            multi.SelectedItems.Add("华东一区");
            multi.SelectedItems.Add("华北二区");
            multi.SelectedItems.Add("华南三区");

            var singleSel = new Select { Width = 180, Filterable = true, AllowClear = true, Placeholder = "选择状态" };
            singleSel.Items.Add("运行中");
            singleSel.Items.Add("已停止");
            singleSel.Items.Add("维护中");
            singleSel.SelectedIndex = 0;

            var range = new DatePicker
            {
                Width = 270,
                IsRange = true,
                RangeStart = new DateTime(2026, 12, 10),
                RangeEnd = new DateTime(2026, 12, 23)
            };
            var timePicker = new TimePicker { Width = 150, SelectedTime = new TimeSpan(9, 30, 0) };

            column.Children.Add(Section("数据录入  Input · PasswordInput · Select · DatePicker · TimePicker", Row(
                new Input { Width = 220, Placeholder = "字数统计", AllowClear = true, MaxLength = 20, ShowCount = true, Text = "Antd.Wpf 2.0" },
                new Input { Width = 250, AddonBefore = "https://", AddonAfter = ".com", Placeholder = "antd-wpf", AllowClear = true },
                new PasswordInput { Width = 210, Password = "antd-secret", AllowClear = true, Placeholder = "密码" },
                new InputNumber { Width = 110, Value = 12, Minimum = 1, Maximum = 99 },
                singleSel,
                multi,
                range,
                timePicker
            )));

            // Section 3: Two-column split — Feedback/Display on left, ThemeScope opposite-theme island on right
            var split = new Grid();
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });

            var leftStack = new StackPanel();
            leftStack.Children.Add(new Alert
            {
                Type = AlertType.Success,
                ShowIcon = true,
                Message = "Tier 1 生产核心已全量通过 666 项双 TFM 冒烟与 45 项 FlaUI 交互验收",
                Margin = new Thickness(0, 0, 0, 12)
            });
            leftStack.Children.Add(Row(
                new Progress { Width = 210, Percent = 76 },
                new Switch { IsChecked = true },
                new Checkbox { Content = "自动同步", IsChecked = true },
                new Pagination { Total = 120, PageSize = 10, Current = 2 }
            ));
            Grid.SetColumn(leftStack, 0);
            split.Children.Add(leftStack);

            var scopeInner = new Border
            {
                Padding = new Thickness(16, 12, 16, 12),
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1)
            };
            scopeInner.SetResourceReference(Border.BackgroundProperty, "Antd.colorBgContainer");
            scopeInner.SetResourceReference(Border.BorderBrushProperty, "Antd.colorBorderSecondary");

            var scopeBody = new StackPanel();
            var scopeTitle = new TextBlock
            {
                Text = dark ? "ThemeScope · 浅色孤岛 (Mode=\"Light\")" : "ThemeScope · 暗黑孤岛 (Mode=\"Dark\")",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 10)
            };
            scopeTitle.SetResourceReference(TextBlock.ForegroundProperty, "Antd.colorTextHeading");
            scopeBody.Children.Add(scopeTitle);
            scopeBody.Children.Add(Row(
                new Button { Content = "局部主按钮", Variant = ButtonVariant.Primary, Size = AntdSize.Small },
                new Input { Width = 150, Size = AntdSize.Small, Placeholder = "子树输入", AllowClear = true },
                new Tag { Content = "双通道隔离", Color = AntdTagColor.Success },
                new Switch { IsChecked = true }
            ));
            scopeInner.Child = scopeBody;

            var scope = new ThemeScope
            {
                Mode = dark ? ThemeScopeMode.Light : ThemeScopeMode.Dark,
                Content = scopeInner,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(scope, 2);
            split.Children.Add(scope);

            column.Children.Add(Section("反馈、进度与子树主题  Alert · Progress · Pagination · ThemeScope", split));

            // Section 4: Full-width Table
            column.Children.Add(Section("表格  Table（虚拟化 · 排序 · 分页 · 固定列 · 树形行）", BuildTable()));

            root.Child = column;
            return root;
        }

        private static Antd.Wpf.Controls.Table BuildTable()
        {
            var table = new Antd.Wpf.Controls.Table
            {
                Height = 218,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                CanUserSortColumns = false,
                IsHitTestVisible = false
            };

            table.Columns.Add(new DataGridTextColumn
            {
                Header = "服务实例",
                Binding = new System.Windows.Data.Binding("Name"),
                Width = new DataGridLength(220)
            });
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "成熟度 / 状态",
                Binding = new System.Windows.Data.Binding("State"),
                Width = new DataGridLength(170)
            });
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "可用区",
                Binding = new System.Windows.Data.Binding("Zone"),
                Width = new DataGridLength(210)
            });
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "目标框架",
                Binding = new System.Windows.Data.Binding("Framework"),
                Width = new DataGridLength(180)
            });
            table.Columns.Add(new DataGridTextColumn
            {
                Header = "更新时间",
                Binding = new System.Windows.Data.Binding("Created"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            });

            var rows = new List<RowData>
            {
                new RowData { Name = "api-gateway", State = "运行中 · Tier 1", Zone = "cn-hangzhou-a", Framework = "net8.0-windows", Created = "2026-12-17 09:12" },
                new RowData { Name = "auth-service", State = "运行中 · Tier 1", Zone = "cn-hangzhou-b", Framework = "net48", Created = "2026-12-17 11:40" },
                new RowData { Name = "billing-worker", State = "维护中 · Tier 1", Zone = "cn-shanghai-a", Framework = "net8.0-windows", Created = "2026-12-16 20:05" }
            };

            table.ItemsSource = rows;
            return table;
        }

        private sealed class RowData
        {
            public string Name { get; set; }
            public string State { get; set; }
            public string Zone { get; set; }
            public string Framework { get; set; }
            public string Created { get; set; }
        }

        private static StackPanel Section(string title, FrameworkElement body)
        {
            ThemeSnapshot theme = ThemeManager.Current.Snapshot;

            var section = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 16) };

            section.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = theme.Brush("colorTextHeading"),
                Margin = new Thickness(0, 0, 0, 8)
            });

            var card = new Border
            {
                Background = theme.Brush("colorBgContainer"),
                BorderBrush = theme.Brush("colorBorderSecondary"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18, 16, 18, 12)
            };
            card.Child = body;

            section.Children.Add(card);
            return section;
        }

        private static FrameworkElement Row(params FrameworkElement[] children)
        {
            var panel = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (FrameworkElement child in children)
            {
                child.Margin = new Thickness(0, 0, 12, 8);
                child.VerticalAlignment = VerticalAlignment.Center;
                panel.Children.Add(child);
            }
            return panel;
        }

        private static void RenderOffscreen(FrameworkElement element, int width, int height, double scale, string path)
        {
            var host = new Window
            {
                Width = width,
                Height = height,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = false,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                UseLayoutRounding = true,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -6000,
                Top = 0,
                Content = element
            };
            host.SetResourceReference(Control.FontFamilyProperty, "Antd.FontFamily");
            TextOptions.SetTextFormattingMode(host, TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(host, TextRenderingMode.Grayscale);

            host.Show();
            DoEvents();
            DoEvents();
            CaptureElement(element, width, height, scale, path);
            host.Close();
        }

        private static void CaptureWindow(Window window, double scale, string path)
        {
            var root = window.Content as FrameworkElement;
            if (root == null) return;
            root.UpdateLayout();
            int w = (int)Math.Ceiling(root.ActualWidth);
            int h = (int)Math.Ceiling(root.ActualHeight);
            CaptureElement(root, w, h, scale, path);
        }

        private static void CaptureElement(FrameworkElement element, int width, int height, double scale, string path)
        {
            var bitmap = new RenderTargetBitmap(
                (int)(width * scale), (int)(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(element);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (FileStream stream = File.Create(path)) encoder.Save(stream);
            Console.WriteLine("wrote " + path + " (" + (new FileInfo(path).Length / 1024) + " KB)");
        }
    }
}
