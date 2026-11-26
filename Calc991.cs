// Calculadora científica estilo fx-991 — WinForms, C# 5 (compila con csc de .NET Framework 4)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class CalcEx : Exception { public CalcEx(string m) : base(m) { } }

// ───────────────────────────── Configuración (SETUP) ─────────────────────────────
static class Cfg
{
    public static int Ang = 0;            // 0 Deg, 1 Rad, 2 Gra
    public static bool Cplx = false;      // modo complejos
    public static bool Polar = false;     // mostrar r∠θ
    public static int Fix = -1, Sci = 0, Norm = 1;
    public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public static double ToRad(double x) { return Ang == 0 ? x * Math.PI / 180 : Ang == 2 ? x * Math.PI / 200 : x; }
    public static double FromRad(double r) { return Ang == 0 ? r * 180 / Math.PI : Ang == 2 ? r * 200 / Math.PI : r; }
    public static string AngName { get { return Ang == 0 ? "D" : Ang == 1 ? "R" : "G"; } }
    public static void Reset() { Ang = 0; Cplx = false; Polar = false; Fix = -1; Sci = 0; Norm = 1; }
}

// ───────────────────────────── Conversiones (CONV) ─────────────────────────────
static class Conv
{
    public static readonly List<string> Names = new List<string>();
    static readonly Dictionary<string, Func<double, double>> Map = new Dictionary<string, Func<double, double>>();
    static void Add(string a, string b, double f)
    {
        Names.Add(a + "▸" + b); Map[a + "▸" + b] = x => x * f;
        Names.Add(b + "▸" + a); Map[b + "▸" + a] = x => x / f;
    }
    static Conv()
    {
        Add("in", "cm", 2.54); Add("ft", "m", 0.3048); Add("yd", "m", 0.9144); Add("mile", "km", 1.609344);
        Add("n mile", "m", 1852); Add("acre", "m²", 4046.8564224); Add("gal(US)", "L", 3.785411784);
        Add("gal(UK)", "L", 4.54609); Add("pc", "km", 3.0856775814913673e13); Add("km/h", "m/s", 1 / 3.6);
        Add("oz", "g", 28.349523125); Add("lb", "kg", 0.45359237); Add("atm", "Pa", 101325);
        Add("mmHg", "Pa", 133.322387415); Add("hp", "kW", 0.745699872); Add("kgf/cm²", "Pa", 98066.5);
        Add("kgf·m", "J", 9.80665); Add("lbf/in²", "kPa", 6.894757293168); Add("J", "cal", 1 / 4.1868);
        Names.Add("°F▸°C"); Map["°F▸°C"] = x => (x - 32) * 5 / 9;
        Names.Add("°C▸°F"); Map["°C▸°F"] = x => x * 9 / 5 + 32;
    }
    public static double Apply(string n, double x)
    {
        Func<double, double> f;
        if (!Map.TryGetValue(n, out f)) throw Parser.Syn();
        return f(x);
    }
}

// ───────────────────────────── Motor de cálculo ─────────────────────────────
class Parser
{
    public static readonly Dictionary<string, Complex> Vars = new Dictionary<string, Complex>();
    public static readonly string[] VarNames = { "A", "B", "C", "D", "E", "F", "x", "y", "M" };
    public static readonly string[] Names;
    static readonly Random Rng = new Random();
    static int evalCount;

    public string Extra;
    readonly string s; int i;

    static Parser()
    {
        var l = new List<string> {
            "sinh⁻¹(", "cosh⁻¹(", "tanh⁻¹(", "sin⁻¹(", "cos⁻¹(", "tan⁻¹(", "sinh(", "cosh(", "tanh(", "sin(", "cos(", "tan(",
            "log(", "ln(", "Abs(", "√(", "∛(", "ʸ√(", "Pol(", "Rec(", "GCD(", "LCM(", "Int(", "Intg(", "RanInt#(", "Ran#",
            "Rnd(", "∫(", "d/dx(", "Σ(", "Π(", "arg(", "Conjg(", "ReP(", "ImP(", "π", "e", "i", "Ans" };
        l.AddRange(VarNames);
        l.Sort((a, b) => b.Length - a.Length);
        Names = l.ToArray();
        ResetVars();
    }
    public static void ResetVars() { foreach (var v in VarNames) Vars[v] = Complex.Zero; Vars["Ans"] = Complex.Zero; }

    public Parser(string s) { this.s = s; }
    public static CalcEx Syn() { return new CalcEx("Syntax ERROR"); }
    public static CalcEx Mth() { return new CalcEx("Math ERROR"); }
    char Peek { get { return i < s.Length ? s[i] : '\0'; } }

    public Complex Run()
    {
        if (s.Trim().Length == 0) throw Syn();
        Complex v = Expr();
        if (i < s.Length) throw Syn();
        return Chk(v);
    }
    public static Complex Eval(string e) { return new Parser(e).Run(); }
    public static double EvalReal(string e)
    {
        bool old = Cfg.Cplx; Cfg.Cplx = false;
        try { return new Parser(e).Run().Real; } finally { Cfg.Cplx = old; }
    }

    public static Complex Chk(Complex z)
    {
        double re = z.Real, im = z.Imaginary;
        if (double.IsNaN(re) || double.IsNaN(im) || double.IsInfinity(re) || double.IsInfinity(im) || Math.Abs(re) >= 1e100 || Math.Abs(im) >= 1e100) throw Mth();
        double mag = Math.Max(Math.Abs(re), Math.Abs(im));
        if (Math.Abs(im) < 1e-13 * mag) im = 0;
        if (Math.Abs(re) < 1e-13 * mag) re = 0;
        if (!Cfg.Cplx && im != 0) throw Mth();
        return new Complex(re, im);
    }
    static double R(Complex z) { z = Chk(z); if (z.Imaginary != 0) throw Mth(); return z.Real; }

    Complex Expr()
    {
        Complex v = Term();
        while (true)
        {
            char c = Peek;
            if (c == '+') { i++; v += Term(); }
            else if (c == '−' || c == '-') { i++; v -= Term(); }
            else return v;
        }
    }

    Complex Term()
    {
        Complex v = Comb();
        while (true)
        {
            char c = Peek;
            if (c == '×' || c == '*') { i++; v *= Comb(); }
            else if (c == '÷' && i + 1 < s.Length && s[i + 1] == 'R')
            {
                i += 2;
                double a = R(v), b = R(Comb());
                if (a != Math.Floor(a) || b != Math.Floor(b) || b == 0 || Math.Abs(a) >= 1e10 || Math.Abs(b) >= 1e10) throw Mth();
                double q = Math.Truncate(a / b), r = a - q * b;
                Extra = "Q=" + Fmt.Real(q) + "   R=" + Fmt.Real(r);
                v = q;
            }
            else if (c == '÷' || c == '/') { i++; Complex d = Comb(); if (d == Complex.Zero) throw Mth(); v /= d; }
            else if (StartsPrimary()) v *= Comb();        // multiplicación implícita
            else return v;
        }
    }

    Complex Comb()
    {
        Complex v = Unary();
        while (true)
        {
            char c = Peek;
            if (c == 'ℂ' || c == 'ℙ')
            {
                i++;
                double n = R(v), r = R(Unary());
                if (n != Math.Floor(n) || r != Math.Floor(r) || n < 0 || r < 0 || r > n || n >= 1e10) throw Mth();
                if (c == 'ℂ') r = Math.Min(r, n - r);
                double res = 1;
                for (int k = 0; k < r; k++)
                {
                    res *= (n - k);
                    if (c == 'ℂ') res /= (k + 1);
                    if (double.IsInfinity(res)) throw Mth();
                }
                v = Math.Round(res);
            }
            else if (c == '∠')
            {
                i++;
                if (!Cfg.Cplx) throw Syn();
                double r = R(v), th = Cfg.ToRad(R(Unary()));
                v = Complex.FromPolarCoordinates(r, th);
            }
            else return v;
        }
    }

    Complex Unary()
    {
        if (Peek == '−' || Peek == '-') { i++; return -Unary(); }
        if (Peek == '+') { i++; return Unary(); }
        return Power();
    }

    Complex Power()
    {
        Complex b = Postfix();
        return FracTail(b);
    }

    Complex ExpArg()
    {
        if (Peek == '−' || Peek == '-') { i++; return -ExpArg(); }
        if (Peek == '+') { i++; return ExpArg(); }
        return Primary();
    }

    Complex FracTail(Complex b)
    {
        while (Peek == '⁄' || Peek == '⌟' || Peek == '^')
        {
            if (Peek == '^') { i++; Complex ex = ExpArg(); b = ApplyPost(Pow(b, ex)); continue; }
            if (Peek == '⁄') { i++; Complex d = Postfix(); if (d == Complex.Zero) throw Mth(); b /= d; }
            else
            {
                i++; double w = R(b), num = R(Postfix());
                if (Peek != '⁄') throw Syn();
                i++; double den = R(Postfix()); if (den == 0) throw Mth();
                b = w + (w < 0 ? -1 : 1) * num / den;
            }
        }
        return b;
    }

    public static Complex Pow(Complex b, Complex e)
    {
        if (e.Imaginary == 0 && e.Real == Math.Floor(e.Real) && Math.Abs(e.Real) <= 64 && b.Imaginary != 0)
        {
            Complex r = Complex.One; int n = (int)Math.Abs(e.Real);
            for (int k = 0; k < n; k++) r *= b;
            if (e.Real < 0) { if (r == Complex.Zero) throw Mth(); r = Complex.One / r; }
            return Chk(r);
        }
        if (b.Imaginary == 0 && e.Imaginary == 0)
        {
            double x = b.Real, y = e.Real;
            if (x == 0 && y <= 0) throw Mth();
            if (x < 0 && y != Math.Floor(y))
            {
                long p, q;
                if (Fmt.Cf(y, 1000, 1e-12, out p, out q) && q % 2 == 1) return Chk((p % 2 == 0 ? 1 : -1) * Math.Pow(-x, y));
                if (!Cfg.Cplx) throw Mth();
                return Chk(Complex.Pow(b, e));
            }
            return Chk(Math.Pow(x, y));
        }
        if (b == Complex.Zero) throw Mth();
        return Chk(Complex.Pow(b, e));
    }

    Complex Postfix() { return ApplyPost(Primary()); }

    Complex ApplyPost(Complex v)
    {
        while (true)
        {
            char c = Peek;
            if (c == '²') { i++; v = Chk(v * v); }
            else if (c == '³') { i++; v = Chk(v * v * v); }
            else if (c == '⁻' && i + 1 < s.Length && s[i + 1] == '¹') { i += 2; if (v == Complex.Zero) throw Mth(); v = Chk(Complex.One / v); }
            else if (c == '!') { i++; v = Fact(R(v)); }
            else if (c == '%') { i++; v /= 100; }
            else if (c == '°')
            {
                i++;
                double d = R(v), sign = d < 0 ? -1 : 1;
                if (char.IsDigit(Peek) || Peek == '.')
                {
                    double m = R(Number()); if (Peek != '°') throw Syn(); i++; d += sign * m / 60;
                    if (char.IsDigit(Peek) || Peek == '.')
                    {
                        double sc = R(Number()); if (Peek != '°') throw Syn(); i++; d += sign * sc / 3600;
                    }
                }
                v = d;
            }
            else if (c == '[')
            {
                int j = s.IndexOf(']', i); if (j < 0) throw Syn();
                string n = s.Substring(i + 1, j - i - 1); i = j + 1;
                v = Conv.Apply(n, R(v));
            }
            else return v;
        }
    }

    static double Fact(double v)
    {
        if (v < 0 || v != Math.Floor(v) || v > 170) throw Mth();
        double r = 1; for (int k = 2; k <= v; k++) r *= k; return r;
    }

    public static string NameAtPos(string e, int k)
    {
        foreach (string n in Names) if (string.CompareOrdinal(e, k, n, 0, n.Length) == 0) return n;
        return null;
    }
    string NameAt() { return NameAtPos(s, i); }

    bool StartsPrimary()
    {
        char c = Peek;
        return char.IsDigit(c) || c == '.' || c == '(' || c == 'ᴇ' || NameAt() != null;
    }

    public static List<string> VarsUsed(string e)
    {
        var res = new List<string>();
        int k = 0;
        while (k < e.Length)
        {
            if (e[k] == '[') { int j = e.IndexOf(']', k); k = j < 0 ? e.Length : j + 1; continue; }
            string n = NameAtPos(e, k);
            if (n == null) { k++; continue; }
            if (Array.IndexOf(VarNames, n) >= 0 && n != "M" && !res.Contains(n)) res.Add(n);
            k += n.Length;
        }
        return res;
    }

    Complex Primary()
    {
        char c = Peek;
        if (c == '(')
        {
            i++; Complex v = Expr();
            if (Peek == ')') i++; else if (i < s.Length) throw Syn();
            return v;
        }
        if (char.IsDigit(c) || c == '.' || c == 'ᴇ') return Number();
        string n = NameAt();
        if (n == null) throw Syn();
        i += n.Length;
        if (!n.EndsWith("("))
        {
            switch (n)
            {
                case "π": return Math.PI;
                case "e": return Math.E;
                case "i": if (!Cfg.Cplx) throw Syn(); return Complex.ImaginaryOne;
                case "Ran#": return Math.Round(Rng.NextDouble(), 3);
                default: return Vars[n];
            }
        }
        return Func(n, Args());
    }

    List<string> Args()
    {
        var list = new List<string>();
        int depth = 0, st = i;
        while (i < s.Length)
        {
            char c = s[i];
            if (c == '(') depth++;
            else if (c == ')') { if (depth == 0) { list.Add(s.Substring(st, i - st)); i++; return list; } depth--; }
            else if (c == ',' && depth == 0) { list.Add(s.Substring(st, i - st)); st = i + 1; }
            i++;
        }
        list.Add(s.Substring(st));
        return list;
    }

    Complex Number()
    {
        int st = i;
        while (char.IsDigit(Peek) || Peek == '.') i++;
        string m = s.Substring(st, i - st);
        double mant;
        if (m.Length == 0) mant = 1;
        else if (!double.TryParse(m, NumberStyles.AllowDecimalPoint, Cfg.Inv, out mant)) throw Syn();
        if (Peek == 'ᴇ')
        {
            i++;
            int sign = 1;
            if (Peek == '−' || Peek == '-') { sign = -1; i++; } else if (Peek == '+') i++;
            int es = i;
            while (char.IsDigit(Peek)) i++;
            if (i == es || i - es > 3) throw Syn();
            mant *= Math.Pow(10, sign * int.Parse(s.Substring(es, i - es), Cfg.Inv));
        }
        return mant;
    }

    static Complex Sub(string e) { return new Parser(e).Run(); }
    static double SubR(string e) { return R(Sub(e)); }
    static void Need(List<string> a, int n) { if (a.Count != n) throw Syn(); }
    static long ToLong(double v) { if (v != Math.Floor(v) || Math.Abs(v) >= 1e15) throw Mth(); return (long)v; }
    static double Clean(double r) { if (Cfg.Ang == 1) return r; return Math.Abs(r) < 1e-13 ? 0 : Math.Round(r, 13); }
    static double AngOut(double r) { return Cfg.Ang == 1 ? r : Math.Round(Cfg.FromRad(r), 11); }

    static Complex Ln(Complex z)
    {
        if (z.Imaginary == 0 && z.Real > 0) return Math.Log(z.Real);
        if (z == Complex.Zero || !Cfg.Cplx) throw Mth();
        return Complex.Log(z);
    }

