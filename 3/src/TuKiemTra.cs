using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Tự kiểm tra bộ tính không cần mở giao diện:  BaoCaoSXKD.exe --tu-kiem-tra [đường dẫn thatthoat.xml] [thư mục ghi file thử]
    /// Dùng thư mục tạm, không đụng dữ liệu thật.
    /// </summary>
    static class TuKiemTra
    {
        static int loi;

        static void Bang(string ten, double? a, double? b)
        {
            bool ok = a.HasValue == b.HasValue && (!a.HasValue || Math.Abs(a.Value - b.Value) < 1e-6 * Math.Max(1, Math.Abs(b.Value)));
            Console.WriteLine((ok ? "  ok   " : "  SAI  ") + ten + ": " + (a.HasValue ? a.Value.ToString("R") : "null") + (ok ? "" : "  (mong đợi " + (b.HasValue ? b.Value.ToString("R") : "null") + ")"));
            if (!ok) loi++;
        }

        static void Dung(string ten, bool ok)
        {
            Console.WriteLine((ok ? "  ok   " : "  SAI  ") + ten);
            if (!ok) loi++;
        }

        public static int Chay(string[] args)
        {
            string fileTT = args.Length > 0 ? args[0] : "";
            string ra = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "sxkd-kiemtra");
            string dir = Path.Combine(Path.GetTempPath(), "sxkd-kiemtra-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(ra);
            var kho = new KhoDuLieu(dir);
            kho.Doc();
            DuLieu d = kho.DuLieu;
            d.CaiDat.FileThatThoat = fileTT;
            var p = new PhienLam(kho);
            BoTinh bt = p.Bt;
            Console.WriteLine("Danh mục mẫu: " + d.ChiTieu.Count(c => !c.LaNhom) + " chỉ tiêu, " + d.DonVi.Count + " đơn vị");
            foreach (ChiTieu c in d.ChiTieu.Where(c => c.CachCoSo == CachCoSo.CongThuc))
                Dung("công thức " + c.Ma + " = " + c.CongThuc + " hợp lệ", BoTinh.KiemTraCongThuc(d, c, c.CongThuc) == null);

            Func<string, ChiTieu> ma = m => d.TimChiTieu(m);
            int d1 = d.DonVi[0].Id, d2 = d.DonVi[1].Id;

            // ---- nhập 3 tháng của năm 2026 + cùng kỳ 2025
            foreach (int t in new[] { 1, 2, 3 })
            {
                KyBaoCao k = d.TaoKy(2026, t);
                d.Dat(ma("A3").Id, d1, k.SoThu, 1000 * t);
                d.Dat(ma("A3").Id, d2, k.SoThu, 500);
                d.Dat(ma("B3").Id, d1, k.SoThu, 9000000 * t);
                d.Dat(ma("B3").Id, d2, k.SoThu, 4000000);
                d.Dat(ma("B5").Id, d1, k.SoThu, 8000000 * t);
                d.Dat(ma("B5").Id, d2, k.SoThu, 4000000);
                d.Dat(ma("B8").Id, d1, k.SoThu, 10000 + t);
                d.Dat(ma("B8").Id, d2, k.SoThu, 5000 + t);
                d.Dat(ma("D1").Id, 0, k.SoThu, 100 * t);
                d.Dat(ma("D2").Id, 0, k.SoThu, 80 * t);
                d.Dat(ma("D5").Id, 0, k.SoThu, 9 + t);
            }
            KyBaoCao ck = d.TaoKy(2025, 3);
            d.Dat(ma("B3").Id, d1, ck.SoThu, 20000000);
            d.DatKeHoach(ma("B3").Id, d1, 2026, 120000000);
            d.DatKeHoach(ma("B3").Id, d2, 2026, 60000000);
            d.DatKeHoach(ma("B6").Id, 0, 2026, 95);
            kho.Luu();
            bt.XoaBoNho();
            int t3 = KyBaoCao.TinhSoThu(2026, 3);

            Console.WriteLine("Cộng toàn công ty, công thức, lũy kế:");
            Bang("B3 toàn công ty T3 = 27tr + 4tr", bt.Thang(ma("B3"), 0, t3), 31000000);
            Bang("B6 tỷ lệ thu Đội 1 T3 = 24/27×100", bt.Thang(ma("B6"), d1, t3), 24000000.0 / 27000000 * 100);
            Bang("B6 toàn công ty T3 (tính lại, không cộng)", bt.Thang(ma("B6"), 0, t3), 28000000.0 / 31000000 * 100);
            Bang("B3 lũy kế 1-3 toàn công ty", bt.LuyKe(ma("B3"), 0, t3), 9e6 + 18e6 + 27e6 + 12e6);
            Bang("B6 lũy kế 1-3 (tính lại từ lũy kế)", bt.LuyKe(ma("B6"), 0, t3), (8e6 + 16e6 + 24e6 + 12e6) / (9e6 + 18e6 + 27e6 + 12e6) * 100);
            Bang("B8 khách hàng: lũy kế = số cuối kỳ", bt.LuyKe(ma("B8"), 0, t3), 10003 + 5003);
            Bang("D3 lợi nhuận T3 = 300 − 240", bt.Thang(ma("D3"), 0, t3), 60);
            Bang("D5 thu nhập: lũy kế bình quân", bt.LuyKe(ma("D5"), 0, t3), 11);
            Bang("D1 chỉ cấp công ty: đơn vị trống", bt.Thang(ma("D1"), d1, t3), null);
            Bang("B3 cùng kỳ T3/2025 Đội 1", bt.Thang(ma("B3"), d1, t3 - 12), 20000000);
            Bang("so cùng kỳ B3 (%)", BoTinh.SoSanh(ma("B3"), bt.Thang(ma("B3"), d1, t3), bt.Thang(ma("B3"), d1, t3 - 12)), 135);
            Bang("KH B3 toàn công ty = cộng đơn vị", bt.KeHoach(ma("B3"), 0, 2026), 180000000);
            Bang("% hoàn thành KH B3 1-3", bt.HoanThanh(ma("B3"), 0, t3), 66e6 / 180e6 * 100);
            Bang("B6 so KH: chênh lệch", bt.HoanThanh(ma("B6"), 0, t3), (8e6 + 16e6 + 24e6 + 12e6) / (9e6 + 18e6 + 27e6 + 12e6) * 100 - 95);
            Bang("Quý I = lũy kế 1-3", bt.Gop(ma("B3"), 0, KyGop.Quy(2026, 1)), 66e6);
            var cb = bt.KiemTra(d.TimKy(2026, 3));
            Dung("kiểm tra số liệu báo ô chưa nhập (A5 phèn)", cb.Any(c => c.ChiTieuId == ma("A5").Id && c.NoiDung.StartsWith("Chưa nhập")));

            Console.WriteLine("Công thức:");
            string l;
            Dung("bắt lỗi cú pháp", BieuThuc.Doc("A1 + * 2", out l) == null && l != null);
            Dung("bắt mã không có", BoTinh.KiemTraCongThuc(d, ma("B4"), "B3 / Z9") != null);
            Dung("bắt vòng tròn", BoTinh.KiemTraCongThuc(d, ma("B3"), "B4 * 2") != null);
            Bang("ngoặc và số lẻ", BieuThuc.Doc("(2 + 3) * 1,5 - -1", out l).Tinh(x => null), 8.5);
            Bang("chia 0 = trống", BieuThuc.Doc("1 / 0", out l).Tinh(x => null), null);

            Console.WriteLine("Lưu / đọc lại:");
            var d2b = KhoDuLieu.DocFile(kho.DuongDan);
            Dung("số ô giữ nguyên (" + d.SoLieu.Count + ")", d2b.SoLieu.Count == d.SoLieu.Count && d2b.KeHoach.Count == d.KeHoach.Count);
            Dung("danh mục giữ nguyên", d2b.ChiTieu.Count == d.ChiTieu.Count && d2b.ChiTieu.Select(c => c.Ma + c.CongThuc + c.CachLuyKe + c.CachCong + c.SoChenhLech).SequenceEqual(d.ChiTieu.Select(c => c.Ma + c.CongThuc + c.CachLuyKe + c.CachCong + c.SoChenhLech)));

            // ---- nối phần mềm thất thoát
            if (File.Exists(fileTT))
            {
                Console.WriteLine("Nối phần mềm thất thoát (" + fileTT + "):");
                p.LienKet.NapNeuCan();
                bt.XoaBoNho();
                Dung("đọc được file", p.LienKet.CoDuLieu);
                TT.DuLieu tt = TT.KhoDuLieu.DocFile(fileTT);
                var btt = new TT.BoTinh(tt);
                TT.ThangBaoCao cuoi = tt.ThangCuoi;
                int so = cuoi.SoThu;
                TT.Muc toan = cuoi.Muc.First(m => m.VaiTro == TT.VaiTro.ToanCongTy);
                TT.Muc doi1 = cuoi.Muc.First(m => m.VaiTro == TT.VaiTro.Doi && TT.Cap1Ops.SoDoi(m.TenMotDong) == 1);
                var kq = btt.Tinh(cuoi);
                Bang("A2 phát ra toàn công ty " + cuoi.Ten, bt.Thang(ma("A2"), 0, so), kq[toan.Id].PhatRa);
                Bang("B1 chuẩn thu toàn công ty", bt.Thang(ma("B1"), 0, so), kq[toan.Id].ChuanThu);
                Bang("B2 tỷ lệ thất thoát toàn công ty", bt.Thang(ma("B2"), 0, so), kq[toan.Id].TyLe);
                Bang("B2 lũy kế toàn công ty", bt.LuyKe(ma("B2"), 0, so), kq[toan.Id].LkTyLe);
                Bang("A2 phát ra Đội 1", bt.Thang(ma("A2"), d1, so), kq[doi1.Id].PhatRa);
                Bang("B2 tỷ lệ Đội 1", bt.Thang(ma("B2"), d1, so), kq[doi1.Id].TyLe);
                double tongDoi = d.DonVi.Sum(x => bt.Thang(ma("A2"), x.Id, so) ?? 0);
                Console.WriteLine("  (tham khảo) cộng phát ra 6 đội = " + tongDoi.ToString("#,##0") + ", toàn công ty = " + (kq[toan.Id].PhatRa ?? 0).ToString("#,##0"));
                if (tt.Cap1.Ky.Count > 0)
                {
                    var tc = new TT.TinhCap1(tt.Cap1);
                    TT.KyCap1 kc = tt.Cap1.Ky.LastOrDefault(k => { var x = tc.Tong(k, TT.TinhCap1.TatCa); return x.SoChuaNhap < x.SoDongHo; });
                    if (kc == null) Console.WriteLine("  (file chưa nhập chỉ số đồng hồ cấp 1 nào — bỏ qua A1)");
                    else {
                    Bang("A1 khai thác cấp 1 toàn công ty " + kc.Ten, bt.Thang(ma("A1"), 0, kc.SoThu), tc.Tong(kc, TT.TinhCap1.TatCa).SanLuong);
                    double? g = bt.Thang(ma("A1.1"), 0, kc.SoThu), m2 = bt.Thang(ma("A1.2"), 0, kc.SoThu);
                    if (g.HasValue || m2.HasValue) Bang("A1 = giếng + nước mặt", (g ?? 0) + (m2 ?? 0), bt.Thang(ma("A1"), 0, kc.SoThu));
                    Bang("A1 lũy kế toàn công ty", bt.LuyKe(ma("A1"), 0, kc.SoThu), tc.Tong(kc, TT.TinhCap1.TatCa).LuyKe);
                    }
                }
                else Console.WriteLine("  (file chưa có số đồng hồ cấp 1)");
                // tạo thêm tháng cuối của file thất thoát để xuất thử có số
                d.TaoKy(cuoi.Nam, cuoi.Thang);
                bt.XoaBoNho();
            }

            Console.WriteLine("Xuất Excel:");
            foreach (KyBaoCao k in d.Ky)
            {
                string f = Path.Combine(ra, "BC_SXKD_" + k.Nam + "_" + k.Thang.ToString("00") + ".xlsx");
                XuatExcel.SoBaoCaoThang(p, k).Luu(f);
                Dung("báo cáo " + k.Ten + " (" + new FileInfo(f).Length + " byte)", new FileInfo(f).Length > 2000);
            }
            string fn = Path.Combine(ra, "SoCaNam_2026.xlsx");
            XuatExcel.SoCaNam(p, 2026).Luu(fn);
            var doc = TT.XlsxReader.Doc(fn);
            Dung("sổ cả năm đọc lại được, " + doc.Count + " trang", doc.Count >= 8);
            kho.Luu();
            File.Copy(kho.DuongDan, Path.Combine(ra, KhoDuLieu.TenFile), true);   // để mở thử giao diện với số liệu mẫu
            try { Directory.Delete(dir, true); } catch (Exception) { }
            Console.WriteLine(loi == 0 ? "TẤT CẢ ĐỀU ĐÚNG" : loi + " KIỂM TRA SAI");
            return loi == 0 ? 0 : 1;
        }
    }
}
