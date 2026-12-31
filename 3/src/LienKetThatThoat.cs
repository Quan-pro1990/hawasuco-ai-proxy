using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Đọc số liệu của phần mềm Quản lý thất thoát nước (file thatthoat.xml) để chỉ tiêu SXKD khỏi nhập lại:
    /// sản lượng phát ra, chuẩn thu, tỷ lệ thất thoát của từng đội / toàn công ty, sản lượng khai thác đồng hồ cấp 1.
    /// Phần mềm thất thoát tính ra sao thì ở đây lấy đúng như vậy (dùng chính bộ tính của phần mềm đó).
    /// </summary>
    public class LienKetThatThoat
    {
        readonly Func<string> duongDanCaiDat;
        string fileDangDung;
        DateTime lucSua;
        TT.DuLieu dl;
        TT.BoTinh bt;
        TT.TinhCap1 tc1;
        public string Loi { get; private set; }

        public LienKetThatThoat(Func<string> duongDanCaiDat)
        {
            this.duongDanCaiDat = duongDanCaiDat;
        }

        /// <summary>Các chỗ tìm file thatthoat.xml khi Cài đặt để trống.</summary>
        public static IEnumerable<string> CacChoTim()
        {
            string exe = AppDomain.CurrentDomain.BaseDirectory;
            yield return Path.Combine(exe, "DuLieu", TT.KhoDuLieu.TenFile);
            string cha = Path.GetDirectoryName(exe.TrimEnd('\\', '/'));
            if (!string.IsNullOrEmpty(cha))
            {
                yield return Path.Combine(cha, "ThatThoatNuoc", "DuLieu", TT.KhoDuLieu.TenFile);
                yield return Path.Combine(cha, "DuLieu", TT.KhoDuLieu.TenFile);
                // thư mục bên cạnh có ThatThoatNuoc.exe (vd 2\ và 3\ trong cùng một thư mục)
                string[] ben;
                try { ben = Directory.GetDirectories(cha); }
                catch (Exception) { ben = new string[0]; }
                foreach (string b in ben.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                    if (File.Exists(Path.Combine(b, "ThatThoatNuoc.exe")))
                        yield return Path.Combine(b, "DuLieu", TT.KhoDuLieu.TenFile);
            }
            yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ThatThoatNuoc", "DuLieu", TT.KhoDuLieu.TenFile);
        }

        public string TimFile()
        {
            string p = duongDanCaiDat();
            if (!string.IsNullOrWhiteSpace(p)) return File.Exists(p) ? p : null;
            return CacChoTim().FirstOrDefault(File.Exists);
        }

        /// <summary>File đang dùng (null = chưa tìm thấy).</summary>
        public string FileDangDung { get { NapNeuCan(); return dl != null ? fileDangDung : null; } }

        public bool CoDuLieu { get { NapNeuCan(); return dl != null; } }

        /// <summary>Đọc lại file khi phần mềm thất thoát vừa lưu (so thời gian sửa file).</summary>
        public bool NapNeuCan()
        {
            string p = TimFile();
            if (p == null)
            {
                bool coTruoc = dl != null;
                dl = null;
                fileDangDung = null;
                Loi = string.IsNullOrWhiteSpace(duongDanCaiDat()) ? "Chưa tìm thấy dữ liệu phần mềm thất thoát nước (thatthoat.xml)" : "Không có file " + duongDanCaiDat();
                return coTruoc;
            }
            DateTime t;
            try { t = File.GetLastWriteTimeUtc(p); }
            catch (Exception) { return false; }
            if (dl != null && p == fileDangDung && t == lucSua) return false;
            try
            {
                dl = TT.KhoDuLieu.DocFile(p);
                bt = new TT.BoTinh(dl);
                tc1 = new TT.TinhCap1(dl.Cap1);
                fileDangDung = p;
                lucSua = t;
                Loi = null;
            }
            catch (Exception ex)
            {
                dl = null;
                Loi = "Không đọc được " + p + ": " + ex.Message;
            }
            return true;
        }

        public string MoTa()
        {
            NapNeuCan();
            if (dl == null) return Loi ?? "Chưa nối";
            var cuoi = dl.ThangCuoi;
            return fileDangDung + (cuoi != null ? "  (có " + dl.Thang.Count + " tháng, mới nhất " + cuoi.Ten + ")" : "  (chưa có tháng nào)");
        }

        // ------------------------------------------------------------------ một tháng

        TT.Muc TimMuc(TT.ThangBaoCao t, DonVi dv)
        {
            if (dv == null) return t.Muc.FirstOrDefault(m => m.VaiTro == TT.VaiTro.ToanCongTy);
            if (dv.SoDoiThatThoat <= 0) return null;
            return t.Muc.FirstOrDefault(m => m.VaiTro == TT.VaiTro.Doi && TT.Cap1Ops.SoDoi(m.TenMotDong) == dv.SoDoiThatThoat);
        }

        TT.KetQua KetQua(int soThu, DonVi dv)
        {
            NapNeuCan();
            if (dl == null) return null;
            TT.ThangBaoCao t = dl.TimThang(soThu);
            if (t == null) return null;
            TT.Muc m = TimMuc(t, dv);
            if (m == null) return null;
            return bt.Tinh(t)[m.Id];
        }

        double? KhaiThac(int soThu, DonVi dv, NguonThatThoat nguon, bool luyKe)
        {
            NapNeuCan();
            if (dl == null) return null;
            TT.KyCap1 k = dl.Cap1.TimKy(soThu);
            if (k == null) return null;
            Func<TT.DongHoCap1, bool> loc = TT.TinhCap1.TatCa;
            if (dv != null)
            {
                if (dv.SoDoiThatThoat <= 0) return null;
                TT.DoiCap1 doi = dl.Cap1.Doi.FirstOrDefault(x => TT.Cap1Ops.SoDoi(x.Ten) == dv.SoDoiThatThoat);
                if (doi == null) return null;
                loc = tc1.CuaDoi(doi.Id);
            }
            if (nguon == NguonThatThoat.KhaiThacGieng) { var l0 = loc; loc = x => l0(x) && x.Nguon == TT.NguonNuoc.Gieng; }
            if (nguon == NguonThatThoat.KhaiThacMat) { var l0 = loc; loc = x => l0(x) && x.Nguon == TT.NguonNuoc.NuocMat; }
            TT.TongCap1 tong = tc1.Tong(k, loc);
            if (!luyKe && tong.SoChuaNhap == tong.SoDongHo) return null;   // chưa có đồng hồ / chưa nhập chỉ số nào
            if (luyKe && tong.SoDongHo == 0 && tong.LuyKe == 0) return null;
            return luyKe ? tong.LuyKe : tong.SanLuong;
        }

        /// <summary>Số của tháng. dv = null là toàn công ty.</summary>
        public double? Lay(NguonThatThoat nguon, int soThu, DonVi dv)
        {
            switch (nguon)
            {
                case NguonThatThoat.KhaiThac:
                case NguonThatThoat.KhaiThacGieng:
                case NguonThatThoat.KhaiThacMat:
                    return KhaiThac(soThu, dv, nguon, false);
            }
            TT.KetQua r = KetQua(soThu, dv);
            if (r == null) return null;
            switch (nguon)
            {
                case NguonThatThoat.PhatRa: return r.PhatRa;
                case NguonThatThoat.ChuanThu: return r.ChuanThu;
                default: return r.TyLe;
            }
        }

        /// <summary>
        /// Gộp từ tháng [tu] đến tháng [den]. Nếu là lũy kế từ đầu năm thì lấy đúng số lũy kế của phần mềm thất thoát
        /// (đã tính cả số "lũy kế các tháng trước" nhập tay); khoảng khác thì cộng từng tháng.
        /// </summary>
        public double? Gop(NguonThatThoat nguon, int tu, int den, DonVi dv)
        {
            bool tuDauNam = KyBaoCao.ThangCua(tu) == 1 && KyBaoCao.NamCua(tu) == KyBaoCao.NamCua(den);
            if (nguon == NguonThatThoat.KhaiThac || nguon == NguonThatThoat.KhaiThacGieng || nguon == NguonThatThoat.KhaiThacMat)
            {
                if (tuDauNam) return KhaiThac(den, dv, nguon, true);
                return CongThang(tu, den, so => KhaiThac(so, dv, nguon, false));
            }
            if (tuDauNam)
            {
                TT.KetQua r = KetQua(den, dv);
                if (r == null) return null;
                switch (nguon)
                {
                    case NguonThatThoat.PhatRa: return r.LkPhatRa;
                    case NguonThatThoat.ChuanThu: return r.LkChuanThu;
                    default: return r.LkTyLe;
                }
            }
            double? pr = CongThang(tu, den, so => { var r = KetQua(so, dv); return r == null ? null : r.PhatRa; });
            double? ct = CongThang(tu, den, so => { var r = KetQua(so, dv); return r == null ? null : r.ChuanThu; });
            if (nguon == NguonThatThoat.PhatRa) return pr;
            if (nguon == NguonThatThoat.ChuanThu) return ct;
            if (!pr.HasValue || !ct.HasValue || pr.Value == 0) return null;
            return (pr.Value - ct.Value) / pr.Value * 100;
        }

        static double? CongThang(int tu, int den, Func<int, double?> lay)
        {
            double s = 0;
            bool co = false;
            for (int so = tu; so <= den; so++)
            {
                double? v = lay(so);
                if (v.HasValue) { s += v.Value; co = true; }
            }
            return co ? s : (double?)null;
        }

        /// <summary>Kế hoạch năm của phần mềm thất thoát (phát ra, chuẩn thu, tỷ lệ) để gợi ý khi lập kế hoạch SXKD.</summary>
        public double? KeHoach(NguonThatThoat nguon, int nam, DonVi dv)
        {
            NapNeuCan();
            if (dl == null) return null;
            TT.ThangBaoCao t = dl.Thang.LastOrDefault(x => x.Nam == nam) ?? dl.ThangCuoi;
            if (t == null) return null;
            TT.Muc m = TimMuc(t, dv);
            if (m == null) return null;
            switch (nguon)
            {
                case NguonThatThoat.PhatRa: return dl.LayKeHoach(nam, m.Id, TT.LoaiChiTieu.PhatRa);
                case NguonThatThoat.ChuanThu: return dl.LayKeHoach(nam, m.Id, TT.LoaiChiTieu.ChuanThu);
                case NguonThatThoat.TyLe: return dl.LayKeHoach(nam, m.Id, TT.LoaiChiTieu.TyLe);
            }
            return null;
        }

        /// <summary>Các tháng phần mềm thất thoát đang có (số thứ tháng).</summary>
        public List<int> CacThang()
        {
            NapNeuCan();
            if (dl == null) return new List<int>();
            return dl.Thang.Select(t => t.SoThu).Union(dl.Cap1.Ky.Select(k => k.SoThu)).Distinct().OrderBy(x => x).ToList();
        }

        public static string TenNguon(NguonThatThoat n)
        {
            switch (n)
            {
                case NguonThatThoat.PhatRa: return "Sản lượng phát ra";
                case NguonThatThoat.ChuanThu: return "Sản lượng chuẩn thu";
                case NguonThatThoat.TyLe: return "Tỷ lệ thất thoát (%)";
                case NguonThatThoat.KhaiThac: return "Khai thác đồng hồ cấp 1 (tổng)";
                case NguonThatThoat.KhaiThacGieng: return "Khai thác cấp 1: nước giếng";
                default: return "Khai thác cấp 1: nước mặt";
            }
        }
    }
}
