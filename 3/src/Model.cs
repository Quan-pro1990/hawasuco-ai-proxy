using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;

namespace TinhLuong
{
    public static class UngDung
    {
        public const string Ten = "Tính lương – Thuế TNCN – Công đoàn";
        public const string PhienBan = "1.0.0";
    }

    public enum LoaiNV
    {
        HopDong,      // HĐLĐ từ 3 tháng trở lên: thuế lũy tiến, có giảm trừ gia cảnh
        VangLai,      // không HĐLĐ hoặc dưới 3 tháng: khấu trừ theo tỷ lệ mỗi lần chi trả
        KhongCuTru    // cá nhân không cư trú: thuế suất cố định, không giảm trừ
    }

    public enum CheDoBH { TuDong, CoDong, KhongDong }

    /// <summary>Phần hồ sơ được chụp lại vào từng bảng lương tháng (sửa hồ sơ sau này không làm đổi tháng cũ).</summary>
    public class HoSoLuong
    {
        public string Id = "";
        public string Ma = "";
        public string HoTen = "";
        public string PhongBan = "";
        public string ChucVu = "";
        public string MaSoThue = "";
        public string SoTaiKhoan = "";
        public string NganHang = "";
        public LoaiNV Loai = LoaiNV.HopDong;
        public int SoNPT;
        public bool DoanVien = true;
        public bool DongBHXH = true;       // BHXH + BHYT
        public bool DongBHTN = true;
        public bool CamKet;                // vãng lai đã làm cam kết → tạm chưa khấu trừ
        public decimal Luong;              // lương chính / tháng
        public decimal PhuCapCV;           // phụ cấp chức vụ, trách nhiệm: đóng BH, chịu thuế
        public decimal PhuCapKhac;         // chịu thuế, không đóng BH
        public decimal KhoanMienThue;      // khoán điện thoại, công tác phí... không chịu thuế
        public decimal AnCa;
        public decimal LuongBH;            // 0 = lương chính + phụ cấp chức vụ

        public void ChepHoSoTu(HoSoLuong a)
        {
            foreach (FieldInfo f in typeof(HoSoLuong).GetFields()) f.SetValue(this, f.GetValue(a));
        }
    }

    public class NhanVien : HoSoLuong
    {
        public DateTime? NgayVao;
        public DateTime? NgayNghi;
        public string GhiChu = "";

        public NhanVien Chep() { return (NhanVien)MemberwiseClone(); }

        public bool LamTrongThang(int thang)
        {
            DateTime dau = Ky.Dau(thang), cuoi = dau.AddMonths(1).AddDays(-1);
            return (!NgayVao.HasValue || NgayVao.Value.Date <= cuoi) && (!NgayNghi.HasValue || NgayNghi.Value.Date > dau);
        }
    }

    /// <summary>1 người trong bảng lương 1 tháng: hồ sơ chụp lại + số nhập trong tháng.</summary>
    public class DongLuong : HoSoLuong
    {
        public decimal NgayCong;           // kể cả phép, lễ hưởng nguyên lương
        public decimal TcThuong, TcNghi, TcLe, TcDemThuong, TcDemNghi, TcDemLe;   // giờ làm thêm
        public decimal GioDem;             // giờ làm ca đêm trong giờ chuẩn (chỉ tính phần phụ trội)
        public decimal Thuong;             // thưởng và thu nhập chịu thuế khác
        public decimal MienThueKhac;       // thu nhập khác không chịu thuế / được miễn
        public decimal TcChiuThue;         // phần tiền làm thêm vượt giờ luật cho phép (không được miễn)
        public decimal GiamTruKhac;        // từ thiện, hưu trí tự nguyện... được trừ khi tính thuế
        public decimal TamUng;
        public decimal KhauTruKhac;
        public CheDoBH CheDoBH = CheDoBH.TuDong;
        public string GhiChuThang = "";

        [XmlIgnore]
        public decimal TongGioTC { get { return TcThuong + TcNghi + TcLe + TcDemThuong + TcDemNghi + TcDemLe; } }
    }

