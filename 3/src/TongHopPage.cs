using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Tổng hợp nhiều kỳ: tháng, quý, 6 / 9 tháng, năm, lũy kế; theo đơn vị hoặc theo từng tháng.</summary>
    public class TongHopPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly ComboBox cboNam, cboKy, cboXem, cboDonVi;
        readonly DataGridView grid;
        readonly Label lblTieuDe;
        Bang bang;
        bool dangNap;

        public TongHopPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(0, 0, 0, 4) };
            var title = Ui.MakeLabel("Tổng hợp", Ui.Title, Ui.Text);
            title.Margin = Ui.Pad(0, 0, 16, 0);
            top.Controls.Add(title);
            cboXem = Ui.MakeCombo(210);
            cboXem.Items.AddRange(new object[] { "Chỉ tiêu × đơn vị", "Chỉ tiêu × 12 tháng" });
            cboXem.SelectedIndex = 0;
            cboNam = Ui.MakeCombo(100);
            cboKy = Ui.MakeCombo(190);
            cboDonVi = Ui.MakeCombo(200);
            foreach (ComboBox c in new[] { cboXem, cboNam, cboKy, cboDonVi })
            {
                c.Margin = Ui.Pad(0, 7, 8, 0);
                c.SelectedIndexChanged += (s, e) => { if (!dangNap) { if (s == cboNam) NapKy(); DoiCach(); Nap(); } };
                top.Controls.Add(c);
            }
            var btnXuat = Ui.MakeButton("Xuất Excel…", false);
            btnXuat.Margin = Ui.Pad(0, 4, 8, 0);
            btnXuat.Click += (s, e) => { if (bang != null) XuatExcel.XuatBang(this, phien, bang, bang.TieuDe); };
            top.Controls.Add(btnXuat);
            lblTieuDe = Ui.MakeLabel("", Ui.Section, Ui.Text);
            lblTieuDe.Dock = DockStyle.Top;
            lblTieuDe.Padding = Ui.Pad(2, 4, 0, 6);

            grid = new DataGridView { Dock = DockStyle.Fill };
            Ui.StyleGrid(grid);
            grid.ReadOnly = true;
            grid.CellFormatting += (s, e) => TongHopPage.ToMau(grid, bang, e);

            Controls.Add(grid);
            Controls.Add(lblTieuDe);
            Controls.Add(top);
            phien.DaDoi += (s, e) => { if (Visible) Nap(); };
        }

        public void KhiHien()
        {
            phien.CapNhatLienKet();
            dangNap = true;
            int nam = cboNam.SelectedItem is MucChon<int> ? ((MucChon<int>)cboNam.SelectedItem).GiaTri : (phien.KyChon != null ? phien.KyChon.Nam : DateTime.Today.Year);
            cboNam.Items.Clear();
            var cacNam = phien.Dl.CacNam();
            if (cacNam.Count == 0) cacNam.Add(DateTime.Today.Year);
            foreach (int n in cacNam.AsEnumerable().Reverse()) cboNam.Items.Add(new MucChon<int>(n, "Năm " + n));
            cboNam.SelectedIndex = 0;
            for (int i = 0; i < cboNam.Items.Count; i++) if (((MucChon<int>)cboNam.Items[i]).GiaTri == nam) cboNam.SelectedIndex = i;
            int dv = cboDonVi.SelectedItem is MucChon<int> ? ((MucChon<int>)cboDonVi.SelectedItem).GiaTri : 0;
            cboDonVi.Items.Clear();
            cboDonVi.Items.Add(new MucChon<int>(0, "Toàn công ty"));
            foreach (DonVi d in phien.Dl.DonVi) cboDonVi.Items.Add(new MucChon<int>(d.Id, d.Ten));
            cboDonVi.SelectedIndex = 0;
            for (int i = 0; i < cboDonVi.Items.Count; i++) if (((MucChon<int>)cboDonVi.Items[i]).GiaTri == dv) cboDonVi.SelectedIndex = i;
            NapKy();
            dangNap = false;
            DoiCach();
            Nap();
        }

        int Nam { get { var m = cboNam.SelectedItem as MucChon<int>; return m == null ? DateTime.Today.Year : m.GiaTri; } }

        /// <summary>Danh sách kỳ của năm đang chọn; chọn sẵn lũy kế đến tháng mới nhất.</summary>
        void NapKy()
        {
            bool cu = dangNap;
            dangNap = true;
            string ten = cboKy.SelectedItem == null ? null : cboKy.SelectedItem.ToString();
            int nam = Nam;
            cboKy.Items.Clear();
            KyBaoCao cuoi = phien.Dl.Ky.LastOrDefault(k => k.Nam == nam);
            int tMax = cuoi == null ? 12 : cuoi.Thang;
            if (cuoi != null) cboKy.Items.Add(new MucChon<KyGop>(KyGop.LuyKe(nam, tMax), "Lũy kế 1-" + tMax + "/" + nam));
            for (int t = 1; t <= 12; t++) cboKy.Items.Add(new MucChon<KyGop>(KyGop.Thang(nam, t), "Tháng " + t + "/" + nam));
            for (int q = 1; q <= 4; q++) cboKy.Items.Add(new MucChon<KyGop>(KyGop.Quy(nam, q), "Quý " + So.LaMa(q) + "/" + nam));
            cboKy.Items.Add(new MucChon<KyGop>(KyGop.SauThang(nam), "6 tháng đầu năm " + nam));
            cboKy.Items.Add(new MucChon<KyGop>(KyGop.ChinThang(nam), "9 tháng năm " + nam));
            cboKy.Items.Add(new MucChon<KyGop>(KyGop.CaNam(nam), "Cả năm " + nam));
            cboKy.SelectedIndex = 0;
            if (ten != null)
            {
                string tenMoi = System.Text.RegularExpressions.Regex.Replace(ten, @"\d{4}$", nam.ToString());
                for (int i = 0; i < cboKy.Items.Count; i++) if (cboKy.Items[i].ToString() == tenMoi) cboKy.SelectedIndex = i;
            }
            dangNap = cu;
        }

        void DoiCach()
        {
            bool theoThang = cboXem.SelectedIndex == 1;
            cboKy.Visible = !theoThang;
            cboDonVi.Visible = theoThang;
        }

        void Nap()
        {
            if (cboNam.SelectedItem == null) return;
            if (cboXem.SelectedIndex == 1)
            {
                var dv = cboDonVi.SelectedItem as MucChon<int>;
                bang = Bang.TheoThang(phien, Nam, dv == null ? 0 : dv.GiaTri);
            }
            else
            {
                var k = cboKy.SelectedItem as MucChon<KyGop>;
                if (k == null) return;
                bang = Bang.TheoDonVi(phien, k.GiaTri);
            }
            lblTieuDe.Text = bang.TieuDe + (bang.TieuDePhu.Length > 0 ? "  —  " + bang.TieuDePhu : "");
            HienBang(grid, bang, cboXem.SelectedIndex == 1 ? 98 : 112);
        }

        /// <summary>Đổ bảng vào lưới (dùng chung cho các trang).</summary>
        public static void HienBang(DataGridView grid, Bang bang, int rongCot)
        {
            grid.SuspendLayout();
            grid.Rows.Clear();
            grid.Columns.Clear();
            var c0 = Ui.Col("Mã", 52, false);
            c0.Frozen = true;
            grid.Columns.Add(c0);
            var c1 = Ui.Col("Chỉ tiêu", 290, false);
            c1.Frozen = true;
            grid.Columns.Add(c1);
            grid.Columns.Add(Ui.Col("ĐVT", 90, false));
            foreach (CotBang c in bang.Cot)
            {
                var col = Ui.Col(c.TieuDe, c.SoSanh ? 96 : Math.Max(rongCot, 132), true);   // doanh thu (đồng) tới hàng trăm tỷ
                if (c.Dam) col.HeaderCell.Style.Font = Ui.SmallBold;
                grid.Columns.Add(col);
            }
            foreach (DongBang d in bang.Dong)
            {
                var v = new object[3 + bang.Cot.Count];
                v[0] = d.Ct.Ma;
                v[1] = (d.Ct.Cap > 0 ? "    " : "") + d.Ct.Ten;
                v[2] = d.Ct.Dvt;
                for (int i = 0; i < bang.Cot.Count; i++) v[3 + i] = bang.HienO(d, i);
                int r = grid.Rows.Add(v);
                if (d.Ct.LaNhom) { grid.Rows[r].DefaultCellStyle.BackColor = Ui.GroupRow; grid.Rows[r].DefaultCellStyle.Font = Ui.BaseBold; }
                else if (d.Ct.Cap > 0) grid.Rows[r].Cells[1].Style.Font = Ui.BaseItalic;
            }
            grid.ResumeLayout();
        }

        public static void ToMau(DataGridView grid, Bang bang, DataGridViewCellFormattingEventArgs e)
        {
            if (bang == null || e.RowIndex < 0 || e.RowIndex >= bang.Dong.Count || e.ColumnIndex < 3) return;
            int c = e.ColumnIndex - 3;
            if (c >= bang.Cot.Count) return;
            DongBang d = bang.Dong[e.RowIndex];
            if (d.Ct.LaNhom) return;
            if (bang.Cot[c].SoSanh) e.CellStyle.ForeColor = Ui.MauDanhGia(bang.DanhGia(d, c));
            if (bang.Cot[c].Dam) e.CellStyle.Font = Ui.BaseBold;
        }
    }
}
