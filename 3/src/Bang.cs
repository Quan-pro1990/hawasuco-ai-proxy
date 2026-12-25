using System;
using System.Collections.Generic;
using System.Linq;

namespace BaoCaoSXKD
{
    /// <summary>Một cột số của bảng báo cáo.</summary>
    public class CotBang
    {
        public string TieuDe;
        public bool SoSanh;         // cột so sánh (% hoặc ±), tô màu tốt / xấu
        public bool Dam;            // cột chính (in đậm)
        public int SoSanhA = -1, SoSanhB = -1;   // cột so sánh = cột A so với cột B (để ghi công thức Excel)

        public CotBang(string tieuDe) { TieuDe = tieuDe; }
    }

    public class DongBang
    {
        public ChiTieu Ct;
        public double?[] GiaTri;
    }

    /// <summary>Bảng số dùng chung cho màn hình và file Excel: dòng = chỉ tiêu, cột = kỳ / đơn vị / so sánh.</summary>
    public class Bang
    {
        public string TieuDe = "";
        public string TieuDePhu = "";
        public List<CotBang> Cot = new List<CotBang>();
        public List<DongBang> Dong = new List<DongBang>();

        public string HienO(DongBang d, int c)
        {
            if (d.Ct.LaNhom) return "";
            double? v = d.GiaTri[c];
            return Cot[c].SoSanh ? So.SoSanh(v, d.Ct.SoChenhLech, d.Ct.SoLe) : BoTinh.HienSo(d.Ct, v);
        }

        public int DanhGia(DongBang d, int c)
        {
            return Cot[c].SoSanh && !d.Ct.LaNhom ? BoTinh.DanhGiaSoSanh(d.Ct, d.GiaTri[c]) : 0;
        }

        // ------------------------------------------------------------------ các bảng

        static Bang Khung(PhienLam p, string tieuDe, string phu, List<CotBang> cot, Func<ChiTieu, double?[]> giaTri)
        {
            var b = new Bang { TieuDe = tieuDe, TieuDePhu = phu, Cot = cot };
            foreach (ChiTieu ct in p.Dl.ChiTieu)
                b.Dong.Add(new DongBang { Ct = ct, GiaTri = ct.LaNhom ? new double?[cot.Count] : giaTri(ct) });
            return b;
        }

        /// <summary>Báo cáo tháng toàn công ty (hoặc 1 đơn vị): tháng, so sánh, lũy kế, kế hoạch.</summary>
        public static Bang BaoCaoThang(PhienLam p, KyBaoCao k, int dv)
        {
            int so = k.SoThu;
            var cot = new List<CotBang>
            {
                new CotBang("Tháng " + KyBaoCao.ThangCua(so - 1) + "/" + KyBaoCao.NamCua(so - 1)),
                new CotBang("Tháng " + k.Thang + "/" + k.Nam) { Dam = true },
                new CotBang("So tháng trước (% / ±)") { SoSanh = true, SoSanhA = 1, SoSanhB = 0 },
                new CotBang("Cùng kỳ " + k.Thang + "/" + (k.Nam - 1)),
                new CotBang("So cùng kỳ (% / ±)") { SoSanh = true, SoSanhA = 1, SoSanhB = 3 },
                new CotBang("Lũy kế 1-" + k.Thang + "/" + k.Nam) { Dam = true },
                new CotBang("Lũy kế cùng kỳ " + (k.Nam - 1)),
                new CotBang("So LK cùng kỳ (% / ±)") { SoSanh = true, SoSanhA = 5, SoSanhB = 6 },
                new CotBang("Kế hoạch năm " + k.Nam),
                new CotBang("% hoàn thành KH (hoặc ±)") { SoSanh = true, SoSanhA = 5, SoSanhB = 8 }
            };
            BoTinh bt = p.Bt;
            return Khung(p, "BÁO CÁO SỐ LIỆU SẢN XUẤT KINH DOANH THÁNG " + k.Thang + " NĂM " + k.Nam,
                dv == DonVi.ToanCongTy ? "" : "Đơn vị: " + p.Dl.TenDonVi(dv), cot, ct =>
                {
                    double? truoc = bt.Thang(ct, dv, so - 1), nay = bt.Thang(ct, dv, so), ck = bt.Thang(ct, dv, so - 12);
                    double? lk = bt.LuyKe(ct, dv, so), lkck = bt.LuyKe(ct, dv, so - 12), kh = bt.KeHoach(ct, dv, k.Nam);
                    return new[] { truoc, nay, BoTinh.SoSanh(ct, nay, truoc), ck, BoTinh.SoSanh(ct, nay, ck), lk, lkck, BoTinh.SoSanh(ct, lk, lkck), kh, BoTinh.SoSanh(ct, lk, kh) };
                });
        }

