using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Biểu đồ: xu hướng 12 tháng so năm trước và kế hoạch; so sánh đơn vị; % hoàn thành kế hoạch.</summary>
    public class BieuDoPage : UserControl, ITrang
    {
        static readonly Color MauNay = Color.FromArgb(0x1D, 0x5F, 0x95);
        static readonly Color MauTruoc = Color.FromArgb(0x9A, 0xA5, 0xB1);
        static readonly Color MauKh = Color.FromArgb(0xD9, 0x7A, 0x1E);

        readonly PhienLam phien;
        readonly ComboBox cboLoai, cboChiTieu, cboDonVi, cboNam, cboThang;
        readonly CheckBox chkLuyKe;
        readonly BieuDo chart;
        readonly Label lblGhiChu;
        bool dangNap;

        public BieuDoPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = Ui.Pad(0, 0, 0, 4) };
            var title = Ui.MakeLabel("Biểu đồ", Ui.Title, Ui.Text);
            title.Margin = Ui.Pad(0, 0, 16, 0);
            top.Controls.Add(title);
            cboLoai = Ui.MakeCombo(250);
            cboLoai.Items.AddRange(new object[] { "Xu hướng 12 tháng", "So sánh các đơn vị", "% hoàn thành kế hoạch năm" });
            cboLoai.SelectedIndex = 0;
            cboChiTieu = Ui.MakeCombo(290);
            cboDonVi = Ui.MakeCombo(190);
            cboNam = Ui.MakeCombo(100);
            cboThang = Ui.MakeCombo(110);
            foreach (ComboBox c in new[] { cboLoai, cboChiTieu, cboDonVi, cboNam, cboThang })
            {
                c.Margin = Ui.Pad(0, 7, 8, 0);
                c.SelectedIndexChanged += (s, e) => { if (!dangNap) Ve(); };
                top.Controls.Add(c);
            }
            chkLuyKe = new CheckBox { Text = "Lũy kế", AutoSize = true, Font = Ui.Base, Margin = Ui.Pad(4, 10, 12, 0) };
            chkLuyKe.CheckedChanged += (s, e) => { if (!dangNap) Ve(); };
            top.Controls.Add(chkLuyKe);
            var btnLuu = Ui.MakeButton("Lưu ảnh…", false);
            btnLuu.Margin = Ui.Pad(0, 4, 8, 0);
            btnLuu.Click += (s, e) => LuuAnh();
            top.Controls.Add(btnLuu);

            lblGhiChu = Ui.MakeLabel("", Ui.Small, Ui.Muted);
            lblGhiChu.Dock = DockStyle.Bottom;
            lblGhiChu.Padding = Ui.Pad(2, 6, 0, 0);

            var khung = Ui.MakeCard();
            khung.Dock = DockStyle.Fill;
            chart = new BieuDo { Dock = DockStyle.Fill };
            khung.Controls.Add(chart);

            Controls.Add(khung);
            Controls.Add(lblGhiChu);
            Controls.Add(top);
            phien.DaDoi += (s, e) => { if (Visible) Ve(); };
        }

        public void KhiHien()
        {
            phien.CapNhatLienKet();
            dangNap = true;
            int ctChon = cboChiTieu.SelectedItem is MucChon<ChiTieu> ? ((MucChon<ChiTieu>)cboChiTieu.SelectedItem).GiaTri.Id : -1;
            cboChiTieu.Items.Clear();
            foreach (ChiTieu c in phien.Dl.ChiTieu.Where(c => !c.LaNhom))
                cboChiTieu.Items.Add(new MucChon<ChiTieu>(c, c.Ma + ". " + c.Ten + (c.Dvt.Length > 0 ? " (" + c.Dvt + ")" : "")));
            if (cboChiTieu.Items.Count > 0) cboChiTieu.SelectedIndex = 0;
            if (ctChon < 0 && phien.KyChon != null)
            {
                // lần đầu: chọn chỉ tiêu đầu tiên đã có số trong tháng đang chọn
                ChiTieu coSo = phien.Dl.ChiTieu.FirstOrDefault(c => !c.LaNhom && phien.Bt.Thang(c, 0, phien.KyChon.SoThu).HasValue);
                if (coSo != null) ctChon = coSo.Id;
            }
            for (int i = 0; i < cboChiTieu.Items.Count; i++) if (((MucChon<ChiTieu>)cboChiTieu.Items[i]).GiaTri.Id == ctChon) cboChiTieu.SelectedIndex = i;

            int dv = cboDonVi.SelectedItem is MucChon<int> ? ((MucChon<int>)cboDonVi.SelectedItem).GiaTri : 0;
            cboDonVi.Items.Clear();
            cboDonVi.Items.Add(new MucChon<int>(0, "Toàn công ty"));
            foreach (DonVi d in phien.Dl.DonVi) cboDonVi.Items.Add(new MucChon<int>(d.Id, d.Ten));
            cboDonVi.SelectedIndex = 0;
            for (int i = 0; i < cboDonVi.Items.Count; i++) if (((MucChon<int>)cboDonVi.Items[i]).GiaTri == dv) cboDonVi.SelectedIndex = i;

            int nam = cboNam.SelectedItem is MucChon<int> ? ((MucChon<int>)cboNam.SelectedItem).GiaTri : (phien.KyChon != null ? phien.KyChon.Nam : DateTime.Today.Year);
            cboNam.Items.Clear();
            var cacNam = phien.Dl.CacNam();
            if (cacNam.Count == 0) cacNam.Add(DateTime.Today.Year);
            foreach (int n in cacNam.AsEnumerable().Reverse()) cboNam.Items.Add(new MucChon<int>(n, "Năm " + n));
            cboNam.SelectedIndex = 0;
            for (int i = 0; i < cboNam.Items.Count; i++) if (((MucChon<int>)cboNam.Items[i]).GiaTri == nam) cboNam.SelectedIndex = i;

            if (cboThang.Items.Count == 0)
                for (int t = 1; t <= 12; t++) cboThang.Items.Add(new MucChon<int>(t, "Tháng " + t));
            if (cboThang.SelectedIndex < 0) cboThang.SelectedIndex = (phien.KyChon != null ? phien.KyChon.Thang : DateTime.Today.Month) - 1;
            dangNap = false;
            Ve();
        }

        ChiTieu Ct { get { var m = cboChiTieu.SelectedItem as MucChon<ChiTieu>; return m == null ? null : m.GiaTri; } }
        int Dv { get { var m = cboDonVi.SelectedItem as MucChon<int>; return m == null ? 0 : m.GiaTri; } }
        int Nam { get { var m = cboNam.SelectedItem as MucChon<int>; return m == null ? DateTime.Today.Year : m.GiaTri; } }
        int ThangChon { get { var m = cboThang.SelectedItem as MucChon<int>; return m == null ? 12 : m.GiaTri; } }

        void Ve()
        {
            int loai = cboLoai.SelectedIndex;
            cboChiTieu.Visible = loai != 2;
            cboDonVi.Visible = loai == 0;
            cboThang.Visible = loai >= 1;
            chkLuyKe.Visible = loai <= 1;
            if (loai == 0) VeXuHuong(phien, Ct, Dv, Nam, chkLuyKe.Checked, chart, lblGhiChu);
            else if (loai == 1) VeDonVi();
            else VeHoanThanh();
            chart.Invalidate();
        }

        static string TenCt(ChiTieu ct) { return ct.Ten + (ct.Dvt.Length > 0 ? " (" + ct.Dvt + ")" : ""); }

        static string DinhDang(ChiTieu ct) { return ct.SoLe <= 0 ? "#,##0" : "#,##0." + new string('#', ct.SoLe); }

        /// <summary>Đường 12 tháng năm nay, năm trước và kế hoạch (dùng cả ở trang Tổng quan).</summary>
        public static void VeXuHuong(PhienLam phien, ChiTieu ct, int dv, int nam, bool luyKe, BieuDo ch, Label ghiChu)
        {
            ch.Xoa();
            if (ct == null) { ch.Invalidate(); return; }
            BoTinh bt = phien.Bt;
            ch.TieuDe = TenCt(ct) + " — " + phien.Dl.TenDonVi(dv) + (luyKe ? ", lũy kế" : "") + ", năm " + nam;
            ch.DinhDangSo = DinhDang(ct);
            ch.Nhan = Enumerable.Range(1, 12).Select(t => "T" + t).ToArray();
            var nay = new DaySo { Ten = "Năm " + nam, Mau = MauNay, Day = 3, GiaTri = new double?[12], HienSo = true };
            var truoc = new DaySo { Ten = "Năm " + (nam - 1), Mau = MauTruoc, Day = 2, GiaTri = new double?[12] };
            double? kh = bt.KeHoach(ct, dv, nam);
            bool chiaThang = ct.CachLuyKe == CachLuyKe.Cong && ct.CachCoSo != CachCoSo.CongThuc && !(ct.CachCoSo == CachCoSo.ThatThoat && ct.Nguon == NguonThatThoat.TyLe);
            DaySo ke = kh.HasValue ? new DaySo { Ten = chiaThang ? "Kế hoạch (năm chia 12)" : "Kế hoạch năm", Mau = MauKh, Day = 2, NetDut = true, GiaTri = new double?[12] } : null;
            for (int t = 1; t <= 12; t++)
            {
                int so = KyBaoCao.TinhSoThu(nam, t);
                double? a = luyKe ? bt.LuyKe(ct, dv, so) : bt.Thang(ct, dv, so);
                double? b = luyKe ? bt.LuyKe(ct, dv, so - 12) : bt.Thang(ct, dv, so - 12);
                if (luyKe && !bt.Thang(ct, dv, so).HasValue) a = null;   // tháng chưa có số: không kéo dài đường lũy kế
                nay.GiaTri[t - 1] = a;
                truoc.GiaTri[t - 1] = b;
                if (ke != null) ke.GiaTri[t - 1] = chiaThang ? (luyKe ? kh.Value * t / 12 : kh.Value / 12) : kh.Value;
            }
            ch.Day.Add(truoc);
            if (ke != null) ch.Day.Add(ke);
            ch.Day.Add(nay);
            ch.Invalidate();
            if (ghiChu != null)
                ghiChu.Text = ke == null ? "Chưa có kế hoạch năm " + nam + " cho chỉ tiêu này."
                    : chiaThang ? "Đường kế hoạch: kế hoạch năm chia đều 12 tháng" + (luyKe ? " (cộng dồn)." : ".") : "Đường kế hoạch: mức kế hoạch năm.";
        }

        void VeDonVi()
        {
            chart.Xoa();
            ChiTieu ct = Ct;
            if (ct == null) return;
            BoTinh bt = phien.Bt;
            int nam = Nam, t = ThangChon, so = KyBaoCao.TinhSoThu(nam, t);
            bool luyKe = chkLuyKe.Checked;
            chart.TieuDe = TenCt(ct) + " — " + (luyKe ? "lũy kế 1-" + t + "/" + nam : "tháng " + t + "/" + nam) + " theo đơn vị";
            chart.DinhDangSo = DinhDang(ct);
            var dvs = phien.Dl.DonViDangDung.ToList();
            chart.Nhan = dvs.Select(d => d.TenHien).ToArray();
            chart.Day.Add(new DaySo { Ten = "Cùng kỳ " + (nam - 1), Mau = MauTruoc, Kieu = KieuDuong.Cot, GiaTri = dvs.Select(d => luyKe ? bt.LuyKe(ct, d.Id, so - 12) : bt.Thang(ct, d.Id, so - 12)).ToArray() });
            chart.Day.Add(new DaySo { Ten = luyKe ? "Lũy kế 1-" + t + "/" + nam : "Tháng " + t + "/" + nam, Mau = MauNay, Kieu = KieuDuong.Cot, HienSo = true, GiaTri = dvs.Select(d => luyKe ? bt.LuyKe(ct, d.Id, so) : bt.Thang(ct, d.Id, so)).ToArray() });
            lblGhiChu.Text = ct.CoODonVi ? "Cột xanh đậm: kỳ đang xem; cột xám: cùng kỳ năm trước." : "Chỉ tiêu này chỉ có số cấp công ty.";
        }

        void VeHoanThanh()
        {
            chart.Xoa();
            BoTinh bt = phien.Bt;
            int nam = Nam, t = ThangChon, so = KyBaoCao.TinhSoThu(nam, t);
            chart.TieuDe = "% hoàn thành kế hoạch năm " + nam + " — toàn công ty, lũy kế 1-" + t + "/" + nam;
            chart.DinhDangSo = "0.0";
            chart.HauTo = "%";
            var ds = phien.Dl.ChiTieu.Where(c => !c.LaNhom && !c.SoChenhLech && c.CachLuyKe == CachLuyKe.Cong)
                         .Select(c => new { c, ht = bt.HoanThanh(c, 0, so) }).Where(x => x.ht.HasValue).ToList();
            double tienDo = t * 100.0 / 12;
            chart.Nhan = ds.Select(x => x.c.Ma + ". " + x.c.Ten).ToArray();
            chart.Day.Add(new DaySo
            {
                Ten = "% hoàn thành",
                Kieu = KieuDuong.ThanhNgang,
                Mau = MauNay,
                GiaTri = ds.Select(x => x.ht).ToArray(),
                MauTungDiem = ds.Select(x => (x.c.TangLaTot ? x.ht.Value >= tienDo : x.ht.Value <= tienDo) ? Color.FromArgb(0x2E, 0x8B, 0x57) : Color.FromArgb(0xC0, 0x39, 0x2B)).ToArray()
            });
            chart.DuongMoc = tienDo;
            chart.TenMoc = "tiến độ " + t + "/12 tháng = " + tienDo.ToString("0") + "%";
            chart.ThongBaoTrong = "Chưa có chỉ tiêu nào có kế hoạch năm " + nam + ".";
            lblGhiChu.Text = ds.Count == 0 ? "" : "Xanh: đạt tiến độ (≥ " + tienDo.ToString("0") + "% kế hoạch sau " + t + " tháng, hoặc ≤ với chỉ tiêu giảm là tốt); đỏ: chậm. Chỉ tiêu tỷ lệ xem ở trang Tổng hợp.";
        }

        void LuuAnh()
        {
            using (var dlg = new SaveFileDialog { Filter = "Ảnh PNG (*.png)|*.png", FileName = "BieuDo_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".png" })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                chart.LuuAnh(dlg.FileName);
                Ui.OpenFile(FindForm(), dlg.FileName);
            }
        }
    }
}
