using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TaiNhanh
{
    static class Ui
    {
        public static readonly Font Chu = new Font("Segoe UI", 9f);
        public static readonly Icon BieuTuong = DocIcon();
        public static readonly Color Xanh = Color.FromArgb(30, 110, 210), Luc = Color.FromArgb(40, 150, 80), Do = Color.FromArgb(200, 60, 50), Xam = Color.FromArgb(150, 150, 150);
        static readonly float tiLe = DocTiLe();

        static float DocTiLe() { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f; }
        static Icon DocIcon() { using (Stream s = typeof(Ui).Assembly.GetManifestResourceStream("TaiNhanh.app.ico")) return new Icon(s); }
        public static int Co(int px) { return (int)Math.Round(px * tiLe); }

        public static void Chep(string s)
        {
            try { Clipboard.SetText(s); } catch (ExternalException) { /* phần mềm khác đang giữ bộ nhớ tạm */ }
        }
    }

    class DanhSachMuot : ListView { public DanhSachMuot() { DoubleBuffered = true; } }

    /// <summary>Thanh vẽ từng đoạn đã tải của tệp, như bản đồ kết nối của IDM.</summary>
    class BanDoDoan : Control
    {
        public MucTai Muc;
        public BanDoDoan() { DoubleBuffered = true; ResizeRedraw = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Color.White);
            MucTai m = Muc;
            if (m != null)
            {
                if (m.TrangThai == TrangThai.Xong) using (var b = new SolidBrush(Ui.Luc)) e.Graphics.FillRectangle(b, ClientRectangle);
                else if (m.LaHls || m.TongCong <= 0) { if (m.TiLe > 0) using (var b = new SolidBrush(Ui.Xanh)) e.Graphics.FillRectangle(b, 0, 0, (float)(Width * m.TiLe), Height); }
                else
                    lock (m.Khoa)
                        using (var b = new SolidBrush(Ui.Xanh))
                            foreach (DoanTai d in m.Doan)
                            {
                                float x = (float)((double)d.Dau / m.TongCong * Width), w = (float)((double)(d.ViTri - d.Dau) / m.TongCong * Width);
                                e.Graphics.FillRectangle(b, x, 0, w, Height);
                                if (d.Dau > 0) e.Graphics.DrawLine(Pens.DarkGray, x, 0, x, Height);
                            }
            }
            e.Graphics.DrawRectangle(Pens.Silver, 0, 0, Width - 1, Height - 1);
        }
    }

    class MainForm : Form
    {
        readonly QuanLyTai ql = new QuanLyTai();
        readonly DanhSachMuot ds = new DanhSachMuot { View = View.Details, FullRowSelect = true, HideSelection = false, Dock = DockStyle.Fill, OwnerDraw = true, BorderStyle = BorderStyle.None };
        readonly TreeView nhom = new TreeView { Dock = DockStyle.Fill, HideSelection = false, ShowLines = false, ShowRootLines = false, FullRowSelect = true, BorderStyle = BorderStyle.None };
        readonly BanDoDoan banDo = new BanDoDoan { Dock = DockStyle.Fill };
        readonly Label chiTiet = new Label { Dock = DockStyle.Top, AutoEllipsis = true };
        readonly ToolStripStatusLabel tong = new ToolStripStatusLabel();
        readonly NotifyIcon khay = new NotifyIcon();
        readonly Timer dongHo = new Timer { Interval = 500 };
        readonly Dictionary<MucTai, ListViewItem> dong = new Dictionary<MucTai, ListViewItem>();
        readonly ToolStrip thanh = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(6, 4, 6, 4) };
        bool choHien, thoatHan, nhacAn;
        string clipTruoc;
        MucTai mucBao;

        [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h);
        [DllImport("user32.dll")] static extern bool RemoveClipboardFormatListener(IntPtr h);

        public MainForm(bool chayNgam)
        {
            choHien = !chayNgam;
            Text = "TaiNhanh – Tải tệp nhanh";
            Font = Ui.Chu;
            Icon = Ui.BieuTuong;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Ui.Co(980), Ui.Co(560));
            MinimumSize = new Size(Ui.Co(640), Ui.Co(380));

            NutThanh("＋ Thêm link", () => MoHopThoaiTai(null));
            thanh.Items.Add(new ToolStripSeparator());
            NutThanh("▶ Tiếp tục", () => MoiMuc(ql.TiepTuc));
            NutThanh("❚❚ Tạm dừng", () => MoiMuc(ql.TamDung));
            NutThanh("✕ Xoá", XoaChon);
            thanh.Items.Add(new ToolStripSeparator());
            NutThanh("Tạm dừng tất cả", () => { foreach (MucTai m in ql.DanhSach.ToList()) ql.TamDung(m); });
            NutThanh("Mở thư mục", MoThuMuc);
            NutThanh("Cài đặt", MoCaiDat).Alignment = ToolStripItemAlignment.Right;
            NutThanh("Gắn vào trình duyệt", () => new TienIchForm().Show()).Alignment = ToolStripItemAlignment.Right;

            string[] cot = { "Tên tệp", "Dung lượng", "Tiến độ", "Tốc độ", "Còn lại", "Trạng thái", "Ngày thêm" };
            int[] rong = { 260, 90, 120, 85, 100, 150, 110 };
            for (int i = 0; i < cot.Length; i++) ds.Columns.Add(cot[i], Ui.Co(rong[i]));
            ds.SmallImageList = new ImageList { ImageSize = new Size(1, Ui.Co(26)) }; // tăng chiều cao dòng
            ds.DrawColumnHeader += (s, e) => e.DrawDefault = true;
            ds.DrawSubItem += VeO;
            ds.SelectedIndexChanged += (s, e) => VeChiTiet();
            ds.DoubleClick += (s, e) => MoTep();
            ds.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete) XoaChon();
                else if (e.KeyCode == Keys.Enter) MoTep();
                else if (e.KeyCode == Keys.A && e.Control) foreach (ListViewItem i in ds.Items) i.Selected = true;
            };
            var mn = new ContextMenuStrip();
            MucMenu(mn, "Mở tệp", MoTep);
            MucMenu(mn, "Mở thư mục chứa tệp", MoThuMuc);
            mn.Items.Add(new ToolStripSeparator());
            MucMenu(mn, "Tiếp tục", () => MoiMuc(ql.TiepTuc));
            MucMenu(mn, "Tạm dừng", () => MoiMuc(ql.TamDung));
            MucMenu(mn, "Tải lại từ đầu", () => MoiMuc(ql.TaiLai));
            mn.Items.Add(new ToolStripSeparator());
            MucMenu(mn, "Chép link", () => { var c = Chon(); if (c.Count > 0) Ui.Chep(string.Join("\r\n", c.Select(m => m.Url))); });
            MucMenu(mn, "Xoá…", XoaChon);
            ds.ContextMenuStrip = mn;

            nhom.ItemHeight = Ui.Co(26);
            nhom.Nodes.Add("Tất cả");
            nhom.Nodes.Add("Chưa xong");
            nhom.Nodes.Add("Đã xong");
            foreach (string t in LoaiTep.Ten) nhom.Nodes.Add(t);
            nhom.AfterSelect += (s, e) => NapDanhSach();

            var duoi = new Panel { Dock = DockStyle.Bottom, Height = Ui.Co(64), Padding = new Padding(Ui.Co(8)), BackColor = SystemColors.Control };
            chiTiet.Height = Ui.Co(24);
            duoi.Controls.Add(banDo);
            duoi.Controls.Add(chiTiet);
            var chia = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1, Size = ClientSize };
            chia.SplitterDistance = Ui.Co(150);
            chia.Panel1.BackColor = Color.White;
            chia.Panel1.Controls.Add(nhom);
            chia.Panel2.Controls.Add(ds);
            chia.Panel2.Controls.Add(duoi);
            var tt = new StatusStrip();
            tt.Items.Add(tong);
            Controls.Add(chia);
            Controls.Add(thanh);
            Controls.Add(tt);

            khay.Icon = Ui.BieuTuong;
            khay.Text = "TaiNhanh";
            var mk = new ContextMenuStrip();
            MucMenu(mk, "Mở TaiNhanh", HienLen);
            MucMenu(mk, "Thêm link…", () => MoHopThoaiTai(null));
            var batMuc = new ToolStripMenuItem("Tự động bắt link từ trình duyệt") { CheckOnClick = true };
            batMuc.Click += (s, e) => { ql.CaiDat.BatTrinhDuyet = batMuc.Checked; Kho.GhiCaiDat(ql.CaiDat); };
            mk.Items.Add(batMuc);
            mk.Opening += (s, e) => batMuc.Checked = ql.CaiDat.BatTrinhDuyet;
            MucMenu(mk, "Cài đặt…", MoCaiDat);
            mk.Items.Add(new ToolStripSeparator());
            MucMenu(mk, "Thoát", Thoat);
            khay.ContextMenuStrip = mk;
            khay.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) HienLen(); };
            khay.BalloonTipClicked += (s, e) => { if (mucBao != null) MoTrongThuMuc(mucBao); else HienLen(); };
            khay.Visible = true;

            ql.KetThuc += m =>
            {
                if (!ql.CaiDat.ThongBaoXong) return;
                mucBao = m;
                bool xong = m.TrangThai == TrangThai.Xong;
                khay.ShowBalloonTip(5000, xong ? "Tải xong" : "Tải lỗi", m.TenTep + (xong ? "" : "\n" + m.Loi), xong ? ToolTipIcon.Info : ToolTipIcon.Warning);
            };

            IntPtr h = Handle; // tạo cửa sổ ngay cả khi chạy ngầm để nhận tin từ trình duyệt
            new KenhNoiBo(NhanTin);
            if (HeThong.LaWindows) AddClipboardFormatListener(h);
            nhom.SelectedNode = nhom.Nodes[0];
            NapDanhSach();
            dongHo.Tick += (s, e) => { ql.Nhip(); if (Visible) CapNhat(); };
            dongHo.Start();
        }

        ToolStripItem NutThanh(string chu, Action viec)
        {
            var b = new ToolStripButton(chu) { DisplayStyle = ToolStripItemDisplayStyle.Text, Padding = new Padding(6, 4, 6, 4) };
            b.Click += (s, e) => { viec(); CapNhat(); };
            thanh.Items.Add(b);
            return b;
        }

        void MucMenu(ContextMenuStrip m, string chu, Action viec) { m.Items.Add(chu, null, (s, e) => { viec(); CapNhat(); }); }

        // ---------- Cửa sổ và khay ----------

        protected override void SetVisibleCore(bool v)
        {
            if (!choHien) v = false;
            base.SetVisibleCore(v);
        }

        public void HienLen()
        {
            choHien = true;
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            NapDanhSach();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!thoatHan && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                if (!nhacAn) { nhacAn = true; mucBao = null; khay.ShowBalloonTip(3000, "TaiNhanh vẫn đang chạy", "Phần mềm nằm ở khay hệ thống để tiếp tục bắt link và tải.", ToolTipIcon.Info); }
                return;
            }
            dongHo.Stop();
            ql.DungHet();
            if (HeThong.LaWindows) RemoveClipboardFormatListener(Handle);
            khay.Visible = false;
            base.OnFormClosing(e);
        }

        void Thoat()
        {
            thoatHan = true;
            Close();
            Application.Exit();
        }

        // ---------- Nhận link ----------

        /// <summary>Gọi từ luồng kênh nội bộ. Trả lời ngay, việc hiện hộp thoại làm sau.</summary>
        string NhanTin(string tin)
        {
            var o = Kho.Json().DeserializeObject(tin) as Dictionary<string, object>;
            string loai = o == null ? null : Chuoi(o, "loai");
            switch (loai)
            {
                case "mo": BeginInvoke(new Action(HienLen)); break;
                case "huongdan": BeginInvoke(new Action(() => { HienLen(); new TienIchForm().Show(); })); break;
                case "thoat": BeginInvoke(new Action(Thoat)); return "{\"ok\":true,\"pid\":" + Process.GetCurrentProcess().Id + "}";
                case "tai":
                    YeuCau y = DocYeuCau(o, o);
                    if (y == null) return "{\"ok\":false,\"loi\":\"Link không hợp lệ\"}";
                    BeginInvoke(new Action(() => NhanLink(y)));
                    break;
                case "nhieu":
                    object l; o.TryGetValue("links", out l);
                    var ds2 = ((l as object[]) ?? new object[0]).OfType<Dictionary<string, object>>().Select(x => DocYeuCau(x, o)).Where(x => x != null).Take(5000).ToList();
                    if (ds2.Count == 0) return "{\"ok\":false,\"loi\":\"Không có link nào\"}";
                    BeginInvoke(new Action(() => MoNhieuLink(ds2)));
                    break;
                default: return "{\"ok\":false,\"loi\":\"Tin không rõ\"}";
            }
            return "{\"ok\":true}";
        }

        static string Chuoi(Dictionary<string, object> o, string k) { object v; return o.TryGetValue(k, out v) ? v as string : null; }

        static YeuCau DocYeuCau(Dictionary<string, object> o, Dictionary<string, object> chung)
        {
            string url = Chuoi(o, "url");
            if (!YeuCau.HopLe(url)) return null;
            object kt; long n = -1;
            if (o.TryGetValue("kichThuoc", out kt) && kt != null) long.TryParse(Convert.ToString(kt, System.Globalization.CultureInfo.InvariantCulture), out n);
            return new YeuCau
            {
                Url = url, TenTep = Chuoi(o, "tenTep"), Mime = Chuoi(o, "mime"), Cookie = Chuoi(o, "cookie"),
                Referrer = Chuoi(chung, "referrer"), UserAgent = Chuoi(chung, "userAgent"), KichThuoc = n > 0 ? n : -1, Hls = "hls".Equals(Chuoi(o, "kieu"))
            };
        }

        void NhanLink(YeuCau y)
        {
            if (ql.CaiDat.HoiTruoc) MoHopThoai(y);
            else { MucTai m = y.TaoMuc(); m.TongCong = -1; Them(m, true); }
        }

        public void MoHopThoaiTai(string url)
        {
            if (url == null)
            {
                string c = DocClip();
                url = YeuCau.HopLe(c) ? c.Trim() : null;
                // Link lấy từ bộ nhớ tạm chỉ là gợi ý: vẫn cho sửa.
                var f = new TaiMoiForm(new YeuCau(), ql.CaiDat);
                HienHopThoai(f);
                if (url != null) f.DatUrl(url);
                f.DongY += Them;
                return;
            }
            MoHopThoai(new YeuCau { Url = url });
        }

        void MoHopThoai(YeuCau y)
        {
            var f = new TaiMoiForm(y, ql.CaiDat);
            f.DongY += Them;
            HienHopThoai(f);
        }

        void MoNhieuLink(List<YeuCau> l)
        {
            var f = new NhieuLinkForm(l, ql.CaiDat);
            f.DongY += cac => { foreach (MucTai m in cac) { m.TongCong = -1; ql.Them(m, true); } HienLen(); };
            HienHopThoai(f);
        }

        static void HienHopThoai(Form f)
        {
            f.TopMost = true; // trình duyệt đang ở trước, phải nổi lên trên
            f.FormClosed += (s, e) => f.Dispose();
            f.Show();
            f.Activate();
        }

        void Them(MucTai m, bool ngay)
        {
            m.TongCong = -1; // dung lượng trình duyệt báo chỉ để hiển thị
            ql.Them(m, ngay);
            NapDanhSach();
        }

        static string DocClip()
        {
            try { return Clipboard.ContainsText() ? Clipboard.GetText() : ""; }
            catch (ExternalException) { return ""; }
        }

        protected override void WndProc(ref System.Windows.Forms.Message m)
        {
            if (m.Msg == 0x031D && ql != null && ql.CaiDat.TheoDoiClipboard)
            {
                string s = DocClip().Trim();
                if (s != clipTruoc && s.Length < 4000 && YeuCau.HopLe(s))
                {
                    clipTruoc = s;
                    string d = " " + LoaiTep.Duoi(TenTepTai.TuUrl(s)) + " ";
                    if (d.Trim() != "" && (" " + ql.CaiDat.DuoiBat + " ").Contains(d)) MoHopThoai(new YeuCau { Url = s });
                }
            }
            base.WndProc(ref m);
        }

        // ---------- Danh sách ----------

        bool Khop(MucTai m)
        {
            int i = nhom.SelectedNode == null ? 0 : nhom.SelectedNode.Index;
            if (i == 0) return true;
            if (i == 1) return m.TrangThai != TrangThai.Xong;
            if (i == 2) return m.TrangThai == TrangThai.Xong;
            return LoaiTep.ChiSo(m.TenTep) == i - 3;
        }

        void NapDanhSach()
        {
            var chon = new HashSet<MucTai>(Chon());
            ds.BeginUpdate();
            ds.Items.Clear();
            dong.Clear();
            foreach (MucTai m in ql.DanhSach.Where(Khop))
            {
                var it = new ListViewItem(new string[7]) { Tag = m };
                dong[m] = it;
                ds.Items.Add(it);
                it.Selected = chon.Contains(m);
            }
            ds.EndUpdate();
            CapNhat();
        }

        void CapNhat()
        {
            if (ql.DanhSach.Count(Khop) != dong.Count || dong.Keys.Any(m => !Khop(m))) { NapDanhSach(); return; }
            foreach (var kv in dong)
            {
                MucTai m = kv.Key;
                long da = m.DaTai;
                string[] o = {
                    m.TenTep,
                    m.TongCong >= 0 ? DinhDang.DungLuong(m.TongCong) : da > 0 ? DinhDang.DungLuong(da) + "…" : "",
                    m.TiLe < 0 ? "" : (m.TiLe * 100).ToString("0") + "%",
                    m.TrangThai == TrangThai.DangTai ? DinhDang.DungLuong(m.TocDo) + "/s" : "",
                    m.TrangThai == TrangThai.DangTai ? ConLai(m, da) : "",
                    TenTrangThai(m),
                    m.NgayThem.ToLocalTime().ToString("dd/MM/yyyy HH:mm") };
                for (int i = 0; i < o.Length; i++) if (kv.Value.SubItems[i].Text != o[i]) kv.Value.SubItems[i].Text = o[i];
            }
            double v = ql.DanhSach.Sum(m => m.TocDo);
            int chay = ql.DanhSach.Count(m => m.TrangThai == TrangThai.DangTai);
            tong.Text = "Đang tải " + chay + "  •  Hàng đợi " + ql.DanhSach.Count(m => m.TrangThai == TrangThai.Cho) + "  •  Tốc độ " + DinhDang.DungLuong(v) + "/s";
            string kt = "TaiNhanh" + (chay > 0 ? " – " + chay + " tệp, " + DinhDang.DungLuong(v) + "/s" : "");
            if (khay.Text != kt) khay.Text = kt;
            VeChiTiet();
        }

        static string ConLai(MucTai m, long da)
        {
            if (m.TocDo < 1 || m.TiLe <= 0) return "";
            return DinhDang.ThoiGian(m.LaHls ? da / m.TiLe * (1 - m.TiLe) / m.TocDo : (m.TongCong - da) / m.TocDo);
        }

        static string TenTrangThai(MucTai m)
        {
            switch (m.TrangThai)
            {
                case TrangThai.Cho: return "Đang chờ";
                case TrangThai.DangTai: return "Đang tải";
                case TrangThai.TamDung: return "Tạm dừng";
                case TrangThai.Xong: return "Đã xong";
                default: return "Lỗi: " + m.Loi;
            }
        }

        void VeO(object s, DrawListViewSubItemEventArgs e)
        {
            var m = (MucTai)e.Item.Tag;
            bool chon = e.Item.Selected;
            using (var nen = new SolidBrush(chon ? Color.FromArgb(214, 230, 250) : Color.White)) e.Graphics.FillRectangle(nen, e.Bounds);
            Rectangle r = Rectangle.Inflate(e.Bounds, -Ui.Co(5), 0);
            Color mau = Color.FromArgb(35, 35, 35);
            var canh = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (e.ColumnIndex == 2 && m.TiLe >= 0)
            {
                Rectangle t = Rectangle.Inflate(r, 0, -Ui.Co(6));
                using (var b = new SolidBrush(Color.FromArgb(228, 231, 236))) e.Graphics.FillRectangle(b, t);
                Color c = m.TrangThai == TrangThai.Xong ? Ui.Luc : m.TrangThai == TrangThai.Loi ? Ui.Do : m.TrangThai == TrangThai.DangTai ? Ui.Xanh : Ui.Xam;
                var day = new Rectangle(t.X, t.Y, (int)(t.Width * Math.Min(1, m.TiLe)), t.Height);
                using (var b = new SolidBrush(c)) e.Graphics.FillRectangle(b, day);
                // Chữ trắng trên phần đã tô, chữ sẫm trên phần còn lại.
                var giua = canh | TextFormatFlags.HorizontalCenter | TextFormatFlags.PreserveGraphicsClipping;
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, t, mau, giua);
                Region cu = e.Graphics.Clip;
                e.Graphics.SetClip(day, System.Drawing.Drawing2D.CombineMode.Intersect);
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, t, Color.White, giua);
                e.Graphics.Clip = cu;
                return;
            }
            if (e.ColumnIndex == 5) mau = m.TrangThai == TrangThai.Xong ? Ui.Luc : m.TrangThai == TrangThai.Loi ? Ui.Do : m.TrangThai == TrangThai.DangTai ? Ui.Xanh : mau;
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, r, mau, canh);
        }

        void VeChiTiet()
        {
            MucTai m = Chon().FirstOrDefault();
            banDo.Muc = m;
            banDo.Invalidate();
            chiTiet.Text = m == null ? "Chọn một tệp để xem chi tiết" :
                m.TrangThai == TrangThai.Loi ? m.TenTep + "  –  " + m.Loi :
                m.TrangThai == TrangThai.DangTai && m.Trinh != null ? m.TenTep + "  –  " + (m.LaHls ? "phần " + m.PhanXong + "/" + m.TongPhan : m.Trinh.SoKetNoi + " kết nối" + (m.TiepDuoc ? "" : ", máy chủ không hỗ trợ tải tiếp")) :
                m.DuongDan;
        }

        // ---------- Lệnh ----------

        List<MucTai> Chon() { return ds.SelectedItems.Cast<ListViewItem>().Select(i => (MucTai)i.Tag).ToList(); }
        void MoiMuc(Action<MucTai> f) { foreach (MucTai m in Chon()) f(m); ql.Nhip(); }

        void XoaChon()
        {
            var c = Chon();
            if (c.Count == 0) return;
            bool coTep = c.Any(m => m.TrangThai == TrangThai.Xong);
            string hoi = "Xoá " + c.Count + " mục khỏi danh sách?";
            DialogResult r = coTep
                ? MessageBox.Show(this, hoi + "\n\nCó: xoá cả tệp đã tải trên ổ đĩa\nKhông: chỉ xoá khỏi danh sách", Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
                : MessageBox.Show(this, hoi + "\nPhần đã tải dở sẽ bị xoá.", Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return;
            foreach (MucTai m in c) ql.Xoa(m, r == DialogResult.Yes);
            NapDanhSach();
        }

        void MoTep()
        {
            MucTai m = Chon().FirstOrDefault();
            if (m == null || m.TrangThai != TrangThai.Xong) return;
            if (!File.Exists(m.DuongDan)) { MessageBox.Show(this, "Tệp đã bị chuyển đi hoặc xoá:\n" + m.DuongDan, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            try { Process.Start(new ProcessStartInfo(m.DuongDan) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { MoTrongThuMuc(m); } // không có phần mềm mở, hoặc người dùng huỷ
        }

        void MoThuMuc()
        {
            MucTai m = Chon().FirstOrDefault();
            if (m != null) MoTrongThuMuc(m);
            else if (Directory.Exists(ql.CaiDat.ThuMucGoc)) Process.Start(ql.CaiDat.ThuMucGoc);
        }

        static void MoTrongThuMuc(MucTai m)
        {
            if (HeThong.LaWindows && File.Exists(m.DuongDan)) Process.Start("explorer.exe", "/select,\"" + m.DuongDan + "\"");
            else if (Directory.Exists(m.ThuMuc)) Process.Start(m.ThuMuc);
        }

        void MoCaiDat()
        {
            using (var f = new CaiDatForm(ql.CaiDat, () =>
            {
                ql.CaiDat.ChuanHoa();
                HanTocDo.KBs = ql.CaiDat.GioiHanKBs;
                Kho.GhiCaiDat(ql.CaiDat);
            })) f.ShowDialog(this);
        }
    }
}
