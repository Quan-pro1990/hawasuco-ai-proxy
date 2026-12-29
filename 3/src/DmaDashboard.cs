using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Số liệu dashboard thất thoát một kỳ: toàn đội (số hộ KD16, SL phát ra theo đồng hồ tổng đội hoặc SX1, chuẩn thu KD1)
    /// so với phần đã quản lý bằng các vùng DMA (đồng hồ tổng DMA, hoặc vùng lẻ).
    /// </summary>
    public class SoDashboardDma
    {
        public class Vung
        {
            public string Ten;
            public double? SoHo, CapVao, ChuanThu, ThatThoat, TyLe;
        }

        public string TenDoi, TenDoiNgan;
        public int Nam, Ky, SoNgay;
        public double? SoHo, CapVao, ChuanThu, ThatThoat, TyLe;
        public string NguonHo, NguonCap, NguonChuan;
        public double HoDma, CapDma, TtDma;
        public readonly List<Vung> Dma = new List<Vung>();

        /// <summary>Một dòng bảng thống kê vùng: đội, DMA hoặc DMZ; tháng này, tháng trước và luỹ kế năm báo cáo.</summary>
        public class DongBang
        {
            public string Ten;
            public int Cap;                 // 0 = đội, 1 = DMA, 2 = DMZ
            public double? SoHo, CapVao, ThatThoat, TyLe, LkThatThoat, TyLeTruoc;
            public double? Tang { get { return TyLe.HasValue && TyLeTruoc.HasValue ? TyLe - TyLeTruoc : null; } }
        }
        public readonly List<DongBang> Bang = new List<DongBang>();
        public double? KhTyLe;              // kế hoạch tỷ lệ thất thoát năm của đội (KD2)
        public int ThangLk;                 // luỹ kế đến tháng

        public static SoDashboardDma Tinh(PhienLam p, int doiId, int nam, int ky)
        {
            var s = new SoDashboardDma { Nam = nam, Ky = ky };
            DuLieuDma dl = p.Dma.Dl;
            s.TenDoi = FileDma.TenDoiDai(p.Dl, doiId);
            DonVi dv = p.Dl.TimDonVi(doiId);
            s.TenDoiNgan = dv == null ? "" : dv.SoDoiThatThoat > 0 ? "Đội " + dv.SoDoiThatThoat : dv.TenHien;
            // kỳ hoá đơn k năm N = sản lượng tháng k-1 (kỳ 01 = tháng 12 năm trước)
            int thang = ky == 1 ? 12 : ky - 1, namThang = ky == 1 ? nam - 1 : nam;
            s.SoNgay = DateTime.DaysInMonth(namThang, thang);
            int soThu = KyBaoCao.TinhSoThu(namThang, thang);

            var tongDoi = dl.CuaDoi(doiId).FirstOrDefault(v => v.Loai == LoaiVungDma.TongDoi);
            KqDma kqDoi = tongDoi == null ? new KqDma() : dl.Tinh(tongDoi.Id, nam, ky);
            Func<string, double?> sx = ma =>
            {
                ChiTieu ct = p.Dl.TimChiTieu(ma);
                if (ct == null) return null;
                try { return p.Bt.Thang(ct, doiId, soThu); } catch (Exception) { return null; }
            };
            s.SoHo = sx("KD16"); s.NguonHo = "KD16 tháng " + thang + "/" + namThang;
            if (s.SoHo == null && tongDoi != null) { s.SoHo = dl.SoHo(tongDoi); s.NguonHo = "thông tin vùng"; }
            s.CapVao = kqDoi.CapVao; s.NguonCap = "đồng hồ tổng đội (DMA)";
            if (s.CapVao == null) { s.CapVao = sx("SX1"); s.NguonCap = "SX1 tháng " + thang + "/" + namThang; }
            s.ChuanThu = sx("KD1"); s.NguonChuan = "KD1 tháng " + thang + "/" + namThang;
            if (s.ChuanThu == null) { s.ChuanThu = kqDoi.ChuanThu; s.NguonChuan = "đồng hồ tổng đội (DMA)"; }
            if (s.CapVao != null && s.ChuanThu != null)
            {
                s.ThatThoat = s.CapVao - s.ChuanThu;
                if (s.CapVao.Value != 0) s.TyLe = s.ThatThoat / s.CapVao * 100;
            }

            foreach (var nhom in dl.NhomDma(doiId))
            {
                var v = new Vung { Ten = nhom[0].Dma };
                var tong = nhom.FirstOrDefault(x => x.Loai == LoaiVungDma.TongDma) ?? (nhom.Count == 1 ? nhom[0] : null);
                var cac = tong != null ? new List<VungDmaSx> { tong } : nhom;
                foreach (var x in cac)
                {
                    KqDma k = dl.Tinh(x.Id, nam, ky);
                    if (x.SoHo != null) v.SoHo = (v.SoHo ?? 0) + x.SoHo;
                    if (k.CapVao != null) v.CapVao = (v.CapVao ?? 0) + k.CapVao;
                    if (k.ChuanThu != null) v.ChuanThu = (v.ChuanThu ?? 0) + k.ChuanThu;
                    if (k.ThatThoat != null) v.ThatThoat = (v.ThatThoat ?? 0) + k.ThatThoat;
                }
                if (v.CapVao != null && v.ThatThoat != null && v.CapVao.Value != 0) v.TyLe = v.ThatThoat / v.CapVao * 100;
                s.Dma.Add(v);
                if (v.SoHo != null) s.HoDma += v.SoHo.Value;
                if (v.CapVao != null && v.ThatThoat != null) { s.CapDma += v.CapVao.Value; s.TtDma += v.ThatThoat.Value; }
            }
            TinhBang(s, p, doiId, nam, ky);
            return s;
        }

        static void TinhBang(SoDashboardDma s, PhienLam p, int doiId, int nam, int ky)
        {
            DuLieuDma dl = p.Dma.Dl;
            int namBc = DuLieuDma.NamBc(nam, ky), viTri = DuLieuDma.ViTri(ky);
            int namTr = ky == 1 ? nam - 1 : nam, kyTr = ky == 1 ? 12 : ky - 1;
            s.ThangLk = viTri;
            try { ChiTieu ct = p.Dl.TimChiTieu("KD2"); if (ct != null) s.KhTyLe = p.Bt.KeHoach(ct, doiId, namBc); } catch (Exception) { }
            Func<List<VungDmaSx>, string, int, DongBang> gop = (cac, ten, cap) =>
            {
                var d = new DongBang { Ten = ten, Cap = cap };
                double? cv = null, ct = null, cvT = null, ctT = null, lc = null, lt = null;
                Func<double?, double?, double?> cong = (a, b) => b.HasValue ? (a ?? 0) + b : a;
                foreach (var x in cac)
                {
                    KqDma k = dl.Tinh(x.Id, nam, ky), kt = dl.Tinh(x.Id, namTr, kyTr), l = dl.LuyKe(x.Id, namBc, viTri);
                    d.SoHo = cong(d.SoHo, dl.SoHo(x));
                    cv = cong(cv, k.CapVao); ct = cong(ct, k.ChuanThu);
                    cvT = cong(cvT, kt.CapVao); ctT = cong(ctT, kt.ChuanThu);
                    lc = cong(lc, l.CapVao); lt = cong(lt, l.ChuanThu);
                    if (cac.Count == 1) { d.TyLe = k.TyLe; d.TyLeTruoc = kt.TyLe; }
                }
                d.CapVao = cv;
                if (cv.HasValue && ct.HasValue) { d.ThatThoat = cv - ct; d.TyLe = cv.Value != 0 ? d.ThatThoat / cv * 100 : null; }
                if (cvT.HasValue && ctT.HasValue && cvT.Value != 0) d.TyLeTruoc = (cvT - ctT) / cvT * 100;
                if (lc.HasValue && lt.HasValue) d.LkThatThoat = lc - lt;
                return d;
            };
            var tongDoi = dl.CuaDoi(doiId).FirstOrDefault(v => v.Loai == LoaiVungDma.TongDoi);
            var dDoi = tongDoi != null ? gop(new List<VungDmaSx> { tongDoi }, s.TenDoi, 0) : new DongBang { Ten = s.TenDoi, Cap = 0 };
            // số toàn đội như các thẻ (SX1 / KD1 khi đồng hồ tổng đội chưa có)
            dDoi.SoHo = s.SoHo; dDoi.CapVao = s.CapVao; dDoi.ThatThoat = s.ThatThoat; dDoi.TyLe = s.TyLe;
            s.Bang.Add(dDoi);
            foreach (var nhom in dl.NhomDma(doiId))
            {
                var tong = nhom.FirstOrDefault(x => x.Loai == LoaiVungDma.TongDma);
                var cacDma = tong != null ? new List<VungDmaSx> { tong } : nhom;
                s.Bang.Add(gop(cacDma, nhom[0].Dma, 1));
                var con = nhom.Where(x => x.Loai == LoaiVungDma.Vung).ToList();
                if (tong == null && con.Count <= 1) continue;
                for (int i = 0; i < con.Count; i++) s.Bang.Add(gop(new List<VungDmaSx> { con[i] }, con[i].TenHien, 2));
            }
        }
    }

    /// <summary>Vẽ dashboard thất thoát (một màn hình): tiêu đề, 5 thẻ số, 3 biểu đồ cơ cấu, 1 biểu đồ tỷ trọng theo DMA.</summary>
    public class VeDashboardDma : Control
    {
        public SoDashboardDma Du;

        static readonly Color Nen = Color.FromArgb(0xF2, 0xF4, 0xF7);
        static readonly Color DauTrang = Color.FromArgb(0x1F, 0x38, 0x64);
        static readonly Color Xanh = Color.FromArgb(0x44, 0x72, 0xC4);
        static readonly Color Do = Color.FromArgb(0xC0, 0x50, 0x4D);
        static readonly Color[] BangMau =
        {
            Color.FromArgb(0x44, 0x72, 0xC4), Color.FromArgb(0xC0, 0x50, 0x4D), Color.FromArgb(0x9B, 0xBB, 0x59), Color.FromArgb(0x80, 0x64, 0xA2),
            Color.FromArgb(0x4B, 0xAC, 0xC6), Color.FromArgb(0xF7, 0x96, 0x46), Color.FromArgb(0x2C, 0x4D, 0x75), Color.FromArgb(0x77, 0x2C, 0x2A),
            Color.FromArgb(0x5F, 0x75, 0x30), Color.FromArgb(0x4D, 0x3B, 0x62), Color.FromArgb(0x27, 0x6A, 0x7C), Color.FromArgb(0xB6, 0x5F, 0x14)
        };

        public VeDashboardDma()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Nen;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Ve(e.Graphics, ClientSize);
        }

        /// <summary>Chiều cao phần dashboard (thẻ số + biểu đồ); bảng thống kê vùng vẽ tiếp bên dưới.</summary>
        public float HDash;

        static float HeSo(float w, float hDash) { return Math.Max(0.55f, Math.Min(w / 1500f, hDash / 820f)); }

        /// <summary>Chiều cao bảng thống kê vùng DMA / DMZ (pixel) ở hệ số [k].</summary>
        public float CaoBang(float k)
        {
            if (Du == null) return 0;
            bool canhBao = Du.Bang.Any(d => d.Tang > 0.005);
            return (14 + 40 + (canhBao ? 34 : 0) + 28 + Du.Bang.Count * 26 + 14 + 14) * k;
        }

        /// <summary>Đặt kích thước: dashboard cao bằng khung nhìn (tối thiểu 560), bảng vùng bên dưới (cuộn xuống để xem).</summary>
        public void DatKichThuoc(int rong, int caoNhin)
        {
            HDash = Math.Max(560, caoNhin);
            int cao = (int)Math.Ceiling(HDash + CaoBang(HeSo(rong, HDash)));
            if (Width != rong || Height != cao) Size = new Size(rong, cao);
            Invalidate();
        }

        /// <summary>Ảnh dashboard rộng [kichThuoc.Width], phần dashboard cao [kichThuoc.Height], cộng bảng vùng bên dưới.</summary>
        public Bitmap Anh(Size kichThuoc)
        {
            HDash = kichThuoc.Height;
            int cao = (int)Math.Ceiling(HDash + CaoBang(HeSo(kichThuoc.Width, HDash)));
            var bmp = new Bitmap(kichThuoc.Width, cao);
            using (var g = Graphics.FromImage(bmp)) Ve(g, new Size(kichThuoc.Width, cao));
            return bmp;
        }

        static string N0(double? v) { return v.HasValue ? So.P0(v.Value) : "-"; }
        static string P1(double? v) { return v.HasValue ? v.Value.ToString("0.0", So.VN) + "%" : "-"; }

        public void Ve(Graphics g, Size kt)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Nen);
            if (Du == null) return;
            float W = kt.Width, H = HDash > 0 ? HDash : kt.Height;
            float k = HeSo(W, H);
            float pad = 14 * k;
            using (var fTieuDe = new Font("Segoe UI", 17 * k, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fPhu = new Font("Segoe UI", 11.5f * k, GraphicsUnit.Pixel))
            using (var fNhan = new Font("Segoe UI", 10.5f * k, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fSo = new Font("Segoe UI", 27 * k, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fNho = new Font("Segoe UI", 10 * k, GraphicsUnit.Pixel))
            using (var fBieuDo = new Font("Segoe UI", 14 * k, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fPhanTram = new Font("Segoe UI", 11 * k, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                // tiêu đề
                float hDau = 64 * k;
                using (var b = new SolidBrush(DauTrang)) g.FillRectangle(b, 0, 0, W, hDau);
                using (var b = new SolidBrush(Color.FromArgb(0xFB, 0xC0, 0x2D))) g.FillRectangle(b, 0, 0, 6 * k, hDau);
                g.DrawString("BÁO CÁO QUẢN LÝ MẠNG LƯỚI CẤP NƯỚC & THẤT THOÁT - " + Du.TenDoi.ToUpper(), fTieuDe, Brushes.White, pad + 6 * k, 8 * k);
                g.DrawString(FileDma.TenKy(Du.Nam, Du.Ky) + " (sản lượng tháng " + FileDma.TenThang(Du.Nam, Du.Ky) + ", " + Du.SoNgay + " ngày)  |  Tổng quan đội và các vùng DMA, dữ liệu từ phần mềm Báo cáo SXKD",
                    fPhu, new SolidBrush(Color.FromArgb(0xC9, 0xD6, 0xEA)), pad + 6 * k, 38 * k);

                // cảnh báo đỏ trên đầu trang khi có vùng thất thoát tăng so với tháng trước
                int soTang = Du.Bang.Count(d => d.Tang > 0.005);
                if (soTang > 0 && HDash > 0)
                {
                    string cb = "⚠ " + soTang + " vùng thất thoát tăng so với tháng trước - xem bảng 5 bên dưới";
                    SizeF sz = g.MeasureString(cb, fNhan);
                    var rc = new RectangleF(W - pad - sz.Width - 20 * k, 18 * k, sz.Width + 16 * k, 28 * k);
                    using (var b = new SolidBrush(Color.FromArgb(0xD3, 0x2F, 0x2F))) g.FillRectangle(b, rc);
                    g.DrawString(cb, fNhan, Brushes.White, rc, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                }

                // 5 thẻ số
                float yThe = hDau + pad, hThe = 108 * k;
                int n = 5;
                float wThe = (W - pad * (n + 1)) / n;
                double ngay = Du.SoNgay;
                Func<double?, double?> moiNgay = v => v.HasValue ? v / ngay : null;
                var the = new[]
                {
                    new { Nhan = "TỔNG SỐ HỘ KH", So = N0(Du.SoHo), Phu = "nguồn: " + Du.NguonHo, Mau = Color.FromArgb(0x1F, 0x4E, 0x79) },
                    new { Nhan = "SL CẤP VÀO (m³/ngày)", So = N0(moiNgay(Du.CapVao)), Phu = N0(Du.CapVao) + " m³ / " + Du.SoNgay + " ngày", Mau = Xanh },
                    new { Nhan = "SL CHUẨN THU (m³/ngày)", So = N0(moiNgay(Du.ChuanThu)), Phu = N0(Du.ChuanThu) + " m³ / " + Du.SoNgay + " ngày", Mau = Color.FromArgb(0x38, 0x8E, 0x3C) },
                    new { Nhan = "SL THẤT THOÁT (m³/ngày)", So = N0(moiNgay(Du.ThatThoat)), Phu = N0(Du.ThatThoat) + " m³ trong tháng", Mau = Color.FromArgb(0xE0, 0x7B, 0x24) },
                    new { Nhan = "TỶ LỆ THẤT THOÁT ĐỘI", So = P1(Du.TyLe), Phu = "= SL thất thoát / SL cấp vào", Mau = Do }
                };
                for (int i = 0; i < n; i++)
                {
                    var r = new RectangleF(pad + i * (wThe + pad), yThe, wThe, hThe);
                    The(g, r, k);
                    using (var b = new SolidBrush(the[i].Mau)) g.FillRectangle(b, r.X, r.Y, r.Width, 4 * k);
                    var sf = new StringFormat { Alignment = StringAlignment.Center };
                    g.DrawString(the[i].Nhan, fNhan, new SolidBrush(Color.FromArgb(0x5F, 0x68, 0x75)), new RectangleF(r.X, r.Y + 14 * k, r.Width, 20 * k), sf);
                    using (var b = new SolidBrush(the[i].Mau)) g.DrawString(the[i].So, fSo, b, new RectangleF(r.X, r.Y + 34 * k, r.Width, 40 * k), sf);
                    g.DrawString(the[i].Phu, fNho, new SolidBrush(Color.FromArgb(0x80, 0x88, 0x94)), new RectangleF(r.X + 4 * k, r.Y + 80 * k, r.Width - 8 * k, 20 * k), sf);
                }

                // biểu đồ
                float yBd = yThe + hThe + pad, hBd = H - yBd - pad;
                float wLon = (W - pad * 5) * 0.31f;
                float wNho = (W - pad * 5 - wLon) / 3;
                string ten = Du.TenDoiNgan;
                var bd = new[]
                {
                    new { T = "1. Cơ cấu số hộ " + ten + " (DMA và chưa quản lý)", A = Du.HoDma, Tong = Du.SoHo, Dv = "hộ", Ngay = false },
                    new { T = "2. Cơ cấu SL cấp vào " + ten + " (m³/ngày)", A = Du.CapDma, Tong = Du.CapVao, Dv = "m³/ngày", Ngay = true },
                    new { T = "3. Cơ cấu SL thất thoát " + ten + " (m³/ngày)", A = Du.TtDma, Tong = Du.ThatThoat, Dv = "m³/ngày", Ngay = true }
                };
                for (int i = 0; i < 3; i++)
                {
                    var r = new RectangleF(pad + i * (wNho + pad), yBd, wNho, hBd);
                    The(g, r, k);
                    g.DrawString(bd[i].T, fBieuDo, new SolidBrush(Color.FromArgb(0x1F, 0x29, 0x37)), new RectangleF(r.X + 10 * k, r.Y + 10 * k, r.Width - 20 * k, 44 * k), new StringFormat { Alignment = StringAlignment.Center });
                    double a = bd[i].A, tong = bd[i].Tong ?? 0;
                    double chua = Math.Max(0, tong - a);
                    double chia = bd[i].Ngay ? ngay : 1;
                    var phan = new List<KeyValuePair<string, double>>
                    {
                        new KeyValuePair<string, double>("Đã quản lý (các DMA): " + So.P0(a / chia) + " " + bd[i].Dv, Math.Max(0, a)),
                        new KeyValuePair<string, double>("Chưa quản lý (phần còn lại): " + So.P0(chua / chia) + " " + bd[i].Dv, chua)
                    };
                    float dk = Math.Min(r.Width * 0.8f, r.Height - 150 * k);
                    var hinh = new RectangleF(r.X + (r.Width - dk) / 2, r.Y + 62 * k, dk, dk);
                    BieuDoTron(g, hinh, phan, new[] { Xanh, Do }, fPhanTram);
                    float yCh = hinh.Bottom + 14 * k;
                    for (int j = 0; j < phan.Count; j++)
                    {
                        using (var b = new SolidBrush(j == 0 ? Xanh : Do)) g.FillRectangle(b, r.X + 16 * k, yCh + 3 * k + j * 22 * k, 11 * k, 11 * k);
                        g.DrawString(phan[j].Key, fNho, Brushes.Black, r.X + 32 * k, yCh + j * 22 * k);
                    }
                    if (bd[i].Tong == null) g.DrawString("Chưa có số toàn đội của kỳ này", fNho, Brushes.Gray, r.X + 16 * k, yCh + 48 * k);
                }
                {
                    var r = new RectangleF(pad * 4 + wNho * 3, yBd, wLon, hBd);
                    The(g, r, k);
                    g.DrawString("4. Tỷ trọng đóng góp thất thoát theo vùng DMA", fBieuDo, new SolidBrush(Color.FromArgb(0x1F, 0x29, 0x37)), new RectangleF(r.X + 10 * k, r.Y + 10 * k, r.Width - 20 * k, 44 * k), new StringFormat { Alignment = StringAlignment.Center });
                    var phan = Du.Dma.Where(v => v.ThatThoat.HasValue).Select(v => new KeyValuePair<string, double>(v.Ten, Math.Max(0, v.ThatThoat.Value))).ToList();
                    var mau = BangMau;
                    float dk = Math.Min(r.Width * 0.62f, (r.Height - 60 * k) * 0.55f);
                    var hinh = new RectangleF(r.X + (r.Width - dk) / 2, r.Y + 58 * k, dk, dk);
                    BieuDoTron(g, hinh, phan, mau, fPhanTram);
                    double tong = phan.Sum(x => x.Value);
                    float yCh = hinh.Bottom + 12 * k;
                    float hDong = Math.Min(20 * k, (r.Bottom - yCh - 6 * k) / Math.Max(1, Du.Dma.Count));
                    int stt = 0;
                    foreach (var v in Du.Dma)
                    {
                        int j = phan.FindIndex(x => x.Key == v.Ten);
                        string s = v.Ten + ": " + (v.ThatThoat.HasValue ? So.P0(v.ThatThoat.Value / ngay) + " m³/ngày" + (tong > 0 && v.ThatThoat.Value > 0 ? " (" + (v.ThatThoat.Value / tong * 100).ToString("0.0", So.VN) + "%)" : "") + ", TL " + P1(v.TyLe) : "chưa có số");
                        using (var b = new SolidBrush(j >= 0 ? mau[j % mau.Length] : Color.LightGray)) g.FillRectangle(b, r.X + 14 * k, yCh + stt * hDong + 3 * k, 10 * k, 10 * k);
                        g.DrawString(s, fNho, v.ThatThoat.HasValue ? Brushes.Black : Brushes.Gray, new RectangleF(r.X + 30 * k, yCh + stt * hDong, r.Width - 36 * k, hDong));
                        stt++;
                    }
                }
                if (HDash > 0) VeBang(g, new RectangleF(pad, H, W - 2 * pad, CaoBang(k) - pad), k);
            }
        }

        static string Tl(double? v) { return v.HasValue ? v.Value.ToString("#,##0.00", So.VN) + "%" : "—"; }

        /// <summary>Bảng thống kê vùng DMA và DMZ: số hộ, phát ra, thất thoát tháng, luỹ kế thất thoát, tỷ lệ, so tháng trước; cảnh báo đỏ khi tỷ lệ tăng.</summary>
        void VeBang(Graphics g, RectangleF r, float k)
        {
            The(g, r, k);
            var chuDen = Color.FromArgb(0x1F, 0x29, 0x37);
            var xam = Color.FromArgb(0x6B, 0x72, 0x80);
            var doDam = Color.FromArgb(0xD3, 0x2F, 0x2F);
            var xanhLa = Color.FromArgb(0x2E, 0x7D, 0x32);
            using (var fTd = new Font("Segoe UI", 15 * k, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fCt = new Font("Segoe UI", 10.5f * k, GraphicsUnit.Pixel))
            using (var fDau = new Font("Segoe UI", 11 * k, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var f = new Font("Segoe UI", 12 * k, GraphicsUnit.Pixel))
            using (var fDam = new Font("Segoe UI", 12 * k, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fNghieng = new Font("Segoe UI", 10.5f * k, FontStyle.Italic, GraphicsUnit.Pixel))
            using (var fNhan = new Font("Segoe UI", 8.5f * k, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                float x0 = r.X + 14 * k, x1 = r.Right - 14 * k, y = r.Y + 12 * k;
                g.DrawString("5. Thống kê vùng DMA và DMZ - " + FileDma.TenKy(Du.Nam, Du.Ky) + " (tháng " + FileDma.TenThang(Du.Nam, Du.Ky) + ")", fTd, new SolidBrush(chuDen), x0, y);
                var sfPhai = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                var sfTrai = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                g.DrawString("m³ · chữ đỏ = tỷ lệ cao hơn KH của đội · ▲ đỏ = tỷ lệ thất thoát tăng so với tháng trước · ô đỏ = vùng thất thoát nhiều nhất",
                    fCt, new SolidBrush(xam), new RectangleF(x0, y, x1 - x0, 22 * k), sfPhai);
                y += 40 * k;

                var tang = Du.Bang.Where(d => d.Cap > 0 && d.Tang > 0.005).ToList();
                bool doiTang = Du.Bang.Count > 0 && Du.Bang[0].Tang > 0.005;
                if (tang.Count > 0 || doiTang)
                {
                    var rb = new RectangleF(x0, y, x1 - x0, 28 * k);
                    using (var b = new SolidBrush(Color.FromArgb(0xFD, 0xEC, 0xEA))) g.FillRectangle(b, rb);
                    using (var b = new SolidBrush(doDam)) g.FillRectangle(b, rb.X, rb.Y, 5 * k, rb.Height);
                    string ds = string.Join(", ", tang.Select(d => TenNgan(d.Ten) + " (+" + d.Tang.Value.ToString("0.00", So.VN) + ")"));
                    string tb = "⚠ CẢNH BÁO: " + (doiTang ? "tỷ lệ thất thoát toàn đội tăng +" + Du.Bang[0].Tang.Value.ToString("0.00", So.VN) + " điểm %" + (tang.Count > 0 ? "; " : "") : "")
                        + (tang.Count > 0 ? tang.Count + " vùng thất thoát tăng so với tháng trước: " + ds : "");
                    g.DrawString(tb, fDam, new SolidBrush(doDam), new RectangleF(rb.X + 12 * k, rb.Y, rb.Width - 16 * k, rb.Height), sfTrai);
                    y += 34 * k;
                }

                string[] dau = { "Vùng", "Số hộ", "Phát ra", "Thất thoát", "LK thất thoát", "Tỷ lệ", "So T.trước" };
                float[] ti = { 0.36f, 0.08f, 0.11f, 0.11f, 0.12f, 0.10f, 0.12f };
                float rong = x1 - x0;
                var cx = new float[ti.Length + 1];
                cx[0] = x0;
                for (int i = 0; i < ti.Length; i++) cx[i + 1] = cx[i] + ti[i] * rong;
                float hD = 26 * k;
                for (int i = 0; i < dau.Length; i++)
                    g.DrawString(dau[i], fDau, new SolidBrush(xam), new RectangleF(cx[i] + 6 * k, y, cx[i + 1] - cx[i] - 12 * k, 28 * k), i == 0 ? sfTrai : sfPhai);
                y += 28 * k;
                using (var p = new Pen(Color.FromArgb(0xD8, 0xDD, 0xE4))) g.DrawLine(p, x0, y, x1, y);

                // ô đỏ: 3 vùng thất thoát nhiều nhất (tháng, luỹ kế)
                var vung = Du.Bang.Where(d => d.Cap > 0).ToList();
                var topTt = new HashSet<SoDashboardDma.DongBang>(vung.Where(d => d.ThatThoat > 0).OrderByDescending(d => d.ThatThoat).Take(3));
                var topLk = new HashSet<SoDashboardDma.DongBang>(vung.Where(d => d.LkThatThoat > 0).OrderByDescending(d => d.LkThatThoat).Take(3));
                var oDo = Color.FromArgb(0xF8, 0xD7, 0xD5);

                foreach (var d in Du.Bang)
                {
                    var rd = new RectangleF(x0, y, rong, hD);
                    bool laTang = d.Tang > 0.005;
                    Color? nen = d.Cap == 0 ? Color.FromArgb(0xE8, 0xF0, 0xFB) : laTang ? Color.FromArgb(0xFF, 0xF1, 0xF0) : (Color?)null;
                    if (nen.HasValue) using (var b = new SolidBrush(nen.Value)) g.FillRectangle(b, rd);
                    if (d.Cap == 0) using (var b = new SolidBrush(Xanh)) g.FillRectangle(b, rd.X, rd.Y, 4 * k, rd.Height);
                    else if (laTang) using (var b = new SolidBrush(doDam)) g.FillRectangle(b, rd.X, rd.Y, 4 * k, rd.Height);
                    Font fd = d.Cap == 2 ? f : fDam;
                    // tên
                    float xt = cx[0] + 10 * k;
                    if (d.Cap == 2)
                    {
                        xt += 12 * k;
                        var rn = new RectangleF(xt, y + 6 * k, 30 * k, hD - 12 * k);
                        using (var b = new SolidBrush(Color.FromArgb(0xE3, 0xF2, 0xE8))) g.FillRectangle(b, rn);
                        using (var p = new Pen(Color.FromArgb(0x6F, 0xBF, 0x8A))) g.DrawRectangle(p, rn.X, rn.Y, rn.Width, rn.Height);
                        g.DrawString("DMZ", fNhan, new SolidBrush(xanhLa), rn, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                        xt += 36 * k;
                    }
                    string ten = d.Ten;
                    if (d.Cap == 0) ten = d.Ten + "   · " + (Du.Bang.Count - 1) + " vùng" + (Du.KhTyLe.HasValue ? " · KH " + Tl(Du.KhTyLe) : "");
                    g.DrawString(ten, fd, new SolidBrush(chuDen), new RectangleF(xt, y, cx[1] - xt - 4 * k, hD), sfTrai);
                    Action<int, string, Font, Color, bool> o = (c, txt, fo, mau, to) =>
                    {
                        var ro = new RectangleF(cx[c] + 2 * k, y + 2 * k, cx[c + 1] - cx[c] - 4 * k, hD - 4 * k);
                        if (to)
                        {
                            using (var b = new SolidBrush(oDo)) g.FillRectangle(b, ro);
                            using (var b = new SolidBrush(doDam)) g.FillRectangle(b, ro.X, ro.Y, 3 * k, ro.Height);
                        }
                        g.DrawString(txt, fo, new SolidBrush(mau), new RectangleF(ro.X + 4 * k, ro.Y, ro.Width - 8 * k, ro.Height), sfPhai);
                    };
                    var mSo = Color.FromArgb(0x1F, 0x4E, 0x79);
                    o(1, d.SoHo.HasValue ? So.P0(d.SoHo.Value) : "—", fDam, mSo, false);
                    o(2, d.CapVao.HasValue ? So.P0(d.CapVao.Value) : "—", fd, chuDen, false);
                    o(3, d.ThatThoat.HasValue ? So.P0(d.ThatThoat.Value) : "—", fd, d.ThatThoat < 0 ? doDam : chuDen, topTt.Contains(d));
                    o(4, d.LkThatThoat.HasValue ? So.P0(d.LkThatThoat.Value) : "—", fd, d.LkThatThoat < 0 ? doDam : chuDen, topLk.Contains(d));
                    if (d.TyLe.HasValue)
                    {
                        bool vuot = Du.KhTyLe.HasValue && d.TyLe > Du.KhTyLe;
                        o(5, Tl(d.TyLe), fDam, vuot || d.TyLe < 0 ? doDam : chuDen, false);
                    }
                    else o(5, "chưa có số liệu", fNghieng, xam, false);
                    double? t = d.Tang;
                    if (t.HasValue)
                    {
                        string s = (t > 0.005 ? "▲ +" : t < -0.005 ? "▼ −" : "= ") + Math.Abs(t.Value).ToString("0.00", So.VN);
                        o(6, s, fDam, t > 0.005 ? doDam : t < -0.005 ? xanhLa : xam, false);
                    }
                    else o(6, "—", f, xam, false);
                    y += hD;
                    using (var p = new Pen(Color.FromArgb(0xEE, 0xF0, 0xF3))) g.DrawLine(p, x0, y, x1, y);
                }
            }
        }

        static string TenNgan(string ten)
        {
            int i = ten.IndexOf(':');
            return ten.StartsWith("DMZ") && i > 0 ? ten.Substring(i + 1).Trim() : ten;
        }

        static void The(Graphics g, RectangleF r, float k)
        {
            using (var b = new SolidBrush(Color.FromArgb(18, 0, 0, 0))) g.FillRectangle(b, r.X + 2 * k, r.Y + 2 * k, r.Width, r.Height);
            g.FillRectangle(Brushes.White, r);
            using (var p = new Pen(Color.FromArgb(0xD8, 0xDD, 0xE4))) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }

        static void BieuDoTron(Graphics g, RectangleF r, List<KeyValuePair<string, double>> phan, Color[] mau, Font f)
        {
            double tong = phan.Sum(x => x.Value);
            if (tong <= 0)
            {
                using (var p = new Pen(Color.LightGray, 2)) g.DrawEllipse(p, r);
                return;
            }
            float goc = -90;
            for (int i = 0; i < phan.Count; i++)
            {
                float quet = (float)(phan[i].Value / tong * 360);
                if (quet <= 0) continue;
                using (var b = new SolidBrush(mau[i % mau.Length])) g.FillPie(b, r.X, r.Y, r.Width, r.Height, goc, quet);
                g.DrawPie(new Pen(Color.White, 1.5f), r.X, r.Y, r.Width, r.Height, goc, quet);
                double pt = phan[i].Value / tong * 100;
                if (pt >= 3)
                {
                    double giua = (goc + quet / 2) * Math.PI / 180;
                    float bk = r.Width / 2 * 0.66f;
                    float cx = r.X + r.Width / 2 + (float)Math.Cos(giua) * bk, cy = r.Y + r.Height / 2 + (float)Math.Sin(giua) * bk;
                    string s = pt.ToString("0", So.VN) + "%";
                    SizeF sz = g.MeasureString(s, f);
                    g.DrawString(s, f, Brushes.White, cx - sz.Width / 2, cy - sz.Height / 2);
                }
                goc += quet;
            }
        }
    }

    /// <summary>Trang dashboard thất thoát vùng DMA: chọn đội, năm, kỳ; xem toàn màn hình, lưu ảnh.</summary>
    public class DmaDashboardPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly ComboBox cboDoi, cboNam, cboKy;
        readonly VeDashboardDma ve;
        readonly Panel cuon;
        bool dangNap;

        /// <summary>Dashboard rộng bằng khung, cao bằng khung nhìn; bảng vùng bên dưới, cuộn để xem.</summary>
        static void GanCo(Panel cuon, VeDashboardDma v)
        {
            int rong = cuon.ClientSize.Width;
            if (rong <= 0) return;
            v.DatKichThuoc(rong - (cuon.VerticalScroll.Visible ? 0 : SystemInformation.VerticalScrollBarWidth), cuon.ClientSize.Height);
        }

        int Doi { get { return ChonDma.Gia(cboDoi); } }
        int Nam { get { return ChonDma.Gia(cboNam); } }
        int Ky { get { return ChonDma.Gia(cboKy); } }

        public DmaDashboardPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(0, 0, 0, 8) };
            var tieuDe = Ui.MakeLabel("Dashboard thất thoát vùng DMA", Ui.Title, Ui.Text);
            tieuDe.Margin = Ui.Pad(0, 0, 16, 0);
            bar.Controls.Add(tieuDe);
            cboDoi = Ui.MakeCombo(180);
            cboNam = Ui.MakeCombo(100);
            cboKy = Ui.MakeCombo(230);
            foreach (var c in new[] { cboDoi, cboNam, cboKy }) { c.Margin = Ui.Pad(0, 6, 8, 0); bar.Controls.Add(c); }
            var bFull = Ui.MakeButton("▣  Toàn màn hình", true);
            bFull.Margin = Ui.Pad(8, 2, 8, 0);
            bFull.Click += (s, e) => ToanManHinh();
            var bAnh = Ui.MakeButton("Lưu ảnh…", false);
            bAnh.Margin = Ui.Pad(0, 2, 8, 0);
            bAnh.Click += (s, e) => LuuAnh();
            bar.Controls.Add(bFull);
            bar.Controls.Add(bAnh);
            ve = new VeDashboardDma { Location = new Point(0, 0) };
            var cuon = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            cuon.Controls.Add(ve);
            cuon.Resize += (s, e) => GanCo(cuon, ve);
            this.cuon = cuon;
            Controls.Add(cuon);
            Controls.Add(bar);
            cboDoi.SelectedIndexChanged += (s, e) => { if (dangNap) return; dangNap = true; ChonDma.NapNam(phien, cboNam, Doi, 0); NapKy(0); dangNap = false; Ve(); };
            cboNam.SelectedIndexChanged += (s, e) => { if (dangNap) return; dangNap = true; NapKy(Ky); dangNap = false; Ve(); };
            cboKy.SelectedIndexChanged += (s, e) => { if (!dangNap) Ve(); };
        }

        public void KhiHien()
        {
            dangNap = true;
            int doi = Doi, nam = Nam, ky = Ky;
            ChonDma.NapDoi(phien, cboDoi, doi);
            ChonDma.NapNam(phien, cboNam, Doi, doi == Doi ? nam : 0);
            NapKy(doi == Doi ? ky : 0);
            dangNap = false;
            Ve();
        }

        void NapKy(int giu)
        {
            cboKy.Items.Clear();
            int cuoi = 1;
            var vung = phien.Dma.Dl.CuaDoi(Doi);
            for (int ky = 1; ky <= 12; ky++)
            {
                cboKy.Items.Add(new MucChon<int>(ky, FileDma.TenKyBc(Nam, ky) + " (tháng " + FileDma.TenThangBc(Nam, ky) + ")"));
                if (phien.Dma.Dl.CoKyBc(Doi, Nam, ky)) cuoi = ky;
            }
            int muon = giu > 0 ? giu : cuoi;
            cboKy.SelectedIndex = muon - 1;
        }

        void Ve()
        {
            if (Doi == 0 || Ky == 0) return;
            int n, k;
            DuLieuDma.KyThuc(Nam, Ky, out n, out k);
            ve.Du = SoDashboardDma.Tinh(phien, Doi, n, k);
            GanCo(cuon, ve);
            ve.Invalidate();
        }

        void ToanManHinh()
        {
            if (ve.Du == null) return;
            var f = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, KeyPreview = true, Text = "Dashboard thất thoát DMA" };
            f.Bounds = Screen.FromControl(this).Bounds;
            var c = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            var v2 = new VeDashboardDma { Du = ve.Du, Location = new Point(0, 0) };
            c.Controls.Add(v2);
            f.Controls.Add(c);
            c.Resize += (s, e) => GanCo(c, v2);
            f.Shown += (s, e) => { GanCo(c, v2); c.Focus(); };
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.F11) f.Close(); };
            v2.MouseDoubleClick += (s, e) => f.Close();
            v2.MouseEnter += (s, e) => c.Focus();
            f.Show(FindForm());
        }

        void LuuAnh()
        {
            if (ve.Du == null) return;
            using (var d = new SaveFileDialog { Filter = "Ảnh PNG (*.png)|*.png", FileName = "Dashboard that thoat DMA " + FileDma.TenDoiNgan(phien.Dl, Doi).Replace("Đ", "D") + " ky " + ve.Du.Ky.ToString("00") + "-" + ve.Du.Nam + ".png" })
            {
                if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
                using (var b = ve.Anh(new Size(1920, 1080))) b.Save(d.FileName, System.Drawing.Imaging.ImageFormat.Png);
                Ui.OpenFile(FindForm(), d.FileName);
            }
        }

        /// <summary>Ảnh dashboard (dùng ở dòng lệnh / kiểm tra).</summary>
        public static void LuuAnh(PhienLam p, int doi, int nam, int ky, string path)
        {
            var v = new VeDashboardDma { Du = SoDashboardDma.Tinh(p, doi, nam, ky) };
            using (var b = v.Anh(new Size(1920, 1080))) b.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
