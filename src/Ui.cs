// Manzolo PE Shell - the windows: desktop, taskbar, Start menu, Run box, and Main.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ManzoloShell
{
    /// <summary>Colours, fonts and sizes in one place: the look can change without touching the logic.</summary>
    internal static class Theme
    {
        public const int BarHeight = 42;
        public static readonly Color Bar = Color.FromArgb(22, 26, 34);
        public static readonly Color BarHot = Color.FromArgb(52, 60, 76);
        public static readonly Color BarActive = Color.FromArgb(44, 98, 168);
        public static readonly Color Accent = Color.FromArgb(44, 98, 168);
        public static readonly Color MenuBack = Color.FromArgb(30, 34, 44);
        public static readonly Color MenuSide = Color.FromArgb(24, 28, 36);
        public static readonly Color Text = Color.White;
        public static readonly Color Dim = Color.FromArgb(175, 185, 200);
        // WinPE ships Segoe UI without its regular face (segoeui.ttf): asking for it gives the italic one.
        // Tahoma is there in both weights.
        public static readonly string Face = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "segoeui.ttf")) ? "Segoe UI" : "Tahoma";
        public static readonly Font Ui = new Font(Face, 9.5f);
        public static readonly Font UiBold = new Font(Face, 10.5f, FontStyle.Bold);
        public static readonly Font Big = new Font(Face, 26f, FontStyle.Bold);

        public static Button FlatButton(string text, Color back)
        {
            Button b = new Button();
            b.Text = text; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = BarHot; b.FlatAppearance.MouseDownBackColor = BarActive;
            b.BackColor = back; b.ForeColor = Text; b.Font = Ui; b.UseVisualStyleBackColor = false; b.TabStop = false;
            return b;
        }
    }

    /// <summary>The background: always the bottom window, with the icons of the items marked "desktop".</summary>
    internal sealed class DesktopForm : Form
    {
        private sealed class Cell { public Rectangle R; public Item It; }
        private readonly List<Cell> cells = new List<Cell>();
        private Cell selected;
        private Image wallpaper;

        public DesktopForm()
        {
            Text = Shell.Title + " desktop"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual; Bounds = Screen.PrimaryScreen.Bounds;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            try { string w = Shell.Resolve(Shell.Wallpaper); if (w != null) wallpaper = Image.FromFile(w); }
            catch (Exception e) { Shell.Log("wallpaper: " + e.Message); }
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_TOOLWINDOW; return cp; }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_WINDOWPOSCHANGING)
            {
                Native.WINDOWPOS wp = (Native.WINDOWPOS)Marshal.PtrToStructure(m.LParam, typeof(Native.WINDOWPOS));
                wp.hwndInsertAfter = Native.HWND_BOTTOM; wp.flags &= ~Native.SWP_NOZORDER;
                Marshal.StructureToPtr(wp, m.LParam, false);
            }
            base.WndProc(ref m);
        }

        public void SetItems(List<Item> items)
        {
            cells.Clear(); selected = null;
            int x = 18, y = 18, h = ClientSize.Height - Theme.BarHeight - 100;
            foreach (Item it in items)
            {
                if (!it.Desktop) continue;
                Cell c = new Cell(); c.It = it; c.R = new Rectangle(x, y, 96, 88);
                cells.Add(c);
                y += 96;
                if (y > h) { y = 18; x += 104; }
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (wallpaper != null) g.DrawImage(wallpaper, ClientRectangle);
            else using (LinearGradientBrush b = new LinearGradientBrush(ClientRectangle, Shell.Wall1, Shell.Wall2, 55f)) g.FillRectangle(b, ClientRectangle);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            SizeF ts = g.MeasureString(Shell.Title, Theme.Big);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
                g.DrawString(Shell.Title, Theme.Big, b, ClientSize.Width - ts.Width - 28, ClientSize.Height - Theme.BarHeight - ts.Height - 18);
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter;
                foreach (Cell c in cells)
                {
                    if (c == selected) using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillRectangle(b, c.R);
                    Image im = c.It.Img(32);
                    if (im != null) g.DrawImage(im, new Rectangle(c.R.X + 32, c.R.Y + 8, 32, 32));
                    RectangleF tr = new RectangleF(c.R.X + 2, c.R.Y + 46, c.R.Width - 4, 38);
                    g.DrawString(c.It.Name, Theme.Ui, Brushes.Black, new RectangleF(tr.X + 1, tr.Y + 1, tr.Width, tr.Height), sf);
                    g.DrawString(c.It.Name, Theme.Ui, Brushes.White, tr, sf);
                }
            }
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true;   // Alt+F4 on the desktop must not end the shell
            base.OnFormClosing(e);
        }
        private Cell Hit(Point p) { foreach (Cell c in cells) if (c.R.Contains(p)) return c; return null; }
        protected override void OnMouseDown(MouseEventArgs e) { selected = Hit(e.Location); Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            Cell c = Hit(e.Location);
            if (c != null) Shell.Launch(c.It);
            base.OnMouseDoubleClick(e);
        }
    }

    /// <summary>The bar at the bottom: Start, one button per open window, network address and clock.
    /// It never takes the focus, so a click on a window's button can tell which window was in front.</summary>
    internal sealed class TaskbarForm : Form
    {
        private readonly Button start;
        private readonly FlowLayoutPanel windows = new FlowLayoutPanel();
        private readonly Label clock = new Label(), net = new Label();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly Dictionary<IntPtr, Image> icons = new Dictionary<IntPtr, Image>();
        private string signature = "";
        private IntPtr lastFront = IntPtr.Zero;
        private int tick;
        public StartForm StartMenu;
        public IntPtr HiddenConsole = IntPtr.Zero;
        private readonly uint myPid = (uint)Process.GetCurrentProcess().Id;

        public TaskbarForm()
        {
            Text = Shell.Title + " taskbar"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; BackColor = Theme.Bar;
            Rectangle s = Screen.PrimaryScreen.Bounds;
            Bounds = new Rectangle(s.Left, s.Bottom - Theme.BarHeight, s.Width, Theme.BarHeight);

            start = Theme.FlatButton("  " + "Start", Theme.Accent);
            start.Font = Theme.UiBold; start.Size = new Size(96, Theme.BarHeight); start.Location = new Point(0, 0);
            start.Image = Shell.NamedIcon("start", 24); start.ImageAlign = ContentAlignment.MiddleLeft;
            start.TextImageRelation = TextImageRelation.ImageBeforeText;
            if (start.Image != null) start.Text = "Start";
            start.Click += delegate { ToggleStart(); };
            Controls.Add(start);

            clock.ForeColor = Theme.Text; clock.Font = Theme.Ui; clock.TextAlign = ContentAlignment.MiddleCenter;
            clock.Size = new Size(92, Theme.BarHeight); clock.Location = new Point(Width - 96, 0);
            net.ForeColor = Theme.Dim; net.Font = Theme.Ui; net.TextAlign = ContentAlignment.MiddleRight;
            net.Size = new Size(230, Theme.BarHeight); net.Location = new Point(Width - 96 - 234, 0);
            Controls.Add(clock); Controls.Add(net);

            windows.Location = new Point(104, 4); windows.Size = new Size(Width - 104 - 96 - 240, Theme.BarHeight - 8);
            windows.WrapContents = false; windows.BackColor = Theme.Bar;
            Controls.Add(windows);

            timer.Interval = 700; timer.Tick += delegate { Refresh_(); }; timer.Start();
            Refresh_();
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE; return cp; }
        }
        protected override bool ShowWithoutActivation { get { return true; } }

        public void ToggleStart()
        {
            if (StartMenu == null) return;
            if (StartMenu.Visible) StartMenu.Hide(); else StartMenu.Open();
        }

        private void Refresh_()
        {
            DateTime n = DateTime.Now;
            clock.Text = n.ToString("HH:mm") + "\n" + n.ToString("dd/MM/yyyy");
            if (tick++ % 7 == 0) net.Text = Shell.IpSummary();

            IntPtr front = Native.GetForegroundWindow();
            List<IntPtr> list = new List<IntPtr>(); List<string> titles = new List<string>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Native.IsWindowVisible(h) || h == HiddenConsole) return true;
                if (Native.GetWindow(h, Native.GW_OWNER) != IntPtr.Zero) return true;
                if ((Native.GetWindowLong(h, Native.GWL_EXSTYLE) & Native.WS_EX_TOOLWINDOW) != 0) return true;
                uint pid; Native.GetWindowThreadProcessId(h, out pid);
                if (pid == myPid) return true;
                int len = Native.GetWindowTextLength(h);
                if (len == 0) return true;
                StringBuilder sb = new StringBuilder(len + 2); Native.GetWindowText(h, sb, sb.Capacity);
                list.Add(h); titles.Add(sb.ToString());
                return true;
            }, IntPtr.Zero);
            // The bar never takes the focus, so "front" is still the window the user was in. If it is the desktop
            // (or nothing), no window is in front: a click on a button must bring it forward, not minimise it.
            lastFront = list.Contains(front) ? front : IntPtr.Zero;

            // Keep the order in which the windows appeared: EnumWindows gives them by depth, which changes at every click.
            List<IntPtr> ordered = new List<IntPtr>();
            foreach (Control c in windows.Controls) { IntPtr h = (IntPtr)c.Tag; if (list.Contains(h)) ordered.Add(h); }
            foreach (IntPtr h in list) if (!ordered.Contains(h)) ordered.Add(h);

            StringBuilder sig = new StringBuilder();
            foreach (IntPtr h in ordered) sig.Append(h).Append(':').Append(titles[list.IndexOf(h)]).Append('|');
            if (sig.ToString() != signature)
            {
                signature = sig.ToString();
                windows.SuspendLayout();
                List<Control> old = new List<Control>();
                foreach (Control c in windows.Controls) old.Add(c);
                windows.Controls.Clear();
                foreach (Control c in old) c.Dispose();   // Clear() alone leaks the buttons
                int w = ordered.Count == 0 ? 180 : Math.Max(60, Math.Min(190, (windows.Width - 4) / ordered.Count - 4));
                foreach (IntPtr h in ordered)
                {
                    Button b = Theme.FlatButton(titles[list.IndexOf(h)], Theme.BarHot);
                    b.Tag = h; b.Size = new Size(w, windows.Height - 2); b.Margin = new Padding(2, 0, 2, 0);
                    b.TextAlign = ContentAlignment.MiddleLeft; b.ImageAlign = ContentAlignment.MiddleLeft;
                    b.TextImageRelation = TextImageRelation.ImageBeforeText; b.AutoEllipsis = true;
                    b.Image = WindowIcon(h);
                    b.Click += WindowClick;
                    windows.Controls.Add(b);
                }
                windows.ResumeLayout();
                List<IntPtr> gone = new List<IntPtr>();
                foreach (IntPtr h in icons.Keys) if (!ordered.Contains(h)) gone.Add(h);
                foreach (IntPtr h in gone) { if (icons[h] != null) icons[h].Dispose(); icons.Remove(h); }
            }
            foreach (Control c in windows.Controls)
                c.BackColor = (IntPtr)c.Tag == lastFront && !Native.IsIconic(lastFront) ? Theme.BarActive : Theme.BarHot;
        }

        private void WindowClick(object sender, EventArgs e)
        {
            IntPtr h = (IntPtr)((Control)sender).Tag;
            if (Native.IsIconic(h)) { Native.ShowWindow(h, Native.SW_RESTORE); Native.SetForegroundWindow(h); }
            else if (h == lastFront) Native.ShowWindow(h, Native.SW_MINIMIZE);
            else Native.SetForegroundWindow(h);
            Refresh_();
        }

        private Image WindowIcon(IntPtr h)
        {
            Image im;
            if (icons.TryGetValue(h, out im)) return im;
            try
            {
                IntPtr r;
                Native.SendMessageTimeout(h, Native.WM_GETICON, new IntPtr(2), IntPtr.Zero, 2, 80, out r);
                if (r == IntPtr.Zero) Native.SendMessageTimeout(h, Native.WM_GETICON, IntPtr.Zero, IntPtr.Zero, 2, 80, out r);
                if (r == IntPtr.Zero) r = Native.GetClassLongPtr(h, Native.GCLP_HICONSM);
                if (r == IntPtr.Zero) r = Native.GetClassLongPtr(h, Native.GCLP_HICON);
                if (r != IntPtr.Zero) using (Icon ic = Icon.FromHandle(r)) using (Bitmap full = ic.ToBitmap()) im = new Bitmap(full, 16, 16);
            }
            catch { im = null; }
            icons[h] = im;
            return im;
        }
    }

    /// <summary>The Start menu: categories on the left, their programs on the right, power buttons below.</summary>
    internal sealed class StartForm : Form
    {
        private readonly ListBox cats = new ListBox();
        private readonly ListView progs = new ListView();
        private readonly ImageList images = new ImageList();
        private readonly DesktopForm desktop;
        private List<Item> items = new List<Item>();

        public StartForm(DesktopForm d)
        {
            desktop = d;
            Text = Shell.Title + " start"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; BackColor = Theme.MenuBack; Size = new Size(560, 520); KeyPreview = true;

            Label head = new Label();
            head.Text = Shell.Title; head.Font = Theme.UiBold; head.ForeColor = Theme.Text; head.BackColor = Theme.Accent;
            head.TextAlign = ContentAlignment.MiddleLeft; head.Padding = new Padding(12, 0, 0, 0);
            head.Bounds = new Rectangle(0, 0, Width, 40);
            Controls.Add(head);

            cats.Bounds = new Rectangle(0, 40, 200, Height - 40 - 52); cats.BorderStyle = BorderStyle.None;
            cats.BackColor = Theme.MenuSide; cats.ForeColor = Theme.Text; cats.Font = Theme.UiBold;
            cats.DrawMode = DrawMode.OwnerDrawFixed; cats.ItemHeight = 36; cats.IntegralHeight = false;
            cats.DrawItem += DrawCategory;
            cats.SelectedIndexChanged += delegate { ShowCategory(); };
            cats.MouseMove += delegate(object s, MouseEventArgs e)
            {
                int i = cats.IndexFromPoint(e.Location);
                if (i >= 0 && i != cats.SelectedIndex) cats.SelectedIndex = i;
            };
            Controls.Add(cats);

            images.ImageSize = new Size(24, 24); images.ColorDepth = ColorDepth.Depth32Bit;
            progs.Bounds = new Rectangle(204, 44, Width - 208, Height - 44 - 56); progs.BorderStyle = BorderStyle.None;
            progs.BackColor = Theme.MenuBack; progs.ForeColor = Theme.Text; progs.Font = Theme.Ui;
            progs.View = View.Details; progs.HeaderStyle = ColumnHeaderStyle.None; progs.FullRowSelect = true; progs.MultiSelect = false;
            progs.SmallImageList = images; progs.Activation = ItemActivation.OneClick; progs.HotTracking = false; progs.HideSelection = false;
            progs.Columns.Add("", progs.Width - 24);
            progs.ItemActivate += delegate { if (progs.SelectedItems.Count > 0) Pick((Item)progs.SelectedItems[0].Tag); };
            Controls.Add(progs);

            Panel bottom = new Panel();
            bottom.Bounds = new Rectangle(0, Height - 52, Width, 52); bottom.BackColor = Theme.MenuSide;
            Controls.Add(bottom);
            int x = 8;
            x = PowerButton(bottom, x, "run", Shell.L("Run...", "Esegui..."), Theme.BarHot, delegate { Hide(); RunForm.Open(); });
            x = PowerButton(bottom, x, "reboot", Shell.L("Reboot", "Riavvia"), Color.FromArgb(150, 92, 30), delegate { Power(Shell.RebootCmd, Shell.L("Reboot the computer?", "Riavviare il computer?")); });
            x = PowerButton(bottom, x, "shutdown", Shell.L("Shut down", "Spegni"), Color.FromArgb(160, 44, 44), delegate { Power(Shell.ShutdownCmd, Shell.L("Shut the computer down?", "Spegnere il computer?")); });
            PowerButton(bottom, x, "close", Shell.L("Close shell", "Chiudi shell"), Theme.BarHot, delegate
            {
                Hide();
                if (MessageBox.Show(Shell.L("Close the shell and go back to what started it?", "Chiudere la shell e tornare a chi l'ha avviata?"), Shell.Title,
                        MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) Application.Exit();
            });

            Deactivate += delegate { Hide(); };
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Hide(); };
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_TOOLWINDOW; return cp; }
        }

        private static int PowerButton(Panel p, int x, string icon, string text, Color c, EventHandler h)
        {
            Button b = Theme.FlatButton(text, c);
            b.Image = Shell.NamedIcon(icon, 16); b.TextImageRelation = TextImageRelation.ImageBeforeText;
            b.Bounds = new Rectangle(x, 9, 128, 34); b.Click += h; p.Controls.Add(b);
            return x + 136;
        }

        private void Power(string cmd, string question)
        {
            Hide();
            if (MessageBox.Show(question, Shell.Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) Shell.RunLine(cmd);
        }

        private void DrawCategory(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush b = new SolidBrush(sel ? Theme.Accent : Theme.MenuSide)) e.Graphics.FillRectangle(b, e.Bounds);
            string cat = (string)cats.Items[e.Index];
            Image im = Shell.CategoryIcon(cat, 24) ?? (cat == Shell.ScanCategory ? Shell.NamedIcon("usb", 24) : Shell.NamedIcon("tools", 24));
            int tx = e.Bounds.X + 14;
            if (im != null) { e.Graphics.DrawImage(im, new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 6, 24, 24)); tx = e.Bounds.X + 44; }
            TextRenderer.DrawText(e.Graphics, cat, Theme.Ui, new Rectangle(tx, e.Bounds.Y, e.Bounds.Right - tx - 22, e.Bounds.Height),
                Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, ">", Theme.Ui, new Rectangle(e.Bounds.Right - 20, e.Bounds.Y, 16, e.Bounds.Height), Theme.Dim, TextFormatFlags.VerticalCenter);
        }

        /// <summary>Looks at the drives again every time it opens: a stick plugged in later shows up.</summary>
        public void Open()
        {
            Reload();
            Rectangle s = Screen.PrimaryScreen.Bounds;
            int h = Math.Min(520, s.Height - Theme.BarHeight);   // 640x480 screens exist
            if (h != Height) { Height = h; LayoutParts(); }
            Location = new Point(s.Left, s.Bottom - Theme.BarHeight - Height);
            Show(); Activate(); cats.Focus();
        }

        private void LayoutParts()
        {
            cats.Height = Height - 40 - 52; progs.Height = Height - 44 - 56;
            foreach (Control c in Controls) if (c is Panel) c.Top = Height - 52;
        }

        public void Reload()
        {
            string keep = cats.SelectedItem as string;
            items = Shell.CurrentItems();
            desktop.SetItems(items);
            cats.BeginUpdate(); cats.Items.Clear();
            foreach (Item it in items) if (!cats.Items.Contains(it.Category)) cats.Items.Add(it.Category);
            cats.EndUpdate();
            if (cats.Items.Count > 0) cats.SelectedIndex = Math.Max(0, keep == null ? 0 : cats.Items.IndexOf(keep));
        }

        public Item ByWinKey(string key)
        {
            foreach (Item it in items) if (string.Equals(it.WinKey, key, StringComparison.OrdinalIgnoreCase)) return it;
            return null;
        }

        private void ShowCategory()
        {
            string cat = cats.SelectedItem as string;
            progs.BeginUpdate(); progs.Items.Clear(); images.Images.Clear();
            foreach (Item it in items)
            {
                if (it.Category != cat) continue;
                try { images.Images.Add(it.Img(24) ?? SystemIcons.Application.ToBitmap()); } catch { images.Images.Add(SystemIcons.Application); }
                ListViewItem li = new ListViewItem(it.Name, images.Images.Count - 1);
                li.Tag = it; li.ToolTipText = it.Resolved;
                progs.Items.Add(li);
            }
            progs.EndUpdate();
        }

        private void Pick(Item it) { Hide(); Shell.Launch(it); }
    }

    /// <summary>Win+R.</summary>
    internal sealed class RunForm : Form
    {
        private static RunForm current;
        /// <summary>One box only: a held Win+R must not open a pile of them.</summary>
        public static void Open()
        {
            if (current != null && !current.IsDisposed) { current.Activate(); return; }
            current = new RunForm(); current.Show();
        }
        private RunForm()
        {
            Text = Shell.L("Run", "Esegui"); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; ClientSize = new Size(420, 92); Font = Theme.Ui;
            Rectangle s = Screen.PrimaryScreen.Bounds;
            Location = new Point(s.Left + 12, s.Bottom - Theme.BarHeight - Height - 12);
            Label l = new Label(); l.Text = Shell.L("Program, folder or command:", "Programma, cartella o comando:"); l.Bounds = new Rectangle(12, 10, 396, 20);
            TextBox t = new TextBox(); t.Bounds = new Rectangle(12, 32, 396, 24);
            Button ok = new Button(); ok.Text = "OK"; ok.Bounds = new Rectangle(248, 60, 76, 26);
            Button no = new Button(); no.Text = Shell.L("Cancel", "Annulla"); no.Bounds = new Rectangle(332, 60, 76, 26);
            ok.Click += delegate { string line = t.Text; Close(); Shell.RunLine(line); };
            no.Click += delegate { Close(); };
            AcceptButton = ok; CancelButton = no;
            Controls.Add(l); Controls.Add(t); Controls.Add(ok); Controls.Add(no);
            Shown += delegate { Activate(); t.Focus(); };
        }
    }

    internal static class Program
    {
        private static Native.HookProc hookProc;    // kept alive: the hook holds only a native pointer
        private static IntPtr hook = IntPtr.Zero;
        private static bool winDown, winUsed;
        private static TaskbarForm bar;
        private static StartForm startMenu;

        [STAThread]
        private static int Main(string[] args)
        {
            bool first;
            using (Mutex one = new Mutex(true, "ManzoloShell.single", out first))
            {
                if (!first) return 2;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Shell.LoadConfig();
                if (args.Length > 0 && args[0] == "--check")
                {
                    // No windows: reads the configuration, looks for the items, writes what it found. For build checks.
                    int n = Shell.CurrentItems().Count;
                    Shell.Log("check: " + n + " of " + Shell.Configured.Count + " configured items found here");
                    return n > 0 ? 0 : 3;
                }
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Shell.Log("error: " + e.Exception); };

                IntPtr console = IntPtr.Zero;
                if (Shell.HideParentConsole && Native.AttachConsole(-1))
                {
                    console = Native.GetConsoleWindow(); Native.FreeConsole();
                    if (console != IntPtr.Zero) Native.ShowWindow(console, Native.SW_HIDE);
                }
                Rectangle scr = Screen.PrimaryScreen.Bounds;
                Native.RECT old = new Native.RECT(); old.Right = scr.Width; old.Bottom = scr.Height;
                Native.SystemParametersInfo(Native.SPI_GETWORKAREA, 0, ref old, 0);   // what to put back on exit
                Native.RECT area = new Native.RECT(); area.Right = scr.Width; area.Bottom = scr.Height - Theme.BarHeight;
                Native.MINIMIZEDMETRICS oldMm = new Native.MINIMIZEDMETRICS(); bool mmChanged = false;
                try
                {
                Native.SystemParametersInfo(Native.SPI_SETWORKAREA, 0, ref area, Native.SPIF_SENDCHANGE);
                // Without Explorer a minimised window becomes a stub at the bottom of the screen: hide it, the bar shows it.
                Native.MINIMIZEDMETRICS mm = new Native.MINIMIZEDMETRICS(); mm.cbSize = Marshal.SizeOf(typeof(Native.MINIMIZEDMETRICS));
                if (Native.SystemParametersInfo(Native.SPI_GETMINIMIZEDMETRICS, (uint)mm.cbSize, ref mm, 0))
                {
                    oldMm = mm; mm.iArrange |= 8;
                    mmChanged = Native.SystemParametersInfo(Native.SPI_SETMINIMIZEDMETRICS, (uint)mm.cbSize, ref mm, 0);
                }

                DesktopForm desk = new DesktopForm();
                startMenu = new StartForm(desk);
                bar = new TaskbarForm(); bar.StartMenu = startMenu; bar.HiddenConsole = console;
                desk.Show(); bar.Show();
                startMenu.Reload();
                hookProc = KeyHook;
                hook = Native.SetWindowsHookEx(13, hookProc, Native.GetModuleHandle(null), 0);
                Shell.Log("shell up, " + scr.Width + "x" + scr.Height + (hook == IntPtr.Zero ? ", no keyboard hook" : ""));

                Application.Run(desk);
                Shell.Log("shell closed");
                return 0;
                }
                catch (Exception e) { Shell.Log("fatal: " + e); return 1; }
                finally
                {
                    // Whatever happened, leave the machine as it was: hook off, work area back, console visible.
                    if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook);
                    Native.SystemParametersInfo(Native.SPI_SETWORKAREA, 0, ref old, Native.SPIF_SENDCHANGE);
                    if (mmChanged) Native.SystemParametersInfo(Native.SPI_SETMINIMIZEDMETRICS, (uint)oldMm.cbSize, ref oldMm, 0);
                    if (console != IntPtr.Zero) Native.ShowWindow(console, Native.SW_SHOW);
                }
            }
        }

        /// <summary>Windows key alone opens Start; Win+R the Run box; Win+letter the item that asked for it ("winKey").</summary>
        private static IntPtr KeyHook(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0)
            {
                Native.KBDLLHOOKSTRUCT k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                int msg = wParam.ToInt32();
                bool down = msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN;
                bool win = k.vkCode == 0x5B || k.vkCode == 0x5C;
                if (win && down) { if (!winDown) { winDown = true; winUsed = false; } }
                else if (win)
                {
                    winDown = false;
                    if (!winUsed) bar.BeginInvoke((MethodInvoker)delegate { bar.ToggleStart(); });
                }
                else if (winDown && down)
                {
                    winUsed = true;
                    string key = ((Keys)k.vkCode).ToString();
                    if (key == "R") { bar.BeginInvoke((MethodInvoker)delegate { RunForm.Open(); }); return new IntPtr(1); }
                    Item it = startMenu.ByWinKey(key);
                    if (it != null) { bar.BeginInvoke((MethodInvoker)delegate { Shell.Launch(it); }); return new IntPtr(1); }
                }
            }
            return Native.CallNextHookEx(hook, code, wParam, lParam);
        }
    }
}
