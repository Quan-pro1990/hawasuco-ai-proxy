using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    public enum KieuDuong { Duong, Cot, ThanhNgang }

    /// <summary>Một dãy số của biểu đồ (null = tháng chưa có số, đường bị ngắt).</summary>
    public class DaySo
    {
        public string Ten = "";
        public Color Mau;
        public double?[] GiaTri = new double?[0];
        public KieuDuong Kieu = KieuDuong.Duong;
        public bool NetDut;
        public float Day = 2f;
        public bool HienSo;                 // ghi số trên cột / cuối thanh
        public Color[] MauTungDiem;         // thanh ngang: màu riêng từng thanh
    }

    /// <summary>
    /// Biểu đồ tự vẽ bằng GDI+ (đường, cột nhóm, thanh ngang) — không cần thư viện ngoài, in / lưu ảnh được.
    /// </summary>
    public class BieuDo : Control
    {
        static readonly Font FTieuDe = new Font("Segoe UI Semibold", 12f);
        static readonly Font FChu = new Font("Segoe UI", 9f);
        static readonly Font FSo = new Font("Segoe UI", 8.25f);
        static readonly Color MauTruc = Color.FromArgb(0xC9, 0xCF, 0xD6);
        static readonly Color MauLuoi = Color.FromArgb(0xEB, 0xEE, 0xF1);

        public string TieuDe = "";
        public string[] Nhan = new string[0];
        public readonly List<DaySo> Day = new List<DaySo>();
        public double? DuongMoc;            // đường tham chiếu ngang (vd tiến độ kế hoạch)
        public string TenMoc = "";
        public Color MauMoc = Color.FromArgb(0xD9, 0x7A, 0x1E);
        public string DinhDangSo = "#,##0.##";
        public string HauTo = "";           // vd "%"
        public string ThongBaoTrong = "Chưa có số liệu";

        public BieuDo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        public void Xoa()
        {
            Day.Clear();
            Nhan = new string[0];
            DuongMoc = null;
            TenMoc = "";
            HauTo = "";
            TieuDe = "";
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Ve(e.Graphics, ClientRectangle);
        }

        public void LuuAnh(string path)
        {
            using (var bmp = new Bitmap(Math.Max(Width, Ui.S(900)), Math.Max(Height, Ui.S(500))))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    Ve(g, new Rectangle(0, 0, bmp.Width, bmp.Height));
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        string So(double v) { return v.ToString(DinhDangSo, BaoCaoSXKD.So.VN) + HauTo; }

        /// <summary>Bước chia trục "đẹp" (1, 2, 2,5, 5 × 10^n).</summary>
        static double Buoc(double khoang, int soVach)
        {
            if (khoang <= 0) return 1;
            double tho = khoang / soVach;
            double mu = Math.Pow(10, Math.Floor(Math.Log10(tho)));
            foreach (double h in new[] { 1, 2, 2.5, 5, 10 }) if (h * mu >= tho) return h * mu;
            return 10 * mu;
        }

        public void Ve(Graphics g, Rectangle r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);
            int pad = Ui.S(14);
            float y = r.Top + pad;
            using (var b = new SolidBrush(Ui.Text)) g.DrawString(TieuDe, FTieuDe, b, r.Left + pad, y);
            y += FTieuDe.GetHeight(g) + Ui.S(6);

            // chú thích
            float x = r.Left + pad;
            bool ngang = Day.Any(d => d.Kieu == KieuDuong.ThanhNgang);
            if (!ngang)
            {
                foreach (DaySo d in Day)
                {
                    SizeF sz = g.MeasureString(d.Ten, FChu);
                    using (var p = new Pen(d.Mau, d.Kieu == KieuDuong.Cot ? Ui.S(8) : d.Day) { DashStyle = d.NetDut ? DashStyle.Dash : DashStyle.Solid })
                        g.DrawLine(p, x, y + sz.Height / 2, x + Ui.S(22), y + sz.Height / 2);
                    using (var b = new SolidBrush(Ui.Text)) g.DrawString(d.Ten, FChu, b, x + Ui.S(28), y);
                    x += Ui.S(28) + sz.Width + Ui.S(18);
                }
                if (DuongMoc.HasValue && TenMoc.Length > 0)
                {
                    using (var p = new Pen(MauMoc, 2) { DashStyle = DashStyle.Dash })
                        g.DrawLine(p, x, y + Ui.S(8), x + Ui.S(22), y + Ui.S(8));
                    using (var b = new SolidBrush(Ui.Text)) g.DrawString(TenMoc, FChu, b, x + Ui.S(28), y);
                }
                y += Ui.S(24);
            }

            var tatCa = Day.SelectMany(d => d.GiaTri).Where(v => v.HasValue).Select(v => v.Value).ToList();
            if (DuongMoc.HasValue) tatCa.Add(DuongMoc.Value);
            if (tatCa.Count == 0 || Nhan.Length == 0)
            {
                using (var b = new SolidBrush(Ui.Muted)) g.DrawString(ThongBaoTrong, FChu, b, r.Left + pad, y + Ui.S(10));
                return;
            }
            if (ngang) { VeNgang(g, new RectangleF(r.Left + pad, y, r.Width - 2 * pad, r.Bottom - pad - y), tatCa); return; }

            bool coCot = Day.Any(d => d.Kieu == KieuDuong.Cot);
            double min = Math.Min(0, tatCa.Min()), max = tatCa.Max();
            if (!coCot && tatCa.Min() > 0)
            {
                // đường: không bắt đầu từ 0 khi số dao động hẹp (tỷ lệ, giá)
                double lo = tatCa.Min(), hi = max;
                if (lo > (hi - lo) * 1.5) min = lo - (hi - lo) * 0.25;
            }
            if (max <= min) max = min + 1;
            double buoc = Buoc(max - min, 5);
            min = Math.Floor(min / buoc) * buoc;
            max = Math.Ceiling(max / buoc) * buoc;
            if (max <= min) max = min + buoc;

            // khung vẽ
            float rongNhan = 0;
            for (double v = min; v <= max + buoc / 2; v += buoc) rongNhan = Math.Max(rongNhan, g.MeasureString(So(v), FChu).Width);
            var khung = new RectangleF(r.Left + pad + rongNhan + Ui.S(6), y + Ui.S(6), 0, 0);
            khung.Width = r.Right - pad - khung.Left;
            khung.Height = r.Bottom - pad - Ui.S(22) - khung.Top;
            if (khung.Width < 50 || khung.Height < 40) return;
            Func<double, float> Y = v => (float)(khung.Bottom - (v - min) / (max - min) * khung.Height);
            int n = Nhan.Length;
            float o = khung.Width / n;
            Func<int, float> X = i => khung.Left + o * (i + 0.5f);

            using (var pl = new Pen(MauLuoi))
            using (var bc = new SolidBrush(Ui.Muted))
            {
                var fmtPhai = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
                for (double v = min; v <= max + buoc / 2; v += buoc)
                {
                    float yy = Y(v);
                    g.DrawLine(pl, khung.Left, yy, khung.Right, yy);
                    g.DrawString(So(v), FChu, bc, khung.Left - Ui.S(6), yy, fmtPhai);
                }
                var fmtGiua = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
                for (int i = 0; i < n; i++)
                    g.DrawString(Nhan[i], FChu, bc, new RectangleF(X(i) - o / 2, khung.Bottom + Ui.S(4), o, Ui.S(18)), fmtGiua);
            }
            using (var pt = new Pen(MauTruc)) g.DrawLine(pt, khung.Left, Y(Math.Max(min, 0)), khung.Right, Y(Math.Max(min, 0)));

            // cột nhóm
            var cot = Day.Where(d => d.Kieu == KieuDuong.Cot).ToList();
            if (cot.Count > 0)
            {
                float nhom = o * 0.7f, rong = nhom / cot.Count;
                for (int j = 0; j < cot.Count; j++)
                    for (int i = 0; i < n && i < cot[j].GiaTri.Length; i++)
                    {
                        double? v = cot[j].GiaTri[i];
                        if (!v.HasValue) continue;
                        float x0 = X(i) - nhom / 2 + j * rong, y0 = Y(Math.Max(v.Value, Math.Max(min, 0))), y1 = Y(Math.Min(v.Value, Math.Max(min, 0)));
                        using (var b = new SolidBrush(cot[j].Mau)) g.FillRectangle(b, x0 + 1, y0, rong - 2, Math.Max(1, y1 - y0));
                        if (cot[j].HienSo)
                            using (var b = new SolidBrush(Ui.Text))
                                g.DrawString(So(v.Value), FSo, b, new RectangleF(x0 - 20, y0 - Ui.S(16), rong + 40, Ui.S(16)), new StringFormat { Alignment = StringAlignment.Center });
                    }
            }

            if (DuongMoc.HasValue)
                using (var p = new Pen(MauMoc, 2) { DashStyle = DashStyle.Dash }) g.DrawLine(p, khung.Left, Y(DuongMoc.Value), khung.Right, Y(DuongMoc.Value));

            // đường
            foreach (DaySo d in Day.Where(d => d.Kieu == KieuDuong.Duong))
            {
                using (var p = new Pen(d.Mau, d.Day) { DashStyle = d.NetDut ? DashStyle.Dash : DashStyle.Solid, LineJoin = LineJoin.Round })
                using (var b = new SolidBrush(d.Mau))
                {
                    PointF? truoc = null;
                    for (int i = 0; i < n && i < d.GiaTri.Length; i++)
                    {
                        if (!d.GiaTri[i].HasValue) { truoc = null; continue; }
                        var pt = new PointF(X(i), Y(d.GiaTri[i].Value));
                        if (truoc.HasValue) g.DrawLine(p, truoc.Value, pt);
                        if (!d.NetDut)
                        {
                            float rr = d.Day + 2;
                            g.FillEllipse(b, pt.X - rr, pt.Y - rr, 2 * rr, 2 * rr);
                        }
                        truoc = pt;
                    }
                    // số ở điểm cuối của đường chính
                    if (d.HienSo)
                    {
                        int cuoi = Array.FindLastIndex(d.GiaTri, v => v.HasValue);
                        if (cuoi >= 0)
                            using (var bt = new SolidBrush(d.Mau))
                                g.DrawString(So(d.GiaTri[cuoi].Value), FSo, bt, X(cuoi) - Ui.S(10), Y(d.GiaTri[cuoi].Value) - Ui.S(20));
                    }
                }
            }
        }

        void VeNgang(Graphics g, RectangleF r, List<double> tatCa)
        {
            DaySo d = Day.First(x => x.Kieu == KieuDuong.ThanhNgang);
            int n = Nhan.Length;
            float rongNhan = Math.Min(r.Width * 0.42f, Nhan.Select(s => g.MeasureString(s, FChu).Width).DefaultIfEmpty(0).Max() + Ui.S(10));
            double max = Math.Max(tatCa.Max() * 1.12, 1);
            var khung = new RectangleF(r.Left + rongNhan, r.Top + Ui.S(4), r.Width - rongNhan - Ui.S(10), r.Height - Ui.S(26));
            float o = Math.Min(khung.Height / n, Ui.S(34));
            Func<double, float> X = v => (float)(khung.Left + v / max * khung.Width);
            using (var bc = new SolidBrush(Ui.Text))
            using (var bm = new SolidBrush(Ui.Muted))
            {
                var fmt = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                for (int i = 0; i < n; i++)
                {
                    float yy = khung.Top + o * i;
                    g.DrawString(Nhan[i], FChu, bc, new RectangleF(r.Left, yy, rongNhan - Ui.S(8), o), fmt);
                    double? v = i < d.GiaTri.Length ? d.GiaTri[i] : null;
                    if (!v.HasValue) continue;
                    Color m = d.MauTungDiem != null && i < d.MauTungDiem.Length ? d.MauTungDiem[i] : d.Mau;
                    using (var b = new SolidBrush(m)) g.FillRectangle(b, khung.Left, yy + o * 0.18f, Math.Max(1, X(Math.Max(0, v.Value)) - khung.Left), o * 0.64f);
                    g.DrawString(So(v.Value), FSo, bc, X(Math.Max(0, v.Value)) + Ui.S(4), yy + o / 2 - FSo.GetHeight(g) / 2);
                }
                using (var pt = new Pen(MauTruc)) g.DrawLine(pt, khung.Left, khung.Top, khung.Left, khung.Top + o * n);
                if (DuongMoc.HasValue)
                {
                    float xm = X(DuongMoc.Value);
                    using (var p = new Pen(MauMoc, 2) { DashStyle = DashStyle.Dash }) g.DrawLine(p, xm, khung.Top - Ui.S(2), xm, khung.Top + o * n);
                    using (var b = new SolidBrush(MauMoc)) g.DrawString(TenMoc, FSo, b, xm + Ui.S(4), khung.Top + o * n + Ui.S(2));
                }
            }
        }
    }
}
