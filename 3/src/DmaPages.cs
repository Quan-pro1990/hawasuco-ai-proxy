using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Chọn đội / năm dùng chung cho 2 trang thất thoát DMA.</summary>
    static class ChonDma
    {
        public static void NapDoi(PhienLam p, ComboBox cbo, int giu)
        {
            cbo.Items.Clear();
            foreach (DonVi d in p.Dl.DonViDangDung) cbo.Items.Add(new MucChon<int>(d.Id, d.Ten));
            int chon = 0;
            if (giu == 0)
            {
                // mặc định: đội đầu tiên đã có vùng DMA
                for (int i = 0; i < cbo.Items.Count; i++)
                    if (p.Dma.Dl.CuaDoi(((MucChon<int>)cbo.Items[i]).GiaTri).Count > 0) { chon = i; break; }
            }
            else
                for (int i = 0; i < cbo.Items.Count; i++)
                    if (((MucChon<int>)cbo.Items[i]).GiaTri == giu) chon = i;
            if (cbo.Items.Count > 0) cbo.SelectedIndex = chon;
        }

        public static void NapNam(PhienLam p, ComboBox cbo, int doi, int giu)
        {
            var nam = new SortedSet<int>(p.Dma.Dl.CacNam(doi));
            int namNay = p.KyChon != null ? p.KyChon.Nam : DateTime.Today.Year;
            nam.Add(namNay);
            nam.Add(namNay + 1);
            if (giu > 0) nam.Add(giu);
            cbo.Items.Clear();
            foreach (int n in nam) cbo.Items.Add(new MucChon<int>(n, "Năm " + n));
            int muon = giu > 0 ? giu : (p.Dma.Dl.CacNam(doi).Count > 0 ? p.Dma.Dl.CacNam(doi).Max() : namNay);
            for (int i = 0; i < cbo.Items.Count; i++) if (((MucChon<int>)cbo.Items[i]).GiaTri == muon) cbo.SelectedIndex = i;
        }

        public static int Gia(ComboBox c)
        {
            var m = c.SelectedItem as MucChon<int>;
            return m == null ? 0 : m.GiaTri;
        }
    }

    // ====================================================================================================
    /// <summary>Nhập số liệu thất thoát theo vùng DMA / DMZ (theo kỳ hoá đơn hoặc cả năm một vùng).</summary>
    public class DmaNhapPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly ComboBox cboDoi, cboNam, cboXem;
        readonly LuoiNhap grid;
        readonly Label lblTom;
        readonly Button bTaoKy;
        List<VungDmaSx> dong = new List<VungDmaSx>();
        bool dangNap;

        DuLieuDma Dl { get { return phien.Dma.Dl; } }
        int Doi { get { return ChonDma.Gia(cboDoi); } }
        int Nam { get { return ChonDma.Gia(cboNam); } }
        int Xem { get { return ChonDma.Gia(cboXem); } }

        public DmaNhapPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            Label sub;
            var header = Ui.PageHeader("Nhập số liệu thất thoát vùng DMA",
                "Riêng với số liệu SXKD tháng. Mỗi vùng mỗi kỳ hoá đơn nhập SL cấp vào vùng và SL chuẩn thu (nền vàng); SL thất thoát, tỷ lệ tự tính. Kỳ chỉ có tỷ lệ thì gõ thẳng vào cột TL TT. Năm báo cáo N = kỳ 02/N đến kỳ 01/N+1 (tháng 1 đến 12/N), luỹ kế cộng cả 12 kỳ. Cột Ghi chú ghi cho từng vùng trong kỳ, tự đưa vào phần ghi chú báo cáo.", out sub);
            sub.MaximumSize = new Size(Ui.S(1100), 0);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = Ui.Pad(0, 2, 0, 8) };
            cboDoi = Ui.MakeCombo(190);
            cboNam = Ui.MakeCombo(110);
            cboXem = Ui.MakeCombo(300);
            cboDoi.Margin = cboNam.Margin = cboXem.Margin = Ui.Pad(0, 4, 8, 0);
            bar.Controls.Add(cboDoi);
            bar.Controls.Add(cboNam);
            bar.Controls.Add(cboXem);
            bTaoKy = Ui.MakeButton("+ Tạo kỳ mới", true);
            bTaoKy.Margin = Ui.Pad(0, 2, 8, 0);
            bTaoKy.Click += (s, e) => TaoKy();
            bar.Controls.Add(bTaoKy);
            var bVung = Ui.MakeButton("Thêm / sửa vùng…", false);
            var menuVung = new ContextMenuStrip { Font = Ui.Base };
            menuVung.Items.Add("Thêm DMZ vào vùng DMA của dòng đang chọn", null, (s, e) => ThemDmz());
            menuVung.Items.Add("Thêm vùng DMA mới…", null, (s, e) => ThemVungMoi());
            menuVung.Items.Add("Sửa tên / số hộ / thông tin dòng đang chọn…", null, (s, e) => SuaDongChon());
            menuVung.Items.Add("Xoá dòng đang chọn…", null, (s, e) => XoaDongChon());
            menuVung.Items.Add(new ToolStripSeparator());
            menuVung.Items.Add("Bảng thông tin tất cả vùng (thêm, xoá, đổi thứ tự)…", null, (s, e) => SuaVung());
            bVung.Click += (s, e) => menuVung.Show(bVung, new Point(0, bVung.Height));
            var bGc = Ui.MakeButton("Ghi chú báo cáo…", false);
            bGc.Click += (s, e) => SuaGhiChu();
            var bNhap = Ui.MakeButton("Nhập từ Excel…", false);
            bNhap.Click += (s, e) => NhapExcel();
            var bXuat = Ui.MakeButton("Xuất file nhập liệu Excel…", false);
            bXuat.Click += (s, e) =>
            {
                if (Doi == 0) return;
                XuatExcel.LuuSo(FindForm(), phien, FileDma.SoNhapLieu(Dl, phien.Dl, Doi, Nam), "Nhap lieu that thoat DMA " + FileDma.TenDoiNgan(phien.Dl, Doi).Replace("Đ", "D") + " nam " + Nam);
            };
            foreach (Button b in new[] { bVung, bGc, bNhap, bXuat }) { b.Margin = Ui.Pad(0, 2, 8, 0); bar.Controls.Add(b); }

            grid = new LuoiNhap { Dock = DockStyle.Fill };
            grid.CoTheSua = CoTheSua;
            grid.GhiO = (r, c, v) => GhiSo(r, c, v);
            grid.GhiChuO = (r, c, t) => GhiChu(r, c, t);
            grid.XongNhieuO = () => { Luu(); NapGiaTri(); };
            grid.CellParsing += Grid_CellParsing;
            grid.CellEndEdit += (s, e) => NapGiaTri();
            grid.CellFormatting += Grid_CellFormatting;
            grid.DataError += (s, e) => { e.ThrowException = false; };
            grid.CellMouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && e.ColumnIndex >= 0)
                    try { grid.CurrentCell = grid.Rows[e.RowIndex].Cells[e.ColumnIndex]; } catch (Exception) { }
            };
            grid.ContextMenuStrip = menuVung;

            lblTom = Ui.MakeLabel("", Ui.Small, Ui.Muted);
            lblTom.Dock = DockStyle.Bottom;
            lblTom.Padding = Ui.Pad(0, 6, 0, 0);

            Controls.Add(grid);
            Controls.Add(lblTom);
            Controls.Add(bar);
            Controls.Add(header);

            cboDoi.SelectedIndexChanged += (s, e) => { if (dangNap) return; dangNap = true; ChonDma.NapNam(phien, cboNam, Doi, 0); NapXem(0); dangNap = false; NapLuoi(); };
            cboNam.SelectedIndexChanged += (s, e) => { if (dangNap) return; dangNap = true; NapXem(Xem); dangNap = false; NapLuoi(); };
            cboXem.SelectedIndexChanged += (s, e) => { if (!dangNap) NapLuoi(); };
        }

        public void KhiHien()
        {
            dangNap = true;
            int doi = Doi, nam = Nam, xem = Xem;
            ChonDma.NapDoi(phien, cboDoi, doi);
            ChonDma.NapNam(phien, cboNam, Doi, doi == Doi ? nam : 0);
            NapXem(doi == Doi ? xem : 0);
            dangNap = false;
            NapLuoi();
        }

        public void KetThucSua()
        {
            if (grid.IsCurrentCellInEditMode) grid.EndEdit();
        }

        void NapXem(int giu)
        {
            cboXem.Items.Clear();
            int kyCuoi = 0;
            var vung = Dl.CuaDoi(Doi);
            for (int ky = 1; ky <= 12; ky++)
            {
                cboXem.Items.Add(new MucChon<int>(ky, "Nhập theo kỳ: " + FileDma.TenKyBc(Nam, ky) + " (tháng " + FileDma.TenThangBc(Nam, ky) + ")"));
                if (Dl.CoKyBc(Doi, Nam, ky)) kyCuoi = ky;
            }
            foreach (var v in vung)
                cboXem.Items.Add(new MucChon<int>(-v.Id, "Cả năm một vùng: " + (v.Loai == LoaiVungDma.TongDoi ? FileDma.TenDoiDai(phien.Dl, Doi) : v.TenHien)));
            int muon = giu != 0 ? giu : Math.Max(1, kyCuoi);
            int chon = 0;
            for (int i = 0; i < cboXem.Items.Count; i++) if (((MucChon<int>)cboXem.Items[i]).GiaTri == muon) chon = i;
            if (cboXem.Items.Count > 0) cboXem.SelectedIndex = chon;
        }

        bool TheoKy { get { return Xem > 0; } }

        /// <summary>Kỳ kế tiếp sau kỳ cuối đã có số / đã tạo của đội (qua kỳ 12 thì sang kỳ 01 năm sau).</summary>
        void KyKeTiep(out int nam, out int ky)
        {
            Dl.KyCuoi(Doi, out nam, out ky);
            if (nam == 0) { nam = phien.KyChon != null ? phien.KyChon.Nam : DateTime.Today.Year; ky = 1; return; }
            if (++ky > 12) { ky = 1; nam++; }
        }

        void CapNhatNutTaoKy()
        {
            if (Doi == 0) { bTaoKy.Enabled = false; return; }
            int nam, ky;
            KyKeTiep(out nam, out ky);
            bTaoKy.Enabled = true;
            bTaoKy.Text = "+ Tạo " + FileDma.TenKy(nam, ky) + " (tháng " + FileDma.TenThang(nam, ky) + ")";
        }

        void TaoKy()
        {
            if (Doi == 0) return;
            KetThucSua();
            int nam, ky;
            KyKeTiep(out nam, out ky);
            Dl.MoKy(Doi, nam, ky);
            Luu();
            dangNap = true;
            ChonDma.NapNam(phien, cboNam, Doi, DuLieuDma.NamBc(nam, ky));
            NapXem(DuLieuDma.ViTri(ky));
            dangNap = false;
            NapLuoi();
            Ui.Info(FindForm(), "Đã tạo " + FileDma.TenKy(nam, ky) + " (sản lượng tháng " + FileDma.TenThang(nam, ky) + ") cho " + FileDma.TenDoiDai(phien.Dl, Doi)
                + ".\nNhập SL cấp vào vùng và SL chuẩn thu vào các ô nền vàng; Enter xuống ô kế tiếp, Ctrl+V dán khối số từ Excel."
                + (ky == 1 ? "\nKỳ 01/" + nam + " (sản lượng tháng 12/" + (nam - 1) + ") là kỳ cuối của năm báo cáo " + (nam - 1) + " (kỳ 02/" + (nam - 1) + " đến kỳ 01/" + nam + ")." : ""));
        }

        void NapLuoi()
        {
            grid.SuspendLayout();
            grid.Rows.Clear();
            grid.Columns.Clear();
            dong = Dl.CuaDoi(Doi);
            if (TheoKy)
            {
                grid.Columns.Add(Ui.Col("Vùng DMA", 230, false));
                grid.Columns.Add(Ui.Col("DMZ", 250, false));
                grid.Columns.Add(Ui.Col("Số hộ KH", 80, true));
                grid.Columns.Add(Ui.Col("SL cấp vào vùng (m³)", 120, true));
                grid.Columns.Add(Ui.Col("SL chuẩn thu (m³)", 120, true));
                grid.Columns.Add(Ui.Col("SL thất thoát (m³)", 110, true));
                grid.Columns.Add(Ui.Col("TL TT (%)", 80, true));
                grid.Columns.Add(Ui.Col("TL kỳ trước (%)", 90, true));
                grid.Columns.Add(Ui.Col("Tăng / giảm (điểm %)", 95, true));
                grid.Columns.Add(Ui.Col("TL luỹ kế (%)", 90, true));
                grid.Columns.Add(Ui.Col("Ghi chú", 260, false));
                grid.Columns[0].Frozen = true;
                grid.Columns[1].Frozen = true;
                string dmaTruoc = null;
                foreach (var v in dong)
                {
                    bool doi = v.Loai == LoaiVungDma.TongDoi;
                    string dma = doi ? "" : (v.Dma == dmaTruoc ? "" : v.Dma);
                    dmaTruoc = doi ? null : v.Dma;
                    grid.Rows.Add(dma, doi ? "Tổng " + FileDma.TenDoiDai(phien.Dl, Doi) : v.Dmz, So.Hien(Dl.SoHo(v), 0));
                }
            }
            else
            {
                grid.Columns.Add(Ui.Col("Tháng", 90, false));
                grid.Columns.Add(Ui.Col("Kỳ hoá đơn", 110, false));
                grid.Columns.Add(Ui.Col("SL cấp vào vùng (m³)", 140, true));
                grid.Columns.Add(Ui.Col("SL chuẩn thu (m³)", 140, true));
                grid.Columns.Add(Ui.Col("SL thất thoát (m³)", 130, true));
                grid.Columns.Add(Ui.Col("TL TT (%)", 100, true));
                grid.Columns.Add(Ui.Col("Ghi chú", 320, false));
                for (int ky = 1; ky <= 12; ky++) grid.Rows.Add(FileDma.TenThangBc(Nam, ky), FileDma.TenKyBc(Nam, ky));
                grid.Rows.Add("Luỹ kế năm " + Nam, "");
            }
            grid.ResumeLayout();
            CapNhatNutTaoKy();
            NapGiaTri();
            if (grid.RowCount > 0) grid.DenONhap(0, TheoKy ? 3 : 2);
        }

        /// <summary>Ô (r, c) là vùng nào, kỳ nào, trường nào (0 cấp vào, 1 chuẩn thu, 2 tỷ lệ; -1 không nhập).</summary>
        bool Muc(int r, int c, out VungDmaSx v, out int ky, out int truong)
        {
            v = null; ky = 0; truong = -1;
            if (TheoKy)
            {
                if (r < 0 || r >= dong.Count) return false;
                v = dong[r]; ky = Xem;
                truong = c == 3 ? 0 : c == 4 ? 1 : c == 6 ? 2 : c == 10 ? 3 : -1;
            }
            else
            {
                v = Dl.Vung.FirstOrDefault(x => x.Id == -Xem);
                if (v == null || r < 0 || r >= 12) return false;
                ky = r + 1;
                truong = c == 2 ? 0 : c == 3 ? 1 : c == 5 ? 2 : c == 6 ? 3 : -1;
            }
            return true;
        }

        /// <summary>Ô tên (cột Vùng DMA ở dòng đầu nhóm, cột DMZ) và số hộ sửa thẳng trên lưới (chế độ nhập theo kỳ).</summary>
        bool SuaTen(int r, int c)
        {
            if (!TheoKy || r < 0 || r >= dong.Count) return false;
            var v = dong[r];
            if (v.Loai == LoaiVungDma.TongDoi) return c == 2;
            if (c == 0) return r == 0 || dong[r - 1].Dma != v.Dma;
            return c == 1 || c == 2;
        }

        bool CoTheSua(int r, int c)
        {
            if (SuaTen(r, c)) return true;
            return CoTheSuaSo(r, c);
        }

        bool CoTheSuaSo(int r, int c)
        {
            VungDmaSx v; int ky, truong;
            if (!Muc(r, c, out v, out ky, out truong) || truong < 0) return false;
            if (truong < 2 || truong == 3) return true;
            SoDma s = Dl.LayBc(v.Id, Nam, ky);
            return s == null || s.CapVao == null || s.ChuanThu == null;
        }

        bool GhiSo(int r, int c, double? val)
        {
            if (SuaTen(r, c))
            {
                if (c != 2) return false;
                dong[r].SoHo = val;
                return true;
            }
            VungDmaSx v; int ky, truong;
            if (!Muc(r, c, out v, out ky, out truong) || truong < 0) return false;
            SoDma s = Dl.LayHoacTaoBc(v.Id, Nam, ky);
            if (truong == 3) s.GhiChu = null;   // Delete xoá ghi chú
            else if (truong == 0) s.CapVao = val;
            else if (truong == 1) s.ChuanThu = val;
            else s.TyLe = val;
            Dl.DonBc(v.Id, Nam, ky);
            return true;
        }

        void Luu()
        {
            try { phien.Dma.Luu(); }
            catch (Exception ex) { Ui.Error(FindForm(), "Không lưu được số liệu thất thoát DMA:\n" + ex.Message); }
        }

        void Grid_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            string text = e.Value == null ? "" : e.Value.ToString();
            if (SuaTen(e.RowIndex, e.ColumnIndex) && e.ColumnIndex < 2)
            {
                var vu = dong[e.RowIndex];
                string ten = text.Trim();
                if (ten.Length == 0) { grid.GiuO = true; Ui.Error(FindForm(), "Tên không được để trống."); e.Value = e.ColumnIndex == 0 ? vu.Dma : vu.Dmz; e.ParsingApplied = true; return; }
                if (e.ColumnIndex == 0) { string cu = vu.Dma; foreach (var x in Dl.CuaDoi(Doi)) if (x.Dma == cu && x.Loai != LoaiVungDma.TongDoi) x.Dma = ten; }
                else vu.Dmz = ten;
                Luu();
                e.Value = ten;
                e.ParsingApplied = true;
                BeginInvoke(new Action(() => { dangNap = true; NapXem(Xem); dangNap = false; }));
                return;
            }
            if (GhiChu(e.RowIndex, e.ColumnIndex, text))
            {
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
            GhiSo(e.RowIndex, e.ColumnIndex, v);
            Luu();
            e.Value = v.HasValue ? So.Nhap(v) : "";
            e.ParsingApplied = true;
        }

        /// <summary>Ghi chú của vùng trong kỳ (cột Ghi chú); false nếu ô không phải cột ghi chú.</summary>
        bool GhiChu(int r, int c, string text)
        {
            VungDmaSx v; int ky, truong;
            if (!Muc(r, c, out v, out ky, out truong) || truong != 3) return false;
            SoDma s = Dl.LayHoacTaoBc(v.Id, Nam, ky);
            string t = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            s.GhiChu = t.Length == 0 ? null : t;
            Dl.DonBc(v.Id, Nam, ky);
            return true;
        }

        static string Sl(double? v) { return So.Hien(v, 0); }
        static string Tl(double? v) { return So.Hien(v, 2); }

        void NapGiaTri()
        {
            int nam = Nam;
            if (TheoKy)
            {
                int ky = Xem;
                int coSo = 0;
                for (int r = 0; r < dong.Count; r++)
                {
                    var v = dong[r];
                    KqDma k = Dl.TinhBc(v.Id, nam, ky);
                    KqDma t = ky > 1 ? Dl.TinhBc(v.Id, nam, ky - 1) : Dl.TinhBc(v.Id, nam - 1, 12);
                    KqDma l = Dl.LuyKe(v.Id, nam, ky);
                    var row = grid.Rows[r];
                    row.Cells[3].Value = Sl(k.CapVao);
                    row.Cells[4].Value = Sl(k.ChuanThu);
                    row.Cells[5].Value = Sl(k.ThatThoat);
                    row.Cells[6].Value = Tl(k.TyLe);
                    row.Cells[6].Tag = k.TyLe;
                    row.Cells[7].Value = Tl(t.TyLe);
                    double? lech = k.TyLe.HasValue && t.TyLe.HasValue ? k.TyLe - t.TyLe : null;
                    row.Cells[8].Value = lech.HasValue ? (lech.Value > 0 ? "+" : "") + So.Hien(lech, 2) : "";
                    row.Cells[8].Tag = lech;
                    row.Cells[9].Value = Tl(l.TyLe);
                    row.Cells[9].Tag = l.TyLe;
                    SoDma sg = Dl.LayBc(v.Id, nam, ky);
                    row.Cells[10].Value = sg == null ? "" : sg.GhiChu ?? "";
                    if (k.CoSo) coSo++;
                }
                lblTom.Text = FileDma.TenKyBc(nam, ky) + ": " + coSo + "/" + dong.Count + " vùng đã có số. Dòng nền xanh là đồng hồ tổng (Tổng DMA, toàn đội). Ctrl+V dán khối số từ Excel, Delete xoá ô.";
            }
            else
            {
                var v = Dl.Vung.FirstOrDefault(x => x.Id == -Xem);
                if (v == null) return;
                for (int ky = 1; ky <= 13; ky++)
                {
                    KqDma k = ky <= 12 ? Dl.TinhBc(v.Id, nam, ky) : Dl.LuyKe(v.Id, nam, 12);
                    var row = grid.Rows[ky - 1];
                    row.Cells[2].Value = Sl(k.CapVao);
                    row.Cells[3].Value = Sl(k.ChuanThu);
                    row.Cells[4].Value = Sl(k.ThatThoat);
                    row.Cells[5].Value = Tl(k.TyLe);
                    row.Cells[5].Tag = k.TyLe;
                    SoDma sg = ky <= 12 ? Dl.LayBc(v.Id, nam, ky) : null;
                    row.Cells[6].Value = sg == null ? "" : sg.GhiChu ?? "";
                }
                lblTom.Text = (v.Loai == LoaiVungDma.TongDoi ? FileDma.TenDoiDai(phien.Dl, Doi) : v.Dma + " / " + v.Dmz)
                    + (Dl.SoHo(v).HasValue ? " - " + So.Hien(Dl.SoHo(v), 0) + " hộ" : "") + (string.IsNullOrEmpty(v.KichCo) ? "" : ", TLK " + v.KichCo)
                    + ". Luỹ kế năm cộng kỳ 02 đến kỳ 01 năm sau (tháng 1 đến 12).";
            }
            grid.Invalidate();
        }

        void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            int r = e.RowIndex, c = e.ColumnIndex;
            bool tong = false, doi = false, lk = false;
            if (TheoKy && r < dong.Count) { tong = dong[r].LaTong; doi = dong[r].Loai == LoaiVungDma.TongDoi; }
            if (!TheoKy && r == 12) lk = true;
            if (tong || lk) e.CellStyle.BackColor = doi || lk ? Ui.GroupRow : Ui.AreaRow;
            if (tong || lk) e.CellStyle.Font = Ui.BaseBold;
            if (CoTheSuaSo(r, c)) e.CellStyle.BackColor = Ui.Input;
            object tag = grid.Rows[r].Cells[c].Tag;
            if (tag is double && (double)tag < 0) e.CellStyle.ForeColor = Ui.Danger;
            if (TheoKy && c == 8 && tag is double) e.CellStyle.ForeColor = (double)tag > 0 ? Ui.Danger : Ui.Success;
            if ((TheoKy && c == 6) || (!TheoKy && c == 5)) e.CellStyle.Font = Ui.BaseBold;
        }

        // ------------------------------------------------------------------ thông tin vùng, ghi chú, Excel

        void SuaVung()
        {
            if (Doi == 0) return;
            KetThucSua();
            if (ThongTinVungForm.Sua(FindForm(), phien, Doi))
            {
                Luu();
                dangNap = true;
                NapXem(Xem);
                dangNap = false;
                NapLuoi();
            }
        }

        VungDmaSx DongChon
        {
            get
            {
                if (!TheoKy) return Dl.Vung.FirstOrDefault(x => x.Id == -Xem);
                if (grid.CurrentCell == null || grid.CurrentCell.RowIndex >= dong.Count) return null;
                return dong[grid.CurrentCell.RowIndex];
            }
        }

        void SauKhiDoiVung(VungDmaSx chon)
        {
            Luu();
            dangNap = true;
            NapXem(Xem);
            dangNap = false;
            NapLuoi();
            if (chon != null && TheoKy)
            {
                int r = dong.IndexOf(chon);
                if (r >= 0) try { grid.CurrentCell = grid.Rows[r].Cells[1]; } catch (Exception) { }
            }
        }

        /// <summary>Chèn [v] vào danh sách vùng của đội ngay sau [sau] (null = trước dòng tổng đội / cuối).</summary>
        void Chen(VungDmaSx v, VungDmaSx sau)
        {
            v.Id = Dl.CapId();
            v.DoiId = Doi;
            int i;
            if (sau != null) i = Dl.Vung.IndexOf(sau) + 1;
            else
            {
                var td = Dl.CuaDoi(Doi).FirstOrDefault(x => x.Loai == LoaiVungDma.TongDoi);
                i = td != null ? Dl.Vung.IndexOf(td) : Dl.Vung.FindLastIndex(x => x.DoiId == Doi) + 1;
                if (i <= 0) i = Dl.Vung.Count;
            }
            Dl.Vung.Insert(Math.Max(0, Math.Min(i, Dl.Vung.Count)), v);
        }

        static bool HopThoaiVung(IWin32Window owner, string tieuDe, VungDmaSx v, bool suaDma)
        {
            var f = new HopThoai(tieuDe, 380);
            var tDma = f.Them("Vùng DMA", HopThoai.O(v.Dma));
            tDma.Enabled = suaDma;
            var tDmz = f.Them("DMZ / đồng hồ", HopThoai.O(v.Dmz));
            var tHo = f.Them("Số hộ KH", HopThoai.O(v.SoHo.HasValue ? So.Hien(v.SoHo, 0) : ""));
            var tKc = f.Them("Kích cỡ TLK", HopThoai.O(v.KichCo));
            var tVt = f.Them("Vị trí lắp", HopThoai.O(v.ViTri));
            var tGc = f.Them("Ghi chú", HopThoai.O(v.GhiChu));
            var cLoai = f.Them("Loại dòng", HopThoai.Chon("Vùng (DMZ)", "Tổng DMA (đồng hồ tổng của vùng)"));
            cLoai.SelectedIndex = v.Loai == LoaiVungDma.TongDma ? 1 : 0;
            cLoai.Enabled = v.Loai != LoaiVungDma.TongDoi;
            double? ho = null;
            f.KiemTra = () =>
            {
                if (tDma.Text.Trim().Length == 0 && tDmz.Text.Trim().Length == 0) return "Nhập tên vùng DMA hoặc DMZ.";
                if (!So.TryDoc(tHo.Text, out ho)) return "Số hộ không phải là số.";
                return null;
            };
            using (f) if (f.ShowDialog(owner) != DialogResult.OK) return false;
            v.Dma = tDma.Text.Trim().Length == 0 ? tDmz.Text.Trim() : tDma.Text.Trim();
            v.Dmz = tDmz.Text.Trim();
            v.SoHo = ho;
            v.KichCo = tKc.Text.Trim(); v.ViTri = tVt.Text.Trim(); v.GhiChu = tGc.Text.Trim();
            if (v.Loai != LoaiVungDma.TongDoi) v.Loai = cLoai.SelectedIndex == 1 ? LoaiVungDma.TongDma : LoaiVungDma.Vung;
            return true;
        }

        void ThemDmz()
        {
            if (Doi == 0) return;
            KetThucSua();
            VungDmaSx c = DongChon;
            if (c == null || c.Loai == LoaiVungDma.TongDoi) { ThemVungMoi(); return; }
            var v = new VungDmaSx { Dma = c.Dma };
            if (!HopThoaiVung(FindForm(), "Thêm DMZ vào " + c.Dma, v, false)) return;
            // đặt trước dòng "Tổng DMA" của vùng (nếu dòng đang chọn là dòng tổng)
            var nhom = Dl.CuaDoi(Doi).Where(x => x.Dma == c.Dma && x.Loai != LoaiVungDma.TongDoi).ToList();
            VungDmaSx sau = c.Loai == LoaiVungDma.TongDma ? (nhom.IndexOf(c) > 0 ? nhom[nhom.IndexOf(c) - 1] : null) : c;
            if (sau == null) { v.Id = Dl.CapId(); v.DoiId = Doi; Dl.Vung.Insert(Dl.Vung.IndexOf(c), v); }
            else Chen(v, sau);
            SauKhiDoiVung(v);
        }

        void ThemVungMoi()
        {
            if (Doi == 0) return;
            KetThucSua();
            int so = Dl.NhomDma(Doi).Count + 1;
            var v = new VungDmaSx { Dma = so + ". ", Dmz = "" };
            if (!HopThoaiVung(FindForm(), "Thêm vùng DMA mới - " + FileDma.TenDoiDai(phien.Dl, Doi), v, true)) return;
            if (v.Dmz.Length == 0) v.Dmz = v.Dma;
            Chen(v, null);
            SauKhiDoiVung(v);
        }

        void SuaDongChon()
        {
            KetThucSua();
            VungDmaSx c = DongChon;
            if (c == null) return;
            string cu = c.Dma;
            if (!HopThoaiVung(FindForm(), "Sửa dòng " + c.TenHien, c, c.Loai != LoaiVungDma.TongDoi)) return;
            if (c.Dma != cu && c.Loai != LoaiVungDma.TongDoi)
                foreach (var x in Dl.CuaDoi(Doi)) if (x.Dma == cu && x.Loai != LoaiVungDma.TongDoi) x.Dma = c.Dma;
            SauKhiDoiVung(c);
        }

        void XoaDongChon()
        {
            KetThucSua();
            VungDmaSx c = DongChon;
            if (c == null) return;
            if (!Ui.Confirm(FindForm(), "Xoá dòng \"" + c.TenHien + "\" (" + c.Dma + ") cùng toàn bộ số liệu các kỳ của dòng này?")) return;
            Dl.XoaVung(c.Id);
            SauKhiDoiVung(null);
        }

        void SuaGhiChu()
        {
            if (Doi == 0) return;
            var f = new HopThoai("Ghi chú báo cáo thất thoát DMA - " + FileDma.TenDoiDai(phien.Dl, Doi) + " năm " + Nam, 640);
            var t = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Height = Ui.S(240), Font = Ui.Base, AcceptsReturn = true, WordWrap = true };
            t.Text = string.Join("\r\n", Dl.LayGhiChu(Doi, Nam));
            f.ThemGhiChu("Mỗi dòng một ghi chú; in ở cuối báo cáo Tổng hợp tỷ lệ thất thoát (dòng \"Ghi chú:\").");
            f.Them(null, t);
            using (f)
            {
                f.AcceptButton = null;
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            Dl.DatGhiChu(Doi, Nam, t.Text.Replace("\r\n", "\n").Split('\n'));
            Luu();
        }

        void NhapExcel()
        {
            if (Doi == 0) return;
            KetThucSua();
            using (var d = new OpenFileDialog { Filter = "File nhập liệu thất thoát DMA (*.xlsx)|*.xlsx", Title = "Chọn file nhập liệu thất thoát DMA" })
            {
                if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
                if (!Ui.Confirm(FindForm(), "Nạp file vào " + FileDma.TenDoiDai(phien.Dl, Doi) + "?\n\nDanh sách vùng của đội sẽ theo file (vùng trùng tên giữ số các năm khác), số liệu và ghi chú của năm trong file (ô B2 trang \"Nhập liệu\") được thay bằng số trong file.")) return;
                try
                {
                    FileDma.KetQuaNhap kq = FileDma.Nhap(d.FileName, Dl, Doi);
                    Luu();
                    dangNap = true;
                    ChonDma.NapNam(phien, cboNam, Doi, kq.Nam);
                    NapXem(0);
                    dangNap = false;
                    NapLuoi();
                    Ui.Info(FindForm(), "Đã nạp. " + kq.TomTat());
                }
                catch (Exception ex)
                {
                    Ui.Error(FindForm(), "Không nạp được file:\n" + ex.Message);
                }
            }
        }
    }

    // ====================================================================================================
    /// <summary>Sửa danh sách vùng DMA / DMZ của một đội: thêm dòng, xoá, đổi thứ tự (như cấu trúc bên phần mềm thất thoát).</summary>
    class ThongTinVungForm : Form
    {
        readonly DataGridView g;
        static readonly string[] TenLoai = { "Vùng (DMZ)", "Tổng DMA", "Tổng đội" };

        public static bool Sua(IWin32Window owner, PhienLam p, int doi)
        {
            using (var f = new ThongTinVungForm(p, doi))
                return f.ShowDialog(owner) == DialogResult.OK;
        }

        readonly PhienLam phien;
        readonly int doi;

        ThongTinVungForm(PhienLam p, int doi)
        {
            phien = p;
            this.doi = doi;
            Text = "Thông tin vùng DMA - " + FileDma.TenDoiDai(p.Dl, doi);
            Font = Ui.Base;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(Ui.S(1240), Ui.S(720));
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Ui.Surface;
            Padding = Ui.Pad(12);

            g = new DataGridView { Dock = DockStyle.Fill };
            Ui.StyleGrid(g);
            g.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
            g.SelectionMode = DataGridViewSelectionMode.CellSelect;
            g.Columns.Add(Ui.Col("Vùng DMA", 250, false));
            g.Columns.Add(Ui.Col("DMZ / đồng hồ", 270, false));
            var loai = new DataGridViewComboBoxColumn { HeaderText = "Loại dòng", Width = Ui.S(120), FlatStyle = FlatStyle.Flat, DisplayStyleForCurrentCellOnly = true };
            loai.Items.AddRange(TenLoai);
            g.Columns.Add(loai);
            g.Columns.Add(Ui.Col("Số hộ KH", 80, true));
            g.Columns.Add(Ui.Col("Kích cỡ TLK", 110, false));
            g.Columns.Add(Ui.Col("Vị trí lắp", 170, false));
            g.Columns.Add(Ui.Col("Ghi chú", 240, false));
            foreach (DataGridViewColumn c in g.Columns) c.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            g.DataError += (s, e) => { e.ThrowException = false; };
            g.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                string l = g.Rows[e.RowIndex].Cells[2].Value as string;
                if (l != null && l != TenLoai[0]) { e.CellStyle.BackColor = Ui.AreaRow; e.CellStyle.Font = Ui.BaseBold; }
            };
            foreach (var v in p.Dma.Dl.CuaDoi(doi)) ThemDong(g.RowCount, v);

            var nut = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = Ui.Pad(0, 10, 0, 0) };
            var bThem = Ui.MakeButton("+ Thêm dòng dưới dòng đang chọn", true);
            bThem.Click += (s, e) =>
            {
                g.EndEdit();
                int r = g.CurrentCell == null ? g.RowCount - 1 : g.CurrentCell.RowIndex;
                string dma = r >= 0 ? (g.Rows[r].Cells[0].Value as string ?? "") : "";
                if (r >= 0 && (g.Rows[r].Cells[2].Value as string) == TenLoai[2]) { r--; dma = ""; }
                int moi = ThemDong(r + 1, new VungDmaSx { Dma = dma, Dmz = "", Loai = LoaiVungDma.Vung });
                g.CurrentCell = g.Rows[moi].Cells[1];
                g.BeginEdit(true);
            };
            var bXoa = Ui.MakeButton("Xoá dòng", false);
            bXoa.Click += (s, e) =>
            {
                if (g.CurrentCell == null) return;
                int r = g.CurrentCell.RowIndex;
                if (!Ui.Confirm(this, "Xoá dòng \"" + (g.Rows[r].Cells[1].Value ?? g.Rows[r].Cells[0].Value) + "\"? Số liệu của dòng này cũng bị xoá khi bấm Lưu.")) return;
                g.Rows.RemoveAt(r);
            };
            var bLen = Ui.MakeButton("▲ Lên", false);
            bLen.Click += (s, e) => Doi(-1);
            var bXuong = Ui.MakeButton("▼ Xuống", false);
            bXuong.Click += (s, e) => Doi(1);
            var huy = Ui.MakeButton("Huỷ", false);
            huy.DialogResult = DialogResult.Cancel;
            var ok = Ui.MakeButton("Lưu", true);
            ok.Click += (s, e) => { if (Luu()) DialogResult = DialogResult.OK; };
            foreach (Button b in new[] { bThem, bXoa, bLen, bXuong }) nut.Controls.Add(b);
            nut.Controls.Add(new Label { Width = Ui.S(80) });
            nut.Controls.Add(ok);
            nut.Controls.Add(huy);
            CancelButton = huy;

            var ghi = Ui.MakeLabel("Các DMZ cùng một vùng DMA ghi cùng tên ở cột \"Vùng DMA\" và nằm liền nhau. Dòng \"Tổng DMA\" là đồng hồ tổng của vùng DMA (in đậm, nền xanh trong báo cáo); dòng \"Tổng đội\" là toàn đội (SL phát ra), để trống số hộ thì tự cộng. Dòng mới có ngay ở trang nhập liệu và báo cáo.", Ui.Small, Ui.Muted);
            ghi.Dock = DockStyle.Top;
            ghi.MaximumSize = new Size(Ui.S(1200), 0);
            ghi.Padding = Ui.Pad(0, 0, 0, 8);
            Controls.Add(g);
            Controls.Add(ghi);
            Controls.Add(nut);
        }

        int ThemDong(int r, VungDmaSx v)
        {
            g.Rows.Insert(r, v.Dma, v.Dmz, TenLoai[(int)v.Loai], v.SoHo.HasValue ? So.Hien(v.SoHo, 0) : "", v.KichCo, v.ViTri, v.GhiChu);
            g.Rows[r].Tag = v.Id;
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

        bool Luu()
        {
            g.EndEdit();
            DuLieuDma dl = phien.Dma.Dl;
            var moi = new List<VungDmaSx>();
            foreach (DataGridViewRow row in g.Rows)
            {
                string dma = ((row.Cells[0].Value as string) ?? "").Trim();
                string dmz = ((row.Cells[1].Value as string) ?? "").Trim();
                int loai = Array.IndexOf(TenLoai, row.Cells[2].Value as string);
                if (dma.Length == 0 && dmz.Length == 0) continue;
                double? ho;
                string sho = (row.Cells[3].Value ?? "").ToString();
                if (!So.TryDoc(sho, out ho)) { Ui.Error(this, "Số hộ \"" + sho + "\" không phải là số (dòng " + (row.Index + 1) + ")."); return false; }
                int id = row.Tag is int ? (int)row.Tag : 0;
                var cu = dl.Vung.FirstOrDefault(x => x.Id == id && id > 0);
                moi.Add(new VungDmaSx
                {
                    Id = cu != null ? id : 0,
                    DoiId = doi,
                    Dma = dma.Length == 0 ? dmz : dma,
                    Dmz = dmz,
                    Loai = (LoaiVungDma)Math.Max(0, loai),
                    SoHo = ho,
                    KichCo = ((row.Cells[4].Value as string) ?? "").Trim(),
                    ViTri = ((row.Cells[5].Value as string) ?? "").Trim(),
                    GhiChu = ((row.Cells[6].Value as string) ?? "").Trim()
                });
            }
            if (moi.Count(v => v.Loai == LoaiVungDma.TongDoi) > 1) { Ui.Error(this, "Chỉ được một dòng \"Tổng đội\"."); return false; }
            var cuDoi = dl.CuaDoi(doi);
            var giu = new HashSet<int>(moi.Where(v => v.Id > 0).Select(v => v.Id));
            var xoa = cuDoi.Where(v => !giu.Contains(v.Id)).ToList();
            if (xoa.Count > 0 && !Ui.Confirm(this, "Xoá " + xoa.Count + " dòng cùng số liệu của các dòng đó?\n" + string.Join("\n", xoa.Select(v => "- " + v.TenHien).Take(10)))) return false;
            int viTri = dl.Vung.FindIndex(x => x.DoiId == doi);
            if (viTri < 0) viTri = dl.Vung.Count;
            foreach (var v in xoa) dl.XoaVung(v.Id);
            dl.Vung.RemoveAll(v => v.DoiId == doi);
            viTri = Math.Min(viTri, dl.Vung.Count);
            foreach (var v in moi) if (v.Id == 0) v.Id = dl.CapId();
            // tổng đội luôn ở cuối
            var td = moi.FirstOrDefault(v => v.Loai == LoaiVungDma.TongDoi);
            if (td != null) { moi.Remove(td); moi.Add(td); }
            dl.Vung.InsertRange(viTri, moi);
            return true;
        }
    }

    // ====================================================================================================
    /// <summary>Báo cáo thất thoát DMA: Tổng hợp tỷ lệ, Số liệu chi tiết, file nhập liệu — xem trước, in, xuất Excel.</summary>
    public class DmaBaoCaoPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly ComboBox cboDoi, cboNam;
        readonly PictureBox anh;
        readonly Panel khungAnh;
        bool dangNap;

        int Doi { get { return ChonDma.Gia(cboDoi); } }
        int Nam { get { return ChonDma.Gia(cboNam); } }

        public DmaBaoCaoPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            Label sub;
            var header = Ui.PageHeader("Báo cáo thất thoát vùng DMA",
                "Theo mẫu \"Thất thoát Đ1\": Tổng hợp tỷ lệ thất thoát (vùng DMA × DMZ, 12 kỳ, luỹ kế, ghi chú) và Số liệu chi tiết (SL cấp vào, chuẩn thu, thất thoát, tỷ lệ từng kỳ). Khổ A4 ngang, tỷ lệ âm chữ đỏ.", out sub);
            sub.MaximumSize = new Size(Ui.S(1100), 0);
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(0, 2, 0, 8) };
            cboDoi = Ui.MakeCombo(190);
            cboNam = Ui.MakeCombo(110);
            cboDoi.Margin = cboNam.Margin = Ui.Pad(0, 4, 8, 0);
            bar.Controls.Add(cboDoi);
            bar.Controls.Add(cboNam);

            var list = new FlowLayoutPanel { Dock = DockStyle.Left, Width = Ui.S(560), FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
            list.Controls.Add(The("Tổng hợp tỷ lệ thất thoát", "Một trang: các vùng DMA, DMZ, số hộ, kích cỡ TLK, tỷ lệ thất thoát kỳ 1 đến kỳ 12, luỹ kế năm, cột tổng đội và ghi chú.",
                () => Mot(true, false)));
            list.Controls.Add(The("Bảng tổng hợp tỷ lệ thất thoát nước năm", "Theo mẫu phòng: mỗi DMZ một dòng, tỷ lệ từng tháng (kèm kỳ HĐ) đến tháng báo cáo, phát ra / chuẩn thu tháng, luỹ kế, so cùng kỳ, so KH, kế hoạch năm.",
                () => Doi == 0 ? null : new List<FileXemTruoc> { new FileXemTruoc(BaoCaoDma.TenFileBangNam(phien.Dl, Doi, Nam), BaoCaoDma.SoBangNam(phien.Dma.Dl, phien.Dl, Doi, Nam)) }));
            list.Controls.Add(The("Số liệu chi tiết thất thoát", "Mỗi khối 3 vùng: tháng, kỳ hoá đơn, SL cấp vào vùng, SL chuẩn thu, SL thất thoát, TL TT (%), luỹ kế năm.",
                () => Mot(false, true)));
            list.Controls.Add(The("Báo cáo đầy đủ (1 file, 2 trang)", "Tổng hợp tỷ lệ và số liệu chi tiết trong cùng một file Excel.",
                () => Mot(true, true)));
            list.Controls.Add(The("File nhập liệu Excel", "Thông tin vùng, nhập liệu (ô vàng, công thức tự tính), ghi chú — điền sẵn số đã có. Gửi đội điền rồi nạp lại ở trang Nhập số liệu DMA > Nhập từ Excel.",
                () => Doi == 0 ? null : new List<FileXemTruoc> { new FileXemTruoc("Nhap lieu that thoat DMA " + FileDma.TenDoiNgan(phien.Dl, Doi).Replace("Đ", "D") + " nam " + Nam, FileDma.SoNhapLieu(phien.Dma.Dl, phien.Dl, Doi, Nam)) }));

            khungAnh = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(0xE5, 0xE8, 0xEC), Padding = Ui.Pad(10) };
            anh = new PictureBox { SizeMode = PictureBoxSizeMode.AutoSize, Location = new Point(Ui.S(10), Ui.S(10)) };
            khungAnh.Controls.Add(anh);

            Controls.Add(khungAnh);
            Controls.Add(list);
            Controls.Add(bar);
            Controls.Add(header);

            cboDoi.SelectedIndexChanged += (s, e) => { if (dangNap) return; dangNap = true; ChonDma.NapNam(phien, cboNam, Doi, 0); dangNap = false; VeAnh(); };
            cboNam.SelectedIndexChanged += (s, e) => { if (!dangNap) VeAnh(); };
        }

        List<FileXemTruoc> Mot(bool tongHop, bool chiTiet)
        {
            if (Doi == 0) return null;
            string ten = BaoCaoDma.TenFile(phien.Dl, Doi, Nam);
            if (!chiTiet) ten = ten.Replace("Bao cao that thoat DMA", "Tong hop ty le that thoat DMA");
            else if (!tongHop) ten = ten.Replace("Bao cao that thoat DMA", "Chi tiet that thoat DMA");
            return new List<FileXemTruoc> { new FileXemTruoc(ten, BaoCaoDma.TaoSo(phien.Dma.Dl, phien.Dl, Doi, Nam, tongHop, chiTiet)) };
        }

        public void KhiHien()
        {
            dangNap = true;
            int doi = Doi, nam = Nam;
            ChonDma.NapDoi(phien, cboDoi, doi);
            ChonDma.NapNam(phien, cboNam, Doi, doi == Doi ? nam : 0);
            dangNap = false;
            VeAnh();
        }

        /// <summary>Ảnh trang Tổng hợp ngay trên trang (xem nhanh).</summary>
        void VeAnh()
        {
            if (Doi == 0) return;
            try
            {
                var so = BaoCaoDma.TaoSo(phien.Dma.Dl, phien.Dl, Doi, Nam, true, false);
                string tam = Path.Combine(Path.GetTempPath(), "sxkd-dma-xem.png");
                XemTruocForm.LuuAnh(so.Trang[0], tam, 0.9f * Ui.Dpi);
                Image cu = anh.Image;
                using (var fs = new FileStream(tam, FileMode.Open, FileAccess.Read)) anh.Image = new Bitmap(Image.FromStream(fs));
                if (cu != null) cu.Dispose();
            }
            catch (Exception) { }
        }

        Control The(string ten, string moTa, Func<List<FileXemTruoc>> tao)
        {
            var card = Ui.MakeCard();
            card.Width = Ui.S(530);
            card.AutoSize = true;
            card.Margin = Ui.Pad(0, 0, 10, 10);
            var t = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
            t.Controls.Add(Ui.MakeLabel(ten, Ui.Section, Ui.Text));
            var m = Ui.MakeLabel(moTa, Ui.Small, Ui.Muted);
            m.MaximumSize = new Size(Ui.S(490), 0);
            m.Margin = Ui.Pad(0, 2, 0, 8);
            t.Controls.Add(m);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            Action<List<FileXemTruoc>> luu = ds => { if (ds != null && ds.Count > 0) XuatExcel.LuuSo(FindForm(), phien, ds[0].So, ds[0].Ten); };
            var bXem = Ui.MakeButton("👁  Xem trước", false);
            bXem.Click += (s, e) =>
            {
                List<FileXemTruoc> ds = tao();
                if (ds == null) return;
                XemTruocForm.Hien(FindForm(), ten, ds, () => luu(ds));
            };
            var b = Ui.MakeButton("Xuất Excel…", true);
            b.Click += (s, e) => luu(tao());
            row.Controls.Add(bXem);
            row.Controls.Add(b);
            t.Controls.Add(row);
            card.Controls.Add(t);
            return card;
        }
    }
}
