using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Xml;
using Microsoft.Win32;

namespace DroidDesk
{
    public class AppMain
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        public static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow win = new MainWindow();
            app.Run(win);
        }
    }

    public class KeymapItem
    {
        public string Kind;       // "TAP", "WASD", "SWIPE", "AIM", "FIRE", "MACRO", "ZOOM"
        public int VkCode;
        public string Label;
        public double NormX;
        public double NormY;
        public double NormRadius; // Used for WASD & AIM sensitivity
        public double X2;         // Used for SWIPE end X
        public double Y2;         // Used for SWIPE end Y
        public string Extra;      // Used for MACRO steps ("0.5,0.5;0.6,0.7") or metadata
    }

    public class DeviceProfile
    {
        public string Id;
        public string Name;
        public string Category;
        public int Width;
        public int Height;
        public int Dpi;
        public string Orientation; // "portrait" or "landscape"
        public int RamMb;
        public int CpuCores;
        public string Scale;
        public int WinWidth;
        public int WinHeight;
        public string Manufacturer;
        public string Model;
        public string Tagline;
    }

    public class AiKeymapResult
    {
        public string PackageName;
        public string Genre;
        public string Method;
        public string Summary;
        public List<KeymapItem> Items;
    }

    public static class DeviceProfileStore
    {
        private const string CustomProfilePath = @"D:\Android\DroidDesk\device_custom.txt";

        public static List<DeviceProfile> GetPresets()
        {
            List<DeviceProfile> list = new List<DeviceProfile>();
            list.Add(new DeviceProfile
            {
                Id = "pixel8pro",
                Name = "Google Pixel 8 Pro",
                Category = "Modern Phone",
                Width = 540,
                Height = 1140,
                Dpi = 240,
                Orientation = "portrait",
                RamMb = 1536,
                CpuCores = 4,
                Scale = "0.58",
                WinWidth = 400,
                WinHeight = 695,
                Manufacturer = "Google",
                Model = "Pixel 8 Pro",
                Tagline = "Crisp 19.5:9 modern tall phone, ideal for Play Store & social apps"
            });
            list.Add(new DeviceProfile
            {
                Id = "galaxys24",
                Name = "Samsung Galaxy S24 Ultra",
                Category = "Flagship Phone",
                Width = 560,
                Height = 1200,
                Dpi = 250,
                Orientation = "portrait",
                RamMb = 1536,
                CpuCores = 4,
                Scale = "0.55",
                WinWidth = 395,
                WinHeight = 695,
                Manufacturer = "Samsung",
                Model = "SM-S928B",
                Tagline = "High-density flagship display with roomy app workspace"
            });
            list.Add(new DeviceProfile
            {
                Id = "phone_classic",
                Name = "Compact Phone (16:9)",
                Category = "Phone",
                Width = 540,
                Height = 960,
                Dpi = 220,
                Orientation = "portrait",
                RamMb = 1536,
                CpuCores = 4,
                Scale = "0.68",
                WinWidth = 420,
                WinHeight = 685,
                Manufacturer = "Google",
                Model = "medium_phone",
                Tagline = "Balanced 540x960 portrait profile for fast rendering on Intel HD"
            });
            list.Add(new DeviceProfile
            {
                Id = "rog8",
                Name = "ROG Gaming Phone 8",
                Category = "Gaming Landscape",
                Width = 1024,
                Height = 576,
                Dpi = 200,
                Orientation = "landscape",
                RamMb = 1792,
                CpuCores = 4,
                Scale = "0.95",
                WinWidth = 1010,
                WinHeight = 600,
                Manufacturer = "ASUS",
                Model = "ROG_Phone_8",
                Tagline = "16:9 widescreen gaming layout tuned for FPS Aim & WASD"
            });
            list.Add(new DeviceProfile
            {
                Id = "tabs9",
                Name = "Galaxy Tab S9 (Tablet)",
                Category = "Tablet",
                Width = 1024,
                Height = 600,
                Dpi = 136,
                Orientation = "landscape",
                RamMb = 1536,
                CpuCores = 4,
                Scale = "0.95",
                WinWidth = 1000,
                WinHeight = 610,
                Manufacturer = "Samsung",
                Model = "SM-X710",
                Tagline = "Wide multi-pane tablet view for YouTube, Docs, and productivity"
            });
            list.Add(new DeviceProfile
            {
                Id = "standard_pc",
                Name = "PC Desktop Standard",
                Category = "Desktop",
                Width = 1024,
                Height = 600,
                Dpi = 160,
                Orientation = "landscape",
                RamMb = 1536,
                CpuCores = 4,
                Scale = "0.92",
                WinWidth = 980,
                WinHeight = 580,
                Manufacturer = "DroidDesk",
                Model = "Desktop_PC",
                Tagline = "Classic lightweight 1024x600 window for side-by-side multitasking"
            });

            DeviceProfile custom = LoadCustomProfile();
            list.Add(custom);
            return list;
        }

        public static DeviceProfile LoadCustomProfile()
        {
            DeviceProfile d = new DeviceProfile
            {
                Id = "custom",
                Name = "Custom Device Builder",
                Category = "Custom",
                Width = 540,
                Height = 1080,
                Dpi = 220,
                Orientation = "portrait",
                RamMb = 1536,
                CpuCores = 4,
                Scale = "0.62",
                WinWidth = 410,
                WinHeight = 690,
                Manufacturer = "DroidDesk",
                Model = "Custom_Device",
                Tagline = "User-defined resolution, DPI, RAM & CPU cores"
            };
            try
            {
                if (File.Exists(CustomProfilePath))
                {
                    string[] parts = File.ReadAllText(CustomProfilePath, Encoding.UTF8).Trim().Split('|');
                    if (parts.Length >= 6)
                    {
                        int w, h, dpi, ram, cores;
                        if (int.TryParse(parts[0], out w)) d.Width = Math.Max(360, Math.Min(1920, w));
                        if (int.TryParse(parts[1], out h)) d.Height = Math.Max(360, Math.Min(2400, h));
                        if (int.TryParse(parts[2], out dpi)) d.Dpi = Math.Max(120, Math.Min(480, dpi));
                        if (int.TryParse(parts[3], out ram)) d.RamMb = Math.Max(1024, Math.Min(4096, ram));
                        if (int.TryParse(parts[4], out cores)) d.CpuCores = Math.Max(1, Math.Min(8, cores));
                        d.Orientation = d.Width < d.Height ? "portrait" : "landscape";
                        d.WinWidth = d.Width < d.Height ? 415 : 1020;
                        d.WinHeight = d.Width < d.Height ? 695 : 610;
                    }
                }
            }
            catch { }
            return d;
        }

        public static void SaveCustomProfile(int w, int h, int dpi, int ram, int cores)
        {
            try
            {
                string dir = System.IO.Path.GetDirectoryName(CustomProfilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(CustomProfilePath, string.Format("{0}|{1}|{2}|{3}|{4}|custom", w, h, dpi, ram, cores), Encoding.UTF8);
            }
            catch { }
        }
    }

    public static class KeymapStore
    {
        public static readonly string[] BuiltInProfiles = new string[]
        {
            "Productivity",
            "Action",
            "FPS Shooter",
            "MOBA",
            "Custom"
        };

        private const string BaseDir = @"D:\Android\DroidDesk";

        public static string SanitizeProfileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Custom";
            string s = Regex.Replace(name, @"[^a-zA-Z0-9_\-\.]", "_");
            return string.IsNullOrEmpty(s) ? "Custom" : s;
        }

        public static string GetProfilePath(string profile)
        {
            return System.IO.Path.Combine(BaseDir, string.Format("keymap_{0}.txt", SanitizeProfileName(profile)));
        }

        public static string GetAppProfileName(string packageName)
        {
            return "pkg_" + Regex.Replace(packageName ?? "unknown", @"[^a-zA-Z0-9]", "_");
        }

        public static List<string> ListAllProfiles()
        {
            EnsureDefaultProfiles();
            List<string> list = new List<string>(BuiltInProfiles);
            try
            {
                string[] files = Directory.GetFiles(BaseDir, "keymap_pkg_*.txt");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Length; i++)
                {
                    string fn = System.IO.Path.GetFileNameWithoutExtension(files[i]);
                    if (fn.StartsWith("keymap_"))
                    {
                        string pName = fn.Substring("keymap_".Length);
                        if (!list.Contains(pName)) list.Add(pName);
                    }
                }
            }
            catch { }
            return list;
        }

        public static void EnsureDefaultProfiles()
        {
            try
            {
                if (!Directory.Exists(BaseDir)) Directory.CreateDirectory(BaseDir);

                string prodPath = GetProfilePath("Productivity");
                if (!File.Exists(prodPath))
                {
                    List<KeymapItem> prod = new List<KeymapItem>();
                    prod.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x21, Label = "PgUp", NormX = 0.50, NormY = 0.30, X2 = 0.50, Y2 = 0.74 });
                    prod.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x22, Label = "PgDn", NormX = 0.50, NormY = 0.74, X2 = 0.50, Y2 = 0.30 });
                    prod.Add(new KeymapItem { Kind = "TAP", VkCode = 0x08, Label = "Back", NormX = 0.34, NormY = 0.95 });
                    prod.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.50, NormY = 0.50 });
                    SaveProfile("Productivity", prod);
                }

                string actPath = GetProfilePath("Action");
                if (!File.Exists(actPath) || string.IsNullOrWhiteSpace(File.ReadAllText(actPath)))
                {
                    List<KeymapItem> act = new List<KeymapItem>();
                    act.Add(new KeymapItem { Kind = "WASD", VkCode = 0, Label = "WASD", NormX = 0.18, NormY = 0.68, NormRadius = 0.11 });
                    act.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.85, NormY = 0.75 });
                    act.Add(new KeymapItem { Kind = "TAP", VkCode = 0x45, Label = "E", NormX = 0.78, NormY = 0.56 });
                    act.Add(new KeymapItem { Kind = "TAP", VkCode = 0x51, Label = "Q", NormX = 0.88, NormY = 0.52 });
                    SaveProfile("Action", act);
                }

                string fpsPath = GetProfilePath("FPS Shooter");
                if (!File.Exists(fpsPath))
                {
                    List<KeymapItem> fps = new List<KeymapItem>();
                    fps.Add(new KeymapItem { Kind = "WASD", VkCode = 0, Label = "WASD", NormX = 0.16, NormY = 0.70, NormRadius = 0.11 });
                    fps.Add(new KeymapItem { Kind = "AIM", VkCode = 0x70, Label = "F1 Aim", NormX = 0.68, NormY = 0.45, NormRadius = 1.25 });
                    fps.Add(new KeymapItem { Kind = "FIRE", VkCode = 0x01, Label = "L-Click", NormX = 0.87, NormY = 0.72 });
                    fps.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.91, NormY = 0.54 });
                    fps.Add(new KeymapItem { Kind = "TAP", VkCode = 0x52, Label = "R", NormX = 0.76, NormY = 0.82 });
                    fps.Add(new KeymapItem { Kind = "TAP", VkCode = 0x43, Label = "C", NormX = 0.83, NormY = 0.86 });
                    fps.Add(new KeymapItem { Kind = "TAP", VkCode = 0x02, Label = "R-Click", NormX = 0.90, NormY = 0.36 });
                    SaveProfile("FPS Shooter", fps);
                }

                string mobaPath = GetProfilePath("MOBA");
                if (!File.Exists(mobaPath))
                {
                    List<KeymapItem> moba = new List<KeymapItem>();
                    moba.Add(new KeymapItem { Kind = "WASD", VkCode = 0, Label = "WASD", NormX = 0.16, NormY = 0.72, NormRadius = 0.11 });
                    moba.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.89, NormY = 0.78 });
                    moba.Add(new KeymapItem { Kind = "TAP", VkCode = 0x51, Label = "Q", NormX = 0.76, NormY = 0.82 });
                    moba.Add(new KeymapItem { Kind = "TAP", VkCode = 0x45, Label = "E", NormX = 0.80, NormY = 0.64 });
                    moba.Add(new KeymapItem { Kind = "TAP", VkCode = 0x52, Label = "R", NormX = 0.89, NormY = 0.54 });
                    moba.Add(new KeymapItem { Kind = "MACRO", VkCode = 0x46, Label = "F Combo", NormX = 0.76, NormY = 0.82, Extra = "0.76,0.82;0.80,0.64;0.89,0.78" });
                    SaveProfile("MOBA", moba);
                }

                string custPath = GetProfilePath("Custom");
                if (!File.Exists(custPath))
                {
                    SaveProfile("Custom", new List<KeymapItem>());
                }
            }
            catch { }
        }

        public static List<KeymapItem> LoadProfile(string profile)
        {
            EnsureDefaultProfiles();
            List<KeymapItem> list = new List<KeymapItem>();
            string path = GetProfilePath(profile);
            if (!File.Exists(path)) return list;

            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                    string[] p = line.Split('|');
                    if (p.Length < 3) continue;

                    string kind = p[0].Trim().ToUpperInvariant();
                    if (kind == "TAP" && p.Length >= 5)
                    {
                        int vk;
                        double nx, ny;
                        if (int.TryParse(p[1], out vk) &&
                            double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out nx) &&
                            double.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out ny))
                        {
                            list.Add(new KeymapItem
                            {
                                Kind = "TAP",
                                VkCode = vk,
                                Label = p[2],
                                NormX = Clamp01(nx),
                                NormY = Clamp01(ny)
                            });
                        }
                    }
                    else if (kind == "WASD" && p.Length >= 4)
                    {
                        double nx, ny, nr;
                        if (double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out nx) &&
                            double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out ny) &&
                            double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out nr))
                        {
                            list.Add(new KeymapItem
                            {
                                Kind = "WASD",
                                VkCode = 0,
                                Label = "WASD",
                                NormX = Clamp01(nx),
                                NormY = Clamp01(ny),
                                NormRadius = Math.Max(0.05, Math.Min(0.25, nr))
                            });
                        }
                    }
                    else if (kind == "SWIPE" && p.Length >= 7)
                    {
                        int vk;
                        double x1, y1, x2, y2;
                        if (int.TryParse(p[1], out vk) &&
                            double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out x1) &&
                            double.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out y1) &&
                            double.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out x2) &&
                            double.TryParse(p[6], NumberStyles.Float, CultureInfo.InvariantCulture, out y2))
                        {
                            list.Add(new KeymapItem
                            {
                                Kind = "SWIPE",
                                VkCode = vk,
                                Label = p[2],
                                NormX = Clamp01(x1),
                                NormY = Clamp01(y1),
                                X2 = Clamp01(x2),
                                Y2 = Clamp01(y2)
                            });
                        }
                    }
                    else if (kind == "AIM" && p.Length >= 6)
                    {
                        int vk;
                        double nx, ny, sens;
                        if (int.TryParse(p[1], out vk) &&
                            double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out nx) &&
                            double.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out ny) &&
                            double.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out sens))
                        {
                            list.Add(new KeymapItem
                            {
                                Kind = "AIM",
                                VkCode = vk,
                                Label = p[2],
                                NormX = Clamp01(nx),
                                NormY = Clamp01(ny),
                                NormRadius = Math.Max(0.3, Math.Min(3.5, sens))
                            });
                        }
                    }
                    else if (kind == "FIRE" && p.Length >= 3)
                    {
                        double nx, ny;
                        if (double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out nx) &&
                            double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out ny))
                        {
                            list.Add(new KeymapItem
                            {
                                Kind = "FIRE",
                                VkCode = 0x01,
                                Label = "L-Click",
                                NormX = Clamp01(nx),
                                NormY = Clamp01(ny)
                            });
                        }
                    }
                    else if (kind == "MACRO" && p.Length >= 6)
                    {
                        int vk;
                        double nx, ny;
                        if (int.TryParse(p[1], out vk) &&
                            double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out nx) &&
                            double.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out ny))
                        {
                            list.Add(new KeymapItem
                            {
                                Kind = "MACRO",
                                VkCode = vk,
                                Label = p[2],
                                NormX = Clamp01(nx),
                                NormY = Clamp01(ny),
                                Extra = p[5]
                            });
                        }
                    }
                    else if (kind == "ZOOM" && p.Length >= 4)
                    {
                        int vk;
                        double nx, ny;
                        if (int.TryParse(p[1], out vk) &&
                            double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out nx) &&
                            double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out ny))
                        {
                            list.Add(new KeymapItem
                            {
                                Kind = "ZOOM",
                                VkCode = vk,
                                Label = p.Length >= 5 ? p[4] : "Pinch",
                                NormX = Clamp01(nx),
                                NormY = Clamp01(ny),
                                NormRadius = 1.0
                            });
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        public static void SaveProfile(string profile, List<KeymapItem> items)
        {
            if (!Directory.Exists(BaseDir)) Directory.CreateDirectory(BaseDir);
            List<string> lines = new List<string>();
            for (int i = 0; i < items.Count; i++)
            {
                KeymapItem it = items[i];
                if (it.Kind == "TAP")
                {
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "TAP|{0}|{1}|{2:0.0000}|{3:0.0000}",
                        it.VkCode, SanitizeLabel(it.Label), Clamp01(it.NormX), Clamp01(it.NormY)));
                }
                else if (it.Kind == "WASD")
                {
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "WASD|{0:0.0000}|{1:0.0000}|{2:0.0000}",
                        Clamp01(it.NormX), Clamp01(it.NormY), it.NormRadius > 0.01 ? it.NormRadius : 0.11));
                }
                else if (it.Kind == "SWIPE")
                {
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "SWIPE|{0}|{1}|{2:0.0000}|{3:0.0000}|{4:0.0000}|{5:0.0000}",
                        it.VkCode, SanitizeLabel(it.Label), Clamp01(it.NormX), Clamp01(it.NormY), Clamp01(it.X2), Clamp01(it.Y2)));
                }
                else if (it.Kind == "AIM")
                {
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "AIM|{0}|{1}|{2:0.0000}|{3:0.0000}|{4:0.00}",
                        it.VkCode > 0 ? it.VkCode : 0x70, SanitizeLabel(it.Label), Clamp01(it.NormX), Clamp01(it.NormY),
                        it.NormRadius > 0.2 ? it.NormRadius : 1.25));
                }
                else if (it.Kind == "FIRE")
                {
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "FIRE|{0:0.0000}|{1:0.0000}",
                        Clamp01(it.NormX), Clamp01(it.NormY)));
                }
                else if (it.Kind == "MACRO")
                {
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "MACRO|{0}|{1}|{2:0.0000}|{3:0.0000}|{4}",
                        it.VkCode, SanitizeLabel(it.Label), Clamp01(it.NormX), Clamp01(it.NormY),
                        string.IsNullOrEmpty(it.Extra) ? string.Format(CultureInfo.InvariantCulture, "{0:0.0000},{1:0.0000}", Clamp01(it.NormX), Clamp01(it.NormY)) : it.Extra));
                }
                else if (it.Kind == "ZOOM")
                {
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "ZOOM|{0}|{1:0.0000}|{2:0.0000}|{3}",
                        it.VkCode, Clamp01(it.NormX), Clamp01(it.NormY), SanitizeLabel(it.Label)));
                }
            }
            File.WriteAllLines(GetProfilePath(profile), lines.ToArray(), Encoding.UTF8);
        }

        private static string SanitizeLabel(string s)
        {
            if (string.IsNullOrEmpty(s)) return "?";
            return s.Replace("|", "/").Trim();
        }

        public static double Clamp01(double v)
        {
            if (v < 0.02) return 0.02;
            if (v > 0.98) return 0.98;
            return v;
        }

        public static string VkToLabel(int vk)
        {
            if (vk == 0x01) return "L-Click";
            if (vk == 0x02) return "R-Click";
            if (vk == 0x20) return "SPACE";
            if (vk == 0x0D) return "ENTER";
            if (vk == 0x09) return "TAB";
            if (vk == 0x08) return "Back";
            if (vk == 0x1B) return "ESC";
            if (vk == 0x10 || vk == 0xA0 || vk == 0xA1) return "SHIFT";
            if (vk == 0x11 || vk == 0xA2 || vk == 0xA3) return "CTRL";
            if (vk == 0x12 || vk == 0xA4 || vk == 0xA5) return "ALT";
            if (vk == 0x21) return "PgUp";
            if (vk == 0x22) return "PgDn";
            if (vk == 0x25) return "LEFT";
            if (vk == 0x26) return "UP";
            if (vk == 0x27) return "RIGHT";
            if (vk == 0x28) return "DOWN";
            if (vk == 0xBF) return "/";
            if (vk == 0x70) return "F1";
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            Key k = KeyInterop.KeyFromVirtualKey(vk);
            return k.ToString();
        }
    }

    public class EmulatorTouchClient : IDisposable
    {
        private class TouchCmd
        {
            public string Cmd;
            public int CoalesceSlot = -1;
        }

        private readonly List<TouchCmd> _queue = new List<TouchCmd>();
        private readonly object _lock = new object();
        private readonly AutoResetEvent _signal = new AutoResetEvent(false);
        private volatile bool _running = true;
        private volatile bool _enabled = false;
        private int _port = 5554;
        private volatile int _guestRotation = 0; // 0=0, 1=90, 2=180, 3=270
        private int _nextTrackingId = 100;
        private readonly int[] _slotTracking = new int[10];
        private Thread _worker;

        private TcpClient _tcp;
        private StreamReader _reader;
        private StreamWriter _writer;

        public bool IsConnected
        {
            get { return _tcp != null && _tcp.Connected; }
        }

        public EmulatorTouchClient()
        {
            for (int i = 0; i < _slotTracking.Length; i++) _slotTracking[i] = -1;
            _worker = new Thread(WorkerLoop);
            _worker.IsBackground = true;
            _worker.Start();
        }

        public void SetPort(int port)
        {
            SetTarget(true, port);
        }

        public void SetTarget(bool isEmulator, int port)
        {
            bool enable = isEmulator && port > 0;
            bool changed = (_enabled != enable) || (enable && _port != port);
            _enabled = enable;
            if (enable)
            {
                _port = port;
            }
            if (!enable || changed)
            {
                lock (_lock)
                {
                    _queue.Clear();
                    for (int i = 0; i < _slotTracking.Length; i++) _slotTracking[i] = -1;
                }
                CloseConnection();
            }
        }

        public void SetGuestRotation(int rot)
        {
            _guestRotation = ((rot % 4) + 4) % 4;
        }

        private void NormToRaw(double nx, double ny, out int rx, out int ry)
        {
            double cx = Math.Max(0.0, Math.Min(1.0, nx));
            double cy = Math.Max(0.0, Math.Min(1.0, ny));
            double px, py;
            int rot = _guestRotation;
            if (rot == 1) { px = 1.0 - cy; py = cx; }
            else if (rot == 2) { px = 1.0 - cx; py = 1.0 - cy; }
            else if (rot == 3) { px = cy; py = 1.0 - cx; }
            else { px = cx; py = cy; }

            rx = Math.Max(0, Math.Min(32767, (int)Math.Round(px * 32767.0)));
            ry = Math.Max(0, Math.Min(32767, (int)Math.Round(py * 32767.0)));
        }

        private void EnqueueInternal(string cmd, int coalesceSlot)
        {
            if (!_enabled) return;
            lock (_lock)
            {
                if (coalesceSlot >= 0)
                {
                    for (int i = _queue.Count - 1; i >= 0; i--)
                    {
                        if (_queue[i].CoalesceSlot == coalesceSlot)
                        {
                            _queue[i].Cmd = cmd;
                            _signal.Set();
                            return;
                        }
                    }
                }
                if (_queue.Count > 120) _queue.RemoveRange(0, _queue.Count - 60);
                _queue.Add(new TouchCmd { Cmd = cmd, CoalesceSlot = coalesceSlot });
            }
            _signal.Set();
        }

        public void TouchDown(int slot, double nx, double ny)
        {
            if (slot < 0 || slot >= _slotTracking.Length) return;
            int rx, ry;
            NormToRaw(nx, ny, out rx, out ry);
            int tid;
            lock (_lock)
            {
                _nextTrackingId++;
                if (_nextTrackingId > 60000) _nextTrackingId = 100;
                tid = _nextTrackingId;
                _slotTracking[slot] = tid;
            }
            string cmd = string.Format(
                "event send EV_ABS:ABS_MT_SLOT:{0} EV_ABS:ABS_MT_TRACKING_ID:{1} EV_ABS:ABS_MT_POSITION_X:{2} EV_ABS:ABS_MT_POSITION_Y:{3} EV_ABS:ABS_MT_PRESSURE:1024 EV_SYN:0:0",
                slot, tid, rx, ry);
            EnqueueInternal(cmd, -1);
        }

        public void TouchMove(int slot, double nx, double ny)
        {
            if (slot < 0 || slot >= _slotTracking.Length) return;
            int rx, ry;
            NormToRaw(nx, ny, out rx, out ry);
            string cmd = string.Format(
                "event send EV_ABS:ABS_MT_SLOT:{0} EV_ABS:ABS_MT_POSITION_X:{1} EV_ABS:ABS_MT_POSITION_Y:{2} EV_SYN:0:0",
                slot, rx, ry);
            EnqueueInternal(cmd, slot);
        }

        public void TouchUp(int slot)
        {
            if (slot < 0 || slot >= _slotTracking.Length) return;
            lock (_lock)
            {
                if (_slotTracking[slot] < 0) return;
                _slotTracking[slot] = -1;
            }
            string cmd = string.Format("event send EV_ABS:ABS_MT_SLOT:{0} EV_ABS:ABS_MT_TRACKING_ID:-1 EV_SYN:0:0", slot);
            EnqueueInternal(cmd, -1);
        }

        public void ReleaseAllSlots()
        {
            for (int s = 0; s < _slotTracking.Length; s++)
            {
                TouchUp(s);
            }
        }

        public void EnqueueMouse(int x, int y, int btn)
        {
            string cmd = string.Format("event mouse {0} {1} 0 {2}", x, y, btn);
            EnqueueInternal(cmd, -1);
        }

        public void EnqueueTap(int x, int y)
        {
            EnqueueInternal(string.Format("event mouse {0} {1} 0 1", x, y), -1);
            EnqueueInternal("SLEEP:18", -1);
            EnqueueInternal(string.Format("event mouse {0} {1} 0 0", x, y), -1);
        }

        public void EnqueueSwipeNorm(int slot, double nx1, double ny1, double nx2, double ny2, int steps, int stepDelayMs)
        {
            int s = Math.Max(3, Math.Min(14, steps));
            TouchDown(slot, nx1, ny1);
            for (int i = 1; i <= s; i++)
            {
                double t = (double)i / s;
                double cx = nx1 + (nx2 - nx1) * t;
                double cy = ny1 + (ny2 - ny1) * t;
                EnqueueInternal("SLEEP:" + stepDelayMs, -1);
                int rx, ry;
                NormToRaw(cx, cy, out rx, out ry);
                EnqueueInternal(string.Format(
                    "event send EV_ABS:ABS_MT_SLOT:{0} EV_ABS:ABS_MT_POSITION_X:{1} EV_ABS:ABS_MT_POSITION_Y:{2} EV_SYN:0:0",
                    slot, rx, ry), -1);
            }
            EnqueueInternal("SLEEP:" + stepDelayMs, -1);
            TouchUp(slot);
        }

        public void EnqueuePinchZoom(double cx, double cy, bool zoomIn)
        {
            double dStart = zoomIn ? 0.05 : 0.16;
            double dEnd = zoomIn ? 0.17 : 0.04;
            int steps = 5;
            TouchDown(8, cx - dStart, cy - dStart * 0.5);
            TouchDown(9, cx + dStart, cy + dStart * 0.5);
            for (int i = 1; i <= steps; i++)
            {
                double t = (double)i / steps;
                double d = dStart + (dEnd - dStart) * t;
                EnqueueInternal("SLEEP:14", -1);
                int rx1, ry1, rx2, ry2;
                NormToRaw(cx - d, cy - d * 0.5, out rx1, out ry1);
                NormToRaw(cx + d, cy + d * 0.5, out rx2, out ry2);
                EnqueueInternal(string.Format(
                    "event send EV_ABS:ABS_MT_SLOT:8 EV_ABS:ABS_MT_POSITION_X:{0} EV_ABS:ABS_MT_POSITION_Y:{1} EV_ABS:ABS_MT_SLOT:9 EV_ABS:ABS_MT_POSITION_X:{2} EV_ABS:ABS_MT_POSITION_Y:{3} EV_SYN:0:0",
                    rx1, ry1, rx2, ry2), -1);
            }
            EnqueueInternal("SLEEP:14", -1);
            TouchUp(8);
            TouchUp(9);
        }

        public void EnqueueMacroNorm(int slot, List<System.Windows.Point> normPoints, int delayMs)
        {
            if (normPoints == null || normPoints.Count == 0) return;
            for (int i = 0; i < normPoints.Count; i++)
            {
                TouchDown(slot, normPoints[i].X, normPoints[i].Y);
                EnqueueInternal("SLEEP:22", -1);
                TouchUp(slot);
                if (i < normPoints.Count - 1) EnqueueInternal("SLEEP:" + Math.Max(25, delayMs), -1);
            }
        }

        private void WorkerLoop()
        {
            while (_running)
            {
                _signal.WaitOne(500);
                while (_running)
                {
                    string cmd = null;
                    lock (_lock)
                    {
                        if (_queue.Count > 0)
                        {
                            cmd = _queue[0].Cmd;
                            _queue.RemoveAt(0);
                        }
                    }
                    if (cmd == null) break;

                    if (cmd.StartsWith("SLEEP:"))
                    {
                        int ms;
                        if (int.TryParse(cmd.Substring(6), out ms)) Thread.Sleep(ms);
                        continue;
                    }

                    if (!EnsureConnected())
                    {
                        Thread.Sleep(50);
                        continue;
                    }

                    try
                    {
                        _writer.WriteLine(cmd);
                        string resp = _reader.ReadLine();
                        if (resp == null) CloseConnection();
                    }
                    catch
                    {
                        CloseConnection();
                    }
                }
            }
            CloseConnection();
        }

        private bool EnsureConnected()
        {
            if (!_enabled) return false;
            if (_tcp != null && _tcp.Connected) return true;
            CloseConnection();
            try
            {
                string tokenPath = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".emulator_console_auth_token");
                if (!File.Exists(tokenPath)) return false;
                string token = File.ReadAllText(tokenPath).Trim();

                _tcp = new TcpClient();
                _tcp.NoDelay = true;
                _tcp.ReceiveTimeout = 1500;
                _tcp.SendTimeout = 1500;
                _tcp.Connect("127.0.0.1", _port);

                NetworkStream ns = _tcp.GetStream();
                _reader = new StreamReader(ns, Encoding.ASCII);
                _writer = new StreamWriter(ns, Encoding.ASCII);
                _writer.AutoFlush = true;

                while (true)
                {
                    string line = _reader.ReadLine();
                    if (line == null) { CloseConnection(); return false; }
                    if (line == "OK") break;
                }

                _writer.WriteLine("auth " + token);
                while (true)
                {
                    string line = _reader.ReadLine();
                    if (line == null || line.StartsWith("KO")) { CloseConnection(); return false; }
                    if (line == "OK") break;
                }
                return true;
            }
            catch
            {
                CloseConnection();
                return false;
            }
        }

        private void CloseConnection()
        {
            try { if (_writer != null) _writer.Dispose(); } catch { }
            try { if (_reader != null) _reader.Dispose(); } catch { }
            try { if (_tcp != null) _tcp.Close(); } catch { }
            _writer = null;
            _reader = null;
            _tcp = null;
        }

        public void Dispose()
        {
            _running = false;
            _signal.Set();
        }
    }

    public class AdbDeviceEntry
    {
        public string Serial;
        public string State;
        public bool IsEmulator;
        public int EmulatorPort;
    }

    public static class AdbTargetHelper
    {
        public static bool IsEmulatorSerial(string serial)
        {
            return !string.IsNullOrEmpty(serial) && serial.StartsWith("emulator-", StringComparison.OrdinalIgnoreCase);
        }

        public static int ParseEmulatorPort(string serial)
        {
            if (string.IsNullOrEmpty(serial)) return 0;
            Match m = Regex.Match(serial, @"^emulator-(\d+)$", RegexOptions.IgnoreCase);
            int port;
            if (m.Success && int.TryParse(m.Groups[1].Value, out port)) return port;
            return 0;
        }

        public static List<AdbDeviceEntry> ParseDevicesOutput(string devicesOut)
        {
            List<AdbDeviceEntry> list = new List<AdbDeviceEntry>();
            if (string.IsNullOrEmpty(devicesOut)) return list;

            string[] lines = devicesOut.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            Regex rx = new Regex(@"^\s*(\S+)\s+(device|offline|unauthorized|authorizing)\b", RegexOptions.IgnoreCase);
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("*") || line.StartsWith("List of devices", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                Match m = rx.Match(line);
                if (m.Success)
                {
                    string serial = m.Groups[1].Value;
                    if (!seen.Add(serial)) continue;
                    string state = m.Groups[2].Value.ToLowerInvariant();
                    bool isEmu = IsEmulatorSerial(serial);
                    list.Add(new AdbDeviceEntry
                    {
                        Serial = serial,
                        State = state,
                        IsEmulator = isEmu,
                        EmulatorPort = isEmu ? ParseEmulatorPort(serial) : 0
                    });
                }
            }
            return list;
        }

        public static string SelectPreferredOnlineSerial(List<AdbDeviceEntry> entries, string preferredSerial)
        {
            if (entries == null || entries.Count == 0) return null;

            List<AdbDeviceEntry> online = new List<AdbDeviceEntry>();
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].State == "device") online.Add(entries[i]);
            }
            if (online.Count == 0) return null;

            if (!string.IsNullOrEmpty(preferredSerial))
            {
                for (int i = 0; i < online.Count; i++)
                {
                    if (string.Equals(online[i].Serial, preferredSerial, StringComparison.OrdinalIgnoreCase))
                    {
                        return online[i].Serial;
                    }
                }
            }

            // Default to emulator-* when available, or connected physical phone otherwise
            for (int i = 0; i < online.Count; i++)
            {
                if (online[i].IsEmulator) return online[i].Serial;
            }
            return online[0].Serial;
        }

        public static bool NormalizeWifiTarget(string raw, out string normalized, out string error)
        {
            normalized = null;
            error = null;
            string s = (raw ?? "").Trim();
            if (string.IsNullOrEmpty(s))
            {
                error = "Enter a Wi-Fi Phone IP:Port (e.g. 192.168.1.50:5555).";
                return false;
            }
            if (s.StartsWith("-") || Regex.IsMatch(s, @"\s"))
            {
                error = "Invalid Wi-Fi ADB address format.";
                return false;
            }
            int colonIdx = s.LastIndexOf(':');
            if (colonIdx > 0 && !s.EndsWith("]"))
            {
                string host = s.Substring(0, colonIdx);
                string portStr = s.Substring(colonIdx + 1);
                int port;
                bool validHost = Regex.IsMatch(host, @"^[a-zA-Z0-9\.\-]+$") || Regex.IsMatch(host, @"^\[[0-9a-fA-F:%]+\]$");
                if (!validHost || !int.TryParse(portStr, out port) || port < 1 || port > 65535)
                {
                    error = "Invalid Wi-Fi Phone IP:Port (port must be 1-65535).";
                    return false;
                }
                normalized = host + ":" + port.ToString(CultureInfo.InvariantCulture);
                return true;
            }
            if (!Regex.IsMatch(s, @"^[a-zA-Z0-9\.\-]+$") && !Regex.IsMatch(s, @"^\[[0-9a-fA-F:%]+\]$"))
            {
                error = "Invalid Wi-Fi Phone IP or hostname.";
                return false;
            }
            normalized = s + ":5555";
            return true;
        }

        public static bool GuardEmulatorOnlyCommand(string activeSerial, string featureName, out string reason)
        {
            if (string.IsNullOrEmpty(activeSerial))
            {
                reason = featureName + " requires a running Android Emulator.";
                return false;
            }
            if (!IsEmulatorSerial(activeSerial))
            {
                reason = string.Format("{0} is emulator-only and safely skipped for physical phone ({1}).", featureName, activeSerial);
                return false;
            }
            reason = null;
            return true;
        }
    }

    public static class AiKeymapGenerator
    {
        private class UiNodeInfo
        {
            public string Text;
            public string Desc;
            public string ResId;
            public string Cls;
            public bool Clickable;
            public bool Scrollable;
            public bool Editable;
            public int X1;
            public int Y1;
            public int X2;
            public int Y2;
            public double Cx;
            public double Cy;
            public int Area;
        }

        public static AiKeymapResult AnalyzeAndGenerate(string adbExe, string serial, int guestW, int guestH)
        {
            string pkg = DetectForegroundPackage(adbExe, serial);
            List<KeymapItem> items = new List<KeymapItem>();

            // Stage 1: Accessibility UI Tree via uiautomator
            RunAdb(adbExe, string.Format("-s {0} shell uiautomator dump /data/local/tmp/dd_ui.xml", serial), 8000);
            string xmlText = RunAdb(adbExe, string.Format("-s {0} shell cat /data/local/tmp/dd_ui.xml", serial), 5000);

            List<UiNodeInfo> nodes = ParseUiXml(xmlText, guestW, guestH);
            bool looksLikeGameCanvas = false;
            int clickableCount = 0;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Clickable) clickableCount++;
                string c = (nodes[i].Cls ?? "").ToLowerInvariant();
                if (c.Contains("surfaceview") || c.Contains("glsurfaceview") || c.Contains("unity") || c.Contains("unreal") || c.Contains("cocos"))
                {
                    looksLikeGameCanvas = true;
                }
            }

            if (nodes.Count > 0 && clickableCount >= 3 && !looksLikeGameCanvas)
            {
                // Smart UI-Tree Keymapping for Apps / Productivity / Social / Menus
                List<UiNodeInfo> scrollNodes = new List<UiNodeInfo>();
                List<UiNodeInfo> editNodes = new List<UiNodeInfo>();
                List<UiNodeInfo> bottomTabs = new List<UiNodeInfo>();
                List<UiNodeInfo> actionButtons = new List<UiNodeInfo>();
                UiNodeInfo backNode = null;
                UiNodeInfo primaryPlayNode = null;

                for (int i = 0; i < nodes.Count; i++)
                {
                    UiNodeInfo n = nodes[i];
                    string labelLow = ((n.Text ?? "") + " " + (n.Desc ?? "") + " " + (n.ResId ?? "")).ToLowerInvariant();

                    if (n.Scrollable && n.Area > (guestW * guestH) / 8)
                    {
                        scrollNodes.Add(n);
                    }
                    if (n.Editable || labelLow.Contains("search") || labelLow.Contains("url_bar") || labelLow.Contains("omnibox"))
                    {
                        if (n.Clickable || n.Editable) editNodes.Add(n);
                    }
                    if (n.Clickable && backNode == null && (labelLow.Contains("navigate up") || labelLow.Contains("back") || labelLow.Contains("close")))
                    {
                        if (n.Cx < 0.25 && n.Cy < 0.20) backNode = n;
                    }
                    if (n.Clickable && primaryPlayNode == null && (labelLow.Contains("play") || labelLow.Contains("pause") || labelLow.Contains("start")))
                    {
                        primaryPlayNode = n;
                    }
                    if (n.Clickable && n.Cy >= 0.86 && n.Cy <= 0.98 && n.Area < (guestW * guestH) / 6)
                    {
                        bottomTabs.Add(n);
                    }
                    else if (n.Clickable && n.Area < (guestW * guestH) / 5 && (n.X2 - n.X1) < guestW * 0.58 && n.Cy > 0.12 && n.Cy < 0.88)
                    {
                        actionButtons.Add(n);
                    }
                }

                // 1. Scroll bindings
                if (scrollNodes.Count > 0)
                {
                    UiNodeInfo sc = scrollNodes[0];
                    double sx = ClampRange(sc.Cx, 0.2, 0.8);
                    double topY = ClampRange((sc.Y1 + (sc.Y2 - sc.Y1) * 0.24) / guestH, 0.15, 0.45);
                    double botY = ClampRange((sc.Y1 + (sc.Y2 - sc.Y1) * 0.78) / guestH, 0.55, 0.88);
                    items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x21, Label = "PgUp", NormX = sx, NormY = topY, X2 = sx, Y2 = botY });
                    items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x22, Label = "PgDn", NormX = sx, NormY = botY, X2 = sx, Y2 = topY });
                }
                else
                {
                    items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x21, Label = "PgUp", NormX = 0.50, NormY = 0.28, X2 = 0.50, Y2 = 0.76 });
                    items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x22, Label = "PgDn", NormX = 0.50, NormY = 0.76, X2 = 0.50, Y2 = 0.28 });
                }

                // 2. Search / Edit box -> '/'
                if (editNodes.Count > 0)
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0xBF, Label = "/", NormX = editNodes[0].Cx, NormY = editNodes[0].Cy });
                }

                // 3. Back / ESC
                if (backNode != null)
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x1B, Label = "ESC", NormX = backNode.Cx, NormY = backNode.Cy });
                }
                else
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x08, Label = "Back", NormX = 0.34, NormY = 0.96 });
                }

                // 4. Primary Play/Center -> SPACE
                if (primaryPlayNode != null)
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = primaryPlayNode.Cx, NormY = primaryPlayNode.Cy });
                }

                // 5. Bottom nav tabs -> 1..5
                bottomTabs.Sort(delegate(UiNodeInfo a, UiNodeInfo b) { return a.Cx.CompareTo(b.Cx); });
                int tabLimit = Math.Min(5, bottomTabs.Count);
                double lastTx = -1;
                int keyNum = 1;
                for (int i = 0; i < bottomTabs.Count && keyNum <= tabLimit; i++)
                {
                    if (lastTx < 0 || Math.Abs(bottomTabs[i].Cx - lastTx) > 0.08)
                    {
                        int vk = 0x30 + keyNum;
                        items.Add(new KeymapItem { Kind = "TAP", VkCode = vk, Label = keyNum.ToString(), NormX = bottomTabs[i].Cx, NormY = bottomTabs[i].Cy });
                        lastTx = bottomTabs[i].Cx;
                        keyNum++;
                    }
                }

                // 6. Key FAB / right-side action buttons -> E, Q, R
                actionButtons.Sort(delegate(UiNodeInfo a, UiNodeInfo b) { return (b.Cx + b.Cy).CompareTo(a.Cx + a.Cy); });
                int[] extraVks = new int[] { 0x45, 0x51, 0x52 };
                int exIdx = 0;
                for (int i = 0; i < actionButtons.Count && exIdx < extraVks.Length; i++)
                {
                    if (!TooCloseToAny(items, actionButtons[i].Cx, actionButtons[i].Cy, 0.09))
                    {
                        int vk = extraVks[exIdx++];
                        items.Add(new KeymapItem { Kind = "TAP", VkCode = vk, Label = KeymapStore.VkToLabel(vk), NormX = actionButtons[i].Cx, NormY = actionButtons[i].Cy });
                    }
                }

                return new AiKeymapResult
                {
                    PackageName = pkg,
                    Genre = "App / Smart UI",
                    Method = "Android Accessibility UI Tree",
                    Items = items,
                    Summary = string.Format("Analyzed {0} UI nodes in [{1}]: auto-bound {2} controls (scroll, search, nav tabs, actions).",
                        nodes.Count, pkg, items.Count)
                };
            }

            // Stage 2: OpenGL / Game Vision Saliency Fallback using fast screencap bitmap analysis
            byte[] pngBytes = RunAdbBytes(adbExe, string.Format("-s {0} exec-out screencap -p", serial), 8000);
            List<System.Windows.Point> hotSpots = DetectHudButtonHotspots(pngBytes);

            bool isLandscape = guestW > guestH;
            if (isLandscape)
            {
                // Landscape Action / Shooter HUD placement
                items.Add(new KeymapItem { Kind = "WASD", VkCode = 0, Label = "WASD", NormX = 0.17, NormY = 0.70, NormRadius = 0.11 });
                items.Add(new KeymapItem { Kind = "AIM", VkCode = 0x70, Label = "F1 Aim", NormX = 0.68, NormY = 0.44, NormRadius = 1.25 });

                int[] gameVks = new int[] { 0x01, 0x20, 0x45, 0x51, 0x52, 0x46 };
                string[] gameLabels = new string[] { "L-Click", "SPACE", "E", "Q", "R", "F" };
                string[] gameKinds = new string[] { "FIRE", "TAP", "TAP", "TAP", "TAP", "TAP" };

                if (hotSpots.Count >= 2)
                {
                    for (int i = 0; i < hotSpots.Count && i < gameVks.Length; i++)
                    {
                        items.Add(new KeymapItem
                        {
                            Kind = gameKinds[i],
                            VkCode = gameVks[i],
                            Label = gameLabels[i],
                            NormX = KeymapStore.Clamp01(hotSpots[i].X),
                            NormY = KeymapStore.Clamp01(hotSpots[i].Y)
                        });
                    }
                }
                else
                {
                    items.Add(new KeymapItem { Kind = "FIRE", VkCode = 0x01, Label = "L-Click", NormX = 0.87, NormY = 0.72 });
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.90, NormY = 0.54 });
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x45, Label = "E", NormX = 0.78, NormY = 0.64 });
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x52, Label = "R", NormX = 0.77, NormY = 0.82 });
                }

                return new AiKeymapResult
                {
                    PackageName = pkg,
                    Genre = "Landscape Action / Shooter",
                    Method = "HUD Saliency Vision + Ergonomic Rig",
                    Items = items,
                    Summary = string.Format("Vision scan on [{0}] detected {1} HUD hotspots -> Mapped WASD + F1 FPS Aim + Fire + Action cluster.",
                        pkg, hotSpots.Count)
                };
            }
            else
            {
                // Portrait Game / Runner / Vertical App
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x57, Label = "W", NormX = 0.50, NormY = 0.65, X2 = 0.50, Y2 = 0.30 });
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x53, Label = "S", NormX = 0.50, NormY = 0.45, X2 = 0.50, Y2 = 0.80 });
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x41, Label = "A", NormX = 0.65, NormY = 0.60, X2 = 0.25, Y2 = 0.60 });
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x44, Label = "D", NormX = 0.35, NormY = 0.60, X2 = 0.75, Y2 = 0.60 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.50, NormY = 0.76 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x08, Label = "Back", NormX = 0.25, NormY = 0.96 });

                return new AiKeymapResult
                {
                    PackageName = pkg,
                    Genre = "Portrait Runner / Touch App",
                    Method = "Portrait Gesture + Saliency Layout",
                    Items = items,
                    Summary = string.Format("Auto-configured Portrait Swipe Lanes (WASD) + Action (SPACE) + Back for [{0}].", pkg)
                };
            }
        }

        private static List<System.Windows.Point> DetectHudButtonHotspots(byte[] pngBytes)
        {
            List<System.Windows.Point> spots = new List<System.Windows.Point>();
            if (pngBytes == null || pngBytes.Length < 256) return spots;
            try
            {
                using (MemoryStream ms = new MemoryStream(pngBytes))
                using (System.Drawing.Bitmap rawBmp = new System.Drawing.Bitmap(ms))
                using (System.Drawing.Bitmap bmp = rawBmp.Clone(new System.Drawing.Rectangle(0, 0, rawBmp.Width, rawBmp.Height), System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                {
                    int w = bmp.Width;
                    int h = bmp.Height;
                    if (w < 64 || h < 64) return spots;

                    System.Drawing.Rectangle rect = new System.Drawing.Rectangle(0, 0, w, h);
                    System.Drawing.Imaging.BitmapData bData = bmp.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                    int stride = Math.Abs(bData.Stride);
                    byte[] rgb = new byte[stride * h];
                    Marshal.Copy(bData.Scan0, rgb, 0, rgb.Length);
                    bmp.UnlockBits(bData);

                    // Scan 16x10 grid on right-side and lower action HUD zones using fast edge + luminance saliency
                    int gridW = 16;
                    int gridH = 10;
                    List<KeyValuePair<double, System.Windows.Point>> scored = new List<KeyValuePair<double, System.Windows.Point>>();

                    for (int gy = 1; gy < gridH - 1; gy++)
                    {
                        for (int gx = 9; gx < gridW; gx++)
                        {
                            // Skip center aim zone
                            if (gx >= 6 && gx <= 10 && gy >= 3 && gy <= 6) continue;

                            int px0 = (gx * w) / gridW;
                            int py0 = (gy * h) / gridH;
                            int px1 = ((gx + 1) * w) / gridW;
                            int py1 = ((gy + 1) * h) / gridH;

                            double sumLum = 0;
                            double sumSq = 0;
                            double sumEdge = 0;
                            int samples = 0;
                            int stepX = Math.Max(2, (px1 - px0) / 8);
                            int stepY = Math.Max(2, (py1 - py0) / 8);

                            for (int y = py0 + 1; y < py1 - 1; y += stepY)
                            {
                                int rowOff = y * stride;
                                for (int x = px0 + 1; x < px1 - 1; x += stepX)
                                {
                                    int idx = rowOff + x * 3;
                                    double lum = 0.114 * rgb[idx] + 0.587 * rgb[idx + 1] + 0.299 * rgb[idx + 2];
                                    int idxR = rowOff + (x + 1) * 3;
                                    double lumR = 0.114 * rgb[idxR] + 0.587 * rgb[idxR + 1] + 0.299 * rgb[idxR + 2];
                                    int idxD = (y + 1) * stride + x * 3;
                                    double lumD = 0.114 * rgb[idxD] + 0.587 * rgb[idxD + 1] + 0.299 * rgb[idxD + 2];
                                    sumEdge += Math.Abs(lum - lumR) + Math.Abs(lum - lumD);
                                    sumLum += lum;
                                    sumSq += lum * lum;
                                    samples++;
                                }
                            }
                            if (samples > 0)
                            {
                                double mean = sumLum / samples;
                                double variance = (sumSq / samples) - (mean * mean);
                                double edgeAvg = sumEdge / samples;
                                double score = Math.Sqrt(Math.Max(0, variance)) + edgeAvg * 0.75 + mean * 0.12;
                                double nx = (gx + 0.5) / gridW;
                                double ny = (gy + 0.5) / gridH;
                                scored.Add(new KeyValuePair<double, System.Windows.Point>(score, new System.Windows.Point(nx, ny)));
                            }
                        }
                    }

                    scored.Sort(delegate(KeyValuePair<double, System.Windows.Point> a, KeyValuePair<double, System.Windows.Point> b)
                    {
                        return b.Key.CompareTo(a.Key);
                    });

                    for (int i = 0; i < scored.Count && spots.Count < 5; i++)
                    {
                        System.Windows.Point pt = scored[i].Value;
                        bool close = false;
                        for (int j = 0; j < spots.Count; j++)
                        {
                            double dx = spots[j].X - pt.X;
                            double dy = spots[j].Y - pt.Y;
                            if (Math.Sqrt(dx * dx + dy * dy) < 0.12) { close = true; break; }
                        }
                        if (!close) spots.Add(pt);
                    }
                }
            }
            catch { }
            return spots;
        }

        private static bool TooCloseToAny(List<KeymapItem> items, double nx, double ny, double minDist)
        {
            for (int i = 0; i < items.Count; i++)
            {
                double dx = items[i].NormX - nx;
                double dy = items[i].NormY - ny;
                if (Math.Sqrt(dx * dx + dy * dy) < minDist) return true;
            }
            return false;
        }

        private static double ClampRange(double v, double lo, double hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        private static List<UiNodeInfo> ParseUiXml(string xmlText, int guestW, int guestH)
        {
            List<UiNodeInfo> list = new List<UiNodeInfo>();
            if (string.IsNullOrEmpty(xmlText)) return list;
            int idx = xmlText.IndexOf("<?xml");
            if (idx < 0) idx = xmlText.IndexOf("<hierarchy");
            if (idx < 0) return list;
            xmlText = xmlText.Substring(idx);

            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xmlText);
                XmlNodeList xmlNodes = doc.SelectNodes("//node");
                if (xmlNodes == null) return list;

                Regex boundsRx = new Regex(@"\[(\d+),(\d+)\]\[(\d+),(\d+)\]");
                for (int i = 0; i < xmlNodes.Count; i++)
                {
                    XmlElement el = xmlNodes[i] as XmlElement;
                    if (el == null) continue;
                    string bStr = el.GetAttribute("bounds");
                    Match m = boundsRx.Match(bStr);
                    if (!m.Success) continue;

                    int x1, y1, x2, y2;
                    if (!int.TryParse(m.Groups[1].Value, out x1) ||
                        !int.TryParse(m.Groups[2].Value, out y1) ||
                        !int.TryParse(m.Groups[3].Value, out x2) ||
                        !int.TryParse(m.Groups[4].Value, out y2)) continue;

                    int w = x2 - x1;
                    int h = y2 - y1;
                    if (w < 12 || h < 12) continue;

                    UiNodeInfo info = new UiNodeInfo
                    {
                        Text = el.GetAttribute("text"),
                        Desc = el.GetAttribute("content-desc"),
                        ResId = el.GetAttribute("resource-id"),
                        Cls = el.GetAttribute("class"),
                        Clickable = el.GetAttribute("clickable") == "true",
                        Scrollable = el.GetAttribute("scrollable") == "true",
                        Editable = el.GetAttribute("password") == "true" || (el.GetAttribute("class") ?? "").Contains("EditText"),
                        X1 = x1,
                        Y1 = y1,
                        X2 = x2,
                        Y2 = y2,
                        Area = w * h,
                        Cx = KeymapStore.Clamp01(((x1 + x2) * 0.5) / Math.Max(1, guestW)),
                        Cy = KeymapStore.Clamp01(((y1 + y2) * 0.5) / Math.Max(1, guestH))
                    };
                    list.Add(info);
                }
            }
            catch { }
            return list;
        }

        public static string DetectForegroundPackage(string adbExe, string serial)
        {
            try
            {
                string outTxt = RunAdb(adbExe, string.Format("-s {0} shell dumpsys window", serial), 4500);
                Match m = Regex.Match(outTxt, @"mCurrentFocus=Window\{[^\}]*\s+([a-zA-Z0-9_\.]+)/");
                if (m.Success) return m.Groups[1].Value;
                Match m2 = Regex.Match(outTxt, @"mFocusedApp=.*?\s([a-zA-Z0-9_\.]+)/");
                if (m2.Success) return m2.Groups[1].Value;
                string actTxt = RunAdb(adbExe, string.Format("-s {0} shell dumpsys activity activities", serial), 3500);
                Match m3 = Regex.Match(actTxt, @"(?:topResumedActivity|mResumedActivity)=ActivityRecord\{[^\}]*\s+([a-zA-Z0-9_\.]+)/");
                if (m3.Success) return m3.Groups[1].Value;
            }
            catch { }
            return "com.android.launcher";
        }

        private static string RunAdb(string adbExe, string args, int timeoutMs)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = adbExe;
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    p.BeginErrorReadLine();
                    Task<string> readOut = p.StandardOutput.ReadToEndAsync();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        return "";
                    }
                    return readOut.Wait(1000) ? (readOut.Result ?? "") : "";
                }
            }
            catch { return ""; }
        }

        private static byte[] RunAdbBytes(string adbExe, string args, int timeoutMs)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = adbExe;
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                using (MemoryStream ms = new MemoryStream())
                {
                    p.BeginErrorReadLine();
                    Task copyTask = p.StandardOutput.BaseStream.CopyToAsync(ms);
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        return new byte[0];
                    }
                    copyTask.Wait(1500);
                    return ms.ToArray();
                }
            }
            catch { return new byte[0]; }
        }
    }

    public class KeymapHudWindow : Window
    {
        private Canvas _canvas;
        private double _hudOpacity = 0.85;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        public KeymapHudWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            IsHitTestVisible = false;
            Focusable = false;

            _canvas = new Canvas();
            Content = _canvas;

            SourceInitialized += delegate(object s, EventArgs e)
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
                SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
            };
        }

        public void SetHudOpacity(double op)
        {
            _hudOpacity = Math.Max(0.20, Math.Min(1.0, op));
            Opacity = _hudOpacity;
        }

        public void Redraw(List<KeymapItem> items, bool keymapEnabled, bool aimLocked, string profileName, HashSet<int> activeKeys)
        {
            _canvas.Children.Clear();
            double w = Width;
            double h = Height;
            if (double.IsNaN(w) || w < 50 || double.IsNaN(h) || h < 50) return;

            // Top-right modern status pill
            Border pill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(205, 9, 14, 28)),
                BorderBrush = new SolidColorBrush(aimLocked ? Color.FromRgb(245, 158, 11) : (keymapEnabled ? Color.FromRgb(16, 185, 129) : Color.FromRgb(100, 116, 139))),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(11, 5, 11, 5)
            };
            string pillText = aimLocked
                ? string.Format("🎯 FPS AIM LOCKED ({0}) • F1 Release", profileName)
                : string.Format("{0} ({1}) • F12", keymapEnabled ? "⚡ Keymap ON" : "⌨ Typing Mode", profileName);
            TextBlock pillTb = new TextBlock
            {
                Text = pillText,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = aimLocked
                    ? new SolidColorBrush(Color.FromRgb(252, 211, 77))
                    : (keymapEnabled ? new SolidColorBrush(Color.FromRgb(110, 231, 183)) : new SolidColorBrush(Color.FromRgb(203, 213, 225)))
            };
            pill.Child = pillTb;
            Canvas.SetRight(pill, 12);
            Canvas.SetTop(pill, 10);
            _canvas.Children.Add(pill);

            if (!keymapEnabled || items == null) return;

            for (int i = 0; i < items.Count; i++)
            {
                KeymapItem it = items[i];
                double cx = it.NormX * w;
                double cy = it.NormY * h;
                bool isLit = activeKeys != null && it.VkCode > 0 && activeKeys.Contains(it.VkCode);

                if (it.Kind == "WASD")
                {
                    bool wasdLit = activeKeys != null && (activeKeys.Contains(0x57) || activeKeys.Contains(0x41) || activeKeys.Contains(0x53) || activeKeys.Contains(0x44));
                    double r = (it.NormRadius > 0.01 ? it.NormRadius : 0.11) * Math.Min(w, h);
                    Ellipse ring = new Ellipse
                    {
                        Width = r * 2,
                        Height = r * 2,
                        Fill = new SolidColorBrush(wasdLit ? Color.FromArgb(80, 56, 189, 248) : Color.FromArgb(42, 37, 99, 235)),
                        Stroke = new SolidColorBrush(wasdLit ? Color.FromArgb(230, 56, 189, 248) : Color.FromArgb(170, 96, 165, 250)),
                        StrokeThickness = wasdLit ? 2.2 : 1.5
                    };
                    Canvas.SetLeft(ring, cx - r);
                    Canvas.SetTop(ring, cy - r);
                    _canvas.Children.Add(ring);

                    AddBadgeLabel(cx, cy - r * 0.65, "W", activeKeys != null && activeKeys.Contains(0x57), "#0EA5E9");
                    AddBadgeLabel(cx, cy + r * 0.65, "S", activeKeys != null && activeKeys.Contains(0x53), "#0EA5E9");
                    AddBadgeLabel(cx - r * 0.65, cy, "A", activeKeys != null && activeKeys.Contains(0x41), "#0EA5E9");
                    AddBadgeLabel(cx + r * 0.65, cy, "D", activeKeys != null && activeKeys.Contains(0x44), "#0EA5E9");
                }
                else if (it.Kind == "SWIPE")
                {
                    double x2 = it.X2 * w;
                    double y2 = it.Y2 * h;
                    System.Windows.Shapes.Line ln = new System.Windows.Shapes.Line
                    {
                        X1 = cx,
                        Y1 = cy,
                        X2 = x2,
                        Y2 = y2,
                        Stroke = new SolidColorBrush(Color.FromArgb(160, 20, 184, 166)),
                        StrokeThickness = 2,
                        StrokeDashArray = new DoubleCollection(new double[] { 4, 3 })
                    };
                    _canvas.Children.Add(ln);
                    AddBadgeLabel(cx, cy, it.Label, isLit, "#14B8A6");
                }
                else if (it.Kind == "AIM")
                {
                    Ellipse reticle = new Ellipse
                    {
                        Width = 34,
                        Height = 34,
                        Stroke = new SolidColorBrush(aimLocked ? Color.FromRgb(245, 158, 11) : Color.FromArgb(190, 251, 191, 36)),
                        StrokeThickness = 2,
                        Fill = new SolidColorBrush(Color.FromArgb(40, 245, 158, 11))
                    };
                    Canvas.SetLeft(reticle, cx - 17);
                    Canvas.SetTop(reticle, cy - 17);
                    _canvas.Children.Add(reticle);
                    AddBadgeLabel(cx, cy + 24, it.Label, aimLocked, "#F59E0B");
                }
                else if (it.Kind == "FIRE")
                {
                    AddBadgeLabel(cx, cy, "🔫 " + it.Label, isLit, "#EF4444");
                }
                else if (it.Kind == "MACRO")
                {
                    AddBadgeLabel(cx, cy, "⚡ " + it.Label, isLit, "#A855F7");
                }
                else if (it.Kind == "ZOOM")
                {
                    AddBadgeLabel(cx, cy, "🔍 " + it.Label, isLit, "#10B981");
                }
                else
                {
                    AddBadgeLabel(cx, cy, it.Label, isLit, "#38BDF8");
                }
            }
        }

        private void AddBadgeLabel(double cx, double cy, string text, bool lit, string accentHex)
        {
            Color accent = (Color)ColorConverter.ConvertFromString(accentHex);
            Border b = new Border
            {
                Background = new SolidColorBrush(lit ? Color.FromArgb(230, accent.R, accent.G, accent.B) : Color.FromArgb(170, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(lit ? Colors.White : accent),
                BorderThickness = new Thickness(lit ? 1.8 : 1.2),
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(7, 3, 7, 3)
            };
            TextBlock tb = new TextBlock
            {
                Text = text,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(248, 250, 252))
            };
            b.Child = tb;
            b.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(b, cx - b.DesiredSize.Width / 2);
            Canvas.SetTop(b, cy - b.DesiredSize.Height / 2);
            _canvas.Children.Add(b);
        }
    }

    public class PhoneSideBarWindow : Window
    {
        public event Action<string> ActionTriggered;

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        public PhoneSideBarWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Width = 54;
            Height = 470;

            SourceInitialized += delegate(object s, EventArgs e)
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
                SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
            };

            Border shell = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(238, 11, 17, 32)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(5, 8, 5, 8)
            };

            StackPanel stack = new StackPanel();
            AddSideBtn(stack, "🤖", "AI Auto-Keymap (Scan screen & bind keys)", "AI_MAP", "#7C3AED");
            AddSideBtn(stack, "🎯", "Open Visual Keymap Editor", "EDIT_KEYS", "#2563EB");
            AddSideBtn(stack, "⌨", "Toggle Keymap / Typing Mode (F12)", "TOGGLE_KM", "#059669");
            AddSideBtn(stack, "🔄", "Rotate Portrait / Landscape", "ROTATE", "#1E293B");
            AddSideBtn(stack, "🔊", "Volume Up", "VOL_UP", "#1E293B");
            AddSideBtn(stack, "🔉", "Volume Down", "VOL_DN", "#1E293B");
            AddSideBtn(stack, "📸", "Screenshot (F11)", "SNAP", "#0F766E");
            AddSideBtn(stack, "⚡", "Turbo RAM & Priority Boost", "BOOST", "#B45309");
            AddSideBtn(stack, "◀", "Android Back", "BACK", "#1E293B");
            AddSideBtn(stack, "●", "Android Home", "HOME", "#1E293B");
            AddSideBtn(stack, "▢", "Android Recents", "RECENTS", "#1E293B");

            shell.Child = stack;
            Content = shell;
        }

        private void AddSideBtn(StackPanel parent, string icon, string tip, string cmd, string hex)
        {
            Button b = new Button
            {
                Content = icon,
                ToolTip = tip,
                Width = 40,
                Height = 34,
                Margin = new Thickness(0, 2, 0, 2),
                FontSize = 14,
                Foreground = Brushes.White,
                Background = (SolidColorBrush)(new BrushConverter().ConvertFromString(hex)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(71, 85, 105)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Focusable = false
            };
            b.Click += delegate
            {
                if (ActionTriggered != null) ActionTriggered(cmd);
            };
            parent.Children.Add(b);
        }
    }

    public class KeymapEditorWindow : Window
    {
        private Canvas _canvas;
        private TextBlock _promptBanner;
        private List<KeymapItem> _items;
        private bool _waitingForKey = false;
        private int _rebindIndex = -1;
        private double _pendingNormX = 0.5;
        private double _pendingNormY = 0.5;
        private string _pendingKind = "TAP";

        private bool _dragging = false;
        private int _dragIndex = -1;
        private bool _dragEndPoint = false;
        private System.Windows.Point _dragStart;
        private double _dragOrigX;
        private double _dragOrigY;

        private Func<Task<AiKeymapResult>> _aiCallback;

        public List<KeymapItem> ResultItems { get { return _items; } }

        public KeymapEditorWindow(Rect overlayBounds, List<KeymapItem> existingItems, string profileName, Func<Task<AiKeymapResult>> aiCallback)
        {
            Title = "DroidDesk Visual Keymap Studio — " + profileName;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = new SolidColorBrush(Color.FromArgb(148, 9, 14, 28));
            Topmost = true;
            ShowInTaskbar = false;
            Left = overlayBounds.Left;
            Top = overlayBounds.Top;
            Width = Math.Max(540, overlayBounds.Width);
            Height = Math.Max(400, overlayBounds.Height);
            _aiCallback = aiCallback;

            _items = new List<KeymapItem>();
            for (int i = 0; i < existingItems.Count; i++)
            {
                KeymapItem s = existingItems[i];
                _items.Add(new KeymapItem
                {
                    Kind = s.Kind,
                    VkCode = s.VkCode,
                    Label = s.Label,
                    NormX = s.NormX,
                    NormY = s.NormY,
                    NormRadius = s.NormRadius,
                    X2 = s.X2,
                    Y2 = s.Y2,
                    Extra = s.Extra
                });
            }

            BuildEditorUi(profileName);
            PreviewKeyDown += OnEditorKeyDown;
            Loaded += delegate { RedrawItems(); Focus(); };
            SizeChanged += delegate { RedrawItems(); };
        }

        private void BuildEditorUi(string profileName)
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Top BlueStacks-style Control Palette Bar
            Border paletteBar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(245, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(8, 6, 8, 6)
            };

            WrapPanel btns = new WrapPanel { Orientation = Orientation.Horizontal };

            btns.Children.Add(MakeBarBtn("👆 + Tap", "#0284C7", delegate
            {
                _pendingKind = "TAP";
                _pendingNormX = 0.50;
                _pendingNormY = 0.50;
                _rebindIndex = -1;
                _waitingForKey = true;
                _promptBanner.Text = "Press any key for new TAP control (or click anywhere on screen first).";
                RedrawItems();
            }));

            btns.Children.Add(MakeBarBtn("🕹 + WASD", "#1D4ED8", delegate
            {
                bool hasWasd = false;
                for (int i = 0; i < _items.Count; i++) { if (_items[i].Kind == "WASD") { hasWasd = true; break; } }
                if (!hasWasd)
                {
                    _items.Add(new KeymapItem { Kind = "WASD", VkCode = 0, Label = "WASD", NormX = 0.18, NormY = 0.68, NormRadius = 0.11 });
                    RedrawItems();
                    _promptBanner.Text = "Added WASD D-Pad — drag to move, scroll mouse wheel over it to resize!";
                }
                else
                {
                    _promptBanner.Text = "WASD Pad already active — drag it anywhere or scroll over it to resize.";
                }
            }));

            btns.Children.Add(MakeBarBtn("↕ + Swipe", "#0F766E", delegate
            {
                _items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x22, Label = "PgDn", NormX = 0.50, NormY = 0.72, X2 = 0.50, Y2 = 0.30 });
                RedrawItems();
                _promptBanner.Text = "Added Swipe Arrow — drag Start badge OR cyan End handle! Click badge to rebind key.";
            }));

            btns.Children.Add(MakeBarBtn("🎯 + FPS Aim", "#D97706", delegate
            {
                bool hasAim = false;
                for (int i = 0; i < _items.Count; i++) { if (_items[i].Kind == "AIM") { hasAim = true; break; } }
                if (!hasAim)
                {
                    _items.Add(new KeymapItem { Kind = "AIM", VkCode = 0x70, Label = "F1 Aim", NormX = 0.68, NormY = 0.45, NormRadius = 1.25 });
                    RedrawItems();
                    _promptBanner.Text = "Added FPS Mouse Aim (toggle F1 in-game to look with mouse!). Drag to aim region.";
                }
                else
                {
                    _promptBanner.Text = "FPS Aim control already present — drag to position.";
                }
            }));

            btns.Children.Add(MakeBarBtn("🔫 + L-Fire", "#DC2626", delegate
            {
                bool hasFire = false;
                for (int i = 0; i < _items.Count; i++) { if (_items[i].Kind == "FIRE") { hasFire = true; break; } }
                if (!hasFire)
                {
                    _items.Add(new KeymapItem { Kind = "FIRE", VkCode = 0x01, Label = "L-Click", NormX = 0.87, NormY = 0.72 });
                    RedrawItems();
                    _promptBanner.Text = "Added Left-Click Shoot control (active when F1 Aim is locked!).";
                }
            }));

            btns.Children.Add(MakeBarBtn("⚡ + Macro", "#7C3AED", delegate
            {
                _pendingKind = "MACRO";
                _pendingNormX = 0.76;
                _pendingNormY = 0.76;
                _rebindIndex = -1;
                _waitingForKey = true;
                _promptBanner.Text = "Press a key for Combo Macro (executes rapid multi-tap combo)!";
                RedrawItems();
            }));

            btns.Children.Add(MakeBarBtn("🔍 + Pinch Zoom", "#059669", delegate
            {
                bool hasZoom = false;
                for (int i = 0; i < _items.Count; i++) { if (_items[i].Kind == "ZOOM") { hasZoom = true; break; } }
                if (!hasZoom)
                {
                    _items.Add(new KeymapItem { Kind = "ZOOM", VkCode = 0xBB, Label = "Zoom+", NormX = 0.50, NormY = 0.50, NormRadius = 1.0 });
                    RedrawItems();
                    _promptBanner.Text = "Added Pinch Zoom (also works anytime with Ctrl + Mouse Wheel!).";
                }
                else
                {
                    _promptBanner.Text = "Pinch Zoom control already active — drag to center target.";
                }
            }));

            btns.Children.Add(MakeBarBtn("🖱 R-Click Bind", "#334155", delegate
            {
                if (_waitingForKey)
                {
                    AssignKeyToPending(0x02);
                }
                else
                {
                    _pendingKind = "TAP";
                    _pendingNormX = 0.90;
                    _pendingNormY = 0.36;
                    _rebindIndex = -1;
                    AssignKeyToPending(0x02);
                }
            }));

            if (_aiCallback != null)
            {
                Button aiBtn = null;
                aiBtn = MakeBarBtn("🤖 Auto AI Map", "#9333EA", async delegate
                {
                    aiBtn.IsEnabled = false;
                    _promptBanner.Text = "🤖 AI analyzing Android UI & screen HUD... please wait...";
                    try
                    {
                        AiKeymapResult res = await _aiCallback();
                        if (res != null && res.Items != null && res.Items.Count > 0)
                        {
                            _items = res.Items;
                            RedrawItems();
                            _promptBanner.Text = "🤖 " + res.Summary;
                        }
                        else
                        {
                            _promptBanner.Text = "Start emulator first for live AI screen scan (or use + buttons above).";
                        }
                    }
                    finally
                    {
                        aiBtn.IsEnabled = true;
                        Focus();
                    }
                });
                btns.Children.Add(aiBtn);
            }

            btns.Children.Add(MakeBarBtn("💾 Save & Apply", "#059669", delegate
            {
                DialogResult = true;
                Close();
            }));

            btns.Children.Add(MakeBarBtn("✖ Cancel", "#475569", delegate
            {
                DialogResult = false;
                Close();
            }));

            paletteBar.Child = btns;
            Grid.SetRow(paletteBar, 0);
            root.Children.Add(paletteBar);

            Border infoBar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(220, 2, 6, 23)),
                Padding = new Thickness(10, 5, 10, 5)
            };
            _promptBanner = new TextBlock
            {
                Text = string.Format("[{0}] Click empty canvas -> press key to place Tap • Drag badges to move • Right-click to delete", profileName),
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            infoBar.Child = _promptBanner;
            Grid.SetRow(infoBar, 1);
            root.Children.Add(infoBar);

            _canvas = new Canvas
            {
                Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)),
                ClipToBounds = true
            };
            _canvas.MouseLeftButtonDown += OnCanvasClick;
            _canvas.MouseMove += OnCanvasMouseMove;
            _canvas.MouseLeftButtonUp += OnCanvasMouseUp;
            Grid.SetRow(_canvas, 2);
            root.Children.Add(_canvas);

            Content = root;
        }

        private Button MakeBarBtn(string text, string hex, RoutedEventHandler onClick)
        {
            Button b = new Button
            {
                Content = text,
                Background = (SolidColorBrush)(new BrushConverter().ConvertFromString(hex)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(0, 2, 5, 2),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            b.Click += onClick;
            return b;
        }

        private void OnCanvasClick(object sender, MouseButtonEventArgs e)
        {
            if (_dragging) return;
            System.Windows.Point pos = e.GetPosition(_canvas);
            double w = _canvas.ActualWidth;
            double h = _canvas.ActualHeight;
            if (w <= 10 || h <= 10) return;

            _pendingKind = "TAP";
            _rebindIndex = -1;
            _pendingNormX = Math.Max(0.03, Math.Min(0.97, pos.X / w));
            _pendingNormY = Math.Max(0.03, Math.Min(0.97, pos.Y / h));
            _waitingForKey = true;
            _promptBanner.Text = "NOW PRESS ANY KEY ON KEYBOARD (Esc to cancel)...";
            _promptBanner.Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248));
            RedrawItems();
        }

        private void OnEditorKeyDown(object sender, KeyEventArgs e)
        {
            if (!_waitingForKey)
            {
                if (e.Key == Key.Escape)
                {
                    DialogResult = false;
                    Close();
                }
                return;
            }

            e.Handled = true;
            Key k = (e.Key == Key.System) ? e.SystemKey : e.Key;
            if (k == Key.Escape)
            {
                _waitingForKey = false;
                _rebindIndex = -1;
                _promptBanner.Text = "Cancelled. Click canvas to place a Tap • Drag to move • Right-click to delete.";
                _promptBanner.Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240));
                RedrawItems();
                return;
            }
            if (k == Key.F12)
            {
                _promptBanner.Text = "F12 is reserved for Keymap ON/OFF toggle. Press another key!";
                return;
            }

            int vk = KeyInterop.VirtualKeyFromKey(k);
            AssignKeyToPending(vk);
        }

        private void AssignKeyToPending(int vk)
        {
            string label = KeymapStore.VkToLabel(vk);

            if (_rebindIndex >= 0 && _rebindIndex < _items.Count)
            {
                for (int i = _items.Count - 1; i >= 0; i--)
                {
                    if (i != _rebindIndex && _items[i].VkCode == vk && _items[i].Kind == "TAP")
                    {
                        _items.RemoveAt(i);
                        if (i < _rebindIndex) _rebindIndex--;
                    }
                }
                _items[_rebindIndex].VkCode = vk;
                _items[_rebindIndex].Label = _items[_rebindIndex].Kind == "MACRO" ? (label + " Combo") : label;
                _waitingForKey = false;
                _rebindIndex = -1;
                _promptBanner.Text = string.Format("Rebound control to [{0}]!", label);
                _promptBanner.Foreground = new SolidColorBrush(Color.FromRgb(110, 231, 183));
                RedrawItems();
                return;
            }

            if (_pendingKind == "MACRO")
            {
                _items.Add(new KeymapItem
                {
                    Kind = "MACRO",
                    VkCode = vk,
                    Label = label + " Combo",
                    NormX = _pendingNormX,
                    NormY = _pendingNormY,
                    Extra = string.Format(CultureInfo.InvariantCulture, "{0:0.0000},{1:0.0000};{2:0.0000},{3:0.0000}",
                        _pendingNormX, _pendingNormY, Math.Min(0.95, _pendingNormX + 0.08), Math.Max(0.05, _pendingNormY - 0.12))
                });
            }
            else
            {
                for (int i = _items.Count - 1; i >= 0; i--)
                {
                    if (_items[i].Kind == "TAP" && _items[i].VkCode == vk) _items.RemoveAt(i);
                }
                _items.Add(new KeymapItem
                {
                    Kind = "TAP",
                    VkCode = vk,
                    Label = label,
                    NormX = _pendingNormX,
                    NormY = _pendingNormY
                });
            }

            _waitingForKey = false;
            _promptBanner.Text = string.Format("Bound [{0}]! Click elsewhere to add more, drag to move, or Save & Apply.", label);
            _promptBanner.Foreground = new SolidColorBrush(Color.FromRgb(110, 231, 183));
            RedrawItems();
        }

        private void OnCanvasMouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging || _dragIndex < 0 || _dragIndex >= _items.Count) return;
            System.Windows.Point cur = e.GetPosition(_canvas);
            double w = _canvas.ActualWidth;
            double h = _canvas.ActualHeight;
            if (w <= 10 || h <= 10) return;

            double dx = (cur.X - _dragStart.X) / w;
            double dy = (cur.Y - _dragStart.Y) / h;

            KeymapItem it = _items[_dragIndex];
            double newX = Math.Max(0.03, Math.Min(0.97, _dragOrigX + dx));
            double newY = Math.Max(0.03, Math.Min(0.97, _dragOrigY + dy));

            if (it.Kind == "SWIPE" && _dragEndPoint)
            {
                it.X2 = newX;
                it.Y2 = newY;
            }
            else if (it.Kind == "SWIPE")
            {
                double shiftX = newX - it.NormX;
                double shiftY = newY - it.NormY;
                it.X2 = Math.Max(0.03, Math.Min(0.97, it.X2 + shiftX));
                it.Y2 = Math.Max(0.03, Math.Min(0.97, it.Y2 + shiftY));
                it.NormX = newX;
                it.NormY = newY;
            }
            else
            {
                it.NormX = newX;
                it.NormY = newY;
            }
            RedrawItems();
        }

        private void OnCanvasMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                _dragIndex = -1;
                _dragEndPoint = false;
                _canvas.ReleaseMouseCapture();
            }
        }

        private void RedrawItems()
        {
            _canvas.Children.Clear();
            double w = _canvas.ActualWidth;
            double h = _canvas.ActualHeight;
            if (w <= 10 || h <= 10) return;

            for (int i = 0; i < _items.Count; i++)
            {
                int idx = i;
                KeymapItem it = _items[i];
                double cx = it.NormX * w;
                double cy = it.NormY * h;

                if (it.Kind == "WASD")
                {
                    double r = (it.NormRadius > 0.01 ? it.NormRadius : 0.11) * Math.Min(w, h);
                    Border pad = new Border
                    {
                        Width = r * 2,
                        Height = r * 2,
                        CornerRadius = new CornerRadius(r),
                        Background = new SolidColorBrush(Color.FromArgb(115, 37, 99, 235)),
                        BorderBrush = new SolidColorBrush(Color.FromRgb(96, 165, 250)),
                        BorderThickness = new Thickness(2.5),
                        Cursor = Cursors.SizeAll,
                        ToolTip = "Drag to move • Mouse wheel to resize • Right-click to delete"
                    };
                    TextBlock tb = new TextBlock
                    {
                        Text = "W\nA  +  D\nS",
                        TextAlignment = TextAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Brushes.White,
                        FontWeight = FontWeights.Bold,
                        FontSize = 12
                    };
                    pad.Child = tb;
                    pad.MouseWheel += delegate(object s, MouseWheelEventArgs we)
                    {
                        we.Handled = true;
                        double curR = it.NormRadius > 0.01 ? it.NormRadius : 0.11;
                        it.NormRadius = Math.Max(0.06, Math.Min(0.24, curR + (we.Delta > 0 ? 0.01 : -0.01)));
                        RedrawItems();
                    };
                    AttachDragHandlers(pad, idx, false);
                    Canvas.SetLeft(pad, cx - r);
                    Canvas.SetTop(pad, cy - r);
                    _canvas.Children.Add(pad);
                }
                else if (it.Kind == "SWIPE")
                {
                    double x2 = it.X2 * w;
                    double y2 = it.Y2 * h;
                    System.Windows.Shapes.Line ln = new System.Windows.Shapes.Line
                    {
                        X1 = cx,
                        Y1 = cy,
                        X2 = x2,
                        Y2 = y2,
                        Stroke = new SolidColorBrush(Color.FromRgb(45, 212, 191)),
                        StrokeThickness = 3
                    };
                    _canvas.Children.Add(ln);

                    // Draggable end handle
                    Ellipse endHandle = new Ellipse
                    {
                        Width = 18,
                        Height = 18,
                        Fill = new SolidColorBrush(Color.FromRgb(45, 212, 191)),
                        Stroke = Brushes.White,
                        StrokeThickness = 2,
                        Cursor = Cursors.Hand,
                        ToolTip = "Drag swipe destination"
                    };
                    AttachDragHandlers(endHandle, idx, true);
                    Canvas.SetLeft(endHandle, x2 - 9);
                    Canvas.SetTop(endHandle, y2 - 9);
                    _canvas.Children.Add(endHandle);

                    Border chip = MakeChip("↕ " + it.Label, Color.FromArgb(230, 15, 118, 110));
                    AttachDragHandlers(chip, idx, false);
                    chip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    Canvas.SetLeft(chip, cx - chip.DesiredSize.Width / 2);
                    Canvas.SetTop(chip, cy - chip.DesiredSize.Height / 2);
                    _canvas.Children.Add(chip);
                }
                else
                {
                    Color bg = Color.FromArgb(225, 2, 132, 199);
                    string txt = it.Label;
                    if (it.Kind == "AIM") { bg = Color.FromArgb(230, 217, 119, 6); txt = "🎯 " + it.Label; }
                    else if (it.Kind == "FIRE") { bg = Color.FromArgb(230, 220, 38, 38); txt = "🔫 " + it.Label; }
                    else if (it.Kind == "MACRO") { bg = Color.FromArgb(230, 124, 58, 237); txt = "⚡ " + it.Label; }
                    else if (it.Kind == "ZOOM") { bg = Color.FromArgb(230, 5, 150, 105); txt = "🔍 " + it.Label; }

                    Border chip = MakeChip(txt, bg);
                    AttachDragHandlers(chip, idx, false);
                    chip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    Canvas.SetLeft(chip, cx - chip.DesiredSize.Width / 2);
                    Canvas.SetTop(chip, cy - chip.DesiredSize.Height / 2);
                    _canvas.Children.Add(chip);
                }
            }

            if (_waitingForKey)
            {
                double rx = _pendingNormX;
                double ry = _pendingNormY;
                if (_rebindIndex >= 0 && _rebindIndex < _items.Count)
                {
                    rx = _items[_rebindIndex].NormX;
                    ry = _items[_rebindIndex].NormY;
                }
                Ellipse ring = new Ellipse
                {
                    Width = 46,
                    Height = 46,
                    Stroke = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                    StrokeThickness = 3,
                    Fill = new SolidColorBrush(Color.FromArgb(75, 56, 189, 248))
                };
                Canvas.SetLeft(ring, rx * w - 23);
                Canvas.SetTop(ring, ry * h - 23);
                _canvas.Children.Add(ring);
            }
        }

        private Border MakeChip(string text, Color bg)
        {
            Border chip = new Border
            {
                Background = new SolidColorBrush(bg),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(18),
                Padding = new Thickness(11, 5, 11, 5),
                Cursor = Cursors.SizeAll,
                ToolTip = "Drag to move • Double-click to rebind key • Right-click to delete"
            };
            chip.Child = new TextBlock
            {
                Text = text,
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 12
            };
            return chip;
        }

        private void AttachDragHandlers(FrameworkElement el, int index, bool isEndPoint)
        {
            el.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs ev)
            {
                ev.Handled = true;
                if (ev.ClickCount == 2 && !isEndPoint && _items[index].Kind != "WASD" && _items[index].Kind != "FIRE")
                {
                    _waitingForKey = true;
                    _rebindIndex = index;
                    _promptBanner.Text = string.Format("Press new key to rebind [{0}] (Esc to cancel)...", _items[index].Label);
                    return;
                }
                _waitingForKey = false;
                _dragging = true;
                _dragIndex = index;
                _dragEndPoint = isEndPoint;
                _dragStart = ev.GetPosition(_canvas);
                _dragOrigX = isEndPoint ? _items[index].X2 : _items[index].NormX;
                _dragOrigY = isEndPoint ? _items[index].Y2 : _items[index].NormY;
                _canvas.CaptureMouse();
            };

            el.MouseRightButtonDown += delegate(object s, MouseButtonEventArgs ev)
            {
                ev.Handled = true;
                if (index >= 0 && index < _items.Count)
                {
                    string removed = _items[index].Label;
                    _items.RemoveAt(index);
                    _promptBanner.Text = string.Format("Removed [{0}]. Click canvas to add a key.", removed);
                    RedrawItems();
                }
            };
        }
    }

    public class MainWindow : Window
    {
        private const string AndroidDir = @"D:\Android";
        private const string SdkDir = @"D:\Android\Sdk";
        private const string EmuExe = @"D:\Android\Sdk\emulator\emulator.exe";
        private const string AdbExe = @"D:\Android\Sdk\platform-tools\adb.exe";
        private const string TempDir = @"D:\Android\temp";
        private const string ConfigIni = @"D:\Android\avd\PlayStore_PC.avd\config.ini";
        private const string AvdDir = @"D:\Android\avd\PlayStore_PC.avd";
        private const string EmulatorUserIni = @"D:\Android\avd\PlayStore_PC.avd\emulator-user.ini";
        private const string ModeFile = @"D:\Android\DroidDesk\mode.txt";
        private const string ScreenshotDir = @"D:\Android\Screenshots";
        private const string AvdName = "PlayStore_PC";

        // Navigation & Pages
        private Grid _contentHost;
        private List<Button> _navButtons = new List<Button>();
        private List<UIElement> _pages = new List<UIElement>();
        private int _activePageIdx = 0;
        private string _lastHeldSignature = "";

        // Telemetry & Dashboard widgets
        private Ellipse _statusDot;
        private TextBlock _statusText;
        private TextBlock _gpuBadge;
        private TextBlock _ramBadge;
        private TextBlock _pkgBadge;
        private TextBlock _deviceBadge;
        private ListBox _appsList;
        private TextBox _appSearchBox;
        private List<string> _allApps = new List<string>();
        private TextBox _logBox;

        // Device Profiles widgets
        private List<DeviceProfile> _devicePresets;
        private Dictionary<string, Border> _deviceCardBorders = new Dictionary<string, Border>();
        private string _activeDeviceId = "phone_classic";
        private TextBox _custWBox;
        private TextBox _custHBox;
        private TextBox _custDpiBox;
        private TextBox _custRamBox;
        private TextBox _custCoreBox;

        // Keymap Studio widgets
        private Button _btnKeymapToggle;
        private Button _btnHintsToggle;
        private Button _btnAimToggle;
        private Button _btnAutoSwitchToggle;
        private ComboBox _profileCombo;
        private ListBox _bindingsList;
        private Slider _opacitySlider;
        private TextBlock _aiResultBox;
        private bool _keymapEnabled = true;
        private bool _hintsVisible = true;
        private bool _aimLocked = false;
        private bool _autoAppSwitch = true;
        private bool _editorOpen = false;
        private string _activeProfileName = "Productivity";
        private List<KeymapItem> _activeBindings = new List<KeymapItem>();
        private int _guestWidth = 540;
        private int _guestHeight = 960;
        private int _guestRotation = 0;
        private EmulatorTouchClient _touchClient;
        private KeymapHudWindow _hudWindow;
        private PhoneSideBarWindow _sideBarWindow;
        private DispatcherTimer _hudTimer;

        // Phone Remote widgets
        private ComboBox _adbTargetCombo;
        private TextBlock _adbTargetStatusText;
        private TextBox _wifiTargetBox;
        private TextBox _typeRelayBox;
        private TextBox _gpsLatBox;
        private TextBox _gpsLonBox;
        private Button _btnScreenRec;
        private bool _isRecording = false;
        private string _recordingSerial = null;
        private string _lastRecordGuestPath = "/sdcard/Movies/droiddesk_rec.mp4";
        private bool _darkModeGuest = false;
        private string _selectedTargetSerial = null;
        private bool _updatingTargetCombo = false;
        private List<AdbDeviceEntry> _lastOnlineDevices = new List<AdbDeviceEntry>();
        private string _cachedModel = null;

        // Input Hooks
        private IntPtr _kbHookId = IntPtr.Zero;
        private LowLevelKeyboardProc _kbHookProc;
        private IntPtr _mouseHookId = IntPtr.Zero;
        private LowLevelMouseProc _mouseHookProc;
        private HashSet<int> _heldKeys = new HashSet<int>();
        private Dictionary<int, int> _vkToSlot = new Dictionary<int, int>();
        private int _nextTapSlot = 4;
        private bool _wasdActive = false;
        private bool _aimDown = false;
        private double _aimCurNx = 0.68;
        private double _aimCurNy = 0.45;
        private int _lastMouseX = -1;
        private int _lastMouseY = -1;
        private bool _warpingMouse = false;
        private DateTime _lastWheelSwipe = DateTime.MinValue;
        private readonly object _pidLock = new object();
        private HashSet<uint> _emuPids = new HashSet<uint>();
        private IntPtr _cachedEmuHwnd = IntPtr.Zero;

        private string _activeSerial = null;
        private string _cachedGles = null;
        private string _lastFgPackage = "";
        private int _pollCounter = 0;
        private bool _isPolling = false;
        private bool _refreshQueued = false;
        private DispatcherTimer _timer;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public MEMORYSTATUSEX() { this.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode, scanCode, flags, time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData, flags, time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, Delegate lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        private const int SW_RESTORE = 9;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const int WH_KEYBOARD_LL = 13;
        private const int WH_MOUSE_LL = 14;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MOUSEWHEEL = 0x020A;

        public MainWindow()
        {
            Title = "DroidDesk Studio v2.0  —  Modern Open-Source Android Control Hub";
            Width = 1040;
            Height = 700;
            MinWidth = 860;
            MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BrushFromHex("#060913");
            Foreground = BrushFromHex("#F8FAFC");
            FontFamily = new FontFamily("Segoe UI");
            AllowDrop = true;
            Drop += OnWindowDrop;
            DragOver += OnWindowDragOver;

            KeymapStore.EnsureDefaultProfiles();
            _devicePresets = DeviceProfileStore.GetPresets();
            _touchClient = new EmulatorTouchClient();
            _touchClient.SetTarget(false, 0);

            BuildUi();
            DetectInitialDeviceProfile();
            LoadKeymapProfile(_activeProfileName);
            InstallInputHooks();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(2.5);
            _timer.Tick += async delegate { await RefreshTelemetryAsync(); };
            _timer.Start();

            _hudTimer = new DispatcherTimer();
            _hudTimer.Interval = TimeSpan.FromMilliseconds(140);
            _hudTimer.Tick += delegate { UpdateHudAndSidebar(); };
            _hudTimer.Start();

            Loaded += async delegate
            {
                AppendLog("DroidDesk Studio v2.0 ready! F12 toggles Keymap, F1 toggles FPS Mouse Aim, Mouse Wheel scrolls Android natively.");
                await RefreshTelemetryAsync();
                if (!string.IsNullOrEmpty(_activeSerial)) await RefreshAppsAsync();
            };
        }

        protected override void OnClosed(EventArgs e)
        {
            try { if (_kbHookId != IntPtr.Zero) UnhookWindowsHookEx(_kbHookId); } catch { }
            try { if (_mouseHookId != IntPtr.Zero) UnhookWindowsHookEx(_mouseHookId); } catch { }
            try { if (_hudWindow != null) _hudWindow.Close(); } catch { }
            try { if (_sideBarWindow != null) _sideBarWindow.Close(); } catch { }
            try { if (_touchClient != null) _touchClient.Dispose(); } catch { }
            base.OnClosed(e);
        }

        private void BuildUi()
        {
            Grid shell = new Grid();
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // LEFT NAVIGATION RAIL
            Border rail = new Border
            {
                Background = BrushFromHex("#0B1120"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(14, 16, 14, 14)
            };

            DockPanel railDock = new DockPanel();

            // Bottom quick action in rail
            StackPanel railBottom = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            DockPanel.SetDock(railBottom, Dock.Bottom);
            Button launchRailBtn = MakeModernButton("▶ Launch Emulator", "#2563EB", "#1D4ED8", async delegate { await LaunchEmulatorAsync(false); });
            launchRailBtn.Margin = new Thickness(0, 0, 0, 6);
            Button saveRailBtn = MakeModernButton("💾 Save & Close", "#334155", "#475569", async delegate { await SaveAndCloseAsync(); });
            railBottom.Children.Add(launchRailBtn);
            railBottom.Children.Add(saveRailBtn);
            railDock.Children.Add(railBottom);

            // Top Brand & Nav Items
            StackPanel railTop = new StackPanel();
            TextBlock brandTb = new TextBlock
            {
                Text = "DroidDesk Studio",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#F8FAFC")
            };
            TextBlock verTb = new TextBlock
            {
                Text = "v2.0 • Open-Source Edition",
                FontSize = 11,
                Foreground = BrushFromHex("#38BDF8"),
                Margin = new Thickness(0, 2, 0, 12)
            };

            Border statusPill = new Border
            {
                Background = BrushFromHex("#0F172A"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 14)
            };
            StackPanel stRow = new StackPanel { Orientation = Orientation.Horizontal };
            _statusDot = new Ellipse { Width = 9, Height = 9, Fill = BrushFromHex("#64748B"), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            _statusText = new TextBlock { Text = "Checking...", FontSize = 11.5, Foreground = BrushFromHex("#CBD5E1"), TextWrapping = TextWrapping.Wrap, MaxWidth = 155 };
            stRow.Children.Add(_statusDot);
            stRow.Children.Add(_statusText);
            statusPill.Child = stRow;

            railTop.Children.Add(brandTb);
            railTop.Children.Add(verTb);
            railTop.Children.Add(statusPill);

            string[] navTitles = new string[]
            {
                "🏠  Dashboard",
                "📱  Device Profiles",
                "⌨  Keymap & AI Studio",
                "🎮  Phone Remote",
                "📦  App Library",
                "⚡  Turbo Boost",
                "⚖  Open Source & Legal"
            };
            for (int i = 0; i < navTitles.Length; i++)
            {
                int idx = i;
                Button nb = MakeNavButton(navTitles[i], delegate { SwitchPage(idx); return Task.FromResult(0); });
                _navButtons.Add(nb);
                railTop.Children.Add(nb);
            }

            railDock.Children.Add(railTop);
            rail.Child = railDock;
            Grid.SetColumn(rail, 0);
            shell.Children.Add(rail);

            // RIGHT MAIN WORKSPACE
            Grid rightGrid = new Grid { Background = BrushFromHex("#060913"), Margin = new Thickness(16, 14, 16, 12) };
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Telemetry strip
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Page host
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(86) }); // Activity ticker

            // Top Telemetry Strip
            Border topStrip = MakeGlassCard(new Thickness(10, 8, 10, 8));
            Grid topG = new Grid();
            topG.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topG.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topG.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topG.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _gpuBadge = MakeTelemetryItem(topG, 0, "GRAPHICS ENGINE", "Checking GPU...", "#34D399");
            _ramBadge = MakeTelemetryItem(topG, 1, "HOST MEMORY", "Checking RAM...", "#38BDF8");
            _deviceBadge = MakeTelemetryItem(topG, 2, "ACTIVE DEVICE", "PlayStore_PC", "#A78BFA");
            _pkgBadge = MakeTelemetryItem(topG, 3, "FOREGROUND APP", "Waiting...", "#FBBF24");

            topStrip.Child = topG;
            Grid.SetRow(topStrip, 0);
            rightGrid.Children.Add(topStrip);

            // Page Host
            _contentHost = new Grid();
            _pages.Add(BuildDashboardPage());
            _pages.Add(BuildDevicesPage());
            _pages.Add(BuildKeymapPage());
            _pages.Add(BuildRemotePage());
            _pages.Add(BuildAppsPage());
            _pages.Add(BuildBoostPage());
            _pages.Add(BuildLegalPage());

            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visibility = (i == 0) ? Visibility.Visible : Visibility.Collapsed;
                _contentHost.Children.Add(_pages[i]);
            }
            Grid.SetRow(_contentHost, 1);
            rightGrid.Children.Add(_contentHost);

            // Activity Ticker
            _logBox = new TextBox
            {
                IsReadOnly = true,
                Background = BrushFromHex("#030712"),
                Foreground = BrushFromHex("#94A3B8"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.Wrap,
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 6, 0, 0)
            };
            Grid.SetRow(_logBox, 2);
            rightGrid.Children.Add(_logBox);

            Grid.SetColumn(rightGrid, 1);
            shell.Children.Add(rightGrid);

            Content = shell;
            SwitchPage(0);
        }

        private TextBlock MakeTelemetryItem(Grid parent, int col, string label, string val, string colorHex)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(col > 0 ? 10 : 0, 0, 0, 0) };
            sp.Children.Add(new TextBlock { Text = label, FontSize = 9.5, FontWeight = FontWeights.SemiBold, Foreground = BrushFromHex("#64748B") });
            TextBlock tb = new TextBlock { Text = val, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = BrushFromHex(colorHex), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) };
            sp.Children.Add(tb);
            Grid.SetColumn(sp, col);
            parent.Children.Add(sp);
            return tb;
        }

        private ScrollViewer WrapScroll(UIElement content)
        {
            return new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = content
            };
        }

        private UIElement BuildDashboardPage()
        {
            StackPanel sp = new StackPanel();

            Border hero = MakeGlassCard(new Thickness(14));
            StackPanel hs = new StackPanel();
            hs.Children.Add(new TextBlock { Text = "⚡ Engine & Quick Controls", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow r1 = new UniformGridRow(4);
            r1.Add(MakeModernButton("▶ Launch Emulator", "#2563EB", "#1D4ED8", async delegate { await LaunchEmulatorAsync(false); }));
            r1.Add(MakeModernButton("🤖 Auto AI Keymap", "#7C3AED", "#6D28D9", async delegate { await RunAutoAiKeymapAsync(); }));
            r1.Add(MakeModernButton("⚡ Turbo Boost", "#059669", "#047857", async delegate { await TurboBoostAsync(); }));
            r1.Add(MakeModernButton("🔄 Cold Reboot", "#B45309", "#92400E", async delegate { await ColdRebootAsync(); }));
            hs.Children.Add(r1.Panel);
            hero.Child = hs;
            sp.Children.Add(hero);

            Border appsCard = MakeGlassCard(new Thickness(14));
            StackPanel ac = new StackPanel();
            ac.Children.Add(new TextBlock { Text = "🚀 1-Click Core Android Apps", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow r2 = new UniformGridRow(4);
            r2.Add(MakeModernButton("🛍 Play Store", "#1E293B", "#334155", async delegate { await OpenPackageAsync("com.android.vending"); }));
            r2.Add(MakeModernButton("🌐 Chrome", "#1E293B", "#334155", async delegate { await OpenPackageAsync("com.android.chrome"); }));
            r2.Add(MakeModernButton("📁 Files", "#1E293B", "#334155", async delegate { await OpenPackageAsync("com.google.android.documentsui"); }));
            r2.Add(MakeModernButton("⚙ Settings", "#1E293B", "#334155", async delegate { await OpenPackageAsync("com.android.settings"); }));
            ac.Children.Add(r2.Panel);
            appsCard.Child = ac;
            sp.Children.Add(appsCard);

            Border featCard = MakeGlassCard(new Thickness(14));
            StackPanel fc = new StackPanel();
            fc.Children.Add(new TextBlock { Text = "✨ BlueStacks-Class Features Active Right Now", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow r3 = new UniformGridRow(4);
            r3.Add(MakeModernButton("🎯 Visual Key Editor", "#7C3AED", "#6D28D9", async delegate { await OpenKeymapEditorAsync(); }));
            r3.Add(MakeModernButton("📦 Install APK...", "#0284C7", "#0369A1", async delegate { await PickAndInstallApkAsync(); }));
            r3.Add(MakeModernButton("📸 Screenshot (F11)", "#0F766E", "#115E59", async delegate { await CaptureScreenshotAsync(); }));
            r3.Add(MakeModernButton("📱 Switch Phone", "#334155", "#475569", delegate { SwitchPage(1); return Task.FromResult(0); }));
            fc.Children.Add(r3.Panel);
            fc.Children.Add(new TextBlock
            {
                Text = "Tip: Scroll your laptop mouse wheel anywhere over the Android window to smoothly scroll feeds & pages. Drag & drop any .apk directly onto DroidDesk to install!",
                FontSize = 11.5,
                Foreground = BrushFromHex("#94A3B8"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 0)
            });
            featCard.Child = fc;
            sp.Children.Add(featCard);

            return WrapScroll(sp);
        }

        private UIElement BuildDevicesPage()
        {
            StackPanel sp = new StackPanel();

            Border hdr = MakeGlassCard(new Thickness(14));
            StackPanel hs = new StackPanel();
            hs.Children.Add(new TextBlock { Text = "📱 Modern Phone & Tablet Device Selector", FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC") });
            hs.Children.Add(new TextBlock
            {
                Text = "Select any virtual phone, gaming flagship, or tablet hardware profile. All Play Store logins & app data (userdata-qemu.img.qcow2) are 100% preserved.",
                FontSize = 11.5,
                Foreground = BrushFromHex("#94A3B8"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            hdr.Child = hs;
            sp.Children.Add(hdr);

            // Grid of Preset Device Cards (2 columns)
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            int row = 0;
            int col = 0;
            for (int i = 0; i < _devicePresets.Count - 1; i++) // presets excluding custom
            {
                if (col == 0) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                DeviceProfile prof = _devicePresets[i];
                Border card = MakeGlassCard(new Thickness(12));
                card.Margin = new Thickness(col == 0 ? 0 : 6, 0, col == 0 ? 6 : 0, 10);

                StackPanel cs = new StackPanel();
                cs.Children.Add(new TextBlock { Text = prof.Name, FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC") });
                cs.Children.Add(new TextBlock
                {
                    Text = string.Format("{0}  •  {1}x{2} ({3} dpi)  •  {4} MB RAM", prof.Category, prof.Width, prof.Height, prof.Dpi, prof.RamMb),
                    FontSize = 11,
                    Foreground = BrushFromHex("#38BDF8"),
                    Margin = new Thickness(0, 3, 0, 4)
                });
                cs.Children.Add(new TextBlock { Text = prof.Tagline, FontSize = 11, Foreground = BrushFromHex("#94A3B8"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
                cs.Children.Add(MakeModernButton("Apply " + prof.Name, "#2563EB", "#1D4ED8", async delegate { await ApplyDeviceProfileAsync(prof); }));

                card.Child = cs;
                _deviceCardBorders[prof.Id] = card;
                Grid.SetRow(card, row);
                Grid.SetColumn(card, col);
                grid.Children.Add(card);

                col++;
                if (col >= 2) { col = 0; row++; }
            }
            sp.Children.Add(grid);
            UpdateDeviceCardHighlights();

            // Custom Device Builder Card
            DeviceProfile custom = _devicePresets[_devicePresets.Count - 1];
            Border custCard = MakeGlassCard(new Thickness(14));
            StackPanel ccs = new StackPanel();
            ccs.Children.Add(new TextBlock { Text = "🛠 Custom Device Hardware Builder", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow inputs = new UniformGridRow(5);
            _custWBox = AddLabeledBox(inputs, "Width (px)", custom.Width.ToString());
            _custHBox = AddLabeledBox(inputs, "Height (px)", custom.Height.ToString());
            _custDpiBox = AddLabeledBox(inputs, "DPI", custom.Dpi.ToString());
            _custRamBox = AddLabeledBox(inputs, "RAM (MB)", custom.RamMb.ToString());
            _custCoreBox = AddLabeledBox(inputs, "CPU Cores", custom.CpuCores.ToString());
            ccs.Children.Add(inputs.Panel);
            Button applyCust = MakeModernButton("⚡ Save & Apply Custom Device", "#7C3AED", "#6D28D9", async delegate
            {
                int w, h, dpi, ram, cores;
                if (!int.TryParse(_custWBox.Text, out w)) w = 540;
                if (!int.TryParse(_custHBox.Text, out h)) h = 1080;
                if (!int.TryParse(_custDpiBox.Text, out dpi)) dpi = 220;
                if (!int.TryParse(_custRamBox.Text, out ram)) ram = 1536;
                if (!int.TryParse(_custCoreBox.Text, out cores)) cores = 4;

                w = Math.Max(360, Math.Min(1920, w));
                h = Math.Max(360, Math.Min(2400, h));
                dpi = Math.Max(120, Math.Min(480, dpi));
                ram = Math.Max(1024, Math.Min(4096, ram));
                cores = Math.Max(1, Math.Min(8, cores));

                DeviceProfileStore.SaveCustomProfile(w, h, dpi, ram, cores);
                DeviceProfile cp = DeviceProfileStore.LoadCustomProfile();
                await ApplyDeviceProfileAsync(cp);
            });
            applyCust.Margin = new Thickness(0, 10, 0, 0);
            ccs.Children.Add(applyCust);
            custCard.Child = ccs;
            sp.Children.Add(custCard);

            return WrapScroll(sp);
        }

        private TextBox AddLabeledBox(UniformGridRow row, string label, string initial)
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, FontSize = 10.5, Foreground = BrushFromHex("#94A3B8"), Margin = new Thickness(0, 0, 0, 3) });
            TextBox tb = new TextBox
            {
                Text = initial,
                Background = BrushFromHex("#020617"),
                Foreground = BrushFromHex("#F8FAFC"),
                BorderBrush = BrushFromHex("#334155"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 5, 6, 5),
                FontSize = 12
            };
            sp.Children.Add(tb);
            row.Add(sp);
            return tb;
        }

        private UIElement BuildKeymapPage()
        {
            StackPanel sp = new StackPanel();

            Border topCard = MakeGlassCard(new Thickness(14));
            StackPanel ts = new StackPanel();
            ts.Children.Add(new TextBlock { Text = "⌨ Keymapping & Auto-AI Studio (BlueStacks-Class Controls)", FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });

            UniformGridRow row1 = new UniformGridRow(5);
            row1.Add(MakeModernButton("🎯 Visual Editor", "#7C3AED", "#6D28D9", async delegate { await OpenKeymapEditorAsync(); }));
            row1.Add(MakeModernButton("🤖 Auto AI Map", "#9333EA", "#7E22CE", async delegate { await RunAutoAiKeymapAsync(); }));
            _btnKeymapToggle = MakeModernButton("🟢 Keymap: ON (F12)", "#059669", "#047857", delegate { ToggleKeymapEnabled(); return Task.FromResult(0); });
            _btnAimToggle = MakeModernButton("🎯 FPS Aim: OFF (F1)", "#1E293B", "#334155", delegate { ToggleAimLocked(); return Task.FromResult(0); });
            _btnHintsToggle = MakeModernButton("👁 HUD Hints: ON", "#1E293B", "#334155", delegate
            {
                _hintsVisible = !_hintsVisible;
                _btnHintsToggle.Content = _hintsVisible ? "👁 HUD Hints: ON" : "👁 HUD Hints: OFF";
                UpdateHudAndSidebar(true);
                return Task.FromResult(0);
            });
            row1.Add(_btnKeymapToggle);
            row1.Add(_btnAimToggle);
            row1.Add(_btnHintsToggle);
            ts.Children.Add(row1.Panel);

            // Profile selector + Opacity + Auto-switch row
            Grid pGrid = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock pl = new TextBlock { Text = "Profile:", VerticalAlignment = VerticalAlignment.Center, Foreground = BrushFromHex("#CBD5E1"), FontSize = 12, Margin = new Thickness(0, 0, 8, 0) };
            _profileCombo = new ComboBox { VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
            RefreshProfileComboList();
            _profileCombo.SelectionChanged += delegate
            {
                if (_profileCombo.SelectedItem != null)
                {
                    string sel = _profileCombo.SelectedItem.ToString();
                    if (sel != _activeProfileName) LoadKeymapProfile(sel);
                }
            };

            TextBlock ol = new TextBlock { Text = "HUD Opacity:", VerticalAlignment = VerticalAlignment.Center, Foreground = BrushFromHex("#CBD5E1"), FontSize = 12, Margin = new Thickness(14, 0, 8, 0) };
            _opacitySlider = new Slider { Minimum = 0.25, Maximum = 1.0, Value = 0.85, VerticalAlignment = VerticalAlignment.Center };
            _opacitySlider.ValueChanged += delegate
            {
                if (_hudWindow != null) _hudWindow.SetHudOpacity(_opacitySlider.Value);
            };

            _btnAutoSwitchToggle = MakeModernButton("🔁 Auto-App Switch: ON", "#0F766E", "#115E59", delegate
            {
                _autoAppSwitch = !_autoAppSwitch;
                _btnAutoSwitchToggle.Content = _autoAppSwitch ? "🔁 Auto-App Switch: ON" : "🔁 Auto-App Switch: OFF";
                _btnAutoSwitchToggle.Background = BrushFromHex(_autoAppSwitch ? "#0F766E" : "#334155");
                return Task.FromResult(0);
            });
            _btnAutoSwitchToggle.Margin = new Thickness(12, 0, 0, 0);

            Grid.SetColumn(pl, 0);
            Grid.SetColumn(_profileCombo, 1);
            Grid.SetColumn(ol, 2);
            Grid.SetColumn(_opacitySlider, 3);
            Grid.SetColumn(_btnAutoSwitchToggle, 4);
            pGrid.Children.Add(pl);
            pGrid.Children.Add(_profileCombo);
            pGrid.Children.Add(ol);
            pGrid.Children.Add(_opacitySlider);
            pGrid.Children.Add(_btnAutoSwitchToggle);
            ts.Children.Add(pGrid);

            topCard.Child = ts;
            sp.Children.Add(topCard);

            // AI Reasoning Summary + Bindings List
            Border aiCard = MakeGlassCard(new Thickness(12));
            StackPanel ais = new StackPanel();
            ais.Children.Add(new TextBlock { Text = "🤖 AI Keymap Analyzer & Active Bindings", FontSize = 12.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#A78BFA"), Margin = new Thickness(0, 0, 0, 6) });
            _aiResultBox = new TextBlock
            {
                Text = "Click 'Auto AI Map' while any Android app or game is open — DroidDesk inspects the live UI hierarchy & HUD button contrast to generate a complete keymap automatically.",
                FontSize = 11.5,
                Foreground = BrushFromHex("#CBD5E1"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            };
            ais.Children.Add(_aiResultBox);

            _bindingsList = new ListBox
            {
                Height = 165,
                Background = BrushFromHex("#020617"),
                Foreground = BrushFromHex("#E2E8F0"),
                BorderBrush = BrushFromHex("#1E293B"),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5
            };
            ais.Children.Add(_bindingsList);

            UniformGridRow rClear = new UniformGridRow(3);
            rClear.Panel.Margin = new Thickness(0, 8, 0, 0);
            rClear.Add(MakeModernButton("💾 Save to App Profile", "#0284C7", "#0369A1", delegate
            {
                string pkgProf = KeymapStore.GetAppProfileName(string.IsNullOrEmpty(_lastFgPackage) ? "custom_app" : _lastFgPackage);
                KeymapStore.SaveProfile(pkgProf, _activeBindings);
                RefreshProfileComboList();
                LoadKeymapProfile(pkgProf);
                AppendLog("Saved current keymap as dedicated profile for [" + _lastFgPackage + "].");
                return Task.FromResult(0);
            }));
            rClear.Add(MakeModernButton("🗑 Clear Profile Keys", "#991B1B", "#7F1D1D", delegate
            {
                _activeBindings.Clear();
                KeymapStore.SaveProfile(_activeProfileName, _activeBindings);
                RefreshBindingsListUi();
                UpdateHudAndSidebar(true);
                return Task.FromResult(0);
            }));
            rClear.Add(MakeModernButton("↺ Restore Default Preset", "#334155", "#475569", delegate
            {
                string path = KeymapStore.GetProfilePath(_activeProfileName);
                if (File.Exists(path)) File.Delete(path);
                KeymapStore.EnsureDefaultProfiles();
                LoadKeymapProfile(_activeProfileName);
                return Task.FromResult(0);
            }));
            ais.Children.Add(rClear.Panel);

            aiCard.Child = ais;
            sp.Children.Add(aiCard);

            return WrapScroll(sp);
        }

        private UIElement BuildRemotePage()
        {
            StackPanel sp = new StackPanel();

            // Multi-Target ADB Selector & Wi-Fi Phone Bridge
            Border targetCard = MakeGlassCard(new Thickness(14));
            StackPanel tgs = new StackPanel();
            tgs.Children.Add(new TextBlock { Text = "📡 Active ADB Target (Emulator, USB Phone & Wi-Fi ADB)", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });

            Grid targetRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock tgtLabel = new TextBlock { Text = "Target:", VerticalAlignment = VerticalAlignment.Center, Foreground = BrushFromHex("#CBD5E1"), FontSize = 12, Margin = new Thickness(0, 0, 8, 0) };
            _adbTargetCombo = new ComboBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 12,
                ToolTip = "Select Android Emulator, plugged-in USB phone, or Wi-Fi ADB phone"
            };
            _adbTargetCombo.SelectionChanged += async delegate
            {
                if (_updatingTargetCombo || _adbTargetCombo.SelectedItem == null) return;
                string sel = _adbTargetCombo.SelectedItem.ToString();
                if (!string.Equals(sel, _selectedTargetSerial, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedTargetSerial = sel;
                    _cachedGles = null;
                    _cachedModel = null;
                    _lastFgPackage = "";
                    AppendLog("Switched active ADB target to: " + sel);
                    await RefreshTelemetryAsync();
                }
            };
            _adbTargetStatusText = new TextBlock
            {
                Text = "Scanning ADB targets...",
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = BrushFromHex("#38BDF8"),
                FontSize = 11.5,
                Margin = new Thickness(12, 0, 8, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Button refreshTargetsBtn = MakeModernButton("↻ Refresh Devices", "#1E293B", "#334155", async delegate { await RefreshTelemetryAsync(); });

            Grid.SetColumn(tgtLabel, 0);
            Grid.SetColumn(_adbTargetCombo, 1);
            Grid.SetColumn(_adbTargetStatusText, 2);
            Grid.SetColumn(refreshTargetsBtn, 3);
            targetRow.Children.Add(tgtLabel);
            targetRow.Children.Add(_adbTargetCombo);
            targetRow.Children.Add(_adbTargetStatusText);
            targetRow.Children.Add(refreshTargetsBtn);
            tgs.Children.Add(targetRow);

            Grid wifiRow = new Grid();
            wifiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            wifiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            wifiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            wifiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock wifiLbl = new TextBlock { Text = "Wi-Fi Phone IP:Port:", VerticalAlignment = VerticalAlignment.Center, Foreground = BrushFromHex("#CBD5E1"), FontSize = 12, Margin = new Thickness(0, 0, 8, 0) };
            _wifiTargetBox = new TextBox
            {
                Background = BrushFromHex("#020617"),
                Foreground = BrushFromHex("#F8FAFC"),
                BorderBrush = BrushFromHex("#334155"),
                Padding = new Thickness(8, 6, 8, 6),
                FontSize = 12,
                Text = "",
                ToolTip = "Enter phone IP:Port (e.g. 192.168.1.50:5555) from Android Wireless Debugging or adb tcpip 5555"
            };
            Button connectWifiBtn = MakeModernButton("🔗 Connect Wi-Fi", "#0284C7", "#0369A1", async delegate { await ConnectWifiPhoneAsync(); });
            connectWifiBtn.Margin = new Thickness(8, 0, 0, 0);
            Button disconnectWifiBtn = MakeModernButton("✖ Disconnect", "#334155", "#475569", async delegate { await DisconnectWifiPhoneAsync(); });
            disconnectWifiBtn.Margin = new Thickness(6, 0, 0, 0);

            Grid.SetColumn(wifiLbl, 0);
            Grid.SetColumn(_wifiTargetBox, 1);
            Grid.SetColumn(connectWifiBtn, 2);
            Grid.SetColumn(disconnectWifiBtn, 3);
            wifiRow.Children.Add(wifiLbl);
            wifiRow.Children.Add(_wifiTargetBox);
            wifiRow.Children.Add(connectWifiBtn);
            wifiRow.Children.Add(disconnectWifiBtn);
            tgs.Children.Add(wifiRow);

            targetCard.Child = tgs;
            sp.Children.Add(targetCard);

            Border hwCard = MakeGlassCard(new Thickness(14));
            StackPanel hs = new StackPanel();
            hs.Children.Add(new TextBlock { Text = "🎮 Full Phone Hardware & System Remote", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });

            UniformGridRow r1 = new UniformGridRow(5);
            r1.Add(MakeModernButton("◀ Back", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(4); }));
            r1.Add(MakeModernButton("● Home", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(3); }));
            r1.Add(MakeModernButton("▢ Recents", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(187); }));
            r1.Add(MakeModernButton("🔒 Power", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(26); }));
            r1.Add(MakeModernButton("🔄 Rotate", "#2563EB", "#1D4ED8", async delegate { await ToggleGuestRotationAsync(); }));
            hs.Children.Add(r1.Panel);

            UniformGridRow r2 = new UniformGridRow(5);
            r2.Panel.Margin = new Thickness(0, 8, 0, 0);
            r2.Add(MakeModernButton("🔊 Vol +", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(24); }));
            r2.Add(MakeModernButton("🔉 Vol -", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(25); }));
            r2.Add(MakeModernButton("🔔 Shade", "#1E293B", "#334155", async delegate { await RunAdbShellLogAsync("cmd statusbar expand-notifications", "Opened Notifications Shade."); }));
            r2.Add(MakeModernButton("🌙 Dark Mode", "#1E293B", "#334155", async delegate
            {
                _darkModeGuest = !_darkModeGuest;
                await RunAdbShellLogAsync(_darkModeGuest ? "cmd uimode night yes" : "cmd uimode night no", "Toggled Android Dark Mode.");
            }));
            _btnScreenRec = MakeModernButton("⏺ Record MP4", "#DC2626", "#B91C1C", async delegate { await ToggleScreenRecordAsync(); });
            r2.Add(_btnScreenRec);
            hs.Children.Add(r2.Panel);
            hwCard.Child = hs;
            sp.Children.Add(hwCard);

            // PC-to-Phone Keyboard & Clipboard Bridge
            Border textCard = MakeGlassCard(new Thickness(14));
            StackPanel ts = new StackPanel();
            ts.Children.Add(new TextBlock { Text = "⌨ PC-to-Phone Keyboard Relay & Clipboard Sync", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 6) });
            Grid tg = new Grid();
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _typeRelayBox = new TextBox
            {
                Background = BrushFromHex("#020617"),
                Foreground = BrushFromHex("#F8FAFC"),
                BorderBrush = BrushFromHex("#334155"),
                Padding = new Thickness(8, 6, 8, 6),
                FontSize = 12,
                Text = ""
            };
            Button sendTxtBtn = MakeModernButton("Type Into Phone", "#0284C7", "#0369A1", async delegate { await SendTextToPhoneAsync(_typeRelayBox.Text); });
            sendTxtBtn.Margin = new Thickness(8, 0, 0, 0);
            Button pasteClipBtn = MakeModernButton("📋 Paste PC Clipboard", "#059669", "#047857", async delegate
            {
                if (Clipboard.ContainsText()) await SendTextToPhoneAsync(Clipboard.GetText());
                else AppendLog("PC Clipboard has no text.");
            });
            pasteClipBtn.Margin = new Thickness(6, 0, 0, 0);

            Grid.SetColumn(_typeRelayBox, 0);
            Grid.SetColumn(sendTxtBtn, 1);
            Grid.SetColumn(pasteClipBtn, 2);
            tg.Children.Add(_typeRelayBox);
            tg.Children.Add(sendTxtBtn);
            tg.Children.Add(pasteClipBtn);
            ts.Children.Add(tg);
            textCard.Child = ts;
            sp.Children.Add(textCard);

            // GPS Mock Location + File Push
            Border gpsCard = MakeGlassCard(new Thickness(14));
            StackPanel gs = new StackPanel();
            gs.Children.Add(new TextBlock { Text = "📍 Virtual GPS Location & File Push", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow gr = new UniformGridRow(5);
            _gpsLatBox = AddLabeledBox(gr, "Latitude", "22.5726");
            _gpsLonBox = AddLabeledBox(gr, "Longitude", "88.3639");
            gr.Add(MakeModernButton("📍 Set GPS Fix", "#0F766E", "#115E59", async delegate
            {
                string guardMsg;
                if (!AdbTargetHelper.GuardEmulatorOnlyCommand(_activeSerial, "GPS Mock (emu geo fix)", out guardMsg))
                {
                    AppendLog(guardMsg);
                    return;
                }
                await RunProcessAsync(AdbExe, string.Format("-s {0} emu geo fix {1} {2}", _activeSerial, _gpsLonBox.Text.Trim(), _gpsLatBox.Text.Trim()));
                AppendLog(string.Format("Set GPS coordinates to Lat={0}, Lon={1}.", _gpsLatBox.Text.Trim(), _gpsLonBox.Text.Trim()));
            }));
            gr.Add(MakeModernButton("📁 Push File -> Phone", "#334155", "#475569", async delegate { await PushFileToPhoneAsync(); }));
            gr.Add(MakeModernButton("🔋 Toggle Charging", "#334155", "#475569", async delegate
            {
                string guardMsg;
                if (!AdbTargetHelper.GuardEmulatorOnlyCommand(_activeSerial, "Virtual AC Charger (emu power ac)", out guardMsg))
                {
                    AppendLog(guardMsg);
                    return;
                }
                await RunProcessAsync(AdbExe, string.Format("-s {0} emu power ac off", _activeSerial));
                await Task.Delay(300);
                await RunProcessAsync(AdbExe, string.Format("-s {0} emu power ac on", _activeSerial));
                AppendLog("Cycled virtual AC charger.");
            }));
            gs.Children.Add(gr.Panel);
            gpsCard.Child = gs;
            sp.Children.Add(gpsCard);

            return WrapScroll(sp);
        }

        private UIElement BuildAppsPage()
        {
            Border card = MakeGlassCard(new Thickness(14));
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid top = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _appSearchBox = new TextBox
            {
                Background = BrushFromHex("#020617"),
                Foreground = BrushFromHex("#F8FAFC"),
                BorderBrush = BrushFromHex("#334155"),
                Padding = new Thickness(8, 6, 8, 6),
                FontSize = 12,
                ToolTip = "Filter installed packages..."
            };
            _appSearchBox.TextChanged += delegate { FilterAppsList(); };

            Button refBtn = MakeModernButton("↻ Refresh", "#334155", "#475569", async delegate { await RefreshAppsAsync(); });
            refBtn.Margin = new Thickness(8, 0, 6, 0);
            Button apkBtn = MakeModernButton("📦 Install APK", "#0284C7", "#0369A1", async delegate { await PickAndInstallApkAsync(); });

            Grid.SetColumn(_appSearchBox, 0);
            Grid.SetColumn(refBtn, 1);
            Grid.SetColumn(apkBtn, 2);
            top.Children.Add(_appSearchBox);
            top.Children.Add(refBtn);
            top.Children.Add(apkBtn);
            Grid.SetRow(top, 0);
            g.Children.Add(top);

            _appsList = new ListBox
            {
                Background = BrushFromHex("#020617"),
                Foreground = BrushFromHex("#E2E8F0"),
                BorderBrush = BrushFromHex("#1E293B"),
                FontSize = 12.5,
                Padding = new Thickness(4)
            };
            _appsList.MouseDoubleClick += async delegate
            {
                if (_appsList.SelectedItem != null) await OpenPackageAsync(_appsList.SelectedItem.ToString());
            };
            Grid.SetRow(_appsList, 1);
            g.Children.Add(_appsList);

            UniformGridRow foot = new UniformGridRow(4);
            foot.Panel.Margin = new Thickness(0, 8, 0, 0);
            foot.Add(MakeModernButton("▶ Launch App", "#2563EB", "#1D4ED8", async delegate
            {
                if (_appsList.SelectedItem != null) await OpenPackageAsync(_appsList.SelectedItem.ToString());
            }));
            foot.Add(MakeModernButton("🤖 AI Map for App", "#7C3AED", "#6D28D9", async delegate
            {
                if (_appsList.SelectedItem != null)
                {
                    await OpenPackageAsync(_appsList.SelectedItem.ToString());
                    await Task.Delay(1500);
                    await RunAutoAiKeymapAsync();
                }
            }));
            foot.Add(MakeModernButton("🛑 Force Stop", "#B45309", "#92400E", async delegate
            {
                if (_appsList.SelectedItem != null && !string.IsNullOrEmpty(_activeSerial))
                {
                    string pkg = _appsList.SelectedItem.ToString();
                    await RunProcessAsync(AdbExe, string.Format("-s {0} shell am force-stop {1}", _activeSerial, pkg));
                    AppendLog("Force-stopped " + pkg);
                }
            }));
            foot.Add(MakeModernButton("🗑 Uninstall", "#991B1B", "#7F1D1D", async delegate
            {
                if (_appsList.SelectedItem != null && !string.IsNullOrEmpty(_activeSerial))
                {
                    string pkg = _appsList.SelectedItem.ToString();
                    string res = await RunProcessAsync(AdbExe, string.Format("-s {0} uninstall {1}", _activeSerial, pkg));
                    AppendLog("Uninstall " + pkg + ": " + res.Trim());
                    await RefreshAppsAsync();
                }
            }));
            Grid.SetRow(foot.Panel, 2);
            g.Children.Add(foot.Panel);

            card.Child = g;
            return card;
        }

        private UIElement BuildBoostPage()
        {
            StackPanel sp = new StackPanel();
            Border c1 = MakeGlassCard(new Thickness(14));
            StackPanel s1 = new StackPanel();
            s1.Children.Add(new TextBlock { Text = "⚡ Performance, Memory & Intel HD 4400 Optimizer", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 6) });
            s1.Children.Add(new TextBlock
            {
                Text = "Tuned specifically for dual-core laptops (8 GB RAM, Intel HD 4400 OpenGL ES 3.0) with all caches & snapshots strictly on D:\\Android.",
                FontSize = 11.5,
                Foreground = BrushFromHex("#94A3B8"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            UniformGridRow r1 = new UniformGridRow(3);
            r1.Add(MakeModernButton("⚡ 1-Click Turbo Boost", "#059669", "#047857", async delegate { await TurboBoostAsync(); }));
            r1.Add(MakeModernButton("🚀 Snappy 0.5x Animations", "#0284C7", "#0369A1", async delegate
            {
                await RunAdbShellLogAsync("settings put global window_animation_scale 0.5", "Window animation scale = 0.5x");
                await RunAdbShellLogAsync("settings put global transition_animation_scale 0.5", "Transition animation scale = 0.5x");
                await RunAdbShellLogAsync("settings put global animator_duration_scale 0.5", "Animator duration scale = 0.5x");
            }));
            r1.Add(MakeModernButton("🧹 Trim Storage (fstrim)", "#334155", "#475569", async delegate { await RunAdbShellLogAsync("sm fstrim", "Requested Android storage fstrim."); }));
            s1.Children.Add(r1.Panel);
            c1.Child = s1;
            sp.Children.Add(c1);

            Border c2 = MakeGlassCard(new Thickness(14));
            StackPanel s2 = new StackPanel();
            s2.Children.Add(new TextBlock { Text = "📊 Hardware Diagnostics", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 6) });
            s2.Children.Add(new TextBlock
            {
                Text = "• Renderer: Emulator v34.2.16.0 (-gpu host, Vulkan=off, GLDirectMem=off)\n• Touch Channel: Direct QEMU Console TCP (127.0.0.1:5554) < 2ms latency\n• Storage Safety: C:\\ protected; all AVD images & temp buffers on D:\\Android",
                FontSize = 12,
                Foreground = BrushFromHex("#CBD5E1"),
                LineHeight = 20
            });
            c2.Child = s2;
            sp.Children.Add(c2);

            return WrapScroll(sp);
        }

        private UIElement BuildLegalPage()
        {
            StackPanel sp = new StackPanel();
            Border c = MakeGlassCard(new Thickness(16));
            StackPanel s = new StackPanel();
            s.Children.Add(new TextBlock { Text = "⚖ Open-Source Ownership, Copyright & Architecture", FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            s.Children.Add(new TextBlock
            {
                Text =
                "1. YOUR ORIGINAL CREATION (MIT License):\n" +
                "   You own full copyright to DroidDesk Studio (this UI Hub, Visual Keymap Editor, Auto-AI Keymapper, Device Profile Switcher, QEMU Touch Bridge, and showcase web tools) and can publish it freely on GitHub & Hugging Face.\n\n" +
                "2. EXTERNAL COMPONENTS (DO NOT REDISTRIBUTE):\n" +
                "   • Google Android SDK, Platform Tools (adb), Android Emulator binary, and Google Play Store system images (.img) belong to Google LLC / AOSP (Apache-2.0 & Android SDK License).\n" +
                "   • Open-source repo includes ONLY DroidDesk source code + scripts + installer instructions — never proprietary .img files or secrets.\n\n" +
                "3. DROIDDESK vs BLUESTACKS (Honest Engineering):\n" +
                "   • DroidDesk wins on: 0 ads/bloat, <45 MB control hub RAM, transparent open-source code, direct TCP keymapping, and ADB/Vision Auto-AI mapping.\n" +
                "   • BlueStacks wins on: custom hypervisor/ARM-to-x86 binary translation & proprietary DirectX/Vulkan wrappers for heavy ARM-only 3D games.\n\n" +
                "4. SHOWCASE LINKS:\n" +
                "   • GitHub: https://github.com/anupamsahoo4508/DroidDesk-Studio\n" +
                "   • Hugging Face Space: https://huggingface.co/spaces/DevAnupam2008/DroidDesk-Studio",
                FontSize = 11.8,
                Foreground = BrushFromHex("#CBD5E1"),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18
            });
            c.Child = s;
            sp.Children.Add(c);
            return WrapScroll(sp);
        }

        private void SwitchPage(int idx)
        {
            _activePageIdx = idx;
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visibility = (i == idx) ? Visibility.Visible : Visibility.Collapsed;
            }
            for (int i = 0; i < _navButtons.Count; i++)
            {
                bool active = (i == idx);
                _navButtons[i].Background = BrushFromHex(active ? "#1D4ED8" : "#0F172A");
                _navButtons[i].BorderBrush = BrushFromHex(active ? "#38BDF8" : "#1E293B");
                _navButtons[i].Foreground = BrushFromHex(active ? "#FFFFFF" : "#CBD5E1");
            }
        }

        private class UniformGridRow
        {
            public Grid Panel;
            private int _col = 0;
            public UniformGridRow(int cols)
            {
                Panel = new Grid();
                for (int i = 0; i < cols; i++) Panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }
            public void Add(FrameworkElement el)
            {
                if (_col > 0)
                {
                    Thickness m = el.Margin;
                    el.Margin = new Thickness(8, m.Top, m.Right, m.Bottom);
                }
                Grid.SetColumn(el, _col);
                Panel.Children.Add(el);
                _col++;
            }
        }

        private Border MakeGlassCard(Thickness pad)
        {
            return new Border
            {
                Background = BrushFromHex("#0F172A"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = pad,
                Margin = new Thickness(0, 0, 0, 10)
            };
        }

        private Button MakeNavButton(string text, Func<Task> onClick)
        {
            Button b = MakeModernButton(text, "#0F172A", "#1E293B", onClick);
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Padding = new Thickness(12, 9, 10, 9);
            b.Margin = new Thickness(0, 0, 0, 5);
            b.FontSize = 12;
            return b;
        }

        private Button MakeModernButton(string text, string hexBg, string hexHover, Func<Task> onClick)
        {
            Button btn = new Button
            {
                Content = text,
                Background = BrushFromHex(hexBg),
                Foreground = BrushFromHex("#F8FAFC"),
                BorderBrush = BrushFromHex("#334155"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };

            // Rounded modern WPF ControlTemplate in C# 5.0
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, new TemplateBindingExtension(Button.HorizontalContentAlignmentProperty));
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            tpl.VisualTree = border;
            btn.Template = tpl;
            btn.HorizontalContentAlignment = HorizontalAlignment.Center;

            btn.MouseEnter += delegate { btn.Opacity = 0.90; };
            btn.MouseLeave += delegate { btn.Opacity = 1.0; };
            btn.Click += async delegate
            {
                btn.IsEnabled = false;
                try { await onClick(); }
                finally { btn.IsEnabled = true; }
            };
            return btn;
        }

        private static SolidColorBrush BrushFromHex(string hex)
        {
            return (SolidColorBrush)(new BrushConverter().ConvertFromString(hex));
        }

        private void AppendLog(string msg)
        {
            string line = string.Format("[{0}] {1}", DateTime.Now.ToString("HH:mm:ss"), msg);
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(new Action(delegate { AppendLog(msg); }));
                return;
            }
            if (_logBox.Text.Length > 8000)
            {
                _logBox.Text = _logBox.Text.Substring(_logBox.Text.Length - 4000);
            }
            if (_logBox.Text.Length > 0) _logBox.AppendText(Environment.NewLine);
            _logBox.AppendText(line);
            _logBox.ScrollToEnd();
        }

        private void RefreshProfileComboList()
        {
            if (_profileCombo == null) return;
            List<string> profs = KeymapStore.ListAllProfiles();
            _profileCombo.Items.Clear();
            for (int i = 0; i < profs.Count; i++) _profileCombo.Items.Add(profs[i]);
            _profileCombo.SelectedItem = _activeProfileName;
        }

        private void LoadKeymapProfile(string prof)
        {
            _activeProfileName = prof;
            _activeBindings = KeymapStore.LoadProfile(prof);
            if (_profileCombo != null && (_profileCombo.SelectedItem == null || _profileCombo.SelectedItem.ToString() != prof))
            {
                if (!_profileCombo.Items.Contains(prof)) _profileCombo.Items.Add(prof);
                _profileCombo.SelectedItem = prof;
            }
            _heldKeys.Clear();
            _wasdActive = false;
            RefreshBindingsListUi();
            UpdateHudAndSidebar(true);
        }

        private void RefreshBindingsListUi()
        {
            if (_bindingsList == null) return;
            _bindingsList.Items.Clear();
            for (int i = 0; i < _activeBindings.Count; i++)
            {
                KeymapItem it = _activeBindings[i];
                if (it.Kind == "SWIPE")
                {
                    _bindingsList.Items.Add(string.Format("[{0}] SWIPE ({1:0.00},{2:0.00}) -> ({3:0.00},{4:0.00})", it.Label, it.NormX, it.NormY, it.X2, it.Y2));
                }
                else if (it.Kind == "WASD")
                {
                    _bindingsList.Items.Add(string.Format("[WASD] JOYSTICK center=({0:0.00},{1:0.00}) r={2:0.00}", it.NormX, it.NormY, it.NormRadius));
                }
                else if (it.Kind == "AIM")
                {
                    _bindingsList.Items.Add(string.Format("[{0}] FPS MOUSE AIM zone=({1:0.00},{2:0.00}) sens={3:0.00}", it.Label, it.NormX, it.NormY, it.NormRadius));
                }
                else
                {
                    _bindingsList.Items.Add(string.Format("[{0}] {1} at ({2:0.00},{3:0.00})", it.Label, it.Kind, it.NormX, it.NormY));
                }
            }
        }

        private void ToggleKeymapEnabled()
        {
            _keymapEnabled = !_keymapEnabled;
            ReleaseAllInputState();
            if (!_keymapEnabled) _aimLocked = false;
            if (_btnKeymapToggle != null)
            {
                _btnKeymapToggle.Content = _keymapEnabled ? "🟢 Keymap: ON (F12)" : "⚪ Keymap: OFF (F12)";
                _btnKeymapToggle.Background = BrushFromHex(_keymapEnabled ? "#059669" : "#475569");
            }
            UpdateAimButtonUi();
            UpdateHudAndSidebar(true);
            AppendLog(_keymapEnabled ? "Keymap ENABLED (F12 for Typing Mode)." : "Typing Mode ENABLED (F12 to re-enable Keymap).");
        }

        private void ToggleAimLocked()
        {
            _aimLocked = !_aimLocked;
            if (_aimLocked) _keymapEnabled = true;
            else
            {
                _aimDown = false;
                _touchClient.TouchUp(1);
            }
            _lastMouseX = -1;
            _lastMouseY = -1;
            UpdateAimButtonUi();
            UpdateHudAndSidebar(true);
            AppendLog(_aimLocked ? "FPS Mouse Aim LOCKED (F1 to release)." : "FPS Mouse Aim released.");
        }

        private void ReleaseAllInputState()
        {
            bool hadAny = _heldKeys.Count > 0 || _wasdActive || _aimDown || _vkToSlot.Count > 0;
            _heldKeys.Clear();
            _vkToSlot.Clear();
            _wasdActive = false;
            _aimDown = false;
            if (hadAny && _touchClient != null) _touchClient.ReleaseAllSlots();
        }

        private void UpdateAimButtonUi()
        {
            if (_btnAimToggle == null) return;
            _btnAimToggle.Content = _aimLocked ? "🎯 FPS Aim: LOCKED (F1)" : "🎯 FPS Aim: OFF (F1)";
            _btnAimToggle.Background = BrushFromHex(_aimLocked ? "#D97706" : "#1E293B");
        }

        private void InstallInputHooks()
        {
            _kbHookProc = new LowLevelKeyboardProc(KeyboardHookCallback);
            _mouseHookProc = new LowLevelMouseProc(MouseHookCallback);
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hMod = GetModuleHandle(curModule.ModuleName);
                _kbHookId = SetWindowsHookEx(WH_KEYBOARD_LL, _kbHookProc, hMod, 0);
                _mouseHookId = SetWindowsHookEx(WH_MOUSE_LL, _mouseHookProc, hMod, 0);
            }
        }

        private bool IsEmulatorForeground()
        {
            if (string.IsNullOrEmpty(_activeSerial) || !AdbTargetHelper.IsEmulatorSerial(_activeSerial)) return false;
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            lock (_pidLock) { return _emuPids.Contains(pid); }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && !_editorOpen && IsEmulatorForeground())
            {
                int msg = wParam.ToInt32();
                MSLLHOOKSTRUCT ms = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));

                // Smooth Laptop Mouse Wheel -> Android Touch Swipe (or Ctrl+Wheel -> 2-finger Pinch Zoom!)
                if (msg == WM_MOUSEWHEEL)
                {
                    Rect emuBounds = GetEmulatorClientBoundsScreenPx();
                    if (!emuBounds.IsEmpty && emuBounds.Contains(ms.pt.X, ms.pt.Y))
                    {
                        if ((DateTime.UtcNow - _lastWheelSwipe).TotalMilliseconds > 80)
                        {
                            _lastWheelSwipe = DateTime.UtcNow;
                            int delta = (short)((ms.mouseData >> 16) & 0xffff);
                            double normX = Math.Max(0.10, Math.Min(0.90, (ms.pt.X - emuBounds.Left) / Math.Max(1.0, emuBounds.Width)));
                            double normY = Math.Max(0.15, Math.Min(0.85, (ms.pt.Y - emuBounds.Top) / Math.Max(1.0, emuBounds.Height)));
                            bool ctrlDown = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                            if (ctrlDown)
                            {
                                _touchClient.EnqueuePinchZoom(normX, normY, delta > 0);
                            }
                            else
                            {
                                if (delta > 0)
                                    _touchClient.EnqueueSwipeNorm(4, normX, 0.36, normX, 0.64, 5, 10);
                                else
                                    _touchClient.EnqueueSwipeNorm(4, normX, 0.64, normX, 0.36, 5, 10);
                            }
                        }
                        return (IntPtr)1;
                    }
                }

                if (_keymapEnabled && _aimLocked)
                {
                    KeymapItem aim = FindItemByKind("AIM");
                    KeymapItem fire = FindItemByKind("FIRE");

                    if (msg == WM_MOUSEMOVE && aim != null && !_warpingMouse)
                    {
                        Rect r = GetEmulatorClientBoundsScreenPx();
                        if (!r.IsEmpty)
                        {
                            int centerX = (int)(r.Left + r.Width / 2);
                            int centerY = (int)(r.Top + r.Height / 2);
                            if (ms.pt.X == centerX && ms.pt.Y == centerY)
                            {
                                _lastMouseX = centerX;
                                _lastMouseY = centerY;
                                return (IntPtr)1;
                            }
                            if (_lastMouseX >= 0)
                            {
                                int dx = ms.pt.X - _lastMouseX;
                                int dy = ms.pt.Y - _lastMouseY;
                                if (Math.Abs(dx) > 0 || Math.Abs(dy) > 0)
                                {
                                    double sens = aim.NormRadius > 0.2 ? aim.NormRadius : 1.25;
                                    if (!_aimDown)
                                    {
                                        _aimCurNx = aim.NormX;
                                        _aimCurNy = aim.NormY;
                                        _touchClient.TouchDown(1, _aimCurNx, _aimCurNy);
                                        _aimDown = true;
                                    }
                                    double scaleW = Math.Max(500.0, _guestWidth);
                                    double scaleH = Math.Max(500.0, _guestHeight);
                                    double nextNx = _aimCurNx + (dx * sens) / scaleW;
                                    double nextNy = _aimCurNy + (dy * sens) / scaleH;
                                    if (nextNx < 0.20 || nextNx > 0.88 || nextNy < 0.14 || nextNy > 0.86)
                                    {
                                        _touchClient.TouchUp(1);
                                        _aimCurNx = aim.NormX;
                                        _aimCurNy = aim.NormY;
                                        _touchClient.TouchDown(1, _aimCurNx, _aimCurNy);
                                        nextNx = Math.Max(0.20, Math.Min(0.88, _aimCurNx + (dx * sens) / scaleW));
                                        nextNy = Math.Max(0.14, Math.Min(0.86, _aimCurNy + (dy * sens) / scaleH));
                                    }
                                    _aimCurNx = nextNx;
                                    _aimCurNy = nextNy;
                                    _touchClient.TouchMove(1, _aimCurNx, _aimCurNy);
                                }
                            }
                            _warpingMouse = true;
                            SetCursorPos(centerX, centerY);
                            _lastMouseX = centerX;
                            _lastMouseY = centerY;
                            _warpingMouse = false;
                            return (IntPtr)1;
                        }
                    }
                    else if ((msg == WM_LBUTTONDOWN || msg == WM_LBUTTONUP) && fire != null)
                    {
                        if (msg == WM_LBUTTONDOWN) _touchClient.TouchDown(2, fire.NormX, fire.NormY);
                        else _touchClient.TouchUp(2);
                        return (IntPtr)1;
                    }
                    else if (msg == WM_RBUTTONDOWN || msg == WM_RBUTTONUP)
                    {
                        KeymapItem rClick = FindItemByVk(0x02);
                        if (rClick != null)
                        {
                            if (msg == WM_RBUTTONDOWN) _touchClient.TouchDown(3, rClick.NormX, rClick.NormY);
                            else _touchClient.TouchUp(3);
                            return (IntPtr)1;
                        }
                    }
                }
            }
            return CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        private KeymapItem FindItemByKind(string kind)
        {
            if (_activeBindings == null) return null;
            for (int i = 0; i < _activeBindings.Count; i++)
            {
                if (_activeBindings[i].Kind == kind) return _activeBindings[i];
            }
            return null;
        }

        private KeymapItem FindItemByVk(int vk)
        {
            if (_activeBindings == null) return null;
            for (int i = 0; i < _activeBindings.Count; i++)
            {
                if (_activeBindings[i].VkCode == vk) return _activeBindings[i];
            }
            return null;
        }

        private int AllocateTapSlot(int vk)
        {
            int existing;
            if (_vkToSlot.TryGetValue(vk, out existing)) return existing;
            int slot = _nextTapSlot;
            _nextTapSlot++;
            if (_nextTapSlot > 7) _nextTapSlot = 4;
            _vkToSlot[vk] = slot;
            return slot;
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && !_editorOpen && IsEmulatorForeground())
            {
                int msg = wParam.ToInt32();
                bool isDown = (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN);
                bool isUp = (msg == WM_KEYUP || msg == WM_SYSKEYUP);
                if (isDown || isUp)
                {
                    KBDLLHOOKSTRUCT info = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    int vk = (int)info.vkCode;

                    if (vk == 0x7B) // F12
                    {
                        if (isDown && !_heldKeys.Contains(vk))
                        {
                            _heldKeys.Add(vk);
                            Dispatcher.BeginInvoke(new Action(delegate { ToggleKeymapEnabled(); }));
                        }
                        else if (isUp) _heldKeys.Remove(vk);
                        return (IntPtr)1;
                    }

                    if (vk == 0x7A) // F11 screenshot
                    {
                        if (isDown && !_heldKeys.Contains(vk))
                        {
                            _heldKeys.Add(vk);
                            Dispatcher.BeginInvoke(new Action(async delegate { await CaptureScreenshotAsync(); }));
                        }
                        else if (isUp) _heldKeys.Remove(vk);
                        return (IntPtr)1;
                    }

                    if (vk == 0x70 && FindItemByKind("AIM") != null) // F1 FPS Aim Lock
                    {
                        if (isDown && !_heldKeys.Contains(vk))
                        {
                            _heldKeys.Add(vk);
                            Dispatcher.BeginInvoke(new Action(delegate { ToggleAimLocked(); }));
                        }
                        else if (isUp) _heldKeys.Remove(vk);
                        return (IntPtr)1;
                    }

                    if (_keymapEnabled && _activeBindings != null && _activeBindings.Count > 0)
                    {
                        KeymapItem wasd = FindItemByKind("WASD");
                        if (wasd != null && (vk == 0x57 || vk == 0x41 || vk == 0x53 || vk == 0x44))
                        {
                            if (isDown) { if (_heldKeys.Add(vk)) UpdateWasdTouch(wasd); }
                            else { if (_heldKeys.Remove(vk)) UpdateWasdTouch(wasd); }
                            return (IntPtr)1;
                        }

                        for (int i = 0; i < _activeBindings.Count; i++)
                        {
                            KeymapItem it = _activeBindings[i];
                            if (it.VkCode != vk) continue;

                            if (it.Kind == "TAP")
                            {
                                if (isDown)
                                {
                                    if (_heldKeys.Add(vk))
                                    {
                                        int slot = AllocateTapSlot(vk);
                                        _touchClient.TouchDown(slot, it.NormX, it.NormY);
                                    }
                                }
                                else
                                {
                                    _heldKeys.Remove(vk);
                                    int slot;
                                    if (_vkToSlot.TryGetValue(vk, out slot))
                                    {
                                        _touchClient.TouchUp(slot);
                                        _vkToSlot.Remove(vk);
                                    }
                                }
                                return (IntPtr)1;
                            }
                            else if (it.Kind == "SWIPE")
                            {
                                if (isDown && _heldKeys.Add(vk))
                                {
                                    _touchClient.EnqueueSwipeNorm(4, it.NormX, it.NormY, it.X2, it.Y2, 6, 12);
                                }
                                else if (isUp) _heldKeys.Remove(vk);
                                return (IntPtr)1;
                            }
                            else if (it.Kind == "MACRO")
                            {
                                if (isDown && _heldKeys.Add(vk))
                                {
                                    List<System.Windows.Point> pts = ParseMacroNormPoints(it);
                                    _touchClient.EnqueueMacroNorm(5, pts, 45);
                                }
                                else if (isUp) _heldKeys.Remove(vk);
                                return (IntPtr)1;
                            }
                            else if (it.Kind == "ZOOM")
                            {
                                if (isDown && _heldKeys.Add(vk))
                                {
                                    _touchClient.EnqueuePinchZoom(it.NormX, it.NormY, true);
                                }
                                else if (isUp) _heldKeys.Remove(vk);
                                return (IntPtr)1;
                            }
                        }
                    }
                }
            }
            return CallNextHookEx(_kbHookId, nCode, wParam, lParam);
        }

        private List<System.Windows.Point> ParseMacroNormPoints(KeymapItem it)
        {
            List<System.Windows.Point> pts = new List<System.Windows.Point>();
            if (!string.IsNullOrEmpty(it.Extra))
            {
                string[] pairs = it.Extra.Split(';');
                for (int i = 0; i < pairs.Length; i++)
                {
                    string[] xy = pairs[i].Split(',');
                    double nx, ny;
                    if (xy.Length == 2 &&
                        double.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out nx) &&
                        double.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out ny))
                    {
                        pts.Add(new System.Windows.Point(KeymapStore.Clamp01(nx), KeymapStore.Clamp01(ny)));
                    }
                }
            }
            if (pts.Count == 0) pts.Add(new System.Windows.Point(it.NormX, it.NormY));
            return pts;
        }

        private void UpdateWasdTouch(KeymapItem wasd)
        {
            double dx = 0, dy = 0;
            if (_heldKeys.Contains(0x57)) dy -= 1.0;
            if (_heldKeys.Contains(0x53)) dy += 1.0;
            if (_heldKeys.Contains(0x41)) dx -= 1.0;
            if (_heldKeys.Contains(0x44)) dx += 1.0;

            if (dx == 0 && dy == 0)
            {
                if (_wasdActive)
                {
                    _touchClient.TouchUp(0);
                    _wasdActive = false;
                }
                return;
            }

            if (dx != 0 && dy != 0) { dx *= 0.7071; dy *= 0.7071; }
            if (!_wasdActive)
            {
                _touchClient.TouchDown(0, wasd.NormX, wasd.NormY);
                _wasdActive = true;
            }

            double r = wasd.NormRadius > 0.01 ? wasd.NormRadius : 0.11;
            double aspect = _guestHeight > 0 ? (double)Math.Min(_guestWidth, _guestHeight) : 540.0;
            double rx = (r * aspect) / Math.Max(1.0, _guestWidth);
            double ry = (r * aspect) / Math.Max(1.0, _guestHeight);
            double tnx = Math.Max(0.01, Math.Min(0.99, wasd.NormX + dx * rx));
            double tny = Math.Max(0.01, Math.Min(0.99, wasd.NormY + dy * ry));
            _touchClient.TouchMove(0, tnx, tny);
        }

        private Rect GetEmulatorClientBoundsScreenPx()
        {
            IntPtr hwnd = _cachedEmuHwnd != IntPtr.Zero ? _cachedEmuHwnd : FindEmulatorWindowHandle();
            if (hwnd == IntPtr.Zero) return Rect.Empty;
            RECT cr;
            if (!GetClientRect(hwnd, out cr)) return Rect.Empty;
            int pw = cr.Right - cr.Left;
            int ph = cr.Bottom - cr.Top;
            if (pw < 100 || ph < 100) return Rect.Empty;
            POINT pt = new POINT { X = 0, Y = 0 };
            if (!ClientToScreen(hwnd, ref pt)) return Rect.Empty;
            return new Rect(pt.X, pt.Y, pw, ph);
        }

        private Rect GetEmulatorClientBoundsDip()
        {
            Rect px = GetEmulatorClientBoundsScreenPx();
            if (px.IsEmpty) return Rect.Empty;
            PresentationSource src = PresentationSource.FromVisual(this);
            double sx = 1.0, sy = 1.0;
            if (src != null && src.CompositionTarget != null)
            {
                sx = src.CompositionTarget.TransformFromDevice.M11;
                sy = src.CompositionTarget.TransformFromDevice.M22;
            }
            return new Rect(px.Left * sx, px.Top * sy, px.Width * sx, px.Height * sy);
        }

        private void UpdateHudAndSidebar()
        {
            UpdateHudAndSidebar(false);
        }

        private void UpdateHudAndSidebar(bool forceRedraw)
        {
            bool emuAlive = !string.IsNullOrEmpty(_activeSerial) && AdbTargetHelper.IsEmulatorSerial(_activeSerial);
            bool emuFg = emuAlive && !_editorOpen && IsEmulatorForeground();
            if (!emuFg)
            {
                if (_aimLocked)
                {
                    _aimLocked = false;
                    UpdateAimButtonUi();
                }
                ReleaseAllInputState();
            }
            Rect r = emuAlive ? GetEmulatorClientBoundsDip() : Rect.Empty;

            // HUD Overlay
            if (!emuFg || !_hintsVisible || r.IsEmpty)
            {
                if (_hudWindow != null && _hudWindow.IsVisible) _hudWindow.Hide();
            }
            else
            {
                if (_hudWindow == null)
                {
                    _hudWindow = new KeymapHudWindow();
                    if (_opacitySlider != null) _hudWindow.SetHudOpacity(_opacitySlider.Value);
                    forceRedraw = true;
                }
                bool sizeChanged = Math.Abs(_hudWindow.Width - r.Width) > 2 || Math.Abs(_hudWindow.Height - r.Height) > 2;
                _hudWindow.Left = r.Left;
                _hudWindow.Top = r.Top;
                _hudWindow.Width = r.Width;
                _hudWindow.Height = r.Height;
                if (!_hudWindow.IsVisible) { _hudWindow.Show(); forceRedraw = true; }
                string sig = BuildHeldSignature();
                if (forceRedraw || sizeChanged || sig != _lastHeldSignature)
                {
                    _lastHeldSignature = sig;
                    _hudWindow.Redraw(_activeBindings, _keymapEnabled, _aimLocked, _activeProfileName, _heldKeys);
                }
            }

            // Dockable Phone Side-Bar
            if (!emuFg || r.IsEmpty)
            {
                if (_sideBarWindow != null && _sideBarWindow.IsVisible) _sideBarWindow.Hide();
            }
            else
            {
                if (_sideBarWindow == null)
                {
                    _sideBarWindow = new PhoneSideBarWindow();
                    _sideBarWindow.ActionTriggered += OnSideBarAction;
                }
                Rect work = SystemParameters.WorkArea;
                double left = Math.Min(work.Right - 60, r.Right + 6);
                if (left < r.Left) left = Math.Max(work.Left + 4, r.Left - 60);
                double top = Math.Max(work.Top + 4, Math.Min(work.Bottom - _sideBarWindow.Height - 4, r.Top + 12));
                _sideBarWindow.Left = left;
                _sideBarWindow.Top = top;
                if (!_sideBarWindow.IsVisible) _sideBarWindow.Show();
            }
        }

        private string BuildHeldSignature()
        {
            if (_heldKeys.Count == 0) return "";
            StringBuilder sb = new StringBuilder();
            foreach (int k in _heldKeys) sb.Append(k).Append(',');
            return sb.ToString();
        }

        private async void OnSideBarAction(string cmd)
        {
            if (cmd == "AI_MAP") await RunAutoAiKeymapAsync();
            else if (cmd == "EDIT_KEYS") await OpenKeymapEditorAsync();
            else if (cmd == "TOGGLE_KM") ToggleKeymapEnabled();
            else if (cmd == "ROTATE") await ToggleGuestRotationAsync();
            else if (cmd == "VOL_UP") await SendKeyEventAsync(24);
            else if (cmd == "VOL_DN") await SendKeyEventAsync(25);
            else if (cmd == "SNAP") await CaptureScreenshotAsync();
            else if (cmd == "BOOST") await TurboBoostAsync();
            else if (cmd == "BACK") await SendKeyEventAsync(4);
            else if (cmd == "HOME") await SendKeyEventAsync(3);
            else if (cmd == "RECENTS") await SendKeyEventAsync(187);
        }

        private async Task RunAutoAiKeymapAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial))
            {
                AppendLog("Connect a phone or launch the emulator first to run live Auto AI Keymapping.");
                return;
            }
            AppendLog("🤖 Running Auto AI Keymap Analyzer (UI Tree + HUD Vision)...");
            string serial = _activeSerial;
            int gw = _guestWidth;
            int gh = _guestHeight;
            AiKeymapResult res = await Task.Run(new Func<AiKeymapResult>(delegate
            {
                return AiKeymapGenerator.AnalyzeAndGenerate(AdbExe, serial, gw, gh);
            }));

            if (res != null && res.Items != null && res.Items.Count > 0)
            {
                string profName = KeymapStore.GetAppProfileName(res.PackageName);
                KeymapStore.SaveProfile(profName, res.Items);
                RefreshProfileComboList();
                LoadKeymapProfile(profName);
                _keymapEnabled = true;
                if (_btnKeymapToggle != null)
                {
                    _btnKeymapToggle.Content = "🟢 Keymap: ON (F12)";
                    _btnKeymapToggle.Background = BrushFromHex("#059669");
                }
                if (_aiResultBox != null) _aiResultBox.Text = res.Summary;
                AppendLog("🤖 " + res.Summary);
                UpdateHudAndSidebar(true);
            }
            else
            {
                AppendLog("AI Keymap scan returned no bindings.");
            }
        }

        private async Task OpenKeymapEditorAsync()
        {
            Rect r = GetEmulatorClientBoundsDip();
            if (r.IsEmpty)
            {
                Rect work = SystemParameters.WorkArea;
                double w = Math.Min(920, work.Width - 40);
                double h = Math.Min(560, work.Height - 40);
                r = new Rect(work.Left + (work.Width - w) / 2, work.Top + (work.Height - h) / 2, w, h);
                AppendLog("Emulator window not detected — opened preview Visual Keymap Studio.");
            }

            _editorOpen = true;
            UpdateHudAndSidebar();
            try
            {
                Func<Task<AiKeymapResult>> aiCb = null;
                if (!string.IsNullOrEmpty(_activeSerial))
                {
                    string ser = _activeSerial;
                    int gw = _guestWidth;
                    int gh = _guestHeight;
                    aiCb = delegate
                    {
                        return Task.Run(new Func<AiKeymapResult>(delegate
                        {
                            return AiKeymapGenerator.AnalyzeAndGenerate(AdbExe, ser, gw, gh);
                        }));
                    };
                }

                KeymapEditorWindow editor = new KeymapEditorWindow(r, _activeBindings, _activeProfileName, aiCb);
                bool? res = editor.ShowDialog();
                if (res == true)
                {
                    _activeBindings = editor.ResultItems;
                    KeymapStore.SaveProfile(_activeProfileName, _activeBindings);
                    RefreshBindingsListUi();
                    AppendLog(string.Format("Saved {0} keymap control(s) to [{1}].", _activeBindings.Count, _activeProfileName));
                }
            }
            finally
            {
                _editorOpen = false;
                UpdateHudAndSidebar(true);
            }
            await Task.FromResult(0);
        }

        private string ReadGpuModeFromConfig()
        {
            try
            {
                if (File.Exists(ConfigIni))
                {
                    string[] lines = File.ReadAllLines(ConfigIni);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        int eq = lines[i].IndexOf('=');
                        if (eq > 0 && lines[i].Substring(0, eq).Trim().Equals("hw.gpu.mode", StringComparison.OrdinalIgnoreCase))
                        {
                            string val = lines[i].Substring(eq + 1).Trim();
                            if (!string.IsNullOrEmpty(val)) return val;
                        }
                    }
                }
            }
            catch { }
            return "host";
        }

        private Task<string> RunProcessAsync(string exe, string args)
        {
            return Task.Run(new Func<string>(delegate
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = exe;
                    psi.Arguments = args;
                    psi.UseShellExecute = false;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.CreateNoWindow = true;
                    psi.WorkingDirectory = AndroidDir;
                    psi.EnvironmentVariables["ANDROID_HOME"] = SdkDir;
                    psi.EnvironmentVariables["ANDROID_SDK_ROOT"] = SdkDir;
                    psi.EnvironmentVariables["TEMP"] = TempDir;
                    psi.EnvironmentVariables["TMP"] = TempDir;

                    using (Process p = Process.Start(psi))
                    {
                        StringBuilder errSb = new StringBuilder();
                        p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs ev)
                        {
                            if (ev.Data != null) lock (errSb) { errSb.AppendLine(ev.Data); }
                        };
                        p.BeginErrorReadLine();
                        Task<string> outTask = p.StandardOutput.ReadToEndAsync();
                        if (!p.WaitForExit(30000))
                        {
                            try { p.Kill(); } catch { }
                            return "TIMEOUT";
                        }
                        string stdout = outTask.Wait(1500) ? (outTask.Result ?? "") : "";
                        string stderr;
                        lock (errSb) { stderr = errSb.ToString(); }
                        return (stdout + "\n" + stderr).Trim();
                    }
                }
                catch (Exception ex) { return "ERROR: " + ex.Message; }
            }));
        }

        private void RefreshEmuPidsCache()
        {
            Process[] procs = Process.GetProcessesByName("qemu-system-x86_64");
            lock (_pidLock)
            {
                _emuPids.Clear();
                for (int i = 0; i < procs.Length; i++) _emuPids.Add((uint)procs[i].Id);
            }
            _cachedEmuHwnd = procs.Length > 0 ? FindEmulatorWindowHandle() : IntPtr.Zero;
        }

        private void UpdateAdbTargetCombo(List<AdbDeviceEntry> onlineEntries, string activeSerial)
        {
            if (_adbTargetCombo == null) return;
            _updatingTargetCombo = true;
            try
            {
                bool listChanged = (_adbTargetCombo.Items.Count != onlineEntries.Count);
                if (!listChanged)
                {
                    for (int i = 0; i < onlineEntries.Count; i++)
                    {
                        if (!string.Equals(_adbTargetCombo.Items[i].ToString(), onlineEntries[i].Serial, StringComparison.OrdinalIgnoreCase))
                        {
                            listChanged = true;
                            break;
                        }
                    }
                }
                if (listChanged)
                {
                    _adbTargetCombo.Items.Clear();
                    for (int i = 0; i < onlineEntries.Count; i++)
                    {
                        _adbTargetCombo.Items.Add(onlineEntries[i].Serial);
                    }
                }
                if (!string.IsNullOrEmpty(activeSerial))
                {
                    _adbTargetCombo.SelectedItem = activeSerial;
                }
                else
                {
                    _adbTargetCombo.SelectedIndex = -1;
                }
                if (_adbTargetStatusText != null)
                {
                    if (string.IsNullOrEmpty(activeSerial))
                    {
                        _adbTargetStatusText.Text = "No online ADB device";
                        _adbTargetStatusText.Foreground = BrushFromHex("#94A3B8");
                    }
                    else if (AdbTargetHelper.IsEmulatorSerial(activeSerial))
                    {
                        _adbTargetStatusText.Text = "Android Emulator (QEMU TCP + ADB)";
                        _adbTargetStatusText.Foreground = BrushFromHex("#34D399");
                    }
                    else
                    {
                        _adbTargetStatusText.Text = "Physical Phone (USB / Wi-Fi ADB)";
                        _adbTargetStatusText.Foreground = BrushFromHex("#38BDF8");
                    }
                }
            }
            finally { _updatingTargetCombo = false; }
        }

        private async Task ConnectWifiPhoneAsync()
        {
            string raw = _wifiTargetBox != null ? _wifiTargetBox.Text : "";
            string target;
            string err;
            if (!AdbTargetHelper.NormalizeWifiTarget(raw, out target, out err))
            {
                AppendLog(err);
                return;
            }
            AppendLog("Connecting to Wi-Fi ADB phone at " + target + "...");
            string res = await RunProcessAsync(AdbExe, "connect " + target);
            string cleanRes = string.IsNullOrWhiteSpace(res) ? "No output" : res.Replace("\r", "").Replace("\n", " ");
            AppendLog("ADB Wi-Fi: " + cleanRes);
            if (cleanRes.IndexOf("connected to", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleanRes.IndexOf("already connected", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _selectedTargetSerial = target;
                _cachedGles = null;
                _cachedModel = null;
                _lastFgPackage = "";
            }
            await RefreshTelemetryAsync();
        }

        private async Task DisconnectWifiPhoneAsync()
        {
            string raw = _wifiTargetBox != null ? _wifiTargetBox.Text : "";
            string target;
            string err;
            if (!string.IsNullOrWhiteSpace(raw) && AdbTargetHelper.NormalizeWifiTarget(raw, out target, out err))
            {
                string res = await RunProcessAsync(AdbExe, "disconnect " + target);
                AppendLog("ADB Disconnect: " + res.Replace("\r", "").Replace("\n", " "));
                if (string.Equals(_selectedTargetSerial, target, StringComparison.OrdinalIgnoreCase)) _selectedTargetSerial = null;
            }
            else if (!string.IsNullOrEmpty(_activeSerial) && !AdbTargetHelper.IsEmulatorSerial(_activeSerial) && _activeSerial.Contains(":"))
            {
                string res = await RunProcessAsync(AdbExe, "disconnect " + _activeSerial);
                AppendLog("ADB Disconnect: " + res.Replace("\r", "").Replace("\n", " "));
                _selectedTargetSerial = null;
            }
            else
            {
                AppendLog("Enter a Wi-Fi IP:Port to disconnect (or select a Wi-Fi phone target).");
                return;
            }
            await RefreshTelemetryAsync();
        }

        private async Task RefreshTelemetryAsync()
        {
            if (_isPolling)
            {
                _refreshQueued = true;
                return;
            }
            _isPolling = true;
            try
            {
                do
                {
                    _refreshQueued = false;
                    RefreshEmuPidsCache();

                    MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
                    if (GlobalMemoryStatusEx(mem))
                    {
                        double freeGb = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
                        double totalGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                        _ramBadge.Text = string.Format("{0:0.00} / {1:0.00} GB Free", freeGb, totalGb);
                    }

                    string devicesOut = await RunProcessAsync(AdbExe, "devices");
                    List<AdbDeviceEntry> entries = AdbTargetHelper.ParseDevicesOutput(devicesOut);
                    List<AdbDeviceEntry> onlineEntries = new List<AdbDeviceEntry>();
                    bool anyOffline = false;
                    bool anyUnauthorized = false;
                    for (int i = 0; i < entries.Count; i++)
                    {
                        if (entries[i].State == "device") onlineEntries.Add(entries[i]);
                        else if (entries[i].State == "offline") anyOffline = true;
                        else if (entries[i].State == "unauthorized" || entries[i].State == "authorizing") anyUnauthorized = true;
                    }
                    _lastOnlineDevices = onlineEntries;

                    string requestedTarget = _selectedTargetSerial;
                    string serial = AdbTargetHelper.SelectPreferredOnlineSerial(entries, requestedTarget);
                    UpdateAdbTargetCombo(onlineEntries, serial);

                    bool qemuRunning;
                    lock (_pidLock) { qemuRunning = _emuPids.Count > 0; }

                    if (!string.IsNullOrEmpty(serial))
                    {
                        bool isEmu = AdbTargetHelper.IsEmulatorSerial(serial);
                        int port = isEmu ? AdbTargetHelper.ParseEmulatorPort(serial) : 0;
                        _touchClient.SetTarget(isEmu, port);

                        bool newlyConnected = !string.Equals(_activeSerial, serial, StringComparison.OrdinalIgnoreCase);
                        if (newlyConnected)
                        {
                            _cachedGles = null;
                            _cachedModel = null;
                            _lastFgPackage = "";
                            if (string.Equals(_selectedTargetSerial, requestedTarget, StringComparison.OrdinalIgnoreCase))
                            {
                                _selectedTargetSerial = serial;
                            }
                            ReleaseAllInputState();
                            if (isEmu) ReadGuestSizeFromConfig(out _guestWidth, out _guestHeight);
                        }
                        _activeSerial = serial;
                        _statusDot.Fill = BrushFromHex("#10B981");
                        _statusText.Text = string.Format("{0} ({1})", isEmu ? "Emulator" : "Phone", serial);

                        if (!isEmu)
                        {
                            if (string.IsNullOrEmpty(_cachedModel))
                            {
                                string mdl = await RunProcessAsync(AdbExe, string.Format("-s {0} shell getprop ro.product.model", serial));
                                _cachedModel = string.IsNullOrWhiteSpace(mdl) ? serial : mdl.Trim();
                            }
                            if (_deviceBadge != null)
                            {
                                _deviceBadge.Text = newlyConnected
                                    ? string.Format("📱 {0}", _cachedModel)
                                    : string.Format("📱 {0} ({1}x{2})", _cachedModel, _guestWidth, _guestHeight);
                            }
                        }
                        else if (newlyConnected && _deviceBadge != null)
                        {
                            DeviceProfile activeProf = null;
                            for (int i = 0; i < _devicePresets.Count; i++)
                            {
                                if (_devicePresets[i].Id == _activeDeviceId) { activeProf = _devicePresets[i]; break; }
                            }
                            _deviceBadge.Text = activeProf != null
                                ? string.Format("{0} ({1}x{2})", activeProf.Name, _guestWidth, _guestHeight)
                                : string.Format("{0}x{1}", _guestWidth, _guestHeight);
                        }

                        if (string.IsNullOrEmpty(_cachedGles))
                        {
                            string sf = await RunProcessAsync(AdbExe, string.Format("-s {0} shell dumpsys SurfaceFlinger", serial));
                            string[] sfLines = sf.Split('\n');
                            for (int i = 0; i < sfLines.Length; i++)
                            {
                                if (sfLines[i].IndexOf("GLES:", StringComparison.OrdinalIgnoreCase) >= 0) { _cachedGles = sfLines[i].Trim(); break; }
                            }
                            if (!string.IsNullOrEmpty(_cachedGles))
                            {
                                if (_cachedGles.IndexOf("SwiftShader", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    _gpuBadge.Text = "SwiftShader (SW)";
                                    _gpuBadge.Foreground = BrushFromHex("#F59E0B");
                                }
                                else if (_cachedGles.IndexOf("Intel(R) HD Graphics", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    _gpuBadge.Text = "Intel HD 4400 (HW GL)";
                                    _gpuBadge.Foreground = BrushFromHex("#34D399");
                                }
                                else
                                {
                                    _gpuBadge.Text = _cachedGles.Length > 28 ? _cachedGles.Substring(0, 28) + "..." : _cachedGles;
                                    _gpuBadge.Foreground = BrushFromHex("#34D399");
                                }
                            }
                            else if (!isEmu)
                            {
                                _cachedGles = "Physical Phone GPU";
                                _gpuBadge.Text = "Physical Phone GPU";
                                _gpuBadge.Foreground = BrushFromHex("#38BDF8");
                            }
                        }

                        // Poll live guest display size + rotation & foreground app for auto-profile switch
                        _pollCounter++;
                        if (newlyConnected || (_pollCounter % 2 == 0))
                        {
                            string dispOut = await RunProcessAsync(AdbExe, string.Format("-s {0} shell dumpsys window displays", serial));
                            Match dm = Regex.Match(dispOut, @"cur=(\d+)x(\d+)");
                            if (!dm.Success)
                            {
                                string wmOut = await RunProcessAsync(AdbExe, string.Format("-s {0} shell wm size", serial));
                                Match wmOv = Regex.Match(wmOut, @"Override size:\s*(\d+)x(\d+)");
                                Match wmPh = Regex.Match(wmOut, @"Physical size:\s*(\d+)x(\d+)");
                                dm = wmOv.Success ? wmOv : wmPh;
                            }
                            if (dm.Success)
                            {
                                int cw, ch;
                                if (int.TryParse(dm.Groups[1].Value, out cw) && int.TryParse(dm.Groups[2].Value, out ch) && cw > 100 && ch > 100)
                                {
                                    _guestWidth = cw;
                                    _guestHeight = ch;
                                    if (!isEmu && _deviceBadge != null && !string.IsNullOrEmpty(_cachedModel))
                                    {
                                        _deviceBadge.Text = string.Format("📱 {0} ({1}x{2})", _cachedModel, _guestWidth, _guestHeight);
                                    }
                                }
                            }
                            Match rm = Regex.Match(dispOut, @"mCurrentRotation=ROTATION_(\d+)");
                            if (rm.Success)
                            {
                                int deg;
                                if (int.TryParse(rm.Groups[1].Value, out deg))
                                {
                                    _guestRotation = (deg / 90) % 4;
                                    _touchClient.SetGuestRotation(_guestRotation);
                                }
                            }

                            string fgPkg = await Task.Run(new Func<string>(delegate { return AiKeymapGenerator.DetectForegroundPackage(AdbExe, serial); }));
                            if (!string.IsNullOrEmpty(fgPkg))
                            {
                                _pkgBadge.Text = fgPkg;
                                if (_autoAppSwitch && fgPkg != _lastFgPackage)
                                {
                                    _lastFgPackage = fgPkg;
                                    string pkgProf = KeymapStore.GetAppProfileName(fgPkg);
                                    if (File.Exists(KeymapStore.GetProfilePath(pkgProf)))
                                    {
                                        LoadKeymapProfile(pkgProf);
                                        AppendLog("Auto-switched keymap to [" + pkgProf + "] for " + fgPkg);
                                    }
                                }
                            }
                        }

                        if (newlyConnected && string.Equals(_selectedTargetSerial, serial, StringComparison.OrdinalIgnoreCase))
                        {
                            await RefreshAppsAsync();
                        }
                    }
                    else if (qemuRunning || anyOffline)
                    {
                        _touchClient.SetTarget(false, 0);
                        _activeSerial = null;
                        _cachedGles = null;
                        _cachedModel = null;
                        _statusDot.Fill = BrushFromHex("#F59E0B");
                        _statusText.Text = "Booting Android...";
                    }
                    else if (anyUnauthorized)
                    {
                        _touchClient.SetTarget(false, 0);
                        _activeSerial = null;
                        _cachedGles = null;
                        _cachedModel = null;
                        _statusDot.Fill = BrushFromHex("#F59E0B");
                        _statusText.Text = "Allow USB Debug on Phone";
                        _pkgBadge.Text = "Unauthorized";
                    }
                    else
                    {
                        _touchClient.SetTarget(false, 0);
                        _activeSerial = null;
                        _cachedGles = null;
                        _cachedModel = null;
                        ReadGuestSizeFromConfig(out _guestWidth, out _guestHeight);
                        _pkgBadge.Text = "Stopped";
                        _statusDot.Fill = BrushFromHex("#64748B");
                        _statusText.Text = "Ready to Launch";
                        _gpuBadge.Text = "Mode: " + ReadGpuModeFromConfig();
                    }
                }
                while (_refreshQueued);
            }
            finally { _isPolling = false; }
        }

        private async Task LaunchEmulatorAsync(bool coldBoot)
        {
            if (Process.GetProcessesByName("qemu-system-x86_64").Length > 0)
            {
                AppendLog("Emulator is already running.");
                return;
            }
            if (!File.Exists(EmuExe)) { AppendLog("Missing emulator.exe at " + EmuExe); return; }

            string gpuMode = ReadGpuModeFromConfig();
            int ramMb = ReadIntFromConfig("hw.ramSize", 1536);
            string args = string.Format("-avd {0} -gpu {1} -memory {2} -no-boot-anim -no-metrics", AvdName, gpuMode, ramMb);
            if (coldBoot) args += " -no-snapshot-load";

            AppendLog(string.Format("Launching {0} (GPU={1}, RAM={2}MB{3})...", AvdName, gpuMode, ramMb, coldBoot ? ", Cold Boot" : ""));
            await Task.Run(new Action(delegate
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = EmuExe;
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = AndroidDir;
                psi.EnvironmentVariables["ANDROID_HOME"] = SdkDir;
                psi.EnvironmentVariables["ANDROID_SDK_ROOT"] = SdkDir;
                psi.EnvironmentVariables["TEMP"] = TempDir;
                psi.EnvironmentVariables["TMP"] = TempDir;
                Process.Start(psi);
            }));
            await RefreshTelemetryAsync();
        }

        private async Task TurboBoostAsync()
        {
            // Boost host QEMU priority cleanly + kill background Android apps
            try
            {
                Process[] procs = Process.GetProcessesByName("qemu-system-x86_64");
                for (int i = 0; i < procs.Length; i++) procs[i].PriorityClass = ProcessPriorityClass.AboveNormal;
            }
            catch { }

            if (string.IsNullOrEmpty(_activeSerial))
            {
                AppendLog("Host priority boosted; start emulator to trim guest Android RAM.");
                return;
            }
            AppendLog("⚡ Turbo Boost: Killing background Android tasks & trimming cache...");
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell am kill-all", _activeSerial));
            string memOut = await RunProcessAsync(AdbExe, string.Format("-s {0} shell free -m", _activeSerial));
            string[] lines = memOut.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("Mem:", StringComparison.OrdinalIgnoreCase))
                {
                    AppendLog("Guest RAM: " + lines[i].Trim());
                    break;
                }
            }
        }

        private async Task SaveAndCloseAsync()
        {
            string guardMsg;
            if (!AdbTargetHelper.GuardEmulatorOnlyCommand(_activeSerial, "Save & Close (emu avd snapshot / emu kill)", out guardMsg))
            {
                AppendLog(guardMsg);
                return;
            }
            AppendLog("Saving Quick Boot snapshot (default_boot)...");
            await RunProcessAsync(AdbExe, string.Format("-s {0} emu avd snapshot save default_boot", _activeSerial));
            AppendLog("Closing emulator cleanly...");
            await RunProcessAsync(AdbExe, string.Format("-s {0} emu kill", _activeSerial));
            await Task.Delay(1500);
            await RefreshTelemetryAsync();
        }

        private async Task ColdRebootAsync()
        {
            if (!string.IsNullOrEmpty(_activeSerial) && !AdbTargetHelper.IsEmulatorSerial(_activeSerial))
            {
                AppendLog(string.Format("Cold Reboot is emulator-only and will not stop physical phone ({0}).", _activeSerial));
                return;
            }
            if (!string.IsNullOrEmpty(_activeSerial) && AdbTargetHelper.IsEmulatorSerial(_activeSerial))
            {
                AppendLog("Stopping emulator for clean cold reboot...");
                await RunProcessAsync(AdbExe, string.Format("-s {0} emu kill", _activeSerial));
                await Task.Delay(3000);
            }
            await LaunchEmulatorAsync(true);
        }

        private async Task OpenPackageAsync(string pkg)
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first."); return; }
            AppendLog("Launching " + pkg + "...");
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell monkey -p {1} -c android.intent.category.LAUNCHER 1", _activeSerial, pkg));
        }

        private async Task RefreshAppsAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) return;
            string raw = await RunProcessAsync(AdbExe, string.Format("-s {0} shell pm list packages -3", _activeSerial));
            _allApps.Clear();
            string[] lines = raw.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("package:", StringComparison.OrdinalIgnoreCase)) _allApps.Add(line.Substring("package:".Length));
            }
            _allApps.Sort(StringComparer.OrdinalIgnoreCase);
            FilterAppsList();
            AppendLog(string.Format("Loaded {0} user-installed app(s).", _allApps.Count));
        }

        private void FilterAppsList()
        {
            if (_appsList == null) return;
            string q = (_appSearchBox != null ? _appSearchBox.Text : "").Trim();
            _appsList.Items.Clear();
            for (int i = 0; i < _allApps.Count; i++)
            {
                if (string.IsNullOrEmpty(q) || _allApps[i].IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _appsList.Items.Add(_allApps[i]);
                }
            }
        }

        private void ReadGuestSizeFromConfig(out int w, out int h)
        {
            w = 540;
            h = 960;
            try
            {
                if (File.Exists(ConfigIni))
                {
                    string[] lines = File.ReadAllLines(ConfigIni);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        int eq = lines[i].IndexOf('=');
                        if (eq <= 0) continue;
                        string key = lines[i].Substring(0, eq).Trim();
                        string val = lines[i].Substring(eq + 1).Trim();
                        if (key.Equals("hw.lcd.width", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out w);
                        else if (key.Equals("hw.lcd.height", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out h);
                    }
                }
            }
            catch { }
        }

        private int ReadIntFromConfig(string keyName, int fallback)
        {
            try
            {
                if (File.Exists(ConfigIni))
                {
                    string[] lines = File.ReadAllLines(ConfigIni);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        int eq = lines[i].IndexOf('=');
                        if (eq > 0 && lines[i].Substring(0, eq).Trim().Equals(keyName, StringComparison.OrdinalIgnoreCase))
                        {
                            int v;
                            if (int.TryParse(lines[i].Substring(eq + 1).Trim(), out v)) return v;
                        }
                    }
                }
            }
            catch { }
            return fallback;
        }

        private void DetectInitialDeviceProfile()
        {
            int w, h;
            ReadGuestSizeFromConfig(out w, out h);
            _guestWidth = w;
            _guestHeight = h;
            _guestRotation = w > h ? 0 : 0;
            for (int i = 0; i < _devicePresets.Count; i++)
            {
                if (_devicePresets[i].Width == w && _devicePresets[i].Height == h)
                {
                    _activeDeviceId = _devicePresets[i].Id;
                    break;
                }
            }
            if (_deviceBadge != null) _deviceBadge.Text = string.Format("{0}x{1}", w, h);
            UpdateDeviceCardHighlights();
        }

        private void UpdateDeviceCardHighlights()
        {
            foreach (KeyValuePair<string, Border> kv in _deviceCardBorders)
            {
                bool active = (kv.Key == _activeDeviceId);
                kv.Value.BorderBrush = BrushFromHex(active ? "#10B981" : "#1E293B");
                kv.Value.BorderThickness = new Thickness(active ? 2.0 : 1.0);
            }
        }

        private async Task ApplyDeviceProfileAsync(DeviceProfile prof)
        {
            int curW, curH;
            ReadGuestSizeFromConfig(out curW, out curH);
            bool sameOrientation = (curW < curH) == (prof.Width < prof.Height);
            bool sameDims = (curW == prof.Width && curH == prof.Height);

            _activeDeviceId = prof.Id;
            bool physicalActive = !string.IsNullOrEmpty(_activeSerial) && !AdbTargetHelper.IsEmulatorSerial(_activeSerial);
            if (!physicalActive)
            {
                _guestWidth = prof.Width;
                _guestHeight = prof.Height;
                _guestRotation = 0;
                _touchClient.SetGuestRotation(0);
                if (_deviceBadge != null) _deviceBadge.Text = string.Format("{0} ({1}x{2})", prof.Name, prof.Width, prof.Height);
            }
            UpdateDeviceCardHighlights();
            try { File.WriteAllText(ModeFile, prof.Orientation == "portrait" ? "Phone" : "Tablet", Encoding.UTF8); } catch { }

            UpdateConfigIniForDevice(prof);
            WriteUserIniForDevice(prof);

            string emuSerial = null;
            for (int i = 0; i < _lastOnlineDevices.Count; i++)
            {
                if (_lastOnlineDevices[i].IsEmulator && _lastOnlineDevices[i].State == "device")
                {
                    emuSerial = _lastOnlineDevices[i].Serial;
                    break;
                }
            }
            bool wasEmuRunning = !string.IsNullOrEmpty(emuSerial) || Process.GetProcessesByName("qemu-system-x86_64").Length > 0;
            if (sameDims && wasEmuRunning && !string.IsNullOrEmpty(emuSerial))
            {
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell wm size reset", emuSerial));
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell wm density {1}", emuSerial, prof.Dpi));
                ResizeEmulatorWindow(prof.WinWidth, prof.WinHeight);
                AppendLog(string.Format("Applied {0} live without restart!", prof.Name));
                return;
            }

            if (wasEmuRunning)
            {
                AppendLog(string.Format("Applying {0} ({1}x{2}) — preserving userdata & restarting emulator cleanly...", prof.Name, prof.Width, prof.Height));
                string killTarget = !string.IsNullOrEmpty(emuSerial) ? emuSerial : "emulator-5554";
                await RunProcessAsync(AdbExe, string.Format("-s {0} emu kill", killTarget));

                for (int k = 0; k < 30; k++)
                {
                    if (Process.GetProcessesByName("qemu-system-x86_64").Length == 0) break;
                    await Task.Delay(500);
                }
            }

            try
            {
                if (!sameDims)
                {
                    string snapDir = System.IO.Path.Combine(AvdDir, "snapshots");
                    if (Directory.Exists(snapDir)) Directory.Delete(snapDir, true);
                    string hwQemu = System.IO.Path.Combine(AvdDir, "hardware-qemu.ini");
                    if (File.Exists(hwQemu)) File.Delete(hwQemu);
                }
            }
            catch { }

            if (wasEmuRunning) await LaunchEmulatorAsync(!sameDims);
            else AppendLog(string.Format("Configured emulator profile [{0}] ({1}x{2}, {3}dpi) — click Launch Emulator.", prof.Name, prof.Width, prof.Height, prof.Dpi));
        }

        private void WriteUserIniForDevice(DeviceProfile prof)
        {
            int x = prof.Orientation == "portrait" ? 450 : 90;
            int y = 20;
            string content = string.Format(
                "window.x = {0}\r\nwindow.y = {1}\r\nwindow.scale = {2}\r\nresizable.config.id = -1\r\nposture = 0\r\n",
                x, y, prof.Scale);
            File.WriteAllText(EmulatorUserIni, content, Encoding.UTF8);
        }

        private void UpdateConfigIniForDevice(DeviceProfile prof)
        {
            if (!File.Exists(ConfigIni)) return;
            string[] lines = File.ReadAllLines(ConfigIni);
            List<string> updated = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int eq = line.IndexOf('=');
                if (eq > 0)
                {
                    string key = line.Substring(0, eq).Trim();
                    if (key.Equals("hw.lcd.width", StringComparison.OrdinalIgnoreCase)) line = "hw.lcd.width = " + prof.Width;
                    else if (key.Equals("hw.lcd.height", StringComparison.OrdinalIgnoreCase)) line = "hw.lcd.height = " + prof.Height;
                    else if (key.Equals("hw.lcd.density", StringComparison.OrdinalIgnoreCase)) line = "hw.lcd.density = " + prof.Dpi;
                    else if (key.Equals("hw.initialOrientation", StringComparison.OrdinalIgnoreCase)) line = "hw.initialOrientation = " + prof.Orientation;
                    else if (key.Equals("hw.ramSize", StringComparison.OrdinalIgnoreCase)) line = "hw.ramSize = " + prof.RamMb;
                    else if (key.Equals("hw.cpu.ncore", StringComparison.OrdinalIgnoreCase)) line = "hw.cpu.ncore = " + prof.CpuCores;
                    else if (key.Equals("hw.device.manufacturer", StringComparison.OrdinalIgnoreCase)) line = "hw.device.manufacturer = " + prof.Manufacturer;
                    else if (key.Equals("hw.device.name", StringComparison.OrdinalIgnoreCase)) line = "hw.device.name = " + prof.Model;
                }
                updated.Add(line);
            }
            File.WriteAllLines(ConfigIni, updated.ToArray(), Encoding.UTF8);
        }

        private IntPtr FindEmulatorWindowHandle()
        {
            Process[] procs = Process.GetProcessesByName("qemu-system-x86_64");
            if (procs.Length == 0) return IntPtr.Zero;
            HashSet<uint> pids = new HashSet<uint>();
            for (int i = 0; i < procs.Length; i++) pids.Add((uint)procs[i].Id);

            IntPtr found = IntPtr.Zero;
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!IsWindowVisible(hWnd)) return true;
                uint winPid;
                GetWindowThreadProcessId(hWnd, out winPid);
                if (pids.Contains(winPid))
                {
                    RECT rc;
                    GetWindowRect(hWnd, out rc);
                    if (rc.Right - rc.Left < 180) return true;
                    StringBuilder sb = new StringBuilder(256);
                    GetWindowText(hWnd, sb, sb.Capacity);
                    string title = sb.ToString();
                    if (title.IndexOf("Android Emulator", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        title.IndexOf(AvdName, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        found = hWnd;
                        return false;
                    }
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private void ResizeEmulatorWindow(int targetWidth, int targetHeight)
        {
            IntPtr hwnd = FindEmulatorWindowHandle();
            if (hwnd == IntPtr.Zero) return;
            Rect work = SystemParameters.WorkArea;
            int w = Math.Min(targetWidth, (int)work.Width - 16);
            int h = Math.Min(targetHeight, (int)work.Height - 16);
            int x = (int)work.Left + Math.Max(4, ((int)work.Width - w) / 2);
            int y = (int)work.Top + Math.Max(4, ((int)work.Height - h) / 2);
            ShowWindow(hwnd, SW_RESTORE);
            SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h, SWP_NOZORDER | SWP_SHOWWINDOW);
        }

        private async Task SendKeyEventAsync(int keyCode)
        {
            if (string.IsNullOrEmpty(_activeSerial)) return;
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell input keyevent {1}", _activeSerial, keyCode));
        }

        private async Task ToggleGuestRotationAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) return;
            string cur = await RunProcessAsync(AdbExe, string.Format("-s {0} shell settings get system user_rotation", _activeSerial));
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell settings put system accelerometer_rotation 0", _activeSerial));
            string next = cur.Trim() == "1" ? "0" : "1";
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell settings put system user_rotation {1}", _activeSerial, next));
            AppendLog("Rotated screen (user_rotation=" + next + ").");
        }

        private async Task RunAdbShellLogAsync(string shellCmd, string okMsg)
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first."); return; }
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell {1}", _activeSerial, shellCmd));
            AppendLog(okMsg);
        }

        private async Task SendTextToPhoneAsync(string raw)
        {
            if (string.IsNullOrEmpty(_activeSerial) || string.IsNullOrEmpty(raw)) return;
            string clean = raw.Replace("\r", "");
            string[] lines = clean.Split('\n');
            for (int li = 0; li < lines.Length; li++)
            {
                if (!string.IsNullOrEmpty(lines[li]))
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < lines[li].Length; i++)
                    {
                        char c = lines[li][i];
                        if (c == ' ') sb.Append("%s");
                        else if (c == '\\' || c == '"' || c == '\'' || c == '$' || c == '`' || c == '&' ||
                                 c == '|' || c == ';' || c == '(' || c == ')' || c == '<' || c == '>' ||
                                 c == '!' || c == '*' || c == '?' || c == '~' || c == '#')
                        {
                            sb.Append('\\').Append(c);
                        }
                        else if (c >= 32 && c <= 126) sb.Append(c);
                    }
                    if (sb.Length > 0)
                    {
                        await RunProcessAsync(AdbExe, string.Format("-s {0} shell input text {1}", _activeSerial, sb.ToString()));
                    }
                }
                if (li < lines.Length - 1)
                {
                    await SendKeyEventAsync(66); // KEYCODE_ENTER
                }
            }
            AppendLog("Sent text to Android focus field.");
        }

        private async Task ToggleScreenRecordAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first."); return; }
            if (!_isRecording)
            {
                _isRecording = true;
                _recordingSerial = _activeSerial;
                _btnScreenRec.Content = "⏹ Stop & Save MP4";
                AppendLog("Screen recording started on " + _recordingSerial + "...");
                string ser = _recordingSerial;
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell mkdir -p /sdcard/Movies", ser));
                await Task.Run(new Action(delegate
                {
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo();
                        psi.FileName = AdbExe;
                        psi.Arguments = string.Format("-s {0} shell screenrecord --time-limit 180 {1}", ser, _lastRecordGuestPath);
                        psi.UseShellExecute = false;
                        psi.CreateNoWindow = true;
                        Process p = Process.Start(psi);
                        if (p != null) p.Dispose();
                    }
                    catch { }
                }));
            }
            else
            {
                _isRecording = false;
                _btnScreenRec.Content = "⏺ Record MP4";
                string recSer = !string.IsNullOrEmpty(_recordingSerial) ? _recordingSerial : _activeSerial;
                _recordingSerial = null;
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell pkill -2 screenrecord", recSer));
                await Task.Delay(1200);
                if (!Directory.Exists(ScreenshotDir)) Directory.CreateDirectory(ScreenshotDir);
                string localMp4 = System.IO.Path.Combine(ScreenshotDir, string.Format("rec_{0}.mp4", DateTime.Now.ToString("yyyyMMdd_HHmmss")));
                string pullRes = await RunProcessAsync(AdbExe, string.Format("-s {0} pull {1} \"{2}\"", recSer, _lastRecordGuestPath, localMp4));
                if (File.Exists(localMp4) && new FileInfo(localMp4).Length > 0)
                {
                    AppendLog("Saved recording: " + localMp4);
                    Process.Start("explorer.exe", string.Format("/select,\"{0}\"", localMp4));
                }
                else
                {
                    AppendLog("Screen recording save failed: " + (string.IsNullOrWhiteSpace(pullRes) ? "No MP4 produced." : pullRes.Replace("\r", "").Replace("\n", " ")));
                }
            }
        }

        private async Task PushFileToPhoneAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first."); return; }
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "Select file to push to Android /sdcard/Download/";
            if (dlg.ShowDialog() == true)
            {
                string fn = System.IO.Path.GetFileName(dlg.FileName);
                await RunProcessAsync(AdbExe, string.Format("-s {0} push \"{1}\" \"/sdcard/Download/{2}\"", _activeSerial, dlg.FileName, fn));
                AppendLog("Pushed to /sdcard/Download/" + fn);
            }
        }

        private async Task PickAndInstallApkAsync()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Android Package (*.apk)|*.apk";
            dlg.Title = "Select an APK file to install";
            if (dlg.ShowDialog() == true) await InstallApkPathAsync(dlg.FileName);
        }

        private async Task InstallApkPathAsync(string apkPath)
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first before installing an APK."); return; }
            AppendLog("Installing " + System.IO.Path.GetFileName(apkPath) + "...");
            string res = await RunProcessAsync(AdbExe, string.Format("-s {0} install -r \"{1}\"", _activeSerial, apkPath));
            AppendLog("APK Result: " + res.Replace("\r", "").Replace("\n", " "));
            await RefreshAppsAsync();
        }

        private async Task CaptureScreenshotAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first."); return; }
            if (!Directory.Exists(ScreenshotDir)) Directory.CreateDirectory(ScreenshotDir);
            string outFile = System.IO.Path.Combine(ScreenshotDir, string.Format("snap_{0}.png", DateTime.Now.ToString("yyyyMMdd_HHmmss")));
            string serial = _activeSerial;
            bool ok = await Task.Run(new Func<bool>(delegate
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = AdbExe;
                    psi.Arguments = string.Format("-s {0} exec-out screencap -p", serial);
                    psi.UseShellExecute = false;
                    psi.RedirectStandardOutput = true;
                    psi.CreateNoWindow = true;
                    using (Process p = Process.Start(psi))
                    {
                        using (FileStream fs = new FileStream(outFile, FileMode.Create, FileAccess.Write)) { p.StandardOutput.BaseStream.CopyTo(fs); }
                        p.WaitForExit(15000);
                    }
                    return File.Exists(outFile) && new FileInfo(outFile).Length > 1000;
                }
                catch { return false; }
            }));
            if (ok)
            {
                AppendLog("Saved screenshot: " + outFile);
                Process.Start("explorer.exe", string.Format("/select,\"{0}\"", outFile));
            }
            else AppendLog("Screenshot capture failed.");
        }

        private void OnWindowDragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private async void OnWindowDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files == null) return;
            for (int i = 0; i < files.Length; i++)
            {
                if (files[i].EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) await InstallApkPathAsync(files[i]);
                else AppendLog("Ignored non-APK file: " + System.IO.Path.GetFileName(files[i]));
            }
        }
    }
}
