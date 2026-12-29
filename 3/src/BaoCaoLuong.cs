using System;
using System.Collections.Generic;
using System.Linq;

namespace TinhLuong
{
    /// <summary>Dựng các bảng biểu; cùng một bảng dùng cho cả xuất Excel và in.</summary>
    public static class BaoCaoLuong
    {
        static readonly XKieu Thuong = new XKieu { Co = 11 };
        static readonly XKieu Giua = new XKieu { Co = 11, Ngang = "center" };
        static readonly XKieu GiuaDam = new XKieu { Co = 11, Ngang = "center", Dam = true };
        static readonly XKieu Nghieng = new XKieu { Co = 11, Ngang = "center", Nghieng = true };
        static readonly XKieu Tua = new XKieu { Co = 15, Ngang = "center", Dam = true };
        static readonly XKieu Dau = new XKieu { Co = 10, Ngang = "center", Dam = true, Khung = true, XuongDong = true, Nen = "FFDCE6F1" };
        static readonly XKieu O = new XKieu { Co = 11, Khung = true, XuongDong = true };
        static readonly XKieu OGiua = new XKieu { Co = 11, Khung = true, Ngang = "center" };
        static readonly XKieu OTien = new XKieu { Co = 11, Khung = true, Ngang = "right", DinhDang = "#,##0;-#,##0;-" };
        static readonly XKieu OLe = new XKieu { Co = 11, Khung = true, Ngang = "right", DinhDang = "#,##0.##;-#,##0.##;-" };
        static readonly XKieu CongChu = new XKieu { Co = 11, Khung = true, Dam = true, Ngang = "center", Nen = "FFF2F2F2" };
        static readonly XKieu CongTien = new XKieu { Co = 11, Khung = true, Dam = true, Ngang = "right", DinhDang = "#,##0;-#,##0;-", Nen = "FFF2F2F2" };

        class Cot<T>
        {
            public string Ten;
            public double Rong;
            public Func<T, object> Lay;
            public bool Cong;
            public XKieu Kieu;
        }

        static Cot<T> C<T>(string ten, double rong, Func<T, object> lay) { return new Cot<T> { Ten = ten, Rong = rong, Lay = lay, Kieu = O }; }
        static Cot<T> T_<T>(string ten, Func<T, decimal> lay) { return new Cot<T> { Ten = ten, Rong = 13, Lay = x => lay(x), Cong = true, Kieu = OTien }; }
        static Cot<T> S<T>(string ten, double rong, Func<T, decimal> lay) { return new Cot<T> { Ten = ten, Rong = rong, Lay = x => lay(x), Kieu = OLe }; }

        /// <summary>Tiêu đề đơn vị + tên bảng + bảng có dòng cộng. Trả về dòng kế tiếp sau bảng.</summary>
        static int Bang<T>(XTrang t, DonVi dv, string tua, string phu, IList<T> ds, params Cot<T>[] cot)
        {
            int n = cot.Length + 1;
            t.Dat(1, 1, dv.Ten.ToUpper(), new XKieu { Co = 11, Dam = true });
            t.Dat(2, 1, dv.DiaChi, Thuong);
            t.GopO(3, 1, 3, n, tua, Tua);
            t.GopO(4, 1, 4, n, phu, Nghieng);
            t.CaoDong[3] = 26;
            const int d0 = 6;
            t.CaoDong[d0] = 48;
            t.Dat(d0, 1, "STT", Dau);
            t.RongCot[1] = 5;
            for (int c = 0; c < cot.Length; c++)
            {
                t.Dat(d0, c + 2, cot[c].Ten, Dau);
                t.RongCot[c + 2] = cot[c].Rong;
            }
            t.LapTu = t.LapDen = d0;
            t.CoDinhDong = d0; t.CoDinhCot = Math.Min(3, n);
            for (int i = 0; i < ds.Count; i++)
            {
                int r = d0 + 1 + i;
                t.CaoDong[r] = 20;
                t.Dat(r, 1, i + 1, OGiua);
                for (int c = 0; c < cot.Length; c++) t.Dat(r, c + 2, cot[c].Lay(ds[i]), cot[c].Kieu);
            }
            int rc = d0 + 1 + ds.Count;
            t.CaoDong[rc] = 22;
            int dauCong = Array.FindIndex(cot, x => x.Cong);
            t.GopO(rc, 1, rc, dauCong + 1, "CỘNG", CongChu);
            for (int c = dauCong; c < cot.Length; c++)
            {
                if (!cot[c].Cong) { t.Dat(rc, c + 2, null, CongChu); continue; }
                Cot<T> k = cot[c];
                string f = ds.Count == 0 ? null : "SUM(" + XTrang.O(d0 + 1, c + 2) + ":" + XTrang.O(rc - 1, c + 2) + ")";
                decimal tong = ds.Sum(x => (decimal)k.Lay(x));
                if (f == null) t.Dat(rc, c + 2, tong, CongTien); else t.CongThuc(rc, c + 2, f, tong, CongTien);
            }
            return rc + 1;
        }

