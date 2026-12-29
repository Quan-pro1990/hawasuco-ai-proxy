using System;
using System.Collections.Generic;
using System.Linq;

namespace TinhLuong
{
    /// <summary>Kết quả tính lương của 1 người trong 1 tháng (đồng).</summary>
    public class KetQua
    {
        public DongLuong D;
        public decimal LuongTG, PhuCapCV, PhuCapKhac, AnCa, Khoan;
        public decimal TienTC, TienDem, Tong;
        public decimal MienAnCa, MienTC, MienThue;      // MienThue = tổng phần không chịu thuế / được miễn
        public decimal ChiuThue;
        public bool CoBH;
        public decimal NenBH, NenBHTN;
        public decimal Bhxh, Bhyt, Bhtn, BhNld;
        public decimal BhxhDn, BhytDn, BhtnDn, BhDn;
        public decimal DoanPhi, KinhPhiCD;
        public decimal GiamTruBT, GiamTruNPT, TinhThue, Thue;
        public decimal TongTru, ThucLinh;
        public readonly List<string> CanhBao = new List<string>();

        /// <summary>Tổng chi phí doanh nghiệp phải trả cho người này.</summary>
        public decimal ChiPhi { get { return Tong + BhDn + KinhPhiCD; } }
    }

    public class DongQuyetToan
    {
        public DongLuong D;                // hồ sơ ở tháng gần nhất
        public int SoThang;
        public int ThangNPT;               // tổng số (người phụ thuộc × tháng)
        public decimal ChiuThue, BaoHiem, GiamTruBT, GiamTruNPT, GiamTruKhac, TinhThue, PhaiNop, DaKhauTru;
        /// <summary>&gt; 0: còn phải nộp thêm; &lt; 0: nộp thừa, được hoàn / bù trừ.</summary>
        public decimal ChenhLech { get { return PhaiNop - DaKhauTru; } }
    }

    public static class BoTinh
    {
        public static decimal Tron(decimal v) { return Math.Round(v, 0, MidpointRounding.AwayFromZero); }

        /// <summary>Thuế lũy tiến từng phần 5 bậc; soThang = 12 khi quyết toán năm.</summary>
        public static decimal ThueLuyTien(decimal tinhThue, MucLuat m, int soThang)
        {
            if (tinhThue <= 0) return 0;
            decimal[] moc = { 0, m.Bac1, m.Bac2, m.Bac3, m.Bac4, decimal.MaxValue };
            decimal[] ts = { m.Ts1, m.Ts2, m.Ts3, m.Ts4, m.Ts5 };
            decimal thue = 0;
            for (int i = 0; i < 5; i++)
            {
                decimal duoi = moc[i] * soThang;
                if (tinhThue <= duoi) break;
                decimal tren = i == 4 ? tinhThue : Math.Min(tinhThue, moc[i + 1] * soThang);
                thue += (tren - duoi) * ts[i] / 100;
            }
            return Tron(thue);
        }