    /// <summary>Các mức theo quy định, áp dụng từ 1 tháng cho đến mốc kế tiếp.</summary>
    public class MucLuat
    {
        public int TuThang;
        public decimal LuongCoSo;          // = mức tham chiếu đóng BHXH, BHYT
        public decimal Vung1, Vung2, Vung3, Vung4;
        public decimal BhxhNld = 8, BhytNld = 1.5m, BhtnNld = 1;
        public decimal BhxhDn = 17.5m, BhytDn = 3, BhtnDn = 1;     // BHXH gồm hưu trí 14 + ốm đau thai sản 3 + TNLĐ-BNN 0,5
        public decimal SoLanTran = 20;
        public decimal DoanPhi = 0.5m, TranDoanPhi = 10;           // % lương đóng BH; tối đa % lương cơ sở
        public decimal KinhPhiCD = 2;
        public decimal GiuLaiDoanPhi = 70, GiuLaiKinhPhi = 75;     // % để lại công đoàn cơ sở
        public decimal GiamTruBanThan = 15500000, GiamTruNPT = 6200000;
        public decimal AnCaMienThue;
        public decimal NguongVangLai;
        public decimal ThueVangLai = 10, ThueKhongCuTru = 20;
        public decimal Bac1 = 10000000, Bac2 = 30000000, Bac3 = 60000000, Bac4 = 100000000;
        public decimal Ts1 = 5, Ts2 = 10, Ts3 = 20, Ts4 = 30, Ts5 = 35;
        public decimal HsTcThuong = 150, HsTcNghi = 200, HsTcLe = 300;
        public decimal HsTcDemThuong = 200, HsTcDemNghi = 270, HsTcDemLe = 390, HsDem = 30;

        public decimal ToiThieuVung(int vung)
        {
            return vung == 1 ? Vung1 : vung == 2 ? Vung2 : vung == 3 ? Vung3 : Vung4;
        }

        public MucLuat Chep() { return (MucLuat)MemberwiseClone(); }

        public static List<MucLuat> MacDinh()
        {
            // 01/2026: NĐ 73/2024 (lương cơ sở), NĐ 293/2025 (tối thiểu vùng), NQ 110/2025/UBTVQH15, Luật 109/2025/QH15
            var a = new MucLuat
            {
                TuThang = 202601, LuongCoSo = 2340000, Vung1 = 5310000, Vung2 = 4730000, Vung3 = 4140000, Vung4 = 3700000,
                AnCaMienThue = 730000, NguongVangLai = 2000000
            };
            // 07/2026: NĐ 161/2026 (lương cơ sở), NĐ 253/2026 (ăn ca 1,2 triệu; ngưỡng khấu trừ 10% là 5 triệu)
            MucLuat b = a.Chep();
            b.TuThang = 202607; b.LuongCoSo = 2530000; b.AnCaMienThue = 1200000; b.NguongVangLai = 5000000;
            // 01/2027: NĐ 399/2026 (tối thiểu vùng)
            MucLuat c = b.Chep();
            c.TuThang = 202701; c.Vung1 = 5700000; c.Vung2 = 5080000; c.Vung3 = 4450000; c.Vung4 = 4040000;
            return new List<MucLuat> { a, b, c };
        }
    }

    public class BangLuongThang
    {
        public int Thang;                  // yyyyMM
        public decimal CongChuan;
        public bool DaChot;
        public MucLuat LuatChot;           // các mức tại lúc chốt: sửa Cài đặt sau này không làm đổi tháng đã chốt
        public int VungChot;
        public List<DongLuong> Dong = new List<DongLuong>();
    }

    public class DonVi
    {
        public string Ten = "";
        public string DiaChi = "";
        public string MaSoThue = "";
        public string DiaDanh = "";
        public int Vung = 3;
        public bool LamThu7;
        public decimal GioTcThang = 60;    // giới hạn làm thêm / tháng, / năm (cấp thoát nước thuộc nhóm được đến 300 giờ/năm)
        public decimal GioTcNam = 300;
        public string NguoiLap = "";
        public string KeToanTruong = "";
        public string GiamDoc = "";
        public string ChuTichCD = "";
    }

