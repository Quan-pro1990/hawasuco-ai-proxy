using System;
using System.Collections.Generic;
using System.Linq;

namespace BaoCaoSXKD
{
    public static class UngDung
    {
        public const string Ten = "Báo cáo sản xuất kinh doanh";
        public const string PhienBan = "1.0.0";
    }

    /// <summary>Số của chỉ tiêu có từ đâu.</summary>
    public enum CachCoSo
    {
        Nhap,       // gõ số hằng tháng
        CongThuc,   // tính từ chỉ tiêu khác cùng đơn vị (vd A3 / A1)
        ThatThoat   // lấy từ phần mềm Quản lý thất thoát nước
    }

    /// <summary>Số liệu lấy từ phần mềm thất thoát nước.</summary>
    public enum NguonThatThoat
    {
        PhatRa,         // sản lượng nước phát ra (m³)
        ChuanThu,       // sản lượng chuẩn thu (m³)
        TyLe,           // tỷ lệ thất thoát (%)
        KhaiThac,       // sản lượng khai thác đồng hồ cấp 1 (m³)
        KhaiThacGieng,  // khai thác nước giếng
        KhaiThacMat     // khai thác nước mặt
    }

    /// <summary>Số "Toàn công ty" có từ đâu.</summary>
    public enum CachCong
    {
        CongDonVi,      // cộng các đơn vị
        CongThuc,       // tính lại theo công thức từ số toàn công ty (tỷ lệ, giá bình quân… không cộng được)
        NhapCongTy      // chỉ nhập ở cấp công ty (đơn vị không có số)
    }

    /// <summary>Gộp nhiều tháng (lũy kế, quý, năm).</summary>
    public enum CachLuyKe
    {
        Cong,       // cộng các tháng (sản lượng, doanh thu)
        CuoiKy,     // số của tháng cuối kỳ (số khách hàng, tồn hoá đơn, lao động)
        BinhQuan,   // bình quân các tháng có số
        CongThuc    // tính lại theo công thức từ số gộp của các chỉ tiêu thành phần (tỷ lệ)
    }

    /// <summary>Một chỉ tiêu (một dòng của báo cáo). Id giữ nguyên mãi để nối số liệu các tháng.</summary>
    public class ChiTieu
    {
        public int Id;
        public string Ma = "";          // mã dùng trong công thức: A1, B3, A1.1
        public string Ten = "";
        public string Dvt = "";         // đơn vị tính
        public bool LaNhom;             // dòng tiêu đề nhóm (A. SẢN XUẤT), không có số
        public int Cap;                 // 0 = chỉ tiêu chính, 1 = "trong đó"
        public CachCoSo CachCoSo;
        public string CongThuc = "";    // vd "A3 / A1"
        public NguonThatThoat Nguon;
        public CachCong CachCong;
        public CachLuyKe CachLuyKe;
        public bool TangLaTot = true;   // tăng là tốt (doanh thu) / giảm là tốt (thất thoát, chi phí)
        public int SoLe;                // số chữ số lẻ khi hiển thị
        public bool SoChenhLech;        // so kế hoạch / cùng kỳ bằng chênh lệch (tỷ lệ %) thay vì %
        public bool TheTongQuan;        // hiện thẻ ở trang Tổng quan
        public string GhiChu = "";

        public string TenDayDu { get { return string.IsNullOrEmpty(Ma) ? Ten : Ma + ". " + Ten; } }

        public bool NhapDuoc(int donViId)
        {
            if (LaNhom || CachCoSo != CachCoSo.Nhap) return false;
            if (donViId == DonVi.ToanCongTy) return CachCong == CachCong.NhapCongTy;
            return CachCong != CachCong.NhapCongTy;
        }

        /// <summary>Đơn vị có số của chỉ tiêu này không (chỉ tiêu chỉ nhập cấp công ty thì đơn vị bỏ trống).</summary>
        public bool CoODonVi
        {
            get { return !LaNhom && !(CachCoSo == CachCoSo.Nhap && CachCong == CachCong.NhapCongTy); }
        }

