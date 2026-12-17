using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using XSo = ThatThoatNuoc.XSo;
using XTrang = ThatThoatNuoc.XTrang;
using XKieu = ThatThoatNuoc.XKieu;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Xuất báo cáo ra file Excel (.xlsx) — không cần cài Excel. Cột so sánh ghi bằng công thức Excel
    /// nên sửa số trong file vẫn tự tính lại.
    /// </summary>
    public static class XuatExcel
    {
        static readonly XKieu CongTy = new XKieu { Co = 12, Ngang = "center" };
        static readonly XKieu CongTyDam = new XKieu { Co = 12, Ngang = "center", Dam = true };
        static readonly XKieu TieuDe = new XKieu { Co = 15, Ngang = "center", Dam = true };
        static readonly XKieu Phu = new XKieu { Co = 12, Ngang = "center", Nghieng = true };
        static readonly XKieu DauCot = new XKieu { Co = 11, Ngang = "center", Dam = true, Khung = true, XuongDong = true, Nen = "FFDCE6F1" };
        static readonly XKieu OMa = new XKieu { Co = 11, Ngang = "center", Khung = true };
        static readonly XKieu OTen = new XKieu { Co = 11, Khung = true, XuongDong = true };
        static readonly XKieu ODvt = new XKieu { Co = 11, Ngang = "center", Khung = true };
        static readonly XKieu OSo = new XKieu { Co = 11, Khung = true, Ngang = "right" };

        // ------------------------------------------------------------------ dựng trang từ bảng

        static string DinhDang(ChiTieu ct, bool soSanh)
        {
            int le = soSanh ? Math.Max(2, ct.SoLe) : ct.SoLe;
            string f = le <= 0 ? "#,##0" : "#,##0." + new string('0', le);
            return soSanh && ct.SoChenhLech ? "+" + f + ";-" + f + ";0" : f;
        }

        /// <summary>Ghi 1 bảng thành 1 trang Excel; trả dòng kế tiếp sau bảng.</summary>
        public static int GhiTrang(XTrang s, PhienLam p, Bang b, KyBaoCao kyKy)
        {
            int n = 3 + b.Cot.Count;
            s.RongCot[1] = 7;
            s.RongCot[2] = 42;
            s.RongCot[3] = 11;
            for (int c = 0; c < b.Cot.Count; c++) s.RongCot[4 + c] = b.Cot[c].SoSanh ? 11 : 15;
            s.Ngang = true;
            CaiDat cd = p.Dl.CaiDat;
            int giua = Math.Max(1, n / 2);
            s.GopO(1, 1, 1, 3, cd.TenCongTy1, CongTy);
            s.GopO(2, 1, 2, 3, cd.TenCongTy2, CongTyDam);
            s.GopO(1, 4, 1, n, "CỘNG HOÀ XÃ HỘI CHỦ NGHĨA VIỆT NAM", CongTyDam);
            s.GopO(2, 4, 2, n, "Độc lập - Tự do - Hạnh phúc", CongTyDam);
            s.GopO(4, 1, 4, n, b.TieuDe, TieuDe);
            s.CaoDong[4] = 24;
            int r = 5;
            if (!string.IsNullOrEmpty(b.TieuDePhu)) { s.GopO(r, 1, r, n, b.TieuDePhu, Phu); r++; }
            r++;
            s.Dat(r, 1, "Mã", DauCot);
            s.Dat(r, 2, "Chỉ tiêu", DauCot);
            s.Dat(r, 3, "ĐVT", DauCot);
            for (int c = 0; c < b.Cot.Count; c++) s.Dat(r, 4 + c, b.Cot[c].TieuDe, DauCot);
            s.CaoDong[r] = 45;
            s.LapTu = s.LapDen = r;
            s.CoDinhDong = r;
            s.CoDinhCot = 3;
            r++;
            foreach (DongBang d in b.Dong)
            {
                ChiTieu ct = d.Ct;
                bool dam = ct.LaNhom;
                s.Dat(r, 1, ct.Ma, OMa.Voi(k => k.Dam = dam));
                s.Dat(r, 2, ct.Ten, OTen.Voi(k => { k.Dam = dam; k.Nghieng = ct.Cap > 0; k.Le = ct.Cap > 0 ? 2 : 0; if (dam) k.Nen = "FFEEF3F9"; }));
                s.Dat(r, 3, ct.Dvt, ODvt.Voi(k => { if (dam) k.Nen = "FFEEF3F9"; }));
                for (int c = 0; c < b.Cot.Count; c++)
                {
                    CotBang cot = b.Cot[c];
                    XKieu k0 = OSo.Voi(k => { k.DinhDang = ct.LaNhom ? null : DinhDang(ct, cot.SoSanh); k.Dam = cot.Dam; if (dam) k.Nen = "FFEEF3F9"; });
                    double? v = d.GiaTri[c];
                    if (ct.LaNhom) { s.Dat(r, 4 + c, null, k0); continue; }
                    if (cot.SoSanh && cot.SoSanhA >= 0 && cot.SoSanhB >= 0)
                    {
                        string a = XTrang.O(r, 4 + cot.SoSanhA), bb = XTrang.O(r, 4 + cot.SoSanhB);
                        string f = ct.SoChenhLech
                            ? "IF(AND(ISNUMBER(" + a + "),ISNUMBER(" + bb + "))," + a + "-" + bb + ",\"\")"
                            : "IF(AND(ISNUMBER(" + a + "),ISNUMBER(" + bb + ")),IF(" + bb + "=0,\"\"," + a + "/" + bb + "*100),\"\")";
                        s.CongThuc(r, 4 + c, f, v.HasValue ? (object)v.Value : "", k0);
                    }
                    else s.Dat(r, 4 + c, v.HasValue ? (object)Math.Round(v.Value, Math.Max(ct.SoLe, 2) + 2) : null, k0);
                }
                r++;
            }
            r++;
            s.GopO(r, 1, r, n, "Ghi chú: cột so sánh là tỷ lệ % (100 = bằng) với chỉ tiêu số lượng; là chênh lệch (±) với chỉ tiêu tỷ lệ, định mức, giá.", new XKieu { Co = 10, Nghieng = true });
            r += 2;
            if (kyKy != null)
            {
                if (!string.IsNullOrWhiteSpace(kyKy.GhiChu))
                {
                    s.GopO(r, 1, r, n, "Giải trình: " + kyKy.GhiChu, new XKieu { Co = 11, XuongDong = true, Doc = "top" });
                    s.CaoDong[r] = 18 * Math.Max(1, kyKy.GhiChu.Length / 120 + 1);
                    r += 2;
                }
                DateTime ngay = kyKy.NgayLap ?? DateTime.Today;
                s.GopO(r, giua + 1, r, n, cd.DiaDanh + ", ngày " + ngay.Day + " tháng " + ngay.Month + " năm " + ngay.Year, new XKieu { Co = 12, Ngang = "center", Nghieng = true });
                r++;
                int[][] vung = { new[] { 1, Math.Max(2, giua / 2) }, new[] { Math.Max(3, giua / 2 + 1), giua }, new[] { giua + 1, n } };
                for (int i = 0; i < 3; i++)
                {
                    NguoiKy k = kyKy.Ky[i];
                    int c1 = vung[i][0], c2 = Math.Max(vung[i][0], vung[i][1]);
                    s.GopO(r, c1, r, c2, k.Dong1, CongTyDam);
                    s.GopO(r + 1, c1, r + 1, c2, k.Dong2, CongTyDam);
                    s.GopO(r + 5, c1, r + 5, c2, k.Ten, CongTyDam);
                }
                r += 6;
            }
            return r;
        }

        // ------------------------------------------------------------------ lưu file

        static void Luu(IWin32Window owner, PhienLam p, XSo so, string tenFile)
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "Excel (*.xlsx)|*.xlsx";
                dlg.FileName = XSo.TenTrangHopLe(tenFile).Replace("/", "-") + ".xlsx";
                string dir = p.Dl.CaiDat.ThuMucXuat;
                dlg.InitialDirectory = !string.IsNullOrEmpty(dir) && Directory.Exists(dir) ? dir : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (dlg.ShowDialog(owner) != DialogResult.OK) return;
                try
                {
                    so.Luu(dlg.FileName);
                }
                catch (IOException ex)
                {
                    Ui.Error(owner, "Không ghi được file (có thể file đang mở trong Excel):\n" + ex.Message);
                    return;
                }
                p.Dl.CaiDat.ThuMucXuat = Path.GetDirectoryName(dlg.FileName);
                try { p.Kho.Luu(); } catch (Exception) { }
                if (Ui.Confirm(owner, "Đã xuất:\n" + dlg.FileName + "\n\nMở file ngay?")) Ui.OpenFile(owner, dlg.FileName);
            }
        }

        public static XSo SoBaoCaoThang(PhienLam p, KyBaoCao k)
        {
            var so = new XSo();
            GhiTrang(so.Them("Tháng " + k.Thang + "-" + k.Nam), p, Bang.BaoCaoThang(p, k, 0), k);
            GhiTrang(so.Them("Theo đơn vị T" + k.Thang), p, Bang.TheoDonVi(p, KyGop.Thang(k.Nam, k.Thang)), null);
            GhiTrang(so.Them("Lũy kế đơn vị 1-" + k.Thang), p, Bang.TheoDonVi(p, KyGop.LuyKe(k.Nam, k.Thang)), null);
            return so;
        }

        public static void XuatBaoCaoThang(IWin32Window owner, PhienLam p, KyBaoCao k)
        {
            Luu(owner, p, SoBaoCaoThang(p, k), "BC SXKD thang " + k.Thang + "-" + k.Nam);
        }

        /// <summary>Bộ phụ lục tháng theo mẫu Công ty: chọn thư mục, ghi mỗi phụ lục một file vào thư mục con.</summary>
        public static void XuatBoPhuLuc(IWin32Window owner, PhienLam p, KyBaoCao k)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Chọn thư mục để lưu bộ phụ lục tháng " + k.Thang + "/" + k.Nam + " (phần mềm tạo thư mục con).";
                string dir = p.Dl.CaiDat.ThuMucXuat;
                dlg.SelectedPath = !string.IsNullOrEmpty(dir) && Directory.Exists(dir) ? dir : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (dlg.ShowDialog(owner) != DialogResult.OK) return;
                string ra = Path.Combine(dlg.SelectedPath, "Bao cao SXKD T" + k.Thang + "-" + k.Nam);
                List<string> files;
                try
                {
                    files = new MauPhuLuc(p.Bt, k.Nam, k.Thang).GhiThuMuc(ra);
                }
                catch (IOException ex)
                {
                    Ui.Error(owner, "Không ghi được file (có thể file đang mở trong Excel):\n" + ex.Message);
                    return;
                }
                p.Dl.CaiDat.ThuMucXuat = dlg.SelectedPath;
                try { p.Kho.Luu(); } catch (Exception) { }
                if (Ui.Confirm(owner, "Đã xuất " + files.Count + " file vào:\n" + ra + "\n\nMở thư mục ngay?")) Ui.OpenFile(owner, ra);
            }
        }

        /// <summary>Báo cáo thực hiện kế hoạch tháng (toàn công ty hoặc 1 đơn vị), kèm người ký.</summary>
        public static XSo SoKeHoachThang(PhienLam p, KyBaoCao k, int dv)
        {
            var so = new XSo();
            GhiTrang(so.Them("KH thang " + k.Thang + "-" + k.Nam), p, Bang.KeHoachThang(p, k, dv), k);
            return so;
        }

        public static string TenFileKeHoachThang(PhienLam p, KyBaoCao k, int dv)
        {
            return "Bao cao ke hoach thang " + k.Thang + "-" + k.Nam + (dv == 0 ? "" : " " + p.Dl.TenDonVi(dv));
        }

        public static void XuatKeHoachThang(IWin32Window owner, PhienLam p, KyBaoCao k, int dv)
        {
            Luu(owner, p, SoKeHoachThang(p, k, dv), TenFileKeHoachThang(p, k, dv));
        }

        /// <summary>Lưu một sổ đã dựng (dùng từ cửa sổ xem trước).</summary>
        public static void LuuSo(IWin32Window owner, PhienLam p, XSo so, string tenFile)
        {
            Luu(owner, p, so, tenFile);
        }

        public static XSo SoBang(PhienLam p, Bang b)
        {
            var so = new XSo();
            GhiTrang(so.Them("Tổng hợp"), p, b, null);
            return so;
        }

        public static void XuatBang(IWin32Window owner, PhienLam p, Bang b, string tenFile)
        {
            Luu(owner, p, SoBang(p, b), tenFile);
        }

        public static XSo SoKeHoach(PhienLam p, int nam)
        {
            var so = new XSo();
            GhiTrang(so.Them("Kế hoạch " + nam), p, Bang.KeHoach(p, nam), null);
            return so;
        }

        public static void XuatKeHoach(IWin32Window owner, PhienLam p, int nam)
        {
            Luu(owner, p, SoKeHoach(p, nam), "Ke hoach SXKD nam " + nam);
        }

        /// <summary>Sổ cả năm: kế hoạch, từng tháng, 12 tháng toàn công ty và từng đơn vị, từng quý, cả năm.</summary>
        public static XSo SoCaNam(PhienLam p, int nam)
        {
            var so = new XSo();
            GhiTrang(so.Them("Kế hoạch " + nam), p, Bang.KeHoach(p, nam), null);
            GhiTrang(so.Them("12 tháng toàn công ty"), p, Bang.TheoThang(p, nam, 0), null);
            foreach (DonVi d in p.Dl.DonViDangDung) GhiTrang(so.Them("12 tháng " + d.TenHien), p, Bang.TheoThang(p, nam, d.Id), null);
            foreach (KyBaoCao k in p.Dl.Ky.Where(x => x.Nam == nam)) GhiTrang(so.Them("Tháng " + k.Thang + "-" + nam), p, Bang.BaoCaoThang(p, k, 0), k);
            KyBaoCao cuoi = p.Dl.Ky.LastOrDefault(x => x.Nam == nam);
            int tMax = cuoi == null ? 0 : cuoi.Thang;
            for (int q = 1; q <= 4 && q * 3 - 2 <= tMax; q++) GhiTrang(so.Them("Quý " + So.LaMa(q) + "-" + nam), p, Bang.TheoDonVi(p, KyGop.Quy(nam, q)), null);
            if (tMax > 0) GhiTrang(so.Them("Lũy kế 1-" + tMax + "-" + nam), p, Bang.TheoDonVi(p, KyGop.LuyKe(nam, tMax)), null);
            return so;
        }

        public static void XuatSoCaNam(IWin32Window owner, PhienLam p, int nam)
        {
            Luu(owner, p, SoCaNam(p, nam), "So SXKD ca nam " + nam);
        }

        public static XSo SoKy(PhienLam p, KyGop k)
        {
            var so = new XSo();
            GhiTrang(so.Them(k.Ten), p, Bang.TheoDonVi(p, k), null);
            return so;
        }

        public static void XuatKy(IWin32Window owner, PhienLam p, KyGop k)
        {
            Luu(owner, p, SoKy(p, k), "Tong hop SXKD " + k.Ten);
        }
    }
}