    Complex Func(string n, List<string> a)
    {
        double x, y, r, t;
        Complex z;
        switch (n)
        {
            case "sin(": case "cos(": case "tan(":
                Need(a, 1); t = Cfg.ToRad(SubR(a[0]));
                if (n == "sin(") return Clean(Math.Sin(t));
                if (n == "cos(") return Clean(Math.Cos(t));
                if (Math.Abs(Math.Cos(t)) < 1e-14) throw Mth();
                return Clean(Math.Tan(t));
            case "sin⁻¹(": Need(a, 1); x = SubR(a[0]); if (Math.Abs(x) > 1) throw Mth(); return AngOut(Math.Asin(x));
            case "cos⁻¹(": Need(a, 1); x = SubR(a[0]); if (Math.Abs(x) > 1) throw Mth(); return AngOut(Math.Acos(x));
            case "tan⁻¹(": Need(a, 1); return AngOut(Math.Atan(SubR(a[0])));
            case "sinh(": Need(a, 1); return Chk(Math.Sinh(SubR(a[0])));
            case "cosh(": Need(a, 1); return Chk(Math.Cosh(SubR(a[0])));
            case "tanh(": Need(a, 1); return Math.Tanh(SubR(a[0]));
            case "sinh⁻¹(": Need(a, 1); x = SubR(a[0]); return Math.Sign(x) * Math.Log(Math.Abs(x) + Math.Sqrt(x * x + 1));
            case "cosh⁻¹(": Need(a, 1); x = SubR(a[0]); if (x < 1) throw Mth(); return Math.Log(x + Math.Sqrt(x * x - 1));
            case "tanh⁻¹(": Need(a, 1); x = SubR(a[0]); if (Math.Abs(x) >= 1) throw Mth(); return 0.5 * Math.Log((1 + x) / (1 - x));
            case "log(":
                if (a.Count == 1)
                {
                    z = Sub(a[0]);
                    if (z.Imaginary == 0 && z.Real > 0) return Math.Log10(z.Real);
                    return Chk(Ln(z) / Math.Log(10));
                }
                Need(a, 2); y = SubR(a[0]); x = SubR(a[1]);
                if (y <= 0 || y == 1 || x <= 0) throw Mth();
                r = Math.Log(x) / Math.Log(y);
                return Math.Abs(r - Math.Round(r)) < 1e-13 ? Math.Round(r) : r;
            case "ln(": Need(a, 1); return Chk(Ln(Sub(a[0])));
            case "Abs(": Need(a, 1); return Complex.Abs(Sub(a[0]));
            case "√(":
                Need(a, 1); z = Sub(a[0]);
                if (z.Imaginary == 0)
                {
                    if (z.Real >= 0) return Math.Sqrt(z.Real);
                    if (Cfg.Cplx) return new Complex(0, Math.Sqrt(-z.Real));
                    throw Mth();
                }
                return Chk(Complex.Sqrt(z));
            case "∛(":
                Need(a, 1); z = Sub(a[0]);
                if (z.Imaginary == 0) { x = z.Real; return x < 0 ? -Math.Pow(-x, 1.0 / 3) : Math.Pow(x, 1.0 / 3); }
                return Chk(Complex.Pow(z, 1.0 / 3));
            case "ʸ√(":
                Need(a, 2); y = SubR(a[0]); if (y == 0) throw Mth();
                return Pow(Sub(a[1]), 1.0 / y);
            case "Pol(":
                Need(a, 2); x = SubR(a[0]); y = SubR(a[1]);
                if (x == 0 && y == 0) throw Mth();
                r = Math.Sqrt(x * x + y * y); t = AngOut(Math.Atan2(y, x));
                Vars["x"] = r; Vars["y"] = t;
                Extra = "r=" + Fmt.Real(r) + "  θ=" + Fmt.Real(t);
                return r;
            case "Rec(":
                Need(a, 2); r = SubR(a[0]); t = Cfg.ToRad(SubR(a[1]));
                x = r * Math.Cos(t); y = r * Math.Sin(t);
                if (Math.Abs(x) < 1e-13 * Math.Abs(r)) x = 0;
                if (Math.Abs(y) < 1e-13 * Math.Abs(r)) y = 0;
                Vars["x"] = x; Vars["y"] = y;
                Extra = "x=" + Fmt.Real(x) + "  y=" + Fmt.Real(y);
                return x;
            case "GCD(": case "LCM(":
                {
                    Need(a, 2);
                    long p = Math.Abs(ToLong(SubR(a[0]))), q = Math.Abs(ToLong(SubR(a[1])));
                    long g = Gcd(p, q);
                    if (n == "GCD(") return g;
                    if (g == 0) return 0;
                    return (double)(p / g) * q;
                }
            case "Int(": Need(a, 1); return Math.Truncate(SubR(a[0]));
            case "Intg(": Need(a, 1); return Math.Floor(SubR(a[0]));
            case "RanInt#(":
                {
                    Need(a, 2); long lo = ToLong(SubR(a[0])), hi = ToLong(SubR(a[1]));
                    if (lo > hi) throw Mth();
                    return lo + Math.Floor(Rng.NextDouble() * (hi - lo + 1));
                }
            case "Rnd(": Need(a, 1); return Fmt.RoundDisplay(SubR(a[0]));
            case "∫(": Need(a, 3); return Integrate(a[0], SubR(a[1]), SubR(a[2]));
            case "d/dx(": Need(a, 2); return Deriv(a[0], SubR(a[1]));
            case "Σ(": case "Π(":
                {
                    Need(a, 3);
                    long lo = ToLong(SubR(a[1])), hi = ToLong(SubR(a[2]));
                    if (lo > hi || hi - lo > 1000000) throw Mth();
                    Complex save = Vars["x"];
                    try
                    {
                        Complex acc = n == "Σ(" ? Complex.Zero : Complex.One;
                        for (long k = lo; k <= hi; k++)
                        {
                            Vars["x"] = k;
                            Complex f = Sub(a[0]);
                            acc = n == "Σ(" ? acc + f : acc * f;
                        }
                        return Chk(acc);
                    }
                    finally { Vars["x"] = save; }
                }
            case "arg(": Need(a, 1); z = Sub(a[0]); return z == Complex.Zero ? 0 : AngOut(z.Phase);
            case "Conjg(": Need(a, 1); return Complex.Conjugate(Sub(a[0]));
            case "ReP(": Need(a, 1); return Sub(a[0]).Real;
            case "ImP(": Need(a, 1); return Sub(a[0]).Imaginary;
        }
        throw Syn();
    }

    static long Gcd(long a, long b) { while (b != 0) { long t = a % b; a = b; b = t; } return a; }

    // f(x) real para cálculo numérico
    static double FX(string f, double x)
    {
        if (++evalCount > 400000) throw new CalcEx("Time Out");
        Vars["x"] = x;
        return SubR(f);
    }

    static readonly double[] XGK = { 0.991455371120812639206854697526329, 0.949107912342758524526189684047851, 0.864864423359769072789712788640926, 0.741531185599394439863864773280788, 0.586087235467691130294144845693013, 0.405845151377397166906606412076961, 0.207784955007898467600689403773245, 0.0 };
    static readonly double[] WGK = { 0.022935322010529224963732008058970, 0.063092092629978553290700663189204, 0.104790010322250183839876322541518, 0.140653259715525918745189590510238, 0.169004726639267902826583426598550, 0.190350578064785409913256402421014, 0.204432940075298892414161999234649, 0.209482141084727828012999174891714 };
    static readonly double[] WG = { 0.129484966168869693270611432679082, 0.279705391489276667901467771423780, 0.381830050505118944950369775488975, 0.417959183673469387755102040816327 };

    static double GK(string f, double a, double b, out double err)
    {
        double c = (a + b) / 2, h = (b - a) / 2;
        double fc = FX(f, c);
        double rk = fc * WGK[7], rg = fc * WG[3];
        for (int j = 0; j < 7; j++)
        {
            double dx = h * XGK[j];
            double s2 = FX(f, c - dx) + FX(f, c + dx);
            rk += WGK[j] * s2;
            if (j % 2 == 1) rg += WG[j / 2] * s2;
        }
        err = Math.Abs((rk - rg) * h);
        return rk * h;
    }

    static double Adapt(string f, double a, double b, double tol, int depth)
    {
        double err; double r = GK(f, a, b, out err);
        if (err <= tol || depth <= 0) return r;
        double m = (a + b) / 2;
        return Adapt(f, a, m, Math.Max(tol / 2, 1e-15), depth - 1) + Adapt(f, m, b, Math.Max(tol / 2, 1e-15), depth - 1);
    }

    static double Integrate(string f, double a, double b)
    {
        Complex save = Vars["x"]; evalCount = 0;
        try
        {
            if (a == b) return 0;
            double err; double r0 = GK(f, a, b, out err);
            double tol = 1e-11 * Math.Max(1, Math.Abs(r0));
            if (err <= tol) return r0;
            double m = (a + b) / 2;
            return Adapt(f, a, m, tol / 2, 30) + Adapt(f, m, b, tol / 2, 30);
        }
        finally { Vars["x"] = save; }
    }

    static double Deriv(string f, double x0)
    {
        Complex save = Vars["x"]; evalCount = 0;
        try
        {
            double h = 1e-3 * Math.Max(1, Math.Abs(x0));
            return (-FX(f, x0 + 2 * h) + 8 * FX(f, x0 + h) - 8 * FX(f, x0 - h) + FX(f, x0 - 2 * h)) / (12 * h);
        }
        finally { Vars["x"] = save; }
    }

    // SOLVE: Newton amortiguado
    public static double Solve(string f, string v, double x0)
    {
        Func<double, double> F = xv => { Vars[v] = xv; return EvalReal(f); };
        double x = x0;
        for (int it = 0; it < 200; it++)
        {
            double fx = F(x);
            if (fx == 0) return x;
            double h = 1e-6 * Math.Max(1, Math.Abs(x));
            double d = (F(x + h) - F(x - h)) / (2 * h);
            if (d == 0 || double.IsNaN(d)) { x += 1e-3 * Math.Max(1, Math.Abs(x)) * (it % 2 == 0 ? 1 : -3); continue; }
            double step = fx / d, lam = 1, xn = x - step, fn;
            while (true)
            {
                try { fn = F(xn); } catch (CalcEx) { fn = double.NaN; }
                if ((!double.IsNaN(fn) && Math.Abs(fn) < Math.Abs(fx)) || lam < 1e-4) break;
                lam /= 2; xn = x - lam * step;
            }
            bool done = Math.Abs(xn - x) <= 1e-14 * Math.Max(1, Math.Abs(x));
            x = xn;
            if (done) break;
        }
        double fin = F(x);
        if (double.IsNaN(fin) || Math.Abs(fin) > 1e-8) throw new CalcEx("Can't Solve");
        if (Math.Abs(x) < 1e-14) x = 0;
        return x;
    }
}

// ───────────────────────────── Formato de números ─────────────────────────────
static class Fmt
{
    const string SupD = "⁰¹²³⁴⁵⁶⁷⁸⁹";
    static string Sup(int e)
    {
        var sb = new StringBuilder();
        foreach (char c in e.ToString(Cfg.Inv)) sb.Append(c == '-' ? '⁻' : SupD[c - '0']);
        return sb.ToString();
    }
    static string Minus(string s) { return s.Replace("-", "−"); }
    static string SciStr(double v, string pattern)
    {
        string m = v.ToString(pattern, Cfg.Inv);
        int k = m.IndexOf('E');
        int e = int.Parse(m.Substring(k + 1), NumberStyles.AllowLeadingSign, Cfg.Inv);
        return Minus(m.Substring(0, k)) + "×10" + Sup(e);
    }

    public static int EngOff = 0;
    public static string Real(double v) { return Real(v, false); }

    public static string Factor(double v)
    {
        if (v != Math.Floor(v) || Math.Abs(v) < 2 || Math.Abs(v) >= 1e10) return null;
        long n = (long)Math.Abs(v);
        var parts = new List<string>();
        for (long p = 2; p * p <= n; p++)
        {
            int k = 0; while (n % p == 0) { n /= p; k++; }
            if (k > 0) parts.Add(p + (k > 1 ? Sup(k) : ""));
        }
        if (n > 1) parts.Add(n.ToString());
        return (v < 0 ? "−" : "") + string.Join("×", parts);
    }
    public static string Real(double v, bool eng)
    {
        if (double.IsNaN(v)) return "";
        double a = Math.Abs(v);
        if (eng && v != 0)
        {
            int e = (int)Math.Floor(Math.Log10(a) / 3) * 3 + EngOff;
            double m = double.Parse((v / Math.Pow(10, e)).ToString("G10", Cfg.Inv), Cfg.Inv);
            if (EngOff == 0 && Math.Abs(m) >= 1000) { m /= 1000; e += 3; }
            return Minus(m.ToString("0.#########", Cfg.Inv)) + (e == 0 ? "" : "×10" + Sup(e));
        }
        if (Cfg.Fix >= 0)
        {
            if (a >= 1e10) return SciStr(v, "0.#########E+0");
            return Minus(v.ToString("F" + Cfg.Fix, Cfg.Inv));
        }
        if (Cfg.Sci > 0) return SciStr(v, Cfg.Sci == 1 ? "0E+0" : "0." + new string('0', Cfg.Sci - 1) + "E+0");
        if (v == 0) return "0";
        double lo = Cfg.Norm == 1 ? 1e-2 : 1e-9;
        if (a >= 1e10 || a < lo) return SciStr(v, "0.#########E+0");
        string g = v.ToString("G10", Cfg.Inv);
        if (g.Contains("E")) return SciStr(v, "0.#########E+0");
        return Minus(g);
    }

    public static string Cx(Complex z, bool eng)
    {
        if (z.Imaginary == 0) return Real(z.Real, eng);
        if (Cfg.Polar) return Real(z.Magnitude, eng) + "∠" + Real(Cfg.FromRad(z.Phase), eng);
        string im = Math.Abs(z.Imaginary) == 1 ? "" : Real(Math.Abs(z.Imaginary), eng);
        if (z.Real == 0) return (z.Imaginary < 0 ? "−" : "") + im + "i";
        return Real(z.Real, eng) + (z.Imaginary < 0 ? "−" : "+") + im + "i";
    }
    public static string Cx(Complex z) { return Cx(z, false); }

    public static bool Cf(double v, long maxDen, double tol, out long h, out long k)
    {
        long h0 = 0, h1 = 1, k0 = 1, k1 = 0;
        double x = v;
        for (int n = 0; n < 40; n++)
        {
            double fl = Math.Floor(x);
            if (Math.Abs(fl) > 1e15) break;
            long a = (long)fl;
            long h2 = a * h1 + h0, k2 = a * k1 + k0;
            if (k2 > maxDen) break;
            h0 = h1; h1 = h2; k0 = k1; k1 = k2;
            if (Math.Abs(v - (double)h1 / k1) <= tol * Math.Max(1, Math.Abs(v))) { h = h1; k = k1; return true; }
            double fr = x - fl;
            if (fr < 1e-15) break;
            x = 1 / fr;
        }
        h = 0; k = 1; return false;
    }

    public static string Frac(double v)
    {
        long h, k;
        if (v == Math.Floor(v) || Math.Abs(v) >= 1e10) return null;
        if (Cf(v, 100000, 1e-13, out h, out k) && k > 1) return (h < 0 ? "−" : "") + Math.Abs(h) + "⁄" + k;
        return null;
    }

    public static string Mixed(double v)
    {
        long h, k;
        if (v == Math.Floor(v) || Math.Abs(v) >= 1e10) return null;
        if (!Cf(v, 100000, 1e-13, out h, out k) || k <= 1) return null;
        long ah = Math.Abs(h), w = ah / k, rem = ah % k;
        string sg = h < 0 ? "−" : "";
        return w == 0 ? sg + rem + "⁄" + k : sg + w + "⌟" + rem + "⁄" + k;
    }

    public static string Dms(double v)
    {
        double a = Math.Abs(v);
        long d = (long)Math.Floor(a);
        double mm = (a - d) * 60;
        long m = (long)Math.Floor(mm);
        double s = Math.Round((mm - m) * 60, 2);
        if (s >= 60) { s -= 60; m++; }
        if (m >= 60) { m -= 60; d++; }
        return (v < 0 ? "−" : "") + d + "°" + m + "'" + s.ToString("0.##", Cfg.Inv) + "\"";
    }

    public static double RoundDisplay(double v)
    {
        if (Cfg.Fix >= 0) return Math.Round(v, Cfg.Fix);
        if (v == 0) return 0;
        int dig = Cfg.Sci > 0 ? Cfg.Sci : 10;
        return double.Parse(v.ToString("E" + (dig - 1), Cfg.Inv), Cfg.Inv);
    }

    // Valor que se puede volver a escribir en una expresión
    public static string Raw(double v) { return v.ToString("R", Cfg.Inv).Replace("E", "ᴇ"); }
}

