using System;
using System.Globalization;

namespace TinhLuong
{
    /// <summary>Hiển thị và đọc số kiểu Việt Nam: 1.234.567 và 18,63.</summary>
    public static class So
    {
        public static readonly CultureInfo VN;

        static So()
        {
            VN = (CultureInfo)CultureInfo.GetCultureInfo("vi-VN").Clone();
            VN.NumberFormat.NumberGroupSeparator = ".";
            VN.NumberFormat.NumberDecimalSeparator = ",";
            VN.NumberFormat.NegativeSign = "-";
        }

        /// <summary>
        /// Đọc số người dùng gõ. Chấp nhận "1.234.567", "1234567", "1728,47", "1728.47", "-12,5".
        /// Có dấu phẩy → phẩy là dấu thập phân. Chỉ có 1 dấu chấm và đúng 3 chữ số sau nó → chấm
        /// ngăn cách hàng nghìn (gõ chỉ số 1.234); còn lại chấm là dấu thập phân.
        /// Trống → null (hợp lệ).
        /// </summary>
        public static bool TryDoc(string text, out double? value)
        {
            value = null;
            if (text == null) return true;
            string s = text.Trim().Replace(" ", "").Replace(" ", "").Replace("đ", "").Replace("%", "");
            if (s.Length == 0) return true;
            bool neg = false;
            if (s.StartsWith("+")) s = s.Substring(1);
            else if (s.StartsWith("-") || s.StartsWith("−"))
            {
                neg = true;
                s = s.Substring(1);
            }
            if (s.Length == 0) return false;
            if (s.IndexOf(',') >= 0)
            {
                if (s.IndexOf(',') != s.LastIndexOf(',')) return false;
                s = s.Replace(".", "").Replace(',', '.');
            }
            else
            {
                int first = s.IndexOf('.'), last = s.LastIndexOf('.');
                if (first >= 0 && first != last) s = s.Replace(".", "");
                else if (first > 0 && first <= 3 && s.Length - first - 1 == 3 && !s.StartsWith("0")) s = s.Replace(".", "");
            }
            foreach (char c in s) if (!(char.IsDigit(c) || c == '.')) return false;
            double d;
            if (!double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out d)) return false;
            value = neg ? -d : d;
            return true;
        }

        /// <summary>Số tiền: 12.345.678; số lẻ (giờ, ngày công) giữ tối đa 2 chữ số.</summary>
        public static string Dong(decimal v) { return v.ToString("#,##0.##", VN); }

        /// <summary>Như Dong nhưng số 0 để trống cho bảng dễ nhìn.</summary>
        public static string DongTrong(decimal v) { return v == 0 ? "" : Dong(v); }

        /// <summary>Đọc số không âm người dùng gõ; ô trống = 0.</summary>
        public static bool TryTien(string text, out decimal v)
        {
            v = 0;
            double? d;
            if (!TryDoc(text, out d) || (d.HasValue && (d.Value < 0 || d.Value > 1e13))) return false;
            v = d.HasValue ? Math.Round((decimal)d.Value, 4) : 0;
            return true;
        }

        static readonly string[] ChuSo = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };

        static string BaSo(int n, bool du)
        {
            int tr = n / 100, ch = n / 10 % 10, dv = n % 10;
            string s = "";
            if (tr > 0 || du) s = ChuSo[tr] + " trăm";
            if (ch > 1) s += " " + ChuSo[ch] + " mươi";
            else if (ch == 1) s += " mười";
            else if (dv > 0 && s.Length > 0) s += " lẻ";
            if (dv > 0)
                s += " " + (dv == 1 && ch > 1 ? "mốt" : dv == 5 && ch > 0 ? "lăm" : dv == 4 && ch > 1 ? "tư" : ChuSo[dv]);
            return s.Trim();
        }

        /// <summary>Số tiền bằng chữ: "Mười hai triệu ba trăm nghìn đồng".</summary>
        public static string BangChu(decimal tien)
        {
            long n = (long)Math.Abs(tien);
            if (n == 0) return "Không đồng";
            string[] dv = { "", " nghìn", " triệu", " tỷ", " nghìn tỷ", " triệu tỷ" };
            string s = "";
            for (int i = 0; n > 0; i++, n /= 1000)
            {
                int nhom = (int)(n % 1000);
                if (nhom > 0) s = BaSo(nhom, n >= 1000) + dv[i] + " " + s;
            }
            s = (tien < 0 ? "âm " : "") + s.Trim() + " đồng";
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        public static string Ngay(DateTime? d)
        {
            return d.HasValue ? d.Value.ToString("dd/MM/yyyy") : "";
        }

        /// <summary>"ngày 17 tháng 8 năm 2026"</summary>
        public static string NgayChu(DateTime d)
        {
            return "ngày " + d.Day + " tháng " + d.Month + " năm " + d.Year;
        }

        public static string LaMa(int n)
        {
            string[] r = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };
            return n >= 0 && n < r.Length ? r[n] : n.ToString();
        }
    }
}