        /// <summary>
        /// Báo cáo thực hiện kế hoạch tháng (toàn công ty hoặc 1 đơn vị): kế hoạch năm, kế hoạch tháng (bình quân = năm / 12),
        /// thực hiện, % đạt; kế hoạch và thực hiện lũy kế; % hoàn thành năm; phần còn lại và mức cần đạt mỗi tháng còn lại.
        /// Chỉ tiêu tỷ lệ, số cuối kỳ: kế hoạch tháng = kế hoạch năm, so bằng chênh lệch.
        /// </summary>
        public static Bang KeHoachThang(PhienLam p, KyBaoCao k, int dv)
        {
            int so = k.SoThu, m = k.Thang;
            var cot = new List<CotBang>
            {
                new CotBang("Kế hoạch năm " + k.Nam),
                new CotBang("Kế hoạch tháng " + m + "/" + k.Nam),
                new CotBang("Thực hiện tháng " + m + "/" + k.Nam) { Dam = true },
                new CotBang("% đạt KH tháng (hoặc ±)") { SoSanh = true, SoSanhA = 2, SoSanhB = 1 },
                new CotBang("Kế hoạch lũy kế 1-" + m),
                new CotBang("Thực hiện lũy kế 1-" + m) { Dam = true },
                new CotBang("% đạt KH lũy kế (hoặc ±)") { SoSanh = true, SoSanhA = 5, SoSanhB = 4 },
                new CotBang("% hoàn thành KH năm") { SoSanh = true, SoSanhA = 5, SoSanhB = 0 },
                new CotBang(m == 11 ? "Kế hoạch còn lại tháng 12" : m < 12 ? "Kế hoạch còn lại T" + (m + 1) + "-12" : "Kế hoạch còn lại"),
                new CotBang(m < 12 ? "Cần đạt bình quân / tháng còn lại" : "Cần đạt / tháng") { Dam = true },
            };
            BoTinh bt = p.Bt;
            return Khung(p, "BÁO CÁO THỰC HIỆN KẾ HOẠCH SẢN XUẤT KINH DOANH THÁNG " + m + " NĂM " + k.Nam,
                dv == DonVi.ToanCongTy ? "Kế hoạch tháng = kế hoạch năm / 12 (chỉ tiêu tỷ lệ, số cuối kỳ: theo kế hoạch năm)" : "Đơn vị: " + p.Dl.TenDonVi(dv), cot, ct =>
                {
                    double? kh = bt.KeHoach(ct, dv, k.Nam), nay = bt.Thang(ct, dv, so), lk = bt.LuyKe(ct, dv, so);
                    bool cong = !ct.SoChenhLech && ct.CachLuyKe != CachLuyKe.CuoiKy && ct.CachLuyKe != CachLuyKe.BinhQuan;
                    double? khThang = kh.HasValue ? (cong ? kh / 12 : kh) : null;
                    double? khLk = kh.HasValue ? (cong ? kh * m / 12 : kh) : null;
                    double? conLai = cong && kh.HasValue && lk.HasValue ? kh - lk : null;
                    double? canDat = conLai.HasValue && m < 12 ? Math.Max(0, conLai.Value) / (12 - m) : (double?)null;
                    return new[] { kh, khThang, nay, BoTinh.SoSanh(ct, nay, khThang), khLk, lk, BoTinh.SoSanh(ct, lk, khLk), BoTinh.SoSanh(ct, lk, kh), conLai, canDat };
                });
        }