        public ChiTieu Chep()
        {
            return (ChiTieu)MemberwiseClone();
        }
    }

    /// <summary>Đơn vị báo số (đội cấp nước, nhà máy, phòng…).</summary>
    public class DonVi
    {
        public const int ToanCongTy = 0;

        public int Id;
        public string Ten = "";
        public string TenNgan = "";
        public int SoDoiThatThoat;      // nối với "Đội Cấp nước số N" của phần mềm thất thoát; 0 = không nối
        public bool Ngung;              // không còn báo số (giữ số cũ)

        public string TenHien { get { return string.IsNullOrWhiteSpace(TenNgan) ? Ten : TenNgan; } }
    }

    public class NguoiKy
    {
        public string Dong1 = "";
        public string Dong2 = "";
        public string Ten = "";

        public NguoiKy() { }
        public NguoiKy(string d1, string d2, string ten) { Dong1 = d1; Dong2 = d2; Ten = ten; }
        public NguoiKy Chep() { return new NguoiKy(Dong1, Dong2, Ten); }
    }

    /// <summary>Thông tin một tháng báo cáo (số liệu nằm trong DuLieu.SoLieu).</summary>
    public class KyBaoCao
    {
        public int Nam, Thang;
        public DateTime? NgayLap;
        public string GhiChu = "";      // giải trình in cuối báo cáo
        public bool Khoa;               // đã chốt số, không sửa được
        public string NguoiKhoa = "";
        public DateTime? LucKhoa;
        public NguoiKy[] Ky = { new NguoiKy(), new NguoiKy(), new NguoiKy() };

        public int SoThu { get { return Nam * 12 + Thang - 1; } }
        public string Ten { get { return "Tháng " + Thang + "/" + Nam; } }

        public static int TinhSoThu(int nam, int thang) { return nam * 12 + thang - 1; }
        public static int NamCua(int soThu) { return soThu / 12; }
        public static int ThangCua(int soThu) { return soThu % 12 + 1; }
    }

    public class CaiDat
    {
        public string TenCongTy1 = "CÔNG TY TNHH MTV";
        public string TenCongTy2 = "CẤP NƯỚC HẬU GIANG";
        public string DiaDanh = "TP. Cần Thơ";
        public NguoiKy[] KyMacDinh =
        {
            new NguoiKy("KT. GIÁM ĐỐC", "PHÓ GIÁM ĐỐC", ""),
            new NguoiKy("PHÒNG KẾ HOẠCH", "TRƯỞNG PHÒNG", ""),
            new NguoiKy("NGƯỜI LẬP BIỂU", "", "")
        };
        public double NguongCanhBao = 30;       // % tăng / giảm so tháng trước thì nhắc kiểm tra
        public string FileThatThoat = "";       // đường dẫn thatthoat.xml; trống = tự tìm
        public string ThuMucXuat = "";
    }

    /// <summary>Toàn bộ dữ liệu của phần mềm (lưu trong DuLieu\sxkd.xml).</summary>
    public class DuLieu
    {
        public CaiDat CaiDat = new CaiDat();
        public List<ChiTieu> ChiTieu = new List<ChiTieu>();
        public List<DonVi> DonVi = new List<DonVi>();
        public List<KyBaoCao> Ky = new List<KyBaoCao>();
        /// <summary>Số nhập: khoá (chỉ tiêu, đơn vị, tháng).</summary>
        public Dictionary<Khoa, double> SoLieu = new Dictionary<Khoa, double>();
        /// <summary>Ghi chú của ô / dòng: khoá (chỉ tiêu, đơn vị, tháng).</summary>
        public Dictionary<Khoa, string> GhiChu = new Dictionary<Khoa, string>();
        /// <summary>Kế hoạch năm: khoá (chỉ tiêu, đơn vị, năm).</summary>
        public Dictionary<Khoa, double> KeHoach = new Dictionary<Khoa, double>();
        public int NextId = 1;

