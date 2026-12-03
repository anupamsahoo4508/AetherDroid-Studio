using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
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

namespace AetherDroid
{
    public class AppMain
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("kernel32.dll")]
        private static extern uint SetErrorMode(uint uMode);

        [STAThread]
        public static void Main()
        {
            try { SetErrorMode(0x0001 | 0x0002); } catch { }
            try { SetProcessDPIAware(); } catch { }
            try { KeymapStore.MigrateLegacyProductivityProfile(); } catch { }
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
        public string Engine;
        public string Genre;
        public string Method;
        public int ConfidencePct;
        public string Summary;
        public List<KeymapItem> Items;
    }

    public class AdbDeviceEntry
    {
        public string Serial;
        public string State;
        public bool IsEmulator;
        public int EmulatorPort;
    }

    public class CrashpadHealthReport
    {
        public int SdkCrashpadCount;
        public int SkippedExternalCrashpadCount;
        public int KilledOrphanCount;
        public int CleanedFileCount;
        public long CleanedBytes;
        public int RemovedLocksCount;
        public bool QemuRunning;
        public string Summary;
    }

    public class ApkScanResult
    {
        public string FilePath;
        public string FileName;
        public long FileSizeBytes;
        public string Sha256;
        public bool HasManifest;
        public int SignatureFileCount;
        public string RiskLevel; // "LOW", "MEDIUM", "HIGH"
        public List<string> HighRiskPermissions;
        public List<string> SensitivePermissions;
        public string Summary;
    }

    public class SecurityCheckItem
    {
        public string Name;
        public string Status; // "PASS", "WARN", "FAIL"
        public string Detail;
        public int Weight;
    }

    public class SecurityAuditResult
    {
        public int Score;
        public int MaxScore;
        public List<SecurityCheckItem> Checks;
        public string Summary;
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
                Tagline = "Crisp 19.5:9 modern tall phone for Play Store & social apps"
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
                Tagline = "Balanced 540x960 portrait profile for fast Intel HD rendering"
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
                Tagline = "Wide multi-pane tablet view for YouTube, Docs & Strategy games"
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
                Manufacturer = "AetherDroid",
                Model = "Desktop_PC",
                Tagline = "Classic lightweight 1024x600 window for side-by-side multitasking"
            });

            list.Add(LoadCustomProfile());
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
                Manufacturer = "AetherDroid",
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
            "Strategy_Tycoon",
            "Action",
            "FPS Shooter",
            "MOBA",
            "Racing",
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

        public static void MigrateLegacyProductivityProfile()
        {
            string prodPath = GetProfilePath("Productivity");
            if (!File.Exists(prodPath)) return;
            string[] lines = File.ReadAllLines(prodPath, Encoding.UTF8);
            List<string> kept = new List<string>();
            bool changed = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i].Trim();
                if (ln.StartsWith("SWIPE|33|PgUp|0.5000|", StringComparison.OrdinalIgnoreCase) ||
                    ln.StartsWith("SWIPE|34|PgDn|0.5000|", StringComparison.OrdinalIgnoreCase) ||
                    ln.StartsWith("SWIPE|33|PgUp|0.2217|", StringComparison.OrdinalIgnoreCase))
                {
                    changed = true;
                    continue;
                }
                if (!string.IsNullOrEmpty(ln)) kept.Add(lines[i]);
            }
            if (changed)
            {
                File.WriteAllLines(prodPath, kept.ToArray(), Encoding.UTF8);
            }
        }

        public static List<KeymapItem> BuildGenreTemplate(string templateId)
        {
            List<KeymapItem> items = new List<KeymapItem>();
            if (templateId == "clean_scroll")
            {
                // Clean overlay: native PgUp/PgDn/MouseWheel/Arrows scroll without HUD clutter
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x1B, Label = "ESC", NormX = 0.06, NormY = 0.08 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0xBF, Label = "/", NormX = 0.45, NormY = 0.08 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.50, NormY = 0.52 });
            }
            else if (templateId == "strategy_sim")
            {
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x31, Label = "1", NormX = 0.14, NormY = 0.92 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x32, Label = "2", NormX = 0.32, NormY = 0.92 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x33, Label = "3", NormX = 0.50, NormY = 0.92 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x34, Label = "4", NormX = 0.68, NormY = 0.92 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x35, Label = "5", NormX = 0.86, NormY = 0.92 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.84, NormY = 0.76 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x09, Label = "TAB", NormX = 0.92, NormY = 0.09 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x1B, Label = "ESC", NormX = 0.06, NormY = 0.09 });
            }
            else if (templateId == "fps_royale")
            {
                items.Add(new KeymapItem { Kind = "WASD", VkCode = 0, Label = "WASD", NormX = 0.16, NormY = 0.70, NormRadius = 0.11 });
                items.Add(new KeymapItem { Kind = "AIM", VkCode = 0x70, Label = "F1 Aim", NormX = 0.68, NormY = 0.45, NormRadius = 1.25 });
                items.Add(new KeymapItem { Kind = "FIRE", VkCode = 0x01, Label = "L-Click", NormX = 0.87, NormY = 0.72 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.91, NormY = 0.54 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x52, Label = "R", NormX = 0.76, NormY = 0.82 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x43, Label = "C", NormX = 0.83, NormY = 0.86 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x45, Label = "E", NormX = 0.78, NormY = 0.60 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x02, Label = "R-Click", NormX = 0.90, NormY = 0.36 });
            }
            else if (templateId == "moba_rpg")
            {
                items.Add(new KeymapItem { Kind = "WASD", VkCode = 0, Label = "WASD", NormX = 0.16, NormY = 0.72, NormRadius = 0.11 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.89, NormY = 0.78 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x51, Label = "Q", NormX = 0.76, NormY = 0.82 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x45, Label = "E", NormX = 0.80, NormY = 0.64 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x52, Label = "R", NormX = 0.89, NormY = 0.54 });
                items.Add(new KeymapItem { Kind = "MACRO", VkCode = 0x46, Label = "F Combo", NormX = 0.76, NormY = 0.82, Extra = "0.76,0.82;0.80,0.64;0.89,0.78" });
            }
            else if (templateId == "racing")
            {
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x41, Label = "A", NormX = 0.12, NormY = 0.78 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x44, Label = "D", NormX = 0.28, NormY = 0.78 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x57, Label = "W", NormX = 0.88, NormY = 0.62 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x53, Label = "S", NormX = 0.74, NormY = 0.78 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.88, NormY = 0.80 });
            }
            else // shorts_feed
            {
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x28, Label = "DOWN", NormX = 0.50, NormY = 0.74, X2 = 0.50, Y2 = 0.24 });
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x26, Label = "UP", NormX = 0.50, NormY = 0.24, X2 = 0.50, Y2 = 0.74 });
                items.Add(new KeymapItem { Kind = "MACRO", VkCode = 0x4C, Label = "L Like", NormX = 0.50, NormY = 0.50, Extra = "0.50,0.50;0.50,0.50" });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.42, NormY = 0.50 });
            }
            return items;
        }

        public static List<string> ListAllProfiles()
        {
            EnsureDefaultProfiles();
            List<string> list = new List<string>(BuiltInProfiles);
            try
            {
                string[] files = Directory.GetFiles(BaseDir, "keymap_*.txt");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Length; i++)
                {
                    string fn = System.IO.Path.GetFileNameWithoutExtension(files[i]);
                    if (fn.StartsWith("keymap_"))
                    {
                        string pName = fn.Substring("keymap_".Length);
                        if (string.Equals(pName, "FPS_Shooter", StringComparison.OrdinalIgnoreCase) && !list.Contains("FPS Shooter"))
                        {
                            continue;
                        }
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
                    SaveProfile("Productivity", BuildGenreTemplate("clean_scroll"));
                }

                string stratPath = GetProfilePath("Strategy_Tycoon");
                if (!File.Exists(stratPath))
                {
                    SaveProfile("Strategy_Tycoon", BuildGenreTemplate("strategy_sim"));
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
                    SaveProfile("FPS Shooter", BuildGenreTemplate("fps_royale"));
                }

                string mobaPath = GetProfilePath("MOBA");
                if (!File.Exists(mobaPath))
                {
                    SaveProfile("MOBA", BuildGenreTemplate("moba_rpg"));
                }

                string racePath = GetProfilePath("Racing");
                if (!File.Exists(racePath))
                {
                    SaveProfile("Racing", BuildGenreTemplate("racing"));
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
            if (vk == 0x23) return "End";
            if (vk == 0x24) return "Home";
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

        public bool SendConsoleCommand(string cmd)
        {
            if (string.IsNullOrEmpty(cmd)) return false;
            return SendConsoleCommands(new string[] { cmd });
        }

        public bool SendConsoleCommands(string[] cmds)
        {
            if (!_enabled || cmds == null || cmds.Length == 0) return false;
            int port = _port;
            if (port <= 0) return false;
            try
            {
                string tokenPath = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".emulator_console_auth_token");
                if (!File.Exists(tokenPath)) return false;
                string token = File.ReadAllText(tokenPath).Trim();

                using (TcpClient c = new TcpClient())
                {
                    c.NoDelay = true;
                    c.ReceiveTimeout = 1500;
                    c.SendTimeout = 1500;
                    c.Connect("127.0.0.1", port);
                    using (NetworkStream ns = c.GetStream())
                    using (StreamReader sr = new StreamReader(ns, Encoding.ASCII))
                    using (StreamWriter sw = new StreamWriter(ns, Encoding.ASCII))
                    {
                        sw.AutoFlush = true;
                        while (true)
                        {
                            string line = sr.ReadLine();
                            if (line == null) return false;
                            if (line == "OK") break;
                        }
                        sw.WriteLine("auth " + token);
                        while (true)
                        {
                            string line = sr.ReadLine();
                            if (line == null || line.StartsWith("KO")) return false;
                            if (line == "OK") break;
                        }
                        for (int i = 0; i < cmds.Length; i++)
                        {
                            if (string.IsNullOrEmpty(cmds[i])) continue;
                            sw.WriteLine(cmds[i]);
                            while (true)
                            {
                                string line = sr.ReadLine();
                                if (line == null || line.StartsWith("KO")) return false;
                                if (line == "OK" || line.EndsWith("OK")) break;
                            }
                        }
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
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

        public void EnqueueTapNorm(int slot, double nx, double ny)
        {
            TouchDown(slot, nx, ny);
            EnqueueInternal("SLEEP:22", -1);
            TouchUp(slot);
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

    public static class CrashpadGuardian
    {
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        public static bool IsSdkOwnedPath(string exePath, string sdkDir)
        {
            if (string.IsNullOrWhiteSpace(exePath) || string.IsNullOrWhiteSpace(sdkDir)) return false;
            string normExe = exePath.Replace('/', '\\').Trim();
            string normSdk = sdkDir.Replace('/', '\\').TrimEnd('\\') + "\\";
            return normExe.StartsWith(normSdk, StringComparison.OrdinalIgnoreCase);
        }

        public static string TryGetProcessPath(Process p)
        {
            try
            {
                IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, p.Id);
                if (h != IntPtr.Zero)
                {
                    try
                    {
                        StringBuilder sb = new StringBuilder(1024);
                        uint size = (uint)sb.Capacity;
                        if (QueryFullProcessImageName(h, 0, sb, ref size) && size > 0)
                        {
                            return sb.ToString();
                        }
                    }
                    finally { CloseHandle(h); }
                }
            }
            catch { }
            try { return p.MainModule != null ? p.MainModule.FileName : ""; }
            catch { return ""; }
        }

        public static CrashpadHealthReport InspectAndHeal(string sdkDir, string tempDir, string avdDir, bool killOrphans, bool cleanArtifacts)
        {
            CrashpadHealthReport rep = new CrashpadHealthReport();
            Process[] qemuProcs = Process.GetProcessesByName("qemu-system-x86_64");
            rep.QemuRunning = qemuProcs.Length > 0;

            DateTime earliestQemu = DateTime.MaxValue;
            for (int i = 0; i < qemuProcs.Length; i++)
            {
                try
                {
                    if (qemuProcs[i].StartTime < earliestQemu) earliestQemu = qemuProcs[i].StartTime;
                }
                catch { }
            }

            string[] names = new string[] { "crashpad_handler", "emulator-crash-service" };
            for (int n = 0; n < names.Length; n++)
            {
                Process[] procs = Process.GetProcessesByName(names[n]);
                for (int i = 0; i < procs.Length; i++)
                {
                    Process p = procs[i];
                    string exePath = TryGetProcessPath(p);
                    if (!IsSdkOwnedPath(exePath, sdkDir))
                    {
                        rep.SkippedExternalCrashpadCount++;
                        continue;
                    }
                    rep.SdkCrashpadCount++;
                    if (killOrphans)
                    {
                        bool shouldKill = false;
                        if (!rep.QemuRunning)
                        {
                            shouldKill = true;
                        }
                        else if (earliestQemu < DateTime.MaxValue)
                        {
                            try
                            {
                                if (p.StartTime < earliestQemu.AddSeconds(-15))
                                {
                                    shouldKill = true;
                                }
                            }
                            catch { }
                        }
                        if (shouldKill)
                        {
                            try
                            {
                                p.Kill();
                                rep.KilledOrphanCount++;
                                rep.SdkCrashpadCount--;
                            }
                            catch { }
                        }
                    }
                }
            }

            if (cleanArtifacts && !string.IsNullOrEmpty(tempDir))
            {
                string emuTemp = System.IO.Path.Combine(tempDir, "AndroidEmulator");
                if (Directory.Exists(emuTemp))
                {
                    try
                    {
                        string[] topFiles = Directory.GetFiles(emuTemp);
                        for (int i = 0; i < topFiles.Length; i++)
                        {
                            string fn = System.IO.Path.GetFileName(topFiles[i]);
                            bool target = fn.StartsWith("bugreport-", StringComparison.OrdinalIgnoreCase) ||
                                          fn.StartsWith("runCommand_", StringComparison.OrdinalIgnoreCase);
                            if (!target && fn.StartsWith("Screenshot_", StringComparison.OrdinalIgnoreCase))
                            {
                                try
                                {
                                    if (File.GetLastWriteTimeUtc(topFiles[i]) < DateTime.UtcNow.AddMinutes(-2)) target = true;
                                }
                                catch { }
                            }
                            if (target)
                            {
                                try
                                {
                                    long sz = new FileInfo(topFiles[i]).Length;
                                    File.Delete(topFiles[i]);
                                    rep.CleanedFileCount++;
                                    rep.CleanedBytes += sz;
                                }
                                catch { }
                            }
                        }

                        string[] dbDirs = Directory.GetDirectories(emuTemp, "emu-crash-*.db");
                        for (int d = 0; d < dbDirs.Length; d++)
                        {
                            string[] subNames = new string[] { "reports", "attachments" };
                            for (int s = 0; s < subNames.Length; s++)
                            {
                                string subDir = System.IO.Path.Combine(dbDirs[d], subNames[s]);
                                if (Directory.Exists(subDir))
                                {
                                    string[] dumps = Directory.GetFiles(subDir);
                                    for (int f = 0; f < dumps.Length; f++)
                                    {
                                        try
                                        {
                                            long sz = new FileInfo(dumps[f]).Length;
                                            File.Delete(dumps[f]);
                                            rep.CleanedFileCount++;
                                            rep.CleanedBytes += sz;
                                        }
                                        catch { }
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                }
            }

            // ONLY clean lock files when QEMU is verified not running
            if (!rep.QemuRunning && !string.IsNullOrEmpty(avdDir) && Directory.Exists(avdDir))
            {
                string[] locks = new string[] { "hardware-qemu.ini.lock", "multiinstance.lock" };
                for (int i = 0; i < locks.Length; i++)
                {
                    string lp = System.IO.Path.Combine(avdDir, locks[i]);
                    try
                    {
                        if (File.Exists(lp)) { File.Delete(lp); rep.RemovedLocksCount++; }
                        else if (Directory.Exists(lp)) { Directory.Delete(lp, true); rep.RemovedLocksCount++; }
                    }
                    catch { }
                }
            }

            rep.Summary = string.Format(
                "Crashpad Guardian: QEMU={0} | SDK handlers={1} | Orphans killed={2} | External preserved={3} | Cleaned files={4} | Locks cleared={5}",
                rep.QemuRunning ? "Running" : "Stopped",
                rep.SdkCrashpadCount,
                rep.KilledOrphanCount,
                rep.SkippedExternalCrashpadCount,
                rep.CleanedFileCount,
                rep.RemovedLocksCount);
            return rep;
        }
    }

    public static class ApkSecurityScanner
    {
        private static readonly string[] CriticalPermissions = new string[]
        {
            "BIND_ACCESSIBILITY_SERVICE",
            "BIND_DEVICE_ADMIN",
            "SYSTEM_ALERT_WINDOW",
            "READ_SMS",
            "SEND_SMS",
            "RECEIVE_SMS",
            "READ_CALL_LOG",
            "REQUEST_INSTALL_PACKAGES"
        };

        private static readonly string[] SensitivePermissionNames = new string[]
        {
            "RECORD_AUDIO",
            "CAMERA",
            "ACCESS_FINE_LOCATION",
            "READ_CONTACTS",
            "GET_ACCOUNTS",
            "READ_PHONE_STATE",
            "WRITE_SETTINGS"
        };

        public static ApkScanResult ScanApk(string apkPath)
        {
            ApkScanResult res = new ApkScanResult
            {
                FilePath = apkPath,
                FileName = System.IO.Path.GetFileName(apkPath),
                HighRiskPermissions = new List<string>(),
                SensitivePermissions = new List<string>(),
                RiskLevel = "LOW"
            };
            if (!File.Exists(apkPath))
            {
                res.RiskLevel = "HIGH";
                res.Summary = "APK file not found.";
                return res;
            }

            FileInfo fi = new FileInfo(apkPath);
            res.FileSizeBytes = fi.Length;

            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(apkPath))
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder hex = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) hex.Append(hash[i].ToString("x2"));
                res.Sha256 = hex.ToString();
            }

            byte[] manifestBytes = null;
            using (ZipArchive zip = ZipFile.OpenRead(apkPath))
            {
                for (int i = 0; i < zip.Entries.Count; i++)
                {
                    ZipArchiveEntry e = zip.Entries[i];
                    if (string.Equals(e.FullName, "AndroidManifest.xml", StringComparison.OrdinalIgnoreCase))
                    {
                        res.HasManifest = true;
                        using (Stream ms = e.Open())
                        using (MemoryStream mem = new MemoryStream())
                        {
                            ms.CopyTo(mem);
                            manifestBytes = mem.ToArray();
                        }
                    }
                    else if (e.FullName.StartsWith("META-INF/", StringComparison.OrdinalIgnoreCase) &&
                             (e.FullName.EndsWith(".RSA", StringComparison.OrdinalIgnoreCase) ||
                              e.FullName.EndsWith(".DSA", StringComparison.OrdinalIgnoreCase) ||
                              e.FullName.EndsWith(".EC", StringComparison.OrdinalIgnoreCase)))
                    {
                        res.SignatureFileCount++;
                    }
                }
            }

            if (manifestBytes != null && manifestBytes.Length > 0)
            {
                // Android binary AXML stores permission strings as UTF-16LE or UTF-8/ASCII
                string asciiText = ExtractPrintable(manifestBytes, false);
                string utf16Text = ExtractPrintable(manifestBytes, true);
                string combined = asciiText + "\n" + utf16Text;

                for (int i = 0; i < CriticalPermissions.Length; i++)
                {
                    if (combined.IndexOf(CriticalPermissions[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        res.HighRiskPermissions.Add(CriticalPermissions[i]);
                    }
                }
                for (int i = 0; i < SensitivePermissionNames.Length; i++)
                {
                    if (combined.IndexOf(SensitivePermissionNames[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        res.SensitivePermissions.Add(SensitivePermissionNames[i]);
                    }
                }
            }

            if (!res.HasManifest || res.SignatureFileCount == 0 || res.HighRiskPermissions.Count > 0)
            {
                res.RiskLevel = "HIGH";
            }
            else if (res.SensitivePermissions.Count >= 2)
            {
                res.RiskLevel = "MEDIUM";
            }
            else
            {
                res.RiskLevel = "LOW";
            }

            res.Summary = string.Format(
                "APK [{0}] ({1} KB) | Risk: {2} | Signatures: {3} | Critical Perms: {4} | Sensitive: {5}",
                res.FileName, Math.Max(1, res.FileSizeBytes / 1024), res.RiskLevel,
                res.SignatureFileCount, res.HighRiskPermissions.Count, res.SensitivePermissions.Count);
            return res;
        }

        private static string ExtractPrintable(byte[] bytes, bool utf16Le)
        {
            if (bytes == null || bytes.Length == 0) return "";
            StringBuilder sb = new StringBuilder(bytes.Length / 2);
            if (!utf16Le)
            {
                for (int i = 0; i < bytes.Length; i++)
                {
                    byte b = bytes[i];
                    if (b >= 32 && b <= 126) sb.Append((char)b);
                    else sb.Append(' ');
                }
            }
            else
            {
                for (int i = 0; i + 1 < bytes.Length; i += 2)
                {
                    if (bytes[i + 1] == 0 && bytes[i] >= 32 && bytes[i] <= 126) sb.Append((char)bytes[i]);
                    else sb.Append(' ');
                }
            }
            return sb.ToString();
        }
    }

    public static class AndroidSecurityAuditor
    {
        public static string RedactSecrets(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return msg;
            string s = Regex.Replace(msg, @"(gh[pousr]_[A-Za-z0-9]{16,}|hf_[A-Za-z0-9]{16,}|Bearer\s+[A-Za-z0-9\._\-]{16,})", "[REDACTED]");
            return s;
        }

        public static List<string> ParseProcNetTcp(string rawProcNetTcp)
        {
            List<string> results = new List<string>();
            if (string.IsNullOrEmpty(rawProcNetTcp)) return results;
            string[] lines = rawProcNetTcp.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            Regex rx = new Regex(@"^\s*\d+:\s+([0-9A-Fa-f]{8}):([0-9A-Fa-f]{4})\s+([0-9A-Fa-f]{8}):([0-9A-Fa-f]{4})\s+([0-9A-Fa-f]{2})\b");
            for (int i = 0; i < lines.Length; i++)
            {
                Match m = rx.Match(lines[i]);
                if (!m.Success) continue;
                string st = m.Groups[5].Value.ToUpperInvariant();
                if (st != "01" && st != "02" && st != "0A") continue;
                uint remIp;
                int remPort;
                if (!uint.TryParse(m.Groups[3].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out remIp)) continue;
                if (!int.TryParse(m.Groups[4].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out remPort)) continue;
                if (remIp == 0 && st != "0A") continue;

                uint b1 = remIp & 0xFF;
                uint b2 = (remIp >> 8) & 0xFF;
                uint b3 = (remIp >> 16) & 0xFF;
                uint b4 = (remIp >> 24) & 0xFF;
                string stateLabel = st == "01" ? "ESTABLISHED" : (st == "0A" ? "LISTEN" : "SYN_SENT");
                results.Add(string.Format("[{0}] {1}.{2}.{3}.{4}:{5}", stateLabel, b1, b2, b3, b4, remPort));
            }
            return results;
        }

        public static SecurityAuditResult RunAudit(Func<string, string> adbRunner, string serial)
        {
            SecurityAuditResult res = new SecurityAuditResult
            {
                Score = 0,
                MaxScore = 100,
                Checks = new List<SecurityCheckItem>()
            };

            string cmd = "-s " + serial + " shell \"echo SE=$(getenforce); echo CR=$(getprop ro.crypto.state); echo DG=$(getprop ro.debuggable); echo SU=$(ls /system/xbin/su /system/bin/su /sbin/su 2>/dev/null); echo PV=$(settings get global package_verifier_enable); echo PT=$(getprop service.adb.tcp.port); echo DN=$(settings get global private_dns_mode); echo DS=$(settings get global private_dns_specifier)\"";
            string raw = adbRunner(cmd);
            Dictionary<string, string> kv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = (raw ?? "").Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                int eq = lines[i].IndexOf('=');
                if (eq > 0)
                {
                    kv[lines[i].Substring(0, eq).Trim()] = lines[i].Substring(eq + 1).Trim();
                }
            }

            string se = kv.ContainsKey("SE") ? kv["SE"] : "";
            AddCheck(res, "1. SELinux Enforcement",
                se.IndexOf("Enforcing", StringComparison.OrdinalIgnoreCase) >= 0 ? "PASS" : "FAIL",
                string.IsNullOrEmpty(se) ? "Unknown" : se, 15);

            string cr = kv.ContainsKey("CR") ? kv["CR"] : "";
            AddCheck(res, "2. Storage Encryption",
                cr.Equals("encrypted", StringComparison.OrdinalIgnoreCase) ? "PASS" : "WARN",
                string.IsNullOrEmpty(cr) ? "Unknown" : cr, 15);

            string dg = kv.ContainsKey("DG") ? kv["DG"] : "";
            AddCheck(res, "3. Non-Debuggable Prod Build",
                dg == "0" ? "PASS" : "WARN",
                "ro.debuggable=" + (string.IsNullOrEmpty(dg) ? "?" : dg), 10);

            string su = kv.ContainsKey("SU") ? kv["SU"] : "";
            AddCheck(res, "4. Unrooted Integrity (No su)",
                string.IsNullOrEmpty(su) ? "PASS" : "WARN",
                string.IsNullOrEmpty(su) ? "No su binary found" : ("Detected: " + su), 15);

            string pv = kv.ContainsKey("PV") ? kv["PV"] : "";
            AddCheck(res, "5. Play/ADB Package Verifier",
                pv == "1" ? "PASS" : "FAIL",
                "package_verifier_enable=" + (string.IsNullOrEmpty(pv) ? "?" : pv), 15);

            string pt = kv.ContainsKey("PT") ? kv["PT"] : "";
            int tcpPort = 0;
            int.TryParse(pt, out tcpPort);
            AddCheck(res, "6. ADB TCP Port Lockdown",
                tcpPort <= 0 ? "PASS" : "WARN",
                tcpPort <= 0 ? "Disabled (USB / Local Loopback only)" : ("Exposed port " + tcpPort), 10);

            string dn = kv.ContainsKey("DN") ? kv["DN"] : "";
            string ds = kv.ContainsKey("DS") ? kv["DS"] : "";
            string dnsStatus = "WARN";
            if (dn.Equals("hostname", StringComparison.OrdinalIgnoreCase)) dnsStatus = "PASS";
            else if (dn.Equals("opportunistic", StringComparison.OrdinalIgnoreCase)) dnsStatus = "PASS";
            AddCheck(res, "7. Encrypted Private DNS (DoT)",
                dnsStatus,
                dn.Equals("hostname", StringComparison.OrdinalIgnoreCase) ? ("Strict DoT: " + ds) : (string.IsNullOrEmpty(dn) || dn == "null" ? "Default/Unset (Recommended: Enable DoT Shield)" : dn), 10);

            string tokenPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".emulator_console_auth_token");
            bool tokOk = File.Exists(tokenPath) && new FileInfo(tokenPath).Length > 0;
            AddCheck(res, "8. Console Token & Loopback Auth",
                tokOk ? "PASS" : "WARN",
                tokOk ? "HMAC/Token file present on 127.0.0.1" : "Auth token missing", 10);

            res.Summary = string.Format("Security Score: {0}/100 ({1} checks evaluated on {2})", res.Score, res.Checks.Count, serial);
            return res;
        }

        private static void AddCheck(SecurityAuditResult res, string name, string status, string detail, int weight)
        {
            if (status == "PASS") res.Score += weight;
            else if (status == "WARN") res.Score += weight / 2;
            res.Checks.Add(new SecurityCheckItem { Name = name, Status = status, Detail = detail, Weight = weight });
        }
    }

    public static class AetherAiEngine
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
            string imeOut = RunAdb(adbExe, string.Format("-s {0} shell dumpsys input_method", serial), 3500);
            string engine = ClassifyUiEngine(imeOut);
            string genre = ClassifyGenre(pkg);

            List<KeymapItem> items = new List<KeymapItem>();

            // Stage 1: Accessibility UI Tree via uiautomator + Leaf-only pruning + NMS
            RunAdb(adbExe, string.Format("-s {0} shell uiautomator dump /data/local/tmp/aether_ui.xml", serial), 8000);
            string xmlText = RunAdb(adbExe, string.Format("-s {0} shell cat /data/local/tmp/aether_ui.xml", serial), 5000);

            List<UiNodeInfo> rawNodes = ParseUiXml(xmlText, guestW, guestH);
            bool looksLikeGameCanvas = engine == "Unity/GLES Game" || engine == "Flutter / InAppWebView";
            for (int i = 0; i < rawNodes.Count; i++)
            {
                string c = (rawNodes[i].Cls ?? "").ToLowerInvariant();
                if (c.Contains("surfaceview") || c.Contains("glsurfaceview") || c.Contains("unity") || c.Contains("unreal") || c.Contains("cocos") || c.Contains("flutter"))
                {
                    looksLikeGameCanvas = true;
                }
            }

            List<UiNodeInfo> leafClickable = PruneEnclosingAndOverlap(rawNodes, guestW, guestH);

            if (leafClickable.Count >= 3 && !looksLikeGameCanvas && genre != "FPS_Shooter" && genre != "MOBA_RPG")
            {
                List<UiNodeInfo> editNodes = new List<UiNodeInfo>();
                List<UiNodeInfo> bottomTabs = new List<UiNodeInfo>();
                List<UiNodeInfo> actionButtons = new List<UiNodeInfo>();
                UiNodeInfo backNode = null;
                UiNodeInfo primaryCta = null;

                for (int i = 0; i < leafClickable.Count; i++)
                {
                    UiNodeInfo n = leafClickable[i];
                    string labelLow = ((n.Text ?? "") + " " + (n.Desc ?? "") + " " + (n.ResId ?? "")).ToLowerInvariant();

                    if (n.Editable || labelLow.Contains("search") || labelLow.Contains("url_bar") || labelLow.Contains("omnibox"))
                    {
                        editNodes.Add(n);
                    }
                    if (backNode == null && (labelLow.Contains("navigate up") || labelLow.Contains("back") || labelLow.Contains("close")))
                    {
                        if (n.Cx < 0.28 && n.Cy < 0.22) backNode = n;
                    }
                    if (primaryCta == null && (labelLow.Contains("play") || labelLow.Contains("pause") || labelLow.Contains("start") || labelLow.Contains("buy") || labelLow.Contains("confirm") || labelLow.Contains("send") || labelLow.Contains("next")))
                    {
                        primaryCta = n;
                    }
                    if (n.Cy >= 0.85 && n.Cy <= 0.99 && (n.X2 - n.X1) < guestW * 0.45)
                    {
                        bottomTabs.Add(n);
                    }
                    else if ((n.X2 - n.X1) < guestW * 0.55 && n.Area < (guestW * guestH) / 5 && n.Cy > 0.10 && n.Cy < 0.86)
                    {
                        actionButtons.Add(n);
                    }
                }

                if (editNodes.Count > 0)
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0xBF, Label = "/", NormX = editNodes[0].Cx, NormY = editNodes[0].Cy });
                }
                if (backNode != null)
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x1B, Label = "ESC", NormX = backNode.Cx, NormY = backNode.Cy });
                }
                else
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x1B, Label = "ESC", NormX = 0.06, NormY = 0.08 });
                }
                if (primaryCta != null)
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = primaryCta.Cx, NormY = primaryCta.Cy });
                }

                bottomTabs.Sort(delegate(UiNodeInfo a, UiNodeInfo b) { return a.Cx.CompareTo(b.Cx); });
                double lastTx = -1;
                int keyNum = 1;
                for (int i = 0; i < bottomTabs.Count && keyNum <= 6; i++)
                {
                    if (lastTx < 0 || Math.Abs(bottomTabs[i].Cx - lastTx) > 0.08)
                    {
                        int vk = 0x30 + keyNum;
                        items.Add(new KeymapItem { Kind = "TAP", VkCode = vk, Label = keyNum.ToString(), NormX = bottomTabs[i].Cx, NormY = bottomTabs[i].Cy });
                        lastTx = bottomTabs[i].Cx;
                        keyNum++;
                    }
                }

                actionButtons.Sort(delegate(UiNodeInfo a, UiNodeInfo b) { return (b.Cx + b.Cy).CompareTo(a.Cx + a.Cy); });
                int[] extraVks = new int[] { 0x45, 0x51, 0x52, 0x09 };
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
                    Engine = engine,
                    Genre = genre,
                    Method = "Leaf-Pruned UI Tree + Semantic NMS",
                    ConfidencePct = Math.Min(98, 72 + leafClickable.Count * 2),
                    Items = items,
                    Summary = string.Format(
                        "Engine={0} | Genre={1} | Pruned {2} -> {3} leaf controls, bound {4} keys (Zero scroll clutter; PgUp/PgDn/Wheel active natively).",
                        engine, genre, rawNodes.Count, leafClickable.Count, items.Count)
                };
            }

            // Stage 2: 3x3 Sobel Gradient + Ring Vision (LockBits) for Flutter/WebView/Unity/GLES
            byte[] pngBytes = RunAdbBytes(adbExe, string.Format("-s {0} exec-out screencap -p", serial), 8000);
            bool hasJoystickRing = false;
            List<System.Windows.Point> bottomSpots = new List<System.Windows.Point>();
            List<System.Windows.Point> topSpots = new List<System.Windows.Point>();
            List<System.Windows.Point> actionSpots = new List<System.Windows.Point>();
            AnalyzeVisionHud(pngBytes, out hasJoystickRing, out bottomSpots, out topSpots, out actionSpots);

            bool isLandscape = guestW >= guestH;
            bool isStrategyOrApp = (genre == "Strategy_Sim_Tycoon" || genre == "Productivity_App" || genre == "Social_Chat" ||
                                    (engine == "Flutter / InAppWebView" && !hasJoystickRing));

            if (isStrategyOrApp)
            {
                // Intelligent HUD bar mapping WITHOUT spurious FPS Aim / WASD joystick!
                if (bottomSpots.Count >= 2)
                {
                    int limit = Math.Min(6, bottomSpots.Count);
                    for (int i = 0; i < limit; i++)
                    {
                        int num = i + 1;
                        items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x30 + num, Label = num.ToString(), NormX = bottomSpots[i].X, NormY = bottomSpots[i].Y });
                    }
                }
                else
                {
                    for (int i = 0; i < 5; i++)
                    {
                        double bx = 0.14 + i * 0.18;
                        items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x31 + i, Label = (i + 1).ToString(), NormX = bx, NormY = 0.92 });
                    }
                }

                // Top-left Back / Profile -> ESC, Top-right Settings / Menu -> TAB
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x1B, Label = "ESC", NormX = 0.05, NormY = 0.08 });
                if (topSpots.Count > 0)
                {
                    System.Windows.Point rightMost = topSpots[topSpots.Count - 1];
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x09, Label = "TAB", NormX = rightMost.X, NormY = rightMost.Y });
                }
                else
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x09, Label = "TAB", NormX = 0.93, NormY = 0.08 });
                }

                // Right-corner primary CTA / floating buttons -> SPACE, E
                if (actionSpots.Count > 0)
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = actionSpots[0].X, NormY = actionSpots[0].Y });
                    if (actionSpots.Count > 1 && !TooCloseToAny(items, actionSpots[1].X, actionSpots[1].Y, 0.10))
                    {
                        items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x45, Label = "E", NormX = actionSpots[1].X, NormY = actionSpots[1].Y });
                    }
                }
                else
                {
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.85, NormY = 0.76 });
                }

                int conf = 80 + Math.Min(16, bottomSpots.Count * 3 + topSpots.Count * 2);
                return new AiKeymapResult
                {
                    PackageName = pkg,
                    Engine = engine,
                    Genre = genre,
                    Method = "Sobel Gradient Bar Vision (No False Aim)",
                    ConfidencePct = conf,
                    Items = items,
                    Summary = string.Format(
                        "Engine={0} | Genre={1} | Vision detected {2} bottom nav + {3} top + {4} action HUD peaks ({5}% conf). Clean bar/action keys mapped!",
                        engine, genre, bottomSpots.Count, topSpots.Count, actionSpots.Count, conf)
                };
            }

            if (isLandscape)
            {
                items.Add(new KeymapItem { Kind = "WASD", VkCode = 0, Label = "WASD", NormX = 0.17, NormY = 0.70, NormRadius = 0.11 });
                if (genre != "MOBA_RPG" && genre != "Racing")
                {
                    items.Add(new KeymapItem { Kind = "AIM", VkCode = 0x70, Label = "F1 Aim", NormX = 0.68, NormY = 0.44, NormRadius = 1.25 });
                }

                int[] gameVks = new int[] { 0x01, 0x20, 0x45, 0x51, 0x52, 0x46 };
                string[] gameLabels = new string[] { "L-Click", "SPACE", "E", "Q", "R", "F" };
                string[] gameKinds = new string[] { genre == "FPS_Shooter" ? "FIRE" : "TAP", "TAP", "TAP", "TAP", "TAP", "TAP" };

                if (actionSpots.Count >= 2)
                {
                    for (int i = 0; i < actionSpots.Count && i < gameVks.Length; i++)
                    {
                        items.Add(new KeymapItem
                        {
                            Kind = gameKinds[i],
                            VkCode = gameVks[i],
                            Label = gameLabels[i],
                            NormX = KeymapStore.Clamp01(actionSpots[i].X),
                            NormY = KeymapStore.Clamp01(actionSpots[i].Y)
                        });
                    }
                }
                else
                {
                    items.Add(new KeymapItem { Kind = genre == "FPS_Shooter" ? "FIRE" : "TAP", VkCode = 0x01, Label = "L-Click", NormX = 0.87, NormY = 0.72 });
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.90, NormY = 0.54 });
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x45, Label = "E", NormX = 0.78, NormY = 0.64 });
                    items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x52, Label = "R", NormX = 0.77, NormY = 0.82 });
                }

                return new AiKeymapResult
                {
                    PackageName = pkg,
                    Engine = engine,
                    Genre = genre,
                    Method = "Sobel HUD Vision + Joystick Ring",
                    ConfidencePct = hasJoystickRing ? 92 : 82,
                    Items = items,
                    Summary = string.Format(
                        "Engine={0} | Genre={1} | JoystickRing={2}, ActionPeaks={3} -> Mapped WASD + Cluster.",
                        engine, genre, hasJoystickRing ? "Detected" : "Heuristic", actionSpots.Count)
                };
            }
            else
            {
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x57, Label = "W", NormX = 0.50, NormY = 0.65, X2 = 0.50, Y2 = 0.30 });
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x53, Label = "S", NormX = 0.50, NormY = 0.45, X2 = 0.50, Y2 = 0.80 });
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x41, Label = "A", NormX = 0.65, NormY = 0.60, X2 = 0.25, Y2 = 0.60 });
                items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x44, Label = "D", NormX = 0.35, NormY = 0.60, X2 = 0.75, Y2 = 0.60 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x20, Label = "SPACE", NormX = 0.50, NormY = 0.78 });
                items.Add(new KeymapItem { Kind = "TAP", VkCode = 0x1B, Label = "ESC", NormX = 0.08, NormY = 0.07 });

                return new AiKeymapResult
                {
                    PackageName = pkg,
                    Engine = engine,
                    Genre = "Portrait Action / Runner",
                    Method = "Portrait Gesture + Sobel Saliency",
                    ConfidencePct = 84,
                    Items = items,
                    Summary = string.Format("Engine={0} | Mapped Portrait Swipe Lanes (WASD) + Action (SPACE) + ESC for [{1}].", engine, pkg)
                };
            }
        }

        public static string ClassifyUiEngine(string imeDump)
        {
            string s = (imeDump ?? "").ToLowerInvariant();
            if (s.Contains("inappwebview") || s.Contains("flutter")) return "Flutter / InAppWebView";
            if (s.Contains("webview")) return "Hybrid WebView";
            if (s.Contains("unity") || s.Contains("unreal") || s.Contains("sdl")) return "Unity/GLES Game";
            return "Native Android UI";
        }

        public static string ClassifyGenre(string pkg)
        {
            string p = (pkg ?? "").ToLowerInvariant();
            if (p.Contains("truck") || p.Contains("manager") || p.Contains("tycoon") || p.Contains("sim") || p.Contains("city") || p.Contains("farm") || p.Contains("chess") || p.Contains("empire"))
                return "Strategy_Sim_Tycoon";
            if (p.Contains("pubg") || p.Contains("freefire") || p.Contains("cod") || p.Contains("shooter") || p.Contains("standoff") || p.Contains("sniper"))
                return "FPS_Shooter";
            if (p.Contains("mobile.legends") || p.Contains("brawlstars") || p.Contains("moba") || p.Contains("genshin") || p.Contains("arena"))
                return "MOBA_RPG";
            if (p.Contains("asphalt") || p.Contains("racing") || p.Contains("drift") || p.Contains("kart") || p.Contains("rally"))
                return "Racing";
            if (p.Contains("vending") || p.Contains("chrome") || p.Contains("docs") || p.Contains("settings") || p.Contains("documentsui"))
                return "Productivity_App";
            if (p.Contains("whatsapp") || p.Contains("telegram") || p.Contains("instagram") || p.Contains("youtube") || p.Contains("tiktok"))
                return "Social_Chat";
            return "Strategy_Sim_Tycoon";
        }

        private static List<UiNodeInfo> PruneEnclosingAndOverlap(List<UiNodeInfo> all, int guestW, int guestH)
        {
            List<UiNodeInfo> clickables = new List<UiNodeInfo>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Clickable && all[i].Area < (guestW * guestH * 0.65))
                {
                    clickables.Add(all[i]);
                }
            }
            // Leaf-only pruning: drop enclosing container when a smaller clickable child sits inside it
            List<UiNodeInfo> leaves = new List<UiNodeInfo>();
            for (int i = 0; i < clickables.Count; i++)
            {
                UiNodeInfo a = clickables[i];
                bool enclosesChild = false;
                for (int j = 0; j < clickables.Count; j++)
                {
                    if (i == j) continue;
                    UiNodeInfo b = clickables[j];
                    if (b.Area < a.Area * 0.75 &&
                        b.X1 >= a.X1 - 6 && b.Y1 >= a.Y1 - 6 &&
                        b.X2 <= a.X2 + 6 && b.Y2 <= a.Y2 + 6)
                    {
                        enclosesChild = true;
                        break;
                    }
                }
                if (!enclosesChild) leaves.Add(a);
            }
            // IoU > 0.35 NMS (keep smaller box first)
            leaves.Sort(delegate(UiNodeInfo a, UiNodeInfo b) { return a.Area.CompareTo(b.Area); });
            List<UiNodeInfo> finalList = new List<UiNodeInfo>();
            for (int i = 0; i < leaves.Count; i++)
            {
                bool overlap = false;
                for (int j = 0; j < finalList.Count; j++)
                {
                    if (ComputeIoU(leaves[i], finalList[j]) > 0.35) { overlap = true; break; }
                }
                if (!overlap) finalList.Add(leaves[i]);
            }
            return finalList;
        }

        private static double ComputeIoU(UiNodeInfo a, UiNodeInfo b)
        {
            int ix1 = Math.Max(a.X1, b.X1);
            int iy1 = Math.Max(a.Y1, b.Y1);
            int ix2 = Math.Min(a.X2, b.X2);
            int iy2 = Math.Min(a.Y2, b.Y2);
            if (ix2 <= ix1 || iy2 <= iy1) return 0.0;
            double inter = (double)(ix2 - ix1) * (iy2 - iy1);
            double union = (double)a.Area + b.Area - inter;
            return union > 0 ? inter / union : 0.0;
        }

        private static void AnalyzeVisionHud(byte[] pngBytes, out bool hasJoystickRing, out List<System.Windows.Point> bottomSpots, out List<System.Windows.Point> topSpots, out List<System.Windows.Point> actionSpots)
        {
            hasJoystickRing = false;
            bottomSpots = new List<System.Windows.Point>();
            topSpots = new List<System.Windows.Point>();
            actionSpots = new List<System.Windows.Point>();
            if (pngBytes == null || pngBytes.Length < 256) return;

            try
            {
                using (MemoryStream ms = new MemoryStream(pngBytes))
                using (System.Drawing.Bitmap rawBmp = new System.Drawing.Bitmap(ms))
                using (System.Drawing.Bitmap bmp = rawBmp.Clone(new System.Drawing.Rectangle(0, 0, rawBmp.Width, rawBmp.Height), System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                {
                    int w = bmp.Width;
                    int h = bmp.Height;
                    if (w < 64 || h < 64) return;

                    System.Drawing.Rectangle rect = new System.Drawing.Rectangle(0, 0, w, h);
                    System.Drawing.Imaging.BitmapData bData = bmp.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                    int stride = Math.Abs(bData.Stride);
                    byte[] rgb = new byte[stride * h];
                    Marshal.Copy(bData.Scan0, rgb, 0, rgb.Length);
                    bmp.UnlockBits(bData);

                    // 1. Scan bottom bar (y: 0.85..0.98) across 12 horizontal columns using Sobel gradient energy
                    bottomSpots = ScanHorizontalBarPeaks(rgb, stride, w, h, 0.85, 0.98, 12, 5);
                    // 2. Scan top bar (y: 0.02..0.13)
                    topSpots = ScanHorizontalBarPeaks(rgb, stride, w, h, 0.02, 0.13, 10, 3);

                    // 3. Radial joystick ring energy in lower-left zone
                    double leftEdge = ComputeZoneSobelEnergy(rgb, stride, w, h, (int)(0.05 * w), (int)(0.52 * h), (int)(0.28 * w), (int)(0.88 * h));
                    double centerLeftEdge = ComputeZoneSobelEnergy(rgb, stride, w, h, (int)(0.13 * w), (int)(0.64 * h), (int)(0.20 * w), (int)(0.76 * h));
                    if (leftEdge > 28.0 && leftEdge > centerLeftEdge * 1.15)
                    {
                        hasJoystickRing = true;
                    }

                    // 4. Right action HUD saliency grid (16x10 grid, right half, skipping center)
                    int gridW = 16;
                    int gridH = 10;
                    List<KeyValuePair<double, System.Windows.Point>> scored = new List<KeyValuePair<double, System.Windows.Point>>();
                    for (int gy = 1; gy < gridH - 1; gy++)
                    {
                        for (int gx = 10; gx < gridW; gx++)
                        {
                            int px0 = (gx * w) / gridW;
                            int py0 = (gy * h) / gridH;
                            int px1 = ((gx + 1) * w) / gridW;
                            int py1 = ((gy + 1) * h) / gridH;
                            double score = ComputeZoneSobelEnergy(rgb, stride, w, h, px0, py0, px1, py1);
                            scored.Add(new KeyValuePair<double, System.Windows.Point>(score, new System.Windows.Point((gx + 0.5) / gridW, (gy + 0.5) / gridH)));
                        }
                    }
                    scored.Sort(delegate(KeyValuePair<double, System.Windows.Point> a, KeyValuePair<double, System.Windows.Point> b) { return b.Key.CompareTo(a.Key); });
                    for (int i = 0; i < scored.Count && actionSpots.Count < 6; i++)
                    {
                        System.Windows.Point pt = scored[i].Value;
                        bool close = false;
                        for (int j = 0; j < actionSpots.Count; j++)
                        {
                            double dx = actionSpots[j].X - pt.X;
                            double dy = actionSpots[j].Y - pt.Y;
                            if (Math.Sqrt(dx * dx + dy * dy) < 0.12) { close = true; break; }
                        }
                        if (!close) actionSpots.Add(pt);
                    }
                }
            }
            catch { }
        }

        private static List<System.Windows.Point> ScanHorizontalBarPeaks(byte[] rgb, int stride, int w, int h, double y0Norm, double y1Norm, int cols, int maxPeaks)
        {
            List<KeyValuePair<double, System.Windows.Point>> candidates = new List<KeyValuePair<double, System.Windows.Point>>();
            int py0 = Math.Max(1, (int)(y0Norm * h));
            int py1 = Math.Min(h - 2, (int)(y1Norm * h));
            for (int c = 0; c < cols; c++)
            {
                int px0 = Math.Max(1, (c * w) / cols);
                int px1 = Math.Min(w - 2, ((c + 1) * w) / cols);
                double e = ComputeZoneSobelEnergy(rgb, stride, w, h, px0, py0, px1, py1);
                if (e > 16.0)
                {
                    candidates.Add(new KeyValuePair<double, System.Windows.Point>(e, new System.Windows.Point((c + 0.5) / cols, (y0Norm + y1Norm) * 0.5)));
                }
            }
            candidates.Sort(delegate(KeyValuePair<double, System.Windows.Point> a, KeyValuePair<double, System.Windows.Point> b) { return b.Key.CompareTo(a.Key); });
            List<System.Windows.Point> kept = new List<System.Windows.Point>();
            for (int i = 0; i < candidates.Count && kept.Count < maxPeaks; i++)
            {
                bool tooClose = false;
                for (int j = 0; j < kept.Count; j++)
                {
                    if (Math.Abs(kept[j].X - candidates[i].Value.X) < 0.11) { tooClose = true; break; }
                }
                if (!tooClose) kept.Add(candidates[i].Value);
            }
            kept.Sort(delegate(System.Windows.Point a, System.Windows.Point b) { return a.X.CompareTo(b.X); });
            return kept;
        }

        private static double ComputeZoneSobelEnergy(byte[] rgb, int stride, int w, int h, int x0, int y0, int x1, int y1)
        {
            int sx0 = Math.Max(1, x0);
            int sy0 = Math.Max(1, y0);
            int sx1 = Math.Min(w - 2, x1);
            int sy1 = Math.Min(h - 2, y1);
            if (sx1 <= sx0 || sy1 <= sy0) return 0;

            int stepX = Math.Max(1, (sx1 - sx0) / 10);
            int stepY = Math.Max(1, (sy1 - sy0) / 10);
            double sumSobel = 0;
            double sumLum = 0;
            double sumSq = 0;
            int samples = 0;

            for (int y = sy0; y <= sy1; y += stepY)
            {
                for (int x = sx0; x <= sx1; x += stepX)
                {
                    double lTL = Lum(rgb, (y - 1) * stride + (x - 1) * 3);
                    double lTC = Lum(rgb, (y - 1) * stride + x * 3);
                    double lTR = Lum(rgb, (y - 1) * stride + (x + 1) * 3);
                    double lML = Lum(rgb, y * stride + (x - 1) * 3);
                    double lMC = Lum(rgb, y * stride + x * 3);
                    double lMR = Lum(rgb, y * stride + (x + 1) * 3);
                    double lBL = Lum(rgb, (y + 1) * stride + (x - 1) * 3);
                    double lBC = Lum(rgb, (y + 1) * stride + x * 3);
                    double lBR = Lum(rgb, (y + 1) * stride + (x + 1) * 3);

                    double gx = (-lTL + lTR) + 2.0 * (-lML + lMR) + (-lBL + lBR);
                    double gy = (-lTL - 2.0 * lTC - lTR) + (lBL + 2.0 * lBC + lBR);
                    sumSobel += (Math.Abs(gx) + Math.Abs(gy)) * 0.25;
                    sumLum += lMC;
                    sumSq += lMC * lMC;
                    samples++;
                }
            }
            if (samples == 0) return 0;
            double mean = sumLum / samples;
            double stdDev = Math.Sqrt(Math.Max(0, (sumSq / samples) - mean * mean));
            return (sumSobel / samples) + stdDev * 0.6;
        }

        private static double Lum(byte[] rgb, int idx)
        {
            return 0.114 * rgb[idx] + 0.587 * rgb[idx + 1] + 0.299 * rgb[idx + 2];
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

                    list.Add(new UiNodeInfo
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
                    });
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

    public class ApkSecurityGateWindow : Window
    {
        public ApkSecurityGateWindow(ApkScanResult scan)
        {
            Title = "AetherDroid Pre-Install APK Security Gate";
            Width = 560;
            Height = 430;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Background = (SolidColorBrush)(new BrushConverter().ConvertFromString("#0B1120"));
            Foreground = Brushes.White;
            FontFamily = new FontFamily("Segoe UI");

            string accent = scan.RiskLevel == "HIGH" ? "#EF4444" : (scan.RiskLevel == "MEDIUM" ? "#F59E0B" : "#10B981");
            StackPanel sp = new StackPanel { Margin = new Thickness(18) };

            Border badge = new Border
            {
                Background = (SolidColorBrush)(new BrushConverter().ConvertFromString(accent)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 12)
            };
            badge.Child = new TextBlock
            {
                Text = string.Format("🛡 SECURITY SCAN RESULT: {0} RISK — {1}", scan.RiskLevel, scan.FileName),
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Foreground = Brushes.White
            };
            sp.Children.Add(badge);

            StringBuilder details = new StringBuilder();
            details.AppendLine(string.Format("File Size: {0:N0} bytes", scan.FileSizeBytes));
            details.AppendLine("SHA-256:   " + scan.Sha256);
            details.AppendLine("Manifest:  " + (scan.HasManifest ? "Present (AndroidManifest.xml)" : "MISSING (Suspicious)"));
            details.AppendLine("Certs:     " + scan.SignatureFileCount + " signature block file(s)");
            details.AppendLine();
            details.AppendLine("Critical / High-Risk Permissions:");
            details.AppendLine(scan.HighRiskPermissions.Count > 0 ? "  • " + string.Join("\n  • ", scan.HighRiskPermissions.ToArray()) : "  • None detected");
            details.AppendLine();
            details.AppendLine("Sensitive Permissions:");
            details.AppendLine(scan.SensitivePermissions.Count > 0 ? "  • " + string.Join(", ", scan.SensitivePermissions.ToArray()) : "  • None detected");

            TextBox box = new TextBox
            {
                IsReadOnly = true,
                Text = details.ToString(),
                Height = 235,
                Background = (SolidColorBrush)(new BrushConverter().ConvertFromString("#020617")),
                Foreground = (SolidColorBrush)(new BrushConverter().ConvertFromString("#E2E8F0")),
                BorderBrush = (SolidColorBrush)(new BrushConverter().ConvertFromString("#1E293B")),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(10)
            };
            sp.Children.Add(box);

            StackPanel btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            Button blockBtn = new Button
            {
                Content = "🛑 Block Install",
                Background = (SolidColorBrush)(new BrushConverter().ConvertFromString("#991B1B")),
                Foreground = Brushes.White,
                Padding = new Thickness(14, 8, 14, 8),
                Margin = new Thickness(0, 0, 10, 0),
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand
            };
            blockBtn.Click += delegate { DialogResult = false; Close(); };

            Button allowBtn = new Button
            {
                Content = "✅ Trust & Install APK",
                Background = (SolidColorBrush)(new BrushConverter().ConvertFromString("#059669")),
                Foreground = Brushes.White,
                Padding = new Thickness(14, 8, 14, 8),
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand
            };
            allowBtn.Click += delegate { DialogResult = true; Close(); };

            btnRow.Children.Add(blockBtn);
            btnRow.Children.Add(allowBtn);
            sp.Children.Add(btnRow);
            Content = sp;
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

        public void Redraw(List<KeymapItem> items, bool keymapEnabled, bool aimLocked, bool imeAutoTyping, bool quickBindPending, double qx, double qy, string profileName, HashSet<int> activeKeys)
        {
            _canvas.Children.Clear();
            double w = Width;
            double h = Height;
            if (double.IsNaN(w) || w < 50 || double.IsNaN(h) || h < 50) return;

            string borderHex = quickBindPending ? "#38BDF8" : (imeAutoTyping ? "#8B5CF6" : (aimLocked ? "#F59E0B" : (keymapEnabled ? "#10B981" : "#64748B")));
            Border pill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(215, 9, 14, 28)),
                BorderBrush = (SolidColorBrush)(new BrushConverter().ConvertFromString(borderHex)),
                BorderThickness = new Thickness(1.3),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(11, 5, 11, 5)
            };
            string pillText;
            if (quickBindPending) pillText = "⚡ QUICK-BIND: Press ANY Key (Esc cancels)";
            else if (imeAutoTyping) pillText = "⌨ Smart Typing Mode (Keyboard Open)";
            else if (aimLocked) pillText = string.Format("🎯 FPS AIM LOCKED ({0}) • F1 Release", profileName);
            else pillText = string.Format("{0} ({1}) • F12 | Alt+Click Bind", keymapEnabled ? "⚡ Keymap ON" : "⌨ Typing Mode", profileName);

            TextBlock pillTb = new TextBlock
            {
                Text = pillText,
                FontSize = 10.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White
            };
            pill.Child = pillTb;
            Canvas.SetRight(pill, 12);
            Canvas.SetTop(pill, 10);
            _canvas.Children.Add(pill);

            if (quickBindPending)
            {
                Ellipse ring = new Ellipse
                {
                    Width = 44,
                    Height = 44,
                    Stroke = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                    StrokeThickness = 3,
                    Fill = new SolidColorBrush(Color.FromArgb(95, 56, 189, 248))
                };
                Canvas.SetLeft(ring, qx * w - 22);
                Canvas.SetTop(ring, qy * h - 22);
                _canvas.Children.Add(ring);
                AddBadgeLabel(qx * w, qy * h - 30, "Press Key...", true, "#0284C7");
            }

            if (!keymapEnabled || imeAutoTyping || items == null) return;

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
                Background = new SolidColorBrush(lit ? Color.FromArgb(230, accent.R, accent.G, accent.B) : Color.FromArgb(175, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(lit ? Colors.White : accent),
                BorderThickness = new Thickness(lit ? 1.8 : 1.2),
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(7, 3, 7, 3)
            };
            b.Child = new TextBlock
            {
                Text = text,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(248, 250, 252))
            };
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
            Height = 515;

            SourceInitialized += delegate(object s, EventArgs e)
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
                SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
            };

            Border shell = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(240, 11, 17, 32)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(5, 7, 5, 7)
            };

            StackPanel stack = new StackPanel();
            AddSideBtn(stack, "🤖", "Auto AI Keymap (Engine + Sobel Vision)", "AI_MAP", "#7C3AED");
            AddSideBtn(stack, "🎯", "Visual 1:1 Keymap Studio", "EDIT_KEYS", "#2563EB");
            AddSideBtn(stack, "⌨", "Toggle Keymap / Typing (F12)", "TOGGLE_KM", "#059669");
            AddSideBtn(stack, "↺", "Rotate 90° Left (CCW) [Ctrl+Alt+Left]", "ROT_LEFT", "#0284C7");
            AddSideBtn(stack, "↻", "Rotate 90° Right (CW) [Ctrl+Alt+Right]", "ROT_RIGHT", "#0284C7");
            AddSideBtn(stack, "📐", "Smart-Fit Window to Laptop Screen", "FIT_SCREEN", "#0F766E");
            AddSideBtn(stack, "🔊", "Volume Up", "VOL_UP", "#1E293B");
            AddSideBtn(stack, "🔉", "Volume Down", "VOL_DN", "#1E293B");
            AddSideBtn(stack, "📸", "Screenshot (F11)", "SNAP", "#0F766E");
            AddSideBtn(stack, "⚡", "AI Turbo Boost", "BOOST", "#B45309");
            AddSideBtn(stack, "🚨", "Panic Privacy Lock (Ctrl+Shift+L)", "PANIC", "#991B1B");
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
                Height = 31,
                Margin = new Thickness(0, 2, 0, 2),
                FontSize = 13,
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
            Title = "AetherDroid 1:1 Visual Keymap Studio — " + profileName;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = new SolidColorBrush(Color.FromArgb(140, 6, 10, 22));
            Topmost = true;
            ShowInTaskbar = false;
            Left = overlayBounds.Left;
            Top = overlayBounds.Top;
            Width = Math.Max(420, overlayBounds.Width);
            Height = Math.Max(360, overlayBounds.Height);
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
            // TRUE 1:1 FULL-BLEED CANVAS — NO top Grid row offset! Floating palette sits over _canvas.
            Grid root = new Grid();

            _canvas = new Canvas
            {
                Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)),
                ClipToBounds = true
            };
            _canvas.MouseLeftButtonDown += OnCanvasClick;
            _canvas.MouseMove += OnCanvasMouseMove;
            _canvas.MouseLeftButtonUp += OnCanvasMouseUp;
            root.Children.Add(_canvas);

            StackPanel floatingChrome = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(8, 8, 8, 0)
            };
            Panel.SetZIndex(floatingChrome, 10);

            Border paletteBar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(238, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(7, 5, 7, 5)
            };

            WrapPanel btns = new WrapPanel { Orientation = Orientation.Horizontal };
            btns.Children.Add(MakeBarBtn("+ Tap", "#0284C7", delegate
            {
                _pendingKind = "TAP";
                _pendingNormX = 0.50;
                _pendingNormY = 0.50;
                _rebindIndex = -1;
                _waitingForKey = true;
                _promptBanner.Text = "Press any key for new TAP (or click directly on the Android button).";
                RedrawItems();
            }));
            btns.Children.Add(MakeBarBtn("+ WASD", "#1D4ED8", delegate
            {
                bool hasWasd = false;
                for (int i = 0; i < _items.Count; i++) { if (_items[i].Kind == "WASD") { hasWasd = true; break; } }
                if (!hasWasd)
                {
                    _items.Add(new KeymapItem { Kind = "WASD", VkCode = 0, Label = "WASD", NormX = 0.18, NormY = 0.68, NormRadius = 0.11 });
                    RedrawItems();
                    _promptBanner.Text = "Added WASD — drag to move, scroll mouse wheel over it to resize.";
                }
            }));
            btns.Children.Add(MakeBarBtn("+ Swipe", "#0F766E", delegate
            {
                _items.Add(new KeymapItem { Kind = "SWIPE", VkCode = 0x26, Label = "Swipe", NormX = 0.72, NormY = 0.72, X2 = 0.72, Y2 = 0.34 });
                RedrawItems();
                _promptBanner.Text = "Added Swipe — drag Start OR End handle; double-click to bind key.";
            }));
            btns.Children.Add(MakeBarBtn("+ Aim", "#D97706", delegate
            {
                bool hasAim = false;
                for (int i = 0; i < _items.Count; i++) { if (_items[i].Kind == "AIM") { hasAim = true; break; } }
                if (!hasAim)
                {
                    _items.Add(new KeymapItem { Kind = "AIM", VkCode = 0x70, Label = "F1 Aim", NormX = 0.68, NormY = 0.45, NormRadius = 1.25 });
                    RedrawItems();
                }
            }));
            btns.Children.Add(MakeBarBtn("+ L-Fire", "#DC2626", delegate
            {
                bool hasFire = false;
                for (int i = 0; i < _items.Count; i++) { if (_items[i].Kind == "FIRE") { hasFire = true; break; } }
                if (!hasFire)
                {
                    _items.Add(new KeymapItem { Kind = "FIRE", VkCode = 0x01, Label = "L-Click", NormX = 0.87, NormY = 0.72 });
                    RedrawItems();
                }
            }));
            btns.Children.Add(MakeBarBtn("+ Macro", "#7C3AED", delegate
            {
                _pendingKind = "MACRO";
                _pendingNormX = 0.76;
                _pendingNormY = 0.76;
                _rebindIndex = -1;
                _waitingForKey = true;
                _promptBanner.Text = "Press a key for Combo Macro!";
                RedrawItems();
            }));
            btns.Children.Add(MakeBarBtn("+ Zoom", "#059669", delegate
            {
                bool hasZoom = false;
                for (int i = 0; i < _items.Count; i++) { if (_items[i].Kind == "ZOOM") { hasZoom = true; break; } }
                if (!hasZoom)
                {
                    _items.Add(new KeymapItem { Kind = "ZOOM", VkCode = 0xBB, Label = "Zoom+", NormX = 0.50, NormY = 0.50, NormRadius = 1.0 });
                    RedrawItems();
                }
            }));
            btns.Children.Add(MakeBarBtn("R-Click", "#334155", delegate
            {
                if (_waitingForKey) AssignKeyToPending(0x02);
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
                aiBtn = MakeBarBtn("🤖 AI Map", "#9333EA", async delegate
                {
                    aiBtn.IsEnabled = false;
                    _promptBanner.Text = "🤖 AetherAI scanning UI & Sobel HUD... wait...";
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
                            _promptBanner.Text = "Connect phone/emulator first for live AI scan.";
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
            btns.Children.Add(MakeBarBtn("💾 Save", "#059669", delegate { DialogResult = true; Close(); }));
            btns.Children.Add(MakeBarBtn("✖ Close", "#475569", delegate { DialogResult = false; Close(); }));

            paletteBar.Child = btns;
            floatingChrome.Children.Add(paletteBar);

            Border infoBar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(220, 2, 6, 23)),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 4, 0, 0),
                Padding = new Thickness(10, 4, 10, 4),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _promptBanner = new TextBlock
            {
                Text = string.Format("1:1 Exact Align [{0}] • Click anywhere on screen -> press key • Right-click badge to delete", profileName),
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            infoBar.Child = _promptBanner;
            floatingChrome.Children.Add(infoBar);

            root.Children.Add(floatingChrome);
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
                Padding = new Thickness(7, 4, 7, 4),
                Margin = new Thickness(0, 1, 4, 1),
                FontSize = 10.8,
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
            _pendingNormX = Math.Max(0.02, Math.Min(0.98, pos.X / w));
            _pendingNormY = Math.Max(0.02, Math.Min(0.98, pos.Y / h));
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
            _promptBanner.Text = string.Format("Bound [{0}]! Click elsewhere to add more, drag to move, or Save.", label);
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
            double newX = Math.Max(0.02, Math.Min(0.98, _dragOrigX + dx));
            double newY = Math.Max(0.02, Math.Min(0.98, _dragOrigY + dy));

            if (it.Kind == "SWIPE" && _dragEndPoint)
            {
                it.X2 = newX;
                it.Y2 = newY;
            }
            else if (it.Kind == "SWIPE")
            {
                double shiftX = newX - it.NormX;
                double shiftY = newY - it.NormY;
                it.X2 = Math.Max(0.02, Math.Min(0.98, it.X2 + shiftX));
                it.Y2 = Math.Max(0.02, Math.Min(0.98, it.Y2 + shiftY));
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
                    pad.Child = new TextBlock
                    {
                        Text = "W\nA  +  D\nS",
                        TextAlignment = TextAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Brushes.White,
                        FontWeight = FontWeights.Bold,
                        FontSize = 12
                    };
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
                    _canvas.Children.Add(new System.Windows.Shapes.Line
                    {
                        X1 = cx, Y1 = cy, X2 = x2, Y2 = y2,
                        Stroke = new SolidColorBrush(Color.FromRgb(45, 212, 191)),
                        StrokeThickness = 3
                    });
                    Ellipse endHandle = new Ellipse
                    {
                        Width = 18, Height = 18,
                        Fill = new SolidColorBrush(Color.FromRgb(45, 212, 191)),
                        Stroke = Brushes.White, StrokeThickness = 2,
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
                    Width = 46, Height = 46,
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
            chip.Child = new TextBlock { Text = text, Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 12 };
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
                    RedrawItems();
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
                    _promptBanner.Text = string.Format("Removed [{0}]. Click screen to add a key.", removed);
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

        private Grid _contentHost;
        private List<Button> _navButtons = new List<Button>();
        private List<UIElement> _pages = new List<UIElement>();
        private int _activePageIdx = 0;
        private string _lastHeldSignature = "";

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

        // Keymap Studio widgets & state
        private Button _btnKeymapToggle;
        private Button _btnHintsToggle;
        private Button _btnAimToggle;
        private Button _btnAutoSwitchToggle;
        private Button _btnSmartImeToggle;
        private Button _btnPageInvertToggle;
        private ComboBox _profileCombo;
        private ListBox _bindingsList;
        private Slider _opacitySlider;
        private TextBlock _aiResultBox;
        private bool _keymapEnabled = true;
        private bool _hintsVisible = true;
        private bool _aimLocked = false;
        private bool _autoAppSwitch = true;
        private bool _smartAutoTyping = true;
        private bool _imeInputShown = false;
        private bool _invertPageScroll = false;
        private bool _editorOpen = false;
        private bool _quickBindPending = false;
        private double _quickBindNx = 0.5;
        private double _quickBindNy = 0.5;
        private string _activeProfileName = "Productivity";
        private List<KeymapItem> _activeBindings = new List<KeymapItem>();
        private int _guestWidth = 540;
        private int _guestHeight = 960;
        private int _guestRotation = 0;
        private EmulatorTouchClient _touchClient;
        private KeymapHudWindow _hudWindow;
        private PhoneSideBarWindow _sideBarWindow;
        private DispatcherTimer _hudTimer;

        // AI Flows & Macro Automation state
        private bool _isRecordingMacro = false;
        private DateTime _macroLastEventUtc = DateTime.UtcNow;
        private List<MacroStep> _recordedSteps = new List<MacroStep>();
        private TextBlock _macroStatusText;
        private Button _btnRecordMacro;
        private bool _macroLoopRunning = false;
        private DispatcherTimer _macroLoopTimer;
        private TextBox _macroLoopSecBox;
        private bool _autoScrollReaderActive = false;
        private DispatcherTimer _autoScrollTimer;
        private Button _btnAutoScrollReader;
        private TextBox _autoScrollSecBox;

        // Phone Remote & Multi-Target ADB widgets
        private ComboBox _adbTargetCombo;
        private TextBlock _adbTargetStatusText;
        private TextBlock _rotationStatusText;
        private TextBox _wifiTargetBox;
        private TextBox _typeRelayBox;
        private TextBox _gpsLatBox;
        private TextBox _gpsLonBox;
        private Button _btnScreenRec;
        private bool _isRecording = false;
        private string _recordingSerial = null;
        private string _lastRecordGuestPath = "/sdcard/Movies/aetherdroid_rec.mp4";
        private bool _darkModeGuest = false;
        private bool _autoRotateSensor = false;
        private string _selectedTargetSerial = null;
        private bool _updatingTargetCombo = false;
        private List<AdbDeviceEntry> _lastOnlineDevices = new List<AdbDeviceEntry>();
        private string _cachedModel = null;

        // Crashpad & Security Fortress widgets
        private TextBlock _crashpadSummaryText;
        private TextBlock _secScoreText;
        private TextBox _secReportBox;
        private bool _autoWipeClipboard = true;
        private Button _btnClipAutoWipe;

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
        private DateTime _lastPageKeySwipe = DateTime.MinValue;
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

        private class MacroStep
        {
            public bool IsTap;
            public int VkCode;
            public double Nx;
            public double Ny;
            public int DelayMs;
        }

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

        private const int SW_MINIMIZE = 6;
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
            Title = "AetherDroid Studio v3.0  —  Cyber-Immune AI Android Hub & Device Fortress";
            Width = 1080;
            Height = 710;
            MinWidth = 880;
            MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BrushFromHex("#050811");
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
                AppendLog("AetherDroid Studio v3.0 ready! Smart Auto-Typing active • PgDn=Scroll Down • Ctrl+Alt+Left/Right rotates 90° • Alt+Click quick-binds.");
                CrashpadHealthReport initRep = CrashpadGuardian.InspectAndHeal(SdkDir, TempDir, AvdDir, false, true);
                if (_crashpadSummaryText != null) _crashpadSummaryText.Text = initRep.Summary;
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
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(224) });
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border rail = new Border
            {
                Background = BrushFromHex("#0B1120"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(12, 14, 12, 12)
            };

            DockPanel railDock = new DockPanel();
            StackPanel railBottom = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            DockPanel.SetDock(railBottom, Dock.Bottom);
            Button panicRailBtn = MakeModernButton("🚨 Panic Lock", "#991B1B", "#7F1D1D", async delegate { await TriggerPanicPrivacyLockAsync(); });
            panicRailBtn.Margin = new Thickness(0, 0, 0, 5);
            Button launchRailBtn = MakeModernButton("▶ Launch Emulator", "#2563EB", "#1D4ED8", async delegate { await LaunchEmulatorAsync(false); });
            launchRailBtn.Margin = new Thickness(0, 0, 0, 5);
            Button saveRailBtn = MakeModernButton("💾 Save & Close", "#334155", "#475569", async delegate { await SaveAndCloseAsync(); });
            railBottom.Children.Add(panicRailBtn);
            railBottom.Children.Add(launchRailBtn);
            railBottom.Children.Add(saveRailBtn);
            railDock.Children.Add(railBottom);

            StackPanel railTop = new StackPanel();
            railTop.Children.Add(new TextBlock
            {
                Text = "AetherDroid Studio",
                FontSize = 17.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#F8FAFC")
            });
            railTop.Children.Add(new TextBlock
            {
                Text = "v3.0 • Cyber-Immune AI Hub",
                FontSize = 11,
                Foreground = BrushFromHex("#38BDF8"),
                Margin = new Thickness(0, 2, 0, 10)
            });

            Border statusPill = new Border
            {
                Background = BrushFromHex("#0F172A"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(9, 7, 9, 7),
                Margin = new Thickness(0, 0, 0, 10)
            };
            StackPanel stRow = new StackPanel { Orientation = Orientation.Horizontal };
            _statusDot = new Ellipse { Width = 9, Height = 9, Fill = BrushFromHex("#64748B"), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            _statusText = new TextBlock { Text = "Checking...", FontSize = 11, Foreground = BrushFromHex("#CBD5E1"), TextWrapping = TextWrapping.Wrap, MaxWidth = 158 };
            stRow.Children.Add(_statusDot);
            stRow.Children.Add(_statusText);
            statusPill.Child = stRow;
            railTop.Children.Add(statusPill);

            string[] navTitles = new string[]
            {
                "🏠  Dashboard",
                "📱  Device Profiles",
                "⌨  Keymap & AI Studio",
                "✨  AI Flows & Macros",
                "🎮  Phone Remote",
                "📦  App Library",
                "⚡  AI Tune & Crashpad",
                "🛡  Cyber Security",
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

            Grid rightGrid = new Grid { Background = BrushFromHex("#050811"), Margin = new Thickness(14, 12, 14, 10) };
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(82) });

            Border topStrip = MakeGlassCard(new Thickness(10, 8, 10, 8));
            Grid topG = new Grid();
            for (int c = 0; c < 4; c++) topG.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _gpuBadge = MakeTelemetryItem(topG, 0, "GRAPHICS ENGINE", "Checking GPU...", "#34D399");
            _ramBadge = MakeTelemetryItem(topG, 1, "HOST MEMORY", "Checking RAM...", "#38BDF8");
            _deviceBadge = MakeTelemetryItem(topG, 2, "ACTIVE DEVICE", "PlayStore_PC", "#A78BFA");
            _pkgBadge = MakeTelemetryItem(topG, 3, "FOREGROUND APP", "Waiting...", "#FBBF24");
            topStrip.Child = topG;
            Grid.SetRow(topStrip, 0);
            rightGrid.Children.Add(topStrip);

            _contentHost = new Grid();
            _pages.Add(BuildDashboardPage());
            _pages.Add(BuildDevicesPage());
            _pages.Add(BuildKeymapPage());
            _pages.Add(BuildFlowsPage());
            _pages.Add(BuildRemotePage());
            _pages.Add(BuildAppsPage());
            _pages.Add(BuildBoostAndCrashpadPage());
            _pages.Add(BuildSecurityPage());
            _pages.Add(BuildLegalPage());

            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visibility = (i == 0) ? Visibility.Visible : Visibility.Collapsed;
                _contentHost.Children.Add(_pages[i]);
            }
            Grid.SetRow(_contentHost, 1);
            rightGrid.Children.Add(_contentHost);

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
                Padding = new Thickness(8, 5, 8, 5),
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
            hs.Children.Add(new TextBlock { Text = "⚡ Engine, Rotation & Smart Screen-Fit", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow r1 = new UniformGridRow(4);
            r1.Add(MakeModernButton("▶ Launch Emulator", "#2563EB", "#1D4ED8", async delegate { await LaunchEmulatorAsync(false); }));
            r1.Add(MakeModernButton("🤖 Auto AI Keymap", "#7C3AED", "#6D28D9", async delegate { await RunAutoAiKeymapAsync(); }));
            r1.Add(MakeModernButton("🧠 AI Tune + Fit", "#059669", "#047857", async delegate { await RunAiAutoTuneAsync(); }));
            r1.Add(MakeModernButton("🔄 Cold Reboot", "#B45309", "#92400E", async delegate { await ColdRebootAsync(); }));
            hs.Children.Add(r1.Panel);

            UniformGridRow rRot = new UniformGridRow(4);
            rRot.Panel.Margin = new Thickness(0, 8, 0, 0);
            rRot.Add(MakeModernButton("↺ Rotate 90° Left", "#0284C7", "#0369A1", async delegate { await ApplyRotationDeltaAsync(-1); }));
            rRot.Add(MakeModernButton("↻ Rotate 90° Right", "#0284C7", "#0369A1", async delegate { await ApplyRotationDeltaAsync(1); }));
            rRot.Add(MakeModernButton("📐 Perfect Screen Fit", "#0F766E", "#115E59", delegate { SmartFitEmulatorWindowToScreen("MaxFit"); return Task.FromResult(0); }));
            rRot.Add(MakeModernButton("🪟 Side-by-Side Dock", "#334155", "#475569", delegate { SmartFitEmulatorWindowToScreen("SplitDock"); return Task.FromResult(0); }));
            hs.Children.Add(rRot.Panel);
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
            fc.Children.Add(new TextBlock { Text = "✨ Futuristic Controls & Security Quick Actions", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow r3 = new UniformGridRow(4);
            r3.Add(MakeModernButton("🎯 1:1 Key Editor", "#7C3AED", "#6D28D9", async delegate { await OpenKeymapEditorAsync(); }));
            r3.Add(MakeModernButton("📦 Guarded APK Install", "#0284C7", "#0369A1", async delegate { await PickAndInstallApkAsync(); }));
            r3.Add(MakeModernButton("📸 Screenshot (F11)", "#0F766E", "#115E59", async delegate { await CaptureScreenshotAsync(); }));
            r3.Add(MakeModernButton("🛡 Security Audit", "#991B1B", "#7F1D1D", async delegate { SwitchPage(7); await RunSecurityAuditUiAsync(); }));
            fc.Children.Add(r3.Panel);
            fc.Children.Add(new TextBlock
            {
                Text = "Magic Shortcuts: PgDn=Scroll Down, PgUp=Scroll Up, Mouse Wheel=Smooth Scroll, Ctrl+Wheel=Pinch Zoom, Alt+Click on Android=Quick-Bind Key, Ctrl+Alt+Left/Right=Rotate 90°, Ctrl+Shift+L=Panic Lock.",
                FontSize = 11.2,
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
                Text = "Switch hardware profiles cleanly — all Play Store logins & user data (userdata-qemu.img.qcow2) stay 100% preserved.",
                FontSize = 11.5,
                Foreground = BrushFromHex("#94A3B8"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            hdr.Child = hs;
            sp.Children.Add(hdr);

            Grid cardsGrid = new Grid();
            cardsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cardsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            int row = 0;
            for (int i = 0; i < _devicePresets.Count; i++)
            {
                DeviceProfile prof = _devicePresets[i];
                if (prof.Id == "custom") continue;

                int col = row % 2;
                int gridRow = row / 2;
                if (col == 0) cardsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                Border card = new Border
                {
                    Background = BrushFromHex("#0F172A"),
                    BorderBrush = BrushFromHex("#1E293B"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(12),
                    Margin = new Thickness(col == 0 ? 0 : 6, 0, col == 0 ? 6 : 0, 10)
                };
                _deviceCardBorders[prof.Id] = card;

                StackPanel cs = new StackPanel();
                DockPanel topRow = new DockPanel();
                TextBlock cat = new TextBlock { Text = prof.Category.ToUpperInvariant(), FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#38BDF8") };
                DockPanel.SetDock(cat, Dock.Right);
                TextBlock title = new TextBlock { Text = prof.Name, FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC") };
                topRow.Children.Add(cat);
                topRow.Children.Add(title);
                cs.Children.Add(topRow);

                cs.Children.Add(new TextBlock
                {
                    Text = string.Format("{0}×{1} ({2} DPI) • {3} • {4} MB RAM / {5} Cores", prof.Width, prof.Height, prof.Dpi, prof.Orientation, prof.RamMb, prof.CpuCores),
                    FontSize = 11,
                    Foreground = BrushFromHex("#A78BFA"),
                    Margin = new Thickness(0, 3, 0, 4)
                });
                cs.Children.Add(new TextBlock
                {
                    Text = prof.Tagline,
                    FontSize = 11,
                    Foreground = BrushFromHex("#94A3B8"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 8)
                });

                DeviceProfile captured = prof;
                cs.Children.Add(MakeModernButton("Apply & Launch Device", "#1D4ED8", "#1E40AF", async delegate { await ApplyDeviceProfileAsync(captured); }));
                card.Child = cs;
                Grid.SetRow(card, gridRow);
                Grid.SetColumn(card, col);
                cardsGrid.Children.Add(card);
                row++;
            }
            sp.Children.Add(cardsGrid);

            DeviceProfile cust = DeviceProfileStore.LoadCustomProfile();
            Border custCard = MakeGlassCard(new Thickness(14));
            _deviceCardBorders["custom"] = custCard;
            StackPanel cStack = new StackPanel();
            cStack.Children.Add(new TextBlock { Text = "🛠 Custom Device Builder (Your Own Exact Specs)", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow cg = new UniformGridRow(6);
            _custWBox = AddLabeledBox(cg, "Width", cust.Width.ToString());
            _custHBox = AddLabeledBox(cg, "Height", cust.Height.ToString());
            _custDpiBox = AddLabeledBox(cg, "DPI", cust.Dpi.ToString());
            _custRamBox = AddLabeledBox(cg, "RAM MB", cust.RamMb.ToString());
            _custCoreBox = AddLabeledBox(cg, "CPU Cores", cust.CpuCores.ToString());
            cg.Add(MakeModernButton("Apply Custom", "#059669", "#047857", async delegate
            {
                int w, h, dpi, ram, cores;
                if (!int.TryParse(_custWBox.Text, out w)) w = 540;
                if (!int.TryParse(_custHBox.Text, out h)) h = 1080;
                if (!int.TryParse(_custDpiBox.Text, out dpi)) dpi = 220;
                if (!int.TryParse(_custRamBox.Text, out ram)) ram = 1536;
                if (!int.TryParse(_custCoreBox.Text, out cores)) cores = 4;
                DeviceProfileStore.SaveCustomProfile(w, h, dpi, ram, cores);
                await ApplyDeviceProfileAsync(DeviceProfileStore.LoadCustomProfile());
            }));
            cStack.Children.Add(cg.Panel);
            custCard.Child = cStack;
            sp.Children.Add(custCard);

            return WrapScroll(sp);
        }

        private TextBox AddLabeledBox(UniformGridRow row, string label, string val)
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, FontSize = 10, Foreground = BrushFromHex("#94A3B8"), Margin = new Thickness(0, 0, 0, 2) });
            TextBox tb = new TextBox
            {
                Text = val,
                Background = BrushFromHex("#020617"),
                Foreground = BrushFromHex("#F8FAFC"),
                BorderBrush = BrushFromHex("#334155"),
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
            ts.Children.Add(new TextBlock { Text = "⌨ Keymapping & Next-Gen AI Studio (Zero-Clutter Precision)", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });

            UniformGridRow row1 = new UniformGridRow(5);
            row1.Add(MakeModernButton("🎯 1:1 Studio", "#7C3AED", "#6D28D9", async delegate { await OpenKeymapEditorAsync(); }));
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

            // Smart Typing + PgUp/PgDn Direction Clarity Bar
            UniformGridRow row2 = new UniformGridRow(3);
            row2.Panel.Margin = new Thickness(0, 8, 0, 0);
            _btnSmartImeToggle = MakeModernButton("⌨ Smart Auto-Typing: ON", "#0F766E", "#115E59", delegate
            {
                _smartAutoTyping = !_smartAutoTyping;
                _btnSmartImeToggle.Content = _smartAutoTyping ? "⌨ Smart Auto-Typing: ON" : "⌨ Smart Auto-Typing: OFF";
                _btnSmartImeToggle.Background = BrushFromHex(_smartAutoTyping ? "#0F766E" : "#334155");
                UpdateHudAndSidebar(true);
                return Task.FromResult(0);
            });
            _btnPageInvertToggle = MakeModernButton("↕ Page Keys: PC Standard (PgDn ↓)", "#0284C7", "#0369A1", delegate
            {
                _invertPageScroll = !_invertPageScroll;
                _btnPageInvertToggle.Content = _invertPageScroll ? "↕ Page Keys: Inverted (PgDn ↑)" : "↕ Page Keys: PC Standard (PgDn ↓)";
                AppendLog(_invertPageScroll ? "Page keys inverted: PgDn scrolls UP, PgUp scrolls DOWN." : "Page keys PC Standard: PgDn shows lower content, PgUp shows upper content.");
                return Task.FromResult(0);
            });
            _btnAutoSwitchToggle = MakeModernButton("🔁 Auto-App Switch: ON", "#0F766E", "#115E59", delegate
            {
                _autoAppSwitch = !_autoAppSwitch;
                _btnAutoSwitchToggle.Content = _autoAppSwitch ? "🔁 Auto-App Switch: ON" : "🔁 Auto-App Switch: OFF";
                _btnAutoSwitchToggle.Background = BrushFromHex(_autoAppSwitch ? "#0F766E" : "#334155");
                return Task.FromResult(0);
            });
            row2.Add(_btnSmartImeToggle);
            row2.Add(_btnPageInvertToggle);
            row2.Add(_btnAutoSwitchToggle);
            ts.Children.Add(row2.Panel);

            // Profile selector + Opacity
            Grid pGrid = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock pl = new TextBlock { Text = "Active Profile:", VerticalAlignment = VerticalAlignment.Center, Foreground = BrushFromHex("#CBD5E1"), FontSize = 12, Margin = new Thickness(0, 0, 8, 0) };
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
            TextBlock ol = new TextBlock { Text = "HUD Opacity:", VerticalAlignment = VerticalAlignment.Center, Foreground = BrushFromHex("#CBD5E1"), FontSize = 12, Margin = new Thickness(16, 0, 8, 0) };
            _opacitySlider = new Slider { Minimum = 0.25, Maximum = 1.0, Value = 0.85, VerticalAlignment = VerticalAlignment.Center };
            _opacitySlider.ValueChanged += delegate { if (_hudWindow != null) _hudWindow.SetHudOpacity(_opacitySlider.Value); };

            Grid.SetColumn(pl, 0); Grid.SetColumn(_profileCombo, 1); Grid.SetColumn(ol, 2); Grid.SetColumn(_opacitySlider, 3);
            pGrid.Children.Add(pl); pGrid.Children.Add(_profileCombo); pGrid.Children.Add(ol); pGrid.Children.Add(_opacitySlider);
            ts.Children.Add(pGrid);
            topCard.Child = ts;
            sp.Children.Add(topCard);

            // 1-Click Genre Templates
            Border tplCard = MakeGlassCard(new Thickness(12));
            StackPanel tps = new StackPanel();
            tps.Children.Add(new TextBlock { Text = "🎮 1-Click Pro Genre Templates (Loads Into Active Profile)", FontSize = 12.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#38BDF8"), Margin = new Thickness(0, 0, 0, 6) });
            UniformGridRow rTpl = new UniformGridRow(6);
            rTpl.Add(MakeModernButton("Clean Scroll", "#1E293B", "#334155", delegate { ApplyTemplateToActive("clean_scroll"); return Task.FromResult(0); }));
            rTpl.Add(MakeModernButton("Strategy / Sim", "#1E293B", "#334155", delegate { ApplyTemplateToActive("strategy_sim"); return Task.FromResult(0); }));
            rTpl.Add(MakeModernButton("FPS Royale", "#1E293B", "#334155", delegate { ApplyTemplateToActive("fps_royale"); return Task.FromResult(0); }));
            rTpl.Add(MakeModernButton("MOBA / RPG", "#1E293B", "#334155", delegate { ApplyTemplateToActive("moba_rpg"); return Task.FromResult(0); }));
            rTpl.Add(MakeModernButton("Racing", "#1E293B", "#334155", delegate { ApplyTemplateToActive("racing"); return Task.FromResult(0); }));
            rTpl.Add(MakeModernButton("Shorts Feed", "#1E293B", "#334155", delegate { ApplyTemplateToActive("shorts_feed"); return Task.FromResult(0); }));
            tps.Children.Add(rTpl.Panel);
            tplCard.Child = tps;
            sp.Children.Add(tplCard);

            Border aiCard = MakeGlassCard(new Thickness(12));
            StackPanel ais = new StackPanel();
            ais.Children.Add(new TextBlock { Text = "🤖 AetherAI Engine & Active Key Bindings (Alt+Click Android to Quick-Bind, Alt+Right-Click to Remove)", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#A78BFA"), Margin = new Thickness(0, 0, 0, 5) });
            _aiResultBox = new TextBlock
            {
                Text = "Click 'Auto AI Map' to detect Engine (Flutter/Unity/WebView/Native), prune leaf UI nodes, run 3x3 Sobel HUD Vision, and bind clean controls without clutter.",
                FontSize = 11.2,
                Foreground = BrushFromHex("#CBD5E1"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            };
            ais.Children.Add(_aiResultBox);

            _bindingsList = new ListBox
            {
                Height = 135,
                Background = BrushFromHex("#020617"),
                Foreground = BrushFromHex("#E2E8F0"),
                BorderBrush = BrushFromHex("#1E293B"),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.2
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
                AppendLog("Saved keymap as dedicated profile for [" + _lastFgPackage + "].");
                return Task.FromResult(0);
            }));
            rClear.Add(MakeModernButton("🗑 Clear Keys", "#991B1B", "#7F1D1D", delegate
            {
                _activeBindings.Clear();
                KeymapStore.SaveProfile(_activeProfileName, _activeBindings);
                RefreshBindingsListUi();
                UpdateHudAndSidebar(true);
                return Task.FromResult(0);
            }));
            rClear.Add(MakeModernButton("↺ Restore Preset", "#334155", "#475569", delegate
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

        private UIElement BuildFlowsPage()
        {
            StackPanel sp = new StackPanel();

            Border recCard = MakeGlassCard(new Thickness(14));
            StackPanel rs = new StackPanel();
            rs.Children.Add(new TextBlock { Text = "✨ Futuristic Macro Recorder & Automated Flow Runner", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 6) });
            _macroStatusText = new TextBlock { Text = "Idle — click 'Record Flow', click buttons on the Emulator window, then click 'Stop Recording'.", FontSize = 11.5, Foreground = BrushFromHex("#94A3B8"), Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
            rs.Children.Add(_macroStatusText);

            UniformGridRow mr = new UniformGridRow(5);
            _btnRecordMacro = MakeModernButton("⏺ Record Flow", "#DC2626", "#B91C1C", delegate { ToggleMacroRecording(); return Task.FromResult(0); });
            _macroLoopSecBox = AddLabeledBox(mr, "Loop Every (s)", "10");
            mr.Add(_btnRecordMacro);
            mr.Add(MakeModernButton("▶ Replay Once", "#2563EB", "#1D4ED8", async delegate { await ReplayMacroOnceAsync(); }));
            mr.Add(MakeModernButton("🔁 Start Loop", "#7C3AED", "#6D28D9", delegate { ToggleMacroLoop(true); return Task.FromResult(0); }));
            mr.Add(MakeModernButton("⏹ Stop Loop", "#475569", "#334155", delegate { ToggleMacroLoop(false); return Task.FromResult(0); }));
            rs.Children.Add(mr.Panel);
            recCard.Child = rs;
            sp.Children.Add(recCard);

            Border autoCard = MakeGlassCard(new Thickness(14));
            StackPanel aus = new StackPanel();
            aus.Children.Add(new TextBlock { Text = "📜 Hands-Free Auto-Scroll Reader & Instant Time-Machine Snapshots", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow ar = new UniformGridRow(5);
            _autoScrollSecBox = AddLabeledBox(ar, "Scroll Secs", "5");
            _btnAutoScrollReader = MakeModernButton("📜 Auto-Scroll: OFF", "#1E293B", "#334155", delegate { ToggleAutoScrollReader(); return Task.FromResult(0); });
            ar.Add(_btnAutoScrollReader);
            ar.Add(MakeModernButton("⚡ Quick Save State", "#059669", "#047857", async delegate
            {
                string guardMsg;
                if (!AdbTargetHelper.GuardEmulatorOnlyCommand(_activeSerial, "Snapshot Save", out guardMsg)) { AppendLog(guardMsg); return; }
                AppendLog("Saving instant state [aether_quick]...");
                await RunProcessAsync(AdbExe, string.Format("-s {0} emu avd snapshot save aether_quick", _activeSerial));
                AppendLog("Saved [aether_quick] snapshot!");
            }));
            ar.Add(MakeModernButton("⏪ Quick Restore State", "#D97706", "#B45309", async delegate
            {
                string guardMsg;
                if (!AdbTargetHelper.GuardEmulatorOnlyCommand(_activeSerial, "Snapshot Restore", out guardMsg)) { AppendLog(guardMsg); return; }
                AppendLog("Restoring [aether_quick] snapshot...");
                await RunProcessAsync(AdbExe, string.Format("-s {0} emu avd snapshot load aether_quick", _activeSerial));
                AppendLog("Restored [aether_quick] snapshot!");
            }));
            ar.Add(MakeModernButton("🩺 Dismiss Freeze / ANR", "#0284C7", "#0369A1", async delegate
            {
                if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect phone/emulator first."); return; }
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell input keyevent 66", _activeSerial));
                AppendLog("Sent ANR Wait/Confirm nudge.");
            }));
            aus.Children.Add(ar.Panel);
            autoCard.Child = aus;
            sp.Children.Add(autoCard);

            return WrapScroll(sp);
        }

        private UIElement BuildRemotePage()
        {
            StackPanel sp = new StackPanel();

            Border targetCard = MakeGlassCard(new Thickness(14));
            StackPanel tgs = new StackPanel();
            tgs.Children.Add(new TextBlock { Text = "📡 Target Device (Emulator OR Real Modern Phone via USB / Wi-Fi ADB)", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });

            Grid selGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            selGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            selGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) });
            selGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock tLbl = new TextBlock { Text = "Active Target:", VerticalAlignment = VerticalAlignment.Center, Foreground = BrushFromHex("#CBD5E1"), FontSize = 12, Margin = new Thickness(0, 0, 8, 0) };
            _adbTargetCombo = new ComboBox { VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
            _adbTargetCombo.SelectionChanged += async delegate
            {
                if (_updatingTargetCombo || _adbTargetCombo.SelectedItem == null) return;
                string chosen = _adbTargetCombo.SelectedItem.ToString();
                if (!string.Equals(_selectedTargetSerial, chosen, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedTargetSerial = chosen;
                    _cachedGles = null;
                    _cachedModel = null;
                    _lastFgPackage = "";
                    AppendLog("Switched active target -> " + chosen);
                    await RefreshTelemetryAsync();
                }
            };
            _adbTargetStatusText = new TextBlock { Text = "Scanning ADB devices...", VerticalAlignment = VerticalAlignment.Center, Foreground = BrushFromHex("#38BDF8"), FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(12, 0, 0, 0) };
            Grid.SetColumn(tLbl, 0); Grid.SetColumn(_adbTargetCombo, 1); Grid.SetColumn(_adbTargetStatusText, 2);
            selGrid.Children.Add(tLbl); selGrid.Children.Add(_adbTargetCombo); selGrid.Children.Add(_adbTargetStatusText);
            tgs.Children.Add(selGrid);

            Grid wifiGrid = new Grid();
            wifiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            wifiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            wifiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            wifiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock wLbl = new TextBlock { Text = "Wi-Fi Phone IP:Port:", VerticalAlignment = VerticalAlignment.Center, Foreground = BrushFromHex("#94A3B8"), FontSize = 11.5, Margin = new Thickness(0, 0, 8, 0) };
            _wifiTargetBox = new TextBox { Background = BrushFromHex("#020617"), Foreground = BrushFromHex("#F8FAFC"), BorderBrush = BrushFromHex("#334155"), Padding = new Thickness(8, 5, 8, 5), FontSize = 12, Text = "192.168.1.50:5555" };
            Button btnWifiConn = MakeModernButton("📶 Connect Wi-Fi", "#059669", "#047857", async delegate { await ConnectWifiPhoneAsync(); });
            btnWifiConn.Margin = new Thickness(8, 0, 0, 0);
            Button btnWifiDisc = MakeModernButton("✖ Disconnect", "#475569", "#334155", async delegate { await DisconnectWifiPhoneAsync(); });
            btnWifiDisc.Margin = new Thickness(6, 0, 0, 0);
            Grid.SetColumn(wLbl, 0); Grid.SetColumn(_wifiTargetBox, 1); Grid.SetColumn(btnWifiConn, 2); Grid.SetColumn(btnWifiDisc, 3);
            wifiGrid.Children.Add(wLbl); wifiGrid.Children.Add(_wifiTargetBox); wifiGrid.Children.Add(btnWifiConn); wifiGrid.Children.Add(btnWifiDisc);
            tgs.Children.Add(wifiGrid);
            targetCard.Child = tgs;
            sp.Children.Add(targetCard);

            // 360° Directional Screen Rotation & Screen Fit
            Border rotCard = MakeGlassCard(new Thickness(14));
            StackPanel rts = new StackPanel();
            DockPanel rHead = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            _rotationStatusText = new TextBlock { Text = "0° (Default)", FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#38BDF8"), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(_rotationStatusText, Dock.Right);
            rHead.Children.Add(_rotationStatusText);
            rHead.Children.Add(new TextBlock { Text = "🔄 360° Directional Rotation & Window Screen-Fit", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC") });
            rts.Children.Add(rHead);

            UniformGridRow rr1 = new UniformGridRow(5);
            rr1.Add(MakeModernButton("↺ 90° Left (CCW)", "#0284C7", "#0369A1", async delegate { await ApplyRotationDeltaAsync(-1); }));
            rr1.Add(MakeModernButton("↻ 90° Right (CW)", "#0284C7", "#0369A1", async delegate { await ApplyRotationDeltaAsync(1); }));
            rr1.Add(MakeModernButton("🧭 Auto-Rotate: OFF", "#1E293B", "#334155", async delegate { await ToggleAutoRotateSensorAsync(); }));
            rr1.Add(MakeModernButton("📐 Max Screen-Fit", "#0F766E", "#115E59", delegate { SmartFitEmulatorWindowToScreen("MaxFit"); return Task.FromResult(0); }));
            rr1.Add(MakeModernButton("🪟 Split-Screen Dock", "#334155", "#475569", delegate { SmartFitEmulatorWindowToScreen("SplitDock"); return Task.FromResult(0); }));
            rts.Children.Add(rr1.Panel);

            UniformGridRow rr2 = new UniformGridRow(4);
            rr2.Panel.Margin = new Thickness(0, 8, 0, 0);
            rr2.Add(MakeModernButton("0° Standard", "#1E293B", "#334155", async delegate { await ApplyExactRotationAsync(0); }));
            rr2.Add(MakeModernButton("90° Right", "#1E293B", "#334155", async delegate { await ApplyExactRotationAsync(1); }));
            rr2.Add(MakeModernButton("180° Upside-Down", "#1E293B", "#334155", async delegate { await ApplyExactRotationAsync(2); }));
            rr2.Add(MakeModernButton("270° Left", "#1E293B", "#334155", async delegate { await ApplyExactRotationAsync(3); }));
            rts.Children.Add(rr2.Panel);
            rotCard.Child = rts;
            sp.Children.Add(rotCard);

            Border hwCard = MakeGlassCard(new Thickness(14));
            StackPanel hs = new StackPanel();
            hs.Children.Add(new TextBlock { Text = "🎮 Hardware Keys & Recording", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow r1 = new UniformGridRow(5);
            r1.Add(MakeModernButton("◀ Back", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(4); }));
            r1.Add(MakeModernButton("● Home", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(3); }));
            r1.Add(MakeModernButton("▢ Recents", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(187); }));
            r1.Add(MakeModernButton("🔒 Power", "#1E293B", "#334155", async delegate { await SendKeyEventAsync(26); }));
            r1.Add(MakeModernButton("📸 Snap (F11)", "#0F766E", "#115E59", async delegate { await CaptureScreenshotAsync(); }));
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

            Border textCard = MakeGlassCard(new Thickness(14));
            StackPanel ts = new StackPanel();
            ts.Children.Add(new TextBlock { Text = "⌨ PC-to-Phone Keyboard Relay & Auto-Wipe Clipboard Sync", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 6) });
            Grid tg = new Grid();
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _typeRelayBox = new TextBox { Background = BrushFromHex("#020617"), Foreground = BrushFromHex("#F8FAFC"), BorderBrush = BrushFromHex("#334155"), Padding = new Thickness(8, 6, 8, 6), FontSize = 12 };
            Button sendTxtBtn = MakeModernButton("Type Into Phone", "#0284C7", "#0369A1", async delegate { await SendTextToPhoneAsync(_typeRelayBox.Text); });
            sendTxtBtn.Margin = new Thickness(8, 0, 0, 0);
            Button pasteClipBtn = MakeModernButton("📋 Paste Clipboard", "#059669", "#047857", async delegate
            {
                if (Clipboard.ContainsText())
                {
                    await SendTextToPhoneAsync(Clipboard.GetText());
                    if (_autoWipeClipboard) ScheduleClipboardWipeAsync();
                }
                else AppendLog("PC Clipboard has no text.");
            });
            pasteClipBtn.Margin = new Thickness(6, 0, 0, 0);
            Grid.SetColumn(_typeRelayBox, 0); Grid.SetColumn(sendTxtBtn, 1); Grid.SetColumn(pasteClipBtn, 2);
            tg.Children.Add(_typeRelayBox); tg.Children.Add(sendTxtBtn); tg.Children.Add(pasteClipBtn);
            ts.Children.Add(tg);
            textCard.Child = ts;
            sp.Children.Add(textCard);

            Border gpsCard = MakeGlassCard(new Thickness(14));
            StackPanel gs = new StackPanel();
            gs.Children.Add(new TextBlock { Text = "📍 Virtual GPS Location & File Push", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            UniformGridRow gr = new UniformGridRow(5);
            _gpsLatBox = AddLabeledBox(gr, "Latitude", "22.5726");
            _gpsLonBox = AddLabeledBox(gr, "Longitude", "88.3639");
            gr.Add(MakeModernButton("📍 Set GPS Fix", "#0F766E", "#115E59", async delegate
            {
                string guardMsg;
                if (!AdbTargetHelper.GuardEmulatorOnlyCommand(_activeSerial, "GPS Mock (emu geo fix)", out guardMsg)) { AppendLog(guardMsg); return; }
                await RunProcessAsync(AdbExe, string.Format("-s {0} emu geo fix {1} {2}", _activeSerial, _gpsLonBox.Text.Trim(), _gpsLatBox.Text.Trim()));
                AppendLog(string.Format("Set GPS coordinates to Lat={0}, Lon={1}.", _gpsLatBox.Text.Trim(), _gpsLonBox.Text.Trim()));
            }));
            gr.Add(MakeModernButton("📁 Push File -> Phone", "#334155", "#475569", async delegate { await PushFileToPhoneAsync(); }));
            gr.Add(MakeModernButton("🔋 Toggle Charging", "#334155", "#475569", async delegate
            {
                string guardMsg;
                if (!AdbTargetHelper.GuardEmulatorOnlyCommand(_activeSerial, "Virtual AC Charger (emu power ac)", out guardMsg)) { AppendLog(guardMsg); return; }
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

            _appSearchBox = new TextBox { Background = BrushFromHex("#020617"), Foreground = BrushFromHex("#F8FAFC"), BorderBrush = BrushFromHex("#334155"), Padding = new Thickness(8, 6, 8, 6), FontSize = 12, ToolTip = "Filter installed packages..." };
            _appSearchBox.TextChanged += delegate { FilterAppsList(); };
            Button refBtn = MakeModernButton("↻ Refresh", "#334155", "#475569", async delegate { await RefreshAppsAsync(); });
            refBtn.Margin = new Thickness(8, 0, 6, 0);
            Button apkBtn = MakeModernButton("📦 Guarded Install APK", "#0284C7", "#0369A1", async delegate { await PickAndInstallApkAsync(); });
            Grid.SetColumn(_appSearchBox, 0); Grid.SetColumn(refBtn, 1); Grid.SetColumn(apkBtn, 2);
            top.Children.Add(_appSearchBox); top.Children.Add(refBtn); top.Children.Add(apkBtn);
            Grid.SetRow(top, 0); g.Children.Add(top);

            _appsList = new ListBox { Background = BrushFromHex("#020617"), Foreground = BrushFromHex("#E2E8F0"), BorderBrush = BrushFromHex("#1E293B"), FontSize = 12.5, Padding = new Thickness(4) };
            _appsList.MouseDoubleClick += async delegate { if (_appsList.SelectedItem != null) await OpenPackageAsync(_appsList.SelectedItem.ToString()); };
            Grid.SetRow(_appsList, 1); g.Children.Add(_appsList);

            UniformGridRow foot = new UniformGridRow(5);
            foot.Panel.Margin = new Thickness(0, 8, 0, 0);
            foot.Add(MakeModernButton("▶ Launch", "#2563EB", "#1D4ED8", async delegate { if (_appsList.SelectedItem != null) await OpenPackageAsync(_appsList.SelectedItem.ToString()); }));
            foot.Add(MakeModernButton("🤖 AI Map", "#7C3AED", "#6D28D9", async delegate
            {
                if (_appsList.SelectedItem != null)
                {
                    await OpenPackageAsync(_appsList.SelectedItem.ToString());
                    await Task.Delay(1500);
                    await RunAutoAiKeymapAsync();
                }
            }));
            foot.Add(MakeModernButton("🔒 Lockdown AppOps", "#B45309", "#92400E", async delegate
            {
                if (_appsList.SelectedItem != null) await LockdownPackagePrivacyAsync(_appsList.SelectedItem.ToString());
            }));
            foot.Add(MakeModernButton("🛑 Force Stop", "#475569", "#334155", async delegate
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
            Grid.SetRow(foot.Panel, 2); g.Children.Add(foot.Panel);
            card.Child = g;
            return card;
        }

        private UIElement BuildBoostAndCrashpadPage()
        {
            StackPanel sp = new StackPanel();
            Border c1 = MakeGlassCard(new Thickness(14));
            StackPanel s1 = new StackPanel();
            s1.Children.Add(new TextBlock { Text = "⚡ AI Performance Tuner, Intel HD 4400 & Crashpad Guardian", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 6) });
            s1.Children.Add(new TextBlock
            {
                Text = "Automatically profiles host RAM/CPU/GPU, fits the window cleanly, purges D:\\Android\\temp bugreports, and isolates ONLY D:\\Android\\Sdk crashpad handlers (never touching Google Drive / Gemini crashpad).",
                FontSize = 11.5,
                Foreground = BrushFromHex("#94A3B8"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            UniformGridRow r1 = new UniformGridRow(4);
            r1.Add(MakeModernButton("🧠 AI Auto-Tune & Fit", "#7C3AED", "#6D28D9", async delegate { await RunAiAutoTuneAsync(); }));
            r1.Add(MakeModernButton("🛡 Heal Crashpad", "#059669", "#047857", delegate { RunCrashpadHealNow(true, true); return Task.FromResult(0); }));
            r1.Add(MakeModernButton("⚡ 1-Click Turbo Boost", "#0284C7", "#0369A1", async delegate { await TurboBoostAsync(); }));
            r1.Add(MakeModernButton("🧹 Trim Storage (fstrim)", "#334155", "#475569", async delegate { await RunAdbShellLogAsync("sm fstrim", "Requested Android storage fstrim."); }));
            s1.Children.Add(r1.Panel);
            c1.Child = s1;
            sp.Children.Add(c1);

            Border cCrash = MakeGlassCard(new Thickness(14));
            StackPanel cs = new StackPanel();
            cs.Children.Add(new TextBlock { Text = "🩺 Crashpad Guardian Live Telemetry", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#34D399"), Margin = new Thickness(0, 0, 0, 6) });
            _crashpadSummaryText = new TextBlock { Text = "Checking crashpad_handler & temp dumps...", FontSize = 12, Foreground = BrushFromHex("#E2E8F0"), TextWrapping = TextWrapping.Wrap };
            cs.Children.Add(_crashpadSummaryText);
            cCrash.Child = cs;
            sp.Children.Add(cCrash);

            Border c2 = MakeGlassCard(new Thickness(14));
            StackPanel s2 = new StackPanel();
            s2.Children.Add(new TextBlock { Text = "📊 Engine & Storage Diagnostics", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 6) });
            s2.Children.Add(new TextBlock
            {
                Text = "• Renderer: Emulator v34.2.16.0 (-gpu host, Vulkan=off, GLDirectMem=off, -no-metrics)\n• Input Engine: 10-Slot QEMU Multi-Touch TCP (127.0.0.1:5554) + Smart IME Shield\n• Storage Safety: C:\\ protected (>40 GB free); all AVD/temp files strictly on D:\\Android",
                FontSize = 11.8,
                Foreground = BrushFromHex("#CBD5E1"),
                LineHeight = 20
            });
            c2.Child = s2;
            sp.Children.Add(c2);

            return WrapScroll(sp);
        }

        private UIElement BuildSecurityPage()
        {
            StackPanel sp = new StackPanel();

            Border hdrCard = MakeGlassCard(new Thickness(14));
            StackPanel hs = new StackPanel();
            DockPanel dp = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            _secScoreText = new TextBlock { Text = "Score: -- / 100", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#34D399"), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(_secScoreText, Dock.Right);
            dp.Children.Add(_secScoreText);
            dp.Children.Add(new TextBlock { Text = "🛡 Cyber-Immune Device & Host Security Fortress", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC") });
            hs.Children.Add(dp);

            UniformGridRow r1 = new UniformGridRow(4);
            r1.Add(MakeModernButton("🔍 Run 8-Point Audit", "#2563EB", "#1D4ED8", async delegate { await RunSecurityAuditUiAsync(); }));
            r1.Add(MakeModernButton("🛡 Scan APK (Safe)", "#7C3AED", "#6D28D9", delegate { ScanApkWithoutInstalling(); return Task.FromResult(0); }));
            r1.Add(MakeModernButton("🌐 Inspect Network TCP", "#0284C7", "#0369A1", async delegate { await InspectNetworkConnectionsAsync(); }));
            r1.Add(MakeModernButton("🚨 Panic Lock Now", "#991B1B", "#7F1D1D", async delegate { await TriggerPanicPrivacyLockAsync(); }));
            hs.Children.Add(r1.Panel);

            UniformGridRow r2 = new UniformGridRow(4);
            r2.Panel.Margin = new Thickness(0, 8, 0, 0);
            r2.Add(MakeModernButton("☁ Cloudflare Security DoT", "#059669", "#047857", async delegate
            {
                await RunAdbShellLogAsync("settings put global private_dns_mode hostname", "Enabled Strict Private DNS mode.");
                await RunAdbShellLogAsync("settings put global private_dns_specifier security.cloudflare-dns.com", "Configured Cloudflare Security DoT (security.cloudflare-dns.com).");
                await RunSecurityAuditUiAsync();
            }));
            r2.Add(MakeModernButton("🛡 Quad9 Threat-Block DoT", "#0F766E", "#115E59", async delegate
            {
                await RunAdbShellLogAsync("settings put global private_dns_mode hostname", "Enabled Strict Private DNS mode.");
                await RunAdbShellLogAsync("settings put global private_dns_specifier dns.quad9.net", "Configured Quad9 Threat-Block DoT (dns.quad9.net).");
                await RunSecurityAuditUiAsync();
            }));
            r2.Add(MakeModernButton("✈ Isolate Net (Kill-Switch)", "#B45309", "#92400E", async delegate
            {
                await RunAdbShellLogAsync("svc wifi disable; svc data disable", "Network Kill-Switch ACTIVE: Wi-Fi & Cellular disabled on device.");
            }));
            r2.Add(MakeModernButton("📶 Restore Network", "#334155", "#475569", async delegate
            {
                await RunAdbShellLogAsync("svc wifi enable; svc data enable", "Restored Wi-Fi & Cellular connectivity.");
            }));
            hs.Children.Add(r2.Panel);

            UniformGridRow r3 = new UniformGridRow(3);
            r3.Panel.Margin = new Thickness(0, 8, 0, 0);
            _btnClipAutoWipe = MakeModernButton("🧹 Clipboard 15s Auto-Wipe: ON", "#0F766E", "#115E59", delegate
            {
                _autoWipeClipboard = !_autoWipeClipboard;
                _btnClipAutoWipe.Content = _autoWipeClipboard ? "🧹 Clipboard 15s Auto-Wipe: ON" : "🧹 Clipboard 15s Auto-Wipe: OFF";
                _btnClipAutoWipe.Background = BrushFromHex(_autoWipeClipboard ? "#0F766E" : "#334155");
                return Task.FromResult(0);
            });
            r3.Add(_btnClipAutoWipe);
            r3.Add(MakeModernButton("🧼 Wipe Clipboards Now", "#475569", "#334155", async delegate { await WipeClipboardsNowAsync(); }));
            r3.Add(MakeModernButton("🔒 Enforce Play Verifier", "#0284C7", "#0369A1", async delegate
            {
                await RunAdbShellLogAsync("settings put global package_verifier_enable 1", "Enabled Play Package Verifier.");
                await RunSecurityAuditUiAsync();
            }));
            hs.Children.Add(r3.Panel);

            hdrCard.Child = hs;
            sp.Children.Add(hdrCard);

            Border repCard = MakeGlassCard(new Thickness(12));
            StackPanel rps = new StackPanel();
            rps.Children.Add(new TextBlock { Text = "📋 Live Security Audit / Network Sockets / APK Scan Output", FontSize = 12.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#38BDF8"), Margin = new Thickness(0, 0, 0, 6) });
            _secReportBox = new TextBox
            {
                IsReadOnly = true,
                Height = 200,
                Background = BrushFromHex("#020617"),
                Foreground = BrushFromHex("#E2E8F0"),
                BorderBrush = BrushFromHex("#1E293B"),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.2,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(8),
                Text = "Click 'Run 8-Point Audit', 'Inspect Network TCP', or 'Scan APK (Safe)' above."
            };
            rps.Children.Add(_secReportBox);
            repCard.Child = rps;
            sp.Children.Add(repCard);

            return WrapScroll(sp);
        }

        private UIElement BuildLegalPage()
        {
            StackPanel sp = new StackPanel();
            Border c = MakeGlassCard(new Thickness(16));
            StackPanel s = new StackPanel();
            s.Children.Add(new TextBlock { Text = "⚖ AetherDroid Studio v3.0 — Open-Source Ownership & Copyright Boundaries", FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = BrushFromHex("#F8FAFC"), Margin = new Thickness(0, 0, 0, 8) });
            s.Children.Add(new TextBlock
            {
                Text =
                "1. YOUR ORIGINAL CREATION (MIT License):\n" +
                "   You own full copyright to AetherDroid Studio (WPF Wrapper Hub, 1:1 Keymap Studio, AetherAI Sobel Engine, 360° Smart-Fit Rotation, Crashpad Guardian, Cyber Security Fortress, and Hugging Face Web Lab).\n\n" +
                "2. EXTERNAL COMPONENTS (EXCLUDED VIA .gitignore — NEVER BUNDLED):\n" +
                "   • Google Android SDK, Platform Tools (adb), Android Emulator binary, and Google Play Store system images (.img) belong to Google LLC / AOSP.\n" +
                "   • QEMU is licensed under GPLv2 as distributed inside Android SDK Emulator.\n\n" +
                "3. OPEN-SOURCE SHOWCASE REPOSITORIES:\n" +
                "   • GitHub: https://github.com/anupamsahoo4508/AetherDroid-Studio\n" +
                "   • Hugging Face Space: https://huggingface.co/spaces/DevAnupam2008/AetherDroid-Studio",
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
            for (int i = 0; i < _pages.Count; i++) _pages[i].Visibility = (i == idx) ? Visibility.Visible : Visibility.Collapsed;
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
            b.Padding = new Thickness(10, 8, 8, 8);
            b.Margin = new Thickness(0, 0, 0, 4);
            b.FontSize = 11.8;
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
                Padding = new Thickness(9, 7, 9, 7),
                FontSize = 11.6,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };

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
            string safe = AndroidSecurityAuditor.RedactSecrets(msg);
            string line = string.Format("[{0}] {1}", DateTime.Now.ToString("HH:mm:ss"), safe);
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(new Action(delegate { AppendLog(safe); }));
                return;
            }
            if (_logBox.Text.Length > 8000) _logBox.Text = _logBox.Text.Substring(_logBox.Text.Length - 4000);
            if (_logBox.Text.Length > 0) _logBox.AppendText(Environment.NewLine);
            _logBox.AppendText(line);
            _logBox.ScrollToEnd();
        }

        private void ApplyTemplateToActive(string templateId)
        {
            _activeBindings = KeymapStore.BuildGenreTemplate(templateId);
            KeymapStore.SaveProfile(_activeProfileName, _activeBindings);
            RefreshBindingsListUi();
            UpdateHudAndSidebar(true);
            AppendLog(string.Format("Applied [{0}] template ({1} controls) to profile [{2}].", templateId, _activeBindings.Count, _activeProfileName));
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
                    _bindingsList.Items.Add(string.Format("[{0}] SWIPE ({1:0.00},{2:0.00}) -> ({3:0.00},{4:0.00})", it.Label, it.NormX, it.NormY, it.X2, it.Y2));
                else if (it.Kind == "WASD")
                    _bindingsList.Items.Add(string.Format("[WASD] JOYSTICK center=({0:0.00},{1:0.00}) r={2:0.00}", it.NormX, it.NormY, it.NormRadius));
                else if (it.Kind == "AIM")
                    _bindingsList.Items.Add(string.Format("[{0}] FPS AIM zone=({1:0.00},{2:0.00}) sens={3:0.00}", it.Label, it.NormX, it.NormY, it.NormRadius));
                else
                    _bindingsList.Items.Add(string.Format("[{0}] {1} at ({2:0.00},{3:0.00})", it.Label, it.Kind, it.NormX, it.NormY));
            }
        }

        private void ToggleKeymapEnabled()
        {
            _keymapEnabled = !_keymapEnabled;
            _quickBindPending = false;
            ReleaseAllInputState();
            if (!_keymapEnabled) _aimLocked = false;
            if (_btnKeymapToggle != null)
            {
                _btnKeymapToggle.Content = _keymapEnabled ? "🟢 Keymap: ON (F12)" : "⚪ Keymap: OFF (F12)";
                _btnKeymapToggle.Background = BrushFromHex(_keymapEnabled ? "#059669" : "#475569");
            }
            UpdateAimButtonUi();
            UpdateHudAndSidebar(true);
            AppendLog(_keymapEnabled ? "Keymap ENABLED." : "Typing Mode ENABLED.");
        }

        private void ToggleAimLocked()
        {
            _aimLocked = !_aimLocked;
            if (_aimLocked) _keymapEnabled = true;
            else { _aimDown = false; _touchClient.TouchUp(1); }
            _lastMouseX = -1;
            _lastMouseY = -1;
            UpdateAimButtonUi();
            UpdateHudAndSidebar(true);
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
                Rect emuBounds = GetEmulatorClientBoundsScreenPx();

                if (!emuBounds.IsEmpty && emuBounds.Contains(ms.pt.X, ms.pt.Y))
                {
                    double nx = Math.Max(0.02, Math.Min(0.98, (ms.pt.X - emuBounds.Left) / Math.Max(1.0, emuBounds.Width)));
                    double ny = Math.Max(0.02, Math.Min(0.98, (ms.pt.Y - emuBounds.Top) / Math.Max(1.0, emuBounds.Height)));

                    // Zero-modal Alt+Click Instant Quick-Bind & Alt+RightClick Remove
                    bool altDown = (GetAsyncKeyState(0x12) & 0x8000) != 0;
                    if (altDown && msg == WM_LBUTTONDOWN)
                    {
                        _quickBindPending = true;
                        _quickBindNx = nx;
                        _quickBindNy = ny;
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            UpdateHudAndSidebar(true);
                            AppendLog(string.Format("Quick-Bind armed at ({0:0.00},{1:0.00}) — press ANY key!", nx, ny));
                        }));
                        return (IntPtr)1;
                    }
                    if (altDown && msg == WM_RBUTTONDOWN)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate { QuickDeleteBindingNear(nx, ny); }));
                        return (IntPtr)1;
                    }

                    // Live Flow Macro Recording capture
                    if (_isRecordingMacro && msg == WM_LBUTTONDOWN)
                    {
                        RecordMacroStep(true, 0, nx, ny);
                    }

                    // Smooth Laptop Mouse Wheel -> Safe Edge Touch Swipe (or Ctrl+Wheel -> 2-Finger Pinch Zoom)
                    if (msg == WM_MOUSEWHEEL)
                    {
                        if ((DateTime.UtcNow - _lastWheelSwipe).TotalMilliseconds > 80)
                        {
                            _lastWheelSwipe = DateTime.UtcNow;
                            int delta = (short)((ms.mouseData >> 16) & 0xffff);
                            bool ctrlDown = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                            if (ctrlDown)
                            {
                                _touchClient.EnqueuePinchZoom(nx, ny, delta > 0);
                            }
                            else
                            {
                                if (delta > 0) _touchClient.EnqueueSwipeNorm(4, 0.84, 0.36, 0.84, 0.64, 5, 10);
                                else _touchClient.EnqueueSwipeNorm(4, 0.84, 0.64, 0.84, 0.36, 5, 10);
                            }
                        }
                        return (IntPtr)1;
                    }
                }

                bool typingShield = _smartAutoTyping && _imeInputShown;
                if (_keymapEnabled && !typingShield && _aimLocked)
                {
                    KeymapItem aim = FindItemByKind("AIM");
                    KeymapItem fire = FindItemByKind("FIRE");

                    if (msg == WM_MOUSEMOVE && aim != null && !_warpingMouse && !emuBounds.IsEmpty)
                    {
                        int centerX = (int)(emuBounds.Left + emuBounds.Width / 2);
                        int centerY = (int)(emuBounds.Top + emuBounds.Height / 2);
                        if (ms.pt.X == centerX && ms.pt.Y == centerY)
                        {
                            _lastMouseX = centerX; _lastMouseY = centerY;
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
                                    _aimCurNx = aim.NormX; _aimCurNy = aim.NormY;
                                    _touchClient.TouchDown(1, _aimCurNx, _aimCurNy);
                                    _aimDown = true;
                                }
                                double nextNx = _aimCurNx + (dx * sens) / Math.Max(500.0, _guestWidth);
                                double nextNy = _aimCurNy + (dy * sens) / Math.Max(500.0, _guestHeight);
                                if (nextNx < 0.20 || nextNx > 0.88 || nextNy < 0.14 || nextNy > 0.86)
                                {
                                    _touchClient.TouchUp(1);
                                    _aimCurNx = aim.NormX; _aimCurNy = aim.NormY;
                                    _touchClient.TouchDown(1, _aimCurNx, _aimCurNy);
                                    nextNx = Math.Max(0.20, Math.Min(0.88, _aimCurNx + (dx * sens) / Math.Max(500.0, _guestWidth)));
                                    nextNy = Math.Max(0.14, Math.Min(0.86, _aimCurNy + (dy * sens) / Math.Max(500.0, _guestHeight)));
                                }
                                _aimCurNx = nextNx; _aimCurNy = nextNy;
                                _touchClient.TouchMove(1, _aimCurNx, _aimCurNy);
                            }
                        }
                        _warpingMouse = true;
                        SetCursorPos(centerX, centerY);
                        _lastMouseX = centerX; _lastMouseY = centerY;
                        _warpingMouse = false;
                        return (IntPtr)1;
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

        private void QuickDeleteBindingNear(double nx, double ny)
        {
            if (_activeBindings == null || _activeBindings.Count == 0) return;
            int bestIdx = -1;
            double bestDist = 0.08;
            for (int i = 0; i < _activeBindings.Count; i++)
            {
                double d = Math.Sqrt(Math.Pow(_activeBindings[i].NormX - nx, 2) + Math.Pow(_activeBindings[i].NormY - ny, 2));
                if (d < bestDist) { bestDist = d; bestIdx = i; }
            }
            if (bestIdx >= 0)
            {
                string removed = _activeBindings[bestIdx].Label;
                _activeBindings.RemoveAt(bestIdx);
                KeymapStore.SaveProfile(_activeProfileName, _activeBindings);
                RefreshBindingsListUi();
                UpdateHudAndSidebar(true);
                AppendLog("Quick-Removed [" + removed + "] via Alt+RightClick.");
            }
        }

        private void QuickCompleteBind(int vk)
        {
            _quickBindPending = false;
            if (vk == 0x1B) { UpdateHudAndSidebar(true); AppendLog("Quick-Bind cancelled."); return; }
            string lbl = KeymapStore.VkToLabel(vk);
            for (int i = _activeBindings.Count - 1; i >= 0; i--)
            {
                if (_activeBindings[i].Kind == "TAP" && _activeBindings[i].VkCode == vk) _activeBindings.RemoveAt(i);
            }
            _activeBindings.Add(new KeymapItem { Kind = "TAP", VkCode = vk, Label = lbl, NormX = _quickBindNx, NormY = _quickBindNy });
            KeymapStore.SaveProfile(_activeProfileName, _activeBindings);
            RefreshBindingsListUi();
            UpdateHudAndSidebar(true);
            AppendLog(string.Format("Quick-Bound [{0}] at ({1:0.00},{2:0.00}) & auto-saved!", lbl, _quickBindNx, _quickBindNy));
        }

        private KeymapItem FindItemByKind(string kind)
        {
            if (_activeBindings == null) return null;
            for (int i = 0; i < _activeBindings.Count; i++) { if (_activeBindings[i].Kind == kind) return _activeBindings[i]; }
            return null;
        }

        private KeymapItem FindItemByVk(int vk)
        {
            if (_activeBindings == null) return null;
            for (int i = 0; i < _activeBindings.Count; i++) { if (_activeBindings[i].VkCode == vk) return _activeBindings[i]; }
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
            if (nCode >= 0 && !_editorOpen)
            {
                int msg = wParam.ToInt32();
                bool isDown = (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN);
                bool isUp = (msg == WM_KEYUP || msg == WM_SYSKEYUP);
                if (isDown || isUp)
                {
                    KBDLLHOOKSTRUCT info = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    int vk = (int)info.vkCode;
                    bool ctrlDown = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                    bool shiftDown = (GetAsyncKeyState(0x10) & 0x8000) != 0;
                    bool altDown = (GetAsyncKeyState(0x12) & 0x8000) != 0;

                    // Global Panic Privacy Lock hotkey: Ctrl+Shift+L
                    if (isDown && ctrlDown && shiftDown && vk == 0x4C)
                    {
                        Dispatcher.BeginInvoke(new Action(async delegate { await TriggerPanicPrivacyLockAsync(); }));
                        return (IntPtr)1;
                    }

                    if (!IsEmulatorForeground()) return CallNextHookEx(_kbHookId, nCode, wParam, lParam);

                    // Instant Rotate Left / Right hotkeys inside Emulator: Ctrl+Alt+Left / Ctrl+Alt+Right
                    if (isDown && ctrlDown && altDown && (vk == 0x25 || vk == 0x27))
                    {
                        int delta = (vk == 0x25) ? -1 : 1;
                        Dispatcher.BeginInvoke(new Action(async delegate { await ApplyRotationDeltaAsync(delta); }));
                        return (IntPtr)1;
                    }

                    // Pending Alt+Click Quick-Bind capture
                    if (_quickBindPending && isDown && vk != 0x12 && vk != 0xA4 && vk != 0xA5 && vk != 0x7B)
                    {
                        int capVk = vk;
                        Dispatcher.BeginInvoke(new Action(delegate { QuickCompleteBind(capVk); }));
                        return (IntPtr)1;
                    }

                    if (vk == 0x7B) // F12 instant toggle (+ stops any running flow loop)
                    {
                        if (isDown && !_heldKeys.Contains(vk))
                        {
                            _heldKeys.Add(vk);
                            Dispatcher.BeginInvoke(new Action(delegate
                            {
                                if (_macroLoopRunning) ToggleMacroLoop(false);
                                else ToggleKeymapEnabled();
                            }));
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

                    bool typingShield = _smartAutoTyping && _imeInputShown;
                    if (_keymapEnabled && !typingShield)
                    {
                        if (_activeBindings != null && _activeBindings.Count > 0)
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
                                        if (_vkToSlot.TryGetValue(vk, out slot)) { _touchClient.TouchUp(slot); _vkToSlot.Remove(vk); }
                                    }
                                    return (IntPtr)1;
                                }
                                else if (it.Kind == "SWIPE")
                                {
                                    if (isDown && _heldKeys.Add(vk)) _touchClient.EnqueueSwipeNorm(4, it.NormX, it.NormY, it.X2, it.Y2, 6, 12);
                                    else if (isUp) _heldKeys.Remove(vk);
                                    return (IntPtr)1;
                                }
                                else if (it.Kind == "MACRO")
                                {
                                    if (isDown && _heldKeys.Add(vk)) _touchClient.EnqueueMacroNorm(5, ParseMacroNormPoints(it), 45);
                                    else if (isUp) _heldKeys.Remove(vk);
                                    return (IntPtr)1;
                                }
                                else if (it.Kind == "ZOOM")
                                {
                                    if (isDown && _heldKeys.Add(vk)) _touchClient.EnqueuePinchZoom(it.NormX, it.NormY, true);
                                    else if (isUp) _heldKeys.Remove(vk);
                                    return (IntPtr)1;
                                }
                            }
                        }

                        // Native Zero-Confusion Page Up / Page Down / Arrows / Home / End Scroll Engine
                        // Standard PC semantics: PgDn -> scroll down (finger drags bottom->top at safe edge x=0.84)
                        if (vk == 0x21 || vk == 0x22 || vk == 0x23 || vk == 0x24 || vk == 0x26 || vk == 0x28)
                        {
                            if (isDown && (DateTime.UtcNow - _lastPageKeySwipe).TotalMilliseconds > 110)
                            {
                                _lastPageKeySwipe = DateTime.UtcNow;
                                bool scrollDown = (vk == 0x22 || vk == 0x28 || vk == 0x23);
                                if (_invertPageScroll && (vk == 0x21 || vk == 0x22)) scrollDown = !scrollDown;

                                if (vk == 0x23 || vk == 0x24) // End / Home double glide
                                {
                                    double yA = scrollDown ? 0.80 : 0.20;
                                    double yB = scrollDown ? 0.20 : 0.80;
                                    _touchClient.EnqueueSwipeNorm(6, 0.84, yA, 0.84, yB, 6, 8);
                                    _touchClient.EnqueueSwipeNorm(6, 0.84, yA, 0.84, yB, 6, 8);
                                }
                                else if (vk == 0x26 || vk == 0x28) // Up/Down arrow gentle nudge
                                {
                                    _touchClient.EnqueueSwipeNorm(6, 0.84, scrollDown ? 0.62 : 0.38, 0.84, scrollDown ? 0.38 : 0.62, 6, 9);
                                }
                                else // PgDn / PgUp smooth page glide along safe right track
                                {
                                    _touchClient.EnqueueSwipeNorm(6, 0.84, scrollDown ? 0.76 : 0.24, 0.84, scrollDown ? 0.24 : 0.76, 8, 10);
                                }
                            }
                            return (IntPtr)1;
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
                if (_wasdActive) { _touchClient.TouchUp(0); _wasdActive = false; }
                return;
            }
            if (dx != 0 && dy != 0) { dx *= 0.7071; dy *= 0.7071; }
            if (!_wasdActive) { _touchClient.TouchDown(0, wasd.NormX, wasd.NormY); _wasdActive = true; }

            double r = wasd.NormRadius > 0.01 ? wasd.NormRadius : 0.11;
            double aspect = _guestHeight > 0 ? (double)Math.Min(_guestWidth, _guestHeight) : 540.0;
            double rx = (r * aspect) / Math.Max(1.0, _guestWidth);
            double ry = (r * aspect) / Math.Max(1.0, _guestHeight);
            _touchClient.TouchMove(0, Math.Max(0.01, Math.Min(0.99, wasd.NormX + dx * rx)), Math.Max(0.01, Math.Min(0.99, wasd.NormY + dy * ry)));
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

        private void UpdateHudAndSidebar() { UpdateHudAndSidebar(false); }

        private void UpdateHudAndSidebar(bool forceRedraw)
        {
            bool emuAlive = !string.IsNullOrEmpty(_activeSerial) && AdbTargetHelper.IsEmulatorSerial(_activeSerial);
            bool emuFg = emuAlive && !_editorOpen && IsEmulatorForeground();
            if (!emuFg)
            {
                if (_aimLocked) { _aimLocked = false; UpdateAimButtonUi(); }
                ReleaseAllInputState();
            }
            Rect r = emuAlive ? GetEmulatorClientBoundsDip() : Rect.Empty;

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
                string sig = BuildHeldSignature() + "|" + (_imeInputShown ? "1" : "0") + "|" + (_quickBindPending ? "Q" : "N");
                if (forceRedraw || sizeChanged || sig != _lastHeldSignature)
                {
                    _lastHeldSignature = sig;
                    _hudWindow.Redraw(_activeBindings, _keymapEnabled, _aimLocked, _smartAutoTyping && _imeInputShown, _quickBindPending, _quickBindNx, _quickBindNy, _activeProfileName, _heldKeys);
                }
            }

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
                double top = Math.Max(work.Top + 4, Math.Min(work.Bottom - _sideBarWindow.Height - 4, r.Top + 8));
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
            else if (cmd == "ROT_LEFT") await ApplyRotationDeltaAsync(-1);
            else if (cmd == "ROT_RIGHT") await ApplyRotationDeltaAsync(1);
            else if (cmd == "FIT_SCREEN") SmartFitEmulatorWindowToScreen("MaxFit");
            else if (cmd == "VOL_UP") await SendKeyEventAsync(24);
            else if (cmd == "VOL_DN") await SendKeyEventAsync(25);
            else if (cmd == "SNAP") await CaptureScreenshotAsync();
            else if (cmd == "BOOST") await TurboBoostAsync();
            else if (cmd == "PANIC") await TriggerPanicPrivacyLockAsync();
            else if (cmd == "BACK") await SendKeyEventAsync(4);
            else if (cmd == "HOME") await SendKeyEventAsync(3);
            else if (cmd == "RECENTS") await SendKeyEventAsync(187);
        }

        private async Task RunAutoAiKeymapAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial))
            {
                AppendLog("Connect a phone or launch the emulator first to run AetherAI Keymapping.");
                return;
            }
            AppendLog("🤖 Running AetherAI v3 Engine (Leaf UI Tree + 3x3 Sobel Vision)...");
            string serial = _activeSerial;
            int gw = _guestWidth;
            int gh = _guestHeight;
            AiKeymapResult res = await Task.Run(new Func<AiKeymapResult>(delegate
            {
                return AetherAiEngine.AnalyzeAndGenerate(AdbExe, serial, gw, gh);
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
            else AppendLog("AetherAI scan returned no bindings.");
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
                AppendLog("Emulator window not detected — opened preview 1:1 Visual Keymap Studio.");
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
                        return Task.Run(new Func<AiKeymapResult>(delegate { return AetherAiEngine.AnalyzeAndGenerate(AdbExe, ser, gw, gh); }));
                    };
                }

                KeymapEditorWindow editor = new KeymapEditorWindow(r, _activeBindings, _activeProfileName, aiCb);
                bool? res = editor.ShowDialog();
                if (res == true)
                {
                    _activeBindings = editor.ResultItems;
                    KeymapStore.SaveProfile(_activeProfileName, _activeBindings);
                    RefreshBindingsListUi();
                    AppendLog(string.Format("Saved {0} 1:1 keymap control(s) to [{1}].", _activeBindings.Count, _activeProfileName));
                }
            }
            finally
            {
                _editorOpen = false;
                UpdateHudAndSidebar(true);
            }
            await Task.FromResult(0);
        }

        // Macro Flow Automation & Smart Auto-Scroll Reader
        private void RecordMacroStep(bool isTap, int vk, double nx, double ny)
        {
            int deltaMs = (int)Math.Max(50, Math.Min(5000, (DateTime.UtcNow - _macroLastEventUtc).TotalMilliseconds));
            _macroLastEventUtc = DateTime.UtcNow;
            _recordedSteps.Add(new MacroStep { IsTap = isTap, VkCode = vk, Nx = nx, Ny = ny, DelayMs = deltaMs });
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (_macroStatusText != null)
                {
                    _macroStatusText.Text = string.Format("⏺ Recording Flow: {0} step(s) captured on Emulator...", _recordedSteps.Count);
                }
            }));
        }

        private void ToggleMacroRecording()
        {
            _isRecordingMacro = !_isRecordingMacro;
            if (_isRecordingMacro)
            {
                _recordedSteps.Clear();
                _macroLastEventUtc = DateTime.UtcNow;
                _btnRecordMacro.Content = "⏹ Stop Recording";
                _btnRecordMacro.Background = BrushFromHex("#475569");
                _macroStatusText.Text = "⏺ Recording LIVE — switch to Emulator and click your sequence!";
                AppendLog("Macro Flow Recording STARTED.");
            }
            else
            {
                _btnRecordMacro.Content = "⏺ Record Flow";
                _btnRecordMacro.Background = BrushFromHex("#DC2626");
                _macroStatusText.Text = string.Format("Captured {0} step(s) ready to Replay or Loop!", _recordedSteps.Count);
                AppendLog(string.Format("Macro Flow Recording stopped ({0} steps).", _recordedSteps.Count));
            }
        }

        private async Task ReplayMacroOnceAsync()
        {
            if (_recordedSteps.Count == 0) { AppendLog("Record a flow first!"); return; }
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect phone/emulator first."); return; }
            for (int i = 0; i < _recordedSteps.Count; i++)
            {
                MacroStep st = _recordedSteps[i];
                if (i > 0) await Task.Delay(Math.Min(3000, st.DelayMs));
                if (AdbTargetHelper.IsEmulatorSerial(_activeSerial)) _touchClient.EnqueueTapNorm(5, st.Nx, st.Ny);
                else await RunProcessAsync(AdbExe, string.Format("-s {0} shell input tap {1} {2}", _activeSerial, (int)(st.Nx * _guestWidth), (int)(st.Ny * _guestHeight)));
            }
            AppendLog(string.Format("Replayed {0}-step flow.", _recordedSteps.Count));
        }

        private void ToggleMacroLoop(bool enable)
        {
            if (enable && _recordedSteps.Count == 0) { AppendLog("Record a flow before starting Loop."); return; }
            _macroLoopRunning = enable;
            if (_macroLoopTimer != null) _macroLoopTimer.Stop();
            if (!enable)
            {
                AppendLog("Macro Flow Loop stopped.");
                if (_macroStatusText != null) _macroStatusText.Text = string.Format("Loop stopped ({0} steps saved).", _recordedSteps.Count);
                return;
            }
            int sec = 10;
            if (_macroLoopSecBox != null) int.TryParse(_macroLoopSecBox.Text, out sec);
            sec = Math.Max(2, Math.Min(300, sec));
            _macroLoopTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(sec) };
            _macroLoopTimer.Tick += async delegate { if (_macroLoopRunning) await ReplayMacroOnceAsync(); };
            _macroLoopTimer.Start();
            AppendLog(string.Format("🔁 Macro Flow Loop STARTED every {0}s (F12 stops).", sec));
        }

        private void ToggleAutoScrollReader()
        {
            _autoScrollReaderActive = !_autoScrollReaderActive;
            if (_autoScrollTimer != null) _autoScrollTimer.Stop();
            if (!_autoScrollReaderActive)
            {
                _btnAutoScrollReader.Content = "📜 Auto-Scroll: OFF";
                _btnAutoScrollReader.Background = BrushFromHex("#1E293B");
                AppendLog("Smart Auto-Scroll Reader stopped.");
                return;
            }
            int sec = 5;
            if (_autoScrollSecBox != null) int.TryParse(_autoScrollSecBox.Text, out sec);
            sec = Math.Max(2, Math.Min(60, sec));
            _btnAutoScrollReader.Content = string.Format("📜 Auto-Scroll: {0}s", sec);
            _btnAutoScrollReader.Background = BrushFromHex("#059669");
            _autoScrollTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(sec) };
            _autoScrollTimer.Tick += async delegate
            {
                if (!string.IsNullOrEmpty(_activeSerial))
                {
                    if (AdbTargetHelper.IsEmulatorSerial(_activeSerial))
                        _touchClient.EnqueueSwipeNorm(6, 0.84, 0.72, 0.84, 0.28, 8, 12);
                    else
                        await RunProcessAsync(AdbExe, string.Format("-s {0} shell input swipe {1} {2} {1} {3} 280", _activeSerial, (int)(_guestWidth * 0.84), (int)(_guestHeight * 0.72), (int)(_guestHeight * 0.28)));
                }
            };
            _autoScrollTimer.Start();
            AppendLog(string.Format("📜 Hands-Free Auto-Scroll Reader running every {0}s.", sec));
        }

        // Crashpad Guardian & AI Auto-Tune
        private void RunCrashpadHealNow(bool killOrphans, bool cleanArtifacts)
        {
            CrashpadHealthReport rep = CrashpadGuardian.InspectAndHeal(SdkDir, TempDir, AvdDir, killOrphans, cleanArtifacts);
            if (_crashpadSummaryText != null) _crashpadSummaryText.Text = rep.Summary;
            AppendLog(rep.Summary);
        }

        private async Task RunAiAutoTuneAsync()
        {
            MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
            double availMb = 1536;
            if (GlobalMemoryStatusEx(mem)) availMb = mem.ullAvailPhys / (1024.0 * 1024.0);
            int targetRam = availMb > 3600 ? 1792 : 1536;
            AppendLog(string.Format("🧠 AetherAI Optimizer: Detected {0} cores, {1:0} MB free RAM -> tuning host + guest...", Environment.ProcessorCount, availMb));

            RunCrashpadHealNow(true, true);
            await TurboBoostAsync();
            if (!string.IsNullOrEmpty(_activeSerial))
            {
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell settings put global window_animation_scale 0.5", _activeSerial));
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell settings put global transition_animation_scale 0.5", _activeSerial));
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell settings put global animator_duration_scale 0.5", _activeSerial));
            }
            SmartFitEmulatorWindowToScreen("MaxFit");
            AppendLog(string.Format("🧠 AI Auto-Tune complete (0.5x animations, AboveNormal QEMU priority, optimal RAM={0}MB, Max Screen-Fit applied).", targetRam));
        }

        // Security Fortress Actions
        private async Task RunSecurityAuditUiAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect phone or launch emulator first to run Security Audit."); return; }
            string ser = _activeSerial;
            SecurityAuditResult res = await Task.Run(new Func<SecurityAuditResult>(delegate
            {
                return AndroidSecurityAuditor.RunAudit(delegate(string args) { return RunProcessSync(AdbExe, args, 12000); }, ser);
            }));

            if (_secScoreText != null)
            {
                _secScoreText.Text = string.Format("Score: {0} / {1}", res.Score, res.MaxScore);
                _secScoreText.Foreground = BrushFromHex(res.Score >= 85 ? "#34D399" : (res.Score >= 65 ? "#FBBF24" : "#EF4444"));
            }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(res.Summary);
            sb.AppendLine(new string('-', 68));
            for (int i = 0; i < res.Checks.Count; i++)
            {
                SecurityCheckItem c = res.Checks[i];
                sb.AppendLine(string.Format("[{0,-4}] {1,-32} | {2}", c.Status, c.Name, c.Detail));
            }
            if (_secReportBox != null) _secReportBox.Text = sb.ToString();
            AppendLog("🛡 " + res.Summary);
        }

        private void ScanApkWithoutInstalling()
        {
            OpenFileDialog dlg = new OpenFileDialog { Filter = "Android Package (*.apk)|*.apk", Title = "Select APK for Pre-Install Security Scan" };
            if (dlg.ShowDialog() == true)
            {
                ApkScanResult scan = ApkSecurityScanner.ScanApk(dlg.FileName);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(scan.Summary);
                sb.AppendLine("SHA-256: " + scan.Sha256);
                sb.AppendLine("Critical Permissions: " + (scan.HighRiskPermissions.Count > 0 ? string.Join(", ", scan.HighRiskPermissions.ToArray()) : "None"));
                sb.AppendLine("Sensitive Permissions: " + (scan.SensitivePermissions.Count > 0 ? string.Join(", ", scan.SensitivePermissions.ToArray()) : "None"));
                if (_secReportBox != null) _secReportBox.Text = sb.ToString();
                AppendLog("🔍 " + scan.Summary);
                ApkSecurityGateWindow gate = new ApkSecurityGateWindow(scan);
                if (gate.ShowDialog() == true && !string.IsNullOrEmpty(_activeSerial))
                {
                    Dispatcher.BeginInvoke(new Action(async delegate { await InstallTrustedApkAsync(dlg.FileName); }));
                }
            }
        }

        private async Task InspectNetworkConnectionsAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect phone/emulator first."); return; }
            string rawTcp = await RunProcessAsync(AdbExe, string.Format("-s {0} shell \"cat /proc/net/tcp /proc/net/tcp6 2>/dev/null | head -n 60\"", _activeSerial));
            List<string> conns = AndroidSecurityAuditor.ParseProcNetTcp(rawTcp);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("🌐 Active IPv4 TCP Sockets on [{0}] ({1} shown):", _activeSerial, conns.Count));
            sb.AppendLine(new string('-', 60));
            for (int i = 0; i < conns.Count; i++) sb.AppendLine("  " + conns[i]);
            if (conns.Count == 0) sb.AppendLine("  No active remote IPv4 sockets detected.");
            if (_secReportBox != null) _secReportBox.Text = sb.ToString();
            AppendLog(string.Format("🌐 Inspected guest TCP sockets: {0} active connection(s).", conns.Count));
        }

        private async Task LockdownPackagePrivacyAsync(string pkg)
        {
            if (string.IsNullOrEmpty(_activeSerial) || string.IsNullOrEmpty(pkg)) return;
            string cmd = string.Format(
                "-s {0} shell \"cmd appops set {1} CAMERA ignore; cmd appops set {1} RECORD_AUDIO ignore; cmd appops set {1} SYSTEM_ALERT_WINDOW ignore; cmd appops set {1} RUN_IN_BACKGROUND ignore\"",
                _activeSerial, pkg);
            await RunProcessAsync(AdbExe, cmd);
            AppendLog("🔒 Applied Privacy Lockdown (Camera/Mic/Overlay/BG ignored) on " + pkg);
        }

        private void ScheduleClipboardWipeAsync()
        {
            Task.Run(new Action(delegate
            {
                Thread.Sleep(15000);
                Dispatcher.BeginInvoke(new Action(async delegate { await WipeClipboardsNowAsync(); }));
            }));
        }

        private async Task WipeClipboardsNowAsync()
        {
            try { Clipboard.Clear(); } catch { }
            if (!string.IsNullOrEmpty(_activeSerial))
            {
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell \"service call clipboard 2 i32 0 >/dev/null 2>&1\"", _activeSerial));
            }
            AppendLog("🧹 Cleared PC & Android clipboards for privacy.");
        }

        private async Task TriggerPanicPrivacyLockAsync()
        {
            ReleaseAllInputState();
            _aimLocked = false;
            UpdateAimButtonUi();
            if (!string.IsNullOrEmpty(_activeSerial))
            {
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell \"input keyevent 223; input keyevent 164\"", _activeSerial));
            }
            await WipeClipboardsNowAsync();
            IntPtr hwnd = FindEmulatorWindowHandle();
            if (hwnd != IntPtr.Zero) ShowWindow(hwnd, SW_MINIMIZE);
            AppendLog("🚨 PANIC PRIVACY LOCK ACTIVATED: Screen locked, audio muted, clipboard wiped, window minimized!");
        }

        // 360° Directional Rotation & Exact Math Screen-Fit
        private async Task ApplyRotationDeltaAsync(int deltaSteps)
        {
            int nextRot = (((_guestRotation + deltaSteps) % 4) + 4) % 4;
            await ApplyExactRotationAsync(nextRot, deltaSteps);
        }

        private Task ApplyExactRotationAsync(int targetRot)
        {
            int delta = ((targetRot - _guestRotation) % 4 + 4) % 4;
            return ApplyExactRotationAsync(targetRot, delta);
        }

        private async Task ApplyExactRotationAsync(int targetRot, int deltaSteps)
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect phone or launch emulator first."); return; }
            targetRot = ((targetRot % 4) + 4) % 4;

            if (AdbTargetHelper.IsEmulatorSerial(_activeSerial))
            {
                int cwSteps = ((deltaSteps % 4) + 4) % 4;
                if (cwSteps > 0)
                {
                    List<string> cmds = new List<string>();
                    for (int i = 0; i < cwSteps; i++) cmds.Add("rotate");
                    _touchClient.SendConsoleCommands(cmds.ToArray());
                }
            }
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell settings put system accelerometer_rotation 0", _activeSerial));
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell settings put system user_rotation {1}", _activeSerial, targetRot));
            _autoRotateSensor = false;
            await Task.Delay(260);
            await RefreshDisplayMetricsOnlyAsync(_activeSerial);
            SmartFitEmulatorWindowToScreen("MaxFit");
            AppendLog(string.Format("🔄 Rotated display to {0}° ({1}x{2}) & auto-fitted to screen.", targetRot * 90, _guestWidth, _guestHeight));
        }

        private async Task ToggleAutoRotateSensorAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) return;
            _autoRotateSensor = !_autoRotateSensor;
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell settings put system accelerometer_rotation {1}", _activeSerial, _autoRotateSensor ? 1 : 0));
            AppendLog(_autoRotateSensor ? "🧭 Enabled Android Auto-Rotate sensor." : "🧭 Locked manual 0/90/180/270° rotation.");
        }

        private async Task RefreshDisplayMetricsOnlyAsync(string serial)
        {
            string dispOut = await RunProcessAsync(AdbExe, string.Format("-s {0} shell dumpsys window displays", serial));
            Match dm = Regex.Match(dispOut, @"cur=(\d+)x(\d+)");
            if (dm.Success)
            {
                int cw, ch;
                if (int.TryParse(dm.Groups[1].Value, out cw) && int.TryParse(dm.Groups[2].Value, out ch) && cw > 100 && ch > 100)
                {
                    _guestWidth = cw;
                    _guestHeight = ch;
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
                    if (_rotationStatusText != null) _rotationStatusText.Text = string.Format("{0}° ({1}x{2})", deg, _guestWidth, _guestHeight);
                }
            }
        }

        private void SmartFitEmulatorWindowToScreen(string mode)
        {
            IntPtr hwnd = FindEmulatorWindowHandle();
            if (hwnd == IntPtr.Zero) return;

            Rect workDip = SystemParameters.WorkArea;
            PresentationSource src = PresentationSource.FromVisual(this);
            double sx = 1.0, sy = 1.0;
            if (src != null && src.CompositionTarget != null)
            {
                sx = src.CompositionTarget.TransformToDevice.M11;
                sy = src.CompositionTarget.TransformToDevice.M22;
            }
            int workLeft = (int)(workDip.Left * sx);
            int workTop = (int)(workDip.Top * sy);
            int workW = (int)(workDip.Width * sx);
            int workH = (int)(workDip.Height * sy);

            RECT wr, cr;
            int chromeW = 16, chromeH = 39;
            if (GetWindowRect(hwnd, out wr) && GetClientRect(hwnd, out cr) && (cr.Right - cr.Left) > 50)
            {
                chromeW = Math.Max(0, (wr.Right - wr.Left) - (cr.Right - cr.Left));
                chromeH = Math.Max(0, (wr.Bottom - wr.Top) - (cr.Bottom - cr.Top));
            }

            double aspect = (double)Math.Max(1, _guestWidth) / Math.Max(1, _guestHeight);
            int availW, availH, targetLeft;

            if (mode == "SplitDock")
            {
                double dockDipW = Math.Min(560, workDip.Width * 0.44);
                WindowState = WindowState.Normal;
                Left = workDip.Left + 4;
                Top = workDip.Top + 4;
                Width = dockDipW;
                Height = workDip.Height - 8;

                int startPx = workLeft + (int)(dockDipW * sx) + 10;
                availW = Math.Max(260, workW - (startPx - workLeft) - 72);
                availH = Math.Max(260, workH - 16 - chromeH);
                int cw = availW;
                int ch = (int)Math.Round(cw / aspect);
                if (ch > availH) { ch = availH; cw = (int)Math.Round(ch * aspect); }
                int finalW = cw + chromeW;
                int finalH = ch + chromeH;
                targetLeft = startPx + Math.Max(0, (availW - cw) / 2);
                int targetTop = workTop + Math.Max(4, (workH - finalH) / 2);
                ShowWindow(hwnd, SW_RESTORE);
                SetWindowPos(hwnd, IntPtr.Zero, targetLeft, targetTop, finalW, finalH, SWP_NOZORDER | SWP_SHOWWINDOW);
            }
            else
            {
                availW = Math.Max(260, workW - 76 - chromeW);
                availH = Math.Max(260, workH - 16 - chromeH);
                int cw = availW;
                int ch = (int)Math.Round(cw / aspect);
                if (ch > availH) { ch = availH; cw = (int)Math.Round(ch * aspect); }
                int finalW = cw + chromeW;
                int finalH = ch + chromeH;
                targetLeft = workLeft + Math.Max(4, (workW - 60 - finalW) / 2);
                int targetTop = workTop + Math.Max(4, (workH - finalH) / 2);
                ShowWindow(hwnd, SW_RESTORE);
                SetWindowPos(hwnd, IntPtr.Zero, targetLeft, targetTop, finalW, finalH, SWP_NOZORDER | SWP_SHOWWINDOW);
            }
            UpdateHudAndSidebar(true);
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

        private static string RunProcessSync(string exe, string args, int timeoutMs)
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
                using (Process p = Process.Start(psi))
                {
                    p.BeginErrorReadLine();
                    Task<string> outTask = p.StandardOutput.ReadToEndAsync();
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } return "TIMEOUT"; }
                    return outTask.Wait(1500) ? (outTask.Result ?? "") : "";
                }
            }
            catch (Exception ex) { return "ERROR: " + ex.Message; }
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
                        p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs ev) { if (ev.Data != null) lock (errSb) { errSb.AppendLine(ev.Data); } };
                        p.BeginErrorReadLine();
                        Task<string> outTask = p.StandardOutput.ReadToEndAsync();
                        if (!p.WaitForExit(30000)) { try { p.Kill(); } catch { } return "TIMEOUT"; }
                        string stdout = outTask.Wait(1500) ? (outTask.Result ?? "") : "";
                        string stderr; lock (errSb) { stderr = errSb.ToString(); }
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
                        if (!string.Equals(_adbTargetCombo.Items[i].ToString(), onlineEntries[i].Serial, StringComparison.OrdinalIgnoreCase)) { listChanged = true; break; }
                    }
                }
                if (listChanged)
                {
                    _adbTargetCombo.Items.Clear();
                    for (int i = 0; i < onlineEntries.Count; i++) _adbTargetCombo.Items.Add(onlineEntries[i].Serial);
                }
                if (!string.IsNullOrEmpty(activeSerial)) _adbTargetCombo.SelectedItem = activeSerial;
                else _adbTargetCombo.SelectedIndex = -1;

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
            string target; string err;
            if (!AdbTargetHelper.NormalizeWifiTarget(raw, out target, out err)) { AppendLog(err); return; }
            AppendLog("Connecting to Wi-Fi ADB phone at " + target + "...");
            string res = await RunProcessAsync(AdbExe, "connect " + target);
            string cleanRes = string.IsNullOrWhiteSpace(res) ? "No output" : res.Replace("\r", "").Replace("\n", " ");
            AppendLog("ADB Wi-Fi: " + cleanRes);
            if (cleanRes.IndexOf("connected to", StringComparison.OrdinalIgnoreCase) >= 0 || cleanRes.IndexOf("already connected", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _selectedTargetSerial = target;
                _cachedGles = null; _cachedModel = null; _lastFgPackage = "";
            }
            await RefreshTelemetryAsync();
        }

        private async Task DisconnectWifiPhoneAsync()
        {
            string raw = _wifiTargetBox != null ? _wifiTargetBox.Text : "";
            string target; string err;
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
            else { AppendLog("Enter a Wi-Fi IP:Port to disconnect."); return; }
            await RefreshTelemetryAsync();
        }

        private async Task RefreshTelemetryAsync()
        {
            if (_isPolling) { _refreshQueued = true; return; }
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
                    bool anyOffline = false; bool anyUnauthorized = false;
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
                            _cachedGles = null; _cachedModel = null; _lastFgPackage = "";
                            if (string.Equals(_selectedTargetSerial, requestedTarget, StringComparison.OrdinalIgnoreCase)) _selectedTargetSerial = serial;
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
                            if (_deviceBadge != null) _deviceBadge.Text = string.Format("📱 {0} ({1}x{2})", _cachedModel, _guestWidth, _guestHeight);
                        }
                        else if (newlyConnected && _deviceBadge != null)
                        {
                            DeviceProfile activeProf = null;
                            for (int i = 0; i < _devicePresets.Count; i++) { if (_devicePresets[i].Id == _activeDeviceId) { activeProf = _devicePresets[i]; break; } }
                            _deviceBadge.Text = activeProf != null
                                ? string.Format("{0} ({1}x{2})", activeProf.Name, _guestWidth, _guestHeight)
                                : string.Format("{0}x{1}", _guestWidth, _guestHeight);
                        }

                        if (string.IsNullOrEmpty(_cachedGles))
                        {
                            string sf = await RunProcessAsync(AdbExe, string.Format("-s {0} shell dumpsys SurfaceFlinger", serial));
                            string[] sfLines = sf.Split('\n');
                            for (int i = 0; i < sfLines.Length; i++) { if (sfLines[i].IndexOf("GLES:", StringComparison.OrdinalIgnoreCase) >= 0) { _cachedGles = sfLines[i].Trim(); break; } }
                            if (!string.IsNullOrEmpty(_cachedGles))
                            {
                                if (_cachedGles.IndexOf("SwiftShader", StringComparison.OrdinalIgnoreCase) >= 0) { _gpuBadge.Text = "SwiftShader (SW)"; _gpuBadge.Foreground = BrushFromHex("#F59E0B"); }
                                else if (_cachedGles.IndexOf("Intel(R) HD Graphics", StringComparison.OrdinalIgnoreCase) >= 0) { _gpuBadge.Text = "Intel HD 4400 (HW GL)"; _gpuBadge.Foreground = BrushFromHex("#34D399"); }
                                else { _gpuBadge.Text = _cachedGles.Length > 28 ? _cachedGles.Substring(0, 28) + "..." : _cachedGles; _gpuBadge.Foreground = BrushFromHex("#34D399"); }
                            }
                            else if (!isEmu) { _cachedGles = "Physical Phone GPU"; _gpuBadge.Text = "Physical Phone GPU"; _gpuBadge.Foreground = BrushFromHex("#38BDF8"); }
                        }

                        _pollCounter++;
                        if (newlyConnected || (_pollCounter % 2 == 0))
                        {
                            await RefreshDisplayMetricsOnlyAsync(serial);

                            if (_smartAutoTyping)
                            {
                                string imeTxt = await RunProcessAsync(AdbExe, string.Format("-s {0} shell \"dumpsys input_method | grep mInputShown\"", serial));
                                _imeInputShown = imeTxt.IndexOf("mInputShown=true", StringComparison.OrdinalIgnoreCase) >= 0;
                            }
                            else _imeInputShown = false;

                            string fgPkg = await Task.Run(new Func<string>(delegate { return AetherAiEngine.DetectForegroundPackage(AdbExe, serial); }));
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

                        if (newlyConnected && string.Equals(_selectedTargetSerial, serial, StringComparison.OrdinalIgnoreCase)) await RefreshAppsAsync();
                    }
                    else if (qemuRunning || anyOffline)
                    {
                        _touchClient.SetTarget(false, 0);
                        _activeSerial = null; _cachedGles = null; _cachedModel = null;
                        _statusDot.Fill = BrushFromHex("#F59E0B");
                        _statusText.Text = "Booting Android...";
                    }
                    else if (anyUnauthorized)
                    {
                        _touchClient.SetTarget(false, 0);
                        _activeSerial = null; _cachedGles = null; _cachedModel = null;
                        _statusDot.Fill = BrushFromHex("#F59E0B");
                        _statusText.Text = "Allow USB Debug on Phone";
                        _pkgBadge.Text = "Unauthorized";
                    }
                    else
                    {
                        _touchClient.SetTarget(false, 0);
                        _activeSerial = null; _cachedGles = null; _cachedModel = null;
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
            if (Process.GetProcessesByName("qemu-system-x86_64").Length > 0) { AppendLog("Emulator is already running."); return; }
            if (!File.Exists(EmuExe)) { AppendLog("Missing emulator.exe at " + EmuExe); return; }

            // Crashpad Guardian auto-heal before launch (clears orphan SDK crashpads & stale locks safely)
            RunCrashpadHealNow(true, true);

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
                psi.EnvironmentVariables["ANDROID_EMULATOR_WAIT_TIME_BEFORE_KILL"] = "2";
                Process.Start(psi);
            }));
            await RefreshTelemetryAsync();
        }

        private async Task TurboBoostAsync()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("qemu-system-x86_64");
                for (int i = 0; i < procs.Length; i++) procs[i].PriorityClass = ProcessPriorityClass.AboveNormal;
            }
            catch { }
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Host priority boosted."); return; }
            AppendLog("⚡ Turbo Boost: Killing background tasks & trimming guest cache...");
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell am kill-all", _activeSerial));
            string memOut = await RunProcessAsync(AdbExe, string.Format("-s {0} shell free -m", _activeSerial));
            string[] lines = memOut.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("Mem:", StringComparison.OrdinalIgnoreCase)) { AppendLog("Guest RAM: " + lines[i].Trim()); break; }
            }
        }

        private async Task SaveAndCloseAsync()
        {
            string guardMsg;
            if (!AdbTargetHelper.GuardEmulatorOnlyCommand(_activeSerial, "Save & Close (emu avd snapshot / emu kill)", out guardMsg)) { AppendLog(guardMsg); return; }
            AppendLog("Saving Quick Boot snapshot (default_boot)...");
            await RunProcessAsync(AdbExe, string.Format("-s {0} emu avd snapshot save default_boot", _activeSerial));
            AppendLog("Closing emulator cleanly...");
            await RunProcessAsync(AdbExe, string.Format("-s {0} emu kill", _activeSerial));
            await Task.Delay(1500);
            RunCrashpadHealNow(true, false);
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
                if (string.IsNullOrEmpty(q) || _allApps[i].IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) _appsList.Items.Add(_allApps[i]);
            }
        }

        private void ReadGuestSizeFromConfig(out int w, out int h)
        {
            w = 540; h = 960;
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
                            int v; if (int.TryParse(lines[i].Substring(eq + 1).Trim(), out v)) return v;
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
            _guestWidth = w; _guestHeight = h; _guestRotation = 0;
            for (int i = 0; i < _devicePresets.Count; i++)
            {
                if (_devicePresets[i].Width == w && _devicePresets[i].Height == h) { _activeDeviceId = _devicePresets[i].Id; break; }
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
            bool sameDims = (curW == prof.Width && curH == prof.Height);

            _activeDeviceId = prof.Id;
            bool physicalActive = !string.IsNullOrEmpty(_activeSerial) && !AdbTargetHelper.IsEmulatorSerial(_activeSerial);
            if (!physicalActive)
            {
                _guestWidth = prof.Width; _guestHeight = prof.Height; _guestRotation = 0;
                _touchClient.SetGuestRotation(0);
                if (_deviceBadge != null) _deviceBadge.Text = string.Format("{0} ({1}x{2})", prof.Name, prof.Width, prof.Height);
            }
            UpdateDeviceCardHighlights();
            try { File.WriteAllText(ModeFile, prof.Orientation == "portrait" ? "Phone" : "Tablet", Encoding.UTF8); } catch { }

            UpdateConfigIniForDevice(prof);
            WriteUserIniForDevice(prof);

            string emuSerial = null;
            for (int i = 0; i < _lastOnlineDevices.Count; i++) { if (_lastOnlineDevices[i].IsEmulator && _lastOnlineDevices[i].State == "device") { emuSerial = _lastOnlineDevices[i].Serial; break; } }
            bool wasEmuRunning = !string.IsNullOrEmpty(emuSerial) || Process.GetProcessesByName("qemu-system-x86_64").Length > 0;
            if (sameDims && wasEmuRunning && !string.IsNullOrEmpty(emuSerial))
            {
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell wm size reset", emuSerial));
                await RunProcessAsync(AdbExe, string.Format("-s {0} shell wm density {1}", emuSerial, prof.Dpi));
                SmartFitEmulatorWindowToScreen("MaxFit");
                AppendLog(string.Format("Applied {0} live & fitted to screen!", prof.Name));
                return;
            }

            if (wasEmuRunning)
            {
                AppendLog(string.Format("Applying {0} ({1}x{2}) — preserving userdata & restarting emulator...", prof.Name, prof.Width, prof.Height));
                string killTarget = !string.IsNullOrEmpty(emuSerial) ? emuSerial : "emulator-5554";
                await RunProcessAsync(AdbExe, string.Format("-s {0} emu kill", killTarget));
                for (int k = 0; k < 30; k++) { if (Process.GetProcessesByName("qemu-system-x86_64").Length == 0) break; await Task.Delay(500); }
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
            else AppendLog(string.Format("Configured profile [{0}] ({1}x{2}, {3}dpi) — click Launch Emulator.", prof.Name, prof.Width, prof.Height, prof.Dpi));
        }

        private void WriteUserIniForDevice(DeviceProfile prof)
        {
            int x = prof.Orientation == "portrait" ? 450 : 90;
            File.WriteAllText(EmulatorUserIni, string.Format("window.x = {0}\r\nwindow.y = 20\r\nwindow.scale = {1}\r\nresizable.config.id = -1\r\nposture = 0\r\n", x, prof.Scale), Encoding.UTF8);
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
                uint winPid; GetWindowThreadProcessId(hWnd, out winPid);
                if (pids.Contains(winPid))
                {
                    RECT rc; GetWindowRect(hWnd, out rc);
                    if (rc.Right - rc.Left < 180) return true;
                    StringBuilder sb = new StringBuilder(256);
                    GetWindowText(hWnd, sb, sb.Capacity);
                    string title = sb.ToString();
                    if (title.IndexOf("Android Emulator", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf(AvdName, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        found = hWnd;
                        return false;
                    }
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private async Task SendKeyEventAsync(int keyCode)
        {
            if (string.IsNullOrEmpty(_activeSerial)) return;
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell input keyevent {1}", _activeSerial, keyCode));
        }

        private async Task RunAdbShellLogAsync(string shellCmd, string okMsg)
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first."); return; }
            await RunProcessAsync(AdbExe, string.Format("-s {0} shell \"{1}\"", _activeSerial, shellCmd));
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
                        else if (c == '\\' || c == '"' || c == '\'' || c == '$' || c == '`' || c == '&' || c == '|' || c == ';' || c == '(' || c == ')' || c == '<' || c == '>' || c == '!' || c == '*' || c == '?' || c == '~' || c == '#')
                            sb.Append('\\').Append(c);
                        else if (c >= 32 && c <= 126) sb.Append(c);
                    }
                    if (sb.Length > 0) await RunProcessAsync(AdbExe, string.Format("-s {0} shell input text {1}", _activeSerial, sb.ToString()));
                }
                if (li < lines.Length - 1) await SendKeyEventAsync(66);
            }
            AppendLog("Sent text to Android focus field.");
        }

        private async Task ToggleScreenRecordAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first."); return; }
            if (!_isRecording)
            {
                _isRecording = true; _recordingSerial = _activeSerial;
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
                        psi.UseShellExecute = false; psi.CreateNoWindow = true;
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
                else AppendLog("Screen recording save failed: " + (string.IsNullOrWhiteSpace(pullRes) ? "No MP4 produced." : pullRes.Replace("\r", "").Replace("\n", " ")));
            }
        }

        private async Task PushFileToPhoneAsync()
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first."); return; }
            OpenFileDialog dlg = new OpenFileDialog { Title = "Select file to push to Android /sdcard/Download/" };
            if (dlg.ShowDialog() == true)
            {
                string fn = System.IO.Path.GetFileName(dlg.FileName);
                await RunProcessAsync(AdbExe, string.Format("-s {0} push \"{1}\" \"/sdcard/Download/{2}\"", _activeSerial, dlg.FileName, fn));
                AppendLog("Pushed to /sdcard/Download/" + fn);
            }
        }

        private async Task PickAndInstallApkAsync()
        {
            OpenFileDialog dlg = new OpenFileDialog { Filter = "Android Package (*.apk)|*.apk", Title = "Select an APK file to scan & install" };
            if (dlg.ShowDialog() == true) await InstallApkPathAsync(dlg.FileName);
        }

        private async Task InstallApkPathAsync(string apkPath)
        {
            if (string.IsNullOrEmpty(_activeSerial)) { AppendLog("Connect a phone or launch emulator first before installing an APK."); return; }
            ApkScanResult scan = ApkSecurityScanner.ScanApk(apkPath);
            AppendLog("🛡 " + scan.Summary);
            ApkSecurityGateWindow gate = new ApkSecurityGateWindow(scan);
            if (gate.ShowDialog() != true)
            {
                AppendLog("🛑 APK Install blocked by Security Gate: " + scan.FileName);
                return;
            }
            await InstallTrustedApkAsync(apkPath);
        }

        private async Task InstallTrustedApkAsync(string apkPath)
        {
            if (string.IsNullOrEmpty(_activeSerial)) return;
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
                    psi.UseShellExecute = false; psi.RedirectStandardOutput = true; psi.CreateNoWindow = true;
                    using (Process p = Process.Start(psi))
                    {
                        using (FileStream fs = new FileStream(outFile, FileMode.Create, FileAccess.Write)) { p.StandardOutput.BaseStream.CopyTo(fs); }
                        p.WaitForExit(15000);
                    }
                    return File.Exists(outFile) && new FileInfo(outFile).Length > 1000;
                }
                catch { return false; }
            }));
            if (ok) { AppendLog("Saved screenshot: " + outFile); Process.Start("explorer.exe", string.Format("/select,\"{0}\"", outFile)); }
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
