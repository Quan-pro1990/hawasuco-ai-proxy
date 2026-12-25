using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Vẽ một trang Excel đã dựng (XTrang) bằng GDI+: ô gộp, khung, nền, phông, định dạng số, căn lề.
    /// Đơn vị vẽ là point (1/72 inch); màn hình và máy in chỉ đổi tỉ lệ.
    /// </summary>
    public class VeTrangXls
    {
        public readonly TT.XTrang Trang;
        public readonly float[] X, Y;          // mép trái từng cột, mép trên từng dòng (point), chỉ số từ 1
        public readonly int SoCot, SoDong;
        readonly Dictionary<long, Rectangle> gop = new Dictionary<long, Rectangle>();   // ô đầu → vùng (cột, dòng, rộng, cao)
        readonly HashSet<long> biGop = new HashSet<long>();
        readonly Dictionary<string, Font> phong = new Dictionary<string, Font>();

        static long K(int r, int c) { return ((long)r << 20) | (uint)c; }

        public VeTrangXls(TT.XTrang t)
        {
            Trang = t;
            SoDong = t.Dong.Count == 0 ? 1 : t.Dong.Keys.Max();
            SoCot = 1;
            foreach (var row in t.Dong.Values) if (row.Count > 0) SoCot = Math.Max(SoCot, row.Keys.Max());
            foreach (string g in t.Gop)
            {
                string[] p = g.Split(':');
                int r1, c1, r2, c2;
                O(p[0], out r1, out c1);
                O(p[1], out r2, out c2);
                gop[K(r1, c1)] = new Rectangle(c1, r1, c2 - c1 + 1, r2 - r1 + 1);
                for (int r = r1; r <= r2; r++)
                    for (int c = c1; c <= c2; c++)
                        if (r != r1 || c != c1) biGop.Add(K(r, c));
                SoCot = Math.Max(SoCot, c2);
                SoDong = Math.Max(SoDong, r2);
            }
            X = new float[SoCot + 2];
            X[1] = 0;
            for (int c = 1; c <= SoCot; c++)
            {
                double w;
                if (!t.RongCot.TryGetValue(c, out w)) w = 8.43;
                X[c + 1] = X[c] + (float)((Math.Truncate(w * 7 + 5)) * 0.75);
            }
            Y = new float[SoDong + 2];
            Y[1] = 0;
            using (var bmp = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.PageUnit = GraphicsUnit.Point;
                for (int r = 1; r <= SoDong; r++)
                {
                    double h;
                    if (!t.CaoDong.TryGetValue(r, out h)) h = CaoTuDong(g, r);
                    Y[r + 1] = Y[r] + (float)h;
                }
            }
        }

        static void O(string a, out int r, out int c)
        {
            int i = 0;
            c = 0;
            while (i < a.Length && char.IsLetter(a[i])) { c = c * 26 + (char.ToUpper(a[i]) - 'A' + 1); i++; }
            r = int.Parse(a.Substring(i));
        }

        /// <summary>Dòng không đặt chiều cao: 15pt, hoặc cao hơn theo cỡ chữ / chữ xuống dòng trong ô không gộp (như Excel tự giãn).</summary>
        double CaoTuDong(Graphics g, int r)
        {
            double h = 15;
            SortedDictionary<int, TT.XO> row;
            if (!Trang.Dong.TryGetValue(r, out row)) return h;
            foreach (var kv in row)
            {
                TT.XO o = kv.Value;
                if (o.Kieu == null) continue;
                h = Math.Max(h, o.Kieu.Co * 1.3);
                if (!o.Kieu.XuongDong || o.GiaTri == null || gop.ContainsKey(K(r, kv.Key)) || biGop.Contains(K(r, kv.Key))) continue;
                string s = Chu(o);
                double w;
                if (!Trang.RongCot.TryGetValue(kv.Key, out w)) w = 8.43;
                float rong = (float)(Math.Truncate(w * 7 + 5) * 0.75) - 4;
                SizeF sz = g.MeasureString(s, Phong(o.Kieu), new SizeF(Math.Max(10, rong), 10000));
                h = Math.Max(h, sz.Height + 4);
            }
            return Math.Min(h, 400);
        }

        public float Rong { get { return X[SoCot + 1]; } }
        public float Cao { get { return Y[SoDong + 1]; } }

        Font Phong(TT.XKieu k)
        {
            string key = k.Phong + "|" + k.Co + "|" + k.Dam + k.Nghieng + k.GachChan;
            Font f;
            if (!phong.TryGetValue(key, out f))
            {
                FontStyle st = (k.Dam ? FontStyle.Bold : 0) | (k.Nghieng ? FontStyle.Italic : 0) | (k.GachChan ? FontStyle.Underline : 0);
                try { f = new Font(k.Phong ?? "Times New Roman", (float)k.Co, st, GraphicsUnit.World); }
                catch (Exception) { f = new Font(FontFamily.GenericSerif, (float)k.Co, st, GraphicsUnit.World); }
                phong[key] = f;
            }
            return f;
        }

        /// <summary>Chữ hiển thị của ô như Excel: số theo định dạng (kiểu Việt Nam), chữ giữ nguyên.</summary>
        public static string Chu(TT.XO o)
        {
            object v = o.GiaTri;
            if (v == null) return "";
            if (v is double || v is int || v is float || v is decimal || v is long)
            {
                double d = Convert.ToDouble(v);
                string f = o.Kieu == null ? null : o.Kieu.DinhDang;
                if (string.IsNullOrEmpty(f) || f == "General")
                    return Math.Abs(d - Math.Round(d)) < 1e-9 ? Math.Round(d).ToString("0", So.VN) : d.ToString("0.##########", So.VN);
                try { return d.ToString(f, So.VN); }
                catch (FormatException) { return d.ToString("#,##0.##", So.VN); }
            }
            return v.ToString();
        }

        static Color Mau(string argb, Color macDinh)
        {
            if (string.IsNullOrEmpty(argb) || argb.Length != 8) return macDinh;
            try { return Color.FromArgb(Convert.ToInt32(argb, 16)); }
            catch (Exception) { return macDinh; }
        }

        /// <summary>Vẽ các dòng [r1..r2] với gốc toạ độ tại (0, 0) = mép trên trái dòng r1; đơn vị point.</summary>
        public void Ve(Graphics g, int r1, int r2)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float y0 = Y[r1];
            var vien = new List<RectangleF>();
            // nền và chữ
            for (int r = r1; r <= r2; r++)
            {
                SortedDictionary<int, TT.XO> row;
                if (!Trang.Dong.TryGetValue(r, out row)) continue;
                foreach (var kv in row)
                {
                    int c = kv.Key;
                    if (biGop.Contains(K(r, c))) continue;
                    TT.XO o = kv.Value;
                    TT.XKieu k = o.Kieu ?? new TT.XKieu();
                    Rectangle vung;
                    int rr2 = r, cc2 = c;
                    if (gop.TryGetValue(K(r, c), out vung)) { rr2 = Math.Min(r2, vung.Bottom - 1); cc2 = vung.Right - 1; }
                    var o1 = new RectangleF(X[c], Y[r] - y0, X[cc2 + 1] - X[c], Y[rr2 + 1] - Y[r]);
                    if (!string.IsNullOrEmpty(k.Nen))
                        using (var b = new SolidBrush(Mau(k.Nen, Color.White))) g.FillRectangle(b, o1);
                    if (k.Khung) vien.Add(o1);
                    string s = Chu(o);
                    if (s.Length == 0) continue;
                    bool so = o.GiaTri is double || o.GiaTri is int;
                    var sf = new StringFormat();
                    sf.Alignment = k.Ngang == "center" ? StringAlignment.Center : k.Ngang == "right" ? StringAlignment.Far : k.Ngang == "left" ? StringAlignment.Near : (so ? StringAlignment.Far : StringAlignment.Near);
                    sf.LineAlignment = k.Doc == "top" ? StringAlignment.Near : k.Doc == "bottom" ? StringAlignment.Far : StringAlignment.Center;
                    RectangleF chuO = RectangleF.Inflate(o1, -2.5f, -1);
                    if (k.Le > 0 && sf.Alignment == StringAlignment.Near) { chuO.X += k.Le * 6; chuO.Width -= k.Le * 6; }
                    if (!k.XuongDong)
                    {
                        sf.FormatFlags = StringFormatFlags.NoWrap;
                        // chữ tràn sang các ô trống bên phải như Excel
                        if (sf.Alignment == StringAlignment.Near && !gop.ContainsKey(K(r, c)))
                        {
                            int cn = c + 1;
                            while (cn <= SoCot && !CoChu(row, r, cn)) cn++;
                            chuO.Width = X[cn] - chuO.X - 2;
                        }
                        else sf.Trimming = StringTrimming.None;
                    }
                    using (var b = new SolidBrush(Mau(k.Mau, Color.Black)))
                        g.DrawString(s, Phong(k), b, chuO, sf);
                    sf.Dispose();
                }
            }
            using (var p = new Pen(Color.Black, 0.5f))
                foreach (RectangleF v in vien) g.DrawRectangle(p, v.X, v.Y, v.Width, v.Height);
        }

        bool CoChu(SortedDictionary<int, TT.XO> row, int r, int c)
        {
            if (biGop.Contains(K(r, c)) || gop.ContainsKey(K(r, c))) return true;
            TT.XO o;
            return row.TryGetValue(c, out o) && o.GiaTri != null && o.GiaTri.ToString().Length > 0;
        }
    }

    /// <summary>Một file báo cáo để xem trước: tên file và sổ Excel đã dựng.</summary>
    public class FileXemTruoc
    {
        public string Ten;
        public TT.XSo So;
        public FileXemTruoc(string ten, TT.XSo so) { Ten = ten; So = so; }
    }

    /// <summary>
    /// Cửa sổ xem trước báo cáo: xem từng file / từng trang như khi mở trong Excel, phóng to thu nhỏ,
    /// xem trang in (A4 ngang), in, hoặc xuất Excel.
    /// </summary>
    public class XemTruocForm : Form
    {
        readonly List<FileXemTruoc> files;

        readonly ComboBox cboFile, cboTrang, cboZoom;
        readonly Panel khung;
        readonly ManHinh man;
        VeTrangXls dangXem;
        float zoom = 1f;

        class ManHinh : Control
        {
            public XemTruocForm Cha;
            public ManHinh() { DoubleBuffered = true; BackColor = Color.White; }
            protected override void OnPaint(PaintEventArgs e)
            {
                if (Cha.dangXem == null) return;
                Graphics g = e.Graphics;
                g.Clear(Color.White);
                float tl = Cha.zoom * g.DpiX / 72f;
                g.TranslateTransform(12, 12);
                g.ScaleTransform(tl, tl);
                Cha.dangXem.Ve(g, 1, Cha.dangXem.SoDong);
            }
        }

        public static void Hien(IWin32Window owner, string tieuDe, List<FileXemTruoc> files, Action xuat)
        {
            if (files == null || files.Count == 0) return;
            var f = new XemTruocForm(tieuDe, files, xuat);
            f.Show(owner);
        }

        XemTruocForm(string tieuDe, List<FileXemTruoc> files, Action xuat)
        {
            this.files = files;

            Text = "Xem trước - " + tieuDe;
            Font = Ui.Base;
            BackColor = Ui.Background;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(Ui.S(1280), Ui.S(820));
            WindowState = FormWindowState.Maximized;
            KeyPreview = true;
            Icon = Ui.AppIcon();

            var thanh = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(10, 8, 10, 8), BackColor = Ui.Surface, WrapContents = true };
            cboFile = Ui.MakeCombo(360);
            foreach (FileXemTruoc x in files) cboFile.Items.Add(x.Ten);
            cboTrang = Ui.MakeCombo(220);
            cboZoom = Ui.MakeCombo(110);
            foreach (string z in new[] { "50%", "75%", "100%", "125%", "150%", "Vừa khung" }) cboZoom.Items.Add(z);
            var bTrangIn = Ui.MakeButton("Xem trang in…", false);
            var bIn = Ui.MakeButton("In…", false);
            var bXuat = Ui.MakeButton(files.Count > 1 ? "Xuất cả bộ Excel…" : "Xuất Excel…", true);
            var bDong = Ui.MakeButton("Đóng", false);
            var lFile = Ui.MakeLabel(files.Count > 1 ? "Báo cáo (" + files.Count + " file):" : "Báo cáo:", Ui.Base, Ui.Muted);
            var lTrang = Ui.MakeLabel("Trang:", Ui.Base, Ui.Muted);
            var lZoom = Ui.MakeLabel("Thu phóng:", Ui.Base, Ui.Muted);
            foreach (Control c in new Control[] { lFile, cboFile, lTrang, cboTrang, lZoom, cboZoom, bTrangIn, bIn, bXuat, bDong })
            {
                c.Margin = Ui.Pad(0, c is Label ? 9 : 4, 8, 0);
                thanh.Controls.Add(c);
            }
            khung = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(0xE5, 0xE8, 0xEC) };
            man = new ManHinh { Cha = this, Location = new Point(Ui.S(16), Ui.S(16)) };
            khung.Controls.Add(man);
            Controls.Add(khung);
            Controls.Add(thanh);

            cboFile.SelectedIndexChanged += (s, e) => NapTrang();
            cboTrang.SelectedIndexChanged += (s, e) => ChonTrang();
            cboZoom.SelectedIndexChanged += (s, e) => DoiZoom();
            bTrangIn.Click += (s, e) => XemTrangIn();
            bIn.Click += (s, e) => In();
            bXuat.Click += (s, e) => { if (xuat != null) xuat(); };
            bDong.Click += (s, e) => Close();
            khung.Resize += (s, e) => { if (cboZoom.SelectedIndex == 5) DoiZoom(); };
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
                else if (e.Control && e.KeyCode == Keys.P) In();
                else return;
                e.Handled = true;
            };
            cboZoom.SelectedIndex = 5;
            cboFile.SelectedIndex = 0;
        }

        void NapTrang()
        {
            cboTrang.Items.Clear();
            FileXemTruoc f = files[Math.Max(0, cboFile.SelectedIndex)];
            foreach (TT.XTrang t in f.So.Trang) cboTrang.Items.Add(t.Ten);
            cboTrang.Enabled = f.So.Trang.Count > 1;
            if (cboTrang.Items.Count > 0) cboTrang.SelectedIndex = 0;
        }

        void ChonTrang()
        {
            FileXemTruoc f = files[Math.Max(0, cboFile.SelectedIndex)];
            int i = cboTrang.SelectedIndex;
            dangXem = i >= 0 && i < f.So.Trang.Count ? new VeTrangXls(f.So.Trang[i]) : null;
            DoiZoom();
        }

        void DoiZoom()
        {
            if (dangXem == null) return;
            float dpi;
            using (Graphics g = man.CreateGraphics()) dpi = g.DpiX;
            if (cboZoom.SelectedIndex == 5)
                zoom = Math.Max(0.3f, Math.Min(1.6f, (khung.ClientSize.Width - Ui.S(60)) / (dangXem.Rong * dpi / 72f)));
            else zoom = new[] { 0.5f, 0.75f, 1f, 1.25f, 1.5f }[Math.Max(0, cboZoom.SelectedIndex)];
            float tl = zoom * dpi / 72f;
            man.Size = new Size((int)(dangXem.Rong * tl) + 24, (int)(dangXem.Cao * tl) + 24);
            man.Invalidate();
        }

        // ------------------------------------------------------------------ in

        /// <summary>Tài liệu in cả bộ (mọi file, mọi trang Excel): A4 ngang, vừa chiều rộng, lặp dòng tiêu đề cột.</summary>
        PrintDocument TaoTaiLieu()
        {
            var doc = new PrintDocument { DocumentName = Text };
            doc.DefaultPageSettings.Landscape = true;
            doc.DefaultPageSettings.Margins = new Margins(40, 40, 45, 45);
            foreach (PaperSize ps in doc.PrinterSettings.PaperSizes)
                if (ps.Kind == PaperKind.A4) { doc.DefaultPageSettings.PaperSize = ps; break; }
            var ds = files.SelectMany(f => f.So.Trang).ToList();
            int iTrang = 0, dong = 1, soTrangIn = 0;
            VeTrangXls ve = null;
            doc.BeginPrint += (s, e) => { iTrang = 0; dong = 1; ve = null; soTrangIn = 0; };
            doc.PrintPage += (s, e) =>
            {
                if (ve == null) { ve = new VeTrangXls(ds[iTrang]); dong = 1; }
                Graphics g = e.Graphics;
                g.PageUnit = GraphicsUnit.Point;
                RectangleF le = e.MarginBounds;     // 1/100 inch
                float rong = le.Width * 0.72f, cao = le.Height * 0.72f;
                float tl = Math.Min(1f, rong / ve.Rong);
                var st = g.Save();
                g.TranslateTransform(le.X * 0.72f, le.Y * 0.72f);
                g.ScaleTransform(tl, tl);
                float y = 0, conCao = cao / tl;
                int lapTu = ve.Trang.LapTu, lapDen = ve.Trang.LapDen;
                if (dong > 1 && lapTu > 0 && lapDen >= lapTu && dong > lapDen)
                {
                    ve.Ve(g, lapTu, lapDen);
                    y = ve.Y[lapDen + 1] - ve.Y[lapTu];
                    g.TranslateTransform(0, y);
                }
                int den = dong;
                while (den <= ve.SoDong && y + ve.Y[den + 1] - ve.Y[dong] <= conCao) den++;
                den = Math.Max(dong, den - 1);
                ve.Ve(g, dong, den);
                g.Restore(st);
                soTrangIn++;
                using (var f = new Font("Times New Roman", 8, GraphicsUnit.Point))
                    g.DrawString(ds[iTrang].Ten + " - trang " + soTrangIn, f, Brushes.Gray, le.X * 0.72f, (le.Bottom + 8) * 0.72f);
                dong = den + 1;
                if (dong > ve.SoDong) { iTrang++; ve = null; }
                e.HasMorePages = iTrang < ds.Count;
            };
            return doc;
        }

        void XemTrangIn()
        {
            try
            {
                using (var dlg = new PrintPreviewDialog { Document = TaoTaiLieu(), WindowState = FormWindowState.Maximized, UseAntiAlias = true })
                    dlg.ShowDialog(this);
            }
            catch (Exception ex) { Ui.Error(this, "Không xem được trang in (máy chưa cài máy in?):\n" + ex.Message); }
        }

        void In()
        {
            try
            {
                PrintDocument doc = TaoTaiLieu();
                using (var dlg = new PrintDialog { Document = doc, UseEXDialog = true })
                    if (dlg.ShowDialog(this) == DialogResult.OK) doc.Print();
            }
            catch (Exception ex) { Ui.Error(this, "Không in được:\n" + ex.Message); }
        }

        /// <summary>Ảnh PNG của trang Excel [t] (để kiểm tra).</summary>
        public static void LuuAnh(TT.XTrang t, string path, float tiLe)
        {
            var v = new VeTrangXls(t);
            using (var bmp = new Bitmap((int)(v.Rong * tiLe) + 20, (int)(v.Cao * tiLe) + 20))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    g.TranslateTransform(10, 10);
                    g.ScaleTransform(tiLe, tiLe);
                    v.Ve(g, 1, v.SoDong);
                }
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}
