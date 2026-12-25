using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Tự kiểm tra bộ tính không cần mở giao diện:  BaoCaoSXKD.exe --tu-kiem-tra [thatthoat.xml] [thư mục ghi file thử] [sxkd.xml đã nạp từ file báo cáo]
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

        static void Gan(string ten, double? a, double b, double saiSo)
        {
            bool ok = a.HasValue && Math.Abs(a.Value - b) <= saiSo;
            Console.WriteLine((ok ? "  ok   " : "  SAI  ") + ten + ": " + (a.HasValue ? a.Value.ToString("R") : "null") + (ok ? "" : "  (mong đợi " + b.ToString("R") + ")"));
            if (!ok) loi++;
        }

        /// <summary>Đối chiếu dữ liệu đã nạp từ file "SO LIEU BAO CAO SXKD T11" với số trong file (trang T11 và T11.2026).</summary>
        static void KiemTraSoLieuNap(string fileSxkd, string fileTT)
        {
            Console.WriteLine("Số liệu đã nạp từ file báo cáo SXKD (" + fileSxkd + "):");
            string dir = Path.Combine(Path.GetTempPath(), "sxkd-nap-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(dir);
            File.Copy(fileSxkd, Path.Combine(dir, KhoDuLieu.TenFile));
            var kho = new KhoDuLieu(dir);
            kho.Doc();
            kho.DuLieu.CaiDat.FileThatThoat = fileTT;
            var p = new PhienLam(kho);
            p.LienKet.NapNeuCan();
            BoTinh bt = p.Bt;
            bt.XoaBoNho();
            Func<string, ChiTieu> ma = m => kho.DuLieu.TimChiTieu(m);
            int t11 = KyBaoCao.TinhSoThu(2026, 11);
            int doi4 = kho.DuLieu.DonVi.First(x => x.SoDoiThatThoat == 4).Id;
            Gan("KD1 chuẩn thu toàn công ty T11/2026", bt.Thang(ma("KD1"), 0, t11), 1426563, 0.5);
            Gan("KD1 lũy kế 1-11", bt.LuyKe(ma("KD1"), 0, t11), 15563079, 0.5);
            Gan("SX1 phát ra toàn công ty T11", bt.Thang(ma("SX1"), 0, t11), 1742875, 0.5);
            Gan("KD2 tỷ lệ thất thoát T11", bt.Thang(ma("KD2"), 0, t11), 18.1489, 1e-4);
            Gan("KD2 lũy kế 1-11", bt.LuyKe(ma("KD2"), 0, t11), 18.3235, 1e-4);
            Gan("KD2 Đội 4 T11", bt.Thang(ma("KD2"), doi4, t11), 22.5511, 1e-4);
            Gan("KD3 doanh thu tiền nước T11", bt.Thang(ma("KD3"), 0, t11), 13380017300, 0.5);
            Gan("KD3 lũy kế 1-11", bt.LuyKe(ma("KD3"), 0, t11), 146384487200, 0.5);
            Gan("KD3 cùng kỳ T11/2025 Đội 1", bt.Thang(ma("KD3"), kho.DuLieu.DonVi.First(x => x.SoDoiThatThoat == 1).Id, t11 - 12), 3688373000, 0.5);
            Gan("KD5 lắp đặt lũy kế 1-11", bt.LuyKe(ma("KD5"), 0, t11), 12607, 0.5);
            Gan("KD5 kế hoạch năm", bt.KeHoach(ma("KD5"), 0, 2026), 9000, 0.5);
            Gan("KD6 thay TLK T11", bt.Thang(ma("KD6"), 0, t11), 1216, 0.5);
            Gan("KD16 tổng khách hàng T11", bt.Thang(ma("KD16"), 0, t11), 95652, 0.5);
            Gan("SX12 mức dùng điện T11 (W/m³)", bt.Thang(ma("SX12"), 0, t11), 252.8, 0.05);
            Gan("TH6 tỷ lệ thu hoá đơn tháng 11 (trang Thu HĐ)", bt.Thang(ma("TH6"), 0, t11), 92.9408, 1e-4);
            Gan("TH6 tỷ lệ thu hoá đơn lũy kế (bảng 6 trang tháng)", bt.LuyKe(ma("TH6"), 0, t11), 99.2783, 1e-4);
            Gan("TH6 Đội 3 tháng 11", bt.Thang(ma("TH6"), kho.DuLieu.DonVi[2].Id, t11), 85.3758, 1e-4);
            Gan("KD6 thay TLK lũy kế (mục b trang CSKH)", bt.LuyKe(ma("KD6"), 0, t11), 2755, 0.5);
            Gan("LD2 tổng nhân sự T11", bt.Thang(ma("LD2"), 0, t11), 160, 0.5);
            Gan("TC7 tổng doanh thu T11 (1.000đ)", bt.Thang(ma("TC7"), 0, t11), 13556859, 1);
            Gan("TC13 tổng chi phí T11", bt.Thang(ma("TC13"), 0, t11), 12896939, 1);
            Gan("TC14 lợi nhuận trước thuế T11", bt.Thang(ma("TC14"), 0, t11), 659920, 1);
            Gan("TC7 tổng doanh thu lũy kế 1-11 (cột lũy kế trang tổng hợp)", bt.LuyKe(ma("TC7"), 0, t11), 163967413, 1);
            Gan("TC14 lợi nhuận lũy kế 1-11", bt.LuyKe(ma("TC14"), 0, t11), 2219658, 1);
            Gan("TC13 tổng chi phí cùng kỳ lũy kế 2025", bt.LuyKe(ma("TC13"), 0, t11 - 12), 145141669, 1);
            Gan("TC7 kế hoạch năm", bt.KeHoach(ma("TC7"), 0, 2026), 160529270.95, 1);
            Gan("KD2 cùng kỳ T11/2025 Đội 1 (suy từ tỷ lệ cùng kỳ)", bt.Thang(ma("KD2"), kho.DuLieu.DonVi[0].Id, t11 - 12), 19.1152, 0.01);
            Gan("KD6 kế hoạch năm (trang tổng hợp)", bt.KeHoach(ma("KD6"), 0, 2026), 10000, 0.5);
            Gan("MS2 thành tiền mua sỉ lũy kế (cột lũy kế PL9)", bt.LuyKe(ma("MS2"), 0, t11), 23657712, 1);

            Console.WriteLine("Bộ phụ lục tháng 11/2026 (mỗi phụ lục 1 file):");
            List<string> files = new MauPhuLuc(bt, 2026, 11).GhiThuMuc(Path.Combine(dir, "phuluc"));
            Dung("đủ 16 file", files.Count == 16 && files.All(f => new FileInfo(f).Length > 2000));
            var pl3 = TT.XlsxReader.Doc(files.First(f => Path.GetFileName(f).StartsWith("PL03")))[0];
            int dongTong = Enumerable.Range(1, pl3.SoDong).FirstOrDefault(r => pl3.Lay(r, 1) != null && pl3.Lay(r, 1).Text == "Tổng cộng:");
            Dung("PL3 có dòng tổng cộng", dongTong > 0);
            if (dongTong > 0)
            {
                Gan("PL3 tổng phát ra", pl3.So(dongTong, 3), 1742875, 0.5);
                Gan("PL3 tổng thất thoát", pl3.So(dongTong, 4), 316312, 0.5);
                Gan("PL3 tỷ lệ cùng kỳ (±)", pl3.So(dongTong, 8), -2.18, 0.01);
            }

            Console.WriteLine("Nhập theo trạm cấp nước:");
            {
                var dl = kho.DuLieu;
                Dung("đủ " + NhapTramForm.MaTheoTram.Length + " chỉ tiêu phụ lục tách theo trạm (PL2a, 2b, 3, 4, 5, 7, 8c)", NhapTramForm.MaTheoTram.Length == 30 && NhapTramForm.MaTheoTram.All(m => dl.TimChiTieu(m) != null));
                DonVi doi2 = dl.DonVi.First(x => x.SoDoiThatThoat == 2);
                DonVi tx = dl.KhuVucCua(doi2.Id).First();
                int t12 = KyBaoCao.TinhSoThu(2026, 12);
                if (dl.TimKy(t12) == null) dl.TaoKy(2026, 12);
                double? doiTruoc = bt.Thang(ma("SX1"), doi2.Id, t12);
                double? lkTruoc = bt.LuyKe(ma("SX1"), tx.Id, t12);
                dl.Dat(ma("SX1").Id, tx.Id, t12, 12345);
                bt.XoaBoNho();
                Dung("nhập SX1 tháng 12 của trạm " + tx.Ten + ": số đội giữ nguyên, lũy kế trạm cộng thêm", bt.Thang(ma("SX1"), doi2.Id, t12) == doiTruoc
                    && bt.Thang(ma("SX1"), tx.Id, t12) == 12345 && bt.LuyKe(ma("SX1"), tx.Id, t12) == (lkTruoc ?? 0) + 12345);
                dl.Dat(ma("SX1").Id, tx.Id, t12, null);
                bt.XoaBoNho();
                // Đội tự cộng khi đủ trạm, thiếu trạm thì giữ số đội
                var tramD2 = dl.KhuVucCua(doi2.Id).Where(x => !x.Ngung).ToList();
                ChiTieu k11 = ma("KD11");
                var cu = tramD2.Select(x => dl.Lay(k11.Id, x.Id, t12)).ToList();
                double? doiCu = dl.Lay(k11.Id, doi2.Id, t12);
                foreach (DonVi x in tramD2) dl.Dat(k11.Id, x.Id, t12, null);
                dl.Dat(k11.Id, tramD2[0].Id, t12, 7);
                bool doiGiu = !NhapTramForm.CongVaoDoi(dl, k11, tramD2[0].Id, t12) && dl.Lay(k11.Id, doi2.Id, t12) == doiCu;
                for (int q = 0; q < tramD2.Count; q++) { dl.Dat(k11.Id, tramD2[q].Id, t12, 7 + q); NhapTramForm.CongVaoDoi(dl, k11, tramD2[q].Id, t12); }
                double tongMoi = Enumerable.Range(0, tramD2.Count).Sum(q => 7.0 + q);
                Dung("nhập KD11 theo trạm: thiếu trạm giữ số đội, đủ " + tramD2.Count + " trạm thì đội = " + tongMoi, doiGiu && dl.Lay(k11.Id, doi2.Id, t12) == tongMoi);
                // phát ra đội = tổng các trạm - súc xả mạng lưới (SX13 của đội)
                ChiTieu sx1 = ma("SX1"), sx13 = ma("SX13");
                var cuPr = tramD2.Select(x => dl.Lay(sx1.Id, x.Id, t12)).ToList();
                double? doiPr = dl.Lay(sx1.Id, doi2.Id, t12), doiSx = dl.Lay(sx13.Id, doi2.Id, t12);
                dl.Dat(sx1.Id, tramD2[0].Id, t12, 186031); dl.Dat(sx1.Id, tramD2[1].Id, t12, 40512);
                dl.Dat(sx13.Id, doi2.Id, t12, 1500);
                NhapTramForm.CongDoi(dl, sx1, doi2.Id, t12);
                Dung("nước phát ra đội 2 = 186.031 + 40.512 - súc xả 1.500 = 225.043", dl.Lay(sx1.Id, doi2.Id, t12) == 225043);
                for (int q = 0; q < tramD2.Count; q++) dl.Dat(sx1.Id, tramD2[q].Id, t12, cuPr[q]);
                dl.Dat(sx1.Id, doi2.Id, t12, doiPr); dl.Dat(sx13.Id, doi2.Id, t12, doiSx);
                for (int q = 0; q < tramD2.Count; q++) dl.Dat(k11.Id, tramD2[q].Id, t12, cu[q]);
                dl.Dat(k11.Id, doi2.Id, t12, doiCu);
                bt.XoaBoNho();
            }

            Console.WriteLine("Dashboard toàn màn hình:");
            p.ChonKy(kho.DuLieu.TimKy(t11));
            using (var db = new DashboardForm(p))
                for (int t = 0; t < 4; t++)
                {
                    string anh = Path.Combine(dir, "dashboard-" + (t + 1) + ".png");
                    db.LuuAnh(anh, t);
                    Dung("vẽ được trang " + (t + 1) + (db.LoiCuoi != null ? ": " + db.LoiCuoi : ""), db.LoiCuoi == null && File.Exists(anh) && new FileInfo(anh).Length > 20000);
                }

            Console.WriteLine("Báo cáo thực hiện kế hoạch tháng 11/2026 và cửa sổ xem trước:");
            TT.XSo kh = XuatExcel.SoKeHoachThang(p, kho.DuLieu.TimKy(t11), 0);
            TT.XTrang tk = kh.Trang[0];
            int dKd1 = tk.Dong.Keys.FirstOrDefault(r => tk.Dong[r].ContainsKey(1) && "KD1".Equals(tk.Dong[r][1].GiaTri));
            Dung("có dòng KD1", dKd1 > 0);
            if (dKd1 > 0)
            {
                Func<int, double> o = c => tk.Dong[dKd1].ContainsKey(c) && tk.Dong[dKd1][c].GiaTri is double ? (double)tk.Dong[dKd1][c].GiaTri : double.NaN;
                Gan("KD1 kế hoạch tháng = KH năm / 12", o(5), 15838300 / 12.0, 1);
                Gan("KD1 thực hiện tháng", o(6), 1426563, 0.5);
                Gan("KD1 % hoàn thành KH năm", o(11), 15563079 / 15838300.0 * 100, 0.01);
            }
            var veDs = new List<TT.XSo> { kh, XuatExcel.SoBaoCaoThang(p, kho.DuLieu.TimKy(t11)) };
            veDs.AddRange(new MauPhuLuc(bt, 2026, 11).TaoCaBo().Select(x => x.So));
            int veDuoc = 0;
            foreach (TT.XSo so in veDs)
                foreach (TT.XTrang tr in so.Trang)
                {
                    string anh = Path.Combine(dir, "xemtruoc-" + veDuoc + ".png");
                    try { XemTruocForm.LuuAnh(tr, anh, 1f); if (new FileInfo(anh).Length > 5000) veDuoc++; }
                    catch (Exception ex) { Console.WriteLine("    " + tr.Ten + ": " + ex.Message); }
                }
            Dung("xem trước vẽ được mọi trang (" + veDuoc + ")", veDuoc == veDs.Sum(x => x.Trang.Count));

            Console.WriteLine("Cập nhật danh mục khi mở dữ liệu cũ:");
            ChiTieu ms5 = kho.DuLieu.TimChiTieu("MS5");
            int viTri = kho.DuLieu.ChiTieu.IndexOf(ms5);
            int truoc = kho.DuLieu.ChiTieu.Count;
            kho.DuLieu.ChiTieu.Remove(ms5);
            List<string> them = DanhMucMau.BoSung(kho.DuLieu);
            Dung("bổ sung lại đúng 1 chỉ tiêu thiếu", them.Count == 1 && kho.DuLieu.ChiTieu.Count == truoc);
            Dung("chỉ tiêu bổ sung nằm đúng vị trí", kho.DuLieu.TimChiTieu("MS5") != null && kho.DuLieu.ChiTieu.IndexOf(kho.DuLieu.TimChiTieu("MS5")) == viTri);
            Dung("dữ liệu đủ danh mục thì không đổi gì", DanhMucMau.BoSung(kho.DuLieu).Count == 0);
            try { Directory.Delete(dir, true); } catch (Exception) { }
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

            // ---- thất thoát vùng DMA (bộ mẫu Đội 1 năm 2026, file riêng)
            {
                DuLieuDma dm = p.Dma.Dl;
                var vung = dm.CuaDoi(d1);
                Dung("DMA: bộ mẫu 29 dòng vùng của Đội 1, đã ghi file riêng", vung.Count == 29 && File.Exists(p.Dma.DuongDan));
                VungDmaSx dic = vung.First(v => v.Dmz == "KDC DIC"), tong1 = vung.First(v => v.Dmz == "Tổng DMA 1"), doi = vung.First(v => v.Loai == LoaiVungDma.TongDoi);
                Dung("DMA: Tổng DMA 1 kỳ 1 = 20,11%", Math.Abs(dm.Tinh(tong1.Id, 2026, 1).TyLe.Value - 20.11) < 0.01);
                Dung("DMA: KDC DIC kỳ 4 (tỷ lệ nhập tay) = 41,22%", Math.Abs(dm.Tinh(dic.Id, 2026, 4).TyLe.Value - 41.22) < 0.001);
                Dung("DMA: KDC DIC luỹ kế (kỳ 2-12) = 40,39%", Math.Abs(dm.LuyKe(dic.Id, 2026, 12).TyLe.Value - 40.39) < 0.01);
                Dung("DMA: tổng đội số hộ tự cộng 12.265", dm.SoHo(doi) == 12265);
                var so = BaoCaoDma.TaoSo(dm, d, d1, 2026, true, true);
                Dung("DMA: báo cáo 2 trang", so.Trang.Count == 2 && so.LuuBytes().Length > 5000);
                string fnl = Path.Combine(ra, "dma-nhap-lieu.xlsx");
                FileDma.SoNhapLieu(dm, d, d1, 2026).Luu(fnl);
                var dm2 = new DuLieuDma();
                FileDma.Nhap(fnl, dm2, d1);
                var tl = TyLeThatThoatNam.Tinh(p, 2026);
                Dung("TLTT: bảng có 6 đội + toàn công ty, 14 dòng", tl.Cac.Count == 7 && tl.Dong.Count == 14 && XuatTyLeThatThoat.SoBang(tl).Trang.Count == 1);
                var zbd = new System.IO.Compression.ZipArchive(new MemoryStream(XuatTyLeThatThoat.FileBieuDo(tl)));
                Dung("TLTT: file biểu đồ có 4 biểu đồ Excel", zbd.Entries.Count(x => x.FullName.StartsWith("xl/charts/chart")) == 4 && zbd.GetEntry("xl/drawings/drawing1.xml") != null);
                Dung("DMA: xuất rồi nạp lại file nhập liệu năm 2026 (kỳ 02/2026 - kỳ 01/2027) giữ nguyên số", dm2.CuaDoi(d1).Count == 29
                    && dm2.So.Count == dm.So.Keys.Count(k => !k.EndsWith("|2026|1"))
                    && Math.Abs(dm2.LuyKe(dm2.CuaDoi(d1).First(v => v.Dmz == "KDC DIC").Id, 2026, 12).TyLe.Value - 40.39) < 0.01);
                var bn = BaoCaoDma.SoBangNam(dm, d, d1, 2026).Trang[0];
                Func<int, int, object> oBn = (r, c) => { SortedDictionary<int, TT.XO> dr; TT.XO o; return bn.Dong.TryGetValue(r, out dr) && dr.TryGetValue(c, out o) ? o.GiaTri : null; };
                Dung("DMA: bảng tổng hợp năm theo mẫu phòng: KDC DIC tháng 11 = 83,38, phát ra 349, luỹ kế 4.288 / 2.556 = 40,39%",
                    BaoCaoDma.ThangCuoi(dm, d1, 2026) == 11 && Equals(oBn(8, 2), "DMZ 1: KDC DIC") && Math.Abs((double)oBn(8, 13) - 83.38) < 0.01
                    && (double)oBn(8, 14) == 349 && (double)oBn(8, 16) == 4288 && (double)oBn(8, 17) == 2556 && Math.Abs((double)oBn(8, 19) - 40.39) < 0.01);
                // năm báo cáo = kỳ 02/N .. kỳ 01/N+1; ghi chú theo vùng, theo kỳ
                var dm3 = DuLieuDma.DocXml(dm.GhiXml());
                SoDma k1 = dm3.LayHoacTao(dic.Id, 2027, 1);
                k1.CapVao = 1000; k1.ChuanThu = 600; k1.GhiChu = "thay TLK tổng";
                dm3.LayHoacTao(dic.Id, 2026, 5).GhiChu = "rò rỉ ống";
                var dm4 = DuLieuDma.DocXml(dm3.GhiXml());
                var gck = dm4.GhiChuKy(d1, 2026);
                KqDma lk3 = dm4.LuyKe(dic.Id, 2026, 12), lk2 = dm.LuyKe(dic.Id, 2026, 12);
                Dung("DMA: kỳ 01/2027 thuộc năm báo cáo 2026 (vị trí 12, tháng 12/2026), luỹ kế cộng thêm", !dm4.CacNam(d1).Contains(2027) && dm4.CacNam(d1).Contains(2026)
                    && dm4.TinhBc(dic.Id, 2026, 12).CapVao == 1000 && FileDma.TenKyBc(2026, 1) == "Kỳ 02/2026" && FileDma.TenKyBc(2026, 12) == "Kỳ 01/2027"
                    && lk3.CapVao == (lk2.CapVao ?? 0) + 1000 && lk3.ChuanThu == (lk2.ChuanThu ?? 0) + 600);
                Dung("DMA: ghi chú từng vùng theo kỳ lưu file và vào phần ghi chú báo cáo", gck.Count == 2
                    && gck[0] == "- Kỳ 05/2026 - KDC DIC: rò rỉ ống" && gck[1] == "- Kỳ 01/2027 - KDC DIC: thay TLK tổng");
                string fnl3 = Path.Combine(ra, "dma-nhap-lieu-3.xlsx");
                FileDma.SoNhapLieu(dm4, d, d1, 2026).Luu(fnl3);
                var dm5 = new DuLieuDma();
                FileDma.Nhap(fnl3, dm5, d1);
                VungDmaSx dic5 = dm5.CuaDoi(d1).First(v => v.Dmz == "KDC DIC");
                Dung("DMA: file nhập liệu năm 2026 có dòng kỳ 01/2027, nạp lại đúng kỳ", dm5.Lay(dic5.Id, 2027, 1) != null && dm5.Lay(dic5.Id, 2027, 1).CapVao == 1000
                    && dm5.Lay(dic5.Id, 2026, 1) == null);
            }

            // ---- sổ theo dõi nước phát ra hàng ngày (file riêng so_phat_ra.xml)
            {
                SoPhatRa sp = p.SoPr.Dl;
                Dung("Sổ phát ra: mẫu 6 đội, 23 đồng hồ, đã ghi file riêng", sp.DonVi.Count == 6 && sp.DongHo.Count == 23 && File.Exists(p.SoPr.DuongDan));
                var ngay = sp.NgayCuaKy(2027, 1);
                Dung("Sổ phát ra: kỳ 1/2027 = 20/11 đến 19/12/2026 (30 ngày)", ngay.Count == 30 && ngay[0] == new DateTime(2026, 11, 20) && ngay[29] == new DateTime(2026, 12, 19));
                double tong = ngay.Sum(x => sp.TongCty(x) ?? 0);
                Dung("Sổ phát ra: tổng kỳ 1/2027 toàn công ty = 1.730.193 m³ (như file mẫu)", Math.Abs(tong - 1730193) < 0.5);
                DongHoSo tpt = sp.TimMa("TPT"), nb = sp.TimMa("NB"), d931 = sp.TimMa("TN931VT");
                DateTime n21 = new DateTime(2026, 11, 21);
                Dung("Sổ phát ra: Tân Phú Thạnh 21/11 = chỉ số 6.794.508 − 6.787.803 = 6.705", sp.SanLuong(tpt, n21) == 6705);
                Dung("Sổ phát ra: công thức NM Ngã Bảy = Ngã 7 − tăng áp (6.073), 931 Vị Thanh = 1.909", sp.SanLuong(nb, n21) == 6073 && sp.SanLuong(d931, n21) == 1909);
                Dung("Sổ phát ra: tổng Đội 4 không cộng tăng áp (20.565)", sp.TongDonVi(tpt.DonVi, n21) == 20565);
                double mua = ngay.Sum(x => sp.TongMua(x) ?? 0);
                Dung("Sổ phát ra: tỷ lệ mua nước kỳ 1 = 60,06% (1.039.230 m³)", Math.Abs(mua - 1039230) < 0.5 && Math.Abs(mua / tong * 100 - 60.064) < 0.001);
                // nhập tay đè chỉ số, rồi xoá lại
                sp.DatSl(tpt.Id, n21, 7000);
                bool tay = sp.SanLuong(tpt, n21) == 7000 && sp.LaNhapTay(tpt, n21);
                sp.DatSl(tpt.Id, n21, null);
                Dung("Sổ phát ra: sản lượng nhập tay đè chỉ số, xoá thì tính lại", tay && sp.SanLuong(tpt, n21) == 6705);
                DongHoSo mn = sp.TimMa("MN");
                DateTime n1 = new DateTime(2027, 1, 5);
                sp.DatChiSo(mn.Id, n1.AddDays(-1), 1000); sp.DatChiSo(mn.Id, n1, 1700);
                bool csMn = sp.SanLuong(mn, n1) == 700;
                sp.DatSl(mn.Id, n1, 650);
                csMn = csMn && sp.SanLuong(mn, n1) == 650;
                sp.DatSl(mn.Id, n1, null); sp.DatChiSo(mn.Id, n1, null); sp.DatChiSo(mn.Id, n1.AddDays(-1), null);
                Dung("Sổ phát ra: nguồn gõ sản lượng (Một Ngàn) nhập được chỉ số, sản lượng gõ thẳng vẫn ưu tiên", csMn && sp.SanLuong(mn, n1) == null);
                var sp2 = SoPhatRa.DocXml(sp.GhiXml());
                Dung("Sổ phát ra: ghi rồi đọc lại XML giữ nguyên", sp2.DongHo.Count == 23 && Math.Abs(sp2.NgayCuaKy(2027, 1).Sum(x => sp2.TongCty(x) ?? 0) - 1730193) < 0.5 && sp2.TimMa("TA4").KhongCong);
                var bk = XuatSoPhatRa.TaoSo(sp, 2027, 1);
                Dung("Sổ phát ra: file Excel có trang K12027, LD K12027, 6 trang đội và báo cáo tháng BC K12027", bk.Trang.Count == 9 && bk.Trang[8].Ten == "BC K12027" && bk.Trang[0].Ten == "K12027" && bk.Trang[1].Ten == "LD K12027" && bk.LuuBytes().Length > 20000);
                Dung("Sổ phát ra: công suất cho phép tự SX toàn công ty = 46.795 m³/ngđ (như file mẫu)", sp.DongHo.Where(x => !x.An && !x.MuaSi).Sum(x => x.CongSuat) == 46795);
                var tkBc = XuatSoPhatRa.Tinh(ngay, sp.TongCty);
                Dung("Sổ phát ra: báo cáo tháng toàn công ty 30 ngày, bình quân 57.673, cao nhất 59.645 ngày 14/12", tkBc.SoNgay == 30 && Math.Round(tkBc.BinhQuan.Value) == 57673 && tkBc.Max == 59645 && tkBc.NgayMax == new DateTime(2026, 12, 14));
                var ct = new DongHoSo { Ma = "X", Ten = "X", CachTinh = CachTinhDH.CongThuc, CongThuc = "X - TPT" };
                Dung("Sổ phát ra: phát hiện công thức vòng lặp", SoPhatRa.KiemTraCongThuc(sp.DongHo.Concat(new[] { ct }).ToList(), ct) != null);
            }

            // ---- nhập 3 tháng của năm 2026 + cùng kỳ 2025
            foreach (int t in new[] { 1, 2, 3 })
            {
                KyBaoCao k = d.TaoKy(2026, t);
                int so0 = k.SoThu;
                d.Dat(ma("SX6").Id, d1, so0, 1000 * t);
                d.Dat(ma("SX6").Id, d2, so0, 500);
                d.Dat(ma("SX5").Id, d1, so0, 10000);
                d.Dat(ma("SX5").Id, d2, so0, 5000);
                d.Dat(ma("KD3").Id, d1, so0, 9000000 * t);
                d.Dat(ma("KD3").Id, d2, so0, 4000000);
                d.Dat(ma("TH1").Id, d1, so0, 10);
                d.Dat(ma("TH1").Id, d2, so0, 0);
                d.Dat(ma("TH2").Id, d1, so0, 100 * t);
                d.Dat(ma("TH2").Id, d2, so0, 50);
                d.Dat(ma("TH3").Id, d1, so0, 90 * t + 5);
                d.Dat(ma("TH3").Id, d2, so0, 50);
                foreach (int x in new[] { d1, d2 })
                {
                    d.Dat(ma("KD17").Id, x, so0, (x == d1 ? 10000 : 5000) + t);
                    foreach (string m in new[] { "KD18", "KD19", "KD20" }) d.Dat(ma(m).Id, x, so0, 1);
                    d.Dat(ma("KD16").Id, x, so0, (x == d1 ? 10000 : 5000) + t + 3);
                }
                d.Dat(ma("TC2").Id, 0, so0, 100 * t);
                d.Dat(ma("TC8").Id, 0, so0, 80 * t);
                foreach (string m in new[] { "TC3", "TC4", "TC5", "TC6", "TC9", "TC10", "TC11", "TC12" }) d.Dat(ma(m).Id, 0, so0, 0);
                d.Dat(ma("LD1").Id, d1, so0, 100 + t);
                d.Dat(ma("LD1").Id, d2, so0, 20);
                foreach (string m in new[] { "LD3", "LD4", "LD5" }) d.Dat(ma(m).Id, 0, so0, 10);
                d.Dat(ma("LD6").Id, 0, so0, 0);
            }
            KyBaoCao ck = d.TaoKy(2025, 3);
            d.Dat(ma("KD3").Id, d1, ck.SoThu, 20000000);
            d.DatKeHoach(ma("KD3").Id, d1, 2026, 120000000);
            d.DatKeHoach(ma("KD3").Id, d2, 2026, 60000000);
            d.DatKeHoach(ma("TH6").Id, 0, 2026, 95);
            kho.Luu();
            bt.XoaBoNho();
            int t3 = KyBaoCao.TinhSoThu(2026, 3);

            Console.WriteLine("Cộng toàn công ty, công thức, lũy kế:");
            Bang("KD3 doanh thu toàn công ty T3 = 27tr + 4tr", bt.Thang(ma("KD3"), 0, t3), 31000000);
            Bang("SX12 mức dùng điện Đội 1 T3 = 3000/10000×1000", bt.Thang(ma("SX12"), d1, t3), 300);
            Bang("SX12 toàn công ty T3 (tính lại, không cộng)", bt.Thang(ma("SX12"), 0, t3), 3500.0 / 15000 * 1000);
            Bang("KD3 lũy kế 1-3 toàn công ty", bt.LuyKe(ma("KD3"), 0, t3), 9e6 + 18e6 + 27e6 + 12e6);
            Bang("SX12 lũy kế 1-3 (tính lại từ lũy kế)", bt.LuyKe(ma("SX12"), 0, t3), (1000 + 2000 + 3000 + 1500.0) / 45000 * 1000);
            Bang("KD16 khách hàng: lũy kế = số cuối kỳ", bt.LuyKe(ma("KD16"), 0, t3), 10003 + 5003 + 6);
            Bang("TH6 tỷ lệ thu HĐ Đội 1 T3", bt.Thang(ma("TH6"), d1, t3), 275.0 / 310 * 100);
            Bang("TH6 lũy kế = tháng cuối", bt.LuyKe(ma("TH6"), d1, t3), 275.0 / 310 * 100);
            Bang("TC1 = doanh thu tiền nước / 1000", bt.Thang(ma("TC1"), 0, t3), 31000);
            Bang("TC14 lợi nhuận T3 = (31000 + 300) − 240", bt.Thang(ma("TC14"), 0, t3), 31060);
            Bang("TC14 chỉ cấp công ty: đơn vị trống", bt.Thang(ma("TC14"), d1, t3), null);
            Bang("LD2 nhân sự = đội + phòng ban, lũy kế = cuối kỳ", bt.LuyKe(ma("LD2"), 0, t3), 153);
            Bang("KD3 cùng kỳ T3/2025 Đội 1", bt.Thang(ma("KD3"), d1, t3 - 12), 20000000);
            Bang("so cùng kỳ KD3 (%)", BoTinh.SoSanh(ma("KD3"), bt.Thang(ma("KD3"), d1, t3), bt.Thang(ma("KD3"), d1, t3 - 12)), 135);
            Bang("KH KD3 toàn công ty = cộng đơn vị", bt.KeHoach(ma("KD3"), 0, 2026), 180000000);
            Bang("% hoàn thành KH KD3 1-3", bt.HoanThanh(ma("KD3"), 0, t3), 66e6 / 180e6 * 100);
            Bang("TH6 so KH: chênh lệch", bt.HoanThanh(ma("TH6"), 0, t3), 325.0 / 360 * 100 - 95);
            Bang("Quý I = lũy kế 1-3", bt.Gop(ma("KD3"), 0, KyGop.Quy(2026, 1)), 66e6);
            var cb = bt.KiemTra(d.TimKy(2026, 3));
            Dung("kiểm tra số liệu báo ô chưa nhập (SX8 PAC)", cb.Any(c => c.ChiTieuId == ma("SX8").Id && c.NoiDung.StartsWith("Chưa nhập")));
            // sản lượng: tháng phần mềm thất thoát chưa có thì dùng số nhập tay
            int xa = KyBaoCao.TinhSoThu(2035, 1);
            d.TaoKy(2035, 1);
            d.Dat(ma("KD1").Id, d1, xa, 1234);
            bt.XoaBoNho();
            Dung("KD1 nhập tay được ở đơn vị, không ở toàn công ty", ma("KD1").NhapDuoc(d1) && !ma("KD1").NhapDuoc(0));
            Bang("KD1 tháng chưa có bên thất thoát: dùng số nhập tay", bt.Thang(ma("KD1"), d1, xa), 1234);
            Bang("KD1 toàn công ty = cộng số nhập tay", bt.Thang(ma("KD1"), 0, xa), 1234);
            d.XoaKy(d.TimKy(2035, 1));
            bt.XoaBoNho();

            Console.WriteLine("Công thức:");
            string l;
            Dung("bắt lỗi cú pháp", BieuThuc.Doc("A1 + * 2", out l) == null && l != null);
            Dung("bắt mã không có", BoTinh.KiemTraCongThuc(d, ma("KD4"), "KD3 / Z9") != null);
            Dung("bắt vòng tròn", BoTinh.KiemTraCongThuc(d, ma("KD3"), "KD4 * 2") != null);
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
                Bang("SX1 phát ra toàn công ty " + cuoi.Ten, bt.Thang(ma("SX1"), 0, so), kq[toan.Id].PhatRa);
                Bang("KD1 chuẩn thu toàn công ty", bt.Thang(ma("KD1"), 0, so), kq[toan.Id].ChuanThu);
                Bang("KD2 tỷ lệ thất thoát toàn công ty", bt.Thang(ma("KD2"), 0, so), kq[toan.Id].TyLe);
                Bang("KD2 lũy kế toàn công ty", bt.LuyKe(ma("KD2"), 0, so), kq[toan.Id].LkTyLe);
                Bang("SX1 phát ra Đội 1", bt.Thang(ma("SX1"), d1, so), kq[doi1.Id].PhatRa);
                Bang("KD2 tỷ lệ Đội 1", bt.Thang(ma("KD2"), d1, so), kq[doi1.Id].TyLe);
                double tongDoi = d.DonVi.Sum(x => bt.Thang(ma("SX1"), x.Id, so) ?? 0);
                Console.WriteLine("  (tham khảo) cộng phát ra 6 đội = " + tongDoi.ToString("#,##0") + ", toàn công ty = " + (kq[toan.Id].PhatRa ?? 0).ToString("#,##0"));
                // tạo thêm tháng cuối của file thất thoát để xuất thử có số
                d.TaoKy(cuoi.Nam, cuoi.Thang);
                bt.XoaBoNho();
            }

            if (args.Length > 2 && File.Exists(args[2])) KiemTraSoLieuNap(args[2], fileTT);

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
