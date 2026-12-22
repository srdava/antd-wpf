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
        private static void CheckCrossFieldValidation()
        {
            var model = new PasswordModel { Password = "a", Confirm = "b" };

            var form = new Antd.Wpf.Controls.Form { ValidationContext = model };

            var confirmInput = new Antd.Wpf.Controls.Input();
            var confirmItem = new Antd.Wpf.Controls.FormItem { Content = confirmInput, Label = "确认密码" };
            confirmItem.ContextValidator = delegate(object content, object context)
            {
                var m = context as PasswordModel;
                if (m == null) return null;
                return m.Password == m.Confirm ? null : "两次输入不一致";
            };

            var firstItem = new Antd.Wpf.Controls.FormItem { Content = new Antd.Wpf.Controls.Input(), Label = "密码" };

            form.Children.Add(firstItem);
            form.Children.Add(confirmItem);

            var host = new Window
            {
                Width = 600, Height = 420, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = form
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();
            Pump(120);

            Check("context reaches the item", confirmItem.ResolveContext() == model,
                confirmItem.ResolveContext() == null ? "null" : "ok");

            bool valid = form.Validate();
            Check("mismatched fields fail validation", !valid, valid.ToString());
            Check("cross-field error is reported", confirmItem.Error == "两次输入不一致",
                confirmItem.Error ?? "null");

            model.Confirm = "a";
            valid = form.Validate();
            Check("matching fields pass validation", valid, valid.ToString());
            Check("error clears after fixing", confirmItem.Error == null, confirmItem.Error ?? "null");

            host.Close();
        }

        private static void CheckFormAsync()
        {
            var form = new Form();
            var item = new FormItem { Required = true, Content = new AntdInput { Text = "alpha" } };
            var gate = new TaskCompletionSource<string>();
            item.AsyncValidator = delegate { return gate.Task; };
            form.Children.Add(item);

            var host = new Window
            {
                Width = 420, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = form
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Task<bool> run = form.ValidateAsync();
            DoEvents();
            Check("async validation flags the item as busy", item.IsValidating, item.IsValidating.ToString());

            gate.SetResult("这个名字已被占用");
            PumpUntil(delegate { return run.IsCompleted; }, 2000);
            DoEvents();

            Check("async validation surfaces the message",
                run.IsCompleted && !run.Result && item.Error == "这个名字已被占用",
                (run.IsCompleted ? run.Result.ToString() : "running") + "/" + item.Error);
            Check("busy flag clears when the check finishes", !item.IsValidating, item.IsValidating.ToString());

            var gate2 = new TaskCompletionSource<string>();
            item.AsyncValidator = delegate { return gate2.Task; };
            Task<bool> second = form.ValidateAsync();
            DoEvents();
            gate2.SetResult(null);
            PumpUntil(delegate { return second.IsCompleted; }, 2000);
            DoEvents();
            Check("a clean async check passes",
                second.IsCompleted && second.Result && item.Error == null,
                (second.IsCompleted ? second.Result.ToString() : "running") + "/" + item.Error);

            // 2.0.1 #06: sync Validate / ResetErrors / newer ValidateAsync must supersede in-flight async checks
            var inputBox = item.Content as AntdInput;
            var gateOld = new TaskCompletionSource<string>();
            item.AsyncValidator = delegate { return gateOld.Task; };
            Task<bool> staleRun = form.ValidateAsync();
            DoEvents();

            inputBox.Text = string.Empty;
            bool syncValid = form.Validate();
            DoEvents();
            Check("[2.0.1-#06] sync Validate fails on empty while old async is in flight",
                !syncValid && !string.IsNullOrEmpty(item.Error) && !item.IsValidating,
                syncValid + "/" + item.Error + "/" + item.IsValidating);

            gateOld.SetResult(null);
            PumpUntil(delegate { return staleRun.IsCompleted; }, 2000);
            DoEvents();
            Check("[2.0.1-#06] stale async success must not clear sync required error",
                staleRun.IsCompleted && !staleRun.Result && !string.IsNullOrEmpty(item.Error) && !item.IsValidating,
                (staleRun.IsCompleted ? staleRun.Result.ToString() : "running") + "/" + item.Error + "/" + item.IsValidating);

            // Reverse-order async completion (req1 finishes after req2, and req1 finishes while req2 is still busy)
            inputBox.Text = "beta";
            var g1 = new TaskCompletionSource<string>();
            var g2 = new TaskCompletionSource<string>();
            int callNo = 0;
            item.AsyncValidator = delegate { callNo++; return callNo == 1 ? g1.Task : g2.Task; };
            Task<bool> r1 = item.ValidateAsync();
            DoEvents();
            Task<bool> r2 = item.ValidateAsync();
            DoEvents();
            g1.SetResult(null);
            PumpUntil(delegate { return r1.IsCompleted; }, 2000);
            DoEvents();
            Check("[2.0.1-#06] obsolete async finishing first keeps newer task busy",
                !r1.Result && item.IsValidating,
                r1.Result + "/" + item.IsValidating);
            g2.SetResult("conflict");
            PumpUntil(delegate { return r2.IsCompleted; }, 2000);
            DoEvents();
            Check("[2.0.1-#06] newer async error survives and clears busy flag",
                !r2.Result && item.Error == "conflict" && !item.IsValidating,
                r2.Result + "/" + item.Error + "/" + item.IsValidating);

            // ResetErrors while async is in flight suppresses late result
            var g3 = new TaskCompletionSource<string>();
            item.AsyncValidator = delegate { return g3.Task; };
            Task<bool> r3 = item.ValidateAsync();
            DoEvents();
            form.ResetErrors();
            DoEvents();
            g3.SetResult("late error");
            PumpUntil(delegate { return r3.IsCompleted; }, 2000);
            DoEvents();
            Check("[2.0.1-#06] ResetErrors invalidates in-flight async validation",
                !r3.Result && item.Error == null && !item.IsValidating,
                r3.Result + "/" + item.Error + "/" + item.IsValidating);

            host.Close();
        }

        private static void CheckMultilineInput()
        {
            var input = new Antd.Wpf.Controls.Input { Width = 260 };
            var host = new Window
            {
                Width = 480, Height = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { Children = { input } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            input.IsMultiline = true;
            DoEvents();
            Pump(120);

            Check("multiline input accepts returns", input.AcceptsReturn, input.AcceptsReturn.ToString());
            Check("multiline input wraps", input.TextWrapping == TextWrapping.Wrap, input.TextWrapping.ToString());
            Check("multiline input grows past one line", input.MinLines >= 3, input.MinLines.ToString());

            input.Text = "第一行\r\n第二行";
            DoEvents();
            Check("line breaks survive", input.Text.Contains("\n") || input.Text.Contains("\r"),
                input.Text.Replace("\r", "\\r").Replace("\n", "\\n"));

            input.IsMultiline = false;
            DoEvents();
            Pump(120);

            Check("turning multiline off restores single line", !input.AcceptsReturn,
                input.AcceptsReturn.ToString());

            host.Close();
        }

        private static void CheckUploadAndTransfer()
        {
            var upload = new Upload();
            Check("upload starts empty", !upload.HasFiles && upload.Files.Count == 0, upload.Files.Count.ToString());

            upload.Files.Add(new Antd.Wpf.Controls.UploadFile { Name = "a.png", Size = 2048 });
            Check("upload reports files", upload.HasFiles, upload.HasFiles.ToString());
            Check("upload formats the size", upload.Files[0].SizeText == "2 KB", upload.Files[0].SizeText);

            upload.RemoveFile(upload.Files[0]);
            Check("upload removes a file", upload.Files.Count == 0 && !upload.HasFiles, upload.Files.Count.ToString());

            var transfer = new Transfer
            {
                ItemsSource = new[]
                {
                    new TransferItem("1", "Alpha"),
                    new TransferItem("2", "Beta"),
                    new TransferItem("3", "Gamma")
                }
            };
            var host = new Window
            {
                Width = 620, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { transfer } }
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            Check("transfer splits the source list", transfer.SourceItems.Count == 3 && transfer.TargetItems.Count == 0,
                transfer.SourceItems.Count + "/" + transfer.TargetItems.Count);

            bool changed = false;
            transfer.Changed += delegate { changed = true; };
            transfer.MoveToTarget(new[] { transfer.SourceItems[0] });

            Check("transfer moves an item to the target",
                transfer.SourceItems.Count == 2 && transfer.TargetItems.Count == 1 && changed,
                transfer.SourceItems.Count + "/" + transfer.TargetItems.Count);
            Check("transfer updates the counters",
                transfer.SourceCount == "2 items" && transfer.TargetCount == "1 item",
                transfer.SourceCount + " | " + transfer.TargetCount);

            transfer.MoveToSource(new[] { transfer.TargetItems[0] });
            Check("transfer moves an item back",
                transfer.SourceItems.Count == 3 && transfer.TargetItems.Count == 0,
                transfer.SourceItems.Count.ToString());
            host.Close();
        }

        private static void CheckUploadQueue()
        {
            var upload = new Upload { MaxConcurrent = 2 };

            int running = 0;
            int peak = 0;
            var gates = new List<TaskCompletionSource<bool>>();

            upload.Uploader = delegate(UploadFile file, IProgress<double> progress, CancellationToken token)
            {
                running++;
                if (running > peak) peak = running;

                progress.Report(40);

                var gate = new TaskCompletionSource<bool>();
                gates.Add(gate);
                token.Register(delegate { gate.TrySetCanceled(); });

                return Task.Run(async delegate
                {
                    try
                    {
                        await gate.Task;
                    }
                    finally
                    {
                        running--;
                    }
                });
            };

            for (int i = 0; i < 3; i++)
            {
                upload.Files.Add(new UploadFile { Name = "file" + i, Status = AntdUploadStatus.Ready });
            }

            Task run = upload.StartUpload();
            PumpUntil(delegate { return gates.Count >= 2; }, 3000);

            Check("upload honours the concurrency cap", peak == 2, "peak=" + peak);
            Check("only the capped files start",
                upload.Files[0].Status == AntdUploadStatus.Uploading
                && upload.Files[2].Status == AntdUploadStatus.Ready,
                upload.Files[0].Status + "/" + upload.Files[2].Status);

            PumpUntil(delegate { return Math.Abs(upload.Files[0].Progress - 40) < 0.01; }, 3000);
            Check("progress reaches the row", Math.Abs(upload.Files[0].Progress - 40) < 0.01,
                upload.Files[0].Progress.ToString());

            upload.Cancel(upload.Files[0]);
            PumpUntil(delegate { return upload.Files[0].Status == AntdUploadStatus.Cancelled; }, 3000);
            Check("cancelling marks the row", upload.Files[0].Status == AntdUploadStatus.Cancelled,
                upload.Files[0].Status.ToString());

            // Third file starts once a slot frees up.
            PumpUntil(delegate { return upload.Files[2].Status == AntdUploadStatus.Uploading; }, 3000);
            Check("queued file starts after a slot frees", upload.Files[2].Status == AntdUploadStatus.Uploading,
                upload.Files[2].Status.ToString());

            for (int i = 0; i < gates.Count; i++) gates[i].TrySetResult(true);
            PumpUntil(delegate { return run.IsCompleted; }, 4000);

            Check("finishing marks rows done",
                upload.Files[1].Status == AntdUploadStatus.Done && upload.Files[2].Status == AntdUploadStatus.Done,
                upload.Files[1].Status + "/" + upload.Files[2].Status);
            Check("finished rows read 100%", Math.Abs(upload.Files[1].Progress - 100) < 0.01,
                upload.Files[1].Progress.ToString());

            // 2.0.1 #01: repeated StartUpload must share concurrency gate and never duplicate queued files
            var u1 = new Upload { MaxConcurrent = 1 };
            var calls1 = new List<string>();
            int active1 = 0;
            int peak1 = 0;
            var gateA1 = new TaskCompletionSource<bool>();
            var gateB1 = new TaskCompletionSource<bool>();
            var gateC1 = new TaskCompletionSource<bool>();
            u1.Uploader = delegate(UploadFile file, IProgress<double> progress, CancellationToken token)
            {
                int cur = System.Threading.Interlocked.Increment(ref active1);
                if (cur > peak1) peak1 = cur;
                calls1.Add(file.Name);
                TaskCompletionSource<bool> g = file.Name == "A" ? gateA1 : (file.Name == "B" ? gateB1 : gateC1);
                token.Register(delegate { g.TrySetCanceled(); });
                return Task.Run(async delegate
                {
                    try { await g.Task; }
                    finally { System.Threading.Interlocked.Decrement(ref active1); }
                });
            };
            var fA1 = new UploadFile { Name = "A", Status = AntdUploadStatus.Ready };
            var fB1 = new UploadFile { Name = "B", Status = AntdUploadStatus.Ready };
            u1.Files.Add(fA1);
            u1.Files.Add(fB1);

            Task run1a = u1.StartUpload();
            PumpUntil(delegate { return calls1.Count >= 1; }, 2000);
            Task run1b = u1.StartUpload();
            DoEvents();
            gateA1.TrySetResult(true);
            PumpUntil(delegate { return calls1.Count >= 2; }, 2000);
            gateB1.TrySetResult(true);
            PumpUntil(delegate { return run1a.IsCompleted && run1b.IsCompleted; }, 3000);
            DoEvents();

            string seq1 = string.Join(",", calls1.ToArray());
            Check("[2.0.1-#01] repeated StartUpload runs A,B once each with peak concurrency 1",
                seq1 == "A,B" && peak1 == 1,
                "calls=" + seq1 + ",peak=" + peak1);

            // 2.0.1 #02: removing or cancelling a queued waiting file must prevent it from starting
            var u2 = new Upload { MaxConcurrent = 1 };
            var calls2 = new List<string>();
            var gateA2 = new TaskCompletionSource<bool>();
            var gateB2 = new TaskCompletionSource<bool>();
            u2.Uploader = delegate(UploadFile file, IProgress<double> progress, CancellationToken token)
            {
                calls2.Add(file.Name);
                TaskCompletionSource<bool> g = file.Name == "A" ? gateA2 : gateB2;
                token.Register(delegate { g.TrySetCanceled(); });
                return g.Task;
            };
            var fA2 = new UploadFile { Name = "A", Status = AntdUploadStatus.Ready };
            var fB2 = new UploadFile { Name = "B", Status = AntdUploadStatus.Ready };
            u2.Files.Add(fA2);
            u2.Files.Add(fB2);

            Task run2 = u2.StartUpload();
            PumpUntil(delegate { return calls2.Count >= 1; }, 2000);
            u2.RemoveFile(fB2);
            DoEvents();
            gateA2.TrySetResult(true);
            gateB2.TrySetResult(true);
            PumpUntil(delegate { return run2.IsCompleted; }, 3000);
            DoEvents();

            string seq2 = string.Join(",", calls2.ToArray());
            Check("[2.0.1-#02] removed queued file never starts uploading",
                seq2 == "A",
                "calls=" + seq2);

            // Also verify CancelAll prevents waiting queued items from starting
            var u2c = new Upload { MaxConcurrent = 1 };
            var calls2c = new List<string>();
            var gateA2c = new TaskCompletionSource<bool>();
            u2c.Uploader = delegate(UploadFile file, IProgress<double> progress, CancellationToken token)
            {
                calls2c.Add(file.Name);
                token.Register(delegate { gateA2c.TrySetCanceled(); });
                return gateA2c.Task;
            };
            u2c.Files.Add(new UploadFile { Name = "A", Status = AntdUploadStatus.Ready });
            u2c.Files.Add(new UploadFile { Name = "B", Status = AntdUploadStatus.Ready });
            Task run2c = u2c.StartUpload();
            PumpUntil(delegate { return calls2c.Count >= 1; }, 2000);
            u2c.CancelAll();
            PumpUntil(delegate { return run2c.IsCompleted; }, 3000);
            DoEvents();
            Check("[2.0.1-#02] CancelAll skips waiting queued files",
                string.Join(",", calls2c.ToArray()) == "A",
                "calls=" + string.Join(",", calls2c.ToArray()));
        }

        private static void CheckKeyboardAndFocus()
        {
            // Every key control should get the shared adorner rather than nothing at all.
            var focusables = new UIElement[]
            {
                new Checkbox(), new Radio(), new Switch(), new Select(), new Antd.Wpf.Controls.DatePicker(),
                new TimePicker(), new Pagination(), new Tabs(), new Antd.Wpf.Controls.Menu(), new Antd.Wpf.Controls.Table()
            };
            int missingStyle = 0;
            foreach (UIElement element in focusables)
            {
                var control = element as Control;
                if (control != null && control.FocusVisualStyle == null) missingStyle++;
            }
            Check("keyboard focus is visible on non-Input controls", missingStyle == 0,
                missingStyle + " without a focus visual");

            // Collapse: the header is a Border, so it has to opt into focus and handle Enter/Space.
            var collapse = new Collapse();
            var item = new CollapseItem { Header = "Details", Content = new AntdInput() };
            collapse.Items.Add(item);
            var hostContent = new StackPanel();
            hostContent.Children.Add(collapse);
            var host = new Window
            {
                Width = 420, Height = 320, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = hostContent
            };
            host.Show();
            DoEvents();
            host.UpdateLayout();

            var header = item.Template.FindName("PART_Header", item) as FrameworkElement;
            Check("collapse header is focusable", header != null && header.Focusable,
                header == null ? "missing" : header.Focusable.ToString());

            bool expandedBefore = item.IsExpanded;
            if (header != null)
            {
                header.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(host), 0, Key.Space)
                {
                    RoutedEvent = UIElement.KeyDownEvent
                });
            }
            DoEvents();
            Check("space toggles the collapse item", item.IsExpanded != expandedBefore,
                item.IsExpanded.ToString());
            host.Close();

            // Rate: arrows adjust the value, Home/End jump to the bounds.
            var rate = new Rate { Count = 5, Value = 2 };
            var rateHost = new Window
            {
                Width = 300, Height = 120, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = rate
            };
            rateHost.Show();
            DoEvents();
            rateHost.UpdateLayout();

            PresentationSource rateSource = PresentationSource.FromVisual(rate);
            rate.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, rateSource, 0, Key.Right)
            {
                RoutedEvent = UIElement.KeyDownEvent
            });
            Check("right arrow raises the rating", Math.Abs(rate.Value - 3) < 0.001, rate.Value.ToString());

            rate.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, rateSource, 0, Key.Home)
            {
                RoutedEvent = UIElement.KeyDownEvent
            });
            Check("home resets the rating", Math.Abs(rate.Value) < 0.001, rate.Value.ToString());
            rateHost.Close();

            // Upload: the drop zone must be reachable by Tab and answer Enter/Space.
            var upload = new Upload();
            var uploadHost = new Window
            {
                Width = 420, Height = 260, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = upload
            };
            uploadHost.Show();
            DoEvents();
            uploadHost.UpdateLayout();
            var zone = upload.Template.FindName("PART_DropZone", upload) as FrameworkElement;
            Check("upload drop zone is focusable", zone != null && zone.Focusable,
                zone == null ? "missing" : zone.Focusable.ToString());
            uploadHost.Close();
            // Menu: arrows move between sibling nodes, Enter selects a leaf.
            var menu = new Antd.Wpf.Controls.Menu();
            var firstNode = new MenuNode { Header = "One" };
            var secondNode = new MenuNode { Header = "Two" };
            menu.Items.Add(firstNode);
            menu.Items.Add(secondNode);

            var menuHost = new Window
            {
                Width = 320, Height = 220, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = menu
            };
            menuHost.Show();
            DoEvents();
            menuHost.UpdateLayout();

            firstNode.Focus();
            DoEvents();

            PresentationSource menuSource = PresentationSource.FromVisual(firstNode);
            firstNode.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, menuSource, 0, Key.Down)
            {
                RoutedEvent = UIElement.KeyDownEvent
            });
            DoEvents();
            Check("down arrow moves focus between menu nodes",
                secondNode.IsKeyboardFocused, secondNode.IsKeyboardFocused.ToString());

            bool selectedNode = false;
            menu.ItemSelected += delegate { selectedNode = true; };
            secondNode.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, menuSource, 0, Key.Enter)
            {
                RoutedEvent = UIElement.KeyDownEvent
            });
            DoEvents();
            Check("enter selects a menu leaf", selectedNode, selectedNode.ToString());
            menuHost.Close();

            // Reduced motion also has to quiet the popup fade, not just the dialogs.
            AntdMotion.Enabled = false;
            var quietSelect = new Select();
            var quietHost = new Window
            {
                Width = 320, Height = 160, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                Content = quietSelect
            };
            quietHost.Show();
            DoEvents();
            quietHost.UpdateLayout();

            var quietPopup = quietSelect.Template.FindName("PART_Popup", quietSelect)
                as System.Windows.Controls.Primitives.Popup;
            Check("reduced motion turns off the dropdown fade",
                quietPopup != null
                && quietPopup.PopupAnimation == System.Windows.Controls.Primitives.PopupAnimation.None,
                quietPopup == null ? "missing" : quietPopup.PopupAnimation + " enabled=" + AntdMotion.Enabled);

            quietHost.Close();
            AntdMotion.UseSystemDefault();
        }

        private sealed class PasswordModel
        {
            public string Password { get; set; }
            public string Confirm { get; set; }
        }
    }
}