using System;
using System.Globalization;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>Hiển thị và đọc số kiểu Việt Nam (1.234.567 và 18,63) — dùng chung cách đọc số của phần mềm thất thoát.</summary>
    public static class So
    {
        public static CultureInfo VN { get { return TT.So.VN; } }

        /// <summary>Số có ngăn cách hàng nghìn, [soLe] chữ số lẻ (bỏ số 0 thừa khi số tròn).</summary>
        public static string Hien(double? v, int soLe)
        {
            if (!v.HasValue) return "";
            double x = Math.Round(v.Value, Math.Max(0, soLe));
            if (soLe <= 0) return x.ToString("#,##0", VN);
            return x.ToString("#,##0." + new string('0', soLe), VN);
        }

        public static string P0(double v) { return Math.Round(v, 0).ToString("#,##0", VN); }
        public static string P2(double? v) { return TT.So.P2(v); }

        /// <summary>Kết quả so sánh: "% " hoặc chênh lệch có dấu.</summary>
        public static string SoSanh(double? v, bool chenhLech, int soLe)
        {
            if (!v.HasValue) return "";
            if (!chenhLech) return Math.Round(v.Value, 2).ToString("#,##0.00", VN);
            double x = Math.Round(v.Value, Math.Max(2, soLe));
            if (x == 0) return Hien(0, Math.Max(2, soLe));
            return (x > 0 ? "+" : "") + Hien(x, Math.Max(2, soLe));
        }

        /// <summary>Số trong ô đang sửa (không ngăn cách hàng nghìn).</summary>
        public static string Nhap(double? v) { return TT.So.Nhap(v); }

        public static bool TryDoc(string text, out double? value) { return TT.So.TryDoc(text, out value); }

        public static string LaMa(int n) { return TT.So.LaMa(n); }

        public static string Ngay(DateTime? d) { return d.HasValue ? d.Value.ToString("dd/MM/yyyy") : ""; }
    }
}