// ───────────────────────────── Utilidades numéricas ─────────────────────────────
static class NumUtil
{
    public static double[] SolveLinear(double[,] A, double[] b)
    {
        int n = b.Length;
        var m = new double[n, n + 1];
        for (int r = 0; r < n; r++) { for (int c = 0; c < n; c++) m[r, c] = A[r, c]; m[r, n] = b[r]; }
        for (int col = 0; col < n; col++)
        {
            int p = col;
            for (int r = col + 1; r < n; r++) if (Math.Abs(m[r, col]) > Math.Abs(m[p, col])) p = r;
            if (Math.Abs(m[p, col]) < 1e-300) throw Parser.Mth();
            for (int c = 0; c <= n; c++) { double t = m[col, c]; m[col, c] = m[p, c]; m[p, c] = t; }
            for (int r = col + 1; r < n; r++)
            {
                double f = m[r, col] / m[col, col];
                for (int c = col; c <= n; c++) m[r, c] -= f * m[col, c];
            }
        }
        var x = new double[n];
        for (int r = n - 1; r >= 0; r--)
        {
            double s = m[r, n];
            for (int c = r + 1; c < n; c++) s -= m[r, c] * x[c];
            x[r] = s / m[r, r];
        }
        return x;
    }

    // Sistema con detección de casos: devuelve null si no tiene solución única, con mensaje
    public static double[] SolveSystem(double[,] m0, int n, out string msg)
    {
        var m = (double[,])m0.Clone();
        double scale = 0;
        foreach (double v in m) scale = Math.Max(scale, Math.Abs(v));
        double eps = 1e-12 * Math.Max(scale, 1e-300);
        int rank = 0;
        for (int col = 0; col < n && rank < n; col++)
        {
            int p = rank;
            for (int r = rank + 1; r < n; r++) if (Math.Abs(m[r, col]) > Math.Abs(m[p, col])) p = r;
            if (Math.Abs(m[p, col]) <= eps) continue;
            for (int c = 0; c <= n; c++) { double t = m[rank, c]; m[rank, c] = m[p, c]; m[p, c] = t; }
            double piv = m[rank, col];
            for (int c = 0; c <= n; c++) m[rank, c] /= piv;
            for (int r = 0; r < n; r++)
            {
                if (r == rank) continue;
                double f = m[r, col];
                for (int c = 0; c <= n; c++) m[r, c] -= f * m[rank, c];
            }
            rank++;
        }
        if (rank < n)
        {
            for (int r = rank; r < n; r++)
                if (Math.Abs(m[r, n]) > 1e-9 * Math.Max(1, scale)) { msg = "Sin solución"; return null; }
            msg = "Infinitas soluciones"; return null;
        }
        msg = null;
        var x = new double[n];
        for (int r = 0; r < n; r++) x[r] = Math.Abs(m[r, n]) < 1e-14 * Math.Max(1, scale) ? 0 : m[r, n];
        return x;
    }

    public static double Det(double[,] a0)
    {
        int n = a0.GetLength(0);
        if (n != a0.GetLength(1)) throw new CalcEx("Dimension ERROR");
        var a = (double[,])a0.Clone();
        double det = 1;
        for (int col = 0; col < n; col++)
        {
            int p = col;
            for (int r = col + 1; r < n; r++) if (Math.Abs(a[r, col]) > Math.Abs(a[p, col])) p = r;
            if (a[p, col] == 0) return 0;
            if (p != col) { for (int c = 0; c < n; c++) { double t = a[col, c]; a[col, c] = a[p, c]; a[p, c] = t; } det = -det; }
            det *= a[col, col];
            for (int r = col + 1; r < n; r++)
            {
                double f = a[r, col] / a[col, col];
                for (int c = col; c < n; c++) a[r, c] -= f * a[col, c];
            }
        }
        return Math.Abs(det) < 1e-12 ? 0 : det;
    }

    public static double[,] Inverse(double[,] a)
    {
        int n = a.GetLength(0);
        if (n != a.GetLength(1)) throw new CalcEx("Dimension ERROR");
        var m = new double[n, 2 * n];
        double scale = 0;
        for (int r = 0; r < n; r++) { for (int c = 0; c < n; c++) { m[r, c] = a[r, c]; scale = Math.Max(scale, Math.Abs(a[r, c])); } m[r, n + r] = 1; }
        for (int col = 0; col < n; col++)
        {
            int p = col;
            for (int r = col + 1; r < n; r++) if (Math.Abs(m[r, col]) > Math.Abs(m[p, col])) p = r;
            if (Math.Abs(m[p, col]) <= 1e-12 * scale) throw Parser.Mth();
            for (int c = 0; c < 2 * n; c++) { double t = m[col, c]; m[col, c] = m[p, c]; m[p, c] = t; }
            double piv = m[col, col];
            for (int c = 0; c < 2 * n; c++) m[col, c] /= piv;
            for (int r = 0; r < n; r++)
            {
                if (r == col) continue;
                double f = m[r, col];
                for (int c = 0; c < 2 * n; c++) m[r, c] -= f * m[col, c];
            }
        }
        var inv = new double[n, n];
        for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) inv[r, c] = Snap(m[r, n + c]);
        return inv;
    }

    static double Snap(double v) { return Math.Abs(v) < 1e-13 ? 0 : v; }

    public static double[,] Mul(double[,] a, double[,] b)
    {
        int n = a.GetLength(0), k = a.GetLength(1), m = b.GetLength(1);
        if (k != b.GetLength(0)) throw new CalcEx("Dimension ERROR");
        var r = new double[n, m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) { double s = 0; for (int t = 0; t < k; t++) s += a[i, t] * b[t, j]; r[i, j] = s; }
        return r;
    }

    public static double[,] Add(double[,] a, double[,] b, double sign)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        if (n != b.GetLength(0) || m != b.GetLength(1)) throw new CalcEx("Dimension ERROR");
        var r = new double[n, m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[i, j] = a[i, j] + sign * b[i, j];
        return r;
    }

    public static double[,] Scale(double[,] a, double k)
    {
        var r = (double[,])a.Clone();
        for (int i = 0; i < r.GetLength(0); i++) for (int j = 0; j < r.GetLength(1); j++) r[i, j] *= k;
        return r;
    }

    public static double[,] T(double[,] a)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        var r = new double[m, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[j, i] = a[i, j];
        return r;
    }

    public static string MatStr(double[,] m)
    {
        int n = m.GetLength(0), k = m.GetLength(1);
        var s = new string[n, k]; int w = 1;
        for (int i = 0; i < n; i++) for (int j = 0; j < k; j++) { s[i, j] = Fmt.Real(m[i, j]); w = Math.Max(w, s[i, j].Length); }
        var sb = new StringBuilder();
        for (int i = 0; i < n; i++)
        {
            sb.Append(i == 0 ? "⎡ " : i == n - 1 ? "⎣ " : "⎢ ");
            if (n == 1) { sb.Length -= 2; sb.Append("[ "); }
            for (int j = 0; j < k; j++) sb.Append(s[i, j].PadLeft(w)).Append(j < k - 1 ? "  " : "");
            sb.AppendLine(n == 1 ? " ]" : i == 0 ? " ⎤" : i == n - 1 ? " ⎦" : " ⎥");
        }
        return sb.ToString();
    }

    static Complex Horner(Complex[] p, Complex z) { Complex r = p[0]; for (int k = 1; k < p.Length; k++) r = r * z + p[k]; return r; }
    static Complex HornerD(Complex[] p, Complex z) { int n = p.Length - 1; Complex r = n * p[0]; for (int k = 1; k < n; k++) r = r * z + (n - k) * p[k]; return r; }

    // Raíces de polinomio (c[0] = coeficiente principal)
    public static Complex[] PolyRoots(double[] c)
    {
        int n = c.Length - 1;
        if (c[0] == 0) throw Parser.Mth();
        if (n == 1) return new[] { new Complex(-c[1] / c[0], 0) };
        if (n == 2)
        {
            double a = c[0], b = c[1], cc = c[2], D = b * b - 4 * a * cc;
            if (D >= 0)
            {
                double sq = Math.Sqrt(D), q = -0.5 * (b + (b >= 0 ? sq : -sq));
                double x1 = q / a, x2 = q != 0 ? cc / q : 0;
                return new[] { new Complex(Math.Max(x1, x2), 0), new Complex(Math.Min(x1, x2), 0) };
            }
            double re = -b / (2 * a), im = Math.Sqrt(-D) / (2 * Math.Abs(a));
            return new[] { new Complex(re, im), new Complex(re, -im) };
        }
        var p = new Complex[n + 1];
        for (int k = 0; k <= n; k++) p[k] = c[k] / c[0];
        double Rb = 1;
        for (int k = 1; k <= n; k++) Rb = Math.Max(Rb, 1 + p[k].Magnitude);
        var z = new Complex[n];
        for (int k = 0; k < n; k++) z[k] = Complex.FromPolarCoordinates(0.9 * Rb, 2 * Math.PI * k / n + 0.4);
        for (int it = 0; it < 5000; it++)
        {
            double md = 0;
            for (int i = 0; i < n; i++)
            {
                Complex den = Complex.One;
                for (int j = 0; j < n; j++) if (j != i) den *= (z[i] - z[j]);
                if (den == Complex.Zero) den = new Complex(1e-12, 0);
                Complex d = Horner(p, z[i]) / den;
                z[i] -= d;
                md = Math.Max(md, d.Magnitude);
            }
            if (md < 1e-15 * Rb) break;
        }
        for (int i = 0; i < n; i++)
            for (int k = 0; k < 6; k++)
            {
                Complex fp = HornerD(p, z[i]);
                if (fp.Magnitude < 1e-14) break;
                Complex nz = z[i] - Horner(p, z[i]) / fp;
                if (Horner(p, nz).Magnitude >= Horner(p, z[i]).Magnitude) break;
                z[i] = nz;
            }
        for (int i = 0; i < n; i++)
        {
            double re = z[i].Real, im = z[i].Imaginary, mag = Math.Max(1, z[i].Magnitude);
            if (Math.Abs(im) < 1e-7 * mag) im = 0;
            if (Math.Abs(re) < 1e-12 * mag) re = 0;
            z[i] = new Complex(re, im);
        }
        Array.Sort(z, (u, v) => u.Imaginary == 0 && v.Imaginary != 0 ? -1 : u.Imaginary != 0 && v.Imaginary == 0 ? 1 : u.Real != v.Real ? v.Real.CompareTo(u.Real) : v.Imaginary.CompareTo(u.Imaginary));
        return z;
    }

    public static double Erfc(double x)
    {
        if (x < 0) return 2 - Erfc(-x);
        if (x < 3)
        {
            double sum = x, term = x, x2 = x * x;
            for (int n = 1; n < 200; n++)
            {
                term *= -x2 / n;
                double t = term / (2 * n + 1);
                sum += t;
                if (Math.Abs(t) < 1e-17 * Math.Abs(sum)) break;
            }
            return 1 - 2 / Math.Sqrt(Math.PI) * sum;
        }
        double tt = x;
        for (int k = 80; k >= 1; k--) tt = x + (k / 2.0) / tt;
        return Math.Exp(-x * x) / Math.Sqrt(Math.PI) / tt;
    }
    public static double Phi(double z) { return 0.5 * Erfc(-z / Math.Sqrt(2)); }
    public static double LnFact(double n) { double s = 0; for (int k = 2; k <= n; k++) s += Math.Log(k); return s; }
}

// ───────────────────────────── Ventana principal ─────────────────────────────
class Calc : Form
{
    static readonly Color Gold = Color.FromArgb(235, 190, 70), Pink = Color.FromArgb(240, 110, 110);
    static readonly string[,] Consts = {
        { "c   velocidad de la luz (m/s)", "299792458" }, { "h   constante de Planck (J·s)", "6.62607015E-34" },
        { "ħ   Planck reducida (J·s)", "1.054571817E-34" }, { "e   carga elemental (C)", "1.602176634E-19" },
        { "mₑ  masa del electrón (kg)", "9.1093837015E-31" }, { "mₚ  masa del protón (kg)", "1.67262192369E-27" },
        { "mₙ  masa del neutrón (kg)", "1.67492749804E-27" }, { "u   unidad de masa atómica (kg)", "1.66053906660E-27" },
        { "Nₐ  Avogadro (1/mol)", "6.02214076E23" }, { "k   Boltzmann (J/K)", "1.380649E-23" },
        { "R   gases ideales (J/mol·K)", "8.314462618" }, { "F   Faraday (C/mol)", "96485.33212" },
        { "G   gravitación (N·m²/kg²)", "6.67430E-11" }, { "g   gravedad estándar (m/s²)", "9.80665" },
        { "ε₀  permitividad del vacío (F/m)", "8.8541878128E-12" }, { "μ₀  permeabilidad del vacío (N/A²)", "1.25663706212E-6" },
        { "Z₀  impedancia del vacío (Ω)", "376.730313668" }, { "σ   Stefan-Boltzmann (W/m²K⁴)", "5.670374419E-8" },
        { "a₀  radio de Bohr (m)", "5.29177210903E-11" }, { "R∞  Rydberg (1/m)", "10973731.568160" },
        { "atm atmósfera estándar (Pa)", "101325" }, { "Vm  volumen molar 273.15K,100kPa (m³/mol)", "0.02271095464" },
        { "t   temperatura Celsius 0 (K)", "273.15" } };

    string expr = ""; int cur = 0;
    bool shift, alpha, justEval, sto, stoArmed, hasVal, insMode;
    int dispMode;           // 0 normal, 1 fracción, 2 mixta, 3 °'", 4 ENG, 5 FACT
    Complex lastVal;
    string resultText = "0", extra;
    Label lblInd; LcdView view;

