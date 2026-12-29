using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    // ====================================================================================================
    // Thất thoát theo vùng DMA / DMZ của từng đội: dữ liệu riêng (DuLieu\thatthoat_dma.xml), không trộn với
    // số liệu SXKD tháng. Mỗi vùng mỗi kỳ hoá đơn nhập SL cấp vào vùng và SL chuẩn thu; thất thoát, tỷ lệ tự tính.
    // Kỳ hoá đơn k của năm N ứng với sản lượng tháng k-1 (kỳ 01/N là tháng 12/N-1).
    // ====================================================================================================

    public enum LoaiVungDma { Vung = 0, TongDma = 1, TongDoi = 2 }

    public class VungDmaSx
    {
        public int Id;
        public int DoiId;
        public string Dma = "";        // tên vùng DMA (nhóm), vd "1. DMA 1. Phường 4 - Vị Tân"
        public string Dmz = "";        // tên DMZ / đồng hồ tổng, vd "KDC DIC", "Tổng DMA 1"
        public double? SoHo;
        public string KichCo = "", ViTri = "", GhiChu = "";
        public LoaiVungDma Loai;

        public bool LaTong { get { return Loai != LoaiVungDma.Vung; } }
        public string TenHien { get { return string.IsNullOrWhiteSpace(Dmz) ? Dma : Dmz; } }
    }

    public class SoDma
    {
        public double? CapVao, ChuanThu, TyLe;   // TyLe: tỷ lệ gõ thẳng khi kỳ đó không có sản lượng
        public string GhiChu;                     // ghi chú của vùng trong kỳ (in vào phần ghi chú báo cáo)
        public bool Trong { get { return CapVao == null && ChuanThu == null && TyLe == null && string.IsNullOrWhiteSpace(GhiChu); } }
    }

    /// <summary>Kết quả tính của một vùng trong một kỳ (hoặc lũy kế).</summary>
    public class KqDma
    {
        public double? CapVao, ChuanThu, ThatThoat, TyLe;
        public bool CoSo { get { return CapVao != null || ChuanThu != null || TyLe != null; } }
    }

    public class DuLieuDma
    {
        /// <summary>
        /// Năm báo cáo N gồm 12 kỳ: kỳ 02/N … kỳ 12/N và kỳ 01/(N+1), tức sản lượng tháng 1 đến tháng 12 năm N, giống báo cáo tỷ lệ thất thoát
        /// (báo cáo tháng 1/N là kỳ 02/N). "Vị trí" i = 1..12 trong năm báo cáo = tháng i.
        /// </summary>
        public static void KyThuc(int namBc, int i, out int nam, out int ky)
        {
            if (i >= 12) { nam = namBc + 1; ky = 1; } else { nam = namBc; ky = i + 1; }
        }
        public static int NamBc(int nam, int ky) { return ky == 1 ? nam - 1 : nam; }
        public static int ViTri(int ky) { return ky == 1 ? 12 : ky - 1; }

        public SoDma LayBc(int vung, int namBc, int i) { int n, k; KyThuc(namBc, i, out n, out k); return Lay(vung, n, k); }
        public SoDma LayHoacTaoBc(int vung, int namBc, int i) { int n, k; KyThuc(namBc, i, out n, out k); return LayHoacTao(vung, n, k); }
        public void DonBc(int vung, int namBc, int i) { int n, k; KyThuc(namBc, i, out n, out k); Don(vung, n, k); }
        public KqDma TinhBc(int vung, int namBc, int i) { int n, k; KyThuc(namBc, i, out n, out k); return Tinh(vung, n, k); }
        public bool CoKyBc(int doiId, int namBc, int i) { int n, k; KyThuc(namBc, i, out n, out k); return CoKy(doiId, n, k); }

        /// <summary>Ghi chú từng vùng theo kỳ của năm báo cáo, dạng "Kỳ 02/2026 - KDC DIC: …".</summary>
        public List<string> GhiChuKy(int doiId, int namBc)
        {
            var l = new List<string>();
            var vung = CuaDoi(doiId);
            for (int i = 1; i <= 12; i++)
                foreach (var v in vung)
                {
                    SoDma s = LayBc(v.Id, namBc, i);
                    if (s == null || string.IsNullOrWhiteSpace(s.GhiChu)) continue;
                    int n, k; KyThuc(namBc, i, out n, out k);
                    l.Add("- " + FileDma.TenKy(n, k) + " - " + (v.Loai == LoaiVungDma.TongDoi ? "Toàn đội" : v.TenHien) + ": " + s.GhiChu.Trim());
                }
            return l;
        }

        public readonly List<VungDmaSx> Vung = new List<VungDmaSx>();
        public readonly Dictionary<string, SoDma> So = new Dictionary<string, SoDma>();
        public readonly Dictionary<string, List<string>> GhiChu = new Dictionary<string, List<string>>();
        /// <summary>Kỳ đã tạo để nhập (chưa chắc đã có số): "đội|năm|kỳ".</summary>
        public readonly HashSet<string> KyMo = new HashSet<string>();
        int maxId;

        public void MoKy(int doi, int nam, int ky) { KyMo.Add(doi + "|" + nam + "|" + ky); }

        /// <summary>Kỳ cuối đã có số hoặc đã tạo của đội; (0, 0) nếu chưa có.</summary>
        public void KyCuoi(int doiId, out int nam, out int ky)
        {
            int best = 0;
            var ids = new HashSet<int>(CuaDoi(doiId).Select(v => v.Id));
            foreach (string k in So.Keys)
            {
                string[] p = k.Split('|');
                if (ids.Contains(int.Parse(p[0]))) best = Math.Max(best, int.Parse(p[1]) * 100 + int.Parse(p[2]));
            }
            foreach (string k in KyMo)
            {
                string[] p = k.Split('|');
                if (int.Parse(p[0]) == doiId) best = Math.Max(best, int.Parse(p[1]) * 100 + int.Parse(p[2]));
            }
            nam = best / 100; ky = best % 100;
        }

        /// <summary>Kỳ có số hoặc đã tạo trong năm.</summary>
        public bool CoKy(int doiId, int nam, int ky)
        {
            if (KyMo.Contains(doiId + "|" + nam + "|" + ky)) return true;
            foreach (var v in CuaDoi(doiId)) if (Lay(v.Id, nam, ky) != null) return true;
            return false;
        }

        static string K(int vung, int nam, int ky) { return vung + "|" + nam + "|" + ky; }
        static string KG(int doi, int nam) { return doi + "|" + nam; }

        public int CapId() { maxId = Math.Max(maxId, Vung.Count == 0 ? 0 : Vung.Max(v => v.Id)); return ++maxId; }

        public List<VungDmaSx> CuaDoi(int doiId) { return Vung.Where(v => v.DoiId == doiId).ToList(); }

        public SoDma Lay(int vung, int nam, int ky)
        {
            SoDma s;
            return So.TryGetValue(K(vung, nam, ky), out s) ? s : null;
        }

        public SoDma LayHoacTao(int vung, int nam, int ky)
        {
            SoDma s = Lay(vung, nam, ky);
            if (s == null) { s = new SoDma(); So[K(vung, nam, ky)] = s; }
            return s;
        }

        public void Don(int vung, int nam, int ky)
        {
            SoDma s = Lay(vung, nam, ky);
            if (s != null && s.Trong) So.Remove(K(vung, nam, ky));
        }

        public void XoaVung(int vungId)
        {
            Vung.RemoveAll(v => v.Id == vungId);
            string tien = vungId + "|";
            foreach (string k in So.Keys.Where(k => k.StartsWith(tien)).ToList()) So.Remove(k);
        }

        public List<string> LayGhiChu(int doi, int nam)
        {
            List<string> l;
            return GhiChu.TryGetValue(KG(doi, nam), out l) ? l : new List<string>();
        }

        public void DatGhiChu(int doi, int nam, IEnumerable<string> dong)
        {
            var l = dong.Select(s => (s ?? "").TrimEnd()).Where(s => s.Trim().Length > 0).ToList();
            if (l.Count == 0) GhiChu.Remove(KG(doi, nam)); else GhiChu[KG(doi, nam)] = l;
        }

        /// <summary>Các năm đã có số của đội.</summary>
        public List<int> CacNam(int doiId)
        {
            var ids = new HashSet<int>(CuaDoi(doiId).Select(v => v.Id));
            var nam = new HashSet<int>();
            foreach (string k in So.Keys)
            {
                string[] p = k.Split('|');
                if (ids.Contains(int.Parse(p[0]))) nam.Add(NamBc(int.Parse(p[1]), int.Parse(p[2])));
            }
            foreach (string k in KyMo)
            {
                string[] p = k.Split('|');
                if (int.Parse(p[0]) == doiId) nam.Add(NamBc(int.Parse(p[1]), int.Parse(p[2])));
            }
            return nam.OrderBy(n => n).ToList();
        }

        public KqDma Tinh(int vung, int nam, int ky)
        {
            var kq = new KqDma();
            SoDma s = Lay(vung, nam, ky);
            if (s == null) return kq;
            kq.CapVao = s.CapVao;
            kq.ChuanThu = s.ChuanThu;
            if (s.CapVao != null && s.ChuanThu != null)
            {
                kq.ThatThoat = s.CapVao.Value - s.ChuanThu.Value;
                kq.TyLe = s.CapVao.Value == 0 ? (double?)null : kq.ThatThoat.Value / s.CapVao.Value * 100;
            }
            else kq.TyLe = s.TyLe;
            return kq;
        }

        /// <summary>Lũy kế năm báo cáo [namBc]: cộng SL cấp vào và SL chuẩn thu tháng 1 đến tháng [den] (kỳ 02/N đến kỳ den+1, tháng 12 = kỳ 01/N+1).</summary>
        public KqDma LuyKe(int vung, int namBc, int den)
        {
            var kq = new KqDma();
            double cap = 0, chuan = 0;
            int nCap = 0, nChuan = 0;
            for (int i = 1; i <= Math.Min(den, 12); i++)
            {
                SoDma s = LayBc(vung, namBc, i);
                if (s == null) continue;
                if (s.CapVao != null) { cap += s.CapVao.Value; nCap++; }
                if (s.ChuanThu != null) { chuan += s.ChuanThu.Value; nChuan++; }
            }
            if (nCap > 0) kq.CapVao = cap;
            if (nChuan > 0) kq.ChuanThu = chuan;
            if (nCap > 0 && nChuan > 0)
            {
                kq.ThatThoat = cap - chuan;
                kq.TyLe = cap == 0 ? (double?)null : (cap - chuan) / cap * 100;
            }
            return kq;
        }

        /// <summary>Số hộ của vùng; dòng tổng đội để trống thì cộng các vùng DMA (dòng tổng DMA, hoặc vùng lẻ).</summary>
        public double? SoHo(VungDmaSx v)
        {
            if (v.SoHo != null || v.Loai != LoaiVungDma.TongDoi) return v.SoHo;
            double t = 0;
            bool co = false;
            foreach (var nhom in NhomDma(v.DoiId))
            {
                var tong = nhom.FirstOrDefault(x => x.Loai == LoaiVungDma.TongDma);
                if (tong != null) { if (tong.SoHo != null) { t += tong.SoHo.Value; co = true; } }
                else foreach (var x in nhom) if (x.SoHo != null) { t += x.SoHo.Value; co = true; }
            }
            return co ? (double?)t : null;
        }

        /// <summary>Các vùng DMA (nhóm liền nhau cùng tên DMA) của đội, không kể dòng tổng đội.</summary>
        public List<List<VungDmaSx>> NhomDma(int doiId)
        {
            var kq = new List<List<VungDmaSx>>();
            foreach (var v in CuaDoi(doiId))
            {
                if (v.Loai == LoaiVungDma.TongDoi) continue;
                if (kq.Count > 0 && kq[kq.Count - 1][0].Dma == v.Dma) kq[kq.Count - 1].Add(v);
                else kq.Add(new List<VungDmaSx> { v });
            }
            return kq;
        }

        // ------------------------------------------------------------------ đọc / ghi XML

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static string S(double? v) { return v.HasValue ? v.Value.ToString("R", Inv) : null; }
        static double? D(XAttribute a)
        {
            if (a == null || a.Value.Length == 0) return null;
            double d;
            return double.TryParse(a.Value, NumberStyles.Float, Inv, out d) ? (double?)d : null;
        }

        public XDocument GhiXml()
        {
            var root = new XElement("ThatThoatDma", new XAttribute("PhienBan", 1));
            var vung = new XElement("Vung");
            foreach (var v in Vung)
            {
                var e = new XElement("V", new XAttribute("Id", v.Id), new XAttribute("Doi", v.DoiId), new XAttribute("Dma", v.Dma ?? ""),
                    new XAttribute("Dmz", v.Dmz ?? ""), new XAttribute("Loai", (int)v.Loai));
                if (v.SoHo != null) e.Add(new XAttribute("SoHo", S(v.SoHo)));
                if (!string.IsNullOrEmpty(v.KichCo)) e.Add(new XAttribute("KichCo", v.KichCo));
                if (!string.IsNullOrEmpty(v.ViTri)) e.Add(new XAttribute("ViTri", v.ViTri));
                if (!string.IsNullOrEmpty(v.GhiChu)) e.Add(new XAttribute("GhiChu", v.GhiChu));
                vung.Add(e);
            }
            root.Add(vung);
            var so = new XElement("SoLieu");
            foreach (var kv in So.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                if (kv.Value.Trong) continue;
                string[] p = kv.Key.Split('|');
                var e = new XElement("S", new XAttribute("V", p[0]), new XAttribute("Nam", p[1]), new XAttribute("Ky", p[2]));
                if (kv.Value.CapVao != null) e.Add(new XAttribute("Cap", S(kv.Value.CapVao)));
                if (kv.Value.ChuanThu != null) e.Add(new XAttribute("Chuan", S(kv.Value.ChuanThu)));
                if (kv.Value.TyLe != null) e.Add(new XAttribute("TyLe", S(kv.Value.TyLe)));
                if (!string.IsNullOrWhiteSpace(kv.Value.GhiChu)) e.Add(new XAttribute("GC", kv.Value.GhiChu));
                so.Add(e);
            }
            root.Add(so);
            var gc = new XElement("GhiChu");
            foreach (var kv in GhiChu)
            {
                string[] p = kv.Key.Split('|');
                var e = new XElement("G", new XAttribute("Doi", p[0]), new XAttribute("Nam", p[1]));
                foreach (string d in kv.Value) e.Add(new XElement("D", d));
                gc.Add(e);
            }
            root.Add(gc);
            var km = new XElement("KyMo");
            foreach (string k in KyMo.OrderBy(x => x, StringComparer.Ordinal))
            {
                string[] p = k.Split('|');
                km.Add(new XElement("K", new XAttribute("Doi", p[0]), new XAttribute("Nam", p[1]), new XAttribute("Ky", p[2])));
            }
            root.Add(km);
            return new XDocument(root);
        }

        public static DuLieuDma DocXml(XDocument x)
        {
            var d = new DuLieuDma();
            XElement root = x.Root;
            var ev = root.Element("Vung");
            if (ev != null)
                foreach (var e in ev.Elements("V"))
                    d.Vung.Add(new VungDmaSx
                    {
                        Id = (int)e.Attribute("Id"),
                        DoiId = (int)e.Attribute("Doi"),
                        Dma = (string)e.Attribute("Dma") ?? "",
                        Dmz = (string)e.Attribute("Dmz") ?? "",
                        Loai = (LoaiVungDma)((int?)e.Attribute("Loai") ?? 0),
                        SoHo = D(e.Attribute("SoHo")),
                        KichCo = (string)e.Attribute("KichCo") ?? "",
                        ViTri = (string)e.Attribute("ViTri") ?? "",
                        GhiChu = (string)e.Attribute("GhiChu") ?? ""
                    });
            var es = root.Element("SoLieu");
            if (es != null)
                foreach (var e in es.Elements("S"))
                {
                    var s = new SoDma { CapVao = D(e.Attribute("Cap")), ChuanThu = D(e.Attribute("Chuan")), TyLe = D(e.Attribute("TyLe")), GhiChu = (string)e.Attribute("GC") };
                    if (!s.Trong) d.So[K((int)e.Attribute("V"), (int)e.Attribute("Nam"), (int)e.Attribute("Ky"))] = s;
                }
            var eg = root.Element("GhiChu");
            if (eg != null)
                foreach (var e in eg.Elements("G"))
                    d.GhiChu[KG((int)e.Attribute("Doi"), (int)e.Attribute("Nam"))] = e.Elements("D").Select(z => z.Value).ToList();
            var ek = root.Element("KyMo");
            if (ek != null)
                foreach (var e in ek.Elements("K")) d.MoKy((int)e.Attribute("Doi"), (int)e.Attribute("Nam"), (int)e.Attribute("Ky"));
            return d;
        }
    }

    /// <summary>Đọc / ghi DuLieu\thatthoat_dma.xml (riêng với sxkd.xml). Chưa có file thì lấy bộ mẫu kèm phần mềm (Đội 1 năm 2026).</summary>
    public class KhoDma
    {
        public const string TenFile = "thatthoat_dma.xml";
        public readonly string ThuMuc;
        public DuLieuDma Dl = new DuLieuDma();
        public string ThongBaoKhiMo;

        public KhoDma(string thuMuc) { ThuMuc = thuMuc; }
        public string DuongDan { get { return Path.Combine(ThuMuc, TenFile); } }

        /// <param name="ganDoi">đổi số đội trong bộ mẫu (1..6) sang Id đơn vị của dữ liệu SXKD</param>
        public void Doc(Func<int, int> ganDoi)
        {
            if (File.Exists(DuongDan))
            {
                try { Dl = DuLieuDma.DocXml(XDocument.Load(DuongDan)); }
                catch (Exception ex)
                {
                    string hong = DuongDan + ".hong-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    try { File.Copy(DuongDan, hong, true); } catch (Exception) { }
                    ThongBaoKhiMo = "Không đọc được file số liệu thất thoát DMA (" + ex.Message + "). Đã giữ bản lỗi: " + hong;
                    Dl = new DuLieuDma();
                }
                return;
            }
            var mau = typeof(KhoDma).Assembly.GetManifestResourceStream("BaoCaoSXKD.thatthoat-dma-mau.xml");
            if (mau == null) return;
            using (mau) Dl = DuLieuDma.DocXml(XDocument.Load(mau));
            // bộ mẫu ghi đội theo số thứ tự (1..6) → đổi sang Id của đơn vị
            foreach (var v in Dl.Vung) v.DoiId = ganDoi(v.DoiId);
            Dl.KyMo.Clear();
            var gc = Dl.GhiChu.ToList();
            Dl.GhiChu.Clear();
            foreach (var kv in gc)
            {
                string[] p = kv.Key.Split('|');
                Dl.DatGhiChu(ganDoi(int.Parse(p[0])), int.Parse(p[1]), kv.Value);
            }
            if (Dl.Vung.Count == 0) return;
            try
            {
                Luu();
                ThongBaoKhiMo = "Đã thêm mục Thất thoát vùng DMA (nhập liệu và báo cáo riêng) kèm số liệu " + Dl.Vung.Count + " vùng của Đội 1 năm 2026, kỳ 01 đến kỳ 12.";
            }
            catch (Exception) { }
        }

        public void Luu()
        {
            Directory.CreateDirectory(ThuMuc);
            string tam = DuongDan + ".tmp";
            Dl.GhiXml().Save(tam);
            if (File.Exists(DuongDan))
            {
                File.Copy(DuongDan, DuongDan + ".bak", true);
                File.Delete(DuongDan);
            }
            File.Move(tam, DuongDan);
        }
    }

    // ====================================================================================================
    // File Excel nhập liệu (cùng bố cục file NhapLieu_ThatThoat_DCNS1.xlsx): Thông tin vùng, Nhập liệu, Ghi chú
    // ====================================================================================================
    public static class FileDma
    {
        public const string TrangVung = "Thông tin vùng", TrangNhap = "Nhập liệu", TrangGhiChu = "Ghi chú";

        public static string TenDoiNgan(DuLieu sx, int doiId)
        {
            DonVi d = sx.TimDonVi(doiId);
            if (d == null) return "";
            if (d.SoDoiThatThoat > 0) return "ĐCNS " + d.SoDoiThatThoat;
            return d.TenHien;
        }

        public static string TenDoiDai(DuLieu sx, int doiId)
        {
            DonVi d = sx.TimDonVi(doiId);
            if (d == null) return "";
            if (d.SoDoiThatThoat > 0) return "Đội cấp nước số " + d.SoDoiThatThoat;
            return d.Ten;
        }

        public static string TenThang(int nam, int ky) { return ky == 1 ? "12/" + (nam - 1) : (ky - 1) + "/" + nam; }
        public static string TenKy(int nam, int ky) { return "Kỳ " + ky.ToString("00") + "/" + nam; }
        /// <summary>Tên kỳ / tháng của vị trí i (1..12) trong năm báo cáo.</summary>
        public static string TenKyBc(int namBc, int i) { int n, k; DuLieuDma.KyThuc(namBc, i, out n, out k); return TenKy(n, k); }
        public static string TenThangBc(int namBc, int i) { return i + "/" + namBc; }

        // --------------------------------------------------------- đọc

        public class KetQuaNhap
        {
            public int Nam, SoVung, SoO, SoGhiChu;
            public string TomTat()
            {
                return "Năm " + Nam + ": " + SoVung + " vùng, " + SoO + " kỳ có số, " + SoGhiChu + " dòng ghi chú.";
            }
        }

        /// <summary>Nạp file nhập liệu vào đội [doiId]: thay danh sách vùng của đội (giữ Id vùng trùng tên) và số liệu của năm trong file.</summary>
        public static KetQuaNhap Nhap(string path, DuLieuDma dl, int doiId)
        {
            List<TT.TrangXls> book = TT.XlsxReader.Doc(path);
            TT.TrangXls tv = book.FirstOrDefault(t => t.Ten.Trim() == TrangVung);
            TT.TrangXls tn = book.FirstOrDefault(t => t.Ten.Trim() == TrangNhap);
            if (tv == null || tn == null) throw new InvalidDataException("File không có trang \"" + TrangVung + "\" và \"" + TrangNhap + "\" của mẫu nhập liệu thất thoát DMA.");
            var kq = new KetQuaNhap();
            double? namO = GiaTri(tn, 2, 2, 0);
            kq.Nam = namO.HasValue ? (int)namO.Value : DateTime.Today.Year;

            // 1. danh sách vùng
            var cu = dl.CuaDoi(doiId);
            var moi = new List<VungDmaSx>();
            string dma = "";
            for (int r = 3; r <= tv.SoDong; r++)
            {
                string a = tv.Chu(r, 1).Trim(), b = tv.Chu(r, 2).Trim();
                if (a.Length == 0 && b.Length == 0) continue;
                if (a.Length > 0) dma = a;
                bool tongDoi = a.StartsWith("Tổng cộng", StringComparison.OrdinalIgnoreCase);
                var v = new VungDmaSx
                {
                    DoiId = doiId,
                    Dma = tongDoi ? a : dma,
                    Dmz = tongDoi ? "" : b,
                    SoHo = GiaTri(tv, r, 3, 0),
                    KichCo = tv.Chu(r, 4).Trim(),
                    ViTri = tv.Chu(r, 5).Trim(),
                    GhiChu = tv.Chu(r, 6).Trim(),
                    Loai = tongDoi ? LoaiVungDma.TongDoi : (b.StartsWith("Tổng", StringComparison.OrdinalIgnoreCase) ? LoaiVungDma.TongDma : LoaiVungDma.Vung)
                };
                if (tongDoi) v.SoHo = null;   // tự cộng
                moi.Add(v);
                if (tongDoi) break;
            }
            // khối số liệu trong trang Nhập liệu: tên DMZ ở dòng dưới dòng "Tháng"
            var khoi = new List<KeyValuePair<string, int[]>>();   // tên → (dòng kỳ 1, cột đầu)
            for (int r = 1; r <= tn.SoDong; r++)
            {
                if (tn.Chu(r, 1).Trim() != "Tháng") continue;
                for (int c = 3; c <= 60; c += 4)
                {
                    string ten = tn.Chu(r + 1, c).Trim();
                    if (ten.Length == 0) continue;
                    khoi.Add(new KeyValuePair<string, int[]>(ten, new[] { r + 3, c }));
                }
            }
            // dòng tổng đội có khối riêng ("Đội cấp nước số N") ở cuối
            var vungCoKhoi = moi.Where(v => v.Loai != LoaiVungDma.TongDoi).ToList();
            if (khoi.Count > vungCoKhoi.Count && !moi.Any(v => v.Loai == LoaiVungDma.TongDoi))
                moi.Add(new VungDmaSx { DoiId = doiId, Dma = "Tổng cộng", Loai = LoaiVungDma.TongDoi });

            // giữ Id cũ khi trùng tên (để giữ số liệu các năm khác)
            var dungRoi = new HashSet<int>();
            foreach (var v in moi)
            {
                var trung = cu.FirstOrDefault(x => !dungRoi.Contains(x.Id) && x.Loai == v.Loai && ChuanHoa(x.Dma) == ChuanHoa(v.Dma) && ChuanHoa(x.Dmz) == ChuanHoa(v.Dmz))
                         ?? (v.Loai == LoaiVungDma.TongDoi ? cu.FirstOrDefault(x => !dungRoi.Contains(x.Id) && x.Loai == LoaiVungDma.TongDoi) : null);
                v.Id = trung != null ? trung.Id : 0;
                if (trung != null) dungRoi.Add(trung.Id);
            }
            int viTri = dl.Vung.FindIndex(x => x.DoiId == doiId);
            if (viTri < 0) viTri = dl.Vung.Count;
            foreach (var x in cu) if (!dungRoi.Contains(x.Id)) dl.XoaVung(x.Id); else dl.Vung.Remove(x);
            viTri = Math.Min(viTri, dl.Vung.Count);
            foreach (var v in moi) if (v.Id == 0) v.Id = dl.CapId();
            dl.Vung.InsertRange(viTri, moi);
            kq.SoVung = moi.Count;

            // 2. số liệu: khối thứ i ↔ vùng thứ i (theo thứ tự), dòng tổng đội ↔ khối cuối
            var thuTu = moi.Where(v => v.Loai != LoaiVungDma.TongDoi).ToList();
            var tongDoiV = moi.FirstOrDefault(v => v.Loai == LoaiVungDma.TongDoi);
            if (tongDoiV != null) thuTu.Add(tongDoiV);
            for (int i = 0; i < khoi.Count && i < thuTu.Count; i++)
            {
                VungDmaSx v = thuTu[i];
                int r0 = khoi[i].Value[0], c0 = khoi[i].Value[1];
                for (int dongKy = 1; dongKy <= 12; dongKy++)
                {
                    int r = r0 + dongKy - 1;
                    // cột "Kỳ hóa đơn" ghi "Kỳ 02/2026": lấy đúng kỳ thật (file mới theo năm báo cáo kỳ 02 → kỳ 01 năm sau, file gốc kỳ 01 → 12)
                    int namKy = kq.Nam, ky = dongKy;
                    var mk = System.Text.RegularExpressions.Regex.Match(tn.Chu(r, 2), @"(\d{1,2})\s*/\s*(\d{4})");
                    if (mk.Success) { ky = int.Parse(mk.Groups[1].Value); namKy = int.Parse(mk.Groups[2].Value); if (ky < 1 || ky > 12) { ky = dongKy; namKy = kq.Nam; } }
                    var s = new SoDma { CapVao = GiaTri(tn, r, c0, 0), ChuanThu = GiaTri(tn, r, c0 + 1, 0) };
                    if (s.CapVao == null || s.ChuanThu == null)
                    {
                        // ô tỷ lệ gõ tay (không phải công thức)
                        TT.OXls o = tn.Lay(r, c0 + 3);
                        if (o != null && o.Formula == null && o.Number != null) s.TyLe = o.Number;
                    }
                    SoDma dich = dl.LayHoacTao(v.Id, namKy, ky);
                    dich.CapVao = s.CapVao; dich.ChuanThu = s.ChuanThu; dich.TyLe = s.TyLe;
                    dl.Don(v.Id, namKy, ky);
                    if (!s.Trong) kq.SoO++;
                }
            }

            // 3. ghi chú
            TT.TrangXls tg = book.FirstOrDefault(t => t.Ten.Trim() == TrangGhiChu);
            if (tg != null)
            {
                var dong = new List<string>();
                for (int r = 2; r <= tg.SoDong; r++)
                {
                    string s = tg.Chu(r, 1);
                    if (s.Trim().Length > 0) dong.Add(s.Trim());
                }
                dl.DatGhiChu(doiId, kq.Nam, dong);
                kq.SoGhiChu = dong.Count;
            }
            return kq;
        }

        static string ChuanHoa(string s) { return TT.NhapExcel.ChuanHoa(s ?? ""); }

        /// <summary>Giá trị số của ô; ô công thức chưa có kết quả lưu sẵn thì tự tính (+ - * / ngoặc, tham chiếu ô cùng trang).</summary>
        static double? GiaTri(TT.TrangXls t, int r, int c, int sau)
        {
            TT.OXls o = t.Lay(r, c);
            if (o == null) return null;
            if (o.Number != null) return o.Number;
            if (o.Formula == null || sau > 20) return null;
            try { return new BieuThuc(o.Formula, t, sau + 1).Tinh(); }
            catch (Exception) { return null; }
        }

        class BieuThuc
        {
            readonly string f; int i; readonly TT.TrangXls t; readonly int sau;
            public BieuThuc(string f, TT.TrangXls t, int sau) { this.f = f.Replace(" ", "").Replace("$", ""); this.t = t; this.sau = sau; }
            public double? Tinh() { double? v = Cong(); if (i != f.Length) throw new FormatException(); return v; }
            double? Cong()
            {
                double? v = Nhan();
                while (i < f.Length && (f[i] == '+' || f[i] == '-'))
                {
                    char op = f[i++];
                    double? w = Nhan();
                    v = (v ?? 0) + (op == '+' ? 1 : -1) * (w ?? 0);
                }
                return v;
            }
            double? Nhan()
            {
                double? v = Don();
                while (i < f.Length && (f[i] == '*' || f[i] == '/'))
                {
                    char op = f[i++];
                    double? w = Don();
                    if (v == null || w == null) return null;
                    v = op == '*' ? v * w : v / w;
                }
                return v;
            }
            double? Don()
            {
                if (i < f.Length && f[i] == '-') { i++; double? v = Don(); return -v; }
                if (i < f.Length && f[i] == '(') { i++; double? v = Cong(); if (i >= f.Length || f[i] != ')') throw new FormatException(); i++; return v; }
                int b = i;
                if (i < f.Length && char.IsLetter(f[i]))
                {
                    while (i < f.Length && char.IsLetterOrDigit(f[i])) i++;
                    int r, c;
                    if (!TT.XlsxReader.TachO(f.Substring(b, i - b), out r, out c)) throw new FormatException();
                    return GiaTri(t, r, c, sau);
                }
                while (i < f.Length && (char.IsDigit(f[i]) || f[i] == '.')) i++;
                if (b == i) throw new FormatException();
                return double.Parse(f.Substring(b, i - b), CultureInfo.InvariantCulture);
            }
        }

        // --------------------------------------------------------- ghi file nhập liệu

        static readonly TT.XKieu TieuDe = new TT.XKieu { Co = 16, Dam = true, Ngang = "center" };
        static readonly TT.XKieu Dau = new TT.XKieu { Co = 12, Dam = true, Ngang = "center", Khung = true, XuongDong = true, Nen = "FFDDEBF7" };
        static readonly TT.XKieu OChu = new TT.XKieu { Co = 12, Khung = true, XuongDong = true };
        static readonly TT.XKieu OChuGiua = OChu.Voi(k => k.Ngang = "center");
        static readonly TT.XKieu OTinh = new TT.XKieu { Co = 12, Khung = true, Ngang = "right", DinhDang = "#,##0" };
        static readonly TT.XKieu OLk = OTinh.Voi(k => { k.Dam = true; k.Nen = "FFBDD7EE"; });
        static readonly TT.XKieu Thuong = new TT.XKieu { Co = 12 };
        static readonly TT.XKieu Nghieng = new TT.XKieu { Co = 12, Nghieng = true, Mau = "FF595959" };

        /// <summary>File Excel nhập liệu của đội, năm (điền sẵn số đã có). Sửa xong nạp lại bằng "Nhập từ Excel…".</summary>
        public static TT.XSo SoNhapLieu(DuLieuDma dl, DuLieu sx, int doiId, int nam)
        {
            var so = new TT.XSo();
            string doi = TenDoiDai(sx, doiId);
            var hd = so.Them("Hướng dẫn");
            hd.Ngang = false;
            hd.RongCot[1] = 120;
            string[] dongHd =
            {
                "HƯỚNG DẪN FILE NHẬP LIỆU THẤT THOÁT VÙNG DMA - " + doi.ToUpper(),
                "",
                "1. Trang \"" + TrangVung + "\": danh sách vùng DMA / DMZ, số hộ KH, kích cỡ TLK, vị trí lắp, ghi chú. Dòng \"Tổng ...\" là đồng hồ tổng của vùng DMA; dòng \"Tổng cộng\" là toàn đội (số hộ tự cộng).",
                "2. Trang \"" + TrangNhap + "\": ô B2 là năm. Mỗi kỳ chỉ nhập 2 cột nền vàng: SL cấp vào vùng (m3) và SL chuẩn thu (m3); SL thất thoát và TL TT (%) tự tính.",
                "   Kỳ nào chỉ có tỷ lệ (không có sản lượng) thì gõ thẳng số % vào cột TL TT. Năm báo cáo N gồm kỳ 02/N đến kỳ 01/N+1 (tháng 1 đến 12/N), luỹ kế = tổng 12 kỳ.",
                "3. Trang \"" + TrangGhiChu + "\": mỗi dòng một ghi chú, in ở cuối báo cáo tổng hợp.",
                "4. Xong, trong phần mềm Báo cáo SXKD mở \"Nhập số liệu DMA\" > \"Nhập từ Excel…\" để nạp file này (thay danh sách vùng và số liệu năm của đội).",
                "5. Giữ thứ tự các khối trong trang \"" + TrangNhap + "\" đúng thứ tự vùng trong trang \"" + TrangVung + "\" (khối cuối là toàn đội)."
            };
            for (int i = 0; i < dongHd.Length; i++) hd.Dat(i + 1, 1, dongHd[i], i == 0 ? TieuDe.Voi(k => k.Ngang = "left") : Thuong);

            // Thông tin vùng
            var tv = so.Them(TrangVung);
            tv.Ngang = true;
            double[] rong = { 34, 42, 12, 16, 26, 48 };
            for (int c = 0; c < rong.Length; c++) tv.RongCot[c + 1] = rong[c];
            tv.GopO(1, 1, 1, 6, "THÔNG TIN VÙNG DMA - " + doi.ToUpper(), TieuDe);
            tv.CaoDong[1] = 30;
            string[] dau = { "Vùng DMA", "DMZ", "Số hộ KH", "Kích cở TLK", "Vị trí lắp", "Ghi chú" };
            for (int c = 0; c < dau.Length; c++) tv.Dat(2, c + 1, dau[c], Dau);
            int r = 3;
            var vung = dl.CuaDoi(doiId);
            foreach (var nhom in dl.NhomDma(doiId))
            {
                int r1 = r;
                foreach (var v in nhom)
                {
                    TT.XKieu k = v.LaTong ? OChu.Voi(x => { x.Dam = true; x.Nen = "FFBDD7EE"; }) : OChu;
                    tv.Dat(r, 2, v.Dmz, k);
                    if (v.SoHo != null) tv.Dat(r, 3, v.SoHo.Value, OTinh.Voi(x => { x.Dam = v.LaTong; x.Nen = v.LaTong ? "FFBDD7EE" : null; }));
                    else tv.Kieu(r, 3, OTinh);
                    tv.Dat(r, 4, v.KichCo, k.Voi(x => x.Ngang = "center"));
                    tv.Dat(r, 5, v.ViTri, k);
                    tv.Dat(r, 6, v.GhiChu, k);
                    r++;
                }
                tv.GopO(r1, 1, r - 1, 1, nhom[0].Dma, OChu.Voi(x => x.Dam = true));
            }
            var td = vung.FirstOrDefault(v => v.Loai == LoaiVungDma.TongDoi);
            if (td != null)
            {
                tv.GopO(r, 1, r, 2, string.IsNullOrWhiteSpace(td.Dma) ? "Tổng cộng" : td.Dma, OChuGiua.Voi(x => { x.Dam = true; x.Nen = "FFBDD7EE"; }));
                double? h = dl.SoHo(td);
                if (h != null) tv.Dat(r, 3, h.Value, OLk); else tv.Kieu(r, 3, OLk);
                for (int c = 4; c <= 6; c++) tv.Kieu(r, c, OLk);
            }
            tv.LapTu = 2; tv.LapDen = 2; tv.CoDinhDong = 2;

            // Nhập liệu
            var tn = so.Them(TrangNhap);
            tn.Ngang = true;
            tn.RongCot[1] = 16; tn.RongCot[2] = 15;
            for (int c = 3; c <= 14; c++) tn.RongCot[c] = (c - 3) % 4 == 3 ? 11 : 14;
            tn.GopO(1, 1, 1, 14, "SỐ LIỆU THẤT THOÁT CÁC VÙNG DMA - " + doi.ToUpper(), TieuDe);
            tn.CaoDong[1] = 30;
            tn.Dat(2, 1, "Năm báo cáo:", new TT.XKieu { Co = 12, Dam = true });
            tn.Dat(2, 2, nam, new TT.XKieu { Co = 12, Dam = true, Ngang = "center", Nen = "FFFFF2CC", Khung = true });
            tn.Dat(2, 4, "Ô nền vàng: nhập số liệu. Các ô khác tự tính.", Nghieng);
            var thuTu = vung.Where(v => v.Loai != LoaiVungDma.TongDoi).ToList();
            if (td != null) thuTu.Add(td);
            int dong = 4;
            for (int i = 0; i < thuTu.Count; i += 3)
            {
                KhoiChiTiet(tn, dong, thuTu.Skip(i).Take(3).ToList(), dl, sx, nam, true);
                dong += 18;
            }

            // Ghi chú
            var tg = so.Them(TrangGhiChu);
            tg.RongCot[1] = 140;
            tg.Dat(1, 1, "GHI CHÚ / NHẬN XÉT ĐƯA VÀO BÁO CÁO (mỗi dòng một ghi chú)", TieuDe.Voi(k => k.Ngang = "left"));
            int g = 3;
            foreach (string s in dl.LayGhiChu(doiId, nam)) tg.Dat(g++, 1, s, Thuong);
            return so;
        }

        /// <summary>Một khối 3 vùng (như trang Chi tiết): 3 dòng tiêu đề, 12 kỳ, lũy kế. [nhap] = file nhập liệu (ô vàng, công thức).</summary>
        internal static void KhoiChiTiet(TT.XTrang t, int r0, List<VungDmaSx> ds, DuLieuDma dl, DuLieu sx, int nam, bool nhap)
        {
            TT.XKieu dauThuong = new TT.XKieu { Co = 14, Dam = true, Ngang = "center", Khung = true, XuongDong = true };
            TT.XKieu dauNen = dauThuong.Voi(k => k.Nen = "FFDDEBF7");
            TT.XKieu tenThuong = dauThuong.Voi(k => k.Dam = false);
            TT.XKieu tenNen = tenThuong.Voi(k => k.Nen = "FFDDEBF7");
            TT.XKieu oChu = new TT.XKieu { Co = 14, Ngang = "center", Khung = true };
            TT.XKieu soN = new TT.XKieu { Co = 14, Ngang = "right", Khung = true, DinhDang = "#,##0" };
            TT.XKieu tlN = soN.Voi(k => { k.DinhDang = "#,##0.00"; k.Dam = true; });
            TT.XKieu soNhap = soN.Voi(k => k.Nen = "FFFFF2CC");
            TT.XKieu tlNhap = tlN.Voi(k => k.Nen = "FFFFF2CC");
            TT.XKieu lk = new TT.XKieu { Co = 14, Dam = true, Ngang = "center", Khung = true, Nen = "FFBDD7EE" };
            TT.XKieu lkSo = lk.Voi(k => { k.Ngang = "right"; k.DinhDang = "#,##0"; });
            TT.XKieu lkTl = lk.Voi(k => { k.Ngang = "right"; k.DinhDang = "#,##0.00"; });
            Func<TT.XKieu, double?, TT.XKieu> am = (k, v) => v.HasValue && v.Value < 0 ? k.Voi(x => x.Mau = "FFFF0000") : k;

            t.CaoDong[r0] = 37.5; t.CaoDong[r0 + 1] = 37.5; t.CaoDong[r0 + 2] = 56.25;
            t.GopO(r0, 1, r0 + 2, 1, "Tháng", dauThuong);
            t.GopO(r0, 2, r0 + 2, 2, "Kỳ hóa đơn", dauThuong);
            for (int ky = 1; ky <= 12; ky++)
            {
                t.Dat(r0 + 2 + ky, 1, TenThangBc(nam, ky), oChu);
                t.Dat(r0 + 2 + ky, 2, TenKyBc(nam, ky), oChu);
            }
            int rLk = r0 + 15;
            t.GopO(rLk, 1, rLk, 2, "Luỹ kế năm " + nam, lk);
            for (int j = 0; j < 3; j++)
            {
                int c = 3 + j * 4;
                VungDmaSx v = j < ds.Count ? ds[j] : null;
                bool tong = v != null && v.LaTong;
                bool doi = v != null && v.Loai == LoaiVungDma.TongDoi;
                string nhom = v == null ? "" : doi ? TenDoiDai(sx, v.DoiId) : v.Dma;
                string ten = v == null ? "" : doi ? TenDoiDai(sx, v.DoiId) : v.Dmz;
                t.GopO(r0, c, r0, c + 3, nhom, tong ? dauNen : dauThuong);
                t.GopO(r0 + 1, c, r0 + 1, c + 3, ten, tong ? tenNen.Voi(k => k.Dam = true) : tenThuong);
                string[] dau = { doi ? "SL phát ra (m3)" : "SL cấp vào vùng (m3)", "SL chuẩn thu (m3)", "SL nước thất thoát (m3)", "TL TT (%)" };
                for (int q = 0; q < 4; q++) t.Dat(r0 + 2, c + q, dau[q], dauThuong);
                string A = TT.XlsxReader.TenCot(c), B = TT.XlsxReader.TenCot(c + 1), C = TT.XlsxReader.TenCot(c + 2);
                for (int ky = 1; ky <= 12; ky++)
                {
                    int r = r0 + 2 + ky;
                    KqDma kq = v == null ? new KqDma() : dl.TinhBc(v.Id, nam, ky);
                    SoDma s = v == null ? null : dl.LayBc(v.Id, nam, ky);
                    if (nhap)
                    {
                        if (kq.CapVao != null) t.Dat(r, c, kq.CapVao.Value, soNhap); else t.Kieu(r, c, soNhap);
                        if (kq.ChuanThu != null) t.Dat(r, c + 1, kq.ChuanThu.Value, soNhap); else t.Kieu(r, c + 1, soNhap);
                        t.CongThuc(r, c + 2, "IF(OR(" + A + r + "=\"\"," + B + r + "=\"\"),\"\"," + A + r + "-" + B + r + ")", (object)kq.ThatThoat ?? "", am(soN, kq.ThatThoat));
                        if (s != null && s.TyLe != null && (s.CapVao == null || s.ChuanThu == null)) t.Dat(r, c + 3, s.TyLe.Value, am(tlNhap, s.TyLe));
                        else t.CongThuc(r, c + 3, "IF(OR(" + A + r + "=\"\"," + B + r + "=\"\"),\"\",IF(" + A + r + "=0,\"\"," + C + r + "/" + A + r + "*100))", (object)kq.TyLe ?? "", am(tlN, kq.TyLe));
                    }
                    else
                    {
                        Dat(t, r, c, kq.CapVao, am(soN, kq.CapVao));
                        Dat(t, r, c + 1, kq.ChuanThu, am(soN, kq.ChuanThu));
                        Dat(t, r, c + 2, kq.ThatThoat, am(soN, kq.ThatThoat));
                        Dat(t, r, c + 3, kq.TyLe, am(tlN, kq.TyLe));
                    }
                }
                KqDma l = v == null ? new KqDma() : dl.LuyKe(v.Id, nam, 12);
                int rd = r0 + 3, rc = r0 + 14;   // cả 12 tháng của năm báo cáo
                if (nhap)
                {
                    t.CongThuc(rLk, c, "IF(COUNT(" + A + rd + ":" + A + rc + ")=0,\"\",SUM(" + A + rd + ":" + A + rc + "))", (object)l.CapVao ?? "", lkSo);
                    t.CongThuc(rLk, c + 1, "IF(COUNT(" + B + rd + ":" + B + rc + ")=0,\"\",SUM(" + B + rd + ":" + B + rc + "))", (object)l.ChuanThu ?? "", lkSo);
                    t.CongThuc(rLk, c + 2, "IF(OR(" + A + rLk + "=\"\"," + B + rLk + "=\"\"),\"\"," + A + rLk + "-" + B + rLk + ")", (object)l.ThatThoat ?? "", am(lkSo, l.ThatThoat));
                    t.CongThuc(rLk, c + 3, "IF(OR(" + A + rLk + "=\"\"," + B + rLk + "=\"\"),\"\",IF(" + A + rLk + "=0,\"\"," + C + rLk + "/" + A + rLk + "*100))", (object)l.TyLe ?? "", am(lkTl, l.TyLe));
                }
                else
                {
                    Dat(t, rLk, c, l.CapVao, lkSo);
                    Dat(t, rLk, c + 1, l.ChuanThu, lkSo);
                    Dat(t, rLk, c + 2, l.ThatThoat, am(lkSo, l.ThatThoat));
                    Dat(t, rLk, c + 3, l.TyLe, am(lkTl, l.TyLe));
                }
            }
        }

        static void Dat(TT.XTrang t, int r, int c, double? v, TT.XKieu k)
        {
            if (v.HasValue) t.Dat(r, c, v.Value, k); else t.Kieu(r, c, k);
        }
    }

    // ====================================================================================================
    // Báo cáo thất thoát DMA: Tổng hợp tỷ lệ (vùng × kỳ) và Số liệu chi tiết (khối 3 vùng), như file mẫu
    // ====================================================================================================
    public static class BaoCaoDma
    {
        public static string TenFile(DuLieu sx, int doiId, int nam)
        {
            return "Bao cao that thoat DMA " + BoDauTen(FileDma.TenDoiNgan(sx, doiId)) + " nam " + nam;
        }

        static string BoDauTen(string s) { return TT.NhapExcel.BoDau(s ?? "").Replace("Đ", "D").Replace("đ", "d"); }

        static void DatO(TT.XTrang t, int r, int c, double? v, TT.XKieu k)
        {
            if (v.HasValue) t.Dat(r, c, v.Value, k); else t.Kieu(r, c, k);
        }

        public static string TenFileBangNam(DuLieu sx, int doiId, int nam)
        {
            return "Bang tong hop ty le that thoat nuoc " + BoDauTen(FileDma.TenDoiNgan(sx, doiId)) + " nam " + nam;
        }

        /// <summary>Tháng cuối (1..12) của năm báo cáo đã có số hoặc đã tạo kỳ; 0 nếu chưa có.</summary>
        public static int ThangCuoi(DuLieuDma dl, int doiId, int nam)
        {
            for (int i = 12; i >= 1; i--) if (dl.CoKyBc(doiId, nam, i)) return i;
            return 0;
        }

        /// <summary>Tên DMA bỏ số thứ tự đầu ("8. Cầu Cái Tư - Phạm Hùng" → "Cầu Cái Tư - Phạm Hùng").</summary>
        static string TenGon(string dma)
        {
            var m = System.Text.RegularExpressions.Regex.Match(dma ?? "", @"^\s*\d+\s*[\.\)]\s*(.*)$");
            return m.Success ? m.Groups[1].Value : (dma ?? "");
        }

        public static TT.XSo SoBangNam(DuLieuDma dl, DuLieu sx, int doiId, int nam)
        {
            var so = new TT.XSo();
            BangNam(so.Them("TH TLTT nam " + nam), dl, sx, doiId, nam);
            return so;
        }

        /// <summary>
        /// Bảng tổng hợp tỷ lệ thất thoát nước năm (mẫu phòng): mỗi DMZ một dòng, tỷ lệ tháng 1 đến tháng báo cáo (kỳ HĐ = tháng + 1),
        /// phát ra / chuẩn thu tháng báo cáo, luỹ kế (phát ra, chuẩn thu, thất thoát, tỷ lệ), so cùng kỳ, so KH, kế hoạch năm.
        /// </summary>
        public static void BangNam(TT.XTrang t, DuLieuDma dl, DuLieu sx, int doiId, int nam)
        {
            int M = Math.Max(1, ThangCuoi(dl, doiId, nam));
            var dau = new TT.XKieu { Co = 11, Dam = true, Ngang = "center", Khung = true, XuongDong = true };
            var dauNghieng = dau.Voi(k => { k.Dam = false; k.Nghieng = true; });
            var ten = new TT.XKieu { Co = 11, Ngang = "left", Khung = true, XuongDong = true };
            var tenDam = ten.Voi(k => k.Dam = true);
            var nhomK = new TT.XKieu { Co = 11, Ngang = "center", Khung = true, XuongDong = true };
            var tl = new TT.XKieu { Co = 11, Ngang = "center", Khung = true, DinhDang = "#,##0.00" };
            var sl = new TT.XKieu { Co = 11, Ngang = "right", Khung = true, DinhDang = "#,##0" };
            Func<TT.XKieu, double?, TT.XKieu> am = (k, v) => v.HasValue && v.Value < 0 ? k.Voi(x => x.Mau = "FFFF0000") : k;

            int cT = 3, cPr = cT + M, cCt = cPr + 1, cLk = cCt + 1, cCk = cLk + 4, cSkh = cCk + 1, cKh = cCk + 2;
            t.RongCot[1] = 13; t.RongCot[2] = 34;
            for (int i = 0; i < M; i++) t.RongCot[cT + i] = 9;
            t.RongCot[cPr] = 11; t.RongCot[cCt] = 11;
            for (int c = cLk; c < cLk + 4; c++) t.RongCot[c] = 12;
            t.RongCot[cLk + 3] = 9;
            t.RongCot[cCk] = 9; t.RongCot[cSkh] = 9; t.RongCot[cKh] = 10;

            var cty = new TT.XKieu { Co = 11, Dam = true, Ngang = "center" };
            t.GopO(1, 1, 1, 3, sx.CaiDat.TenCongTy1, cty);
            t.GopO(2, 1, 2, 3, sx.CaiDat.TenCongTy2, cty);
            t.GopO(4, 1, 4, cKh, "BẢNG TỔNG HỢP TỶ LỆ THẤT THOÁT NƯỚC NĂM " + nam, new TT.XKieu { Co = 13, Dam = true, Ngang = "center" });
            t.CaoDong[4] = 22;

            int h1 = 6, h2 = 7;
            t.GopO(h1, 1, h2, 1, "STT", dau);
            t.GopO(h1, 2, h2, 2, "Tên đơn vị", dau);
            t.GopO(h1, cT, h1, cCt, "Tỷ lệ thất thoát từng tháng năm " + nam, dau);
            for (int i = 1; i <= M; i++)
            {
                string ky = i < 12 ? "HĐ Kỳ " + (i + 1) : "HĐ Kỳ 1/" + (nam + 1);
                t.Dat(h2, cT + i - 1, "Tháng " + i + "\n(" + ky + ")", dau);
            }
            t.Dat(h2, cPr, "Phát ra\ntháng " + M, dau);
            t.Dat(h2, cCt, "Chuẩn thu\ntháng " + M, dau);
            t.GopO(h1, cLk, h1, cLk + 3, "Luỹ kế đến tháng " + M + " năm " + nam, dau);
            string[] lk = { "Tổng nước\nphát ra", "Tổng nước\nchuẩn thu", "Nước\nthất thoát", "Tỷ lệ TT\n%" };
            for (int q = 0; q < 4; q++) t.Dat(h2, cLk + q, lk[q], dau);
            t.GopO(h1, cCk, h2, cCk, "So với\ncùng kỳ", dau);
            t.GopO(h1, cSkh, h2, cSkh, "So KH\n" + nam, dau);
            t.GopO(h1, cKh, h2, cKh, "Kế\nhoạch\nnăm\n" + nam, dau);
            t.CaoDong[h1] = 22; t.CaoDong[h2] = 48;

            int r = h2 + 1;
            Action<VungDmaSx, string, bool> dong = (v, tenDong, dam) =>
            {
                t.Dat(r, 2, tenDong, dam ? tenDam : ten);
                for (int i = 1; i <= M; i++)
                {
                    double? x = dl.TinhBc(v.Id, nam, i).TyLe;
                    var k = tl.Voi(z => { z.Dam = dam; z.Nghieng = i == M; });
                    if (x.HasValue) t.Dat(r, cT + i - 1, x.Value, am(k, x)); else t.Dat(r, cT + i - 1, "-", k);
                }
                KqDma th = dl.TinhBc(v.Id, nam, M), l = dl.LuyKe(v.Id, nam, M), lTruoc = dl.LuyKe(v.Id, nam - 1, M);
                var kSl = sl.Voi(z => z.Dam = dam);
                DatO(t, r, cPr, th.CapVao, kSl);
                DatO(t, r, cCt, th.ChuanThu, kSl);
                DatO(t, r, cLk, l.CapVao, kSl);
                DatO(t, r, cLk + 1, l.ChuanThu, kSl);
                DatO(t, r, cLk + 2, l.ThatThoat, am(kSl, l.ThatThoat));
                var kTl = tl.Voi(z => z.Dam = dam);
                DatO(t, r, cLk + 3, l.TyLe, am(kTl, l.TyLe));
                // so cùng kỳ (điểm %): chỉ khi năm trước có số đủ các tháng như năm nay (tránh so luỹ kế 1 tháng với cả năm)
                int coNay = 0, coTruoc = 0;
                for (int i = 1; i <= M; i++) { if (dl.TinhBc(v.Id, nam, i).CapVao.HasValue) coNay++; if (dl.TinhBc(v.Id, nam - 1, i).CapVao.HasValue) coTruoc++; }
                double? ck = l.TyLe.HasValue && lTruoc.TyLe.HasValue && coTruoc >= coNay ? l.TyLe - lTruoc.TyLe : null;   // điểm %
                DatO(t, r, cCk, ck, am(kTl, ck));
                t.Kieu(r, cSkh, kTl);
                t.Kieu(r, cKh, kTl);
                t.CaoDong[r] = tenDong.Length > 30 ? 30 : 18;
                r++;
            };
            // như mẫu: ẩn DMZ / vùng chưa có số liệu trong năm, không có dòng tổng đội
            Func<VungDmaSx, bool> coSo = v =>
            {
                for (int i = 1; i <= M; i++) { var k = dl.TinhBc(v.Id, nam, i); if (k.CapVao.HasValue || k.ChuanThu.HasValue) return true; }
                return false;
            };
            foreach (var nhom in dl.NhomDma(doiId))
            {
                int r1 = r;
                var con = nhom.Where(x => x.Loai == LoaiVungDma.Vung && coSo(x)).ToList();
                var tong = nhom.FirstOrDefault(x => x.Loai == LoaiVungDma.TongDma);
                if (tong != null && con.Count > 0)
                {
                    for (int k = 0; k < con.Count; k++) dong(con[k], "DMZ " + (k + 1) + ": " + con[k].Dmz, false);
                    dong(tong, "Tổng " + nhom[0].Dma, true);
                }
                else if (tong != null)
                {
                    if (!coSo(tong)) continue;
                    dong(tong, TenGon(nhom[0].Dma), false);
                }
                else
                {
                    var hien = nhom.Where(coSo).ToList();
                    if (hien.Count == 0) continue;
                    foreach (var x in hien) dong(x, x.TenHien, false);
                }
                if (r - 1 > r1) t.GopO(r1, 1, r - 1, 1, nhom[0].Dma, nhomK);
                else t.Dat(r1, 1, nhom[0].Dma, nhomK);
                if (r - r1 == 1) t.CaoDong[r1] = 30;
            }
            t.Ngang = true;
            t.CoDinhDong = h2; t.CoDinhCot = 2;
        }

        public static TT.XSo TaoSo(DuLieuDma dl, DuLieu sx, int doiId, int nam, bool tongHop, bool chiTiet)
        {
            var so = new TT.XSo();
            if (tongHop) TongHop(so.Them("Tổng hợp TLTT"), dl, sx, doiId, nam);
            if (chiTiet) ChiTiet(so.Them("Chi tiết SL"), dl, sx, doiId, nam);
            return so;
        }

        public static void TongHop(TT.XTrang t, DuLieuDma dl, DuLieu sx, int doiId, int nam)
        {
            const double Co = 14;
            var dau = new TT.XKieu { Co = Co, Dam = true, Ngang = "center", Khung = true, XuongDong = true };
            var dauNen = dau.Voi(k => k.Nen = "FFDDEBF7");
            var dauTong = dau.Voi(k => k.Nen = "FFBDD7EE");
            var tenNen = dauNen.Voi(k => k.Dam = false);
            var oSo = new TT.XKieu { Co = Co, Ngang = "center", Khung = true, XuongDong = true, DinhDang = "#,##0.00" };
            var oHo = oSo.Voi(k => k.DinhDang = "#,##0");
            var oChu = oSo.Voi(k => k.DinhDang = null);
            var lk = dauTong.Voi(k => k.DinhDang = "#,##0.00");
            Func<TT.XKieu, double?, TT.XKieu> am = (k, v) => v.HasValue && v.Value < 0 ? k.Voi(x => x.Mau = "FFFF0000") : k;

            var nhom = dl.NhomDma(doiId);
            var doi = dl.CuaDoi(doiId).FirstOrDefault(v => v.Loai == LoaiVungDma.TongDoi);
            var cot = new List<VungDmaSx>();
            foreach (var n in nhom) cot.AddRange(n);
            if (doi != null) cot.Add(doi);
            int soCot = cot.Count + 1;

            t.Ngang = true;
            t.RongCot[1] = 12;
            for (int c = 2; c <= soCot; c++) t.RongCot[c] = 10.5;
            if (doi != null) t.RongCot[soCot] = 12;
            t.CaoDong[1] = 39; t.CaoDong[2] = 75; t.CaoDong[3] = 112.5; t.CaoDong[5] = 78;
            t.GopO(1, 1, 1, Math.Max(2, soCot), "TỔNG HỢP TỶ LỆ THẤT THOÁT " + FileDma.TenDoiNgan(sx, doiId).ToUpper() + " - NĂM " + nam,
                new TT.XKieu { Co = 22, Dam = true, Ngang = "center", XuongDong = true });
            t.Dat(2, 1, "Vùng DMA", dau);
            t.Dat(3, 1, "DMZ", dau);
            t.Dat(4, 1, "Số hộ KH", dau);
            t.Dat(5, 1, "Kích cở TLK", dau);
            for (int ky = 1; ky <= 12; ky++) t.Dat(5 + ky, 1, ky < 12 ? "Kỳ " + (ky + 1) : "Kỳ 1/" + (nam + 1), dau);
            t.Dat(18, 1, "Luỹ kế", dauTong);

            int col = 2;
            foreach (var n in nhom)
            {
                t.GopO(2, col, 2, col + n.Count - 1, n[0].Dma, dauNen);
                col += n.Count;
            }
            if (doi != null) t.GopO(2, col, 3, col, "Tổng " + DoiNgan(sx, doiId), dauTong);
            for (int j = 0; j < cot.Count; j++)
            {
                var v = cot[j];
                int c = j + 2;
                bool la = v.LaTong;
                if (v.Loai != LoaiVungDma.TongDoi) t.Dat(3, c, v.Dmz, la ? dauTong : tenNen);
                double? ho = dl.SoHo(v);
                if (ho != null) t.Dat(4, c, ho.Value, oHo.Voi(k => k.Dam = la)); else t.Kieu(4, c, oHo);
                t.Dat(5, c, v.Loai == LoaiVungDma.TongDoi ? "" : v.KichCo, oChu.Voi(k => k.Dam = la));
                for (int ky = 1; ky <= 12; ky++)
                {
                    double? tl = dl.TinhBc(v.Id, nam, ky).TyLe;
                    var k = am(oSo.Voi(x => x.Dam = la), tl);
                    if (tl != null) t.Dat(5 + ky, c, tl.Value, k); else t.Dat(5 + ky, c, "-", k);
                }
                double? l = dl.LuyKe(v.Id, nam, 12).TyLe;
                if (l != null) t.Dat(18, c, l.Value, am(lk, l)); else t.Dat(18, c, "-", lk);
            }
            t.Dat(20, 1, "Ghi chú:", new TT.XKieu { Co = Co, Dam = true });
            int r = 21;
            foreach (string g in dl.LayGhiChu(doiId, nam).Concat(dl.GhiChuKy(doiId, nam)))
            {
                t.GopO(r, 1, r, Math.Max(2, soCot), g, new TT.XKieu { Co = Co, Ngang = "left", XuongDong = true });
                t.CaoDong[r] = g.Length > soCot * 9 ? 42 : 21;
                r++;
            }
            t.CoDinhDong = 5; t.CoDinhCot = 1;
        }

        static string DoiNgan(DuLieu sx, int doiId)
        {
            DonVi d = sx.TimDonVi(doiId);
            if (d == null) return "";
            return d.SoDoiThatThoat > 0 ? "Đội " + d.SoDoiThatThoat : d.TenHien;
        }

        public static void ChiTiet(TT.XTrang t, DuLieuDma dl, DuLieu sx, int doiId, int nam)
        {
            t.Ngang = true;
            t.RongCot[1] = 16; t.RongCot[2] = 15;
            for (int c = 3; c <= 14; c++) t.RongCot[c] = (c - 3) % 4 == 3 ? 11 : 14;
            t.GopO(1, 1, 1, 14, "SỐ LIỆU CHI TIẾT THẤT THOÁT CÁC VÙNG DMA - " + FileDma.TenDoiDai(sx, doiId).ToUpper() + " - NĂM " + nam,
                new TT.XKieu { Co = 18, Dam = true, Ngang = "center", XuongDong = true });
            t.CaoDong[1] = 30;
            var vung = dl.CuaDoi(doiId);
            var thuTu = vung.Where(v => v.Loai != LoaiVungDma.TongDoi).ToList();
            thuTu.AddRange(vung.Where(v => v.Loai == LoaiVungDma.TongDoi));
            int dong = 4;
            for (int i = 0; i < thuTu.Count; i += 3)
            {
                FileDma.KhoiChiTiet(t, dong, thuTu.Skip(i).Take(3).ToList(), dl, sx, nam, false);
                dong += 18;
            }
        }
    }
}
