using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Bộ phụ lục báo cáo tháng theo mẫu của Công ty: kết quả SXKD và các phụ lục 1–10.
    /// Mỗi phụ lục là một file Excel riêng.
    /// </summary>
    public class MauPhuLuc
    {
        public const string F0 = "#,##0;(#,##0);\"-\"";
        public const string F1 = "#,##0.0;(#,##0.0);\"-\"";
        public const string F2 = "#,##0.00;(#,##0.00);\"-\"";

        /// <summary>Một phụ lục đã dựng: tên file (không dấu, không đuôi) và sổ Excel.</summary>
        public class PhuLuc
        {
            public string TenFile;
            public string TieuDe;
            public TT.XSo So;
        }

        // Một cột của bảng theo đơn vị: tiêu đề nhiều tầng, định dạng số, cách lấy giá trị.
        class Cot
        {
            public string[] Tieu;
            public string DinhDang = F0;
            public double Rong = 11;
            public Func<Dong, object> Lay;
            public bool Giua;
        }

        // Một dòng của bảng: đội, khu vực trong đội hoặc tổng cộng.
        class Dong
        {
            public string Stt, Ten;
            public int Dv;
            public int Loai;    // 0 = đội, 1 = khu vực, 2 = tổng cộng
            public bool KhuVuc { get { return Loai == 1; } }
        }

        readonly BoTinh bt;
        readonly DuLieu d;
        readonly int nam, thang, s;

        static readonly TT.XKieu Goc = new TT.XKieu { Co = 11, Khung = true };
        static readonly TT.XKieu TieuDeBang = Goc.Voi(k => { k.Dam = true; k.Ngang = "center"; k.XuongDong = true; });
        static readonly TT.XKieu TenTrang = new TT.XKieu { Co = 12, Dam = true };
        static readonly TT.XKieu DongPhu = new TT.XKieu { Co = 11, Nghieng = true };

        public MauPhuLuc(BoTinh bt, int nam, int thang)
        {
            this.bt = bt;
            d = bt.DuLieu;
            this.nam = nam;
            this.thang = thang;
            s = KyBaoCao.TinhSoThu(nam, thang);
        }

        // ------------------------------------------------------------------ số liệu

        ChiTieu Ct(string ma) { return d.ChiTieu.FirstOrDefault(c => !c.LaNhom && string.Equals(c.Ma, ma, StringComparison.OrdinalIgnoreCase)); }
        double? V(string ma, int dv, int so)
        {
            if ((ma == "TC7" || ma == "TC13" || ma == "TC14") && !CoTaiChinh(so)) return null;
            return V0(ma, dv, so);
        }
        double? V(string ma, int dv) { return V(ma, dv, s); }
        double? Lk(string ma, int dv, int so) { var c = Ct(ma); return c == null ? null : bt.LuyKe(c, dv, so); }
        double? Lk(string ma, int dv) { return Lk(ma, dv, s); }
        /// <summary>Nhóm doanh thu - chi phí (TC) chỉ có số khi tháng đó đã nhập các khoản ngoài tiền nước.</summary>
        bool CoTaiChinh(int so)
        {
            for (int i = 2; i <= 12; i++)
                if (i != 7 && V0("TC" + i, 0, so).HasValue) return true;
            return false;
        }
        double? V0(string ma, int dv, int so) { var c = Ct(ma); return c == null ? null : bt.Thang(c, dv, so); }
        double? Kh(string ma, int dv) { var c = Ct(ma); return c == null ? null : bt.KeHoach(c, dv, nam); }
        double? Kh(string ma, Dong r) { return r.KhuVuc ? null : Kh(ma, r.Dv); }

        static double? Tru(double? a, double? b) { return a.HasValue && b.HasValue ? a.Value - b.Value : (double?)null; }
        static double? Cong(params double?[] x) { return x.Any(v => v.HasValue) ? x.Sum(v => v ?? 0) : (double?)null; }
        /// <summary>Tăng giảm so với [b] (%): (a / b − 1) × 100; trống khi b không dương.</summary>
        static double? Tang(double? a, double? b) { return a.HasValue && b.HasValue && b.Value > 0 ? (a.Value / b.Value - 1) * 100 : (double?)null; }
        static double? Ti(double? a, double? b) { return a.HasValue && b.HasValue && b.Value > 0 ? a.Value / b.Value * 100 : (double?)null; }
        /// <summary>% đạt kế hoạch bình quân tháng = thực hiện / (kế hoạch năm / 12).</summary>
        static double? DatThang(double? a, double? kh) { return kh.HasValue ? Ti(a, kh.Value / 12) : null; }

        /// <summary>% đạt kế hoạch của chỉ tiêu tỷ lệ: tăng là tốt thì TH/KH, giảm là tốt (thất thoát) thì (2KH − TH)/KH.</summary>
        static double? DatTyLe(ChiTieu c, double? a, double? kh)
        {
            if (!a.HasValue || !kh.HasValue || kh.Value <= 0) return null;
            return (c.TangLaTot ? a.Value : 2 * kh.Value - a.Value) / kh.Value * 100;
        }

        List<Dong> CacDong()
        {
            var ds = new List<Dong>();
            int i = 0;
            foreach (DonVi dv in d.DonViDangDung)
            {
                i++;
                ds.Add(new Dong { Stt = i.ToString(), Ten = dv.Ten.ToUpper(), Dv = dv.Id, Loai = 0 });
                int j = 0;
                foreach (DonVi kv in d.KhuVucCua(dv.Id).Where(k => !k.Ngung))
                {
                    j++;
                    ds.Add(new Dong { Stt = i + "." + j, Ten = kv.Ten, Dv = kv.Id, Loai = 1 });
                }
            }
            ds.Add(new Dong { Stt = "", Ten = "Tổng cộng:", Dv = DonVi.ToanCongTy, Loai = 2 });
            return ds;
        }

        string KyTen { get { return thang + "/" + nam; } }
        string KySau { get { return thang == 12 ? "1/" + (nam + 1) : (thang + 1) + "/" + nam; } }

        // ------------------------------------------------------------------ dựng bảng

        static Cot C(string[] tieu, Func<Dong, object> lay, string dd = F0, double rong = 11)
        {
            return new Cot { Tieu = tieu, Lay = lay, DinhDang = dd, Rong = rong };
        }

        static string[] T(params string[] x) { return x; }

        static void Ghi(TT.XTrang tr, int r, int c, object v, TT.XKieu k, string dd)
        {
            if (v == null) { tr.Dat(r, c, "-", k.Voi(x => x.Ngang = "right")); return; }
            if (v is double) { tr.Dat(r, c, (double)v, k.Voi(x => { x.DinhDang = dd; x.Ngang = "right"; })); return; }
            tr.Dat(r, c, v.ToString(), k);
        }

        /// <summary>Tiêu đề cột nhiều tầng: các cột liền nhau cùng tiêu đề cha được gộp; tầng cuối kéo xuống hết.</summary>
        static int GhiTieuDe(TT.XTrang tr, int r0, int c0, List<string[]> tieu)
        {
            int sau = tieu.Max(t => t.Length);
            for (int c = 0; c < tieu.Count; c++)
            {
                string[] t = tieu[c];
                for (int l = 0; l < t.Length; l++)
                {
                    if (c > 0 && CungCha(tieu[c - 1], t, l)) continue;
                    int c2 = c;
                    while (c2 + 1 < tieu.Count && CungCha(tieu[c2 + 1], t, l)) c2++;
                    int r2 = l == t.Length - 1 ? r0 + sau - 1 : r0 + l;
                    tr.GopO(r0 + l, c0 + c, r2, c0 + c2, t[l], TieuDeBang);
                }
            }
            for (int l = 0; l < sau; l++) tr.CaoDong[r0 + l] = sau == 1 ? 48 : (l == sau - 1 ? 36 : 22);
            return r0 + sau;
        }

        static bool CungCha(string[] a, string[] b, int l)
        {
            if (a.Length <= l || b.Length <= l || l == a.Length - 1 || l == b.Length - 1) return false;
            for (int i = 0; i <= l; i++) if (a[i] != b[i]) return false;
            return true;
        }

        TT.XTrang Trang(TT.XSo so, string ten, string tieuDe, string phu, out int r)
        {
            TT.XTrang tr = so.Them(ten);
            tr.Dat(1, 1, tieuDe, TenTrang);
            r = 2;
            if (!string.IsNullOrEmpty(phu)) { tr.Dat(2, 1, phu, DongPhu); r = 3; }
            return tr;
        }

        /// <summary>Bảng theo đội và khu vực: TT, Đơn vị, các cột số; dòng đội in đậm, khu vực in nghiêng, dòng tổng cộng.</summary>
        void BangDonVi(TT.XTrang tr, int r0, List<Cot> cot, string tenCotDv = "Đơn vị")
        {
            var tieu = new List<string[]> { T("TT"), T(tenCotDv) };
            tieu.AddRange(cot.Select(c => c.Tieu));
            int r = GhiTieuDe(tr, r0, 1, tieu);
            tr.LapTu = r0; tr.LapDen = r - 1;
            tr.CoDinhDong = r - 1; tr.CoDinhCot = 2;
            tr.RongCot[1] = 6; tr.RongCot[2] = 24;
            for (int i = 0; i < cot.Count; i++) tr.RongCot[3 + i] = cot[i].Rong;
            foreach (Dong dg in CacDong())
            {
                TT.XKieu k = dg.Loai == 1 ? Goc.Voi(x => x.Nghieng = true) : Goc.Voi(x => x.Dam = true);
                if (dg.Loai == 2) k = k.Voi(x => x.Nen = "FFF2F2F2");
                tr.Dat(r, 1, dg.Stt, (dg.Loai == 1 ? k : k).Voi(x => x.Ngang = "center"));
                if (dg.Loai == 2) tr.GopO(r, 1, r, 2, dg.Ten, k.Voi(x => x.Ngang = "center"));
                else tr.Dat(r, 2, dg.Ten, k);
                for (int i = 0; i < cot.Count; i++)
                {
                    object v = cot[i].Lay(dg);
                    Ghi(tr, r, 3 + i, v, cot[i].Giua ? k.Voi(x => x.Ngang = "center") : k, cot[i].DinhDang);
                }
                r++;
            }
        }

        PhuLuc Moi(string tenFile, string tieuDe, out TT.XSo so)
        {
            so = new TT.XSo();
            return new PhuLuc { TenFile = tenFile + " T" + thang + "-" + nam, TieuDe = tieuDe, So = so };
        }

        // ------------------------------------------------------------------ các mẫu

        public List<PhuLuc> TaoCaBo()
        {
            return new List<PhuLuc>
            {
                KetQua(), DanhGia(), PL1(), PL2a(), PL2b(), PL3(), PL4(), PL5(false), PL5(true), PL7(), PL8a(), PL8b(), PL8c(), PL9(), PL9b(), PL10()
            };
        }

        /// <summary>Kết quả sản xuất kinh doanh tháng (toàn công ty).</summary>
        public PhuLuc KetQua()
        {
            TT.XSo so;
            var pl = Moi("00 Ket qua SXKD", "Kết quả sản xuất kinh doanh tháng " + thang, out so);
            TT.XTrang tr = so.Them("KQ SXKD T" + thang);
            tr.GopO(1, 1, 1, 11, "KẾT QUẢ SẢN XUẤT KINH DOANH THÁNG " + thang, TenTrang.Voi(x => { x.Ngang = "center"; x.Co = 13; }));
            int r = GhiTieuDe(tr, 3, 1, new List<string[]>
            {
                T("STT"), T("Chỉ tiêu"), T("ĐVT"), T("Kế hoạch năm " + nam + " (ĐK Hawasuco)"),
                T("Tháng " + KyTen, "Thực hiện"), T("Tháng " + KyTen, "Đạt KHTB tháng (%)"), T("Tháng " + KyTen, "So với cùng kỳ (+-)%"),
                T("Lũy kế từ đầu năm", "Thực hiện"), T("Lũy kế từ đầu năm", "Đạt KH năm (%)"), T("Lũy kế từ đầu năm", "So với cùng kỳ (+-)%"),
                T("Ghi chú")
            });
            tr.LapTu = 3; tr.LapDen = r - 1; tr.CoDinhDong = r - 1;
            double[] rong = { 6, 34, 9, 15, 14, 11, 11, 15, 11, 11, 14 };
            for (int i = 0; i < rong.Length; i++) tr.RongCot[i + 1] = rong[i];

            Action<string, string> nhom = (stt, ten) =>
            {
                tr.Dat(r, 1, stt, Goc.Voi(x => { x.Dam = true; x.Ngang = "center"; }));
                tr.Dat(r, 2, ten, Goc.Voi(x => { x.Dam = true; x.Ngang = "center"; }));
                for (int c = 3; c <= 11; c++) tr.Dat(r, c, null, Goc);
                r++;
            };
            Action<string, string, string, bool> dong = (stt, ma, ten, dam) =>
            {
                ChiTieu c = Ct(ma);
                if (c == null) return;
                TT.XKieu k = dam ? Goc.Voi(x => x.Dam = true) : Goc;
                double? kh = Kh(ma, 0), th = V(ma, 0), ck = V(ma, 0, s - 12), lk = Lk(ma, 0), lkCk = Lk(ma, 0, s - 12);
                double? dat, datNam, ss, ssNam;
                if (c.SoChenhLech && c.Dvt == "%")
                {
                    dat = DatTyLe(c, th, kh); datNam = DatTyLe(c, lk, kh);
                    ss = Tru(th, ck); ssNam = Tru(lk, lkCk);
                }
                else
                {
                    dat = kh > 0 ? DatThang(th, kh) : null; datNam = Ti(lk, kh);
                    ss = Tang(th, ck); ssNam = Tang(lk, lkCk);
                }
                string ddSo = c.SoLe > 0 ? F2 : F0;
                tr.Dat(r, 1, stt, k.Voi(x => x.Ngang = "center"));
                tr.Dat(r, 2, ten ?? c.Ten, k.Voi(x => x.XuongDong = true));
                tr.Dat(r, 3, DvtMau(c.Dvt), k.Voi(x => x.Ngang = "center"));
                Ghi(tr, r, 4, kh, k, ddSo);
                Ghi(tr, r, 5, th, k, ddSo);
                Ghi(tr, r, 6, dat, k, F2);
                Ghi(tr, r, 7, ss, k, F2);
                Ghi(tr, r, 8, lk, k, ddSo);
                Ghi(tr, r, 9, datNam, k, F2);
                Ghi(tr, r, 10, ssNam, k, F2);
                tr.Dat(r, 11, null, k);
                r++;
            };

            nhom("I", "Chỉ tiêu sản xuất");
            dong("1", "KD1", "Sản lượng nước tiêu thụ", false);
            dong("2", "KD2", "Tỷ lệ thất thoát", false);
            dong("3", "KD5", "Lắp đặt thủy lượng kế", false);
            dong("4", "KD6", "Thay thủy lượng kế", false);
            dong("5", "TH6", "Tỷ lệ thu hóa đơn nước", false);
            nhom("II", "Doanh thu");
            for (int i = 1; i <= 6; i++) dong(i.ToString(), "TC" + i, null, false);
            dong("", "TC7", "Tổng doanh thu", true);
            tr.Kieu(r - 1, 2, Goc.Voi(x => { x.Dam = true; x.Ngang = "center"; }));
            nhom("III", "Chi phí");
            for (int i = 8; i <= 12; i++) dong((i - 7).ToString(), "TC" + i, null, false);
            dong("", "TC13", "Tổng chi phí", true);
            tr.Kieu(r - 1, 2, Goc.Voi(x => { x.Dam = true; x.Ngang = "center"; }));
            int rLn = r;
            dong("IV", "TC14", "Lợi nhuận trước thuế", true);
            if (r > rLn) tr.Kieu(rLn, 1, Goc.Voi(x => { x.Dam = true; x.Ngang = "center"; }));
            return pl;
        }

        static string DvtMau(string dvt)
        {
            if (dvt == "m³") return "m3";
            if (dvt == "cái" || dvt == "hộ") return "Cái";
            return dvt;
        }

        /// <summary>Phụ lục 1: công tác tổ chức, nhân sự.</summary>
        public PhuLuc PL1()
        {
            TT.XSo so;
            var pl = Moi("PL01 Nhan su", "Phụ lục 1. Công tác tổ chức, nhân sự", out so);
            TT.XTrang tr = so.Them("PL1 Nhan su");
            tr.GopO(1, 1, 1, 7, "I. KẾT QUẢ HOẠT ĐỘNG SXKD THÁNG " + thang + " NĂM " + nam, TenTrang.Voi(x => x.Ngang = "center"));
            tr.Dat(2, 1, "Phụ lục 1. Công tác tổ chức, nhân sự: (ĐVT: người)", TenTrang);
            int dauNam = KyBaoCao.TinhSoThu(nam - 1, 12);
            int r = GhiTieuDe(tr, 4, 1, new List<string[]>
            {
                T("STT"), T("Tên đơn vị"), T("Tổng số nhân sự đầu năm"), T("Trong kỳ báo"), T("So tháng trước (± người)"), T("So đầu năm (± người)"), T("Ghi chú")
            });
            double[] rong = { 6, 30, 14, 12, 13, 13, 20 };
            for (int i = 0; i < rong.Length; i++) tr.RongCot[i + 1] = rong[i];

            int stt = 0;
            Action<string, string, Func<int, double?>, bool> dong = (sttTxt, ten, lay, dam) =>
            {
                TT.XKieu k = dam ? Goc.Voi(x => x.Dam = true) : Goc;
                double? dn = lay(dauNam), nay = lay(s), truoc = lay(s - 1);
                tr.Dat(r, 1, sttTxt, k.Voi(x => x.Ngang = "center"));
                tr.Dat(r, 2, ten, dam ? k.Voi(x => x.Ngang = "center") : k);
                Ghi(tr, r, 3, dn, k, F0);
                Ghi(tr, r, 4, nay, k, F0);
                Ghi(tr, r, 5, Tru(nay, truoc), k, "#,##0;-#,##0;0");
                Ghi(tr, r, 6, Tru(nay, dn), k, "#,##0;-#,##0;0");
                tr.Dat(r, 7, null, k);
                r++;
            };
            string[][] phong = { new[] { "LD3", "Ban Giám đốc" }, new[] { "LD4", "Phòng Hành chính - Quản trị" }, new[] { "LD5", "Phòng Tài chính - Kế hoạch" }, new[] { "LD6", "Phòng Kinh doanh - Vật tư" } };
            foreach (string[] p in phong)
            {
                string ma = p[0];
                dong((++stt).ToString(), p[1], so2 => V(ma, 0, so2), false);
            }
            dong("", "Văn phòng Công ty", so2 => Cong(phong.Select(p => V(p[0], 0, so2)).ToArray()), true);
            foreach (DonVi dv in d.DonViDangDung)
            {
                int id = dv.Id;
                string ten = dv.SoDoiThatThoat > 0 ? "Đội cấp nước số " + dv.SoDoiThatThoat : dv.Ten;
                dong((++stt).ToString(), ten, so2 => V("LD1", id, so2), false);
            }
            dong("", "TỔNG CỘNG", so2 => V("LD2", 0, so2), true);

            r += 2;
            r = GhiTieuDe(tr, r, 1, new List<string[]> { T("STT"), T("Các nội dung khác"), T("Kỳ báo cáo"), T("So tháng trước"), T("Lũy kế") });
            string[][] khac = { new[] { "LD7", "Chấm dứt HĐLĐ" }, new[] { "LD8", "Hợp đồng mới" }, new[] { "LD9", "Nghỉ hưu" }, new[] { "LD10", "Điều động" },
                                new[] { "LD11", "Bổ nhiệm, bổ nhiệm lại" }, new[] { "LD12", "Tái ký HĐLĐ" }, new[] { "LD13", "Nâng, điều chỉnh lương" }, new[] { "LD14", "Kỷ luật lao động" } };
            for (int i = 0; i < khac.Length; i++)
            {
                string ma = khac[i][0];
                double? nay = V(ma, 0), truoc = V(ma, 0, s - 1);
                tr.Dat(r, 1, (i + 1).ToString(), Goc.Voi(x => x.Ngang = "center"));
                tr.Dat(r, 2, khac[i][1], Goc);
                Ghi(tr, r, 3, nay ?? 0, Goc, "#,##0");
                Ghi(tr, r, 4, Tru(nay ?? 0, truoc ?? 0), Goc, "#,##0;-#,##0;0");
                Ghi(tr, r, 5, Lk(ma, 0) ?? 0, Goc, "#,##0");
                r++;
            }
            return pl;
        }

        /// <summary>Phụ lục 2a: sản lượng nước chuẩn thu.</summary>
        public PhuLuc PL2a()
        {
            TT.XSo so;
            var pl = Moi("PL02a San luong chuan thu", "Phụ lục 2a. Sản lượng nước chuẩn thu", out so);
            int r;
            TT.XTrang tr = Trang(so, "PL2a Chuan thu", "Phụ lục 2. Công tác sản xuất, cung cấp nước sạch:", null, out r);
            tr.Dat(2, 1, "a. Sản lượng nước chuẩn thu tháng " + thang, TenTrang);
            string pr = "Sản lượng phát ra", ss = "So sánh", lk = "Lũy kế";
            BangDonVi(tr, 4, new List<Cot>
            {
                C(T(pr, "Công ty sản xuất (m3)"), x => Tru(V("SX1", x.Dv), V("SX2", x.Dv) ?? 0)),
                C(T(pr, "Mua đối tác (m3)"), x => V("SX2", x.Dv)),
                C(T("Sản lượng chuẩn thu (m3)"), x => V("KD1", x.Dv), F0, 13),
                C(T(ss, "KH tb tháng (%)"), x => DatThang(V("KD1", x.Dv), Kh("KD1", x)), F2),
                C(T(ss, "T/trước (± %)"), x => x.KhuVuc ? null : Tang(V("KD1", x.Dv), V("KD1", x.Dv, s - 1)), F2),
                C(T(ss, "Cùng kỳ (± %)"), x => x.KhuVuc ? null : Tang(V("KD1", x.Dv), V("KD1", x.Dv, s - 12)), F2),
                C(T(pr + " ", "Công ty sản xuất (m3)"), x => Tru(Lk("SX1", x.Dv), Lk("SX2", x.Dv) ?? 0), F0, 13),
                C(T(pr + " ", "Mua đối tác (m3)"), x => Lk("SX2", x.Dv), F0, 13),
                C(T(lk, "Sản lượng chuẩn thu (m3)"), x => Lk("KD1", x.Dv), F0, 14),
                C(T(lk, "Đạt KH năm (%)"), x => Ti(Lk("KD1", x.Dv), Kh("KD1", x)), F2),
                C(T(lk, "So cùng kỳ (± %)"), x => x.KhuVuc ? null : Tang(Lk("KD1", x.Dv), Lk("KD1", x.Dv, s - 12)), F2),
            });
            return pl;
        }

        /// <summary>Phụ lục 2b: doanh thu tiền nước trên hoá đơn (kỳ hoá đơn = tháng sau).</summary>
        public PhuLuc PL2b()
        {
            TT.XSo so;
            var pl = Moi("PL02b Doanh thu tien nuoc", "Phụ lục 2b. Doanh thu tiền nước", out so);
            int r;
            TT.XTrang tr = Trang(so, "PL2b Doanh thu", "2b. Doanh thu tiền nước trên hoá đơn kỳ " + KySau, null, out r);
            BangDonVi(tr, 3, new List<Cot>
            {
                C(T("Doanh thu (đồng)"), x => V("KD3", x.Dv), F0, 17),
                C(T("So sánh", "KH tb tháng (%)"), x => DatThang(V("KD3", x.Dv), Kh("KD3", x)), F2, 13),
                C(T("So sánh", "T/trước (± %)"), x => x.KhuVuc ? null : Tang(V("KD3", x.Dv), V("KD3", x.Dv, s - 1)), F2),
                C(T("So sánh", "Cùng kỳ (± %)"), x => x.KhuVuc ? null : Tang(V("KD3", x.Dv), V("KD3", x.Dv, s - 12)), F2),
                C(T("Lũy kế", "Doanh thu (đồng)"), x => Lk("KD3", x.Dv), F0, 18),
                C(T("Lũy kế", "Đạt KH năm (%)"), x => Ti(Lk("KD3", x.Dv), Kh("KD3", x)), F2),
                C(T("Lũy kế", "So cùng kỳ (± %)"), x => x.KhuVuc ? null : Tang(Lk("KD3", x.Dv), Lk("KD3", x.Dv, s - 12)), F2),
            });
            return pl;
        }

        /// <summary>Phụ lục 3: tỷ lệ thất thoát nước.</summary>
        public PhuLuc PL3()
        {
            TT.XSo so;
            var pl = Moi("PL03 Ty le that thoat", "Phụ lục 3. Tỷ lệ thất thoát nước", out so);
            int r;
            TT.XTrang tr = Trang(so, "PL3 That thoat", "Phụ lục 3. Tỷ lệ thất thoát nước tháng " + KyTen, null, out r);
            Func<int, int, double?> tt = (dv, so2) => Tru(V("SX1", dv, so2), V("KD1", dv, so2));
            Func<int, int, double?> ttLk = (dv, so2) => Tru(Lk("SX1", dv, so2), Lk("KD1", dv, so2));
            BangDonVi(tr, 3, new List<Cot>
            {
                C(T("Sản lượng nước phát ra", "Sản lượng phát ra (m3)"), x => V("SX1", x.Dv), F0, 13),
                C(T("Sản lượng nước phát ra", "Sản lượng thất thoát (m3)"), x => tt(x.Dv, s), F0, 13),
                C(T("Thất thoát (%)"), x => V("KD2", x.Dv), F2, 10),
                C(T("So sánh", "KH tháng (±%)"), x => Tru(V("KD2", x.Dv), Kh("KD2", x)), F2, 10),
                C(T("So sánh", "T/trước (± %)"), x => Tru(V("KD2", x.Dv), V("KD2", x.Dv, s - 1)), F2, 10),
                C(T("So sánh", "Cùng kỳ (± %)"), x => Tru(V("KD2", x.Dv), V("KD2", x.Dv, s - 12)), F2, 10),
                C(T("Sản lượng nước phát ra ", "Sản lượng phát ra (m3)"), x => Lk("SX1", x.Dv), F0, 14),
                C(T("Sản lượng nước phát ra ", "Sản lượng thất thoát (m3)"), x => ttLk(x.Dv, s), F0, 14),
                C(T("Lũy kế", "Tỷ lệ TT (%)"), x => Lk("KD2", x.Dv), F2, 10),
                C(T("Lũy kế", "So KH năm (±)"), x => Tru(Lk("KD2", x.Dv), Kh("KD2", x)), F2, 10),
                C(T("Lũy kế", "So cùng kỳ (±)"), x => x.KhuVuc ? null : Tru(Lk("KD2", x.Dv), Lk("KD2", x.Dv, s - 12)), F2, 10),
            });
            return pl;
        }

        /// <summary>Phụ lục 4: lắp đặt thủy lượng kế.</summary>
        public PhuLuc PL4()
        {
            TT.XSo so;
            var pl = Moi("PL04 Lap dat TLK", "Phụ lục 4. Lắp đặt thủy lượng kế", out so);
            int r;
            TT.XTrang tr = Trang(so, "PL4 Lap dat", "Phụ lục 4. Lắp đặt thủy lượng kế", "- Lắp đặt thủy lượng kế tháng " + thang, out r);
            BangDonVi(tr, 3, new List<Cot>
            {
                C(T("Thực hiện (Hộ)"), x => V("KD5", x.Dv)),
                C(T("So sánh", "KH tb tháng (%)"), x => DatThang(V("KD5", x.Dv), Kh("KD5", x))),
                C(T("So sánh", "T/trước (± hộ)"), x => Tru(V("KD5", x.Dv), V("KD5", x.Dv, s - 1))),
                C(T("So sánh", "Cùng kỳ (± hộ)"), x => Tru(V("KD5", x.Dv), V("KD5", x.Dv, s - 12))),
                C(T("Lũy kế", "Thực hiện (hộ)"), x => Lk("KD5", x.Dv)),
                C(T("Lũy kế", "So KH năm (%)"), x => Ti(Lk("KD5", x.Dv), Kh("KD5", x))),
                C(T("Lũy kế", "So cùng kỳ (± hộ)"), x => Tru(Lk("KD5", x.Dv), Lk("KD5", x.Dv, s - 12)), F0, 12),
            });
            return pl;
        }

        /// <summary>Phụ lục 5: chăm sóc khách hàng (a: trong tháng, b: lũy kế).</summary>
        public PhuLuc PL5(bool luyKe)
        {
            TT.XSo so;
            var pl = luyKe ? Moi("PL05b Cham soc khach hang luy ke", "Phụ lục 5b. Lũy kế công tác chăm sóc khách hàng", out so)
                           : Moi("PL05a Cham soc khach hang", "Phụ lục 5a. Công tác chăm sóc khách hàng", out so);
            int r;
            TT.XTrang tr = luyKe
                ? Trang(so, "PL5b CSKH luy ke", "b. Lũy kế công tác chăm sóc khách hàng", null, out r)
                : Trang(so, "PL5a CSKH", "Phụ lục 5.", null, out r);
            if (!luyKe) tr.Dat(2, 1, "a. Công tác chăm sóc khách hàng tháng " + KyTen, TenTrang);
            Func<string, Dong, double?> g = (ma, x) => luyKe ? Lk(ma, x.Dv) : V(ma, x.Dv);
            string tlk = "Thay TLK";
            BangDonVi(tr, luyKe ? 3 : 4, new List<Cot>
            {
                C(T("Kiểm tra (Lượt)"), x => g("KD11", x), F0, 10),
                C(T("Bấm chì (Lượt)"), x => g("KD12", x), F0, 10),
                C(T(tlk, "Hư"), x => g("KD7", x), F0, 9),
                C(T(tlk, "Nâng dời"), x => g("KD9", x), F0, 9),
                C(T(tlk, "Bồi hoàn"), x => g("KD10", x), F0, 9),
                C(T(tlk, luyKe ? "Định kỳ" : "Hết kiểm định"), x => g("KD8", x), F0, 10),
                C(T(tlk, "Tổng cộng"), x => g("KD6", x), F0, 9),
                C(T(tlk, luyKe ? "Đạt % KH năm" : "Đạt % KH tháng"), x => luyKe ? Ti(g("KD6", x), Kh("KD6", x)) : DatThang(g("KD6", x), Kh("KD6", x)), F0, 9),
                C(T("Sửa chữa (Lần)"), x => g("KD13", x), F0, 9),
                C(T("Cúp nước (Hộ)"), x => g("KD14", x), F0, 9),
                C(T("Mở nước (Hộ)"), x => g("KD15", x), F0, 9),
            });
            return pl;
        }

        /// <summary>Phụ lục 7: số lượng khách hàng và cơ cấu theo loại giá nước.</summary>
        public PhuLuc PL7()
        {
            TT.XSo so;
            var pl = Moi("PL07 Khach hang theo loai gia", "Phụ lục 7. Số lượng khách hàng theo loại giá nước", out so);
            int r;
            TT.XTrang tr = Trang(so, "PL7 Khach hang", "Phụ lục 7: Số lượng khách hàng và cơ cấu tỷ lệ khách hàng theo loại giá nước", null, out r);
            string lo = "Loại khách hàng (hộ)";
            var cot = new List<Cot>();
            string[][] loai = { new[] { "KD17", "Giá SH: SH1; SH2; SH3; SH4" }, new[] { "KD18", "Giá HCSN (Cơ quan, HCSN)" }, new[] { "KD19", "Giá SX (Sản xuất)" }, new[] { "KD20", "Giá KD (Kinh doanh)" } };
            foreach (string[] l in loai)
            {
                string ma = l[0];
                cot.Add(C(T(lo, l[1], "Số hộ"), x => V(ma, x.Dv)));
                cot.Add(C(T(lo, l[1], "Tỷ lệ (%)"), x => Ti(V(ma, x.Dv), V("KD16", x.Dv)), F2, 9));
            }
            cot.Add(C(T("Tổng cộng (hộ)"), x => V("KD16", x.Dv)));
            cot.Add(C(T("So với tháng trước (± hộ)"), x => Tru(V("KD16", x.Dv), V("KD16", x.Dv, s - 1))));
            cot.Add(C(T("So với cùng kỳ (± hộ)"), x => Tru(V("KD16", x.Dv), V("KD16", x.Dv, s - 12))));
            BangDonVi(tr, 3, cot);
            return pl;
        }

        PhuLuc PL8(string tenFile, string tieuDe, string phu, string ten1, string ma1, string ten2, string ma2, string tenTrang, string dd2)
        {
            TT.XSo so;
            var pl = Moi(tenFile, tieuDe, out so);
            int r;
            TT.XTrang tr = Trang(so, tenTrang, "Phụ lục 8: Sử dụng nhiên liệu và hoá chất sản xuất nước", phu, out r);
            BangDonVi(tr, 3, new List<Cot>
            {
                C(T("Sử dụng trong kỳ", ten1), x => V(ma1, x.Dv)),
                C(T("Sử dụng trong kỳ", ten2), x => V(ma2, x.Dv), dd2),
                C(T("So sánh (±)", "Tháng trước", ten1), x => Tru(V(ma1, x.Dv), V(ma1, x.Dv, s - 1))),
                C(T("So sánh (±)", "Tháng trước", ten2), x => Tru(V(ma2, x.Dv), V(ma2, x.Dv, s - 1)), dd2),
                C(T("So sánh (±)", "Cùng kỳ", ten1), x => Tru(V(ma1, x.Dv), V(ma1, x.Dv, s - 12))),
                C(T("So sánh (±)", "Cùng kỳ", ten2), x => Tru(V(ma2, x.Dv), V(ma2, x.Dv, s - 12)), dd2),
                C(T("Lũy kế", ten1), x => Lk(ma1, x.Dv), F0, 12),
                C(T("Lũy kế", ten2), x => Lk(ma2, x.Dv), dd2),
                C(T("So cùng kỳ (±)", ten1), x => Tru(Lk(ma1, x.Dv), Lk(ma1, x.Dv, s - 12)), F0, 12),
                C(T("So cùng kỳ (±)", ten2), x => Tru(Lk(ma2, x.Dv), Lk(ma2, x.Dv, s - 12)), dd2),
            });
            return pl;
        }

        public PhuLuc PL8a()
        {
            return PL8("PL08a Hoa chat PAC Clo", "Phụ lục 8a. Sử dụng hoá chất xử lý nước", "8a. Sử dụng hoá chất xử lý nước: ĐVT (PAC, Clo: Kg)",
                "PAC", "SX8", "Clo", "SX9", "PL8a Hoa chat", F0);
        }

        public PhuLuc PL8b()
        {
            return PL8("PL08b Nhien lieu Dien Dau", "Phụ lục 8b. Sử dụng nhiên liệu", "8b. Sử dụng nhiên liệu: (ĐVT điện: kWh; dầu: lít)",
                "Điện", "SX6", "Dầu", "SX7", "PL8b Nhien lieu", F0);
        }

        /// <summary>Phụ lục 8c: mức sử dụng thực tế / định mức Bộ Xây dựng (định mức = kế hoạch năm của SX10–SX12).</summary>
        public PhuLuc PL8c()
        {
            TT.XSo so;
            var pl = Moi("PL08c Muc su dung so dinh muc", "Phụ lục 8c. Mức sử dụng nhiên liệu, hoá chất so với định mức", out so);
            int r;
            TT.XTrang tr = Trang(so, "PL8c Dinh muc", "8c. Mức sử dụng nhiên liệu, hoá chất thực tế so với Định mức của Bộ Xây dựng", null, out r);
            string[][] m = { new[] { "SX10", "PAC (g/m3)" }, new[] { "SX11", "Clo (g/m3)" }, new[] { "SX12", "Điện (w/m3)" } };
            var cot = new List<Cot>();
            foreach (string[] x0 in m)
            {
                string ma = x0[0];
                cot.Add(new Cot
                {
                    Tieu = T("SD trong kỳ tháng " + thang + " / ĐM", x0[1]), Rong = 12, Giua = true,
                    Lay = x =>
                    {
                        double? v = V(ma, x.Dv);
                        if (!v.HasValue || Math.Abs(v.Value) < 1e-9) return null;
                        DonVi dv = d.TimDonVi(x.Dv);
                        double? dm = Kh(ma, x.Dv);
                        if (!dm.HasValue && dv != null && dv.ChaId != 0) dm = Kh(ma, dv.ChaId);
                        return Gon(v.Value) + "/" + (dm.HasValue ? Gon(dm.Value) : "-");
                    }
                });
            }
            foreach (string[] x0 in m) { string ma = x0[0]; cot.Add(C(T("So sánh", "Tháng trước", x0[1]), x => Tru(V(ma, x.Dv), V(ma, x.Dv, s - 1)), F1, 10)); }
            foreach (string[] x0 in m) { string ma = x0[0]; cot.Add(C(T("So sánh", "Cùng kỳ", x0[1]), x => Tru(V(ma, x.Dv), V(ma, x.Dv, s - 12)), F1, 10)); }
            cot.Add(new Cot { Tieu = T("Ghi chú"), Lay = x => "", Rong = 14 });
            BangDonVi(tr, 3, cot);
            return pl;
        }

        /// <summary>Phụ lục 9: nước sạch mua sỉ của các nhà đầu tư.</summary>
        public PhuLuc PL9()
        {
            TT.XSo so;
            var pl = Moi("PL09 Mua nuoc si", "Phụ lục 9. Sản lượng nước mua sỉ của các nhà đầu tư", out so);
            TT.XTrang tr = so.Them("PL9 Mua si");
            tr.Dat(1, 1, "Phụ lục 9:  Tổng hợp sản lượng nước sạch Công ty mua sỉ của các nhà đầu tư tháng " + KyTen + " (hoá đơn kỳ " + KySau + ")", TenTrang);
            int r = GhiTieuDe(tr, 2, 1, new List<string[]>
            {
                T("TT"), T("Tên nhà đầu tư"), T("Sản lượng nước mua tháng " + KyTen, "m3"), T("Thành tiền gồm VAT", "(1.000đ)"),
                T("So với tháng trước", "(±m3)"), T("Đạt % SL bao tiêu", "(%)"), T("Lũy kế năm " + nam, "(m3)"), T("Thành tiền gồm VAT ", "(1.000đ)"), T("Ghi chú")
            });
            tr.CaoDong[2] = 48;
            double[] rong = { 5, 40, 15, 14, 13, 11, 14, 16, 12 };
            for (int i = 0; i < rong.Length; i++) tr.RongCot[i + 1] = rong[i];
            var sl = new List<string>();
            var tien = new List<string>();
            for (int i = 1; Ct("MS" + (2 * i - 1)) != null; i++) { sl.Add("MS" + (2 * i - 1)); tien.Add("MS" + (2 * i)); }
            Func<Func<string, double?>, IEnumerable<string>, double?> tong = (f, ds) => Cong(ds.Select(f).ToArray());
            for (int i = 0; i < sl.Count; i++)
            {
                string a = sl[i], b = tien[i];
                ChiTieu c = Ct(a);
                string ten = c.Ten;
                int p = ten.IndexOf(':');
                if (p > 0) ten = ten.Substring(0, p);
                tr.Dat(r, 1, (i + 1).ToString(), Goc.Voi(x => x.Ngang = "center"));
                tr.Dat(r, 2, ten, Goc);
                Ghi(tr, r, 3, V(a, 0), Goc, F0);
                Ghi(tr, r, 4, V(b, 0), Goc, F0);
                Ghi(tr, r, 5, Tru(V(a, 0), V(a, 0, s - 1)), Goc, F0);
                Ghi(tr, r, 6, DatThang(V(a, 0), Kh(a, 0)), Goc, F2);
                Ghi(tr, r, 7, Lk(a, 0), Goc, F0);
                Ghi(tr, r, 8, Lk(b, 0), Goc, F0);
                tr.Dat(r, 9, null, Goc);
                r++;
            }
            TT.XKieu k = Goc.Voi(x => { x.Dam = true; x.Nen = "FFF2F2F2"; });
            tr.Dat(r, 1, null, k);
            tr.Dat(r, 2, "Tổng cộng", k.Voi(x => x.Ngang = "center"));
            Ghi(tr, r, 3, tong(m => V(m, 0), sl), k, F0);
            Ghi(tr, r, 4, tong(m => V(m, 0), tien), k, F0);
            Ghi(tr, r, 5, Tru(tong(m => V(m, 0), sl), tong(m => V(m, 0, s - 1), sl)), k, F0);
            Ghi(tr, r, 6, DatThang(tong(m => V(m, 0), sl), tong(m => Kh(m, 0), sl)), k, F2);
            Ghi(tr, r, 7, tong(m => Lk(m, 0), sl), k, F0);
            Ghi(tr, r, 8, tong(m => Lk(m, 0), tien), k, F0);
            tr.Dat(r, 9, null, k);
            r++;
            tr.Dat(r, 1, "Sản lượng nước mua trong tháng " + KyTen + " được tính bằng 70% sản lượng nước giao nhận thực tế (sau khi giảm 30% theo chính sách hỗ trợ).", DongPhu);
            return pl;
        }

        /// <summary>Phụ lục 9b: khối lượng mua sỉ nước sạch cả năm theo tháng và nhà đầu tư, tiền nước, thuế, phí BVMT,
        /// đơn giá; bảng tiền nước kỳ báo cáo so cùng kỳ. Giá trước thuế suy ra từ thành tiền gồm VAT
        /// (VAT 5%; AquaOne thêm phí BVMT 10%).</summary>
        public PhuLuc PL9b()
        {
            TT.XSo so;
            var pl = Moi("PL09b Khoi luong mua si nam", "Phụ lục 9b. Khối lượng mua sỉ nước sạch cả năm", out so);
            TT.XTrang tr = so.Them("Mua si " + nam);
            // thứ tự cột như mẫu: Long Mỹ, Ngã Bảy, Tám Ngàn, Miền Nam, AquaOne (chỉ số nhà đầu tư trong danh mục MS)
            int[] thuTu = { 1, 2, 0, 4, 3 };
            string[] tenNgan = { "Tám Ngàn", "Long Mỹ", "Ngã Bảy", "AquaOne", "Miền Nam" };
            var ncc = thuTu.Where(i => Ct("MS" + (2 * i + 1)) != null).ToList();
            int n = ncc.Count, cTong = 3 + n, cTb = cTong + 1;
            Func<int, string> msSl = i => "MS" + (2 * i + 1);
            Func<int, string> msTien = i => "MS" + (2 * i + 2);
            Func<int, bool> coBvmt = i => i == 3;
            Func<int, double> heSo = i => coBvmt(i) ? 1.15 : 1.05;

            tr.GopO(1, 1, 1, cTb, "KHỐI LƯỢNG MUA SỈ NƯỚC SẠCH NĂM " + nam, TenTrang.Voi(x => { x.Ngang = "center"; x.Co = 13; }));
            tr.Dat(2, cTb, "Đơn vị: m3", DongPhu.Voi(x => x.Ngang = "right"));
            var tieu = new List<string[]> { T("Tháng"), T("Kỳ HĐ") };
            foreach (int i in ncc) tieu.Add(T(tenNgan[i]));
            tieu.Add(T("Tổng mua sỉ"));
            tieu.Add(T("SL TB m3/ngày"));
            int r = GhiTieuDe(tr, 3, 1, tieu);
            tr.LapTu = 3; tr.LapDen = r - 1; tr.CoDinhDong = r - 1;
            tr.RongCot[1] = 9; tr.RongCot[2] = 25;
            for (int c = 3; c < cTong; c++) tr.RongCot[c] = 16;
            tr.RongCot[cTong] = 18; tr.RongCot[cTb] = 13;
            TT.XKieu giua = Goc.Voi(x => x.Ngang = "center");
            TT.XKieu dam = Goc.Voi(x => { x.Dam = true; x.Nen = "FFF2F2F2"; });

            // dòng sản lượng bao tiêu (kế hoạch năm)
            tr.GopO(r, 1, r, 2, "SL bao tiêu năm (m3)", Goc.Voi(x => x.Nghieng = true));
            for (int j = 0; j < n; j++) Ghi(tr, r, 3 + j, Kh(msSl(ncc[j]), 0), Goc, F0);
            Ghi(tr, r, cTong, Cong(ncc.Select(i => Kh(msSl(i), 0)).ToArray()), Goc, F0);
            tr.Dat(r, cTb, null, Goc);
            r++;

            for (int t = 1; t <= 12; t++)
            {
                int so2 = KyBaoCao.TinhSoThu(nam, t);
                bool co = t <= thang;
                tr.Dat(r, 1, t.ToString(), giua);
                tr.Dat(r, 2, t == 12 ? "1/" + (nam + 1) : (t + 1).ToString(), giua);
                double? tong = co ? Cong(ncc.Select(i => V(msSl(i), 0, so2)).ToArray()) : null;
                for (int j = 0; j < n; j++)
                {
                    double? v = co ? V(msSl(ncc[j]), 0, so2) : null;
                    if (v.HasValue) Ghi(tr, r, 3 + j, v, Goc, F0); else tr.Dat(r, 3 + j, null, Goc);
                }
                if (tong.HasValue) Ghi(tr, r, cTong, tong, Goc, F0); else tr.Dat(r, cTong, null, Goc);
                if (tong.HasValue) Ghi(tr, r, cTb, tong / (t == 1 ? 31 : DateTime.DaysInMonth(nam, t - 1)), Goc, F0); else tr.Dat(r, cTb, null, Goc);
                r++;
            }

            // các dòng tổng hợp lũy kế
            Func<int, double?> lkSl = i => Lk(msSl(i), 0);
            Func<int, double?> lkTien = i => { double? v = Lk(msTien(i), 0); return v.HasValue ? v * 1000 : null; };   // đồng, gồm VAT
            Func<int, double?> tienNuoc = i => lkTien(i) / heSo(i);
            Func<int, int> soThang = i => Enumerable.Range(1, thang).Count(t => V(msTien(i), 0, KyBaoCao.TinhSoThu(nam, t)).HasValue);
            Action<string, Func<int, double?>, string, Func<double?>, bool> tongHop = (ten, f, dd, tongCot, nen) =>
            {
                TT.XKieu k = nen ? Goc.Voi(x => { x.Dam = true; x.Nen = "FFFFFF00"; }) : Goc.Voi(x => x.Dam = true);
                tr.GopO(r, 1, r, 2, ten, k.Voi(x => x.Ngang = "center"));
                for (int j = 0; j < n; j++) Ghi(tr, r, 3 + j, f(ncc[j]), k, dd);
                double? tc = tongCot == null ? null : tongCot();
                if (tc.HasValue) Ghi(tr, r, cTong, tc, k, dd); else tr.Dat(r, cTong, null, k);
                tr.Dat(r, cTb, null, k);
                r++;
            };
            tongHop("Tổng cộng", lkSl, F0, () => Cong(ncc.Select(lkSl).ToArray()), false);
            tongHop("Giá mua trước thuế (đ/m3)", i => lkSl(i) > 0 ? tienNuoc(i) / lkSl(i) : null, "#,##0.0;(#,##0.0);\"-\"", null, true);
            tongHop("LK tiền nước (đ)", tienNuoc, F0, null, false);
            tongHop("Tiền thuế VAT (5%)", i => tienNuoc(i) * 0.05, F0, null, false);
            tongHop("Tiền phí BVMT (10%)", i => coBvmt(i) ? tienNuoc(i) * 0.10 : null, F0, null, false);
            tongHop("LK tổng tiền thanh toán (đ)", lkTien, F0, () => Cong(ncc.Select(lkTien).ToArray()), false);
            tongHop("Thanh toán TB/tháng (đ)", i => soThang(i) > 0 ? lkTien(i) / soThang(i) : null, F0,
                () => thang > 0 ? Cong(ncc.Select(lkTien).ToArray()) / thang : null, false);
            tongHop("Đơn giá gồm thuế, phí (đ/m3)", i => lkSl(i) > 0 ? lkTien(i) / lkSl(i) : null, F0, null, false);

            // bảng tiền nước kỳ báo cáo so cùng kỳ
            r += 1;
            tr.GopO(r, 1, r, 2, "Nội dung", TieuDeBang);
            for (int j = 0; j < n; j++) tr.Dat(r, 3 + j, tenNgan[ncc[j]], TieuDeBang);
            tr.GopO(r, cTong, r, cTb, "Tổng cộng", TieuDeBang);
            tr.CaoDong[r] = 30;
            r++;
            Func<int, int, double?> tien = (i, so2) => { double? v = V(msTien(i), 0, so2); return v.HasValue ? v * 1000 : null; };
            Action<string, Func<int, double?>, string> dong2 = (ten, f, dd) =>
            {
                tr.GopO(r, 1, r, 2, ten, Goc.Voi(x => x.Dam = true));
                for (int j = 0; j < n; j++) Ghi(tr, r, 3 + j, f(ncc[j]), Goc, dd);
                r++;
            };
            Func<int, double?> nay = i => tien(i, s), ck = i => tien(i, s - 12);
            Func<Func<int, double?>, double?> tongF = f => Cong(ncc.Select(f).ToArray());
            int rDau = r;
            dong2("Tiền nước kỳ BC " + KyTen + " (đ)", nay, F0);
            dong2("Cùng kỳ " + thang + "/" + (nam - 1) + " (đ)", ck, F0);
            dong2("So với cùng kỳ (đ)", i => Tru(nay(i), ck(i)), F0);
            dong2("So với cùng kỳ (%)", i => Tang(nay(i), ck(i)), F2);
            double?[] tongBang2 = { tongF(nay), tongF(ck), Tru(tongF(nay), tongF(ck)), Tang(tongF(nay), tongF(ck)) };
            for (int k = 0; k < 4; k++)
            {
                tr.GopO(rDau + k, cTong, rDau + k, cTb, null, Goc);
                Ghi(tr, rDau + k, cTong, tongBang2[k], Goc.Voi(x => x.Dam = true), k == 3 ? F2 : F0);
            }
            r += 1;
            tr.Dat(r++, 1, "Ghi chú:", DongPhu);
            tr.Dat(r++, 1, "Giá mua trước thuế suy ra từ thành tiền gồm VAT 5% của Phụ lục 9; đơn giá mua nước của Cty AquaOne đã gồm VAT 5% và phí BVMT 10%.", DongPhu);
            tr.Dat(r++, 1, "Kỳ HĐ: kỳ hoá đơn (tháng sau tháng sản lượng). SL TB m3/ngày = tổng mua sỉ chia số ngày của tháng trước tháng sản lượng.", DongPhu);
            tr.Dat(r++, 1, "Thanh toán TB/tháng = LK tổng tiền thanh toán chia số tháng có mua.", DongPhu);
            return pl;
        }

        /// <summary>Phụ lục 10: hiệu quả sản xuất kinh doanh.</summary>
        public PhuLuc PL10()
        {
            TT.XSo so;
            var pl = Moi("PL10 Hieu qua SXKD", "Phụ lục 10. Hiệu quả sản xuất kinh doanh", out so);
            TT.XTrang tr = so.Them("PL10 Hieu qua");
            tr.Dat(1, 1, "Phụ lục 10. Hiệu quả sản xuất kinh doanh:", TenTrang);
            tr.Dat(2, 1, "* Hiệu quả sản xuất kinh doanh tháng " + thang, DongPhu);
            int r = GhiTieuDe(tr, 3, 1, new List<string[]>
            {
                T("TT"), T("Diễn giải"), T("KH năm (tỷ đồng)"),
                T("Thực hiện trong tháng", "Giá trị (đồng)"), T("Thực hiện trong tháng", "So KHtb tháng (%)"), T("Thực hiện trong tháng", "So tháng trước (±%)"),
                T("Lũy kế", "Giá trị (đồng)"), T("Lũy kế", "So KH năm (%)"), T("Lũy kế", "So cùng kỳ (± %)"), T("Ghi chú")
            });
            double[] rong = { 5, 30, 12, 18, 12, 12, 19, 11, 12, 12 };
            for (int i = 0; i < rong.Length; i++) tr.RongCot[i + 1] = rong[i];
            string[][] ds = { new[] { "TC7", "Tổng doanh thu (đồng)" }, new[] { "TC13", "Tổng chi phí (đồng)" }, new[] { "TC14", "Lợi nhuận trước thuế (đồng)" } };
            Func<double?, double?> nghin = v => v.HasValue ? v.Value * 1000 : (double?)null;
            for (int i = 0; i < ds.Length; i++)
            {
                string ma = ds[i][0];
                double? kh = Kh(ma, 0), th = V(ma, 0), truoc = V(ma, 0, s - 1), lk = Lk(ma, 0), lkCk = Lk(ma, 0, s - 12);
                tr.Dat(r, 1, (i + 1).ToString(), Goc.Voi(x => x.Ngang = "center"));
                tr.Dat(r, 2, ds[i][1], Goc);
                Ghi(tr, r, 3, kh.HasValue ? kh.Value / 1e6 : (double?)null, Goc, "#,##0.00;-#,##0.00;\"-\"");
                Ghi(tr, r, 4, nghin(th), Goc, F0);
                Ghi(tr, r, 5, kh > 0 ? DatThang(th, kh) : null, Goc, F2);
                Ghi(tr, r, 6, TangCoAm(th, truoc), Goc, "#,##0.00;-#,##0.00;\"-\"");
                Ghi(tr, r, 7, nghin(lk), Goc, F0);
                Ghi(tr, r, 8, Ti(lk, kh), Goc, F2);
                Ghi(tr, r, 9, Tang(lk, lkCk), Goc, F2);
                tr.Dat(r, 10, null, Goc);
                r++;
            }
            return pl;
        }

        static string Gon(double v) { return Math.Round(v, 1).ToString("#,##0.#", So.VN); }

        // ------------------------------------------------------------------ bảng đánh giá thi đua

        /// <summary>
        /// Bảng đánh giá kết quả thực hiện chỉ tiêu SXKD (toàn công ty và 6 đội), theo mẫu "DanhGia_ChiTieu_ToanCty_Va_CacDoi".
        /// Ô thực hiện, cùng kỳ (chữ xanh) lấy từ phần mềm; các cột %, so sánh, Đạt/Chưa đạt là công thức Excel như mẫu.
        /// </summary>
        public PhuLuc DanhGia()
        {
            TT.XSo so;
            var pl = Moi("01 Danh gia thuc hien chi tieu", "Bảng đánh giá kết quả thực hiện chỉ tiêu SXKD", out so);
            Array.Clear(soDat, 0, soDat.Length);
            Array.Clear(datTT, 0, datTT.Length);
            TT.XTrang tr = so.Them("DanhGia_ChiTieu_" + nam);
            var k = new TT.XKieu { Co = 11 };
            var kKhung = k.Voi(x => x.Khung = true);
            var kTieu = kKhung.Voi(x => { x.Dam = true; x.Ngang = "center"; x.XuongDong = true; x.Nen = "FFD9E1F2"; });
            var kXam = kKhung.Voi(x => { x.Dam = true; x.Ngang = "center"; x.Nen = "FFF2F2F2"; });
            double[] rong = { 6, 28, 9, 17, 15, 14, 14, 16, 14, 14, 15, 3, 14, 14 };
            for (int i = 0; i < rong.Length; i++) tr.RongCot[i + 1] = rong[i];
            tr.GopO(1, 1, 1, 11, "BẢNG ĐÁNH GIÁ KẾT QUẢ THỰC HIỆN CHỈ TIÊU SẢN XUẤT KINH DOANH NĂM " + nam, k.Voi(x => { x.Co = 14; x.Dam = true; x.Ngang = "center"; }));
            tr.GopO(2, 1, 2, 11, "(Toàn Công ty và các Đội trực thuộc - Theo Quyết định số 02/QĐ-CNHG ngày 16/01/2026)", k.Voi(x => { x.Nghieng = true; x.Ngang = "center"; x.Mau = "FF333333"; }));
            tr.CaoDong[1] = 26; tr.CaoDong[2] = 18; tr.CaoDong[3] = 22;
            tr.Dat(3, 2, "Tháng báo cáo:", k.Voi(x => { x.Dam = true; x.Ngang = "right"; }));
            tr.Dat(3, 3, (double)thang, kKhung.Voi(x => { x.Ngang = "center"; x.Mau = "FF0000FF"; x.Nen = "FFEFF6FF"; }));
            tr.GopO(3, 4, 3, 11, "Ghi chú: Số liệu Thực hiện & Cùng kỳ (chữ màu xanh) lấy từ phần mềm Báo cáo SXKD, sửa được. Các cột % Đạt KH, So với cùng kỳ và Đánh giá Đạt/Chưa đạt tự động tính. Riêng Tỷ lệ thất thoát là chỉ tiêu ngược (<= KH mới Đạt).",
                k.Voi(x => { x.Nghieng = true; x.Ngang = "left"; x.Mau = "FF333333"; x.XuongDong = true; }));
            tr.CaoDong[3] = 32;
            tr.Dat(4, 13, "Cùng kỳ Tháng", kXam);
            tr.Dat(4, 14, "Cùng kỳ Lũy kế", kXam);
            tr.Ngang = true;
            tr.Dat(4, 1, "Cùng kỳ chưa có số thì để 0 và cột so cùng kỳ ghi \"-\".", k.Voi(x => { x.Nghieng = true; x.Co = 10; x.Mau = "FF666666"; }));

            // số liệu: [đơn vị][chỉ tiêu] — 0 phát ra, 1 tiêu thụ, 2 thất thoát, 3 lắp đặt, 4 thay TLK, 5 thu hoá đơn, 6 doanh thu (1.000đ)
            // 1.1 tự sản xuất = phát ra - mua LD (không có mã riêng); 1.1, 1.2 là thành phần của phát ra nên không tính vào xét thi đua
            const int PR = 0, TSX = 1, MUA = 2, TTh = 3, TL = 4, THD = 7, DT = 8, NCT = 9, NTD = 7;
            string[] ma = { "SX1", "", "SX2", "KD1", "KD2", "KD5", "KD6", "TH6", "KD3" };
            string[] ten = { "Sản lượng nước phát ra", "Trong đó: Nước công ty sản xuất", "Trong đó: Mua nước liên doanh", "Sản lượng nước tiêu thụ", "Tỷ lệ thất thoát", "Lắp đặt thủy lượng kế", "Thay thủy lượng kế", "Tỷ lệ thu hóa đơn nước", "Doanh thu tiền nước" };
            string[] stt = { "1", "1.1", "1.2", "2", "3", "4", "5", "6", "7" };
            string[] dvt = { "m3", "m3", "m3", "m3", "%", "Cái", "Cái", "%", "1.000đ" };
            double[] chia = { 1, 1, 1, 1, 1, 1, 1, 1, 1000 };
            List<DonVi> doi = d.DonViDangDung.Take(6).ToList();
            int nDoi = doi.Count;
            var D = new double[nDoi + 1, NCT]; var Ev = new double[nDoi + 1, NCT]; var Hv = new double[nDoi + 1, NCT]; var Mv = new double[nDoi + 1, NCT]; var Nv = new double[nDoi + 1, NCT];
            for (int i = 0; i < nDoi; i++)
                for (int j = 0; j < NCT; j++)
                {
                    if (j == TSX) continue;
                    int dv = doi[i].Id;
                    double? kh = Kh(ma[j], dv);
                    if (!kh.HasValue && j == THD) kh = Kh(ma[j], 0);
                    D[i + 1, j] = (kh ?? 0) / chia[j];
                    Ev[i + 1, j] = (V(ma[j], dv) ?? 0) / chia[j];
                    Hv[i + 1, j] = (Lk(ma[j], dv) ?? 0) / chia[j];
                    Mv[i + 1, j] = (V(ma[j], dv, s - 12) ?? 0) / chia[j];
                    Nv[i + 1, j] = (Lk(ma[j], dv, s - 12) ?? 0) / chia[j];
                    if (j == MUA)
                    {
                        // cùng kỳ lũy kế mua liên doanh chỉ dùng khi năm trước có đủ số các tháng (thiếu tháng thì để trống, khỏi so sai)
                        int du = 0;
                        for (int q = s - 12 - (thang - 1); q <= s - 12; q++) if (V(ma[j], dv, q).HasValue) du++;
                        if (du < thang) Nv[i + 1, j] = 0;
                    }
                }
            foreach (var A in new[] { D, Ev, Hv, Mv, Nv })
                for (int i = 1; i <= nDoi; i++) A[i, TSX] = (A == Mv || A == Nv) && A[i, MUA] == 0 ? 0 : A[i, PR] - A[i, MUA];
            // khối toàn công ty: cộng các đội; tỷ lệ bình quân theo sản lượng / doanh thu như mẫu
            foreach (var A in new[] { D, Ev, Hv, Mv, Nv })
            {
                foreach (int j in new[] { PR, TSX, MUA, TTh, 5, 6, DT }) { double t = 0; for (int i = 1; i <= nDoi; i++) t += A[i, j]; A[0, j] = t; }
                if (A == D) continue;
                double tu = 0, tu2 = 0, tb = 0;
                for (int i = 1; i <= nDoi; i++) { tu += A[i, TTh] * A[i, TL]; tu2 += A[i, DT] * A[i, THD]; tb += A[i, THD]; }
                // tỷ lệ thất thoát toàn công ty = (phát ra - tiêu thụ) / phát ra, như trang nhập liệu (KD2)
                A[0, TL] = A[0, PR] != 0 ? (A[0, PR] - A[0, TTh]) / A[0, PR] * 100 : 0;
                A[0, THD] = A[0, DT] != 0 ? tu2 / A[0, DT] : (nDoi > 0 ? tb / nDoi : 0);
            }
            D[0, TL] = Kh("KD2", 0) ?? 0;
            D[0, THD] = Kh("TH6", 0) ?? 0;

            int[] dongDau = new int[nDoi + 1];
            for (int b = 0; b <= nDoi; b++) dongDau[b] = 5 + (NCT + 5) * b;
            string chuCai = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            for (int b = 0; b <= nDoi; b++)
            {
                int r0 = dongDau[b];
                string tenKhoi = b == 0 ? "A. TOÀN CÔNG TY" : chuCai[b] + ". ĐỘI CẤP NƯỚC SỐ " + (doi[b - 1].SoDoiThatThoat > 0 ? doi[b - 1].SoDoiThatThoat.ToString() : b.ToString());
                tr.GopO(r0, 1, r0, 11, tenKhoi, k.Voi(x => { x.Co = 12; x.Dam = true; x.Ngang = "left"; x.Mau = "FF1B365D"; }));
                tr.CaoDong[r0] = 24;
                int h1 = r0 + 1, h2 = r0 + 2;
                tr.GopO(h1, 1, h2, 1, "STT", kTieu);
                tr.GopO(h1, 2, h2, 2, "Chỉ tiêu", kTieu);
                tr.GopO(h1, 3, h2, 3, "ĐVT", kTieu);
                tr.GopO(h1, 4, h2, 4, "Kế hoạch năm\n" + nam + " (ĐK\nHawasuco)", kTieu);
                tr.GopO(h1, 5, h1, 7, null, kTieu);
                tr.CongThuc(h1, 5, "\"Tháng \"&$C$3&\"/" + nam + "\"", "Tháng " + thang + "/" + nam, kTieu);
                tr.GopO(h1, 8, h1, 10, "Lũy kế từ đầu năm", kTieu);
                tr.GopO(h1, 11, h2, 11, "Đánh giá\n(Lũy kế)", kTieu);
                string[] tieu2 = { "Thực hiện", "Đạt KHTB\ntháng (%)", "So với cùng\nkỳ (+-)%", "Thực hiện", "Đạt KH năm\n(%)", "So với cùng\nkỳ (+-)%" };
                for (int c = 0; c < 6; c++) tr.Dat(h2, 5 + c, tieu2[c], kTieu);
                tr.Dat(h2, 13, "CK Tháng", kXam);
                tr.Dat(h2, 14, "CK Lũy kế", kXam);
                tr.CaoDong[h1] = 22; tr.CaoDong[h2] = 28;
                int rg = r0 + 3;
                tr.Dat(rg, 1, "I", kXam);
                tr.Dat(rg, 2, "Chỉ tiêu sản xuất & Doanh thu", kXam.Voi(x => x.Ngang = "left"));
                for (int c = 3; c <= 11; c++) tr.Dat(rg, c, null, kXam);
                tr.CaoDong[rg] = 20;
                bool cty = b == 0;
                var kSo = kKhung.Voi(x => { x.Dam = cty; x.Ngang = "right"; });
                var kNhap = kSo.Voi(x => { if (!cty) x.Mau = "FF0000FF"; });
                for (int j = 0; j < NCT; j++)
                {
                    int r = r0 + 4 + j;
                    tr.CaoDong[r] = 21;
                    bool tl = j == TL || j == THD;
                    string ddSo = tl ? "#,##0.00" : "#,##0";
                    bool con = j == TSX || j == MUA;
                    tr.Dat(r, 1, stt[j], kKhung.Voi(x => { x.Dam = cty && !con; x.Ngang = "center"; x.Nghieng = con; }));
                    tr.Dat(r, 2, ten[j], kKhung.Voi(x => { x.Dam = cty && !con; x.Ngang = "left"; x.Nghieng = con; }));
                    tr.Dat(r, 3, dvt[j], kKhung.Voi(x => { x.Dam = cty; x.Ngang = "center"; }));
                    double dD = D[b, j], e = Ev[b, j], h = Hv[b, j], m = Mv[b, j], n = Nv[b, j];
                    string R = r.ToString();
                    if (cty)
                    {
                        // dòng toàn công ty: công thức cộng / bình quân các khối đội như mẫu
                        Func<string, int, string> cong = (cot, jj) => string.Join("+", dongDau.Skip(1).Select(x => cot + (x + 4 + jj)));
                        Func<string, string> tyLe = cot =>
                        {
                            if (j == TL) return "IFERROR((" + cot + (r0 + 4 + PR) + "-" + cot + (r0 + 4 + TTh) + ")/" + cot + (r0 + 4 + PR) + "*100,0)";
                            return "IFERROR((" + string.Join("+", dongDau.Skip(1).Select(x => "(" + cot + (x + 4 + DT) + "*" + cot + (x + 4 + THD) + ")")) + ")/" + cot + (r0 + 4 + DT) + ",AVERAGE(" + string.Join(",", dongDau.Skip(1).Select(x => cot + (x + 4 + THD))) + "))";
                        };
                        if (tl) tr.Dat(r, 4, dD, kSo.Voi(x => x.DinhDang = "0.0"));
                        else tr.CongThuc(r, 4, cong("D", j), dD, kSo.Voi(x => x.DinhDang = ddSo));
                        tr.CongThuc(r, 5, tl ? tyLe("E") : cong("E", j), e, kSo.Voi(x => x.DinhDang = ddSo));
                        tr.CongThuc(r, 8, tl ? tyLe("H") : cong("H", j), h, kSo.Voi(x => x.DinhDang = ddSo));
                        tr.CongThuc(r, 13, tl ? tyLe("M") : cong("M", j), m, kSo.Voi(x => x.DinhDang = ddSo));
                        tr.CongThuc(r, 14, tl ? tyLe("N") : cong("N", j), n, kSo.Voi(x => x.DinhDang = ddSo));
                    }
                    else if (j == TSX)
                    {
                        // tự sản xuất = phát ra - mua liên doanh (công thức trong Excel)
                        var kTinh = kSo.Voi(x => x.DinhDang = ddSo);
                        foreach (var cv in new[] { Tuple.Create(4, dD), Tuple.Create(5, e), Tuple.Create(8, h), Tuple.Create(13, m), Tuple.Create(14, n) })
                        {
                            string cc = "ABCDEFGHIJKLMN".Substring(cv.Item1 - 1, 1);
                            bool ck = cv.Item1 >= 13;   // cùng kỳ chưa có số mua liên doanh thì không tách được
                            tr.CongThuc(r, cv.Item1, ck ? "IF(" + cc + (r + 1) + "=0,0," + cc + (r - 1) + "-" + cc + (r + 1) + ")" : cc + (r - 1) + "-" + cc + (r + 1), cv.Item2, kTinh);
                        }
                    }
                    else
                    {
                        tr.Dat(r, 4, dD, kSo.Voi(x => x.DinhDang = tl ? "0.0" : "#,##0"));
                        tr.Dat(r, 5, e, kNhap.Voi(x => x.DinhDang = ddSo));
                        tr.Dat(r, 8, h, kNhap.Voi(x => x.DinhDang = ddSo));
                        tr.Dat(r, 13, m, kNhap.Voi(x => x.DinhDang = ddSo));
                        tr.Dat(r, 14, n, kNhap.Voi(x => x.DinhDang = ddSo));
                    }
                    double f, g, i2, jv;
                    string ff, fg, fi, fj, fk;
                    bool dat;
                    if (j == TL)
                    {
                        f = e != 0 ? dD / e * 100 : 0; ff = "IFERROR((D" + R + "/E" + R + ")*100, 0)";
                        g = e == 0 || m == 0 ? 0 : e - m; fg = "IF(OR(E" + R + "=0,M" + R + "=0), 0, E" + R + "-M" + R + ")";
                        i2 = h == 0 || dD == 0 ? 0 : (h <= dD ? dD / h * 100 : (2 - h / dD) * 100); fi = "IFERROR(IF(H" + R + "<=D" + R + ",(D" + R + "/H" + R + ")*100,(2-H" + R + "/D" + R + ")*100),0)";
                        jv = n == 0 ? 0 : h - n; fj = "IF(N" + R + "=0, 0, H" + R + "-N" + R + ")";
                        dat = h <= dD; fk = "IF(H" + R + "<=D" + R + ",\"Đạt\",\"Chưa đạt\")";
                    }
                    else if (j == THD)
                    {
                        f = dD != 0 ? e / dD * 100 : 0; ff = "IFERROR((E" + R + "/D" + R + ")*100, 0)";
                        g = e == 0 || m == 0 ? 0 : e - m; fg = "IF(OR(E" + R + "=0,M" + R + "=0), 0, E" + R + "-M" + R + ")";
                        i2 = dD != 0 ? h / dD * 100 : 0; fi = "IFERROR((H" + R + "/D" + R + ")*100, 0)";
                        jv = n == 0 ? 0 : h - n; fj = "IF(N" + R + "=0, 0, H" + R + "-N" + R + ")";
                        dat = h >= dD; fk = "IF(H" + R + ">=D" + R + ",\"Đạt\",\"Chưa đạt\")";
                    }
                    else
                    {
                        f = dD != 0 ? e / (dD / 12) * 100 : 0; ff = "IFERROR((E" + R + "/(D" + R + "/12))*100, 0)";
                        g = m != 0 ? (e - m) / m * 100 : 0; fg = "IFERROR(((E" + R + "-M" + R + ")/M" + R + ")*100, 0)";
                        i2 = dD != 0 ? h / dD * 100 : 0; fi = "IFERROR((H" + R + "/D" + R + ")*100, 0)";
                        jv = n != 0 ? (h - n) / n * 100 : 0; fj = "IFERROR(((H" + R + "-N" + R + ")/N" + R + ")*100, 0)";
                        dat = h >= dD; fk = "IF(H" + R + ">=D" + R + ",\"Đạt\",\"Chưa đạt\")";
                    }
                    if (j == MUA)
                    {
                        // mua nước qua đồng hồ tổng: kế hoạch là mức tối đa (ghi chú QĐ 02) — không vượt KH là Đạt
                        dat = h <= dD; fk = "IF(H" + R + "<=D" + R + ",\"Đạt\",\"Chưa đạt\")";
                    }
                    var kPt = kSo.Voi(x => x.DinhDang = "#,##0.00");
                    var kSs = kSo.Voi(x => x.DinhDang = "#,##0.00;(#,##0.00);\"-\"");
                    tr.CongThuc(r, 6, ff, f, kPt);
                    tr.CongThuc(r, 7, fg, g, kSs);
                    tr.CongThuc(r, 9, fi, i2, kPt);
                    tr.CongThuc(r, 10, fj, jv, kSs);
                    tr.CongThuc(r, 11, fk, dat ? "Đạt" : "Chưa đạt", kKhung.Voi(x => { x.Dam = true; x.Ngang = "center"; x.Mau = dat ? "FF375623" : "FFC00000"; }));
                    if (dat && !con) soDat[b]++;
                    if (j == TL) datTT[b] = dat;
                }
                int rt = r0 + 4 + NCT;
                tr.CaoDong[rt] = 22;
                tr.GopO(rt, 1, rt, 3, "Tổng hợp xét thi đua:", kXam);
                string kTu = "K" + (r0 + 4 + TTh), kDen = "K" + (r0 + 3 + NCT), kTT = "K" + (r0 + 4 + TL), kPR = "K" + (r0 + 4 + PR);
                string demDat = "(COUNTIF(" + kPR + ",\"Đạt\")+COUNTIF(" + kTu + ":" + kDen + ",\"Đạt\"))";
                tr.GopO(rt, 4, rt, 10, null, kXam.Voi(x => x.Ngang = "left"));
                tr.CongThuc(rt, 4, "\"Số chỉ tiêu đạt: \"&" + demDat + "&\"/" + NTD + " chỉ tiêu (Thất thoát: \"&IF(" + kTT + "=\"Đạt\",\"Đạt <= KH\",\"Vượt KH\")&\")\"",
                    "Số chỉ tiêu đạt: " + soDat[b] + "/" + NTD + " chỉ tiêu (Thất thoát: " + (datTT[b] ? "Đạt <= KH" : "Vượt KH") + ")", kXam.Voi(x => x.Ngang = "left"));
                tr.CongThuc(rt, 11, demDat + "&\"/" + NTD + " đạt\"", soDat[b] + "/" + NTD + " đạt", kXam);
            }
            return pl;
        }

        readonly int[] soDat = new int[16];
        readonly bool[] datTT = new bool[16];

        /// <summary>Tăng giảm % so với kỳ trước, kể cả khi số kỳ trước âm (lấy theo trị tuyệt đối).</summary>
        static double? TangCoAm(double? a, double? b)
        {
            if (!a.HasValue || !b.HasValue || Math.Abs(b.Value) < 1e-9) return null;
            return (a.Value - b.Value) / Math.Abs(b.Value) * 100;
        }

        // ------------------------------------------------------------------ ghi file

        /// <summary>Ghi cả bộ vào thư mục [dir], mỗi phụ lục một file; trả về danh sách file đã ghi.</summary>
        public List<string> GhiThuMuc(string dir)
        {
            Directory.CreateDirectory(dir);
            var ra = new List<string>();
            foreach (PhuLuc pl in TaoCaBo())
            {
                foreach (TT.XTrang t in pl.So.Trang) { t.Ngang = true; }
                string f = Path.Combine(dir, pl.TenFile + ".xlsx");
                pl.So.Luu(f);
                ra.Add(f);
            }
            return ra;
        }
    }
}
