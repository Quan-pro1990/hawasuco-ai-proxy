using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Nhập file Excel "SO LIEU BAO CAO SXKD" đang dùng ở công ty (.xlsb hoặc .xlsx):
    /// - trang T1, T2 … T12: số liệu từng tháng của 6 đội (bảng 1–9), cột "cùng kỳ" ghi vào năm trước;
    /// - trang tổng hợp "T11.2026" (tên dạng T&lt;tháng&gt;.&lt;năm&gt;): doanh thu, chi phí, lợi nhuận và kế hoạch năm toàn công ty.
    /// Tìm bảng theo tiêu đề và tìm dòng theo tên đội, nên dòng có xê dịch giữa các tháng vẫn đọc đúng.
    /// </summary>
    public static class NhapFileSXKD
    {
        public class KetQua
        {
            public int Nam;
            public readonly List<int> Thang = new List<int>();
            public int ThangTongHop;
            public int SoO, SoOCungKy, SoKeHoach;
            public bool CoLuyKeTongHop;
            public readonly List<string> GhiChu = new List<string>();

            public string TomTat()
            {
                if (Thang.Count == 0 && ThangTongHop == 0) return "Không thấy trang số liệu tháng nào (tên trang dạng T1, T2 … hoặc T11.2026).";
                string s = "Năm " + Nam + ": " + (Thang.Count > 0 ? "tháng " + string.Join(", ", Thang) : "chưa có trang tháng")
                    + (ThangTongHop > 0 ? "; trang tổng hợp tháng " + ThangTongHop : "")
                    + "\n" + SoO.ToString("#,##0", So.VN) + " ô số liệu, " + SoOCungKy.ToString("#,##0", So.VN) + " ô cùng kỳ năm " + (Nam - 1)
                    + ", " + SoKeHoach + " ô kế hoạch năm " + Nam + ".";
                if (GhiChu.Count > 0) s += "\n\nLưu ý:\n- " + string.Join("\n- ", GhiChu.Distinct().Take(15));
                return s;
            }
        }

        enum Loai { Thang, CungKy, KeHoach }

        class Cot
        {
            public string Bang, Ma;
            public int[] CotExcel;      // cộng các cột (vd hoá đơn thu = kỳ trước + kỳ này)
            public Loai Loai;
            public Cot(string bang, string cot, string ma, Loai loai)
            {
                Bang = bang;
                Ma = ma;
                Loai = loai;
                CotExcel = cot.Split('+').Select(x => SoCot(x.Trim())).ToArray();
            }
        }

        // Bảng → cột Excel → mã chỉ tiêu (theo mẫu báo cáo tháng 11/2026).
        static readonly Cot[] CacCot =
        {
            new Cot("1", "E", "LD1", Loai.Thang),
            new Cot("2a", "C", "KD1", Loai.Thang), new Cot("2a", "M", "KD1", Loai.CungKy), new Cot("2a", "N", "KD1", Loai.KeHoach),
            new Cot("2b", "C", "KD3", Loai.Thang), new Cot("2b", "L", "KD3", Loai.CungKy), new Cot("2b", "O", "KD3", Loai.KeHoach),
            new Cot("3", "C", "SX1", Loai.Thang), new Cot("3", "D", "SX2", Loai.Thang), new Cot("3", "R", "KD2", Loai.KeHoach),
            new Cot("4", "C", "KD5", Loai.Thang), new Cot("4", "L", "KD5", Loai.CungKy), new Cot("4", "N", "KD5", Loai.KeHoach),
            new Cot("5", "C", "KD11", Loai.Thang), new Cot("5", "D", "KD12", Loai.Thang),
            new Cot("5", "E", "KD7", Loai.Thang), new Cot("5", "H", "KD8", Loai.Thang), new Cot("5", "F", "KD9", Loai.Thang), new Cot("5", "G", "KD10", Loai.Thang),
            new Cot("5", "K", "KD13", Loai.Thang), new Cot("5", "L", "KD14", Loai.Thang), new Cot("5", "M", "KD15", Loai.Thang),
            new Cot("5", "P", "KD6", Loai.KeHoach),
            new Cot("6", "C", "TH1", Loai.Thang), new Cot("6", "E", "TH2", Loai.Thang), new Cot("6", "G+I", "TH3", Loai.Thang),
            new Cot("6", "K", "TH4", Loai.Thang), new Cot("6", "L", "TH5", Loai.Thang),
            new Cot("7", "C", "KD17", Loai.Thang), new Cot("7", "E", "KD18", Loai.Thang), new Cot("7", "G", "KD19", Loai.Thang), new Cot("7", "I", "KD20", Loai.Thang),
            new Cot("9a", "C", "SX8", Loai.Thang), new Cot("9a", "D", "SX9", Loai.Thang), new Cot("9a", "P", "SX8", Loai.CungKy), new Cot("9a", "Q", "SX9", Loai.CungKy),
            new Cot("9b", "C", "SX6", Loai.Thang), new Cot("9b", "D", "SX7", Loai.Thang), new Cot("9b", "P", "SX6", Loai.CungKy), new Cot("9b", "Q", "SX7", Loai.CungKy),
            new Cot("8c", "W", "SX3", Loai.Thang), new Cot("8c", "X", "SX4", Loai.Thang), new Cot("8c", "V", "SX5", Loai.Thang),
        };

        // Trang tổng hợp: tên dòng (không dấu) → mã chỉ tiêu. Cột D kế hoạch năm, E tháng này, M cùng kỳ tháng.
        static readonly string[,] DongTongHop =
        {
            { "san luong nuoc san xuat", "SX1" }, { "ty le thu hoa don nuoc", "TH6" },
            { "doanh thu tien nuoc", "TC1" }, { "doanh thu lap dat", "TC2" }, { "doanh thu cong trinh", "TC3" },
            { "doanh thu tai chinh", "TC4" }, { "doanh thu khac", "TC5" }, { "thu nhap khac", "TC6" },
            { "gia von", "TC8" }, { "chi phi ban hang", "TC9" }, { "chi phi quan ly", "TC10" },
            { "chi phi tai chinh", "TC11" }, { "chi phi khac", "TC12" },
        };

        public static bool LaFileSXKD(List<TT.TrangXls> trang)
        {
            return trang.Any(t => ThangCuaTrang(t.Ten) > 0 && TimBang(t).ContainsKey("3"));
        }

        /// <summary>Đọc file vào <paramref name="d"/>. ghi = false: chỉ đếm để xem trước.</summary>
        public static KetQua Nhap(List<TT.TrangXls> trang, DuLieu d, bool ghi)
        {
            var kq = new KetQua();
            kq.Nam = TimNam(trang);
            int nam = kq.Nam;
            var thieuMa = new HashSet<string>();
            Func<string, ChiTieu> ma = m =>
            {
                ChiTieu c = d.TimChiTieu(m);
                if (c == null) thieuMa.Add(m);
                return c;
            };

            var cacTrang = trang.Where(x => ThangCuaTrang(x.Ten) > 0 && TimBang(x).ContainsKey("3")).OrderBy(x => ThangCuaTrang(x.Ten)).ToList();
            int thangCuoi = cacTrang.Count > 0 ? ThangCuaTrang(cacTrang.Last().Ten) : 0;
            foreach (TT.TrangXls t in cacTrang)
            {
                int thang = ThangCuaTrang(t.Ten);
                var bang = TimBang(t);
                kq.Thang.Add(thang);
                int so = KyBaoCao.TinhSoThu(nam, thang), soCk = so - 12;
                if (ghi)
                {
                    d.TaoKy(nam, thang);
                    KyBaoCao ck = d.TaoKy(nam - 1, thang);
                    if (string.IsNullOrEmpty(ck.GhiChu)) ck.GhiChu = "Chỉ có số cùng kỳ lấy từ báo cáo năm " + nam + ".";
                }
                foreach (Cot cot in CacCot)
                {
                    int[] vung;
                    if (!bang.TryGetValue(cot.Bang, out vung)) { kq.GhiChu.Add(t.Ten.Trim() + ": không thấy bảng " + cot.Bang); continue; }
                    ChiTieu ct = ma(cot.Ma);
                    if (ct == null) continue;
                    foreach (DonVi dv in d.DonVi)
                    {
                        int r = TimDong(t, vung[0], vung[1], "doi cn so " + dv.SoDoiThatThoat);
                        if (r < 0) continue;
                        double? v = Cong(t, r, cot.CotExcel);
                        if (!v.HasValue) continue;
                        if (cot.Loai == Loai.KeHoach)
                        {
                            if (thang != thangCuoi) continue;   // kế hoạch lấy ở tháng mới nhất
                            if (ghi) d.DatKeHoach(ct.Id, dv.Id, nam, v);
                            kq.SoKeHoach++;
                        }
                        else
                        {
                            if (ghi) d.Dat(ct.Id, dv.Id, cot.Loai == Loai.CungKy ? soCk : so, v);
                            if (cot.Loai == Loai.CungKy) kq.SoOCungKy++; else kq.SoO++;
                        }
                    }
                }
                // Toàn công ty: tổng nhân sự (bảng 1) và kế hoạch tỷ lệ thất thoát (bảng 3).
                int[] v1;
                if (bang.TryGetValue("1", out v1))
                {
                    int r = TimDong(t, v1[0], v1[1], "tong cong", 1);
                    double? v = r < 0 ? null : t.So(r, SoCot("E"));
                    ChiTieu ct = ma("LD2");
                    if (v.HasValue && ct != null) { if (ghi) d.Dat(ct.Id, 0, so, v); kq.SoO++; }
                }
                int[] v3;
                if (bang.TryGetValue("3", out v3) && thang == thangCuoi)
                {
                    int r = TimDong(t, v3[0], v3[1], "tong cong", 1);
                    double? v = r < 0 ? null : t.So(r, SoCot("R"));
                    ChiTieu ct = ma("KD2");
                    if (v.HasValue && ct != null) { if (ghi) d.DatKeHoach(ct.Id, 0, nam, v); kq.SoKeHoach++; }
                }
            }

            foreach (TT.TrangXls t in trang)
            {
                int th, n;
                if (!LaTrangTongHop(t.Ten, out th, out n)) continue;
                if (n != nam) { kq.GhiChu.Add("Trang " + t.Ten + " là năm " + n + ", khác năm " + nam + " của các trang tháng: bỏ qua"); continue; }
                kq.ThangTongHop = th;
                int so = KyBaoCao.TinhSoThu(nam, th);
                if (ghi) { d.TaoKy(nam, th); d.TaoKy(nam - 1, th); }
                for (int i = 0; i < DongTongHop.GetLength(0); i++)
                {
                    int r = TimDong(t, 1, t.SoDong, DongTongHop[i, 0], 2);
                    ChiTieu ct = ma(DongTongHop[i, 1]);
                    if (r < 0 || ct == null) continue;
                    double? kh = t.So(r, SoCot("D")), nay = t.So(r, SoCot("E")), ck = t.So(r, SoCot("M"));
                    double? lk = t.So(r, SoCot("I")), lkCk = t.So(r, SoCot("N"));
                    if (kh.HasValue) { if (ghi) d.DatKeHoach(ct.Id, 0, nam, kh); kq.SoKeHoach++; }
                    if (!ct.NhapDuoc(0)) continue;      // sản lượng, tỷ lệ: đã có từ các trang tháng
                    if (nay.HasValue) { if (ghi) d.Dat(ct.Id, 0, so, nay); kq.SoO++; }
                    if (ck.HasValue) { if (ghi) d.Dat(ct.Id, 0, so - 12, ck); kq.SoOCungKy++; }
                    // Các tháng trước không có số riêng: giữ lũy kế từ đầu năm của trang tổng hợp.
                    if (lk.HasValue && ghi) d.DatLuyKeNhap(ct.Id, 0, so, lk);
                    if (lkCk.HasValue && ghi) d.DatLuyKeNhap(ct.Id, 0, so - 12, lkCk);
                    if (lk.HasValue) kq.CoLuyKeTongHop = true;
                }
            }
            if (kq.ThangTongHop > 1)
                kq.GhiChu.Add("Doanh thu khác, chi phí, lợi nhuận (nhóm V) chỉ có ở trang tổng hợp tháng " + kq.ThangTongHop
                    + (kq.CoLuyKeTongHop ? ": lấy luôn cột lũy kế của trang đó; các tháng trước để trống" : ": các tháng trước chưa có nên lũy kế chưa đủ"));
            foreach (string m in thieuMa) kq.GhiChu.Add("Danh mục không có chỉ tiêu mã " + m + ": bỏ qua cột này");
            return kq;
        }

        // ------------------------------------------------------------------ tìm bảng, dòng

        /// <summary>Tìm vùng dòng [đầu, cuối] của từng bảng trong trang tháng theo tiêu đề ở cột A.</summary>
        static Dictionary<string, int[]> TimBang(TT.TrangXls t)
        {
            var dau = new List<KeyValuePair<string, int>>();
            for (int r = 1; r <= t.SoDong; r++)
            {
                string a = Chu(t, r, 1);
                if (a.Length == 0) continue;
                string ten = null;
                if (a.StartsWith("bang 1.")) ten = "1";
                else if (a.StartsWith("a.") && a.Contains("chuan thu")) ten = "2a";
                else if (a.StartsWith("b.") && a.Contains("doanh thu tien nuoc")) ten = "2b";
                else if (a.StartsWith("bang 3.")) ten = "3";
                else if (a.StartsWith("bang 4.")) ten = "4";
                else if (a.StartsWith("bang 5.")) ten = "5";
                else if (a.StartsWith("* luy ke")) ten = "-";
                else if (a.StartsWith("bang 6.")) ten = "6";
                else if (a.StartsWith("b) tinh hinh thu hoa don")) ten = "-";
                else if (a.StartsWith("bang 7.")) ten = "7";
                else if (a.StartsWith("a.") && a.Contains("hoa chat")) ten = "9a";
                else if (a.StartsWith("b.") && a.Contains("nhien lieu")) ten = "9b";
                else if (a.StartsWith("8c.")) ten = "8c";
                else if (a.StartsWith("phu luc") || a.StartsWith("bang 1") && !a.StartsWith("bang 1.")) ten = "-";
                if (ten != null) dau.Add(new KeyValuePair<string, int>(ten, r));
            }
            var ra = new Dictionary<string, int[]>();
            for (int i = 0; i < dau.Count; i++)
            {
                if (dau[i].Key == "-" || ra.ContainsKey(dau[i].Key)) continue;
                int cuoi = i + 1 < dau.Count ? dau[i + 1].Value - 1 : t.SoDong;
                ra[dau[i].Key] = new[] { dau[i].Value, cuoi };
            }
            return ra;
        }

        /// <summary>Dòng đầu tiên trong vùng có tên (không dấu) đúng bằng <paramref name="ten"/> ở cột B (hoặc cột chỉ định).</summary>
        static int TimDong(TT.TrangXls t, int tu, int den, string ten, int cot = 2)
        {
            for (int r = tu; r <= den; r++)
            {
                string s = Chu(t, r, cot);
                if (s == ten || s.TrimEnd(':') == ten) return r;
            }
            return -1;
        }

        static double? Cong(TT.TrangXls t, int r, int[] cot)
        {
            double tong = 0;
            bool co = false;
            foreach (int c in cot)
            {
                double? v = DocSo(t.Lay(r, c));
                if (v.HasValue) { tong += v.Value; co = true; }
            }
            return co ? tong : (double?)null;
        }

        /// <summary>Số trong ô; ô chữ dạng "64,17" (dấu phẩy thập phân) cũng đọc được; ô lỗi (#DIV/0!…) bỏ qua.</summary>
        static double? DocSo(TT.OXls o)
        {
            if (o == null) return null;
            if (o.Number.HasValue) return double.IsNaN(o.Number.Value) || double.IsInfinity(o.Number.Value) ? (double?)null : o.Number;
            string s = (o.Text ?? "").Trim();
            if (s.Length == 0 || s.StartsWith("#")) return null;
            if (s.Contains(",") && !s.Contains(".")) s = s.Replace(',', '.');
            double v;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : (double?)null;
        }

        static string Chu(TT.TrangXls t, int r, int c)
        {
            string s = t.Chu(r, c);
            return s.Length == 0 ? "" : Regex.Replace(TT.NhapExcel.BoDau(s), @"\s+", " ").Trim();
        }

        static int SoCot(string chu)
        {
            int n = 0;
            foreach (char c in chu.ToUpperInvariant()) n = n * 26 + (c - 'A' + 1);
            return n;
        }

        // ------------------------------------------------------------------ tháng, năm

        /// <summary>"T1", "T11 ", "t3" → số tháng; khác → 0.</summary>
        static int ThangCuaTrang(string ten)
        {
            Match m = Regex.Match((ten ?? "").Trim(), @"^[Tt]\s*(\d{1,2})$");
            int th;
            return m.Success && int.TryParse(m.Groups[1].Value, out th) && th >= 1 && th <= 12 ? th : 0;
        }

        static bool LaTrangTongHop(string ten, out int thang, out int nam)
        {
            thang = nam = 0;
            Match m = Regex.Match((ten ?? "").Trim(), @"^[Tt]\s*(\d{1,2})[.\-_/ ](\d{4})$");
            if (!m.Success) return false;
            thang = int.Parse(m.Groups[1].Value);
            nam = int.Parse(m.Groups[2].Value);
            return thang >= 1 && thang <= 12;
        }

        /// <summary>Năm báo cáo: theo tên trang tổng hợp (T11.2026), nếu không có thì theo dòng "… THÁNG x NĂM yyyy" của trang tháng.</summary>
        static int TimNam(List<TT.TrangXls> trang)
        {
            foreach (TT.TrangXls t in trang)
            {
                int th, n;
                if (LaTrangTongHop(t.Ten, out th, out n)) return n;
            }
            var dem = new Dictionary<int, int>();
            foreach (TT.TrangXls t in trang.Where(x => ThangCuaTrang(x.Ten) > 0))
                for (int r = 1; r <= Math.Min(60, t.SoDong); r++)
                {
                    Match m = Regex.Match(Chu(t, r, 1), @"nam (20\d\d)");
                    if (!m.Success) continue;
                    int n = int.Parse(m.Groups[1].Value);
                    dem[n] = (dem.ContainsKey(n) ? dem[n] : 0) + 1;
                    break;
                }
            return dem.Count > 0 ? dem.OrderByDescending(x => x.Value).First().Key : DateTime.Today.Year;
        }
    }
}
