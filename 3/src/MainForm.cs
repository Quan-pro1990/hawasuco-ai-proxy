using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Cửa sổ chính: thanh menu bên trái + vùng nội dung (cùng kiểu phần mềm thất thoát nước).</summary>
    public class MainForm : Form
    {
        static readonly Font NavActive = new Font("Segoe UI Semibold", 11f);
        static readonly Font OrgFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        static readonly Font CreditFont = new Font("Segoe UI", 8.25f);
        static readonly string[] Ten = { "Tổng quan", "Nhập số liệu tháng", "Tổng hợp", "Biểu đồ", "Kế hoạch năm", "Danh mục chỉ tiêu", "Xuất báo cáo", "Nhập số liệu DMA", "Báo cáo thất thoát DMA", "Dashboard thất thoát DMA", "Nhập chỉ số hàng ngày", "Sổ theo dõi theo kỳ", "Cài đặt" };

        readonly PhienLam phien;
        readonly Panel content;
        readonly List<Button> navButtons = new List<Button>();
        readonly Control[] pages;
        readonly NhapPage nhapPage;
        readonly KeHoachPage keHoachPage;
        readonly CaiDatPage caiDatPage;
        readonly DmaNhapPage dmaNhapPage;
        readonly SoNhapPage soNhapPage;
        Label lblOrg;
        Control current;

        public MainForm(PhienLam phien)
        {
            this.phien = phien;
            Text = UngDung.Ten;
            Font = Ui.Base;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Ui.Background;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(Ui.S(1360), Ui.S(840));
            MinimumSize = new Size(Ui.S(1060), Ui.S(640));
            WindowState = FormWindowState.Maximized;
            KeyPreview = true;
            try { Icon = Ui.AppIcon() ?? Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception) { }

            content = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Background, Padding = Ui.Pad(20, 16, 20, 14) };
            Controls.Add(content);
            Controls.Add(BuildSidebar());

            var tongQuan = new TongQuanPage(phien);
            nhapPage = new NhapPage(phien);
            keHoachPage = new KeHoachPage(phien);
            caiDatPage = new CaiDatPage(phien);
            dmaNhapPage = new DmaNhapPage(phien);
            soNhapPage = new SoNhapPage(phien);
            pages = new Control[] { tongQuan, nhapPage, new TongHopPage(phien), new BieuDoPage(phien), keHoachPage, new DanhMucPage(phien), new XuatPage(phien), dmaNhapPage, new DmaBaoCaoPage(phien), new DmaDashboardPage(phien), soNhapPage, new SoKyPage(phien), caiDatPage };
            tongQuan.MoNhap += (s, e) => ShowPage(1);
            nhapPage.MoNhapExcel += (s, e) => caiDatPage.MoNhapExcel();
            foreach (Control page in pages)
            {
                page.Dock = DockStyle.Fill;
                page.Visible = false;
                content.Controls.Add(page);
            }
            ShowPage(phien.Dl.Ky.Count == 0 ? 1 : 0);
            phien.DaDoi += (s, e) => SetOrgName();
        }

        void SetOrgName()
        {
            lblOrg.Text = (phien.Dl.CaiDat.TenCongTy1 + "\n" + phien.Dl.CaiDat.TenCongTy2).Trim();
        }

        Control BuildSidebar()
        {
            var side = new Panel { Dock = DockStyle.Left, Width = Ui.S(244), BackColor = Ui.Sidebar };
            var brand = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = Ui.Pad(14, 20, 14, 16) };
            brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Bitmap logo = Ui.Logo(Ui.S(84));
            if (logo != null)
                brand.Controls.Add(new PictureBox { Image = logo, SizeMode = PictureBoxSizeMode.AutoSize, BackColor = Ui.Sidebar, Anchor = AnchorStyles.None, Margin = Ui.Pad(0, 0, 0, 10) });
            lblOrg = Ui.MakeLabel("", OrgFont, Color.White);
            lblOrg.TextAlign = ContentAlignment.MiddleCenter;
            lblOrg.Anchor = AnchorStyles.None;
            lblOrg.Margin = new Padding(0);
            SetOrgName();
            brand.Controls.Add(lblOrg);
            var app = Ui.MakeLabel(UngDung.Ten, Ui.Small, Color.FromArgb(0xA9, 0xBC, 0xD3));
            app.Anchor = AnchorStyles.None;
            app.Margin = Ui.Pad(0, 6, 0, 0);
            brand.Controls.Add(app);
            var divider = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Ui.SidebarHover };

            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = Ui.Pad(10, 14, 10, 0), AutoScroll = true };
            nav.ClientSizeChanged += (s, e) =>
            {
                int w = nav.ClientSize.Width - nav.Padding.Horizontal;
                foreach (Control c in nav.Controls) if (c is Button || c is Panel) c.Width = Math.Min(Ui.S(224), w);
            };
            Color nhomColor = Color.FromArgb(0x8A, 0x9B, 0xB0);
            for (int i = 0; i < Ten.Length; i++)
            {
                int index = i;
                if (i == 4) nav.Controls.Add(NutDashboard());
                if (i == 0 || i == 4 || i == 7 || i == 10)
                {
                    var nhom = Ui.MakeLabel(i == 0 ? "BÁO CÁO" : i == 4 ? "CHỈ TIÊU - KẾ HOẠCH" : i == 7 ? "THẤT THOÁT VÙNG DMA" : "SỔ NƯỚC PHÁT RA HÀNG NGÀY", Ui.SmallBold, nhomColor);
                    nhom.Margin = Ui.Pad(14, i == 0 ? 0 : 10, 0, 4);
                    nav.Controls.Add(nhom);
                }
                else if (i == 12)
                    nav.Controls.Add(new Panel { Height = 1, Width = Ui.S(224), BackColor = Ui.SidebarHover, Margin = Ui.Pad(0, 8, 0, 8) });
                var b = new Button
                {
                    Text = Ten[i],
                    Font = Ui.Nav,
                    ForeColor = Color.FromArgb(0xDC, 0xE5, 0xF0),
                    BackColor = Ui.Sidebar,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = Ui.Pad(14, 0, 0, 0),
                    Size = new Size(Ui.S(224), Ui.S(40)),
                    Margin = Ui.Pad(0, 0, 0, 3),
                    Cursor = Cursors.Hand,
                    UseVisualStyleBackColor = false,
                    TabStop = false
                };
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = Ui.SidebarHover;
                b.FlatAppearance.MouseDownBackColor = Ui.SidebarActive;
                b.Click += (s, e) => ShowPage(index);
                new ToolTip().SetToolTip(b, Ten[i] + (i < 9 ? " (Ctrl+" + (i + 1) + ")" : ""));
                navButtons.Add(b);
                nav.Controls.Add(b);
            }

            var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Padding = Ui.Pad(18, 0, 8, 12) };
            Color footerColor = Color.FromArgb(0x8A, 0x9B, 0xB0);
            foreach (string line in new[] { "Enter: xuống ô nhập kế tiếp", "Phiên bản " + UngDung.PhienBan })
            {
                var l = Ui.MakeLabel(line, Ui.Small, footerColor);
                l.MaximumSize = new Size(Ui.S(220), 0);
                l.Margin = Ui.Pad(0, line.StartsWith("Phiên bản") ? 8 : 2, 0, 0);
                footer.Controls.Add(l);
            }
            var credit = Ui.MakeLabel("App Developer by Nguyen Hoang Quan", CreditFont, footerColor);
            credit.Margin = Ui.Pad(0, 2, 0, 0);
            footer.Controls.Add(credit);

            side.Controls.Add(nav);
            side.Controls.Add(footer);
            side.Controls.Add(divider);
            side.Controls.Add(brand);
            return side;
        }

        Button NutDashboard()
        {
            var b = new Button
            {
                Text = "▣  Dashboard toàn màn hình",
                Font = Ui.Nav,
                ForeColor = Color.FromArgb(0xFB, 0xD3, 0x6B),
                BackColor = Ui.Sidebar,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = Ui.Pad(14, 0, 0, 0),
                Size = new Size(Ui.S(224), Ui.S(40)),
                Margin = Ui.Pad(0, 0, 0, 3),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                TabStop = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Ui.SidebarHover;
            b.Click += (s, e) => MoDashboard();
            new ToolTip().SetToolTip(b, "Mở dashboard toàn màn hình (F11)");
            return b;
        }

        void MoDashboard()
        {
            nhapPage.KetThucSua();
            keHoachPage.KetThucSua();
            var f = new DashboardForm(phien);
            Screen sc = Screen.FromControl(this);
            f.Bounds = sc.Bounds;
            f.Show(this);
        }

        void ShowPage(int index)
        {
            Control next = pages[index];
            if (current != next)
            {
                nhapPage.KetThucSua();
                keHoachPage.KetThucSua();
                dmaNhapPage.KetThucSua();
                soNhapPage.KetThucSua();
                next.Visible = true;
                next.BringToFront();
                if (current != null) current.Visible = false;
                current = next;
            }
            var hien = next as ITrang;
            if (hien != null) hien.KhiHien();
            for (int i = 0; i < navButtons.Count; i++)
            {
                bool active = i == index;
                navButtons[i].BackColor = active ? Ui.SidebarActive : Ui.Sidebar;
                navButtons[i].ForeColor = active ? Color.White : Color.FromArgb(0xDC, 0xE5, 0xF0);
                navButtons[i].Font = active ? NavActive : Ui.Nav;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            for (int i = 0; i < Math.Min(9, pages.Length); i++)
                if (keyData == (Keys.Control | (Keys.D1 + i))) { ShowPage(i); return true; }
            if (keyData == Keys.F11) { MoDashboard(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (phien.Kho.ThongBaoKhiMo != null)
                MessageBox.Show(this, phien.Kho.ThongBaoKhiMo, UngDung.Ten + " - cập nhật", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (phien.Dma.ThongBaoKhiMo != null)
                MessageBox.Show(this, phien.Dma.ThongBaoKhiMo, UngDung.Ten + " - cập nhật", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (phien.SoPr.ThongBaoKhiMo != null)
                MessageBox.Show(this, phien.SoPr.ThongBaoKhiMo, UngDung.Ten + " - cập nhật", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (phien.Kho.CanhBaoKhiMo != null)
                MessageBox.Show(this, phien.Kho.CanhBaoKhiMo, UngDung.Ten, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            nhapPage.KetThucSua();
            keHoachPage.KetThucSua();
            dmaNhapPage.KetThucSua();
            soNhapPage.KetThucSua();
            base.OnFormClosing(e);
        }
    }
}
