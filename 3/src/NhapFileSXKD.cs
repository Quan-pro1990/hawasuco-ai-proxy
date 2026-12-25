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

        enum Loai { Thang, CungKy, KeHoach, PhatRaCungKy, LuyKe }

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
            // File không có sản lượng phát ra cùng kỳ, chỉ có tỷ lệ thất thoát cùng kỳ (cột M): suy ra phát ra = chuẩn thu cùng kỳ / (1 − tỷ lệ).
            new Cot("3", "M", "SX1", Loai.PhatRaCungKy),
            new Cot("4", "C", "KD5", Loai.Thang), new Cot("4", "L", "KD5", Loai.CungKy), new Cot("4", "N", "KD5", Loai.KeHoach),
            new Cot("5", "C", "KD11", Loai.Thang), new Cot("5", "D", "KD12", Loai.Thang),
            new Cot("5", "E", "KD7", Loai.Thang), new Cot("5", "H", "KD8", Loai.Thang), new Cot("5", "F", "KD9", Loai.Thang), new Cot("5", "G", "KD10", Loai.Thang),
            new Cot("5", "K", "KD13", Loai.Thang), new Cot("5", "L", "KD14", Loai.Thang), new Cot("5", "M", "KD15", Loai.Thang),
            new Cot("5", "P", "KD6", Loai.KeHoach),
            // xử lý gian lận (truy thu): Q số hộ / vụ, R lượng nước, S số tiền
            new Cot("5", "Q", "KD21", Loai.Thang), new Cot("5", "R", "KD22", Loai.Thang), new Cot("5", "S", "KD23", Loai.Thang),
            // Bảng 6 của trang tháng là số từ đầu năm (tồn từ kỳ 12 năm trước, phát hành, thu được tới kỳ báo cáo):
            // ghi vào lũy kế; số riêng của tháng lấy ở trang "Thu HĐ" (mục 6.1).
            new Cot("6", "C", "TH1", Loai.LuyKe), new Cot("6", "E", "TH2", Loai.LuyKe), new Cot("6", "G+I", "TH3", Loai.LuyKe),
            new Cot("6", "K", "TH4", Loai.LuyKe), new Cot("6", "L", "TH5", Loai.LuyKe),
            new Cot("7", "K", "KD16", Loai.Thang), new Cot("7", "O", "KD16", Loai.CungKy),
            new Cot("7", "C", "KD17", Loai.Thang), new Cot("7", "E", "KD18", Loai.Thang), new Cot("7", "G", "KD19", Loai.Thang), new Cot("7", "I", "KD20", Loai.Thang),
            new Cot("9a", "C", "SX8", Loai.Thang), new Cot("9a", "D", "SX9", Loai.Thang), new Cot("9a", "P", "SX8", Loai.CungKy), new Cot("9a", "Q", "SX9", Loai.CungKy),
            new Cot("9b", "C", "SX6", Loai.Thang), new Cot("9b", "D", "SX7", Loai.Thang), new Cot("9b", "P", "SX6", Loai.CungKy), new Cot("9b", "Q", "SX7", Loai.CungKy),
            new Cot("8c", "W", "SX3", Loai.Thang), new Cot("8c", "X", "SX4", Loai.Thang), new Cot("8c", "V", "SX5", Loai.Thang),
        };

        // Trang tổng hợp: tên dòng (không dấu) → mã chỉ tiêu. Cột D kế hoạch năm, E tháng này, M cùng kỳ tháng.
        static readonly string[,] DongTongHop =
        {
            { "san luong nuoc san xuat", "SX1" }, { "ty le thu hoa don nuoc", "TH6" },
            { "san luong nuoc tieu thu", "KD1" }, { "ty le that thoat", "KD2" }, { "lap dat thuy luong ke", "KD5" },
            { "trong do: nuoc mua si cua cac don vi lien doanh", "SX2" }, { "thay thuy luong ke", "KD6" },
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
                        // đội và các khu vực của đội (dòng n.1, n.2 … ngay dưới, khớp theo thứ tự)
                        var o = new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(dv.Id, r) };
                        if (cot.Loai != Loai.KeHoach)
                        {
                            List<DonVi> kv = d.KhuVucCua(dv.Id);
                            List<int> dongKv = DongKhuVuc(t, r, vung[1]);
                            for (int i = 0; i < kv.Count && i < dongKv.Count; i++) o.Add(new KeyValuePair<int, int>(kv[i].Id, dongKv[i]));
                        }
                        foreach (var x in o)
                        {
                            double? v = Cong(t, x.Value, cot.CotExcel);
                            if (!v.HasValue) continue;
                            if (cot.Loai == Loai.KeHoach)
                            {
                                if (thang != thangCuoi) continue;   // kế hoạch lấy ở tháng mới nhất
                                if (ghi) d.DatKeHoach(ct.Id, x.Key, nam, v);
                                kq.SoKeHoach++;
                            }
                            else if (cot.Loai == Loai.PhatRaCungKy)
                            {
                                ChiTieu kd1 = ma("KD1");
                                double? ctCk = kd1 == null ? null : d.Lay(kd1.Id, x.Key, soCk);
                                if (!ctCk.HasValue || v.Value >= 100 || v.Value <= 0) continue;
                                if (ghi) d.Dat(ct.Id, x.Key, soCk, Math.Round(ctCk.Value / (1 - v.Value / 100)));
                                kq.SoOCungKy++;
                            }
                            else if (cot.Loai == Loai.LuyKe)
                            {
                                if (ghi)
                                {
                                    d.DatLuyKeNhap(ct.Id, x.Key, so, v);
                                    // tháng 1: lũy kế cũng là số tháng; các tháng sau bỏ số tháng cũ (trước đây ghi nhầm số lũy kế vào tháng)
                                    d.Dat(ct.Id, x.Key, so, thang == 1 ? v : null);
                                }
                                kq.SoO++;
                            }
                            else
                            {
                                if (ghi) d.Dat(ct.Id, x.Key, cot.Loai == Loai.CungKy ? soCk : so, v);
                                if (cot.Loai == Loai.CungKy) kq.SoOCungKy++; else kq.SoO++;
                            }
                        }
                    }
                }
                NhapNhanSu(t, bang, d, nam, so, ghi, kq, ma);
                if (thang == thangCuoi) NhapDinhMuc(t, bang, d, nam, ghi, kq, ma);
                NhapMuaSi(t, bang, d, nam, so, ghi, kq, ma, thang == thangCuoi);
                // Kế hoạch tỷ lệ thất thoát toàn công ty (bảng 3).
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
                NhapThuHoaDonThang(t, d, nam, ghi, kq, ma);
                NhapLuyKeCskh(t, d, nam, ghi, kq, ma);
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
                    if (!ct.NhapDuoc(0))
                    {
                        // Chỉ tiêu cộng đơn vị / công thức: số tháng này đã có từ các trang tháng; riêng số cùng kỳ toàn công ty
                        // (cột M, N) lấy theo trang tổng hợp để báo cáo khớp số Công ty đã báo cáo năm trước.
                        if (ck.HasValue) { if (ghi) d.Dat(ct.Id, 0, so - 12, ck); kq.SoOCungKy++; }
                        if (lkCk.HasValue && ghi) d.DatLuyKeNhap(ct.Id, 0, so - 12, lkCk);
                        continue;
                    }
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

        // ------------------------------------------------------------------ bảng riêng

        static void Ghi(DuLieu d, ChiTieu ct, int dv, int so, double? v, bool ghi, KetQua kq)
        {
            if (ct == null || !v.HasValue) return;
            if (ghi) d.Dat(ct.Id, dv, so, v);
            kq.SoO++;
        }

        /// <summary>Bảng 1: nhân sự phòng ban, đầu năm (ghi vào tháng 12 năm trước) và các nội dung khác.</summary>
        static void NhapNhanSu(TT.TrangXls t, Dictionary<string, int[]> bang, DuLieu d, int nam, int so, bool ghi, KetQua kq, Func<string, ChiTieu> ma)
        {
            int[] v;
            if (!bang.TryGetValue("1", out v)) return;
            int dauNam = KyBaoCao.TinhSoThu(nam - 1, 12);
            if (ghi) d.TaoKy(nam - 1, 12);
            string[][] phong = { new[] { "LD3", "ban " }, new[] { "LD4", "hanh chinh" }, new[] { "LD5", "tai chinh" }, new[] { "LD6", "kinh doanh" } };
            string[][] khac = { new[] { "LD7", "cham dut" }, new[] { "LD8", "hop dong moi" }, new[] { "LD9", "nghi huu" }, new[] { "LD10", "dieu dong" },
                                new[] { "LD11", "bo nhiem" }, new[] { "LD12", "tai ky" }, new[] { "LD13", "luong" }, new[] { "LD14", "ky luat" } };
            bool daKhac = false;
            for (int r = v[0]; r <= v[1]; r++)
            {
                string b = Chu(t, r, 2);
                if (b.Length == 0) continue;
                if (b.Contains("noi dung khac")) { daKhac = true; continue; }
                if (!daKhac)
                {
                    Match m = Regex.Match(b, @"^doi (cn|cap nuoc) so (\d)$");
                    if (m.Success)
                    {
                        DonVi dv = d.DonVi.FirstOrDefault(x => x.SoDoiThatThoat == int.Parse(m.Groups[2].Value));
                        if (dv != null) { Ghi(d, ma("LD1"), dv.Id, so, DocSo(t.Lay(r, 5)), ghi, kq); Ghi(d, ma("LD1"), dv.Id, dauNam, DocSo(t.Lay(r, 4)), ghi, kq); }
                        continue;
                    }
                    foreach (string[] p in phong)
                        if (b.StartsWith("phong") || b.StartsWith("ban "))
                            if (b.Contains(p[1]) || (p[1] == "ban " && b.StartsWith("ban ")))
                            {
                                Ghi(d, ma(p[0]), 0, so, DocSo(t.Lay(r, 5)), ghi, kq);
                                Ghi(d, ma(p[0]), 0, dauNam, DocSo(t.Lay(r, 4)), ghi, kq);
                                break;
                            }
                }
                else
                    foreach (string[] p in khac)
                        if (b.Contains(p[1]))
                        {
                            Ghi(d, ma(p[0]), 0, so, DocSo(t.Lay(r, 4)), ghi, kq);
                            // Cột F = lũy kế từ đầu năm của file (các tháng đầu năm có thể thiếu dòng).
                            double? lk = DocSo(t.Lay(r, 6));
                            if (lk.HasValue && ghi && ma(p[0]) != null) d.DatLuyKeNhap(ma(p[0]).Id, 0, so, lk);
                            break;
                        }
            }
        }

        /// <summary>Bảng 8c: ô "28,9/9" = thực dùng / định mức Bộ Xây dựng; định mức ghi làm kế hoạch năm của SX10–SX12.</summary>
        static void NhapDinhMuc(TT.TrangXls t, Dictionary<string, int[]> bang, DuLieu d, int nam, bool ghi, KetQua kq, Func<string, ChiTieu> ma)
        {
            int[] v;
            if (!bang.TryGetValue("8c", out v)) return;
            string[] maCt = { "SX10", "SX11", "SX12" };
            var o = new List<KeyValuePair<int, int>>();
            foreach (DonVi dv in d.DonVi)
            {
                int r = TimDong(t, v[0], v[1], "doi cn so " + dv.SoDoiThatThoat);
                if (r < 0) continue;
                o.Add(new KeyValuePair<int, int>(dv.Id, r));
                List<DonVi> kv = d.KhuVucCua(dv.Id);
                List<int> dongKv = DongKhuVuc(t, r, v[1]);
                for (int i = 0; i < kv.Count && i < dongKv.Count; i++) o.Add(new KeyValuePair<int, int>(kv[i].Id, dongKv[i]));
            }
            int tong = TimDong(t, v[0], v[1], "tong cong", 1);
            if (tong > 0) o.Add(new KeyValuePair<int, int>(0, tong));
            foreach (var x in o)
                for (int i = 0; i < 3; i++)
                {
                    string s = (t.Chu(x.Value, 3 + i) ?? "").Trim();
                    int g = s.IndexOf('/');
                    if (g < 0) continue;
                    double? dm = DocSo(new TT.OXls { Text = s.Substring(g + 1) });
                    ChiTieu ct = ma(maCt[i]);
                    if (!dm.HasValue || ct == null) continue;
                    if (ghi) d.DatKeHoach(ct.Id, x.Key, nam, dm);
                    kq.SoKeHoach++;
                }
        }

        /// <summary>Phụ lục 9: nước mua sỉ theo nhà đầu tư (E sản lượng, G thành tiền, R sản lượng bao tiêu cả năm).</summary>
        static void NhapMuaSi(TT.TrangXls t, Dictionary<string, int[]> bang, DuLieu d, int nam, int so, bool ghi, KetQua kq, Func<string, ChiTieu> ma, bool keHoach)
        {
            int[] v;
            if (!bang.TryGetValue("pl9", out v)) return;
            string[] khoa = { "tam ngan", "long my", "nga bay", "aquaone", "mien nam" };
            for (int r = v[0]; r <= v[1]; r++)
            {
                string b = Chu(t, r, 2);
                if (b.Length == 0 || b.StartsWith("-")) continue;
                for (int i = 0; i < khoa.Length; i++)
                {
                    if (!b.Contains(khoa[i])) continue;
                    Ghi(d, ma("MS" + (2 * i + 1)), 0, so, DocSo(t.Lay(r, SoCot("E"))), ghi, kq);
                    Ghi(d, ma("MS" + (2 * i + 2)), 0, so, DocSo(t.Lay(r, SoCot("G"))), ghi, kq);
                    // Cột I, J = lũy kế sản lượng, thành tiền từ đầu năm của file.
                    for (int k = 0; k < 2; k++)
                    {
                        ChiTieu c = ma("MS" + (2 * i + 1 + k));
                        double? lk = DocSo(t.Lay(r, SoCot(k == 0 ? "I" : "J")));
                        if (c != null && lk.HasValue && ghi) d.DatLuyKeNhap(c.Id, 0, so, lk);
                    }
                    double? kh = DocSo(t.Lay(r, SoCot("R")));
                    ChiTieu ct = ma("MS" + (2 * i + 1));
                    if (keHoach && kh.HasValue && ct != null) { if (ghi) d.DatKeHoach(ct.Id, 0, nam, kh); kq.SoKeHoach++; }
                    break;
                }
            }
        }

        /// <summary>Tháng ghi trong tiêu đề dạng "… tháng 11/2026" (0 nếu không có hoặc khác năm).</summary>
        static int ThangTrongTieuDe(string chu, int nam)
        {
            Match m = Regex.Match(chu, @"thang\s*(\d{1,2})\s*/\s*(\d{4})");
            if (!m.Success || int.Parse(m.Groups[2].Value) != nam) return 0;
            int th = int.Parse(m.Groups[1].Value);
            return th >= 1 && th <= 12 ? th : 0;
        }

        /// <summary>Trang "Thu HĐ", mục 6.1 "Tình hình thu hoá đơn tháng m/yyyy": số riêng của tháng m
        /// (C tồn từ kỳ trước, E phát hành kỳ này, G+I thu được, L tồn cuối kỳ, N tiền tồn cuối kỳ) cho đội, khu vực, toàn công ty.</summary>
        static void NhapThuHoaDonThang(TT.TrangXls t, DuLieu d, int nam, bool ghi, KetQua kq, Func<string, ChiTieu> ma)
        {
            int dau = -1, thang = 0;
            for (int r = 1; r <= Math.Min(t.SoDong, 30) && dau < 0; r++)
            {
                string a = Chu(t, r, 1);
                if (a.Contains("tinh hinh thu hoa don thang")) { dau = r; thang = ThangTrongTieuDe(a, nam); }
            }
            if (dau < 0 || thang == 0) return;
            int cuoi = dau;
            while (cuoi < t.SoDong && !Chu(t, cuoi, 1).StartsWith("cong")) cuoi++;
            int so = KyBaoCao.TinhSoThu(nam, thang);
            if (ghi) d.TaoKy(nam, thang);
            string[] maCt = { "TH1", "TH2", "TH3", "TH4", "TH5" };
            int[][] cot = { new[] { SoCot("C") }, new[] { SoCot("E") }, new[] { SoCot("G"), SoCot("I") }, new[] { SoCot("L") }, new[] { SoCot("N") } };
            Action<int, Func<int[], double?>> ghiDv = (dv, lay) =>
            {
                for (int i = 0; i < maCt.Length; i++)
                {
                    ChiTieu ct = ma(maCt[i]);
                    double? v = lay(cot[i]);
                    if (ct == null || !v.HasValue) continue;
                    if (ghi) d.Dat(ct.Id, dv, so, v);
                    kq.SoO++;
                }
            };
            foreach (DonVi dv in d.DonVi)
            {
                int r = TimDong(t, dau, cuoi, "doi cn so " + dv.SoDoiThatThoat);
                if (r < 0) continue;
                int rDoi = r;
                ghiDv(dv.Id, c => Cong(t, rDoi, c));
                // khu vực: các dòng ngay dưới dòng đội tới dòng đội kế tiếp
                var dong = new List<int>();
                for (int k = r + 1; k < cuoi && !Chu(t, k, 2).StartsWith("doi cn so"); k++) if (Chu(t, k, 2).Length > 0) dong.Add(k);
                List<DonVi> kv = d.KhuVucCua(dv.Id);
                if (kv.Count == 1) { ghiDv(kv[0].Id, c => Cong(t, rDoi, c)); continue; }
                var phan = new Dictionary<int, List<int>>();
                var conLai = new List<int>(dong);
                foreach (DonVi k in kv)
                {
                    string[] ten = Regex.Split(TT.NhapExcel.BoDau(k.Ten), @"\s*[-+]\s*").Select(x => Regex.Replace(x, @"\s+", " ").Trim()).Where(x => x.Length > 0).ToArray();
                    phan[k.Id] = conLai.Where(rr => ten.Any(x => Chu(t, rr, 2).Contains(x) || x.Contains(Chu(t, rr, 2)))).ToList();
                    conLai.RemoveAll(rr => phan[k.Id].Contains(rr));
                }
                foreach (DonVi k in kv) if (phan[k.Id].Count == 0 && conLai.Count > 0) { phan[k.Id].Add(conLai[0]); conLai.RemoveAt(0); }
                foreach (DonVi k in kv)
                {
                    List<int> rs = phan[k.Id];
                    if (rs.Count > 0) ghiDv(k.Id, c => Cong(rs.Select(rr => Cong(t, rr, c)).ToArray()));
                }
            }
        }

        /// <summary>Trang chăm sóc khách hàng, mục "b. Lũy kế công tác chăm sóc khách hàng": lũy kế từ đầu năm của đội và toàn công ty
        /// (kiểm tra, bấm chì, thay TLK hư / nâng dời / bồi hoàn / định kỳ, sửa chữa, cúp, mở nước) cho tháng ghi ở mục a.</summary>
        static void NhapLuyKeCskh(TT.TrangXls t, DuLieu d, int nam, bool ghi, KetQua kq, Func<string, ChiTieu> ma)
        {
            int thang = 0, dau = -1;
            for (int r = 1; r <= t.SoDong && dau < 0; r++)
            {
                string a = Chu(t, r, 1);
                if (thang == 0 && a.Contains("cham soc khach hang thang")) thang = ThangTrongTieuDe(a, nam);
                if (a.Contains("luy ke cong tac cham soc khach hang")) dau = r;
            }
            if (dau < 0 || thang == 0) return;
            int cuoi = dau;
            while (cuoi < t.SoDong && !Chu(t, cuoi, 1).StartsWith("tong cong")) cuoi++;
            int so = KyBaoCao.TinhSoThu(nam, thang);
            string[][] cot = { new[] { "C", "KD11" }, new[] { "D", "KD12" }, new[] { "E", "KD7" }, new[] { "F", "KD9" }, new[] { "G", "KD10" },
                               new[] { "H", "KD8" }, new[] { "K", "KD13" }, new[] { "L", "KD14" }, new[] { "M", "KD15" } };
            Action<int, int> ghiDong = (dv, r) =>
            {
                foreach (string[] c in cot)
                {
                    ChiTieu ct = ma(c[1]);
                    double? v = DocSo(t.Lay(r, SoCot(c[0])));
                    if (ct == null || !v.HasValue) continue;
                    if (ghi) d.DatLuyKeNhap(ct.Id, dv, so, v);
                }
            };
            foreach (DonVi dv in d.DonVi)
            {
                int r = TimDong(t, dau, cuoi, "doi cn so " + dv.SoDoiThatThoat);
                if (r > 0) ghiDong(dv.Id, r);
            }
            if (Chu(t, cuoi, 1).StartsWith("tong cong")) ghiDong(DonVi.ToanCongTy, cuoi);
        }

        /// <summary>Các dòng khu vực ngay dưới dòng đội: tới dòng đội kế tiếp hoặc dòng tổng; bỏ dòng trống tên.</summary>
        static List<int> DongKhuVuc(TT.TrangXls t, int dongDoi, int den)
        {
            var ra = new List<int>();
            for (int r = dongDoi + 1; r <= den; r++)
            {
                string b = Chu(t, r, 2), a = Chu(t, r, 1);
                if (b.StartsWith("doi cn so") || b.StartsWith("doi cn so") || a.StartsWith("tong cong") || b.StartsWith("tong cong")) break;
                if (b.Length == 0) continue;
                ra.Add(r);
            }
            return ra;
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
                else if (a.StartsWith("phu luc 9")) ten = "pl9";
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

        static double? Cong(params double?[] x)
        {
            return x.Any(v => v.HasValue) ? x.Sum(v => v ?? 0) : (double?)null;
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
