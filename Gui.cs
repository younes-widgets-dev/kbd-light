using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KbdLight
{
    interface IFit { int HeightFor(int w); }

    static class Th
    {
        public static float Sc = 1f;
        public static Color Bg = Color.FromArgb(18, 20, 27), Card = Color.FromArgb(28, 31, 41), Card2 = Color.FromArgb(40, 44, 58), Line = Color.FromArgb(58, 63, 82), Text = Color.FromArgb(237, 239, 245), Dim = Color.FromArgb(150, 157, 178), Accent = Color.FromArgb(124, 92, 255), Accent2 = Color.FromArgb(34, 211, 238), Danger = Color.FromArgb(255, 110, 120), Warn = Color.FromArgb(255, 190, 90);
        public static int Dp(double px) { return (int)Math.Round(px * Sc); }
        static Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        public static Font F(double px, bool bold = false) { string k = Dp(px) + (bold ? "b" : ""); Font f; if (!fonts.TryGetValue(k, out f)) { f = new Font("Segoe UI", Dp(px), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); fonts[k] = f; } return f; }
        public static void ClearFonts() { foreach (Font f in fonts.Values) f.Dispose(); fonts.Clear(); }
        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height)); if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
        public static void Smooth(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; }
        public static Color Mix(Color a, Color b, double t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
        public static int TextH(string t, Font f, int w, bool wrap) { if (string.IsNullOrEmpty(t)) return f.Height; TextFormatFlags fl = TextFormatFlags.NoPrefix | TextFormatFlags.Left | (wrap ? TextFormatFlags.WordBreak : 0); return TextRenderer.MeasureText(t, f, new Size(Math.Max(10, w), 0), fl).Height + 2; }
    }

    class Base : Control
    {
        public Base() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true); BackColor = Color.Transparent; }
        protected override void OnMouseWheel(MouseEventArgs e) { Scr.Wheel(this, e.Delta); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
    }

    class Lbl : Base, IFit
    {
        public double Px = 14; public bool Bold, Wrap = true; public Color Col = Th.Text;
        public Lbl(string t, double px = 14, bool bold = false, Color? c = null) { Text = t; Px = px; Bold = bold; if (c.HasValue) Col = c.Value; SetStyle(ControlStyles.Selectable, false); }
        public int HeightFor(int w) { return Th.TextH(Text, Th.F(Px, Bold), w, Wrap) + Th.Dp(2); }
        protected override void OnPaint(PaintEventArgs e) { TextRenderer.DrawText(e.Graphics, Text, Th.F(Px, Bold), ClientRectangle, Enabled ? Col : Th.Dim, TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.Top | (Wrap ? TextFormatFlags.WordBreak : TextFormatFlags.EndEllipsis)); }
    }

    class Stk : Panel, IFit
    {
        public int Pad, Gap; public bool Card; public string Title;
        public Stk(int pad, int gap, bool card = false) { Pad = pad; Gap = gap; Card = card; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; }
        public static int H(Control c, int w) { IFit f = c as IFit; return f != null ? f.HeightFor(w) : c.Height; }
        public int HeightFor(int w)
        {
            int iw = w - 2 * Pad, y = Pad; bool first = true;
            foreach (Control c in Controls) { if (!c.Visible) continue; if (!first) y += Gap; first = false; y += H(c, iw); }
            return y + Pad;
        }
        protected override void OnLayout(LayoutEventArgs e)
        {
            int iw = Width - 2 * Pad, y = Pad; bool first = true;
            foreach (Control c in Controls) { if (!c.Visible) continue; if (!first) y += Gap; first = false; int h = H(c, iw); c.SetBounds(Pad, y, iw, h); y += h; }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (!Card) return; Graphics g = e.Graphics; Th.Smooth(g); RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (GraphicsPath p = Th.Round(r, Th.Dp(14))) { using (SolidBrush b = new SolidBrush(Th.Card)) g.FillPath(b, p); using (Pen pen = new Pen(Th.Line, 1)) g.DrawPath(pen, p); }
        }
        protected override void OnMouseWheel(MouseEventArgs e) { Scr.Wheel(this, e.Delta); }
    }

    class Row : Panel, IFit
    {
        public List<double> Ws = new List<double>(); public int Gap;
        public Row(int gap) { Gap = gap; SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true); BackColor = Color.Transparent; }
        public void Add(Control c, double weight) { Ws.Add(weight); Controls.Add(c); }
        int[] Widths(int w)
        {
            int n = Math.Min(Controls.Count, Ws.Count); int[] r = new int[Controls.Count]; double fixedSum = 0, wsum = 0; int vis = 0; for (int i = 0; i < n; i++) { if (!Controls[i].Visible) continue; vis++; if (Ws[i] < 0) fixedSum += -Ws[i]; else wsum += Ws[i]; }
            double free = Math.Max(0, w - fixedSum - Gap * Math.Max(0, vis - 1)); for (int i = 0; i < n; i++) { if (!Controls[i].Visible) continue; r[i] = Ws[i] < 0 ? (int)-Ws[i] : (wsum > 0 ? (int)(free * Ws[i] / wsum) : 0); }
            return r;
        }
        public int HeightFor(int w) { int[] ws = Widths(w); int h = 0; for (int i = 0; i < Math.Min(Ws.Count, Controls.Count); i++) if (Controls[i].Visible) h = Math.Max(h, Stk.H(Controls[i], ws[i])); return h; }
        protected override void OnLayout(LayoutEventArgs e) { int[] ws = Widths(Width); int x = 0; for (int i = 0; i < Math.Min(Ws.Count, Controls.Count); i++) { Control c = Controls[i]; if (!c.Visible) continue; int h = Stk.H(c, ws[i]); c.SetBounds(x, 0, ws[i], Height >= h ? h : h); x += ws[i] + Gap; } }
        protected override void OnMouseWheel(MouseEventArgs e) { Scr.Wheel(this, e.Delta); }
    }

    // wrapping grid of equal cells (tiles, swatch-like buttons)
    class Grid : Panel, IFit
    {
        public int MinW, CellH, Gap;
        public Grid(int minW, int cellH, int gap) { MinW = minW; CellH = cellH; Gap = gap; SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true); BackColor = Color.Transparent; }
        int Cols(int w) { return Math.Max(1, (w + Gap) / (MinW + Gap)); }
        int VisCount() { int n = 0; foreach (Control c in Controls) if (c.Visible) n++; return n; }
        public int HeightFor(int w) { int cols = Cols(w); int rows = (VisCount() + cols - 1) / cols; return rows == 0 ? 0 : rows * CellH + (rows - 1) * Gap; }
        protected override void OnLayout(LayoutEventArgs e)
        {
            int cols = Cols(Width); int cw = (Width - Gap * (cols - 1)) / cols; int i = 0;
            foreach (Control c in Controls) { if (!c.Visible) continue; c.SetBounds((i % cols) * (cw + Gap), (i / cols) * (CellH + Gap), cw, CellH); i++; }
        }
        protected override void OnMouseWheel(MouseEventArgs e) { Scr.Wheel(this, e.Delta); }
    }

    // wrapping flow of natural-width items (buttons, toggles)
    class Flow : Panel, IFit
    {
        public int Gap, ItemH;
        public Flow(int gap, int itemH) { Gap = gap; ItemH = itemH; SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true); BackColor = Color.Transparent; }
        public int HeightFor(int w) { int x = 0, y = 0, rows = 1; bool any = false; foreach (Control c in Controls) { if (!c.Visible) continue; int cw = Math.Min(c.Width, w); if (x > 0 && x + cw > w) { x = 0; rows++; } x += cw + Gap; any = true; } return any ? rows * ItemH + (rows - 1) * Gap : 0; }
        protected override void OnLayout(LayoutEventArgs e) { int x = 0, y = 0; foreach (Control c in Controls) { if (!c.Visible) continue; int cw = Math.Min(c.Width, Width); if (x > 0 && x + cw > Width) { x = 0; y += ItemH + Gap; } c.SetBounds(x, y, cw, ItemH); x += cw + Gap; } }
        protected override void OnMouseWheel(MouseEventArgs e) { Scr.Wheel(this, e.Delta); }
    }

    class Scr : Panel
    {
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
        public Stk Inner; bool busy;
        public Scr(Stk inner) { Inner = inner; AutoScroll = true; BackColor = Th.Bg; Controls.Add(inner); DoubleBuffered = true; }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); try { SetWindowTheme(Handle, "DarkMode_Explorer", null); } catch { } }
        public void Fit()
        {
            if (busy || Width < 50) return; busy = true;
            try
            {
                int sb = SystemInformation.VerticalScrollBarWidth; int w = Width; int h = Inner.HeightFor(w); if (h > Height) { w = Width - sb; h = Inner.HeightFor(w); }
                int y = AutoScrollPosition.Y; Inner.SetBounds(0, y, w, h); AutoScrollMinSize = new Size(0, h);
            }
            finally { busy = false; }
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Fit(); }
        protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); }
        public static void Wheel(Control c, int delta) { while (c != null && !(c is Scr)) c = c.Parent; Scr s = c as Scr; if (s == null) return; s.AutoScrollPosition = new Point(0, -s.AutoScrollPosition.Y - delta); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); }
        public static void Relayout(Control c) { while (c != null && !(c is Scr)) c = c.Parent; Scr s = c as Scr; if (s != null) { s.Fit(); s.Inner.PerformLayout(); s.Invalidate(true); } }
    }

    class Btn : Base, IFit
    {
        public int Kind; // 0 soft, 1 accent, 2 ghost, 3 danger
        bool hot, down; public event EventHandler Pressed; public int H = 40;
        public Btn(string t, int kind = 0) { Text = t; Kind = kind; Cursor = Cursors.Hand; }
        public int HeightFor(int w) { return Th.Dp(H); }
        public int NaturalW() { return TextRenderer.MeasureText(Text, Th.F(14, true)).Width + Th.Dp(36); }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); down = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { bool was = down; down = false; Invalidate(); if (was && ClientRectangle.Contains(e.Location) && Enabled && Pressed != null) Pressed(this, EventArgs.Empty); }
        protected override void OnKeyDown(KeyEventArgs e) { if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Pressed != null) Pressed(this, EventArgs.Empty); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); } protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g); Color bg = Kind == 1 ? Th.Accent : (Kind == 3 ? Color.FromArgb(90, 40, 48) : (Kind == 2 ? Color.Transparent : Th.Card2)); Color fg = Th.Text;
            if (hot) bg = Kind == 2 ? Th.Card2 : Th.Mix(bg, Color.White, 0.12); if (down) bg = Th.Mix(bg, Color.Black, 0.2); if (!Enabled) { bg = Th.Mix(Th.Card2, Th.Bg, 0.4); fg = Th.Dim; }
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (GraphicsPath p = Th.Round(r, Th.Dp(10))) { using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, p); if (Kind == 2 || Focused) using (Pen pen = new Pen(Focused ? Th.Accent2 : Th.Line, 1)) g.DrawPath(pen, p); }
            TextRenderer.DrawText(g, Text, Th.F(14, true), ClientRectangle, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        }
    }

    class Sld : Base, IFit
    {
        public int Min, Max, Val; public string Label, Suffix = ""; public Color? A, B; public Func<int, string> Fmt;
        public event EventHandler Changed, Committed; bool drag;
        public Sld(string label, int min, int max, int v) { Label = label; Min = min; Max = max; Val = Math.Max(min, Math.Min(max, v)); Cursor = Cursors.Hand; }
        public int HeightFor(int w) { return Th.TextH(Label, Th.F(13), w - Th.Dp(70), true) + Th.Dp(26); }
        public int Value { get { return Val; } set { int v = Math.Max(Min, Math.Min(Max, value)); if (v == Val) return; Val = v; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); } }
        public void SetSilently(int v) { Val = Math.Max(Min, Math.Min(Max, v)); Invalidate(); }
        RectangleF Track() { float pad = Th.Dp(10); return new RectangleF(pad, Height - Th.Dp(14), Width - 2 * pad, Th.Dp(6)); }
        void Set(int x) { RectangleF t = Track(); double f = (x - t.X) / t.Width; Value = Min + (int)Math.Round(Math.Max(0, Math.Min(1, f)) * (Max - Min)); }
        protected override void OnMouseDown(MouseEventArgs e) { if (!Enabled) return; Focus(); drag = true; Capture = true; Set(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) Set(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { if (drag) { drag = false; Capture = false; if (Committed != null) Committed(this, EventArgs.Empty); } }
        protected override void OnKeyDown(KeyEventArgs e) { int st = Math.Max(1, (Max - Min) / 50); if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Value = Val - st; if (Committed != null) Committed(this, EventArgs.Empty); } else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Value = Val + st; if (Committed != null) Committed(this, EventArgs.Empty); } }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); } protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g); Color fg = Enabled ? Th.Text : Th.Dim; string v = Fmt != null ? Fmt(Val) : Val + Suffix; int vw = Th.Dp(64);
            TextRenderer.DrawText(g, Label, Th.F(13), new Rectangle(0, 0, Width - vw, Height - Th.Dp(18)), Enabled ? Th.Dim : Th.Line, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.Top);
            TextRenderer.DrawText(g, v, Th.F(13, true), new Rectangle(Width - vw, 0, vw, Th.Dp(20)), fg, TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
            RectangleF t = Track(); float f = Max == Min ? 0 : (float)(Val - Min) / (Max - Min); float tx = t.X + f * t.Width;
            using (GraphicsPath p = Th.Round(t, t.Height / 2))
            {
                if (A.HasValue && B.HasValue) { using (LinearGradientBrush lb = new LinearGradientBrush(t, A.Value, B.Value, 0f)) g.FillPath(lb, p); }
                else { using (SolidBrush b = new SolidBrush(Th.Card2)) g.FillPath(b, p); RectangleF fl = new RectangleF(t.X, t.Y, Math.Max(1, tx - t.X), t.Height); using (GraphicsPath p2 = Th.Round(fl, t.Height / 2)) using (SolidBrush b2 = new SolidBrush(Enabled ? Th.Accent : Th.Line)) g.FillPath(b2, p2); }
            }
            float rad = Th.Dp(9); using (SolidBrush tb = new SolidBrush(Enabled ? Color.White : Th.Dim)) g.FillEllipse(tb, tx - rad, t.Y + t.Height / 2 - rad, rad * 2, rad * 2);
            if (Focused) using (Pen pen = new Pen(Th.Accent2, 2)) g.DrawEllipse(pen, tx - rad, t.Y + t.Height / 2 - rad, rad * 2, rad * 2);
        }
    }

    class Tgl : Base, IFit
    {
        bool chk; public event EventHandler Changed;
        public Tgl(string t, bool c) { Text = t; chk = c; Cursor = Cursors.Hand; }
        public bool Checked { get { return chk; } set { if (chk == value) return; chk = value; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); } }
        public void SetSilently(bool v) { chk = v; Invalidate(); }
        public int HeightFor(int w) { return Math.Max(Th.Dp(30), Th.TextH(Text, Th.F(14), w - Th.Dp(56), true) + Th.Dp(6)); }
        public int NaturalW() { return Math.Min(Th.Dp(420), TextRenderer.MeasureText(Text, Th.F(14)).Width + Th.Dp(60)); }
        protected override void OnMouseUp(MouseEventArgs e) { if (Enabled && ClientRectangle.Contains(e.Location)) { Focus(); Checked = !chk; } }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) Checked = !chk; }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); } protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g); int sw = Th.Dp(40), sh = Th.Dp(22); RectangleF r = new RectangleF(0, Th.Dp(3), sw, sh);
            using (GraphicsPath p = Th.Round(r, sh / 2)) { using (SolidBrush b = new SolidBrush(chk ? (Enabled ? Th.Accent : Th.Line) : Th.Card2)) g.FillPath(b, p); if (Focused) using (Pen pen = new Pen(Th.Accent2, 2)) g.DrawPath(pen, p); }
            float k = sh - Th.Dp(6); float x = chk ? sw - k - Th.Dp(3) : Th.Dp(3); using (SolidBrush b = new SolidBrush(Enabled ? Color.White : Th.Dim)) g.FillEllipse(b, x, r.Y + Th.Dp(3), k, k);
            TextRenderer.DrawText(g, Text, Th.F(14), new Rectangle(sw + Th.Dp(12), 0, Width - sw - Th.Dp(12), Height), Enabled ? Th.Text : Th.Dim, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
    }

    class Choice : Base, IFit
    {
        public string[] Items; int sel; public event EventHandler Changed;
        public Choice(string[] items, int sel) { Items = items; this.sel = sel; Cursor = Cursors.Hand; }
        public int Selected { get { return sel; } set { if (sel == value) return; sel = value; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); } }
        public void SetSilently(int v) { sel = v; Invalidate(); }
        int Cols(int w) { int mx = 0; foreach (string s in Items) mx = Math.Max(mx, TextRenderer.MeasureText(s, Th.F(13, true)).Width + Th.Dp(22)); return Math.Max(1, Math.Min(Items.Length, w / Math.Max(1, mx))); }
        public int HeightFor(int w) { int c = Cols(w); return ((Items.Length + c - 1) / c) * Th.Dp(38) + Th.Dp(2); }
        Rectangle Cell(int i) { int c = Cols(Width); int cw = Width / c; return new Rectangle((i % c) * cw, (i / c) * Th.Dp(38), cw, Th.Dp(36)); }
        protected override void OnMouseUp(MouseEventArgs e) { if (!Enabled) return; Focus(); for (int i = 0; i < Items.Length; i++) if (Cell(i).Contains(e.Location)) { Selected = i; return; } }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Left && sel > 0) Selected = sel - 1; else if (e.KeyCode == Keys.Right && sel < Items.Length - 1) Selected = sel + 1; }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); } protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g);
            for (int i = 0; i < Items.Length; i++)
            {
                Rectangle c = Cell(i); c.Inflate(-Th.Dp(2), 0); RectangleF r = new RectangleF(c.X + 0.5f, c.Y + 0.5f, c.Width - 1, c.Height - 1);
                using (GraphicsPath p = Th.Round(r, Th.Dp(9))) { using (SolidBrush b = new SolidBrush(i == sel ? (Enabled ? Th.Accent : Th.Line) : Th.Card2)) g.FillPath(b, p); if (Focused && i == sel) using (Pen pen = new Pen(Th.Accent2, 2)) g.DrawPath(pen, p); }
                TextRenderer.DrawText(g, Items[i], Th.F(13, true), c, Enabled ? Th.Text : Th.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }
    }

    class Pick : Base, IFit
    {
        public string[] Items; int sel; public event EventHandler Changed;
        public Pick(string[] items, int sel) { Items = items; this.sel = sel; Cursor = Cursors.Hand; }
        public int Selected { get { return sel; } set { if (sel == value) return; sel = value; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); } }
        public void SetSilently(int v) { sel = v; Invalidate(); }
        public int HeightFor(int w) { return Th.Dp(40); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!Enabled) return; Focus(); ContextMenuStrip m = new ContextMenuStrip(); m.BackColor = Th.Card2; m.ForeColor = Th.Text; m.Font = Th.F(14); m.Renderer = new DarkRenderer(); m.ShowImageMargin = false;
            for (int i = 0; i < Items.Length; i++) { int ii = i; ToolStripMenuItem it = new ToolStripMenuItem(Items[i]); it.Checked = i == sel; it.Click += delegate { Selected = ii; }; m.Items.Add(it); }
            m.Closed += delegate { BeginInvoke(new Action(delegate { m.Dispose(); })); }; m.Show(this, new Point(0, Height));
        }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Down && sel < Items.Length - 1) Selected = sel + 1; else if (e.KeyCode == Keys.Up && sel > 0) Selected = sel - 1; }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); } protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g); RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (GraphicsPath p = Th.Round(r, Th.Dp(10))) { using (SolidBrush b = new SolidBrush(Th.Card2)) g.FillPath(b, p); using (Pen pen = new Pen(Focused ? Th.Accent2 : Th.Line, 1)) g.DrawPath(pen, p); }
            TextRenderer.DrawText(g, sel >= 0 && sel < Items.Length ? Items[sel] : "", Th.F(14), new Rectangle(Th.Dp(12), 0, Width - Th.Dp(40), Height), Enabled ? Th.Text : Th.Dim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            float cx = Width - Th.Dp(18), cy = Height / 2f, d = Th.Dp(4); using (Pen pen = new Pen(Th.Dim, 2)) g.DrawLines(pen, new PointF[] { new PointF(cx - d, cy - d / 2), new PointF(cx, cy + d / 2), new PointF(cx + d, cy - d / 2) });
        }
    }
    class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkColors()) { }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { Rectangle r = new Rectangle(2, 1, e.Item.Width - 4, e.Item.Height - 2); using (SolidBrush b = new SolidBrush(e.Item.Selected ? Th.Accent : Th.Card2)) e.Graphics.FillRectangle(b, r); }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = Th.Text; base.OnRenderItemText(e); }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { using (Pen p = new Pen(Th.Line)) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1); }
    }
    class DarkColors : ProfessionalColorTable { public override Color ToolStripDropDownBackground { get { return Th.Card2; } } public override Color ImageMarginGradientBegin { get { return Th.Card2; } } public override Color ImageMarginGradientMiddle { get { return Th.Card2; } } public override Color ImageMarginGradientEnd { get { return Th.Card2; } } public override Color MenuBorder { get { return Th.Line; } } public override Color MenuItemBorder { get { return Th.Accent; } } public override Color MenuItemSelected { get { return Th.Accent; } } public override Color SeparatorDark { get { return Th.Line; } } }

    // dark rounded text field (single or multi line)
    class Field : Panel, IFit
    {
        public TextBox T = new TextBox(); int lines; bool foc;
        public Field(string text, int lines = 1) { this.lines = lines; T.Text = text; T.BorderStyle = BorderStyle.None; T.BackColor = Th.Card2; T.ForeColor = Th.Text; T.Multiline = lines > 1; if (lines > 1) { T.ScrollBars = ScrollBars.Vertical; T.AcceptsReturn = true; } T.GotFocus += delegate { foc = true; Invalidate(); }; T.LostFocus += delegate { foc = false; Invalidate(); }; Controls.Add(T); SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); BackColor = Th.Card; }
        public int HeightFor(int w) { return lines > 1 ? lines * Th.Dp(22) + Th.Dp(18) : Th.Dp(40); }
        public override string Text { get { return T.Text; } set { T.Text = value; } }
        protected override void OnLayout(LayoutEventArgs e) { T.Font = Th.F(14); int p = Th.Dp(10); T.SetBounds(p, lines > 1 ? Th.Dp(8) : (Height - T.PreferredHeight) / 2, Math.Max(10, Width - 2 * p), lines > 1 ? Height - Th.Dp(16) : T.PreferredHeight); }
        protected override void OnPaint(PaintEventArgs e) { Graphics g = e.Graphics; Th.Smooth(g); g.Clear(Th.Card); RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2); using (GraphicsPath p = Th.Round(r, Th.Dp(10))) { using (SolidBrush b = new SolidBrush(Th.Card2)) g.FillPath(b, p); using (Pen pen = new Pen(foc ? Th.Accent2 : Th.Line, 1)) g.DrawPath(pen, p); } }
        protected override void OnMouseWheel(MouseEventArgs e) { if (lines <= 1) Scr.Wheel(this, e.Delta); else base.OnMouseWheel(e); }
    }

    class Nav : Base, IFit
    {
        public string[] En, Ar; int sel; public event EventHandler Changed;
        public Nav(string[] en, string[] ar) { En = en; Ar = ar; Cursor = Cursors.Hand; }
        public int Selected { get { return sel; } set { if (sel == value) return; sel = value; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); } }
        public int HeightFor(int w) { return Th.Dp(54); }
        Rectangle Cell(int i) { int cw = Width / En.Length; return new Rectangle(i * cw, 0, cw, Height); }
        protected override void OnMouseUp(MouseEventArgs e) { Focus(); for (int i = 0; i < En.Length; i++) if (Cell(i).Contains(e.Location)) { Selected = i; return; } }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Left && sel > 0) Selected = sel - 1; else if (e.KeyCode == Keys.Right && sel < En.Length - 1) Selected = sel + 1; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g);
            for (int i = 0; i < En.Length; i++)
            {
                Rectangle c = Cell(i); c.Inflate(-Th.Dp(3), -Th.Dp(2)); RectangleF r = new RectangleF(c.X, c.Y, c.Width, c.Height);
                if (i == sel) using (GraphicsPath p = Th.Round(r, Th.Dp(12))) using (SolidBrush b = new SolidBrush(Th.Card2)) { g.FillPath(b, p); using (Pen pen = new Pen(Th.Accent, 2)) g.DrawPath(pen, p); }
                TextRenderer.DrawText(g, En[i], Th.F(13, true), new Rectangle(c.X, c.Y + Th.Dp(5), c.Width, Th.Dp(20)), i == sel ? Th.Text : Th.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, Ar[i], Th.F(12), new Rectangle(c.X, c.Y + Th.Dp(25), c.Width, Th.Dp(20)), i == sel ? Th.Accent2 : Th.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }
    }

    class Sw : Base, IFit
    {
        public List<Color> Cols = new List<Color>(); public Color Current = Color.Empty; public event Action<Color> Picked; public int Cell = 30;
        public Sw(IEnumerable<Color> c) { Cols.AddRange(c); Cursor = Cursors.Hand; SetStyle(ControlStyles.Selectable, false); }
        int Per(int w) { return Math.Max(1, (w + Th.Dp(8)) / (Th.Dp(Cell) + Th.Dp(8))); }
        public int HeightFor(int w) { int rows = Math.Max(1, (Cols.Count + Per(w) - 1) / Per(w)); return rows * Th.Dp(Cell) + (rows - 1) * Th.Dp(8) + Th.Dp(2); }
        Rectangle R(int i) { int per = Per(Width); int s = Th.Dp(Cell); int gap = Th.Dp(8); return new Rectangle((i % per) * (s + gap), (i / per) * (s + gap), s, s); }
        protected override void OnMouseUp(MouseEventArgs e) { for (int i = 0; i < Cols.Count; i++) if (R(i).Contains(e.Location)) { if (Picked != null) Picked(Cols[i]); return; } }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g);
            for (int i = 0; i < Cols.Count; i++) { Rectangle r = R(i); using (GraphicsPath p = Th.Round(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), Th.Dp(9))) { using (SolidBrush b = new SolidBrush(Cols[i])) g.FillPath(b, p); bool cur = Current.A != 0 && Cols[i].ToArgb() == Current.ToArgb(); using (Pen pen = new Pen(cur ? Color.White : Th.Line, cur ? 2.5f : 1)) g.DrawPath(pen, p); } }
        }
    }

    class Wheel : Base, IFit
    {
        public double H, S = 1, V = 1; public event EventHandler Changed; Bitmap bmp; double bmpV = -1; int bmpD; bool drag;
        public Wheel() { Cursor = Cursors.Cross; SetStyle(ControlStyles.Selectable, false); }
        public int HeightFor(int w) { return Math.Min(w, Th.Dp(300)); }
        public void Set(double h, double s, double v) { H = h; S = s; if (Math.Abs(v - V) > 1e-6) { V = v; } Invalidate(); }
        int Dia() { return Math.Min(Width, Height) - Th.Dp(4); }
        void Build(int d)
        {
            if (bmp != null && bmpD == d && Math.Abs(bmpV - V) < 1e-4) return; if (bmp != null) bmp.Dispose(); bmp = new Bitmap(d, d, PixelFormat.Format32bppPArgb); bmpD = d; bmpV = V;
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, d, d), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); int[] px = new int[d * d]; double rad = d / 2.0;
            for (int y = 0; y < d; y++) for (int x = 0; x < d; x++)
                {
                    double dx = x + 0.5 - rad, dy = y + 0.5 - rad, dist = Math.Sqrt(dx * dx + dy * dy); if (dist > rad) continue; double a = Math.Atan2(dy, dx) * 180 / Math.PI; double sat = Math.Min(1, dist / (rad - 1));
                    Color c = Fx.Hsv(a, sat, V); double al = Math.Max(0, Math.Min(1, rad - dist)); int A = (int)(al * 255); px[y * d + x] = (A << 24) | ((c.R * A / 255) << 16) | ((c.G * A / 255) << 8) | (c.B * A / 255);
                }
            Marshal.Copy(px, 0, bd.Scan0, px.Length); bmp.UnlockBits(bd);
        }
        void FromPt(int mx, int my) { int d = Dia(); double rad = d / 2.0; double dx = mx - Width / 2.0, dy = my - Height / 2.0; double dist = Math.Sqrt(dx * dx + dy * dy); H = (Math.Atan2(dy, dx) * 180 / Math.PI + 360) % 360; S = Math.Min(1, dist / rad); Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); }
        protected override void OnMouseDown(MouseEventArgs e) { drag = true; Capture = true; FromPt(e.X, e.Y); }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) FromPt(e.X, e.Y); }
        protected override void OnMouseUp(MouseEventArgs e) { drag = false; Capture = false; if (Committed != null) Committed(this, EventArgs.Empty); }
        public event EventHandler Committed;
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g); int d = Dia(); if (d < 20) return; Build(d); int ox = (Width - d) / 2, oy = (Height - d) / 2;
            using (SolidBrush b = new SolidBrush(Th.Card2)) g.FillEllipse(b, ox - Th.Dp(2), oy - Th.Dp(2), d + Th.Dp(4), d + Th.Dp(4)); g.DrawImage(bmp, ox, oy, d, d);
            double rad = d / 2.0; double a = H * Math.PI / 180; float mx = (float)(Width / 2.0 + Math.Cos(a) * S * rad), my = (float)(Height / 2.0 + Math.Sin(a) * S * rad); float mr = Th.Dp(9);
            using (Pen p = new Pen(Color.White, 3)) g.DrawEllipse(p, mx - mr, my - mr, mr * 2, mr * 2); using (Pen p = new Pen(Color.Black, 1)) g.DrawEllipse(p, mx - mr - 1.5f, my - mr - 1.5f, mr * 2 + 3, mr * 2 + 3);
        }
    }

    class Strip : Base, IFit
    {
        public Func<Color> Source; public Func<string> Caption; Color last = Color.Black; public string Cap = "";
        public Strip() { SetStyle(ControlStyles.Selectable, false); }
        public int HeightFor(int w) { return Th.Dp(46); }
        public bool Tick() { Color c = Source != null ? Source() : Color.Black; string cp = Caption != null ? Caption() : ""; if (c.ToArgb() != last.ToArgb() || cp != Cap) { last = c; Cap = cp; Invalidate(); return true; } return false; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g); RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2); Color c = last;
            using (GraphicsPath p = Th.Round(r, Th.Dp(12)))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(r, Th.Mix(c, Color.Black, 0.35), Th.Mix(c, Color.White, 0.12), 0f)) g.FillPath(lb, p);
                using (Pen pen = new Pen(Th.Line, 1)) g.DrawPath(pen, p);
            }
            double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0; Color tc = lum > 0.6 ? Color.FromArgb(20, 20, 28) : Color.White;
            TextRenderer.DrawText(g, Cap, Th.F(13, true), new Rectangle(Th.Dp(14), 0, Width - Th.Dp(28), Height), tc, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    class PalStrip : Base, IFit
    {
        public Func<Color[]> Pal; public PalStrip() { SetStyle(ControlStyles.Selectable, false); }
        public int HeightFor(int w) { return Th.Dp(20); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g); Color[] p = Pal != null ? Pal() : new Color[] { Color.Red, Color.Blue }; if (p.Length < 2) return; RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (GraphicsPath gp = Th.Round(r, Th.Dp(8))) { g.SetClip(gp); int n = Math.Max(2, Width / 3); for (int i = 0; i < n; i++) { using (SolidBrush b = new SolidBrush(Fx2.Sample(p, (double)i / n))) g.FillRectangle(b, i * Width / (float)n, 0, Width / (float)n + 1, Height); } g.ResetClip(); using (Pen pen = new Pen(Th.Line, 1)) g.DrawPath(pen, gp); }
        }
    }

    class Tile : Base
    {
        public string Name, Ar, Kind; public bool Sel; public Color Tint = Th.Accent; bool hot; public event EventHandler Pressed; public string Cat = "";
        public Tile(string name, string ar, string kind) { Name = name; Ar = ar; Kind = kind; Cursor = Cursors.Hand; }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); } protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { Focus(); if (ClientRectangle.Contains(e.Location) && Pressed != null) Pressed(this, EventArgs.Empty); }
        protected override void OnKeyDown(KeyEventArgs e) { if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Pressed != null) Pressed(this, EventArgs.Empty); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); } protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Th.Smooth(g); RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (GraphicsPath p = Th.Round(r, Th.Dp(12)))
            {
                Color bg = Sel ? Th.Mix(Th.Card2, Th.Accent, 0.28) : (hot ? Th.Mix(Th.Card2, Color.White, 0.08) : Th.Card2); using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, p);
                using (Pen pen = new Pen(Sel ? Th.Accent : (Focused ? Th.Accent2 : Th.Line), Sel ? 2.2f : 1)) g.DrawPath(pen, p);
            }
            int ih = (int)(Height * 0.48); RectangleF ir = new RectangleF((Width - ih) / 2f, Th.Dp(8), ih, ih); Icons.Draw(g, Kind, ir, Sel ? Color.White : Th.Mix(Th.Text, Th.Accent2, 0.3));
            int ty = Th.Dp(8) + ih + Th.Dp(2); TextRenderer.DrawText(g, Name, Th.F(12, true), new Rectangle(Th.Dp(3), ty, Width - Th.Dp(6), Th.Dp(17)), Th.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, Ar, Th.F(11), new Rectangle(Th.Dp(3), ty + Th.Dp(16), Width - Th.Dp(6), Th.Dp(16)), Th.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    static class Icons
    {
        public static void Draw(Graphics g, string kind, RectangleF r, Color c)
        {
            float w = Math.Max(1.6f, r.Width / 14f); using (Pen p = new Pen(c, w)) using (SolidBrush b = new SolidBrush(c))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; float x = r.X, y = r.Y, W = r.Width, H = r.Height, cx = x + W / 2, cy = y + H / 2;
                switch (kind)
                {
                    case "dot": g.DrawEllipse(p, x + W * .12f, y + H * .12f, W * .76f, H * .76f); g.FillEllipse(b, cx - W * .14f, cy - H * .14f, W * .28f, H * .28f); break;
                    case "wave": { PointF[] pts = new PointF[24]; for (int i = 0; i < 24; i++) pts[i] = new PointF(x + W * i / 23f, cy + (float)Math.Sin(i / 23.0 * Math.PI * 3) * H * .28f); g.DrawLines(p, pts); break; }
                    case "pulse": g.DrawLines(p, new PointF[] { new PointF(x, cy), new PointF(x + W * .28f, cy), new PointF(x + W * .4f, y + H * .1f), new PointF(x + W * .55f, y + H * .9f), new PointF(x + W * .68f, cy), new PointF(x + W, cy) }); break;
                    case "bolt": g.FillPolygon(b, new PointF[] { new PointF(x + W * .6f, y), new PointF(x + W * .2f, y + H * .56f), new PointF(x + W * .48f, y + H * .56f), new PointF(x + W * .38f, y + H), new PointF(x + W * .82f, y + H * .38f), new PointF(x + W * .54f, y + H * .38f) }); break;
                    case "cycle": g.DrawArc(p, x + W * .1f, y + H * .1f, W * .8f, H * .8f, 20, 150); g.DrawArc(p, x + W * .1f, y + H * .1f, W * .8f, H * .8f, 200, 150); g.FillEllipse(b, cx - W * .1f, cy - H * .1f, W * .2f, H * .2f); break;
                    case "rainbow": for (int i = 0; i < 3; i++) { float k = .1f + i * .17f; using (Pen q = new Pen(Th.Mix(c, i == 0 ? Color.OrangeRed : (i == 1 ? Color.Gold : Color.DeepSkyBlue), .6), w)) g.DrawArc(q, x + W * k, y + H * (k + .12f), W * (1 - 2 * k), H * (1 - 2 * k) * 1.0f, 180, 180); } break;
                    case "stars": for (int i = 0; i < 4; i++) { float sx = x + W * (i == 0 ? .25f : i == 1 ? .7f : i == 2 ? .45f : .8f), sy = y + H * (i == 0 ? .3f : i == 1 ? .25f : i == 2 ? .7f : .72f), s = W * (i == 2 ? .1f : .07f); g.DrawLine(p, sx - s, sy, sx + s, sy); g.DrawLine(p, sx, sy - s, sx, sy + s); } break;
                    case "bars": for (int i = 0; i < 5; i++) { float bh = H * (new float[] { .3f, .7f, .5f, .9f, .4f })[i]; g.FillRectangle(b, x + W * (.08f + i * .18f), y + H - bh, W * .11f, bh); } break;
                    case "flame": g.FillClosedCurve(b, new PointF[] { new PointF(cx, y), new PointF(x + W * .75f, y + H * .45f), new PointF(x + W * .8f, y + H * .8f), new PointF(cx, y + H), new PointF(x + W * .2f, y + H * .8f), new PointF(x + W * .3f, y + H * .5f), new PointF(cx - W * .05f, y + H * .4f) }); break;
                    case "drops": for (int i = 0; i < 3; i++) { float dx = x + W * (.25f + i * .25f), dy = y + H * (i == 1 ? .2f : .45f); g.DrawLine(p, dx, dy, dx - W * .06f, dy + H * .28f); } break;
                    case "sun": g.FillEllipse(b, cx - W * .2f, cy - H * .2f, W * .4f, H * .4f); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; g.DrawLine(p, cx + (float)Math.Cos(a) * W * .3f, cy + (float)Math.Sin(a) * H * .3f, cx + (float)Math.Cos(a) * W * .45f, cy + (float)Math.Sin(a) * H * .45f); } break;
                    case "moon": using (GraphicsPath mp = new GraphicsPath()) { mp.AddEllipse(x + W * .15f, y + H * .1f, W * .7f, H * .8f); using (GraphicsPath cut = new GraphicsPath()) { cut.AddEllipse(x + W * .38f, y + H * .02f, W * .62f, H * .74f); using (Region rg = new Region(mp)) { rg.Exclude(cut); g.FillRegion(b, rg); } } } break;
                    case "wheel": for (int i = 0; i < 6; i++) { using (SolidBrush q = new SolidBrush(Fx.Hsv(i * 60, .7, 1))) g.FillPie(q, x + W * .08f, y + H * .08f, W * .84f, H * .84f, i * 60, 60); } break;
                    case "screen": g.DrawRectangle(p, x + W * .08f, y + H * .15f, W * .84f, H * .56f); g.DrawLine(p, cx, y + H * .71f, cx, y + H * .88f); g.DrawLine(p, x + W * .3f, y + H * .88f, x + W * .7f, y + H * .88f); break;
                    case "heart": using (GraphicsPath hp = new GraphicsPath()) { hp.AddArc(x + W * .1f, y + H * .15f, W * .4f, H * .4f, 135, 225); hp.AddArc(x + W * .5f, y + H * .15f, W * .4f, H * .4f, 180, 225); hp.AddLine(x + W * .9f, y + H * .45f, cx, y + H * .9f); hp.AddLine(cx, y + H * .9f, x + W * .1f, y + H * .45f); g.FillPath(b, hp); } break;
                    case "tree": g.FillPolygon(b, new PointF[] { new PointF(cx, y), new PointF(x + W * .78f, y + H * .6f), new PointF(x + W * .22f, y + H * .6f) }); g.FillRectangle(b, cx - W * .06f, y + H * .6f, W * .12f, H * .3f); break;
                    case "snow": for (int i = 0; i < 3; i++) { double a = i * Math.PI / 3; g.DrawLine(p, cx + (float)Math.Cos(a) * W * .42f, cy + (float)Math.Sin(a) * H * .42f, cx - (float)Math.Cos(a) * W * .42f, cy - (float)Math.Sin(a) * H * .42f); } break;
                    case "power": g.DrawArc(p, x + W * .15f, y + H * .18f, W * .7f, H * .7f, -60, 300); g.DrawLine(p, cx, y + H * .05f, cx, cy); break;
                    case "ripple": g.DrawEllipse(p, x + W * .38f, y + H * .38f, W * .24f, H * .24f); g.DrawEllipse(p, x + W * .2f, y + H * .2f, W * .6f, H * .6f); g.DrawEllipse(p, x + W * .04f, y + H * .04f, W * .92f, H * .92f); break;
                    case "note": g.FillEllipse(b, x + W * .15f, y + H * .62f, W * .28f, H * .22f); g.DrawLine(p, x + W * .41f, y + H * .72f, x + W * .41f, y + H * .15f); g.DrawLine(p, x + W * .41f, y + H * .15f, x + W * .8f, y + H * .28f); break;
                    case "temp": g.DrawRectangle(p, cx - W * .08f, y + H * .08f, W * .16f, H * .55f); g.FillEllipse(b, cx - W * .18f, y + H * .55f, W * .36f, H * .36f); break;
                    case "key": for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) g.DrawRectangle(p, x + W * (.08f + i * .3f), y + H * (.25f + j * .3f), W * .24f, H * .22f); break;
                    case "list": for (int i = 0; i < 3; i++) { g.FillEllipse(b, x + W * .1f, y + H * (.2f + i * .28f), W * .1f, H * .1f); g.DrawLine(p, x + W * .3f, y + H * (.25f + i * .28f), x + W * .9f, y + H * (.25f + i * .28f)); } break;
                    case "light": g.DrawLine(p, x + W * .2f, cy, x + W * .8f, cy); g.FillEllipse(b, x + W * .7f, cy - W * .1f, W * .2f, W * .2f); g.DrawEllipse(p, x + W * .1f, y + H * .1f, W * .8f, H * .8f); break;
                    case "alert": g.FillPolygon(b, new PointF[] { new PointF(cx, y + H * .08f), new PointF(x + W * .92f, y + H * .88f), new PointF(x + W * .08f, y + H * .88f) }); break;
                    case "off": g.DrawEllipse(p, x + W * .12f, y + H * .12f, W * .76f, H * .76f); g.DrawLine(p, x + W * .25f, y + H * .75f, x + W * .75f, y + H * .25f); break;
                    default: g.FillEllipse(b, x + W * .2f, y + H * .2f, W * .6f, H * .6f); break;
                }
            }
        }
    }
}
