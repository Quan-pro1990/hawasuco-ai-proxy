using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Nhập số liệu tháng. Hai cách xem:
    /// - một đơn vị (hoặc toàn công ty): tháng này cạnh tháng trước, cùng kỳ, lũy kế, kế hoạch năm, % hoàn thành;
    /// - bảng tất cả đơn vị: mỗi đơn vị một cột, nhập cả công ty trên một màn hình.
    /// </summary>
    public class NhapPage : UserControl, ITrang
    {
        const int XemTatCa = -1, XemTatCaKv = -2;   // bảng nhiều đơn vị (xem < 0)
        // cột của cách xem 1 đơn vị
        const int cMa = 0, cTen = 1, cDvt = 2, cTruoc = 3, cNay = 4, cSoTruoc = 5, cCungKy = 6, cSoCungKy = 7, cLuyKe = 8, cKh = 9, cHt = 10, cGhiChu = 11;

        readonly PhienLam phien;
        readonly ComboBox cboKy, cboXem;
        readonly CheckBox chkThieu;
        readonly Button btnTao, btnThongTin, btnKhoa, btnXuat, btnThem, btnDong;
        readonly Label lblTrangThai;
        readonly LuoiNhap grid;
        readonly ListBox lstCanhBao;
        readonly Label lblCanhBao;
        readonly Panel trong;
        readonly ToolTip tip = new ToolTip();
        List<ChiTieu> dong = new List<ChiTieu>();
        List<int> cotDonVi = new List<int>();   // cách xem tất cả: đơn vị của từng cột số (từ cột 3)
        List<CanhBao> canhBao = new List<CanhBao>();
        bool dangNap;

        public event EventHandler MoNhapExcel;

        public NhapPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = Ui.Pad(0, 0, 0, 4) };
            var title = Ui.MakeLabel("Nhập số liệu tháng", Ui.Title, Ui.Text);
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
            cboXem = Ui.MakeCombo(210);
            cboXem.Margin = Ui.Pad(0, 7, 10, 0);
            cboXem.SelectedIndexChanged += (s, e) => { if (!dangNap) NapLuoi(); };
            tip.SetToolTip(cboXem, "Xem / nhập một đơn vị, toàn công ty, hoặc bảng tất cả đơn vị");
            top.Controls.Add(cboXem);
            var btnTram = Ui.MakeButton("Nhập theo trạm cấp nước…", false);
            btnTram.Margin = Ui.Pad(0, 4, 10, 0);
            btnTram.Click += (s, e) => { KetThucSua(); NhapTramForm.Mo(FindForm(), phien); NapLai(); };
            tip.SetToolTip(btnTram, "Nhập số từng trạm (Vị Thanh, TX. Long Mỹ, Huyện Long Mỹ, Cây Dương…) cho mọi chỉ tiêu phụ lục tách theo trạm: sản lượng, doanh thu, chăm sóc khách hàng, khách hàng theo đối tượng, hoá chất - điện");
            top.Controls.Add(btnTram);
            chkThieu = new CheckBox { Text = "Chỉ hiện ô còn thiếu", AutoSize = true, Font = Ui.Base, Margin = Ui.Pad(0, 10, 12, 0) };
            chkThieu.CheckedChanged += (s, e) => { if (!dangNap) NapLuoi(); };
            tip.SetToolTip(chkThieu, "Chỉ hiện các chỉ tiêu còn ô nhập để trống (nền cam) của tháng và đơn vị đang xem");
            top.Controls.Add(chkThieu);
            btnTao = Ui.MakeButton("+ Tạo tháng mới", true);
            btnTao.Margin = Ui.Pad(0, 4, 8, 0);
            btnTao.Click += (s, e) => TaoThang();
            top.Controls.Add(btnTao);
            btnThongTin = Ui.MakeButton("Thông tin kỳ báo cáo…", false);
            btnThongTin.Margin = Ui.Pad(0, 4, 8, 0);
            btnThongTin.Click += (s, e) => SuaThongTin();
            top.Controls.Add(btnThongTin);
            btnKhoa = Ui.MakeButton("Khoá số", false);
            btnKhoa.Margin = Ui.Pad(0, 4, 8, 0);
            btnKhoa.Click += (s, e) => DoiKhoa();
            tip.SetToolTip(btnKhoa, "Chốt số liệu tháng: không ai sửa được nữa cho tới khi mở khoá");
            top.Controls.Add(btnKhoa);
            btnXuat = Ui.MakeButton("Xuất Excel…", false);
            btnXuat.Margin = Ui.Pad(0, 4, 8, 0);
            btnXuat.Click += (s, e) => { KetThucSua(); if (phien.KyChon != null) XuatExcel.XuatBaoCaoThang(this, phien, phien.KyChon); };
            top.Controls.Add(btnXuat);
            btnDong = Ui.MakeButton("+ Thêm dòng", false);
            btnDong.Margin = Ui.Pad(0, 4, 8, 0);
            tip.SetToolTip(btnDong, "Thêm chỉ tiêu hoặc dòng tiêu đề ngay dưới dòng đang chọn (như bên phần mềm thất thoát); có ngay ở các báo cáo");
            var menuDong = new ContextMenuStrip { Font = Ui.Base };
            menuDong.Items.Add("Thêm chỉ tiêu dưới dòng đang chọn…", null, (s, e) => ThemDong(false));
            menuDong.Items.Add("Thêm dòng tiêu đề (nhóm) dưới dòng đang chọn…", null, (s, e) => ThemDong(true));
            menuDong.Items.Add(new ToolStripSeparator());
            menuDong.Items.Add("Sửa dòng đang chọn…", null, (s, e) => SuaDong());
            btnDong.Click += (s, e) => { KetThucSua(); menuDong.Show(btnDong, new Point(0, btnDong.Height)); };
            top.Controls.Add(btnDong);
            btnThem = Ui.MakeButton("⋯", false);
            btnThem.MinimumSize = new Size(Ui.S(40), Ui.S(34));
            btnThem.Margin = Ui.Pad(0, 4, 0, 0);
            var menu = new ContextMenuStrip { Font = Ui.Base };
            menu.Items.Add("Nhập số liệu từ file Excel…", null, (s, e) => { if (MoNhapExcel != null) MoNhapExcel(this, EventArgs.Empty); });
            menu.Items.Add("Tạo tháng bất kỳ…", null, (s, e) => TaoThangBatKy());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Xoá tháng đang chọn…", null, (s, e) => XoaThang());
            btnThem.Click += (s, e) => menu.Show(btnThem, new Point(0, btnThem.Height));
            top.Controls.Add(btnThem);

            lblTrangThai = Ui.MakeLabel("", Ui.Small, Ui.Muted);
            lblTrangThai.Dock = DockStyle.Top;
            lblTrangThai.AutoSize = false;
            lblTrangThai.Height = Ui.S(24);
            lblTrangThai.Padding = Ui.Pad(2, 2, 0, 0);

            grid = new LuoiNhap { Dock = DockStyle.Fill };
            grid.CoTheSua = CoTheSua;
            grid.GhiO = (r, c, v) => GhiSo(r, c, v);
            grid.XongNhieuO = () => { phien.Luu(this); NapGiaTri(); };
            grid.CellParsing += Grid_CellParsing;
            grid.CellEndEdit += (s, e) => NapGiaTri();
            grid.CellFormatting += Grid_CellFormatting;
            grid.DataError += (s, e) => { e.ThrowException = false; };

            var duoi = new Panel { Dock = DockStyle.Bottom, Height = Ui.S(150), Padding = Ui.Pad(0, 8, 0, 0) };
            lblCanhBao = Ui.MakeLabel("Kiểm tra số liệu", Ui.Section, Ui.Text);
            lblCanhBao.Dock = DockStyle.Top;
            lstCanhBao = new ListBox { Dock = DockStyle.Fill, Font = Ui.Small, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = Ui.S(20) };
            lstCanhBao.DrawItem += VeCanhBao;
            lstCanhBao.DoubleClick += (s, e) => DenCanhBao();
            lstCanhBao.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) DenCanhBao(); };
            duoi.Controls.Add(lstCanhBao);
            duoi.Controls.Add(lblCanhBao);

            trong = Ui.MakeCard();
            trong.Dock = DockStyle.Fill;
            var tl = Ui.MakeLabel("Chưa có tháng nào.\n\nBấm \"+ Tạo tháng mới\" để bắt đầu nhập số liệu, hoặc nhập từ file Excel (nút ⋯).", Ui.Base, Ui.Muted);
            tl.Margin = Ui.Pad(8);
            trong.Controls.Add(tl);

            Controls.Add(grid);
            Controls.Add(trong);
            Controls.Add(duoi);
            Controls.Add(lblTrangThai);
            Controls.Add(top);

            phien.DaDoi += (s, e) => { if (s != this) NapLai(); };
            phien.DoiKy += (s, e) => NapLai();
            NapLai();
        }

        public void KhiHien()
        {
            phien.CapNhatLienKet();
            NapLai();
        }

        public void KetThucSua()
        {
            if (grid.IsCurrentCellInEditMode) grid.EndEdit();
        }

        int DonViXem
        {
            get
            {
                var m = cboXem.SelectedItem as MucChon<int>;
                return m == null ? XemTatCa : m.GiaTri;
            }
        }

        // ------------------------------------------------------------------ nạp

        void NapLai()
        {
            dangNap = true;
            try
            {
                cboKy.Items.Clear();
                foreach (KyBaoCao k in phien.Dl.Ky.AsEnumerable().Reverse()) cboKy.Items.Add(new MucKy(k));
                KyBaoCao chon = phien.KyChon;
                for (int i = 0; i < cboKy.Items.Count; i++) if (((MucKy)cboKy.Items[i]).Ky == chon) cboKy.SelectedIndex = i;

                int xem = cboXem.Items.Count == 0 ? XemTatCa : DonViXem;
                cboXem.Items.Clear();
                cboXem.Items.Add(new MucChon<int>(XemTatCa, "Bảng tất cả đơn vị"));
                if (phien.Dl.KhuVuc.Any(x => !x.Ngung)) cboXem.Items.Add(new MucChon<int>(XemTatCaKv, "Bảng đội và trạm cấp nước"));
                cboXem.Items.Add(new MucChon<int>(DonVi.ToanCongTy, "Toàn công ty"));
                foreach (DonVi d in phien.Dl.DonViDangDung)
                {
                    cboXem.Items.Add(new MucChon<int>(d.Id, d.Ten));
                    foreach (DonVi kv in phien.Dl.KhuVucCua(d.Id).Where(x => !x.Ngung)) cboXem.Items.Add(new MucChon<int>(kv.Id, "      ↳ " + kv.Ten));
                }
                cboXem.SelectedIndex = 0;
                for (int i = 0; i < cboXem.Items.Count; i++) if (((MucChon<int>)cboXem.Items[i]).GiaTri == xem) cboXem.SelectedIndex = i;

                KyBaoCao cuoi = phien.Dl.KyCuoi;
                btnTao.Text = cuoi == null ? "+ Tạo tháng đầu tiên" : "+ Tạo tháng " + TenThangSau(cuoi);
            }
            finally
            {
                dangNap = false;
            }
            NapLuoi();
        }

        static string TenThangSau(KyBaoCao k)
        {
            int so = k.SoThu + 1;
            return KyBaoCao.ThangCua(so) + "/" + KyBaoCao.NamCua(so);
        }

        ChiTieu DongChon
        {
            get
            {
                int r = grid.CurrentCell == null ? -1 : grid.CurrentCell.RowIndex;
                return r >= 0 && r < dong.Count ? dong[r] : null;
            }
        }

        /// <summary>Thêm chỉ tiêu / dòng tiêu đề ngay dưới dòng đang chọn; gợi ý mã kế tiếp (vd sau KD20 là KD21).</summary>
        void ThemDong(bool nhom)
        {
            ChiTieu chon = DongChon;
            var c = new ChiTieu { LaNhom = nhom, TangLaTot = true };
            if (!nhom) c.Ma = GoiYMa(chon);
            if (!DanhMucPage.SuaForm(FindForm(), phien, c, true)) return;
            c.Id = phien.Dl.CapId();
            int i = chon == null ? phien.Dl.ChiTieu.Count : phien.Dl.ChiTieu.IndexOf(chon) + 1;
            phien.Dl.ChiTieu.Insert(i, c);
            phien.Luu(this);
            if (chkThieu.Checked) chkThieu.Checked = false;
            NapLuoi();
            int r = dong.IndexOf(c);
            if (r >= 0) try { grid.CurrentCell = grid.Rows[r].Cells[nhom ? 1 : (DonViXem < 0 ? 3 : cNay)]; } catch (InvalidOperationException) { }
        }

        void SuaDong()
        {
            ChiTieu c = DongChon;
            if (c == null) return;
            var ban = c.Chep();
            if (!DanhMucPage.SuaForm(FindForm(), phien, ban, false)) return;
            if (!string.Equals(c.Ma, ban.Ma, StringComparison.OrdinalIgnoreCase))
            {
                Ui.Error(FindForm(), "Đổi mã chỉ tiêu ở trang Danh mục chỉ tiêu (để các công thức dùng mã cũ tự đổi theo).");
                return;
            }
            phien.Dl.ChiTieu[phien.Dl.ChiTieu.IndexOf(c)] = ban;
            phien.Luu(this);
            NapLuoi();
        }

        string GoiYMa(ChiTieu chon)
        {
            if (chon == null || chon.LaNhom) return "";
            var m = System.Text.RegularExpressions.Regex.Match(chon.Ma ?? "", @"^([A-Za-z]+)(\d+)$");
            if (!m.Success) return "";
            string dau = m.Groups[1].Value;
            int max = 0;
            foreach (ChiTieu x in phien.Dl.ChiTieu)
            {
                var k = System.Text.RegularExpressions.Regex.Match(x.Ma ?? "", @"^" + dau + @"(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (k.Success) max = Math.Max(max, int.Parse(k.Groups[1].Value));
            }
            return dau + (max + 1);
        }

        void NapLuoi()
        {
            KyBaoCao k = phien.KyChon;
            bool co = k != null;
            trong.Visible = !co;
            grid.Visible = co;
            btnThongTin.Enabled = btnKhoa.Enabled = btnXuat.Enabled = cboXem.Enabled = co;
            if (!co)
            {
                lblTrangThai.Text = "";
                lstCanhBao.Items.Clear();
                return;
            }
            btnKhoa.Text = k.Khoa ? "Mở khoá số" : "Khoá số";
            grid.SuspendLayout();
            grid.Rows.Clear();
            grid.Columns.Clear();
            int xem = DonViXem;
            dong = phien.Dl.ChiTieu.ToList();
            if (chkThieu.Checked) dong = LocConThieu(dong, xem, k);
            var cMaCol = Ui.Col("Mã", 52, false);
            cMaCol.Frozen = true;
            grid.Columns.Add(cMaCol);
            var cTenCol = Ui.Col("Chỉ tiêu", 300, false);
            cTenCol.Frozen = true;
            grid.Columns.Add(cTenCol);
            grid.Columns.Add(Ui.Col("ĐVT", 90, false));
            if (xem < 0)
            {
                cotDonVi = new List<int>();
                foreach (DonVi d in phien.Dl.DonViDangDung)
                {
                    cotDonVi.Add(d.Id);
                    if (xem == XemTatCaKv) cotDonVi.AddRange(phien.Dl.KhuVucCua(d.Id).Where(x => !x.Ngung).Select(x => x.Id));
                }
                cotDonVi.Add(DonVi.ToanCongTy);
                foreach (int dv in cotDonVi)
                {
                    var c = Ui.Col(phien.Dl.TenDonVi(dv), dv == DonVi.ToanCongTy ? 145 : 125, true);
                    if (dv == DonVi.ToanCongTy) c.HeaderCell.Style.Font = Ui.SmallBold;
                    grid.Columns.Add(c);
                }
            }
            else
            {
                int so = k.SoThu;
                grid.Columns.Add(Ui.Col("Tháng " + KyBaoCao.ThangCua(so - 1) + "/" + KyBaoCao.NamCua(so - 1), 115, true));
                grid.Columns.Add(Ui.Col("Tháng " + k.Thang + "/" + k.Nam, 125, true));
                grid.Columns.Add(Ui.Col("So tháng trước\n(% hoặc ±)", 92, true));
                grid.Columns.Add(Ui.Col("Cùng kỳ\n" + k.Thang + "/" + (k.Nam - 1), 115, true));
                grid.Columns.Add(Ui.Col("So cùng kỳ\n(% hoặc ±)", 92, true));
                grid.Columns.Add(Ui.Col("Lũy kế\n1-" + k.Thang + "/" + k.Nam, 125, true));
                grid.Columns.Add(Ui.Col("Kế hoạch\nnăm " + k.Nam, 120, true));
                grid.Columns.Add(Ui.Col("% hoàn thành\nKH (hoặc ±)", 100, true));
                var g = Ui.Col("Ghi chú", 220, false);
                g.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                g.MinimumWidth = Ui.S(160);
                grid.Columns.Add(g);
            }
            foreach (ChiTieu ct in dong)
            {
                int r = grid.Rows.Add();
                DataGridViewRow row = grid.Rows[r];
                row.Cells[cMa].Value = ct.Ma;
                row.Cells[cTen].Value = (ct.Cap > 0 ? "    " : "") + ct.Ten;
                row.Cells[cDvt].Value = ct.Dvt;
                if (ct.LaNhom)
                {
                    row.DefaultCellStyle.BackColor = Ui.GroupRow;
                    row.DefaultCellStyle.Font = Ui.BaseBold;
                }
                else if (ct.Cap > 0) row.Cells[cTen].Style.Font = Ui.BaseItalic;
            }
            grid.ResumeLayout();
            NapGiaTri();
            grid.DenONhap(0, xem < 0 ? 3 : cNay);
        }

        void NapGiaTri()
        {
            KyBaoCao k = phien.KyChon;
            if (k == null || grid.ColumnCount == 0) return;
            BoTinh bt = phien.Bt;
            int so = k.SoThu, xem = DonViXem;
            for (int r = 0; r < dong.Count && r < grid.RowCount; r++)
            {
                ChiTieu ct = dong[r];
                if (ct.LaNhom) continue;
                DataGridViewRow row = grid.Rows[r];
                if (xem < 0)
                {
                    for (int j = 0; j < cotDonVi.Count; j++)
                    {
                        int dv = cotDonVi[j];
                        double? v = bt.Thang(ct, dv, so);
                        bool nhap = NhapDuocO(ct, dv);
                        row.Cells[3 + j].Value = nhap && grid.CurrentCell != null && grid.IsCurrentCellInEditMode && grid.CurrentCell.RowIndex == r && grid.CurrentCell.ColumnIndex == 3 + j
                            ? (object)So.Nhap(v) : BoTinh.HienSo(ct, v);
                        row.Cells[3 + j].Tag = v;
                    }
                }
                else
                {
                    double? nay = bt.Thang(ct, xem, so);
                    double? truoc = bt.Thang(ct, xem, so - 1);
                    double? cungKy = bt.Thang(ct, xem, so - 12);
                    double? luyKe = bt.LuyKe(ct, xem, so);
                    double? kh = bt.KeHoach(ct, xem, k.Nam);
                    row.Cells[cTruoc].Value = BoTinh.HienSo(ct, truoc);
                    row.Cells[cNay].Value = BoTinh.HienSo(ct, nay);
                    row.Cells[cNay].Tag = nay;
                    double? s1 = BoTinh.SoSanh(ct, nay, truoc), s2 = BoTinh.SoSanh(ct, nay, cungKy), s3 = BoTinh.SoSanh(ct, luyKe, kh);
                    row.Cells[cSoTruoc].Value = So.SoSanh(s1, ct.SoChenhLech, ct.SoLe);
                    row.Cells[cSoTruoc].Tag = BoTinh.DanhGiaSoSanh(ct, s1);
                    row.Cells[cCungKy].Value = BoTinh.HienSo(ct, cungKy);
                    row.Cells[cSoCungKy].Value = So.SoSanh(s2, ct.SoChenhLech, ct.SoLe);
                    row.Cells[cSoCungKy].Tag = BoTinh.DanhGiaSoSanh(ct, s2);
                    row.Cells[cLuyKe].Value = BoTinh.HienSo(ct, luyKe);
                    row.Cells[cKh].Value = BoTinh.HienSo(ct, kh);
                    row.Cells[cHt].Value = So.SoSanh(s3, ct.SoChenhLech, ct.SoLe);
                    row.Cells[cHt].Tag = BoTinh.DanhGiaSoSanh(ct, s3);
                    row.Cells[cGhiChu].Value = phien.Dl.LayGhiChu(ct.Id, xem, so);
                }
            }
            CapNhatTrangThai();
            NapCanhBao();
        }

        void CapNhatTrangThai()
        {
            KyBaoCao k = phien.KyChon;
            string s = k.Khoa ? "Đã khoá số" + (k.NguoiKhoa.Length > 0 ? " bởi " + k.NguoiKhoa : "") + (k.LucKhoa.HasValue ? " lúc " + k.LucKhoa.Value.ToString("HH:mm dd/MM/yyyy") : "") + " — bấm \"Mở khoá số\" để sửa."
                                : "Ô nền vàng là ô nhập, nền cam là ô nhập còn trống; Enter xuống ô kế tiếp, Delete xoá, Ctrl+V dán từ Excel. Chữ xanh: lấy từ phần mềm thất thoát nước.";
            if (!phien.LienKet.CoDuLieu && phien.Dl.ChiTieu.Any(c => c.CachCoSo == CachCoSo.ThatThoat))
                s += "   ⚠ " + (phien.LienKet.Loi ?? "Chưa nối phần mềm thất thoát");
            lblTrangThai.Text = s;
            lblTrangThai.ForeColor = k.Khoa ? Ui.Warning : Ui.Muted;
        }

        // ------------------------------------------------------------------ nhập

        /// <summary>Chỉ giữ chỉ tiêu có ô nhập còn trống (trong các đơn vị đang xem) và tiêu đề nhóm của chúng.</summary>
        List<ChiTieu> LocConThieu(List<ChiTieu> ds, int xem, KyBaoCao k)
        {
            var dvs = new List<int>();
            if (xem >= 0) dvs.Add(xem);
            else
            {
                foreach (DonVi d in phien.Dl.DonViDangDung)
                {
                    dvs.Add(d.Id);
                    if (xem == XemTatCaKv) dvs.AddRange(phien.Dl.KhuVucCua(d.Id).Where(x => !x.Ngung).Select(x => x.Id));
                }
                dvs.Add(DonVi.ToanCongTy);
            }
            var ra = new List<ChiTieu>();
            ChiTieu nhom = null;
            foreach (ChiTieu ct in ds)
            {
                if (ct.LaNhom) { nhom = ct; continue; }
                if (!dvs.Any(dv => NhapDuocO(ct, dv) && !phien.Bt.Thang(ct, dv, k.SoThu).HasValue)) continue;
                if (nhom != null) { ra.Add(nhom); nhom = null; }
                ra.Add(ct);
            }
            return ra;
        }

        bool CoTheSua(int r, int c)
        {
            KyBaoCao k = phien.KyChon;
            if (k == null || k.Khoa || r < 0 || r >= dong.Count) return false;
            ChiTieu ct = dong[r];
            if (ct.LaNhom) return false;
            int xem = DonViXem;
            if (xem < 0)
            {
                int j = c - 3;
                return j >= 0 && j < cotDonVi.Count && NhapDuocO(ct, cotDonVi[j]);
            }
            if (c == cGhiChu) return true;
            return c == cNay && NhapDuocO(ct, xem);
        }

        /// <summary>Ô nhập được: sản lượng lấy từ phần mềm thất thoát chỉ nhập tay khi bên đó chưa có số tháng này.</summary>
        bool NhapDuocO(ChiTieu ct, int dv)
        {
            if (!ct.NhapDuoc(dv)) return false;
            KyBaoCao k = phien.KyChon;
            return !ct.NhapThayLienKet || k == null || !phien.Bt.TuLienKet(ct, dv, k.SoThu).HasValue;
        }

        int DonViCuaCot(int c)
        {
            int xem = DonViXem;
            if (xem >= 0) return xem;
            int j = c - 3;
            return j >= 0 && j < cotDonVi.Count ? cotDonVi[j] : -99;
        }

        bool GhiSo(int r, int c, double? v)
        {
            if (!CoTheSua(r, c)) return false;
            KyBaoCao k = phien.KyChon;
            ChiTieu ct = dong[r];
            int dv = DonViCuaCot(c);
            if (DonViXem >= 0 && c == cGhiChu)
            {
                phien.Dl.DatGhiChu(ct.Id, dv, k.SoThu, null);
                return true;
            }
            phien.Dl.Dat(ct.Id, dv, k.SoThu, v);
            return true;
        }

        void Grid_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            KyBaoCao k = phien.KyChon;
            if (k == null || e.RowIndex < 0 || e.RowIndex >= dong.Count) return;
            ChiTieu ct = dong[e.RowIndex];
            int dv = DonViCuaCot(e.ColumnIndex);
            string text = e.Value == null ? "" : e.Value.ToString();
            if (DonViXem >= 0 && e.ColumnIndex == cGhiChu)
            {
                phien.Dl.DatGhiChu(ct.Id, dv, k.SoThu, text);
                phien.Luu(this);
                e.ParsingApplied = true;
                return;
            }
            double? v;
            if (!So.TryDoc(text, out v))
            {
                grid.GiuO = true;
                Ui.Error(FindForm(), "\"" + text + "\" không phải là số.");
                e.Value = BoTinh.HienSo(ct, phien.Dl.Lay(ct.Id, dv, k.SoThu));
                e.ParsingApplied = true;
                return;
            }
            phien.Dl.Dat(ct.Id, dv, k.SoThu, v);
            phien.Luu(this);
            e.Value = BoTinh.HienSo(ct, v);
            e.ParsingApplied = true;
        }

        void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dong.Count) return;
            ChiTieu ct = dong[e.RowIndex];
            if (ct.LaNhom) return;
            int c = e.ColumnIndex;
            if (c < 3) return;
            int xem = DonViXem;
            bool soCot = xem < 0 || c == cNay;
            if (soCot)
            {
                int dv = DonViCuaCot(c);
                if (CoTheSua(e.RowIndex, c))
                    e.CellStyle.BackColor = grid.Rows[e.RowIndex].Cells[c].Tag == null ? Ui.Missing : Ui.Input;
                else e.CellStyle.BackColor = Ui.Computed;
                if (ct.CachCoSo == CachCoSo.ThatThoat && (!ct.NhapThayLienKet || (phien.KyChon != null && phien.Bt.TuLienKet(ct, dv, phien.KyChon.SoThu).HasValue))) e.CellStyle.ForeColor = Ui.Primary;
                if (dv == DonVi.ToanCongTy) e.CellStyle.Font = Ui.BaseBold;
                if (xem >= 0) e.CellStyle.Font = Ui.BaseBold;
                return;
            }
            if (xem >= 0 && (c == cSoTruoc || c == cSoCungKy || c == cHt))
            {
                object tag = grid.Rows[e.RowIndex].Cells[c].Tag;
                if (tag is int) e.CellStyle.ForeColor = Ui.MauDanhGia((int)tag);
            }
            if (xem >= 0 && c == cGhiChu && CoTheSua(e.RowIndex, c)) e.CellStyle.BackColor = Ui.Input;
        }

        // ------------------------------------------------------------------ kiểm tra

        void NapCanhBao()
        {
            KyBaoCao k = phien.KyChon;
            canhBao = k == null ? new List<CanhBao>() : phien.Bt.KiemTra(k);
            lstCanhBao.BeginUpdate();
            lstCanhBao.Items.Clear();
            foreach (CanhBao c in canhBao) lstCanhBao.Items.Add(c.NoiDung);
            if (canhBao.Count == 0) lstCanhBao.Items.Add("Không có gì cần kiểm tra.");
            lstCanhBao.EndUpdate();
            int loi = canhBao.Count(c => c.MucDo >= 1);
            lblCanhBao.Text = "Kiểm tra số liệu" + (canhBao.Count > 0 ? "  (" + loi + " cần xem, " + (canhBao.Count - loi) + " nhắc) — nhấp đúp để tới ô" : "");
        }

        void VeCanhBao(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0) return;
            Color mau = Ui.Muted;
            if (e.Index < canhBao.Count) mau = canhBao[e.Index].MucDo >= 2 ? Ui.Danger : canhBao[e.Index].MucDo == 1 ? Ui.Warning : Ui.Muted;
            if ((e.State & DrawItemState.Selected) != 0) mau = SystemColors.HighlightText;
            TextRenderer.DrawText(e.Graphics, "• " + lstCanhBao.Items[e.Index], e.Font, e.Bounds, mau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        void DenCanhBao()
        {
            int i = lstCanhBao.SelectedIndex;
            if (i < 0 || i >= canhBao.Count) return;
            CanhBao c = canhBao[i];
            int r = dong.FindIndex(x => x.Id == c.ChiTieuId);
            if (r < 0) return;
            int xem = DonViXem;
            int col;
            if (xem < 0)
            {
                int j = cotDonVi.IndexOf(c.DonViId);
                col = j < 0 ? 1 : 3 + j;
            }
            else
            {
                if (xem != c.DonViId)
                {
                    for (int k = 0; k < cboXem.Items.Count; k++)
                        if (((MucChon<int>)cboXem.Items[k]).GiaTri == c.DonViId) { cboXem.SelectedIndex = k; break; }
                }
                col = cNay;
            }
            try { grid.CurrentCell = grid.Rows[r].Cells[col]; } catch (InvalidOperationException) { }
            grid.Focus();
        }

        // ------------------------------------------------------------------ tháng

        void TaoThang()
        {
            KetThucSua();
            KyBaoCao cuoi = phien.Dl.KyCuoi;
            if (cuoi == null) { TaoThangBatKy(); return; }
            int so = cuoi.SoThu + 1;
            TaoVaChon(KyBaoCao.NamCua(so), KyBaoCao.ThangCua(so));
        }

        void TaoThangBatKy()
        {
            KetThucSua();
            DateTime goiY = DateTime.Today.AddMonths(-1);
            List<int> ttt = phien.LienKet.CacThang();
            if (phien.Dl.KyCuoi == null && ttt.Count > 0) goiY = new DateTime(KyBaoCao.NamCua(ttt.Last()), KyBaoCao.ThangCua(ttt.Last()), 1);
            var h = new HopThoai("Tạo tháng báo cáo", 120);
            var nam = h.Them("Năm", HopThoai.SoNguyen(2000, 2100, goiY.Year));
            var thang = h.Them("Tháng", HopThoai.SoNguyen(1, 12, goiY.Month));
            h.ThemGhiChu("Số liệu lấy từ phần mềm thất thoát nước tự có khi tháng đó đã có bên phần mềm thất thoát.");
            if (h.ShowDialog(FindForm()) != DialogResult.OK) return;
            TaoVaChon((int)nam.Value, (int)thang.Value);
        }

        void TaoVaChon(int nam, int thang)
        {
            if (phien.Dl.TimKy(nam, thang) != null)
            {
                phien.ChonKy(phien.Dl.TimKy(nam, thang));
                return;
            }
            KyBaoCao k = phien.Dl.TaoKy(nam, thang);
            if (thang == 1 && !phien.Dl.CoKeHoach(nam))
                Ui.Info(FindForm(), "Năm " + nam + " chưa có kế hoạch. Lập kế hoạch ở trang Kế hoạch năm để có cột % hoàn thành.");
            phien.Luu(null);
            phien.ChonKy(k);
            NapLai();
        }

        void XoaThang()
        {
            KyBaoCao k = phien.KyChon;
            if (k == null) return;
            if (k.Khoa) { Ui.Error(FindForm(), k.Ten + " đã khoá số. Mở khoá trước khi xoá."); return; }
            if (!Ui.Confirm(FindForm(), "Xoá " + k.Ten + " cùng toàn bộ số liệu đã nhập của tháng này?\n\n(Bản trước khi xoá vẫn còn trong thư mục SaoLuu.)")) return;
            phien.Kho.SaoLuuNgay();
            phien.Dl.XoaKy(k);
            phien.Luu(null);
            NapLai();
        }

        void DoiKhoa()
        {
            KetThucSua();
            KyBaoCao k = phien.KyChon;
            if (k == null) return;
            if (!k.Khoa)
            {
                int thieu = phien.Bt.KiemTra(k).Count(c => c.NoiDung.StartsWith("Chưa nhập"));
                if (thieu > 0 && !Ui.Confirm(FindForm(), "Còn " + thieu + " ô chưa nhập. Vẫn khoá số " + k.Ten + "?")) return;
                k.Khoa = true;
                k.NguoiKhoa = Environment.UserName;
                k.LucKhoa = DateTime.Now;
            }
            else
            {
                if (!Ui.Confirm(FindForm(), "Mở khoá " + k.Ten + " để sửa số liệu?")) return;
                k.Khoa = false;
                k.NguoiKhoa = Environment.UserName;
                k.LucKhoa = DateTime.Now;
            }
            phien.Luu(null);
            NapLai();
        }

        void SuaThongTin()
        {
            KetThucSua();
            KyBaoCao k = phien.KyChon;
            if (k == null) return;
            var h = new HopThoai("Thông tin " + k.Ten, 420);
            var ngay = h.Them("Ngày lập", Ui.MakeDatePicker(true));
            if (k.NgayLap.HasValue) { ngay.Value = k.NgayLap.Value; ngay.Checked = true; } else ngay.Checked = false;
            var ghiChu = h.Them("Giải trình / ghi chú", new TextBox { Multiline = true, Height = Ui.S(90), ScrollBars = ScrollBars.Vertical, Font = Ui.Base, Text = k.GhiChu });
            var o = new TextBox[3, 3];
            string[] vt = { "Ký bên trái", "Ký ở giữa", "Ký bên phải" };
            for (int i = 0; i < 3; i++)
            {
                o[i, 0] = h.Them(vt[i] + " — dòng 1", HopThoai.O(k.Ky[i].Dong1));
                o[i, 1] = h.Them("dòng 2", HopThoai.O(k.Ky[i].Dong2));
                o[i, 2] = h.Them("họ tên", HopThoai.O(k.Ky[i].Ten));
            }
            if (h.ShowDialog(FindForm()) != DialogResult.OK) return;
            k.NgayLap = ngay.Checked ? ngay.Value.Date : (DateTime?)null;
            k.GhiChu = ghiChu.Text.Trim();
            for (int i = 0; i < 3; i++) k.Ky[i] = new NguoiKy(o[i, 0].Text.Trim(), o[i, 1].Text.Trim(), o[i, 2].Text.Trim());
            phien.Luu(this);
        }
    }
}
