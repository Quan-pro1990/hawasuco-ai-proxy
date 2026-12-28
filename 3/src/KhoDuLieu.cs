using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace BaoCaoSXKD
{
    /// <summary>Đọc / ghi DuLieu\sxkd.xml. Mỗi lần sửa đều lưu; giữ bản .bak và 1 bản sao lưu mỗi ngày (90 ngày).</summary>
    public class KhoDuLieu
    {
        public const string TenFile = "sxkd.xml";
        const int GiuSaoLuu = 90;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public readonly string ThuMuc;
        public DuLieu DuLieu;
        public string CanhBaoKhiMo;
        /// <summary>Thông báo khi phiên bản mới đã bổ sung danh mục cho dữ liệu cũ (null = không có gì).</summary>
        public string ThongBaoKhiMo;

        public string DuongDan { get { return Path.Combine(ThuMuc, TenFile); } }
        public string ThuMucSaoLuu { get { return Path.Combine(ThuMuc, "SaoLuu"); } }

        public KhoDuLieu(string thuMuc)
        {
            ThuMuc = thuMuc;
        }

        public static KhoDuLieu Mo()
        {
            var kho = new KhoDuLieu(TimThuMuc());
            kho.Doc();
            return kho;
        }

        static string TimThuMuc()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DuLieu");
            if (GhiDuoc(dir)) return dir;
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BaoCaoSXKD", "DuLieu");
            Directory.CreateDirectory(dir);
            return dir;
        }

        static bool GhiDuoc(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".ghithu-sxkd");
                File.WriteAllText(probe, "1");
                File.Delete(probe);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public void Doc()
        {
            if (!File.Exists(DuongDan))
            {
                DuLieu = new DuLieu();
                DanhMucMau.Tao(DuLieu);
                return;
            }
            try
            {
                DuLieu = DocFile(DuongDan);
                CapNhatDanhMuc();
                VaSoLieu();
            }
            catch (Exception ex)
            {
                string hong = DuongDan + ".hong-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                File.Copy(DuongDan, hong, true);
                string bak = DuongDan + ".bak";
                if (!File.Exists(bak)) throw;
                DuLieu = DocFile(bak);
                CanhBaoKhiMo = "File dữ liệu bị hỏng (" + ex.Message + "), đã mở bản lưu trước đó.\nBản hỏng được giữ tại:\n" + hong;
            }
        }

        /// <summary>Dữ liệu của phiên bản cũ: thêm chỉ tiêu / khu vực mới, sao lưu bản cũ trước khi ghi. Số liệu đã nhập giữ nguyên.</summary>
        void CapNhatDanhMuc()
        {
            List<string> them = DanhMucMau.BoSung(DuLieu);
            if (them.Count == 0) return;
            string saoLuu = null;
            try
            {
                Directory.CreateDirectory(ThuMucSaoLuu);
                saoLuu = Path.Combine(ThuMucSaoLuu, "sxkd_truoc-cap-nhat_" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".xml");
                File.Copy(DuongDan, saoLuu, true);
                Luu();
            }
            catch (Exception) { }
            ThongBaoKhiMo = "Phiên bản mới đã bổ sung " + them.Count + " mục vào danh mục (số liệu đã nhập giữ nguyên):\n- "
                + string.Join("\n- ", them.Take(12)) + (them.Count > 12 ? "\n- … và " + (them.Count - 12) + " mục khác" : "")
                + (saoLuu != null ? "\n\nBản dữ liệu trước khi cập nhật: " + saoLuu : "")
                + "\n\nMuốn có số khu vực, nhân sự phòng ban, mua sỉ… của các tháng cũ thì nạp lại file báo cáo SXKD (Cài đặt → Nhập số liệu từ file Excel).";
        }

        /// <summary>
        /// Bản vá số liệu 17/12/2026 (file nhúng vadulieu-2026-12.txt): tỷ lệ thu hoá đơn tháng theo trang "Thu HĐ", bảng 6 chuyển sang lũy kế,
        /// lũy kế chăm sóc khách hàng theo mục b trang CSKH. Mỗi dòng: S|L (số tháng | lũy kế nhập) | mã | đơn vị ("*" = toàn công ty) | kỳ | số cũ | số mới.
        /// Chỉ sửa ô còn đúng số cũ (chưa ai sửa, chưa nhập lại file), nên mở lại nhiều lần không đổi gì thêm.
        /// </summary>
        void VaSoLieu()
        {
            string[] dong;
            using (Stream st = typeof(KhoDuLieu).Assembly.GetManifestResourceStream("BaoCaoSXKD.vadulieu-2026-12.txt"))
            {
                if (st == null) return;
                using (var r = new StreamReader(st, System.Text.Encoding.UTF8)) dong = r.ReadToEnd().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            }
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var dv = new Dictionary<string, int>();
            dv["*"] = DonVi.ToanCongTy;
            foreach (DonVi x in DuLieu.DonVi.Concat(DuLieu.KhuVuc)) if (!dv.ContainsKey(DuLieu.TenDonVi(x.Id))) dv[DuLieu.TenDonVi(x.Id)] = x.Id;
            int doi = 0, khoach = 0, cungKy = 0;
            foreach (string l in dong)
            {
                string[] p = l.TrimEnd('\r').Split('|');
                if (p.Length != 6) continue;
                ChiTieu ct = DuLieu.TimChiTieu(p[1]);
                int d, ky;
                if (ct == null || !dv.TryGetValue(p[2], out d) || !int.TryParse(p[3], out ky)) continue;
                double? cu = p[4].Length == 0 ? (double?)null : double.Parse(p[4], ci), moi = p[5].Length == 0 ? (double?)null : double.Parse(p[5], ci);
                if (p[0] == "K")
                {
                    // kế hoạch năm [ky] (vd sản lượng phát ra từng đội theo QĐ 02/QĐ-CNHG): chỉ điền ô còn trống
                    if (DuLieu.LayKeHoach(ct.Id, d, ky).HasValue != cu.HasValue) continue;
                    if (cu.HasValue && Math.Abs(DuLieu.LayKeHoach(ct.Id, d, ky).Value - cu.Value) > 1e-6) continue;
                    DuLieu.DatKeHoach(ct.Id, d, ky, moi);
                    doi++; khoach++;
                    continue;
                }
                if (DuLieu.TimKy(ky) == null)
                {
                    // cùng kỳ năm trước (vd thay TLK tháng 12/2025 theo phụ lục 5a, 5b): tạo tháng nếu chưa có
                    if (KyBaoCao.NamCua(ky) >= 2026) continue;
                    DuLieu.TaoKy(KyBaoCao.NamCua(ky), KyBaoCao.ThangCua(ky));
                }
                bool luyKe = p[0] == "L";
                double? nay = luyKe ? DuLieu.LayLuyKeNhap(ct.Id, d, ky) : DuLieu.Lay(ct.Id, d, ky);
                if (nay.HasValue != cu.HasValue || (nay.HasValue && Math.Abs(nay.Value - cu.Value) > 1e-6)) continue;
                if (luyKe) DuLieu.DatLuyKeNhap(ct.Id, d, ky, moi); else DuLieu.Dat(ct.Id, d, ky, moi);
                doi++;
                if (KyBaoCao.NamCua(ky) < 2026) cungKy++;
            }
            if (doi == 0) return;
            string saoLuu = null;
            try
            {
                Directory.CreateDirectory(ThuMucSaoLuu);
                saoLuu = Path.Combine(ThuMucSaoLuu, "sxkd_truoc-va-so-lieu_" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".xml");
                File.Copy(DuongDan, saoLuu, true);
                Luu();
            }
            catch (Exception) { }
            ThongBaoKhiMo = (ThongBaoKhiMo == null ? "" : ThongBaoKhiMo + "\n\n")
                + "Đã cập nhật " + doi + " ô số liệu năm 2026 theo file báo cáo: tỷ lệ thu hoá đơn tháng lấy theo trang \"Thu HĐ\" "
                + "(bảng 6 các trang tháng là số lũy kế), lũy kế chăm sóc khách hàng (thay TLK…) theo mục b trang CSKH, số cùng kỳ toàn công ty theo trang tổng hợp."
                + (khoach > 0 ? " Kế hoạch 2026 nước phát ra, mua nước liên doanh (" + khoach + " ô) theo QĐ 02/QĐ-CNHG." : "")
                + (cungKy > 0 ? " Cùng kỳ năm 2025 (" + cungKy + " ô): thay thủy lượng kế tháng 12/2025 và lũy kế theo phụ lục 5a, 5b; lũy kế nước phát ra, chuẩn thu đến tháng 12/2025 theo bảng 3 tỷ lệ thất thoát tháng 12/2025." : "")
                + (saoLuu != null ? "\nBản dữ liệu trước khi cập nhật: " + saoLuu : "");
        }

        public void Luu()
        {
            Directory.CreateDirectory(ThuMuc);
            SaoLuuDauNgay();
            string tmp = DuongDan + ".tmp";
            GhiFile(DuLieu, tmp);
            if (File.Exists(DuongDan))
            {
                try
                {
                    File.Replace(tmp, DuongDan, DuongDan + ".bak", true);
                }
                catch (Exception)
                {
                    File.Copy(DuongDan, DuongDan + ".bak", true);
                    File.Copy(tmp, DuongDan, true);
                    File.Delete(tmp);
                }
            }
            else File.Move(tmp, DuongDan);
        }

        void SaoLuuDauNgay()
        {
            try
            {
                if (!File.Exists(DuongDan)) return;
                Directory.CreateDirectory(ThuMucSaoLuu);
                string homNay = Path.Combine(ThuMucSaoLuu, "sxkd_" + DateTime.Now.ToString("yyyy-MM-dd") + ".xml");
                if (File.Exists(homNay)) return;
                File.Copy(DuongDan, homNay);
                foreach (FileInfo f in new DirectoryInfo(ThuMucSaoLuu).GetFiles("sxkd_*.xml")
                                          .OrderByDescending(f => f.Name).Skip(GiuSaoLuu))
                    f.Delete();
            }
            catch (Exception) { }
        }

        public string SaoLuuNgay()
        {
            Directory.CreateDirectory(ThuMucSaoLuu);
            string path = Path.Combine(ThuMucSaoLuu, "sxkd_" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".xml");
            GhiFile(DuLieu, path);
            return path;
        }

        // ------------------------------------------------------------------ ghi

        static string D(double v) { return v.ToString("R", Inv); }

        static void A(XElement e, string name, string v)
        {
            if (!string.IsNullOrEmpty(v)) e.SetAttributeValue(name, v);
        }

        static void A(XElement e, string name, bool v)
        {
            if (v) e.SetAttributeValue(name, "1");
        }

        static void A(XElement e, string name, int v)
        {
            if (v != 0) e.SetAttributeValue(name, v.ToString(Inv));
        }

        static void A(XElement e, string name, DateTime? v)
        {
            if (v.HasValue) e.SetAttributeValue(name, v.Value.ToString("yyyy-MM-ddTHH:mm:ss", Inv));
        }

        static XElement KyXml(NguoiKy k)
        {
            var e = new XElement("Ky");
            A(e, "dong1", k.Dong1);
            A(e, "dong2", k.Dong2);
            A(e, "ten", k.Ten);
            return e;
        }

        public static void GhiFile(DuLieu d, string path)
        {
            var settings = new System.Xml.XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(true) };
            using (var w = System.Xml.XmlWriter.Create(path, settings)) GhiXml(d).Save(w);
        }

        public static XDocument GhiXml(DuLieu d)
        {
            var root = new XElement("BaoCaoSXKD", new XAttribute("phienBan", "1"), new XAttribute("nextId", d.NextId));
            var cd = new XElement("CaiDat");
            A(cd, "tenCongTy1", d.CaiDat.TenCongTy1);
            A(cd, "tenCongTy2", d.CaiDat.TenCongTy2);
            A(cd, "diaDanh", d.CaiDat.DiaDanh);
            cd.SetAttributeValue("nguongCanhBao", D(d.CaiDat.NguongCanhBao));
            A(cd, "fileThatThoat", d.CaiDat.FileThatThoat);
            A(cd, "thuMucXuat", d.CaiDat.ThuMucXuat);
            foreach (NguoiKy k in d.CaiDat.KyMacDinh) cd.Add(KyXml(k));
            root.Add(cd);

            var dv = new XElement("DonVi");
            foreach (DonVi x in d.DonVi)
            {
                var e = new XElement("D", new XAttribute("id", x.Id));
                A(e, "ten", x.Ten);
                A(e, "tenNgan", x.TenNgan);
                A(e, "soDoi", x.SoDoiThatThoat);
                A(e, "ngung", x.Ngung);
                dv.Add(e);
            }
            foreach (DonVi x in d.KhuVuc)
            {
                var e = new XElement("K", new XAttribute("id", x.Id), new XAttribute("cha", x.ChaId));
                A(e, "ten", x.Ten);
                A(e, "ngung", x.Ngung);
                dv.Add(e);
            }
            root.Add(dv);

            var ct = new XElement("ChiTieu");
            foreach (ChiTieu c in d.ChiTieu)
            {
                var e = new XElement("C", new XAttribute("id", c.Id));
                A(e, "ma", c.Ma);
                A(e, "ten", c.Ten);
                A(e, "dvt", c.Dvt);
                A(e, "nhom", c.LaNhom);
                A(e, "cap", c.Cap);
                if (c.CachCoSo != CachCoSo.Nhap) e.SetAttributeValue("coSo", c.CachCoSo.ToString());
                A(e, "congThuc", c.CongThuc);
                if (c.CachCoSo == CachCoSo.ThatThoat) e.SetAttributeValue("nguon", c.Nguon.ToString());
                if (c.CachCong != CachCong.CongDonVi) e.SetAttributeValue("cong", c.CachCong.ToString());
                if (c.CachLuyKe != CachLuyKe.Cong) e.SetAttributeValue("luyKe", c.CachLuyKe.ToString());
                if (!c.TangLaTot) e.SetAttributeValue("giamLaTot", "1");
                A(e, "soLe", c.SoLe);
                A(e, "chenhLech", c.SoChenhLech);
                A(e, "the", c.TheTongQuan);
                A(e, "ghiChu", c.GhiChu);
                ct.Add(e);
            }
            root.Add(ct);

            foreach (KyBaoCao k in d.Ky)
            {
                var e = new XElement("Thang", new XAttribute("nam", k.Nam), new XAttribute("thang", k.Thang));
                A(e, "ngayLap", k.NgayLap);
                A(e, "ghiChu", k.GhiChu);
                A(e, "khoa", k.Khoa);
                A(e, "nguoiKhoa", k.NguoiKhoa);
                A(e, "lucKhoa", k.LucKhoa);
                foreach (NguoiKy x in k.Ky) e.Add(KyXml(x));
                foreach (var kv in d.SoLieu.Where(p => p.Key.Ky == k.SoThu).OrderBy(p => p.Key.ChiTieu).ThenBy(p => p.Key.DonVi))
                    e.Add(new XElement("S", new XAttribute("c", kv.Key.ChiTieu), new XAttribute("d", kv.Key.DonVi), new XAttribute("v", D(kv.Value))));
                foreach (var kv in d.LuyKeNhap.Where(p => p.Key.Ky == k.SoThu).OrderBy(p => p.Key.ChiTieu).ThenBy(p => p.Key.DonVi))
                    e.Add(new XElement("L", new XAttribute("c", kv.Key.ChiTieu), new XAttribute("d", kv.Key.DonVi), new XAttribute("v", D(kv.Value))));
                foreach (var kv in d.GhiChu.Where(p => p.Key.Ky == k.SoThu).OrderBy(p => p.Key.ChiTieu).ThenBy(p => p.Key.DonVi))
                    e.Add(new XElement("G", new XAttribute("c", kv.Key.ChiTieu), new XAttribute("d", kv.Key.DonVi), new XAttribute("t", kv.Value)));
                root.Add(e);
            }

            foreach (int nam in d.KeHoach.Keys.Select(k => k.Ky).Distinct().OrderBy(x => x))
            {
                var e = new XElement("KeHoach", new XAttribute("nam", nam));
                foreach (var kv in d.KeHoach.Where(p => p.Key.Ky == nam).OrderBy(p => p.Key.ChiTieu).ThenBy(p => p.Key.DonVi))
                    e.Add(new XElement("S", new XAttribute("c", kv.Key.ChiTieu), new XAttribute("d", kv.Key.DonVi), new XAttribute("v", D(kv.Value))));
                root.Add(e);
            }
            return new XDocument(root);
        }

        // ------------------------------------------------------------------ đọc

        static string S(XElement e, string name)
        {
            var a = e.Attribute(name);
            return a == null ? "" : a.Value;
        }

        static int I(XElement e, string name)
        {
            var a = e.Attribute(name);
            int v;
            return a != null && int.TryParse(a.Value, NumberStyles.Integer, Inv, out v) ? v : 0;
        }

        static bool B(XElement e, string name) { return S(e, name) == "1"; }

        static double? Dbl(XElement e, string name)
        {
            var a = e.Attribute(name);
            double v;
            return a != null && double.TryParse(a.Value, NumberStyles.Float, Inv, out v) ? v : (double?)null;
        }

        static DateTime? Ngay(XElement e, string name)
        {
            var a = e.Attribute(name);
            DateTime v;
            return a != null && DateTime.TryParse(a.Value, Inv, DateTimeStyles.None, out v) ? v : (DateTime?)null;
        }

        static T En<T>(XElement e, string name, T macDinh) where T : struct
        {
            T v;
            string s = S(e, name);
            return s.Length > 0 && Enum.TryParse(s, out v) ? v : macDinh;
        }

        static NguoiKy KyDoc(XElement e)
        {
            return new NguoiKy(S(e, "dong1"), S(e, "dong2"), S(e, "ten"));
        }

        public static DuLieu DocFile(string path)
        {
            return DocXml(XDocument.Load(path));
        }

        public static DuLieu DocXml(XDocument doc)
        {
            XElement root = doc.Root;
            if (root == null || root.Name != "BaoCaoSXKD") throw new InvalidDataException("Không phải file dữ liệu báo cáo SXKD");
            var d = new DuLieu();
            d.NextId = Math.Max(1, I(root, "nextId"));
            XElement cd = root.Element("CaiDat");
            if (cd != null)
            {
                d.CaiDat.TenCongTy1 = S(cd, "tenCongTy1");
                d.CaiDat.TenCongTy2 = S(cd, "tenCongTy2");
                d.CaiDat.DiaDanh = S(cd, "diaDanh");
                d.CaiDat.NguongCanhBao = Dbl(cd, "nguongCanhBao") ?? 30;
                d.CaiDat.FileThatThoat = S(cd, "fileThatThoat");
                d.CaiDat.ThuMucXuat = S(cd, "thuMucXuat");
                var ky = cd.Elements("Ky").ToList();
                for (int i = 0; i < 3 && i < ky.Count; i++) d.CaiDat.KyMacDinh[i] = KyDoc(ky[i]);
            }
            XElement dv = root.Element("DonVi");
            if (dv != null)
                foreach (XElement e in dv.Elements("D"))
                    d.DonVi.Add(new DonVi { Id = I(e, "id"), Ten = S(e, "ten"), TenNgan = S(e, "tenNgan"), SoDoiThatThoat = I(e, "soDoi"), Ngung = B(e, "ngung") });
            if (dv != null)
                foreach (XElement e in dv.Elements("K"))
                    d.KhuVuc.Add(new DonVi { Id = I(e, "id"), ChaId = I(e, "cha"), Ten = S(e, "ten"), TenNgan = S(e, "ten"), Ngung = B(e, "ngung") });
            XElement ct = root.Element("ChiTieu");
            if (ct != null)
                foreach (XElement e in ct.Elements("C"))
                {
                    d.ChiTieu.Add(new ChiTieu
                    {
                        Id = I(e, "id"),
                        Ma = S(e, "ma"),
                        Ten = S(e, "ten"),
                        Dvt = S(e, "dvt"),
                        LaNhom = B(e, "nhom"),
                        Cap = I(e, "cap"),
                        CachCoSo = En(e, "coSo", CachCoSo.Nhap),
                        CongThuc = S(e, "congThuc"),
                        Nguon = En(e, "nguon", NguonThatThoat.PhatRa),
                        CachCong = En(e, "cong", CachCong.CongDonVi),
                        CachLuyKe = En(e, "luyKe", CachLuyKe.Cong),
                        TangLaTot = !B(e, "giamLaTot"),
                        SoLe = I(e, "soLe"),
                        SoChenhLech = B(e, "chenhLech"),
                        TheTongQuan = B(e, "the"),
                        GhiChu = S(e, "ghiChu")
                    });
                }
            foreach (XElement e in root.Elements("Thang"))
            {
                var k = new KyBaoCao
                {
                    Nam = I(e, "nam"),
                    Thang = I(e, "thang"),
                    NgayLap = Ngay(e, "ngayLap"),
                    GhiChu = S(e, "ghiChu"),
                    Khoa = B(e, "khoa"),
                    NguoiKhoa = S(e, "nguoiKhoa"),
                    LucKhoa = Ngay(e, "lucKhoa")
                };
                var ky = e.Elements("Ky").ToList();
                for (int i = 0; i < 3 && i < ky.Count; i++) k.Ky[i] = KyDoc(ky[i]);
                d.Ky.Add(k);
                foreach (XElement s in e.Elements("S"))
                {
                    double? v = Dbl(s, "v");
                    if (v.HasValue) d.SoLieu[new Khoa(I(s, "c"), I(s, "d"), k.SoThu)] = v.Value;
                }
                foreach (XElement s in e.Elements("L"))
                {
                    double? v = Dbl(s, "v");
                    if (v.HasValue) d.LuyKeNhap[new Khoa(I(s, "c"), I(s, "d"), k.SoThu)] = v.Value;
                }
                foreach (XElement s in e.Elements("G"))
                    d.GhiChu[new Khoa(I(s, "c"), I(s, "d"), k.SoThu)] = S(s, "t");
            }
            foreach (XElement e in root.Elements("KeHoach"))
            {
                int nam = I(e, "nam");
                foreach (XElement s in e.Elements("S"))
                {
                    double? v = Dbl(s, "v");
                    if (v.HasValue) d.KeHoach[new Khoa(I(s, "c"), I(s, "d"), nam)] = v.Value;
                }
            }
            d.SapXep();
            int max = Math.Max(d.ChiTieu.Count == 0 ? 0 : d.ChiTieu.Max(c => c.Id), d.DonVi.Concat(d.KhuVuc).Select(x => x.Id).DefaultIfEmpty(0).Max());
            if (d.NextId <= max) d.NextId = max + 1;
            return d;
        }
    }
}