        public static KetQua Tinh(DongLuong d, BangLuongThang b, MucLuat m, int vung)
        {
            var k = new KetQua { D = d };
            decimal chuan = b.CongChuan > 0 ? b.CongChuan : 1;
            decimal tyLe = d.NgayCong / chuan;

            // 1. Thu nhập
            k.LuongTG = Tron(d.Luong * tyLe);
            k.PhuCapCV = Tron(d.PhuCapCV * tyLe);
            k.PhuCapKhac = Tron(d.PhuCapKhac * tyLe);
            k.AnCa = Tron(d.AnCa * tyLe);
            k.Khoan = d.KhoanMienThue;
            decimal gio = (d.Luong + d.PhuCapCV) / chuan / 8;
            k.TienTC = Tron(gio * (d.TcThuong * m.HsTcThuong + d.TcNghi * m.HsTcNghi + d.TcLe * m.HsTcLe
                                 + d.TcDemThuong * m.HsTcDemThuong + d.TcDemNghi * m.HsTcDemNghi + d.TcDemLe * m.HsTcDemLe) / 100);
            k.TienDem = Tron(gio * d.GioDem * m.HsDem / 100);
            k.Tong = k.LuongTG + k.PhuCapCV + k.PhuCapKhac + k.AnCa + k.Khoan + k.TienTC + k.TienDem + d.Thuong + d.MienThueKhac;

            // 2. Phần không chịu thuế
            k.MienAnCa = Math.Min(k.AnCa, m.AnCaMienThue);
            if (d.Loai == LoaiNV.KhongCuTru && b.Thang < 202607)
                k.MienTC = Math.Max(0, k.TienTC - Tron(gio * d.TongGioTC)) + k.TienDem;   // quy định cũ: chỉ miễn phần trả cao hơn
            else
                k.MienTC = k.TienTC + k.TienDem;
            k.MienTC = Math.Max(0, k.MienTC - d.TcChiuThue);
            k.MienThue = k.MienAnCa + k.Khoan + k.MienTC + d.MienThueKhac;
            k.ChiuThue = k.Tong - k.MienThue;

            // 3. Bảo hiểm: không làm việc, không hưởng lương từ 14 ngày làm việc trở lên trong tháng thì không đóng
            decimal nen = d.LuongBH > 0 ? d.LuongBH : d.Luong + d.PhuCapCV;
            bool nghi14 = b.CongChuan - d.NgayCong >= 14;
            k.CoBH = d.DongBHXH && (d.CheDoBH == CheDoBH.CoDong || (d.CheDoBH == CheDoBH.TuDong && !nghi14));
            if (k.CoBH)
            {
                k.NenBH = Math.Min(nen, m.SoLanTran * m.LuongCoSo);
                k.Bhxh = Tron(k.NenBH * m.BhxhNld / 100);
                k.Bhyt = Tron(k.NenBH * m.BhytNld / 100);
                k.BhxhDn = Tron(k.NenBH * m.BhxhDn / 100);
                k.BhytDn = Tron(k.NenBH * m.BhytDn / 100);
                if (d.DongBHTN)
                {
                    k.NenBHTN = Math.Min(nen, m.SoLanTran * m.ToiThieuVung(vung));
                    k.Bhtn = Tron(k.NenBHTN * m.BhtnNld / 100);
                    k.BhtnDn = Tron(k.NenBHTN * m.BhtnDn / 100);
                }
            }
            k.BhNld = k.Bhxh + k.Bhyt + k.Bhtn;
            k.BhDn = k.BhxhDn + k.BhytDn + k.BhtnDn;

            // 4. Công đoàn. Đoàn viên không thuộc diện đóng BHXH: tính trên lương cơ sở.
            k.KinhPhiCD = Tron(k.NenBH * m.KinhPhiCD / 100);
            if (d.DoanVien)
            {
                decimal nenDP = d.DongBHXH ? k.NenBH : (d.NgayCong > 0 ? m.LuongCoSo : 0);
                k.DoanPhi = Math.Min(Tron(nenDP * m.DoanPhi / 100), Tron(m.LuongCoSo * m.TranDoanPhi / 100));
            }

            // 5. Thuế TNCN (đoàn phí không được trừ khi tính thuế)
            if (d.Loai == LoaiNV.HopDong)
            {
                k.GiamTruBT = m.GiamTruBanThan;
                k.GiamTruNPT = m.GiamTruNPT * d.SoNPT;
                k.TinhThue = Math.Max(0, k.ChiuThue - k.BhNld - k.GiamTruBT - k.GiamTruNPT - d.GiamTruKhac);
                k.Thue = ThueLuyTien(k.TinhThue, m, 1);
            }
            else if (d.Loai == LoaiNV.VangLai)
            {
                if (!d.CamKet && k.ChiuThue >= m.NguongVangLai) k.TinhThue = k.ChiuThue;
                k.Thue = Tron(k.TinhThue * m.ThueVangLai / 100);
            }
            else
            {
                k.TinhThue = k.ChiuThue;
                k.Thue = Tron(k.TinhThue * m.ThueKhongCuTru / 100);
            }

            k.TongTru = k.BhNld + k.DoanPhi + k.Thue + d.TamUng + d.KhauTruKhac;
            k.ThucLinh = k.Tong - k.TongTru;

            // 6. Nhắc những chỗ dễ sai
            if (d.NgayCong > b.CongChuan) k.CanhBao.Add("Ngày công nhiều hơn công chuẩn (phần vượt nên nhập vào giờ làm thêm)");
            if (d.Loai == LoaiNV.HopDong && d.Luong + d.PhuCapCV < m.ToiThieuVung(vung)) k.CanhBao.Add("Lương thấp hơn lương tối thiểu vùng " + So.LaMa(vung) + " (" + So.Dong(m.ToiThieuVung(vung)) + ")");
            if (k.CoBH && nen < m.LuongCoSo) k.CanhBao.Add("Lương đóng BHXH thấp hơn mức tham chiếu (" + So.Dong(m.LuongCoSo) + ")");
            if (d.DongBHXH && d.CheDoBH == CheDoBH.TuDong && nghi14) k.CanhBao.Add("Nghỉ không lương từ 14 ngày: tháng này không đóng BHXH, BHYT, BHTN");
            if (d.TcChiuThue > k.TienTC + k.TienDem) k.CanhBao.Add("Tiền làm thêm chịu thuế nhập lớn hơn tổng tiền làm thêm");
            if (k.ThucLinh < 0) k.CanhBao.Add("Thực lĩnh âm: các khoản trừ lớn hơn thu nhập");
            return k;
        }

