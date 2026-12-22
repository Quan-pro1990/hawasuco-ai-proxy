using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    // ====================================================================================================
    /// <summary>Nhập chỉ số đồng hồ nước phát ra hàng ngày của từng đơn vị (sổ riêng).</summary>
    public class SoNhapPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly DateTimePicker chonNgay;
        readonly ComboBox cboDv;
        readonly LuoiNhap grid;
        readonly Label lblKy, lblTom;
        bool dangNap;

        const int CDv = 0, CMa = 1, CTen = 2, CCach = 3, CCsTruoc = 4, CCs = 5, CSl = 6, CSo = 7, CCongSuat = 8, CPt = 9, CGhi = 10;

        class Dong { public DongHoSo Dh; public int Dv; public bool TongCty; }
        readonly List<Dong> dong = new List<Dong>();

        SoPhatRa Dl { get { return phien.SoPr.Dl; } }
        DateTime Ngay { get { return chonNgay.Value.Date; } }
        int DvChon { get { var m = cboDv.SelectedItem as MucChon<int>; return m == null ? 0 : m.GiaTri; } }

        public SoNhapPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            Label sub;
            var header = Ui.PageHeader("Nhập chỉ số đồng hồ hàng ngày",
                "Sổ riêng, không liên kết với số liệu SXKD hay thất thoát DMA. Mỗi ngày gõ chỉ số đồng hồ lúc chốt (ô vàng, ô cam nhạt là còn thiếu); sản lượng = chỉ số hôm nay − chỉ số hôm trước. Nguồn chưa có đồng hồ thì gõ thẳng sản lượng. Đồng hồ hỏng / thay đồng hồ cũng gõ thẳng sản lượng (ô cam đậm = nhập tay, xoá đi để tính lại theo chỉ số).", out sub);
            sub.MaximumSize = new Size(Ui.S(1100), 0);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = Ui.Pad(0, 2, 0, 8) };
            var bTruoc = Ui.MakeButton("◀", false);
            chonNgay = Ui.MakeDatePicker(false);
            chonNgay.Width = Ui.S(130);
            var bSau = Ui.MakeButton("▶", false);
            var bNay = Ui.MakeButton("Hôm nay", false);
            cboDv = Ui.MakeCombo(190);
            bTruoc.Click += (s, e) => { KetThucSua(); chonNgay.Value = Ngay.AddDays(-1); };
            bSau.Click += (s, e) => { KetThucSua(); chonNgay.Value = Ngay.AddDays(1); };
            bNay.Click += (s, e) => { KetThucSua(); chonNgay.Value = DateTime.Today; };
            var bDm = Ui.MakeButton("Danh mục đồng hồ…", false);
            bDm.Click += (s, e) => { KetThucSua(); if (DanhMucDongHoForm.Sua(FindForm(), phien)) { NapDonVi(); NapLuoi(); } };
            var bGc = Ui.MakeButton("Ghi chú kỳ…", false);
            bGc.Click += (s, e) => { KetThucSua(); int n, k; Dl.KyCua(Ngay, out n, out k); SoKyPage.SuaGhiChu(FindForm(), phien, n, k); };
            foreach (Control c in new Control[] { bTruoc, chonNgay, bSau, bNay, cboDv, bDm, bGc })
            {
                c.Margin = Ui.Pad(0, c is Button ? 2 : 4, 8, 0);
                bar.Controls.Add(c);
            }
            lblKy = Ui.MakeLabel("", Ui.BaseBold, Ui.Primary);
            lblKy.Margin = Ui.Pad(8, 9, 0, 0);
            bar.Controls.Add(lblKy);

            grid = new LuoiNhap { Dock = DockStyle.Fill };
            grid.Columns.Add(Ui.Col("Đơn vị", 80, false));
            grid.Columns.Add(Ui.Col("Mã", 80, false));
            grid.Columns.Add(Ui.Col("Đồng hồ / nguồn nước", 250, false));
            grid.Columns.Add(Ui.Col("Cách tính", 150, false));
            grid.Columns.Add(Ui.Col("Chỉ số hôm trước", 130, true));
            grid.Columns.Add(Ui.Col("Chỉ số hôm nay", 130, true));
            grid.Columns.Add(Ui.Col("Sản lượng (m³)", 110, true));
            grid.Columns.Add(Ui.Col("So hôm trước", 100, true));
            grid.Columns.Add(Ui.Col("CS cho phép (m³/ngđ)", 110, true));
            grid.Columns.Add(Ui.Col("% công suất", 90, true));
            grid.Columns.Add(Ui.Col("Ghi chú trong ngày", 260, false));
            foreach (DataGridViewColumn c in grid.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.CoTheSua = CoTheSua;
            grid.GhiO = (r, c, v) => Ghi(r, c, v);
            grid.XongNhieuO = () => { Luu(); NapGiaTri(); };
            grid.CellParsing += Grid_CellParsing;
            grid.CellEndEdit += (s, e) => NapGiaTri();
            grid.CellFormatting += Grid_CellFormatting;
            grid.DataError += (s, e) => { e.ThrowException = false; };

            lblTom = Ui.MakeLabel("", Ui.Small, Ui.Muted);
            lblTom.Dock = DockStyle.Bottom;
            lblTom.Padding = Ui.Pad(0, 6, 0, 0);

            Controls.Add(grid);
            Controls.Add(lblTom);
            Controls.Add(bar);
            Controls.Add(header);

            chonNgay.Value = DateTime.Today;
            chonNgay.ValueChanged += (s, e) => { if (!dangNap) NapGiaTri(); };
            cboDv.SelectedIndexChanged += (s, e) => { if (!dangNap) NapLuoi(); };
        }

        public void KhiHien()
        {
            NapDonVi();
            NapLuoi();
        }

        public void KetThucSua()
        {
            if (grid.IsCurrentCellInEditMode) grid.EndEdit();
        }

        void NapDonVi()
        {
            dangNap = true;
            int giu = DvChon;
            cboDv.Items.Clear();
            cboDv.Items.Add(new MucChon<int>(0, "Tất cả đơn vị"));
            foreach (var d in Dl.DonVi) cboDv.Items.Add(new MucChon<int>(d.Id, d.TenDai.Length > 0 ? d.TenDai : d.Ten));
            cboDv.SelectedIndex = 0;
            for (int i = 0; i < cboDv.Items.Count; i++) if (((MucChon<int>)cboDv.Items[i]).GiaTri == giu) cboDv.SelectedIndex = i;
            dangNap = false;
        }

        void NapLuoi()
        {
            dong.Clear();
            foreach (var d in Dl.DonVi)
            {
                if (DvChon != 0 && d.Id != DvChon) continue;
                var ds = Dl.CuaDonVi(d.Id);
                foreach (var m in ds.Where(x => !x.MuaSi).Concat(ds.Where(x => x.MuaSi))) dong.Add(new Dong { Dh = m, Dv = d.Id });
                dong.Add(new Dong { Dv = d.Id });
            }
            if (DvChon == 0) dong.Add(new Dong { TongCty = true });
            grid.Rows.Clear();
            foreach (var x in dong)
            {
                if (x.TongCty) grid.Rows.Add("", "", "TOÀN CÔNG TY", "");
                else if (x.Dh == null) grid.Rows.Add(Dl.TenDonVi(x.Dv), "", "Tổng " + Dl.TenDaiDonVi(x.Dv).ToLower().Replace("đội", "Đội"), "");
                else grid.Rows.Add(Dl.TenDonVi(x.Dv), x.Dh.Ma, x.Dh.Ten + (x.Dh.MuaSi ? "  (mua sỉ)" : "") + (x.Dh.An ? "  (theo dõi)" : x.Dh.KhongCong ? "  (không cộng tổng)" : ""), TenCach(x.Dh));
            }
            NapGiaTri();
            grid.DenONhap(0, CCs);
        }

        static string TenCach(DongHoSo m)
        {
            if (m.CachTinh == CachTinhDH.ChiSo) return "Theo chỉ số" + (m.HeSo != 1 ? " × " + So.Hien(m.HeSo, 3) : "");
            if (m.CachTinh == CachTinhDH.SanLuong) return "Sản lượng hoặc chỉ số";
            return "= " + m.CongThuc;
        }

        void NapGiaTri()
        {
            DateTime d = Ngay, h = d.AddDays(-1);
            int nam, ky;
            Dl.KyCua(d, out nam, out ky);
            lblKy.Text = SoPhatRa.Thu(d).Replace("T", "Thứ ").Replace("CN", "Chủ nhật") + " " + d.ToString("dd/MM/yyyy") + "  ·  Kỳ " + ky + "/" + nam +
                " (" + Dl.BatDau(nam, ky).ToString("dd/MM/yyyy") + " – " + Dl.KetThuc(nam, ky).ToString("dd/MM/yyyy") + ")";
            grid.Columns[CCsTruoc].HeaderText = "Chỉ số " + h.ToString("dd/MM");
            grid.Columns[CCs].HeaderText = "Chỉ số " + d.ToString("dd/MM");
            int thieu = 0, co = 0;
            for (int r = 0; r < dong.Count; r++)
            {
                var x = dong[r];
                var row = grid.Rows[r];
                double? sl, slTruoc;
                if (x.TongCty) { sl = Dl.TongCty(d); slTruoc = Dl.TongCty(h); }
                else if (x.Dh == null) { sl = Dl.TongDonVi(x.Dv, d); slTruoc = Dl.TongDonVi(x.Dv, h); }
                else
                {
                    var m = x.Dh;
                    sl = Dl.SanLuong(m, d); slTruoc = Dl.SanLuong(m, h);
                    row.Cells[CCsTruoc].Value = m.CachTinh != CachTinhDH.CongThuc ? So.Hien(Dl.ChiSo(m.Id, h), 0) : "";
                    row.Cells[CCs].Value = m.CachTinh != CachTinhDH.CongThuc ? So.Hien(Dl.ChiSo(m.Id, d), 0) : "";
                    row.Cells[CCongSuat].Value = m.CongSuat > 0 ? So.Hien(m.CongSuat, 0) : "";
                    row.Cells[CPt].Value = m.CongSuat > 0 && sl.HasValue ? So.Hien(sl.Value / m.CongSuat * 100, 1) + "%" : "";
                    row.Cells[CGhi].Value = Dl.GhiChuNgay(m.Id, d) ?? "";
                    if (m.CachTinh != CachTinhDH.CongThuc) { if (sl.HasValue) co++; else thieu++; }
                }
                row.Cells[CSl].Value = So.Hien(sl, 0);
                row.Cells[CSo].Value = sl.HasValue && slTruoc.HasValue ? So.SoSanh(sl.Value - slTruoc.Value, true, 0).Replace(",00", "") : "";
            }
            lblTom.Text = "Ngày " + d.ToString("dd/MM/yyyy") + ": đã có sản lượng " + co + " / " + (co + thieu) + " đồng hồ." +
                (thieu > 0 ? " Còn trống " + thieu + " đồng hồ (ô cam nhạt)." : "") +
                "  Enter: xuống ô kế tiếp · Ctrl+V: dán cột số từ Excel · Delete: xoá ô · ◀ ▶ đổi ngày.  File dữ liệu: " + phien.SoPr.DuongDan;
            grid.Invalidate();
        }

        bool CoTheSua(int r, int c)
        {
            if (r < 0 || r >= dong.Count) return false;
            var m = dong[r].Dh;
            if (m == null) return false;
            if (c == CCs || c == CCsTruoc) return m.CachTinh != CachTinhDH.CongThuc;
            return c == CSl || c == CGhi;
        }

        bool Ghi(int r, int c, double? v)
        {
            if (!CoTheSua(r, c)) return false;
            var m = dong[r].Dh;
            if (c == CCs) Dl.DatChiSo(m.Id, Ngay, v);
            else if (c == CCsTruoc) Dl.DatChiSo(m.Id, Ngay.AddDays(-1), v);
            else if (c == CSl) Dl.DatSl(m.Id, Ngay, v);
            else if (c == CGhi) Dl.DatGhiChuNgay(m.Id, Ngay, v.HasValue ? So.Hien(v, 3) : null);
            return true;
        }

        void Luu()
        {
            try { phien.SoPr.Luu(); }
            catch (Exception ex) { Ui.Error(FindForm(), "Không lưu được sổ nước phát ra: " + ex.Message); }
        }

        void Grid_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            string text = e.Value == null ? "" : e.Value.ToString();
            if (!CoTheSua(e.RowIndex, e.ColumnIndex)) return;
            var m = dong[e.RowIndex].Dh;
            if (e.ColumnIndex == CGhi)
            {
                Dl.DatGhiChuNgay(m.Id, Ngay, text);
                Luu();
                e.Value = text.Trim();
                e.ParsingApplied = true;
                return;
            }
            double? v;
            if (!So.TryDoc(text, out v))
            {
                grid.GiuO = true;
                Ui.Error(FindForm(), "\"" + text + "\" không phải là số.");
                e.Value = "";
                e.ParsingApplied = true;
                return;
            }
            if (e.ColumnIndex == CCs && v.HasValue)
            {
                double? cu = Dl.ChiSo(m.Id, Ngay.AddDays(-1));
                if (cu.HasValue && v.Value < cu.Value && Dl.SlNhap(m.Id, Ngay) == null &&
                    !Ui.Confirm(FindForm(), "Chỉ số " + So.Hien(v, 0) + " nhỏ hơn chỉ số hôm trước (" + So.Hien(cu, 0) + ") nên sản lượng sẽ âm.\nNếu đã thay đồng hồ, hãy gõ thẳng sản lượng của ngày này vào cột Sản lượng.\n\nVẫn ghi chỉ số này?"))
                {
                    grid.GiuO = true;
                    e.Value = So.Nhap(Dl.ChiSo(m.Id, Ngay));
                    e.ParsingApplied = true;
                    return;
                }
            }
            Ghi(e.RowIndex, e.ColumnIndex, v);
            Luu();
            e.Value = v.HasValue ? So.Nhap(v) : "";
            e.ParsingApplied = true;
        }

        void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dong.Count) return;
            var x = dong[e.RowIndex];
            if (x.Dh == null)
            {
                e.CellStyle.Font = Ui.BaseBold;
                e.CellStyle.BackColor = x.TongCty ? Ui.GroupRow : Ui.AreaRow;
            }
            else
            {
                var m = x.Dh;
                bool sua = CoTheSua(e.RowIndex, e.ColumnIndex);
                if (e.ColumnIndex == CSl)
                {
                    if (m.CachTinh != CachTinhDH.SanLuong && Dl.SlNhap(m.Id, Ngay) != null) e.CellStyle.BackColor = Color.FromArgb(0xFC, 0xD5, 0xB4);
                    else if (m.CachTinh == CachTinhDH.SanLuong) e.CellStyle.BackColor = Dl.SanLuong(m, Ngay) == null ? Ui.Missing : Dl.SlNhap(m.Id, Ngay) != null ? Ui.Input : Ui.Computed;
                    else e.CellStyle.BackColor = Ui.Computed;
                    e.CellStyle.Font = Ui.BaseBold;
                }
                else if (e.ColumnIndex == CCs && sua)
                    e.CellStyle.BackColor = Dl.ChiSo(m.Id, Ngay) == null && Dl.SlNhap(m.Id, Ngay) == null ? Ui.Missing : Ui.Input;
                else if (e.ColumnIndex == CCsTruoc && sua)
                    e.CellStyle.BackColor = Dl.ChiSo(m.Id, Ngay.AddDays(-1)) == null && Dl.SlNhap(m.Id, Ngay) == null ? Ui.Missing : Ui.Input;
                else if (e.ColumnIndex == CGhi) e.CellStyle.BackColor = Ui.Surface;
                if (m.An) e.CellStyle.ForeColor = Ui.Muted;
                if (e.ColumnIndex == CPt && m.CongSuat > 0)
                {
                    double? sl = Dl.SanLuong(m, Ngay);
                    if (sl.HasValue && sl.Value > m.CongSuat) { e.CellStyle.ForeColor = Ui.Danger; e.CellStyle.Font = Ui.BaseBold; }
                }
            }
            if (e.ColumnIndex == CSl || e.ColumnIndex == CSo)
            {
                string s = e.Value as string;
                if (s != null && s.StartsWith("-")) e.CellStyle.ForeColor = Ui.Danger;
            }
        }
    }

    // ====================================================================================================
    /// <summary>Sổ theo dõi theo kỳ: xem nhật ký toàn công ty, nước mua sỉ, chỉ số từng đơn vị; xuất Excel theo mẫu.</summary>
    public class SoKyPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly ComboBox cboKy, cboXem;
        readonly PictureBox anh;
        readonly Label lblTom;
        bool dangNap;

        SoPhatRa Dl { get { return phien.SoPr.Dl; } }
        int Nam { get { var m = cboKy.SelectedItem as MucChon<int>; return m == null ? 0 : m.GiaTri / 100; } }
        int Ky { get { var m = cboKy.SelectedItem as MucChon<int>; return m == null ? 0 : m.GiaTri % 100; } }
        string Xem { get { var m = cboXem.SelectedItem as MucChon<string>; return m == null ? "BC" : m.GiaTri; } }

        public SoKyPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            Label sub;
            var header = Ui.PageHeader("Sổ theo dõi nước phát ra theo kỳ",
                "Theo mẫu \"THEO DÕI NƯỚC PHÁT RA TOÀN CTY\": nhật ký sản lượng toàn công ty (K), nước mua sỉ các liên doanh và tỷ lệ mua nước (LD), sổ chỉ số đồng hồ từng đội. Kỳ từ ngày 20 tháng trước đến ngày 19 (kỳ 1/2027 = 20/11 – 19/12/2026). File Excel giữ công thức như sổ gốc.", out sub);
            sub.MaximumSize = new Size(Ui.S(1100), 0);
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = Ui.Pad(0, 2, 0, 8) };
            cboKy = Ui.MakeCombo(260);
            cboXem = Ui.MakeCombo(300);
            var bXem = Ui.MakeButton("👁  Xem trước / in cả sổ", false);
            bXem.Click += (s, e) =>
            {
                if (Nam == 0) return;
                var so = XuatSoPhatRa.TaoSo(Dl, Nam, Ky);
                string ten = XuatSoPhatRa.TenFile(Nam, Ky);
                XemTruocForm.Hien(FindForm(), "Sổ theo dõi nước phát ra kỳ " + Ky + "/" + Nam, new List<FileXemTruoc> { new FileXemTruoc(ten, so) }, () => XuatExcel.LuuSo(FindForm(), phien, so, ten));
            };
            var bXuat = Ui.MakeButton("Xuất Excel cả sổ…", true);
            bXuat.Click += (s, e) => { if (Nam > 0) XuatExcel.LuuSo(FindForm(), phien, XuatSoPhatRa.TaoSo(Dl, Nam, Ky), XuatSoPhatRa.TenFile(Nam, Ky)); };
            var bMot = Ui.MakeButton("Xuất trang đang xem…", false);
            bMot.Click += (s, e) =>
            {
                if (Nam == 0) return;
                var so = XuatSoPhatRa.TaoSo(Dl, Nam, Ky, Xem);
                XuatExcel.LuuSo(FindForm(), phien, so, XuatSoPhatRa.TenFile(Nam, Ky) + " - " + so.Trang[0].Ten.Replace("Đ", "D"));
            };
            var bBc = Ui.MakeButton("Xuất báo cáo tháng…", true);
            bBc.Click += (s, e) => { if (Nam > 0) XuatExcel.LuuSo(FindForm(), phien, XuatSoPhatRa.TaoSo(Dl, Nam, Ky, "BC"), XuatSoPhatRa.TenFileBC(Nam, Ky)); };
            var bGc = Ui.MakeButton("Ghi chú kỳ…", false);
            bGc.Click += (s, e) => { if (Nam > 0 && SuaGhiChu(FindForm(), phien, Nam, Ky)) VeAnh(); };
            foreach (Control c in new Control[] { cboKy, cboXem, bBc, bXem, bXuat, bMot, bGc })
            {
                c.Margin = Ui.Pad(0, c is Button ? 2 : 4, 8, 0);
                bar.Controls.Add(c);
            }
            var khung = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(0xE5, 0xE8, 0xEC), Padding = Ui.Pad(10) };
            anh = new PictureBox { SizeMode = PictureBoxSizeMode.AutoSize, Location = new Point(Ui.S(10), Ui.S(10)) };
            khung.Controls.Add(anh);
            lblTom = Ui.MakeLabel("", Ui.Small, Ui.Muted);
            lblTom.Dock = DockStyle.Bottom;
            lblTom.Padding = Ui.Pad(0, 6, 0, 0);
            Controls.Add(khung);
            Controls.Add(lblTom);
            Controls.Add(bar);
            Controls.Add(header);
            cboKy.SelectedIndexChanged += (s, e) => { if (!dangNap) VeAnh(); };
            cboXem.SelectedIndexChanged += (s, e) => { if (!dangNap) VeAnh(); };
        }

        public void KhiHien()
        {
            dangNap = true;
            int giuKy = Nam * 100 + Ky;
            string giuXem = Xem;
            var ky = Dl.CacKy();
            int n, k;
            Dl.KyCua(DateTime.Today, out n, out k);
            ky.Add(n * 100 + k);
            cboKy.Items.Clear();
            foreach (int x in ky.Reverse())
                cboKy.Items.Add(new MucChon<int>(x, "Kỳ " + (x % 100) + "/" + (x / 100) + "  (" + Dl.BatDau(x / 100, x % 100).ToString("dd/MM") + " – " + Dl.KetThuc(x / 100, x % 100).ToString("dd/MM/yyyy") + ")"));
            int chon = 0;
            // mặc định: kỳ mới nhất đã có số liệu
            if (giuKy == 0 && Dl.CacKy().Count > 0) giuKy = Dl.CacKy().Max();
            for (int i = 0; i < cboKy.Items.Count; i++) if (((MucChon<int>)cboKy.Items[i]).GiaTri == giuKy) chon = i;
            if (cboKy.Items.Count > 0) cboKy.SelectedIndex = chon;
            cboXem.Items.Clear();
            cboXem.Items.Add(new MucChon<string>("BC", "Báo cáo tháng (tổng hợp kỳ)"));
            cboXem.Items.Add(new MucChon<string>("K", "Nhật ký sản lượng toàn công ty"));
            cboXem.Items.Add(new MucChon<string>("LD", "Nước mua sỉ (liên doanh) và tỷ lệ mua"));
            foreach (var d in Dl.DonVi) cboXem.Items.Add(new MucChon<string>("DV" + d.Id, "Chỉ số đồng hồ " + (d.TenDai.Length > 0 ? d.TenDai : d.Ten)));
            cboXem.SelectedIndex = 0;
            for (int i = 0; i < cboXem.Items.Count; i++) if (((MucChon<string>)cboXem.Items[i]).GiaTri == giuXem) cboXem.SelectedIndex = i;
            dangNap = false;
            VeAnh();
        }

        void VeAnh()
        {
            if (Nam == 0) return;
            try
            {
                var so = XuatSoPhatRa.TaoSo(Dl, Nam, Ky, Xem);
                string tam = Path.Combine(Path.GetTempPath(), "sxkd-so-pr-xem.png");
                XemTruocForm.LuuAnh(so.Trang[0], tam, 0.85f * Ui.Dpi);
                Image cu = anh.Image;
                using (var fs = new FileStream(tam, FileMode.Open, FileAccess.Read)) anh.Image = new Bitmap(Image.FromStream(fs));
                if (cu != null) cu.Dispose();
                var ngay = Dl.NgayCuaKy(Nam, Ky);
                int coNgay = ngay.Count(d => Dl.TongCty(d) != null);
                double? tong = null;
                foreach (var d in ngay) { double? v = Dl.TongCty(d); if (v != null) tong = (tong ?? 0) + v.Value; }
                lblTom.Text = "Kỳ " + Ky + "/" + Nam + ": có số liệu " + coNgay + " / " + ngay.Count + " ngày" +
                    (tong.HasValue ? " · tổng nước phát ra toàn công ty " + So.Hien(tong, 0) + " m³, bình quân " + So.Hien(tong.Value / Math.Max(1, coNgay), 0) + " m³/ngày" : "") + ".";
            }
            catch (Exception ex) { lblTom.Text = "Không dựng được trang xem: " + ex.Message; }
        }

        public static bool SuaGhiChu(IWin32Window owner, PhienLam p, int nam, int ky)
        {
            var dl = p.SoPr.Dl;
            using (var f = new HopThoai("Ghi chú kỳ " + ky + "/" + nam, 560))
            {
                var t = f.Them("Ghi chú", HopThoai.O(dl.LayGhiChu(nam, ky)));
                t.Multiline = true;
                t.Height = Ui.S(160);
                t.ScrollBars = ScrollBars.Vertical;
                f.ThemGhiChu("Mỗi dòng một ý, in ở mục \"Ghi chú:\" dưới bảng nhật ký toàn công ty. Ghi chú trong ngày của từng đồng hồ (trang nhập hàng ngày) cũng tự in kèm.");
                f.AcceptButton = null;
                if (f.ShowDialog(owner) != DialogResult.OK) return false;
                dl.DatGhiChu(nam, ky, t.Text);
                try { p.SoPr.Luu(); } catch (Exception ex) { Ui.Error(owner, "Không lưu được: " + ex.Message); }
                return true;
            }
        }
    }

    // ====================================================================================================
    /// <summary>Danh mục đồng hồ / nguồn nước của từng đơn vị (thêm, sửa, xoá, đổi thứ tự).</summary>
    class DanhMucDongHoForm : Form
    {
        readonly PhienLam phien;
        readonly DataGridView g;
        readonly List<DonViSo> donVi;
        DataGridViewComboBoxColumn cotDv;
        static readonly string[] TenNhom = { "Tự SX", "Mua sỉ" };
        static readonly string[] TenCach = { "Theo chỉ số", "Sản lượng hoặc chỉ số", "Công thức" };
        const int KDv = 0, KMa = 1, KTen = 2, KNhom = 3, KNguon = 4, KCs = 5, KCach = 6, KCt = 7, KHs = 8, KAn = 9, KKc = 10, KLd = 11, KTenMua = 12, KTtMua = 13, KGhi = 14;

        public static bool Sua(IWin32Window owner, PhienLam p)
        {
            using (var f = new DanhMucDongHoForm(p)) return f.ShowDialog(owner) == DialogResult.OK;
        }

        DanhMucDongHoForm(PhienLam p)
        {
            phien = p;
            donVi = p.SoPr.Dl.DonVi.Select(d => new DonViSo { Id = d.Id, Ten = d.Ten, TenDai = d.TenDai }).ToList();
            Text = "Danh mục đồng hồ nước phát ra";
            Font = Ui.Base;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(Ui.S(1500), Ui.S(760));
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Ui.Surface;
            Padding = Ui.Pad(12);

            g = new DataGridView { Dock = DockStyle.Fill };
            Ui.StyleGrid(g);
            g.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
            g.SelectionMode = DataGridViewSelectionMode.CellSelect;
            cotDv = new DataGridViewComboBoxColumn { HeaderText = "Đơn vị", Width = Ui.S(90), FlatStyle = FlatStyle.Flat, DisplayStyleForCurrentCellOnly = true };
            NapCotDv();
            g.Columns.Add(cotDv);
            g.Columns.Add(Ui.Col("Mã", 80, false));
            g.Columns.Add(Ui.Col("Tên đồng hồ / nguồn", 190, false));
            var nhom = new DataGridViewComboBoxColumn { HeaderText = "Nhóm", Width = Ui.S(75), FlatStyle = FlatStyle.Flat, DisplayStyleForCurrentCellOnly = true };
            nhom.Items.AddRange(TenNhom);
            g.Columns.Add(nhom);
            g.Columns.Add(Ui.Col("Nhóm tiêu đề", 125, false));
            g.Columns.Add(Ui.Col("CS cho phép", 80, true));
            var cach = new DataGridViewComboBoxColumn { HeaderText = "Cách tính", Width = Ui.S(115), FlatStyle = FlatStyle.Flat, DisplayStyleForCurrentCellOnly = true };
            cach.Items.AddRange(TenCach);
            g.Columns.Add(cach);
            g.Columns.Add(Ui.Col("Công thức (mã)", 140, false));
            g.Columns.Add(Ui.Col("Hệ số", 55, true));
            g.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Chỉ theo dõi", Width = Ui.S(70) });
            g.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Không cộng tổng", Width = Ui.S(75) });
            g.Columns.Add(Ui.Col("Liên doanh bán sỉ", 120, false));
            g.Columns.Add(Ui.Col("Tên ở bảng mua sỉ", 120, false));
            g.Columns.Add(Ui.Col("TT mua sỉ", 60, true));
            g.Columns.Add(Ui.Col("Ghi chú", 160, false));
            foreach (DataGridViewColumn c in g.Columns) { c.SortMode = DataGridViewColumnSortMode.NotSortable; c.DefaultCellStyle.WrapMode = DataGridViewTriState.False; }
            g.ColumnHeadersHeight = Ui.S(44);
            g.DataError += (s, e) => { e.ThrowException = false; };
            foreach (var m in p.SoPr.Dl.DongHo) ThemDong(g.RowCount, m);

            var nut = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = Ui.Pad(0, 10, 0, 0) };
            var bThem = Ui.MakeButton("+ Thêm đồng hồ dưới dòng đang chọn", true);
            bThem.Click += (s, e) =>
            {
                g.EndEdit();
                int r = g.CurrentCell == null ? g.RowCount - 1 : g.CurrentCell.RowIndex;
                int dv = r >= 0 ? DvCua(g.Rows[r]) : (donVi.Count > 0 ? donVi[0].Id : 0);
                int moi = ThemDong(r + 1, new DongHoSo { DonVi = dv });
                g.CurrentCell = g.Rows[moi].Cells[KMa];
                g.BeginEdit(true);
            };
            var bXoa = Ui.MakeButton("Xoá dòng", false);
            bXoa.Click += (s, e) =>
            {
                if (g.CurrentCell == null) return;
                int r = g.CurrentCell.RowIndex;
                if (!Ui.Confirm(this, "Xoá đồng hồ \"" + g.Rows[r].Cells[KTen].Value + "\"? Chỉ số đã nhập của đồng hồ này cũng bị xoá khi bấm Lưu.")) return;
                g.Rows.RemoveAt(r);
            };
            var bLen = Ui.MakeButton("▲ Lên", false);
            bLen.Click += (s, e) => Doi(-1);
            var bXuong = Ui.MakeButton("▼ Xuống", false);
            bXuong.Click += (s, e) => Doi(1);
            var bDv = Ui.MakeButton("Đơn vị…", false);
            bDv.Click += (s, e) => SuaDonVi();
            var huy = Ui.MakeButton("Huỷ", false);
            huy.DialogResult = DialogResult.Cancel;
            var ok = Ui.MakeButton("Lưu", true);
            ok.Click += (s, e) => { if (Luu()) DialogResult = DialogResult.OK; };
            foreach (Button b in new[] { bThem, bXoa, bLen, bXuong, bDv }) nut.Controls.Add(b);
            nut.Controls.Add(new Label { Width = Ui.S(80) });
            nut.Controls.Add(ok);
            nut.Controls.Add(huy);
            CancelButton = huy;

            var ghi = Ui.MakeLabel("Mỗi dòng là một đồng hồ hoặc một nguồn nước. Cách tính: \"Theo chỉ số\" (SL = chỉ số hôm nay − hôm trước, nhân hệ số), \"Sản lượng hoặc chỉ số\" (gõ thẳng m³, hoặc gõ chỉ số 2 ngày thì tự tính), \"Công thức\" (theo mã đồng hồ khác, vd: TN931 - TN931MN). " +
                "\"Nhóm tiêu đề\" gộp tên các cột liền nhau trên bảng tổng hợp (vd Nhà máy Tám Ngàn: Hướng 931, 61C). \"Chỉ theo dõi\": có chỉ số trong sổ đội nhưng không thành cột bảng toàn công ty. \"Không cộng tổng\": có cột nhưng không cộng vào tổng đội (vd Tăng áp). " +
                "Đồng hồ mua sỉ ghi tên liên doanh bán sỉ để vào bảng Nước mua sỉ.", Ui.Small, Ui.Muted);
            ghi.Dock = DockStyle.Top;
            ghi.MaximumSize = new Size(Ui.S(1460), 0);
            ghi.Padding = Ui.Pad(0, 0, 0, 8);
            Controls.Add(g);
            Controls.Add(ghi);
            Controls.Add(nut);
        }

        void NapCotDv()
        {
            cotDv.Items.Clear();
            foreach (var d in donVi) cotDv.Items.Add(d.Ten);
        }

        int DvCua(DataGridViewRow row)
        {
            string t = row.Cells[KDv].Value as string;
            var d = donVi.FirstOrDefault(x => x.Ten == t);
            return d == null ? 0 : d.Id;
        }

        int ThemDong(int r, DongHoSo m)
        {
            var d = donVi.FirstOrDefault(x => x.Id == m.DonVi);
            g.Rows.Insert(r, d == null ? null : d.Ten, m.Ma, m.Ten, TenNhom[m.MuaSi ? 1 : 0], m.NhomNguon, m.CongSuat > 0 ? So.Hien(m.CongSuat, 0) : "",
                TenCach[(int)m.CachTinh], m.CongThuc, m.HeSo.ToString("0.####", So.VN), m.An, m.KhongCong, m.NguonMua, m.TenMua, m.ThuTuMua > 0 ? m.ThuTuMua.ToString() : "", m.GhiChu);
            g.Rows[r].Tag = m.Id;
            return r;
        }

        void Doi(int d)
        {
            if (g.CurrentCell == null) return;
            g.EndEdit();
            int r = g.CurrentCell.RowIndex, c = g.CurrentCell.ColumnIndex;
            int r2 = r + d;
            if (r2 < 0 || r2 >= g.RowCount) return;
            DataGridViewRow row = g.Rows[r];
            g.Rows.RemoveAt(r);
            g.Rows.Insert(r2, row);
            g.CurrentCell = g.Rows[r2].Cells[c];
        }

        void SuaDonVi()
        {
            g.EndEdit();
            using (var f = new Form())
            {
                f.Text = "Đơn vị (đội cấp nước)";
                f.Font = Ui.Base;
                f.AutoScaleMode = AutoScaleMode.None;
                f.StartPosition = FormStartPosition.CenterParent;
                f.Size = new Size(Ui.S(620), Ui.S(460));
                f.ShowInTaskbar = false;
                f.MinimizeBox = false;
                f.BackColor = Ui.Surface;
                f.Padding = Ui.Pad(12);
                var lg = new DataGridView { Dock = DockStyle.Fill };
                Ui.StyleGrid(lg);
                lg.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
                lg.SelectionMode = DataGridViewSelectionMode.CellSelect;
                lg.Columns.Add(Ui.Col("Tên ngắn (cột bảng)", 170, false));
                lg.Columns.Add(Ui.Col("Tên đầy đủ", 330, false));
                foreach (var d in donVi) { int i = lg.Rows.Add(d.Ten, d.TenDai); lg.Rows[i].Tag = d.Id; }
                var nut = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = Ui.Pad(0, 10, 0, 0) };
                var bThem = Ui.MakeButton("+ Thêm đơn vị", true);
                bThem.Click += (s, e) => { int i = lg.Rows.Add("ĐCNS " + (lg.RowCount + 1), "Đội cấp nước số " + (lg.RowCount + 1)); lg.Rows[i].Tag = 0; };
                var bXoa = Ui.MakeButton("Xoá", false);
                bXoa.Click += (s, e) =>
                {
                    if (lg.CurrentCell == null) return;
                    int id = (int)lg.Rows[lg.CurrentCell.RowIndex].Tag;
                    if (id != 0 && g.Rows.Cast<DataGridViewRow>().Any(x => DvCua(x) == id)) { Ui.Error(f, "Đơn vị này còn đồng hồ. Chuyển hoặc xoá các đồng hồ trước."); return; }
                    lg.Rows.RemoveAt(lg.CurrentCell.RowIndex);
                };
                var ok = Ui.MakeButton("Đồng ý", true);
                ok.DialogResult = DialogResult.OK;
                var huy = Ui.MakeButton("Huỷ", false);
                huy.DialogResult = DialogResult.Cancel;
                nut.Controls.Add(bThem); nut.Controls.Add(bXoa); nut.Controls.Add(new Label { Width = Ui.S(60) }); nut.Controls.Add(ok); nut.Controls.Add(huy);
                f.Controls.Add(lg);
                f.Controls.Add(nut);
                f.CancelButton = huy;
                if (f.ShowDialog(this) != DialogResult.OK) return;
                lg.EndEdit();
                // tên cũ trên lưới đồng hồ → Id, để đổi tên không làm mất đơn vị
                var dvDong = g.Rows.Cast<DataGridViewRow>().Select(x => DvCua(x)).ToList();
                var moi = new List<DonViSo>();
                int cap = donVi.Count == 0 ? 1 : donVi.Max(x => x.Id) + 1;
                foreach (DataGridViewRow row in lg.Rows)
                {
                    string ten = (row.Cells[0].Value as string ?? "").Trim();
                    if (ten.Length == 0) continue;
                    int id = (int)row.Tag;
                    if (id == 0) id = cap++;
                    moi.Add(new DonViSo { Id = id, Ten = ten, TenDai = (row.Cells[1].Value as string ?? "").Trim() });
                }
                if (moi.Select(x => x.Ten.ToUpper()).Distinct().Count() != moi.Count) { Ui.Error(this, "Tên ngắn của các đơn vị không được trùng nhau."); return; }
                donVi.Clear();
                donVi.AddRange(moi);
                NapCotDv();
                for (int i = 0; i < g.RowCount; i++)
                {
                    var d = donVi.FirstOrDefault(x => x.Id == dvDong[i]);
                    g.Rows[i].Cells[KDv].Value = d == null ? null : d.Ten;
                }
            }
        }

        bool Luu()
        {
            g.EndEdit();
            var dl = phien.SoPr.Dl;
            var moi = new List<DongHoSo>();
            int cap = dl.CapId();
            foreach (DataGridViewRow row in g.Rows)
            {
                Func<int, string> chu = c => (Convert.ToString(row.Cells[c].Value) ?? "").Trim();
                string ten = chu(KTen), ma = chu(KMa);
                if (ten.Length == 0 && ma.Length == 0) continue;
                if (ten.Length == 0) { Ui.Error(this, "Đồng hồ mã \"" + ma + "\" chưa có tên."); return false; }
                if (ma.Length == 0) { Ui.Error(this, "Đồng hồ \"" + ten + "\" chưa có mã (dùng cho công thức, vd TN931)."); return false; }
                if (ma.IndexOfAny(new[] { '+', '-', '*', ' ', '=' }) >= 0) { Ui.Error(this, "Mã \"" + ma + "\" không được có dấu cách hay + - * =."); return false; }
                int dv = DvCua(row);
                if (dv == 0) { Ui.Error(this, "Đồng hồ \"" + ten + "\" chưa chọn đơn vị."); return false; }
                double? cs, hs, tt;
                if (!So.TryDoc(chu(KCs), out cs) || !So.TryDoc(chu(KHs), out hs) || !So.TryDoc(chu(KTtMua), out tt)) { Ui.Error(this, "Công suất / hệ số / thứ tự của \"" + ten + "\" không phải là số."); return false; }
                int id = row.Tag is int ? (int)row.Tag : 0;
                if (id == 0) id = cap++;
                moi.Add(new DongHoSo
                {
                    Id = id, Ma = ma, DonVi = dv, Ten = ten, MuaSi = chu(KNhom) == TenNhom[1], NhomNguon = chu(KNguon), CongSuat = cs ?? 0,
                    CachTinh = (CachTinhDH)Math.Max(0, Array.IndexOf(TenCach, chu(KCach))), CongThuc = chu(KCt), HeSo = hs ?? 1,
                    An = Convert.ToBoolean(row.Cells[KAn].Value ?? false), KhongCong = Convert.ToBoolean(row.Cells[KKc].Value ?? false),
                    NguonMua = chu(KLd), TenMua = chu(KTenMua), ThuTuMua = (int)(tt ?? 0), GhiChu = chu(KGhi)
                });
            }
            var trung = moi.GroupBy(x => x.Ma.ToUpper()).FirstOrDefault(x => x.Count() > 1);
            if (trung != null) { Ui.Error(this, "Mã \"" + trung.Key + "\" bị trùng."); return false; }
            foreach (var m in moi.Where(x => x.CachTinh == CachTinhDH.CongThuc))
            {
                string loi = SoPhatRa.KiemTraCongThuc(moi, m);
                if (loi != null) { Ui.Error(this, loi); return false; }
            }
            var xoa = dl.DongHo.Where(x => !moi.Any(y => y.Id == x.Id)).ToList();
            if (xoa.Count > 0 && !Ui.Confirm(this, "Xoá " + xoa.Count + " đồng hồ (" + string.Join(", ", xoa.Select(x => x.Ten)) + ") cùng chỉ số đã nhập?")) return false;
            dl.DonVi.Clear();
            dl.DonVi.AddRange(donVi);
            dl.DongHo.Clear();
            dl.DongHo.AddRange(moi);
            foreach (var x in xoa)
                foreach (var d in dl.Ngay.Keys.ToList()) { var n = dl.Ngay[d]; n.Remove(x.Id); if (n.Count == 0) dl.Ngay.Remove(d); }
            try { phien.SoPr.Luu(); }
            catch (Exception ex) { Ui.Error(this, "Không lưu được: " + ex.Message); return false; }
            return true;
        }
    }
}
