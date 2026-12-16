using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using Antd.Wpf.Controls;
using Antd.Wpf.Theme;
using Button = Antd.Wpf.Controls.Button;
using DatePicker = Antd.Wpf.Controls.DatePicker;
using Dropdown = Antd.Wpf.Controls.Dropdown;
using Input = Antd.Wpf.Controls.Input;
using Select = Antd.Wpf.Controls.Select;
using Tree = Antd.Wpf.Controls.Tree;
using TreeItem = Antd.Wpf.Controls.TreeItem;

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

        public HostWindow()
        {
            Title = "Antd Ui Host";

            // The window's bottom edge sits on the work area's bottom edge: the edge fields then
            // have only the window chrome below them, so their panels must flip above the field.
            Rect work = SystemParameters.WorkArea;
            Width = Math.Min(920, Math.Max(640, work.Width - 40));
            Height = Math.Min(640, Math.Max(420, work.Height - 20));
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = work.Left + Math.Max(0, (work.Width - Width) / 2);
            Top = work.Bottom - Height;

            // ------------------------------------------------------------ left: existing targets

            var status = new Select { Width = 240, Placeholder = "请选择状态" };
            status.Items.Add("运行中");
            status.Items.Add("已停止");
            AutomationProperties.SetAutomationId(status, "StatusSelect");

            var statusValue = new TextBlock { Text = "none" };
            AutomationProperties.SetAutomationId(statusValue, "StatusValue");
            status.SelectionChanged += delegate
            {
                statusValue.Text = status.SelectedItem == null ? "none" : status.SelectedItem.ToString();
            };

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
            table.Sorting += delegate(object s, DataGridSortingEventArgs e)
            {
                sortInfo.Text = "sort:" + e.Column.Header;
            };

            var rowInfo = new TextBlock { Text = "page:1:2" };
            AutomationProperties.SetAutomationId(rowInfo, "RowInfo");

            var pager = new Antd.Wpf.Controls.Pagination { Total = 5, PageSize = 2, Current = 1 };
            AutomationProperties.SetAutomationId(pager, "DemoPager");
            pager.PageChanged += delegate
            {
                table.PageIndex = pager.Current;
                rowInfo.Text = "page:" + pager.Current + ":" + table.Items.Count;
            };

            var left = new StackPanel { Margin = new Thickness(20, 16, 8, 8) };
            left.Children.Add(status);
            left.Children.Add(new Border { Height = 8 });
            left.Children.Add(statusValue);
            left.Children.Add(new Border { Height = 16 });
            left.Children.Add(confirm);
            left.Children.Add(new Border { Height = 16 });
            left.Children.Add(_result);
            left.Children.Add(new Border { Height = 12 });
            left.Children.Add(table);
            left.Children.Add(sortInfo);
            left.Children.Add(rowInfo);
            left.Children.Add(pager);

            // ------------------------------------------- right top: keyboard + async tree targets

            var keyResult = new TextBlock { Text = "key-idle" };
            AutomationProperties.SetAutomationId(keyResult, "KeyResult");

            var keyForm = new Form { Width = 320, Layout = FormLayout.Horizontal, LabelWidth = 64 };
            var keyInput = new Input { Width = 220 };
            AutomationProperties.SetAutomationId(keyInput, "KeyInput");
            var keyNote = new Input { Width = 220 };
            AutomationProperties.SetAutomationId(keyNote, "KeyNote");
            keyForm.Children.Add(new FormItem { Label = "名称", Content = keyInput });
            keyForm.Children.Add(new FormItem { Label = "备注", Content = keyNote });

            var keyModalButton = new Button
            {
                Content = "键盘确认", Width = 160, HorizontalAlignment = HorizontalAlignment.Left
            };
            AutomationProperties.SetAutomationId(keyModalButton, "KeyModalButton");
            keyModalButton.Click += delegate
            {
                Modal.Confirm(this, "键盘确认", "Tab 到确定后回车，Esc 关闭", delegate
                {
                    keyResult.Text = "modal-ok";
                }, delegate
                {
                    keyResult.Text = "modal-cancel";
                });
            };

            var keyDropdown = new Dropdown
            {
                Width = 160,
                HorizontalAlignment = HorizontalAlignment.Left,
                ItemsSource = new[] { "menu-alpha", "menu-beta", "menu-gamma" },
                Content = new Border
                {
                    Background = System.Windows.Media.Brushes.Transparent,
                    Padding = new Thickness(8, 4, 8, 4),
                    Child = new TextBlock { Text = "键盘菜单" }
                }
            };
            AutomationProperties.SetAutomationId(keyDropdown, "KeyDropdown");
            keyDropdown.ItemInvoked += delegate(object sender, RoutedPropertyChangedEventArgs<object> e)
            {
                keyResult.Text = "menu:" + e.NewValue;
            };

            var treeRoot = new TreeItem("root-node") { HasUnloadedChildren = true };
            var hostTree = new Tree { Width = 320, Height = 110, HorizontalAlignment = HorizontalAlignment.Left };
            AutomationProperties.SetAutomationId(hostTree, "HostTree");
            hostTree.LoadChildren = delegate(TreeItem node)
            {
                return System.Threading.Tasks.Task.Factory.StartNew(
                    new Func<IEnumerable<TreeItem>>(delegate
                    {
                        System.Threading.Thread.Sleep(250);
                        return new TreeItem[]
                        {
                            new TreeItem("async-child-1"),
                            new TreeItem("async-child-2")
                        };
                    }));
            };
            hostTree.Items.Add(treeRoot);

            var treeInfo = new TextBlock { Text = "tree:idle" };
            AutomationProperties.SetAutomationId(treeInfo, "TreeInfo");
            hostTree.SelectedItemChanged += delegate(object sender, RoutedPropertyChangedEventArgs<object> e)
            {
                var node = e.NewValue as TreeItem;
                if (node != null) treeInfo.Text = "node:" + node.Header;
            };

            var extras = new StackPanel();
            extras.Children.Add(keyForm);
            extras.Children.Add(new Border { Height = 6 });
            extras.Children.Add(keyModalButton);
            extras.Children.Add(new Border { Height = 6 });
            extras.Children.Add(keyDropdown);
            extras.Children.Add(new Border { Height = 4 });
            extras.Children.Add(keyResult);
            extras.Children.Add(new Border { Height = 10 });
            extras.Children.Add(hostTree);
            extras.Children.Add(treeInfo);

            // ------------------------------------------- right bottom: edge-flip targets

            var edgeItems = new List<string>();
            for (int i = 1; i <= 8; i++) edgeItems.Add("edge-item-" + i);

            var edgeSelect = new Select { Width = 300, ItemsSource = edgeItems };
            AutomationProperties.SetAutomationId(edgeSelect, "EdgeSelect");
            var edgeSelectValue = new TextBlock { Text = "none" };
            AutomationProperties.SetAutomationId(edgeSelectValue, "EdgeSelectValue");
            edgeSelect.SelectionChanged += delegate
            {
                edgeSelectValue.Text = edgeSelect.SelectedItem == null ? "none" : edgeSelect.SelectedItem.ToString();
            };

            var edgeDate = new DatePicker { Width = 300 };
            AutomationProperties.SetAutomationId(edgeDate, "EdgeDatePicker");
            var edgeDateValue = new TextBlock { Text = "none" };
            AutomationProperties.SetAutomationId(edgeDateValue, "EdgeDateValue");
            edgeDateValue.SetBinding(TextBlock.TextProperty, new Binding("SelectedDate")
            {
                Source = edgeDate,
                StringFormat = "yyyy-MM-dd",
                TargetNullValue = "none"
            });

            var edgeStack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 10)
            };
            edgeStack.Children.Add(edgeSelect);
            edgeStack.Children.Add(new Border { Height = 6 });
            edgeStack.Children.Add(edgeSelectValue);
            edgeStack.Children.Add(new Border { Height = 8 });
            edgeStack.Children.Add(edgeDate);
            edgeStack.Children.Add(new Border { Height = 4 });
            edgeStack.Children.Add(edgeDateValue);

            var right = new Grid();
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            right.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(extras, 0);
            right.Children.Add(extras);
            Grid.SetRow(edgeStack, 1);
            right.Children.Add(edgeStack);

            // ------------------------------------------------------------ assemble

            var root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(left, 0);
            root.Children.Add(left);
            Grid.SetColumn(right, 1);
            root.Children.Add(right);

            Content = root;
        }
    }

    internal sealed class DemoRow
    {
        public string Name { get; set; }
    }
}
