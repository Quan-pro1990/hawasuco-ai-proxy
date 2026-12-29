using System;
using System.IO;
using System.Linq;

namespace TinhLuong
{
    /// <summary>Kiểm tra bộ tính bằng các ví dụ tính tay. Trả mã 1 nếu có mục sai.</summary>
    static class KiemTra
    {
        static int sai, dem;

        static void Bang(string ten, object thuc, object mong)
        {
            dem++;
            bool ok = Equals(thuc, mong);
            if (!ok) { sai++; Console.WriteLine("SAI  " + ten + ": được " + thuc + ", đúng phải là " + mong); }
        }

        static DongLuong Nv(decimal luong, int npt)
        {
            return new DongLuong { Id = "1", Ma = "1", HoTen = "A", Luong = luong, SoNPT = npt, NgayCong = 22 };
        }

        static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var dl = new DuLieu { Luat = MucLuat.MacDinh() };
            MucLuat m = dl.LuatCua(202701);
            var b = new BangLuongThang { Thang = 202701, CongChuan = 22 };

            // biểu thuế 5 bậc tại các mốc
            Bang("thuế 0", BoTinh.ThueLuyTien(0, m, 1), 0m);
            Bang("thuế 10tr", BoTinh.ThueLuyTien(10000000, m, 1), 500000m);
            Bang("thuế 30tr", BoTinh.ThueLuyTien(30000000, m, 1), 2500000m);
            Bang("thuế 60tr", BoTinh.ThueLuyTien(60000000, m, 1), 8500000m);
            Bang("thuế 100tr", BoTinh.ThueLuyTien(100000000, m, 1), 20500000m);
            Bang("thuế 120tr", BoTinh.ThueLuyTien(120000000, m, 1), 27500000m);
            Bang("thuế năm 120tr", BoTinh.ThueLuyTien(120000000, m, 12), 6000000m);

            // lương 30tr, 1 NPT: BH 3.150.000; tính thuế 30 - 3,15 - 15,5 - 6,2 = 5,15tr → 257.500
            KetQua k = BoTinh.Tinh(Nv(30000000, 1), b, m, 3);
            Bang("BH 30tr", k.BhNld, 3150000m);
            Bang("BH DN 30tr", k.BhDn, 6450000m);
            Bang("tính thuế", k.TinhThue, 5150000m);
            Bang("thuế", k.Thue, 257500m);
            Bang("đoàn phí", k.DoanPhi, 150000m);
            Bang("KPCĐ", k.KinhPhiCD, 600000m);
            Bang("thực lĩnh", k.ThucLinh, 30000000m - 3150000 - 257500 - 150000);

            // lương 100tr: trần BHXH 50,6tr; trần BHTN 20 × 4,45 = 89tr; đoàn phí chạm trần 253.000
            k = BoTinh.Tinh(Nv(100000000, 0), b, m, 3);
            Bang("trần BHXH", k.NenBH, 50600000m);
            Bang("trần BHTN", k.NenBHTN, 89000000m);
            Bang("BH trần", k.BhNld, 4048000m + 759000 + 890000);
            Bang("trần đoàn phí", k.DoanPhi, 253000m);
            Bang("KPCĐ theo trần", k.KinhPhiCD, 1012000m);

            // tăng ca 10 giờ ngày thường, lương 17,6tr → 100.000đ/giờ → 1,5tr miễn thuế; ăn ca 1,3tr miễn 1,2tr
            DongLuong d = Nv(17600000, 0);
            d.TcThuong = 10; d.GioDem = 8; d.AnCa = 1300000;
            k = BoTinh.Tinh(d, b, m, 3);
            Bang("tiền TC", k.TienTC, 1500000m);
            Bang("tiền đêm", k.TienDem, 240000m);
            Bang("chịu thuế", k.ChiuThue, 17700000m);
            d.TcChiuThue = 500000;
            Bang("TC vượt chịu thuế", BoTinh.Tinh(d, b, m, 3).ChiuThue, 18200000m);

