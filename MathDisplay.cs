// Natural Display: dibuja fracciones apiladas, potencias, raíces y paréntesis que crecen.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class MStyle
{
    public static bool Bold, Dry, SolidBox;
    public static string Family = "Segoe UI";
    public static float CursorX = -1;
    public static Color Ink = Color.FromArgb(15, 20, 15);
    static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>();
    public static Font F(float size)
    {
        size = (float)Math.Round(Math.Max(7f, size), 1);
        string k = Family + size + (Bold ? "b" : "");
        Font f;
        if (!Cache.TryGetValue(k, out f)) { f = new Font(Family, size, Bold ? FontStyle.Bold : FontStyle.Regular); Cache[k] = f; }
        return f;
    }
    public static float Asc(Font f) { var ff = f.FontFamily; return f.Height * (float)ff.GetCellAscent(f.Style) / ff.GetLineSpacing(f.Style); }
    public const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
    public static float TextW(Graphics g, Font f, string t) { return t.Length == 0 ? 0 : TextRenderer.MeasureText(g, t, f, new Size(int.MaxValue, int.MaxValue), Flags).Width; }
    public static void Text(Graphics g, Font f, string t, float x, float top)
    {
        if (!Dry && t.Length > 0) TextRenderer.DrawText(g, t, f, new Point((int)Math.Round(x), (int)Math.Round(top)), Ink, Flags);
    }
    public static void Cursor(Graphics g, float x, float top, float h)
    {
        CursorX = x;
        if (!Dry) using (var b = new SolidBrush(Ink)) g.FillRectangle(b, x, top, 2, h);
    }
}

abstract class MNode
{
    public float W, A, D;     // ancho, altura sobre la línea base, profundidad bajo ella
    public abstract void Measure(Graphics g, float size);
    public abstract void Draw(Graphics g, float x, float b);
}

class TNode : MNode
{
    public readonly string Text; string[] parts; float[] pw; Font f;
    public TNode(string t) { Text = t; }
    public override void Measure(Graphics g, float size)
    {
        f = MStyle.F(size); A = MStyle.Asc(f); D = f.Height - A;
        parts = Text.Split('▏'); pw = new float[parts.Length]; W = 0;
        for (int k = 0; k < parts.Length; k++) { pw[k] = MStyle.TextW(g, f, parts[k]); W += pw[k] + (k > 0 ? 2 : 0); }
    }
    public override void Draw(Graphics g, float x, float b)
    {
        for (int k = 0; k < parts.Length; k++)
        {
            if (k > 0) { MStyle.Cursor(g, x, b - A + 1, A + D - 2); x += 2; }
            MStyle.Text(g, f, parts[k], x, b - A);
            x += pw[k];
        }
    }
}

class SpaceNode : MNode
{
    readonly float k; public SpaceNode(float k) { this.k = k; }
    public override void Measure(Graphics g, float size) { var f = MStyle.F(size); A = MStyle.Asc(f); D = f.Height - A; W = A * k; }
    public override void Draw(Graphics g, float x, float b) { }
}

class BoxNode : MNode     // casilla vacía de plantilla
{
    readonly bool cursor; public BoxNode(bool cursor) { this.cursor = cursor; }
    public override void Measure(Graphics g, float size) { var f = MStyle.F(size); float a = MStyle.Asc(f); A = a * 0.68f; D = a * 0.02f; W = a * 0.7f + 4; }
    public override void Draw(Graphics g, float x, float b)
    {
        if (cursor) MStyle.Cursor(g, x + 1, b - A, A + D);
        if (MStyle.Dry) return;
        using (var p = new Pen(MStyle.Ink, MStyle.SolidBox ? 1.2f : 1f) { DashStyle = MStyle.SolidBox ? DashStyle.Solid : DashStyle.Dot })
            g.DrawRectangle(p, x + 2, b - A, W - 4, A + D);
    }
}

class RowNode : MNode
{
    readonly List<MNode> kids;
    public RowNode(List<MNode> k) { kids = k; }
    public int Count { get { return kids.Count; } }
    public MNode First { get { return kids.Count > 0 ? kids[0] : null; } }
    public RowNode(params MNode[] k) { kids = new List<MNode>(k); }
    public override void Measure(Graphics g, float size)
    {
        var f = MStyle.F(size); A = MStyle.Asc(f); D = f.Height - A; W = 0;
        foreach (var k in kids) { k.Measure(g, size); W += k.W; A = Math.Max(A, k.A); D = Math.Max(D, k.D); }
    }
    public override void Draw(Graphics g, float x, float b) { foreach (var k in kids) { k.Draw(g, x, b); x += k.W; } }
}

