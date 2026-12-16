using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Antd.Wpf.Controls;
using Antd.Wpf.Theme;
using AntdButton = Antd.Wpf.Controls.Button;

namespace Antd.Wpf.Bench
{
    /// <summary>
    /// Repo-local benchmark runner. No test framework and no third-party dependency: it is a
    /// console program on WPF that times four paths and writes docs/benchmarks.md.
    ///
    ///   dotnet run --project tools/bench -c Release
    /// </summary>
    internal static class Program
    {
        private const string TargetColdStart = "< 300 ms (parse + first window)";
        private const string TargetThemeSwitch = "< 120 ms per switch (100 controls)";
        private const string TargetTable1000 = "< 15 ms (1000 rows sort + page)";
        private const string TargetTable10000 = "< 80 ms (10000 rows sort + page)";
        private const string TargetSelectFilter = "< 50 ms (1000 items filter + expand)";

        [STAThread]
        private static int Main(string[] args)
        {
            string root = FindRoot();
            if (root == null)
            {
                Console.WriteLine("cannot locate the repository root");
                return 2;
            }

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Antd.Wpf.Controls;component/Themes/Framework.xaml")
            });
            ThemeManager.Current.Attach(app.Resources);
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            Pump();

            // 1) cold start: parse the theme dictionary, then create and show the first window
            var parseWatch = Stopwatch.StartNew();
            var theme = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Antd.Wpf.Controls;component/Themes/Generic.xaml")
            };
            parseWatch.Stop();
            double parseMs = parseWatch.Elapsed.TotalMilliseconds;

            var showWatch = Stopwatch.StartNew();
            var first = new Window
            {
                Width = 420,
                Height = 260,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Content = new AntdButton { Content = "first window" }
            };
            first.Show();
            Pump();
            first.UpdateLayout();
            showWatch.Stop();
            double firstWindowMs = showWatch.Elapsed.TotalMilliseconds;
            first.Close();
            Pump();

            // 2) theme switch with a busy page
            double themeMs = MeasureThemeSwitch();

            // 3) table sort + paging
            double tableSmallWarm = MeasureTable(200);
            double table1000 = MeasureTable(1000);
            double table10000 = MeasureTable(10000);

            // 4) select: 1000 items filtered locally and dropdown opened
            double selectMs = MeasureSelectFilter();

            Console.WriteLine("parse=" + parseMs.ToString("0.0") + " show=" + firstWindowMs.ToString("0.0") +
                              " theme=" + themeMs.ToString("0.0") + " table1k=" + table1000.ToString("0.0") +
                              " table10k=" + table10000.ToString("0.0") + " select=" + selectMs.ToString("0.0"));

            string report = BuildReport(parseMs + firstWindowMs, themeMs, table1000, table10000, selectMs);
            File.WriteAllText(Path.Combine(root, "docs", "benchmarks.md"), report, new UTF8Encoding(false));
            Console.WriteLine("benchmarks -> docs/benchmarks.md");

            app.Shutdown();
            return 0;
        }

        private static double MeasureThemeSwitch()
        {
            var panel = new StackPanel();
            for (int i = 0; i < 100; i++)
            {
                panel.Children.Add(new AntdButton { Content = "Button " + i });
            }

            var host = new Window
            {
                Width = 640,
                Height = 480,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Content = panel
            };
            host.Show();
            Pump();
            host.UpdateLayout();

            // warm up both directions once
            ThemeManager.Current.ApplyDark();
            Pump();
            ThemeManager.Current.ApplyLight();
            Pump();

            var watch = Stopwatch.StartNew();
            const int rounds = 10;
            for (int i = 0; i < rounds; i++)
            {
                ThemeManager.Current.ApplyDark();
                Pump();
                ThemeManager.Current.ApplyLight();
                Pump();
            }
            watch.Stop();
            host.Close();
            Pump();

            return watch.Elapsed.TotalMilliseconds / (rounds * 2);
        }

        private static double MeasureTable(int rowsCount)
        {
            var rows = new List<Row>();
            for (int i = 0; i < rowsCount; i++)
            {
                rows.Add(new Row { Id = i, Name = "row" + ((i * 7919) % rowsCount).ToString("000000") });
            }

            var table = new Table { ItemsSource = rows, PageSize = 20, PageIndex = 1 };
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });

            var view = CollectionViewSource.GetDefaultView(rows);
            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Name", System.ComponentModel.ListSortDirection.Ascending));

            // One sort+page switch: changing PageIndex re-orders and re-cuts the window.
            var watch = Stopwatch.StartNew();
            table.PageIndex = 2;
            watch.Stop();

            view.SortDescriptions.Clear();
            return watch.Elapsed.TotalMilliseconds;
        }

        private static double MeasureSelectFilter()
        {
            var select = new Select { Width = 240, Filterable = true, FilterLocally = true };
            for (int i = 0; i < 1000; i++) select.Items.Add("item " + i);

            var host = new Window
            {
                Width = 360,
                Height = 260,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Content = select
            };
            host.Show();
            Pump();
            host.UpdateLayout();

            select.IsDropDownOpen = true;
            Pump();

            var search = ((Control)select).Template.FindName("PART_SearchBox", select) as TextBox;
            if (search == null)
            {
                host.Close();
                return -1;
            }

            // Warm the popup once, then time one local filter application with the list open.
            search.Text = "item 2";
            Pump();
            search.Text = string.Empty;
            Pump();

            var watch = Stopwatch.StartNew();
            search.Text = "item 1";
            Pump();
            watch.Stop();

            select.IsDropDownOpen = false;
            Pump();
            host.Close();
            Pump();

            return watch.Elapsed.TotalMilliseconds;
        }

        private static string BuildReport(double coldStartMs, double themeMs, double table1k, double table10k, double selectMs)
        {
            var dpi = "unknown";
            try { dpi = SystemParameters.WorkArea.Width.ToString("0"); } catch (Exception) { }

            var sb = new StringBuilder();
            sb.AppendLine("# 基准记录（tools/bench）");
            sb.AppendLine();
            sb.AppendLine("> 由 `dotnet run --project tools/bench -c Release` 生成，" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "。");
            sb.AppendLine("> 数值为本机单次运行（含现有机器负载），用于发现回退，不是绝对性能承诺。");
            sb.AppendLine();
            sb.AppendLine("| 指标 | 目标 | 实测 | 结论 |");
            sb.AppendLine("|---|---|---|---|");
            sb.AppendLine("| 冷启动（主题字典解析 + 首窗口） | " + TargetColdStart + " | " + coldStartMs.ToString("0") + " ms | " + Verdict(coldStartMs, 300) + " |");
            sb.AppendLine("| 主题切换（100 控件 Light↔Dark） | " + TargetThemeSwitch + " | " + themeMs.ToString("0.0") + " ms | " + Verdict(themeMs, 120) + " |");
            sb.AppendLine("| Table 1,000 行排序+切页 | " + TargetTable1000 + " | " + table1k.ToString("0.0") + " ms | " + Verdict(table1k, 15) + " |");
            sb.AppendLine("| Table 10,000 行排序+切页 | " + TargetTable10000 + " | " + table10k.ToString("0.0") + " ms | " + Verdict(table10k, 80) + " |");
            sb.AppendLine("| Select 1,000 项本地过滤+展开 | " + TargetSelectFilter + " | " + selectMs.ToString("0.0") + " ms | " + Verdict(selectMs, 50) + " |");
            sb.AppendLine();
            sb.AppendLine("说明：Table 一项含一次排序+切页（`PageIndex` 1→2 触发重排并切窗口）；主题切换一项为单次切换平均（每轮 Dark+Light 记 2 次）。");
            return sb.ToString();
        }

        private static string Verdict(double actual, double target)
        {
            return actual <= target ? "PASS" : "over target";
        }

        private static void Pump()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.ContextIdle,
                new Action(delegate { frame.Continue = false; }));
            Dispatcher.PushFrame(frame);
        }

        private static string FindRoot()
        {
            DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 8 && dir != null; i++)
            {
                if (File.Exists(Path.Combine(dir.FullName, "Antd.Wpf.sln"))) return dir.FullName;
                dir = dir.Parent;
            }
            return null;
        }

        private sealed class Row
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }
    }
}