    public class DuLieu
    {
        public DonVi DonVi = new DonVi();
        public List<MucLuat> Luat = new List<MucLuat>();
        public List<NhanVien> NhanVien = new List<NhanVien>();
        public List<BangLuongThang> Bang = new List<BangLuongThang>();

        public BangLuongThang TimBang(int thang) { return Bang.FirstOrDefault(b => b.Thang == thang); }

        public MucLuat LuatCua(int thang)
        {
            MucLuat m = Luat.Where(x => x.TuThang <= thang).OrderByDescending(x => x.TuThang).FirstOrDefault();
            if (m == null) throw new InvalidOperationException("Chưa có mức quy định áp dụng cho tháng " + Ky.Chu(thang) + ". Thêm mốc áp dụng trong Cài đặt.");
            return m;
        }

        public MucLuat LuatCua(BangLuongThang b) { return b.DaChot && b.LuatChot != null ? b.LuatChot : LuatCua(b.Thang); }
        public int VungCua(BangLuongThang b) { return b.DaChot && b.VungChot > 0 ? b.VungChot : DonVi.Vung; }

        /// <summary>Tạo bảng lương tháng từ hồ sơ những người còn làm trong tháng.</summary>
        public BangLuongThang TaoBang(int thang)
        {
            if (TimBang(thang) != null) throw new InvalidOperationException("Tháng " + Ky.Chu(thang) + " đã có bảng lương.");
            LuatCua(thang);
            var b = new BangLuongThang { Thang = thang, CongChuan = Ky.CongChuan(thang, DonVi.LamThu7) };
            foreach (NhanVien n in NhanVien.Where(x => x.LamTrongThang(thang))) b.Dong.Add(TaoDong(n, b));
            Bang.Add(b);
            Bang.Sort((x, y) => x.Thang.CompareTo(y.Thang));
            return b;
        }

        public DongLuong TaoDong(NhanVien n, BangLuongThang b)
        {
            var d = new DongLuong();
            d.ChepHoSoTu(n);
            // Vào / nghỉ giữa tháng: đề nghị sẵn số công trong thời gian còn làm.
            DateTime dau = Ky.Dau(b.Thang), het = dau.AddMonths(1);
            DateTime tu = n.NgayVao.HasValue && n.NgayVao.Value.Date > dau ? n.NgayVao.Value.Date : dau;
            DateTime den = n.NgayNghi.HasValue && n.NgayNghi.Value.Date < het ? n.NgayNghi.Value.Date : het;
            d.NgayCong = tu == dau && den == het ? b.CongChuan : Math.Min(b.CongChuan, Ky.NgayLam(tu, den, DonVi.LamThu7));
            return d;
        }
    }

    /// <summary>Kỳ lương dạng số yyyyMM.</summary>
    public static class Ky
    {
        public static DateTime Dau(int t) { return new DateTime(t / 100, t % 100, 1); }
        public static int Tu(DateTime d) { return d.Year * 100 + d.Month; }
        public static int Sau(int t) { return Tu(Dau(t).AddMonths(1)); }
        public static string Chu(int t) { return (t % 100).ToString("00") + "/" + t / 100; }

        /// <summary>Đọc "07/2026", "7-2026".</summary>
        public static bool TryDoc(string s, out int t)
        {
            t = 0;
            string[] p = (s ?? "").Trim().Split('/', '-');
            int m, y;
            if (p.Length != 2 || !int.TryParse(p[0], out m) || !int.TryParse(p[1], out y) || m < 1 || m > 12 || y < 2000 || y > 2200) return false;
            t = y * 100 + m;
            return true;
        }

        public static decimal CongChuan(int t, bool thu7) { return NgayLam(Dau(t), Dau(t).AddMonths(1), thu7); }

        /// <summary>Số ngày làm việc trong [tu, den).</summary>
        public static decimal NgayLam(DateTime tu, DateTime den, bool thu7)
        {
            int n = 0;
            for (DateTime d = tu; d < den; d = d.AddDays(1))
                if (d.DayOfWeek != DayOfWeek.Sunday && (thu7 || d.DayOfWeek != DayOfWeek.Saturday)) n++;
            return n;
        }
    }
}