        public int CapId() { return NextId++; }

        public ChiTieu TimChiTieu(int id) { return ChiTieu.FirstOrDefault(c => c.Id == id); }
        public ChiTieu TimChiTieu(string ma)
        {
            return ChiTieu.FirstOrDefault(c => !c.LaNhom && string.Equals(c.Ma, ma, StringComparison.OrdinalIgnoreCase));
        }
        public DonVi TimDonVi(int id) { return DonVi.FirstOrDefault(d => d.Id == id); }

        public IEnumerable<DonVi> DonViDangDung { get { return DonVi.Where(d => !d.Ngung); } }

        public string TenDonVi(int id)
        {
            if (id == BaoCaoSXKD.DonVi.ToanCongTy) return "Toàn công ty";
            var d = TimDonVi(id);
            return d == null ? "?" : d.TenHien;
        }

        public KyBaoCao TimKy(int soThu) { return Ky.FirstOrDefault(k => k.SoThu == soThu); }
        public KyBaoCao TimKy(int nam, int thang) { return TimKy(KyBaoCao.TinhSoThu(nam, thang)); }
        public KyBaoCao KyCuoi { get { return Ky.Count == 0 ? null : Ky[Ky.Count - 1]; } }
        public void SapXep() { Ky.Sort((a, b) => a.SoThu.CompareTo(b.SoThu)); }

        public List<int> CacNam()
        {
            var s = new SortedSet<int>(Ky.Select(k => k.Nam));
            foreach (var k in KeHoach.Keys) s.Add(k.Ky);
            return s.ToList();
        }

        public double? Lay(int ct, int dv, int soThu)
        {
            double v;
            return SoLieu.TryGetValue(new Khoa(ct, dv, soThu), out v) ? v : (double?)null;
        }

        public void Dat(int ct, int dv, int soThu, double? v)
        {
            var k = new Khoa(ct, dv, soThu);
            if (v.HasValue) SoLieu[k] = v.Value; else SoLieu.Remove(k);
        }

        public double? LayKeHoach(int ct, int dv, int nam)
        {
            double v;
            return KeHoach.TryGetValue(new Khoa(ct, dv, nam), out v) ? v : (double?)null;
        }

        public void DatKeHoach(int ct, int dv, int nam, double? v)
        {
            var k = new Khoa(ct, dv, nam);
            if (v.HasValue) KeHoach[k] = v.Value; else KeHoach.Remove(k);
        }

        public string LayGhiChu(int ct, int dv, int soThu)
        {
            string s;
            return GhiChu.TryGetValue(new Khoa(ct, dv, soThu), out s) ? s : "";
        }

        public void DatGhiChu(int ct, int dv, int soThu, string s)
        {
            var k = new Khoa(ct, dv, soThu);
            if (string.IsNullOrWhiteSpace(s)) GhiChu.Remove(k); else GhiChu[k] = s.Trim();
        }

        /// <summary>Tạo tháng kế tiếp tháng cuối (hoặc tháng chỉ định khi chưa có tháng nào).</summary>
        public KyBaoCao TaoKy(int nam, int thang)
        {
            var co = TimKy(nam, thang);
            if (co != null) return co;
            var k = new KyBaoCao { Nam = nam, Thang = thang };
            KyBaoCao truoc = Ky.Where(x => x.SoThu < k.SoThu).OrderBy(x => x.SoThu).LastOrDefault();
            for (int i = 0; i < 3; i++)
                k.Ky[i] = truoc != null ? truoc.Ky[i].Chep() : CaiDat.KyMacDinh[i].Chep();
            Ky.Add(k);
            SapXep();
            return k;
        }

