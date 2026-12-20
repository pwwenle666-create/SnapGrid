using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SnapGrid
{
    public enum LayoutPreset
    {
        Split5050 = 0,
        MainSub6733 = 1,
        LeftMainRightTwo = 2,
        Grid2x2 = 3,
        ThreeColumns = 4
    }

    public class SavedWindowState
    {
        public IntPtr Handle { get; set; }
        public Rectangle RawBounds { get; set; }
        public bool WasMaximized { get; set; }
    }

    public class WindowManager
    {
        private readonly Stack<List<SavedWindowState>> undoStack = new Stack<List<SavedWindowState>>();
        private const int MaxUndoDepth = 20;
        private int cycleIndex = 0;
        private DateTime lastCycleTime = DateTime.MinValue;

        public bool CanUndo
        {
            get { return undoStack.Count > 0; }
        }

        public static string GetPresetDisplayName(LayoutPreset preset)
        {
            switch (preset)
            {
                case LayoutPreset.Split5050: return "左右 50:50";
                case LayoutPreset.MainSub6733: return "主副 67:33";
                case LayoutPreset.LeftMainRightTwo: return "左大右双";
                case LayoutPreset.Grid2x2: return "四宫格";
                case LayoutPreset.ThreeColumns: return "三等分";
                default: return "分屏";
            }
        }

        public static Rectangle ComputeGridCellRect(Rectangle workArea, int cols, int rows, int c0, int r0, int c1, int r1, int gap)
        {
            int minC = Math.Max(0, Math.Min(c0, c1));
            int maxC = Math.Min(cols - 1, Math.Max(c0, c1));
            int minR = Math.Max(0, Math.Min(r0, r1));
            int maxR = Math.Min(rows - 1, Math.Max(r0, r1));

            double totalW = workArea.Width - gap * (cols + 1);
            double totalH = workArea.Height - gap * (rows + 1);
            if (totalW < cols)
            {
                totalW = workArea.Width;
                gap = 0;
            }
            if (totalH < rows)
            {
                totalH = workArea.Height;
                gap = 0;
            }

            double cellW = totalW / cols;
            double cellH = totalH / rows;

            int left = workArea.Left + gap + (int)Math.Round(minC * (cellW + gap));
            int top = workArea.Top + gap + (int)Math.Round(minR * (cellH + gap));
            int right = workArea.Left + gap + (int)Math.Round((maxC + 1) * cellW + maxC * gap);
            int bottom = workArea.Top + gap + (int)Math.Round((maxR + 1) * cellH + maxR * gap);

            if (right <= left)
            {
                right = left + 100;
            }
            if (bottom <= top)
            {
                bottom = top + 80;
            }
            return Rectangle.FromLTRB(left, top, right, bottom);
        }

        public static List<Rectangle> ComputePresetRects(LayoutPreset preset, Rectangle workArea, int gap)
        {
            List<Rectangle> rects = new List<Rectangle>();
            int g = Math.Max(0, gap);
            int x0 = workArea.Left + g;
            int y0 = workArea.Top + g;
            int innerW = workArea.Width - g * 2;
            int innerH = workArea.Height - g * 2;

            switch (preset)
            {
                case LayoutPreset.Split5050:
                {
                    int leftW = (innerW - g) / 2;
                    int rightW = innerW - g - leftW;
                    rects.Add(new Rectangle(x0, y0, leftW, innerH));
                    rects.Add(new Rectangle(x0 + leftW + g, y0, rightW, innerH));
                    break;
                }
                case LayoutPreset.MainSub6733:
                {
                    int leftW = (int)Math.Round((innerW - g) * 0.6667);
                    int rightW = innerW - g - leftW;
                    rects.Add(new Rectangle(x0, y0, leftW, innerH));
                    rects.Add(new Rectangle(x0 + leftW + g, y0, rightW, innerH));
                    break;
                }
                case LayoutPreset.LeftMainRightTwo:
                {
                    int leftW = (int)Math.Round((innerW - g) * 0.60);
                    int rightW = innerW - g - leftW;
                    int topH = (innerH - g) / 2;
                    int botH = innerH - g - topH;
                    rects.Add(new Rectangle(x0, y0, leftW, innerH));
                    rects.Add(new Rectangle(x0 + leftW + g, y0, rightW, topH));
                    rects.Add(new Rectangle(x0 + leftW + g, y0 + topH + g, rightW, botH));
                    break;
                }
                case LayoutPreset.Grid2x2:
                {
                    int w1 = (innerW - g) / 2;
                    int w2 = innerW - g - w1;
                    int h1 = (innerH - g) / 2;
                    int h2 = innerH - g - h1;
                    rects.Add(new Rectangle(x0, y0, w1, h1));
                    rects.Add(new Rectangle(x0 + w1 + g, y0, w2, h1));
                    rects.Add(new Rectangle(x0, y0 + h1 + g, w1, h2));
                    rects.Add(new Rectangle(x0 + w1 + g, y0 + h1 + g, w2, h2));
                    break;
                }
                case LayoutPreset.ThreeColumns:
                {
                    int w1 = (innerW - g * 2) / 3;
                    int w2 = (innerW - g * 2 - w1) / 2;
                    int w3 = innerW - g * 2 - w1 - w2;
                    rects.Add(new Rectangle(x0, y0, w1, innerH));
                    rects.Add(new Rectangle(x0 + w1 + g, y0, w2, innerH));
                    rects.Add(new Rectangle(x0 + w1 + g + w2 + g, y0, w3, innerH));
                    break;
                }
            }
            return rects;
        }

        public void PushUndo(IEnumerable<IntPtr> handles)
        {
            List<SavedWindowState> batch = new List<SavedWindowState>();
            HashSet<IntPtr> seen = new HashSet<IntPtr>();
            foreach (IntPtr h in handles)
            {
                if (h == IntPtr.Zero || seen.Contains(h) || !Win32.IsWindow(h))
                {
                    continue;
                }
                seen.Add(h);
                SavedWindowState st = new SavedWindowState();
                st.Handle = h;
                st.RawBounds = Win32.GetRawBounds(h);
                st.WasMaximized = Win32.IsZoomed(h);
                batch.Add(st);
            }
            if (batch.Count == 0)
            {
                return;
            }
            if (undoStack.Count >= MaxUndoDepth)
            {
                // Trim oldest entry while keeping stack order.
                SavedWindowState[][] arr = new SavedWindowState[0][];
                List<List<SavedWindowState>> list = new List<List<SavedWindowState>>(undoStack);
                list.RemoveAt(list.Count - 1);
                undoStack.Clear();
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    undoStack.Push(list[i]);
                }
            }
            undoStack.Push(batch);
        }

        public int Undo()
        {
            if (undoStack.Count == 0)
            {
                return 0;
            }
            List<SavedWindowState> batch = undoStack.Pop();
            int restored = 0;
            for (int i = 0; i < batch.Count; i++)
            {
                SavedWindowState st = batch[i];
                if (Win32.RestoreWindowRaw(st.Handle, st.RawBounds, st.WasMaximized))
                {
                    restored++;
                }
            }
            return restored;
        }

        public List<WindowInfo> GetCandidateWindowsForScreen(Screen screen, IntPtr excludeHandle, IntPtr preferredFirst)
        {
            List<WindowInfo> all = Win32.GetVisibleUserWindows(excludeHandle, false);
            List<WindowInfo> onScreen = new List<WindowInfo>();
            List<WindowInfo> others = new List<WindowInfo>();

            for (int i = 0; i < all.Count; i++)
            {
                WindowInfo w = all[i];
                Rectangle c = w.VisualBounds;
                Point center = new Point(c.Left + c.Width / 2, c.Top + c.Height / 2);
                if (screen.Bounds.Contains(center))
                {
                    onScreen.Add(w);
                }
                else
                {
                    others.Add(w);
                }
            }

            List<WindowInfo> ordered = new List<WindowInfo>();
            ordered.AddRange(onScreen);
            ordered.AddRange(others);

            if (preferredFirst != IntPtr.Zero)
            {
                int idx = -1;
                for (int i = 0; i < ordered.Count; i++)
                {
                    if (ordered[i].Handle == preferredFirst)
                    {
                        idx = i;
                        break;
                    }
                }
                if (idx > 0)
                {
                    WindowInfo first = ordered[idx];
                    ordered.RemoveAt(idx);
                    ordered.Insert(0, first);
                }
            }

            return ordered;
        }

        public int ApplyPreset(LayoutPreset preset, Screen screen, int gap, IntPtr excludeHandle, IntPtr preferredFirst)
        {
            List<Rectangle> slots = ComputePresetRects(preset, screen.WorkingArea, gap);
            List<WindowInfo> candidates = GetCandidateWindowsForScreen(screen, excludeHandle, preferredFirst);
            int count = Math.Min(slots.Count, candidates.Count);
            if (count == 0)
            {
                return 0;
            }

            List<IntPtr> handles = new List<IntPtr>();
            for (int i = 0; i < count; i++)
            {
                handles.Add(candidates[i].Handle);
            }
            PushUndo(handles);

            int moved = 0;
            for (int i = 0; i < count; i++)
            {
                if (Win32.MoveWindowVisual(candidates[i].Handle, slots[i]))
                {
                    moved++;
                }
            }
            return moved;
        }

        public LayoutPreset CycleAutoTile(Screen screen, int gap, IntPtr excludeHandle, IntPtr preferredFirst, out int movedCount)
        {
            DateTime now = DateTime.UtcNow;
            if ((now - lastCycleTime).TotalSeconds > 8.0)
            {
                cycleIndex = 0;
            }
            else
            {
                cycleIndex = (cycleIndex + 1) % 5;
            }
            lastCycleTime = now;

            LayoutPreset preset = (LayoutPreset)cycleIndex;
            movedCount = ApplyPreset(preset, screen, gap, excludeHandle, preferredFirst);
            return preset;
        }

        public int SwapWindows(Screen screen, IntPtr excludeHandle)
        {
            List<WindowInfo> all = Win32.GetVisibleUserWindows(excludeHandle, false);
            List<WindowInfo> onScreen = new List<WindowInfo>();
            for (int i = 0; i < all.Count; i++)
            {
                Rectangle vb = all[i].VisualBounds;
                Point center = new Point(vb.Left + vb.Width / 2, vb.Top + vb.Height / 2);
                if (screen.Bounds.Contains(center) && !all[i].IsMaximized)
                {
                    onScreen.Add(all[i]);
                }
                if (onScreen.Count >= 4)
                {
                    break;
                }
            }
            if (onScreen.Count < 2)
            {
                return 0;
            }

            List<IntPtr> handles = new List<IntPtr>();
            List<Rectangle> rects = new List<Rectangle>();
            for (int i = 0; i < onScreen.Count; i++)
            {
                handles.Add(onScreen[i].Handle);
                rects.Add(onScreen[i].VisualBounds);
            }
            PushUndo(handles);

            int moved = 0;
            for (int i = 0; i < onScreen.Count; i++)
            {
                Rectangle target = rects[(i + 1) % rects.Count];
                if (Win32.MoveWindowVisual(onScreen[i].Handle, target))
                {
                    moved++;
                }
            }
            return moved;
        }

        public int ShiftDivider(Screen screen, int gap, IntPtr excludeHandle, double deltaFraction)
        {
            List<WindowInfo> all = Win32.GetVisibleUserWindows(excludeHandle, false);
            Rectangle work = screen.WorkingArea;
            List<WindowInfo> onScreen = new List<WindowInfo>();

            for (int i = 0; i < all.Count; i++)
            {
                Rectangle vb = all[i].VisualBounds;
                Point center = new Point(vb.Left + vb.Width / 2, vb.Top + vb.Height / 2);
                if (screen.Bounds.Contains(center) && !all[i].IsMaximized)
                {
                    onScreen.Add(all[i]);
                }
            }
            if (onScreen.Count < 2)
            {
                return 0;
            }

            int tolerance = Math.Max(24, gap + 24);
            // Find the best vertical divider boundary shared by adjacent left/right windows.
            int bestSplitX = -1;
            int bestPairCount = 0;

            for (int i = 0; i < onScreen.Count; i++)
            {
                for (int j = 0; j < onScreen.Count; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }
                    Rectangle l = onScreen[i].VisualBounds;
                    Rectangle r = onScreen[j].VisualBounds;
                    int edgeDist = Math.Abs(r.Left - l.Right);
                    int verticalOverlap = Math.Min(l.Bottom, r.Bottom) - Math.Max(l.Top, r.Top);
                    if (edgeDist <= tolerance && verticalOverlap >= 80)
                    {
                        int candidateX = (l.Right + r.Left) / 2;
                        int pairsAtX = 0;
                        for (int a = 0; a < onScreen.Count; a++)
                        {
                            if (Math.Abs(onScreen[a].VisualBounds.Right - candidateX) <= tolerance)
                            {
                                pairsAtX++;
                            }
                            else if (Math.Abs(onScreen[a].VisualBounds.Left - candidateX) <= tolerance)
                            {
                                pairsAtX++;
                            }
                        }
                        if (pairsAtX > bestPairCount)
                        {
                            bestPairCount = pairsAtX;
                            bestSplitX = candidateX;
                        }
                    }
                }
            }

            if (bestSplitX < 0)
            {
                return 0;
            }

            int minSplitX = work.Left + (int)Math.Round(work.Width * 0.20);
            int maxSplitX = work.Left + (int)Math.Round(work.Width * 0.80);
            int deltaPx = (int)Math.Round(work.Width * deltaFraction);
            int newSplitX = Math.Max(minSplitX, Math.Min(maxSplitX, bestSplitX + deltaPx));
            if (newSplitX == bestSplitX)
            {
                return 0;
            }

            List<WindowInfo> leftSide = new List<WindowInfo>();
            List<WindowInfo> rightSide = new List<WindowInfo>();
            List<IntPtr> toSave = new List<IntPtr>();

            for (int i = 0; i < onScreen.Count; i++)
            {
                Rectangle vb = onScreen[i].VisualBounds;
                if (Math.Abs(vb.Right - bestSplitX) <= tolerance)
                {
                    leftSide.Add(onScreen[i]);
                    toSave.Add(onScreen[i].Handle);
                }
                else if (Math.Abs(vb.Left - bestSplitX) <= tolerance)
                {
                    rightSide.Add(onScreen[i]);
                    toSave.Add(onScreen[i].Handle);
                }
            }

            if (leftSide.Count == 0 || rightSide.Count == 0)
            {
                return 0;
            }

            PushUndo(toSave);

            int halfGapLeft = gap / 2;
            int halfGapRight = gap - halfGapLeft;
            int moved = 0;

            for (int i = 0; i < leftSide.Count; i++)
            {
                Rectangle vb = leftSide[i].VisualBounds;
                int newRight = newSplitX - halfGapLeft;
                int newW = newRight - vb.Left;
                if (newW >= 180)
                {
                    if (Win32.MoveWindowVisual(leftSide[i].Handle, new Rectangle(vb.Left, vb.Top, newW, vb.Height)))
                    {
                        moved++;
                    }
                }
            }

            for (int i = 0; i < rightSide.Count; i++)
            {
                Rectangle vb = rightSide[i].VisualBounds;
                int newLeft = newSplitX + halfGapRight;
                int newW = vb.Right - newLeft;
                if (newW >= 180)
                {
                    if (Win32.MoveWindowVisual(rightSide[i].Handle, new Rectangle(newLeft, vb.Top, newW, vb.Height)))
                    {
                        moved++;
                    }
                }
            }

            return moved;
        }

        public LayoutSnapshot CaptureSnapshot(string name, IntPtr excludeHandle)
        {
            LayoutSnapshot snap = new LayoutSnapshot();
            snap.Name = name;

            Screen[] screens = Screen.AllScreens;
            List<WindowInfo> windows = Win32.GetVisibleUserWindows(excludeHandle, false);

            for (int i = 0; i < windows.Count; i++)
            {
                WindowInfo w = windows[i];
                Rectangle vb = w.VisualBounds;
                Point center = new Point(vb.Left + vb.Width / 2, vb.Top + vb.Height / 2);
                int monitorIdx = 0;
                for (int s = 0; s < screens.Length; s++)
                {
                    if (screens[s].Bounds.Contains(center))
                    {
                        monitorIdx = s;
                        break;
                    }
                }
                Rectangle work = screens[monitorIdx].WorkingArea;
                if (work.Width <= 0 || work.Height <= 0)
                {
                    continue;
                }

                WindowSnapshotItem item = new WindowSnapshotItem();
                item.ProcessName = w.ProcessName ?? string.Empty;
                item.TitleHint = w.Title ?? string.Empty;
                if (item.TitleHint.Length > 40)
                {
                    item.TitleHint = item.TitleHint.Substring(0, 40);
                }
                item.MonitorIndex = monitorIdx;
                item.RelX = Math.Round((double)(vb.Left - work.Left) / work.Width, 4);
                item.RelY = Math.Round((double)(vb.Top - work.Top) / work.Height, 4);
                item.RelW = Math.Round((double)vb.Width / work.Width, 4);
                item.RelH = Math.Round((double)vb.Height / work.Height, 4);
                snap.Items.Add(item);
            }

            return snap;
        }

        public int RestoreSnapshot(LayoutSnapshot snapshot, IntPtr excludeHandle)
        {
            if (snapshot == null || snapshot.Items == null || snapshot.Items.Count == 0)
            {
                return 0;
            }

            Screen[] screens = Screen.AllScreens;
            List<WindowInfo> running = Win32.GetVisibleUserWindows(excludeHandle, false);
            HashSet<IntPtr> usedHandles = new HashSet<IntPtr>();
            List<KeyValuePair<IntPtr, Rectangle>> moves = new List<KeyValuePair<IntPtr, Rectangle>>();

            for (int i = 0; i < snapshot.Items.Count; i++)
            {
                WindowSnapshotItem item = snapshot.Items[i];
                WindowInfo matched = null;

                // First pass: exact process name + title hint substring.
                for (int j = 0; j < running.Count; j++)
                {
                    WindowInfo w = running[j];
                    if (usedHandles.Contains(w.Handle))
                    {
                        continue;
                    }
                    bool procMatch = string.Equals(w.ProcessName, item.ProcessName, StringComparison.OrdinalIgnoreCase);
                    bool titleMatch = !string.IsNullOrEmpty(item.TitleHint) && !string.IsNullOrEmpty(w.Title) &&
                                      w.Title.IndexOf(item.TitleHint, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (procMatch && titleMatch)
                    {
                        matched = w;
                        break;
                    }
                }

                // Second pass: process name only.
                if (matched == null && !string.IsNullOrEmpty(item.ProcessName))
                {
                    for (int j = 0; j < running.Count; j++)
                    {
                        WindowInfo w = running[j];
                        if (usedHandles.Contains(w.Handle))
                        {
                            continue;
                        }
                        if (string.Equals(w.ProcessName, item.ProcessName, StringComparison.OrdinalIgnoreCase))
                        {
                            matched = w;
                            break;
                        }
                    }
                }

                if (matched == null)
                {
                    continue;
                }

                usedHandles.Add(matched.Handle);
                int monitorIdx = item.MonitorIndex;
                if (monitorIdx < 0 || monitorIdx >= screens.Length)
                {
                    monitorIdx = 0;
                }
                Rectangle work = screens[monitorIdx].WorkingArea;
                int x = work.Left + (int)Math.Round(item.RelX * work.Width);
                int y = work.Top + (int)Math.Round(item.RelY * work.Height);
                int wPx = Math.Max(180, (int)Math.Round(item.RelW * work.Width));
                int hPx = Math.Max(120, (int)Math.Round(item.RelH * work.Height));
                moves.Add(new KeyValuePair<IntPtr, Rectangle>(matched.Handle, new Rectangle(x, y, wPx, hPx)));
            }

            if (moves.Count == 0)
            {
                return 0;
            }

            List<IntPtr> handles = new List<IntPtr>();
            for (int i = 0; i < moves.Count; i++)
            {
                handles.Add(moves[i].Key);
            }
            PushUndo(handles);

            int restored = 0;
            for (int i = 0; i < moves.Count; i++)
            {
                if (Win32.MoveWindowVisual(moves[i].Key, moves[i].Value))
                {
                    restored++;
                }
            }
            return restored;
        }
    }
}