    public Calc()
    {
        Text = "FX-991 Sim";
        ClientSize = new Size(382, 672);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.FromArgb(38, 40, 46);
        KeyPreview = true;
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(new Label { Text = "fx-991 · NATURAL DISPLAY SIM", ForeColor = Color.FromArgb(170, 175, 185), Font = new Font("Segoe UI", 8f, FontStyle.Bold), Bounds = new Rectangle(22, 6, 340, 16) });
        var lcd = new Panel { Bounds = new Rectangle(20, 24, 342, 150), BackColor = Color.FromArgb(196, 210, 186), BorderStyle = BorderStyle.Fixed3D };
        lblInd = new Label { Bounds = new Rectangle(4, 2, 330, 16), Font = new Font("Consolas", 8.5f, FontStyle.Bold), ForeColor = Color.FromArgb(40, 45, 40) };
        view = new LcdView { Bounds = new Rectangle(0, 18, 338, 128), BackColor = lcd.BackColor };
        lcd.Controls.Add(lblInd); lcd.Controls.Add(view);
        Controls.Add(lcd);

        Color dark = Color.FromArgb(22, 22, 26), white = Color.WhiteSmoke;
        Color light = Color.FromArgb(225, 226, 230), black = Color.FromArgb(20, 20, 20);
        Color red = Color.FromArgb(205, 85, 60), blue = Color.FromArgb(55, 95, 160);

        int ux = 22, uw = 52, ug = 5, uh = 28;
        int[] uy = { 168, 214, 260, 306, 352 };
        Func<int, int> X6 = c => ux + c * (uw + ug);
        Control bMenu = null, bOptn = null, bRcl = null, b7 = null, b8 = null;

        // Fila 1: SHIFT ALPHA · · MENU ON
        B("SHIFT", "", "", () => { shift = !shift; alpha = false; }, null, null, X6(0), uy[0], uw, uh, Gold, black, 8f);
        B("ALPHA", "", "", () => { alpha = !alpha; shift = false; }, null, null, X6(1), uy[0], uw, uh, Pink, white, 8f);
        bMenu = B("MENU", "SETUP", "", () => ShowMenu(bMenu), () => ShowSetup(bMenu), null, X6(4), uy[0], uw, uh, dark, white, 8f);
        B("ON", "", "", AllClear, null, null, X6(5), uy[0], uw, uh, dark, white, 8.5f);
        // Fila 2: OPTN CALC ◀ ▶ ∫ x
        bOptn = B("OPTN", "QR", "", () => ShowOptn(bOptn), () => Ins("÷R"), null, X6(0), uy[1], uw, uh, dark, white, 8f);
        B("CALC", "SOLVE", "=", DoCalc, DoSolve, () => Ins("="), X6(1), uy[1], uw, uh, dark, white, 8f);
        var pad = new DPad { Bounds = new Rectangle(X6(2) + 2, uy[0] - 12, 2 * uw + ug - 4, uy[1] + uh - uy[0] + 14) };
        pad.Left = () => { MoveL(); UpdateLcd(); }; pad.Right = () => { MoveR(); UpdateLcd(); };
        pad.Up = () => { shift = alpha = false; Up(); UpdateLcd(); }; pad.Down = () => { shift = alpha = false; Down(); UpdateLcd(); };
        Controls.Add(pad);
        B("∫□", "d/dx", "", () => Ins("∫("), () => Ins("d/dx("), null, X6(4), uy[1], uw, uh, dark, white, 10f);
        B("x", "Σ", "Π", () => VarKey("x"), () => Ins("Σ("), () => Ins("Π("), X6(5), uy[1], uw, uh, dark, white, 10f);
        // Fila 3: ■/■ √ x² xʸ log□□ ln
        B("□⁄□", "a b⁄c", "", FracKey, MixedKey, null, X6(0), uy[2], uw, uh, dark, white, 9f);
        B("√(□)", "∛", "", () => InsT("√(", ")"), () => InsT("∛(", ")"), null, X6(1), uy[2], uw, uh, dark, white, 10f);
        B("x^(2)", "x³", "", () => Ins("²"), () => Ins("³"), null, X6(2), uy[2], uw, uh, dark, white, 9f);
        B("x^(□)", "ˣ√", "", () => InsT("^(", ")"), () => InsT("ʸ√(", ")"), null, X6(3), uy[2], uw, uh, dark, white, 9f);
        B("log_(□)□", "10ˣ", "", () => InsT("log(", ")"), () => InsT("10^(", ")"), null, X6(4), uy[2], uw, uh, dark, white, 8f);
        B("ln", "eˣ", "", () => Ins("ln("), () => InsT("e^(", ")"), null, X6(5), uy[2], uw, uh, dark, white, 9f);
        // Fila 4: (−) °'" x⁻¹ sin cos tan
        B("(−)", "log", "A", () => Ins("−"), () => Ins("log("), () => VarKey("A"), X6(0), uy[3], uw, uh, dark, white, 9f);
        B("°'\"", "FACT", "B", DmsKey, FactKey, () => VarKey("B"), X6(1), uy[3], uw, uh, dark, white, 9f);
        B("x^(−1)", "x!", "C", () => Ins("⁻¹"), () => Ins("!"), () => VarKey("C"), X6(2), uy[3], uw, uh, dark, white, 9f);
        B("sin", "sin⁻¹", "D", () => Ins("sin("), () => Ins("sin⁻¹("), () => VarKey("D"), X6(3), uy[3], uw, uh, dark, white, 9f);
        B("cos", "cos⁻¹", "E", () => Ins("cos("), () => Ins("cos⁻¹("), () => VarKey("E"), X6(4), uy[3], uw, uh, dark, white, 9f);
        B("tan", "tan⁻¹", "F", () => Ins("tan("), () => Ins("tan⁻¹("), () => VarKey("F"), X6(5), uy[3], uw, uh, dark, white, 9f);
        // Fila 5: STO ENG ( ) S⇔D M+
        bRcl = B("STO", "RECALL", "", () => { sto = true; alpha = true; }, () => ShowRcl(bRcl), null, X6(0), uy[4], uw, uh, dark, white, 8.5f);
        B("ENG", "←", "", () => EngKey(-3), () => EngKey(3), null, X6(1), uy[4], uw, uh, dark, white, 8.5f);
        B("(", "Abs", "", () => Ins("("), () => InsT("Abs(", ")"), null, X6(2), uy[4], uw, uh, dark, white, 10f);
        B(")", ",", "x", () => Ins(")"), () => Ins(","), () => VarKey("x"), X6(3), uy[4], uw, uh, dark, white, 10f);
        B("S⇔D", "ab/c⇔d/c", "y", () => SdKey(false), () => SdKey(true), () => VarKey("y"), X6(4), uy[4], uw, uh, dark, white, 8.5f);
        B("M+", "M−", "M", () => MemAdd(1), () => MemAdd(-1), () => VarKey("M"), X6(5), uy[4], uw, uh, dark, white, 9f);

        // Teclado inferior
        int lx = 22, lw = 61, lg = 8, lh = 38;
        int[] ly = { 414, 464, 514, 564 };
        Func<int, int> X5 = c => lx + c * (lw + lg);
        b7 = B("7", "CONST", "", () => Ins("7"), () => ShowConst(b7), null, X5(0), ly[0], lw, lh, light, black, 14f);
        b8 = B("8", "CONV", "", () => Ins("8"), () => ShowConv(b8), null, X5(1), ly[0], lw, lh, light, black, 14f);
        B("9", "RESET", "", () => Ins("9"), ResetAll, null, X5(2), ly[0], lw, lh, light, black, 14f);
        B("DEL", "INS", "", Del, () => { insMode = !insMode; }, null, X5(3), ly[0], lw, lh, red, white, 10f);
        B("AC", "OFF", "", AllClear, Close, null, X5(4), ly[0], lw, lh, red, white, 10f);
        B("4", "", "", () => Ins("4"), null, null, X5(0), ly[1], lw, lh, light, black, 14f);
        B("5", "", "", () => Ins("5"), null, null, X5(1), ly[1], lw, lh, light, black, 14f);
        B("6", "", "", () => Ins("6"), null, null, X5(2), ly[1], lw, lh, light, black, 14f);
        B("×", "nPr", "", () => Ins("×"), () => Ins("ℙ"), null, X5(3), ly[1], lw, lh, light, black, 14f);
        B("÷", "nCr", "", () => Ins("÷"), () => Ins("ℂ"), null, X5(4), ly[1], lw, lh, light, black, 14f);
        B("1", "", "", () => Ins("1"), null, null, X5(0), ly[2], lw, lh, light, black, 14f);
        B("2", "", "", () => Ins("2"), null, null, X5(1), ly[2], lw, lh, light, black, 14f);
        B("3", "", "", () => Ins("3"), null, null, X5(2), ly[2], lw, lh, light, black, 14f);
        B("+", "Pol", "", () => Ins("+"), () => Ins("Pol("), null, X5(3), ly[2], lw, lh, light, black, 14f);
        B("−", "Rec", "", () => Ins("−"), () => Ins("Rec("), null, X5(4), ly[2], lw, lh, light, black, 14f);
        B("0", "Rnd", "", () => Ins("0"), () => Ins("Rnd("), null, X5(0), ly[3], lw, lh, light, black, 14f);
        B(".", "Ran#", "RanInt", () => Ins("."), () => Ins("Ran#"), () => Ins("RanInt#("), X5(1), ly[3], lw, lh, light, black, 14f);
        B("×10^(x)", "π", "e", () => Ins("ᴇ"), () => Ins("π"), () => Ins("e"), X5(2), ly[3], lw, lh, light, black, 10f);
        B("Ans", "", "", () => Ins("Ans"), null, null, X5(3), ly[3], lw, lh, light, black, 10f);
        B("=", "≈", "", Eval, () => { Eval(); if (hasVal) { dispMode = 0; extra = null; ShowResult(); } }, null, X5(4), ly[3], lw, lh, blue, white, 14f);

        Controls.Add(new Label { Text = "Teclado: 0-9 + - * / ^ ( ) , ! %  Enter  Retroceso=DEL  Esc=AC\nletras: s c t (trig) l=ln g=log r=√ p=π e i x y A-F (variables)", ForeColor = Color.FromArgb(130, 135, 145), Font = new Font("Segoe UI", 7.5f), Bounds = new Rectangle(10, 608, 362, 30), TextAlign = ContentAlignment.MiddleCenter });

        foreach (Control c in Controls) if (c != lcd && c.Top > 150) c.Top += 32;
        UpdateLcd();
    }

#if TEST
    public void Demo(string e, bool eval) { expr = e; cur = e.Length; if (eval) Compute(); UpdateLcd(); }
#endif

    Control B(string main, string sh, string al, Action a, Action sa, Action aa, int x, int y, int w, int h, Color bg, Color fg, float fs)
    {
        var lf = new Font("Segoe UI Semibold", 8f);
        if (sh != "" && al != "")
        {
            int aw = al.Length == 1 ? 14 : w / 2;
            Controls.Add(new Label { Text = sh, ForeColor = Gold, Font = lf, TextAlign = ContentAlignment.MiddleLeft, Bounds = new Rectangle(x - 3, y - 16, w - aw + 3, 15) });
            Controls.Add(new Label { Text = al, ForeColor = Pink, Font = lf, TextAlign = ContentAlignment.MiddleRight, Bounds = new Rectangle(x + w - aw, y - 16, aw + 2, 15) });
        }
        else if (sh != "" || al != "")
            Controls.Add(new Label { Text = sh != "" ? sh : al, ForeColor = sh != "" ? Gold : Pink, Font = lf, TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(x - 6, y - 16, w + 12, 15) });

        var b = new KeyButton(main, fs) { Bounds = new Rectangle(x, y, w, h + 3), BackColor = bg, ForeColor = fg };
        b.Click += (o, e) =>
        {
            if (main == "SHIFT" || main == "ALPHA") { a(); UpdateLcd(); return; }
            Action act = (alpha && aa != null) ? aa : (shift && sa != null) ? sa : a;
            shift = false; alpha = false;
            stoArmed = sto; sto = false;
            act();
            stoArmed = false;
            UpdateLcd();
        };
        Controls.Add(b);
        return b;
    }

    // ── Edición ──
    readonly List<string> hist = new List<string>();
    int histIdx = -1;

    void InsT(string before, string after) { Ins(before + after); cur -= after.Length; }

    // □/□: plantilla de fracción; si hay un número justo antes, pasa al numerador.
    void FracKey()
    {
        if (justEval) { justEval = false; expr = "(Ans)⁄()"; cur = expr.Length - 1; return; }
        int st = cur;
        while (st > 0 && (char.IsDigit(expr[st - 1]) || expr[st - 1] == '.')) st--;
        if (st < cur)
        {
            string num = expr.Substring(st, cur - st);
            expr = expr.Remove(st, cur - st); cur = st;
            InsT("(" + num + ")⁄(", ")");
        }
        else InsT("(", ")⁄()");
    }

    void MixedKey()
    {
        if (justEval) { justEval = false; expr = ""; cur = 0; }
        bool digitsBefore = cur > 0 && char.IsDigit(expr[cur - 1]);
        if (digitsBefore) InsT("⌟(", ")⁄()"); else InsT("", "⌟()⁄()");
    }

    int Match(int k, int dir)   // índice del paréntesis que cierra/abre al de la posición k
    {
        int d = 0;
        for (int j = k; j >= 0 && j < expr.Length; j += dir)
        {
            if (expr[j] == '(') d += dir > 0 ? 1 : -1;
            else if (expr[j] == ')') d += dir > 0 ? -1 : 1;
            if (d == 0) return j;
        }
        return -1;
    }

    // ▲/▼ dentro de una fracción: salta entre numerador y denominador.
    bool MoveVert(bool up)
    {
        int pos = cur;
        while (true)
        {
            int d = 0, p = -1;
            for (int j = pos - 1; j >= 0; j--)
            {
                if (expr[j] == ')') d++;
                else if (expr[j] == '(') { if (d == 0) { p = j; break; } d--; }
            }
            if (p < 0) return false;
            int q = Match(p, 1);
            if (q < 0) return false;
            if (!up && q + 2 < expr.Length && expr[q + 1] == '⁄' && expr[q + 2] == '(')
            {
                int r = Match(q + 2, 1); cur = r < 0 ? expr.Length : r; return true;
            }
            if (up && p >= 2 && expr[p - 1] == '⁄' && expr[p - 2] == ')') { cur = p - 2; return true; }
            pos = p;
        }
    }

    void Up()
    {
        if (!justEval && MoveVert(true)) return;
        if (hist.Count == 0) return;
        histIdx = histIdx < 0 ? hist.Count - 1 : Math.Max(0, histIdx - 1);
        LoadHist();
    }

    void Down()
    {
        if (!justEval && MoveVert(false)) return;
        if (histIdx < 0) return;
        if (histIdx >= hist.Count - 1) { histIdx = -1; AllClear(); return; }
        histIdx++;
        LoadHist();
    }

    void LoadHist() { expr = hist[histIdx]; cur = expr.Length; Compute(); }

    void Ins(string t)
    {
        histIdx = -1;
        if (justEval)
        {
            justEval = false;
            if ("+−×÷^²³⁻!ℂℙ%[∠⁄".IndexOf(t[0]) >= 0) { expr = "Ans"; cur = 3; }
            else { expr = ""; cur = 0; }
        }
        if (insMode && cur < expr.Length) { int st = cur; MoveR(); expr = expr.Remove(st, cur - st); cur = st; }
        expr = expr.Insert(cur, t); cur += t.Length;
    }

    bool IsToken(string t) { return t.Length > 1; }

    void MoveL()
    {
        justEval = false;
        if (cur == 0) return;
        if (expr[cur - 1] == ']') { int j = expr.LastIndexOf('[', cur - 1); if (j >= 0) { cur = j; return; } }
        string before = expr.Substring(0, cur);
        if (before.EndsWith(")⁄(", StringComparison.Ordinal)) { cur -= 3; return; }
        if (before.EndsWith("⁻¹", StringComparison.Ordinal) || before.EndsWith("÷R", StringComparison.Ordinal)) { cur -= 2; return; }
        foreach (string t in Parser.Names) if (t.Length > 1 && before.EndsWith(t, StringComparison.Ordinal)) { cur -= t.Length; return; }
        cur--;
    }

    void MoveR()
    {
        justEval = false;
        if (cur >= expr.Length) return;
        if (expr[cur] == '[') { int j = expr.IndexOf(']', cur); if (j >= 0) { cur = j + 1; return; } }
        if (string.CompareOrdinal(expr, cur, ")⁄(", 0, 3) == 0) { cur += 3; return; }
        if (string.CompareOrdinal(expr, cur, "⁻¹", 0, 2) == 0 || string.CompareOrdinal(expr, cur, "÷R", 0, 2) == 0) { cur += 2; return; }
        foreach (string t in Parser.Names) if (t.Length > 1 && string.CompareOrdinal(expr, cur, t, 0, t.Length) == 0) { cur += t.Length; return; }
        cur++;
    }

    void Del()
    {
        justEval = false;
        if (cur == 0) return;
        int end = cur;
        MoveL();
        expr = expr.Remove(cur, end - cur);
    }

    void AllClear() { expr = ""; cur = 0; justEval = false; resultText = "0"; extra = null; hasVal = false; dispMode = 0; }

    // ── Cálculo ──
    bool Compute()
    {
        try
        {
            var p = new Parser(expr);
            Complex v = p.Run();
            Parser.Vars["Ans"] = v;
            lastVal = v; hasVal = true; extra = p.Extra; justEval = true; Fmt.EngOff = 0;
            bool fracIn = expr.IndexOfAny(new[] { '⁄', '÷', '⌟', '/' }) >= 0 && !expr.Contains("÷R");
            dispMode = (fracIn && extra == null && v.Imaginary == 0 && Fmt.Frac(v.Real) != null) ? (expr.Contains("⌟") && Fmt.Mixed(v.Real) != null ? 2 : 1) : 0;
            ShowResult();
            return true;
        }
        catch (CalcEx ex) { resultText = ex.Message; extra = null; hasVal = false; return false; }
    }

    void Eval()
    {
        if (expr.Length == 0) return;
        if (Compute() && (hist.Count == 0 || hist[hist.Count - 1] != expr)) hist.Add(expr);
        histIdx = -1;
    }

    void ShowResult()
    {
        if (!hasVal) return;
        bool real = lastVal.Imaginary == 0;
        string r = null;
        if (dispMode == 0 && extra != null) r = extra;
        else if (real && dispMode == 1) r = Fmt.Frac(lastVal.Real);
        else if (real && dispMode == 2) r = Fmt.Mixed(lastVal.Real);
        else if (real && dispMode == 3) r = Fmt.Dms(lastVal.Real);
        else if (real && dispMode == 5) r = Fmt.Factor(lastVal.Real);
        resultText = r ?? Fmt.Cx(lastVal, dispMode == 4);
    }

    void SdKey(bool mixed)
    {
        if (!hasVal || lastVal.Imaginary != 0) return;
        if (mixed) dispMode = dispMode == 2 ? 1 : 2;
        else dispMode = (dispMode == 1 || dispMode == 2) ? 0 : 1;
        ShowResult();
    }

    void DmsKey()
    {
        if (justEval && hasVal && lastVal.Imaginary == 0) { dispMode = dispMode == 3 ? 0 : 3; ShowResult(); }
        else Ins("°");
    }

    void EngKey(int step)
    {
        if (Cfg.Cplx && step < 0 && !justEval) { Ins("i"); return; }   // en CMPLX la tecla ENG escribe i
        if (!hasVal) return;
        if (dispMode != 4) { dispMode = 4; Fmt.EngOff = 0; }
        else Fmt.EngOff += step;
        ShowResult();
    }

    void FactKey()
    {
        if (!hasVal || lastVal.Imaginary != 0) return;
        if (Fmt.Factor(lastVal.Real) == null) { resultText = "Math ERROR"; return; }
        dispMode = dispMode == 5 ? 0 : 5; ShowResult();
    }

