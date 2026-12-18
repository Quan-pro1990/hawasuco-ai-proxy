using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Trang đầu: thẻ các chỉ tiêu chính của tháng, biểu đồ xu hướng, đơn vị còn thiếu số.</summary>
    public class TongQuanPage : UserControl, ITrang
    {
        static readonly Font TenThe = new Font("Segoe UI", 9.5f);
        static readonly Font PhuThe = new Font("Segoe UI", 8.75f);

        readonly PhienLam phien;
        readonly ComboBox cboKy;
        readonly FlowLayoutPanel theBox;
        readonly BieuDo chart;
        readonly ListBox lstThieu;
        readonly Label lblTrong;
        ChiTieu ctBieuDo;
        bool dangNap;

        public event EventHandler MoNhap;

        public TongQuanPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(0, 0, 0, 8) };
            var title = Ui.MakeLabel("Tổng quan", Ui.Title, Ui.Text);
            title.Margin = Ui.Pad(0, 0, 16, 0);
            top.Controls.Add(title);
            cboKy = Ui.MakeCombo(190);
            cboKy.Margin = Ui.Pad(0, 7, 8, 0);
            cboKy.SelectedIndexChanged += (s, e) =>
            {
                if (dangNap) return;
                var m = cboKy.SelectedItem as MucKy;
                if (m != null) phien.ChonKy(m.Ky);
            };
            top.Controls.Add(cboKy);

            theBox = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = Ui.Pad(0, 0, 0, 8) };

            var duoi = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            duoi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
            duoi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            var khungChart = Ui.MakeCard();
            khungChart.Dock = DockStyle.Fill;
            khungChart.Margin = Ui.Pad(0, 0, 8, 0);
            chart = new BieuDo { Dock = DockStyle.Fill };
            khungChart.Controls.Add(chart);
            duoi.Controls.Add(khungChart, 0, 0);

            var khungThieu = Ui.MakeCard();
            khungThieu.Dock = DockStyle.Fill;
            lstThieu = new ListBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = Ui.Base, IntegralHeight = false };
            lstThieu.DoubleClick += (s, e) => { if (MoNhap != null) MoNhap(this, EventArgs.Empty); };
            var lblThieu = Ui.MakeLabel("Tình hình nhập số tháng này", Ui.Section, Ui.Text);
            lblThieu.Dock = DockStyle.Top;
            lblThieu.Padding = Ui.Pad(0, 0, 0, 6);
            khungThieu.Controls.Add(lstThieu);
            khungThieu.Controls.Add(lblThieu);
            duoi.Controls.Add(khungThieu, 1, 0);

            lblTrong = Ui.MakeLabel("Chưa có tháng nào. Vào \"Nhập số liệu tháng\" để tạo tháng đầu tiên.", Ui.Base, Ui.Muted);
            lblTrong.Dock = DockStyle.Top;
            lblTrong.Padding = Ui.Pad(2, 4, 0, 8);

            Controls.Add(duoi);
            Controls.Add(theBox);
            Controls.Add(lblTrong);
            Controls.Add(top);
            phien.DoiKy += (s, e) => { if (Visible) KhiHien(); };
        }

        public void KhiHien()
        {
            phien.CapNhatLienKet();
            dangNap = true;
            cboKy.Items.Clear();
            foreach (KyBaoCao k in phien.Dl.Ky.AsEnumerable().Reverse()) cboKy.Items.Add(new MucKy(k));
            for (int i = 0; i < cboKy.Items.Count; i++) if (((MucKy)cboKy.Items[i]).Ky == phien.KyChon) cboKy.SelectedIndex = i;
            dangNap = false;
            KyBaoCao ky = phien.KyChon;
            lblTrong.Visible = ky == null;
            NapThe(ky);
            NapThieu(ky);
            VeBieuDo(ky);
        }

        void NapThe(KyBaoCao k)
        {
            theBox.SuspendLayout();
            foreach (Control c in theBox.Controls.Cast<Control>().ToList()) c.Dispose();
            theBox.Controls.Clear();
            if (k != null)
            {
                var ds = phien.Dl.ChiTieu.Where(c => c.TheTongQuan && !c.LaNhom).ToList();
                if (ctBieuDo == null || !ds.Contains(ctBieuDo))
                    ctBieuDo = ds.FirstOrDefault(c => phien.Bt.Thang(c, 0, k.SoThu).HasValue) ?? ds.FirstOrDefault();
                foreach (ChiTieu ct in ds) theBox.Controls.Add(TaoThe(ct, k));
            }
            theBox.ResumeLayout();
        }

        Control TaoThe(ChiTieu ct, KyBaoCao k)
        {
            BoTinh bt = phien.Bt;
            int so = k.SoThu;
            double? nay = bt.Thang(ct, 0, so), ck = bt.Thang(ct, 0, so - 12), ht = bt.HoanThanh(ct, 0, so);
            double? ssCk = BoTinh.SoSanh(ct, nay, ck);
            bool chon = ct == ctBieuDo;
            var p = new Panel { Width = Ui.S(232), Height = Ui.S(118), BackColor = Ui.Surface, Margin = Ui.Pad(0, 0, 10, 10), Cursor = Cursors.Hand, Padding = Ui.Pad(12, 8, 10, 8) };
            p.Paint += (s, e) =>
            {
                using (var pen = new Pen(chon ? Ui.Primary : Ui.Border, chon ? 2 : 1))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            var ten = Ui.MakeLabel(ct.Ten, TenThe, Ui.Muted);
            ten.Location = new Point(Ui.S(12), Ui.S(8));
            ten.MaximumSize = new Size(Ui.S(212), Ui.S(20));
            ten.AutoEllipsis = true;
            var so1 = Ui.MakeLabel(nay.HasValue ? BoTinh.HienSo(ct, nay) : "—", Ui.CardNumber, Ui.Text);
            so1.Location = new Point(Ui.S(10), Ui.S(28));
            var dvt = Ui.MakeLabel(ct.Dvt, PhuThe, Ui.Muted);
            dvt.Location = new Point(Ui.S(12), Ui.S(62));
            string s1 = ssCk.HasValue ? "So cùng kỳ: " + (ct.SoChenhLech ? So.SoSanh(ssCk, true, ct.SoLe) : So.SoSanh(ssCk.Value - 100, true, 1) + "%") : "So cùng kỳ: chưa có";
            var l1 = Ui.MakeLabel(s1, PhuThe, Ui.MauDanhGia(BoTinh.DanhGiaSoSanh(ct, ssCk)));
            l1.Location = new Point(Ui.S(12), Ui.S(78));
            string s2 = ht.HasValue ? (ct.SoChenhLech ? "So kế hoạch: " + So.SoSanh(ht, true, ct.SoLe) : "Hoàn thành KH năm: " + So.Hien(ht, 1) + "%") : "Chưa có kế hoạch năm";
            var l2 = Ui.MakeLabel(s2, PhuThe, ct.SoChenhLech ? Ui.MauDanhGia(BoTinh.DanhGiaSoSanh(ct, ht)) : Ui.Text);
            l2.Location = new Point(Ui.S(12), Ui.S(96));
            foreach (Control c in new Control[] { ten, so1, dvt, l1, l2 })
            {
                p.Controls.Add(c);
                c.Click += (s, e) => ChonThe(ct);
            }
            p.Click += (s, e) => ChonThe(ct);
            new ToolTip().SetToolTip(p, ct.TenDayDu + " — bấm để xem biểu đồ 12 tháng");
            return p;
        }

        void ChonThe(ChiTieu ct)
        {
            ctBieuDo = ct;
            BeginInvoke(new Action(KhiHien));
        }

        void VeBieuDo(KyBaoCao k)
        {
            if (k == null || ctBieuDo == null) { chart.Xoa(); return; }
            BieuDoPage.VeXuHuong(phien, ctBieuDo, 0, k.Nam, false, chart, null);
        }

        void NapThieu(KyBaoCao k)
        {
            lstThieu.Items.Clear();
            if (k == null) return;
            var cb = phien.Bt.KiemTra(k);
            var thieu = cb.Where(c => c.NoiDung.StartsWith("Chưa nhập")).GroupBy(c => c.DonViId).ToDictionary(g => g.Key, g => g.Count());
            if (k.Khoa) lstThieu.Items.Add("✓ " + k.Ten + " đã khoá số.");
            foreach (DonVi d in phien.Dl.DonViDangDung)
            {
                int n;
                thieu.TryGetValue(d.Id, out n);
                lstThieu.Items.Add((n == 0 ? "✓ " : "• ") + d.TenHien + (n == 0 ? ": đủ số" : ": còn " + n + " ô chưa nhập"));
            }
            int nCty;
            thieu.TryGetValue(0, out nCty);
            lstThieu.Items.Add((nCty == 0 ? "✓ " : "• ") + "Cấp công ty" + (nCty == 0 ? ": đủ số" : ": còn " + nCty + " ô chưa nhập"));
            foreach (CanhBao c in cb.Where(c => c.MucDo >= 1 && !c.NoiDung.StartsWith("Chưa nhập")).Take(8)) lstThieu.Items.Add("⚠ " + c.NoiDung);
            lstThieu.Items.Add("");
            lstThieu.Items.Add("Nhấp đúp để mở trang nhập số liệu.");
        }
    }
}