        /// <summary>Chỉ tiêu × đơn vị của một kỳ gộp, kèm toàn công ty cùng kỳ năm trước và kế hoạch.</summary>
        public static Bang TheoDonVi(PhienLam p, KyGop k)
        {
            var dvs = p.Dl.DonVi.Where(d => !d.Ngung || p.Dl.SoLieu.Keys.Any(x => x.DonVi == d.Id && x.Ky >= k.Tu && x.Ky <= k.Den)).ToList();
            var cot = dvs.Select(d => new CotBang(d.TenHien)).ToList();
            int iTong = cot.Count;
            cot.Add(new CotBang("Toàn công ty") { Dam = true });
            cot.Add(new CotBang("Cùng kỳ " + (k.Nam - 1)));
            cot.Add(new CotBang("So cùng kỳ (% / ±)") { SoSanh = true, SoSanhA = iTong, SoSanhB = iTong + 1 });
            cot.Add(new CotBang("Kế hoạch năm " + k.Nam));
            cot.Add(new CotBang("So kế hoạch năm (% / ±)") { SoSanh = true, SoSanhA = iTong, SoSanhB = iTong + 3 });
            BoTinh bt = p.Bt;
            KyGop truoc = k.NamTruoc;
            return Khung(p, "TỔNG HỢP SỐ LIỆU SẢN XUẤT KINH DOANH — " + k.Ten.ToUpper(), "Theo đơn vị", cot, ct =>
            {
                var v = new List<double?>();
                foreach (DonVi d in dvs) v.Add(bt.Gop(ct, d.Id, k));
                double? tong = bt.Gop(ct, 0, k), ck = bt.Gop(ct, 0, truoc), kh = bt.KeHoach(ct, 0, k.Nam);
                v.Add(tong);
                v.Add(ck);
                v.Add(BoTinh.SoSanh(ct, tong, ck));
                v.Add(kh);
                v.Add(BoTinh.SoSanh(ct, tong, kh));
                return v.ToArray();
            });
        }

        /// <summary>Chỉ tiêu × 12 tháng của một năm (một đơn vị hoặc toàn công ty), cộng cả năm và kế hoạch.</summary>
        public static Bang TheoThang(PhienLam p, int nam, int dv)
        {
            var cot = Enumerable.Range(1, 12).Select(t => new CotBang("T" + t)).ToList();
            cot.Add(new CotBang("Cả năm") { Dam = true });
            cot.Add(new CotBang("Kế hoạch năm"));
            cot.Add(new CotBang("% hoàn thành (hoặc ±)") { SoSanh = true, SoSanhA = 12, SoSanhB = 13 });
            BoTinh bt = p.Bt;
            return Khung(p, "SỐ LIỆU SẢN XUẤT KINH DOANH TỪNG THÁNG NĂM " + nam, p.Dl.TenDonVi(dv), cot, ct =>
            {
                var v = new List<double?>();
                for (int t = 1; t <= 12; t++) v.Add(bt.Thang(ct, dv, KyBaoCao.TinhSoThu(nam, t)));
                double? caNam = bt.Gop(ct, dv, KyGop.CaNam(nam)), kh = bt.KeHoach(ct, dv, nam);
                v.Add(caNam);
                v.Add(kh);
                v.Add(BoTinh.SoSanh(ct, caNam, kh));
                return v.ToArray();
            });
        }

        /// <summary>Kế hoạch năm theo đơn vị.</summary>
        public static Bang KeHoach(PhienLam p, int nam)
        {
            var dvs = p.Dl.DonViDangDung.ToList();
            var cot = dvs.Select(d => new CotBang(d.TenHien)).ToList();
            cot.Add(new CotBang("Toàn công ty") { Dam = true });
            KyBaoCao cuoi = p.Dl.Ky.LastOrDefault(x => x.Nam == nam);
            if (cuoi != null)
            {
                cot.Add(new CotBang("Thực hiện 1-" + cuoi.Thang + "/" + nam));
                cot.Add(new CotBang("% hoàn thành (hoặc ±)") { SoSanh = true, SoSanhA = dvs.Count + 1, SoSanhB = dvs.Count });
            }
            BoTinh bt = p.Bt;
            return Khung(p, "KẾ HOẠCH SẢN XUẤT KINH DOANH NĂM " + nam, "", cot, ct =>
            {
                var v = dvs.Select(d => bt.KeHoach(ct, d.Id, nam)).ToList();
                double? tong = bt.KeHoach(ct, 0, nam);
                v.Add(tong);
                if (cuoi != null)
                {
                    double? th = bt.LuyKe(ct, 0, cuoi.SoThu);
                    v.Add(th);
                    v.Add(BoTinh.SoSanh(ct, th, tong));
                }
                return v.ToArray();
            });
        }
    }
}