class FracNode : MNode
{
    readonly MNode num, den; float axis; const float Gap = 3;
    public FracNode(MNode n, MNode d) { num = n; den = d; }
    public override void Measure(Graphics g, float size)
    {
        float s2 = size >= 13 ? size * 0.9f : size;
        num.Measure(g, s2); den.Measure(g, s2);
        axis = MStyle.Asc(MStyle.F(size)) * 0.36f;
        W = Math.Max(num.W, den.W) + 8;
        A = axis + Gap + num.A + num.D;
        D = den.A + den.D + Gap + 1 - axis;
    }
    public override void Draw(Graphics g, float x, float b)
    {
        float ly = b - axis;
        if (!MStyle.Dry) using (var br = new SolidBrush(MStyle.Ink)) g.FillRectangle(br, x + 2, ly - 0.75f, W - 4, MStyle.Bold ? 2f : 1.5f);
        num.Draw(g, x + (W - num.W) / 2, ly - Gap - num.D);
        den.Draw(g, x + (W - den.W) / 2, ly + Gap + 1 + den.A);
    }
}

class SupNode : MNode
{
    readonly MNode e; float raise;
    public SupNode(MNode e) { this.e = e; }
    public override void Measure(Graphics g, float size)
    {
        e.Measure(g, size * 0.7f);
        raise = MStyle.Asc(MStyle.F(size)) * 0.45f;
        W = e.W + 2; A = raise + e.A; D = Math.Max(0, e.D - raise);
    }
    public override void Draw(Graphics g, float x, float b) { e.Draw(g, x + 1, b - raise); }
}

class SubNode : MNode
{
    readonly MNode e; float drop;
    public SubNode(MNode e) { this.e = e; }
    public override void Measure(Graphics g, float size)
    {
        e.Measure(g, size * 0.65f);
        drop = MStyle.Asc(MStyle.F(size)) * 0.25f;
        W = e.W + 2; A = Math.Max(0, e.A - drop); D = drop + e.D;
    }
    public override void Draw(Graphics g, float x, float b) { e.Draw(g, x + 1, b + drop); }
}

class SqrtNode : MNode
{
    readonly MNode inner; readonly string index; float sw, iw; Font fi;
    public SqrtNode(MNode inner, string index) { this.inner = inner; this.index = index; }
    public override void Measure(Graphics g, float size)
    {
        inner.Measure(g, size);
        sw = MStyle.Asc(MStyle.F(size)) * 0.65f;
        fi = MStyle.F(size * 0.55f);
        iw = index == null ? 0 : Math.Max(0, MStyle.TextW(g, fi, index) - sw * 0.35f);
        W = iw + sw + inner.W + 3; A = inner.A + 4; D = inner.D + 1;
    }
    public override void Draw(Graphics g, float x, float b)
    {
        float top = b - A + 1, x0 = x + iw;
        if (!MStyle.Dry)
            using (var p = new Pen(MStyle.Ink, MStyle.Bold ? 2f : 1.4f))
                g.DrawLines(p, new[] { new PointF(x0, b - A * 0.35f), new PointF(x0 + sw * 0.3f, b - A * 0.45f), new PointF(x0 + sw * 0.55f, b + D - 1), new PointF(x0 + sw, top), new PointF(x + W, top) });
        if (index != null) MStyle.Text(g, fi, index, x, top - 1);
        inner.Draw(g, x0 + sw + 1, b);
    }
}

class GroupNode : MNode      // paréntesis o barras de valor absoluto que crecen con el contenido
{
    public readonly MNode Inner; public readonly bool Closed, Abs; float pw;
    public GroupNode(MNode inner, bool closed, bool abs) { Inner = inner; Closed = closed; Abs = abs; }
    public override void Measure(Graphics g, float size)
    {
        Inner.Measure(g, size);
        var f = MStyle.F(size); float a = MStyle.Asc(f);
        pw = a * (Abs ? 0.35f : 0.5f);
        A = Math.Max(Inner.A, a) + 1; D = Math.Max(Inner.D, f.Height - a);
        W = pw + Inner.W + (Closed ? pw : 0);
    }
    public override void Draw(Graphics g, float x, float b)
    {
        if (!MStyle.Dry)
            using (var p = new Pen(MStyle.Ink, MStyle.Bold ? 2f : 1.3f))
            {
                float h = A + D - 2, top = b - A + 1;
                if (Abs)
                {
                    g.DrawLine(p, x + pw / 2, top, x + pw / 2, top + h);
                    if (Closed) g.DrawLine(p, x + W - pw / 2, top, x + W - pw / 2, top + h);
                }
                else
                {
                    g.DrawArc(p, x + pw * 0.3f, top, pw * 1.4f, h, 120, 120);
                    if (Closed) g.DrawArc(p, x + W - pw * 1.7f, top, pw * 1.4f, h, -60, 120);
                }
            }
        Inner.Draw(g, x + pw, b);
    }
}

