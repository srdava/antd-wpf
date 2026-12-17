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
    /// <summary>
    /// M0 acceptance harness. Runs headless on both net48 and net8.0-windows:
    ///   1. token parity sample (full parity lives in Antd.Wpf.TokenParity)
    ///   2. controls instantiate, resolve tokens, and react to a theme switch
    ///   3. optional: render the gallery to PNG so the result can be inspected visually
    /// </summary>
    internal static partial class Program
    {
        private static readonly List<string> Failures = new List<string>();
        private static int _checks;
        private static string _filter;

        /// <summary>Skips a whole suite when --filter is in use; local runs finish in seconds.</summary>
        private static void Run(string name, Action body)
        {
            if (_filter != null && name.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) < 0) return;
            body();
        }

        [STAThread]
        private static int Main(string[] args)
        {
            string shotDir = null;
            string metricsPath = null;
            string qrPath = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--shot" && i + 1 < args.Length) shotDir = args[i + 1];
                if (args[i] == "--metrics" && i + 1 < args.Length) metricsPath = args[i + 1];
                if (args[i] == "--qr-dump" && i + 1 < args.Length) qrPath = args[i + 1];
                if (args[i] == "--filter" && i + 1 < args.Length) _filter = args[i + 1];
            }

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

            // Framework chrome (scroll bars) lives in a separate dictionary the host merges.
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Antd.Wpf.Controls;component/Themes/Framework.xaml")
            });

            ThemeManager.Current.Attach(app.Resources);
            ThemeManager.Current.Apply(ThemeConfig.CreateDefault());
            DoEvents();

            if (qrPath != null)
            {
                DumpQr(qrPath);
                return 0;
            }

            if (metricsPath != null)
            {
                try { MetricsProbe.Run(metricsPath); }
                catch (Exception ex) { Console.WriteLine("METRICS FAILED: " + ex); return 2; }
                app.Shutdown();
                return 0;
            }

            Console.WriteLine("Antd.Wpf M0 smoke tests");
            Console.WriteLine("------------------------------");

            Run("CheckArchitecture", CheckArchitecture);
            Run("CheckTokens", CheckTokens);
            Run("CheckControls", CheckControls);
            Run("CheckThemeSwitch", CheckThemeSwitch);
            Run("CheckM1Components", CheckM1Components);
            Run("CheckM2Components", CheckM2Components);
            Run("CheckVisualParity", CheckVisualParity);
            Run("CheckAutoCompleteAndCalendar", CheckAutoCompleteAndCalendar);
            Run("CheckDatePicker", CheckDatePicker);
            Run("CheckM1Tail", CheckM1Tail);
            Run("CheckTree", CheckTree);
            Run("CheckTimePickerAndMentions", CheckTimePickerAndMentions);
            Run("CheckUploadAndTransfer", CheckUploadAndTransfer);
            Run("CheckColorPicker", CheckColorPicker);
            Run("CheckTable", CheckTable);
            Run("CheckTreeSelectAndCascader", CheckTreeSelectAndCascader);
            Run("CheckDisplayControls", CheckDisplayControls);
            Run("CheckOverlays", CheckOverlays);
            Run("CheckDisplayControls2", CheckDisplayControls2);
            Run("CheckQrEncoder", CheckQrEncoder);
            Run("CheckNavigationAndMedia", CheckNavigationAndMedia);
            Run("CheckReviewFixes", CheckReviewFixes);
            Run("CheckAutomation", CheckAutomation);
            Run("CheckLocalization", CheckLocalization);
            Run("CheckAutomationCoverage", CheckAutomationCoverage);
            Run("CheckIcons", CheckIcons);
            Run("CheckKeyboardAndFocus", CheckKeyboardAndFocus);
            Run("CheckSelectFiltering", CheckSelectFiltering);
            Run("CheckTableFrozenColumns", CheckTableFrozenColumns);
            Run("CheckSelectMultiple", CheckSelectMultiple);
            Run("CheckDateRange", CheckDateRange);
            Run("CheckFormAsync", CheckFormAsync);
            Run("CheckTableRowDetails", CheckTableRowDetails);
            Run("CheckRemoteSearch", CheckRemoteSearch);
            Run("CheckRemoteSearchRace", CheckRemoteSearchRace);
            Run("CheckImperativeModal", CheckImperativeModal);
            Run("CheckDisabledDates", CheckDisabledDates);
            Run("CheckTreeTable", CheckTreeTable);
            Run("CheckUploadQueue", CheckUploadQueue);
            Run("CheckSelectClickPath", CheckSelectClickPath);
            Run("CheckSelectPopupGeometry", CheckSelectPopupGeometry);
            Run("CheckPickerShadows", CheckPickerShadows);
            Run("CheckModalAsyncConfirm", CheckModalAsyncConfirm);
            Run("CheckPopconfirmAsync", CheckPopconfirmAsync);
            Run("CheckDateWindow", CheckDateWindow);
            Run("CheckDateShortcuts", CheckDateShortcuts);
            Run("CheckToastKeyAndHover", CheckToastKeyAndHover);
            Run("CheckMultilineInput", CheckMultilineInput);
            Run("CheckSelectGrouping", CheckSelectGrouping);
            Run("CheckCrossFieldValidation", CheckCrossFieldValidation);
            Run("CheckSelectSeam", CheckSelectSeam);
            Run("CheckSelectRemoteHelpers", CheckSelectRemoteHelpers);
            Run("CheckCornerPlacements", CheckCornerPlacements);
            Run("CheckSidePlacements", CheckSidePlacements);
            Run("CheckTooltipDelayAndArrow", CheckTooltipDelayAndArrow);
            Run("CheckSelectListTakeover", CheckSelectListTakeover);
            Run("CheckSelectListKeyboard", CheckSelectListKeyboard);
            CheckThemeScope();
            CheckThemeScopeStateColors();
            Run("CheckTableSortHardening", CheckTableSortHardening);
            Run("CheckMonthPicker", CheckMonthPicker);
            Run("CheckTableEditAndPaging", CheckTableEditAndPaging);
            Run("CheckPaginationExtras", CheckPaginationExtras);
            Run("CheckTreeExpandEvent", CheckTreeExpandEvent);
            Run("CheckTreeLazyLoading", CheckTreeLazyLoading);
            Run("CheckClosableTabs", CheckClosableTabs);
            Run("CheckHighContrastMapping", CheckHighContrastMapping);
            Run("CheckThemeWatchers", CheckThemeWatchers);
            Run("CheckThemeSetterOverrides", CheckThemeSetterOverrides);
            Run("CheckThemeCaching", CheckThemeCaching);
            Run("CheckTier1Hardening", CheckTier1Hardening);
            Run("CheckTier1Closeout", CheckTier1Closeout);
            Run("CheckAntdAppContext", CheckAntdAppContext);
            Run("CheckTableMultiSortPaging", CheckTableMultiSortPaging);
            Run("CheckTablePageCoercion", CheckTablePageCoercion);
            Run("CheckMenuCollapse", CheckMenuCollapse);
            Run("CheckIconPackSeam", CheckIconPackSeam);
            Run("CheckDpObserver", CheckDpObserver);
            Run("CheckDropdownOverlay", CheckDropdownOverlay);
            Run("CheckSelectEdgePlacement", CheckSelectEdgePlacement);
            Run("CheckSelectItemsSourceLeak", CheckSelectItemsSourceLeak);
            Run("CheckSelectMvvmContract", CheckSelectMvvmContract);
            Run("CheckDatePickerEdgePlacement", CheckDatePickerEdgePlacement);
            CheckPickerEdgePlacement();
            Run("CheckRemainingDropdownEdgePlacement", CheckRemainingDropdownEdgePlacement);
            if (Environment.GetCommandLineArgs().Contains("--shots")) DumpSelectPopup(System.IO.Path.Combine("artifacts", "select-popup.png"));

            if (shotDir != null) CaptureGallery(shotDir);

            Console.WriteLine();
            Console.WriteLine("checks: " + _checks + ", failures: " + Failures.Count);
            foreach (string failure in Failures) Console.WriteLine("  FAIL " + failure);
            Console.WriteLine(Failures.Count == 0 ? "RESULT: PASS" : "RESULT: FAIL");

            app.Shutdown();
            return Failures.Count == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- architecture


        // ---------------------------------------------------------------- tokens


        // ---------------------------------------------------------------- controls


        private static Window _testHost;
        private static AntdButton _testButton;

        // ---------------------------------------------------------------- M1 components


        // ---------------------------------------------------------------- M2 components


        // ---------------------------------------------------------------- visual parity

        /// <summary>
        /// Guards the numbers that tools/visual-ref measures from real antd. If one of these
        /// drifts the port stops looking like the reference, even when every token still matches.
        /// </summary>

        // ---------------------------------------------------------------- M2 additions


        // ---------------------------------------------------------------- date picker


        // ---------------------------------------------------------------- M1 tail


        // ---------------------------------------------------------------- tree


        // ---------------------------------------------------------------- time picker / mentions


        // ---------------------------------------------------------------- upload / transfer


        // ---------------------------------------------------------------- colour picker


        // ---------------------------------------------------------------- table


        // ---------------------------------------------------------------- tree select / cascader


        // ---------------------------------------------------------------- display layer


        // ---------------------------------------------------------------- overlays


        // ---------------------------------------------------------------- display layer, second batch


        // ---------------------------------------------------------------- navigation & media


        // ---------------------------------------------------------------- qr encoder

        /// <summary>
        /// Structural checks on the encoder. Full matrix equality against a reference encoder is
        /// not meaningful: the same text can be laid out with a different mask or mode and still
        /// be a valid symbol, so the round trip is verified with a real decoder instead
        /// (tools/qr-ref/verify.py, driven by --qr-dump).
        /// </summary>
        /// <summary>Writes our matrices to disk so tools/qr-ref/verify.py can scan them.</summary>






        // ---------------------------------------------------------------- theme switch


        // ---------------------------------------------------------------- screenshots






        private static T FindDescendant<T>(DependencyObject root) where T : DependencyObject
        {
            int count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                var match = child as T;
                if (match != null) return match;
                T nested = FindDescendant<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }


        // ---------------------------------------------------------------- helpers

        private static bool SameBrush(Brush actual, Brush expected)
        {
            var a = actual as SolidColorBrush;
            var b = expected as SolidColorBrush;
            if (a == null || b == null) return ReferenceEquals(actual, expected);
            return a.Color == b.Color;
        }

        private static string Describe(Brush brush)
        {
            var solid = brush as SolidColorBrush;
            return solid == null ? "null" : solid.Color.ToString();
        }

        private static void Check(string name, bool condition, string detail)
        {
            _checks++;
            if (!condition)
            {
                Failures.Add(name + " (actual: " + detail + ")");
                Console.WriteLine("  x " + name);
            }
            else
            {
                Console.WriteLine("  . " + name);
            }
        }

        // ---------------------------------------------------------------- review fixes

        // ---------------------------------------------------------------- automation


        // ---------------------------------------------------------------- localization


        private static void Pump(int milliseconds)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(milliseconds);
            timer.Tick += delegate
            {
                timer.Stop();
                frame.Continue = false;
            };
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        // ---------------------------------------------------------------- automation coverage


        // ---------------------------------------------------------------- icon set


        // ---------------------------------------------------------------- keyboard and focus


        // ---------------------------------------------------------------- select filtering


        // ---------------------------------------------------------------- table fixed columns


        private static System.Windows.Controls.ScrollViewer FindScrollViewer(DependencyObject root)
        {
            var queue = new Queue<DependencyObject>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                DependencyObject node = queue.Dequeue();
                var scroller = node as System.Windows.Controls.ScrollViewer;
                if (scroller != null) return scroller;

                int count = VisualTreeHelper.GetChildrenCount(node);
                for (int i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
            }
            return null;
        }

        // ---------------------------------------------------------------- select multiple


        // ---------------------------------------------------------------- date range


        // ---------------------------------------------------------------- async form validation


        private static void PumpUntil(Func<bool> condition, int timeoutMs)
        {
            var started = Environment.TickCount;
            while (!condition() && Environment.TickCount - started < timeoutMs)
            {
                Pump(10);
            }
        }

        // ---------------------------------------------------------------- table row details


        // ---------------------------------------------------------------- select remote search


        // ---------------------------------------------------------------- imperative modal


        // ---------------------------------------------------------------- disabled dates


        // ---------------------------------------------------------------- tree table



        // ---------------------------------------------------------------- upload queue


        private static List<T> FindVisualChildren<T>(DependencyObject root) where T : DependencyObject
        {
            var found = new List<T>();
            var queue = new Queue<DependencyObject>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                DependencyObject node = queue.Dequeue();
                var match = node as T;
                if (match != null) found.Add(match);

                int count = VisualTreeHelper.GetChildrenCount(node);
                for (int i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
            }
            return found;
        }

        // ---------------------------------------------------------------- select click path


        /// <summary>The dropdown is rendered by our own ListBox, so containers live there now.</summary>


        // ---------------------------------------------------------------- select popup geometry



        // ---------------------------------------------------------------- picker popup shadows



        // ---------------------------------------------------------------- async confirm


        // ---------------------------------------------------------------- async popconfirm


        // ---------------------------------------------------------------- date window


        // ---------------------------------------------------------------- date shortcuts


        // ---------------------------------------------------------------- toast key + hover

        private static object ToastHostFor(Window window)
        {
            Type hostType = typeof(Message).Assembly.GetType("Antd.Wpf.Controls.ToastHost");
            if (hostType == null) return null;

            MethodInfo forMessage = hostType.GetMethod("ForMessage",
                BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public);
            if (forMessage == null) return null;

            return forMessage.Invoke(null, new object[] { window });
        }

        private static System.Collections.IList ToastEntries(object host)
        {
            if (host == null) return null;

            FieldInfo field = host.GetType().GetField("_entries", BindingFlags.NonPublic | BindingFlags.Instance);
            return field == null ? null : field.GetValue(host) as System.Collections.IList;
        }


        // ---------------------------------------------------------------- multiline input


        // ---------------------------------------------------------------- select grouping



        // ---------------------------------------------------------------- cross-field validation



        // ---------------------------------------------------------------- select base seam


        // ---------------------------------------------------------------- select remote helpers


        // ---------------------------------------------------------------- corner placements


        // ---------------------------------------------------------------- side-aligned placements


        // ---------------------------------------------------------------- tooltip delays + arrow


        // ---------------------------------------------------------------- list takeover


        // ---------------------------------------------------------------- list keyboard

        private static void PressKey(UIElement target, Key key)
        {
            PresentationSource source = PresentationSource.FromVisual(target);
            if (source == null) source = PresentationSource.FromVisual(Window.GetWindow(target));
            if (source == null)
            {
                Console.WriteLine("  [key] no presentation source for " + target.GetType().Name);
                return;
            }

            target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
            {
                RoutedEvent = Keyboard.KeyDownEvent
            });
        }


        // ---------------------------------------------------------------- theme scope


        // ---------------------------------------------------------------- month picker


        // ---------------------------------------------------------------- table edit + paging



        // ---------------------------------------------------------------- pagination extras


        private static T FindByName<T>(DependencyObject root, string name) where T : FrameworkElement
        {
            foreach (T child in FindVisualChildren<T>(root))
            {
                if (child.Name == name) return child;
            }

            return null;
        }

        // ---------------------------------------------------------------- tree expand diagnostics


        // ---------------------------------------------------------------- tree lazy loading


        // ---------------------------------------------------------------- closable tabs


        // ---------------------------------------------------------------- high contrast


        // ---------------------------------------------------------------- app context


        // ---------------------------------------------------------------- multi-column sort + paging


        // ---------------------------------------------------------------- page coercion


        // ---------------------------------------------------------------- collapsed menu


        // ---------------------------------------------------------------- icon pack seam


        // ---------------------------------------------------------------- dp observer


        // ---------------------------------------------------------------- dropdown overlay


        // ---------------------------------------------------------------- select edge placement


        // ---------------------------------------------------------------- date picker edge placement


        // ---------------------------------------------------------------- picker edge placement


        // ---------------------------------------------------------------- remaining dropdowns at the screen edge



        // ---------------------------------------------------------------- theme scope state colours


        // ---------------------------------------------------------------- table sort hardening





        private static void DoEvents()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(delegate { frame.Continue = false; }));
            Dispatcher.PushFrame(frame);
        }
    }
}