        public bool CoKeHoach(int nam)
        {
            return KeHoach.Keys.Any(k => k.Ky == nam);
        }

        /// <summary>Xoá tháng cùng toàn bộ số liệu của tháng đó.</summary>
        public void XoaKy(KyBaoCao k)
        {
            Ky.Remove(k);
            foreach (var key in SoLieu.Keys.Where(x => x.Ky == k.SoThu).ToList()) SoLieu.Remove(key);
            foreach (var key in GhiChu.Keys.Where(x => x.Ky == k.SoThu).ToList()) GhiChu.Remove(key);
        }
    }

    /// <summary>Khoá (chỉ tiêu, đơn vị, kỳ). Kỳ là số thứ tháng (năm×12+tháng−1) hoặc năm (kế hoạch).</summary>
    public struct Khoa : IEquatable<Khoa>
    {
        public readonly int ChiTieu, DonVi, Ky;

        public Khoa(int chiTieu, int donVi, int ky)
        {
            ChiTieu = chiTieu;
            DonVi = donVi;
            Ky = ky;
        }

        public bool Equals(Khoa o) { return ChiTieu == o.ChiTieu && DonVi == o.DonVi && Ky == o.Ky; }
        public override bool Equals(object obj) { return obj is Khoa && Equals((Khoa)obj); }
        public override int GetHashCode() { return (ChiTieu * 7919 + DonVi) * 104729 + Ky; }
    }