        static void ChuKy(XTrang t, DonVi dv, int r, int soCot, params string[] ai)   // cặp: chức danh, họ tên
        {
            // Chia theo bề ngang thật của cột (không theo số cột) để khổ dọc không bị cắt chữ.
            int k = ai.Length / 2, c1 = 1;
            double tong = Enumerable.Range(1, soCot).Sum(c => t.RongCot[c]), don = 0;
            for (int i = 0; i < k; i++)
            {
                int c2 = c1;
                don += t.RongCot[c1];
                while (c2 < soCot - (k - 1 - i) && (i == k - 1 || don + t.RongCot[c2 + 1] / 2 <= tong * (i + 1) / k)) don += t.RongCot[++c2];
                if (i == k - 1) t.GopO(r, c1, r, c2, (dv.DiaDanh == "" ? "" : dv.DiaDanh + ", ") + "ngày ..... tháng ..... năm 20.....", Nghieng);
                t.GopO(r + 1, c1, r + 1, c2, ai[i * 2], GiuaDam);
                t.GopO(r + 6, c1, r + 6, c2, ai[i * 2 + 1], GiuaDam);
                c1 = c2 + 1;
            }
        }

        static string Thang(BangLuongThang b) { return "Tháng " + (b.Thang % 100).ToString("00") + " năm " + b.Thang / 100; }

        public static XSo BangLuong(DuLieu dl, BangLuongThang b)
        {
            var so = new XSo();
            XTrang t = so.Them("Bảng lương " + Ky.Chu(b.Thang).Replace('/', '-'));
            List<KetQua> ds = BoTinh.TinhBang(dl, b);
            int r = Bang(t, dl.DonVi, "BẢNG THANH TOÁN TIỀN LƯƠNG", Thang(b) + " – Công chuẩn: " + So.Dong(b.CongChuan) + " ngày", ds,
                C<KetQua>("Mã NV", 8, k => k.D.Ma), C<KetQua>("Họ và tên", 24, k => k.D.HoTen), C<KetQua>("Phòng ban", 16, k => k.D.PhongBan),
                S<KetQua>("Ngày công", 7, k => k.D.NgayCong),
                T_<KetQua>("Lương chính", k => k.LuongTG), T_<KetQua>("Phụ cấp chức vụ", k => k.PhuCapCV), T_<KetQua>("Phụ cấp khác, khoán", k => k.PhuCapKhac + k.Khoan),
                T_<KetQua>("Tiền ăn ca", k => k.AnCa), T_<KetQua>("Làm thêm, làm đêm", k => k.TienTC + k.TienDem), T_<KetQua>("Thưởng, khác", k => k.D.Thuong + k.D.MienThueKhac),
                T_<KetQua>("Tổng thu nhập", k => k.Tong), T_<KetQua>("BHXH", k => k.Bhxh), T_<KetQua>("BHYT", k => k.Bhyt), T_<KetQua>("BHTN", k => k.Bhtn),
                T_<KetQua>("Đoàn phí công đoàn", k => k.DoanPhi), T_<KetQua>("Thuế TNCN", k => k.Thue), T_<KetQua>("Tạm ứng, trừ khác", k => k.D.TamUng + k.D.KhauTruKhac),
                T_<KetQua>("Thực lĩnh", k => k.ThucLinh), C<KetQua>("Ký nhận", 12, k => null));
            t.Dat(r, 1, "Bằng chữ: " + So.BangChu(ds.Sum(k => k.ThucLinh)), new XKieu { Co = 11, Nghieng = true });
            ChuKy(t, dl.DonVi, r + 2, 20, "NGƯỜI LẬP BIỂU", dl.DonVi.NguoiLap, "KẾ TOÁN TRƯỞNG", dl.DonVi.KeToanTruong, "GIÁM ĐỐC", dl.DonVi.GiamDoc);
            return so;
        }

