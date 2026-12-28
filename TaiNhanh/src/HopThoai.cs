using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace TaiNhanh
{
    /// <summary>Một link do trình duyệt gửi sang.</summary>
    class YeuCau
    {
        public string Url, TenTep, Referrer, UserAgent, Cookie, Mime;
        public long KichThuoc = -1;
        public bool Hls;

        public MucTai TaoMuc()
        {
            string ten = TenTepTai.LamSach(TenTep);
            bool co = ten != "";
            if (!co) ten = TenTepTai.TuUrl(Url);
            return new MucTai
            {
                Url = Url, Referrer = Referrer, UserAgent = UserAgent, Cookie = Cookie, Mime = Mime, LaHls = Hls,
                TenTep = TenTepTai.ThemDuoi(ten, Mime), TenCoDinh = co, TongCong = KichThuoc
            };
        }

        public static bool HopLe(string s)
        {
            Uri u;
            return Uri.TryCreate((s ?? "").Trim(), UriKind.Absolute, out u) && (u.Scheme == "http" || u.Scheme == "https");
        }
    }

    abstract class HopThoai : Form
    {
        protected readonly TableLayoutPanel luoi = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        protected readonly FlowLayoutPanel nut = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };

        protected HopThoai(string tieuDe)
        {
            Text = tieuDe;
            Font = Ui.Chu;
            Icon = Ui.BieuTuong;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = MaximizeBox = false;
            luoi.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            luoi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        }

        protected void Xep(int rong, int cao)
        {
            Controls.Add(luoi);
            Controls.Add(nut);
            ClientSize = new Size(Ui.Co(rong), Ui.Co(cao));
            MinimumSize = Size;
        }

        protected T Hang<T>(string nhan, T c) where T : Control
        {
            luoi.Controls.Add(new Label { Text = nhan, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 8, 3) });
            c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            luoi.Controls.Add(c);
            return c;
        }

        protected T HangRong<T>(T c) where T : Control
        {
            luoi.Controls.Add(c);
            luoi.SetColumnSpan(c, 2);
            return c;
        }

        protected Button Nut(string chu, Action viec)
        {
            var b = new Button { Text = chu, AutoSize = true, Padding = new Padding(8, 3, 8, 3), Margin = new Padding(4) };
            b.Click += (s, e) => viec();
            nut.Controls.Add(b);
            return b;
        }

        protected Control ChonThuMuc(TextBox o)
        {
            var p = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = Padding.Empty };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            o.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            var b = new Button { Text = "Chọn…", AutoSize = true };
            b.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog { SelectedPath = o.Text })
                    if (d.ShowDialog(this) == DialogResult.OK) o.Text = d.SelectedPath;
            };
            p.Controls.Add(o); p.Controls.Add(b);
            return p;
        }

        protected bool ThuMucHopLe(string s)
        {
            try { if (Path.IsPathRooted(s)) { Directory.CreateDirectory(s); return true; } }
            catch (Exception ex) { if (!(ex is IOException || ex is ArgumentException || ex is NotSupportedException || ex is UnauthorizedAccessException)) throw; }
            MessageBox.Show(this, "Không dùng được thư mục này:\n" + s, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    /// <summary>Hộp thoại "Tải tệp mới", hiện khi bắt được link hoặc khi tự thêm link.</summary>
    class TaiMoiForm : HopThoai
    {
        readonly YeuCau yc;
        readonly CaiDat cd;
        readonly TextBox oUrl, oTen, oThuMuc;
        bool tuDoi, daDoiTen, daDoiThuMuc;
        public event Action<MucTai, bool> DongY;

        public TaiMoiForm(YeuCau y, CaiDat c) : base("Tải tệp mới – TaiNhanh")
        {
            yc = y; cd = c;
            oUrl = Hang("Link", new TextBox { Text = y.Url });
            oTen = Hang("Tên tệp", new TextBox());
            oThuMuc = new TextBox();
            Hang("Lưu vào", ChonThuMuc(oThuMuc));
            string moTa = y.Hls ? "Video phát theo luồng (HLS), dung lượng chỉ biết khi tải xong" : y.KichThuoc > 0 ? DinhDang.DungLuong(y.KichThuoc) : "chưa rõ";
            Hang("Dung lượng", new Label { Text = moTa, AutoSize = true, Margin = new Padding(3, 7, 3, 3) });
            if (string.IsNullOrEmpty(y.Url)) oUrl.TextChanged += (s, e) => DienTen(); else oUrl.ReadOnly = true;
            oTen.TextChanged += (s, e) => { if (tuDoi) return; daDoiTen = true; DienThuMuc(); };
            oThuMuc.TextChanged += (s, e) => { if (!tuDoi) daDoiThuMuc = true; };
            DienTen();
            Nut("Huỷ", Close);
            Nut("Để sau", () => Xong(false));
            AcceptButton = Nut("Tải ngay", () => Xong(true));
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Xep(560, 215);
        }

        public void DatUrl(string u) { oUrl.Text = u; }
        MucTai Muc() { yc.Url = oUrl.Text.Trim(); return yc.TaoMuc(); }

        void DienTen()
        {
            if (!daDoiTen) { tuDoi = true; oTen.Text = YeuCau.HopLe(oUrl.Text) ? Muc().TenTep : ""; tuDoi = false; }
            DienThuMuc();
        }

        void DienThuMuc()
        {
            if (daDoiThuMuc) return;
            tuDoi = true; oThuMuc.Text = cd.ThuMucCho(yc.Hls ? "a.ts" : oTen.Text); tuDoi = false;
        }

        void Xong(bool ngay)
        {
            if (!YeuCau.HopLe(oUrl.Text))
            {
                MessageBox.Show(this, "Hãy nhập link bắt đầu bằng http:// hoặc https://", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!ThuMucHopLe(oThuMuc.Text)) return;
            MucTai m = Muc();
            string ten = TenTepTai.LamSach(oTen.Text);
            if (daDoiTen && ten != "") { m.TenTep = ten; m.TenCoDinh = true; }
            m.ThuMuc = oThuMuc.Text;
            m.ThuMucCoDinh = daDoiThuMuc;
            if (DongY != null) DongY(m, ngay);
            Close();
        }
    }

    /// <summary>Chọn nhiều link lấy từ một trang.</summary>
    class NhieuLinkForm : HopThoai
    {
        readonly List<YeuCau> tatCa;
        readonly HashSet<YeuCau> chon;
        readonly ListView ds = new DanhSachMuot { View = View.Details, CheckBoxes = true, FullRowSelect = true, Dock = DockStyle.Fill };
        readonly ComboBox loai = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly TextBox tim = new TextBox(), oThuMuc = new TextBox();
        readonly Label dem = new Label { AutoSize = true };
        bool dangNap;
        public event Action<List<MucTai>> DongY;

        public NhieuLinkForm(List<YeuCau> l, CaiDat cd) : base("Tải nhiều link – TaiNhanh")
        {
            tatCa = l;
            chon = new HashSet<YeuCau>(l.Where(x => LoaiTep.ChiSo(x.TaoMuc().TenTep) < LoaiTep.Ten.Length - 1));
            loai.Items.Add("Tất cả"); loai.Items.AddRange(LoaiTep.Ten);
            loai.SelectedIndex = 0;
            Hang("Loại tệp", loai);
            Hang("Lọc theo chữ", tim);
            ds.Columns.Add("Tên tệp", Ui.Co(260)); ds.Columns.Add("Link", Ui.Co(420));
            HangRong(ds);
            HangRong(dem);
            oThuMuc.Text = cd.ThuMucGoc;
            Hang("Lưu vào", ChonThuMuc(oThuMuc));
            for (int i = 0; i < 5; i++) luoi.RowStyles.Add(i == 2 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            loai.SelectedIndexChanged += (s, e) => Nap();
            tim.TextChanged += (s, e) => Nap();
            ds.ItemChecked += (s, e) =>
            {
                if (dangNap) return;
                if (e.Item.Checked) chon.Add((YeuCau)e.Item.Tag); else chon.Remove((YeuCau)e.Item.Tag);
                Dem();
            };
            Nut("Huỷ", Close);
            Nut("Tải các mục đã chọn", () =>
            {
                if (chon.Count == 0 || !ThuMucHopLe(oThuMuc.Text)) return;
                bool rieng = oThuMuc.Text != cd.ThuMucGoc;
                var kq = tatCa.Where(chon.Contains).Select(y => { MucTai m = y.TaoMuc(); if (rieng) { m.ThuMuc = oThuMuc.Text; m.ThuMucCoDinh = true; } return m; }).ToList();
                if (DongY != null) DongY(kq);
                Close();
            });
            Nut("Bỏ chọn hết", () => DatHet(false));
            Nut("Chọn hết", () => DatHet(true));
            luoi.AutoSize = false;
            Xep(760, 480);
            Nap();
        }

        void Nap()
        {
            dangNap = true;
            ds.BeginUpdate();
            ds.Items.Clear();
            foreach (YeuCau y in tatCa)
            {
                string ten = y.TaoMuc().TenTep;
                if (loai.SelectedIndex > 0 && LoaiTep.ChiSo(ten) != loai.SelectedIndex - 1) continue;
                if (tim.Text != "" && (ten + " " + y.Url).IndexOf(tim.Text, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                ds.Items.Add(new ListViewItem(new[] { ten, y.Url }) { Tag = y, Checked = chon.Contains(y) });
            }
            ds.EndUpdate();
            dangNap = false;
            Dem();
        }

        void DatHet(bool v) { foreach (ListViewItem i in ds.Items) i.Checked = v; }
        void Dem() { dem.Text = "Đã chọn " + chon.Count + " / " + tatCa.Count + " link"; }
    }

    class CaiDatForm : HopThoai
    {
        public CaiDatForm(CaiDat c, Action luu) : base("Cài đặt – TaiNhanh")
        {
            var thuMuc = new TextBox { Text = c.ThuMucGoc };
            Hang("Thư mục lưu", ChonThuMuc(thuMuc));
            var phanLoai = O("Tự xếp vào thư mục con theo loại (Video, Tài liệu…)", c.PhanLoaiThuMuc);
            var ketNoi = Hang("Số kết nối mỗi tệp", So(c.SoKetNoi, 1, 32));
            var dongThoi = Hang("Số tệp tải cùng lúc", So(c.SoTaiDongThoi, 1, 20));
            var han = Hang("Giới hạn tốc độ (KB/s, 0 = không)", So(c.GioiHanKBs, 0, 10000000));
            var bat = O("Tự động bắt link tải từ trình duyệt", c.BatTrinhDuyet);
            var duoi = Hang("Bắt các đuôi tệp", new TextBox { Text = c.DuoiBat, Multiline = true, Height = Ui.Co(58), ScrollBars = ScrollBars.Vertical });
            var nho = Hang("Bỏ qua tệp nhỏ hơn (KB)", So(c.ToiThieuKB, 0, 10000000));
            var tru = Hang("Không bắt ở các trang", new TextBox { Text = c.TrangLoaiTru });
            var hoi = O("Hỏi trước khi tải (bỏ chọn = tải ngay, hoàn toàn tự động)", c.HoiTruoc);
            var clip = O("Bắt link khi sao chép (theo dõi bộ nhớ tạm)", c.TheoDoiClipboard);
            var bao = O("Thông báo khi tải xong", c.ThongBaoXong);
            var chay = O("Khởi động cùng Windows", DangKy.KhoiDongCungWindows);
            Nut("Huỷ", Close);
            AcceptButton = Nut("Lưu", () =>
            {
                if (!ThuMucHopLe(thuMuc.Text)) return;
                c.ThuMucGoc = thuMuc.Text; c.PhanLoaiThuMuc = phanLoai.Checked;
                c.SoKetNoi = (int)ketNoi.Value; c.SoTaiDongThoi = (int)dongThoi.Value; c.GioiHanKBs = (int)han.Value;
                c.BatTrinhDuyet = bat.Checked; c.DuoiBat = duoi.Text; c.ToiThieuKB = (int)nho.Value; c.TrangLoaiTru = tru.Text;
                c.HoiTruoc = hoi.Checked; c.TheoDoiClipboard = clip.Checked; c.ThongBaoXong = bao.Checked;
                DangKy.KhoiDongCungWindows = chay.Checked;
                luu();
                Close();
            });
            Xep(600, 500);
        }

        CheckBox O(string chu, bool v) { return HangRong(new CheckBox { Text = chu, Checked = v, AutoSize = true, Margin = new Padding(3, 5, 3, 3) }); }
        static NumericUpDown So(int v, int min, int max) { return new NumericUpDown { Minimum = min, Maximum = max, Value = v }; }
    }

    /// <summary>Gắn tiện ích: trình duyệt bắt người dùng tự xác nhận, nên chỉ rút gọn thao tác và báo khi đã nối được.</summary>
    class TienIchForm : HopThoai
    {
        class TrinhDuyet { public string Ma, Ten, Exe, Trang; }

        static readonly TrinhDuyet[] cac = {
            new TrinhDuyet { Ma = "chrome", Ten = "Google Chrome", Exe = "chrome.exe", Trang = "chrome://extensions" },
            new TrinhDuyet { Ma = "edge", Ten = "Microsoft Edge", Exe = "msedge.exe", Trang = "edge://extensions" },
            new TrinhDuyet { Ma = "coccoc", Ten = "Cốc Cốc", Exe = "browser.exe", Trang = "coccoc://extensions" },
            new TrinhDuyet { Ma = "chrome", Ten = "Brave", Exe = "brave.exe", Trang = "brave://extensions" },
            new TrinhDuyet { Ma = "firefox", Ten = "Firefox", Exe = "firefox.exe", Trang = "about:debugging#/runtime/this-firefox" } };

        readonly string goc = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "TienIch");
        readonly Label tinhTrang = new Label { AutoSize = true, MaximumSize = new Size(Ui.Co(590), 0), Margin = new Padding(3, 10, 3, 3), Font = new Font(Ui.Chu, FontStyle.Bold) };
        readonly Timer dongHo = new Timer { Interval = 700 };
        TrinhDuyet dangGan;
        DateTime tuLuc = DateTime.UtcNow;
        bool xong;
        Point nhan;

        public TienIchForm() : base("Gắn tiện ích vào trình duyệt – TaiNhanh")
        {
            Chu("1.  Bấm trình duyệt bạn dùng:");
            var hang = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(Ui.Co(18), 0, 3, 3) };
            foreach (TrinhDuyet t in cac)
            {
                string exe = Tim(t.Exe);
                if (exe == null) continue;
                TrinhDuyet td = t;
                var b = new Button { Text = t.Ten, AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
                b.Click += (s, e) => Mo(td, exe);
                hang.Controls.Add(b);
            }
            HangRong(hang);
            Chu("2.  Ở trình duyệt vừa mở: bấm vào thanh địa chỉ, nhấn Ctrl+V rồi Enter (địa chỉ đã được chép sẵn).");
            Chu("3.  Bật công tắc “Chế độ dành cho nhà phát triển” (Developer mode) ở góc trang.");
            Chu("4.  Kéo ô xanh dưới đây thả vào giữa trang đó:");
            var keo = new Label
            {
                Text = "⬇  TaiNhanh – kéo tôi vào trang tiện ích", AutoSize = false, Size = new Size(Ui.Co(330), Ui.Co(46)), TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Ui.Xanh, ForeColor = Color.White, Font = new Font(Ui.Chu.FontFamily, 10.5f, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(Ui.Co(22), 4, 3, 4)
            };
            keo.MouseDown += (s, e) => nhan = e.Location;
            keo.MouseMove += (s, e) =>
            {
                if (e.Button != MouseButtons.Left || Math.Abs(e.X - nhan.X) + Math.Abs(e.Y - nhan.Y) < 6) return;
                keo.DoDragDrop(new DataObject(DataFormats.FileDrop, new[] { ThuMucTienIch }), DragDropEffects.Copy | DragDropEffects.Link | DragDropEffects.Move);
            };
            HangRong(keo);
            HangRong(tinhTrang);
            Chu("Không kéo thả được? Bấm “Tải tiện ích đã giải nén” trên trang đó, rồi dán đường dẫn từ nút “Chép đường dẫn”.").ForeColor = Color.DimGray;
            Nut("Đóng", Close);
            Nut("Mở thư mục", () => { if (Directory.Exists(goc)) Process.Start(goc); });
            Nut("Chép đường dẫn", () => Ui.Chep(ThuMucTienIch));
            TopMost = true; // còn thấy ô kéo khi trình duyệt hiện lên
            Bao("Chưa gắn. Hãy bắt đầu từ bước 1.", Color.DimGray);
            dongHo.Tick += (s, e) =>
            {
                // Người dùng có thể tự mở trình duyệt, bỏ qua bước 1: khi đó nhận bất kỳ trình duyệt nào vừa nối.
                TrinhDuyet t = xong ? null : dangGan != null ? (DaGan.TuLuc(dangGan.Ma, tuLuc) ? dangGan : null) : cac.FirstOrDefault(x => DaGan.TuLuc(x.Ma, tuLuc));
                if (t == null) return;
                xong = true;
                Bao("✓ Đã gắn xong vào " + t.Ten + ". TaiNhanh sẽ tự bắt link và video.", Ui.Luc);
            };
            dongHo.Start();
            FormClosed += (s, e) => dongHo.Dispose();
            Xep(640, 400);
        }

        string ThuMucTienIch { get { return Path.Combine(goc, dangGan != null && dangGan.Ma == "firefox" ? "firefox" : "chrome"); } }

        Label Chu(string s) { return HangRong(new Label { Text = s, AutoSize = true, MaximumSize = new Size(Ui.Co(600), 0), Margin = new Padding(3, 7, 3, 3) }); }

        void Bao(string s, Color c) { tinhTrang.Text = s; tinhTrang.ForeColor = c; }

        void Mo(TrinhDuyet t, string exe)
        {
            dangGan = t;
            xong = false;
            tuLuc = DateTime.UtcNow;
            Ui.Chep(t.Trang);
            Bao(t.Ma == "firefox"
                ? "Firefox: bỏ qua bước 3 và 4, bấm “Tải tiện ích tạm thời” rồi chọn manifest.json trong thư mục firefox. Phải gắn lại mỗi lần mở Firefox."
                : "Đang chờ " + t.Ten + "… Cửa sổ này sẽ tự báo khi gắn xong.", Ui.Xanh);
            try { Process.Start(exe, t.Trang); } catch (System.ComponentModel.Win32Exception) { }
            // Đưa cửa sổ về góc phải dưới để không che trang tiện ích.
            Rectangle v = Screen.FromControl(this).WorkingArea;
            Location = new Point(v.Right - Width - Ui.Co(12), v.Bottom - Height - Ui.Co(12));
        }

        static string Tim(string exe)
        {
            if (!HeThong.LaWindows) return null;
            foreach (var goc in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
                using (var k = goc.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + exe))
                {
                    string p = k == null ? null : k.GetValue("") as string;
                    if (p != null && File.Exists(p.Trim('"'))) return p.Trim('"');
                }
            return null;
        }
    }
}
