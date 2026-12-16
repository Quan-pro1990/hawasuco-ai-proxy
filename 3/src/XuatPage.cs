using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Danh sách mẫu báo cáo xuất Excel.</summary>
    public class XuatPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly ComboBox cboPhuLuc, cboThang, cboNamKy, cboKy, cboNam12, cboDv12, cboNamKh, cboNamSo;

        public XuatPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            Label sub;
            var header = Ui.PageHeader("Xuất báo cáo", "Mỗi mẫu xuất ra file Excel (.xlsx), khổ A4 ngang, lặp dòng tiêu đề cột khi in. In trực tiếp từ Excel (Ctrl+P).", out sub);
            var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };

            cboPhuLuc = Ui.MakeCombo(180);
            list.Controls.Add(The("Bộ phụ lục báo cáo tháng (mỗi phụ lục 1 file)",
                "Theo mẫu của Công ty: Kết quả SXKD tháng; Bảng đánh giá thực hiện chỉ tiêu (toàn Công ty và 6 đội, Đạt/Chưa đạt); PL1 nhân sự; PL2a chuẩn thu; PL2b doanh thu; PL3 thất thoát; PL4 lắp đặt; PL5a, PL5b chăm sóc khách hàng; PL7 khách hàng theo loại giá; PL8a, PL8b, PL8c hoá chất, nhiên liệu, định mức; PL9 mua nước sỉ; PL10 hiệu quả SXKD. Chọn thư mục, phần mềm tạo một thư mục con chứa 15 file Excel.",
                new Control[] { cboPhuLuc }, () =>
                {
                    var m = cboPhuLuc.SelectedItem as MucKy;
                    if (m != null) XuatExcel.XuatBoPhuLuc(FindForm(), phien, m.Ky);
                }));

            cboThang = Ui.MakeCombo(180);
            list.Controls.Add(The("Báo cáo tháng", "Toàn công ty: tháng này, tháng trước, cùng kỳ, lũy kế, kế hoạch năm, % hoàn thành; kèm 2 trang theo đơn vị (tháng và lũy kế), người ký, giải trình.",
                new Control[] { cboThang }, () =>
                {
                    var m = cboThang.SelectedItem as MucKy;
                    if (m != null) XuatExcel.XuatBaoCaoThang(FindForm(), phien, m.Ky);
                }));

            cboNamKy = Ui.MakeCombo(100);
            cboKy = Ui.MakeCombo(190);
            cboNamKy.SelectedIndexChanged += (s, e) => NapKy();
            list.Controls.Add(The("Tổng hợp theo đơn vị", "Chỉ tiêu × đơn vị của tháng, quý, 6 tháng, 9 tháng, cả năm hoặc lũy kế; so cùng kỳ năm trước và kế hoạch năm.",
                new Control[] { cboNamKy, cboKy }, () =>
                {
                    var m = cboKy.SelectedItem as MucChon<KyGop>;
                    if (m != null) XuatExcel.XuatKy(FindForm(), phien, m.GiaTri);
                }));

            cboNam12 = Ui.MakeCombo(100);
            cboDv12 = Ui.MakeCombo(200);
            list.Controls.Add(The("Số liệu 12 tháng", "Từng tháng trong năm của toàn công ty hoặc một đơn vị, cộng cả năm, so kế hoạch.",
                new Control[] { cboNam12, cboDv12 }, () =>
                {
                    var n = cboNam12.SelectedItem as MucChon<int>;
                    var d = cboDv12.SelectedItem as MucChon<int>;
                    if (n != null && d != null) XuatExcel.XuatBang(FindForm(), phien, Bang.TheoThang(phien, n.GiaTri, d.GiaTri), "SXKD 12 thang " + n.GiaTri + " " + d.Ten);
                }));

            cboNamKh = Ui.MakeCombo(100);
            list.Controls.Add(The("Kế hoạch năm", "Kế hoạch giao từng đơn vị và toàn công ty, thực hiện lũy kế và % hoàn thành.",
                new Control[] { cboNamKh }, () =>
                {
                    var n = cboNamKh.SelectedItem as MucChon<int>;
                    if (n != null) XuatExcel.XuatKeHoach(FindForm(), phien, n.GiaTri);
                }));

            cboNamSo = Ui.MakeCombo(100);
            list.Controls.Add(The("Sổ cả năm", "Một file đủ các trang: kế hoạch, 12 tháng toàn công ty và từng đơn vị, báo cáo từng tháng, từng quý, lũy kế.",
                new Control[] { cboNamSo }, () =>
                {
                    var n = cboNamSo.SelectedItem as MucChon<int>;
                    if (n != null) XuatExcel.XuatSoCaNam(FindForm(), phien, n.GiaTri);
                }));

            Controls.Add(list);
            Controls.Add(header);
        }

        static Control The(string ten, string moTa, Control[] chon, Action xuat)
        {
            var card = Ui.MakeCard();
            card.Width = Ui.S(820);
            card.AutoSize = true;
            card.Margin = Ui.Pad(0, 0, 0, 10);
            var t = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
            t.Controls.Add(Ui.MakeLabel(ten, Ui.Section, Ui.Text));
            var m = Ui.MakeLabel(moTa, Ui.Small, Ui.Muted);
            m.MaximumSize = new Size(Ui.S(780), 0);
            m.Margin = Ui.Pad(0, 2, 0, 8);
            t.Controls.Add(m);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            foreach (Control c in chon) { c.Margin = Ui.Pad(0, 4, 8, 0); row.Controls.Add(c); }
            var b = Ui.MakeButton("Xuất Excel…", true);
            b.Click += (s, e) => xuat();
            row.Controls.Add(b);
            t.Controls.Add(row);
            card.Controls.Add(t);
            return card;
        }

        public void KhiHien()
        {
            phien.CapNhatLienKet();
            foreach (ComboBox c in new[] { cboPhuLuc, cboThang })
            {
                c.Items.Clear();
                foreach (KyBaoCao k in phien.Dl.Ky.AsEnumerable().Reverse()) c.Items.Add(new MucKy(k));
                for (int i = 0; i < c.Items.Count; i++) if (((MucKy)c.Items[i]).Ky == phien.KyChon) c.SelectedIndex = i;
            }
            var cacNam = phien.Dl.CacNam();
            if (cacNam.Count == 0) cacNam.Add(DateTime.Today.Year);
            int namChon = phien.KyChon != null ? phien.KyChon.Nam : cacNam.Max();
            foreach (ComboBox c in new[] { cboNamKy, cboNam12, cboNamKh, cboNamSo })
            {
                c.Items.Clear();
                foreach (int n in cacNam.AsEnumerable().Reverse()) c.Items.Add(new MucChon<int>(n, n.ToString()));
                for (int i = 0; i < c.Items.Count; i++) if (((MucChon<int>)c.Items[i]).GiaTri == namChon) c.SelectedIndex = i;
            }
            cboDv12.Items.Clear();
            cboDv12.Items.Add(new MucChon<int>(0, "Toàn công ty"));
            foreach (DonVi d in phien.Dl.DonVi) cboDv12.Items.Add(new MucChon<int>(d.Id, d.Ten));
            cboDv12.SelectedIndex = 0;
            NapKy();
        }

        void NapKy()
        {
            var n = cboNamKy.SelectedItem as MucChon<int>;
            cboKy.Items.Clear();
            if (n == null) return;
            int nam = n.GiaTri;
            KyBaoCao cuoi = phien.Dl.Ky.LastOrDefault(k => k.Nam == nam);
            if (cuoi != null) cboKy.Items.Add(new MucChon<KyGop>(KyGop.LuyKe(nam, cuoi.Thang), "Lũy kế 1-" + cuoi.Thang + "/" + nam));
            for (int q = 1; q <= 4; q++) cboKy.Items.Add(new MucChon<KyGop>(KyGop.Quy(nam, q), "Quý " + So.LaMa(q)));
            cboKy.Items.Add(new MucChon<KyGop>(KyGop.SauThang(nam), "6 tháng đầu năm"));
            cboKy.Items.Add(new MucChon<KyGop>(KyGop.ChinThang(nam), "9 tháng"));
            cboKy.Items.Add(new MucChon<KyGop>(KyGop.CaNam(nam), "Cả năm"));
            for (int t = 1; t <= 12; t++) cboKy.Items.Add(new MucChon<KyGop>(KyGop.Thang(nam, t), "Tháng " + t));
            cboKy.SelectedIndex = 0;
        }
    }
}