        public static XSo ChuyenKhoan(DuLieu dl, BangLuongThang b)
        {
            var so = new XSo();
            XTrang t = so.Them("Chuyển khoản");
            t.Ngang = false;
            List<KetQua> ds = BoTinh.TinhBang(dl, b).Where(k => k.ThucLinh > 0 && k.D.SoTaiKhoan != "").ToList();
            int r = Bang(t, dl.DonVi, "DANH SÁCH CHI LƯƠNG QUA NGÂN HÀNG", Thang(b), ds,
                C<KetQua>("Mã NV", 9, k => k.D.Ma), C<KetQua>("Họ và tên", 28, k => k.D.HoTen), C<KetQua>("Số tài khoản", 20, k => k.D.SoTaiKhoan),
                C<KetQua>("Ngân hàng", 24, k => k.D.NganHang), T_<KetQua>("Số tiền", k => k.ThucLinh));
            t.Dat(r, 1, "Bằng chữ: " + So.BangChu(ds.Sum(k => k.ThucLinh)), new XKieu { Co = 11, Nghieng = true });
            ChuKy(t, dl.DonVi, r + 2, 6, "NGƯỜI LẬP BIỂU", dl.DonVi.NguoiLap, "KẾ TOÁN TRƯỞNG", dl.DonVi.KeToanTruong, "GIÁM ĐỐC", dl.DonVi.GiamDoc);
            return so;
        }

        public static XSo ThueThang(DuLieu dl, BangLuongThang b)
        {
            var so = new XSo();
            XTrang t = so.Them("Thuế TNCN");
            List<KetQua> ds = BoTinh.TinhBang(dl, b);
            int r = Bang(t, dl.DonVi, "BẢNG TÍNH THUẾ THU NHẬP CÁ NHÂN", Thang(b), ds,
                C<KetQua>("Mã NV", 8, k => k.D.Ma), C<KetQua>("Họ và tên", 24, k => k.D.HoTen), C<KetQua>("MST / CCCD", 16, k => k.D.MaSoThue),
                C<KetQua>("Loại lao động", 16, k => NhapNhanVien.TenLoai[(int)k.D.Loai]),
                T_<KetQua>("Tổng thu nhập", k => k.Tong), T_<KetQua>("Không chịu thuế, miễn thuế", k => k.MienThue), T_<KetQua>("Thu nhập chịu thuế", k => k.ChiuThue),
                T_<KetQua>("Bảo hiểm bắt buộc", k => k.BhNld), T_<KetQua>("Giảm trừ bản thân", k => k.GiamTruBT), S<KetQua>("Số NPT", 6, k => k.D.SoNPT),
                T_<KetQua>("Giảm trừ người phụ thuộc", k => k.GiamTruNPT), T_<KetQua>("Giảm trừ khác", k => k.D.GiamTruKhac),
                T_<KetQua>("Thu nhập tính thuế", k => k.TinhThue), T_<KetQua>("Thuế TNCN khấu trừ", k => k.Thue));
            ChuKy(t, dl.DonVi, r + 1, 15, "NGƯỜI LẬP BIỂU", dl.DonVi.NguoiLap, "KẾ TOÁN TRƯỞNG", dl.DonVi.KeToanTruong, "GIÁM ĐỐC", dl.DonVi.GiamDoc);
            return so;
        }