// Convierte la expresión lineal (la misma que entiende Parser) en un árbol de dibujo.
static class MathLayout
{
    const string Ops = "+−-×÷*/,=∠ℂℙ";
    const string Post = "²³!%°";

    public static MNode Build(string s) { int i = 0; return Row(s, ref i, false); }

    static bool IsPostAt(string s, int i) { return Post.IndexOf(s[i]) >= 0 || (s[i] == '⁻' && i + 1 < s.Length && s[i + 1] == '¹') || s[i] == '['; }

    static MNode TakePost(string s, ref int i)
    {
        if (s[i] == '⁻') { i += 2; return new TNode("⁻¹"); }
        if (s[i] == '[') { int j = s.IndexOf(']', i); string t = j < 0 ? s.Substring(i) : s.Substring(i, j - i + 1); i += t.Length; return new TNode(t.Replace("[", "").Replace("]", "")); }
        return new TNode(s[i++].ToString());
    }

    static MNode Row(string s, ref int i, bool inGroup)
    {
        var items = new List<MNode>(); var ops = new List<bool>();
        while (i < s.Length)
        {
            char c = s[i];
            if (c == ')') { if (inGroup) break; i++; items.Add(new TNode(")")); ops.Add(false); continue; }
            int last = items.Count - 1;
            bool prevOperand = last >= 0 && !ops[last];
            if (c == '⁄')
            {
                i++;
                MNode num = new BoxNode(false);
                if (prevOperand) { num = items[last]; items.RemoveAt(last); ops.RemoveAt(last); }
                items.Add(new FracNode(Strip(num), Strip(Operand(s, ref i)))); ops.Add(false);
                continue;
            }
            if (prevOperand && IsPostAt(s, i)) { items[last] = new RowNode(items[last], TakePost(s, ref i)); continue; }
            if (prevOperand && c == '^') { i++; items[last] = new RowNode(items[last], new SupNode(SupContent(s, ref i))); continue; }
            if (prevOperand && c == '_') { i++; items[last] = new RowNode(items[last], new SubNode(SupContent(s, ref i))); continue; }
            if (prevOperand && c == 'ᴇ') { i++; items[last] = new RowNode(items[last], ExpPart(s, ref i)); continue; }
            bool op;
            MNode a = Atom(s, ref i, out op);
            items.Add(a); ops.Add(op);
        }
        return new RowNode(items);
    }

    static MNode Operand(string s, ref int i)
    {
        if (i >= s.Length || s[i] == ')' || s[i] == '⁄' || Ops.IndexOf(s[i]) >= 0 || s[i] == '⌟') return new BoxNode(false);
        bool op;
        MNode a = Atom(s, ref i, out op);
        while (i < s.Length)
        {
            if (IsPostAt(s, i)) a = new RowNode(a, TakePost(s, ref i));
            else if (s[i] == 'ᴇ') { i++; a = new RowNode(a, ExpPart(s, ref i)); }
            else break;
        }
        return a;
    }

    static MNode SupContent(string s, ref int i)
    {
        if (i < s.Length && s[i] == '(')
        {
            i++; MNode inner = Row(s, ref i, true);
            if (i < s.Length && s[i] == ')') i++;
            return Strip(new GroupNode(inner, true, false));
        }
        return Strip(Operand(s, ref i));
    }

    static MNode EmptyToBox(MNode m)
    {
        var t = m as RowNode;
        return m;
    }