            // nghỉ không lương 14 ngày → không đóng BH, đoàn phí, KPCĐ; 13 ngày → vẫn đóng
            d = Nv(11000000, 0); d.NgayCong = 8;
            k = BoTinh.Tinh(d, b, m, 3);
            Bang("nghỉ 14 lương", k.LuongTG, 4000000m);
            Bang("nghỉ 14 BH", k.BhNld + k.DoanPhi + k.KinhPhiCD, 0m);
            d.NgayCong = 9;
            Bang("nghỉ 13 BH", BoTinh.Tinh(d, b, m, 3).BhNld, 1155000m);
            d.NgayCong = 8; d.CheDoBH = CheDoBH.CoDong;
            Bang("ép đóng BH", BoTinh.Tinh(d, b, m, 3).BhNld, 1155000m);

            // vãng lai: ngưỡng 5tr, cam kết; tháng 6/2026 ngưỡng 2tr
            d = Nv(5000000, 0); d.Loai = LoaiNV.VangLai; d.DongBHXH = d.DongBHTN = d.DoanVien = false;
            Bang("vãng lai 5tr", BoTinh.Tinh(d, b, m, 3).Thue, 500000m);
            d.CamKet = true;
            Bang("vãng lai cam kết", BoTinh.Tinh(d, b, m, 3).Thue, 0m);
            d.CamKet = false; d.Luong = 4999000;
            Bang("vãng lai dưới ngưỡng", BoTinh.Tinh(d, b, m, 3).Thue, 0m);
            Bang("vãng lai 6/2026", BoTinh.Tinh(d, new BangLuongThang { Thang = 202606, CongChuan = 22 }, dl.LuatCua(202606), 3).Thue, 499900m);
            d.Loai = LoaiNV.KhongCuTru; d.Luong = 20000000;
            Bang("không cư trú", BoTinh.Tinh(d, b, m, 3).Thue, 4000000m);

            // đoàn viên không đóng BHXH: 0,5% lương cơ sở
            d = Nv(10000000, 0); d.DongBHXH = false;
            Bang("đoàn phí không BHXH", BoTinh.Tinh(d, b, m, 3).DoanPhi, 12650m);

            // mốc áp dụng
            Bang("LCS 6/2026", dl.LuatCua(202606).LuongCoSo, 2340000m);
            Bang("LCS 7/2026", dl.LuatCua(202607).LuongCoSo, 2530000m);
            Bang("vùng 12/2026", dl.LuatCua(202612).Vung3, 4140000m);

            // tạo bảng, người nghỉ / vào giữa tháng, chốt không đổi theo cài đặt, quyết toán
            dl.NhanVien.Add(new NhanVien { Id = "a", Ma = "01", HoTen = "A", Luong = 40000000 });
            dl.NhanVien.Add(new NhanVien { Id = "b", Ma = "02", HoTen = "B", Luong = 10000000, NgayNghi = new DateTime(2027, 1, 1) });
            dl.NhanVien.Add(new NhanVien { Id = "c", Ma = "03", HoTen = "C", Luong = 10000000, NgayVao = new DateTime(2027, 1, 18) });
            BangLuongThang t1 = dl.TaoBang(202701);
            Bang("công chuẩn 1/2027", t1.CongChuan, 21m);
            Bang("số người", t1.Dong.Count, 2);
            Bang("công người mới", t1.Dong[1].NgayCong, 10m);
            decimal thue1 = BoTinh.TinhBang(dl, t1)[0].Thue;   // 40 - 4,2 - 15,5 = 20,3tr → 1.530.000
            Bang("thuế 40tr", thue1, 1530000m);
            t1.DaChot = true; t1.LuatChot = m.Chep(); t1.VungChot = 3;
            m.GiamTruBanThan = 0;
            Bang("đã chốt giữ nguyên", BoTinh.TinhBang(dl, t1)[0].Thue, 1530000m);
            m.GiamTruBanThan = 15500000;
            t1.DaChot = false;
            for (int t = 202702; t <= 202712; t++) dl.TaoBang(t);
            DongQuyetToan q = BoTinh.QuyetToan(dl, 2027).First(x => x.D.Id == "a");
            Bang("QT đều 12 tháng: chênh 0", q.ChenhLech, 0m);
            dl.TimBang(202712).Dong[0].Thuong = 60000000;   // thưởng dồn 1 tháng → khấu trừ tháng cao hơn, quyết toán được hoàn
            q = BoTinh.QuyetToan(dl, 2027).First(x => x.D.Id == "a");
            Bang("QT tính thuế", q.TinhThue, 20300000m * 12 + 60000000);
            Bang("QT phải nộp", q.PhaiNop, 24360000m);
            Bang("QT đã khấu trừ", q.DaKhauTru, 1530000m * 11 + 14590000);