        public static XSo BaoHiem(DuLieu dl, BangLuongThang b)
        {
            var so = new XSo();
            XTrang t = so.Them("Bảo hiểm");
            MucLuat m = dl.LuatCua(b);
            List<KetQua> ds = BoTinh.TinhBang(dl, b).Where(k => k.CoBH).ToList();
            Func<string, decimal, string> pt = (a, v) => a + " " + So.Dong(v) + "%";
            int r = Bang(t, dl.DonVi, "BẢNG TRÍCH NỘP BẢO HIỂM BẮT BUỘC", Thang(b), ds,
                C<KetQua>("Mã NV", 8, k => k.D.Ma), C<KetQua>("Họ và tên", 24, k => k.D.HoTen), C<KetQua>("Phòng ban", 16, k => k.D.PhongBan),
                T_<KetQua>("Lương đóng BHXH, BHYT", k => k.NenBH), T_<KetQua>("Lương đóng BHTN", k => k.NenBHTN),
                T_<KetQua>(pt("NLĐ: BHXH", m.BhxhNld), k => k.Bhxh), T_<KetQua>(pt("NLĐ: BHYT", m.BhytNld), k => k.Bhyt), T_<KetQua>(pt("NLĐ: BHTN", m.BhtnNld), k => k.Bhtn),
                T_<KetQua>("Cộng NLĐ đóng", k => k.BhNld),
                T_<KetQua>(pt("DN: BHXH", m.BhxhDn), k => k.BhxhDn), T_<KetQua>(pt("DN: BHYT", m.BhytDn), k => k.BhytDn), T_<KetQua>(pt("DN: BHTN", m.BhtnDn), k => k.BhtnDn),
                T_<KetQua>("Cộng DN đóng", k => k.BhDn), T_<KetQua>("Tổng nộp cơ quan BHXH", k => k.BhNld + k.BhDn));
            ChuKy(t, dl.DonVi, r + 1, 15, "NGƯỜI LẬP BIỂU", dl.DonVi.NguoiLap, "KẾ TOÁN TRƯỞNG", dl.DonVi.KeToanTruong, "GIÁM ĐỐC", dl.DonVi.GiamDoc);
            return so;
        }

        /// <summary>Đoàn phí + kinh phí công đoàn, kèm phần để lại cơ sở và nộp cấp trên.</summary>
        public class TongCD
        {
            public int DoanVien;
            public decimal DoanPhi, DoanPhiGiu, KinhPhi, KinhPhiGiu, QuyLuong;
            public decimal DoanPhiNop { get { return DoanPhi - DoanPhiGiu; } }
            public decimal KinhPhiNop { get { return KinhPhi - KinhPhiGiu; } }
        }

        public static TongCD TinhCD(DuLieu dl, BangLuongThang b)
        {
            MucLuat m = dl.LuatCua(b);
            List<KetQua> ds = BoTinh.TinhBang(dl, b);
            var c = new TongCD
            {
                DoanVien = ds.Count(k => k.D.DoanVien), DoanPhi = ds.Sum(k => k.DoanPhi),
                KinhPhi = ds.Sum(k => k.KinhPhiCD), QuyLuong = ds.Sum(k => k.NenBH)
            };
            c.DoanPhiGiu = BoTinh.Tron(c.DoanPhi * m.GiuLaiDoanPhi / 100);
            c.KinhPhiGiu = BoTinh.Tron(c.KinhPhi * m.GiuLaiKinhPhi / 100);
            return c;
        }

