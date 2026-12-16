using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using Antd.Wpf.Controls;
using Button = Antd.Wpf.Controls.Button;
using Select = Antd.Wpf.Controls.Select;
using Antd.Wpf.Theme;

namespace Antd.Wpf.UiHost
{
    /// <summary>
    /// Minimal window the UI automation tests drive. Each target carries an AutomationId so the
    /// tests address it the way a screen reader or an automation client would.
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            var app = new Application();

            var framework = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Antd.Wpf.Controls;component/Themes/Framework.xaml", UriKind.Absolute)
            };
            app.Resources.MergedDictionaries.Add(framework);

            ThemeManager.Current.Attach(app.Resources);
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            AntdLocale.UseCulture("zh-CN");

            app.Run(new HostWindow());
        }
    }

    internal sealed class HostWindow : Window
    {
        private readonly TextBlock _result;
        private readonly TextBlock _statusValue;

        public HostWindow()
        {
            Title = "Antd Ui Host";
            Width = 720;
            Height = 720;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            var status = new Select { Width = 240, Placeholder = "请选择状态" };
            status.Items.Add("运行中");
            status.Items.Add("已停止");
            AutomationProperties.SetAutomationId(status, "StatusSelect");

            _statusValue = new TextBlock { Text = "none" };
            AutomationProperties.SetAutomationId(_statusValue, "StatusValue");
            status.SelectionChanged += delegate { _statusValue.Text = status.SelectedItem == null ? "none" : status.SelectedItem.ToString(); };

            var confirm = new Button { Content = "删除实例", Variant = ButtonVariant.Primary };
            AutomationProperties.SetAutomationId(confirm, "ConfirmButton");
            confirm.Click += delegate
            {
                Modal.Confirm(this, "删除确认", "确定要删除这条记录吗？", delegate
                {
                    _result.Text = "ok";
                }, delegate { });
            };

            _result = new TextBlock { Text = "idle" };
            AutomationProperties.SetAutomationId(_result, "ResultText");

            var stack = new StackPanel { Margin = new Thickness(24) };
            stack.Children.Add(status);
            stack.Children.Add(new Border { Height = 8 });
            stack.Children.Add(_statusValue);
            stack.Children.Add(new Border { Height = 16 });
            stack.Children.Add(confirm);
            stack.Children.Add(new Border { Height = 16 });
            stack.Children.Add(_result);

            var rows = new List<DemoRow>();
            for (int i = 0; i < 5; i++) rows.Add(new DemoRow { Name = "row" + i });

            var table = new Antd.Wpf.Controls.Table
            {
                Width = 420, Height = 130, ItemsSource = rows, IsEditable = true, PageSize = 2, PageIndex = 1
            };
            table.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
            AutomationProperties.SetAutomationId(table, "DemoTable");

            var sortInfo = new TextBlock { Text = "sort:none" };
            AutomationProperties.SetAutomationId(sortInfo, "SortInfo");
            table.Sorting += delegate(object s, DataGridSortingEventArgs e) { sortInfo.Text = "sort:" + e.Column.Header; };

            var rowInfo = new TextBlock { Text = "page:1:2" };
            AutomationProperties.SetAutomationId(rowInfo, "RowInfo");

            var pager = new Antd.Wpf.Controls.Pagination { Total = 5, PageSize = 2, Current = 1 };
            AutomationProperties.SetAutomationId(pager, "DemoPager");
            pager.PageChanged += delegate
            {
                table.PageIndex = pager.Current;
                rowInfo.Text = "page:" + pager.Current + ":" + table.Items.Count;
            };

            stack.Children.Add(new Border { Height = 12 });
            stack.Children.Add(table);
            stack.Children.Add(sortInfo);
            stack.Children.Add(rowInfo);
            stack.Children.Add(pager);

            Content = stack;
        }
    }

    internal sealed class DemoRow
    {
        public string Name { get; set; }
    }
}
