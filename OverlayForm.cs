using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SnapGrid
{
    public class OverlayForm : Form
    {
        private class ActionButton
        {
            public string Text;
            public Rectangle Bounds;
            public Action OnClick;
            public bool IsDanger;
            public bool IsPrimary;
            public bool IsActive;
            public bool IsSeparatorAfter;
        }

        private class WindowChip
        {
            public WindowInfo Info;
            public Rectangle Bounds;
        }

        private readonly AppConfig config;
        private readonly WindowManager windowManager;
        private readonly Screen targetScreen;
        private readonly Action openSettingsAction;
        private readonly Action<string> notifyAction;
        private readonly Action onConfigChanged;

        private readonly List<ActionButton> actionButtons = new List<ActionButton>();
        private readonly List<WindowChip> windowChips = new List<WindowChip>();
        private List<WindowInfo> candidateWindows = new List<WindowInfo>();
        private int selectedChipIndex = 0;

        private Rectangle topBarBounds;
        private Rectangle gridBounds;
        private Rectangle continuousBtnBounds;

        private bool isDragging = false;
        private bool isInstantHookDrag = false;
        private MouseButtons instantDragButton = MouseButtons.None;
        private Point dragStartScreenPt;
        private Point dragStartCell = new Point(-1, -1);
        private Point dragEndCell = new Point(-1, -1);
        private Point hoverCell = new Point(-1, -1);
        private int hoverBtnIndex = -1;
        private int hoverChipIndex = -1;
        private bool hoverContinuous = false;
        private ContextMenuStrip snapshotMenu;
        private bool closing = false;
        private string toastText = string.Empty;
        private Timer toastTimer;

        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
        private readonly Font uiBoldFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        private readonly Font smallFont = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular);
        private readonly Font badgeFont = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
        private readonly Font hintFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);

        public bool IsInstantHookDragActive
        {
            get { return isInstantHookDrag && !closing; }
        }

        public MouseButtons InstantDragButton
        {
            get { return instantDragButton; }
        }

        public OverlayForm(
            AppConfig config,
            WindowManager windowManager,
            Screen screen,
            IntPtr preferredTargetHandle,
            Action openSettingsAction,
            Action<string> notifyAction,
            Action onConfigChanged)
        {
            this.config = config;
            this.windowManager = windowManager;
            this.targetScreen = screen ?? Screen.PrimaryScreen;
            this.openSettingsAction = openSettingsAction;
            this.notifyAction = notifyAction;
            this.onConfigChanged = onConfigChanged;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            KeyPreview = true;
            Opacity = 0.90;
            BackColor = Color.FromArgb(18, 22, 31);
            Bounds = this.targetScreen.WorkingArea;
            Cursor = Cursors.Cross;

            toastTimer = new Timer();
            toastTimer.Interval = 1800;
            toastTimer.Tick += delegate
            {
                toastTimer.Stop();
                toastText = string.Empty;
                Invalidate();
            };

            RefreshWindowList(preferredTargetHandle);
            ComputeLayout();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= (int)Win32.WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        public void RefreshWindowList(IntPtr preferredHandle)
        {
            Win32.DisposeWindowIcons(candidateWindows);
            List<WindowInfo> raw = Win32.GetVisibleUserWindows(this.Handle, true);

            // Prefer windows on target screen first while preserving Z-order.
            List<WindowInfo> onScreen = new List<WindowInfo>();
            List<WindowInfo> others = new List<WindowInfo>();
            for (int i = 0; i < raw.Count; i++)
            {
                Rectangle vb = raw[i].VisualBounds;
                Point center = new Point(vb.Left + vb.Width / 2, vb.Top + vb.Height / 2);
                if (targetScreen.Bounds.Contains(center))
                {
                    onScreen.Add(raw[i]);
                }
                else
                {
                    others.Add(raw[i]);
                }
            }

            candidateWindows = new List<WindowInfo>();
            candidateWindows.AddRange(onScreen);
            candidateWindows.AddRange(others);

            selectedChipIndex = 0;
            if (preferredHandle != IntPtr.Zero)
            {
                int found = -1;
                for (int i = 0; i < candidateWindows.Count; i++)
                {
                    if (candidateWindows[i].Handle == preferredHandle)
                    {
                        found = i;
                        break;
                    }
                }
                if (found > 0)
                {
                    WindowInfo w = candidateWindows[found];
                    candidateWindows.RemoveAt(found);
                    candidateWindows.Insert(0, w);
                }
            }
        }

        public WindowInfo GetSelectedWindow()
        {
            if (candidateWindows.Count == 0)
            {
                return null;
            }
            if (selectedChipIndex < 0 || selectedChipIndex >= candidateWindows.Count)
            {
                selectedChipIndex = 0;
            }
            return candidateWindows[selectedChipIndex];
        }

        public void BeginInstantDrag(Point screenStartPoint, MouseButtons button)
        {
            isInstantHookDrag = true;
            instantDragButton = button;
            isDragging = true;
            dragStartScreenPt = screenStartPoint;

            Point localPt = PointToClient(screenStartPoint);
            Point cell = HitTestCellClamped(localPt);
            dragStartCell = cell;
            dragEndCell = cell;
            hoverCell = cell;
            Invalidate();
        }

        public void HandleHookMouseMove(Point screenPt)
        {
            if (!isInstantHookDrag || closing)
            {
                return;
            }
            Point localPt = PointToClient(screenPt);
            Point cell = HitTestCellClamped(localPt);
            if (cell != dragEndCell)
            {
                dragEndCell = cell;
                hoverCell = cell;
                Invalidate();
            }
        }

        public void HandleHookMouseUp(Point screenPt)
        {
            if (!isInstantHookDrag || closing)
            {
                return;
            }

            isInstantHookDrag = false;
            instantDragButton = MouseButtons.None;

            int dx = screenPt.X - dragStartScreenPt.X;
            int dy = screenPt.Y - dragStartScreenPt.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            if (dist < 10.0)
            {
                // Simple Alt + Middle/Right click without drag: keep overlay open for clicking buttons or normal drag.
                isDragging = false;
                dragStartCell = new Point(-1, -1);
                dragEndCell = new Point(-1, -1);
                ShowToast("已打开灵动分屏：拖拽画框，或点击上方按钮");
                Invalidate();
                return;
            }

            Point localPt = PointToClient(screenPt);
            dragEndCell = HitTestCellClamped(localPt);
            CommitDragSnap(Win32.IsShiftPressed());
        }

        private void ShowToast(string msg)
        {
            toastText = msg;
            toastTimer.Stop();
            toastTimer.Start();
            Invalidate();
        }

        private void ComputeLayout()
        {
            int barHeight = 96;
            int barMarginTop = 14;
            int barWidth = Math.Min(Width - 36, 1180);
            int barLeft = (Width - barWidth) / 2;
            topBarBounds = new Rectangle(barLeft, barMarginTop, barWidth, barHeight);

            actionButtons.Clear();
            int padX = 12;
            int row1Y = topBarBounds.Top + 10;
            int btnH = 32;
            int curX = topBarBounds.Left + padX;
            int btnGap = 6;

            WindowInfo sel = GetSelectedWindow();
            bool selTopMost = (sel != null && Win32.IsWindow(sel.Handle) && Win32.IsTopMost(sel.Handle));

            ActionButton[] defs = new ActionButton[]
            {
                MakeBtn("左右 50:50", 84, false, true, false, false, delegate { ApplyPresetAndClose(LayoutPreset.Split5050); }),
                MakeBtn("主副 67:33", 84, false, false, false, false, delegate { ApplyPresetAndClose(LayoutPreset.MainSub6733); }),
                MakeBtn("左大右双", 74, false, false, false, false, delegate { ApplyPresetAndClose(LayoutPreset.LeftMainRightTwo); }),
                MakeBtn("四宫格", 64, false, false, false, false, delegate { ApplyPresetAndClose(LayoutPreset.Grid2x2); }),
                MakeBtn("三等分", 64, false, false, false, true, delegate { ApplyPresetAndClose(LayoutPreset.ThreeColumns); }),
                MakeBtn("互换位置", 72, false, false, false, false, delegate { DoSwap(); }),
                MakeBtn("◀ 调窄", 64, false, false, false, false, delegate { DoShiftDivider(-0.05); }),
                MakeBtn("调宽 ▶", 64, false, false, false, false, delegate { DoShiftDivider(0.05); }),
                MakeBtn(selTopMost ? "取消置顶" : "置顶窗口", 76, false, false, selTopMost, false, delegate { DoToggleTopMost(); }),
                MakeBtn("撤回", 52, false, false, false, false, delegate { DoUndo(); }),
                MakeBtn("快照 ▾", 68, false, false, false, false, delegate { OpenSnapshotMenu(); }),
                MakeBtn("设置", 52, false, false, false, false, delegate { OpenSettingsFromOverlay(); }),
                MakeBtn("✕", 34, true, false, false, false, delegate { CloseOverlay(); })
            };

            // Measure if total exceeds barWidth and scale slightly if needed.
            int totalW = padX * 2;
            for (int i = 0; i < defs.Length; i++)
            {
                totalW += defs[i].Bounds.Width;
                if (i < defs.Length - 1)
                {
                    totalW += btnGap + (defs[i].IsSeparatorAfter ? 10 : 0);
                }
            }
            double scale = 1.0;
            if (totalW > topBarBounds.Width)
            {
                scale = (double)(topBarBounds.Width - padX * 2 - 10) / (totalW - padX * 2);
            }

            for (int i = 0; i < defs.Length; i++)
            {
                int w = Math.Max(28, (int)Math.Floor(defs[i].Bounds.Width * scale));
                defs[i].Bounds = new Rectangle(curX, row1Y, w, btnH);
                actionButtons.Add(defs[i]);
                curX += w + btnGap;
                if (defs[i].IsSeparatorAfter)
                {
                    curX += 10;
                }
            }

            // Row 2: Target Window Chips + Continuous toggle button on right.
            int row2Y = topBarBounds.Top + 52;
            int row2H = 32;
            int contW = 114;
            continuousBtnBounds = new Rectangle(topBarBounds.Right - padX - contW, row2Y, contW, row2H);

            windowChips.Clear();
            int chipX = topBarBounds.Left + padX;
            int availW = continuousBtnBounds.Left - chipX - 12;
            int maxChips = Math.Min(6, candidateWindows.Count);
            if (maxChips > 0 && availW > 80)
            {
                int chipW = Math.Min(165, Math.Max(90, (availW - (maxChips - 1) * 6) / maxChips));
                for (int i = 0; i < maxChips; i++)
                {
                    WindowChip chip = new WindowChip();
                    chip.Info = candidateWindows[i];
                    chip.Bounds = new Rectangle(chipX, row2Y, chipW, row2H);
                    windowChips.Add(chip);
                    chipX += chipW + 6;
                }
            }

            // Grid occupies the remaining area cleanly below topBarBounds.
            int gridPadX = 20;
            int gridTop = topBarBounds.Bottom + 14;
            int gridBottomPad = 28;
            gridBounds = new Rectangle(gridPadX, gridTop, Width - gridPadX * 2, Height - gridTop - gridBottomPad);
        }

        private static ActionButton MakeBtn(string text, int width, bool isDanger, bool isPrimary, bool isActive, bool sepAfter, Action onClick)
        {
            ActionButton b = new ActionButton();
            b.Text = text;
            b.Bounds = new Rectangle(0, 0, width, 32);
            b.IsDanger = isDanger;
            b.IsPrimary = isPrimary;
            b.IsActive = isActive;
            b.IsSeparatorAfter = sepAfter;
            b.OnClick = onClick;
            return b;
        }

        private Rectangle GetCellDrawRect(int col, int row)
        {
            int cols = config.GridCols;
            int rows = config.GridRows;
            int visualGap = Math.Max(6, config.GapPx + 2);
            double cellW = (double)(gridBounds.Width - visualGap * (cols + 1)) / cols;
            double cellH = (double)(gridBounds.Height - visualGap * (rows + 1)) / rows;
            int x = gridBounds.Left + visualGap + (int)Math.Round(col * (cellW + visualGap));
            int y = gridBounds.Top + visualGap + (int)Math.Round(row * (cellH + visualGap));
            int r = gridBounds.Left + visualGap + (int)Math.Round((col + 1) * cellW + col * visualGap);
            int b = gridBounds.Top + visualGap + (int)Math.Round((row + 1) * cellH + row * visualGap);
            return Rectangle.FromLTRB(x, y, r, b);
        }

        private Point HitTestCell(Point pt)
        {
            if (!gridBounds.Contains(pt))
            {
                return new Point(-1, -1);
            }
            return HitTestCellClamped(pt);
        }

        private Point HitTestCellClamped(Point pt)
        {
            double nx = (double)(pt.X - gridBounds.Left) / Math.Max(1, gridBounds.Width);
            double ny = (double)(pt.Y - gridBounds.Top) / Math.Max(1, gridBounds.Height);
            int col = (int)Math.Floor(nx * config.GridCols);
            int row = (int)Math.Floor(ny * config.GridRows);
            col = Math.Max(0, Math.Min(config.GridCols - 1, col));
            row = Math.Max(0, Math.Min(config.GridRows - 1, row));
            return new Point(col, row);
        }

        private void CommitDragSnap(bool forceKeepOpen)
        {
            isDragging = false;
            if (dragStartCell.X < 0 || dragEndCell.X < 0)
            {
                return;
            }

            WindowInfo target = GetSelectedWindow();
            if (target == null || !Win32.IsWindow(target.Handle))
            {
                ShowToast("未找到可分屏的目标窗口");
                dragStartCell = new Point(-1, -1);
                dragEndCell = new Point(-1, -1);
                Invalidate();
                return;
            }

            Rectangle slot = WindowManager.ComputeGridCellRect(
                targetScreen.WorkingArea,
                config.GridCols,
                config.GridRows,
                dragStartCell.X,
                dragStartCell.Y,
                dragEndCell.X,
                dragEndCell.Y,
                config.GapPx);

            windowManager.PushUndo(new IntPtr[] { target.Handle });
            bool ok = Win32.MoveWindowVisual(target.Handle, slot);
            if (!ok)
            {
                ShowToast("无法移动此窗口（可能是管理员权限窗口，可在托盘菜单以管理员重启）");
                dragStartCell = new Point(-1, -1);
                dragEndCell = new Point(-1, -1);
                Invalidate();
                return;
            }

            bool stayOpen = config.ContinuousMode || forceKeepOpen;
            if (stayOpen && candidateWindows.Count > 1)
            {
                selectedChipIndex = (selectedChipIndex + 1) % Math.Min(6, candidateWindows.Count);
                dragStartCell = new Point(-1, -1);
                dragEndCell = new Point(-1, -1);
                ShowToast("已贴合窗口！请继续框选下一个目标窗口");
                ComputeLayout();
                Invalidate();
                return;
            }

            CloseOverlay();
        }

        private void ApplyPresetAndClose(LayoutPreset preset)
        {
            WindowInfo sel = GetSelectedWindow();
            IntPtr preferred = sel != null ? sel.Handle : IntPtr.Zero;
            int moved = windowManager.ApplyPreset(preset, targetScreen, config.GapPx, this.Handle, preferred);
            if (moved > 0 && notifyAction != null)
            {
                notifyAction(string.Format("已应用布局「{0}」({1} 个窗口)", WindowManager.GetPresetDisplayName(preset), moved));
            }
            CloseOverlay();
        }

        private void DoSwap()
        {
            int moved = windowManager.SwapWindows(targetScreen, this.Handle);
            if (moved > 0)
            {
                ShowToast(string.Format("已互换/轮换 {0} 个窗口", moved));
            }
            else
            {
                ShowToast("至少需要 2 个非最大化窗口才能互换");
            }
        }

        private void DoShiftDivider(double delta)
        {
            int moved = windowManager.ShiftDivider(targetScreen, config.GapPx, this.Handle, delta);
            if (moved > 0)
            {
                ShowToast(delta < 0 ? "分界线已左移 5%" : "分界线已右移 5%");
            }
            else
            {
                ShowToast("未检测到相邻的左右贴边窗口");
            }
        }

        private void DoToggleTopMost()
        {
            WindowInfo sel = GetSelectedWindow();
            if (sel == null)
            {
                ShowToast("没有可置顶的窗口");
                return;
            }
            bool nowTop = Win32.ToggleTopMost(sel.Handle);
            sel.IsTopMost = nowTop;
            ComputeLayout();
            ShowToast(nowTop ? "已将当前窗口置顶" : "已取消窗口置顶");
        }

        private void DoUndo()
        {
            int restored = windowManager.Undo();
            if (restored > 0)
            {
                ShowToast(string.Format("已撤回并还原 {0} 个窗口", restored));
            }
            else
            {
                ShowToast("没有可撤回的操作");
            }
        }

        private void OpenSnapshotMenu()
        {
            if (snapshotMenu != null)
            {
                snapshotMenu.Dispose();
            }
            snapshotMenu = new ContextMenuStrip();
            snapshotMenu.Font = uiFont;

            ToolStripMenuItem saveItem = new ToolStripMenuItem("保存当前桌面布局为快照...");
            saveItem.Click += delegate
            {
                string name = PromptSnapshotName();
                if (string.IsNullOrWhiteSpace(name))
                {
                    return;
                }
                LayoutSnapshot snap = windowManager.CaptureSnapshot(name.Trim(), this.Handle);
                if (snap.Items.Count == 0)
                {
                    ShowToast("当前没有可保存的窗口");
                    return;
                }
                config.Snapshots.Add(snap);
                config.Save();
                if (onConfigChanged != null)
                {
                    onConfigChanged();
                }
                ShowToast(string.Format("已保存快照「{0}」({1} 个窗口)", snap.Name, snap.Items.Count));
            };
            snapshotMenu.Items.Add(saveItem);

            if (config.Snapshots.Count > 0)
            {
                snapshotMenu.Items.Add(new ToolStripSeparator());
                for (int i = 0; i < config.Snapshots.Count; i++)
                {
                    LayoutSnapshot snap = config.Snapshots[i];
                    ToolStripMenuItem restoreItem = new ToolStripMenuItem(string.Format("还原：{0}（{1} 窗）", snap.Name, snap.Items.Count));
                    restoreItem.Click += delegate
                    {
                        int n = windowManager.RestoreSnapshot(snap, this.Handle);
                        if (n > 0)
                        {
                            if (notifyAction != null)
                            {
                                notifyAction(string.Format("已还原快照「{0}」({1} 个窗口)", snap.Name, n));
                            }
                            CloseOverlay();
                        }
                        else
                        {
                            ShowToast("未找到匹配该快照的运行中窗口");
                        }
                    };
                    snapshotMenu.Items.Add(restoreItem);
                }
            }

            ActionButton snapBtn = null;
            for (int i = 0; i < actionButtons.Count; i++)
            {
                if (actionButtons[i].Text.StartsWith("快照"))
                {
                    snapBtn = actionButtons[i];
                    break;
                }
            }
            if (snapBtn != null)
            {
                snapshotMenu.Show(this, new Point(snapBtn.Bounds.Left, snapBtn.Bounds.Bottom + 4));
            }
            else
            {
                snapshotMenu.Show(this, PointToClient(Cursor.Position));
            }
        }

        private string PromptSnapshotName()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "保存布局快照";
                dlg.Size = new Size(340, 155);
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.TopMost = true;
                dlg.Font = uiFont;

                Label lbl = new Label();
                lbl.Text = "请输入快照名称（例如：写论文 / 写代码）：";
                lbl.Location = new Point(16, 16);
                lbl.AutoSize = true;

                TextBox tb = new TextBox();
                tb.Location = new Point(16, 44);
                tb.Width = 290;
                tb.Text = string.Format("布局 {0}", config.Snapshots.Count + 1);
                tb.SelectAll();

                Button okBtn = new Button();
                okBtn.Text = "保存";
                okBtn.DialogResult = DialogResult.OK;
                okBtn.Location = new Point(144, 80);
                okBtn.Size = new Size(76, 30);

                Button cancelBtn = new Button();
                cancelBtn.Text = "取消";
                cancelBtn.DialogResult = DialogResult.Cancel;
                cancelBtn.Location = new Point(230, 80);
                cancelBtn.Size = new Size(76, 30);

                dlg.Controls.Add(lbl);
                dlg.Controls.Add(tb);
                dlg.Controls.Add(okBtn);
                dlg.Controls.Add(cancelBtn);
                dlg.AcceptButton = okBtn;
                dlg.CancelButton = cancelBtn;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    return tb.Text;
                }
                return null;
            }
        }

        private void OpenSettingsFromOverlay()
        {
            CloseOverlay();
            if (openSettingsAction != null)
            {
                openSettingsAction();
            }
        }

        public void CloseOverlay()
        {
            if (closing)
            {
                return;
            }
            closing = true;
            isInstantHookDrag = false;
            isDragging = false;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                CloseOverlay();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (isInstantHookDrag)
            {
                return;
            }

            if (e.Button == MouseButtons.Right)
            {
                CloseOverlay();
                return;
            }

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            // Check top action buttons.
            for (int i = 0; i < actionButtons.Count; i++)
            {
                if (actionButtons[i].Bounds.Contains(e.Location))
                {
                    if (actionButtons[i].OnClick != null)
                    {
                        actionButtons[i].OnClick();
                    }
                    return;
                }
            }

            // Check continuous mode toggle.
            if (continuousBtnBounds.Contains(e.Location))
            {
                config.ContinuousMode = !config.ContinuousMode;
                config.Save();
                if (onConfigChanged != null)
                {
                    onConfigChanged();
                }
                ShowToast(config.ContinuousMode ? "已开启连续排布：画完一个自动切下一个窗口" : "已关闭连续排布");
                Invalidate();
                return;
            }

            // Check target window chips.
            for (int i = 0; i < windowChips.Count; i++)
            {
                if (windowChips[i].Bounds.Contains(e.Location))
                {
                    selectedChipIndex = i;
                    ComputeLayout();
                    Invalidate();
                    return;
                }
            }

            // Start drag on grid.
            Point cell = HitTestCell(e.Location);
            if (cell.X >= 0)
            {
                isDragging = true;
                dragStartCell = cell;
                dragEndCell = cell;
                Capture = true;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (isInstantHookDrag)
            {
                return;
            }

            if (isDragging)
            {
                Point cell = HitTestCellClamped(e.Location);
                if (cell != dragEndCell)
                {
                    dragEndCell = cell;
                    Invalidate();
                }
                return;
            }

            int newHoverBtn = -1;
            for (int i = 0; i < actionButtons.Count; i++)
            {
                if (actionButtons[i].Bounds.Contains(e.Location))
                {
                    newHoverBtn = i;
                    break;
                }
            }
            int newHoverChip = -1;
            for (int i = 0; i < windowChips.Count; i++)
            {
                if (windowChips[i].Bounds.Contains(e.Location))
                {
                    newHoverChip = i;
                    break;
                }
            }
            bool newHoverCont = continuousBtnBounds.Contains(e.Location);
            Point newHoverCell = (newHoverBtn < 0 && newHoverChip < 0 && !newHoverCont) ? HitTestCell(e.Location) : new Point(-1, -1);

            if (newHoverBtn != hoverBtnIndex || newHoverChip != hoverChipIndex || newHoverCont != hoverContinuous || newHoverCell != hoverCell)
            {
                hoverBtnIndex = newHoverBtn;
                hoverChipIndex = newHoverChip;
                hoverContinuous = newHoverCont;
                hoverCell = newHoverCell;
                Cursor = (hoverBtnIndex >= 0 || hoverChipIndex >= 0 || hoverContinuous) ? Cursors.Hand : Cursors.Cross;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (isInstantHookDrag)
            {
                return;
            }
            if (isDragging && e.Button == MouseButtons.Left)
            {
                Capture = false;
                dragEndCell = HitTestCellClamped(e.Location);
                CommitDragSnap(Win32.IsShiftPressed());
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Subtle dark glass background gradient.
            using (LinearGradientBrush bg = new LinearGradientBrush(ClientRectangle, Color.FromArgb(16, 21, 31), Color.FromArgb(11, 14, 22), LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            DrawGrid(g);
            DrawTopBar(g);
            DrawBottomHint(g);
        }

        private void DrawGrid(Graphics g)
        {
            int cols = config.GridCols;
            int rows = config.GridRows;
            bool hasSelection = isDragging && dragStartCell.X >= 0 && dragEndCell.X >= 0;
            int minC = hasSelection ? Math.Min(dragStartCell.X, dragEndCell.X) : -1;
            int maxC = hasSelection ? Math.Max(dragStartCell.X, dragEndCell.X) : -1;
            int minR = hasSelection ? Math.Min(dragStartCell.Y, dragEndCell.Y) : -1;
            int maxR = hasSelection ? Math.Max(dragStartCell.Y, dragEndCell.Y) : -1;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    Rectangle cellRect = GetCellDrawRect(c, r);
                    bool selected = hasSelection && c >= minC && c <= maxC && r >= minR && r <= maxR;
                    bool hovered = !hasSelection && c == hoverCell.X && r == hoverCell.Y;

                    using (GraphicsPath path = CreateRoundedRect(cellRect, 10))
                    {
                        Color fill = selected
                            ? Color.FromArgb(88, 56, 189, 248)
                            : (hovered ? Color.FromArgb(50, 96, 165, 250) : Color.FromArgb(26, 148, 163, 184));
                        Color border = selected
                            ? Color.FromArgb(190, 125, 211, 252)
                            : (hovered ? Color.FromArgb(140, 96, 165, 250) : Color.FromArgb(46, 148, 163, 184));

                        using (SolidBrush br = new SolidBrush(fill))
                        {
                            g.FillPath(br, path);
                        }
                        using (Pen pen = new Pen(border, selected ? 1.5f : 1f))
                        {
                            g.DrawPath(pen, path);
                        }
                    }
                }
            }

            if (hasSelection)
            {
                Rectangle topLeftCell = GetCellDrawRect(minC, minR);
                Rectangle botRightCell = GetCellDrawRect(maxC, maxR);
                Rectangle selRect = Rectangle.FromLTRB(topLeftCell.Left, topLeftCell.Top, botRightCell.Right, botRightCell.Bottom);

                using (GraphicsPath selPath = CreateRoundedRect(selRect, 12))
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(48, 56, 189, 248)))
                    {
                        g.FillPath(fill, selPath);
                    }
                    using (Pen glow = new Pen(Color.FromArgb(230, 56, 189, 248), 2.5f))
                    {
                        g.DrawPath(glow, selPath);
                    }
                }

                int spanC = maxC - minC + 1;
                int spanR = maxR - minR + 1;
                int pctW = (int)Math.Round((double)spanC / cols * 100.0);
                int pctH = (int)Math.Round((double)spanR / rows * 100.0);
                WindowInfo selWin = GetSelectedWindow();
                string targetLabel = selWin != null ? TruncateText(selWin.Title, 18) : "目标窗口";
                string badge = string.Format("{0}×{1}  ·  {2}% × {3}%\n{4}", spanC, spanR, pctW, pctH, targetLabel);

                SizeF textSize = g.MeasureString(badge, badgeFont);
                int bx = selRect.Left + (selRect.Width - (int)textSize.Width - 28) / 2;
                int by = selRect.Top + (selRect.Height - (int)textSize.Height - 16) / 2;
                Rectangle badgeRect = new Rectangle(bx, by, (int)textSize.Width + 28, (int)textSize.Height + 16);

                using (GraphicsPath bp = CreateRoundedRect(badgeRect, 10))
                using (SolidBrush bb = new SolidBrush(Color.FromArgb(220, 15, 23, 42)))
                using (Pen bpen = new Pen(Color.FromArgb(180, 56, 189, 248), 1.2f))
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(240, 249, 255)))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.FillPath(bb, bp);
                    g.DrawPath(bpen, bp);
                    g.DrawString(badge, badgeFont, tb, badgeRect, sf);
                }
            }
        }

        private void DrawTopBar(Graphics g)
        {
            using (GraphicsPath barPath = CreateRoundedRect(topBarBounds, 14))
            using (SolidBrush barBg = new SolidBrush(Color.FromArgb(232, 24, 31, 45)))
            using (Pen barBorder = new Pen(Color.FromArgb(95, 148, 163, 184), 1f))
            {
                g.FillPath(barBg, barPath);
                g.DrawPath(barBorder, barPath);
            }

            // Action buttons row.
            for (int i = 0; i < actionButtons.Count; i++)
            {
                ActionButton btn = actionButtons[i];
                bool hovered = (i == hoverBtnIndex);
                Color fill;
                Color border;
                Color fg = Color.FromArgb(236, 242, 250);

                if (btn.IsDanger)
                {
                    fill = hovered ? Color.FromArgb(220, 239, 68, 68) : Color.FromArgb(70, 239, 68, 68);
                    border = Color.FromArgb(150, 248, 113, 113);
                }
                else if (btn.IsActive)
                {
                    fill = hovered ? Color.FromArgb(230, 14, 165, 233) : Color.FromArgb(190, 2, 132, 199);
                    border = Color.FromArgb(220, 125, 211, 252);
                }
                else if (btn.IsPrimary)
                {
                    fill = hovered ? Color.FromArgb(215, 37, 99, 235) : Color.FromArgb(150, 37, 99, 235);
                    border = Color.FromArgb(190, 147, 197, 253);
                }
                else
                {
                    fill = hovered ? Color.FromArgb(90, 100, 116, 139) : Color.FromArgb(46, 71, 85, 105);
                    border = hovered ? Color.FromArgb(180, 148, 163, 184) : Color.FromArgb(90, 148, 163, 184);
                }

                using (GraphicsPath bp = CreateRoundedRect(btn.Bounds, 7))
                using (SolidBrush br = new SolidBrush(fill))
                using (Pen pen = new Pen(border, 1f))
                using (SolidBrush tb = new SolidBrush(fg))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.FillPath(br, bp);
                    g.DrawPath(pen, bp);
                    g.DrawString(btn.Text, btn.IsPrimary || btn.IsActive ? uiBoldFont : smallFont, tb, btn.Bounds, sf);
                }

                if (btn.IsSeparatorAfter)
                {
                    int sepX = btn.Bounds.Right + 8;
                    using (Pen sp = new Pen(Color.FromArgb(75, 148, 163, 184), 1f))
                    {
                        g.DrawLine(sp, sepX, btn.Bounds.Top + 6, sepX, btn.Bounds.Bottom - 6);
                    }
                }
            }

            // Window chips row.
            if (windowChips.Count == 0)
            {
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(160, 148, 163, 184)))
                {
                    g.DrawString("当前没有检测到可移动的窗口", smallFont, tb, topBarBounds.Left + 14, topBarBounds.Top + 60);
                }
            }
            else
            {
                for (int i = 0; i < windowChips.Count; i++)
                {
                    WindowChip chip = windowChips[i];
                    bool isSel = (i == selectedChipIndex);
                    bool hovered = (i == hoverChipIndex);
                    Color fill = isSel
                        ? Color.FromArgb(140, 14, 165, 233)
                        : (hovered ? Color.FromArgb(75, 71, 85, 105) : Color.FromArgb(40, 51, 65, 85));
                    Color border = isSel
                        ? Color.FromArgb(220, 125, 211, 252)
                        : Color.FromArgb(75, 148, 163, 184);

                    using (GraphicsPath cp = CreateRoundedRect(chip.Bounds, 7))
                    using (SolidBrush br = new SolidBrush(fill))
                    using (Pen pen = new Pen(border, isSel ? 1.5f : 1f))
                    {
                        g.FillPath(br, cp);
                        g.DrawPath(pen, cp);
                    }

                    int textX = chip.Bounds.Left + 10;
                    if (chip.Info.SmallIcon != null)
                    {
                        try
                        {
                            g.DrawIcon(chip.Info.SmallIcon, new Rectangle(chip.Bounds.Left + 7, chip.Bounds.Top + 8, 16, 16));
                            textX = chip.Bounds.Left + 27;
                        }
                        catch
                        {
                        }
                    }

                    Rectangle textRect = new Rectangle(textX, chip.Bounds.Top, chip.Bounds.Right - textX - 6, chip.Bounds.Height);
                    using (SolidBrush tb = new SolidBrush(isSel ? Color.White : Color.FromArgb(215, 225, 240)))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.LineAlignment = StringAlignment.Center;
                        sf.Trimming = StringTrimming.EllipsisCharacter;
                        sf.FormatFlags = StringFormatFlags.NoWrap;
                        g.DrawString(chip.Info.Title, smallFont, tb, textRect, sf);
                    }
                }
            }

            // Continuous mode toggle button.
            Color contFill = config.ContinuousMode
                ? (hoverContinuous ? Color.FromArgb(215, 16, 185, 129) : Color.FromArgb(165, 5, 150, 105))
                : (hoverContinuous ? Color.FromArgb(80, 71, 85, 105) : Color.FromArgb(42, 51, 65, 85));
            Color contBorder = config.ContinuousMode ? Color.FromArgb(220, 110, 231, 183) : Color.FromArgb(85, 148, 163, 184);
            string contText = config.ContinuousMode ? "连续排布：开" : "连续排布：关";
            using (GraphicsPath cp = CreateRoundedRect(continuousBtnBounds, 7))
            using (SolidBrush br = new SolidBrush(contFill))
            using (Pen pen = new Pen(contBorder, 1f))
            using (SolidBrush tb = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.FillPath(br, cp);
                g.DrawPath(pen, cp);
                g.DrawString(contText, smallFont, tb, continuousBtnBounds, sf);
            }
        }

        private void DrawBottomHint(Graphics g)
        {
            string msg = !string.IsNullOrEmpty(toastText)
                ? toastText
                : string.Format("网格 {0}×{1}  ·  留白 {2}px  ·  左键拖拽画框松手贴边  ·  按住 Shift 连续排布  ·  Esc / 右键关闭", config.GridCols, config.GridRows, config.GapPx);

            Color fg = !string.IsNullOrEmpty(toastText) ? Color.FromArgb(125, 211, 252) : Color.FromArgb(170, 148, 163, 184);
            Rectangle hintRect = new Rectangle(20, Height - 26, Width - 40, 22);
            using (SolidBrush tb = new SolidBrush(fg))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(msg, hintFont, tb, hintRect, sf);
            }
        }

        private static GraphicsPath CreateRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (rect.Width < d) d = rect.Width;
            if (rect.Height < d) d = rect.Height;
            if (d <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }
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

        private static string TruncateText(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            if (s.Length <= maxLen)
            {
                return s;
            }
            return s.Substring(0, maxLen) + "...";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Win32.DisposeWindowIcons(candidateWindows);
                if (snapshotMenu != null)
                {
                    snapshotMenu.Dispose();
                    snapshotMenu = null;
                }
                if (toastTimer != null)
                {
                    toastTimer.Stop();
                    toastTimer.Dispose();
                    toastTimer = null;
                }
                uiFont.Dispose();
                uiBoldFont.Dispose();
                smallFont.Dispose();
                badgeFont.Dispose();
                hintFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