        public static XSo CongDoan(DuLieu dl, BangLuongThang b)
        {
            var so = new XSo();
            XTrang t = so.Them("Công đoàn");
            t.Ngang = false;
            MucLuat m = dl.LuatCua(b);
            List<KetQua> ds = BoTinh.TinhBang(dl, b).Where(k => k.D.DoanVien || k.KinhPhiCD > 0).ToList();
            int r = Bang(t, dl.DonVi, "BẢNG THU ĐOÀN PHÍ VÀ KINH PHÍ CÔNG ĐOÀN", Thang(b), ds,
                C<KetQua>("Mã NV", 8, k => k.D.Ma), C<KetQua>("Họ và tên", 25, k => k.D.HoTen), C<KetQua>("Phòng ban", 17, k => k.D.PhongBan),
                C<KetQua>("Đoàn viên", 8, k => k.D.DoanVien ? "x" : ""),
                T_<KetQua>("Lương đóng BHXH", k => k.NenBH), T_<KetQua>("Đoàn phí " + So.Dong(m.DoanPhi) + "% (người LĐ)", k => k.DoanPhi),
                T_<KetQua>("Kinh phí " + So.Dong(m.KinhPhiCD) + "% (đơn vị)", k => k.KinhPhiCD));
            TongCD c = TinhCD(dl, b);
            r++;
            t.GopO(r, 1, r, 4, "Phân phối nguồn thu", Dau);
            t.GopO(r, 5, r, 6, "Để lại công đoàn cơ sở", Dau);
            t.Dat(r, 7, "Nộp cấp trên", Dau);
            t.Dat(r, 8, "Tổng thu", Dau);
            t.CaoDong[r] = 32;
            t.GopO(r + 1, 1, r + 1, 4, "Đoàn phí (để lại " + So.Dong(m.GiuLaiDoanPhi) + "%)", O);
            t.GopO(r + 1, 5, r + 1, 6, c.DoanPhiGiu, OTien); t.Dat(r + 1, 7, c.DoanPhiNop, OTien); t.Dat(r + 1, 8, c.DoanPhi, OTien);
            t.GopO(r + 2, 1, r + 2, 4, "Kinh phí công đoàn (để lại " + So.Dong(m.GiuLaiKinhPhi) + "%)", O);
            t.GopO(r + 2, 5, r + 2, 6, c.KinhPhiGiu, OTien); t.Dat(r + 2, 7, c.KinhPhiNop, OTien); t.Dat(r + 2, 8, c.KinhPhi, OTien);
            ChuKy(t, dl.DonVi, r + 4, 8, "NGƯỜI LẬP BIỂU", dl.DonVi.NguoiLap, "KẾ TOÁN TRƯỞNG", dl.DonVi.KeToanTruong, "CHỦ TỊCH CÔNG ĐOÀN", dl.DonVi.ChuTichCD);
            return so;
        }

