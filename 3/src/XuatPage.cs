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
        readonly ComboBox cboPhuLuc, cboKhThang, cboKhDv, cboThang, cboNamKy, cboKy, cboNam12, cboDv12, cboNamKh, cboNamSo, cboNamTl, cboNamBd;

        public XuatPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            Label sub;
            var header = Ui.PageHeader("Xuất báo cáo", "Bấm \"Xem trước\" để mở báo cáo trên màn hình, xem trang in, in hoặc xuất Excel từ đó. File Excel khổ A4 ngang, lặp dòng tiêu đề cột khi in.", out sub);
            var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };

            cboPhuLuc = Ui.MakeCombo(180);
            list.Controls.Add(The("Bộ phụ lục báo cáo tháng (mỗi phụ lục 1 file)",
                "Theo mẫu của Công ty: Kết quả SXKD tháng; Bảng đánh giá thực hiện chỉ tiêu (toàn Công ty và 6 đội, Đạt/Chưa đạt); PL1 nhân sự; PL2a chuẩn thu; PL2b doanh thu; PL3 thất thoát; PL4 lắp đặt; PL5a, PL5b chăm sóc khách hàng; PL7 khách hàng theo loại giá; PL8a, PL8b, PL8c hoá chất, nhiên liệu, định mức; PL9 mua nước sỉ; PL9b khối lượng mua sỉ cả năm (theo tháng, tiền nước, thuế, phí, đơn giá); PL10 hiệu quả SXKD. Chọn thư mục, phần mềm tạo một thư mục con chứa 16 file Excel.",
                new Control[] { cboPhuLuc }, () =>
                {
                    var m = cboPhuLuc.SelectedItem as MucKy;
                    if (m == null) return null;
                    var ds = new List<FileXemTruoc>();
                    foreach (MauPhuLuc.PhuLuc pl in new MauPhuLuc(phien.Bt, m.Ky.Nam, m.Ky.Thang).TaoCaBo()) ds.Add(new FileXemTruoc(pl.TenFile, pl.So));
                    return ds;
                }, (ds) =>
                {
                    var m = cboPhuLuc.SelectedItem as MucKy;
                    if (m != null) XuatExcel.XuatBoPhuLuc(FindForm(), phien, m.Ky);
                }));

            cboKhThang = Ui.MakeCombo(180);
            cboKhDv = Ui.MakeCombo(200);
            list.Controls.Add(The("Báo cáo thực hiện kế hoạch tháng",
                "Cùng khổ với báo cáo tháng (Mã, Chỉ tiêu, ĐVT và 10 cột số): kế hoạch năm, kế hoạch tháng, thực hiện tháng, % đạt kế hoạch tháng, kế hoạch và thực hiện lũy kế, % đạt, % hoàn thành kế hoạch năm, kế hoạch còn lại và mức cần đạt bình quân mỗi tháng còn lại. Kế hoạch tháng = kế hoạch năm / 12 (chỉ tiêu tỉ lệ, bình quân giữ nguyên kế hoạch năm). Toàn công ty hoặc từng đơn vị.",
                new Control[] { cboKhThang, cboKhDv }, () =>
                {
                    var m = cboKhThang.SelectedItem as MucKy;
                    var d = cboKhDv.SelectedItem as MucChon<int>;
                    if (m == null || d == null) return null;
                    return Mot(XuatExcel.TenFileKeHoachThang(phien, m.Ky, d.GiaTri), XuatExcel.SoKeHoachThang(phien, m.Ky, d.GiaTri));
                }, null));

            cboThang = Ui.MakeCombo(180);
            list.Controls.Add(The("Báo cáo tháng", "Toàn công ty: tháng này, tháng trước, cùng kỳ, lũy kế, kế hoạch năm, % hoàn thành; kèm 2 trang theo đơn vị (tháng và lũy kế), người ký, giải trình.",
                new Control[] { cboThang }, () =>
                {
                    var m = cboThang.SelectedItem as MucKy;
                    if (m == null) return null;
                    return Mot("BC SXKD thang " + m.Ky.Thang + "-" + m.Ky.Nam, XuatExcel.SoBaoCaoThang(phien, m.Ky));
                }, null));

            cboNamTl = Ui.MakeCombo(100);
            list.Controls.Add(The("Bảng tổng hợp tỷ lệ thất thoát toàn công ty",
                "Tỷ lệ thất thoát (KD2) từng tháng của 6 đội (ĐCNS1 đến ĐCNS6) và toàn công ty, thêm dòng \"Tháng 2 + 3\" (gộp sản lượng 2 tháng) và luỹ kế; bên trái là bảng kế hoạch thất thoát năm của từng đội và công ty.",
                new Control[] { cboNamTl }, () =>
                {
                    var n = cboNamTl.SelectedItem as MucChon<int>;
                    if (n == null) return null;
                    return Mot(XuatTyLeThatThoat.TenFileBang(n.GiaTri), XuatTyLeThatThoat.SoBang(TyLeThatThoatNam.Tinh(phien, n.GiaTri)));
                }, null));

            cboNamBd = Ui.MakeCombo(100);
            list.Controls.Add(TheRieng("Biểu đồ tỷ lệ thất thoát các đội và toàn công ty",
                "4 biểu đồ cột: ĐCNS1 và ĐCNS4, ĐCNS2 và ĐCNS3, ĐCNS5 và ĐCNS6, toàn công ty. Mỗi cột là một tháng (cột xanh đậm là tháng 2 + 3), đường đỏ nét đứt là kế hoạch thất thoát năm. File Excel có biểu đồ sửa được và trang số liệu nguồn.",
                new Control[] { cboNamBd }, () =>
                {
                    var n = cboNamBd.SelectedItem as MucChon<int>;
                    if (n != null) XemBieuDoTltt.Hien(FindForm(), phien, n.GiaTri);
                }, () =>
                {
                    var n = cboNamBd.SelectedItem as MucChon<int>;
                    if (n == null) return;
                    var t = TyLeThatThoatNam.Tinh(phien, n.GiaTri);
                    XuatTyLeThatThoat.LuuBytes(FindForm(), phien, () => XuatTyLeThatThoat.FileBieuDo(t), XuatTyLeThatThoat.TenFileBieuDo(n.GiaTri));
                }));

            cboNamKy = Ui.MakeCombo(100);
            cboKy = Ui.MakeCombo(190);
            cboNamKy.SelectedIndexChanged += (s, e) => NapKy();
            list.Controls.Add(The("Tổng hợp theo đơn vị", "Chỉ tiêu × đơn vị của tháng, quý, 6 tháng, 9 tháng, cả năm hoặc lũy kế; so cùng kỳ năm trước và kế hoạch năm.",
                new Control[] { cboNamKy, cboKy }, () =>
                {
                    var m = cboKy.SelectedItem as MucChon<KyGop>;
                    if (m == null) return null;
                    return Mot("Tong hop SXKD " + m.GiaTri.Ten, XuatExcel.SoKy(phien, m.GiaTri));
                }, null));

            cboNam12 = Ui.MakeCombo(100);
            cboDv12 = Ui.MakeCombo(200);
            list.Controls.Add(The("Số liệu 12 tháng", "Từng tháng trong năm của toàn công ty hoặc một đơn vị, cộng cả năm, so kế hoạch.",
                new Control[] { cboNam12, cboDv12 }, () =>
                {
                    var n = cboNam12.SelectedItem as MucChon<int>;
                    var d = cboDv12.SelectedItem as MucChon<int>;
                    if (n == null || d == null) return null;
                    return Mot("SXKD 12 thang " + n.GiaTri + " " + d.Ten, XuatExcel.SoBang(phien, Bang.TheoThang(phien, n.GiaTri, d.GiaTri)));
                }, null));

            cboNamKh = Ui.MakeCombo(100);
            list.Controls.Add(The("Kế hoạch năm", "Kế hoạch giao từng đơn vị và toàn công ty, thực hiện lũy kế và % hoàn thành.",
                new Control[] { cboNamKh }, () =>
                {
                    var n = cboNamKh.SelectedItem as MucChon<int>;
                    if (n == null) return null;
                    return Mot("Ke hoach SXKD nam " + n.GiaTri, XuatExcel.SoKeHoach(phien, n.GiaTri));
                }, null));

            cboNamSo = Ui.MakeCombo(100);
            list.Controls.Add(The("Sổ cả năm", "Một file đủ các trang: kế hoạch, 12 tháng toàn công ty và từng đơn vị, báo cáo từng tháng, từng quý, lũy kế.",
                new Control[] { cboNamSo }, () =>
                {
                    var n = cboNamSo.SelectedItem as MucChon<int>;
                    if (n == null) return null;
                    return Mot("So SXKD ca nam " + n.GiaTri, XuatExcel.SoCaNam(phien, n.GiaTri));
                }, null));

            Controls.Add(list);
            Controls.Add(header);
        }

        static List<FileXemTruoc> Mot(string ten, ThatThoatNuoc.XSo so)
        {
            return new List<FileXemTruoc> { new FileXemTruoc(ten, so) };
        }

        /// <summary>Thẻ một mẫu báo cáo: [tao] dựng file(s) báo cáo; "Xem trước" mở cửa sổ xem (in, xuất từ đó);
        /// "Xuất Excel…" lưu thẳng. [xuat] null = lưu file duy nhất bằng hộp thoại Lưu.</summary>
        Control The(string ten, string moTa, Control[] chon, Func<List<FileXemTruoc>> tao, Action<List<FileXemTruoc>> xuat)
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
            Action<List<FileXemTruoc>> luu = xuat ?? (ds =>
            {
                if (ds != null && ds.Count > 0) XuatExcel.LuuSo(FindForm(), phien, ds[0].So, ds[0].Ten);
            });
            var bXem = Ui.MakeButton("👁  Xem trước", false);
            bXem.Click += (s, e) =>
            {
                List<FileXemTruoc> ds = Dung(tao);
                if (ds == null) return;
                XemTruocForm.Hien(FindForm(), ten, ds, () => luu(ds));
            };
            var b = Ui.MakeButton("Xuất Excel…", true);
            b.Click += (s, e) =>
            {
                if (xuat != null) { xuat(null); return; }
                List<FileXemTruoc> ds = Dung(tao);
                if (ds != null) luu(ds);
            };
            row.Controls.Add(bXem);
            row.Controls.Add(b);
            t.Controls.Add(row);
            card.Controls.Add(t);
            return card;
        }

        Control TheRieng(string ten, string moTa, Control[] chon, Action xem, Action xuat)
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
            var bXem = Ui.MakeButton("👁  Xem trước", false);
            bXem.Click += (s, e) => { try { xem(); } catch (Exception ex) { Ui.Error(FindForm(), ex.Message); } };
            var b = Ui.MakeButton("Xuất Excel…", true);
            b.Click += (s, e) => { try { xuat(); } catch (Exception ex) { Ui.Error(FindForm(), ex.Message); } };
            row.Controls.Add(bXem);
            row.Controls.Add(b);
            t.Controls.Add(row);
            card.Controls.Add(t);
            return card;
        }

        List<FileXemTruoc> Dung(Func<List<FileXemTruoc>> tao)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                List<FileXemTruoc> ds = tao();
                if (ds == null || ds.Count == 0) { Ui.Info(FindForm(), "Chưa chọn kỳ / năm / đơn vị, hoặc chưa có số liệu."); return null; }
                return ds;
            }
            catch (Exception ex)
            {
                Ui.Error(FindForm(), "Không dựng được báo cáo:\n" + ex.Message);
                return null;
            }
            finally { Cursor = Cursors.Default; }
        }

        public void KhiHien()
        {
            phien.CapNhatLienKet();
            foreach (ComboBox c in new[] { cboPhuLuc, cboKhThang, cboThang })
            {
                c.Items.Clear();
                foreach (KyBaoCao k in phien.Dl.Ky.AsEnumerable().Reverse()) c.Items.Add(new MucKy(k));
                for (int i = 0; i < c.Items.Count; i++) if (((MucKy)c.Items[i]).Ky == phien.KyChon) c.SelectedIndex = i;
            }
            var cacNam = phien.Dl.CacNam();
            if (cacNam.Count == 0) cacNam.Add(DateTime.Today.Year);
            int namChon = phien.KyChon != null ? phien.KyChon.Nam : cacNam.Max();
            foreach (ComboBox c in new[] { cboNamKy, cboNam12, cboNamKh, cboNamSo, cboNamTl, cboNamBd })
            {
                c.Items.Clear();
                foreach (int n in cacNam.AsEnumerable().Reverse()) c.Items.Add(new MucChon<int>(n, n.ToString()));
                for (int i = 0; i < c.Items.Count; i++) if (((MucChon<int>)c.Items[i]).GiaTri == namChon) c.SelectedIndex = i;
            }
            cboDv12.Items.Clear();
            cboDv12.Items.Add(new MucChon<int>(0, "Toàn công ty"));
            foreach (DonVi d in phien.Dl.DonVi) cboDv12.Items.Add(new MucChon<int>(d.Id, d.Ten));
            cboDv12.SelectedIndex = 0;
            cboKhDv.Items.Clear();
            foreach (object o in cboDv12.Items) cboKhDv.Items.Add(o);
            cboKhDv.SelectedIndex = 0;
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