    /// <summary>Danh mục mặc định (bản nháp, sửa ở trang Danh mục khi có mẫu báo cáo thật).</summary>
    public static class DanhMucMau
    {
        public static void Tao(DuLieu d)
        {
            for (int i = 1; i <= 6; i++)
                d.DonVi.Add(new DonVi { Id = d.CapId(), Ten = "Đội Cấp nước số " + i, TenNgan = "Đội " + i, SoDoiThatThoat = i });

            Nhom(d, "A", "SẢN XUẤT");
            Them(d, "A1", "Sản lượng nước khai thác", "m³", CachCoSo.ThatThoat, NguonThatThoat.KhaiThac, "", true, 0, true);
            Them(d, "A1.1", "Trong đó: nước giếng", "m³", CachCoSo.ThatThoat, NguonThatThoat.KhaiThacGieng, "", true, 1, false);
            Them(d, "A1.2", "Trong đó: nước mặt", "m³", CachCoSo.ThatThoat, NguonThatThoat.KhaiThacMat, "", true, 1, false);
            Them(d, "A2", "Sản lượng nước phát ra", "m³", CachCoSo.ThatThoat, NguonThatThoat.PhatRa, "", true, 0, true);
            Them(d, "A3", "Điện năng tiêu thụ", "kWh", CachCoSo.Nhap, 0, "", false, 0, false);
            var dm = Them(d, "A4", "Định mức điện năng", "kWh/m³", CachCoSo.CongThuc, 0, "A3 / A1", false, 0, false);
            dm.SoLe = 3;
            dm.SoChenhLech = true;
            Them(d, "A5", "Phèn sử dụng", "kg", CachCoSo.Nhap, 0, "", false, 0, false);
            Them(d, "A6", "Clo sử dụng", "kg", CachCoSo.Nhap, 0, "", false, 0, false);

            Nhom(d, "B", "KINH DOANH");
            Them(d, "B1", "Sản lượng nước tiêu thụ (chuẩn thu)", "m³", CachCoSo.ThatThoat, NguonThatThoat.ChuanThu, "", true, 0, true);
            var tl = Them(d, "B2", "Tỷ lệ thất thoát nước", "%", CachCoSo.ThatThoat, NguonThatThoat.TyLe, "", false, 0, true);
            tl.SoLe = 2;
            tl.SoChenhLech = true;
            Them(d, "B3", "Doanh thu tiền nước", "đồng", CachCoSo.Nhap, 0, "", true, 0, true);
            var gb = Them(d, "B4", "Giá bán bình quân", "đ/m³", CachCoSo.CongThuc, 0, "B3 / B1", true, 0, false);
            gb.SoChenhLech = true;
            Them(d, "B5", "Tiền nước thu được", "đồng", CachCoSo.Nhap, 0, "", true, 0, false);
            var tlt = Them(d, "B6", "Tỷ lệ thu tiền nước", "%", CachCoSo.CongThuc, 0, "B5 / B3 * 100", true, 0, true);
            tlt.SoLe = 2;
            tlt.SoChenhLech = true;
            var ton = Them(d, "B7", "Tồn hoá đơn cuối kỳ", "hoá đơn", CachCoSo.Nhap, 0, "", false, 0, false);
            ton.CachLuyKe = CachLuyKe.CuoiKy;
            var kh = Them(d, "B8", "Tổng số khách hàng", "khách hàng", CachCoSo.Nhap, 0, "", true, 0, false);
            kh.CachLuyKe = CachLuyKe.CuoiKy;
            Them(d, "B9", "Khách hàng đấu nối mới", "khách hàng", CachCoSo.Nhap, 0, "", true, 0, true);

            Nhom(d, "C", "KỸ THUẬT");
            Them(d, "C1", "Ống cấp nước phát triển mới", "m", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "C2", "Sự cố bể ống", "vụ", CachCoSo.Nhap, 0, "", false, 0, false);
            Them(d, "C3", "Đồng hồ khách hàng thay mới", "cái", CachCoSo.Nhap, 0, "", true, 0, false);

            Nhom(d, "D", "TÀI CHÍNH - LAO ĐỘNG");
            CongTy(Them(d, "D1", "Tổng doanh thu", "triệu đồng", CachCoSo.Nhap, 0, "", true, 0, false));
            CongTy(Them(d, "D2", "Tổng chi phí", "triệu đồng", CachCoSo.Nhap, 0, "", false, 0, false));
            Them(d, "D3", "Lợi nhuận trước thuế", "triệu đồng", CachCoSo.CongThuc, 0, "D1 - D2", true, 0, true);
            var ld = CongTy(Them(d, "D4", "Số lao động", "người", CachCoSo.Nhap, 0, "", true, 0, false));
            ld.CachLuyKe = CachLuyKe.CuoiKy;
            var tn = CongTy(Them(d, "D5", "Thu nhập bình quân", "triệu đồng/người/tháng", CachCoSo.Nhap, 0, "", true, 0, false));
            tn.CachLuyKe = CachLuyKe.BinhQuan;
            tn.SoLe = 2;
        }

        static void Nhom(DuLieu d, string ma, string ten)
        {
            d.ChiTieu.Add(new ChiTieu { Id = d.CapId(), Ma = ma, Ten = ten, LaNhom = true });
        }

        static ChiTieu Them(DuLieu d, string ma, string ten, string dvt, CachCoSo cach, NguonThatThoat nguon,
                            string congThuc, bool tangTot, int cap, bool the)
        {
            var c = new ChiTieu
            {
                Id = d.CapId(), Ma = ma, Ten = ten, Dvt = dvt, CachCoSo = cach, Nguon = nguon,
                CongThuc = congThuc, TangLaTot = tangTot, Cap = cap, TheTongQuan = the
            };
            if (cach == CachCoSo.CongThuc)
            {
                c.CachCong = CachCong.CongThuc;
                c.CachLuyKe = CachLuyKe.CongThuc;
            }
            if (cach == CachCoSo.ThatThoat && nguon == NguonThatThoat.TyLe)
            {
                c.CachCong = CachCong.CongThuc;
                c.CachLuyKe = CachLuyKe.CongThuc;
            }
            d.ChiTieu.Add(c);
            return c;
        }

        static ChiTieu CongTy(ChiTieu c)
        {
            c.CachCong = CachCong.NhapCongTy;
            return c;
        }
    }
}
