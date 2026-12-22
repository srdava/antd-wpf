using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using System.Runtime.InteropServices;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

namespace Antd.Wpf.UiTests
{
    /// <summary>
    /// Clicks the real window. The other suites set properties directly, which is why "the Select
    /// never opened on click" stayed green for three releases; this suite exists to make that class
    /// of defect fail.
    ///
    /// Real input goes to whatever window is foreground, so every interaction starts by proving the
    /// host really is in front - otherwise the click lands in another app and the assertion becomes
    /// meaningless (that is exactly how the first run failed).
    /// </summary>
    internal static class Native
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        public static IntPtr Foreground() { return GetForegroundWindow(); }

        public static uint ForegroundProcessId()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return 0;
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            return pid;
        }

        public static void SetForeground(IntPtr handle) { SetForegroundWindow(handle); }

        // FlaUI's Keyboard helpers did not reach the host in this environment (focus verified,
        // text stayed empty), so key input is sent directly through SendInput.
        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct INPUTUNION
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public INPUTUNION u;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        private const uint InputKeyboard = 1;
        private const uint KeyUp = 0x0002;
        private const uint KeyUnicode = 0x0004;

        public static void TypeText(string text)
        {
            foreach (char c in text)
            {
                SendKey(new KEYBDINPUT { wScan = c, dwFlags = KeyUnicode });
                SendKey(new KEYBDINPUT { wScan = c, dwFlags = KeyUnicode | KeyUp });
            }
        }

        public static void PressKey(ushort vk)
        {
            ushort scan = (ushort)MapVirtualKey(vk, 0);
            SendKey(new KEYBDINPUT { wVk = vk, wScan = scan });
            SendKey(new KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = KeyUp });
        }

        private static void SendKey(KEYBDINPUT key)
        {
            var input = new INPUT { type = InputKeyboard, u = new INPUTUNION { ki = key } };
            uint sent = SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
            if (sent == 0) throw new InvalidOperationException("SendInput failed: " + Marshal.GetLastWin32Error());
        }
    }
    internal static class Program
    {
        private static int _checks;
        private static int _failures;

        private static int Main(string[] args)
        {
            string exe = ResolveHost(args);
            if (exe == null)
            {
                Console.WriteLine("RESULT: SKIP (host exe not built)");
                return 2;
            }

            Console.WriteLine("host: " + exe);

            Application app = Application.Launch(exe);
            try
            {
                using (var automation = new UIA3Automation())
                {
                    app.WaitWhileMainHandleIsMissing(TimeSpan.FromSeconds(15));
                    Window window = app.GetMainWindow(automation, TimeSpan.FromSeconds(15));
                    if (window == null)
                    {
                        Console.WriteLine("FAIL could not find the main window");
                        return 1;
                    }

                    Check("host window comes to the foreground", Activate(window, app), "still background");

                    CheckSelectClicks(window, automation);
                    CheckModalConfirm(window, automation);
                    CheckTableSortAndPaging(window, automation);
                    CheckEdgeFlipClicks(window, automation);
                    CheckTreeAsyncLoad(window, automation);
                    CheckKeyboardFlow(window, automation, app);
                }
            }
            finally
            {
                try { app.Close(); } catch { }
            }

            Console.WriteLine("checks: " + _checks + ", failures: " + _failures);
            Console.WriteLine("RESULT: " + (_failures == 0 ? "PASS" : "FAIL"));
            return _failures == 0 ? 0 : 1;
        }

        /// <summary>Brings the host to the front and waits until Windows agrees it is there.</summary>
        private static bool Activate(Window window, Application app)
        {
            IntPtr handle = app.MainWindowHandle;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                try
                {
                    window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Normal);
                    window.SetForeground();
                    window.Focus();
                }
                catch
                {
                    // Patterns are not always available right after launch; the retry covers it.
                }

                Native.SetForeground(handle);
                Thread.Sleep(200);

                if (Native.Foreground() == handle && !window.IsOffscreen)
                {
                    // The first click after Show can be swallowed while WPF finishes its
                    // activation handshake; settle, then confirm the window is still in front.
                    Thread.Sleep(500);
                    return Native.Foreground() == handle;
                }
            }

            return false;
        }

        private static void CheckSelectClicks(Window window, UIA3Automation automation)
        {
            AutomationElement element = window.FindFirstDescendant(cf => cf.ByAutomationId("StatusSelect"));
            Check("host exposes the select", element != null, element == null ? "missing" : "ok");
            if (element == null) return;

            // A real click: this is what users do and what was broken.
            bool opened = false;
            for (int attempt = 0; attempt < 3 && !opened; attempt++)
            {
                ClickCenter(element);
                Thread.Sleep(400);
                opened = WaitFor(delegate
                {
                    return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("已停止")) != null;
                }, 1200);
            }

            Check("clicking the field opens the dropdown", opened, opened ? "open" : "no popup on screen");
            if (!opened) return;

            AutomationElement item = automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("运行中"));
            Check("dropdown exposes its items", item != null, item == null ? "missing" : "ok");
            if (item == null) return;

            item.Click();
            Thread.Sleep(350);

            AutomationElement value = window.FindFirstDescendant(cf => cf.ByAutomationId("StatusValue"));
            string text = value == null ? "<missing>" : value.Name;
            Check("picking an item updates the field", text == "运行中", text);
        }

        private static void CheckModalConfirm(Window window, UIA3Automation automation)
        {
            AutomationElement button = window.FindFirstDescendant(cf => cf.ByAutomationId("ConfirmButton"));
            Check("host exposes the confirm button", button != null, button == null ? "missing" : "ok");
            if (button == null) return;

            button.Click();
            Thread.Sleep(600);

            // The dialog fades in; poll instead of sampling once.
            AutomationElement ok = null;
            WaitFor(delegate
            {
                ok = automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("确定"));
                return ok != null;
            }, 3000);
            Check("confirm dialog shows an OK button", ok != null, ok == null ? "missing" : "ok");
            if (ok == null) return;

            ok.Click();
            Thread.Sleep(400);

            AutomationElement result = window.FindFirstDescendant(cf => cf.ByAutomationId("ResultText"));
            string text = result == null ? "<missing>" : result.Name;
            Check("confirm callback runs after a real click", text == "ok", text);
        }


        private static void CheckTableSortAndPaging(Window window, UIA3Automation automation)
        {
            AutomationElement table = window.FindFirstDescendant(cf => cf.ByAutomationId("DemoTable"));
            Check("host exposes the table", table != null, table == null ? "missing" : "ok");
            if (table == null) return;

            AutomationElement header = table.FindFirstDescendant(cf => cf.ByControlType(ControlType.HeaderItem).And(cf.ByName("Name")));
            Check("table header is addressable", header != null, header == null ? "missing" : "ok");
            if (header == null) return;

            header.Click();
            Thread.Sleep(400);

            AutomationElement sortInfo = window.FindFirstDescendant(cf => cf.ByAutomationId("SortInfo"));
            string sortText = sortInfo == null ? "<missing>" : sortInfo.Name;
            Check("clicking the header sorts the column", sortText.StartsWith("sort:Name"), sortText);

            AutomationElement pager = window.FindFirstDescendant(cf => cf.ByAutomationId("DemoPager"));
            Check("host exposes the pager", pager != null, pager == null ? "missing" : "ok");
            if (pager == null) return;

            AutomationElement page2 = pager.FindFirstDescendant(cf => cf.ByName("2"));
            Check("pager exposes page 2", page2 != null, page2 == null ? "missing" : "ok");
            if (page2 == null) return;

            page2.Click();
            Thread.Sleep(400);

            AutomationElement rowInfo = window.FindFirstDescendant(cf => cf.ByAutomationId("RowInfo"));
            string rowText = rowInfo == null ? "<missing>" : rowInfo.Name;
            Check("paging shows the second page", rowText == "page:2:2", rowText);
        }
        private static void CheckEdgeFlipClicks(Window window, UIA3Automation automation)
        {
            // The host window sits on the work area's bottom edge, so these fields only have the
            // window chrome below them: the panel has to flip above the field. The item/button
            // rectangles are asserted against the field's top, not the popup flag, because that is
            // what a user sees (the flag-only assertion is what let the old defect pass).
            AutomationElement field = window.FindFirstDescendant(cf => cf.ByAutomationId("EdgeSelect"));
            Check("host exposes the edge select", field != null, field == null ? "missing" : "ok");
            if (field == null) return;

            AutomationElement item = null;
            for (int attempt = 0; attempt < 3 && item == null; attempt++)
            {
                ClickCenter(field);
                Thread.Sleep(450);
                item = WaitForElement(delegate
                {
                    return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("edge-item-6"));
                }, 1200);
            }
            Check("edge select popup opens on click", item != null, item == null ? "no popup" : "ok");
            if (item == null) return;

            var itemRect = item.BoundingRectangle;
            var fieldRect = field.BoundingRectangle;
            Check("edge select panel flips above the field",
                itemRect.Bottom <= fieldRect.Top + 1,
                "item bottom=" + itemRect.Bottom + ", field top=" + fieldRect.Top);

            // UIA reports the list item's clickable point on its top edge, which lands on the row
            // above; click the middle of the rectangle so the test presses the row it names.
            Mouse.Click(new System.Drawing.Point(itemRect.Left + itemRect.Width / 2, itemRect.Top + itemRect.Height / 2), MouseButton.Left);
            Thread.Sleep(450);

            AutomationElement selectValue = window.FindFirstDescendant(cf => cf.ByAutomationId("EdgeSelectValue"));
            string selectText = selectValue == null ? "<missing>" : selectValue.Name;
            Check("clicking the flipped select item updates the field", selectText == "edge-item-6", selectText);

            AutomationElement dateField = window.FindFirstDescendant(cf => cf.ByAutomationId("EdgeDatePicker"));
            Check("host exposes the edge date picker", dateField != null, dateField == null ? "missing" : "ok");
            if (dateField == null) return;

            dateField.Click();
            Thread.Sleep(500);

            AutomationElement today = WaitForElement(delegate
            {
                return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("今天"));
            }, 2000);
            Check("edge date picker calendar opens on click", today != null, today == null ? "no calendar" : "ok");
            if (today == null) return;

            var todayRect = today.BoundingRectangle;
            var dateRect = dateField.BoundingRectangle;
            Check("edge date picker panel flips above the field",
                todayRect.Bottom <= dateRect.Top + 1,
                "today bottom=" + todayRect.Bottom + ", field top=" + dateRect.Top);

            today.Click();
            Thread.Sleep(450);

            AutomationElement dateValue = window.FindFirstDescendant(cf => cf.ByAutomationId("EdgeDateValue"));
            string expected = DateTime.Today.ToString("yyyy-MM-dd");
            string dateText = dateValue == null ? "<missing>" : dateValue.Name;
            Check("clicking the flipped calendar updates the date field", dateText == expected,
                dateText + " expected " + expected);
        }

        private static void CheckTreeAsyncLoad(Window window, UIA3Automation automation)
        {
            AutomationElement tree = window.FindFirstDescendant(cf => cf.ByAutomationId("HostTree"));
            Check("host exposes the tree", tree != null, tree == null ? "missing" : "ok");
            if (tree == null) return;

            AutomationElement root = WaitForElement(delegate
            {
                return tree.FindFirstDescendant(cf => cf.ByName("root-node"));
            }, 1500);
            Check("tree shows the root node", root != null, root == null ? "missing" : "ok");
            if (root == null) return;

            // WPF's TreeViewItem does not expose its expander toggle to UIA; double-clicking the
            // header row is the standard pointer gesture that expands it.
            root.DoubleClick();

            AutomationElement child = WaitForElement(delegate
            {
                return tree.FindFirstDescendant(cf => cf.ByName("async-child-2"));
            }, 3000);
            Check("expanding the lazy tree node loads children asynchronously", child != null,
                child == null ? "no child" : "ok");
            if (child == null) return;

            child.Click();
            Thread.Sleep(400);

            AutomationElement info = window.FindFirstDescendant(cf => cf.ByAutomationId("TreeInfo"));
            string text = info == null ? "<missing>" : info.Name;
            Check("clicking an async tree child selects it", text == "node:async-child-2", text);
        }

        private static bool EnsureTargetForeground(Application app)
        {
            return app != null && Native.ForegroundProcessId() == (uint)app.ProcessId;
        }

        private static void CheckKeyboardFlow(Window window, UIA3Automation automation, Application app)
        {
            bool activated = Activate(window, app) && EnsureTargetForeground(app);
            Check("window is foreground again before keyboard input", activated, activated ? "ok" : "not foreground");
            if (!activated) return;

            // Only the starting focus is set programmatically; everything after is real key input.
            AutomationElement input = window.FindFirstDescendant(cf => cf.ByAutomationId("KeyInput"));
            Check("host exposes the keyboard form field", input != null, input == null ? "missing" : "ok");
            if (input == null) return;

            for (int attempt = 0; attempt < 5 && FocusedId(automation) != "KeyInput"; attempt++)
            {
                input.Focus();
                Thread.Sleep(250);
            }
            bool keyInputFocused = EnsureTargetForeground(app) && FocusedId(automation) == "KeyInput";
            Check("form field takes keyboard focus", keyInputFocused, FocusedId(automation));
            if (!keyInputFocused) return;

            Native.TypeText("hello");
            Thread.Sleep(250);
            string typed = input.Patterns.Value.Pattern.Value.Value;
            Check("typing fills the form field", typed == "hello", typed);

            if (!EnsureTargetForeground(app)) { Check("Tab moves to the next form field", false, "lost foreground"); return; }
            Native.PressKey(0x09);
            Thread.Sleep(250);
            bool keyNoteFocused = EnsureTargetForeground(app) && FocusedId(automation) == "KeyNote";
            Check("Tab moves to the next form field", keyNoteFocused, FocusedId(automation));
            if (!keyNoteFocused) return;

            Native.TypeText("world");
            Thread.Sleep(250);
            AutomationElement note = window.FindFirstDescendant(cf => cf.ByAutomationId("KeyNote"));
            string noteText = note == null ? "<missing>" : note.Patterns.Value.Pattern.Value.Value;
            Check("typing fills the second form field", noteText == "world", noteText);

            if (!EnsureTargetForeground(app)) { Check("Tab reaches the form submit button", false, "lost foreground"); return; }
            Native.PressKey(0x09);
            Thread.Sleep(250);
            bool modalBtnFocused = EnsureTargetForeground(app) && FocusedId(automation) == "KeyModalButton";
            Check("Tab reaches the form submit button", modalBtnFocused, FocusedId(automation));
            if (!modalBtnFocused) return;

            Native.PressKey(0x0D);
            AutomationElement ok = WaitForElement(delegate
            {
                return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("确定"));
            }, 2500);
            Check("Enter on the form button opens the modal", ok != null, ok == null ? "no modal" : "ok");
            if (ok == null) return;

            Native.PressKey(0x1B);
            bool closed = WaitFor(delegate
            {
                return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("确定")) == null;
            }, 2500);
            Check("Esc closes the modal", closed, closed ? "closed" : "still open");
            Thread.Sleep(300);
            Check("closing the modal restores keyboard focus", FocusedId(automation) == "KeyModalButton", FocusedId(automation));

            Native.PressKey(0x0D);
            ok = WaitForElement(delegate
            {
                return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("确定"));
            }, 2500);
            if (ok == null)
            {
                Check("modal reopens from the keyboard", false, "no modal");
                return;
            }

            bool onOk = false;
            for (int i = 0; i < 4 && !onOk; i++)
            {
                Thread.Sleep(200);
                AutomationElement focused = SafeFocused(automation);
                onOk = focused != null && focused.Name == "确定";
                if (!onOk) Native.PressKey(0x09);
            }
            Check("Tab reaches the modal confirm button", onOk, onOk ? "ok" : "not reached");
            if (!onOk)
            {
                Native.PressKey(0x1B);
                return;
            }

            Native.PressKey(0x0D);
            bool closedAgain = WaitFor(delegate
            {
                return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("确定")) == null;
            }, 2500);
            Check("Enter confirms the modal", closedAgain, closedAgain ? "closed" : "still open");

            AutomationElement keyResult = window.FindFirstDescendant(cf => cf.ByAutomationId("KeyResult"));
            string modalResult = keyResult == null ? "<missing>" : keyResult.Name;
            Check("modal confirm callback runs from the keyboard", modalResult == "modal-ok", modalResult);

            Thread.Sleep(300);
            Native.PressKey(0x09);
            Thread.Sleep(250);
            Check("Tab moves from the button to the dropdown", FocusedId(automation) == "KeyDropdown", FocusedId(automation));

            Native.PressKey(0x0D);
            AutomationElement menu = WaitForElement(delegate
            {
                return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("menu-alpha"));
            }, 2000);
            Check("Enter opens the dropdown menu", menu != null, menu == null ? "no menu" : "ok");
            if (menu == null) return;

            Native.PressKey(0x1B);
            bool menuClosed = WaitFor(delegate
            {
                return !IsOnScreen(automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("menu-alpha")));
            }, 2000);
            Check("Esc closes the dropdown menu", menuClosed, menuClosed ? "closed" : "still open");
            Thread.Sleep(250);
            Check("dropdown keeps keyboard focus after Esc", FocusedId(automation) == "KeyDropdown", FocusedId(automation));

            Native.PressKey(0x0D);
            menu = WaitForElement(delegate
            {
                return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("menu-alpha"));
            }, 2000);
            if (menu == null)
            {
                Check("dropdown reopens from the keyboard", false, "no menu");
                return;
            }

            Thread.Sleep(200);
            Native.PressKey(0x28);
            Thread.Sleep(150);
            Native.PressKey(0x28);
            Thread.Sleep(200);
            Native.PressKey(0x0D);
            Thread.Sleep(500);

            keyResult = window.FindFirstDescendant(cf => cf.ByAutomationId("KeyResult"));
            string menuResult = keyResult == null ? "<missing>" : keyResult.Name;
            Check("arrows move the highlight and Enter invokes the item", menuResult == "menu:menu-beta", menuResult);

            bool menuGone = WaitFor(delegate
            {
                return !IsOnScreen(automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("menu-beta")));
            }, 1500);
            Check("choosing an item closes the dropdown menu", menuGone, menuGone ? "closed" : "still open");
        }

        private static bool IsOnScreen(AutomationElement element)
        {
            if (element == null) return false;

            try
            {
                var rect = element.BoundingRectangle;
                return !element.IsOffscreen && rect.Width > 0 && rect.Height > 0;
            }
            catch
            {
                return false;
            }
        }
        private static AutomationElement WaitForElement(Func<AutomationElement> probe, int timeoutMs)
        {
            AutomationElement found = null;
            WaitFor(delegate
            {
                found = probe();
                return found != null;
            }, timeoutMs);
            return found;
        }

        private static AutomationElement SafeFocused(UIA3Automation automation)
        {
            try
            {
                return automation.FocusedElement();
            }
            catch
            {
                return null;
            }
        }

        private static string FocusedId(UIA3Automation automation)
        {
            AutomationElement focused = SafeFocused(automation);
            if (focused == null) return "<none>";

            try
            {
                string id = focused.Properties.AutomationId.ValueOrDefault;
                if (!string.IsNullOrEmpty(id)) return id;
                return focused.Name ?? "<none>";
            }
            catch
            {
                return "<error>";
            }
        }

        private static void ClickCenter(AutomationElement element)
        {
            var r = element.BoundingRectangle;
            Mouse.Click(new System.Drawing.Point(r.Left + r.Width / 2, r.Top + r.Height / 2), MouseButton.Left);
        }

        private static bool WaitFor(Func<bool> condition, int timeoutMs)
        {
            int waited = 0;
            while (waited < timeoutMs)
            {
                if (condition()) return true;
                System.Threading.Thread.Sleep(100);
                waited += 100;
            }
            return false;
        }

        private static string ResolveHost(string[] args)
        {
            if (args.Length > 0 && File.Exists(args[0])) return args[0];

            string preferredConfig = AppContext.BaseDirectory.IndexOf(
                Path.DirectorySeparatorChar + "Release" + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase) >= 0 ? "Release" : "Debug";
            string fallbackConfig = preferredConfig == "Release" ? "Debug" : "Release";

            DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 6 && dir != null; i++)
            {
                string preferred = Path.Combine(dir.FullName, "tests", "Antd.Wpf.UiHost", "bin", preferredConfig, "net8.0-windows", "Antd.Wpf.UiHost.exe");
                if (File.Exists(preferred)) return preferred;
                string fallback = Path.Combine(dir.FullName, "tests", "Antd.Wpf.UiHost", "bin", fallbackConfig, "net8.0-windows", "Antd.Wpf.UiHost.exe");
                if (File.Exists(fallback)) return fallback;
                dir = dir.Parent;
            }
            return null;
        }

        private static void Check(string name, bool ok, string actual)
        {
            _checks++;
            if (!ok) _failures++;

            Console.WriteLine((ok ? "  . " : "  x ") + name + (ok ? string.Empty : "  (actual: " + actual + ")"));
            if (!ok) Console.WriteLine("  FAIL " + name + " (actual: " + actual + ")");
        }
    }
}
