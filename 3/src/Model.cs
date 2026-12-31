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
            if (LaNhom) return false;
            // Sản lượng lấy từ phần mềm thất thoát: tháng nào phần mềm đó chưa có số thì nhập tay cho từng đơn vị.
            if (NhapThayLienKet) return donViId != DonVi.ToanCongTy;
            if (CachCoSo != CachCoSo.Nhap) return false;
            if (donViId == DonVi.ToanCongTy) return CachCong == CachCong.NhapCongTy;
            return CachCong != CachCong.NhapCongTy;
        }

        /// <summary>Chỉ tiêu lấy từ phần mềm thất thoát nhưng cộng được (sản lượng): tháng chưa có số bên đó thì dùng số nhập tay.</summary>
        public bool NhapThayLienKet
        {
            get { return !LaNhom && CachCoSo == CachCoSo.ThatThoat && Nguon != NguonThatThoat.TyLe; }
        }

        /// <summary>Đơn vị có số của chỉ tiêu này không (chỉ tiêu chỉ có cấp công ty thì đơn vị bỏ trống).</summary>
        public bool CoODonVi
        {
            get { return !LaNhom && CachCong != CachCong.NhapCongTy; }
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
        public int ChaId;               // khu vực thuộc đội nào (chỉ dùng trong DuLieu.KhuVuc)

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
        /// <summary>Khu vực trong từng đội (dòng 1.1, 2.1 … của báo cáo): chỉ để báo cáo chi tiết, không cộng vào toàn công ty.</summary>
        public List<DonVi> KhuVuc = new List<DonVi>();
        public List<KyBaoCao> Ky = new List<KyBaoCao>();
        /// <summary>Số nhập: khoá (chỉ tiêu, đơn vị, tháng).</summary>
        public Dictionary<Khoa, double> SoLieu = new Dictionary<Khoa, double>();
        /// <summary>Ghi chú của ô / dòng: khoá (chỉ tiêu, đơn vị, tháng).</summary>
        public Dictionary<Khoa, string> GhiChu = new Dictionary<Khoa, string>();
        /// <summary>Kế hoạch năm: khoá (chỉ tiêu, đơn vị, năm).</summary>
        public Dictionary<Khoa, double> KeHoach = new Dictionary<Khoa, double>();
        /// <summary>Lũy kế từ đầu năm nhập sẵn (khi không có số từng tháng trước đó, vd lấy từ trang tổng hợp): khoá (chỉ tiêu, đơn vị, tháng).</summary>
        public Dictionary<Khoa, double> LuyKeNhap = new Dictionary<Khoa, double>();
        public int NextId = 1;

        public int CapId() { return NextId++; }

        public ChiTieu TimChiTieu(int id) { return ChiTieu.FirstOrDefault(c => c.Id == id); }
        public ChiTieu TimChiTieu(string ma)
        {
            return ChiTieu.FirstOrDefault(c => !c.LaNhom && string.Equals(c.Ma, ma, StringComparison.OrdinalIgnoreCase));
        }
        public DonVi TimDonVi(int id) { return DonVi.FirstOrDefault(d => d.Id == id) ?? KhuVuc.FirstOrDefault(d => d.Id == id); }
        public List<DonVi> KhuVucCua(int doiId) { return KhuVuc.Where(k => k.ChaId == doiId).ToList(); }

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

        public double? LayLuyKeNhap(int ct, int dv, int soThu)
        {
            double v;
            return LuyKeNhap.TryGetValue(new Khoa(ct, dv, soThu), out v) ? v : (double?)null;
        }

        public void DatLuyKeNhap(int ct, int dv, int soThu, double? v)
        {
            var k = new Khoa(ct, dv, soThu);
            if (v.HasValue) LuyKeNhap[k] = v.Value; else LuyKeNhap.Remove(k);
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
            foreach (var key in LuyKeNhap.Keys.Where(x => x.Ky == k.SoThu).ToList()) LuyKeNhap.Remove(key);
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

    /// <summary>Danh mục mặc định theo mẫu báo cáo SXKD của công ty (sửa được ở trang Danh mục).</summary>
    public static class DanhMucMau
    {
        public static void Tao(DuLieu d)
        {
            string[][] khuVuc =
            {
                new[] { "Vị Thanh" }, new[] { "TX. Long Mỹ", "Huyện Long Mỹ" }, new[] { "Cây Dương", "Tân Phước Hưng" },
                new[] { "Ngã Bảy", "Tăng áp - Cái Tắc" }, new[] { "Ngã Sáu", "Đông Phú" }, new[] { "Tân Bình", "Một Ngàn" }
            };
            for (int i = 1; i <= 6; i++)
            {
                var doi = new DonVi { Id = d.CapId(), Ten = "Đội CN số " + i, TenNgan = "Đội " + i, SoDoiThatThoat = i };
                d.DonVi.Add(doi);
                foreach (string kv in khuVuc[i - 1]) d.KhuVuc.Add(new DonVi { Id = d.CapId(), Ten = kv, TenNgan = kv, ChaId = doi.Id });
            }

            // Theo file "SO LIEU BAO CAO SXKD" (các trang T1…T12 và trang tổng hợp T11.2026).
            Nhom(d, "I", "SẢN XUẤT NƯỚC");
            Them(d, "SX1", "Sản lượng nước phát ra", "m³", CachCoSo.ThatThoat, NguonThatThoat.PhatRa, "", true, 0, true);
            Them(d, "SX2", "Trong đó: nước mua sỉ của các đơn vị liên doanh", "m³", CachCoSo.Nhap, 0, "", true, 1, false);
            Them(d, "SX13", "Nước súc xả", "m³", CachCoSo.Nhap, 0, "", false, 0, false);
            Them(d, "SX3", "Sản lượng nước xử lý bằng PAC", "m³", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "SX4", "Sản lượng nước xử lý bằng clo", "m³", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "SX5", "Sản lượng nước tính định mức điện", "m³", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "SX6", "Điện tiêu thụ", "kWh", CachCoSo.Nhap, 0, "", false, 0, false);
            Them(d, "SX7", "Dầu", "lít", CachCoSo.Nhap, 0, "", false, 0, false);
            Them(d, "SX8", "PAC", "kg", CachCoSo.Nhap, 0, "", false, 0, false);
            Them(d, "SX9", "Clo (clo hơi, đã quy đổi clo bột)", "kg", CachCoSo.Nhap, 0, "", false, 0, false);
            Le(ChenhLech(Them(d, "SX10", "Mức dùng PAC", "g/m³", CachCoSo.CongThuc, 0, "SX8 / SX3 * 1000", false, 0, false)), 1);
            Le(ChenhLech(Them(d, "SX11", "Mức dùng clo", "g/m³", CachCoSo.CongThuc, 0, "SX9 / SX4 * 1000", false, 0, false)), 1);
            Le(ChenhLech(Them(d, "SX12", "Mức dùng điện", "W/m³", CachCoSo.CongThuc, 0, "SX6 / SX5 * 1000", false, 0, false)), 1);

            Nhom(d, "II", "KINH DOANH");
            Them(d, "KD1", "Sản lượng nước tiêu thụ (chuẩn thu)", "m³", CachCoSo.ThatThoat, NguonThatThoat.ChuanThu, "", true, 0, true);
            Le(ChenhLech(Them(d, "KD2", "Tỷ lệ thất thoát", "%", CachCoSo.CongThuc, 0, "(SX1 - KD1) / SX1 * 100", false, 0, true)), 2);
            Them(d, "KD3", "Doanh thu tiền nước (in hoá đơn)", "đồng", CachCoSo.Nhap, 0, "", true, 0, true);
            ChenhLech(Them(d, "KD4", "Giá bán bình quân", "đ/m³", CachCoSo.CongThuc, 0, "KD3 / KD1", true, 0, false));
            Them(d, "KD5", "Lắp đặt thủy lượng kế mới", "hộ", CachCoSo.Nhap, 0, "", true, 0, true);
            Them(d, "KD6", "Thay thủy lượng kế", "cái", CachCoSo.CongThuc, 0, "KD7 + KD8", true, 0, true);
            Them(d, "KD7", "Trong đó: thay do hư", "cái", CachCoSo.Nhap, 0, "", true, 1, false);
            Them(d, "KD8", "Trong đó: thay định kỳ", "cái", CachCoSo.Nhap, 0, "", true, 1, false);
            Them(d, "KD9", "Nâng, di dời thủy lượng kế", "cái", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "KD10", "Bồi hoàn thủy lượng kế", "cái", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "KD11", "Kiểm tra thủy lượng kế", "lượt", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "KD12", "Bấm chì", "lượt", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "KD13", "Sửa chữa", "lần", CachCoSo.Nhap, 0, "", false, 0, false);
            Them(d, "KD14", "Cúp nước", "hộ", CachCoSo.Nhap, 0, "", false, 0, false);
            Them(d, "KD15", "Mở nước", "hộ", CachCoSo.Nhap, 0, "", true, 0, false);
            CuoiKy(Them(d, "KD16", "Tổng số khách hàng", "hộ", CachCoSo.Nhap, 0, "", true, 0, false));
            CuoiKy(Them(d, "KD17", "Trong đó: giá sinh hoạt", "hộ", CachCoSo.Nhap, 0, "", true, 1, false));
            CuoiKy(Them(d, "KD18", "Trong đó: giá cơ quan, HCSN", "hộ", CachCoSo.Nhap, 0, "", true, 1, false));
            CuoiKy(Them(d, "KD19", "Trong đó: giá sản xuất", "hộ", CachCoSo.Nhap, 0, "", true, 1, false));
            CuoiKy(Them(d, "KD20", "Trong đó: giá kinh doanh", "hộ", CachCoSo.Nhap, 0, "", true, 1, false));
            Nhom(d, "", "Xử lý truy thu KH gian lận (KH/công trình làm bể ống)");
            Them(d, "KD21", "Số vụ xử lý KH vi phạm", "vụ", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "KD22", "Lượng nước truy thu", "m³", CachCoSo.Nhap, 0, "", true, 0, false);
            Them(d, "KD23", "Tiền nước truy thu", "đồng", CachCoSo.Nhap, 0, "", true, 0, false);

            Nhom(d, "III", "THU HOÁ ĐƠN TIỀN NƯỚC");
            CuoiKy(Them(d, "TH1", "Hoá đơn tồn các kỳ trước", "hoá đơn", CachCoSo.Nhap, 0, "", false, 0, false));
            CuoiKy(Them(d, "TH2", "Hoá đơn phát hành trong kỳ", "hoá đơn", CachCoSo.Nhap, 0, "", true, 0, false));
            CuoiKy(Them(d, "TH3", "Hoá đơn thu được", "hoá đơn", CachCoSo.Nhap, 0, "", true, 0, false));
            Them(d, "TH4", "Hoá đơn tồn cuối kỳ", "hoá đơn", CachCoSo.CongThuc, 0, "TH1 + TH2 - TH3", false, 0, false);
            CuoiKy(Them(d, "TH5", "Tiền nước tồn cuối kỳ", "đồng", CachCoSo.Nhap, 0, "", false, 0, false));
            Le(ChenhLech(Them(d, "TH6", "Tỷ lệ thu hoá đơn", "%", CachCoSo.CongThuc, 0, "TH3 / (TH1 + TH2) * 100", true, 0, true)), 2);
            Le(ChenhLech(Them(d, "TH7", "Tỷ lệ tồn hoá đơn", "%", CachCoSo.CongThuc, 0, "TH4 / (TH1 + TH2) * 100", false, 0, false)), 2);

            Nhom(d, "IV", "LAO ĐỘNG");
            CuoiKy(Them(d, "LD1", "Nhân sự các đội cấp nước", "người", CachCoSo.Nhap, 0, "", true, 0, false));
            CongTy(Them(d, "LD2", "Tổng nhân sự toàn công ty", "người", CachCoSo.CongThuc, 0, "LD1 + LD3 + LD4 + LD5 + LD6", true, 0, false));
            CuoiKy(CongTy(Them(d, "LD3", "Nhân sự Ban Giám đốc", "người", CachCoSo.Nhap, 0, "", true, 1, false)));
            CuoiKy(CongTy(Them(d, "LD4", "Nhân sự Phòng Hành chính - Quản trị", "người", CachCoSo.Nhap, 0, "", true, 1, false)));
            CuoiKy(CongTy(Them(d, "LD5", "Nhân sự Phòng Tài chính - Kế hoạch", "người", CachCoSo.Nhap, 0, "", true, 1, false)));
            CuoiKy(CongTy(Them(d, "LD6", "Nhân sự Phòng Kinh doanh - Vật tư", "người", CachCoSo.Nhap, 0, "", true, 1, false)));
            string[] noiDung = { "Chấm dứt HĐLĐ", "Hợp đồng mới", "Nghỉ hưu", "Điều động", "Bổ nhiệm, bổ nhiệm lại", "Tái ký HĐLĐ", "Nâng, điều chỉnh lương", "Kỷ luật lao động" };
            for (int i = 0; i < noiDung.Length; i++)
                CongTy(Them(d, "LD" + (7 + i), noiDung[i], "người", CachCoSo.Nhap, 0, "", true, 0, false));

            Nhom(d, "V", "DOANH THU - CHI PHÍ - LỢI NHUẬN");
            CongTy(Them(d, "TC1", "Doanh thu tiền nước", "1.000đ", CachCoSo.CongThuc, 0, "KD3 / 1000", true, 0, false));
            CongTy(Them(d, "TC2", "Doanh thu lắp đặt", "1.000đ", CachCoSo.Nhap, 0, "", true, 0, false));
            CongTy(Them(d, "TC3", "Doanh thu công trình", "1.000đ", CachCoSo.Nhap, 0, "", true, 0, false));
            CongTy(Them(d, "TC4", "Doanh thu tài chính", "1.000đ", CachCoSo.Nhap, 0, "", true, 0, false));
            CongTy(Them(d, "TC5", "Doanh thu khác", "1.000đ", CachCoSo.Nhap, 0, "", true, 0, false));
            CongTy(Them(d, "TC6", "Thu nhập khác", "1.000đ", CachCoSo.Nhap, 0, "", true, 0, false));
            CongTy(Them(d, "TC7", "Tổng doanh thu", "1.000đ", CachCoSo.CongThuc, 0, "TC1 + TC2 + TC3 + TC4 + TC5 + TC6", true, 0, true));
            CongTy(Them(d, "TC8", "Giá vốn", "1.000đ", CachCoSo.Nhap, 0, "", false, 0, false));
            CongTy(Them(d, "TC9", "Chi phí bán hàng", "1.000đ", CachCoSo.Nhap, 0, "", false, 0, false));
            CongTy(Them(d, "TC10", "Chi phí quản lý", "1.000đ", CachCoSo.Nhap, 0, "", false, 0, false));
            CongTy(Them(d, "TC11", "Chi phí tài chính", "1.000đ", CachCoSo.Nhap, 0, "", false, 0, false));
            CongTy(Them(d, "TC12", "Chi phí khác", "1.000đ", CachCoSo.Nhap, 0, "", false, 0, false));
            CongTy(Them(d, "TC13", "Tổng chi phí", "1.000đ", CachCoSo.CongThuc, 0, "TC8 + TC9 + TC10 + TC11 + TC12", false, 0, false));
            ChenhLech(CongTy(Them(d, "TC14", "Lợi nhuận trước thuế", "1.000đ", CachCoSo.CongThuc, 0, "TC7 - TC13", true, 0, true)));

            Nhom(d, "VI", "MUA NƯỚC SỈ CỦA CÁC NHÀ ĐẦU TƯ");
            string[] nhaDauTu = { "Cty TNHH MTV Cấp nước Tám Ngàn", "Cty TNHH TM CTN Long Mỹ", "Cty TNHH MTV Cấp nước Ngã Bảy", "Cty CP Nước AquaOne HG", "Cty CP Đầu tư xây lắp Miền Nam" };
            for (int i = 0; i < nhaDauTu.Length; i++)
            {
                CongTy(Them(d, "MS" + (2 * i + 1), nhaDauTu[i] + ": sản lượng", "m³", CachCoSo.Nhap, 0, "", true, 0, false));
                CongTy(Them(d, "MS" + (2 * i + 2), nhaDauTu[i] + ": thành tiền gồm VAT", "1.000đ", CachCoSo.Nhap, 0, "", false, 1, false));
            }
        }

        /// <summary>
        /// Cập nhật dữ liệu cũ lên danh mục mới của phiên bản này: thêm các chỉ tiêu, nhóm, khu vực trong đội còn thiếu
        /// (theo mã), đặt đúng chỗ trong danh mục. Không sửa, không xoá chỉ tiêu và số liệu đã có. Trả về mô tả những gì đã thêm.
        /// </summary>
        public static List<string> BoSung(DuLieu d)
        {
            var them = new List<string>();
            var mau = new DuLieu();
            Tao(mau);
            ChiTieu truoc = null;
            foreach (ChiTieu m in mau.ChiTieu)
            {
                ChiTieu co = d.ChiTieu.FirstOrDefault(c => c.LaNhom == m.LaNhom && string.Equals(c.Ma, m.Ma, StringComparison.OrdinalIgnoreCase)
                                                           && (m.Ma.Length > 0 || string.Equals(c.Ten, m.Ten, StringComparison.OrdinalIgnoreCase)));
                if (co == null && !m.LaNhom && d.ChiTieu.Any(c => !c.LaNhom && string.Equals(c.Ma, m.Ma, StringComparison.OrdinalIgnoreCase))) co = d.ChiTieu.First(c => string.Equals(c.Ma, m.Ma, StringComparison.OrdinalIgnoreCase));
                if (co == null)
                {
                    var moi = (ChiTieu)typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(m, null);
                    moi.Id = d.CapId();
                    int i = truoc == null ? d.ChiTieu.Count : d.ChiTieu.IndexOf(truoc) + 1;
                    d.ChiTieu.Insert(i, moi);
                    them.Add(m.LaNhom ? ("nhóm " + m.Ma + " " + m.Ten).Replace("  ", " ") : m.Ma + " " + m.Ten);
                    co = moi;
                }
                truoc = co;
            }
            // 31/12/2026: TH4 hoá đơn tồn cuối kỳ tự tính = TH1 + TH2 - TH3; TH7 tỷ lệ tồn hoá đơn tính % (trước là ‰)
            ChiTieu th4 = d.TimChiTieu("TH4"), th7 = d.TimChiTieu("TH7");
            if (th4 != null && th4.CachCoSo == CachCoSo.Nhap)
            {
                th4.CachCoSo = CachCoSo.CongThuc; th4.CongThuc = "TH1 + TH2 - TH3";
                th4.CachCong = CachCong.CongThuc; th4.CachLuyKe = CachLuyKe.CongThuc;
                them.Add("TH4 Hoá đơn tồn cuối kỳ: tự tính = TH1 + TH2 - TH3");
            }
            if (th7 != null && th7.Dvt == "‰")
            {
                th7.Dvt = "%"; th7.CongThuc = "TH4 / (TH1 + TH2) * 100";
                them.Add("TH7 Tỷ lệ tồn hoá đơn: tính theo % (trước là ‰)");
            }
            if (d.KhuVuc.Count == 0)
                foreach (DonVi kvMau in mau.KhuVuc)
                {
                    DonVi doiMau = mau.DonVi.First(x => x.Id == kvMau.ChaId);
                    DonVi doi = d.DonVi.FirstOrDefault(x => doiMau.SoDoiThatThoat > 0 && x.SoDoiThatThoat == doiMau.SoDoiThatThoat);
                    if (doi == null) continue;
                    d.KhuVuc.Add(new DonVi { Id = d.CapId(), Ten = kvMau.Ten, TenNgan = kvMau.TenNgan, ChaId = doi.Id });
                    them.Add("khu vực " + kvMau.Ten + " (" + doi.TenHien + ")");
                }
            return them;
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

        static ChiTieu CuoiKy(ChiTieu c)
        {
            c.CachLuyKe = CachLuyKe.CuoiKy;
            return c;
        }

        static ChiTieu ChenhLech(ChiTieu c)
        {
            c.SoChenhLech = true;
            return c;
        }

        static ChiTieu Le(ChiTieu c, int soLe)
        {
            c.SoLe = soLe;
            return c;
        }

        static ChiTieu CongTy(ChiTieu c)
        {
            c.CachCong = CachCong.NhapCongTy;
            return c;
        }
    }
}
