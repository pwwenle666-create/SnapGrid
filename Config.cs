using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SnapGrid
{
    public class WindowSnapshotItem
    {
        public string ProcessName { get; set; }
        public string TitleHint { get; set; }
        public double RelX { get; set; }
        public double RelY { get; set; }
        public double RelW { get; set; }
        public double RelH { get; set; }
        public int MonitorIndex { get; set; }
    }

    public class LayoutSnapshot
    {
        public string Name { get; set; }
        public List<WindowSnapshotItem> Items { get; set; }

        public LayoutSnapshot()
        {
            Name = string.Empty;
            Items = new List<WindowSnapshotItem>();
        }
    }

    public class AppConfig
    {
        public int GridCols { get; set; }
        public int GridRows { get; set; }
        public int GapPx { get; set; }
        public string OverlayHotkey { get; set; }
        public bool EnableOverlayHotkey { get; set; }
        public bool EnableAltMouseDrag { get; set; }
        public bool EnableAltA { get; set; }
        public bool ContinuousMode { get; set; }
        public List<LayoutSnapshot> Snapshots { get; set; }

        public AppConfig()
        {
            GridCols = 6;
            GridRows = 4;
            GapPx = 6;
            OverlayHotkey = "Alt+Space";
            EnableOverlayHotkey = true;
            EnableAltMouseDrag = true;
            EnableAltA = true;
            ContinuousMode = false;
            Snapshots = new List<LayoutSnapshot>();
        }

        public static string GetConfigDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnapGrid");
        }

        public static string GetConfigPath()
        {
            return Path.Combine(GetConfigDir(), "config.json");
        }

        public void Normalize()
        {
            if (GridCols < 2 || GridCols > 24)
            {
                GridCols = 6;
            }
            if (GridRows < 2 || GridRows > 16)
            {
                GridRows = 4;
            }
            if (GapPx < 0 || GapPx > 40)
            {
                GapPx = 6;
            }
            if (OverlayHotkey != "Alt+Space" && OverlayHotkey != "Alt+Q")
            {
                OverlayHotkey = "Alt+Space";
            }
            if (Snapshots == null)
            {
                Snapshots = new List<LayoutSnapshot>();
            }
        }

        public static AppConfig Load()
        {
            return LoadFromPath(GetConfigPath());
        }

        public static AppConfig LoadFromPath(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return new AppConfig();
                }
                string json = File.ReadAllText(path);
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                AppConfig cfg = serializer.Deserialize<AppConfig>(json);
                if (cfg == null)
                {
                    return new AppConfig();
                }
                cfg.Normalize();
                return cfg;
            }
            catch
            {
                return new AppConfig();
            }
        }

        public void Save()
        {
            SaveToPath(GetConfigPath());
        }

        public void SaveToPath(string path)
        {
            Normalize();
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(this);
            File.WriteAllText(path, json);
        }

        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "SnapGrid";

        public static bool GetAutoStart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }
                    object val = key.GetValue(RunValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetAutoStart(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null)
                    {
                        return;
                    }
                    if (enabled)
                    {
                        key.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"");
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch
            {
            }
        }
    }
}