    static MNode ExpPart(string s, ref int i)
    {
        int st = i;
        if (i < s.Length && (s[i] == '−' || s[i] == '-' || s[i] == '+')) i++;
        while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '▏')) i++;
        string t = s.Substring(st, i - st).Replace('-', '−');
        MNode e = t.Length == 0 ? (MNode)new BoxNode(false) : t == "▏" ? (MNode)new BoxNode(true) : new TNode(t);
        return new RowNode(new TNode("×10"), new SupNode(e));
    }

    static MNode Atom(string s, ref int i, out bool op)
    {
        op = false;
        char c = s[i];
        if (char.IsDigit(c) || c == '.' || c == '▏')
        {
            int st = i;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' || s[i] == '▏')) i++;
            return new TNode(s.Substring(st, i - st));
        }
        if (c == '(')
        {
            i++; MNode inner = Row(s, ref i, true);
            bool closed = i < s.Length && s[i] == ')'; if (closed) i++;
            return new GroupNode(inner, closed, false);
        }
        if (c == 'ᴇ') { i++; return ExpPart(s, ref i); }
        if (c == '□') { i++; return new BoxNode(false); }
        if (c == '÷' && i + 1 < s.Length && s[i + 1] == 'R') { i += 2; op = true; return new TNode("÷R"); }
        if (c == '⌟') { i++; op = true; return new SpaceNode(0.25f); }
        string n = Parser.NameAtPos(s, i);
        if (n != null)
        {
            i += n.Length;
            if (!n.EndsWith("(")) return new TNode(n);
            MNode inner = Row(s, ref i, true);
            bool closed = i < s.Length && s[i] == ')'; if (closed) i++;
            if (n == "√(") return new SqrtNode(Strip(new GroupNode(inner, true, false)), null);
            if (n == "∛(") return new SqrtNode(Strip(new GroupNode(inner, true, false)), "3");
            if (n == "Abs(") return new GroupNode(inner, closed, true);
            return new RowNode(new TNode(n.Substring(0, n.Length - 1)), new GroupNode(inner, closed, false));
        }
        i++;
        if (Ops.IndexOf(c) >= 0) { op = true; return new TNode(c == 'ℂ' ? "C" : c == 'ℙ' ? "P" : c == '*' ? "×" : c == '-' ? "−" : c.ToString()); }
        return new TNode(c.ToString());
    }

    // En numerador y denominador no se dibujan los paréntesis externos (la raya ya agrupa).
    static MNode Strip(MNode m)
    {
        var g = m as GroupNode;
        if (g != null && g.Closed && !g.Abs)
        {
            var row = g.Inner as RowNode;
            if (row != null && row.Count == 0) return new BoxNode(false);
            if (row != null && row.Count == 1) { var only = row.First as TNode; if (only != null && only.Text == "▏") return new BoxNode(true); }
            return g.Inner;
        }
        var t = m as TNode;
        if (t != null && t.Text == "▏") return new BoxNode(true);
        return m;
    }
}

class LcdView : Control
{
    public string Expr = "▏", Result = "0";
    public bool MathResult;
    public LcdView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        MStyle.Family = "Segoe UI"; MStyle.Ink = Color.FromArgb(15, 20, 15); MStyle.SolidBox = false;
        float avail = Width - 10;

        // Tamaños: expresión 14 pt y resultado 22 pt; se achican si juntos no caben en la pantalla.
        MNode en = MathLayout.Build(Expr);
        MNode rn = MathResult ? MathLayout.Build(Result) : new TNode(Result);
        float sizeE = 15f, sizeR = 23f;
        while (true)
        {
            MStyle.Bold = false; en.Measure(g, sizeE);
            MStyle.Bold = true; rn.Measure(g, sizeR);
            bool tooTall = en.A + en.D + rn.A + rn.D > Height - 8;
            bool tooWide = rn.W > avail;
            if ((!tooTall && !tooWide) || (sizeE <= 8 && sizeR <= 9)) break;
            if (tooWide || sizeR > 15) sizeR -= 1.5f;
            else if (sizeE > 8) sizeE -= 1f;
            else sizeR -= 1f;
        }

        // Expresión: arriba a la izquierda; se desplaza para que el cursor siempre se vea.
        MStyle.Bold = false;
        en.Measure(g, sizeE);
        float eb = 4 + en.A;
        MStyle.Dry = true; MStyle.CursorX = -1; en.Draw(g, 0, eb); MStyle.Dry = false;
        float shift = 0;
        if (en.W > avail)
        {
            float cx = MStyle.CursorX < 0 ? en.W : MStyle.CursorX;
            shift = Math.Min(Math.Max(0, cx + 12 - avail), en.W - avail);
        }
        en.Draw(g, 5 - shift, eb);

        // Resultado: abajo a la derecha, en negrita.
        MStyle.Bold = true;
        rn.Measure(g, sizeR);
        rn.Draw(g, Width - 6 - rn.W, Height - 5 - rn.D);
        MStyle.Bold = false;
    }
}
