using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace SnapGrid
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Win32.EnableDpiAwareness();

            if (args != null && args.Length > 0 && args[0] == "--self-test")
            {
                return RunSelfTests();
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, @"Local\SnapGrid_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayAppContext());
            }
            return 0;
        }

        private static int RunSelfTests()
        {
            int passed = 0;
            int failed = 0;

            Action<string, bool> check = delegate(string name, bool ok)
            {
                if (ok)
                {
                    Console.WriteLine("PASS: " + name);
                    passed++;
                }
                else
                {
                    Console.WriteLine("FAIL: " + name);
                    failed++;
                }
            };

            try
            {
                // 1. Config round-trip test.
                string tempFile = Path.Combine(Path.GetTempPath(), "snapgrid_selftest_config.json");
                AppConfig cfg = new AppConfig();
                cfg.GridCols = 8;
                cfg.GridRows = 4;
                cfg.GapPx = 4;
                cfg.OverlayHotkey = "Alt+Q";
                cfg.EnableAltMouseDrag = true;
                LayoutSnapshot snap = new LayoutSnapshot();
                snap.Name = "TestSnap";
                WindowSnapshotItem item = new WindowSnapshotItem();
                item.ProcessName = "notepad";
                item.TitleHint = "Notes";
                item.RelX = 0;
                item.RelY = 0;
                item.RelW = 0.5;
                item.RelH = 1.0;
                snap.Items.Add(item);
                cfg.Snapshots.Add(snap);
                cfg.SaveToPath(tempFile);

                AppConfig loaded = AppConfig.LoadFromPath(tempFile);
                File.Delete(tempFile);
                check("Config round-trip persistence",
                    loaded.GridCols == 8 &&
                    loaded.GridRows == 4 &&
                    loaded.GapPx == 4 &&
                    loaded.OverlayHotkey == "Alt+Q" &&
                    loaded.EnableAltMouseDrag &&
                    loaded.Snapshots.Count == 1 &&
                    loaded.Snapshots[0].Name == "TestSnap");

                // 2. Default config values check.
                AppConfig def = new AppConfig();
                check("Default config uses Alt+Space, 6x4, mouse drag enabled",
                    def.GridCols == 6 &&
                    def.GridRows == 4 &&
                    def.OverlayHotkey == "Alt+Space" &&
                    def.EnableAltMouseDrag &&
                    def.EnableOverlayHotkey);

                // 3. Grid cell rect math (6x4 full span & single/partial cells).
                Rectangle work = new Rectangle(0, 0, 1920, 1040);
                Rectangle leftHalf = WindowManager.ComputeGridCellRect(work, 6, 4, 0, 0, 2, 3, 6);
                Rectangle rightHalf = WindowManager.ComputeGridCellRect(work, 6, 4, 3, 0, 5, 3, 6);
                check("Grid 6x4 left/right halves non-overlapping with exact gap",
                    leftHalf.Left == 6 &&
                    rightHalf.Left - leftHalf.Right >= 5 &&
                    rightHalf.Left - leftHalf.Right <= 7 &&
                    leftHalf.Height == rightHalf.Height &&
                    leftHalf.Top == 6);

                Rectangle reversedDrag = WindowManager.ComputeGridCellRect(work, 6, 4, 5, 3, 3, 0, 6);
                check("Grid drag works bottom-right to top-left", reversedDrag == rightHalf);

                // 4. All 5 preset layouts produce valid, non-overlapping rects inside workArea.
                LayoutPreset[] presets = new LayoutPreset[]
                {
                    LayoutPreset.Split5050,
                    LayoutPreset.MainSub6733,
                    LayoutPreset.LeftMainRightTwo,
                    LayoutPreset.Grid2x2,
                    LayoutPreset.ThreeColumns
                };
                int[] expectedCounts = new int[] { 2, 2, 3, 4, 3 };
                for (int p = 0; p < presets.Length; p++)
                {
                    List<Rectangle> rects = WindowManager.ComputePresetRects(presets[p], work, 6);
                    bool ok = (rects.Count == expectedCounts[p]);
                    for (int i = 0; i < rects.Count && ok; i++)
                    {
                        if (!work.Contains(rects[i]) || rects[i].Width < 100 || rects[i].Height < 100)
                        {
                            ok = false;
                        }
                        for (int j = i + 1; j < rects.Count && ok; j++)
                        {
                            if (rects[i].IntersectsWith(rects[j]))
                            {
                                ok = false;
                            }
                        }
                    }
                    check("Preset " + presets[p].ToString() + " valid & non-overlapping", ok);
                }

                // 5. Window enumeration filter test (must not throw and must exclude shell/tool classes).
                List<WindowInfo> wins = Win32.GetVisibleUserWindows(IntPtr.Zero, false);
                bool filterOk = Win32.IsIgnoredClass("Shell_TrayWnd") &&
                                Win32.IsIgnoredClass("Progman") &&
                                !Win32.IsIgnoredClass("Notepad");
                check("Window enumeration & shell class filter", filterOk && wins != null);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAIL: Exception during self-test: " + ex.ToString());
                failed++;
            }

            Console.WriteLine(string.Format("SUMMARY: {0} passed, {1} failed", passed, failed));
            return failed == 0 ? 0 : 1;
        }
    }
}
