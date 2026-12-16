using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Công thức của chỉ tiêu: + − × / và ngoặc, số, mã chỉ tiêu (vd "B5 / B3 * 100", "(A3 + A5) / A1").
    /// Mã chỉ tiêu là chữ cái đầu rồi chữ, số, dấu chấm (A1, B3, A1.2). Số lẻ viết bằng dấu chấm hoặc phẩy.
    /// </summary>
    public abstract class BieuThuc
    {
        public abstract double? Tinh(Func<string, double?> lay);
        public abstract void CacMa(List<string> ra);

        class So : BieuThuc
        {
            public double V;
            public override double? Tinh(Func<string, double?> lay) { return V; }
            public override void CacMa(List<string> ra) { }
        }

        class Ma : BieuThuc
        {
            public string Ten;
            public override double? Tinh(Func<string, double?> lay) { return lay(Ten); }
            public override void CacMa(List<string> ra) { ra.Add(Ten); }
        }

        class Am : BieuThuc
        {
            public BieuThuc X;
            public override double? Tinh(Func<string, double?> lay) { double? v = X.Tinh(lay); return v.HasValue ? -v.Value : (double?)null; }
            public override void CacMa(List<string> ra) { X.CacMa(ra); }
        }

        class Phep : BieuThuc
        {
            public char Op;
            public BieuThuc A, B;
            public override double? Tinh(Func<string, double?> lay)
            {
                double? a = A.Tinh(lay);
                double? b = B.Tinh(lay);
                // Cộng: khoản nào chưa có số thì coi như 0 (vd tổng doanh thu khi doanh thu công trình bỏ trống).
                if (Op == '+' && (a.HasValue || b.HasValue)) return (a ?? 0) + (b ?? 0);
                if (!a.HasValue || !b.HasValue) return null;
                switch (Op)
                {
                    case '+': return a + b;
                    case '-': return a - b;
                    case '*': return a * b;
                    default: return Math.Abs(b.Value) < 1e-12 ? (double?)null : a / b;
                }
            }
            public override void CacMa(List<string> ra) { A.CacMa(ra); B.CacMa(ra); }
        }

        // ------------------------------------------------------------------ đọc chuỗi

        static readonly Dictionary<string, BieuThuc> boNho = new Dictionary<string, BieuThuc>();

        /// <summary>Đọc công thức; lỗi cú pháp thì trả null và thông báo [loi].</summary>
        public static BieuThuc Doc(string text, out string loi)
        {
            loi = null;
            text = (text ?? "").Trim();
            BieuThuc kq;
            if (boNho.TryGetValue(text, out kq)) return kq;
            if (text.Length == 0) { loi = "Công thức trống"; return null; }
            var p = new BoDoc(text.Replace('×', '*').Replace('÷', '/').Replace('−', '-'));
            try
            {
                kq = p.Cong();
                p.BoTrang();
                if (p.i < p.s.Length) throw new FormatException("thừa \"" + p.s.Substring(p.i) + "\"");
            }
            catch (FormatException ex)
            {
                loi = "Công thức sai: " + ex.Message;
                return null;
            }
            boNho[text] = kq;
            return kq;
        }

        class BoDoc
        {
            public readonly string s;
            public int i;

            public BoDoc(string s) { this.s = s; }

            public void BoTrang() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

            public BieuThuc Cong()
            {
                BieuThuc a = Nhan();
                for (;;)
                {
                    BoTrang();
                    if (i < s.Length && (s[i] == '+' || s[i] == '-'))
                    {
                        char op = s[i++];
                        a = new Phep { Op = op, A = a, B = Nhan() };
                    }
                    else return a;
                }
            }

            BieuThuc Nhan()
            {
                BieuThuc a = Don();
                for (;;)
                {
                    BoTrang();
                    if (i < s.Length && (s[i] == '*' || s[i] == '/'))
                    {
                        char op = s[i++];
                        a = new Phep { Op = op, A = a, B = Don() };
                    }
                    else return a;
                }
            }

            BieuThuc Don()
            {
                BoTrang();
                if (i >= s.Length) throw new FormatException("thiếu số hoặc mã chỉ tiêu ở cuối");
                char c = s[i];
                if (c == '-') { i++; return new Am { X = Don() }; }
                if (c == '+') { i++; return Don(); }
                if (c == '(')
                {
                    i++;
                    BieuThuc x = Cong();
                    BoTrang();
                    if (i >= s.Length || s[i] != ')') throw new FormatException("thiếu dấu \")\"");
                    i++;
                    return x;
                }
                if (char.IsDigit(c))
                {
                    int b = i;
                    while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' || s[i] == ',')) i++;
                    double v;
                    if (!double.TryParse(s.Substring(b, i - b).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                        throw new FormatException("số \"" + s.Substring(b, i - b) + "\" không đúng");
                    return new So { V = v };
                }
                if (char.IsLetter(c) || c == '[')
                {
                    bool ngoac = c == '[';
                    if (ngoac) i++;
                    int b = i;
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '.' || s[i] == '_')) i++;
                    string ten = s.Substring(b, i - b).TrimEnd('.');
                    i = b + ten.Length;
                    if (ngoac)
                    {
                        BoTrang();
                        if (i >= s.Length || s[i] != ']') throw new FormatException("thiếu dấu \"]\"");
                        i++;
                    }
                    if (ten.Length == 0) throw new FormatException("mã chỉ tiêu trống");
                    return new Ma { Ten = ten };
                }
                throw new FormatException("ký tự \"" + c + "\" không dùng được");
            }
        }
    }
}
