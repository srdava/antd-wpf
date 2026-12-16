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
        private static void CheckDisplayControls()
        {
            var tabs = new Tabs { Width = 520 };
            tabs.Items.Add(new TabsItem { Header = "Overview", Content = "one" });
            tabs.Items.Add(new TabsItem { Header = "Settings", Content = "two" });
            tabs.Items.Add(new TabsItem { Header = "History", Content = "three" });

            var host = new Window
            {
                Width = 600, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { tabs } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("tabs select the first item", tabs.SelectedIndex == 0, tabs.SelectedIndex.ToString());

            var firstTab = tabs.ItemContainerGenerator.ContainerFromIndex(0) as TabsItem;
            Check("tab label is 46 tall", firstTab != null && Math.Abs(firstTab.ActualHeight - 46) < 0.6,
                firstTab == null ? "missing" : firstTab.ActualHeight.ToString("0.#"));
            Check("tabs expose an antd template",
                firstTab != null && firstTab.Template != null, firstTab == null ? "no item" : "ok");

            var ink = firstTab == null ? null : firstTab.Template.FindName("Ink", firstTab) as FrameworkElement;
            Check("active tab shows its ink bar",
                ink != null && ink.Visibility == Visibility.Visible, ink == null ? "missing" : ink.Visibility.ToString());

            tabs.SelectedIndex = 1;
            DoEvents();
            Check("selecting a tab swaps the panel",
                tabs.SelectedIndex == 1 && (ink == null || ink.Visibility != Visibility.Visible),
                tabs.SelectedIndex.ToString());

            var card = new AntdCard { Title = "Card title", Content = "body", Width = 300 };
            var cardHost = new Window
            {
                Width = 420, Height = 240, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { card } }
            };
            cardHost.Show();
            DoEvents();
            cardHost.UpdateLayout();

            Check("card grows a head when titled", card.HasHeader, card.HasHeader.ToString());
            var head = card.Template.FindName("Head", card) as FrameworkElement;
            Check("card head is 56 tall", head != null && Math.Abs(head.ActualHeight - 56) < 0.6,
                head == null ? "missing" : head.ActualHeight.ToString("0.#"));
            Check("card radius is borderRadiusLG", Math.Abs(card.CornerRadius.TopLeft - 8) < 0.01,
                card.CornerRadius.TopLeft.ToString());

            card.Title = null;
            DoEvents();
            Check("card drops the head without a title", !card.HasHeader, card.HasHeader.ToString());
            cardHost.Close();

            var collapse = new Collapse { Width = 420 };
            var opened = new CollapseItem { Header = "First", Content = "body one", IsExpanded = true };
            var closed = new CollapseItem { Header = "Second", Content = "body two" };
            collapse.Items.Add(opened);
            collapse.Items.Add(closed);

            var collapseHost = new Window
            {
                Width = 520, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { collapse } }
            };
            collapseHost.Show();
            DoEvents();
            collapseHost.UpdateLayout();

            Check("collapse opens the panel marked expanded", opened.IsExpanded && !closed.IsExpanded,
                opened.IsExpanded + "/" + closed.IsExpanded);
            Check("collapse drops the divider on the last row", closed.IsLast && !opened.IsLast,
                closed.IsLast + "/" + opened.IsLast);

            var header = opened.Template.FindName("PART_Header", opened) as FrameworkElement;
            Check("collapse header hosts the click target", header != null, header == null ? "missing" : "ok");

            var body = opened.Template.FindName("Body", opened) as FrameworkElement;
            Check("expanded panel shows its body",
                body != null && body.Visibility == Visibility.Visible, body == null ? "missing" : body.Visibility.ToString());

            closed.IsExpanded = true;
            DoEvents();
            Check("panels expand independently by default", opened.IsExpanded && closed.IsExpanded,
                opened.IsExpanded + "/" + closed.IsExpanded);

            collapse.Accordion = true;
            closed.IsExpanded = false;
            closed.IsExpanded = true;
            DoEvents();
            Check("accordion closes the others", !opened.IsExpanded && closed.IsExpanded,
                opened.IsExpanded + "/" + closed.IsExpanded);
            collapseHost.Close();

            var list = new AntdList { Width = 420 };
            list.ItemsSource = new[] { "a", "b", "c" };
            var listHost = new Window
            {
                Width = 520, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { list } }
            };
            listHost.Show();
            DoEvents();
            listHost.UpdateLayout();

            Check("list renders every row", list.Items.Count == 3, list.Items.Count.ToString());
            var firstRow = list.ItemContainerGenerator.ContainerFromIndex(0) as ListItem;
            var lastRow = list.ItemContainerGenerator.ContainerFromIndex(2) as ListItem;
            Check("list marks the last row",
                firstRow != null && lastRow != null && !firstRow.IsLast && lastRow.IsLast,
                (firstRow == null ? "?" : firstRow.IsLast.ToString()) + "/" + (lastRow == null ? "?" : lastRow.IsLast.ToString()));
            listHost.Close();
        }

        private static void CheckDisplayControls2()
        {
            var crumb = new Breadcrumb();
            crumb.Items.Add(new BreadcrumbItem { Content = "Home" });
            crumb.Items.Add(new BreadcrumbItem { Content = "Components" });
            crumb.Items.Add(new BreadcrumbItem { Content = "Card" });

            var descriptions = new Descriptions { Column = 3, Width = 600 };
            descriptions.Items.Add(new DescriptionsItem { Label = "Product", Content = "Antd.Wpf" });
            descriptions.Items.Add(new DescriptionsItem { Label = "Theme", Content = "Default" });
            descriptions.Items.Add(new DescriptionsItem { Label = "Version", Content = "0.3" });
            descriptions.Items.Add(new DescriptionsItem { Label = "Notes", Content = "wide", Span = 3 });

            var timeline = new Timeline();
            timeline.Items.Add(new TimelineItem { Content = "one" });
            timeline.Items.Add(new TimelineItem { Content = "two" });

            var steps = new Steps { Current = 1, Width = 480 };
            steps.Items.Add(new StepsItem { Title = "Design" });
            steps.Items.Add(new StepsItem { Title = "Build" });
            steps.Items.Add(new StepsItem { Title = "Ship" });

            var masonry = new Masonry { Columns = 3, Gutter = 12, Width = 360 };
            for (int i = 0; i < 6; i++)
            {
                masonry.Items.Add(new Border { Height = 40 + i * 10 });
            }

            var host = new Window
            {
                Width = 700, Height = 900, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Top,
                    Children = { crumb, descriptions, timeline, steps, masonry }
                }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var lastCrumb = crumb.ItemContainerGenerator.ContainerFromIndex(2) as BreadcrumbItem;
            var firstCrumb = crumb.ItemContainerGenerator.ContainerFromIndex(0) as BreadcrumbItem;
            Check("breadcrumb marks the current page",
                lastCrumb != null && firstCrumb != null && lastCrumb.IsLast && !firstCrumb.IsLast,
                (lastCrumb == null ? "?" : lastCrumb.IsLast.ToString()));

            var d0 = descriptions.ItemContainerGenerator.ContainerFromIndex(0) as DescriptionsItem;
            var d1 = descriptions.ItemContainerGenerator.ContainerFromIndex(1) as DescriptionsItem;
            var d3 = descriptions.ItemContainerGenerator.ContainerFromIndex(3) as DescriptionsItem;
            Point p0 = d0.TranslatePoint(new Point(0, 0), descriptions);
            Point p1 = d1.TranslatePoint(new Point(0, 0), descriptions);
            Point p3 = d3.TranslatePoint(new Point(0, 0), descriptions);
            Check("descriptions puts one pair per column",
                Math.Abs(p0.Y - p1.Y) < 0.5 && p1.X > p0.X + 100,
                p0.ToString() + " / " + p1.ToString());
            Check("descriptions wraps a full row",
                p3.Y > p0.Y && Math.Abs(p3.X) < 0.5,
                p3.ToString());

            var lastEvent = timeline.ItemContainerGenerator.ContainerFromIndex(1) as TimelineItem;
            Check("timeline drops the rail on the last row",
                lastEvent != null && lastEvent.IsLast, lastEvent == null ? "?" : lastEvent.IsLast.ToString());

            var s0 = steps.ItemContainerGenerator.ContainerFromIndex(0) as StepsItem;
            var s1 = steps.ItemContainerGenerator.ContainerFromIndex(1) as StepsItem;
            var s2 = steps.ItemContainerGenerator.ContainerFromIndex(2) as StepsItem;
            Check("steps derive status from Current",
                s0.Status == StepsStatus.Finish && s1.Status == StepsStatus.Process && s2.Status == StepsStatus.Wait,
                s0.Status + "/" + s1.Status + "/" + s2.Status);
            Check("steps number their icons",
                s0.Number == "1" && s2.Number == "3", s0.Number + "/" + s2.Number);
            Check("steps know their direction", !s0.IsVertical, s0.IsVertical.ToString());

            var m0 = masonry.ItemContainerGenerator.ContainerFromIndex(0) as FrameworkElement;
            var m1 = masonry.ItemContainerGenerator.ContainerFromIndex(1) as FrameworkElement;
            var m2 = masonry.ItemContainerGenerator.ContainerFromIndex(2) as FrameworkElement;
            Point mp0 = m0.TranslatePoint(new Point(0, 0), masonry);
            Point mp1 = m1.TranslatePoint(new Point(0, 0), masonry);
            Point mp2 = m2.TranslatePoint(new Point(0, 0), masonry);
            Check("masonry spreads the first items across columns",
                mp0.X < mp1.X && mp1.X < mp2.X && Math.Abs(mp0.Y - mp1.Y) < 0.5,
                mp0.X + "/" + mp1.X + "/" + mp2.X);

            double tallestColumn = Math.Max(Math.Abs(mp0.X - mp1.X), Math.Abs(mp1.X - mp2.X));
            Check("masonry keeps columns the same width",
                Math.Abs((mp1.X - mp0.X) - (mp2.X - mp1.X)) < 0.5, tallestColumn.ToString("0.#"));

            host.Close();
        }

        private static void CheckNavigationAndMedia()
        {
            var pager = new Pagination { Total = 240, PageSize = 10, Width = 520 };
            var host = new Window
            {
                Width = 620, Height = 90, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { pager } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("pagination counts its pages", pager.PageCount == 24, pager.PageCount.ToString());

            var strip = pager.Template.FindName("PART_Host", pager) as Panel;
            Check("pagination renders arrows and numbers", strip != null && strip.Children.Count > 3,
                strip == null ? "missing" : strip.Children.Count.ToString());

            int previous = pager.Current;
            int raised = 0;
            pager.PageChanged += delegate(object sender, RoutedPropertyChangedEventArgs<int> e) { raised = e.NewValue; };

            var target = strip.Children[strip.Children.Count - 2] as Antd.Wpf.Controls.PaginationPageButton;
            Check("pagination exposes page buttons", target != null, strip.Children.Count.ToString());
            if (target != null) target.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            DoEvents();
            Check("pagination advances on click",
                pager.Current != previous && raised == pager.Current,
                pager.Current + "/" + raised);

            pager.Current = 99;
            DoEvents();
            Check("pagination clamps the page", pager.Current == pager.PageCount, pager.Current.ToString());
            host.Close();

            var carousel = new Carousel { Width = 320, Height = 120 };
            carousel.Items.Add("one");
            carousel.Items.Add("two");
            carousel.Items.Add("three");

            var carouselHost = new Window
            {
                Width = 400, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { carousel } }
            };
            carouselHost.Show();
            DoEvents();
            carouselHost.UpdateLayout();

            Check("carousel selects the first slide", (carousel.SelectedItem as string) == "one",
                carousel.SelectedItem == null ? "null" : carousel.SelectedItem.ToString());

            var dots = carousel.Template.FindName("PART_Dots", carousel) as Panel;
            Check("carousel builds a dot per slide", dots != null && dots.Children.Count == 3,
                dots == null ? "missing" : dots.Children.Count.ToString());

            carousel.SelectedIndex = 2;
            DoEvents();
            Check("carousel follows the index", (carousel.SelectedItem as string) == "three",
                carousel.SelectedItem == null ? "null" : carousel.SelectedItem.ToString());
            carouselHost.Close();

            var menu = new AntdMenu { Width = 200 };
            var design = new MenuNode { Header = "Design", IsExpanded = true };
            var colour = new MenuNode { Header = "Colour" };
            design.Items.Add(colour);
            design.Items.Add(new MenuNode { Header = "Type" });
            menu.Items.Add(design);
            menu.Items.Add(new MenuNode { Header = "About" });

            var menuHost = new Window
            {
                Width = 320, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { menu } }
            };
            menuHost.Show();
            DoEvents();
            menuHost.UpdateLayout();

            Check("menu exposes child nodes", design.HasChildren && design.Items.Count == 2,
                design.Items.Count.ToString());

            menu.Select(colour);
            DoEvents();
            Check("menu tracks the selected leaf",
                ReferenceEquals(menu.SelectedItem, colour) && colour.IsActive,
                menu.SelectedItem == null ? "null" : ((MenuNode)menu.SelectedItem).Header.ToString());
            menuHost.Close();

            var scroller = new ScrollViewer { Height = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var top = new Border { Height = 60 };
            var bottom = new Border { Height = 400 };
            scroller.Content = new StackPanel { Children = { top, bottom } };

            var anchor = new Anchor { ScrollTarget = scroller };
            anchor.Items.Add(new AnchorLink { Content = "Top", Target = top });
            anchor.Items.Add(new AnchorLink { Content = "Bottom", Target = bottom });

            var anchorHost = new Window
            {
                Width = 360, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { anchor, scroller } }
            };
            anchorHost.Show();
            DoEvents();
            anchorHost.UpdateLayout();

            scroller.ScrollToVerticalOffset(80);
            DoEvents();
            Check("anchor highlights the section at the top", anchor.ActiveIndex == 1, anchor.ActiveIndex.ToString());
            anchorHost.Close();

            var image = new AntdImage { Width = 120, Height = 80, Preview = true };
            var imageHost = new Window
            {
                Width = 260, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { image } }
            };
            imageHost.Show();
            DoEvents();
            imageHost.UpdateLayout();

            image.IsPreviewVisible = true;
            DoEvents();
            var popup = image.Template.FindName("PART_Popup", image) as System.Windows.Controls.Primitives.Popup;
            Check("image opens its preview", popup != null && popup.IsOpen,
                popup == null ? "missing" : popup.IsOpen.ToString());
            image.IsPreviewVisible = false;
            DoEvents();
            Check("image closes its preview", popup == null || !popup.IsOpen,
                popup == null ? "missing" : popup.IsOpen.ToString());
            imageHost.Close();

            var tour = new Tour();
            var stepHost = new Border { Height = 40 };
            tour.Steps.Add(new TourStep { Target = stepHost, Title = "First", Description = "one" });
            tour.Steps.Add(new TourStep { Target = stepHost, Title = "Second", Description = "two" });

            var tourHost = new Window
            {
                Width = 400, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { stepHost, tour } }
            };
            tourHost.Show();
            DoEvents();
            tourHost.UpdateLayout();

            tour.Open();
            DoEvents();
            Check("tour opens on the first step",
                tour.IsOpen && tour.Current == 0 && tour.CurrentTitle == "First", tour.CurrentTitle);

            tour.Next();
            DoEvents();
            Check("tour advances", tour.Current == 1 && tour.CurrentTitle == "Second", tour.CurrentTitle);

            bool finished = false;
            tour.Finished += delegate { finished = true; };
            tour.Next();
            DoEvents();
            Check("tour finishes on the last step", !tour.IsOpen && finished, tour.IsOpen.ToString());
            tourHost.Close();
        }

        private static void CheckVisualParity()
        {
            AliasToken t = ThemeManager.Current.Snapshot.Tokens;

            var button = new AntdButton { Content = "Primary", Variant = ButtonVariant.Primary };
            Check("button height is controlHeight", Math.Abs(button.MinHeight - t.ControlHeight) < 0.01,
                button.MinHeight.ToString());
            Check("button paddingInline is 15", Math.Abs(button.Padding.Left - 15) < 0.01,
                button.Padding.Left.ToString());

            var small = new AntdButton { Content = "Small", Size = AntdSize.Small };
            Check("small button is 24 tall with radius 4",
                Math.Abs(small.MinHeight - t.ControlHeightSM) < 0.01
                && Math.Abs(small.CornerRadius.TopLeft - t.BorderRadiusSM) < 0.01,
                small.MinHeight + "/" + small.CornerRadius.TopLeft);

            var large = new AntdButton { Content = "Large", Size = AntdSize.Large };
            Check("large button is 40 tall with radius 8",
                Math.Abs(large.MinHeight - t.ControlHeightLG) < 0.01
                && Math.Abs(large.CornerRadius.TopLeft - t.BorderRadiusLG) < 0.01,
                large.MinHeight + "/" + large.CornerRadius.TopLeft);

            var tag = new Tag { Content = "Tag" };
            Check("tag is 22 tall with 7px inline padding",
                Math.Abs(tag.MinHeight - 22) < 0.01 && Math.Abs(tag.Padding.Left - 7) < 0.01,
                tag.MinHeight + "/" + tag.Padding.Left);

            var divider = new Divider { Text = "Section" };
            Check("divider text is 16px at weight 500",
                Math.Abs(divider.FontSize - t.FontSizeLG) < 0.01 && divider.TextFontWeight == FontWeights.Medium,
                divider.FontSize + "/" + divider.TextFontWeight);
            Check("divider line uses colorSplit",
                SameBrush(divider.LineBrush, ThemeManager.Current.Snapshot.Brush("colorSplit")),
                Describe(divider.LineBrush));

            // A stretched Progress must never paint its percentage outside its own bounds; this
            // regressed once when FontSize was mutated from OnRender.
            var host = new Border { Width = 400 };
            var progress = new Progress { Percent = 30 };
            host.Child = progress;
            host.Measure(new Size(400, 100));
            host.Arrange(new Rect(0, 0, 400, 100));
            Check("progress fits its container", progress.ActualWidth <= 400.01,
                progress.ActualWidth.ToString("0.#"));
            // Every bordered field must share one metric source; they drifted once because two
            // templates read their radius from a markup extension and one from a DP.
            var fields = new Control[]
            {
                new AntdInput(),
                new InputNumber(),
                new Select()
            };
            bool sameHeight = fields.All(f => Math.Abs(f.MinHeight - t.ControlHeight) < 0.01);
            bool sameRadius = new[] { (fields[0] as AntdInput).CornerRadius.TopLeft,
                                      (fields[1] as InputNumber).CornerRadius.TopLeft,
                                      (fields[2] as Select).CornerRadius.TopLeft }
                                  .All(r => Math.Abs(r - t.BorderRadius) < 0.01);
            var antdInput = new AntdInput { Width = 220, Placeholder = "x" };
            Check("input padding is 4 by 11",
                Math.Abs(antdInput.Padding.Left - 11) < 0.01
                && Math.Abs(antdInput.Padding.Top - 4) < 0.01
                && Math.Abs(antdInput.Padding.Right - 11) < 0.01
                && Math.Abs(antdInput.Padding.Bottom - 4) < 0.01,
                antdInput.Padding.ToString());

            // The text area must be controlHeight - 2*line - 2*padding = 22, like antd.
            var inputHost = new Window
            {
                Width = 300, Height = 120, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { antdInput } }
            };
            inputHost.Show();
            DoEvents();
            inputHost.UpdateLayout();
            var contentHost = antdInput.Template.FindName("PART_ContentHost", antdInput) as FrameworkElement;
            // WPF copies TextBox.Padding into the content host, so the host is taller than the
            // text area by the vertical padding. Measure the area the text actually gets.
            double textArea = contentHost == null
                ? 0
                : contentHost.ActualHeight - antdInput.Padding.Top - antdInput.Padding.Bottom;
            Check("input text area is 22 tall",
                contentHost != null && Math.Abs(textArea - 22) < 0.51
                && Math.Abs(antdInput.ContentHeight - 22) < 0.01,
                contentHost == null ? "missing" : textArea.ToString("0.#")
                    + " (host " + contentHost.ActualHeight.ToString("0.#") + ")");
            inputHost.Close();

            var toggleProbe = new Antd.Wpf.Controls.Switch();
            Check("switch track corner is half the height",
                Math.Abs(toggleProbe.TrackCornerRadius.TopLeft - toggleProbe.TrackHeight / 2) < 0.01,
                toggleProbe.TrackCornerRadius.TopLeft + " of " + toggleProbe.TrackHeight);

            Check("input family shares height and radius", sameHeight && sameRadius,
                string.Join("/", fields.Select(f => f.MinHeight.ToString("0.#"))));

            var clearable = new AntdInput { Text = "x", AllowClear = true, Width = 160 };
            var clearHost = new Window
            {
                Width = 240, Height = 120, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new Border { Child = clearable }
            };
            clearHost.Show();
            DoEvents();
            clearHost.UpdateLayout();
            var clearPart = clearable.Template.FindName("PART_ClearButton", clearable) as FrameworkElement;
            Check("clear icon is a square hit box",
                clearPart != null && Math.Abs(clearPart.ActualWidth - clearPart.ActualHeight) < 0.01,
                clearPart == null ? "missing" : clearPart.ActualWidth + "x" + clearPart.ActualHeight);
            clearHost.Close();

            Check("progress reserves room for the label",
                Math.Abs(progress.FontSize - t.FontSize) < 0.01, progress.FontSize.ToString());
        }
    }
}