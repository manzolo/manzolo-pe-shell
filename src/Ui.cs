// Manzolo PE Shell - the windows: desktop, taskbar, Start menu, network panel, Run box, and Main.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ManzoloShell
{
    /// <summary>All visual tokens and drawing primitives. Surfaces are opaque: WinPE has no DWM.</summary>
    internal static class Theme
    {
        public static readonly Color Ink = Color.FromArgb(24, 44, 64);
        public static readonly Color Deep = Color.FromArgb(20, 37, 55);
        public static readonly Color Mint = Color.FromArgb(131, 228, 196);
        public static readonly Color Amber = Color.FromArgb(255, 213, 138);
        public static readonly Color Coral = Color.FromArgb(255, 181, 167);
        public static readonly Color Text = Color.FromArgb(244, 248, 252);
        public static readonly Color Dim = Color.FromArgb(179, 196, 210);
        public static readonly Color Faint = Color.FromArgb(122, 143, 160);
        public static readonly Color Transparent = Color.Transparent;
        public static readonly Color Bar = Deep;
        public static readonly Color Surface = Color.FromArgb(32, 55, 77);
        public static readonly Color Hot = Color.FromArgb(38, 62, 85);
        public static readonly Color Pressed = Color.FromArgb(44, 78, 92);
        public static readonly Color Selected = Color.FromArgb(38, 72, 82);
        public static readonly Color MenuBack = Ink;
        public static readonly Color MenuSide = Color.FromArgb(21, 40, 58);
        public static readonly Color Line = Color.FromArgb(50, 72, 92);
        public static readonly Color ScrollThumb = Color.FromArgb(92, 116, 132);
        public static readonly Color Input = Color.FromArgb(16, 31, 46);
        public static readonly Color AmberFill = Color.FromArgb(56, 56, 52);
        public static readonly Color DesktopTint = Color.FromArgb(34, Ink);
        public static readonly Color Pattern = Color.FromArgb(9, Text);

        public const int Radius = 6, WindowRadius = 8, BarHeight = 64, Gap = 8;
        public const int MenuWidth = 800, MenuHeight = 584, MenuHeader = 72, MenuFooter = 62;
        public const int CategoryWidth = 220, CatRow = 42, Row = 32, FeaturedRow = 58, IconSize = 24;
        public const int ScrollWidth = 6, ScrollMinThumb = 28;
        public const int StartWidth = 64, NetWidth = 164, ClockWidth = 104, PeekWidth = 16, TaskWidth = 272, TaskMinWidth = 160, MoreWidth = 52;
        public const int DesktopCellWidth = 126, DesktopCellHeight = 122, DesktopIconSize = 32, DesktopTile = 48, DesktopMargin = 20;
        public const int RunWidth = 464, RunHeight = 230, NetPanelWidth = 304, NetPanelHeight = 236, PatternStep = 48;
        // WinPE's Segoe UI may have only italic/bold faces; Tahoma has both regular and bold.
        public static readonly string Face = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "segoeui.ttf")) ? "Segoe UI" : "Tahoma";
        public static readonly Font Ui = new Font(Face, 10.5f);
        public static readonly Font UiBold = new Font(Face, 10.5f, FontStyle.Bold);
        public static readonly Font Mid = new Font(Face, 9.75f);
        public static readonly Font MidBold = new Font(Face, 9.75f, FontStyle.Bold);
        public static readonly Font Small = new Font(Face, 8.25f);
        public static readonly Font SmallBold = new Font(Face, 8.25f, FontStyle.Bold);
        public static readonly Font Heading = new Font(Face, 13f, FontStyle.Bold);
        public static readonly Font Title = new Font(Face, 16f, FontStyle.Bold);
        public static readonly Font Clock = new Font(Face, 12.5f, FontStyle.Bold);
        public const TextFormatFlags TextFlags = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
        public static void FillRound(Graphics g, Rectangle r, int radius, Color color)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius)) using (SolidBrush b = new SolidBrush(color)) g.FillPath(b, p);
        }
        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color color) { StrokeRound(g, r, radius, color, 1f); }
        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color color, float width)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius)) using (Pen pen = new Pen(color, width)) g.DrawPath(pen, p);
        }
        public static void Fill(Graphics g, Rectangle r, Color color)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (SolidBrush b = new SolidBrush(color)) g.FillRectangle(b, r);
        }
        public static void HLine(Graphics g, int x1, int x2, int y) { using (Pen p = new Pen(Line)) g.DrawLine(p, x1, y, x2, y); }
        public static void RoundWindow(Form f)
        {
            Region old = f.Region;
            Rectangle r = f.ClientRectangle; r.Width++; r.Height++;
            using (GraphicsPath p = Round(r, WindowRadius)) f.Region = new Region(p);
            if (old != null) old.Dispose();
        }
        public static void WindowFrame(Graphics g, Rectangle r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            r.Width--; r.Height--;
            StrokeRound(g, r, WindowRadius, Line);
        }
        public static void TextLine(Graphics g, string text, Font font, Rectangle r, Color color)
        {
            if (r.Width > 0 && r.Height > 0) TextRenderer.DrawText(g, text, font, r, color, TextFlags);
        }
        public static void TextRight(Graphics g, string text, Font font, Rectangle r, Color color)
        {
            if (r.Width > 0 && r.Height > 0) TextRenderer.DrawText(g, text, font, r, color, TextFlags | TextFormatFlags.Right);
        }
        public static int TextWidth(string text, Font font)
        {
            return TextRenderer.MeasureText(text, font, new Size(4000, 100), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
        }
        /// <summary>A key cap ("Win+R"): returns its width, so text can follow it.</summary>
        public static int Pill(Graphics g, string text, int x, int y, Color back)
        {
            int w = TextWidth(text, Small) + 14;
            Rectangle r = new Rectangle(x, y, w, 20);
            FillRound(g, r, 4, back); StrokeRound(g, r, 4, Line);
            TextRenderer.DrawText(g, text, Small, r, Dim, TextFlags | TextFormatFlags.HorizontalCenter);
            return w;
        }
        /// <summary>The mark on its plate, as in the header of Start and on the desktop card.</summary>
        public static void Mark(Graphics g, int x, int y, int size)
        {
            Image mark = Shell.NamedIcon("start", 32) ?? Shell.NamedIcon("start", 24);
            if (mark != null) g.DrawImage(mark, new Rectangle(x + (size - 32) / 2, y + (size - 32) / 2, 32, 32));
        }
        // Views own these copies. Item.Img allocates executable bitmaps; never call it from paint.
        // Named PNGs and Item.Icon are borrowed from Shell and must not be disposed by a view.
        public static Image CopyItemIcon(Item item, int size)
        {
            string name = item.IconName;
            if (name == null && item.Resolved != null && !item.Resolved.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = "script";
            Image named = Shell.NamedIcon(name, size) ?? Shell.NamedIcon(name, 32) ?? Shell.NamedIcon(name, 48);   // the set has 16, 24, 32, 48
            if (named != null) return named.Width == size ? new Bitmap(named, size, size) : Scale(named, size);
            try
            {
                if (item.Icon != null) using (Bitmap full = item.Icon.ToBitmap()) return Scale(full, size);
            }
            catch { }
            named = Shell.NamedIcon("program", size);
            if (named != null) return new Bitmap(named, size, size);
            using (Bitmap full = SystemIcons.Application.ToBitmap()) return Scale(full, size);
        }
        public static Bitmap Scale(Image src, int size)
        {
            Bitmap b = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, new Rectangle(0, 0, size, size));
            }
            return b;
        }
    }

    /// <summary>What the network looks like now: asked every few seconds by the bar, shown by the bar and by the panel.</summary>
    internal sealed class NetInfo
    {
        public string Ip = "", Kind = "", Adapter = "";
        public bool Online, Wired;
        public static NetInfo Read()
        {
            NetInfo n = new NetInfo(); bool anyUp = false;
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    anyUp = true;
                    foreach (UnicastIPAddressInformation a in ni.GetIPProperties().UnicastAddresses)
                    {
                        string ip = a.Address.ToString();
                        if (a.Address.AddressFamily != AddressFamily.InterNetwork || ip.StartsWith("169.254.")) continue;
                        n.Ip = ip; n.Online = true; n.Adapter = ni.Description;
                        n.Wired = ni.NetworkInterfaceType != NetworkInterfaceType.Wireless80211;
                        break;
                    }
                    if (n.Online) break;
                }
            }
            catch { }
            if (n.Online) n.Kind = n.Wired ? Shell.L("Wired network", "Rete cablata") : "Wi-Fi";
            else n.Kind = anyUp ? Shell.L("No address yet", "Nessun indirizzo") : Shell.L("No network", "Nessuna rete");
            return n;
        }
        public string Key { get { return Ip + "|" + Kind; } }
    }

    /// <summary>Native button semantics (including AcceptButton), with a wholly painted surface. No outline:
    /// the shape appears on hover, a keyboard focus has an inner line.</summary>
    internal sealed class ShellButton : Button
    {
        private bool hot, pressed, active;
        public Color AccentColor = Theme.Mint;
        public bool AlignLeft, Ghost;   // Ghost: no shape until the mouse is over it
        public string KeyCap;           // a key cap drawn at the right ("Win+R")
        public bool Active
        {
            get { return active; }
            set { if (active != value) { active = value; Invalidate(); } }
        }
        public ShellButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
            BackColor = Theme.Transparent; ForeColor = Theme.Text; Font = Theme.Ui;
            UseVisualStyleBackColor = false; AutoEllipsis = true;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            // Outside the rounded shape: what is behind. Without this WinPE (no composition) leaves black corners.
            Color behind = Theme.Bar;
            for (Control c = Parent; c != null; c = c.Parent) if (c.BackColor.A == 255) { behind = c.BackColor; break; }
            g.Clear(behind);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (!Ghost || pressed || hot || active) Theme.FillRound(g, r, Theme.Radius, pressed ? Theme.Pressed : hot ? Theme.Hot : active ? Theme.Selected : Theme.Surface);
            int iw = Image == null ? 0 : Image.Width;
            int tw = Theme.TextWidth(Text, Font) + 8;
            int capW = KeyCap == null ? 0 : Theme.TextWidth(KeyCap, Theme.Small) + 14 + 12;
            int x = AlignLeft ? 12 : Math.Max(8, (Width - capW - tw - (iw == 0 ? 0 : iw + Theme.Gap)) / 2);
            if (Text.Length == 0 && iw > 0) x = (Width - iw) / 2;
            if (Image != null)
            {
                g.DrawImage(Image, new Rectangle(x, (Height - Image.Height) / 2, iw, Image.Height));
                x += iw + Theme.Gap;
            }
            Theme.TextLine(g, Text, Font, new Rectangle(x, 0, Width - x - 6 - capW, Height - 1), Enabled ? ForeColor : Theme.Faint);
            if (KeyCap != null) Theme.Pill(g, KeyCap, Width - capW, (Height - 20) / 2, Theme.Transparent);
            if (Focused && ShowFocusCues) Theme.StrokeRound(g, new Rectangle(2, 2, Width - 5, Height - 5), Theme.Radius - 1, AccentColor, 2f);
        }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnMouseCaptureChanged(EventArgs e) { pressed = false; Invalidate(); base.OnMouseCaptureChanged(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { pressed = true; Invalidate(); } base.OnKeyDown(e); }
        protected override void OnKeyUp(KeyEventArgs e) { pressed = false; Invalidate(); base.OnKeyUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { pressed = false; Invalidate(); base.OnLostFocus(e); }
    }

    /// <summary>A window on the bar: icon, title, and its state in words. Active: filled, with a long line.
    /// Open: a short line. Minimised: dimmed. Never takes the focus.</summary>
    internal sealed class TaskButton : Control
    {
        public const int Active = 0, Open = 1, Minimised = 2, More = 3;
        private bool hot, pressed;
        private int state = Open;
        public Image Icon;
        public IntPtr Window;
        public int State
        {
            get { return state; }
            set { if (state != value) { state = value; Invalidate(); } }
        }
        public TaskButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Theme.Bar; TabStop = false;
        }
        public static string StateText(int s)
        {
            return s == Active ? Shell.L("Active", "Attiva") : s == Minimised ? Shell.L("Minimised", "Ridotta a icona") : Shell.L("Open", "Aperta");
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(Theme.Bar); g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (pressed) Theme.FillRound(g, r, Theme.Radius, Theme.Pressed);
            else if (state == Active || hot) Theme.FillRound(g, r, Theme.Radius, state == Active && !hot ? Theme.Surface : Theme.Hot);
            if (state == More)
            {
                TextRenderer.DrawText(g, Text, Theme.MidBold, ClientRectangle, Theme.Text, Theme.TextFlags | TextFormatFlags.HorizontalCenter);
                return;
            }
            int x = 12;
            if (Icon != null) { g.DrawImage(Icon, new Rectangle(x, (Height - 24) / 2 - 2, 24, 24)); }
            x += 24 + 10;
            Theme.TextLine(g, Text, Theme.Mid, new Rectangle(x, 6, Width - x - 8, 20), state == Minimised ? Theme.Dim : Theme.Text);
            Theme.TextLine(g, StateText(state), Theme.Small, new Rectangle(x, 25, Width - x - 8, 16), state == Active ? Theme.Mint : Theme.Faint);
            g.SmoothingMode = SmoothingMode.None;
            if (state == Active) Theme.Fill(g, new Rectangle(12, Height - 4, Width - 24, 3), Theme.Mint);
            else Theme.Fill(g, new Rectangle(14, Height - 4, 18, 3), state == Minimised ? Theme.Faint : Theme.Dim);
        }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
    }

    /// <summary>Painted rows with wheel, scrollbar and keyboard navigation. A row can be "featured"
    /// (taller, amber, with a second line) and can carry a secondary text at the right.</summary>
    internal sealed class MenuList : Control
    {
        internal sealed class Entry
        {
            public string Text, Sub;
            public Image Image;
            public Item Item;
            public object Tag;
            public bool OwnImage, Featured;
        }
        public readonly List<Entry> Entries = new List<Entry>();
        private readonly ToolTip tip = new ToolTip();
        private int selected = -1, hot = -1, first, dragOffset, mouseRow = -1;
        private bool scrolling;
        public bool SelectOnHover, Rail;   // Rail: the category list (a mark at the left of the selected row)
        public int RowHeight = Theme.Row;
        public string EmptyText = "";
        public event EventHandler SelectionChanged;
        public event EventHandler ItemActivated;
        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                int next = value >= 0 && value < Entries.Count ? value : -1;
                if (selected == next) return;
                selected = next; EnsureVisible(); Invalidate();
                if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
            }
        }
        public Entry SelectedEntry { get { return selected >= 0 && selected < Entries.Count ? Entries[selected] : null; } }
        public MenuList()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Font = Theme.Ui; ForeColor = Theme.Text; BackColor = Theme.MenuBack; TabStop = true;
        }
        private int H(int i) { return Entries[i].Featured ? Theme.FeaturedRow + 10 : RowHeight; }
        /// <summary>How many rows are wholly visible starting at this one.</summary>
        private int Fit(int from)
        {
            int y = 0, n = 0;
            for (int i = from; i < Entries.Count; i++) { y += H(i); if (y > Height) break; n++; }
            return Math.Max(1, n);
        }
        private int MaxFirst
        {
            get
            {
                int y = 0, i = Entries.Count;
                while (i > 0 && y + H(i - 1) <= Height) { i--; y += H(i); }
                return Math.Min(i, Math.Max(0, Entries.Count - 1));
            }
        }
        private bool HasScroll { get { return MaxFirst > 0; } }
        private int RowWidth { get { return Width - (HasScroll ? Theme.ScrollWidth + Theme.Gap : 0); } }
        private Rectangle ScrollTrack { get { return new Rectangle(Width - Theme.ScrollWidth - 2, 2, Theme.ScrollWidth, Math.Max(1, Height - 4)); } }
        private Rectangle ScrollThumb
        {
            get
            {
                Rectangle track = ScrollTrack;
                int height = Math.Min(track.Height, Math.Max(Theme.ScrollMinThumb, track.Height * Fit(first) / Math.Max(1, Entries.Count)));
                int y = track.Top + (track.Height - height) * first / Math.Max(1, MaxFirst);
                return new Rectangle(track.Left, y, track.Width, height);
            }
        }
        private void SetFirst(int value)
        {
            int next = Math.Max(0, Math.Min(MaxFirst, value));
            if (first == next) return;
            first = next; hot = -1; tip.SetToolTip(this, ""); Invalidate();
        }
        public void ClearEntries()
        {
            foreach (Entry entry in Entries) if (entry.OwnImage && entry.Image != null) entry.Image.Dispose();
            Entries.Clear(); selected = -1; hot = -1; first = 0; mouseRow = -1;
            scrolling = false; Capture = false;
            tip.SetToolTip(this, ""); Invalidate();
        }
        public void UpdateEntries() { first = 0; Invalidate(); }
        /// <summary>Selects without telling anyone: for a list that is refilled while the user types.</summary>
        public void SelectQuietly(int index) { selected = index >= 0 && index < Entries.Count ? index : -1; EnsureVisible(); Invalidate(); }
        private void EnsureVisible()
        {
            if (selected < 0) return;
            if (selected < first) SetFirst(selected);
            else while (selected >= first + Fit(first) && first < MaxFirst) SetFirst(first + 1);
        }
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Entries != null) SetFirst(first);
        }
        private Rectangle RowRect(int index)
        {
            int y = 0;
            for (int i = first; i < index; i++) y += H(i);
            return new Rectangle(0, y, RowWidth, H(index));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
            int width = RowWidth, y = 0;
            if (Entries.Count == 0) Theme.TextLine(g, EmptyText, Theme.Ui, new Rectangle(12, 8, width - 24, RowHeight), Theme.Dim);
            for (int i = first; i < Entries.Count && y < Height; i++)
            {
                Entry entry = Entries[i]; int h = H(i);
                bool sel = i == selected, over = i == hot;
                if (entry.Featured)
                {
                    Rectangle f = new Rectangle(0, y, width - 1, Theme.FeaturedRow);
                    Theme.FillRound(g, f, Theme.Radius, over || sel ? Color.FromArgb(70, 68, 58) : Theme.AmberFill);
                    Theme.FillRound(g, new Rectangle(0, y, 4, Theme.FeaturedRow), 2, Theme.Amber);
                    if (entry.Image != null) g.DrawImage(entry.Image, new Rectangle(16, y + (Theme.FeaturedRow - 28) / 2, 28, 28));
                    Theme.TextLine(g, entry.Text, Theme.UiBold, new Rectangle(56, y + 8, width - 96, 22), Theme.Amber);
                    Theme.TextLine(g, entry.Sub ?? "", Theme.Small, new Rectangle(57, y + 31, width - 96, 18), Theme.Dim);
                    using (Pen p = new Pen(Theme.Mint, 1.6f)) { int cx = width - 22, cy = y + Theme.FeaturedRow / 2; g.DrawLines(p, new Point[] { new Point(cx - 3, cy - 5), new Point(cx + 2, cy), new Point(cx - 3, cy + 5) }); }
                    if (sel && Focused && ShowFocusCues) Theme.StrokeRound(g, new Rectangle(2, y + 2, width - 5, Theme.FeaturedRow - 4), Theme.Radius - 1, Theme.Amber, 2f);
                }
                else
                {
                    Rectangle r = new Rectangle(0, y + 1, width - 1, h - 2);
                    if (sel && (Rail || Focused)) Theme.FillRound(g, r, Theme.Radius, Theme.Selected);
                    else if (over) Theme.FillRound(g, r, Theme.Radius, Theme.Hot);
                    if (sel && Rail) Theme.FillRound(g, new Rectangle(0, y + h / 2 - 10, 3, 20), 1, Theme.Mint);
                    if (entry.Image != null) g.DrawImage(entry.Image, new Rectangle(12, y + (h - Theme.IconSize) / 2, Theme.IconSize, Theme.IconSize));
                    int subW = entry.Sub == null ? 0 : Math.Min(width / 3, Theme.TextWidth(entry.Sub, Theme.Small) + 20);
                    Theme.TextLine(g, entry.Text, sel && Rail ? Theme.MidBold : Rail ? Theme.Mid : Theme.Ui, new Rectangle(46, y, width - 54 - subW, h), Theme.Text);
                    if (subW > 0) Theme.TextRight(g, entry.Sub, Theme.Small, new Rectangle(width - subW - 8, y, subW, h), Theme.Faint);
                    if (sel && Focused && ShowFocusCues) Theme.StrokeRound(g, new Rectangle(1, y + 2, width - 4, h - 5), Theme.Radius - 1, Theme.Mint, 2f);
                }
                y += h;
            }
            if (HasScroll)
            {
                Theme.FillRound(g, ScrollTrack, 3, Theme.Surface);
                Theme.FillRound(g, ScrollThumb, 3, scrolling ? Theme.Mint : Theme.ScrollThumb);
            }
        }
        private int Hit(Point p)
        {
            if (p.X < 0 || p.X >= RowWidth || p.Y < 0 || p.Y >= Height) return -1;
            int y = 0;
            for (int i = first; i < Entries.Count; i++) { y += H(i); if (p.Y < y) return i; }
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (scrolling)
            {
                Rectangle track = ScrollTrack, thumb = ScrollThumb;
                int travel = track.Height - thumb.Height;
                if (travel > 0) SetFirst((int)Math.Round((e.Y - track.Top - dragOffset) * (double)MaxFirst / travel));
                base.OnMouseMove(e); return;
            }
            int index = Hit(e.Location);
            if (hot != index)
            {
                hot = index; Invalidate();
                tip.SetToolTip(this, index < 0 || Entries[index].Item == null ? "" : Entries[index].Item.Resolved);
                if (SelectOnHover && index >= 0) SelectedIndex = index;
            }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            mouseRow = -1;
            if (e.Button == MouseButtons.Left && HasScroll && e.X >= RowWidth)
            {
                Rectangle thumb = ScrollThumb;
                if (e.Y >= thumb.Top && e.Y < thumb.Bottom)
                {
                    dragOffset = e.Y - thumb.Top; scrolling = true; Capture = true; Invalidate();
                }
                else SetFirst(first + (e.Y < thumb.Top ? -Fit(first) : Fit(first)));
                base.OnMouseDown(e); return;
            }
            if (e.Button == MouseButtons.Left) { mouseRow = Hit(e.Location); SelectedIndex = mouseRow; Focus(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { scrolling = false; Capture = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnMouseCaptureChanged(EventArgs e) { scrolling = false; Invalidate(); base.OnMouseCaptureChanged(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && mouseRow == selected && selected >= 0 && ItemActivated != null) ItemActivated(this, EventArgs.Empty);
            base.OnMouseClick(e);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int steps = e.Delta / SystemInformation.MouseWheelScrollDelta;
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines < 0) lines = Fit(first);
            SetFirst(first - steps * lines);
            base.OnMouseWheel(e);
        }
        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Up || key == Keys.Down || key == Keys.Left || key == Keys.Right || key == Keys.Home || key == Keys.End || key == Keys.PageUp || key == Keys.PageDown || key == Keys.Enter) return true;
            return base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int next = selected;
            switch (e.KeyCode)
            {
                case Keys.Up: next--; break;
                case Keys.Down: next++; break;
                case Keys.Home: next = 0; break;
                case Keys.End: next = Entries.Count - 1; break;
                case Keys.PageUp: next -= Fit(first); break;
                case Keys.PageDown: next += Fit(first); break;
                case Keys.Enter:
                    if (SelectedEntry != null && ItemActivated != null) ItemActivated(this, EventArgs.Empty);
                    e.Handled = true; e.SuppressKeyPress = true; break;
            }
            if (next != selected && Entries.Count > 0) { SelectedIndex = Math.Max(0, Math.Min(Entries.Count - 1, next)); e.Handled = true; }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { if (selected < 0 && Entries.Count > 0) SelectedIndex = 0; Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { ClearEntries(); tip.Dispose(); }
            base.Dispose(disposing);
        }
    }

    /// <summary>The screen: how large it is now, which sizes it can take, and how to change it. WinPE has
    /// no Settings: with the basic display driver the list is what the firmware offers, sometimes one size only.</summary>
    internal static class Display
    {
        internal sealed class Mode
        {
            public int Width, Height, Bits, Hz;
            public string Text { get { return Width + " \u00D7 " + Height; } }
            public bool Same(Mode m) { return m != null && m.Width == Width && m.Height == Height; }
        }
        private static Native.DEVMODE Empty()
        {
            Native.DEVMODE dm = new Native.DEVMODE(); dm.dmSize = (short)Marshal.SizeOf(typeof(Native.DEVMODE)); return dm;
        }
        private static Mode From(Native.DEVMODE dm)
        {
            Mode m = new Mode(); m.Width = dm.dmPelsWidth; m.Height = dm.dmPelsHeight; m.Bits = dm.dmBitsPerPel; m.Hz = dm.dmDisplayFrequency; return m;
        }
        /// <summary>Asked to Windows each time: the Screen class of .NET remembers the size it saw first.</summary>
        public static Rectangle Bounds()
        {
            int w = Native.GetSystemMetrics(0), h = Native.GetSystemMetrics(1);
            return w > 0 && h > 0 ? new Rectangle(0, 0, w, h) : Screen.PrimaryScreen.Bounds;
        }
        public static Mode Current()
        {
            Native.DEVMODE dm = Empty();
            if (Native.EnumDisplaySettings(null, Native.ENUM_CURRENT_SETTINGS, ref dm)) return From(dm);
            Rectangle r = Bounds(); Mode m = new Mode(); m.Width = r.Width; m.Height = r.Height; m.Bits = 32; return m;
        }
        /// <summary>Each size once, the largest first: at the colours of now, at its highest frequency;
        /// nothing under 800 x 600, where the Start menu does not fit.</summary>
        public static List<Mode> Modes()
        {
            Mode now = Current(); List<Mode> list = new List<Mode>();
            for (int i = 0; i < 4096; i++)
            {
                Native.DEVMODE dm = Empty();
                if (!Native.EnumDisplaySettings(null, i, ref dm)) break;
                Mode m = From(dm);
                if (m.Bits != now.Bits || m.Width < 800 || m.Height < 600) continue;
                Mode have = null; foreach (Mode o in list) if (o.Same(m)) have = o;
                if (have == null) list.Add(m); else if (m.Hz > have.Hz) have.Hz = m.Hz;
            }
            bool found = false; foreach (Mode o in list) if (o.Same(now)) found = true;
            if (!found) list.Add(now);
            list.Sort(delegate(Mode a, Mode b) { return a.Width != b.Width ? b.Width.CompareTo(a.Width) : b.Height.CompareTo(a.Height); });
            return list;
        }
        /// <summary>For this session only: nothing is written in the registry. False if Windows refused.</summary>
        public static bool Set(Mode m)
        {
            Native.DEVMODE dm = Empty();
            dm.dmPelsWidth = m.Width; dm.dmPelsHeight = m.Height; dm.dmBitsPerPel = m.Bits; dm.dmDisplayFrequency = m.Hz;
            dm.dmFields = Native.DM_PELSWIDTH | Native.DM_PELSHEIGHT | Native.DM_BITSPERPEL | (m.Hz > 1 ? Native.DM_DISPLAYFREQUENCY : 0);
            int r = Native.ChangeDisplaySettings(ref dm, 0);
            Shell.Log("screen: asked " + m.Width + "x" + m.Height + (m.Hz > 1 ? "@" + m.Hz : "") + ", answer " + r);
            return r == 0;
        }
    }

    /// <summary>After a change of resolution: keep it, or go back. With no answer it goes back by itself,
    /// because the answer may be missing for a good reason: a screen that shows nothing at the new size.</summary>
    internal sealed class KeepForm : Form
    {
        private readonly Display.Mode before;
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private int left = 12;
        private bool decided;
        public KeepForm(Display.Mode before)
        {
            this.before = before;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Text = Shell.L("Keep this resolution?", "Tenere questa risoluzione?"); FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(Theme.RunWidth, 190); Font = Theme.Ui; BackColor = Theme.MenuBack;
            Rectangle s = Display.Bounds();
            Location = new Point(s.Left + (s.Width - Width) / 2, s.Top + (s.Height - Theme.BarHeight - Height) / 2);
            ShellButton keep = new ShellButton(); keep.Text = Shell.L("Keep", "Tieni"); keep.Active = true;
            keep.Bounds = new Rectangle(Width - 276, 134, 108, 36); keep.TabIndex = 0;
            ShellButton back = new ShellButton(); back.Text = Shell.L("Go back", "Torna indietro");
            back.Bounds = new Rectangle(Width - 160, 134, 140, 36); back.TabIndex = 1;
            keep.Click += delegate { decided = true; Close(); };
            back.Click += delegate { Close(); };
            CancelButton = back;
            Controls.Add(keep); Controls.Add(back);
            Theme.RoundWindow(this);
            timer.Interval = 1000;
            timer.Tick += delegate { left--; if (left <= 0) Close(); else Invalidate(); };
            Shown += delegate { Activate(); back.Focus(); timer.Start(); };
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            if (!decided) Display.Set(before);
            base.OnFormClosed(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.TextLine(g, Text, Theme.Heading, new Rectangle(20, 18, Width - 40, 40), Theme.Text);
            Theme.TextLine(g, Display.Current().Text, Theme.Ui, new Rectangle(20, 62, Width - 40, 26), Theme.Text);
            Theme.TextLine(g, Shell.L("With no answer, back to ", "Senza risposta si torna a ") + before.Text + Shell.L(" in ", " fra ") + left + Shell.L(" seconds.", " secondi."),
                           Theme.Ui, new Rectangle(20, 90, Width - 40, 26), Theme.Dim);
            Theme.WindowFrame(g, ClientRectangle);
        }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }

    /// <summary>Always the bottom window. Shortcuts in rows from the top left, each on its plate with the
    /// name on an opaque label, and each can be dragged elsewhere; the card with the name and the version at
    /// the top right. The right button: on an icon, open it or put it back; on the desktop, tidy the icons,
    /// change the resolution, Run.</summary>
    internal sealed class DesktopForm : Form
    {
        private sealed class Cell { public Rectangle R, Tile, Label; public Item It; public Image Image; }
        private readonly List<Cell> cells = new List<Cell>();
        private Cell selected, hot;
        // Where the person put an icon, by item: for this session (in WinPE nothing outlives a reboot).
        private readonly Dictionary<string, Point> moved = new Dictionary<string, Point>();
        private Cell dragCell, menuCell;
        private Point dragFrom, dragOrigin, menuAt;
        private bool dragging;
        private readonly PopupList menu = new PopupList();
        private Image wallpaper;
        private Bitmap background;
        private const TextFormatFlags LabelFlags = TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl;
        public DesktopForm()
        {
            Text = Shell.Title + " desktop"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual; Bounds = Display.Bounds();
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            try { string w = Shell.Resolve(Shell.Wallpaper); if (w != null) wallpaper = Image.FromFile(w); }
            catch (Exception e) { Shell.Log("wallpaper: " + e.Message); }
            menu.List.ItemActivated += delegate
            {
                MenuList.Entry en = menu.List.SelectedEntry; if (en == null) return;
                // After this handler: it empties the list the click came from.
                BeginInvoke((MethodInvoker)delegate { MenuChosen(en.Tag); });
            };
        }
        private static string Key(Cell c) { return c.It.Path + "|" + c.It.Name; }
        private void AddEntry(string text, string sub, string icon, object tag)
        {
            MenuList.Entry en = new MenuList.Entry(); en.Text = text; en.Sub = sub; en.Tag = tag;
            if (icon != null) en.Image = Shell.NamedIcon(icon, Theme.IconSize);
            menu.List.Entries.Add(en);
        }
        private void OpenMenu(Point at, Cell on)
        {
            menuCell = on; menuAt = PointToScreen(at);
            menu.List.ClearEntries();
            if (on != null)
            {
                AddEntry(Shell.L("Open", "Apri"), null, "run", "open");
                if (moved.ContainsKey(Key(on))) AddEntry(Shell.L("Put back in its place", "Rimetti al suo posto"), null, "refresh", "back");
            }
            else
            {
                AddEntry(Shell.L("Tidy the icons", "Riordina le icone"), null, "refresh", "tidy");
                AddEntry(Shell.L("Screen resolution", "Risoluzione dello schermo"), Display.Current().Text, "system", "modes");
                AddEntry(Shell.L("Run...", "Esegui..."), "Win+R", "run", "run");
            }
            menu.List.UpdateEntries(); menu.OpenAtPoint(menuAt, on != null ? 280 : 360);
        }
        private void OpenModes()
        {
            Display.Mode now = Display.Current(); List<Display.Mode> modes = Display.Modes();
            menu.List.ClearEntries();
            if (modes.Count < 2) AddEntry(Shell.L("Only this one here: ", "Qui c'\u00E8 solo questa: ") + now.Text, null, "info", "none");
            else foreach (Display.Mode m in modes)
                AddEntry(m.Text, m.Same(now) ? Shell.L("now", "attuale") : null, m.Same(now) ? "system" : null, m);
            menu.List.UpdateEntries(); menu.OpenAtPoint(menuAt, 300);
        }
        private void MenuChosen(object tag)
        {
            string what = tag as string; Display.Mode mode = tag as Display.Mode;
            if (what == "modes") { OpenModes(); return; }
            menu.Hide();
            if (mode != null)
            {
                Display.Mode before = Display.Current();
                if (mode.Same(before)) return;
                if (Display.Set(mode)) new KeepForm(before).Show();
                else MessageBox.Show(Shell.L("Windows did not accept ", "Windows non ha accettato ") + mode.Text + ".", Shell.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else if (what == "open" && menuCell != null) Shell.Launch(menuCell.It);
            else if (what == "back" && menuCell != null) { moved.Remove(Key(menuCell)); LayoutCells(); Invalidate(); }
            else if (what == "tidy") { moved.Clear(); LayoutCells(); Invalidate(); }
            else if (what == "run") RunForm.Open();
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
            // The resolution changed, from here or from a program: the desktop and the bar follow.
            if (m.Msg == Native.WM_DISPLAYCHANGE && IsHandleCreated) BeginInvoke((MethodInvoker)delegate { Program.ScreenChanged(); });
        }
        private void ClearCells()
        {
            foreach (Cell c in cells) if (c.Image != null) c.Image.Dispose();
            cells.Clear(); selected = null; hot = null; dragCell = null; menuCell = null; dragging = false;
        }
        public void SetItems(List<Item> items)
        {
            ClearCells();
            foreach (Item it in items)
            {
                if (!it.Desktop) continue;
                Cell c = new Cell(); c.It = it; c.Image = Theme.CopyItemIcon(it, Theme.DesktopIconSize); cells.Add(c);
            }
            LayoutCells(); Invalidate();
        }
        private Rectangle Card { get { return new Rectangle(Width - 216 - 28, 28, 216, 68); } }
        private void LayoutCells()
        {
            int x = Theme.DesktopMargin, y = Theme.DesktopMargin;
            int lineH = TextRenderer.MeasureText("Ag", Theme.Mid).Height;
            foreach (Cell c in cells)
            {
                // The first row stops before the card; the others use the whole width.
                int limit = y < Card.Bottom ? Card.Left - Theme.DesktopMargin : Width - Theme.DesktopMargin;
                if (x + Theme.DesktopCellWidth > limit && x > Theme.DesktopMargin) { x = Theme.DesktopMargin; y += Theme.DesktopCellHeight + Theme.Gap; }
                // Its place in the rows stays its own: an icon dragged away leaves it free to come back to.
                Point at;
                if (moved.TryGetValue(Key(c), out at)) Place(c, Inside(at), lineH); else Place(c, new Point(x, y), lineH);
                x += Theme.DesktopCellWidth;
            }
        }
        /// <summary>On the screen and above the bar, whatever the resolution became.</summary>
        private Point Inside(Point p)
        {
            return new Point(Math.Max(0, Math.Min(p.X, Width - Theme.DesktopCellWidth)),
                             Math.Max(0, Math.Min(p.Y, Height - Theme.BarHeight - Theme.DesktopCellHeight)));
        }
        private void Place(Cell c, Point p, int lineH)
        {
            int x = p.X, y = p.Y;
            c.R = new Rectangle(x, y, Theme.DesktopCellWidth, Theme.DesktopCellHeight);
            c.Tile = new Rectangle(x + (Theme.DesktopCellWidth - Theme.DesktopTile) / 2, y + 4, Theme.DesktopTile, Theme.DesktopTile);
            Size t = TextRenderer.MeasureText(c.It.Name, Theme.Mid, new Size(Theme.DesktopCellWidth - 14, 0), LabelFlags);
            int th = Math.Min(t.Height, lineH * 3), tw = Math.Min(Theme.DesktopCellWidth - 14, t.Width);
            c.Label = new Rectangle(x + (Theme.DesktopCellWidth - tw - 12) / 2, c.Tile.Bottom + 6, tw + 12, th + 6);
        }
        protected override void OnSizeChanged(EventArgs e)
        {
            if (background != null) { background.Dispose(); background = null; }
            if (cells != null) LayoutCells();
            Invalidate(); base.OnSizeChanged(e);
        }
        private void CacheBackground()
        {
            if (background != null || Width <= 0 || Height <= 0) return;
            background = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(background))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (wallpaper != null)
                {
                    // Fill the screen keeping the picture's proportions: cut what overflows, never stretch.
                    float k = Math.Max((float)Width / wallpaper.Width, (float)Height / wallpaper.Height);
                    float w = Width / k, h = Height / k;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(wallpaper, new Rectangle(0, 0, Width, Height), new RectangleF((wallpaper.Width - w) / 2f, (wallpaper.Height - h) / 2f, w, h), GraphicsUnit.Pixel);
                }
                else
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(ClientRectangle, Shell.Wall1, Shell.Wall2, 55f)) g.FillRectangle(b, ClientRectangle);
                    using (SolidBrush b = new SolidBrush(Theme.DesktopTint)) g.FillRectangle(b, ClientRectangle);
                    using (Pen pen = new Pen(Theme.Pattern))
                        for (int x = -Height; x < Width; x += Theme.PatternStep) g.DrawLine(pen, x, Height, x + Height, 0);
                }
                // The card: the mark, the name, and which version this is.
                Rectangle card = Card;
                if (card.Left > 300)
                {
                    Theme.FillRound(g, card, Theme.WindowRadius, Theme.Ink);
                    Theme.FillRound(g, new Rectangle(card.X + 14, card.Y + 14, 40, 40), Theme.Radius, Theme.Selected);
                    Theme.Mark(g, card.X + 14, card.Y + 14, 40);
                    string sub = Shell.Version != null ? Shell.L("version ", "versione ") + Shell.Version : Shell.Subtitle ?? Shell.L("Your workspace, ready.", "Il tuo spazio, pronto.");
                    Theme.TextLine(g, Shell.Title, Theme.Heading, new Rectangle(card.X + 62, card.Y + 11, card.Width - 70, 26), Theme.Text);
                    Theme.TextLine(g, sub, Theme.Small, new Rectangle(card.X + 63, card.Y + 38, card.Width - 70, 18), Theme.Dim);
                }
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            CacheBackground(); Graphics g = e.Graphics;
            if (background != null) g.DrawImageUnscaled(background, 0, 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (Cell c in cells) if (c != dragCell) PaintCell(g, c, e.ClipRectangle);
            if (dragCell != null) PaintCell(g, dragCell, e.ClipRectangle);   // over the others while it moves
        }
        private void PaintCell(Graphics g, Cell c, Rectangle clip)
        {
            {
                if (!clip.IntersectsWith(Around(c))) return;
                Theme.FillRound(g, c.Tile, Theme.WindowRadius, c == hot ? Theme.Hot : Theme.Ink);
                if (c == selected) Theme.StrokeRound(g, new Rectangle(c.Tile.X + 1, c.Tile.Y + 1, c.Tile.Width - 3, c.Tile.Height - 3), Theme.WindowRadius - 1, Theme.Mint, 2f);
                if (c.Image != null) g.DrawImageUnscaled(c.Image, c.Tile.X + (c.Tile.Width - Theme.DesktopIconSize) / 2, c.Tile.Y + (c.Tile.Height - Theme.DesktopIconSize) / 2);
                Theme.FillRound(g, c.Label, 4, c == selected ? Theme.Selected : Theme.Ink);
                TextRenderer.DrawText(g, c.It.Name, Theme.Mid, new Rectangle(c.Label.X + 6, c.Label.Y + 3, c.Label.Width - 12, c.Label.Height - 6), Theme.Text, LabelFlags);
            }
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }
        private Cell Hit(Point p)
        {
            // from the last: the one drawn on top is the one the mouse takes
            for (int i = cells.Count - 1; i >= 0; i--) if (cells[i].Tile.Contains(p) || cells[i].Label.Contains(p)) return cells[i];
            return null;
        }
        /// <summary>What a cell paints: its label may be taller than the cell.</summary>
        private static Rectangle Around(Cell c) { Rectangle r = Rectangle.Union(c.R, c.Label); r.Inflate(4, 4); return r; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragCell != null && (e.Button & MouseButtons.Left) != 0)
            {
                int dx = e.X - dragFrom.X, dy = e.Y - dragFrom.Y;
                if (!dragging && (Math.Abs(dx) > 4 || Math.Abs(dy) > 4)) dragging = true;
                if (dragging)
                {
                    Rectangle old = Around(dragCell);
                    Place(dragCell, Inside(new Point(dragOrigin.X + dx, dragOrigin.Y + dy)), TextRenderer.MeasureText("Ag", Theme.Mid).Height);
                    Invalidate(old); Invalidate(Around(dragCell));
                }
                base.OnMouseMove(e); return;
            }
            Cell next = Hit(e.Location);
            if (hot != next) { Cell old = hot; hot = next; if (old != null) Invalidate(old.R); if (hot != null) Invalidate(hot.R); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { if (hot != null) { Invalidate(hot.R); hot = null; } base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            selected = Hit(e.Location); dragging = false;
            dragCell = e.Button == MouseButtons.Left ? selected : null;
            if (dragCell != null) { dragFrom = e.Location; dragOrigin = dragCell.R.Location; }
            Invalidate(); base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (dragging && dragCell != null) moved[Key(dragCell)] = dragCell.R.Location;
            dragCell = null; dragging = false; Invalidate();
            if (e.Button == MouseButtons.Right) OpenMenu(e.Location, Hit(e.Location));
            base.OnMouseUp(e);
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            // dropped by something else (a window came up): it stays where it is, not remembered
            if (dragCell != null) { dragCell = null; dragging = false; LayoutCells(); Invalidate(); }
            base.OnMouseCaptureChanged(e);
        }
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            Cell c = Hit(e.Location); if (c != null) Shell.Launch(c.It); base.OnMouseDoubleClick(e);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { ClearCells(); menu.Dispose(); if (background != null) background.Dispose(); if (wallpaper != null) wallpaper.Dispose(); }
            base.Dispose(disposing);
        }
    }

    /// <summary>A small list that opens above the bar: the windows that do not fit on it.</summary>
    internal sealed class PopupList : Form
    {
        public readonly MenuList List = new MenuList();
        public PopupList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Ink; KeyPreview = true;
            Controls.Add(List);
            Deactivate += delegate { Hide(); };
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { Hide(); e.Handled = true; e.SuppressKeyPress = true; } };
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_TOOLWINDOW; return cp; }
        }
        private void Fit(int width)
        {
            int rows = Math.Min(10, Math.Max(1, List.Entries.Count));
            Size = new Size(width, rows * Theme.Row + 16);
            List.Bounds = new Rectangle(8, 8, Width - 16, Height - 16);
            Theme.RoundWindow(this);
        }
        public void OpenAt(int right, int bottom)
        {
            Fit(340);
            Location = new Point(Math.Max(Theme.Gap, right - Width), bottom - Height);
            Show(); Activate(); List.Focus();
        }
        /// <summary>As a menu of the right button: its corner where the mouse is, the whole of it on the screen.</summary>
        public void OpenAtPoint(Point p, int width)
        {
            Fit(width);
            Rectangle s = Display.Bounds();
            Location = new Point(Math.Max(Theme.Gap, Math.Min(p.X, s.Right - Width - Theme.Gap)),
                                 Math.Max(Theme.Gap, Math.Min(p.Y, s.Bottom - Theme.BarHeight - Height - Theme.Gap)));
            Show(); Activate(); List.Focus();
        }
        protected override void OnPaint(PaintEventArgs e) { Theme.WindowFrame(e.Graphics, ClientRectangle); }
    }

    /// <summary>The network, opened from the bar: what is connected, the address to copy, and the way out
    /// when there is no network. An address is not the Internet: the panel says so.</summary>
    internal sealed class NetForm : Form
    {
        private NetInfo info = new NetInfo();
        private readonly ShellButton copy = new ShellButton(), help = new ShellButton();
        private Item helpItem;
        public NetForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Text = Shell.Title + " network"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; BackColor = Theme.Ink; KeyPreview = true;
            ClientSize = new Size(Theme.NetPanelWidth, Theme.NetPanelHeight);
            copy.Text = Shell.L("Copy", "Copia"); copy.Font = Theme.Small; copy.Bounds = new Rectangle(Width - 18 - 70, 108, 70, 30);
            copy.Click += delegate
            {
                try { if (info.Online) { Clipboard.SetText(info.Ip); copy.Text = Shell.L("Copied", "Copiato"); } }
                catch (Exception e) { Shell.Log("clipboard: " + e.Message); }
            };
            help.AlignLeft = true; help.Ghost = true; help.Font = Theme.Mid; help.Bounds = new Rectangle(8, Height - 50, Width - 16, 40);
            help.Click += delegate { Hide(); if (helpItem != null) Shell.Launch(helpItem); };
            Controls.Add(copy); Controls.Add(help);
            Theme.RoundWindow(this);
            Deactivate += delegate { Hide(); };
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { Hide(); e.Handled = true; e.SuppressKeyPress = true; } };
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_TOOLWINDOW; return cp; }
        }
        public void Update(NetInfo n) { info = n; copy.Visible = n.Online; if (Visible) Invalidate(); }
        public void Open(NetInfo n, Item helper)
        {
            helpItem = helper; copy.Text = Shell.L("Copy", "Copia");
            help.Visible = helper != null; if (helper != null) help.Text = helper.Name;
            Update(n);
            Rectangle s = Display.Bounds();
            Location = new Point(s.Right - Width - 22, s.Bottom - Theme.BarHeight - Height - 12);
            Show(); Activate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            Image icon = Shell.NamedIcon("network", 32);
            if (icon != null) g.DrawImageUnscaled(icon, 18, 22);
            Theme.TextLine(g, info.Kind, Theme.UiBold, new Rectangle(62, 16, Width - 80, 24), Theme.Text);
            string state = info.Online ? (info.Wired ? Shell.L("Cable connected", "Cavo collegato") : Shell.L("Connected", "Collegata"))
                                       : Shell.L("No address: check the cable or the driver", "Nessun indirizzo: controlla il cavo o il driver");
            Theme.TextLine(g, state, Theme.Small, new Rectangle(63, 41, Width - 76, 18), info.Online ? Theme.Mint : Theme.Coral);
            Theme.HLine(g, 18, Width - 18, 76);
            Theme.TextLine(g, Shell.L("IPv4 address", "Indirizzo IPv4"), Theme.Small, new Rectangle(18, 86, Width - 36, 18), Theme.Dim);
            Theme.TextLine(g, info.Online ? info.Ip : "\u2014", Theme.Title, new Rectangle(16, 106, Width - 110, 34), Theme.Text);
            Theme.TextLine(g, info.Online ? Shell.L("Internet access not checked", "Accesso a Internet non verificato") : (info.Adapter.Length > 0 ? info.Adapter : Shell.L("Wired networks only: WinPE has no Wi-Fi", "Solo rete cablata: WinPE non ha il Wi-Fi")),
                Theme.Small, new Rectangle(18, 146, Width - 36, 18), Theme.Dim);
            if (help.Visible)
            {
                Theme.HLine(g, 18, Width - 18, Height - 58);
            }
            Theme.WindowFrame(g, ClientRectangle);
        }
    }

    /// <summary>The nonactivating bar: Start, the windows in the order they appeared, the network, the clock,
    /// and a strip at the far right that shows the desktop.</summary>
    internal sealed class TaskbarForm : Form
    {
        private readonly ShellButton start;
        private readonly Panel windows = new Panel();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly Dictionary<IntPtr, Image> icons = new Dictionary<IntPtr, Image>();
        private readonly ToolTip tip = new ToolTip();
        private readonly List<IntPtr> order = new List<IntPtr>();       // every window, in the order it appeared
        private readonly Dictionary<IntPtr, string> titles = new Dictionary<IntPtr, string>();
        private readonly List<IntPtr> peeked = new List<IntPtr>();      // what "show desktop" minimised
        private readonly NetForm netPanel = new NetForm();
        private readonly PopupList more = new PopupList();
        private NetInfo net = new NetInfo();
        private string signature = "", timeText = "", dateText = "";
        private Rectangle netRect, clockRect, peekRect;
        private int hotPart;     // 0 none, 1 network, 2 show desktop
        private IntPtr lastFront = IntPtr.Zero;
        private int tick;
        public StartForm StartMenu;
        public IntPtr HiddenConsole = IntPtr.Zero;
        private readonly uint myPid = (uint)Process.GetCurrentProcess().Id;

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWPLACEMENT { public int length, flags, showCmd, minX, minY, maxX, maxY, left, top, right, bottom; }
        [DllImport("user32.dll")] private static extern bool GetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT wp);
        [DllImport("user32.dll")] private static extern bool SetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT wp);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out Native.RECT r);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        /// <summary>Without Explorer a minimised window stays on the screen as a stub with three buttons, and WinPE
        /// does not honour the "hide them" metric. The bar is where minimised windows are: the stub goes off screen.</summary>
        private static void HideStub(IntPtr h)
        {
            Native.RECT r;
            if (!GetWindowRect(h, out r) || r.Left <= -30000) return;
            WINDOWPLACEMENT wp = new WINDOWPLACEMENT(); wp.length = Marshal.SizeOf(typeof(WINDOWPLACEMENT));
            if (!GetWindowPlacement(h, ref wp)) return;
            // WPF_SETMINPOSITION, keeping WPF_RESTORETOMAXIMIZED: a maximised window must come back maximised.
            wp.flags = (wp.flags & 2) | 1; wp.showCmd = 2; wp.minX = -32000; wp.minY = -32000;
            SetWindowPlacement(h, ref wp);
            // A console does not take the position that way: move the stub itself.
            if (GetWindowRect(h, out r) && r.Left > -30000) SetWindowPos(h, IntPtr.Zero, -32000, -32000, 0, 0, 0x0015);   // NOSIZE | NOZORDER | NOACTIVATE
        }

        /// <summary>At the bottom of the screen as it is now: at the start, and when the resolution changes.</summary>
        public void Relayout()
        {
            Rectangle s = Display.Bounds();
            Bounds = new Rectangle(s.Left, s.Bottom - Theme.BarHeight, s.Width, Theme.BarHeight);
            peekRect = new Rectangle(Width - Theme.PeekWidth, 0, Theme.PeekWidth, Height);
            clockRect = new Rectangle(peekRect.Left - Theme.ClockWidth, 0, Theme.ClockWidth, Height);
            netRect = new Rectangle(clockRect.Left - 10 - Theme.NetWidth, Theme.Gap, Theme.NetWidth, Height - Theme.Gap * 2);
            windows.Size = new Size(Math.Max(1, netRect.Left - windows.Left - 12), Theme.BarHeight - Theme.Gap * 2);
            if (more.Visible) more.Hide();
            if (netPanel != null && netPanel.Visible) netPanel.Hide();
            Invalidate(true);
        }

        public TaskbarForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Text = Shell.Title + " taskbar"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; BackColor = Theme.Bar;
            Rectangle s = Display.Bounds();
            Bounds = new Rectangle(s.Left, s.Bottom - Theme.BarHeight, s.Width, Theme.BarHeight);
            start = new ShellButton(); start.Text = ""; start.AccessibleName = "Start"; start.Ghost = true;
            start.TabStop = false; start.Image = Shell.NamedIcon("start", 32) ?? Shell.NamedIcon("start", Theme.IconSize);
            if (start.Image == null) start.Text = "Start";
            start.Bounds = new Rectangle(Theme.Gap, Theme.Gap, Theme.StartWidth, Theme.BarHeight - Theme.Gap * 2);
            start.Click += delegate { ToggleStart(); };
            Controls.Add(start);
            windows.BackColor = Theme.Bar;
            windows.Location = new Point(start.Right + 22, Theme.Gap);
            Relayout();
            Controls.Add(windows);
            // The whole title, and what a click does: a plain opaque box, no thumbnail.
            tip.OwnerDraw = true; tip.ShowAlways = true; tip.InitialDelay = 450; tip.ReshowDelay = 150; tip.AutoPopDelay = 12000;
            tip.Popup += delegate(object s2, PopupEventArgs e)
            {
                string[] lines = tip.GetToolTip(e.AssociatedControl).Split('\n');
                int w = 0; foreach (string l in lines) w = Math.Max(w, Theme.TextWidth(l, Theme.Mid));
                e.ToolTipSize = new Size(Math.Min(560, w + 36), lines.Length > 1 ? 62 : 36);
            };
            tip.Draw += delegate(object s2, DrawToolTipEventArgs e)
            {
                Graphics g = e.Graphics; Rectangle r = e.Bounds;
                Theme.Fill(g, r, Theme.Ink);
                using (Pen p = new Pen(Theme.Line)) g.DrawRectangle(p, 0, 0, r.Width - 1, r.Height - 1);
                string[] lines = e.ToolTipText.Split('\n');
                if (lines.Length > 1)
                {
                    Theme.TextLine(g, lines[0], Theme.Mid, new Rectangle(14, 8, r.Width - 28, 22), Theme.Text);
                    Theme.TextLine(g, lines[1], Theme.Small, new Rectangle(14, 32, r.Width - 28, 20), Theme.Dim);
                }
                else Theme.TextLine(g, lines[0], Theme.Mid, new Rectangle(14, 0, r.Width - 28, r.Height), Theme.Text);
            };
            tip.SetToolTip(start, "Start");
            more.List.ItemActivated += delegate
            {
                MenuList.Entry en = more.List.SelectedEntry; more.Hide();
                if (en != null) Bring((IntPtr)en.Tag);
            };
            timer.Interval = 700; timer.Tick += delegate { Refresh_(); }; timer.Start();
            Refresh_();
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE; return cp; }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Bar); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (Pen p = new Pen(Theme.Line))
            {
                g.DrawLine(p, 0, 0, Width, 0);
                g.DrawLine(p, start.Right + 10, 18, start.Right + 10, Height - 18);
                g.DrawLine(p, clockRect.Left - 1, 14, clockRect.Left - 1, Height - 14);
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Network: the address and what kind of connection it is; a click opens the panel.
            if (hotPart == 1 || netPanel.Visible) Theme.FillRound(g, netRect, Theme.Radius, netPanel.Visible ? Theme.Surface : Theme.Hot);
            Image ni = Shell.NamedIcon("network", 24);
            if (ni != null) g.DrawImageUnscaled(ni, netRect.X + 10, netRect.Y + (netRect.Height - 24) / 2);
            using (SolidBrush dot = new SolidBrush(net.Online ? Theme.Mint : Theme.Coral)) g.FillEllipse(dot, netRect.X + 27, netRect.Y + netRect.Height / 2 + 5, 8, 8);
            Theme.TextLine(g, net.Online ? net.Ip : net.Kind, Theme.Mid, new Rectangle(netRect.X + 44, netRect.Y + 6, netRect.Width - 50, 20), Theme.Text);
            Theme.TextLine(g, net.Online ? net.Kind : Shell.L("Click for help", "Clic per l'aiuto"), Theme.Small, new Rectangle(netRect.X + 44, netRect.Y + 25, netRect.Width - 50, 16), Theme.Faint);
            TextRenderer.DrawText(g, timeText, Theme.Clock, new Rectangle(clockRect.X, 9, clockRect.Width, 26), Theme.Text, Theme.TextFlags | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, dateText, Theme.Small, new Rectangle(clockRect.X, 36, clockRect.Width, 18), Theme.Dim, Theme.TextFlags | TextFormatFlags.HorizontalCenter);
            // Show desktop: a strip at the very corner, where the mouse lands without aiming.
            if (hotPart == 2) Theme.Fill(g, peekRect, Theme.Hot);
            Theme.Fill(g, new Rectangle(peekRect.X + 6, 20, 3, Height - 40), peeked.Count > 0 ? Theme.Mint : Theme.Faint);
        }
        private int PartAt(Point p) { return netRect.Contains(p) ? 1 : peekRect.Contains(p) ? 2 : 0; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int part = PartAt(e.Location);
            if (part != hotPart) { hotPart = part; Invalidate(netRect); Invalidate(peekRect); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { if (hotPart != 0) { hotPart = 0; Invalidate(netRect); Invalidate(peekRect); } base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int part = PartAt(e.Location);
                if (part == 1) ToggleNetwork(); else if (part == 2) ToggleDesktop();
            }
            base.OnMouseClick(e);
        }
        public void ToggleStart()
        {
            if (StartMenu == null) return;
            if (StartMenu.Visible) StartMenu.Hide(); else StartMenu.Open();
            start.Active = StartMenu.Visible;
        }
        private void ToggleNetwork()
        {
            if (netPanel.Visible) netPanel.Hide();
            else { net = NetInfo.Read(); netPanel.Open(net, StartMenu == null ? null : StartMenu.NetworkHelper()); }
            Invalidate(netRect);
        }
        /// <summary>Minimises what is open; the second click puts back only what the first one minimised.</summary>
        private void ToggleDesktop()
        {
            if (peeked.Count > 0)
            {
                for (int i = peeked.Count - 1; i >= 0; i--) if (Native.IsIconic(peeked[i])) Native.ShowWindow(peeked[i], Native.SW_RESTORE);
                peeked.Clear();
            }
            else foreach (IntPtr h in order) if (!Native.IsIconic(h)) { Native.ShowWindow(h, Native.SW_MINIMIZE); peeked.Add(h); }
            Invalidate(peekRect); Refresh_();
        }
        private void Refresh_()
        {
            DateTime n = DateTime.Now;
            string nextTime = n.ToString("HH:mm"), nextDate = n.ToString("dd/MM/yyyy");
            if (nextTime != timeText || nextDate != dateText) { timeText = nextTime; dateText = nextDate; Invalidate(clockRect); }
            if (tick++ % 7 == 0)
            {
                NetInfo next = NetInfo.Read();
                if (next.Key != net.Key) { net = next; Invalidate(netRect); netPanel.Update(net); }
            }
            if (!netPanel.Visible && hotPart != 1) Invalidate(netRect);
            start.Active = StartMenu != null && StartMenu.Visible;
            IntPtr front = Native.GetForegroundWindow();
            List<IntPtr> list = new List<IntPtr>(); titles.Clear();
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
                list.Add(h); titles[h] = sb.ToString();
                return true;
            }, IntPtr.Zero);
            // The bar never takes the focus, so "front" is still the window the user was in. If it is the desktop
            // (or nothing), no window is in front: a click on a button must bring it forward, not minimise it.
            // While a panel of the shell is open the last application keeps its mark.
            if (list.Contains(front)) lastFront = front;
            else if (!(StartMenu != null && StartMenu.Visible) && !netPanel.Visible && !more.Visible) lastFront = IntPtr.Zero;
            if (!list.Contains(lastFront)) lastFront = IntPtr.Zero;

            // Keep the order in which the windows appeared: EnumWindows gives them by depth, which changes at every click.
            order.RemoveAll(delegate(IntPtr h) { return !list.Contains(h); });
            foreach (IntPtr h in list) if (!order.Contains(h)) order.Add(h);
            peeked.RemoveAll(delegate(IntPtr h) { return !list.Contains(h); });

            StringBuilder sig = new StringBuilder();
            foreach (IntPtr h in order) sig.Append(h).Append(':').Append(titles[h]).Append('|');
            if (sig.ToString() != signature) { signature = sig.ToString(); Rebuild(); }
            foreach (IntPtr h in order) if (Native.IsIconic(h)) HideStub(h);
            foreach (Control c in windows.Controls)
            {
                TaskButton b = (TaskButton)c; if (b.State == TaskButton.More) continue;
                bool iconic = Native.IsIconic(b.Window);
                int st = iconic ? TaskButton.Minimised : b.Window == lastFront ? TaskButton.Active : TaskButton.Open;
                if (b.State != st) { b.State = st; SetTip(b); }
            }
        }
        private void SetTip(TaskButton b)
        {
            string hint = b.State == TaskButton.Minimised ? Shell.L("Click to restore", "Fai clic per ripristinare")
                        : b.State == TaskButton.Active ? Shell.L("Click to minimise", "Fai clic per ridurre a icona") : Shell.L("Click to bring to the front", "Fai clic per portarla davanti");
            tip.SetToolTip(b, b.Text + "\n" + TaskButton.StateText(b.State) + " \u00B7 " + hint);
        }
        /// <summary>One button per window while they fit at a readable width; the rest behind "+N".</summary>
        private void Rebuild()
        {
            windows.SuspendLayout();
            List<Control> old = new List<Control>();
            foreach (Control c in windows.Controls) old.Add(c);
            windows.Controls.Clear();
            foreach (Control c in old) { tip.SetToolTip(c, null); c.Dispose(); }   // Clear() alone leaks the buttons
            int count = order.Count, shown = count, w = Theme.TaskWidth;
            if (count > 0)
            {
                w = Math.Min(Theme.TaskWidth, (windows.Width - (count - 1) * 6) / count);
                if (w < Theme.TaskMinWidth)
                {
                    shown = Math.Max(1, (windows.Width - Theme.MoreWidth) / (Theme.TaskMinWidth + 6));
                    w = Math.Min(Theme.TaskWidth, (windows.Width - Theme.MoreWidth - shown * 6) / shown);
                }
            }
            int x = 0;
            for (int i = 0; i < shown; i++)
            {
                IntPtr h = order[i];
                TaskButton b = new TaskButton(); b.Text = titles[h]; b.AccessibleName = b.Text; b.Window = h;
                b.Bounds = new Rectangle(x, 0, w, windows.Height); b.Icon = WindowIcon(h);
                b.Click += WindowClick; SetTip(b);
                windows.Controls.Add(b); x += w + 6;
            }
            if (shown < count)
            {
                TaskButton m = new TaskButton(); m.State = TaskButton.More; m.Text = "+" + (count - shown);
                m.Bounds = new Rectangle(x, 0, Theme.MoreWidth - 6, windows.Height);
                tip.SetToolTip(m, Shell.L("The other windows", "Le altre finestre"));
                m.Click += delegate
                {
                    if (more.Visible) { more.Hide(); return; }
                    more.List.ClearEntries();
                    for (int i = shown; i < order.Count; i++)
                    {
                        MenuList.Entry en = new MenuList.Entry(); en.Text = titles.ContainsKey(order[i]) ? titles[order[i]] : "?"; en.Tag = order[i];
                        en.Image = WindowIcon(order[i]); en.Sub = Native.IsIconic(order[i]) ? TaskButton.StateText(TaskButton.Minimised) : null;
                        more.List.Entries.Add(en);
                    }
                    more.List.UpdateEntries();
                    more.OpenAt(Left + windows.Left + m.Right, Top - 8);
                };
                windows.Controls.Add(m);
            }
            windows.ResumeLayout();
            List<IntPtr> gone = new List<IntPtr>();
            foreach (IntPtr h in icons.Keys) if (!order.Contains(h)) gone.Add(h);
            foreach (IntPtr h in gone) { if (icons[h] != null) icons[h].Dispose(); icons.Remove(h); }
        }
        private void Bring(IntPtr h)
        {
            if (Native.IsIconic(h)) Native.ShowWindow(h, Native.SW_RESTORE);
            Native.SetForegroundWindow(h); lastFront = h; Refresh_();
        }
        private void WindowClick(object sender, EventArgs e)
        {
            IntPtr h = ((TaskButton)sender).Window;
            if (Native.IsIconic(h)) { Native.ShowWindow(h, Native.SW_RESTORE); Native.SetForegroundWindow(h); lastFront = h; }
            else if (h == lastFront) { Native.ShowWindow(h, Native.SW_MINIMIZE); lastFront = IntPtr.Zero; }
            else { Native.SetForegroundWindow(h); lastFront = h; }
            peeked.Clear(); Invalidate(peekRect);
            Refresh_();
        }
        private Image WindowIcon(IntPtr h)
        {
            Image im;
            if (icons.TryGetValue(h, out im)) return im;
            try
            {
                IntPtr r;
                Native.SendMessageTimeout(h, Native.WM_GETICON, new IntPtr(1), IntPtr.Zero, 2, 80, out r);
                if (r == IntPtr.Zero) r = Native.GetClassLongPtr(h, Native.GCLP_HICON);
                if (r == IntPtr.Zero) Native.SendMessageTimeout(h, Native.WM_GETICON, new IntPtr(2), IntPtr.Zero, 2, 80, out r);
                if (r == IntPtr.Zero) r = Native.GetClassLongPtr(h, Native.GCLP_HICONSM);
                if (r != IntPtr.Zero) using (Icon ic = Icon.FromHandle(r)) using (Bitmap full = ic.ToBitmap()) im = Theme.Scale(full, 24);
            }
            catch { im = null; }
            if (im == null) { Image p = Shell.NamedIcon("program", 24); if (p != null) im = new Bitmap(p); }
            icons[h] = im;
            return im;
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Stop(); timer.Dispose(); tip.Dispose(); netPanel.Dispose(); more.Dispose(); }
            base.Dispose(disposing); // Buttons release their references before their borrowed images go away.
            if (disposing)
            {
                foreach (Image im in icons.Values) if (im != null) im.Dispose();
                icons.Clear();
            }
        }
    }

    /// <summary>Start: a search over every tool at the top, the categories at the left, the tools of one
    /// category (or what the search found) at the right, and Run, Reboot, Shut down at the bottom.</summary>
    internal sealed class StartForm : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        private readonly MenuList cats = new MenuList(), progs = new MenuList();
        private readonly TextBox search = new TextBox();
        private readonly ShellButton run = new ShellButton(), reboot = new ShellButton(), off = new ShellButton(), quit = new ShellButton();
        private readonly DesktopForm desktop;
        private List<Item> items = new List<Item>();
        private string heading = "", note = "", count = "";
        private Rectangle searchFrame;
        public StartForm(DesktopForm d)
        {
            desktop = d;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = Shell.Title + " start"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; BackColor = Theme.MenuBack; Size = new Size(Theme.MenuWidth, Theme.MenuHeight); KeyPreview = true;

            search.BorderStyle = BorderStyle.None; search.Font = Theme.Ui; search.BackColor = Theme.Input; search.ForeColor = Theme.Text;
            search.AccessibleName = Shell.L("Search all the tools", "Cerca in tutti gli strumenti"); search.TabIndex = 0;
            search.HandleCreated += delegate { SendMessage(search.Handle, 0x1501, new IntPtr(1), search.AccessibleName); };
            search.TextChanged += delegate { Fill(); };
            search.GotFocus += delegate { Invalidate(searchFrame); }; search.LostFocus += delegate { Invalidate(searchFrame); };
            search.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Down) { if (progs.Entries.Count > 0) { progs.Focus(); if (Searching) progs.SelectedIndex = Math.Min(1, progs.Entries.Count - 1); } else cats.Focus(); e.Handled = true; }
                else if (e.KeyCode == Keys.Enter)
                {
                    // Enter in the search field starts what is first in the list.
                    if (Searching && progs.Entries.Count > 0) Pick(progs.Entries[0].Item);
                    e.Handled = true; e.SuppressKeyPress = true;
                }
            };
            Controls.Add(search);

            cats.BackColor = Theme.MenuSide; cats.Rail = true; cats.RowHeight = Theme.CatRow; cats.SelectOnHover = true; cats.TabIndex = 1;
            cats.AccessibleName = Shell.L("Categories", "Categorie");
            cats.SelectionChanged += delegate { if (cats.SelectedIndex >= 0 && Searching) search.Text = ""; else Fill(); };
            cats.ItemActivated += delegate { progs.Focus(); };
            cats.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Right) { progs.Focus(); e.Handled = true; } };
            Controls.Add(cats);
            progs.TabIndex = 2; progs.AccessibleName = Shell.L("Tools", "Strumenti");
            progs.ItemActivated += delegate { if (progs.SelectedEntry != null) Pick(progs.SelectedEntry.Item); };
            progs.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Left) { cats.Focus(); e.Handled = true; }
                else if (e.KeyCode == Keys.Up && progs.SelectedIndex <= 0) { search.Focus(); e.Handled = true; }
            };
            Controls.Add(progs);

            run.Text = Shell.L("Run\u2026", "Esegui\u2026"); run.KeyCap = "Win+R"; run.AlignLeft = true; run.Image = Shell.NamedIcon("run", Theme.IconSize);
            run.Font = Theme.Mid; run.TabIndex = 3; run.Click += delegate { Hide(); RunForm.Open(); };
            quit.Text = Shell.L("Close shell", "Chiudi shell"); quit.Ghost = true; quit.Font = Theme.Small; quit.ForeColor = Theme.Dim; quit.TabIndex = 4;
            quit.Click += delegate
            {
                Hide();
                if (MessageBox.Show(Shell.L("Close the shell and go back to what started it?", "Chiudere la shell e tornare a chi l'ha avviata?"), Shell.Title,
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) Application.Exit();
            };
            reboot.Text = Shell.L("Reboot", "Riavvia"); reboot.Ghost = true; reboot.Font = Theme.Mid; reboot.Image = Shell.NamedIcon("reboot", Theme.IconSize); reboot.TabIndex = 5;
            reboot.Click += delegate { Power(Shell.RebootCmd, Shell.L("Reboot the computer?", "Riavviare il computer?")); };
            off.Text = Shell.L("Shut down", "Spegni"); off.Ghost = true; off.Font = Theme.Mid; off.ForeColor = Theme.Coral; off.AccentColor = Theme.Coral;
            off.Image = Shell.NamedIcon("shutdown", Theme.IconSize); off.TabIndex = 6;
            off.Click += delegate { Power(Shell.ShutdownCmd, Shell.L("Shut the computer down?", "Spegnere il computer?")); };
            Controls.Add(run); Controls.Add(quit); Controls.Add(reboot); Controls.Add(off);

            LayoutParts(); Theme.RoundWindow(this);
            Deactivate += delegate { Hide(); };
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_TOOLWINDOW; return cp; }
        }
        private bool Searching { get { return search.Text.Trim().Length > 0; } }
        /// <summary>Esc empties the search first, then closes. Ctrl+F goes back to the search. A letter typed
        /// while a list has the focus goes to the search: you open Start and type.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                if (search.Text.Length > 0) { search.Text = ""; search.Focus(); } else Hide();
                return true;
            }
            if (keyData == (Keys.Control | Keys.F)) { search.Focus(); search.SelectAll(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (!search.Focused && !char.IsControl(e.KeyChar) && e.KeyChar != ' ')
            {
                search.Focus(); search.Text += e.KeyChar; search.SelectionStart = search.Text.Length; e.Handled = true;
            }
            base.OnKeyPress(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            int bodyTop = Theme.MenuHeader, bodyBottom = Height - Theme.MenuFooter;
            Theme.Fill(g, new Rectangle(0, 0, Width, bodyTop), Theme.Surface);
            Theme.Fill(g, new Rectangle(0, bodyTop, Theme.CategoryWidth, bodyBottom - bodyTop), Theme.MenuSide);
            Theme.Fill(g, new Rectangle(0, bodyBottom, Width, Theme.MenuFooter), Theme.Deep);
            // Header: the mark, the name, the search.
            Theme.FillRound(g, new Rectangle(20, 16, 40, 40), Theme.Radius, Theme.Selected);
            Theme.Mark(g, 20, 16, 40);
            Theme.TextLine(g, Shell.Title, Theme.Heading, new Rectangle(68, 13, Theme.CategoryWidth - 70, 26), Theme.Text);
            Theme.TextLine(g, Shell.Subtitle ?? Shell.L("Recovery tools", "Strumenti di recupero"), Theme.Small, new Rectangle(69, 39, Theme.CategoryWidth - 70, 18), Theme.Dim);
            Theme.FillRound(g, searchFrame, Theme.Radius, Theme.Input);
            Theme.StrokeRound(g, searchFrame, Theme.Radius, search.Focused ? Theme.Mint : Theme.Line);
            using (Pen p = new Pen(Theme.Mint, 1.8f))
            {
                int cx = searchFrame.X + 22, cy = searchFrame.Y + searchFrame.Height / 2 - 1;
                g.DrawEllipse(p, cx - 6, cy - 6, 11, 11); g.DrawLine(p, cx + 4, cy + 4, cx + 9, cy + 9);
            }
            Theme.Pill(g, "Ctrl+F", searchFrame.Right - 58, searchFrame.Y + (searchFrame.Height - 20) / 2, Theme.Ink);
            // The rail.
            Theme.TextLine(g, Shell.L("EXPLORE", "ESPLORA"), Theme.SmallBold, new Rectangle(22, bodyTop + 12, Theme.CategoryWidth - 30, 20), Theme.Faint);
            int hy = bodyBottom - 62;
            if (hy > cats.Bottom)
            {
                Theme.HLine(g, 22, Theme.CategoryWidth - 20, hy - 10);
                int w = Theme.Pill(g, "Win", 22, hy, Theme.MenuSide);
                Theme.TextLine(g, Shell.L("Open Start", "Apri Start"), Theme.Small, new Rectangle(84, hy, Theme.CategoryWidth - 90, 20), Theme.Dim);
                Item first = null; foreach (Item it in items) if (it.WinKey != null) { first = it; break; }
                if (first != null)
                {
                    Theme.Pill(g, "Win+" + first.WinKey.ToUpperInvariant(), 22, hy + 26, Theme.MenuSide);
                    Theme.TextLine(g, first.Name, Theme.Small, new Rectangle(84, hy + 26, Theme.CategoryWidth - 90, 20), Theme.Dim);
                }
            }
            // The page: what is listed, and how many.
            int px = Theme.CategoryWidth + 20;
            Theme.TextLine(g, heading, Theme.Title, new Rectangle(px - 3, bodyTop + 12, Width - px - 140, 34), Theme.Text);
            Theme.TextRight(g, count, Theme.Small, new Rectangle(Width - 150, bodyTop + 18, 130, 22), Theme.Dim);
            Theme.TextLine(g, note, Theme.Small, new Rectangle(px, bodyTop + 46, Width - px - 20, 18), Theme.Dim);
            // Footer.
            Theme.HLine(g, 0, Width, bodyBottom);
            int ex = run.Right + 20, ey = bodyBottom + (Theme.MenuFooter - 20) / 2;
            int ew = Theme.Pill(g, "Esc", ex, ey, Theme.Deep);
            Theme.TextLine(g, Searching ? Shell.L("clears the search", "svuota la ricerca") : Shell.L("closes Start", "chiude Start"), Theme.Small, new Rectangle(ex + ew + 6, ey, 150, 20), Theme.Dim);
            Theme.WindowFrame(g, ClientRectangle);
        }
        /// <summary>Opens at once with what it already knows; the drives are looked at again in the background
        /// (a slow stick or an ISO read through Ventoy must not hold the menu), and the list changes only if
        /// something really changed.</summary>
        public void Open()
        {
            Rectangle s = Display.Bounds();
            Size = new Size(Math.Min(Theme.MenuWidth, s.Width - 32), Math.Min(Theme.MenuHeight, s.Height - Theme.BarHeight - 24));
            LayoutParts(); Theme.RoundWindow(this);
            Location = new Point(s.Left + 16, s.Bottom - Theme.BarHeight - Height - 12);
            if (search.Text.Length > 0) search.Text = "";
            Show(); Activate(); search.Focus();
            RefreshInBackground();   // after Show: the answer comes back through this window
        }
        private void LayoutParts()
        {
            searchFrame = new Rectangle(Theme.CategoryWidth + 2, 14, Width - Theme.CategoryWidth - 24, 44);
            search.Bounds = new Rectangle(searchFrame.X + 46, searchFrame.Y + (searchFrame.Height - search.PreferredHeight) / 2, searchFrame.Width - 46 - 70, search.PreferredHeight);
            int top = Theme.MenuHeader + 40, bottom = Height - Theme.MenuFooter;
            cats.Bounds = new Rectangle(10, top, Theme.CategoryWidth - 20, Math.Max(1, bottom - top - 76));
            int ptop = Theme.MenuHeader + 76;
            progs.Bounds = new Rectangle(Theme.CategoryWidth + 20, ptop, Math.Max(1, Width - Theme.CategoryWidth - 40), Math.Max(1, bottom - ptop - 8));
            int y = bottom + 11, h = Theme.MenuFooter - 22;
            run.Bounds = new Rectangle(16, y, 178, h);
            off.Bounds = new Rectangle(Width - 16 - 110, y, 110, h);
            reboot.Bounds = new Rectangle(off.Left - 8 - 110, y, 110, h);
            quit.Bounds = new Rectangle(reboot.Left - 8 - 104, y, 104, h);
        }
        private bool refreshing;
        private string signature = "";
        private void RefreshInBackground()
        {
            if (refreshing) return;
            refreshing = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Item> fresh = null; string sig = null;
                try { fresh = Shell.CurrentItems(); sig = Shell.Signature(fresh); }
                catch (Exception e) { Shell.Log("refresh: " + e.Message); }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        refreshing = false;
                        if (fresh != null && sig != signature) Apply(fresh);
                    });
                }
                catch { refreshing = false; }
            });
        }
        public void Reload() { Apply(Shell.CurrentItems()); }
        private void Apply(List<Item> fresh)
        {
            string keep = cats.SelectedEntry == null ? null : cats.SelectedEntry.Text;
            items = fresh; signature = Shell.Signature(items); desktop.SetItems(items);
            cats.ClearEntries();
            List<string> names = new List<string>();
            foreach (Item it in items)
            {
                if (names.Contains(it.Category)) continue;
                names.Add(it.Category);
                MenuList.Entry entry = new MenuList.Entry(); entry.Text = it.Category;
                entry.Image = Shell.CategoryIcon(it.Category, Theme.IconSize) ?? Shell.NamedIcon(it.Category == Shell.ScanCategory ? "usb" : "tools", Theme.IconSize);
                cats.Entries.Add(entry); // Named images are borrowed from Shell.
            }
            cats.UpdateEntries();
            // Start opens on the category that has the featured tool: what to do first is what you see first.
            int open = keep == null ? -1 : names.IndexOf(keep);
            if (open < 0) foreach (Item it in items) if (it.Featured) { open = names.IndexOf(it.Category); break; }
            if (names.Count > 0) cats.SelectQuietly(Math.Max(0, open));
            Fill(); Invalidate();
        }
        public Item ByWinKey(string key)
        {
            foreach (Item it in items) if (string.Equals(it.WinKey, key, StringComparison.OrdinalIgnoreCase)) return it;
            return null;
        }
        public Item NetworkHelper()
        {
            foreach (Item it in items) if (it.NetworkHelp) return it;
            return null;
        }
        private static bool Matches(Item it, string[] words)
        {
            foreach (string w in words)
                if (it.Name.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) < 0 && it.Category.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) < 0
                    && (it.Hint == null || it.Hint.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) < 0)) return false;
            return true;
        }
        /// <summary>The right side: the tools of the category, the featured one first and taller; or, while
        /// something is typed, every tool that has all the words, with its category beside it.</summary>
        private void Fill()
        {
            progs.ClearEntries();
            string q = search.Text.Trim();
            if (q.Length > 0)
            {
                string[] words = q.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (Item it in items)
                {
                    if (!Matches(it, words)) continue;
                    MenuList.Entry entry = new MenuList.Entry(); entry.Text = it.Name; entry.Item = it; entry.Sub = it.Category;
                    entry.Image = Theme.CopyItemIcon(it, Theme.IconSize); entry.OwnImage = true; progs.Entries.Add(entry);
                }
                heading = Shell.L("Results", "Risultati"); note = Shell.L("In every category. Enter starts the first one.", "In tutte le categorie. Invio avvia il primo.");
                progs.EmptyText = Shell.L("No tool has \u201C", "Nessuno strumento con \u201C") + q + "\u201D";
                progs.UpdateEntries(); if (progs.Entries.Count > 0) progs.SelectQuietly(0);
            }
            else
            {
                string cat = cats.SelectedEntry == null ? null : cats.SelectedEntry.Text;
                bool featured = false;
                foreach (Item it in items)
                {
                    if (it.Category != cat || !it.Featured) continue;
                    MenuList.Entry entry = new MenuList.Entry(); entry.Text = it.Name; entry.Item = it; entry.Featured = true;
                    entry.Sub = it.Hint ?? Shell.L("Do this first", "Da fare per prima cosa");
                    entry.Image = Theme.CopyItemIcon(it, 28); entry.OwnImage = true; progs.Entries.Add(entry); featured = true;
                }
                foreach (Item it in items)
                {
                    if (it.Category != cat || it.Featured) continue;
                    MenuList.Entry entry = new MenuList.Entry(); entry.Text = it.Name; entry.Item = it;
                    entry.Image = Theme.CopyItemIcon(it, Theme.IconSize); entry.OwnImage = true; progs.Entries.Add(entry);
                }
                heading = cat ?? Shell.L("Tools", "Strumenti");
                note = featured ? Shell.L("Your files first. Then, the repair.", "Prima i tuoi file. Poi, la riparazione.") : "";
                progs.EmptyText = Shell.L("Nothing here", "Qui non c'\u00E8 niente");
                progs.UpdateEntries();
            }
            int n = progs.Entries.Count;
            count = n == 1 ? Shell.L("1 tool", "1 strumento") : n + Shell.L(" tools", " strumenti");
            Invalidate(new Rectangle(Theme.CategoryWidth, Theme.MenuHeader, Width - Theme.CategoryWidth, 76));
            Invalidate(new Rectangle(0, Height - Theme.MenuFooter, Width, Theme.MenuFooter));
        }
        private void Power(string cmd, string question)
        {
            Hide();
            if (MessageBox.Show(question, Shell.Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) Shell.RunLine(cmd);
        }
        private void Pick(Item it) { Hide(); if (it != null) Shell.Launch(it); }
    }

    /// <summary>Win+R, using the same surfaces, focus accent and rounded buttons as Start.</summary>
    internal sealed class RunForm : Form
    {
        private static RunForm current;
        private readonly TextBox command = new TextBox();
        private Point dragOrigin;
        private bool dragging;
        private Rectangle inputFrame;
        public static void Open()
        {
            if (current != null && !current.IsDisposed) { current.Activate(); return; }
            current = new RunForm(); current.Show();
        }
        private RunForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Text = Shell.L("Run", "Esegui"); FormBorderStyle = FormBorderStyle.None; MaximizeBox = false; MinimizeBox = false;
            ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(Theme.RunWidth, Theme.RunHeight); Font = Theme.Ui; BackColor = Theme.MenuBack;
            Rectangle s = Display.Bounds();
            Location = new Point(s.Left + Theme.Gap, s.Bottom - Theme.BarHeight - Height - Theme.Gap);
            inputFrame = new Rectangle(20, 112, ClientSize.Width - 40, 42);
            command.BorderStyle = BorderStyle.None; command.Font = Theme.Ui; command.BackColor = Theme.Input; command.ForeColor = Theme.Text;
            command.Bounds = new Rectangle(inputFrame.X + 12, inputFrame.Y + (inputFrame.Height - command.PreferredHeight) / 2, inputFrame.Width - 24, command.PreferredHeight);
            command.AccessibleName = Shell.L("Program, folder or command", "Programma, cartella o comando"); command.TabIndex = 0;
            command.GotFocus += delegate { Invalidate(inputFrame); }; command.LostFocus += delegate { Invalidate(inputFrame); };
            ShellButton ok = new ShellButton(); ok.Text = Shell.L("Run", "Esegui"); ok.Image = Shell.NamedIcon("run", Theme.IconSize); ok.Active = true;
            ok.Bounds = new Rectangle(Width - 244, 174, 108, 36); ok.TabIndex = 1;
            ShellButton no = new ShellButton(); no.Text = Shell.L("Cancel", "Annulla"); no.Bounds = new Rectangle(Width - 128, 174, 108, 36); no.TabIndex = 2;
            ShellButton close = new ShellButton(); close.Text = ""; close.Image = Shell.NamedIcon("close", 16); close.AccentColor = Theme.Coral;
            close.Bounds = new Rectangle(Width - 48, 16, 30, 30); close.AccessibleName = Shell.L("Close", "Chiudi"); close.TabIndex = 3;
            ok.Click += delegate { string line = command.Text; Close(); Shell.RunLine(line); };
            no.Click += delegate { Close(); }; close.Click += delegate { Close(); };
            AcceptButton = ok; CancelButton = no;
            Controls.Add(command); Controls.Add(ok); Controls.Add(no); Controls.Add(close);
            Theme.RoundWindow(this);
            Shown += delegate { Activate(); command.Focus(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.FillRound(g, new Rectangle(20, 20, 40, 40), Theme.Radius, Theme.Selected);
            Image icon = Shell.NamedIcon("run", Theme.IconSize);
            if (icon != null) g.DrawImageUnscaled(icon, 28, 28);
            Theme.TextLine(g, Text, Theme.Heading, new Rectangle(74, 20, Width - 140, 40), Theme.Text);
            Theme.TextLine(g, Shell.L("Program, folder or command:", "Programma, cartella o comando:"), Theme.Ui, new Rectangle(20, 76, Width - 40, 26), Theme.Dim);
            Theme.FillRound(g, inputFrame, Theme.Radius, Theme.Input);
            Theme.StrokeRound(g, inputFrame, Theme.Radius, command.Focused ? Theme.Mint : Theme.Line);
            Theme.WindowFrame(g, ClientRectangle);
        }
        // A borderless dialog still has a draggable header; no extra native dependencies.
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < 68) { dragging = true; dragOrigin = e.Location; Capture = true; }
            base.OnMouseDown(e);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) { Point p = PointToScreen(e.Location); Location = new Point(p.X - dragOrigin.X, p.Y - dragOrigin.Y); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { dragging = false; Capture = false; base.OnMouseUp(e); }
        protected override void OnMouseCaptureChanged(EventArgs e) { dragging = false; base.OnMouseCaptureChanged(e); }
    }

    internal static class Program
    {
        private static Native.HookProc hookProc;    // kept alive: the hook holds only a native pointer
        private static IntPtr hook = IntPtr.Zero;
        private static bool winDown, winUsed;
        private static TaskbarForm bar;
        private static StartForm startMenu;
        private static DesktopForm desk;

        /// <summary>The screen has another size: the room left to the windows, the desktop and the bar follow.</summary>
        internal static void ScreenChanged()
        {
            Rectangle scr = Display.Bounds();
            Native.RECT area = new Native.RECT(); area.Right = scr.Width; area.Bottom = scr.Height - Theme.BarHeight;
            Native.SystemParametersInfo(Native.SPI_SETWORKAREA, 0, ref area, Native.SPIF_SENDCHANGE);
            if (startMenu != null && startMenu.Visible) startMenu.Hide();
            if (desk != null && !desk.IsDisposed) desk.Bounds = scr;
            if (bar != null && !bar.IsDisposed) bar.Relayout();
            Shell.Log("screen now " + scr.Width + "x" + scr.Height);
        }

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
                Rectangle scr = Display.Bounds();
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

                desk = new DesktopForm();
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
                    // (the whole screen of now, if the resolution was changed meanwhile)
                    Rectangle now = Display.Bounds();
                    if (now.Width != scr.Width || now.Height != scr.Height) { old.Left = 0; old.Top = 0; old.Right = now.Width; old.Bottom = now.Height; }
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