    void ResetAll() { Cfg.Reset(); Parser.ResetVars(); AllClear(); insMode = false; }

    void MemAdd(int sign)
    {
        if (expr.Length == 0) return;
        if (justEval && hasVal) { Parser.Vars["M"] += sign * lastVal; return; }
        if (Compute()) Parser.Vars["M"] += sign * lastVal;
    }

    void VarKey(string n)
    {
        if (stoArmed)
        {
            Parser.Vars[n] = Parser.Vars["Ans"];
            resultText = n + " = " + Fmt.Cx(Parser.Vars[n]);
            extra = null; justEval = true;
            return;
        }
        Ins(n);
    }

    string AskValue(string title, string label, double def)
    {
        return Prompt.Ask(this, title, label, def.ToString("R", Cfg.Inv));
    }

    void DoCalc()
    {
        if (expr.Length == 0) return;
        foreach (string v in Parser.VarsUsed(expr))
        {
            string inp = AskValue("CALC", v + " = ?", Parser.Vars[v].Real);
            if (inp == null) return;
            try { Parser.Vars[v] = Parser.Eval(inp); }
            catch (CalcEx ex) { resultText = ex.Message; return; }
        }
        Compute();
    }

    void DoSolve()
    {
        if (expr.Length == 0) return;
        int eq = expr.IndexOf('=');
        string f = eq >= 0 ? "(" + expr.Substring(0, eq) + ")−(" + expr.Substring(eq + 1) + ")" : expr;
        var vs = Parser.VarsUsed(expr);
        string sv = vs.Contains("x") ? "x" : vs.Count > 0 ? vs[0] : null;
        if (sv == null) { resultText = "Sin variable"; return; }
        foreach (string v in vs)
        {
            if (v == sv) continue;
            string iv = AskValue("SOLVE", v + " = ?", Parser.Vars[v].Real);
            if (iv == null) return;
            try { Parser.Vars[v] = Parser.EvalReal(iv); } catch (CalcEx ex) { resultText = ex.Message; return; }
        }
        string inp = AskValue("SOLVE", "Valor inicial de " + sv, Parser.Vars[sv].Real);
        if (inp == null) return;
        Complex save = Parser.Vars[sv];
        try
        {
            double x0 = Parser.EvalReal(inp);
            double root = Parser.Solve(f, sv, x0);
            Parser.Vars[sv] = root;
            double lr = Parser.EvalReal(f);
            lastVal = root; hasVal = true; dispMode = 0; justEval = true;
            extra = sv + "=" + Fmt.Real(root) + "  L−R=" + Fmt.Real(lr);
            ShowResult();
        }
        catch (CalcEx ex) { Parser.Vars[sv] = save; resultText = ex.Message; hasVal = false; }
    }

    // ── Menús emergentes ──
    ToolStripMenuItem MI(string t, Action a)
    {
        var m = new ToolStripMenuItem(t);
        m.Click += (o, e) => { a(); ShowResult(); UpdateLcd(); };
        return m;
    }
    ToolStripMenuItem Check(string t, bool on, Action a) { var m = MI(t, a); m.Checked = on; return m; }
    void Pop(Control c, ContextMenuStrip m) { m.Font = new Font("Segoe UI", 9.5f); m.Show(c, new Point(0, c.Height)); }

    void ShowMenu(Control c)
    {
        var m = new ContextMenuStrip();
        m.Items.Add(Check("1: Calcular", !Cfg.Cplx, () => { Cfg.Cplx = false; AllClear(); }));
        m.Items.Add(Check("2: Complejos", Cfg.Cplx, () => { Cfg.Cplx = true; AllClear(); }));
        m.Items.Add(MI("3: Base-N", () => Open(new BaseNForm())));
        m.Items.Add(MI("4: Matrices", () => Open(new MatrixForm())));
        m.Items.Add(MI("5: Vectores", () => Open(new VectorForm())));
        m.Items.Add(MI("6: Estadística", () => Open(new StatsForm())));
        m.Items.Add(MI("7: Distribución", () => Open(new DistForm())));
        m.Items.Add(MI("8: Hoja de cálculo", () => Open(new SheetForm())));
        m.Items.Add(MI("9: Tabla", () => Open(new TableForm())));
        m.Items.Add(MI("A: Ecuaciones", () => Open(new EquationForm())));
        m.Items.Add(MI("B: Inecuaciones", () => Open(new InequalityForm())));
        m.Items.Add(MI("C: Proporción", () => Open(new RatioForm())));
        Pop(c, m);
    }

    void Open(Form f) { f.Show(this); }

    void ShowSetup(Control c)
    {
        var m = new ContextMenuStrip();
        m.Items.Add(Check("Grados (Deg)", Cfg.Ang == 0, () => Cfg.Ang = 0));
        m.Items.Add(Check("Radianes (Rad)", Cfg.Ang == 1, () => Cfg.Ang = 1));
        m.Items.Add(Check("Gradianes (Gra)", Cfg.Ang == 2, () => Cfg.Ang = 2));
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add(Check("Norm 1", Cfg.Fix < 0 && Cfg.Sci == 0 && Cfg.Norm == 1, () => { Cfg.Fix = -1; Cfg.Sci = 0; Cfg.Norm = 1; }));
        m.Items.Add(Check("Norm 2", Cfg.Fix < 0 && Cfg.Sci == 0 && Cfg.Norm == 2, () => { Cfg.Fix = -1; Cfg.Sci = 0; Cfg.Norm = 2; }));
        var fix = new ToolStripMenuItem("Fix (decimales)");
        for (int n = 0; n <= 9; n++) { int k = n; fix.DropDownItems.Add(Check(k.ToString(), Cfg.Fix == k, () => { Cfg.Fix = k; Cfg.Sci = 0; })); }
        fix.Checked = Cfg.Fix >= 0;
        m.Items.Add(fix);
        var sci = new ToolStripMenuItem("Sci (cifras significativas)");
        for (int n = 1; n <= 10; n++) { int k = n; sci.DropDownItems.Add(Check(k.ToString(), Cfg.Sci == k, () => { Cfg.Sci = k; Cfg.Fix = -1; })); }
        sci.Checked = Cfg.Sci > 0;
        m.Items.Add(sci);
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add(Check("Complejos: a+bi", !Cfg.Polar, () => Cfg.Polar = false));
        m.Items.Add(Check("Complejos: r∠θ", Cfg.Polar, () => Cfg.Polar = true));
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add(MI("RESET (configuración y memoria)", ResetAll));
        Pop(c, m);
    }

    void ShowOptn(Control c)
    {
        var m = new ContextMenuStrip();
        if (Cfg.Cplx)
        {
            foreach (string t in new[] { "arg(", "Conjg(", "ReP(", "ImP(" }) { string k = t; m.Items.Add(MI(k.TrimEnd('('), () => Ins(k))); }
            m.Items.Add(MI("i  (unidad imaginaria)", () => Ins("i")));
            m.Items.Add(MI("∠  (forma polar)", () => Ins("∠")));
            m.Items.Add(Check("Mostrar a+bi", !Cfg.Polar, () => Cfg.Polar = false));
            m.Items.Add(Check("Mostrar r∠θ", Cfg.Polar, () => Cfg.Polar = true));
            m.Items.Add(new ToolStripSeparator());
        }
        var hyp = new ToolStripMenuItem("Hiperbólicas");
        foreach (string t in new[] { "sinh(", "cosh(", "tanh(", "sinh⁻¹(", "cosh⁻¹(", "tanh⁻¹(" }) { string k = t; hyp.DropDownItems.Add(MI(k.TrimEnd('('), () => Ins(k))); }
        m.Items.Add(hyp);
        var num = new ToolStripMenuItem("Cálculo numérico");
        string[,] nf = { { "GCD(a,b)  máximo común divisor", "GCD(" }, { "LCM(a,b)  mínimo común múltiplo", "LCM(" }, { "Int(x)  parte entera", "Int(" }, { "Intg(x)  mayor entero ≤ x", "Intg(" }, { "RanInt#(a,b)  entero aleatorio", "RanInt#(" }, { "Ran#  aleatorio 0-1", "Ran#" }, { "Rnd(x)  redondear al formato", "Rnd(" }, { "Pol(x,y)  a polares", "Pol(" }, { "Rec(r,θ)  a rectangulares", "Rec(" }, { "ʸ√(n,x)  raíz n-ésima", "ʸ√(" }, { "%  porcentaje", "%" } };
        for (int r = 0; r < nf.GetLength(0); r++) { string k = nf[r, 1]; num.DropDownItems.Add(MI(nf[r, 0], () => Ins(k))); }
        m.Items.Add(num);
        var calc = new ToolStripMenuItem("Cálculo (∫, d/dx, Σ, Π)");
        string[,] cf = { { "∫(f(x), a, b)  integral definida", "∫(" }, { "d/dx(f(x), a)  derivada en un punto", "d/dx(" }, { "Σ(f(x), a, b)  sumatoria", "Σ(" }, { "Π(f(x), a, b)  productoria", "Π(" } };
        for (int r = 0; r < cf.GetLength(0); r++) { string k = cf[r, 1]; calc.DropDownItems.Add(MI(cf[r, 0], () => Ins(k))); }
        m.Items.Add(calc);
        Pop(c, m);
    }

    void ShowHyp(Control c)
    {
        var m = new ContextMenuStrip();
        foreach (string t in new[] { "sinh(", "cosh(", "tanh(", "sinh⁻¹(", "cosh⁻¹(", "tanh⁻¹(" }) { string k = t; m.Items.Add(MI(k.TrimEnd('('), () => Ins(k))); }
        Pop(c, m);
    }

    void ShowRcl(Control c)
    {
        var m = new ContextMenuStrip();
        foreach (string v in Parser.VarNames) { string k = v; m.Items.Add(MI(k + " = " + Fmt.Cx(Parser.Vars[k]), () => Ins(k))); }
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add(MI("Borrar variables", () => Parser.ResetVars()));
        Pop(c, m);
    }

    void ShowConst(Control c)
    {
        var m = new ContextMenuStrip();
        for (int r = 0; r < Consts.GetLength(0); r++)
        {
            string val = "(" + Consts[r, 1].Replace("E", "ᴇ").Replace("-", "−") + ")";
            m.Items.Add(MI(Consts[r, 0], () => Ins(val)));
        }
        Pop(c, m);
    }

    void ShowConv(Control c)
    {
        var m = new ContextMenuStrip();
        foreach (string n in Conv.Names) { string k = n; m.Items.Add(MI(k, () => Ins("[" + k + "]"))); }
        Pop(c, m);
    }

    // ── Pantalla ──
    void UpdateLcd()
    {
        var ind = new List<string>();
        if (shift) ind.Add("S");
        if (alpha) ind.Add("A");
        if (sto) ind.Add("STO");
        ind.Add(Cfg.AngName);
        if (Cfg.Cplx) ind.Add("CMPLX" + (Cfg.Polar ? " r∠θ" : ""));
        if (Cfg.Fix >= 0) ind.Add("FIX" + Cfg.Fix);
        else if (Cfg.Sci > 0) ind.Add("SCI" + Cfg.Sci);
        else if (Cfg.Norm == 2) ind.Add("NORM2");
        if (Parser.Vars["M"] != Complex.Zero) ind.Add("M");
        if (dispMode == 4) ind.Add("ENG");
        if (insMode) ind.Add("INS");
        lblInd.Text = string.Join("  ", ind);
        Text = "FX-991 Sim — " + (Cfg.Cplx ? "Complejos" : "Calcular");

        view.Expr = expr.Insert(cur, "▏");
        view.Result = resultText;
        view.MathResult = hasVal;
        view.Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Enter: Eval(); break;
            case Keys.Back: Del(); break;
            case Keys.Escape: case Keys.Delete: AllClear(); break;
            case Keys.Left: MoveL(); break;
            case Keys.Right: MoveR(); break;
            case Keys.Up: Up(); break;
            case Keys.Down: Down(); break;
            default: return base.ProcessCmdKey(ref msg, keyData);
        }
        shift = false; alpha = false;
        UpdateLcd();
        return true;
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        char c = e.KeyChar;
        string t = null;
        if (char.IsDigit(c) || c == '.' || c == '(' || c == ')' || c == '!' || c == '%' || c == ',') t = c.ToString();
        else if (c == '+') t = "+";
        else if (c == '-') t = "−";
        else if (c == '*') t = "×";
        else if (c == '/') { FracKey(); UpdateLcd(); e.Handled = true; return; }
        else if (c == '^') t = "^(";
        else if (c == 'p') t = "π";
        else if (c == 'e') t = "e";
        else if (c == 'i') t = "i";
        else if (c == 'x') t = "x";
        else if (c == 'y') t = "y";
        else if (c >= 'A' && c <= 'F') t = c.ToString();
        else if (c == 's') t = "sin(";
        else if (c == 'c') t = "cos(";
        else if (c == 't') t = "tan(";
        else if (c == 'l') t = "ln(";
        else if (c == 'g') t = "log(";
        else if (c == 'r') t = "√(";
        if (c == '=') { Eval(); UpdateLcd(); e.Handled = true; return; }
        if (t != null) { shift = false; alpha = false; Ins(t); UpdateLcd(); e.Handled = true; }
    }

#if TEST
    [STAThread]
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        string[] cases = {
            "2+3×4", "−2²", "2^(3)^(2)", "2⁄3^(2)", "x^(2)⁄3", "2^(−1)", "2^(3)⁄4", "sin(30)", "cos(90)", "tan(45)", "sin⁻¹(0.5)", "√(2)²", "5ℂ2", "5ℙ2", "10!",
            "log(1000)", "log(2,8)", "ln(e)", "2π", "3(4+5", "1÷3", "1ᴇ3+1", "∛(−27)", "4⁻¹", "1÷0", "tan(90)", "2+",
            "∫(x²,0,3)", "∫(sin(x),0,180)", "d/dx(x³,2)", "Σ(x,1,100)", "Π(x,1,5)", "Pol(3,4)", "Rec(2,60)", "GCD(12,18)",
            "LCM(4,6)", "Int(−2.5)", "Intg(−2.5)", "sinh(1)", "cosh⁻¹(2)", "(−8)^(1÷3)", "ʸ√(3,27)", "12°30°", "100[in▸cm]",
            "212[°F▸°C]", "50%", "√(−4)", "1⁄2+1⁄3", "2⌟1⁄2×2", "17÷R5", "3⁄4²" };
        foreach (string c in cases)
        {
            string r;
            try { var p = new Parser(c); Complex v = p.Run(); r = Fmt.Cx(v) + (p.Extra != null ? "   [" + p.Extra + "]" : "") + "   frac=" + (Fmt.Frac(v.Real) ?? "-"); }
            catch (CalcEx ex) { r = ex.Message; }
            Console.WriteLine(c + "  =  " + r);
        }
        Cfg.Cplx = true;
        foreach (string c in new[] { "√(−4)", "(1+2i)(3−i)", "i²", "Abs(3+4i)", "arg(1+i)", "2∠30", "Conjg(2+3i)", "(1+i)÷(1−i)", "ln(−1)" })
        {
            string r; try { r = Fmt.Cx(Parser.Eval(c)); } catch (CalcEx ex) { r = ex.Message; }
            Console.WriteLine("[CMPLX] " + c + "  =  " + r);
        }
        Cfg.Cplx = false;
        Parser.Vars["x"] = 0;
        Console.WriteLine("SOLVE x²−2=0 → " + Parser.Solve("x²−2", "x", 1));
        Console.WriteLine("Poly x³−6x²+11x−6: " + string.Join(", ", Array.ConvertAll(NumUtil.PolyRoots(new double[] { 1, -6, 11, -6 }), z => Fmt.Cx(z))));
        Console.WriteLine("Poly x⁴+1: " + string.Join(", ", Array.ConvertAll(NumUtil.PolyRoots(new double[] { 1, 0, 0, 0, 1 }), z => Fmt.Cx(z))));
        Console.WriteLine("Poly x²+2x+5: " + string.Join(", ", Array.ConvertAll(NumUtil.PolyRoots(new double[] { 1, 2, 5 }), z => Fmt.Cx(z))));
        string msg; var sol = NumUtil.SolveSystem(new double[,] { { 1, 1, 3 }, { 1, -1, 1 } }, 2, out msg);
        Console.WriteLine("Sistema x+y=3, x−y=1: " + (sol == null ? msg : sol[0] + ", " + sol[1]));
        Console.WriteLine("det [[1,2],[3,4]] = " + NumUtil.Det(new double[,] { { 1, 2 }, { 3, 4 } }));
        Console.WriteLine("Phi(1.96) = " + NumUtil.Phi(1.96) + "   Phi(-5) = " + NumUtil.Phi(-5));
        Console.WriteLine("Desigualdad x²−3x+2>0: " + InequalityForm.SolveIneq(new double[] { 1, -3, 2 }, ">"));
        Console.WriteLine("Desigualdad x²−3x+2≤0: " + InequalityForm.SolveIneq(new double[] { 1, -3, 2 }, "≤"));
        Console.WriteLine("Desigualdad x²+1>0: " + InequalityForm.SolveIneq(new double[] { 1, 0, 1 }, ">"));
        Console.WriteLine("BaseN 'h1F + b101' → " + BaseNForm.EvalInt("#h1F + #b101", 10));
        Console.WriteLine("BaseN 'not 0' → " + BaseNForm.EvalInt("not 0", 10));

        // Capturas de las ventanas
        var c1 = new Calc(); c1.Demo("1⁄2+1⁄3", true); Snap(c1, "shot_calc.png");
        var c2 = new Calc(); c2.Demo("2.5×(3×4)⁄(5)+√(2)+x^(2)", false); Snap(c2, "shot_calc2.png");
        var c3 = new Calc(); c3.Demo("2.5×(3×4)⁄()", false); Snap(c3, "shot_calc3.png");
        Snap(new EquationForm(), "shot_eq.png");
        Snap(new MatrixForm(), "shot_mat.png");
        Snap(new StatsForm(), "shot_stats.png");
        Snap(new DistForm(), "shot_dist.png");
    }
    static void Snap(Form f, string file)
    {
        f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, -3000); f.ShowInTaskbar = false;
        f.Show(); Application.DoEvents();
        using (var bmp = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height)); bmp.Save(System.IO.Path.Combine(System.IO.Path.GetTempPath(), file)); }
        f.Close();
    }
