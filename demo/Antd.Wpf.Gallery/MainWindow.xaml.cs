using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Gallery
{
    public partial class MainWindow : Window
    {
        private static readonly string[] SwatchTokens =
        {
            "colorPrimary", "colorPrimaryHover", "colorPrimaryActive", "colorPrimaryBg", "colorPrimaryBorder",
            "colorSuccess", "colorWarning", "colorError", "colorInfo",
            "colorText", "colorTextSecondary", "colorTextTertiary", "colorTextQuaternary",
            "colorBgContainer", "colorBgLayout", "colorBgElevated",
            "colorBorder", "colorBorderSecondary", "colorFillTertiary"
        };

        private static readonly string[] CategoryOrder =
        {
            "通用 · General",
            "数据录入 · Data Entry",
            "数据展示 · Data Display",
            "导航 · Navigation",
            "反馈 · Feedback",
            "布局 · Layout",
            "主题 · Theme"
        };

        private readonly List<GallerySection> _sections = new List<GallerySection>();
        private GallerySection _activeSection;
        private bool _isInitializing = true;

        public MainWindow()
        {
            InitializeComponent();

            RangeSegmented.ItemsSource = new[] { "Daily", "Weekly", "Monthly" };
            RangeSegmented.SelectedIndex = 0;

            TierFilter.ItemsSource = new[] { "全部", "T1", "T2", "T3" };
            TierFilter.SelectedIndex = 0;

            DemoSingleSelect2.ItemsSource = new[] { "WPF", "Ant Design", "WinUI 3", "Avalonia", ".NET 8", ".NET 4.8" };
            DemoSingleSelect2.SelectedItem = "Ant Design";

            DemoMultiSelect2.ItemsSource = new[] { "WPF", "Ant Design", "MVVM", "ThemeScope", "Zero-Deps", "net48", "net8" };
            DemoMultiSelect2.SelectedItems.Add("WPF");
            DemoMultiSelect2.SelectedItems.Add("Ant Design");

            DemoTimePicker.SelectedTime = new TimeSpan(9, 30, 0);
            DemoColorPicker.SelectedColor = Color.FromRgb(0x16, 0x77, 0xFF);
            DemoMentions.ItemsSource = new[]
            {
                "Alice Chen", "Bob Li", "Carol Wang", "David Zhao", "Eve Sun"
            };

            DemoUpload.Files.Add(new Antd.Wpf.Controls.UploadFile { Name = "token-audit.png", Size = 184320, Status = Antd.Wpf.Controls.AntdUploadStatus.Done });
            DemoUpload.Files.Add(new Antd.Wpf.Controls.UploadFile { Name = "spec.pdf", Size = 2400000, Status = Antd.Wpf.Controls.AntdUploadStatus.Uploading, Progress = 0.4 });

            DemoTransfer.ItemsSource = new[]
            {
                new Antd.Wpf.Controls.TransferItem("1", "Colour"),
                new Antd.Wpf.Controls.TransferItem("2", "Typography"),
                new Antd.Wpf.Controls.TransferItem("3", "Spacing"),
                new Antd.Wpf.Controls.TransferItem("4", "Motion"),
                new Antd.Wpf.Controls.TransferItem("5", "Iconography")
            };

            BuildDemoTree();
            DemoList.ItemsSource = new[]
            {
                new ListRow { Name = "Button", Role = "General", Status = "Tier 1" },
                new ListRow { Name = "Select", Role = "Data entry", Status = "Tier 1" },
                new ListRow { Name = "Table", Role = "Data display", Status = "Tier 1" }
            };

            DemoDropdown.ItemsSource = new[] { "Duplicate", "Export tokens", "Delete" };
            DemoDropdown.ItemInvoked += (s2, e2) => Console.WriteLine("dropdown action: " + e2.NewValue);

            BuildDemoBreadcrumbAndDescriptions();
            BuildDemoNavigation();
            BuildDemoTable();
            BuildDemoSelectors();

            FrameworkAuto.ItemsSource = new[]
            {
                "WPF", "WinUI 3", "Avalonia", "MAUI", "Uno Platform", "Avalonia XPF"
            };
            FrameworkAuto.Text = string.Empty;

            DemoCalendar.SelectedDate = DateTime.Today;
            DemoDatePicker.SelectedDate = DateTime.Today.AddDays(3);

            FrameworkSelect.ItemsSource = new[] { "WPF", "Avalonia", "WinUI", "MAUI" };
            FrameworkSelect.SelectedIndex = 0;

            RegisterSections();
            DecorateSectionCards();
            BuildSidebarNav();
            _isInitializing = false;
            ApplySectionFilter();

            Loaded += delegate { RefreshTokens(); RefreshChromeVisuals(); };
            ThemeManager.Current.ThemeChanged += OnThemeChanged;
            Closed += delegate { ThemeManager.Current.ThemeChanged -= OnThemeChanged; };
        }

        // ---------------------------------------------------------------- sections & sidebar

        private void RegisterSections()
        {
            var metadata = new Dictionary<string, GallerySection>(StringComparer.OrdinalIgnoreCase)
            {
                { "Button", new GallerySection { Key = "button", Title = "Button", Category = "通用 · General", Tier = ComponentTier.Tier1, Keywords = "按钮 button primary danger loading" } },
                { "Input", new GallerySection { Key = "input", Title = "Input & PasswordInput", Category = "数据录入 · Data Entry", Tier = ComponentTier.Tier1, Keywords = "输入框 密码 input password showcount addon 字数统计" } },
                { "Select (2.0 MVVM & Multi-Select)", new GallerySection { Key = "select2", Title = "Select (2.0)", Category = "数据录入 · Data Entry", Tier = ComponentTier.Tier1, Keywords = "下拉 选择 多选 select mvvm search tag 勾选" } },
                { "Space & Divider", new GallerySection { Key = "space", Title = "Space & Divider", Category = "布局 · Layout", Tier = ComponentTier.Tier2, Keywords = "间距 分割线 space divider" } },
                { "Tag, Badge, Avatar, Statistic", new GallerySection { Key = "display", Title = "Tag, Badge, Avatar, Statistic", Category = "数据展示 · Data Display", Tier = ComponentTier.Tier2, Keywords = "标签 徽标 头像 统计 tag badge avatar statistic" } },
                { "Progress, Spin, Skeleton, Empty, Segmented", new GallerySection { Key = "loading", Title = "Progress, Spin, Skeleton, Empty", Category = "反馈 · Feedback", Tier = ComponentTier.Tier2, Keywords = "进度 加载 骨架 空状态 分段 progress spin skeleton empty segmented" } },
                { "Typography", new GallerySection { Key = "typography", Title = "Typography", Category = "通用 · General", Tier = ComponentTier.Tier2, Keywords = "排版 标题 文本 段落 链接 typography text title paragraph link" } },
                { "Layout, Grid and Flex", new GallerySection { Key = "layout", Title = "Layout, Grid & Flex", Category = "布局 · Layout", Tier = ComponentTier.Tier2, Keywords = "布局 栅格 弹性 layout sider header footer row col flex" } },
                { "Form controls", new GallerySection { Key = "form", Title = "Form & Field Controls", Category = "数据录入 · Data Entry", Tier = ComponentTier.Tier1, Keywords = "表单 校验 form formitem inputnumber checkbox radio switch rate slider select validation" } },
                { "AutoComplete & Calendar", new GallerySection { Key = "autocomplete", Title = "AutoComplete, DatePicker & Calendar", Category = "数据录入 · Data Entry", Tier = ComponentTier.Tier1, Keywords = "自动完成 日期 日历 autocomplete datepicker calendar range month", BoundaryNote = "边界说明：DatePicker（单日/双月区间/月视图）为 Tier 1 生产核心；周/季/年视图暂未实现，Calendar 为 Tier 3 基础月视图。" } },
                { "Splitter, Affix, BorderBeam", new GallerySection { Key = "splitter", Title = "Splitter, Affix & BorderBeam", Category = "布局 · Layout", Tier = ComponentTier.Tier3, Keywords = "分割 固钉 边框光效 splitter affix borderbeam watermark floatbutton", BoundaryNote = "边界说明：提供基础拖拽分割、滚动固钉与光效装饰；复杂嵌套与响应式断点暂未实现，详见 docs/progress.md。" } },
                { "Tree", new GallerySection { Key = "tree", Title = "Tree", Category = "数据展示 · Data Display", Tier = ComponentTier.Tier1, Keywords = "树 树形 异步 tree checkable loadchildren" } },
                { "TimePicker & Mentions", new GallerySection { Key = "time", Title = "TimePicker, ColorPicker & Mentions", Category = "数据录入 · Data Entry", Tier = ComponentTier.Tier1, Keywords = "时间 颜色 提及 timepicker colorpicker mentions", BoundaryNote = "边界说明：TimePicker 为 Tier 1 生产核心；ColorPicker（暂不含透明度/渐变色板）与 Mentions（暂不含富文本前缀）为 Tier 3 基础可用。" } },
                { "Upload & Transfer", new GallerySection { Key = "upload", Title = "Upload & Transfer", Category = "数据录入 · Data Entry", Tier = ComponentTier.Tier2, Keywords = "上传 穿梭框 upload transfer queue" } },
                { "Table", new GallerySection { Key = "table", Title = "Table", Category = "数据展示 · Data Display", Tier = ComponentTier.Tier1, Keywords = "表格 排序 分页 编辑 树形 固定列 table sort page editable frozen" } },
                { "TreeSelect & Cascader", new GallerySection { Key = "treeselect", Title = "TreeSelect & Cascader", Category = "数据录入 · Data Entry", Tier = ComponentTier.Tier2, Keywords = "树选择 级联 treeselect cascader" } },
                { "Tabs, Card, Collapse, List", new GallerySection { Key = "tabs", Title = "Tabs, Card, Collapse & List", Category = "数据展示 · Data Display", Tier = ComponentTier.Tier1, Keywords = "标签页 卡片 折叠 列表 tabs card collapse list closable" } },
                { "Tooltip, Popover, Dropdown", new GallerySection { Key = "overlays", Title = "Tooltip, Popover & Dropdown", Category = "导航 · Navigation", Tier = ComponentTier.Tier1, Keywords = "提示 气泡 下拉菜单 tooltip popover dropdown" } },
                { "Breadcrumb, Descriptions, Timeline", new GallerySection { Key = "breadcrumb", Title = "Breadcrumb, Descriptions, Steps", Category = "数据展示 · Data Display", Tier = ComponentTier.Tier2, Keywords = "面包屑 描述 时间轴 步骤 breadcrumb descriptions timeline steps" } },
                { "Masonry", new GallerySection { Key = "masonry", Title = "Masonry", Category = "布局 · Layout", Tier = ComponentTier.Tier3, Keywords = "瀑布流 masonry layout", BoundaryNote = "边界说明：支持按最短列静态排布；动态重排动画与响应式列数切换暂未实现。" } },
                { "Pagination, Carousel, QRCode, Menu", new GallerySection { Key = "navigation", Title = "Pagination, Menu, Carousel & QRCode", Category = "导航 · Navigation", Tier = ComponentTier.Tier1, Keywords = "分页 菜单 轮播 二维码 pagination menu carousel qrcode collapsed", BoundaryNote = "边界说明：Pagination（含页大小/快速跳转）与 Menu（含折叠与水平浮层）为 Tier 1；Carousel 与 QRCode（版本 1-10 字节模式，无 Logo）为 Tier 3。" } },
                { "Anchor, Image, Tour", new GallerySection { Key = "media", Title = "Anchor, Image & Tour", Category = "数据展示 · Data Display", Tier = ComponentTier.Tier3, Keywords = "锚点 图片 漫游 anchor image tour preview", BoundaryNote = "边界说明：支持基础滚动高亮、点击预览与步骤引导；Image 旋转/缩放/多图切换与 Tour 12 方向自适应暂未实现。" } },
                { "Feedback", new GallerySection { Key = "feedback", Title = "Alert, Modal, Drawer, Message", Category = "反馈 · Feedback", Tier = ComponentTier.Tier1, Keywords = "反馈 警告 结果 弹窗 抽屉 确认 消息 通知 alert result modal drawer popconfirm message notification" } },
                { "ThemeScope", new GallerySection { Key = "themescope", Title = "ThemeScope (子树主题)", Category = "主题 · Theme", Tier = ComponentTier.Tier1, Keywords = "主题 作用域 暗黑 themescope dark light subtree" } },
                { "Design tokens", new GallerySection { Key = "tokens", Title = "Design Tokens (536)", Category = "主题 · Theme", Tier = ComponentTier.Tier1, Keywords = "设计令牌 颜色 token palette seed alias" } }
            };

            _sections.Clear();
            foreach (UIElement child in CardsStack.Children)
            {
                var card = child as Border;
                if (card == null || ReferenceEquals(card, FocusBanner) || ReferenceEquals(card, EmptyFilterCard)) continue;

                var stack = card.Child as StackPanel;
                if (stack == null || stack.Children.Count == 0) continue;

                var titleBlock = stack.Children[0] as TextBlock;
                if (titleBlock == null) continue;

                GallerySection info;
                if (!metadata.TryGetValue(titleBlock.Text, out info))
                {
                    info = new GallerySection
                    {
                        Key = titleBlock.Text,
                        Title = titleBlock.Text,
                        Category = "通用 · General",
                        Tier = ComponentTier.Tier2,
                        Keywords = titleBlock.Text
                    };
                }

                info.Card = card;
                _sections.Add(info);
            }
        }

        private void DecorateSectionCards()
        {
            foreach (GallerySection section in _sections)
            {
                var stack = section.Card.Child as StackPanel;
                if (stack == null || stack.Children.Count == 0) continue;

                var titleBlock = stack.Children[0] as TextBlock;
                if (titleBlock == null) continue;

                stack.Children.RemoveAt(0);
                var header = new DockPanel { LastChildFill = false };
                DockPanel.SetDock(titleBlock, Dock.Left);
                titleBlock.VerticalAlignment = VerticalAlignment.Center;
                header.Children.Add(titleBlock);

                var badge = new Antd.Wpf.Controls.Tag
                {
                    Color = GallerySection.TierTagColor(section.Tier),
                    Content = GallerySection.TierBadgeLabel(section.Tier),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(badge, Dock.Right);
                header.Children.Add(badge);

                stack.Children.Insert(0, header);

                if (!string.IsNullOrEmpty(section.BoundaryNote))
                {
                    var noteText = new TextBlock
                    {
                        FontSize = 12,
                        TextWrapping = TextWrapping.Wrap,
                        Text = section.BoundaryNote
                    };
                    var noteHost = new Border
                    {
                        Margin = new Thickness(0, 0, 0, 14),
                        Padding = new Thickness(12, 7, 12, 7),
                        CornerRadius = new CornerRadius(6),
                        BorderThickness = new Thickness(1),
                        Child = noteText
                    };
                    section.BoundaryText = noteText;
                    section.BoundaryHost = noteHost;

                    int insertAt = stack.Children.Count >= 2 ? 2 : 1;
                    stack.Children.Insert(insertAt, noteHost);
                }
            }
        }

        private void BuildSidebarNav()
        {
            NavListPanel.Children.Clear();
            ThemeSnapshot snapshot = ThemeManager.Current.Snapshot;
            int tierFilter = TierFilter != null ? TierFilter.SelectedIndex : 0;
            string query = NavSearchBox != null ? NavSearchBox.Text : string.Empty;

            foreach (string category in CategoryOrder)
            {
                var matching = new List<GallerySection>();
                foreach (GallerySection s in _sections)
                {
                    if (string.Equals(s.Category, category, StringComparison.Ordinal) && s.Matches(tierFilter, query))
                    {
                        matching.Add(s);
                    }
                }

                if (matching.Count == 0) continue;

                NavListPanel.Children.Add(new TextBlock
                {
                    Margin = new Thickness(8, 12, 8, 4),
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = snapshot.Brush("colorTextTertiary"),
                    Text = category
                });

                foreach (GallerySection section in matching)
                {
                    GallerySection captured = section;
                    var accent = new Border
                    {
                        Width = 3,
                        Height = 14,
                        CornerRadius = new CornerRadius(2),
                        Margin = new Thickness(0, 0, 8, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        Background = Brushes.Transparent
                    };

                    var titleText = new TextBlock
                    {
                        Text = section.Title,
                        FontSize = 13,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = snapshot.Brush("colorText")
                    };

                    var pill = new Antd.Wpf.Controls.Tag
                    {
                        Color = GallerySection.TierTagColor(section.Tier),
                        Content = GallerySection.TierShortLabel(section.Tier),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(6, 0, 0, 0)
                    };

                    var rowGrid = new Grid();
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    Grid.SetColumn(accent, 0);
                    Grid.SetColumn(titleText, 1);
                    Grid.SetColumn(pill, 2);
                    rowGrid.Children.Add(accent);
                    rowGrid.Children.Add(titleText);
                    rowGrid.Children.Add(pill);

                    var row = new Border
                    {
                        Margin = new Thickness(0, 1, 0, 1),
                        Padding = new Thickness(8, 6, 8, 6),
                        CornerRadius = new CornerRadius(6),
                        Background = Brushes.Transparent,
                        Cursor = Cursors.Hand,
                        Child = rowGrid
                    };

                    section.NavRow = row;
                    section.NavAccent = accent;
                    section.NavTitle = titleText;

                    row.MouseEnter += delegate
                    {
                        if (!ReferenceEquals(_activeSection, captured))
                        {
                            row.Background = ThemeManager.Current.Snapshot.Brush("controlItemBgHover");
                        }
                    };
                    row.MouseLeave += delegate
                    {
                        if (!ReferenceEquals(_activeSection, captured))
                        {
                            row.Background = Brushes.Transparent;
                        }
                    };
                    row.MouseLeftButtonUp += delegate
                    {
                        SelectSection(captured);
                    };

                    NavListPanel.Children.Add(row);
                }
            }

            RefreshChromeVisuals();
        }

        private void SelectSection(GallerySection section)
        {
            _activeSection = section;

            if (FocusModeToggle != null && FocusModeToggle.IsChecked == true)
            {
                ApplySectionFilter();
                ContentScroller.ScrollToTop();
            }
            else if (section != null && section.Card != null)
            {
                section.Card.BringIntoView();
            }

            RefreshChromeVisuals();
        }

        private void ApplySectionFilter()
        {
            if (_isInitializing) return;

            int tierFilter = TierFilter != null ? TierFilter.SelectedIndex : 0;
            string query = NavSearchBox != null ? NavSearchBox.Text : string.Empty;
            bool focusOnly = FocusModeToggle != null && FocusModeToggle.IsChecked == true;

            if (focusOnly && (_activeSection == null || !_activeSection.Matches(tierFilter, query)))
            {
                _activeSection = null;
                foreach (GallerySection s in _sections)
                {
                    if (s.Matches(tierFilter, query))
                    {
                        _activeSection = s;
                        break;
                    }
                }
            }

            int matched = 0;
            foreach (GallerySection section in _sections)
            {
                bool matches = section.Matches(tierFilter, query);
                if (matches) matched++;

                bool show = matches && (!focusOnly || ReferenceEquals(section, _activeSection));
                section.Card.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            }

            if (FocusBanner != null)
            {
                bool showBanner = focusOnly && _activeSection != null && matched > 0;
                FocusBanner.Visibility = showBanner ? Visibility.Visible : Visibility.Collapsed;
                if (showBanner && FocusBannerText != null)
                {
                    FocusBannerText.Text = string.Format("单卡聚焦：{0}（{1}）",
                        _activeSection.Title, GallerySection.TierBadgeLabel(_activeSection.Tier));
                }
            }

            if (EmptyFilterCard != null)
            {
                EmptyFilterCard.Visibility = matched == 0 ? Visibility.Visible : Visibility.Collapsed;
            }

            if (FilterSummaryText != null)
            {
                FilterSummaryText.Text = string.Format("显示 {0} / {1} 组", matched, _sections.Count);
            }

            BuildSidebarNav();
        }

        private void RefreshChromeVisuals()
        {
            ThemeSnapshot snapshot = ThemeManager.Current.Snapshot;
            Brush activeBg = snapshot.Brush("controlItemBgActive");
            Brush primary = snapshot.Brush("colorPrimary");
            Brush textBrush = snapshot.Brush("colorText");
            Brush noteBg = snapshot.Brush("colorFillAlter");
            Brush noteBorder = snapshot.Brush("colorBorderSecondary");
            Brush noteFg = snapshot.Brush("colorTextSecondary");

            foreach (GallerySection section in _sections)
            {
                if (section.NavRow != null)
                {
                    bool active = ReferenceEquals(section, _activeSection);
                    section.NavRow.Background = active ? activeBg : Brushes.Transparent;
                    if (section.NavAccent != null) section.NavAccent.Background = active ? primary : Brushes.Transparent;
                    if (section.NavTitle != null)
                    {
                        section.NavTitle.Foreground = active ? primary : textBrush;
                        section.NavTitle.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
                    }
                }

                if (section.BoundaryHost != null)
                {
                    section.BoundaryHost.Background = noteBg;
                    section.BoundaryHost.BorderBrush = noteBorder;
                }
                if (section.BoundaryText != null)
                {
                    section.BoundaryText.Foreground = noteFg;
                }
            }
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            ApplySectionFilter();
        }

        private void OnTierFilterChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplySectionFilter();
        }

        private void OnFocusModeToggled(object sender, RoutedEventArgs e)
        {
            ApplySectionFilter();
        }

        private void OnExitFocusMode(object sender, RoutedEventArgs e)
        {
            if (FocusModeToggle != null) FocusModeToggle.IsChecked = false;
        }

        private void OnClearFilters(object sender, RoutedEventArgs e)
        {
            if (NavSearchBox != null) NavSearchBox.Text = string.Empty;
            if (TierFilter != null) TierFilter.SelectedIndex = 0;
            if (FocusModeToggle != null) FocusModeToggle.IsChecked = false;
            ApplySectionFilter();
        }

        private void ToggleTierFromLegend(int tierIndex)
        {
            if (TierFilter == null) return;
            TierFilter.SelectedIndex = TierFilter.SelectedIndex == tierIndex ? 0 : tierIndex;
        }

        private void OnLegendTier1Click(object sender, MouseButtonEventArgs e) { ToggleTierFromLegend(1); }
        private void OnLegendTier2Click(object sender, MouseButtonEventArgs e) { ToggleTierFromLegend(2); }
        private void OnLegendTier3Click(object sender, MouseButtonEventArgs e) { ToggleTierFromLegend(3); }

        private void OnSeedSwatchClick(object sender, MouseButtonEventArgs e)
        {
            var swatch = sender as FrameworkElement;
            string hex = swatch != null ? swatch.Tag as string : null;
            if (string.IsNullOrEmpty(hex)) return;

            AntdColor parsed = AntdColor.Parse(hex);
            ThemeManager.Current.UpdateSeed(s => s.ColorPrimary = parsed);
        }

        private void OnToggleCompact(object sender, RoutedEventArgs e)
        {
            ThemeConfig current = ThemeManager.Current.Config;
            ThemeAlgorithm next = (current.Algorithm & ThemeAlgorithm.Compact) != 0
                ? (current.Algorithm & ~ThemeAlgorithm.Compact)
                : (current.Algorithm | ThemeAlgorithm.Compact);
            ThemeConfig updated = current.Clone(); updated.Algorithm = next; ThemeManager.Current.Apply(updated);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            RefreshTokens();
            UpdateThemeButtons();
            BuildSidebarNav();
        }

        public sealed class ListRow
        {
            public string Name { get; set; }
            public string Role { get; set; }
            public string Status { get; set; }
        }

        public sealed class TableRow
        {
            public string Name { get; set; }
            public string Role { get; set; }
            public string Status { get; set; }
            public string Updated { get; set; }
        }

        private void BuildDemoNavigation()
        {
            var design = new Antd.Wpf.Controls.MenuNode { Header = "Design" };
            design.Items.Add(new Antd.Wpf.Controls.MenuNode { Header = "Colour" });
            design.Items.Add(new Antd.Wpf.Controls.MenuNode { Header = "Typography" });
            design.IsExpanded = true;

            var components = new Antd.Wpf.Controls.MenuNode { Header = "Components" };
            components.Items.Add(new Antd.Wpf.Controls.MenuNode { Header = "Button" });
            components.Items.Add(new Antd.Wpf.Controls.MenuNode { Header = "Table" });

            DemoMenu.Items.Add(design);
            DemoMenu.Items.Add(components);
            DemoMenu.Items.Add(new Antd.Wpf.Controls.MenuNode { Header = "Changelog" });

            DemoAnchor.Items.Add(new Antd.Wpf.Controls.AnchorLink { Content = "Section one", Target = SectionOne });
            DemoAnchor.Items.Add(new Antd.Wpf.Controls.AnchorLink { Content = "Section two", Target = SectionTwo });
            DemoAnchor.Items.Add(new Antd.Wpf.Controls.AnchorLink { Content = "Section three", Target = SectionThree });
            DemoAnchor.ScrollTarget = DemoAnchorScroll;

            var brush = new LinearGradientBrush(
                Color.FromRgb(0x16, 0x77, 0xFF),
                Color.FromRgb(0x8A, 0x54, 0xFF), 45);
            brush.Freeze();

            var drawing = new DrawingGroup();
            drawing.Children.Add(new GeometryDrawing(
                brush, null, new RectangleGeometry(new Rect(0, 0, 640, 280))));
            drawing.Children.Add(new GeometryDrawing(
                Brushes.White, null,
                new RectangleGeometry(new Rect(40, 40, 120, 12))));

            var image = new DrawingImage(drawing);
            image.Freeze();
            DemoImage.Source = image;

            DemoTour.Steps.Add(new Antd.Wpf.Controls.TourStep
            {
                Target = DemoTourStart,
                Title = "Step one",
                Description = "The card dims everything except this button while the tour runs."
            });
            DemoTour.Steps.Add(new Antd.Wpf.Controls.TourStep
            {
                Target = DemoPagination,
                Title = "Step two",
                Description = "Next moves the spotlight to another control."
            });
            DemoTourStart.Click += delegate { DemoTour.Open(); };
        }

        private void BuildDemoBreadcrumbAndDescriptions()
        {
            DemoBreadcrumb.Items.Add(new Antd.Wpf.Controls.BreadcrumbItem { Content = "Home" });
            DemoBreadcrumb.Items.Add(new Antd.Wpf.Controls.BreadcrumbItem { Content = "Components" });
            DemoBreadcrumb.Items.Add(new Antd.Wpf.Controls.BreadcrumbItem { Content = "Breadcrumb" });

            DemoDescriptions.Items.Add(new Antd.Wpf.Controls.DescriptionsItem { Label = "Product", Content = "Antd.Wpf" });
            DemoDescriptions.Items.Add(new Antd.Wpf.Controls.DescriptionsItem { Label = "Theme", Content = "Antd 6.6.8 Tokens" });
            DemoDescriptions.Items.Add(new Antd.Wpf.Controls.DescriptionsItem { Label = "Version", Content = "2.0.0" });
            DemoDescriptions.Items.Add(new Antd.Wpf.Controls.DescriptionsItem
            {
                Label = "Description",
                Span = 3,
                Content = "A zero-dependency token engine drives every brush, size and radius across net48 and net8."
            });

            DemoTimeline.Items.Add(new Antd.Wpf.Controls.TimelineItem { Content = "536 design tokens verified" });
            DemoTimeline.Items.Add(new Antd.Wpf.Controls.TimelineItem { Content = "Tier 1 core hardened (v2.0.0)", DotBrush = ThemeManager.Current.Snapshot.Brush("colorSuccess") });
            DemoTimeline.Items.Add(new Antd.Wpf.Controls.TimelineItem { Content = "Dual-TFM + FlaUI gates green" });

            DemoSteps.Items.Add(new Antd.Wpf.Controls.StepsItem { Title = "Design", Description = "536 Tokens" });
            DemoSteps.Items.Add(new Antd.Wpf.Controls.StepsItem { Title = "Build", Description = "75 Components" });
            DemoSteps.Items.Add(new Antd.Wpf.Controls.StepsItem { Title = "Ship", Description = "Tier 1 Ready" });
        }

        private void BuildDemoTable()
        {
            DemoTable.ItemsSource = new[]
            {
                new TableRow { Name = "Button", Role = "General", Status = "Tier 1", Updated = "2.0.0" },
                new TableRow { Name = "Select", Role = "Data entry", Status = "Tier 1", Updated = "2.0.0" },
                new TableRow { Name = "PasswordInput", Role = "Data entry", Status = "Tier 1", Updated = "2.0.0" },
                new TableRow { Name = "DatePicker", Role = "Data entry", Status = "Tier 1", Updated = "2.0.0" },
                new TableRow { Name = "Table", Role = "Data display", Status = "Tier 1", Updated = "2.0.0" },
                new TableRow { Name = "Upload", Role = "Data entry", Status = "Tier 2", Updated = "2.0.0" }
            };
        }

        private void BuildDemoSelectors()
        {
            var components = new Antd.Wpf.Controls.TreeItem("Components") { IsExpanded = true };
            var entry = new Antd.Wpf.Controls.TreeItem("Data entry") { IsExpanded = true };
            entry.Children.Add(new Antd.Wpf.Controls.TreeItem("Button"));
            entry.Children.Add(new Antd.Wpf.Controls.TreeItem("Input"));
            components.Children.Add(entry);
            components.Children.Add(new Antd.Wpf.Controls.TreeItem("Table"));
            DemoTreeSelect.ItemsSource = new[] { components };
            DemoTreeSelect.SelectedItem = entry.Children[1];

            var zhejiang = new Antd.Wpf.Controls.CascaderNode("Zhejiang");
            var hangzhou = new Antd.Wpf.Controls.CascaderNode("Hangzhou");
            hangzhou.Children.Add(new Antd.Wpf.Controls.CascaderNode("Xihu"));
            hangzhou.Children.Add(new Antd.Wpf.Controls.CascaderNode("Binjiang"));
            zhejiang.Children.Add(hangzhou);
            var jiangsu = new Antd.Wpf.Controls.CascaderNode("Jiangsu");
            var nanjing = new Antd.Wpf.Controls.CascaderNode("Nanjing");
            nanjing.Children.Add(new Antd.Wpf.Controls.CascaderNode("Xuanwu"));
            jiangsu.Children.Add(nanjing);
            DemoCascader.ItemsSource = new[] { zhejiang, jiangsu };
        }

        private void BuildDemoTree()
        {
            var root = new Antd.Wpf.Controls.TreeItem("Design system") { IsExpanded = true };
            var foundations = new Antd.Wpf.Controls.TreeItem("Foundations") { IsExpanded = true };
            foundations.Children.Add(new Antd.Wpf.Controls.TreeItem("Colour"));
            foundations.Children.Add(new Antd.Wpf.Controls.TreeItem("Typography"));
            foundations.Children.Add(new Antd.Wpf.Controls.TreeItem("Spacing"));

            var components = new Antd.Wpf.Controls.TreeItem("Components") { IsExpanded = true };
            var inputs = new Antd.Wpf.Controls.TreeItem("Data entry") { IsExpanded = true };
            inputs.Children.Add(new Antd.Wpf.Controls.TreeItem("Button"));
            inputs.Children.Add(new Antd.Wpf.Controls.TreeItem("Input"));
            inputs.Children.Add(new Antd.Wpf.Controls.TreeItem("DatePicker"));
            components.Children.Add(inputs);
            components.Children.Add(new Antd.Wpf.Controls.TreeItem("Tree"));
            components.Children.Add(new Antd.Wpf.Controls.TreeItem("Table"));

            root.Children.Add(foundations);
            root.Children.Add(components);
            root.Children.Add(new Antd.Wpf.Controls.TreeItem("Changelog"));

            DemoTree.ItemsSource = new[] { root };
        }

        private void OnSubmitForm(object sender, RoutedEventArgs e)
        {
            DemoForm.Validate();
        }

        private void OnResetForm(object sender, RoutedEventArgs e)
        {
            DemoForm.ResetErrors();
            NameInput.Text = string.Empty;
        }

        private void OnToggleTheme(object sender, RoutedEventArgs e)
        {
            ThemeManager.Current.ToggleDark();
        }

        private void OnResetTheme(object sender, RoutedEventArgs e)
        {
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
        }

        private void UpdateThemeButtons()
        {
            ThemeSnapshot snapshot = ThemeManager.Current.Snapshot;
            if (ThemeButton != null)
            {
                ThemeButton.Content = snapshot.IsDark ? "Light" : "Dark";
            }
            if (CompactButton != null)
            {
                bool compact = (snapshot.Algorithm & ThemeAlgorithm.Compact) != 0;
                CompactButton.Content = compact ? "Standard" : "Compact";
            }
        }

        private void RefreshTokens()
        {
            if (TokensPanel == null) return;

            UpdateThemeButtons();
            TokensPanel.Children.Clear();

            ThemeSnapshot snapshot = ThemeManager.Current.Snapshot;
            AliasToken tokens = snapshot.Tokens;

            var grid = new UniformGrid { Columns = 3 };
            foreach (string name in SwatchTokens)
            {
                grid.Children.Add(BuildSwatch(snapshot, tokens, name));
            }
            TokensPanel.Children.Add(grid);

            TokensPanel.Children.Add(new TextBlock
            {
                Margin = new Thickness(0, 16, 0, 0),
                Foreground = snapshot.Brush("colorTextSecondary"),
                FontSize = 13,
                Text = string.Format(
                    "fontSize {0} · lineHeight {1:0.###} · controlHeight {2} · borderRadius {3} · lineWidth {4} · algorithm {5}",
                    tokens.FontSize, tokens.LineHeight, tokens.ControlHeight, tokens.BorderRadius, tokens.LineWidth,
                    snapshot.Algorithm)
            });
        }

        private static FrameworkElement BuildSwatch(ThemeSnapshot snapshot, AliasToken tokens, string name)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 16, 10) };

            var chip = new Border
            {
                Width = 20,
                Height = 20,
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                BorderBrush = snapshot.Brush("colorBorderSecondary"),
                Background = snapshot.Brush(name),
                VerticalAlignment = VerticalAlignment.Center
            };
            row.Children.Add(chip);

            var text = new StackPanel { Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(new TextBlock
            {
                Text = name,
                FontSize = 12,
                Foreground = snapshot.Brush("colorText")
            });

            AntdColor color = tokens.Color(name);
            text.Children.Add(new TextBlock
            {
                Text = color.Alpha >= 1.0 ? color.ToHex() : color.ToRgbString(),
                FontSize = 11,
                Foreground = snapshot.Brush("colorTextTertiary")
            });

            row.Children.Add(text);
            return row;
        }

        // ---------------------------------------------------------------- feedback demos

        private void OnOpenModal(object sender, RoutedEventArgs e)
        {
            DemoModal.IsOpen = true;
        }

        private void OnOpenDrawer(object sender, RoutedEventArgs e)
        {
            DemoDrawer.IsOpen = true;
        }

        private void OnPopconfirmConfirmed(object sender, EventArgs e)
        {
            Antd.Wpf.Controls.Message.Success("Item deleted");
        }

        private void OnShowMessage(object sender, RoutedEventArgs e)
        {
            Antd.Wpf.Controls.Message.Success("Saved successfully");
        }

        private void OnShowNotification(object sender, RoutedEventArgs e)
        {
            Antd.Wpf.Controls.Notification.Info("Notification title", "A short description line.");
        }
    }
}