        public static XSo QuyetToanNam(DuLieu dl, int nam)
        {
            var so = new XSo();
            XTrang t = so.Them("Quyết toán " + nam);
            List<DongQuyetToan> ds = BoTinh.QuyetToan(dl, nam);
            int thang = dl.Bang.Count(b => b.Thang / 100 == nam);
            int r = Bang(t, dl.DonVi, "BẢNG QUYẾT TOÁN THUẾ THU NHẬP CÁ NHÂN NĂM " + nam,
                thang < 12 ? "Tạm tính: mới có " + thang + "/12 tháng" : "Đủ 12 tháng", ds,
                C<DongQuyetToan>("Mã NV", 8, q => q.D.Ma), C<DongQuyetToan>("Họ và tên", 24, q => q.D.HoTen), C<DongQuyetToan>("MST / CCCD", 16, q => q.D.MaSoThue),
                S<DongQuyetToan>("Số tháng", 7, q => q.SoThang),
                T_<DongQuyetToan>("Thu nhập chịu thuế", q => q.ChiuThue), T_<DongQuyetToan>("Bảo hiểm bắt buộc", q => q.BaoHiem),
                T_<DongQuyetToan>("Giảm trừ bản thân", q => q.GiamTruBT), T_<DongQuyetToan>("Giảm trừ người phụ thuộc", q => q.GiamTruNPT), T_<DongQuyetToan>("Giảm trừ khác", q => q.GiamTruKhac),
                T_<DongQuyetToan>("Thu nhập tính thuế", q => q.TinhThue), T_<DongQuyetToan>("Thuế phải nộp cả năm", q => q.PhaiNop), T_<DongQuyetToan>("Thuế đã khấu trừ", q => q.DaKhauTru),
                T_<DongQuyetToan>("Còn phải nộp", q => Math.Max(0, q.ChenhLech)), T_<DongQuyetToan>("Nộp thừa", q => Math.Max(0, -q.ChenhLech)));
            t.Dat(r, 1, "Chỉ gồm người có HĐLĐ từ 3 tháng và thu nhập trả tại đơn vị. Người có thu nhập nơi khác, không đủ điều kiện ủy quyền thì tự quyết toán.", new XKieu { Co = 10, Nghieng = true });
            ChuKy(t, dl.DonVi, r + 2, 15, "NGƯỜI LẬP BIỂU", dl.DonVi.NguoiLap, "KẾ TOÁN TRƯỞNG", dl.DonVi.KeToanTruong, "GIÁM ĐỐC", dl.DonVi.GiamDoc);
            return so;
        }

        /// <summary>Phiếu lương: mỗi người 1 trang tính riêng, khổ A4 dọc.</summary>
        public static XSo PhieuLuong(DuLieu dl, BangLuongThang b, IEnumerable<KetQua> ds)
        {
            var so = new XSo();
            foreach (KetQua k in ds)
            {
                DongLuong d = k.D;
                XTrang t = so.Them(d.Ma + " " + d.HoTen);
                t.Ngang = false;
                t.RongCot[1] = 46; t.RongCot[2] = 14; t.RongCot[3] = 20;
                t.Dat(1, 1, dl.DonVi.Ten.ToUpper(), new XKieu { Co = 11, Dam = true });
                t.GopO(3, 1, 3, 3, "PHIẾU LƯƠNG", Tua);
                t.GopO(4, 1, 4, 3, Thang(b), Nghieng);
                t.Dat(6, 1, "Họ và tên: " + d.HoTen, new XKieu { Co = 12, Dam = true });
                t.Dat(6, 2, "Mã NV: " + d.Ma, Thuong);
                t.Dat(7, 1, "Phòng ban: " + d.PhongBan, Thuong);
                t.Dat(7, 2, "Chức vụ: " + d.ChucVu, Thuong);
                int r = 9;
                Action<string, string, decimal, bool> dong = (ten, sl, tien, dam) =>
                {
                    t.Dat(r, 1, ten, O.Voi(x => x.Dam = dam));
                    t.Dat(r, 2, sl, OGiua);
                    t.Dat(r, 3, tien, OTien.Voi(x => x.Dam = dam));
                    t.CaoDong[r] = 20;
                    r++;
                };
                Action<string, string, decimal> co = (ten, sl, tien) => { if (tien != 0) dong(ten, sl, tien, false); };
                t.Dat(r, 1, "Khoản mục", Dau); t.Dat(r, 2, "Số lượng", Dau); t.Dat(r, 3, "Số tiền (đồng)", Dau); r++;
                dong("Lương chính", So.Dong(d.NgayCong) + "/" + So.Dong(b.CongChuan) + " công", k.LuongTG, false);
                co("Phụ cấp chức vụ", "", k.PhuCapCV);
                co("Phụ cấp khác", "", k.PhuCapKhac);
                co("Khoán không chịu thuế", "", k.Khoan);
                co("Tiền ăn ca", "", k.AnCa);
                co("Làm thêm giờ", So.Dong(d.TongGioTC) + " giờ", k.TienTC);
                co("Phụ trội làm đêm", So.Dong(d.GioDem) + " giờ", k.TienDem);
                co("Thưởng, thu nhập khác", "", d.Thuong + d.MienThueKhac);
                dong("A. TỔNG THU NHẬP", "", k.Tong, true);
                co("BHXH", "", k.Bhxh);
                co("BHYT", "", k.Bhyt);
                co("BHTN", "", k.Bhtn);
                co("Đoàn phí công đoàn", "", k.DoanPhi);
                co("Thuế thu nhập cá nhân", "", k.Thue);
                co("Tạm ứng", "", d.TamUng);
                co("Khấu trừ khác", "", d.KhauTruKhac);
                dong("B. TỔNG CÁC KHOẢN TRỪ", "", k.TongTru, true);
                dong("THỰC LĨNH (A − B)", "", k.ThucLinh, true);
                t.GopO(r, 1, r, 3, "Bằng chữ: " + So.BangChu(k.ThucLinh), new XKieu { Co = 11, Nghieng = true, XuongDong = true });
                t.CaoDong[r] = 32;
                r += 2;
                t.Dat(r++, 1, "Cách tính thuế TNCN", new XKieu { Co = 11, Dam = true });
                foreach (string s in GiaiThichThue(k, dl.LuatCua(b)))
                {
                    t.GopO(r, 1, r, 3, s, new XKieu { Co = 10.5, XuongDong = true });
                    t.CaoDong[r++] = 17;
                }
                if (d.GhiChuThang != "") t.GopO(r + 1, 1, r + 1, 3, "Ghi chú: " + d.GhiChuThang, new XKieu { Co = 11, XuongDong = true });
            }
            return so;
        }

