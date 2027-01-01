// Manzolo PE Shell - core: native calls, a tiny JSON reader, configuration, items and launching.
// C# 5 only: it must compile with the csc.exe that ships in every Windows (.NET Framework 4).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace ManzoloShell
{
    internal static class Native
    {
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPOS { public IntPtr hwnd, hwndInsertAfter; public int x, y, cx, cy; public uint flags; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MINIMIZEDMETRICS { public int cbSize, iWidth, iHorzGap, iVertGap, iArrange; }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT { public int vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }

        /// <summary>A mode of the screen, as EnumDisplaySettings and ChangeDisplaySettings want it (220 bytes).</summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        public const int WM_DISPLAYCHANGE = 0x7E, ENUM_CURRENT_SETTINGS = -1;
        public const int DM_BITSPERPEL = 0x40000, DM_PELSWIDTH = 0x80000, DM_PELSHEIGHT = 0x100000, DM_DISPLAYFREQUENCY = 0x400000;
        public const int GW_OWNER = 4, GWL_EXSTYLE = -20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
        public const int SW_HIDE = 0, SW_SHOW = 5, SW_MINIMIZE = 6, SW_RESTORE = 9;
        public const int WM_GETICON = 0x7F, WM_WINDOWPOSCHANGING = 0x46, WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104;
        public const int GCLP_HICON = -14, GCLP_HICONSM = -34;
        public const uint SPI_GETWORKAREA = 0x30, SPI_SETWORKAREA = 0x2F, SPI_GETMINIMIZEDMETRICS = 0x2B, SPI_SETMINIMIZEDMETRICS = 0x2C, SPIF_SENDCHANGE = 2;
        public const uint SWP_NOZORDER = 4;
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);

        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint action, uint param, ref RECT rect, uint winIni);
        [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint action, uint param, ref MINIMIZEDMETRICS mm, uint winIni);
        [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, int msg, IntPtr w, IntPtr l, uint flags, uint timeout, out IntPtr result);
        [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] public static extern IntPtr GetClassLongPtr(IntPtr h, int index);
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr mod, uint thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettings(string device, int mode, ref DEVMODE dm);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int ChangeDisplaySettings(ref DEVMODE dm, int flags);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("kernel32.dll")] public static extern bool AttachConsole(int pid);
        [DllImport("kernel32.dll")] public static extern bool FreeConsole();
        [DllImport("kernel32.dll")] public static extern IntPtr GetConsoleWindow();
    }

    /// <summary>A reader for the JSON we need: objects, arrays, strings, numbers, true/false/null.
    /// Hand written because System.Web.Extensions is not guaranteed in WinPE's .NET subset.</summary>
    internal sealed class Json
    {
        private readonly string s; private int i;
        private Json(string text) { s = text; }

        public static object Parse(string text)
        {
            Json j = new Json(text); j.Ws(); object v = j.Value(); j.Ws();
            if (j.i < j.s.Length) throw new FormatException("JSON: unexpected text at " + j.i);
            return v;
        }
        private void Ws()
        {
            while (i < s.Length)
            {
                if (char.IsWhiteSpace(s[i]) || s[i] == '\uFEFF') { i++; continue; }
                if (s[i] == '/' && i + 1 < s.Length && s[i + 1] == '/') { while (i < s.Length && s[i] != '\n') i++; continue; }   // line comments allowed
                break;
            }
        }
        private object Value()
        {
            if (i >= s.Length) throw new FormatException("JSON: unexpected end");
            char c = s[i];
            if (c == '{')
            {
                Dictionary<string, object> d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                i++; Ws();
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(); string k = Str(); Ws(); Expect(':'); Ws(); d[k] = Value(); Ws();
                    if (s[i] == ',') { i++; continue; }
                    Expect('}'); return d;
                }
            }
            if (c == '[')
            {
                List<object> l = new List<object>();
                i++; Ws();
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    Ws(); l.Add(Value()); Ws();
                    if (s[i] == ',') { i++; continue; }
                    Expect(']'); return l;
                }
            }
            if (c == '"') return Str();
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == st) throw new FormatException("JSON: unexpected '" + c + "' at " + i);
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }
        private void Expect(char c)
        {
            if (i >= s.Length || s[i] != c) throw new FormatException("JSON: expected '" + c + "' at " + i);
            i++;
        }
        private string Str()
        {
            Expect('"');
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                if (i >= s.Length) throw new FormatException("JSON: unterminated string");
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                    default: sb.Append(e); break;   // \" \\ \/
                }
            }
        }

        public static string S(Dictionary<string, object> d, string key, string def)
        {
            object v; return d != null && d.TryGetValue(key, out v) && v is string ? (string)v : def;
        }
        public static bool B(Dictionary<string, object> d, string key, bool def)
        {
            object v; return d != null && d.TryGetValue(key, out v) && v is bool ? (bool)v : def;
        }
        public static List<object> A(Dictionary<string, object> d, string key)
        {
            object v; return d != null && d.TryGetValue(key, out v) && v is List<object> ? (List<object>)v : new List<object>();
        }
    }

    internal sealed class Item
    {
        public string Name, Category, Path, Args, WinKey, IconName, Hint;
        public bool Desktop, Featured, NetworkHelp;
        public string Resolved;     // full path found on this machine, or null
        public Icon Icon;

        /// <summary>The picture at this size: the named icon of the set if the item asks for one, a script's
        /// default, otherwise the program's own icon.</summary>
        public Image Img(int size)
        {
            string name = IconName;
            if (name == null && Resolved != null && !Resolved.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = "script";
            Image im = Shell.NamedIcon(name, size);
            if (im != null) return im;
            try { if (Icon != null) return new Bitmap(Icon.ToBitmap(), size, size); } catch { }
            return Shell.NamedIcon("program", size);
        }
    }

    internal static class Shell
    {
        public static string Dir, Title = "Manzolo PE", Lang = "en", Version, Subtitle;
        public static string RebootCmd = "wpeutil.exe reboot", ShutdownCmd = "wpeutil.exe shutdown";
        public static string ScanCategory;
        public static bool HideParentConsole;
        public static Color Wall1 = Color.FromArgb(18, 52, 86), Wall2 = Color.FromArgb(40, 110, 150);
        public static string Wallpaper;
        public static readonly List<Item> Configured = new List<Item>();
        public static readonly List<string> ScanDirs = new List<string>();
        public static readonly Dictionary<string, string> CategoryIcons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Image> named = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        /// <summary>An icon of the set: icons\&lt;name&gt;-&lt;size&gt;.png next to the exe (sizes 16, 24, 32, 48). Null if missing.</summary>
        public static Image NamedIcon(string name, int size)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string key = name + "-" + size; Image im;
            if (named.TryGetValue(key, out im)) return im;
            try
            {
                string f = System.IO.Path.Combine(System.IO.Path.Combine(Dir, "icons"), key + ".png");
                if (File.Exists(f)) using (Image src = Image.FromFile(f)) im = new Bitmap(src);
            }
            catch (Exception e) { Log("icon " + key + ": " + e.Message); im = null; }
            named[key] = im;
            return im;
        }
        public static Image CategoryIcon(string category, int size)
        {
            string n; return CategoryIcons.TryGetValue(category ?? "", out n) ? NamedIcon(n, size) : null;
        }
        private static string logFile;
        private static readonly Dictionary<string, Icon> iconCache = new Dictionary<string, Icon>(StringComparer.OrdinalIgnoreCase);

        public static bool It { get { return Lang.StartsWith("it", StringComparison.OrdinalIgnoreCase); } }
        public static string L(string en, string it) { return It ? it : en; }

        public static void Log(string m)
        {
            try
            {
                if (logFile == null)
                {
                    logFile = System.IO.Path.Combine(Dir, "shell.log");
                    try { File.AppendAllText(logFile, ""); }
                    catch { logFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ManzoloShell.log"); }
                }
                File.AppendAllText(logFile, DateTime.Now.ToString("HH:mm:ss ") + m + Environment.NewLine);
            }
            catch { }
        }

        /// <summary>Reads shell.json next to the exe. Without it the shell still works, with what WinPE has.</summary>
        public static void LoadConfig()
        {
            Dir = System.IO.Path.GetDirectoryName(Application.ExecutablePath);
            string f = System.IO.Path.Combine(Dir, "shell.json");
            Dictionary<string, object> cfg = null;
            if (File.Exists(f))
            {
                try { cfg = Json.Parse(File.ReadAllText(f, Encoding.UTF8)) as Dictionary<string, object>; }
                catch (Exception e) { Log("shell.json: " + e.Message); MessageBox.Show("shell.json: " + e.Message, Title); }
            }
            if (cfg == null) { Defaults(); return; }
            Title = Json.S(cfg, "title", Title);
            Lang = Json.S(cfg, "language", Lang);
            Version = Json.S(cfg, "version", null);
            Subtitle = (It ? Json.S(cfg, "subtitle_it", null) : null) ?? Json.S(cfg, "subtitle", null);
            RebootCmd = Json.S(cfg, "reboot", RebootCmd);
            ShutdownCmd = Json.S(cfg, "shutdown", ShutdownCmd);
            HideParentConsole = Json.B(cfg, "hideParentConsole", false);
            Wallpaper = Json.S(cfg, "wallpaper", null);
            Wall1 = ParseColor(Json.S(cfg, "color1", null), Wall1);
            Wall2 = ParseColor(Json.S(cfg, "color2", null), Wall2);
            ScanCategory = Json.S(cfg, It ? "scanCategory_it" : "scanCategory", null) ?? Json.S(cfg, "scanCategory", L("On the drives", "Sui dischi"));
            foreach (object o in Json.A(cfg, "scan")) if (o is string) ScanDirs.Add((string)o);
            object ci;
            if (cfg.TryGetValue("categoryIcons", out ci) && ci is Dictionary<string, object>)
                foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)ci) if (kv.Value is string) CategoryIcons[kv.Key] = (string)kv.Value;
            foreach (object o in Json.A(cfg, "items"))
            {
                Dictionary<string, object> d = o as Dictionary<string, object>;
                if (d == null) continue;
                Item it = new Item();
                it.Name = (It ? Json.S(d, "name_it", null) : null) ?? Json.S(d, "name", "?");
                it.Category = (It ? Json.S(d, "category_it", null) : null) ?? Json.S(d, "category", L("Programs", "Programmi"));
                it.Path = Json.S(d, "path", "");
                it.Args = Json.S(d, "args", "");
                it.WinKey = Json.S(d, "winKey", null);
                it.IconName = Json.S(d, "icon", null);
                it.Desktop = Json.B(d, "desktop", false);
                it.Featured = Json.B(d, "featured", false);
                it.NetworkHelp = Json.B(d, "networkHelp", false);
                it.Hint = (It ? Json.S(d, "hint_it", null) : null) ?? Json.S(d, "hint", null);
                Configured.Add(it);
            }
            Log("config: " + Configured.Count + " items, scan " + string.Join(";", ScanDirs.ToArray()));
        }

        private static void Defaults()
        {
            string acc = L("Windows tools", "Strumenti di Windows");
            Add(L("Command prompt", "Prompt dei comandi"), acc, "cmd.exe", "", true, null);
            Add("PowerShell", acc, @"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe", "-NoExit -NoLogo", false, null);
            Add(L("Notepad", "Blocco note"), acc, "notepad.exe", "", true, null);
            Add(L("Registry editor", "Editor del registro"), acc, "regedit.exe", "", false, null);
            Add(L("Task manager", "Gestione attività"), acc, "taskmgr.exe", "", false, null);
            ScanCategory = L("On the drives", "Sui dischi");
        }
        private static void Add(string name, string cat, string path, string args, bool desktop, string key)
        {
            Item i = new Item(); i.Name = name; i.Category = cat; i.Path = path; i.Args = args; i.Desktop = desktop; i.WinKey = key;
            Configured.Add(i);
        }

        private static Color ParseColor(string hex, Color def)
        {
            if (string.IsNullOrEmpty(hex)) return def;
            try { return ColorTranslator.FromHtml(hex); } catch { return def; }
        }

        public static List<string> ReadyRoots()
        {
            List<string> r = new List<string>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try { if (d.IsReady) r.Add(d.RootDirectory.FullName); } catch { }
            }
            return r;
        }

        /// <summary>%SHELL% is the shell's folder; "?:\x" is looked for on every drive; a bare name in System32 and PATH.</summary>
        public static string Resolve(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string p = Environment.ExpandEnvironmentVariables(path.Replace("%SHELL%", Dir));
            try
            {
                if (p.StartsWith(@"?:\"))
                {
                    foreach (string root in ReadyRoots())
                    {
                        string c = root + p.Substring(3);
                        if (File.Exists(c)) return c;
                    }
                    return null;
                }
                if (System.IO.Path.IsPathRooted(p)) return File.Exists(p) ? p : null;
                List<string> dirs = new List<string>();
                dirs.Add(Environment.SystemDirectory);
                dirs.Add(Environment.GetEnvironmentVariable("SystemRoot") ?? @"C:\Windows");
                dirs.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'));
                foreach (string d in dirs)
                {
                    if (d.Trim().Length == 0) continue;
                    string c = System.IO.Path.Combine(d.Trim(), p);
                    if (File.Exists(c)) return c;
                }
            }
            catch (Exception e) { Log("resolve " + path + ": " + e.Message); }
            return null;
        }

        /// <summary>The items that exist right now: the configured ones found on this machine, then the
        /// programs dropped in a scan folder of any drive (name.exe|cmd|bat, or a folder with one main exe).</summary>
        public static List<Item> CurrentItems()
        {
            List<Item> res = new List<Item>();
            Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (Item it in Configured)
            {
                it.Resolved = Resolve(it.Path);
                if (it.Resolved == null) continue;
                it.Icon = IconFor(it.Resolved);
                res.Add(it); seen[it.Resolved] = true;
            }
            SortedDictionary<string, string> found = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string root in ReadyRoots())
            {
                foreach (string rel in ScanDirs)
                {
                    string dir = System.IO.Path.Combine(root, rel.TrimStart('\\'));
                    try
                    {
                        if (!Directory.Exists(dir)) continue;
                        foreach (string f in Directory.GetFiles(dir))
                            if (IsProgram(f)) found[Unique(found, System.IO.Path.GetFileNameWithoutExtension(f), root)] = f;
                        foreach (string sub in Directory.GetDirectories(dir))
                        {
                            string name = System.IO.Path.GetFileName(sub), main = null; int n = 0;
                            foreach (string f in Directory.GetFiles(sub))
                            {
                                if (!IsProgram(f)) continue;
                                n++;
                                if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(f), name, StringComparison.OrdinalIgnoreCase)) { main = f; n = 1; break; }
                                main = f;
                            }
                            if (main != null && n == 1) found[Unique(found, name, root)] = main;
                        }
                    }
                    catch (Exception e) { Log("scan " + dir + ": " + e.Message); }
                }
            }
            foreach (KeyValuePair<string, string> kv in found)
            {
                if (seen.ContainsKey(kv.Value)) continue;
                Item it = new Item(); it.Name = kv.Key; it.Category = ScanCategory; it.Path = kv.Value; it.Args = ""; it.Resolved = kv.Value;
                it.Icon = IconFor(kv.Value);
                res.Add(it);
            }
            return res;
        }
        /// <summary>The same tool name on two drives: the second one says which drive it is on.</summary>
        private static string Unique(SortedDictionary<string, string> found, string name, string root)
        {
            return found.ContainsKey(name) ? name + " (" + root.TrimEnd('\\') + ")" : name;
        }
        /// <summary>What a list of items is made of, to tell if a new look at the drives changed anything.</summary>
        public static string Signature(List<Item> items)
        {
            StringBuilder sb = new StringBuilder();
            foreach (Item it in items) sb.Append(it.Category).Append('|').Append(it.Name).Append('|').Append(it.Resolved).Append('\n');
            return sb.ToString();
        }
        private static bool IsProgram(string f)
        {
            string e = System.IO.Path.GetExtension(f).ToLowerInvariant();
            return e == ".exe" || e == ".cmd" || e == ".bat";
        }

        public static Icon IconFor(string file)
        {
            Icon ic;
            lock (iconCache) { if (iconCache.TryGetValue(file, out ic)) return ic; }
            try
            {
                string src = file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? file : System.IO.Path.Combine(Environment.SystemDirectory, "cmd.exe");
                ic = Icon.ExtractAssociatedIcon(src);
            }
            catch { ic = null; }
            if (ic == null) ic = SystemIcons.Application;
            lock (iconCache) { iconCache[file] = ic; }   // the drives are looked at from a background thread too
            return ic;
        }

        public static void Launch(Item it)
        {
            if (it == null) return;
            Start(it.Resolved ?? Resolve(it.Path) ?? it.Path, it.Args);
        }

        public static void Start(string file, string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(file, args ?? "");
                psi.UseShellExecute = true;
                if (System.IO.Path.IsPathRooted(file)) psi.WorkingDirectory = System.IO.Path.GetDirectoryName(file);
                Process.Start(psi);
                Log("start " + file);   // never the arguments: a Run line can carry a password or a recovery key
            }
            catch (Exception e)
            {
                Log("start " + file + " failed: " + e.Message);
                MessageBox.Show(file + "\n" + e.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Runs a command line typed by the user or taken from the configuration ("file args").</summary>
        public static void RunLine(string line)
        {
            line = (line ?? "").Trim();
            if (line.Length == 0) return;
            string file = line, args = "";
            if (line[0] == '"')
            {
                int q = line.IndexOf('"', 1);
                if (q > 0) { file = line.Substring(1, q - 1); args = line.Substring(q + 1).Trim(); }
            }
            else if (!File.Exists(line) && !Directory.Exists(line))
            {
                int sp = line.IndexOf(' ');
                if (sp > 0) { file = line.Substring(0, sp); args = line.Substring(sp + 1).Trim(); }
            }
            Start(Resolve(file) ?? file, args);
        }

        public static string IpSummary()
        {
            try
            {
                List<string> ips = new List<string>();
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (UnicastIPAddressInformation a in ni.GetIPProperties().UnicastAddresses)
                    {
                        string ip = a.Address.ToString();
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork && !ip.StartsWith("169.254.")) ips.Add(ip);
                    }
                }
                return ips.Count > 0 ? string.Join(" ", ips.ToArray()) : L("no network", "senza rete");
            }
            catch { return ""; }
        }
    }
}