#else
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new Calc());
    }
#endif
}

// ───────────────────────────── Cuadro de entrada ─────────────────────────────
static class Prompt
{
    public static string Ask(IWin32Window owner, string title, string label, string def)
    {
        var f = new Form { Text = title, ClientSize = new Size(300, 108), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false };
        var l = new Label { Text = label, Bounds = new Rectangle(12, 10, 276, 20) };
        var t = new TextBox { Text = def, Bounds = new Rectangle(12, 34, 276, 23), Font = new Font("Consolas", 11f) };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Bounds = new Rectangle(132, 70, 75, 28) };
        var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(213, 70, 75, 28) };
        f.Controls.AddRange(new Control[] { l, t, ok, cancel });
        f.AcceptButton = ok; f.CancelButton = cancel;
        t.SelectAll();
        return f.ShowDialog(owner) == DialogResult.OK ? t.Text : null;
    }
}

// ───────────────────────────── Base de ventanas de modo ─────────────────────────────
class Dlg : Form
{
    protected static readonly Font Mono = new Font("Consolas", 10f);
    public Dlg(string title, int w, int h)
    {
        Text = title; ClientSize = new Size(w, h);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
        Font = new Font("Segoe UI", 9f); BackColor = Color.FromArgb(245, 246, 248);
    }
    protected Label Lbl(string t, int x, int y, int w) { var l = new Label { Text = t, Bounds = new Rectangle(x, y + 3, w, 18) }; Controls.Add(l); return l; }
    protected TextBox Box(int x, int y, int w, string def) { var t = new TextBox { Bounds = new Rectangle(x, y, w, 23), Text = def, Font = Mono }; Controls.Add(t); return t; }
    protected Button Btn(string t, int x, int y, int w, Action a) { var b = new Button { Text = t, Bounds = new Rectangle(x, y, w, 28) }; b.Click += (o, e) => a(); Controls.Add(b); return b; }
    protected TextBox Output(int x, int y, int w, int h) { var t = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Bounds = new Rectangle(x, y, w, h), Font = Mono, BackColor = Color.FromArgb(220, 230, 212), WordWrap = false }; Controls.Add(t); return t; }
    protected ComboBox Combo(int x, int y, int w, params string[] items) { var c = new ComboBox { Bounds = new Rectangle(x, y, w, 23), DropDownStyle = ComboBoxStyle.DropDownList }; c.Items.AddRange(items); c.SelectedIndex = 0; Controls.Add(c); return c; }
    protected static double Num(TextBox t, string name)
    {
        string s = t.Text.Trim();
        if (s.Length == 0) throw new CalcEx(name + ": vacío");
        try { return Parser.EvalReal(s); } catch (CalcEx e) { throw new CalcEx(name + ": " + e.Message); }
    }
    protected static string F(double v) { return Fmt.Real(v); }
    protected static void Run(TextBox outp, Func<string> f) { try { outp.Text = f(); } catch (CalcEx e) { outp.Text = e.Message; } }
    public static List<double> ParseList(string text)
    {
        var res = new List<double>();
        foreach (string p in text.Split(new[] { ' ', '\t', '\r', '\n', ';', ',' }, StringSplitOptions.RemoveEmptyEntries))
            res.Add(Parser.EvalReal(p));
        return res;
    }
}

// ───────────────────────────── A: Ecuaciones ─────────────────────────────
class EquationForm : Dlg
{
    ComboBox type; TextBox[,] cells = new TextBox[4, 5]; Label[] hdr = new Label[5]; Label form; TextBox outp;
    public EquationForm() : base("Ecuaciones", 470, 440)
    {
        Lbl("Tipo:", 12, 12, 40);
        type = Combo(55, 12, 250, "Sistema 2 incógnitas", "Sistema 3 incógnitas", "Sistema 4 incógnitas", "Polinomio grado 2", "Polinomio grado 3", "Polinomio grado 4");
        form = Lbl("", 12, 40, 440);
        for (int c = 0; c < 5; c++) { hdr[c] = Lbl("", 40 + c * 84, 64, 80); hdr[c].TextAlign = ContentAlignment.MiddleCenter; }
        for (int r = 0; r < 4; r++) for (int c = 0; c < 5; c++) cells[r, c] = Box(40 + c * 84, 86 + r * 30, 78, "0");
        Btn("Resolver", 12, 210, 100, Solve);
        outp = Output(12, 246, 446, 182);
        type.SelectedIndexChanged += (o, e) => Relayout();
        Relayout();
    }
    void Relayout()
    {
        int t = type.SelectedIndex;
        string[] vn = { "x", "y", "z", "t" };
        if (t <= 2)
        {
            int n = t + 2;
            form.Text = n == 2 ? "a₁x + b₁y = c₁" : n == 3 ? "a₁x + b₁y + c₁z = d₁" : "a₁x + b₁y + c₁z + d₁t = e₁";
            for (int c = 0; c < 5; c++) { hdr[c].Visible = c <= n; hdr[c].Text = c < n ? vn[c] : "= "; }
            for (int r = 0; r < 4; r++) for (int c = 0; c < 5; c++) cells[r, c].Visible = r < n && c <= n;
        }
        else
        {
            int d = t - 1;
            form.Text = d == 2 ? "ax² + bx + c = 0" : d == 3 ? "ax³ + bx² + cx + d = 0" : "ax⁴ + bx³ + cx² + dx + e = 0";
            for (int c = 0; c < 5; c++) { hdr[c].Visible = c <= d; hdr[c].Text = ((char)('a' + c)).ToString(); }
            for (int r = 0; r < 4; r++) for (int c = 0; c < 5; c++) cells[r, c].Visible = r == 0 && c <= d;
        }
        outp.Text = "";
    }
    void Solve()
    {
        Run(outp, () =>
        {
            int t = type.SelectedIndex;
            var sb = new StringBuilder();
            if (t <= 2)
            {
                int n = t + 2;
                var m = new double[n, n + 1];
                for (int r = 0; r < n; r++) for (int c = 0; c <= n; c++) m[r, c] = Num(cells[r, c], "fila " + (r + 1));
                string msg;
                var x = NumUtil.SolveSystem(m, n, out msg);
                if (x == null) return msg;
                string[] vn = { "x", "y", "z", "t" };
                for (int k = 0; k < n; k++) sb.AppendLine(vn[k] + " = " + F(x[k]) + (Fmt.Frac(x[k]) != null ? "   (" + Fmt.Frac(x[k]) + ")" : ""));
                return sb.ToString();
            }
            int d = t - 1;
            var co = new double[d + 1];
            for (int c = 0; c <= d; c++) co[c] = Num(cells[0, c], ((char)('a' + c)).ToString());
            if (co[0] == 0) return "Math ERROR (a no puede ser 0)";
            var roots = NumUtil.PolyRoots(co);
            for (int k = 0; k < roots.Length; k++)
            {
                string fr = roots[k].Imaginary == 0 ? Fmt.Frac(roots[k].Real) : null;
                sb.AppendLine("x" + (k + 1) + " = " + Fmt.Cx(roots[k]) + (fr != null ? "   (" + fr + ")" : ""));
            }
            if (d == 2)
            {
                double h = -co[1] / (2 * co[0]), kk = co[2] - co[1] * co[1] / (4 * co[0]);
                sb.AppendLine();
                sb.AppendLine((co[0] > 0 ? "Mínimo" : "Máximo") + " en x = " + F(h) + ",  y = " + F(kk));
            }
            return sb.ToString();
        });
    }
}

// ───────────────────────────── B: Inecuaciones ─────────────────────────────
class InequalityForm : Dlg
{
    ComboBox deg, op; TextBox[] cells = new TextBox[5]; Label[] hdr = new Label[5]; TextBox outp;
    public InequalityForm() : base("Inecuaciones", 470, 300)
    {
        Lbl("Grado:", 12, 12, 50);
        deg = Combo(65, 12, 60, "2", "3", "4");
        Lbl("Signo:", 140, 12, 45);
        op = Combo(188, 12, 60, ">", "<", "≥", "≤");
        for (int c = 0; c < 5; c++) { hdr[c] = Lbl(((char)('a' + c)).ToString(), 40 + c * 84, 48, 78); hdr[c].TextAlign = ContentAlignment.MiddleCenter; cells[c] = Box(40 + c * 84, 70, 78, "0"); }
        Btn("Resolver", 12, 108, 100, Solve);
        outp = Output(12, 146, 446, 142);
        deg.SelectedIndexChanged += (o, e) => { int d = deg.SelectedIndex + 2; for (int c = 0; c < 5; c++) { cells[c].Visible = hdr[c].Visible = c <= d; } };
        deg.SelectedIndex = 0; for (int c = 3; c < 5; c++) cells[c].Visible = hdr[c].Visible = false;
    }
    void Solve()
    {
        Run(outp, () =>
        {
            int d = deg.SelectedIndex + 2;
            var co = new double[d + 1];
            for (int c = 0; c <= d; c++) co[c] = Num(cells[c], ((char)('a' + c)).ToString());
            if (co[0] == 0) return "Math ERROR (a no puede ser 0)";
            return SolveIneq(co, (string)op.SelectedItem);
        });
    }
    static double PolyAt(double[] c, double x) { double r = 0; foreach (double k in c) r = r * x + k; return r; }
    public static string SolveIneq(double[] co, string op)
    {
        var rs = new List<double>();
        foreach (var z in NumUtil.PolyRoots(co))
            if (z.Imaginary == 0 && !rs.Exists(r => Math.Abs(r - z.Real) < 1e-9 * Math.Max(1, Math.Abs(r)))) rs.Add(z.Real);
        rs.Sort();
        bool strict = op == ">" || op == "<", gt = op == ">" || op == "≥";
        Func<double, bool> ok = x => { double v = PolyAt(co, x); return gt ? v > 0 : v < 0; };
        // elementos alternados: intervalo, raíz, intervalo, ...
        int k = rs.Count;
        var incl = new bool[2 * k + 1];
        for (int j = 0; j <= k; j++)
        {
            double probe = k == 0 ? 0 : j == 0 ? rs[0] - 1 : j == k ? rs[k - 1] + 1 : (rs[j - 1] + rs[j]) / 2;
            incl[2 * j] = ok(probe);
            if (j < k) incl[2 * j + 1] = !strict;
        }
        var parts = new List<string>();
        int idx = 0;
        while (idx < incl.Length)
        {
            if (!incl[idx]) { idx++; continue; }
            int s = idx; while (idx + 1 < incl.Length && incl[idx + 1]) idx++;
            int e = idx; idx++;
            if (s == 0 && e == incl.Length - 1) return "Todos los números reales";
            if (s == e && s % 2 == 1) { parts.Add("x = " + Fmt.Real(rs[s / 2])); continue; }
            string left = s == 0 ? null : (s % 2 == 1 ? Fmt.Real(rs[s / 2]) + " ≤ " : Fmt.Real(rs[s / 2 - 1]) + " < ");
            string right = e == incl.Length - 1 ? null : (e % 2 == 1 ? " ≤ " + Fmt.Real(rs[e / 2]) : " < " + Fmt.Real(rs[e / 2]));
            if (left == null) parts.Add("x" + right);
            else if (right == null) parts.Add("x " + (left.EndsWith("≤ ") ? "≥ " : "> ") + left.Substring(0, left.Length - 3));
            else parts.Add(left + "x" + right);
        }
        return parts.Count == 0 ? "Sin solución" : string.Join(",   ", parts);
    }
}

// ───────────────────────────── C: Proporción ─────────────────────────────
class RatioForm : Dlg
{
    ComboBox type; TextBox a, b, c; Label lc; TextBox outp;
    public RatioForm() : base("Proporción", 360, 230)
    {
        Lbl("Tipo:", 12, 12, 40);
        type = Combo(55, 12, 160, "A : B = X : D", "A : B = C : X");
        Lbl("A", 12, 50, 20); a = Box(35, 50, 90, "1");
        Lbl("B", 140, 50, 20); b = Box(160, 50, 90, "1");
        lc = Lbl("D", 12, 82, 20); c = Box(35, 82, 90, "1");
        type.SelectedIndexChanged += (o, e) => lc.Text = type.SelectedIndex == 0 ? "D" : "C";
        Btn("Calcular X", 12, 118, 110, () => Run(outp, () =>
        {
            double A = Num(a, "A"), B = Num(b, "B"), C = Num(c, lc.Text);
            if (type.SelectedIndex == 0) { if (B == 0) throw Parser.Mth(); return "X = " + F(A * C / B); }
            if (A == 0) throw Parser.Mth(); return "X = " + F(B * C / A);
        }));
        outp = Output(12, 156, 336, 60);
    }
}

