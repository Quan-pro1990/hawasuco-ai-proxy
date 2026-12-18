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
    /// Dashboard toàn màn hình (màn hình lớn, TV phòng họp): 4 trang tổng quan, theo đội, tài chính - vận hành,
    /// tất cả chỉ tiêu. Vẽ trên khung ảo 1920×1080 rồi co giãn theo màn hình.
    /// Phím: ← → đổi tháng, 1–4 hoặc PgUp/PgDn đổi trang, Space tự chuyển trang, F5 tải lại, Esc thoát.
    /// </summary>
    public class DashboardForm : Form
    {
        const float W = 1920, H = 1080;

        static readonly Color Nen = Color.FromArgb(0x0B, 0x16, 0x26);
        static readonly Color Khung = Color.FromArgb(0x13, 0x24, 0x3B);
        static readonly Color KhungVien = Color.FromArgb(0x23, 0x3A, 0x58);
        static readonly Color Chu = Color.FromArgb(0xEE, 0xF3, 0xF9);
        static readonly Color ChuMo = Color.FromArgb(0x8F, 0xA6, 0xC2);
        static readonly Color Xanh = Color.FromArgb(0x38, 0xBD, 0xF8);
        static readonly Color XanhLa = Color.FromArgb(0x34, 0xD3, 0x99);
        static readonly Color Do = Color.FromArgb(0xF8, 0x71, 0x71);
        static readonly Color Cam = Color.FromArgb(0xFB, 0xBF, 0x24);
        static readonly Color Tim = Color.FromArgb(0xA7, 0x8B, 0xFA);
        static readonly Color Hong = Color.FromArgb(0xF4, 0x72, 0xB6);
        static readonly Color[] MauBang = { Xanh, XanhLa, Cam, Tim, Hong, Color.FromArgb(0x2D, 0xD4, 0xBF) };

        static readonly string[] TenTrang = { "TỔNG QUAN", "THEO ĐỘI", "TÀI CHÍNH - VẬN HÀNH", "TẤT CẢ CHỈ TIÊU" };

        readonly PhienLam phien;
        readonly Timer dongHo = new Timer { Interval = 1000 };
        readonly Timer xoay = new Timer { Interval = 20000 };
        readonly Dictionary<string, Font> phong = new Dictionary<string, Font>();
        readonly List<KeyValuePair<RectangleF, Action>> nut = new List<KeyValuePair<RectangleF, Action>>();
        readonly Bitmap logo;
        int trang;
        KyBaoCao ky;
        /// <summary>Lỗi của lần vẽ gần nhất (null = vẽ trọn vẹn).</summary>
        public string LoiCuoi;
        float tiLe = 1, lechX, lechY;

        public DashboardForm(PhienLam phien)
        {
            this.phien = phien;
            Text = "Dashboard sản xuất kinh doanh";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            BackColor = Nen;
            DoubleBuffered = true;
            KeyPreview = true;
            ShowInTaskbar = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            logo = Ui.Logo(96);
            ky = phien.KyChon ?? phien.Dl.KyCuoi;
            dongHo.Tick += (s, e) => Invalidate(new Rectangle((int)(lechX + 1400 * tiLe), 0, Width, (int)(110 * tiLe) + 1));
            xoay.Tick += (s, e) => { trang = (trang + 1) % TenTrang.Length; Invalidate(); };
            phien.DaDoi += KhiDoi;
            dongHo.Start();
        }

        void KhiDoi(object s, EventArgs e)
        {
            if (ky != null && !phien.Dl.Ky.Contains(ky)) ky = phien.Dl.KyCuoi;
            phien.Bt.XoaBoNho();
            Invalidate();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            phien.DaDoi -= KhiDoi;
            dongHo.Dispose();
            xoay.Dispose();
            foreach (Font f in phong.Values) f.Dispose();
            if (logo != null) logo.Dispose();
            base.OnFormClosed(e);
        }

        // ------------------------------------------------------------------ phím, chuột

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.KeyCode)
            {
                case Keys.Escape: Close(); break;
                case Keys.Left: DoiThang(-1); break;
                case Keys.Right: DoiThang(1); break;
                case Keys.PageDown: case Keys.Down: DoiTrang(trang + 1); break;
                case Keys.PageUp: case Keys.Up: DoiTrang(trang - 1); break;
                case Keys.D1: case Keys.NumPad1: DoiTrang(0); break;
                case Keys.D2: case Keys.NumPad2: DoiTrang(1); break;
                case Keys.D3: case Keys.NumPad3: DoiTrang(2); break;
                case Keys.D4: case Keys.NumPad4: DoiTrang(3); break;
                case Keys.Space: BatTatXoay(); break;
                case Keys.F5: phien.CapNhatLienKet(); phien.Bt.XoaBoNho(); Invalidate(); break;
                default: return;
            }
            e.Handled = true;
        }

        void DoiTrang(int t)
        {
            trang = (t + TenTrang.Length) % TenTrang.Length;
            if (xoay.Enabled) { xoay.Stop(); xoay.Start(); }
            Invalidate();
        }

        void BatTatXoay()
        {
            xoay.Enabled = !xoay.Enabled;
            Invalidate();
        }

        void DoiThang(int buoc)
        {
            var ds = phien.Dl.Ky;
            if (ds.Count == 0) return;
            int i = ky == null ? ds.Count - 1 : ds.IndexOf(ky) + buoc;
            if (i < 0 || i >= ds.Count) return;
            ky = ds[i];
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            var p = new PointF((e.X - lechX) / tiLe, (e.Y - lechY) / tiLe);
            foreach (var n in nut.ToList())
                if (n.Key.Contains(p)) { n.Value(); return; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var p = new PointF((e.X - lechX) / tiLe, (e.Y - lechY) / tiLe);
            Cursor = nut.Any(n => n.Key.Contains(p)) ? Cursors.Hand : Cursors.Default;
        }

        // ------------------------------------------------------------------ vẽ

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Nen);
            tiLe = Math.Min(ClientSize.Width / W, ClientSize.Height / H);
            if (tiLe <= 0) return;
            lechX = (ClientSize.Width - W * tiLe) / 2;
            lechY = (ClientSize.Height - H * tiLe) / 2;
            g.TranslateTransform(lechX, lechY);
            g.ScaleTransform(tiLe, tiLe);
            Ve(g);
        }

        /// <summary>Vẽ toàn bộ dashboard lên khung 1920×1080 (dùng cả khi lưu ảnh).</summary>
        public void Ve(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            nut.Clear();
            LoiCuoi = null;
            VeDau(g);
            if (ky == null)
            {
                VeChu(g, "Chưa có tháng nào. Nhập số liệu trước rồi mở lại dashboard.", F(28), ChuMo, new RectangleF(0, 400, W, 100), StringAlignment.Center);
                return;
            }
            try
            {
                switch (trang)
                {
                    case 0: TrangTongQuan(g); break;
                    case 1: TrangTheoDoi(g); break;
                    case 2: TrangTaiChinh(g); break;
                    default: TrangTatCa(g); break;
                }
            }
            catch (Exception ex)
            {
                LoiCuoi = ex.ToString();
                VeChu(g, "Lỗi vẽ dashboard: " + ex.Message, F(20), Do, new RectangleF(40, 500, W - 80, 200), StringAlignment.Center);
            }
        }

        /// <summary>Lưu ảnh PNG của trang [t] (dùng để kiểm tra và in).</summary>
        public void LuuAnh(string path, int t)
        {
            trang = t;
            using (var bmp = new Bitmap((int)W, (int)H))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Nen); Ve(g); }
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        void VeDau(Graphics g)
        {
            float x = 24;
            if (logo != null) { g.DrawImage(logo, x, 10, 80, 80); x += 96; }
            string cty = (phien.Dl.CaiDat.TenCongTy1 + " " + phien.Dl.CaiDat.TenCongTy2).Trim();
            VeChu(g, cty.ToUpper(), F(17, true), ChuMo, new RectangleF(x, 14, 760, 26), StringAlignment.Near);
            VeChu(g, "DASHBOARD SẢN XUẤT KINH DOANH", F(34, true), Chu, new RectangleF(x, 38, 760, 52), StringAlignment.Near);

            // tháng: ◀ Tháng 11/2026 ▶
            float mx = 820;
            NutVe(g, new RectangleF(mx, 30, 46, 46), "◀", () => DoiThang(-1));
            VeChu(g, ky == null ? "-" : "THÁNG " + ky.Thang + "/" + ky.Nam, F(30, true), Cam, new RectangleF(mx + 50, 28, 280, 50), StringAlignment.Center);
            NutVe(g, new RectangleF(mx + 334, 30, 46, 46), "▶", () => DoiThang(1));

            // các trang
            float tx = 1230;
            for (int i = 0; i < TenTrang.Length; i++)
            {
                int t = i;
                SizeF sz = g.MeasureString(TenTrang[i], F(15, true));
                var r = new RectangleF(tx, 22, sz.Width + 26, 34);
                using (var b = new SolidBrush(i == trang ? Color.FromArgb(0x1D, 0x5F, 0x95) : Khung)) g.FillRectangle(b, r);
                VeChu(g, TenTrang[i], F(15, true), i == trang ? Color.White : ChuMo, r, StringAlignment.Center);
                nut.Add(new KeyValuePair<RectangleF, Action>(r, () => DoiTrang(t)));
                tx += r.Width + 6;
            }
            string gio = DateTime.Now.ToString("HH:mm") + "   " + DateTime.Now.ToString("dd/MM/yyyy");
            VeChu(g, gio, F(16), ChuMo, new RectangleF(1230, 62, 420, 26), StringAlignment.Near);
            var rx = new RectangleF(1660, 62, 200, 28);
            VeChu(g, xoay.Enabled ? "■ Tự chuyển trang" : "▶ Tự chuyển trang", F(14), xoay.Enabled ? XanhLa : ChuMo, rx, StringAlignment.Far);
            nut.Add(new KeyValuePair<RectangleF, Action>(rx, BatTatXoay));
            var rDong = new RectangleF(1868, 18, 36, 36);
            VeChu(g, "✕", F(22, true), ChuMo, rDong, StringAlignment.Center);
            nut.Add(new KeyValuePair<RectangleF, Action>(rDong, Close));
            using (var p = new Pen(KhungVien, 1)) g.DrawLine(p, 20, 100, W - 20, 100);
            VeChu(g, "← → đổi tháng   ·   1–4 đổi trang   ·   Space tự chuyển   ·   F5 tải lại   ·   Esc thoát", F(12), Color.FromArgb(0x5A, 0x70, 0x8C),
                new RectangleF(0, H - 22, W - 24, 20), StringAlignment.Far);
        }

        void NutVe(Graphics g, RectangleF r, string chu, Action bam)
        {
            using (var b = new SolidBrush(Khung)) g.FillEllipse(b, r);
            VeChu(g, chu, F(18, true), Chu, r, StringAlignment.Center);
            nut.Add(new KeyValuePair<RectangleF, Action>(r, bam));
        }

        // ------------------------------------------------------------------ trang 1: tổng quan

        class The { public string Ma, Ten, Dvt; public double Chia = 1; public int Le; }

        static The T(string ma, string ten, string dvt, double chia, int le)
        {
            return new The { Ma = ma, Ten = ten, Dvt = dvt, Chia = chia, Le = le };
        }

        void TrangTongQuan(Graphics g)
        {
            The[] the =
            {
                T("SX1", "Nước phát ra", "m³", 1, 0), T("KD1", "Nước tiêu thụ (chuẩn thu)", "m³", 1, 0), T("KD2", "Tỷ lệ thất thoát", "%", 1, 2),
                T("KD3", "Doanh thu tiền nước", "tỷ đồng", 1e9, 2), T("TH6", "Tỷ lệ thu hoá đơn", "%", 1, 2), T("KD16", "Tổng số khách hàng", "hộ", 1, 0),
                T("KD5", "Lắp đặt thủy lượng kế mới", "hộ", 1, 0), T("KD6", "Thay thủy lượng kế", "cái", 1, 0), T("LD2", "Tổng nhân sự", "người", 1, 0),
                T("TC7", "Tổng doanh thu", "tỷ đồng", 1e6, 2), T("TC13", "Tổng chi phí", "tỷ đồng", 1e6, 2), T("TC14", "Lợi nhuận trước thuế", "tỷ đồng", 1e6, 2),
            };
            float w = (W - 40 - 5 * 14) / 6f, h = 158;
            for (int i = 0; i < the.Length; i++)
            {
                float x = 20 + (i % 6) * (w + 14), y = 116 + (i / 6) * (h + 14);
                VeThe(g, new RectangleF(x, y, w, h), the[i], MauBang[i % 6]);
            }

            float y0 = 116 + 2 * (h + 14) + 4, hh = H - y0 - 32;
            VeXuHuong(g, new RectangleF(20, y0, 700, hh));
            VeTyLeTheoDoi(g, new RectangleF(734, y0, 420, hh));
            VeDoanhThuDoi(g, new RectangleF(1168, y0, 420, hh));
            VeCoCauKhach(g, new RectangleF(1602, y0, 298, hh));
        }

        void VeThe(Graphics g, RectangleF r, The t, Color mau)
        {
            VeKhung(g, r, null);
            using (var b = new SolidBrush(mau)) g.FillRectangle(b, r.X, r.Y, 5, r.Height);
            ChiTieu ct = Ct(t.Ma);
            VeChu(g, t.Ten, F(16, true), ChuMo, new RectangleF(r.X + 18, r.Y + 10, r.Width - 26, 24), StringAlignment.Near);
            if (ct == null) { VeChu(g, "(không có " + t.Ma + ")", F(14), ChuMo, new RectangleF(r.X + 18, r.Y + 60, r.Width, 30), StringAlignment.Near); return; }
            int so = ky.SoThu;
            double? v = V(ct, 0, so), ck = V(ct, 0, so - 12), lk = Lk(ct, 0, so), lkCk = Lk(ct, 0, so - 12), kh = Kh(ct, 0);
            bool tyLe = ct.SoChenhLech && ct.Dvt == "%";
            bool cuoiKy = ct.CachLuyKe == CachLuyKe.CuoiKy;
            string so1 = v.HasValue ? N(v.Value / t.Chia, t.Le) : "—";
            Font fSo = F(40, true);
            SizeF sz = g.MeasureString(so1, fSo);
            VeChu(g, so1, fSo, Chu, new RectangleF(r.X + 14, r.Y + 34, r.Width, 54), StringAlignment.Near);
            VeChu(g, t.Dvt, F(15), ChuMo, new RectangleF(r.X + 18 + sz.Width - 6, r.Y + 58, 120, 24), StringAlignment.Near);

            // so cùng kỳ
            string ss; Color mSs;
            SoSanh(ct, v, ck, out ss, out mSs);
            if (ct.SoChenhLech && !tyLe && v.HasValue && ck.HasValue) ss = Dau((v.Value - ck.Value) / t.Chia, t.Le) + " " + t.Dvt;
            VeChu(g, "Cùng kỳ " + ss, F(14, true), mSs, new RectangleF(r.X + 18, r.Y + 90, r.Width - 26, 22), StringAlignment.Near);

            // lũy kế + kế hoạch
            string dong2;
            double? tien = null;
            if (tyLe)
            {
                dong2 = "LK " + (lk.HasValue ? N(lk.Value, t.Le) : "—") + (kh.HasValue ? "  ·  KH " + N(kh.Value, t.Le) : "");
                if (kh.HasValue && lk.HasValue && kh.Value > 0) tien = ct.TangLaTot ? lk.Value / kh.Value * 100 : (2 * kh.Value - lk.Value) / kh.Value * 100;
            }
            else
            {
                double? gt = cuoiKy ? v : lk;
                dong2 = (cuoiKy ? "KH " : "LK ") + (cuoiKy ? (kh.HasValue ? N(kh.Value / t.Chia, t.Le) : "—") : (gt.HasValue ? N(gt.Value / t.Chia, t.Le) : "—"));
                if (!cuoiKy && kh.HasValue && kh.Value > 0 && gt.HasValue) tien = gt.Value / kh.Value * 100;
                if (!cuoiKy && !kh.HasValue && lkCk.HasValue && lk.HasValue && lkCk.Value > 0) dong2 += "  ·  CK " + Tang(lk.Value / lkCk.Value * 100 - 100);
            }
            VeChu(g, dong2, F(14), ChuMo, new RectangleF(r.X + 18, r.Y + 112, r.Width - 26, 22), StringAlignment.Near);
            if (tien.HasValue)
            {
                float bx = r.X + 18, bw = r.Width - 100, by = r.Y + r.Height - 18;
                using (var b = new SolidBrush(Color.FromArgb(0x24, 0x3B, 0x5A))) g.FillRectangle(b, bx, by, bw, 8);
                double tp = Math.Max(0, Math.Min(100, tien.Value));
                using (var b = new SolidBrush(tien.Value >= TienDo() ? XanhLa : Cam)) g.FillRectangle(b, bx, by, (float)(bw * tp / 100), 8);
                VeChu(g, N(tien.Value, 1) + "% KH", F(13, true), Chu, new RectangleF(r.Right - 86, by - 8, 80, 24), StringAlignment.Far);
            }
        }

        /// <summary>Tiến độ thời gian (% năm) của tháng đang xem: để so % kế hoạch.</summary>
        double TienDo() { return ky.Thang / 12.0 * 100; }

        void VeXuHuong(Graphics g, RectangleF r)
        {
            VeKhung(g, r, "Phát ra – tiêu thụ – tỷ lệ thất thoát 12 tháng " + ky.Nam);
            ChiTieu pr = Ct("SX1"), tt = Ct("KD1"), tl = Ct("KD2");
            var nhan = Enumerable.Range(1, 12).Select(i => "T" + i).ToArray();
            int dau = KyBaoCao.TinhSoThu(ky.Nam, 1);
            double?[] a = Enumerable.Range(0, 12).Select(i => V(pr, 0, dau + i)).ToArray();
            double?[] b = Enumerable.Range(0, 12).Select(i => V(tt, 0, dau + i)).ToArray();
            double?[] c = Enumerable.Range(0, 12).Select(i => V(tl, 0, dau + i)).ToArray();
            double?[] cTruoc = Enumerable.Range(0, 12).Select(i => V(tl, 0, dau - 12 + i)).ToArray();
            var vung = new RectangleF(r.X + 70, r.Y + 80, r.Width - 140, r.Height - 125);
            ChuGiai(g, r.X + 20, r.Y + 46, new[] { "Phát ra (m³)", "Tiêu thụ (m³)", "Thất thoát " + ky.Nam + " (%)", "Thất thoát " + (ky.Nam - 1) + " (%)" },
                new[] { Xanh, XanhLa, Do, Color.FromArgb(0x9C, 0x5B, 0x5B) });
            double max = Max(a.Concat(b)) * 1.12;
            Truc(g, vung, max, false, v => N(v / 1e6, 1) + "tr");
            double maxTl = Math.Max(30, Max(c.Concat(cTruoc)) * 1.2);
            Truc(g, vung, maxTl, true, v => N(v, 0) + "%");
            float bw = vung.Width / 12;
            for (int i = 0; i < 12; i++)
            {
                float x = vung.X + i * bw;
                Cot(g, vung, x + bw * 0.14f, bw * 0.34f, a[i], max, Xanh);
                Cot(g, vung, x + bw * 0.50f, bw * 0.34f, b[i], max, XanhLa);
                VeChu(g, nhan[i], F(13, i + 1 == ky.Thang), i + 1 == ky.Thang ? Cam : ChuMo, new RectangleF(x, vung.Bottom + 4, bw, 20), StringAlignment.Center);
            }
            Duong(g, vung, cTruoc, maxTl, Color.FromArgb(0x9C, 0x5B, 0x5B), true, false, -1);
            Duong(g, vung, c, maxTl, Do, false, true, ky.Thang - 1);
        }

        void VeTyLeTheoDoi(Graphics g, RectangleF r)
        {
            VeKhung(g, r, "Tỷ lệ thất thoát theo đội (%)");
            ChiTieu tl = Ct("KD2");
            var doi = phien.Dl.DonViDangDung.ToList();
            ChuGiai(g, r.X + 20, r.Y + 46, new[] { "Tháng", "Lũy kế", "Kế hoạch" }, new[] { Do, Cam, Chu });
            float y = r.Y + 84, hDong = (r.Height - 100) / Math.Max(1, doi.Count + 1);
            var ds = doi.Select(d => new { Ten = d.TenHien, Dv = d.Id }).ToList();
            ds.Add(new { Ten = "Công ty", Dv = 0 });
            double max = 35;
            foreach (var d in ds)
            {
                double? v = V(tl, d.Dv, ky.SoThu), lk = Lk(tl, d.Dv, ky.SoThu);
                max = Math.Max(max, Math.Max(v ?? 0, lk ?? 0) * 1.15);
            }
            float x0 = r.X + 100, ww = r.Width - 180;
            foreach (var d in ds)
            {
                double? v = V(tl, d.Dv, ky.SoThu), lk = Lk(tl, d.Dv, ky.SoThu), kh = Kh(tl, d.Dv);
                VeChu(g, d.Ten, F(14, d.Dv == 0), d.Dv == 0 ? Chu : ChuMo, new RectangleF(r.X + 14, y, 86, hDong * 0.8f), StringAlignment.Near);
                float bh = hDong * 0.32f;
                if (v.HasValue) using (var b = new SolidBrush(Do)) g.FillRectangle(b, x0, y + 2, (float)(ww * Math.Max(0, v.Value) / max), bh);
                if (lk.HasValue) using (var b = new SolidBrush(Cam)) g.FillRectangle(b, x0, y + 4 + bh, (float)(ww * Math.Max(0, lk.Value) / max), bh);
                if (kh.HasValue)
                {
                    float kx = x0 + (float)(ww * kh.Value / max);
                    using (var p = new Pen(Chu, 2)) g.DrawLine(p, kx, y - 2, kx, y + 8 + 2 * bh);
                }
                string s = v.HasValue ? N(v.Value, 2) : "—";
                Color m = v.HasValue && kh.HasValue ? (v.Value <= kh.Value ? XanhLa : Do) : Chu;
                VeChu(g, s, F(14, true), m, new RectangleF(r.Right - 80, y, 70, bh + 6), StringAlignment.Far);
                if (lk.HasValue) VeChu(g, N(lk.Value, 2), F(12), Cam, new RectangleF(r.Right - 80, y + bh + 4, 70, bh + 6), StringAlignment.Far);
                y += hDong;
            }
        }

        void VeDoanhThuDoi(Graphics g, RectangleF r)
        {
            VeKhung(g, r, "Doanh thu tiền nước theo đội");
            ChiTieu dt = Ct("KD3");
            var doi = phien.Dl.DonViDangDung.ToList();
            ChuGiai(g, r.X + 20, r.Y + 46, new[] { "Tháng (tỷ đ)", "% KH năm (lũy kế)" }, new[] { Xanh, XanhLa });
            float y = r.Y + 84, hDong = (r.Height - 100) / Math.Max(1, doi.Count);
            double max = Max(doi.Select(d => V(dt, d.Id, ky.SoThu))) * 1.1;
            float x0 = r.X + 100, ww = r.Width - 236;
            foreach (DonVi d in doi)
            {
                double? v = V(dt, d.Id, ky.SoThu), lk = Lk(dt, d.Id, ky.SoThu), kh = Kh(dt, d.Id);
                VeChu(g, d.TenHien, F(14), ChuMo, new RectangleF(r.X + 14, y, 86, hDong * 0.6f), StringAlignment.Near);
                float bh = hDong * 0.42f;
                if (v.HasValue && max > 0) using (var b = new SolidBrush(Xanh)) g.FillRectangle(b, x0, y + 2, (float)(ww * v.Value / max), bh);
                VeChu(g, v.HasValue ? N(v.Value / 1e9, 2) : "—", F(14, true), Chu, new RectangleF(r.Right - 128, y, 62, bh + 4), StringAlignment.Far);
                double? pt = lk.HasValue && kh.HasValue && kh.Value > 0 ? lk.Value / kh.Value * 100 : (double?)null;
                VeChu(g, pt.HasValue ? N(pt.Value, 1) + "%" : "", F(13, true), pt.HasValue && pt.Value >= TienDo() ? XanhLa : Cam, new RectangleF(r.Right - 66, y, 60, bh + 4), StringAlignment.Far);
                y += hDong;
            }
            double? tong = V(dt, 0, ky.SoThu);
            VeChu(g, "Công ty: " + (tong.HasValue ? N(tong.Value / 1e9, 2) + " tỷ đồng" : "—"), F(14, true), Chu, new RectangleF(r.X + 14, r.Bottom - 30, r.Width - 28, 24), StringAlignment.Near);
        }

        void VeCoCauKhach(Graphics g, RectangleF r)
        {
            VeKhung(g, r, "Cơ cấu khách hàng");
            string[] ma = { "KD17", "KD18", "KD19", "KD20" };
            string[] ten = { "Sinh hoạt", "HCSN", "Sản xuất", "Kinh doanh" };
            double?[] v = ma.Select(m => V(Ct(m), 0, ky.SoThu)).ToArray();
            double tong = v.Sum(x => x ?? 0);
            var tam = new RectangleF(r.X + (r.Width - 200) / 2, r.Y + 60, 200, 200);
            if (tong > 0)
            {
                float goc = -90;
                for (int i = 0; i < 4; i++)
                {
                    float quet = (float)((v[i] ?? 0) / tong * 360);
                    using (var b = new SolidBrush(MauBang[i])) g.FillPie(b, tam.X, tam.Y, tam.Width, tam.Height, goc, Math.Max(quet, 0.01f));
                    goc += quet;
                }
                using (var b = new SolidBrush(Khung)) g.FillEllipse(b, tam.X + 50, tam.Y + 50, 100, 100);
                VeChu(g, N(tong, 0), F(20, true), Chu, new RectangleF(tam.X, tam.Y + 78, tam.Width, 28), StringAlignment.Center);
                VeChu(g, "hộ", F(12), ChuMo, new RectangleF(tam.X, tam.Y + 104, tam.Width, 20), StringAlignment.Center);
            }
            float y = tam.Bottom + 20;
            for (int i = 0; i < 4; i++)
            {
                using (var b = new SolidBrush(MauBang[i])) g.FillRectangle(b, r.X + 20, y + 6, 12, 12);
                VeChu(g, ten[i], F(14), ChuMo, new RectangleF(r.X + 40, y, 120, 24), StringAlignment.Near);
                VeChu(g, v[i].HasValue ? N(v[i].Value, 0) : "—", F(14, true), Chu, new RectangleF(r.X + 130, y, 80, 24), StringAlignment.Far);
                VeChu(g, tong > 0 && v[i].HasValue ? N(v[i].Value / tong * 100, 2) + "%" : "", F(13), ChuMo, new RectangleF(r.X + 212, y, 70, 24), StringAlignment.Far);
                y += 30;
            }
            ChiTieu kh = Ct("KD16");
            double? truoc = V(kh, 0, ky.SoThu - 1), ck = V(kh, 0, ky.SoThu - 12);
            if (tong > 0)
            {
                if (truoc.HasValue) VeChu(g, "So tháng trước: " + Dau(tong - truoc.Value, 0) + " hộ", F(13), ChuMo, new RectangleF(r.X + 20, y + 6, r.Width - 30, 22), StringAlignment.Near);
                if (ck.HasValue) VeChu(g, "So cùng kỳ: " + Dau(tong - ck.Value, 0) + " hộ", F(13), ChuMo, new RectangleF(r.X + 20, y + 30, r.Width - 30, 22), StringAlignment.Near);
            }
        }

        // ------------------------------------------------------------------ trang 2: theo đội

        class CotBang
        {
            public string Ten, Nhom;
            public float Rong;
            public Func<int, bool, object> Lay;     // (đơn vị, là khu vực) → số hoặc chữ
            public int Le;
            public Func<double, int> Danh;          // đánh giá màu: 1 tốt, −1 xấu
        }

        static CotBang CB(string nhom, string ten, float rong, int le, Func<int, bool, object> lay, Func<double, int> danh = null)
        {
            return new CotBang { Nhom = nhom, Ten = ten, Rong = rong, Le = le, Lay = lay, Danh = danh };
        }

        void TrangTheoDoi(Graphics g)
        {
            int so = ky.SoThu;
            Func<string, int, double?> v = (m, dv) => V(Ct(m), dv, so);
            Func<string, int, double?> lk = (m, dv) => Lk(Ct(m), dv, so);
            Func<string, int, double?> kh = (m, dv) => Kh(Ct(m), dv);
            var cot = new List<CotBang>
            {
                CB("Sản lượng (m³)", "Phát ra", 118, 0, (d, k) => v("SX1", d)),
                CB("Sản lượng (m³)", "Tiêu thụ", 118, 0, (d, k) => v("KD1", d)),
                CB("Sản lượng (m³)", "LK tiêu thụ", 128, 0, (d, k) => lk("KD1", d)),
                CB("Thất thoát (%)", "Tháng", 82, 2, (d, k) => v("KD2", d)),
                CB("Thất thoát (%)", "± KH", 72, 2, (d, k) => k ? null : Tru(v("KD2", d), kh("KD2", d)), x => x <= 0 ? 1 : -1),
                CB("Thất thoát (%)", "± CK", 72, 2, (d, k) => Tru(v("KD2", d), V(Ct("KD2"), d, so - 12)), x => x <= 0 ? 1 : -1),
                CB("Thất thoát (%)", "Lũy kế", 82, 2, (d, k) => lk("KD2", d)),
                CB("Doanh thu", "Tháng (tr.đ)", 112, 0, (d, k) => Chia(v("KD3", d), 1e6)),
                CB("Doanh thu", "LK (tr.đ)", 124, 0, (d, k) => Chia(lk("KD3", d), 1e6)),
                CB("Doanh thu", "% KH năm", 86, 1, (d, k) => k ? null : Ti(lk("KD3", d), kh("KD3", d)), x => x >= TienDo() ? 1 : -1),
                CB("Thu HĐ", "Tỷ lệ %", 84, 2, (d, k) => v("TH6", d)),
                CB("Khách hàng", "Số hộ", 92, 0, (d, k) => v("KD16", d)),
                CB("Khách hàng", "± tháng", 70, 0, (d, k) => Tru(v("KD16", d), V(Ct("KD16"), d, so - 1)), x => x >= 0 ? 1 : -1),
                CB("Lắp đặt TLK", "Tháng", 70, 0, (d, k) => v("KD5", d)),
                CB("Lắp đặt TLK", "LK", 74, 0, (d, k) => lk("KD5", d)),
                CB("Thay TLK", "Tháng", 70, 0, (d, k) => v("KD6", d)),
                CB("Thay TLK", "LK", 70, 0, (d, k) => lk("KD6", d)),
                CB("Mức dùng / định mức", "Điện W/m³", 120, 1, (d, k) => TrenDinhMuc("SX12", d, so)),
                CB("Mức dùng / định mức", "PAC g/m³", 100, 1, (d, k) => TrenDinhMuc("SX10", d, so)),
                CB("Nhân sự", "Người", 70, 0, (d, k) => k ? null : (d == 0 ? v("LD2", 0) : v("LD1", d))),
            };
            var dong = new List<Tuple<string, int, int>>();   // tên, đơn vị, loại (0 đội, 1 khu vực, 2 tổng)
            foreach (DonVi dv in phien.Dl.DonViDangDung)
            {
                dong.Add(Tuple.Create(dv.TenHien.ToUpper(), dv.Id, 0));
                foreach (DonVi kv in phien.Dl.KhuVucCua(dv.Id).Where(x => !x.Ngung)) dong.Add(Tuple.Create("    " + kv.Ten, kv.Id, 1));
            }
            dong.Add(Tuple.Create("CÔNG TY", 0, 2));
            VeBang(g, new RectangleF(20, 112, W - 40, H - 144), "Số liệu tháng " + ky.Thang + "/" + ky.Nam + " theo đội và khu vực", cot, dong);
        }

        /// <summary>"252,8/533": mức dùng thực tế / định mức (kế hoạch năm); khu vực lấy định mức của đội.</summary>
        object TrenDinhMuc(string ma, int dv, int so)
        {
            ChiTieu c = Ct(ma);
            double? v = V(c, dv, so);
            if (!v.HasValue || Math.Abs(v.Value) < 1e-9) return null;
            double? dm = Kh(c, dv);
            DonVi d = phien.Dl.TimDonVi(dv);
            if (!dm.HasValue && d != null && d.ChaId != 0) dm = Kh(c, d.ChaId);
            return new ODanhGia { Chu = N(v.Value, 1) + (dm.HasValue ? " / " + N(dm.Value, 0) : ""), DanhGia = dm.HasValue ? (v.Value <= dm.Value ? 1 : -1) : 0 };
        }

        class ODanhGia { public string Chu; public int DanhGia; }

        void VeBang(Graphics g, RectangleF r, string tieuDe, List<CotBang> cot, List<Tuple<string, int, int>> dong)
        {
            VeKhung(g, r, tieuDe);
            float rongTen = 200, tong = cot.Sum(c => c.Rong), co = (r.Width - 24 - rongTen) / tong;
            foreach (CotBang c in cot) c.Rong *= co;
            float x0 = r.X + 12, y = r.Y + 48;
            float hTieu = 30, hDong = Math.Min(44, (r.Bottom - 10 - y - 2 * hTieu) / dong.Count);
            Font fDong = F(Math.Min(17, hDong * 0.5f)), fDam = F(Math.Min(17, hDong * 0.5f), true);
            // tiêu đề 2 tầng
            using (var b = new SolidBrush(Color.FromArgb(0x1A, 0x33, 0x52))) g.FillRectangle(b, x0, y, r.Width - 24, 2 * hTieu);
            VeChu(g, "Đơn vị", F(15, true), Chu, new RectangleF(x0 + 8, y, rongTen, 2 * hTieu), StringAlignment.Near);
            float x = x0 + rongTen;
            int i = 0;
            while (i < cot.Count)
            {
                int j = i;
                float rw = 0;
                while (j < cot.Count && cot[j].Nhom == cot[i].Nhom) { rw += cot[j].Rong; j++; }
                VeChu(g, cot[i].Nhom, F(14, true), Cam, new RectangleF(x, y, rw, hTieu), StringAlignment.Center);
                using (var p = new Pen(KhungVien)) { g.DrawLine(p, x, y + 4, x, y + 2 * hTieu - 4); g.DrawLine(p, x + 6, y + hTieu, x + rw - 6, y + hTieu); }
                for (int k = i; k < j; k++) { VeChu(g, cot[k].Ten, F(13, true), ChuMo, new RectangleF(x, y + hTieu, cot[k].Rong, hTieu), StringAlignment.Center); x += cot[k].Rong; }
                i = j;
            }
            y += 2 * hTieu;
            int n = 0;
            foreach (var d in dong)
            {
                Color nenDong = d.Item3 == 2 ? Color.FromArgb(0x1D, 0x3B, 0x63) : d.Item3 == 0 ? Color.FromArgb(0x17, 0x2C, 0x48) : Khung;
                using (var b = new SolidBrush(nenDong)) g.FillRectangle(b, x0, y, r.Width - 24, hDong);
                bool dam = d.Item3 != 1;
                VeChu(g, d.Item1, dam ? fDam : fDong, d.Item3 == 1 ? ChuMo : Chu, new RectangleF(x0 + 8, y, rongTen - 8, hDong), StringAlignment.Near);
                x = x0 + rongTen;
                foreach (CotBang c in cot)
                {
                    object o = c.Lay(d.Item2, d.Item3 == 1);
                    string s;
                    Color m = d.Item3 == 1 ? ChuMo : Chu;
                    if (o == null) s = "—";
                    else if (o is ODanhGia) { var od = (ODanhGia)o; s = od.Chu; if (od.DanhGia != 0) m = od.DanhGia > 0 ? XanhLa : Do; }
                    else if (o is double)
                    {
                        double v = (double)o;
                        s = N(v, c.Le);
                        if (c.Danh != null) { int dg = c.Danh(v); m = dg > 0 ? XanhLa : dg < 0 ? Do : m; if (c.Ten.StartsWith("±")) s = Dau(v, c.Le); }
                    }
                    else s = o.ToString();
                    VeChu(g, s, dam ? fDam : fDong, m, new RectangleF(x, y, c.Rong - 8, hDong), StringAlignment.Far);
                    x += c.Rong;
                }
                using (var p = new Pen(Color.FromArgb(0x1F, 0x35, 0x52))) g.DrawLine(p, x0, y + hDong, x0 + r.Width - 24, y + hDong);
                y += hDong;
                n++;
            }
        }

        // ------------------------------------------------------------------ trang 3: tài chính - vận hành

        void TrangTaiChinh(Graphics g)
        {
            VeTaiChinh(g, new RectangleF(20, 112, 930, 470));
            VeMuaSi(g, new RectangleF(970, 112, 930, 470));
            float y = 598, h = H - y - 32;
            VeDinhMuc(g, new RectangleF(20, y, 620, h));
            VeThuHoaDon(g, new RectangleF(654, y, 620, h));
            VeNhanSu(g, new RectangleF(1288, y, 612, h));
        }

        void VeTaiChinh(Graphics g, RectangleF r)
        {
            VeKhung(g, r, "Doanh thu – chi phí – lợi nhuận (1.000 đồng)");
            string[] cot = { "Chỉ tiêu", "Tháng", "Lũy kế", "KH năm", "% KH", "± CK LK" };
            float[] rong = { 280, 140, 160, 160, 80, 90 };
            float y = r.Y + 46;
            DongTieuDe(g, r.X + 12, y, cot, rong, 28);
            y += 30;
            string[] ma = { "TC1", "TC2", "TC3", "TC4", "TC5", "TC6", "TC7", "TC8", "TC9", "TC10", "TC11", "TC12", "TC13", "TC14" };
            float hDong = (r.Bottom - 10 - y) / ma.Length;
            int so = ky.SoThu;
            foreach (string m in ma)
            {
                ChiTieu c = Ct(m);
                if (c == null) continue;
                bool tong = m == "TC7" || m == "TC13" || m == "TC14";
                if (tong) using (var b = new SolidBrush(Color.FromArgb(0x1D, 0x3B, 0x63))) g.FillRectangle(b, r.X + 12, y, r.Width - 24, hDong);
                double? v = V(c, 0, so), lk = Lk(c, 0, so), kh = Kh(c, 0), lkCk = Lk(c, 0, so - 12);
                if (tong && !CoTaiChinh(so)) v = null;
                Font f = F(15, tong);
                float x = r.X + 12;
                VeChu(g, c.Ten, f, tong ? Chu : ChuMo, new RectangleF(x + 6, y, rong[0], hDong), StringAlignment.Near); x += rong[0];
                VeChu(g, v.HasValue ? N(v.Value, 0) : "—", f, Chu, new RectangleF(x, y, rong[1] - 8, hDong), StringAlignment.Far); x += rong[1];
                VeChu(g, lk.HasValue ? N(lk.Value, 0) : "—", f, Chu, new RectangleF(x, y, rong[2] - 8, hDong), StringAlignment.Far); x += rong[2];
                VeChu(g, kh.HasValue ? N(kh.Value, 0) : "—", f, ChuMo, new RectangleF(x, y, rong[3] - 8, hDong), StringAlignment.Far); x += rong[3];
                double? pt = Ti(lk, kh);
                VeChu(g, pt.HasValue ? N(pt.Value, 1) : "—", f, pt.HasValue ? (c.TangLaTot == (pt.Value >= TienDo()) ? XanhLa : Cam) : ChuMo, new RectangleF(x, y, rong[4] - 8, hDong), StringAlignment.Far); x += rong[4];
                double? ck = lk.HasValue && lkCk.HasValue && lkCk.Value > 0 ? lk.Value / lkCk.Value * 100 - 100 : (double?)null;
                VeChu(g, ck.HasValue ? Dau(ck.Value, 1) + "%" : "—", f, ck.HasValue ? ((ck.Value >= 0) == c.TangLaTot ? XanhLa : Do) : ChuMo, new RectangleF(x, y, rong[5] - 8, hDong), StringAlignment.Far);
                y += hDong;
            }
        }

        bool CoTaiChinh(int so)
        {
            for (int i = 2; i <= 12; i++)
                if (i != 7 && V(Ct("TC" + i), 0, so).HasValue) return true;
            return false;
        }

        void VeMuaSi(Graphics g, RectangleF r)
        {
            VeKhung(g, r, "Mua nước sỉ của các nhà đầu tư");
            string[] cot = { "Nhà đầu tư", "SL tháng (m³)", "Tiền (1.000đ)", "% bao tiêu", "LK SL (m³)", "LK tiền (1.000đ)" };
            float[] rong = { 300, 130, 130, 100, 120, 126 };
            float y = r.Y + 46;
            DongTieuDe(g, r.X + 12, y, cot, rong, 28);
            y += 34;
            int so = ky.SoThu;
            double tSl = 0, tTien = 0, tKh = 0, tLk = 0, tLkTien = 0;
            bool co = false;
            float hDong = 46;
            for (int i = 1; Ct("MS" + (2 * i - 1)) != null; i++)
            {
                ChiTieu sl = Ct("MS" + (2 * i - 1)), tien = Ct("MS" + (2 * i));
                string ten = sl.Ten;
                int p = ten.IndexOf(':');
                if (p > 0) ten = ten.Substring(0, p);
                double? a = V(sl, 0, so), b = V(tien, 0, so), kh = Kh(sl, 0), lk = Lk(sl, 0, so), lkT = Lk(tien, 0, so);
                double? pt = kh.HasValue && kh.Value > 0 && a.HasValue ? a.Value / (kh.Value / 12) * 100 : (double?)null;
                float x = r.X + 12;
                VeChu(g, ten, F(15), ChuMo, new RectangleF(x + 6, y, rong[0], hDong), StringAlignment.Near); x += rong[0];
                VeChu(g, a.HasValue ? N(a.Value, 0) : "—", F(15, true), Chu, new RectangleF(x, y, rong[1] - 8, hDong), StringAlignment.Far); x += rong[1];
                VeChu(g, b.HasValue ? N(b.Value, 0) : "—", F(15), Chu, new RectangleF(x, y, rong[2] - 8, hDong), StringAlignment.Far); x += rong[2];
                VeChu(g, pt.HasValue ? N(pt.Value, 1) + "%" : "—", F(15, true), pt.HasValue ? (pt.Value >= 100 ? XanhLa : Cam) : ChuMo, new RectangleF(x, y, rong[3] - 8, hDong), StringAlignment.Far); x += rong[3];
                VeChu(g, lk.HasValue ? N(lk.Value, 0) : "—", F(15), Chu, new RectangleF(x, y, rong[4] - 8, hDong), StringAlignment.Far); x += rong[4];
                VeChu(g, lkT.HasValue ? N(lkT.Value, 0) : "—", F(15), Chu, new RectangleF(x, y, rong[5] - 8, hDong), StringAlignment.Far);
                if (pt.HasValue)
                    using (var br = new SolidBrush(Color.FromArgb(70, pt.Value >= 100 ? XanhLa : Cam))) g.FillRectangle(br, r.X + 18, y + hDong - 8, (float)((r.Width - 36) * Math.Min(1, pt.Value / 120)), 4);
                tSl += a ?? 0; tTien += b ?? 0; tKh += kh ?? 0; tLk += lk ?? 0; tLkTien += lkT ?? 0; co |= a.HasValue;
                y += hDong;
            }
            if (co)
            {
                using (var br = new SolidBrush(Color.FromArgb(0x1D, 0x3B, 0x63))) g.FillRectangle(br, r.X + 12, y + 4, r.Width - 24, hDong);
                float x = r.X + 12;
                VeChu(g, "Tổng cộng", F(15, true), Chu, new RectangleF(x + 6, y + 4, rong[0], hDong), StringAlignment.Near); x += rong[0];
                VeChu(g, N(tSl, 0), F(15, true), Chu, new RectangleF(x, y + 4, rong[1] - 8, hDong), StringAlignment.Far); x += rong[1];
                VeChu(g, N(tTien, 0), F(15, true), Chu, new RectangleF(x, y + 4, rong[2] - 8, hDong), StringAlignment.Far); x += rong[2];
                VeChu(g, tKh > 0 ? N(tSl / (tKh / 12) * 100, 1) + "%" : "—", F(15, true), Chu, new RectangleF(x, y + 4, rong[3] - 8, hDong), StringAlignment.Far); x += rong[3];
                VeChu(g, N(tLk, 0), F(15, true), Chu, new RectangleF(x, y + 4, rong[4] - 8, hDong), StringAlignment.Far); x += rong[4];
                VeChu(g, N(tLkTien, 0), F(15, true), Chu, new RectangleF(x, y + 4, rong[5] - 8, hDong), StringAlignment.Far);
                double? phatRa = V(Ct("SX1"), 0, so);
                if (phatRa.HasValue && phatRa.Value > 0)
                    VeChu(g, "Nước mua sỉ chiếm " + N(tSl / phatRa.Value * 100, 1) + "% sản lượng phát ra của tháng", F(14), ChuMo,
                        new RectangleF(r.X + 18, y + hDong + 14, r.Width - 36, 24), StringAlignment.Near);
            }
        }

        void VeDinhMuc(Graphics g, RectangleF r)
        {
            VeKhung(g, r, "Mức dùng so với định mức Bộ Xây dựng");
            string[] ma = { "SX12", "SX10", "SX11" };
            string[] ten = { "Điện (W/m³)", "PAC (g/m³)", "Clo (g/m³)" };
            var doi = phien.Dl.DonViDangDung.ToList();
            float y = r.Y + 50;
            float cotW = (r.Width - 130) / 3;
            for (int k = 0; k < 3; k++) VeChu(g, ten[k], F(14, true), Cam, new RectangleF(r.X + 120 + k * cotW, y, cotW, 24), StringAlignment.Center);
            y += 30;
            var ds = doi.Select(d => new { Ten = d.TenHien, Dv = d.Id }).ToList();
            ds.Add(new { Ten = "Công ty", Dv = 0 });
            float hDong = (r.Bottom - 12 - y) / ds.Count;
            foreach (var d in ds)
            {
                VeChu(g, d.Ten, F(14, d.Dv == 0), d.Dv == 0 ? Chu : ChuMo, new RectangleF(r.X + 14, y, 106, hDong), StringAlignment.Near);
                for (int k = 0; k < 3; k++)
                {
                    ChiTieu c = Ct(ma[k]);
                    double? v = V(c, d.Dv, ky.SoThu), dm = Kh(c, d.Dv);
                    float bx = r.X + 124 + k * cotW, bw = cotW - 14;
                    if (v.HasValue && v.Value > 0)
                    {
                        double max = Math.Max(v.Value, dm ?? 0) * 1.05;
                        bool vuot = dm.HasValue && v.Value > dm.Value;
                        using (var b = new SolidBrush(Color.FromArgb(0x24, 0x3B, 0x5A))) g.FillRectangle(b, bx, y + hDong * 0.55f, bw, 6);
                        using (var b = new SolidBrush(vuot ? Do : XanhLa)) g.FillRectangle(b, bx, y + hDong * 0.55f, (float)(bw * v.Value / max), 6);
                        if (dm.HasValue) { float mx = bx + (float)(bw * dm.Value / max); using (var p = new Pen(Chu, 2)) g.DrawLine(p, mx, y + hDong * 0.45f, mx, y + hDong * 0.55f + 10); }
                        VeChu(g, N(v.Value, 1) + (dm.HasValue ? " / " + N(dm.Value, 1) : ""), F(13, true), vuot ? Do : Chu, new RectangleF(bx, y, bw, hDong * 0.55f), StringAlignment.Center);
                    }
                    else VeChu(g, "—", F(13), ChuMo, new RectangleF(bx, y, bw, hDong), StringAlignment.Center);
                }
                y += hDong;
            }
        }

        void VeThuHoaDon(Graphics g, RectangleF r)
        {
            VeKhung(g, r, "Thu hoá đơn theo đội");
            ChiTieu tl = Ct("TH6"), ton = Ct("TH4"), tien = Ct("TH5");
            var doi = phien.Dl.DonViDangDung.ToList();
            var ds = doi.Select(d => new { Ten = d.TenHien, Dv = d.Id }).ToList();
            ds.Add(new { Ten = "Công ty", Dv = 0 });
            float y = r.Y + 50;
            VeChu(g, "Tỷ lệ thu (%)", F(13, true), Cam, new RectangleF(r.X + 110, y, 250, 22), StringAlignment.Near);
            VeChu(g, "HĐ tồn", F(13, true), Cam, new RectangleF(r.Right - 220, y, 90, 22), StringAlignment.Far);
            VeChu(g, "Tiền tồn (tr.đ)", F(13, true), Cam, new RectangleF(r.Right - 130, y, 118, 22), StringAlignment.Far);
            y += 28;
            float hDong = (r.Bottom - 12 - y) / ds.Count;
            double? khCty = Kh(tl, 0);
            foreach (var d in ds)
            {
                double? v = V(tl, d.Dv, ky.SoThu), t = V(ton, d.Dv, ky.SoThu), tt = V(tien, d.Dv, ky.SoThu), kh = Kh(tl, d.Dv) ?? khCty;
                VeChu(g, d.Ten, F(14, d.Dv == 0), d.Dv == 0 ? Chu : ChuMo, new RectangleF(r.X + 14, y, 96, hDong), StringAlignment.Near);
                float bx = r.X + 110, bw = r.Width - 360;
                using (var b = new SolidBrush(Color.FromArgb(0x24, 0x3B, 0x5A))) g.FillRectangle(b, bx, y + hDong * 0.3f, bw, hDong * 0.4f);
                if (v.HasValue)
                {
                    double tp = Math.Max(0, Math.Min(100, (v.Value - 80) / 20 * 100));     // thang 80–100%
                    bool dat = !kh.HasValue || v.Value >= kh.Value;
                    using (var b = new SolidBrush(dat ? XanhLa : Cam)) g.FillRectangle(b, bx, y + hDong * 0.3f, (float)(bw * tp / 100), hDong * 0.4f);
                    VeChu(g, N(v.Value, 2), F(13, true), Nen, new RectangleF(bx + 4, y, 80, hDong), StringAlignment.Near);
                }
                if (kh.HasValue) { float mx = bx + (float)(bw * Math.Max(0, Math.Min(100, (kh.Value - 80) / 20 * 100)) / 100); using (var p = new Pen(Chu, 2)) g.DrawLine(p, mx, y + hDong * 0.2f, mx, y + hDong * 0.8f); }
                VeChu(g, t.HasValue ? N(t.Value, 0) : "—", F(14), Chu, new RectangleF(r.Right - 220, y, 90, hDong), StringAlignment.Far);
                VeChu(g, tt.HasValue ? N(tt.Value / 1e6, 1) : "—", F(14), Chu, new RectangleF(r.Right - 130, y, 118, hDong), StringAlignment.Far);
                y += hDong;
            }
        }

        void VeNhanSu(Graphics g, RectangleF r)
        {
            VeKhung(g, r, "Nhân sự (người)");
            int so = ky.SoThu, dauNam = KyBaoCao.TinhSoThu(ky.Nam - 1, 12);
            var ds = new List<Tuple<string, double?, double?>>();
            foreach (string m in new[] { "LD3", "LD4", "LD5", "LD6" })
            {
                ChiTieu c = Ct(m);
                if (c != null) ds.Add(Tuple.Create(c.Ten.Replace("Nhân sự ", "").Replace("Phòng ", "P. "), V(c, 0, so), V(c, 0, dauNam)));
            }
            foreach (DonVi d in phien.Dl.DonViDangDung) ds.Add(Tuple.Create(d.TenHien, V(Ct("LD1"), d.Id, so), V(Ct("LD1"), d.Id, dauNam)));
            double max = Math.Max(1, ds.Max(x => x.Item2 ?? 0)) * 1.1;
            float y = r.Y + 48, hDong = (r.Bottom - 50 - y) / Math.Max(1, ds.Count);
            foreach (var x in ds)
            {
                VeChu(g, x.Item1, F(13), ChuMo, new RectangleF(r.X + 14, y, 250, hDong), StringAlignment.Near);
                if (x.Item2.HasValue) using (var b = new SolidBrush(Tim)) g.FillRectangle(b, r.X + 270, y + hDong * 0.25f, (float)((r.Width - 380) * x.Item2.Value / max), hDong * 0.5f);
                VeChu(g, x.Item2.HasValue ? N(x.Item2.Value, 0) : "—", F(14, true), Chu, new RectangleF(r.Right - 110, y, 50, hDong), StringAlignment.Far);
                double? lech = Tru(x.Item2, x.Item3);
                VeChu(g, lech.HasValue && Math.Abs(lech.Value) > 0.5 ? Dau(lech.Value, 0) : "", F(12), ChuMo, new RectangleF(r.Right - 58, y, 46, hDong), StringAlignment.Far);
                y += hDong;
            }
            double? tong = V(Ct("LD2"), 0, so), dn = V(Ct("LD2"), 0, dauNam);
            VeChu(g, "Tổng: " + (tong.HasValue ? N(tong.Value, 0) : "—") + " người" + (tong.HasValue && dn.HasValue ? "  (đầu năm " + N(dn.Value, 0) + ", " + Dau(tong.Value - dn.Value, 0) + ")" : ""),
                F(15, true), Chu, new RectangleF(r.X + 14, r.Bottom - 40, r.Width - 28, 28), StringAlignment.Near);
        }

        // ------------------------------------------------------------------ trang 4: tất cả chỉ tiêu

        void TrangTatCa(Graphics g)
        {
            var ds = phien.Dl.ChiTieu.ToList();
            int nua = (ds.Count + 1) / 2;
            // không cắt ngang ngay sau dòng nhóm
            while (nua < ds.Count && nua > 0 && ds[nua - 1].LaNhom) nua--;
            VeDanhSach(g, new RectangleF(20, 112, 930, H - 144), ds.Take(nua).ToList());
            VeDanhSach(g, new RectangleF(970, 112, 930, H - 144), ds.Skip(nua).ToList());
        }

        void VeDanhSach(Graphics g, RectangleF r, List<ChiTieu> ds)
        {
            VeKhung(g, r, null);
            string[] cot = { "Mã", "Chỉ tiêu", "ĐVT", "Tháng " + ky.Thang, "± CK", "Lũy kế", "% KH" };
            float[] rong = { 58, 352, 74, 132, 84, 142, 64 };
            float y = r.Y + 8;
            DongTieuDe(g, r.X + 12, y, cot, rong, 28);
            y += 30;
            float hDong = Math.Min(30, (r.Bottom - 8 - y) / Math.Max(1, ds.Count));
            Font f = F(Math.Min(15, hDong * 0.62f)), fd = F(Math.Min(15, hDong * 0.62f), true);
            int so = ky.SoThu;
            foreach (ChiTieu c in ds)
            {
                float x = r.X + 12;
                if (c.LaNhom)
                {
                    using (var b = new SolidBrush(Color.FromArgb(0x1D, 0x3B, 0x63))) g.FillRectangle(b, x, y + 1, r.Width - 24, hDong - 2);
                    VeChu(g, (c.Ma + ". " + c.Ten).Trim(' ', '.'), fd, Cam, new RectangleF(x + 6, y, r.Width - 30, hDong), StringAlignment.Near);
                    y += hDong;
                    continue;
                }
                double? v = V(c, 0, so), ck = V(c, 0, so - 12), lk = c.CachLuyKe == CachLuyKe.CuoiKy ? null : Lk(c, 0, so), kh = Kh(c, 0);
                if ((c.Ma == "TC7" || c.Ma == "TC13" || c.Ma == "TC14") && !CoTaiChinh(so)) v = null;
                int le = Math.Min(2, c.SoLe);
                VeChu(g, c.Ma, f, ChuMo, new RectangleF(x + 4, y, rong[0], hDong), StringAlignment.Near); x += rong[0];
                VeChu(g, c.Ten, c.Cap == 0 ? f : f, c.Cap == 0 ? Chu : ChuMo, new RectangleF(x + (c.Cap > 0 ? 14 : 0), y, rong[1] - (c.Cap > 0 ? 14 : 0), hDong), StringAlignment.Near); x += rong[1];
                VeChu(g, c.Dvt, f, ChuMo, new RectangleF(x, y, rong[2], hDong), StringAlignment.Center); x += rong[2];
                VeChu(g, v.HasValue ? N(v.Value, le) : "—", fd, Chu, new RectangleF(x, y, rong[3] - 6, hDong), StringAlignment.Far); x += rong[3];
                string ss; Color m;
                SoSanh(c, v, ck, out ss, out m);
                VeChu(g, ss, f, m, new RectangleF(x, y, rong[4] - 6, hDong), StringAlignment.Far); x += rong[4];
                VeChu(g, lk.HasValue ? N(lk.Value, le) : "", f, Chu, new RectangleF(x, y, rong[5] - 6, hDong), StringAlignment.Far); x += rong[5];
                double? pt = null;
                if (kh.HasValue && kh.Value > 0)
                {
                    if (c.SoChenhLech) pt = null;
                    else pt = (c.CachLuyKe == CachLuyKe.CuoiKy ? v : lk) / kh * 100;
                }
                VeChu(g, pt.HasValue ? N(pt.Value, 0) : "", f, pt.HasValue ? ((pt.Value >= TienDo()) == c.TangLaTot ? XanhLa : Cam) : ChuMo, new RectangleF(x, y, rong[6] - 6, hDong), StringAlignment.Far);
                using (var p = new Pen(Color.FromArgb(0x1C, 0x31, 0x4C))) g.DrawLine(p, r.X + 12, y + hDong, r.Right - 12, y + hDong);
                y += hDong;
            }
        }

        // ------------------------------------------------------------------ số liệu

        ChiTieu Ct(string ma) { return phien.Dl.TimChiTieu(ma); }
        double? V(ChiTieu c, int dv, int so) { return c == null ? null : phien.Bt.Thang(c, dv, so); }
        double? Lk(ChiTieu c, int dv, int so) { return c == null ? null : phien.Bt.LuyKe(c, dv, so); }
        double? Kh(ChiTieu c, int dv)
        {
            if (c == null) return null;
            DonVi d = phien.Dl.TimDonVi(dv);
            if (d != null && d.ChaId != 0) return null;     // khu vực: kế hoạch giao theo đội
            return phien.Bt.KeHoach(c, dv, ky.Nam);
        }

        static double? Tru(double? a, double? b) { return a.HasValue && b.HasValue ? a.Value - b.Value : (double?)null; }
        static double? Ti(double? a, double? b) { return a.HasValue && b.HasValue && b.Value > 0 ? a.Value / b.Value * 100 : (double?)null; }
        static double? Chia(double? a, double b) { return a.HasValue ? a.Value / b : (double?)null; }
        static double Max(IEnumerable<double?> x) { var l = x.Where(v => v.HasValue).Select(v => v.Value).ToList(); return l.Count == 0 ? 1 : Math.Max(1e-9, l.Max()); }

        static string N(double v, int le) { return v.ToString(le <= 0 ? "#,##0" : "#,##0." + new string('0', le), So.VN); }
        static string Dau(double v, int le) { return (v > 0 ? "+" : "") + N(v, le); }
        static string Tang(double v) { return Dau(v, 1) + "%"; }

        /// <summary>So với cùng kỳ: tỷ lệ thì chênh lệch (điểm %), còn lại tăng giảm %; màu theo chiều tốt của chỉ tiêu.</summary>
        static void SoSanh(ChiTieu c, double? a, double? b, out string chu, out Color mau)
        {
            chu = "—";
            mau = ChuMo;
            if (!a.HasValue || !b.HasValue) return;
            double ss;
            if (c.SoChenhLech) { ss = a.Value - b.Value; chu = Dau(ss, Math.Max(1, Math.Min(2, c.SoLe))); }
            else
            {
                if (b.Value <= 0) return;
                ss = a.Value / b.Value * 100 - 100;
                chu = Tang(ss);
            }
            int dg = BoTinh.DanhGia(c, a, b);
            mau = dg > 0 ? XanhLa : dg < 0 ? Do : ChuMo;
        }

        // ------------------------------------------------------------------ vẽ cơ bản

        Font F(float co, bool dam = false)
        {
            string k = co.ToString("0.0") + (dam ? "b" : "");
            Font f;
            if (!phong.TryGetValue(k, out f))
            {
                f = new Font("Segoe UI", co, dam ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
                phong[k] = f;
            }
            return f;
        }

        static void VeChu(Graphics g, string s, Font f, Color m, RectangleF r, StringAlignment ngang)
        {
            using (var b = new SolidBrush(m))
            using (var sf = new StringFormat { Alignment = ngang, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(s ?? "", f, b, r, sf);
        }

        void VeKhung(Graphics g, RectangleF r, string tieuDe)
        {
            using (var path = Bo(r, 10))
            {
                using (var b = new SolidBrush(Khung)) g.FillPath(b, path);
                using (var p = new Pen(KhungVien)) g.DrawPath(p, path);
            }
            if (!string.IsNullOrEmpty(tieuDe)) VeChu(g, tieuDe, F(18, true), Chu, new RectangleF(r.X + 18, r.Y + 8, r.Width - 36, 32), StringAlignment.Near);
        }

        static GraphicsPath Bo(RectangleF r, float ban)
        {
            var p = new GraphicsPath();
            float d = ban * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void DongTieuDe(Graphics g, float x, float y, string[] cot, float[] rong, float h)
        {
            using (var b = new SolidBrush(Color.FromArgb(0x1A, 0x33, 0x52))) g.FillRectangle(b, x, y, rong.Sum(), h);
            for (int i = 0; i < cot.Length; i++)
            {
                VeChu(g, cot[i], F(13, true), Cam, new RectangleF(x + (i == 0 ? 6 : 0), y, rong[i] - (i == 0 ? 6 : 8), h), i == 0 || i == 1 && cot.Length == 7 ? StringAlignment.Near : StringAlignment.Far);
                x += rong[i];
            }
        }

        void ChuGiai(Graphics g, float x, float y, string[] ten, Color[] mau)
        {
            for (int i = 0; i < ten.Length; i++)
            {
                using (var b = new SolidBrush(mau[i])) g.FillRectangle(b, x, y + 7, 14, 10);
                SizeF sz = g.MeasureString(ten[i], F(13));
                VeChu(g, ten[i], F(13), ChuMo, new RectangleF(x + 18, y, sz.Width + 4, 24), StringAlignment.Near);
                x += sz.Width + 36;
            }
        }

        void Truc(Graphics g, RectangleF v, double max, bool phai, Func<double, string> nhan)
        {
            for (int i = 0; i <= 4; i++)
            {
                float y = v.Bottom - v.Height * i / 4;
                if (!phai) using (var p = new Pen(Color.FromArgb(0x1F, 0x35, 0x52))) g.DrawLine(p, v.X, y, v.Right, y);
                VeChu(g, nhan(max * i / 4), F(12), ChuMo, phai ? new RectangleF(v.Right + 4, y - 10, 60, 20) : new RectangleF(v.X - 66, y - 10, 60, 20),
                    phai ? StringAlignment.Near : StringAlignment.Far);
            }
        }

        static void Cot(Graphics g, RectangleF v, float x, float w, double? gt, double max, Color m)
        {
            if (!gt.HasValue || max <= 0) return;
            float h = (float)(v.Height * Math.Max(0, gt.Value) / max);
            using (var b = new SolidBrush(m)) g.FillRectangle(b, x, v.Bottom - h, w, h);
        }

        void Duong(Graphics g, RectangleF v, double?[] gt, double max, Color m, bool netDut, bool ghiSo, int noiBat)
        {
            float bw = v.Width / gt.Length;
            PointF? truoc = null;
            using (var p = new Pen(m, 3) { DashStyle = netDut ? DashStyle.Dash : DashStyle.Solid })
                for (int i = 0; i < gt.Length; i++)
                {
                    if (!gt[i].HasValue) { truoc = null; continue; }
                    var d = new PointF(v.X + bw * (i + 0.5f), v.Bottom - (float)(v.Height * gt[i].Value / max));
                    if (truoc.HasValue) g.DrawLine(p, truoc.Value, d);
                    using (var b = new SolidBrush(m)) g.FillEllipse(b, d.X - 4, d.Y - 4, 8, 8);
                    if (ghiSo && i == noiBat) VeChu(g, N(gt[i].Value, 2) + "%", F(15, true), m, new RectangleF(d.X - 40, d.Y - 28, 80, 22), StringAlignment.Center);
                    truoc = d;
                }
        }
    }
}
