// Teclas dibujadas a mano (esquinas redondeadas, plantillas matemáticas) y pad de flechas.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Shapes
{
    public static GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

class KeyButton : Control
{
    readonly string label; readonly float size; bool hover, down;
    public KeyButton(string label, float size)
    {
        this.label = label; this.size = size;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand; TabStop = false;
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

    static MNode Face(string t)
    {
        bool math = t.IndexOfAny(new[] { '□', '^', '⁄', '√', '_' }) >= 0;
        return math ? MathLayout.Build(t) : new TNode(t);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : BackColor);
        Color bg = down ? ControlPaint.Dark(BackColor, 0.08f) : hover ? ControlPaint.Light(BackColor, 0.18f) : BackColor;
        var r = new RectangleF(1, 1, Width - 2.5f, Height - 3.5f);
        using (var sh = Shapes.Round(new RectangleF(r.X, r.Y + 2, r.Width, r.Height), 6))
        using (var sb = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillPath(sb, sh);
        if (down) r.Offset(0, 1.5f);
        using (var path = Shapes.Round(r, 6))
        using (var br = new LinearGradientBrush(r, ControlPaint.Light(bg, 0.12f), bg, LinearGradientMode.Vertical))
        {
            g.FillPath(br, path);
            using (var pen = new Pen(Color.FromArgb(40, 255, 255, 255))) g.DrawPath(pen, path);
        }

        string fam = MStyle.Family; Color ink = MStyle.Ink; bool solid = MStyle.SolidBox, bold = MStyle.Bold;
        MStyle.Family = "Segoe UI Semibold"; MStyle.Ink = ForeColor; MStyle.SolidBox = true; MStyle.Bold = false; MStyle.Dry = false;
        var node = Face(label);
        node.Measure(g, size);
        float x = r.X + (r.Width - node.W) / 2, b = r.Y + (r.Height - (node.A + node.D)) / 2 + node.A;
        node.Draw(g, x, b);
        MStyle.Family = fam; MStyle.Ink = ink; MStyle.SolidBox = solid; MStyle.Bold = bold;
    }
}

class DPad : Control
{
    public Action Up, Down, Left, Right;
    int hot = -1, pressed = -1;    // 0 arriba, 1 derecha, 2 abajo, 3 izquierda
    public DPad()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand; TabStop = false;
    }
    int Dir(Point p)
    {
        float dx = p.X - Width / 2f, dy = (p.Y - Height / 2f) * Width / (float)Height;
        if (dx * dx + dy * dy < 14 * 14) return -1;
        if (Math.Abs(dx) > Math.Abs(dy)) return dx > 0 ? 1 : 3;
        return dy > 0 ? 2 : 0;
    }
    protected override void OnMouseMove(MouseEventArgs e) { int d = Dir(e.Location); if (d != hot) { hot = d; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { hot = -1; pressed = -1; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { pressed = Dir(e.Location); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        int d = Dir(e.Location);
        if (d == pressed)
        {
            Action a = d == 0 ? Up : d == 1 ? Right : d == 2 ? Down : d == 3 ? Left : null;
            if (a != null) a();
        }
        pressed = -1; Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : BackColor);
        var r = new RectangleF(2, 2, Width - 5, Height - 6);
        using (var sb = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillEllipse(sb, r.X, r.Y + 3, r.Width, r.Height);
        using (var br = new LinearGradientBrush(r, Color.FromArgb(92, 120, 175), Color.FromArgb(45, 70, 120), LinearGradientMode.Vertical)) g.FillEllipse(br, r);
        using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 1f)) g.DrawEllipse(pen, r);
        float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
        // resaltado del sector
        if (hot >= 0)
            using (var hb = new SolidBrush(Color.FromArgb(pressed == hot ? 70 : 35, 255, 255, 255)))
                g.FillPie(hb, r.X, r.Y, r.Width, r.Height, new[] { 225, 315, 45, 135 }[hot], 90);
        using (var cb = new SolidBrush(Color.FromArgb(40, 60, 100))) g.FillEllipse(cb, cx - 12, cy - 10, 24, 20);
        float ax = r.Width * 0.36f, ay = r.Height * 0.34f, s = 6;
        using (var wb = new SolidBrush(Color.WhiteSmoke))
        {
            g.FillPolygon(wb, new[] { new PointF(cx, cy - ay - s), new PointF(cx - s, cy - ay + s * 0.6f), new PointF(cx + s, cy - ay + s * 0.6f) });
            g.FillPolygon(wb, new[] { new PointF(cx, cy + ay + s), new PointF(cx - s, cy + ay - s * 0.6f), new PointF(cx + s, cy + ay - s * 0.6f) });
            g.FillPolygon(wb, new[] { new PointF(cx - ax - s, cy), new PointF(cx - ax + s * 0.6f, cy - s), new PointF(cx - ax + s * 0.6f, cy + s) });
            g.FillPolygon(wb, new[] { new PointF(cx + ax + s, cy), new PointF(cx + ax - s * 0.6f, cy - s), new PointF(cx + ax - s * 0.6f, cy + s) });
        }
    }
}