// ───────────────────────────── 4: Matrices ─────────────────────────────
class MatrixForm : Dlg
{
    NumericUpDown[] rows = new NumericUpDown[2], cols = new NumericUpDown[2];
    TextBox[][,] cells = { new TextBox[4, 4], new TextBox[4, 4] };
    TextBox outp, k;
    public MatrixForm() : base("Matrices", 540, 560)
    {
        for (int m = 0; m < 2; m++)
        {
            int ox = 12 + m * 266, mm = m;
            Lbl(m == 0 ? "MatA" : "MatB", ox, 10, 40).Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Lbl("filas", ox + 44, 10, 32); rows[m] = new NumericUpDown { Minimum = 1, Maximum = 4, Value = 2, Bounds = new Rectangle(ox + 78, 10, 40, 23) }; Controls.Add(rows[m]);
            Lbl("cols", ox + 126, 10, 30); cols[m] = new NumericUpDown { Minimum = 1, Maximum = 4, Value = 2, Bounds = new Rectangle(ox + 158, 10, 40, 23) }; Controls.Add(cols[m]);
            for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) cells[m][r, c] = Box(ox + c * 62, 42 + r * 28, 58, r == c ? "1" : "0");
            rows[m].ValueChanged += (o, e) => Vis(mm); cols[m].ValueChanged += (o, e) => Vis(mm);
            Vis(m);
        }
        string[] ops = { "A+B", "A−B", "A×B", "B×A", "det A", "det B", "Aᵀ", "Bᵀ", "A⁻¹", "B⁻¹", "A²", "B²", "A³", "k·A", "k·B", "|det A|" };
        for (int j = 0; j < ops.Length; j++) { string op = ops[j]; Btn(op, 12 + (j % 8) * 64, 164 + (j / 8) * 32, 60, () => Do(op)); }
        Lbl("k =", 12, 232, 28); k = Box(42, 232, 80, "2");
        outp = Output(12, 264, 516, 284);
    }
    void Vis(int m) { for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) cells[m][r, c].Visible = r < rows[m].Value && c < cols[m].Value; }
    double[,] Get(int m)
    {
        int n = (int)rows[m].Value, q = (int)cols[m].Value;
        var a = new double[n, q];
        for (int r = 0; r < n; r++) for (int c = 0; c < q; c++) a[r, c] = Num(cells[m][r, c], (m == 0 ? "A" : "B") + "[" + (r + 1) + "," + (c + 1) + "]");
        return a;
    }
    void Do(string op)
    {
        Run(outp, () =>
        {
            switch (op)
            {
                case "A+B": return NumUtil.MatStr(NumUtil.Add(Get(0), Get(1), 1));
                case "A−B": return NumUtil.MatStr(NumUtil.Add(Get(0), Get(1), -1));
                case "A×B": return NumUtil.MatStr(NumUtil.Mul(Get(0), Get(1)));
                case "B×A": return NumUtil.MatStr(NumUtil.Mul(Get(1), Get(0)));
                case "det A": return "det(A) = " + F(NumUtil.Det(Get(0)));
                case "det B": return "det(B) = " + F(NumUtil.Det(Get(1)));
                case "|det A|": return "|det(A)| = " + F(Math.Abs(NumUtil.Det(Get(0))));
                case "Aᵀ": return NumUtil.MatStr(NumUtil.T(Get(0)));
                case "Bᵀ": return NumUtil.MatStr(NumUtil.T(Get(1)));
                case "A⁻¹": return NumUtil.MatStr(NumUtil.Inverse(Get(0)));
                case "B⁻¹": return NumUtil.MatStr(NumUtil.Inverse(Get(1)));
                case "A²": { var a = Get(0); return NumUtil.MatStr(NumUtil.Mul(a, a)); }
                case "B²": { var b = Get(1); return NumUtil.MatStr(NumUtil.Mul(b, b)); }
                case "A³": { var a = Get(0); return NumUtil.MatStr(NumUtil.Mul(NumUtil.Mul(a, a), a)); }
                case "k·A": return NumUtil.MatStr(NumUtil.Scale(Get(0), Num(k, "k")));
                case "k·B": return NumUtil.MatStr(NumUtil.Scale(Get(1), Num(k, "k")));
            }
            return "";
        });
    }
}

// ───────────────────────────── 5: Vectores ─────────────────────────────
class VectorForm : Dlg
{
    ComboBox[] dim = new ComboBox[2]; TextBox[,] cells = new TextBox[2, 3]; TextBox outp, k;
    public VectorForm() : base("Vectores", 470, 400)
    {
        for (int m = 0; m < 2; m++)
        {
            int oy = 12 + m * 40, mm = m;
            Lbl(m == 0 ? "VctA" : "VctB", 12, oy, 40).Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            dim[m] = Combo(56, oy, 44, "3", "2");
            for (int c = 0; c < 3; c++) cells[m, c] = Box(112 + c * 84, oy, 78, c == m ? "1" : "0");
            dim[m].SelectedIndexChanged += (o, e) => cells[mm, 2].Visible = dim[mm].SelectedIndex == 0;
        }
        string[] ops = { "A+B", "A−B", "A·B", "A×B", "|A|", "|B|", "ángulo", "UnitV A", "UnitV B", "k·A" };
        for (int j = 0; j < ops.Length; j++) { string op = ops[j]; Btn(op, 12 + (j % 5) * 90, 100 + (j / 5) * 32, 86, () => Do(op)); }
        Lbl("k =", 12, 170, 28); k = Box(42, 170, 80, "2");
        outp = Output(12, 204, 446, 184);
    }
    double[] Get(int m)
    {
        int n = dim[m].SelectedIndex == 0 ? 3 : 2;
        var v = new double[n];
        for (int c = 0; c < n; c++) v[c] = Num(cells[m, c], (m == 0 ? "A" : "B") + (c + 1));
        return v;
    }
    static string VS(double[] v) { var p = new string[v.Length]; for (int i = 0; i < v.Length; i++) p[i] = Fmt.Real(v[i]); return "[ " + string.Join(", ", p) + " ]"; }
    static double Dot(double[] a, double[] b) { if (a.Length != b.Length) throw new CalcEx("Dimension ERROR"); double s = 0; for (int i = 0; i < a.Length; i++) s += a[i] * b[i]; return s; }
    static double Norm(double[] a) { return Math.Sqrt(Dot(a, a)); }
    void Do(string op)
    {
        Run(outp, () =>
        {
            double[] a, b;
            switch (op)
            {
                case "A+B": case "A−B":
                    a = Get(0); b = Get(1); if (a.Length != b.Length) throw new CalcEx("Dimension ERROR");
                    var r = new double[a.Length]; for (int i = 0; i < a.Length; i++) r[i] = a[i] + (op == "A+B" ? 1 : -1) * b[i];
                    return VS(r);
                case "A·B": return "A·B = " + F(Dot(Get(0), Get(1)));
                case "A×B":
                    a = Get(0); b = Get(1);
                    if (a.Length == 2) a = new[] { a[0], a[1], 0.0 };
                    if (b.Length == 2) b = new[] { b[0], b[1], 0.0 };
                    return VS(new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] });
                case "|A|": return "|A| = " + F(Norm(Get(0)));
                case "|B|": return "|B| = " + F(Norm(Get(1)));
                case "ángulo":
                    a = Get(0); b = Get(1);
                    double na = Norm(a), nb = Norm(b); if (na == 0 || nb == 0) throw Parser.Mth();
                    double cs = Math.Max(-1, Math.Min(1, Dot(a, b) / (na * nb)));
                    return "θ = " + F(Cfg.FromRad(Math.Acos(cs))) + "  (" + Cfg.AngName + ")";
                case "UnitV A": case "UnitV B":
                    a = Get(op == "UnitV A" ? 0 : 1); double n = Norm(a); if (n == 0) throw Parser.Mth();
                    for (int i = 0; i < a.Length; i++) a[i] /= n;
                    return VS(a);
                case "k·A":
                    a = Get(0); double kk = Num(k, "k"); for (int i = 0; i < a.Length; i++) a[i] *= kk; return VS(a);
            }
            return "";
        });
    }
}

// ───────────────────────────── 6: Estadística ─────────────────────────────
class StatsForm : Dlg
{
    ComboBox type; TextBox xs, ys, outp, est;
    double ca, cb, cc; int fitted = -1;
    public StatsForm() : base("Estadística", 520, 560)
    {
        Lbl("Tipo:", 12, 12, 40);
        type = Combo(55, 12, 220, "1 variable (x)", "y = a + bx", "y = a + bx + cx²", "y = a + b·ln x", "y = a·e^(bx)", "y = a·b^x", "y = a·x^b", "y = a + b/x");
        Lbl("x (separados por espacio, coma o salto de línea)", 12, 44, 300);
        xs = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Bounds = new Rectangle(12, 66, 240, 110), Font = Mono, Text = "1 2 3 4 5" }; Controls.Add(xs);
        Lbl("y", 266, 44, 30);
        ys = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Bounds = new Rectangle(266, 66, 240, 110), Font = Mono, Text = "2.1 3.9 6.2 7.8 10.1" }; Controls.Add(ys);
        Btn("Calcular", 12, 184, 100, Calc1);
        Lbl("valor:", 130, 184, 40); est = Box(172, 186, 90, "6");
        Btn("ŷ (dado x)", 270, 184, 110, () => Estimate(true));
        Btn("x̂ (dado y)", 386, 184, 110, () => Estimate(false));
        outp = Output(12, 222, 494, 326);
        type.SelectedIndexChanged += (o, e) => ys.Enabled = type.SelectedIndex > 0;
        ys.Enabled = false;
    }
    void Calc1()
    {
        Run(outp, () =>
        {
            fitted = -1;
            var x = ParseList(xs.Text);
            int n = x.Count; if (n == 0) return "Sin datos";
            var sb = new StringBuilder();
            int t = type.SelectedIndex;
            if (t == 0)
            {
                double sx = 0, sx2 = 0; foreach (double v in x) { sx += v; sx2 += v * v; }
                double mean = sx / n, var = 0; foreach (double v in x) var += (v - mean) * (v - mean);
                var sorted = new List<double>(x); sorted.Sort();
                sb.AppendLine("n      = " + n);
                sb.AppendLine("x̄      = " + F(mean));
                sb.AppendLine("Σx     = " + F(sx));
                sb.AppendLine("Σx²    = " + F(sx2));
                sb.AppendLine("σx     = " + F(Math.Sqrt(var / n)));
                sb.AppendLine("sx     = " + (n > 1 ? F(Math.Sqrt(var / (n - 1))) : "—"));
                sb.AppendLine("min(x) = " + F(sorted[0]));
                sb.AppendLine("Q1     = " + (n > 1 ? F(Median(sorted, 0, n / 2)) : "—"));
                sb.AppendLine("Med    = " + F(Median(sorted, 0, n)));
                sb.AppendLine("Q3     = " + (n > 1 ? F(Median(sorted, (n + 1) / 2, n)) : "—"));
                sb.AppendLine("max(x) = " + F(sorted[n - 1]));
                return sb.ToString();
            }
            var y = ParseList(ys.Text);
            if (y.Count != n) return "x e y deben tener la misma cantidad de datos (" + n + " vs " + y.Count + ")";
            if (n < 2) return "Se necesitan al menos 2 datos";
            double Sx = 0, Sy = 0, Sxy = 0, Sx2 = 0, Sy2 = 0;
            for (int i = 0; i < n; i++) { Sx += x[i]; Sy += y[i]; Sxy += x[i] * y[i]; Sx2 += x[i] * x[i]; Sy2 += y[i] * y[i]; }
            sb.AppendLine("n = " + n + "   x̄ = " + F(Sx / n) + "   ȳ = " + F(Sy / n));
            sb.AppendLine("Σx = " + F(Sx) + "   Σy = " + F(Sy) + "   Σxy = " + F(Sxy));
            sb.AppendLine("Σx² = " + F(Sx2) + "   Σy² = " + F(Sy2));
            sb.AppendLine("σx = " + F(Math.Sqrt(Sx2 / n - Sx * Sx / n / n)) + "   σy = " + F(Math.Sqrt(Sy2 / n - Sy * Sy / n / n)));
            sb.AppendLine();
            if (t == 2)
            {
                double Sx3 = 0, Sx4 = 0, Sx2y = 0;
                for (int i = 0; i < n; i++) { Sx3 += Math.Pow(x[i], 3); Sx4 += Math.Pow(x[i], 4); Sx2y += x[i] * x[i] * y[i]; }
                var abc = NumUtil.SolveLinear(new[,] { { n, Sx, Sx2 }, { Sx, Sx2, Sx3 }, { Sx2, Sx3, Sx4 } }, new[] { Sy, Sxy, Sx2y });
                ca = abc[0]; cb = abc[1]; cc = abc[2];
                sb.AppendLine("y = a + bx + cx²");
                sb.AppendLine("a = " + F(ca)); sb.AppendLine("b = " + F(cb)); sb.AppendLine("c = " + F(cc));
            }
            else
            {
                var X = new double[n]; var Y = new double[n];
                for (int i = 0; i < n; i++)
                {
                    X[i] = x[i]; Y[i] = y[i];
                    if (t == 3 || t == 6) { if (x[i] <= 0) return "Math ERROR (x debe ser > 0)"; X[i] = Math.Log(x[i]); }
                    if (t == 7) { if (x[i] == 0) return "Math ERROR (x ≠ 0)"; X[i] = 1 / x[i]; }
                    if (t == 4 || t == 5 || t == 6) { if (y[i] <= 0) return "Math ERROR (y debe ser > 0)"; Y[i] = Math.Log(y[i]); }
                }
                double a, b, r; Lin(X, Y, out a, out b, out r);
                if (t == 4) { a = Math.Exp(a); }
                else if (t == 5) { a = Math.Exp(a); b = Math.Exp(b); }
                else if (t == 6) { a = Math.Exp(a); }
                ca = a; cb = b;
                sb.AppendLine((string)type.SelectedItem);
                sb.AppendLine("a = " + F(a)); sb.AppendLine("b = " + F(b)); sb.AppendLine("r = " + F(r));
                sb.AppendLine("r² = " + F(r * r));
            }
            fitted = t;
            return sb.ToString();
        });
    }
    static double Median(List<double> s, int from, int to)
    {
        int n = to - from; if (n <= 0) throw Parser.Mth();
        return n % 2 == 1 ? s[from + n / 2] : (s[from + n / 2 - 1] + s[from + n / 2]) / 2;
    }
    static void Lin(double[] X, double[] Y, out double a, out double b, out double r)
    {
        int n = X.Length; double mx = 0, my = 0;
        for (int i = 0; i < n; i++) { mx += X[i]; my += Y[i]; }
        mx /= n; my /= n;
        double sxx = 0, syy = 0, sxy = 0;
        for (int i = 0; i < n; i++) { sxx += (X[i] - mx) * (X[i] - mx); syy += (Y[i] - my) * (Y[i] - my); sxy += (X[i] - mx) * (Y[i] - my); }
        if (sxx == 0) throw Parser.Mth();
        b = sxy / sxx; a = my - b * mx; r = syy == 0 ? 1 : sxy / Math.Sqrt(sxx * syy);
    }
    void Estimate(bool yhat)
    {
        if (fitted < 1) { outp.AppendText(Environment.NewLine + "Primero calcula una regresión."); return; }
        try
        {
            double v = Num(est, "valor"), res;
            string s;
            if (yhat)
            {
                switch (fitted)
                {
                    case 1: res = ca + cb * v; break;
                    case 2: res = ca + cb * v + cc * v * v; break;
                    case 3: res = ca + cb * Math.Log(v); break;
                    case 4: res = ca * Math.Exp(cb * v); break;
                    case 5: res = ca * Math.Pow(cb, v); break;
                    case 6: res = ca * Math.Pow(v, cb); break;
                    default: res = ca + cb / v; break;
                }
                s = "ŷ(" + F(v) + ") = " + F(Parser.Chk(res).Real);
            }
            else
            {
                if (fitted == 2)
                {
                    var rts = NumUtil.PolyRoots(new[] { cc, cb, ca - v });
                    s = "x̂(" + F(v) + ") = " + Fmt.Cx(rts[0]) + " , " + Fmt.Cx(rts[1]);
                }
                else
                {
                    switch (fitted)
                    {
                        case 1: res = (v - ca) / cb; break;
                        case 3: res = Math.Exp((v - ca) / cb); break;
                        case 4: res = Math.Log(v / ca) / cb; break;
                        case 5: res = Math.Log(v / ca) / Math.Log(cb); break;
                        case 6: res = Math.Pow(v / ca, 1 / cb); break;
                        default: res = cb / (v - ca); break;
                    }
                    s = "x̂(" + F(v) + ") = " + F(Parser.Chk(res).Real);
                }
            }
            outp.AppendText(Environment.NewLine + s);
        }
        catch (CalcEx e) { outp.AppendText(Environment.NewLine + e.Message); }
    }
}

