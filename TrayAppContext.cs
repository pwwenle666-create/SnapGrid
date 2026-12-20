using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SnapGrid
{
    public class TrayAppContext : ApplicationContext
    {
        private const int HOTKEY_OVERLAY_ID = 1;
        private const int HOTKEY_AUTOTILE_ID = 2;

        private sealed class HotkeyWindow : NativeWindow, IDisposable
        {
            public event Action<int> HotkeyPressed;

            public HotkeyWindow()
            {
                CreateParams cp = new CreateParams();
                cp.Caption = "SnapGridHotkeyWindow";
                CreateHandle(cp);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == Win32.WM_HOTKEY)
                {
                    int id = m.WParam.ToInt32();
                    if (HotkeyPressed != null)
                    {
                        HotkeyPressed(id);
                    }
                    return;
                }
                base.WndProc(ref m);
            }

            public void Dispose()
            {
                if (Handle != IntPtr.Zero)
                {
                    DestroyHandle();
                }
            }
        }

        private readonly AppConfig config;
        private readonly WindowManager windowManager = new WindowManager();
        private readonly HotkeyWindow hotkeyWindow = new HotkeyWindow();
        private readonly NotifyIcon notifyIcon;
        private readonly ContextMenuStrip trayMenu;
        private readonly Timer fgTrackerTimer;
        private readonly Control uiDispatcher;

        private OverlayForm activeOverlay;
        private IntPtr lastValidForeground = IntPtr.Zero;
        private IntPtr mouseHookHandle = IntPtr.Zero;
        private readonly Win32.LowLevelMouseProc mouseHookProc;
        private Icon trayIconGraphic;
        private bool overlayHotkeyRegistered = false;
        private bool autoTileHotkeyRegistered = false;

        public TrayAppContext()
        {
            config = AppConfig.Load();
            mouseHookProc = MouseHookCallback;

            uiDispatcher = new Control();
            IntPtr ensureHandle = uiDispatcher.Handle;
            if (ensureHandle == IntPtr.Zero)
            {
                // Ensure dispatcher handle exists for safe BeginInvoke from mouse hook.
            }

            hotkeyWindow.HotkeyPressed += OnHotkeyPressed;

            trayIconGraphic = BuildTrayIcon();
            trayMenu = new ContextMenuStrip();
            trayMenu.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            RebuildTrayMenu();

            notifyIcon = new NotifyIcon();
            notifyIcon.Icon = trayIconGraphic;
            notifyIcon.Text = "SnapGrid 灵动分屏（点击打开画框）";
            notifyIcon.ContextMenuStrip = trayMenu;
            notifyIcon.Visible = true;
            notifyIcon.MouseClick += NotifyIcon_MouseClick;

            fgTrackerTimer = new Timer();
            fgTrackerTimer.Interval = 250;
            fgTrackerTimer.Tick += TrackForegroundWindow;
            fgTrackerTimer.Start();

            RegisterHooksAndHotkeys();

            string hkLabel = config.OverlayHotkey == "Alt+Q" ? "Alt+Q" : "Alt+Space";
            notifyIcon.ShowBalloonTip(
                3500,
                "SnapGrid 灵动分屏已启动",
                string.Format("点击托盘图标、按 {0}，或按住 Alt + 鼠标中键/右键随手画框分屏。", hkLabel),
                ToolTipIcon.Info);
        }

        private void TrackForegroundWindow(object sender, EventArgs e)
        {
            if (activeOverlay != null && !activeOverlay.IsDisposed)
            {
                return;
            }
            IntPtr fg = Win32.GetForegroundWindow();
            IntPtr ownHandle = activeOverlay != null ? activeOverlay.Handle : IntPtr.Zero;
            if (Win32.IsUserWindow(fg, ownHandle, Process.GetCurrentProcess().Id))
            {
                lastValidForeground = fg;
            }
        }

        private void RegisterHooksAndHotkeys()
        {
            UnregisterHotkeys();
            UninstallMouseHook();

            if (config.EnableOverlayHotkey)
            {
                int vk = (config.OverlayHotkey == "Alt+Q") ? (int)Keys.Q : Win32.VK_SPACE;
                overlayHotkeyRegistered = Win32.RegisterHotKey(hotkeyWindow.Handle, HOTKEY_OVERLAY_ID, Win32.MOD_ALT | Win32.MOD_NOREPEAT, vk);
                if (!overlayHotkeyRegistered)
                {
                    // Fallback info balloon so user knows if another app owns Alt+Space.
                    notifyIcon.ShowBalloonTip(
                        4000,
                        "快捷键提示",
                        string.Format("{0} 已被其他软件占用，可到设置切换为 Alt+Q，或直接用 Alt+鼠标中键/右键画框。", config.OverlayHotkey),
                        ToolTipIcon.Warning);
                }
            }

            if (config.EnableAltA)
            {
                autoTileHotkeyRegistered = Win32.RegisterHotKey(hotkeyWindow.Handle, HOTKEY_AUTOTILE_ID, Win32.MOD_ALT | Win32.MOD_NOREPEAT, (int)Keys.A);
            }

            if (config.EnableAltMouseDrag)
            {
                InstallMouseHook();
            }

            string tip = config.EnableOverlayHotkey
                ? string.Format("SnapGrid 灵动分屏 ({0} / Alt+鼠标拖)", config.OverlayHotkey)
                : "SnapGrid 灵动分屏 (点击打开 / Alt+鼠标拖)";
            if (tip.Length > 63)
            {
                tip = tip.Substring(0, 63);
            }
            notifyIcon.Text = tip;
        }

        private void UnregisterHotkeys()
        {
            if (overlayHotkeyRegistered)
            {
                Win32.UnregisterHotKey(hotkeyWindow.Handle, HOTKEY_OVERLAY_ID);
                overlayHotkeyRegistered = false;
            }
            if (autoTileHotkeyRegistered)
            {
                Win32.UnregisterHotKey(hotkeyWindow.Handle, HOTKEY_AUTOTILE_ID);
                autoTileHotkeyRegistered = false;
            }
        }

        private void InstallMouseHook()
        {
            if (mouseHookHandle != IntPtr.Zero)
            {
                return;
            }
            try
            {
                using (Process curProc = Process.GetCurrentProcess())
                using (ProcessModule curMod = curProc.MainModule)
                {
                    mouseHookHandle = Win32.SetWindowsHookEx(
                        Win32.WH_MOUSE_LL,
                        mouseHookProc,
                        Win32.GetModuleHandle(curMod.ModuleName),
                        0);
                }
            }
            catch
            {
                mouseHookHandle = IntPtr.Zero;
            }
        }

        private void UninstallMouseHook()
        {
            if (mouseHookHandle != IntPtr.Zero)
            {
                Win32.UnhookWindowsHookEx(mouseHookHandle);
                mouseHookHandle = IntPtr.Zero;
            }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                OverlayForm ov = activeOverlay;
                bool instantActive = (ov != null && !ov.IsDisposed && ov.IsInstantHookDragActive);

                if (instantActive)
                {
                    if (msg == Win32.WM_MOUSEMOVE)
                    {
                        Win32.MSLLHOOKSTRUCT hsMove = (Win32.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Win32.MSLLHOOKSTRUCT));
                        Point ptMove = new Point(hsMove.pt.X, hsMove.pt.Y);
                        uiDispatcher.BeginInvoke(new Action(delegate
                        {
                            if (activeOverlay != null && !activeOverlay.IsDisposed && activeOverlay.IsInstantHookDragActive)
                            {
                                activeOverlay.HandleHookMouseMove(ptMove);
                            }
                        }));
                    }
                    else if ((msg == Win32.WM_MBUTTONUP && ov.InstantDragButton == MouseButtons.Middle) ||
                             (msg == Win32.WM_RBUTTONUP && ov.InstantDragButton == MouseButtons.Right))
                    {
                        Win32.MSLLHOOKSTRUCT hsUp = (Win32.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Win32.MSLLHOOKSTRUCT));
                        Point ptUp = new Point(hsUp.pt.X, hsUp.pt.Y);
                        uiDispatcher.BeginInvoke(new Action(delegate
                        {
                            if (activeOverlay != null && !activeOverlay.IsDisposed && activeOverlay.IsInstantHookDragActive)
                            {
                                activeOverlay.HandleHookMouseUp(ptUp);
                            }
                        }));
                        return new IntPtr(1);
                    }
                }
                else if ((msg == Win32.WM_MBUTTONDOWN || msg == Win32.WM_RBUTTONDOWN) && Win32.IsAltPressed())
                {
                    Win32.MSLLHOOKSTRUCT hsDown = (Win32.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Win32.MSLLHOOKSTRUCT));
                    Point ptDown = new Point(hsDown.pt.X, hsDown.pt.Y);
                    Screen scr = Screen.FromPoint(ptDown);
                    if (!Win32.IsFullscreenAppActive(scr, IntPtr.Zero))
                    {
                        MouseButtons btn = (msg == Win32.WM_MBUTTONDOWN) ? MouseButtons.Middle : MouseButtons.Right;
                        uiDispatcher.BeginInvoke(new Action(delegate
                        {
                            OpenOverlayInstantDrag(ptDown, btn);
                        }));
                        return new IntPtr(1);
                    }
                }
            }
            return Win32.CallNextHookEx(mouseHookHandle, nCode, wParam, lParam);
        }

        private void OnHotkeyPressed(int id)
        {
            Screen scr = Screen.FromPoint(Cursor.Position);
            IntPtr ownHandle = (activeOverlay != null && !activeOverlay.IsDisposed) ? activeOverlay.Handle : IntPtr.Zero;

            if (id == HOTKEY_OVERLAY_ID)
            {
                if (activeOverlay != null && !activeOverlay.IsDisposed)
                {
                    activeOverlay.CloseOverlay();
                    return;
                }
                if (Win32.IsFullscreenAppActive(scr, ownHandle))
                {
                    return;
                }
                OpenOverlay(scr, ResolveTargetWindow());
            }
            else if (id == HOTKEY_AUTOTILE_ID)
            {
                if (Win32.IsFullscreenAppActive(scr, ownHandle))
                {
                    return;
                }
                if (activeOverlay != null && !activeOverlay.IsDisposed)
                {
                    activeOverlay.CloseOverlay();
                }
                int moved;
                LayoutPreset preset = windowManager.CycleAutoTile(scr, config.GapPx, IntPtr.Zero, ResolveTargetWindow(), out moved);
                if (moved > 0)
                {
                    ShowNotice(string.Format("自动拼图：{0}（{1} 个窗口）", WindowManager.GetPresetDisplayName(preset), moved));
                }
            }
        }

        private IntPtr ResolveTargetWindow()
        {
            IntPtr ownHandle = (activeOverlay != null && !activeOverlay.IsDisposed) ? activeOverlay.Handle : IntPtr.Zero;
            IntPtr fg = Win32.GetForegroundWindow();
            if (Win32.IsUserWindow(fg, ownHandle, Process.GetCurrentProcess().Id))
            {
                lastValidForeground = fg;
                return fg;
            }
            if (lastValidForeground != IntPtr.Zero && Win32.IsUserWindow(lastValidForeground, ownHandle, Process.GetCurrentProcess().Id))
            {
                return lastValidForeground;
            }
            return IntPtr.Zero;
        }

        private void NotifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Screen scr = Screen.FromPoint(Cursor.Position);
                if (activeOverlay != null && !activeOverlay.IsDisposed)
                {
                    activeOverlay.CloseOverlay();
                    return;
                }
                OpenOverlay(scr, ResolveTargetWindow());
            }
        }

        private void OpenOverlay(Screen screen, IntPtr preferredTarget)
        {
            if (activeOverlay != null && !activeOverlay.IsDisposed)
            {
                activeOverlay.CloseOverlay();
            }
            activeOverlay = new OverlayForm(
                config,
                windowManager,
                screen,
                preferredTarget,
                OpenSettings,
                ShowNotice,
                RebuildTrayMenu);
            activeOverlay.FormClosed += delegate
            {
                OverlayForm ov = activeOverlay;
                activeOverlay = null;
                if (ov != null)
                {
                    ov.Dispose();
                }
            };
            activeOverlay.Show();
            activeOverlay.Activate();
        }

        private void OpenOverlayInstantDrag(Point screenStartPt, MouseButtons button)
        {
            if (activeOverlay != null && !activeOverlay.IsDisposed)
            {
                return;
            }
            Screen scr = Screen.FromPoint(screenStartPt);
            IntPtr target = ResolveTargetWindow();
            OpenOverlay(scr, target);
            if (activeOverlay != null && !activeOverlay.IsDisposed)
            {
                activeOverlay.BeginInstantDrag(screenStartPt, button);
            }
        }

        private void ShowNotice(string text)
        {
            if (notifyIcon != null && !string.IsNullOrEmpty(text))
            {
                notifyIcon.ShowBalloonTip(1600, "SnapGrid", text, ToolTipIcon.None);
            }
        }

        private void OpenSettings()
        {
            using (SettingsForm dlg = new SettingsForm(config))
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    RegisterHooksAndHotkeys();
                    RebuildTrayMenu();
                }
            }
        }

        private void RebuildTrayMenu()
        {
            trayMenu.Items.Clear();

            string hkLabel = config.OverlayHotkey == "Alt+Q" ? "Alt+Q" : "Alt+Space";
            ToolStripMenuItem openItem = new ToolStripMenuItem(string.Format("打开灵动分屏画框 ({0})", hkLabel));
            openItem.Font = new Font(trayMenu.Font, FontStyle.Bold);
            openItem.Click += delegate { OpenOverlay(Screen.FromPoint(Cursor.Position), ResolveTargetWindow()); };
            trayMenu.Items.Add(openItem);

            trayMenu.Items.Add(new ToolStripSeparator());

            // Quick layout presets.
            AddPresetMenuItem(LayoutPreset.Split5050);
            AddPresetMenuItem(LayoutPreset.MainSub6733);
            AddPresetMenuItem(LayoutPreset.LeftMainRightTwo);
            AddPresetMenuItem(LayoutPreset.Grid2x2);
            AddPresetMenuItem(LayoutPreset.ThreeColumns);

            trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem swapItem = new ToolStripMenuItem("互换/轮换当前窗口位置");
            swapItem.Click += delegate
            {
                int n = windowManager.SwapWindows(Screen.FromPoint(Cursor.Position), IntPtr.Zero);
                if (n > 0) ShowNotice(string.Format("已互换 {0} 个窗口", n));
            };
            trayMenu.Items.Add(swapItem);

            ToolStripMenuItem shiftLeftItem = new ToolStripMenuItem("分界线左移 5%");
            shiftLeftItem.Click += delegate
            {
                windowManager.ShiftDivider(Screen.FromPoint(Cursor.Position), config.GapPx, IntPtr.Zero, -0.05);
            };
            trayMenu.Items.Add(shiftLeftItem);

            ToolStripMenuItem shiftRightItem = new ToolStripMenuItem("分界线右移 5%");
            shiftRightItem.Click += delegate
            {
                windowManager.ShiftDivider(Screen.FromPoint(Cursor.Position), config.GapPx, IntPtr.Zero, 0.05);
            };
            trayMenu.Items.Add(shiftRightItem);

            ToolStripMenuItem pinItem = new ToolStripMenuItem("置顶 / 取消置顶当前窗口");
            pinItem.Click += delegate
            {
                IntPtr t = ResolveTargetWindow();
                if (t != IntPtr.Zero)
                {
                    bool nowTop = Win32.ToggleTopMost(t);
                    ShowNotice(nowTop ? "已置顶当前窗口" : "已取消窗口置顶");
                }
            };
            trayMenu.Items.Add(pinItem);

            ToolStripMenuItem undoItem = new ToolStripMenuItem("撤回上一次分屏");
            undoItem.Click += delegate
            {
                int n = windowManager.Undo();
                if (n > 0) ShowNotice(string.Format("已撤回 {0} 个窗口", n));
            };
            trayMenu.Items.Add(undoItem);

            trayMenu.Items.Add(new ToolStripSeparator());

            // Quick Grid Density submenu.
            ToolStripMenuItem gridMenu = new ToolStripMenuItem("网格密度");
            AddGridOption(gridMenu, 6, 4, "6 × 4（默认）");
            AddGridOption(gridMenu, 8, 4, "8 × 4（宽屏）");
            AddGridOption(gridMenu, 12, 6, "12 × 6（精细）");
            trayMenu.Items.Add(gridMenu);

            // Snapshots submenu.
            ToolStripMenuItem snapMenu = new ToolStripMenuItem("布局快照");
            if (config.Snapshots.Count == 0)
            {
                ToolStripMenuItem emptyItem = new ToolStripMenuItem("（暂无快照，可在画框顶栏保存）");
                emptyItem.Enabled = false;
                snapMenu.DropDownItems.Add(emptyItem);
            }
            else
            {
                for (int i = 0; i < config.Snapshots.Count; i++)
                {
                    LayoutSnapshot snap = config.Snapshots[i];
                    ToolStripMenuItem restoreItem = new ToolStripMenuItem(string.Format("还原：{0}", snap.Name));
                    restoreItem.Click += delegate
                    {
                        int n = windowManager.RestoreSnapshot(snap, IntPtr.Zero);
                        if (n > 0) ShowNotice(string.Format("已还原快照「{0}」", snap.Name));
                    };
                    snapMenu.DropDownItems.Add(restoreItem);
                }
            }
            trayMenu.Items.Add(snapMenu);

            trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem autoStartItem = new ToolStripMenuItem("开机自动启动");
            autoStartItem.Checked = AppConfig.GetAutoStart();
            autoStartItem.Click += delegate
            {
                bool next = !AppConfig.GetAutoStart();
                AppConfig.SetAutoStart(next);
                autoStartItem.Checked = next;
                ShowNotice(next ? "已开启开机自启" : "已关闭开机自启");
            };
            trayMenu.Items.Add(autoStartItem);

            ToolStripMenuItem settingsItem = new ToolStripMenuItem("设置...");
            settingsItem.Click += delegate { OpenSettings(); };
            trayMenu.Items.Add(settingsItem);

            if (!Win32.IsRunningAsAdmin())
            {
                ToolStripMenuItem adminItem = new ToolStripMenuItem("以管理员身份重启（支持高权限窗口）");
                adminItem.Click += delegate
                {
                    if (Win32.RestartAsAdmin())
                    {
                        ExitApp();
                    }
                };
                trayMenu.Items.Add(adminItem);
            }

            trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出 SnapGrid");
            exitItem.Click += delegate { ExitApp(); };
            trayMenu.Items.Add(exitItem);
        }

        private void AddPresetMenuItem(LayoutPreset preset)
        {
            ToolStripMenuItem item = new ToolStripMenuItem("一键排布：" + WindowManager.GetPresetDisplayName(preset));
            item.Click += delegate
            {
                int n = windowManager.ApplyPreset(preset, Screen.FromPoint(Cursor.Position), config.GapPx, IntPtr.Zero, ResolveTargetWindow());
                if (n > 0)
                {
                    ShowNotice(string.Format("已应用「{0}」({1} 窗)", WindowManager.GetPresetDisplayName(preset), n));
                }
            };
            trayMenu.Items.Add(item);
        }

        private void AddGridOption(ToolStripMenuItem parent, int cols, int rows, string label)
        {
            ToolStripMenuItem opt = new ToolStripMenuItem(label);
            opt.Checked = (config.GridCols == cols && config.GridRows == rows);
            opt.Click += delegate
            {
                config.GridCols = cols;
                config.GridRows = rows;
                config.Save();
                RebuildTrayMenu();
                ShowNotice(string.Format("已切换网格密度为 {0}×{1}", cols, rows));
            };
            parent.DropDownItems.Add(opt);
        }

        private void ExitApp()
        {
            if (activeOverlay != null && !activeOverlay.IsDisposed)
            {
                activeOverlay.CloseOverlay();
            }
            fgTrackerTimer.Stop();
            UnregisterHotkeys();
            UninstallMouseHook();
            notifyIcon.Visible = false;
            ExitThread();
        }

        private static Icon BuildTrayIcon()
        {
            try
            {
                Icon extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (extracted != null)
                {
                    return extracted;
                }
            }
            catch
            {
            }

            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Rounded dark slate background.
                using (GraphicsPath bg = RoundedRect(new Rectangle(1, 1, 30, 30), 7))
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(1, 1, 30, 30), Color.FromArgb(30, 58, 138), Color.FromArgb(15, 23, 42), LinearGradientMode.ForwardDiagonal))
                {
                    g.FillPath(br, bg);
                }

                // Modern asymmetric 3-pane grid icon inside.
                using (SolidBrush leftBr = new SolidBrush(Color.FromArgb(56, 189, 248)))
                using (SolidBrush rightTopBr = new SolidBrush(Color.FromArgb(186, 230, 253)))
                using (SolidBrush rightBotBr = new SolidBrush(Color.FromArgb(125, 211, 252)))
                using (GraphicsPath p1 = RoundedRect(new Rectangle(6, 6, 10, 20), 2))
                using (GraphicsPath p2 = RoundedRect(new Rectangle(18, 6, 8, 9), 2))
                using (GraphicsPath p3 = RoundedRect(new Rectangle(18, 17, 8, 9), 2))
                {
                    g.FillPath(leftBr, p1);
                    g.FillPath(rightTopBr, p2);
                    g.FillPath(rightBotBr, p3);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    Win32.DestroyIcon(hIcon);
                }
            }
        }

        private static GraphicsPath RoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            Rectangle arc = new Rectangle(rect.Location, new Size(d, d));
            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - d;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - d;
            path.AddArc(arc, 0, 90);
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                fgTrackerTimer.Stop();
                fgTrackerTimer.Dispose();
                UnregisterHotkeys();
                UninstallMouseHook();
                hotkeyWindow.Dispose();
                notifyIcon.Dispose();
                trayMenu.Dispose();
                uiDispatcher.Dispose();
                if (trayIconGraphic != null)
                {
                    trayIconGraphic.Dispose();
                    trayIconGraphic = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
