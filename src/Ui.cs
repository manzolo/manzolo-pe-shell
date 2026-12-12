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
    /// <summary>All visual tokens and drawing primitives. Surfaces are opaque: no DWM required.</summary>
    internal static class Theme
    {
        public static readonly Color Ink = Color.FromArgb(24, 44, 64);
        public static readonly Color Mint = Color.FromArgb(131, 228, 196);
        public static readonly Color Amber = Color.FromArgb(255, 213, 138);
        public static readonly Color Coral = Color.FromArgb(255, 181, 167);
        public static readonly Color Pale = Color.FromArgb(244, 248, 252);
        public static readonly Color Transparent = Color.Transparent;
        public static readonly Color ClearInk = Color.FromArgb(0, Ink);
        public static readonly Color Text = Pale;
        public static readonly Color Dim = Color.FromArgb(170, 190, 204);
        public static readonly Color Bar = Color.FromArgb(22, 38, 53);
        public static readonly Color BarTop = Color.FromArgb(36, 57, 74);
        public static readonly Color Surface = Color.FromArgb(34, 54, 72);
        public static readonly Color Hot = Color.FromArgb(47, 70, 87);
        public static readonly Color Pressed = Color.FromArgb(53, 87, 94);
        public static readonly Color Selected = Color.FromArgb(42, 77, 83);
        public static readonly Color MenuBack = Ink;
        public static readonly Color MenuSide = Color.FromArgb(21, 39, 56);
        public static readonly Color Line = Color.FromArgb(62, 83, 100);
        public static readonly Color ScrollThumb = Color.FromArgb(92, 116, 132);
        public static readonly Color Input = Color.FromArgb(17, 33, 48);
        public static readonly Color DesktopTint = Color.FromArgb(85, Ink);
        public static readonly Color DesktopHot = Color.FromArgb(24, Pale);
        public static readonly Color DesktopSelected = Color.FromArgb(46, Pale);
        public static readonly Color DesktopBorder = Color.FromArgb(105, Mint);
        public static readonly Color LabelShadow = Color.FromArgb(100, 8, 20, 32);
        public static readonly Color LabelSoftShadow = Color.FromArgb(32, 8, 20, 32);
        public static readonly Color DesktopTitle = Color.FromArgb(85, Pale);
        public static readonly Color Pattern = Color.FromArgb(9, Pale);
        public static readonly Color GlowMint = Color.FromArgb(56, Mint);
        public static readonly Color GlowPale = Color.FromArgb(24, Pale);
        public static readonly Color GlowAmber = Color.FromArgb(18, Amber);
        public static readonly Color Vignette = Color.FromArgb(78, Ink);

        public const int Radius = 10, WindowRadius = 18, IndicatorRadius = 1, BarHeight = 56, Gap = 8;
        public const int MenuWidth = 608, MenuHeight = 558, MenuHeader = 76, MenuFooter = 76;
        public const int CategoryWidth = 214, RowHeight = 48, IconSize = 24;
        public const int ScrollWidth = 6, ScrollMinThumb = 28;
        public const int StartWidth = 54, StatusWidth = 300, ClockWidth = 104, TaskMaxWidth = 208;
        public const int DesktopCellWidth = 104, DesktopCellHeight = 96, DesktopIconSize = 32;
        public const int DesktopMargin = 20, PatternStep = 48;
        public const int RunWidth = 464, RunHeight = 230;
        // WinPE's Segoe UI may have only italic/bold faces; Tahoma has both regular and bold.
        public static readonly string Face = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "segoeui.ttf")) ? "Segoe UI" : "Tahoma";
        public static readonly Font Ui = new Font(Face, 9.5f);
        public static readonly Font UiBold = new Font(Face, 10f, FontStyle.Bold);
        public static readonly Font Small = new Font(Face, 8.25f);
        public static readonly Font Heading = new Font(Face, 15f, FontStyle.Bold);
        public static readonly Font Big = new Font(Face, 26f, FontStyle.Bold);
        public const TextFormatFlags TextFlags = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) return p;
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
        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color color)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius)) using (Pen pen = new Pen(color)) g.DrawPath(pen, p);
        }
        public static void RoundWindow(Form f)
        {
            Region old = f.Region;
            using (GraphicsPath p = Round(f.ClientRectangle, WindowRadius)) f.Region = new Region(p);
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
        public static void Glow(Graphics g, Rectangle r, Color color)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (PathGradientBrush b = new PathGradientBrush(p))
                {
                    b.CenterColor = color; b.SurroundColors = new Color[] { Color.FromArgb(0, color) };
                    g.FillPath(b, p);
                }
            }
        }
        // Views own these copies. Item.Img allocates executable bitmaps; never call it from paint.
        // Named PNGs and Item.Icon are borrowed from Shell and must not be disposed by a view.
        public static Image CopyItemIcon(Item item, int size)
        {
            string name = item.IconName;
            if (name == null && item.Resolved != null && !item.Resolved.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = "script";
            Image named = Shell.NamedIcon(name, size);
            if (named != null) return new Bitmap(named, size, size);
            try
            {
                if (item.Icon != null) using (Bitmap full = item.Icon.ToBitmap()) return new Bitmap(full, size, size);
            }
            catch { }
            named = Shell.NamedIcon("program", size);
            if (named != null) return new Bitmap(named, size, size);
            using (Bitmap full = SystemIcons.Application.ToBitmap()) return new Bitmap(full, size, size);
        }
    }

    /// <summary>Native button semantics (including AcceptButton), with a wholly painted surface.</summary>
    internal sealed class ShellButton : Button
    {
        private bool hot, pressed, active;
        public Color AccentColor = Theme.Mint;
        public bool Underline, AlignLeft, Ghost;   // Ghost: no shape until the mouse is over it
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
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            if (!Ghost || pressed || hot || active) Theme.FillRound(g, r, Theme.Radius, pressed ? Theme.Pressed : hot ? Theme.Hot : active ? Theme.Selected : Theme.Surface);
            if (active || hot) Theme.StrokeRound(g, r, Theme.Radius, active ? AccentColor : Theme.Line);
            int iw = Image == null ? 0 : Image.Width;
            int tw = TextRenderer.MeasureText(Text, Font).Width;
            int x = AlignLeft ? 12 : Math.Max(10, (Width - tw - (iw == 0 ? 0 : iw + Theme.Gap)) / 2);
            if (Text.Length == 0 && iw > 0) x = (Width - iw) / 2;
            if (Image != null)
            {
                g.DrawImage(Image, new Rectangle(x, (Height - Image.Height) / 2, iw, Image.Height));
                x += iw + Theme.Gap;
            }
            Theme.TextLine(g, Text, Font, new Rectangle(x, 0, Width - x - 10, Height - 2), Enabled ? ForeColor : Theme.Dim);
            if (active && Underline) Theme.FillRound(g, new Rectangle(12, Height - 5, Math.Max(0, Width - 24), 3), Theme.IndicatorRadius, AccentColor);
            if (Focused && ShowFocusCues) Theme.StrokeRound(g, new Rectangle(4, 4, Width - 9, Height - 9), Theme.Radius - 3, AccentColor);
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

    internal sealed class BufferedFlowPanel : FlowLayoutPanel
    {
        public BufferedFlowPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Transparent;
        }
    }

    /// <summary>Fixed-height painted rows, with wheel, scrollbar and keyboard navigation.</summary>
    internal sealed class MenuList : Control
    {
        internal sealed class Entry
        {
            public string Text;
            public Image Image;
            public Item Item;
            public bool OwnImage;
        }
        public readonly List<Entry> Entries = new List<Entry>();
        private readonly ToolTip tip = new ToolTip();
        private int selected = -1, hot = -1, first, dragOffset, mouseRow = -1;
        private bool scrolling;
        public bool SelectOnHover;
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
        private int PageRows { get { return Math.Max(1, Height / Theme.RowHeight); } }
        private bool HasScroll { get { return Entries.Count > PageRows; } }
        private int RowWidth { get { return Width - (HasScroll ? Theme.ScrollWidth + Theme.Gap : 0); } }
        private Rectangle ScrollTrack { get { return new Rectangle(Width - Theme.ScrollWidth - 3, 3, Theme.ScrollWidth, Math.Max(1, Height - 6)); } }
        private Rectangle ScrollThumb
        {
            get
            {
                Rectangle track = ScrollTrack;
                int height = Math.Min(track.Height, Math.Max(Theme.ScrollMinThumb, track.Height * PageRows / Math.Max(1, Entries.Count)));
                int y = track.Top + (track.Height - height) * first / Math.Max(1, Entries.Count - PageRows);
                return new Rectangle(track.Left, y, track.Width, height);
            }
        }
        private void SetFirst(int value)
        {
            int next = Math.Max(0, Math.Min(Math.Max(0, Entries.Count - PageRows), value));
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
        public void UpdateEntries()
        {
            SetFirst(0); Invalidate();
        }
        private void EnsureVisible()
        {
            if (selected < 0) return;
            if (selected < first) SetFirst(selected);
            else if (selected >= first + PageRows) SetFirst(selected - PageRows + 1);
        }
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Entries != null) SetFirst(first);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            int width = RowWidth;
            if (Entries.Count == 0) Theme.TextLine(g, EmptyText, Theme.Ui, new Rectangle(12, 12, width - 24, Theme.RowHeight), Theme.Dim);
            for (int i = first; i < Entries.Count; i++)
            {
                int y = (i - first) * Theme.RowHeight;
                if (y >= Height) break;
                Rectangle r = new Rectangle(3, y + 3, width - 6, Theme.RowHeight - 6);
                bool sel = i == selected;
                if (sel || i == hot) Theme.FillRound(g, r, Theme.Radius, sel ? Theme.Selected : Theme.Hot);
                if (sel) Theme.FillRound(g, new Rectangle(5, y + 15, 3, Theme.RowHeight - 30), Theme.IndicatorRadius, Theme.Mint);
                Entry entry = Entries[i];
                if (entry.Image != null) g.DrawImage(entry.Image, new Rectangle(15, y + (Theme.RowHeight - Theme.IconSize) / 2, Theme.IconSize, Theme.IconSize));
                Theme.TextLine(g, entry.Text, Theme.Ui,   // not bold when selected: the longest category must still fit
                   
                    new Rectangle(49, y, width - 61, Theme.RowHeight), Theme.Text);
                if (sel && Focused && ShowFocusCues) Theme.StrokeRound(g, r, Theme.Radius, Theme.Mint);
            }
            if (HasScroll)
            {
                Theme.FillRound(g, ScrollTrack, Theme.Radius, Theme.Surface);
                Theme.FillRound(g, ScrollThumb, Theme.Radius, scrolling ? Theme.Mint : Theme.ScrollThumb);
            }
        }
        private int Hit(Point p)
        {
            int width = RowWidth;
            if (p.X < 0 || p.X >= width || p.Y < 0 || p.Y >= Height) return -1;
            int index = first + p.Y / Theme.RowHeight;
            return index < Entries.Count ? index : -1;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (scrolling)
            {
                Rectangle track = ScrollTrack, thumb = ScrollThumb;
                int travel = track.Height - thumb.Height;
                if (travel > 0) SetFirst((int)Math.Round((e.Y - track.Top - dragOffset) * (double)(Entries.Count - PageRows) / travel));
                base.OnMouseMove(e); return;
            }
            int index = Hit(e.Location);
            if (hot != index)
            {
                hot = index; Invalidate();
                tip.SetToolTip(this, index < 0 ? "" : Entries[index].Item == null ? Entries[index].Text : Entries[index].Item.Resolved);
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
                else SetFirst(first + (e.Y < thumb.Top ? -PageRows : PageRows));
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
            if (lines < 0) lines = PageRows;
            SetFirst(first - steps * lines);
            base.OnMouseWheel(e);
        }
        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Up || key == Keys.Down || key == Keys.Left || key == Keys.Right || key == Keys.Home || key == Keys.End || key == Keys.PageUp || key == Keys.PageDown || key == Keys.Enter || key == Keys.Space) return true;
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
                case Keys.PageUp: next -= PageRows; break;
                case Keys.PageDown: next += PageRows; break;
                case Keys.Enter:
                case Keys.Space:
                    if (SelectedEntry != null && ItemActivated != null) ItemActivated(this, EventArgs.Empty);
                    e.Handled = true; e.SuppressKeyPress = true; break;
            }
            if (next != selected) { SelectedIndex = Math.Max(0, Math.Min(Entries.Count - 1, next)); e.Handled = true; }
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

    /// <summary>Always the bottom window. Background and item icons are cached outside paint.</summary>
    internal sealed class DesktopForm : Form
    {
        private sealed class Cell { public Rectangle R; public Item It; public Image Image; }
        private readonly List<Cell> cells = new List<Cell>();
        private Cell selected, hot;
        private Image wallpaper;
        private Bitmap background;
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
        private void ClearCells()
        {
            foreach (Cell c in cells) if (c.Image != null) c.Image.Dispose();
            cells.Clear(); selected = null; hot = null;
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
        private void LayoutCells()
        {
            int x = Theme.DesktopMargin, y = Theme.DesktopMargin;
            foreach (Cell c in cells)
            {
                c.R = new Rectangle(x, y, Theme.DesktopCellWidth, Theme.DesktopCellHeight);
                y += Theme.DesktopCellHeight + Theme.Gap;
                if (y + Theme.DesktopCellHeight > Height - Theme.BarHeight - Theme.DesktopMargin) { y = Theme.DesktopMargin; x += Theme.DesktopCellWidth + Theme.Gap; }
            }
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
                    Theme.Glow(g, new Rectangle(Width / 8, -Height / 3, Width, Height * 3 / 2), Theme.GlowMint);
                    Theme.Glow(g, new Rectangle(Width / 2, Height / 3, Width, Height), Theme.GlowAmber);
                    Theme.Glow(g, new Rectangle(Width / 4, Height / 5, Width * 3 / 4, Height), Theme.GlowPale);
                    using (Pen pen = new Pen(Theme.Pattern))
                        for (int x = -Height; x < Width; x += Theme.PatternStep) g.DrawLine(pen, x, Height, x + Height, 0);
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddEllipse(-Width / 2, -Height / 2, Width * 2, Height * 2);
                        using (PathGradientBrush b = new PathGradientBrush(p))
                        {
                            b.CenterColor = Theme.ClearInk; b.SurroundColors = new Color[] { Theme.Vignette };
                            g.FillRectangle(b, ClientRectangle);
                        }
                    }
                }
                using (SolidBrush b = new SolidBrush(Theme.DesktopTitle))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Far; sf.LineAlignment = StringAlignment.Far; sf.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(Shell.Title, Theme.Big, b, new RectangleF(28, Height - Theme.BarHeight - 100, Math.Max(1, Width - 56), 72), sf);
                }
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            CacheBackground(); Graphics g = e.Graphics;
            if (background != null) g.DrawImageUnscaled(background, 0, 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using (StringFormat sf = new StringFormat())
            using (SolidBrush shadow = new SolidBrush(Theme.LabelShadow))
            using (SolidBrush soft = new SolidBrush(Theme.LabelSoftShadow))
            using (SolidBrush text = new SolidBrush(Theme.Text))
            {
                sf.Alignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter;
                foreach (Cell c in cells)
                {
                    if (c == selected || c == hot)
                    {
                        Theme.FillRound(g, c.R, Theme.Radius, c == selected ? Theme.DesktopSelected : Theme.DesktopHot);
                        if (c == selected) Theme.StrokeRound(g, c.R, Theme.Radius, Theme.DesktopBorder);
                    }
                    if (c.Image != null) g.DrawImageUnscaled(c.Image, c.R.X + (c.R.Width - Theme.DesktopIconSize) / 2, c.R.Y + 10);
                    RectangleF tr = new RectangleF(c.R.X + 3, c.R.Y + 50, c.R.Width - 6, c.R.Height - 52);
                    RectangleF sr = tr; sr.Offset(0, 2); g.DrawString(c.It.Name, Theme.Ui, soft, sr, sf);
                    sr.Offset(-1, -1); g.DrawString(c.It.Name, Theme.Ui, soft, sr, sf);
                    sr.Offset(2, 0); g.DrawString(c.It.Name, Theme.Ui, soft, sr, sf);
                    sr = tr; sr.Offset(0, 1); g.DrawString(c.It.Name, Theme.Ui, shadow, sr, sf);
                    g.DrawString(c.It.Name, Theme.Ui, text, tr, sf);
                }
            }
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }
        private Cell Hit(Point p) { foreach (Cell c in cells) if (c.R.Contains(p)) return c; return null; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cell next = Hit(e.Location);
            if (hot != next) { Cell old = hot; hot = next; if (old != null) Invalidate(old.R); if (hot != null) Invalidate(hot.R); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { if (hot != null) { Invalidate(hot.R); hot = null; } base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { selected = Hit(e.Location); Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            Cell c = Hit(e.Location); if (c != null) Shell.Launch(c.It); base.OnMouseDoubleClick(e);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { ClearCells(); if (background != null) background.Dispose(); if (wallpaper != null) wallpaper.Dispose(); }
            base.Dispose(disposing);
        }
    }

    /// <summary>The nonactivating bar retains window ordering and the lastFront minimise rule.</summary>
    internal sealed class TaskbarForm : Form
    {
        private readonly ShellButton start;
        private readonly BufferedFlowPanel windows = new BufferedFlowPanel();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly Dictionary<IntPtr, Image> icons = new Dictionary<IntPtr, Image>();
        private readonly ToolTip tip = new ToolTip();
        private string signature = "", networkText = "", timeText = "", dateText = "";
        private Rectangle statusBounds;
        private IntPtr lastFront = IntPtr.Zero;
        private int tick;
        public StartForm StartMenu;
        public IntPtr HiddenConsole = IntPtr.Zero;
        private readonly uint myPid = (uint)Process.GetCurrentProcess().Id;

        public TaskbarForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Text = Shell.Title + " taskbar"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; BackColor = Theme.Bar;
            Rectangle s = Screen.PrimaryScreen.Bounds;
            Bounds = new Rectangle(s.Left, s.Bottom - Theme.BarHeight, s.Width, Theme.BarHeight);
            // The mark alone, larger, with no box around it until the mouse is over it: the way current desktops do.
            start = new ShellButton(); start.Text = ""; start.AccessibleName = "Start"; start.Ghost = true;
            start.TabStop = false; start.Image = Shell.NamedIcon("start", 32) ?? Shell.NamedIcon("start", Theme.IconSize);
            if (start.Image == null) start.Text = "Start";
            start.Bounds = new Rectangle(Theme.Gap, 5, Theme.StartWidth, Theme.BarHeight - 10);
            tip.SetToolTip(start, "Start");
            start.Click += delegate { ToggleStart(); };
            Controls.Add(start);
            int statusWidth = Math.Min(Theme.StatusWidth, Math.Max(Theme.ClockWidth + 100, Width / 3));
            statusBounds = new Rectangle(Width - statusWidth, 0, statusWidth, Height);
            windows.Location = new Point(start.Right + Theme.Gap, Theme.Gap);
            windows.Size = new Size(Math.Max(1, statusBounds.Left - windows.Left - Theme.Gap), Theme.BarHeight - Theme.Gap * 2);
            windows.WrapContents = false;
            Controls.Add(windows);
            timer.Interval = 700; timer.Tick += delegate { Refresh_(); }; timer.Start();
            Refresh_();
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE; return cp; }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (LinearGradientBrush b = new LinearGradientBrush(ClientRectangle, Theme.BarTop, Theme.Bar, 90f)) e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (Pen p = new Pen(Theme.Line))
            {
                g.DrawLine(p, 0, 0, Width, 0);
                g.DrawLine(p, Width - Theme.ClockWidth - Theme.Gap, 15, Width - Theme.ClockWidth - Theme.Gap, Height - 15);
            }
            int clockX = Width - Theme.ClockWidth;
            TextRenderer.DrawText(g, timeText, Theme.UiBold, new Rectangle(clockX, 7, Theme.ClockWidth - Theme.Gap, 23), Theme.Text, Theme.TextFlags | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, dateText, Theme.Small, new Rectangle(clockX, 30, Theme.ClockWidth - Theme.Gap, 19), Theme.Dim, Theme.TextFlags | TextFormatFlags.HorizontalCenter);
            // Network: a small plate right next to the clock, a dot that says at a glance if there is an address.
            bool online = networkText.Length > 0 && char.IsDigit(networkText[0]);
            int tw = TextRenderer.MeasureText(networkText, Theme.Small).Width;
            int plateW = Math.Min(tw + 34, statusBounds.Width - Theme.ClockWidth - 20);
            Rectangle plate = new Rectangle(clockX - Theme.Gap - 12 - plateW, 14, plateW, Height - 28);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.FillRound(g, plate, plate.Height / 2, Theme.Surface);
            using (SolidBrush dot = new SolidBrush(online ? Theme.Mint : Theme.Coral)) g.FillEllipse(dot, plate.X + 11, plate.Y + (plate.Height - 8) / 2, 8, 8);
            Theme.TextLine(g, networkText, Theme.Small, new Rectangle(plate.X + 25, plate.Y, plate.Width - 30, plate.Height), online ? Theme.Text : Theme.Dim);
        }
        public void ToggleStart()
        {
            if (StartMenu == null) return;
            if (StartMenu.Visible) StartMenu.Hide(); else StartMenu.Open();
            start.Active = StartMenu.Visible;
        }
        private void Refresh_()
        {
            DateTime n = DateTime.Now;
            string nextTime = n.ToString("HH:mm"), nextDate = n.ToString("dd/MM/yyyy");
            bool statusChanged = nextTime != timeText || nextDate != dateText;
            timeText = nextTime; dateText = nextDate;
            if (tick++ % 7 == 0)
            {
                string nextNetwork = Shell.IpSummary(); statusChanged |= nextNetwork != networkText; networkText = nextNetwork;
                tip.SetToolTip(this, networkText);
            }
            if (statusChanged) Invalidate(statusBounds);
            start.Active = StartMenu != null && StartMenu.Visible;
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
                foreach (Control c in old) { tip.SetToolTip(c, null); c.Dispose(); }   // Clear() alone leaks the buttons
                int w = ordered.Count == 0 ? 180 : Math.Max(60, Math.Min(Theme.TaskMaxWidth, (windows.Width - 4) / ordered.Count - 4));
                foreach (IntPtr h in ordered)
                {
                    ShellButton b = new ShellButton(); b.Text = titles[list.IndexOf(h)];
                    b.TabStop = false; b.AlignLeft = true; b.Underline = true; b.AccessibleName = b.Text;
                    b.Tag = h; b.Size = new Size(w, windows.Height - 2); b.Margin = new Padding(2, 0, 2, 0);
                    b.TextAlign = ContentAlignment.MiddleLeft; b.ImageAlign = ContentAlignment.MiddleLeft;
                    b.TextImageRelation = TextImageRelation.ImageBeforeText; b.AutoEllipsis = true;
                    b.Image = WindowIcon(h);
                    b.Click += WindowClick; tip.SetToolTip(b, b.Text);
                    windows.Controls.Add(b);
                }
                windows.ResumeLayout();
                List<IntPtr> gone = new List<IntPtr>();
                foreach (IntPtr h in icons.Keys) if (!ordered.Contains(h)) gone.Add(h);
                foreach (IntPtr h in gone) { if (icons[h] != null) icons[h].Dispose(); icons.Remove(h); }
            }
            foreach (Control c in windows.Controls)
                ((ShellButton)c).Active = (IntPtr)c.Tag == lastFront && !Native.IsIconic(lastFront);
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
        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Stop(); timer.Dispose(); tip.Dispose(); }
            base.Dispose(disposing); // Buttons release their references before their borrowed images go away.
            if (disposing)
            {
                foreach (Image im in icons.Values) if (im != null) im.Dispose();
                icons.Clear();
            }
        }
    }

    /// <summary>Rounded launcher with a quiet category rail and comfortably spaced program rows.</summary>
    internal sealed class StartForm : Form
    {
        private readonly MenuList cats = new MenuList(), progs = new MenuList();
        private readonly List<ShellButton> actions = new List<ShellButton>();
        private readonly DesktopForm desktop;
        private List<Item> items = new List<Item>();
        private string categoryTitle = "";
        public StartForm(DesktopForm d)
        {
            desktop = d;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = Shell.Title + " start"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; BackColor = Theme.MenuBack; Size = new Size(Theme.MenuWidth, Theme.MenuHeight); KeyPreview = true;
            cats.BackColor = Theme.MenuSide; cats.SelectOnHover = true; cats.TabIndex = 0;
            cats.AccessibleName = Shell.L("Categories", "Categorie");
            cats.SelectionChanged += delegate { ShowCategory(); };
            cats.ItemActivated += delegate { progs.Focus(); };
            cats.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Right) { progs.Focus(); e.Handled = true; } };
            Controls.Add(cats);
            progs.TabIndex = 1; progs.AccessibleName = Shell.L("Programs", "Programmi");
            progs.EmptyText = Shell.L("No programs found", "Nessun programma trovato");
            progs.ItemActivated += delegate { if (progs.SelectedEntry != null) Pick(progs.SelectedEntry.Item); };
            progs.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Left) { cats.Focus(); e.Handled = true; } };
            Controls.Add(progs);
            AddAction("run", Shell.L("Run...", "Esegui..."), Theme.Mint, delegate { Hide(); RunForm.Open(); });
            AddAction("reboot", Shell.L("Reboot", "Riavvia"), Theme.Amber, delegate { Power(Shell.RebootCmd, Shell.L("Reboot the computer?", "Riavviare il computer?")); });
            AddAction("shutdown", Shell.L("Shut down", "Spegni"), Theme.Coral, delegate { Power(Shell.ShutdownCmd, Shell.L("Shut the computer down?", "Spegnere il computer?")); });
            AddAction("close", Shell.L("Close shell", "Chiudi shell"), Theme.Coral, delegate
            {
                Hide();
                if (MessageBox.Show(Shell.L("Close the shell and go back to what started it?", "Chiudere la shell e tornare a chi l'ha avviata?"), Shell.Title,
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) Application.Exit();
            });
            LayoutParts(); Theme.RoundWindow(this);
            Deactivate += delegate { Hide(); };
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { Hide(); e.Handled = true; e.SuppressKeyPress = true; } };
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_TOOLWINDOW; return cp; }
        }
        private void AddAction(string icon, string text, Color accent, EventHandler handler)
        {
            ShellButton b = new ShellButton(); b.Text = text; b.AccessibleName = text;
            b.Font = Theme.Small; b.AccentColor = accent; b.Image = Shell.NamedIcon(icon, Theme.IconSize);
            b.TabIndex = actions.Count + 2; b.Click += handler; actions.Add(b); Controls.Add(b);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle header = new Rectangle(1, 1, Width - 2, Theme.MenuHeader - 1);
            using (LinearGradientBrush b = new LinearGradientBrush(header, Theme.Surface, Theme.MenuBack, 0f)) g.FillRectangle(b, header);
            using (SolidBrush b = new SolidBrush(Theme.MenuSide))
            {
                g.FillRectangle(b, 1, Theme.MenuHeader, Theme.CategoryWidth, Height - Theme.MenuHeader - Theme.MenuFooter);
                g.FillRectangle(b, 1, Height - Theme.MenuFooter, Width - 2, Theme.MenuFooter - 1);
            }
            Theme.FillRound(g, new Rectangle(18, 18, 42, 42), Theme.Radius, Theme.Selected);
            Image mark = Shell.NamedIcon("start", 32);
            if (mark != null) g.DrawImageUnscaled(mark, 23, 23);
            Theme.TextLine(g, Shell.Title, Theme.Heading, new Rectangle(74, 15, Width - 94, 30), Theme.Text);
            Theme.TextLine(g, Shell.L("Your workspace, ready.", "Il tuo spazio, pronto."), Theme.Small, new Rectangle(75, 45, Width - 95, 20), Theme.Dim);
            Theme.TextLine(g, Shell.L("Categories", "Categorie"), Theme.Small, new Rectangle(20, Theme.MenuHeader + 8, Theme.CategoryWidth - 28, 25), Theme.Dim);
            Theme.TextLine(g, categoryTitle, Theme.Small, new Rectangle(Theme.CategoryWidth + 22, Theme.MenuHeader + 8, Width - Theme.CategoryWidth - 42, 25), Theme.Dim);
            using (Pen p = new Pen(Theme.Line))
            {
                g.DrawLine(p, 16, Height - Theme.MenuFooter, Width - 16, Height - Theme.MenuFooter);
                g.DrawLine(p, 16, Theme.MenuHeader, Width - 16, Theme.MenuHeader);
            }
            Theme.WindowFrame(g, ClientRectangle);
        }
        /// <summary>Keep discovery on every open, and clamp to small PE displays.</summary>
        /// <summary>Opens at once with what it already knows; the drives are looked at again in the background
        /// (a slow stick or an ISO read through Ventoy must not hold the menu), and the list changes only if
        /// something really changed.</summary>
        public void Open()
        {
            Rectangle s = Screen.PrimaryScreen.Bounds;
            Size = new Size(Math.Min(Theme.MenuWidth, s.Width - Theme.Gap * 2), Math.Min(Theme.MenuHeight, s.Height - Theme.BarHeight - Theme.Gap * 2));
            LayoutParts(); Theme.RoundWindow(this);
            Location = new Point(s.Left + Theme.Gap, s.Bottom - Theme.BarHeight - Height - Theme.Gap);
            Show(); Activate(); cats.Focus();
            RefreshInBackground();   // after Show: the answer comes back through this window
        }
        private void LayoutParts()
        {
            int top = Theme.MenuHeader + 38;
            int height = Math.Max(1, Height - top - Theme.MenuFooter - Theme.Gap);
            cats.Bounds = new Rectangle(10, top, Theme.CategoryWidth - 20, height);
            progs.Bounds = new Rectangle(Theme.CategoryWidth + 10, top, Math.Max(1, Width - Theme.CategoryWidth - 24), height);
            int width = (Width - 32 - Theme.Gap * 3) / 4;
            for (int i = 0; i < actions.Count; i++) actions[i].Bounds = new Rectangle(16 + i * (width + Theme.Gap), Height - Theme.MenuFooter + 16, width, Theme.MenuFooter - 32);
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
            cats.ClearEntries(); progs.ClearEntries(); categoryTitle = "";
            List<string> names = new List<string>();
            foreach (Item it in items)
            {
                if (names.Contains(it.Category)) continue;
                names.Add(it.Category);
                MenuList.Entry entry = new MenuList.Entry(); entry.Text = it.Category;
                entry.Image = Shell.CategoryIcon(it.Category, Theme.IconSize) ?? Shell.NamedIcon(it.Category == Shell.ScanCategory ? "usb" : "tools", Theme.IconSize);
                cats.Entries.Add(entry); // Named images are borrowed from Shell.
            }
            cats.UpdateEntries(); progs.UpdateEntries();
            if (names.Count > 0) cats.SelectedIndex = Math.Max(0, keep == null ? 0 : names.IndexOf(keep));
            Invalidate();
        }
        public Item ByWinKey(string key)
        {
            foreach (Item it in items) if (string.Equals(it.WinKey, key, StringComparison.OrdinalIgnoreCase)) return it;
            return null;
        }
        private void ShowCategory()
        {
            string cat = cats.SelectedEntry == null ? null : cats.SelectedEntry.Text;
            progs.ClearEntries();
            foreach (Item it in items)
            {
                if (it.Category != cat) continue;
                MenuList.Entry entry = new MenuList.Entry(); entry.Text = it.Name; entry.Item = it;
                entry.Image = Theme.CopyItemIcon(it, Theme.IconSize); entry.OwnImage = true; progs.Entries.Add(entry);
            }
            progs.UpdateEntries(); categoryTitle = cat ?? Shell.L("Programs", "Programmi");
            Invalidate(new Rectangle(Theme.CategoryWidth, Theme.MenuHeader, Width - Theme.CategoryWidth, 38));
        }
        private void Power(string cmd, string question)
        {
            Hide();
            if (MessageBox.Show(question, Shell.Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) Shell.RunLine(cmd);
        }
        private void Pick(Item it) { Hide(); Shell.Launch(it); }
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
            Rectangle s = Screen.PrimaryScreen.Bounds;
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