// ───────────────────────────── 7: Distribución ─────────────────────────────
class DistForm : Dlg
{
    ComboBox type; Label[] lb = new Label[4]; TextBox[] tb = new TextBox[4]; TextBox outp;
    static readonly string[][] Fields = {
        new[] { "x", "σ", "μ" }, new[] { "Inferior", "Superior", "σ", "μ" }, new[] { "Área (cola izq.)", "σ", "μ" },
        new[] { "x", "N", "p" }, new[] { "x (P(X≤x))", "N", "p" }, new[] { "x", "λ" }, new[] { "x (P(X≤x))", "λ" } };
    static readonly string[][] Defaults = {
        new[] { "0", "1", "0" }, new[] { "−1", "1", "1", "0" }, new[] { "0.975", "1", "0" },
        new[] { "3", "10", "0.5" }, new[] { "3", "10", "0.5" }, new[] { "2", "3" }, new[] { "2", "3" } };
    public DistForm() : base("Distribución", 420, 330)
    {
        Lbl("Tipo:", 12, 12, 40);
        type = Combo(55, 12, 200, "Normal PD (densidad)", "Normal CD (acumulada)", "Normal inversa", "Binomial PD", "Binomial CD", "Poisson PD", "Poisson CD");
        for (int k = 0; k < 4; k++) { lb[k] = Lbl("", 12, 48 + k * 30, 110); tb[k] = Box(126, 48 + k * 30, 120, ""); }
        Btn("Calcular", 12, 172, 100, Calc1);
        outp = Output(12, 210, 396, 108);
        type.SelectedIndexChanged += (o, e) => Relayout();
        Relayout();
    }
    void Relayout()
    {
        int t = type.SelectedIndex;
        for (int k = 0; k < 4; k++)
        {
            bool v = k < Fields[t].Length;
            lb[k].Visible = tb[k].Visible = v;
            if (v) { lb[k].Text = Fields[t][k]; tb[k].Text = Defaults[t][k]; }
        }
        outp.Text = "";
    }
    static double Int(double v, string n) { if (v != Math.Floor(v) || v < 0) throw new CalcEx(n + " debe ser entero ≥ 0"); return v; }
    void Calc1()
    {
        Run(outp, () =>
        {
            int t = type.SelectedIndex;
            var v = new double[Fields[t].Length];
            for (int k = 0; k < v.Length; k++) v[k] = Num(tb[k], Fields[t][k]);
            double p;
            switch (t)
            {
                case 0:
                    if (v[1] <= 0) throw Parser.Mth();
                    p = Math.Exp(-Math.Pow(v[0] - v[2], 2) / (2 * v[1] * v[1])) / (v[1] * Math.Sqrt(2 * Math.PI));
                    return "p = " + F(p);
                case 1:
                    {
                        if (v[2] <= 0) throw Parser.Mth();
                        double zl = (v[0] - v[3]) / v[2], zu = (v[1] - v[3]) / v[2];
                        p = NumUtil.Phi(zu) - NumUtil.Phi(zl);
                        return "P = " + F(p) + Environment.NewLine + "z(inf) = " + F(zl) + Environment.NewLine + "z(sup) = " + F(zu);
                    }
                case 2:
                    {
                        if (v[1] <= 0 || v[0] <= 0 || v[0] >= 1) throw Parser.Mth();
                        double lo = -40, hi = 40;
                        for (int it = 0; it < 200; it++) { double m = (lo + hi) / 2; if (NumUtil.Phi(m) < v[0]) lo = m; else hi = m; }
                        double z = (lo + hi) / 2;
                        return "x = " + F(v[2] + v[1] * z) + Environment.NewLine + "z = " + F(z);
                    }
                case 3: case 4:
                    {
                        double x = Int(v[0], "x"), N = Int(v[1], "N"), pr = v[2];
                        if (pr < 0 || pr > 1) throw Parser.Mth();
                        if (x > N) return "P = " + (t == 4 ? "1" : "0");
                        double sum = 0;
                        for (double k = (t == 3 ? x : 0); k <= x; k++) sum += Binom(k, N, pr);
                        return "P = " + F(Math.Min(1, sum));
                    }
                default:
                    {
                        double x = Int(v[0], "x"), lam = v[1];
                        if (lam <= 0) throw Parser.Mth();
                        double sum = 0;
                        for (double k = (t == 5 ? x : 0); k <= x; k++) sum += Math.Exp(-lam + k * Math.Log(lam) - NumUtil.LnFact(k));
                        return "P = " + F(Math.Min(1, sum));
                    }
            }
        });
    }
    static double Binom(double k, double n, double p)
    {
        if (p == 0) return k == 0 ? 1 : 0;
        if (p == 1) return k == n ? 1 : 0;
        return Math.Exp(NumUtil.LnFact(n) - NumUtil.LnFact(k) - NumUtil.LnFact(n - k) + k * Math.Log(p) + (n - k) * Math.Log(1 - p));
    }
}

// ───────────────────────────── 9: Tabla ─────────────────────────────
class TableForm : Dlg
{
    TextBox f, g, a, b, st, outp;
    public TableForm() : base("Tabla de valores", 460, 520)
    {
        Lbl("f(x) =", 12, 12, 46); f = Box(60, 12, 388, "x^2+1");
        Lbl("g(x) =", 12, 42, 46); g = Box(60, 42, 388, "");
        Lbl("Inicio", 12, 76, 40); a = Box(56, 76, 70, "1");
        Lbl("Fin", 138, 76, 30); b = Box(166, 76, 70, "5");
        Lbl("Paso", 248, 76, 34); st = Box(284, 76, 70, "1");
        Btn("Generar", 364, 74, 84, Gen);
        Lbl("Usa x como variable. g(x) es opcional. Teclas ASCII: * / ^ sqrt→ usa √ desde la calculadora o x^0.5", 12, 106, 440).ForeColor = Color.Gray;
        outp = Output(12, 130, 436, 378);
    }
    void Gen()
    {
        Run(outp, () =>
        {
            double x0 = Num(a, "Inicio"), x1 = Num(b, "Fin"), dx = Num(st, "Paso");
            if (dx <= 0 || x1 < x0) throw new CalcEx("Rango inválido");
            if ((x1 - x0) / dx > 200) throw new CalcEx("Máximo 200 filas");
            bool hasG = g.Text.Trim().Length > 0;
            var sb = new StringBuilder();
            sb.AppendLine("  x".PadRight(16) + "f(x)".PadRight(18) + (hasG ? "g(x)" : ""));
            sb.AppendLine(new string('─', hasG ? 52 : 34));
            Complex save = Parser.Vars["x"];
            try
            {
                for (int k = 0; ; k++)
                {
                    double x = x0 + k * dx;
                    if (x > x1 + 1e-12 * Math.Max(1, Math.Abs(x1))) break;
                    Parser.Vars["x"] = x;
                    sb.Append(("  " + F(x)).PadRight(16)).Append(Try(f.Text).PadRight(18));
                    if (hasG) sb.Append(Try(g.Text));
                    sb.AppendLine();
                }
            }
            finally { Parser.Vars["x"] = save; }
            return sb.ToString();
        });
    }
    static string Try(string e) { try { return Fmt.Real(Parser.EvalReal(e)); } catch (CalcEx ex) { return ex.Message; } }
}

// ───────────────────────────── 3: Base-N ─────────────────────────────
class BaseNForm : Dlg
{
    ComboBox bs; TextBox input, outp;
    static readonly int[] Bases = { 10, 16, 2, 8 };
    public BaseNForm() : base("Base-N", 460, 320)
    {
        Lbl("Base de entrada:", 12, 12, 100);
        bs = Combo(116, 12, 80, "DEC", "HEX", "BIN", "OCT");
        Lbl("Expresión:", 12, 46, 70);
        input = Box(86, 46, 280, "1F and FF");
        Btn("Calcular", 372, 44, 76, Calc1);
        var help = Lbl("Operadores: + - * /  and  or  xor  xnor  not  neg  ( )\nPrefijos para forzar base: #d #h #b #o   (ej. #hFF + #b101)\nEnteros de 32 bits con signo, como en la calculadora.", 12, 78, 436);
        help.Height = 50; help.ForeColor = Color.DimGray;
        outp = Output(12, 134, 436, 174);
        input.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) { Calc1(); e.SuppressKeyPress = true; } };
    }
    void Calc1()
    {
        Run(outp, () =>
        {
            long v = EvalInt(input.Text, Bases[bs.SelectedIndex]);
            int iv = (int)v;
            string bin = Convert.ToString(iv, 2).PadLeft(32, '0');
            var sbb = new StringBuilder();
            for (int k = 0; k < 32; k++) { if (k > 0 && k % 4 == 0) sbb.Append(' '); sbb.Append(bin[k]); }
            return "DEC  " + iv + Environment.NewLine +
                   "HEX  " + Convert.ToString(iv, 16).ToUpperInvariant().PadLeft(8, '0') + Environment.NewLine +
                   "OCT  " + Convert.ToString(iv, 8).PadLeft(11, '0') + Environment.NewLine +
                   "BIN  " + sbb;
        });
    }

    // ── mini parser de enteros ──
    public static long EvalInt(string s, int defBase)
    {
        var toks = Tokenize(s, defBase);
        int p = 0;
        long v = Xor(toks, ref p);
        if (p < toks.Count) throw Parser.Syn();
        return v;
    }
    class Tok { public string Op; public long Val; }
    static List<Tok> Tokenize(string s, int defBase)
    {
        var res = new List<Tok>();
        int i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if ("+-*/()".IndexOf(c) >= 0 || c == '−' || c == '×' || c == '÷')
            {
                string op = c == '−' ? "-" : c == '×' ? "*" : c == '÷' ? "/" : c.ToString();
                res.Add(new Tok { Op = op }); i++; continue;
            }
            int b = defBase;
            if (c == '#')
            {
                if (i + 1 >= s.Length) throw Parser.Syn();
                char pfx = char.ToLowerInvariant(s[i + 1]);
                b = pfx == 'd' ? 10 : pfx == 'h' ? 16 : pfx == 'b' ? 2 : pfx == 'o' ? 8 : 0;
                if (b == 0) throw Parser.Syn();
                i += 2;
            }
            int st = i;
            while (i < s.Length && char.IsLetterOrDigit(s[i])) i++;
            string w = s.Substring(st, i - st);
            if (w.Length == 0) throw Parser.Syn();
            string lw = w.ToLowerInvariant();
            if (c != '#' && (lw == "and" || lw == "or" || lw == "xor" || lw == "xnor" || lw == "not" || lw == "neg")) { res.Add(new Tok { Op = lw }); continue; }
            long val = 0;
            foreach (char ch in lw)
            {
                int d = char.IsDigit(ch) ? ch - '0' : (ch >= 'a' && ch <= 'f') ? ch - 'a' + 10 : 99;
                if (d >= b) throw Parser.Syn();
                val = val * b + d;
                if (val > 0xFFFFFFFFL) throw Parser.Mth();
            }
            if (b != 10 && val > int.MaxValue) val = (int)(uint)val;   // complemento a 2
            res.Add(new Tok { Op = null, Val = val });
        }
        return res;
    }
    static bool Is(List<Tok> t, int p, string op) { return p < t.Count && t[p].Op == op; }
    static long W(long v) { if (v > int.MaxValue || v < int.MinValue) throw Parser.Mth(); return v; }
    static long Xor(List<Tok> t, ref int p)
    {
        long v = Or(t, ref p);
        while (Is(t, p, "xor") || Is(t, p, "xnor")) { bool x = t[p].Op == "xor"; p++; long r = Or(t, ref p); v = x ? (int)v ^ (int)r : ~((int)v ^ (int)r); }
        return v;
    }
    static long Or(List<Tok> t, ref int p) { long v = And(t, ref p); while (Is(t, p, "or")) { p++; v = (int)v | (int)And(t, ref p); } return v; }
    static long And(List<Tok> t, ref int p) { long v = Add(t, ref p); while (Is(t, p, "and")) { p++; v = (int)v & (int)Add(t, ref p); } return v; }
    static long Add(List<Tok> t, ref int p)
    {
        long v = Mul(t, ref p);
        while (Is(t, p, "+") || Is(t, p, "-")) { bool plus = t[p].Op == "+"; p++; long r = Mul(t, ref p); v = W(plus ? v + r : v - r); }
        return v;
    }
    static long Mul(List<Tok> t, ref int p)
    {
        long v = Un(t, ref p);
        while (Is(t, p, "*") || Is(t, p, "/"))
        {
            bool mul = t[p].Op == "*"; p++; long r = Un(t, ref p);
            if (!mul && r == 0) throw Parser.Mth();
            v = W(mul ? v * r : v / r);
        }
        return v;
    }
    static long Un(List<Tok> t, ref int p)
    {
        if (Is(t, p, "not")) { p++; return ~(int)Un(t, ref p); }
        if (Is(t, p, "neg") || Is(t, p, "-")) { p++; return W(-Un(t, ref p)); }
        if (Is(t, p, "(")) { p++; long v = Xor(t, ref p); if (Is(t, p, ")")) p++; return v; }
        if (p < t.Count && t[p].Op == null) return t[p++].Val;
        throw Parser.Syn();
    }
}

// ───────────────────────────── 8: Hoja de cálculo ─────────────────────────────
class SheetForm : Dlg
{
    const int NR = 45, NC = 5;
    DataGridView g; string[,] raw = new string[NR, NC]; double[,] val; int[,] state;
    static readonly Regex Agg = new Regex(@"(Sum|Mean|Min|Max)\(([A-E])(\d{1,2}):([A-E])(\d{1,2})\)", RegexOptions.IgnoreCase);
    static readonly Regex Ref = new Regex(@"\$?([A-E])\$?(\d{1,2})");
    public SheetForm() : base("Hoja de cálculo", 580, 540)
    {
        g = new DataGridView { Bounds = new Rectangle(8, 8, 564, 470), AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersWidth = 50, Font = Mono, SelectionMode = DataGridViewSelectionMode.CellSelect };
        for (int c = 0; c < NC; c++)
        {
            string n = ((char)('A' + c)).ToString();
            g.Columns.Add(n, n);
            g.Columns[c].Width = 100; g.Columns[c].SortMode = DataGridViewColumnSortMode.NotSortable;
            g.Columns[c].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        g.Rows.Add(NR);
        for (int r = 0; r < NR; r++) g.Rows[r].HeaderCell.Value = (r + 1).ToString();
        g.CellBeginEdit += (o, e) => g[e.ColumnIndex, e.RowIndex].Value = raw[e.RowIndex, e.ColumnIndex] ?? "";
        g.CellEndEdit += (o, e) =>
        {
            object v = g[e.ColumnIndex, e.RowIndex].Value;
            raw[e.RowIndex, e.ColumnIndex] = v == null ? "" : v.ToString().Trim();
            BeginInvoke(new Action(Recalc));
        };
        g.KeyDown += (o, e) =>
        {
            if (e.KeyCode == Keys.Delete) { foreach (DataGridViewCell c in g.SelectedCells) raw[c.RowIndex, c.ColumnIndex] = ""; Recalc(); }
        };
        Controls.Add(g);
        Lbl("Números o fórmulas: =A1+B2*2   =Sum(A1:A5)   =Mean(A1:B3)   =Min(..)   =Max(..)", 8, 486, 560).ForeColor = Color.DimGray;
    }
    void Recalc()
    {
        val = new double[NR, NC]; state = new int[NR, NC];
        for (int r = 0; r < NR; r++)
            for (int c = 0; c < NC; c++)
            {
                if (string.IsNullOrEmpty(raw[r, c])) { g[c, r].Value = ""; continue; }
                string disp;
                try { disp = Fmt.Real(Get(r, c)); }
                catch (CalcEx ex) { disp = ex.Message == "Circular" ? "Circ ERROR" : "ERROR"; }
                g[c, r].Value = disp;
            }
    }
    double Get(int r, int c)
    {
        if (r < 0 || r >= NR || c < 0 || c >= NC) throw new CalcEx("Ref");
        if (state[r, c] == 2) return val[r, c];
        if (state[r, c] == 1) throw new CalcEx("Circular");
        if (state[r, c] == 3) throw new CalcEx("ERROR");
        string s = raw[r, c];
        if (string.IsNullOrEmpty(s)) return 0;
        state[r, c] = 1;
        try
        {
            string e = s.StartsWith("=") ? s.Substring(1) : s;
            e = Agg.Replace(e, m =>
            {
                int c1 = m.Groups[2].Value.ToUpperInvariant()[0] - 'A', r1 = int.Parse(m.Groups[3].Value) - 1;
                int c2 = m.Groups[4].Value.ToUpperInvariant()[0] - 'A', r2 = int.Parse(m.Groups[5].Value) - 1;
                var list = new List<double>();
                for (int rr = Math.Min(r1, r2); rr <= Math.Max(r1, r2); rr++)
                    for (int cc = Math.Min(c1, c2); cc <= Math.Max(c1, c2); cc++)
                        if (!string.IsNullOrEmpty(raw[rr, cc])) list.Add(Get(rr, cc));
                string fn = m.Groups[1].Value.ToLowerInvariant();
                double res;
                if (fn == "sum") { res = 0; foreach (double v in list) res += v; }
                else if (list.Count == 0) throw Parser.Mth();
                else if (fn == "mean") { res = 0; foreach (double v in list) res += v; res /= list.Count; }
                else if (fn == "min") { res = double.MaxValue; foreach (double v in list) res = Math.Min(res, v); }
                else { res = double.MinValue; foreach (double v in list) res = Math.Max(res, v); }
                return "(" + Fmt.Raw(res) + ")";
            });
            e = Ref.Replace(e, m => "(" + Fmt.Raw(Get(int.Parse(m.Groups[2].Value) - 1, m.Groups[1].Value[0] - 'A')) + ")");
            double v2 = Parser.EvalReal(e);
            val[r, c] = v2; state[r, c] = 2;
            return v2;
        }
        catch (CalcEx) { state[r, c] = 3; throw; }
    }
}
