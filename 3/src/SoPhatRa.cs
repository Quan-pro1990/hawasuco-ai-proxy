using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    // ====================================================================================================
    // SỔ THEO DÕI NƯỚC PHÁT RA HÀNG NGÀY (theo file "THEO DÕI NƯỚC PHÁT RA TOÀN CTY _ 2027.xlsx")
    // Sổ riêng: file DuLieu/so_phat_ra.xml, không liên kết với số liệu SXKD hay thất thoát DMA.
    // ====================================================================================================

    public enum CachTinhDH { ChiSo, SanLuong, CongThuc }

    public class DonViSo
    {
        public int Id;
        public string Ten = "";      // ĐCNS 1
        public string TenDai = "";   // Đội cấp nước số 1
    }

    public class DongHoSo
    {
        public int Id;
        public string Ma = "";
        public int DonVi;
        public string Ten = "";
        public bool MuaSi;
        public string NhomNguon = "";   // vd "Nhà máy Tám Ngàn": gộp tiêu đề các đồng hồ liền nhau
        public double CongSuat;         // sản lượng cho phép khai thác m³/ngày đêm (0 = không ghi)
        public CachTinhDH CachTinh = CachTinhDH.ChiSo;
        public string CongThuc = "";    // vd "TN931 - TN931MN"
        public double HeSo = 1;         // hệ số nhân của đồng hồ
        public bool An;                 // chỉ theo dõi, không đưa vào bảng tổng hợp
        public bool KhongCong;          // có cột trên bảng tổng hợp nhưng không cộng vào tổng đội (vd tăng áp)
        public string NguonMua = "";    // liên doanh bán sỉ (bảng mua nước), vd "LD TÁM NGÀN"
        public string TenMua = "";
        public int ThuTuMua;
        public string GhiChu = "";

        public DongHoSo Chep() { return (DongHoSo)MemberwiseClone(); }
        public string TenMuaHien { get { return string.IsNullOrEmpty(TenMua) ? Ten : TenMua; } }
    }

    public class ODocSo
    {
        public double? CS;      // chỉ số đồng hồ lúc chốt trong ngày
        public double? SL;      // sản lượng nhập tay (đè lên sản lượng tính từ chỉ số / công thức)
        public string GhiChu;
        public bool Trong { get { return CS == null && SL == null && string.IsNullOrEmpty(GhiChu); } }
    }

    public class SoPhatRa
    {
        public int NgayChot = 20;       // kỳ bắt đầu từ ngày này
        public int LechThang = 2;       // kỳ k năm N bắt đầu ngày chốt của tháng (k - LechThang)
        public string Cty = "TOÀN CÔNG TY CẤP NƯỚC HẬU GIANG";
        public readonly List<DonViSo> DonVi = new List<DonViSo>();
        public readonly List<DongHoSo> DongHo = new List<DongHoSo>();
        public readonly SortedDictionary<DateTime, Dictionary<int, ODocSo>> Ngay = new SortedDictionary<DateTime, Dictionary<int, ODocSo>>();
        public readonly Dictionary<string, string> GhiChu = new Dictionary<string, string>();   // "nam|ky"

        // ---------------- danh mục ----------------
        public DonViSo TimDonVi(int id) { return DonVi.FirstOrDefault(d => d.Id == id); }
        public DongHoSo TimDongHo(int id) { return DongHo.FirstOrDefault(d => d.Id == id); }
        public DongHoSo TimMa(string ma)
        {
            if (string.IsNullOrEmpty(ma)) return null;
            return DongHo.FirstOrDefault(d => string.Equals(d.Ma, ma.Trim(), StringComparison.OrdinalIgnoreCase));
        }
        public string TenDonVi(int id) { var d = TimDonVi(id); return d == null ? "?" : d.Ten; }
        public string TenDaiDonVi(int id) { var d = TimDonVi(id); return d == null ? "?" : (string.IsNullOrEmpty(d.TenDai) ? d.Ten : d.TenDai); }
        public int CapId() { return DongHo.Count == 0 ? 1 : DongHo.Max(d => d.Id) + 1; }
        public int CapIdDonVi() { return DonVi.Count == 0 ? 1 : DonVi.Max(d => d.Id) + 1; }

        public List<DongHoSo> CuaDonVi(int dv) { return DongHo.Where(d => d.DonVi == dv).ToList(); }

        /// <summary>Cột của bảng tổng hợp đơn vị: tự sản xuất trước, mua sỉ sau (giữ thứ tự danh mục).</summary>
        public List<DongHoSo> CotDonVi(int dv)
        {
            var ds = DongHo.Where(d => d.DonVi == dv && !d.An).ToList();
            return ds.Where(d => !d.MuaSi).Concat(ds.Where(d => d.MuaSi)).ToList();
        }

        /// <summary>Nhóm bảng mua nước sỉ theo liên doanh bán sỉ.</summary>
        public List<List<DongHoSo>> NhomMua()
        {
            var ds = DongHo.Where(d => d.MuaSi && !d.An && !string.IsNullOrEmpty(d.NguonMua)).ToList();
            var thuTu = new Dictionary<DongHoSo, int>();
            for (int i = 0; i < ds.Count; i++) thuTu[ds[i]] = (ds[i].ThuTuMua > 0 ? ds[i].ThuTuMua : 1000) * 1000 + i;
            return ds.GroupBy(d => d.NguonMua.Trim().ToUpper())
                .Select(g => g.OrderBy(d => thuTu[d]).ToList())
                .OrderBy(g => thuTu[g[0]]).ToList();
        }

        // ---------------- số liệu ngày ----------------
        public ODocSo Lay(DateTime d, int dh)
        {
            Dictionary<int, ODocSo> n;
            ODocSo o;
            if (Ngay.TryGetValue(d.Date, out n) && n.TryGetValue(dh, out o)) return o;
            return null;
        }

        public ODocSo LayHoacTao(DateTime d, int dh)
        {
            Dictionary<int, ODocSo> n;
            if (!Ngay.TryGetValue(d.Date, out n)) { n = new Dictionary<int, ODocSo>(); Ngay[d.Date] = n; }
            ODocSo o;
            if (!n.TryGetValue(dh, out o)) { o = new ODocSo(); n[dh] = o; }
            return o;
        }

        public void Don(DateTime d, int dh)
        {
            Dictionary<int, ODocSo> n;
            if (!Ngay.TryGetValue(d.Date, out n)) return;
            ODocSo o;
            if (n.TryGetValue(dh, out o) && o.Trong) n.Remove(dh);
            if (n.Count == 0) Ngay.Remove(d.Date);
        }

        public double? ChiSo(int dh, DateTime d) { var o = Lay(d, dh); return o == null ? null : o.CS; }
        public double? SlNhap(int dh, DateTime d) { var o = Lay(d, dh); return o == null ? null : o.SL; }
        public string GhiChuNgay(int dh, DateTime d) { var o = Lay(d, dh); return o == null ? null : o.GhiChu; }

        public void DatChiSo(int dh, DateTime d, double? v) { LayHoacTao(d, dh).CS = v; Don(d, dh); }
        public void DatSl(int dh, DateTime d, double? v) { LayHoacTao(d, dh).SL = v; Don(d, dh); }
        public void DatGhiChuNgay(int dh, DateTime d, string v) { LayHoacTao(d, dh).GhiChu = string.IsNullOrWhiteSpace(v) ? null : v.Trim(); Don(d, dh); }

        /// <summary>Sản lượng đã nhập tay hay tự tính.</summary>
        public bool LaNhapTay(DongHoSo m, DateTime d) { return m.CachTinh != CachTinhDH.SanLuong && SlNhap(m.Id, d) != null; }

        /// <summary>Sản lượng ngày d = (chỉ số ngày d − chỉ số ngày trước) × hệ số; hoặc số nhập tay; hoặc theo công thức.</summary>
        public double? SanLuong(DongHoSo m, DateTime d) { return SanLuong(m, d.Date, 0); }

        double? SanLuong(DongHoSo m, DateTime d, int sau)
        {
            if (m == null || sau > 12) return null;
            double? nhap = SlNhap(m.Id, d);
            if (nhap != null) return nhap;
            switch (m.CachTinh)
            {
                case CachTinhDH.ChiSo:
                case CachTinhDH.SanLuong:   // nguồn gõ sản lượng: nếu không gõ mà có chỉ số 2 ngày thì tính theo chỉ số
                    double? a = ChiSo(m.Id, d), b = ChiSo(m.Id, d.AddDays(-1));
                    if (a == null || b == null) return null;
                    return Math.Round((a.Value - b.Value) * (m.HeSo == 0 ? 1 : m.HeSo), 3);
                case CachTinhDH.CongThuc:
                    var pt = TachCongThuc(m.CongThuc);
                    if (pt == null || pt.Count == 0) return null;
                    double tong = 0;
                    foreach (var p in pt)
                    {
                        if (p.Ma == null) { tong += p.Dau * p.So; continue; }
                        double? v = SanLuong(TimMa(p.Ma), d, sau + 1);
                        if (v == null) return null;
                        tong += p.Dau * p.So * v.Value;
                    }
                    return tong;
            }
            return null;
        }

        public double? TongDonVi(int dv, DateTime d)
        {
            double t = 0; bool co = false;
            foreach (var m in CotDonVi(dv)) { if (m.KhongCong) continue; double? v = SanLuong(m, d); if (v != null) { t += v.Value; co = true; } }
            return co ? t : (double?)null;
        }

        public double? TongCty(DateTime d)
        {
            double t = 0; bool co = false;
            foreach (var dv in DonVi) { double? v = TongDonVi(dv.Id, d); if (v != null) { t += v.Value; co = true; } }
            return co ? t : (double?)null;
        }

        public double? TongMua(DateTime d)
        {
            double t = 0; bool co = false;
            foreach (var g in NhomMua()) foreach (var m in g) { double? v = SanLuong(m, d); if (v != null) { t += v.Value; co = true; } }
            return co ? t : (double?)null;
        }

        // ---------------- công thức "A - B + 2*C" ----------------
        public class PhanCongThuc { public int Dau = 1; public double So = 1; public string Ma; }

        public static List<PhanCongThuc> TachCongThuc(string ct)
        {
            var kq = new List<PhanCongThuc>();
            if (string.IsNullOrWhiteSpace(ct)) return kq;
            string s = ct.Replace(" ", "").TrimStart('=');
            int i = 0;
            while (i < s.Length)
            {
                var p = new PhanCongThuc();
                if (s[i] == '+' || s[i] == '-') { p.Dau = s[i] == '-' ? -1 : 1; i++; }
                int j = i;
                while (j < s.Length && s[j] != '+' && s[j] != '-') j++;
                string tu = s.Substring(i, j - i);
                if (tu.Length == 0) return null;
                int sao = tu.IndexOf('*');
                if (sao >= 0)
                {
                    double h;
                    if (!double.TryParse(tu.Substring(0, sao).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out h)) return null;
                    p.So = h; tu = tu.Substring(sao + 1);
                }
                double hang;
                if (double.TryParse(tu.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out hang) && sao < 0) { p.So = hang; p.Ma = null; }
                else p.Ma = tu;
                kq.Add(p);
                i = j;
            }
            return kq;
        }

        /// <summary>Kiểm tra công thức: mã có trong danh mục và không vòng lặp. Trả null nếu đúng.</summary>
        public static string KiemTraCongThuc(IList<DongHoSo> ds, DongHoSo m)
        {
            var pt = TachCongThuc(m.CongThuc);
            if (pt == null || pt.Count == 0) return "Công thức của \"" + m.Ten + "\" chưa đúng (ví dụ: TN931 - TN931MN).";
            foreach (var p in pt)
            {
                if (p.Ma == null) continue;
                if (!ds.Any(x => string.Equals(x.Ma, p.Ma, StringComparison.OrdinalIgnoreCase)))
                    return "Công thức của \"" + m.Ten + "\" có mã \"" + p.Ma + "\" không có trong danh mục.";
            }
            // vòng lặp
            Func<DongHoSo, int, bool> vong = null;
            vong = (x, sau) =>
            {
                if (sau > 30) return true;
                if (x.CachTinh != CachTinhDH.CongThuc) return false;
                var t = TachCongThuc(x.CongThuc);
                if (t == null) return false;
                foreach (var p in t)
                {
                    if (p.Ma == null) continue;
                    if (string.Equals(p.Ma, m.Ma, StringComparison.OrdinalIgnoreCase)) return true;
                    var y = ds.FirstOrDefault(z => string.Equals(z.Ma, p.Ma, StringComparison.OrdinalIgnoreCase));
                    if (y != null && vong(y, sau + 1)) return true;
                }
                return false;
            };
            if (vong(m, 0)) return "Công thức của \"" + m.Ten + "\" bị vòng lặp (tự tham chiếu lại chính nó).";
            return null;
        }

        // ---------------- kỳ ----------------
        public DateTime BatDau(int nam, int ky) { return new DateTime(nam, ky, Math.Min(NgayChot, 28)).AddMonths(-LechThang); }
        public DateTime KetThuc(int nam, int ky) { return BatDau(nam, ky).AddMonths(1).AddDays(-1); }

        public void KyCua(DateTime d, out int nam, out int ky)
        {
            int chot = Math.Min(NgayChot, 28);
            DateTime bd = d.Day >= chot ? new DateTime(d.Year, d.Month, chot) : new DateTime(d.Year, d.Month, chot).AddMonths(-1);
            DateTime k = bd.AddMonths(LechThang);
            nam = k.Year; ky = k.Month;
        }

        public List<DateTime> NgayCuaKy(int nam, int ky)
        {
            var ds = new List<DateTime>();
            for (DateTime d = BatDau(nam, ky); d <= KetThuc(nam, ky); d = d.AddDays(1)) ds.Add(d);
            return ds;
        }

        public string TieuDeKy(int nam, int ky)
        {
            DateTime a = BatDau(nam, ky), b = KetThuc(nam, ky).AddDays(1);
            string tu = a.Year == b.Year ? a.ToString("dd/MM") : a.ToString("dd/MM/yyyy");
            return "TỪ " + tu + " ĐẾN " + b.ToString("dd/MM/yyyy") + "  (KỲ " + ky + "/" + nam + ")";
        }

        public static string Thu(DateTime d)
        {
            return d.DayOfWeek == DayOfWeek.Sunday ? "CN" : "T" + ((int)d.DayOfWeek + 1);
        }

        /// <summary>Các kỳ đã có số liệu (năm*100+kỳ).</summary>
        public SortedSet<int> CacKy()
        {
            var s = new SortedSet<int>();
            foreach (var d in Ngay.Keys) { int n, k; KyCua(d, out n, out k); s.Add(n * 100 + k); }
            return s;
        }

        public string LayGhiChu(int nam, int ky) { string s; return GhiChu.TryGetValue(nam + "|" + ky, out s) ? s : ""; }
        public void DatGhiChu(int nam, int ky, string s)
        {
            if (string.IsNullOrWhiteSpace(s)) GhiChu.Remove(nam + "|" + ky); else GhiChu[nam + "|" + ky] = s.Trim();
        }

        // ---------------- XML ----------------
        static string F(double v) { return v.ToString("R", CultureInfo.InvariantCulture); }
        static double D(XAttribute a, double mac) { double v; return a != null && double.TryParse(a.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : mac; }
        static string S(XAttribute a) { return a == null ? "" : a.Value; }

        public XDocument GhiXml()
        {
            var goc = new XElement("SoPhatRa", new XAttribute("NgayChot", NgayChot), new XAttribute("LechThang", LechThang), new XAttribute("Cty", Cty));
            foreach (var d in DonVi) goc.Add(new XElement("DonVi", new XAttribute("Id", d.Id), new XAttribute("Ten", d.Ten), new XAttribute("TenDai", d.TenDai)));
            foreach (var m in DongHo)
                goc.Add(new XElement("DongHo", new XAttribute("Id", m.Id), new XAttribute("Ma", m.Ma), new XAttribute("DonVi", m.DonVi), new XAttribute("Ten", m.Ten),
                    new XAttribute("Nhom", m.MuaSi ? "MuaSi" : "TuSX"), new XAttribute("NhomNguon", m.NhomNguon ?? ""), new XAttribute("CongSuat", F(m.CongSuat)),
                    new XAttribute("CachTinh", m.CachTinh.ToString()), new XAttribute("CongThuc", m.CongThuc ?? ""), new XAttribute("An", m.An ? 1 : 0), new XAttribute("KhongCong", m.KhongCong ? 1 : 0),
                    new XAttribute("NguonMua", m.NguonMua ?? ""), new XAttribute("TenMua", m.TenMua ?? ""), new XAttribute("ThuTuMua", m.ThuTuMua),
                    new XAttribute("HeSo", F(m.HeSo)), new XAttribute("GhiChu", m.GhiChu ?? "")));
            foreach (var kv in Ngay)
            {
                var n = new XElement("Ngay", new XAttribute("N", kv.Key.ToString("yyyy-MM-dd")));
                foreach (var o in kv.Value.OrderBy(x => x.Key))
                {
                    if (o.Value.Trong) continue;
                    var e = new XElement("O", new XAttribute("D", o.Key));
                    if (o.Value.CS != null) e.Add(new XAttribute("CS", F(o.Value.CS.Value)));
                    if (o.Value.SL != null) e.Add(new XAttribute("SL", F(o.Value.SL.Value)));
                    if (!string.IsNullOrEmpty(o.Value.GhiChu)) e.Add(new XAttribute("GC", o.Value.GhiChu));
                    n.Add(e);
                }
                if (n.HasElements) goc.Add(n);
            }
            foreach (var kv in GhiChu.OrderBy(x => x.Key))
            {
                string[] p = kv.Key.Split('|');
                goc.Add(new XElement("GhiChu", new XAttribute("Nam", p[0]), new XAttribute("Ky", p[1]), kv.Value));
            }
            return new XDocument(goc);
        }

        public static SoPhatRa DocXml(XDocument x)
        {
            var s = new SoPhatRa();
            XElement g = x.Root;
            s.NgayChot = (int)D(g.Attribute("NgayChot"), 20);
            s.LechThang = (int)D(g.Attribute("LechThang"), 2);
            if (g.Attribute("Cty") != null) s.Cty = g.Attribute("Cty").Value;
            foreach (var e in g.Elements("DonVi"))
                s.DonVi.Add(new DonViSo { Id = (int)D(e.Attribute("Id"), 0), Ten = S(e.Attribute("Ten")), TenDai = S(e.Attribute("TenDai")) });
            foreach (var e in g.Elements("DongHo"))
            {
                var m = new DongHoSo
                {
                    Id = (int)D(e.Attribute("Id"), 0), Ma = S(e.Attribute("Ma")), DonVi = (int)D(e.Attribute("DonVi"), 0), Ten = S(e.Attribute("Ten")),
                    MuaSi = S(e.Attribute("Nhom")) == "MuaSi", NhomNguon = S(e.Attribute("NhomNguon")), CongSuat = D(e.Attribute("CongSuat"), 0),
                    CongThuc = S(e.Attribute("CongThuc")), An = S(e.Attribute("An")) == "1", KhongCong = S(e.Attribute("KhongCong")) == "1", NguonMua = S(e.Attribute("NguonMua")), TenMua = S(e.Attribute("TenMua")),
                    ThuTuMua = (int)D(e.Attribute("ThuTuMua"), 0), HeSo = D(e.Attribute("HeSo"), 1), GhiChu = S(e.Attribute("GhiChu"))
                };
                CachTinhDH ct;
                if (Enum.TryParse(S(e.Attribute("CachTinh")), out ct)) m.CachTinh = ct;
                s.DongHo.Add(m);
            }
            foreach (var n in g.Elements("Ngay"))
            {
                DateTime d;
                if (!DateTime.TryParseExact(S(n.Attribute("N")), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) continue;
                foreach (var e in n.Elements("O"))
                {
                    var o = s.LayHoacTao(d, (int)D(e.Attribute("D"), 0));
                    if (e.Attribute("CS") != null) o.CS = D(e.Attribute("CS"), 0);
                    if (e.Attribute("SL") != null) o.SL = D(e.Attribute("SL"), 0);
                    if (e.Attribute("GC") != null) o.GhiChu = e.Attribute("GC").Value;
                }
            }
            foreach (var e in g.Elements("GhiChu"))
                s.DatGhiChu((int)D(e.Attribute("Nam"), 0), (int)D(e.Attribute("Ky"), 0), e.Value);
            return s;
        }
    }

    // ====================================================================================================
    public class KhoSoPhatRa
    {
        public const string TenFile = "so_phat_ra.xml";
        public readonly string ThuMuc;
        public SoPhatRa Dl = new SoPhatRa();
        public string ThongBaoKhiMo;

        public KhoSoPhatRa(string thuMuc) { ThuMuc = thuMuc; }
        public string DuongDan { get { return Path.Combine(ThuMuc, TenFile); } }

        public void Doc()
        {
            if (File.Exists(DuongDan))
            {
                try { Dl = SoPhatRa.DocXml(XDocument.Load(DuongDan)); }
                catch (Exception ex)
                {
                    string hong = DuongDan + ".hong-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    try { File.Copy(DuongDan, hong, true); } catch (Exception) { }
                    ThongBaoKhiMo = "Không đọc được file sổ nước phát ra (" + ex.Message + "). Đã giữ bản lỗi: " + hong;
                    Dl = new SoPhatRa();
                }
                return;
            }
            Dl = Mau();
            if (Dl.DongHo.Count == 0) return;
            try
            {
                Luu();
                ThongBaoKhiMo = "Đã thêm Sổ theo dõi nước phát ra hàng ngày (sổ riêng, không liên kết số liệu khác) với danh mục " + Dl.DongHo.Count +
                    " đồng hồ của " + Dl.DonVi.Count + " đội và số liệu kỳ 1/2027 (20/11 đến 20/12/2026) theo file THEO DÕI NƯỚC PHÁT RA TOÀN CTY 2027.";
            }
            catch (Exception) { }
        }

        public static SoPhatRa Mau()
        {
            var mau = typeof(KhoSoPhatRa).Assembly.GetManifestResourceStream("BaoCaoSXKD.so-phat-ra-mau.xml");
            if (mau == null) return new SoPhatRa();
            using (mau) return SoPhatRa.DocXml(XDocument.Load(mau));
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
    // Xuất Excel: K{kỳ}{năm} (tổng hợp toàn công ty), LD K{kỳ}{năm} (mua sỉ), mỗi đội 1 trang chỉ số đồng hồ
    // ====================================================================================================
    public static class XuatSoPhatRa
    {
        const double Co = 12;
        static readonly TT.XKieu Dau = new TT.XKieu { Co = Co, Dam = true, Ngang = "center", Khung = true, XuongDong = true, Nen = "FFDDEBF7" };
        static readonly TT.XKieu DauTong = Dau.Voi(k => k.Nen = "FFBDD7EE");
        static readonly TT.XKieu ONgay = new TT.XKieu { Co = Co, Ngang = "center", Khung = true };
        static readonly TT.XKieu OSo = new TT.XKieu { Co = Co, Ngang = "right", Khung = true, DinhDang = "#,##0" };
        static readonly TT.XKieu OCs = OSo.Voi(k => k.DinhDang = "#,##0");
        static readonly TT.XKieu OTong = OSo.Voi(k => { k.Dam = true; k.Nen = "FFF2F6FB"; });
        static readonly TT.XKieu OTay = OSo.Voi(k => k.Nen = "FFFCE4D6");   // sản lượng nhập tay (đè chỉ số)
        static readonly TT.XKieu OCuoi = OSo.Voi(k => { k.Dam = true; k.Nen = "FFDDEBF7"; });
        static readonly TT.XKieu OGhi = new TT.XKieu { Co = Co - 1, Khung = true, XuongDong = true, Ngang = "left" };

        public static string TenTrangK(int nam, int ky) { return "K" + ky + nam; }
        public static string TenTrangLD(int nam, int ky) { return "LD K" + ky + nam; }
        public static string TenTrangDv(SoPhatRa s, int dv) { return TT.XSo.TenTrangHopLe(s.TenDonVi(dv)); }
        public static string TenTrangBC(int nam, int ky) { return "BC K" + ky + nam; }
        public static string TenFileBC(int nam, int ky) { return "Bao cao thang nuoc phat ra ky " + ky + "-" + nam; }
        public static string TenFile(int nam, int ky) { return "So theo doi nuoc phat ra ky " + ky + "-" + nam; }

        static TT.XKieu Am(TT.XKieu k, double? v) { return v.HasValue && v.Value < 0 ? k.Voi(x => x.Mau = "FFFF0000") : k; }
        static string O(int r, int c) { return TT.XTrang.O(r, c); }
        static string Ref(string trang, int r, int c) { return TT.XSo.ThamChieuTrang(trang) + "!" + O(r, c); }

        class ViTri { public string Trang; public int Cot; }

        static double? GiaTri(TT.XTrang t, int r, int c)
        {
            SortedDictionary<int, TT.XO> dong;
            TT.XO o;
            if (!t.Dong.TryGetValue(r, out dong) || !dong.TryGetValue(c, out o) || o.GiaTri == null) return null;
            if (o.GiaTri is double) return (double)o.GiaTri;
            if (o.GiaTri is int) return (int)o.GiaTri;
            return null;
        }

        /// <param name="trang">null = cả sổ; "K", "LD" hoặc Id đơn vị dạng "DV{id}"</param>
        public static TT.XSo TaoSo(SoPhatRa s, int nam, int ky, string trang)
        {
            var so = new TT.XSo();
            var ngay = s.NgayCuaKy(nam, ky);
            // vị trí cột sản lượng của từng đồng hồ trên trang đội (để công thức của trang K tham chiếu)
            var vt = new Dictionary<int, ViTri>();
            const int r0Dv = 7;   // dòng đầu số liệu trên trang đội
            foreach (var dv in s.DonVi)
            {
                int c = 3;
                foreach (var m in s.CuaDonVi(dv.Id))
                {
                    if (m.CachTinh != CachTinhDH.CongThuc) c += 2;
                    vt[m.Id] = new ViTri { Trang = TenTrangDv(s, dv.Id), Cot = c };
                    c += 2;
                }
            }
            bool caSo = trang == null;
            TT.XTrang tk = null;
            if (caSo || trang == "K") tk = so.Them(TenTrangK(nam, ky));
            if (caSo || trang == "LD") { var t = so.Them(TenTrangLD(nam, ky)); MuaSi(t, s, nam, ky, ngay, caSo); }
            foreach (var dv in s.DonVi)
                if (caSo || trang == "DV" + dv.Id) TrangDonVi(so.Them(TenTrangDv(s, dv.Id)), s, dv.Id, nam, ky, ngay, vt, r0Dv, caSo);
            if (tk != null) TongHop(tk, s, nam, ky, ngay, caSo ? vt : null, r0Dv);
            if (caSo || trang == "BC") BaoCaoThang(so.Them(TenTrangBC(nam, ky)), s, nam, ky);
            return so;
        }

        public static TT.XSo TaoSo(SoPhatRa s, int nam, int ky) { return TaoSo(s, nam, ky, null); }

        // ---------------- Trang K: nhật ký sản lượng nước phát ra toàn công ty ----------------
        public const int R0K = 11;

        static void TongHop(TT.XTrang t, SoPhatRa s, int nam, int ky, List<DateTime> ngay, Dictionary<int, ViTri> vt, int r0Dv)
        {
            var nhom = new List<KeyValuePair<DonViSo, List<DongHoSo>>>();
            foreach (var dv in s.DonVi)
            {
                var cot = s.CotDonVi(dv.Id);
                if (cot.Count > 0) nhom.Add(new KeyValuePair<DonViSo, List<DongHoSo>>(dv, cot));
            }
            int c = 3;
            var cotDv = new List<int>();   // cột TỔNG của từng đơn vị
            foreach (var kv in nhom) { c += kv.Value.Count; cotDv.Add(c); c++; }
            int cCty = c, cCs = c + 1;
            t.Ngang = true;
            t.RongCot[1] = 6; t.RongCot[2] = 5;
            for (int i = 3; i <= cCty; i++) t.RongCot[i] = 10.5;
            t.RongCot[cCty] = 12; t.RongCot[cCs] = 10;
            t.CaoDong[9] = 33; t.CaoDong[10] = 30;
            var tieuDe = new TT.XKieu { Co = 16, Dam = true, Ngang = "center" };
            t.GopO(1, 1, 1, cCty, "NHẬT KÝ SẢN LƯỢNG NƯỚC PHÁT RA", tieuDe);
            t.GopO(2, 1, 2, cCty, s.Cty, tieuDe.Voi(k => k.Co = 14));
            t.GopO(3, 1, 3, cCty, s.TieuDeKy(nam, ky), new TT.XKieu { Co = 13, Dam = true, Nghieng = true, Ngang = "center" });
            t.GopO(5, 1, 7, 2, "Sản lượng cho phép khai thác m3/ngày.đêm", Dau.Voi(k => { k.Co = 10; k.Nen = null; }));
            t.Dat(5, cCs, "Công ty", Dau.Voi(k => k.Nen = null));
            t.GopO(8, 1, 10, 1, "Ngày", Dau);
            t.GopO(8, 2, 10, 2, "Thứ", Dau);
            var csCo = new List<string>();
            int col = 3;
            for (int g = 0; g < nhom.Count; g++)
            {
                var cot = nhom[g].Value;
                t.GopO(7, col, 7, cotDv[g], nhom[g].Key.Ten, Dau);
                // dòng 8: Tự SX / Mua sỉ
                int a = col;
                while (a < cotDv[g])
                {
                    bool mua = cot[a - col].MuaSi;
                    int b = a;
                    while (b + 1 < cotDv[g] && cot[b + 1 - col].MuaSi == mua) b++;
                    t.GopO(8, a, 8, b, mua ? "Mua sỉ" : "Tự SX", Dau);
                    a = b + 1;
                }
                // dòng 9-10: tên (gộp nhóm nguồn)
                a = col;
                while (a < cotDv[g])
                {
                    var m = cot[a - col];
                    if (string.IsNullOrEmpty(m.NhomNguon)) { t.GopO(9, a, 10, a, m.Ten, Dau.Voi(k => k.Dam = false)); a++; continue; }
                    int b = a;
                    while (b + 1 < cotDv[g] && cot[b + 1 - col].NhomNguon == m.NhomNguon) b++;
                    t.GopO(9, a, 9, b, m.NhomNguon, Dau.Voi(k => k.Dam = false));
                    for (int x = a; x <= b; x++) t.Dat(10, x, cot[x - col].Ten, Dau.Voi(k => k.Dam = false));
                    a = b + 1;
                }
                for (int i = 0; i < cot.Count; i++)
                {
                    if (cot[i].CongSuat > 0) { t.GopO(5, col + i, 6, col + i, cot[i].CongSuat, OSo.Voi(k => k.Ngang = "center")); if (!cot[i].MuaSi) csCo.Add(O(5, col + i)); }
                    else t.GopO(5, col + i, 6, col + i, "", OSo);
                }
                t.GopO(5, cotDv[g], 6, cotDv[g], "", OSo);
                t.GopO(8, cotDv[g], 10, cotDv[g], "TỔNG Đ" + (nhom[g].Key.Ten.Split(' ').Last()), DauTong);
                col = cotDv[g] + 1;
            }
            t.GopO(5, cCty, 6, cCty, "", OSo);
            t.GopO(7, cCty, 10, cCty, "TOÀN CÔNG TY", DauTong);
            t.CongThuc(6, cCs, csCo.Count > 0 ? string.Join("+", csCo) : "0", nhom.SelectMany(kv => kv.Value).Where(m => !m.MuaSi).Sum(m => m.CongSuat), OSo.Voi(k => k.Dam = true));

            int r = R0K;
            foreach (DateTime d in ngay)
            {
                t.Dat(r, 1, d.Day, ONgay);
                t.Dat(r, 2, SoPhatRa.Thu(d), ONgay);
                var tongCty = new List<string>();
                col = 3;
                for (int g = 0; g < nhom.Count; g++)
                {
                    var cot = nhom[g].Value;
                    for (int i = 0; i < cot.Count; i++)
                    {
                        double? v = s.SanLuong(cot[i], d);
                        ViTri p;
                        if (vt != null && vt.TryGetValue(cot[i].Id, out p))
                            t.CongThuc(r, col + i, "IF(" + Ref(p.Trang, r0Dv + (d - ngay[0]).Days, p.Cot) + "=\"\",\"\"," + Ref(p.Trang, r0Dv + (d - ngay[0]).Days, p.Cot) + ")", v.HasValue ? (object)v.Value : "", Am(OSo, v));
                        else if (v.HasValue) t.Dat(r, col + i, v.Value, Am(OSo, v));
                        else t.Kieu(r, col + i, OSo);
                    }
                    double? tg = s.TongDonVi(nhom[g].Key.Id, d);
                    var cong = new List<string>();
                    for (int i = 0; i < cot.Count; i++) if (!cot[i].KhongCong) cong.Add(O(r, col + i));
                    string dsCong = cong.Count == cot.Count ? O(r, col) + ":" + O(r, cotDv[g] - 1) : string.Join(",", cong);
                    if (cong.Count == 0) t.Kieu(r, cotDv[g], OTong);
                    else t.CongThuc(r, cotDv[g], "IF(COUNT(" + dsCong + ")=0,\"\",SUM(" + dsCong + "))", tg.HasValue ? (object)tg.Value : "", Am(OTong, tg));
                    tongCty.Add(O(r, cotDv[g]));
                    col = cotDv[g] + 1;
                }
                double? ct = s.TongCty(d);
                t.CongThuc(r, cCty, "IF(COUNT(" + string.Join(",", tongCty) + ")=0,\"\",SUM(" + string.Join(",", tongCty) + "))", ct.HasValue ? (object)ct.Value : "", Am(OTong, ct));
                r++;
            }
            int rCuoi = r - 1;
            t.GopO(r, 1, r, 2, "Trung bình", Dau);
            t.GopO(r + 1, 1, r + 1, 2, "Tổng cộng", DauTong);
            for (int cc = 3; cc <= cCty; cc++)
            {
                var vals = new List<double>();
                for (int rr = R0K; rr <= rCuoi; rr++)
                {
                    double? gv = GiaTri(t, rr, cc);
                    if (gv != null) vals.Add(gv.Value);
                }
                string vung = O(R0K, cc) + ":" + O(rCuoi, cc);
                t.CongThuc(r, cc, "IF(COUNT(" + vung + ")=0,\"\",AVERAGE(" + vung + "))", vals.Count > 0 ? (object)vals.Average() : "", OCuoi);
                t.CongThuc(r + 1, cc, "SUM(" + vung + ")", vals.Sum(), OCuoi.Voi(k => k.Nen = "FFBDD7EE"));
            }
            r += 3;
            t.Dat(r++, 1, "Ghi chú:", new TT.XKieu { Co = Co, Dam = true, GachChan = true });
            foreach (string dong in GhiChuKy(s, nam, ky, ngay))
                t.Dat(r++, 1, dong, new TT.XKieu { Co = Co, Nghieng = true });
            t.CoDinhDong = 10;
            t.LapTu = 7; t.LapDen = 10;
        }

        /// <summary>Ghi chú của kỳ + ghi chú từng ngày của các đồng hồ.</summary>
        public static List<string> GhiChuKy(SoPhatRa s, int nam, int ky, List<DateTime> ngay)
        {
            var ds = new List<string>();
            foreach (string l in s.LayGhiChu(nam, ky).Replace("\r", "").Split('\n'))
                if (l.Trim().Length > 0) ds.Add(l.Trim().StartsWith("-") ? l.Trim() : "- " + l.Trim());
            foreach (DateTime d in ngay)
                foreach (var m in s.DongHo)
                {
                    string g = s.GhiChuNgay(m.Id, d);
                    if (!string.IsNullOrEmpty(g)) ds.Add("- Ngày " + d.ToString("dd/MM") + " " + m.Ten + " (" + s.TenDonVi(m.DonVi) + "): " + g);
                }
            return ds;
        }


        // ---------------- Báo cáo tháng (kỳ): tổng hợp từ sổ hàng ngày ----------------
        public class ThongKe
        {
            public int SoNgay; public double Tong; public double? Max, Min; public DateTime NgayMax, NgayMin;
            public double? BinhQuan { get { return SoNgay > 0 ? Tong / SoNgay : (double?)null; } }
        }

        public static ThongKe Tinh(List<DateTime> ngay, Func<DateTime, double?> lay)
        {
            var k = new ThongKe();
            foreach (var d in ngay)
            {
                double? v = lay(d);
                if (v == null) continue;
                k.SoNgay++; k.Tong += v.Value;
                if (k.Max == null || v.Value > k.Max.Value) { k.Max = v; k.NgayMax = d; }
                if (k.Min == null || v.Value < k.Min.Value) { k.Min = v; k.NgayMin = d; }
            }
            return k;
        }

        public static void KyTruoc(int nam, int ky, out int n, out int k)
        {
            n = ky == 1 ? nam - 1 : nam; k = ky == 1 ? 12 : ky - 1;
        }

        static void BaoCaoThang(TT.XTrang t, SoPhatRa s, int nam, int ky)
        {
            var ngay = s.NgayCuaKy(nam, ky);
            int nt, kt;
            KyTruoc(nam, ky, out nt, out kt);
            var ngayTruoc = s.NgayCuaKy(nt, kt);
            const int N = 15;
            t.Ngang = true;
            double[] rong = { 5, 30, 8, 10, 7, 13, 11, 10, 7, 10, 7, 9, 13, 11, 9 };
            for (int i = 0; i < N; i++) t.RongCot[i + 1] = rong[i];
            var tieuDe = new TT.XKieu { Co = 15, Dam = true, Ngang = "center" };
            t.GopO(1, 1, 1, N, "BÁO CÁO SẢN LƯỢNG NƯỚC PHÁT RA KỲ " + ky + "/" + nam, tieuDe);
            t.GopO(2, 1, 2, N, s.Cty, tieuDe.Voi(k => k.Co = 13));
            t.GopO(3, 1, 3, N, "Từ ngày " + ngay[0].ToString("dd/MM/yyyy") + " đến ngày " + ngay[ngay.Count - 1].ToString("dd/MM/yyyy") + " (" + ngay.Count + " ngày)",
                new TT.XKieu { Co = 12, Nghieng = true, Ngang = "center" });
            t.CaoDong[5] = 30; t.CaoDong[6] = 30;
            string[] dau = { "STT", "Đơn vị / nguồn nước", "Loại", "CS cho phép (m3/ngđ)", "Số ngày có SL", "Tổng sản lượng kỳ (m3)", "Bình quân (m3/ngày)" };
            for (int i = 0; i < dau.Length; i++) t.GopO(5, i + 1, 6, i + 1, dau[i], Dau);
            t.GopO(5, 8, 5, 9, "Cao nhất", Dau); t.Dat(6, 8, "m3", Dau); t.Dat(6, 9, "Ngày", Dau);
            t.GopO(5, 10, 5, 11, "Thấp nhất", Dau); t.Dat(6, 10, "m3", Dau); t.Dat(6, 11, "Ngày", Dau);
            t.GopO(5, 12, 6, 12, "% công suất (BQ/CS)", Dau);
            t.GopO(5, 13, 5, 15, "So kỳ trước (" + kt + "/" + nt + ")", DauTong);
            t.Dat(6, 13, "BQ kỳ trước (m3/ngày)", DauTong); t.Dat(6, 14, "Tăng/giảm BQ (m3/ngày)", DauTong); t.Dat(6, 15, "Tăng/giảm (%)", DauTong);
            for (int i = 1; i <= N; i++) t.Dat(7, i, i, Dau.Voi(k => { k.Dam = false; k.Nghieng = true; k.Co = 10; k.Nen = null; }));

            var chu = new TT.XKieu { Co = Co, Khung = true, XuongDong = true };
            var giua = chu.Voi(k => k.Ngang = "center");
            var tl = OSo.Voi(k => k.DinhDang = "0.0");
            int r = 8;
            Action<int, string, string, string, double, ThongKe, ThongKe, bool, string> dong = (stt, ten, loai, _x, cs, a, b, dam, nen) =>
            {
                Func<TT.XKieu, TT.XKieu> kk = k => k.Voi(x => { x.Dam = dam; if (nen != null) x.Nen = nen; });
                t.Dat(r, 1, stt > 0 ? (object)stt : _x, kk(giua));
                t.Dat(r, 2, ten, kk(chu));
                t.Dat(r, 3, loai, kk(giua));
                if (cs > 0) t.Dat(r, 4, cs, kk(OSo.Voi(x => x.Nghieng = dam))); else t.Kieu(r, 4, kk(OSo));
                t.Dat(r, 5, a.SoNgay, kk(giua));
                if (a.SoNgay > 0)
                {
                    t.Dat(r, 6, a.Tong, kk(Am(OSo, a.Tong)));
                    t.Dat(r, 7, a.BinhQuan.Value, kk(OSo));
                    t.Dat(r, 8, a.Max.Value, kk(OSo)); t.Dat(r, 9, a.NgayMax.ToString("dd/MM"), kk(giua));
                    t.Dat(r, 10, a.Min.Value, kk(Am(OSo, a.Min))); t.Dat(r, 11, a.NgayMin.ToString("dd/MM"), kk(giua));
                    if (cs > 0 && !dam) t.Dat(r, 12, a.BinhQuan.Value / cs * 100, kk(a.BinhQuan.Value > cs ? tl.Voi(x => x.Mau = "FFFF0000") : tl)); else t.Kieu(r, 12, kk(tl));
                }
                else for (int c = 6; c <= 12; c++) t.Kieu(r, c, kk(c == 9 || c == 11 ? giua : OSo));
                if (b.SoNgay > 0)
                {
                    t.Dat(r, 13, b.BinhQuan.Value, kk(OSo));
                    if (a.SoNgay > 0)
                    {
                        double ch = a.BinhQuan.Value - b.BinhQuan.Value;
                        t.Dat(r, 14, ch, kk(Am(OSo, ch)));
                        if (b.BinhQuan.Value != 0) t.Dat(r, 15, ch / b.BinhQuan.Value * 100, kk(Am(tl.Voi(x => x.DinhDang = "#,##0.00"), ch))); else t.Kieu(r, 15, kk(tl));
                    }
                    else { t.Kieu(r, 14, kk(OSo)); t.Kieu(r, 15, kk(tl)); }
                }
                else for (int c = 13; c <= 15; c++) t.Kieu(r, c, kk(OSo));
                r++;
            };
            int stt0 = 0;
            string[] la = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };
            int g = 0;
            foreach (var dv in s.DonVi)
            {
                var cot = s.CotDonVi(dv.Id);
                if (cot.Count == 0) continue;
                int id = dv.Id;
                dong(0, s.TenDaiDonVi(id).ToUpper(), "", g < la.Length ? la[g] : (g + 1).ToString(), cot.Where(m => !m.MuaSi).Sum(m => m.CongSuat),
                    Tinh(ngay, d => s.TongDonVi(id, d)), Tinh(ngayTruoc, d => s.TongDonVi(id, d)), true, "FFDDEBF7");
                g++;
                int so = 0;
                foreach (var m in cot)
                {
                    var mm = m;
                    so++; stt0++;
                    dong(so, (string.IsNullOrEmpty(m.NhomNguon) ? "" : m.NhomNguon + " - ") + m.Ten + (m.KhongCong ? " (không cộng tổng)" : ""), m.MuaSi ? "Mua sỉ" : "Tự SX", null, m.CongSuat,
                        Tinh(ngay, d => s.SanLuong(mm, d)), Tinh(ngayTruoc, d => s.SanLuong(mm, d)), false, null);
                }
            }
            var tongCs = s.DonVi.SelectMany(d => s.CotDonVi(d.Id)).Where(m => !m.MuaSi).Sum(m => m.CongSuat);
            dong(0, "TOÀN CÔNG TY", "", "", tongCs, Tinh(ngay, s.TongCty), Tinh(ngayTruoc, s.TongCty), true, "FFBDD7EE");
            Func<bool, DateTime, double?> theoLoai = (mua, d) =>
            {
                double? tg = null;
                foreach (var dv in s.DonVi) foreach (var m in s.CotDonVi(dv.Id)) if (!m.KhongCong && m.MuaSi == mua) { double? v = s.SanLuong(m, d); if (v != null) tg = (tg ?? 0) + v.Value; }
                return tg;
            };
            dong(0, "   Trong đó: tự sản xuất", "Tự SX", "", 0, Tinh(ngay, d => theoLoai(false, d)), Tinh(ngayTruoc, d => theoLoai(false, d)), false, "FFF2F6FB");
            dong(0, "   Trong đó: mua sỉ", "Mua sỉ", "", 0, Tinh(ngay, d => theoLoai(true, d)), Tinh(ngayTruoc, d => theoLoai(true, d)), false, "FFF2F6FB");
            var tc = Tinh(ngay, s.TongCty); var tm = Tinh(ngay, d => theoLoai(true, d));
            var tct = Tinh(ngayTruoc, s.TongCty); var tmt = Tinh(ngayTruoc, d => theoLoai(true, d));
            t.Dat(r, 1, "", giua); t.GopO(r, 2, r, 5, "Tỷ lệ mua nước sỉ / tổng nước phát ra (%)", chu.Voi(k => k.Dam = true));
            if (tc.Tong != 0) t.Dat(r, 6, tm.Tong / tc.Tong * 100, tl.Voi(k => { k.Dam = true; k.DinhDang = "#,##0.00"; })); else t.Kieu(r, 6, tl);
            for (int c = 7; c <= 12; c++) t.Kieu(r, c, OSo);
            if (tct.Tong != 0) t.Dat(r, 13, tmt.Tong / tct.Tong * 100, tl.Voi(k => k.DinhDang = "#,##0.00")); else t.Kieu(r, 13, OSo);
            t.Kieu(r, 14, OSo); t.Kieu(r, 15, OSo);
            r += 2;

            // nước mua sỉ theo liên doanh
            var nhom = s.NhomMua();
            if (nhom.Count > 0)
            {
                t.GopO(r, 1, r, N, "NƯỚC MUA SỈ THEO ĐƠN VỊ BÁN SỈ", new TT.XKieu { Co = 12, Dam = true, Ngang = "left" });
                r++;
                int i = 0;
                foreach (var gm in nhom)
                {
                    var ds = gm;
                    i++;
                    dong(i, gm[0].NguonMua.Trim().ToUpper() + " (" + string.Join(", ", gm.Select(m => m.TenMuaHien)) + ")", "Mua sỉ", null, gm.Sum(m => m.CongSuat),
                        Tinh(ngay, d => { double? x = null; foreach (var m in ds) { double? v = s.SanLuong(m, d); if (v != null) x = (x ?? 0) + v.Value; } return x; }),
                        Tinh(ngayTruoc, d => { double? x = null; foreach (var m in ds) { double? v = s.SanLuong(m, d); if (v != null) x = (x ?? 0) + v.Value; } return x; }), false, null);
                }
                r++;
            }
            var gc = GhiChuKy(s, nam, ky, ngay);
            t.Dat(r++, 1, "Ghi chú:", new TT.XKieu { Co = Co, Dam = true, GachChan = true });
            t.Dat(r++, 1, "- Kỳ " + ky + "/" + nam + " tính từ ngày " + ngay[0].ToString("dd/MM/yyyy") + " đến " + ngay[ngay.Count - 1].ToString("dd/MM/yyyy") + "; sản lượng ngày = chỉ số ngày đó − chỉ số ngày trước. % công suất = bình quân ngày / sản lượng cho phép khai thác. So kỳ trước theo bình quân ngày (kỳ đang nhập dở vẫn so được).", new TT.XKieu { Co = Co - 1, Nghieng = true });
            foreach (string l in gc) t.Dat(r++, 1, l, new TT.XKieu { Co = Co - 1, Nghieng = true });
            r++;
            t.GopO(r, 10, r, N, "Hậu Giang, ngày ...... tháng ...... năm ........", new TT.XKieu { Co = Co, Nghieng = true, Ngang = "center" });
            r++;
            t.GopO(r, 1, r, 5, "NGƯỜI LẬP BIỂU", new TT.XKieu { Co = Co, Dam = true, Ngang = "center" });
            t.GopO(r, 10, r, N, "LÃNH ĐẠO DUYỆT", new TT.XKieu { Co = Co, Dam = true, Ngang = "center" });
            t.CoDinhDong = 7;
            t.LapTu = 5; t.LapDen = 7;
        }

        // ---------------- Trang LD: nước mua sỉ ----------------
        static void MuaSi(TT.XTrang t, SoPhatRa s, int nam, int ky, List<DateTime> ngay, bool caSo)
        {
            var nhom = s.NhomMua();
            t.Ngang = true;
            t.RongCot[1] = 6; t.RongCot[2] = 5;
            int c = 3;
            var cotTong = new List<int>();   // cột tổng của nhóm (hoặc cột đơn)
            var cotNhom = new List<KeyValuePair<int, int>>();
            foreach (var g in nhom)
            {
                int a = c;
                c += g.Count;
                if (g.Count > 1) { cotTong.Add(c); c++; } else cotTong.Add(a);
                cotNhom.Add(new KeyValuePair<int, int>(a, c - 1));
            }
            int cTong = c, cTl = c + 1;
            for (int i = 3; i <= cTl; i++) t.RongCot[i] = 11;
            t.RongCot[cTong] = 13; t.RongCot[cTl] = 12;
            t.CaoDong[8] = 33;
            var tieuDe = new TT.XKieu { Co = 16, Dam = true, Ngang = "center" };
            t.GopO(1, 1, 1, cTl, "NHẬT KÝ SẢN LƯỢNG NƯỚC PHÁT RA", tieuDe);
            t.GopO(2, 1, 2, cTl, s.Cty, tieuDe.Voi(k => k.Co = 14));
            t.GopO(3, 1, 3, cTl, s.TieuDeKy(nam, ky), new TT.XKieu { Co = 13, Dam = true, Nghieng = true, Ngang = "center" });
            t.GopO(4, 1, 6, 2, "Sản lượng cho phép khai thác m3/ngày.đêm", Dau.Voi(k => { k.Co = 10; k.Nen = null; }));
            t.GopO(7, 1, 8, 1, "Ngày", Dau);
            t.GopO(7, 2, 8, 2, "Thứ", Dau);
            for (int g = 0; g < nhom.Count; g++)
            {
                int a = cotNhom[g].Key, b = cotNhom[g].Value;
                string ten = nhom[g][0].NguonMua.Trim().ToUpper();
                if (nhom[g].Count > 1)
                {
                    t.GopO(7, a, 7, b, ten, Dau);
                    for (int i = 0; i < nhom[g].Count; i++) t.Dat(8, a + i, nhom[g][i].TenMuaHien, Dau.Voi(k => k.Dam = false));
                    t.Dat(8, b, "TỔNG " + ten.Replace("LD ", ""), DauTong);
                    double cs = nhom[g].Sum(m => m.CongSuat);
                    if (cs > 0) t.Dat(6, b, cs, OSo);
                }
                else
                {
                    t.Dat(7, a, ten, Dau);
                    t.Dat(8, a, nhom[g][0].TenMuaHien, Dau.Voi(k => k.Dam = false));
                    if (nhom[g][0].CongSuat > 0) t.Dat(6, a, nhom[g][0].CongSuat, OSo);
                }
            }
            t.GopO(7, cTong, 8, cTong, "TỔNG MUA NƯỚC", DauTong);
            t.GopO(7, cTl, 8, cTl, "TỶ LỆ MUA NƯỚC (%)", DauTong);

            // vị trí cột của đồng hồ trên trang K (để tham chiếu khi xuất cả sổ)
            var cotK = new Dictionary<int, int>();
            int ck = 3, cCtyK = 0;
            foreach (var dv in s.DonVi)
            {
                var cot = s.CotDonVi(dv.Id);
                if (cot.Count == 0) continue;
                foreach (var m in cot) cotK[m.Id] = ck++;
                ck++;
            }
            cCtyK = ck;
            string tk = TenTrangK(nam, ky);

            int r = 9;
            foreach (DateTime d in ngay)
            {
                int rk = R0K + (d - ngay[0]).Days;
                t.Dat(r, 1, d.Day, ONgay);
                t.Dat(r, 2, SoPhatRa.Thu(d), ONgay);
                for (int g = 0; g < nhom.Count; g++)
                {
                    int a = cotNhom[g].Key;
                    for (int i = 0; i < nhom[g].Count; i++)
                    {
                        double? v = s.SanLuong(nhom[g][i], d);
                        if (caSo) t.CongThuc(r, a + i, "IF(" + Ref(tk, rk, cotK[nhom[g][i].Id]) + "=\"\",\"\"," + Ref(tk, rk, cotK[nhom[g][i].Id]) + ")", v.HasValue ? (object)v.Value : "", Am(OSo, v));
                        else if (v.HasValue) t.Dat(r, a + i, v.Value, Am(OSo, v)); else t.Kieu(r, a + i, OSo);
                    }
                    if (nhom[g].Count > 1)
                    {
                        double? tg = null;
                        foreach (var m in nhom[g]) { double? v = s.SanLuong(m, d); if (v != null) tg = (tg ?? 0) + v.Value; }
                        string vung = O(r, a) + ":" + O(r, cotNhom[g].Value - 1);
                        t.CongThuc(r, cotNhom[g].Value, "IF(COUNT(" + vung + ")=0,\"\",SUM(" + vung + "))", tg.HasValue ? (object)tg.Value : "", OTong);
                    }
                }
                double? tm = s.TongMua(d);
                string ds = string.Join(",", cotTong.Select(x => O(r, x)));
                t.CongThuc(r, cTong, "IF(COUNT(" + ds + ")=0,\"\",SUM(" + ds + "))", tm.HasValue ? (object)tm.Value : "", OTong);
                double? cty = s.TongCty(d);
                double? tl = tm.HasValue && cty.HasValue && cty.Value != 0 ? tm.Value / cty.Value * 100 : (double?)null;
                string mau = caSo ? Ref(tk, rk, cCtyK) : null;
                if (caSo) t.CongThuc(r, cTl, "IF(OR(" + O(r, cTong) + "=\"\"," + mau + "=\"\"," + mau + "=0),\"\"," + O(r, cTong) + "/" + mau + "*100)", tl.HasValue ? (object)tl.Value : "", OTong.Voi(k => k.DinhDang = "#,##0.00"));
                else if (tl.HasValue) t.Dat(r, cTl, tl.Value, OTong.Voi(k => k.DinhDang = "#,##0.00")); else t.Kieu(r, cTl, OTong);
                r++;
            }
            int rCuoi = r - 1;
            t.GopO(r, 1, r, 2, "Trung bình", Dau);
            t.GopO(r + 1, 1, r + 1, 2, "Tổng cộng", DauTong);
            for (int cc = 3; cc <= cTl; cc++)
            {
                var vals = new List<double>();
                for (int rr = 9; rr <= rCuoi; rr++)
                {
                    double? gv = GiaTri(t, rr, cc);
                    if (gv != null) vals.Add(gv.Value);
                }
                string vung = O(9, cc) + ":" + O(rCuoi, cc);
                var k1 = OCuoi.Voi(k => k.DinhDang = cc == cTl ? "#,##0.00" : "#,##0");
                t.CongThuc(r, cc, "IF(COUNT(" + vung + ")=0,\"\",AVERAGE(" + vung + "))", vals.Count > 0 ? (object)vals.Average() : "", k1);
                if (cc == cTl)
                {
                    double? tMua = null, tCty = null;
                    foreach (DateTime d in ngay) { double? a = s.TongMua(d), b = s.TongCty(d); if (a != null) tMua = (tMua ?? 0) + a.Value; if (b != null) tCty = (tCty ?? 0) + b.Value; }
                    double? tl = tMua.HasValue && tCty.HasValue && tCty.Value != 0 ? tMua.Value / tCty.Value * 100 : (double?)null;
                    if (caSo) t.CongThuc(r + 1, cc, "IF(OR(" + O(r + 1, cTong) + "=0," + Ref(tk, R0K + ngay.Count + 1, cCtyK) + "=0),\"\"," + O(r + 1, cTong) + "/" + Ref(tk, R0K + ngay.Count + 1, cCtyK) + "*100)", tl.HasValue ? (object)tl.Value : "", k1.Voi(k => k.Nen = "FFBDD7EE"));
                    else if (tl.HasValue) t.Dat(r + 1, cc, tl.Value, k1.Voi(k => k.Nen = "FFBDD7EE")); else t.Kieu(r + 1, cc, k1);
                }
                else t.CongThuc(r + 1, cc, "SUM(" + vung + ")", vals.Sum(), k1.Voi(k => k.Nen = "FFBDD7EE"));
            }
            t.CoDinhDong = 8;
            t.LapTu = 7; t.LapDen = 8;
        }

        // ---------------- Trang đội: chỉ số đồng hồ từng ngày ----------------
        static void TrangDonVi(TT.XTrang t, SoPhatRa s, int dv, int nam, int ky, List<DateTime> ngay, Dictionary<int, ViTri> vt, int r0, bool caSo)
        {
            var ds = s.CuaDonVi(dv);
            t.Ngang = true;
            t.RongCot[1] = 11; t.RongCot[2] = 5;
            int c = 3;
            var cotSl = new Dictionary<int, int>();
            foreach (var m in ds)
            {
                if (m.CachTinh != CachTinhDH.CongThuc) { t.RongCot[c] = 12.5; t.RongCot[c + 1] = 12.5; c += 2; }
                cotSl[m.Id] = c;
                t.RongCot[c] = 10.5; t.RongCot[c + 1] = 9.5;
                c += 2;
            }
            int cTong = c, cSo = c + 1, cGhi = c + 2;
            t.RongCot[cTong] = 11.5; t.RongCot[cSo] = 9.5; t.RongCot[cGhi] = 30;
            var tieuDe = new TT.XKieu { Co = 15, Dam = true, Ngang = "center" };
            t.GopO(1, 1, 1, cGhi, "SỔ NHẬT KÝ CHỈ SỐ ĐỒNG HỒ NƯỚC PHÁT RA HÀNG NGÀY", tieuDe);
            t.GopO(2, 1, 2, cGhi, s.TenDaiDonVi(dv).ToUpper(), tieuDe.Voi(k => k.Co = 13));
            t.GopO(3, 1, 3, cGhi, s.TieuDeKy(nam, ky), new TT.XKieu { Co = 12, Dam = true, Nghieng = true, Ngang = "center" });
            t.CaoDong[4] = 36; t.CaoDong[6] = 30;
            t.GopO(4, 1, 6, 1, "Ngày", Dau);
            t.GopO(4, 2, 6, 2, "Thứ", Dau);
            c = 3;
            foreach (var m in ds)
            {
                int w = m.CachTinh != CachTinhDH.CongThuc ? 4 : 2;
                string ten = m.Ten + (m.An ? " (theo dõi)" : m.KhongCong ? " (không cộng tổng)" : "");
                t.GopO(4, c, 4, c + w - 1, ten, m.An ? Dau.Voi(k => k.Nen = "FFEDEDED") : Dau);
                string phu = (m.MuaSi ? "Mua sỉ" : "Tự SX") + (m.CongSuat > 0 ? " - CS cho phép " + So.Hien(m.CongSuat, 0) + " m3/ng.đ" : "");
                if (m.CachTinh == CachTinhDH.CongThuc) phu = "= " + m.CongThuc.Trim();
                else if (m.HeSo != 1) phu += " - hệ số " + m.HeSo.ToString(CultureInfo.InvariantCulture);
                t.GopO(5, c, 5, c + w - 1, phu, Dau.Voi(k => { k.Dam = false; k.Nghieng = true; k.Co = 10; k.Nen = null; }));
                if (m.CachTinh != CachTinhDH.CongThuc)
                {
                    t.Dat(6, c, "Chỉ số cũ", Dau.Voi(k => k.Dam = false));
                    t.Dat(6, c + 1, "Chỉ số mới", Dau.Voi(k => k.Dam = false));
                    c += 2;
                }
                t.Dat(6, c, "Sản lượng (m3)", Dau);
                t.Dat(6, c + 1, "So ngày trước", Dau.Voi(k => k.Dam = false));
                c += 2;
            }
            t.GopO(4, cTong, 5, cSo, "TỔNG " + s.TenDonVi(dv).ToUpper(), DauTong);
            t.Dat(6, cTong, "Sản lượng (m3)", DauTong);
            t.Dat(6, cSo, "So ngày trước", DauTong.Voi(k => k.Dam = false));
            t.GopO(4, cGhi, 6, cGhi, "Ghi chú", Dau);

            int r = r0;
            foreach (DateTime d in ngay)
            {
                t.Dat(r, 1, d.ToString("dd/MM/yyyy"), ONgay);
                t.Dat(r, 2, SoPhatRa.Thu(d), ONgay);
                var tongs = new List<string>();
                var ghi = new List<string>();
                c = 3;
                foreach (var m in ds)
                {
                    double? sl = s.SanLuong(m, d);
                    bool tay = s.LaNhapTay(m, d);
                    int cs = cotSl[m.Id];
                    if (m.CachTinh != CachTinhDH.CongThuc)
                    {
                        bool goSl = m.CachTinh == CachTinhDH.SanLuong && s.SlNhap(m.Id, d) != null;
                        double? cu = s.ChiSo(m.Id, d.AddDays(-1)), moi = s.ChiSo(m.Id, d);
                        if (r > r0 && caSo) t.CongThuc(r, c, "IF(" + O(r - 1, c + 1) + "=\"\",\"\"," + O(r - 1, c + 1) + ")", cu.HasValue ? (object)cu.Value : "", OCs);
                        else if (cu.HasValue) t.Dat(r, c, cu.Value, OCs); else t.Kieu(r, c, OCs);
                        if (moi.HasValue) t.Dat(r, c + 1, moi.Value, OCs.Voi(k => k.Nen = "FFFFFCEB")); else t.Kieu(r, c + 1, OCs.Voi(k => k.Nen = "FFFFFCEB"));
                        if (goSl) t.Dat(r, cs, sl.Value, Am(OSo.Voi(x => x.Nen = "FFFFFCEB"), sl));
                        else if (tay || !caSo)
                        {
                            if (sl.HasValue) t.Dat(r, cs, sl.Value, Am(tay ? OTay : OSo, sl)); else t.Kieu(r, cs, OSo);
                        }
                        else
                        {
                            string h = m.HeSo == 1 ? "" : "*" + m.HeSo.ToString(CultureInfo.InvariantCulture);
                            t.CongThuc(r, cs, "IF(OR(" + O(r, c) + "=\"\"," + O(r, c + 1) + "=\"\"),\"\",(" + O(r, c + 1) + "-" + O(r, c) + ")" + h + ")", sl.HasValue ? (object)sl.Value : "", Am(OSo, sl));
                        }
                    }
                    else if (m.CachTinh == CachTinhDH.CongThuc && caSo && !tay)
                    {
                        var pt = SoPhatRa.TachCongThuc(m.CongThuc);
                        var f = new System.Text.StringBuilder();
                        var dk = new List<string>();
                        bool hong = pt == null;
                        if (!hong)
                            foreach (var p in pt)
                            {
                                f.Append(p.Dau < 0 ? "-" : (f.Length > 0 ? "+" : ""));
                                if (p.Ma == null) { f.Append(p.So.ToString(CultureInfo.InvariantCulture)); continue; }
                                var x = s.TimMa(p.Ma);
                                ViTri v;
                                if (x == null || !vt.TryGetValue(x.Id, out v)) { hong = true; break; }
                                string rf = v.Trang == t.Ten ? O(r, v.Cot) : Ref(v.Trang, r, v.Cot);
                                if (p.So != 1) f.Append(p.So.ToString(CultureInfo.InvariantCulture) + "*");
                                f.Append(rf);
                                dk.Add(rf + "=\"\"");
                            }
                        if (hong) { if (sl.HasValue) t.Dat(r, cs, sl.Value, Am(OSo, sl)); else t.Kieu(r, cs, OSo); }
                        else t.CongThuc(r, cs, (dk.Count > 0 ? "IF(OR(" + string.Join(",", dk) + "),\"\"," + f + ")" : f.ToString()), sl.HasValue ? (object)sl.Value : "", Am(OSo, sl));
                    }
                    else
                    {
                        var k = m.CachTinh == CachTinhDH.SanLuong ? OSo.Voi(x => x.Nen = "FFFFFCEB") : (tay ? OTay : OSo);
                        if (sl.HasValue) t.Dat(r, cs, sl.Value, Am(k, sl)); else t.Kieu(r, cs, k);
                    }
                    // so ngày trước
                    double? truoc = s.SanLuong(m, d.AddDays(-1));
                    double? chenh = sl.HasValue && truoc.HasValue ? sl.Value - truoc.Value : (double?)null;
                    if (r > r0 && caSo) t.CongThuc(r, cs + 1, "IF(OR(" + O(r, cs) + "=\"\"," + O(r - 1, cs) + "=\"\"),\"\"," + O(r, cs) + "-" + O(r - 1, cs) + ")", chenh.HasValue ? (object)chenh.Value : "", Am(OSo, chenh));
                    else if (chenh.HasValue) t.Dat(r, cs + 1, chenh.Value, Am(OSo, chenh)); else t.Kieu(r, cs + 1, OSo);
                    if (!m.An && !m.KhongCong) tongs.Add(O(r, cs));
                    string g = s.GhiChuNgay(m.Id, d);
                    if (!string.IsNullOrEmpty(g)) ghi.Add(m.Ten + ": " + g);
                    c = cs + 2;
                }
                double? tg = s.TongDonVi(dv, d), tgt = s.TongDonVi(dv, d.AddDays(-1));
                if (caSo && tongs.Count > 0) t.CongThuc(r, cTong, "IF(COUNT(" + string.Join(",", tongs) + ")=0,\"\",SUM(" + string.Join(",", tongs) + "))", tg.HasValue ? (object)tg.Value : "", Am(OTong, tg));
                else if (tg.HasValue) t.Dat(r, cTong, tg.Value, Am(OTong, tg)); else t.Kieu(r, cTong, OTong);
                double? ch = tg.HasValue && tgt.HasValue ? tg.Value - tgt.Value : (double?)null;
                if (r > r0 && caSo) t.CongThuc(r, cSo, "IF(OR(" + O(r, cTong) + "=\"\"," + O(r - 1, cTong) + "=\"\"),\"\"," + O(r, cTong) + "-" + O(r - 1, cTong) + ")", ch.HasValue ? (object)ch.Value : "", Am(OTong, ch));
                else if (ch.HasValue) t.Dat(r, cSo, ch.Value, Am(OTong, ch)); else t.Kieu(r, cSo, OTong);
                t.Dat(r, cGhi, string.Join("; ", ghi), OGhi);
                r++;
            }
            int rCuoi = r - 1;
            t.GopO(r, 1, r, 2, "Trung bình", Dau);
            t.GopO(r + 1, 1, r + 1, 2, "Tổng cộng", DauTong);
            var cotTinh = cotSl.Values.ToList();
            cotTinh.Add(cTong);
            for (int cc = 3; cc <= cGhi; cc++)
            {
                t.Kieu(r, cc, OCuoi);
                t.Kieu(r + 1, cc, OCuoi.Voi(k => k.Nen = "FFBDD7EE"));
                if (!cotTinh.Contains(cc)) continue;
                var vals = new List<double>();
                for (int rr = r0; rr <= rCuoi; rr++)
                {
                    double? gv = GiaTri(t, rr, cc);
                    if (gv != null) vals.Add(gv.Value);
                }
                string vung = O(r0, cc) + ":" + O(rCuoi, cc);
                t.CongThuc(r, cc, "IF(COUNT(" + vung + ")=0,\"\",AVERAGE(" + vung + "))", vals.Count > 0 ? (object)vals.Average() : "", OCuoi);
                t.CongThuc(r + 1, cc, "SUM(" + vung + ")", vals.Sum(), OCuoi.Voi(k => k.Nen = "FFBDD7EE"));
            }
            t.Dat(r + 3, 1, "Ô nền vàng: chỉ số / sản lượng nhập hàng ngày. Ô nền cam: sản lượng nhập tay (đồng hồ hỏng, thay đồng hồ…). Sản lượng ngày = chỉ số ngày đó − chỉ số ngày trước.", new TT.XKieu { Co = 10, Nghieng = true });
            t.CoDinhDong = 6;
            t.CoDinhCot = 2;
            t.LapTu = 4; t.LapDen = 6;
        }
    }
}