            // đọc số, đọc chữ
            decimal v;
            Bang("đọc 1.500.000", So.TryTien("1.500.000", out v) ? v : -1, 1500000m);
            Bang("đọc 7,5", So.TryTien("7,5", out v) ? v : -1, 7.5m);
            Bang("không nhận âm", So.TryTien("-5", out v), false);
            Bang("chữ", So.BangChu(26442500), "Hai mươi sáu triệu bốn trăm bốn mươi hai nghìn năm trăm đồng");
            Bang("chữ 2", So.BangChu(1005021), "Một triệu không trăm lẻ năm nghìn không trăm hai mươi mốt đồng");
            Bang("chữ 3", So.BangChu(15000000), "Mười lăm triệu đồng");

            // lưu, đọc lại, hỏng file chính thì lấy .bak
            string dir = Path.Combine(Path.GetTempPath(), "tl" + Guid.NewGuid().ToString("N"));
            var kho = new KhoDuLieu(dir) { DuLieu = dl };
            kho.Luu(); kho.Luu();
            kho = new KhoDuLieu(dir);
            Bang("lưu: số bảng", kho.DuLieu.Bang.Count, 12);
            Bang("lưu: tính lại", BoTinh.QuyetToan(kho.DuLieu, 2027)[0].DaKhauTru, q.DaKhauTru);
            Bang("lưu: ngày", kho.DuLieu.NhanVien[2].NgayVao, (DateTime?)new DateTime(2027, 1, 18));
            Bang("lưu: mốc luật", kho.DuLieu.Luat.Count, 3);
            File.WriteAllText(kho.DuongDan, "hong");
            Bang("đọc bản .bak", new KhoDuLieu(dir).DuLieu.Bang.Count, 12);

            // Excel: xuất rồi nhập lại hồ sơ
            string xls = Path.Combine(dir, "nv.xlsx");
            NhapNhanVien.XuatMau(dl).Luu(xls);
            var dl2 = new DuLieu { Luat = MucLuat.MacDinh() };
            NhapNhanVien.KetQuaNhap kn = NhapNhanVien.Nhap(dl2, xls);
            Bang("nhập: lỗi", string.Join(";", kn.Loi), "");
            Bang("nhập: số người", dl2.NhanVien.Count, 3);
            Bang("nhập: lương", dl2.NhanVien[0].Luong, 40000000m);
            Bang("nhập: ngày vào", dl2.NhanVien[2].NgayVao, (DateTime?)new DateTime(2027, 1, 18));
            Bang("nhập: đoàn viên", dl2.NhanVien[0].DoanVien, true);
            kn = NhapNhanVien.Nhap(dl2, xls);
            Bang("nhập lại: cập nhật, không trùng", dl2.NhanVien.Count + "/" + kn.CapNhat, "3/3");
            Directory.Delete(dir, true);

            Console.WriteLine((dem - sai) + "/" + dem + " mục đúng");
            return sai == 0 ? 0 : 1;
        }
    }
}