        public static List<KetQua> TinhBang(DuLieu dl, BangLuongThang b)
        {
            MucLuat m = dl.LuatCua(b);
            int vung = dl.VungCua(b);
            var gioNam = dl.Bang.Where(x => x.Thang / 100 == b.Thang / 100 && x.Thang <= b.Thang).SelectMany(x => x.Dong)
                           .GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.Sum(x => x.TongGioTC));
            var kq = new List<KetQua>();
            foreach (DongLuong d in b.Dong)
            {
                KetQua k = Tinh(d, b, m, vung);
                bool vuot = false;
                if (dl.DonVi.GioTcThang > 0 && d.TongGioTC > dl.DonVi.GioTcThang) { k.CanhBao.Add("Làm thêm quá " + So.Dong(dl.DonVi.GioTcThang) + " giờ/tháng"); vuot = true; }
                if (dl.DonVi.GioTcNam > 0 && gioNam[d.Id] > dl.DonVi.GioTcNam) { k.CanhBao.Add("Làm thêm lũy kế quá " + So.Dong(dl.DonVi.GioTcNam) + " giờ/năm"); vuot = true; }
                if (vuot && d.TcChiuThue == 0) k.CanhBao.Add("Tiền của số giờ vượt không được miễn thuế: nhập vào cột \"Làm thêm chịu thuế\"");
                kq.Add(k);
            }
            return kq;
        }

        /// <summary>
        /// Quyết toán thuế năm cho người có HĐLĐ từ 3 tháng, theo số liệu các bảng lương trong phần mềm.
        /// Giảm trừ bản thân tính đủ 12 tháng; người phụ thuộc theo số người đã đăng ký ở từng tháng.
        /// </summary>
        public static List<DongQuyetToan> QuyetToan(DuLieu dl, int nam)
        {
            var ds = new Dictionary<string, DongQuyetToan>();
            List<BangLuongThang> bang = dl.Bang.Where(b => b.Thang / 100 == nam).OrderBy(b => b.Thang).ToList();
            if (bang.Count == 0) return new List<DongQuyetToan>();
            MucLuat cuoi = dl.LuatCua(bang[bang.Count - 1]);
            foreach (BangLuongThang b in bang)
            {
                MucLuat m = dl.LuatCua(b);
                foreach (DongLuong d in b.Dong.Where(x => x.Loai == LoaiNV.HopDong))
                {
                    KetQua k = Tinh(d, b, m, dl.VungCua(b));
                    DongQuyetToan q;
                    if (!ds.TryGetValue(d.Id, out q)) ds[d.Id] = q = new DongQuyetToan();
                    q.D = d;
                    q.SoThang++;
                    q.ThangNPT += d.SoNPT;
                    q.ChiuThue += k.ChiuThue;
                    q.BaoHiem += k.BhNld;
                    q.GiamTruNPT += k.GiamTruNPT;
                    q.GiamTruKhac += d.GiamTruKhac;
                    q.DaKhauTru += k.Thue;
                }
            }
            foreach (DongQuyetToan q in ds.Values)
            {
                q.GiamTruBT = cuoi.GiamTruBanThan * 12;
                q.TinhThue = Math.Max(0, q.ChiuThue - q.BaoHiem - q.GiamTruBT - q.GiamTruNPT - q.GiamTruKhac);
                q.PhaiNop = ThueLuyTien(q.TinhThue, cuoi, 12);
            }
            return ds.Values.OrderBy(q => q.D.PhongBan).ThenBy(q => q.D.Ma).ToList();
        }
    }
}