        /// <summary>Diễn giải từng bước tính thuế, dùng cho phiếu lương và khung chi tiết trên màn hình.</summary>
        public static List<string> GiaiThichThue(KetQua k, MucLuat m)
        {
            var s = new List<string>();
            s.Add("Thu nhập chịu thuế = " + So.Dong(k.Tong) + " − " + So.Dong(k.MienThue) + " (không chịu thuế) = " + So.Dong(k.ChiuThue));
            if (k.D.Loai == LoaiNV.HopDong)
            {
                s.Add("Giảm trừ = bảo hiểm " + So.Dong(k.BhNld) + " + bản thân " + So.Dong(k.GiamTruBT) + " + " + k.D.SoNPT + " người phụ thuộc " + So.Dong(k.GiamTruNPT)
                      + (k.D.GiamTruKhac > 0 ? " + khác " + So.Dong(k.D.GiamTruKhac) : ""));
                s.Add("Thu nhập tính thuế = " + So.Dong(k.TinhThue) + " → thuế lũy tiến = " + So.Dong(k.Thue));
            }
            else if (k.D.Loai == LoaiNV.KhongCuTru) s.Add("Không cư trú: " + So.Dong(m.ThueKhongCuTru) + "% × " + So.Dong(k.TinhThue) + " = " + So.Dong(k.Thue));
            else if (k.TinhThue > 0) s.Add("Vãng lai: " + So.Dong(m.ThueVangLai) + "% × " + So.Dong(k.TinhThue) + " = " + So.Dong(k.Thue));
            else s.Add(k.D.CamKet ? "Vãng lai: đã có cam kết, tạm chưa khấu trừ" : "Vãng lai: dưới ngưỡng " + So.Dong(m.NguongVangLai) + ", không khấu trừ");
            return s;
        }
    }
}
