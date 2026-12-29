using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace TinhLuong
{
    /// <summary>Trang nội dung: nạp lại mỗi khi được mở, đổi tháng hoặc dữ liệu đổi.</summary>
    public class Trang : UserControl
    {
        protected readonly MainForm F;
        protected DuLieu Dl { get { return F.Kho.DuLieu; } }

        public Trang(MainForm f)
        {
            F = f;
            Dock = DockStyle.Fill;
            BackColor = Ui.Background;
            Font = Ui.Base;
            Padding = Ui.Pad(20, 14, 20, 14);
        }

        public virtual void Nap() { }

        /// <summary>Gọi trước khi rời trang: false = ở lại (ô đang sửa sai).</summary>
        public virtual bool RoiTrang() { return true; }

        protected static FlowLayoutPanel ThanhNut()
        {
            return new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(0, 2, 0, 8) };
        }

        protected static Button Nut(Control cha, string chu, bool chinh, Action lam)
        {
            Button b = Ui.MakeButton(chu, chinh);
            b.Margin = Ui.Pad(0, 0, 8, 4);
            b.Click += (s, e) => lam();
            cha.Controls.Add(b);
            return b;
        }

        protected void XuatExcel(Func<XSo> tao, string ten)
        {
            using (var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = ten + ".xlsx" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { tao().Luu(dlg.FileName); }
                catch (IOException ex) { Ui.Error(this, "Không ghi được tệp (có thể đang mở trong Excel):\n" + ex.Message); return; }
                catch (UnauthorizedAccessException ex) { Ui.Error(this, "Không ghi được tệp:\n" + ex.Message); return; }
                if (Ui.Confirm(this, "Đã xuất:\n" + dlg.FileName + "\n\nMở tệp ngay?")) Ui.OpenFile(this, dlg.FileName);
            }
        }
    }

    public class MainForm : Form
    {
        public readonly KhoDuLieu Kho;
        readonly Panel noiDung = new Panel { Dock = DockStyle.Fill };
        readonly ComboBox cboThang = Ui.MakeCombo(176);
        readonly Dictionary<Button, Trang> trang = new Dictionary<Button, Trang>();
        Button dangMo;
        bool dangNap;

        public int ThangChon { get; private set; }
        public BangLuongThang BangChon { get { return Kho.DuLieu.TimBang(ThangChon); } }

        public MainForm(KhoDuLieu kho)
        {
            Kho = kho;
            Text = UngDung.Ten;
            Icon = Ui.AppIcon();
            Font = Ui.Base;
            BackColor = Ui.Background;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(Ui.S(1320), Ui.S(800));
            MinimumSize = new Size(Ui.S(1000), Ui.S(620));
            WindowState = FormWindowState.Maximized;

            var menu = new FlowLayoutPanel { Dock = DockStyle.Left, Width = Ui.S(212), BackColor = Ui.Sidebar, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            var logo = new PictureBox { Image = Ui.Logo(Ui.S(52)), SizeMode = PictureBoxSizeMode.CenterImage, Size = new Size(Ui.S(212), Ui.S(72)), Margin = Ui.Pad(0, 10, 0, 0) };
            menu.Controls.Add(logo);
            menu.Controls.Add(new Label { Text = "TÍNH LƯƠNG", Font = Ui.Section, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Size = new Size(Ui.S(212), Ui.S(30)), Margin = Ui.Pad(0) });
            menu.Controls.Add(new Label { Text = "Tháng đang làm", Font = Ui.Small, ForeColor = Color.FromArgb(0xB8, 0xC6, 0xD6), AutoSize = true, Margin = Ui.Pad(18, 10, 0, 2) });
            cboThang.Margin = Ui.Pad(18, 0, 0, 6);
            menu.Controls.Add(cboThang);
            Button tao = Ui.MakeButton("+ Tạo bảng lương tháng", true);
            tao.AutoSize = false;
            tao.Size = new Size(Ui.S(176), Ui.S(34));
            tao.Padding = Padding.Empty;
            tao.Font = Ui.SmallBold;
            tao.Margin = Ui.Pad(18, 0, 0, 14);
            tao.Click += (s, e) => TaoThang();
            menu.Controls.Add(tao);

            ThemTrang(menu, "Bảng lương", new BangLuongPage(this));
            ThemTrang(menu, "Nhân viên", new NhanVienPage(this));
            ThemTrang(menu, "Công đoàn", new BaoCaoPage(this, LoaiBaoCao.CongDoan));
            ThemTrang(menu, "Bảo hiểm", new BaoCaoPage(this, LoaiBaoCao.BaoHiem));
            ThemTrang(menu, "Thuế TNCN tháng", new BaoCaoPage(this, LoaiBaoCao.ThueThang));
            ThemTrang(menu, "Quyết toán thuế năm", new BaoCaoPage(this, LoaiBaoCao.QuyetToan));
            ThemTrang(menu, "Cài đặt", new CaiDatPage(this));

            Controls.Add(noiDung);
            Controls.Add(menu);
            cboThang.SelectedIndexChanged += (s, e) =>
            {
                if (dangNap || cboThang.SelectedIndex < 0) return;
                int moi = Kho.DuLieu.Bang[Kho.DuLieu.Bang.Count - 1 - cboThang.SelectedIndex].Thang;
                if (dangMo != null && !trang[dangMo].RoiTrang()) { NapThang(); return; }
                ThangChon = moi;
                if (dangMo != null) trang[dangMo].Nap();
            };
            if (Kho.DuLieu.Bang.Count > 0) ThangChon = Kho.DuLieu.Bang[Kho.DuLieu.Bang.Count - 1].Thang;
            NapThang();
            FormClosing += (s, e) => { if (dangMo != null && !trang[dangMo].RoiTrang()) e.Cancel = true; };
            MoTrang(Kho.DuLieu.NhanVien.Count == 0 ? 1 : 0);
        }

        void ThemTrang(Control menu, string ten, Trang t)
        {
            var b = new Button
            {
                Text = ten, Font = Ui.Nav, ForeColor = Color.White, BackColor = Ui.Sidebar, FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft,
                Size = new Size(Ui.S(212), Ui.S(42)), Margin = Padding.Empty, Padding = Ui.Pad(14, 0, 0, 0), Cursor = Cursors.Hand, UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Ui.SidebarHover;
            b.Click += (s, e) => Mo(b);
            trang[b] = t;
            menu.Controls.Add(b);
        }

        public void MoTrang(int i) { Mo(trang.Keys.ElementAt(i)); }

        void Mo(Button b)
        {
            if (dangMo == b) return;
            if (dangMo != null)
            {
                if (!trang[dangMo].RoiTrang()) return;
                dangMo.BackColor = Ui.Sidebar;
                dangMo.FlatAppearance.MouseOverBackColor = Ui.SidebarHover;
            }
            dangMo = b;
            b.BackColor = Ui.SidebarActive;
            b.FlatAppearance.MouseOverBackColor = Ui.SidebarActive;
            noiDung.Controls.Clear();
            noiDung.Controls.Add(trang[b]);
            trang[b].Nap();
        }

        void NapThang()
        {
            dangNap = true;
            cboThang.Items.Clear();
            List<BangLuongThang> ds = Kho.DuLieu.Bang;
            for (int i = ds.Count - 1; i >= 0; i--)
            {
                cboThang.Items.Add("Tháng " + Ky.Chu(ds[i].Thang) + (ds[i].DaChot ? " (đã chốt)" : ""));
                if (ds[i].Thang == ThangChon) cboThang.SelectedIndex = cboThang.Items.Count - 1;
            }
            cboThang.Enabled = ds.Count > 0;
            dangNap = false;
        }

        void TaoThang()
        {
            if (dangMo != null && !trang[dangMo].RoiTrang()) return;
            DuLieu dl = Kho.DuLieu;
            if (dl.NhanVien.Count == 0) { Ui.Info(this, "Chưa có nhân viên. Hãy thêm hồ sơ ở trang Nhân viên trước."); return; }
            int goiY = dl.Bang.Count > 0 ? Ky.Sau(dl.Bang[dl.Bang.Count - 1].Thang) : Ky.Tu(DateTime.Today);
            string s = HoiChu.Hoi(this, "Tạo bảng lương", "Tháng (vd 01/2027):", Ky.Chu(goiY));
            if (s == null) return;
            int t;
            if (!Ky.TryDoc(s, out t)) { Ui.Error(this, "Tháng không đúng. Gõ dạng 01/2027."); return; }
            try { dl.TaoBang(t); }
            catch (InvalidOperationException ex) { Ui.Error(this, ex.Message); return; }
            ThangChon = t;
            Luu();
            NapThang();
            if (dangMo == trang.Keys.First()) trang[dangMo].Nap(); else MoTrang(0);
        }

        public void XoaBangChon()
        {
            Kho.DuLieu.Bang.Remove(BangChon);
            ThangChon = Kho.DuLieu.Bang.Count > 0 ? Kho.DuLieu.Bang[Kho.DuLieu.Bang.Count - 1].Thang : 0;
            Luu();
            NapThang();
        }

        public void DoiTrangThaiChot() { Luu(); NapThang(); }

        /// <summary>Sau khi phục hồi: đóng cửa sổ, Program mở lại với dữ liệu mới.</summary>
        public bool MoLai { get; private set; }

        public void KhoiDongLai()
        {
            MoLai = true;
            Close();
        }

        public void Luu()
        {
            try { Kho.Luu(); }
            catch (Exception ex) { Ui.Error(this, "KHÔNG LƯU ĐƯỢC dữ liệu:\n" + ex.Message + "\n\nThư mục: " + Kho.ThuMuc); }
        }
    }

    /// <summary>Hộp hỏi 1 dòng chữ.</summary>
    static class HoiChu
    {
        public static string Hoi(IWin32Window cha, string tua, string nhan, string giaTri)
        {
            using (var f = new Form { Text = tua, Font = Ui.Base, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
                                      StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(Ui.S(340), Ui.S(128)), BackColor = Ui.Surface })
            {
                Label l = Ui.MakeLabel(nhan, Ui.Base, Ui.Text);
                l.Location = new Point(Ui.S(16), Ui.S(14));
                TextBox t = Ui.MakeText(308);
                t.Location = new Point(Ui.S(16), Ui.S(40));
                t.Text = giaTri;
                Button ok = Ui.MakeButton("Đồng ý", true), huy = Ui.MakeButton("Hủy", false);
                ok.DialogResult = DialogResult.OK;
                huy.DialogResult = DialogResult.Cancel;
                ok.Location = new Point(Ui.S(146), Ui.S(80));
                huy.Location = new Point(Ui.S(244), Ui.S(80));
                f.Controls.AddRange(new Control[] { l, t, ok, huy });
                f.AcceptButton = ok;
                f.CancelButton = huy;
                return f.ShowDialog(cha) == DialogResult.OK ? t.Text : null;
            }
        }
    }
}
