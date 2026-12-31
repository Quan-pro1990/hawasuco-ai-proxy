using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Danh mục chỉ tiêu và đơn vị: thêm, sửa, xoá, đổi thứ tự, công thức.</summary>
    public class DanhMucPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly DataGridView gCt, gDv;

        public DanhMucPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            Label sub;
            var header = Ui.PageHeader("Danh mục chỉ tiêu và đơn vị",
                "Thêm / sửa chỉ tiêu báo cáo, công thức, cách cộng toàn công ty và cách tính lũy kế. Sửa ở đây áp dụng cho mọi tháng.", out sub);

            var tabs = new TabControl { Dock = DockStyle.Fill, Font = Ui.Base, Padding = new Point(Ui.S(14), Ui.S(5)) };
            var tCt = new TabPage("Chỉ tiêu") { BackColor = Ui.Background, Padding = Ui.Pad(8) };
            var tDv = new TabPage("Đơn vị") { BackColor = Ui.Background, Padding = Ui.Pad(8) };
            tabs.TabPages.Add(tCt);
            tabs.TabPages.Add(tDv);

            // ---- chỉ tiêu
            gCt = new DataGridView { Dock = DockStyle.Fill };
            Ui.StyleGrid(gCt);
            gCt.ReadOnly = true;
            gCt.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gCt.MultiSelect = false;
            gCt.Columns.Add(Ui.Col("Mã", 60, false));
            gCt.Columns.Add(Ui.Col("Tên chỉ tiêu", 290, false));
            gCt.Columns.Add(Ui.Col("ĐVT", 100, false));
            gCt.Columns.Add(Ui.Col("Có số từ", 250, false));
            gCt.Columns.Add(Ui.Col("Toàn công ty", 150, false));
            gCt.Columns.Add(Ui.Col("Lũy kế / quý / năm", 150, false));
            gCt.Columns.Add(Ui.Col("Chiều tốt", 80, false));
            var cThe = Ui.Col("Tổng quan", 80, false);
            cThe.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gCt.Columns.Add(cThe);
            gCt.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) SuaChiTieu(); };
            var barCt = Thanh(new[]
            {
                Nut("+ Thêm chỉ tiêu", true, () => ThemChiTieu(false)),
                Nut("+ Thêm nhóm", false, () => ThemChiTieu(true)),
                Nut("Sửa…", false, SuaChiTieu),
                Nut("Lên", false, () => DoiCho(-1)),
                Nut("Xuống", false, () => DoiCho(1)),
                Nut("Xoá", false, XoaChiTieu)
            });
            tCt.Controls.Add(gCt);
            tCt.Controls.Add(barCt);

            // ---- đơn vị
            gDv = new DataGridView { Dock = DockStyle.Fill };
            Ui.StyleGrid(gDv);
            gDv.ReadOnly = true;
            gDv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gDv.MultiSelect = false;
            gDv.Columns.Add(Ui.Col("Tên đơn vị", 260, false));
            gDv.Columns.Add(Ui.Col("Tên ngắn (tiêu đề cột)", 180, false));
            gDv.Columns.Add(Ui.Col("Nối với phần mềm thất thoát", 230, false));
            gDv.Columns.Add(Ui.Col("Trạng thái", 140, false));
            gDv.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) SuaDonVi(); };
            var barDv = Thanh(new[]
            {
                Nut("+ Thêm đơn vị", true, ThemDonVi),
                Nut("Sửa…", false, SuaDonVi),
                Nut("Lên", false, () => DoiChoDv(-1)),
                Nut("Xuống", false, () => DoiChoDv(1)),
                Nut("Xoá", false, XoaDonVi)
            });
            tDv.Controls.Add(gDv);
            tDv.Controls.Add(barDv);

            Controls.Add(tabs);
            Controls.Add(header);
            phien.DaDoi += (s, e) => { if (s != this) Nap(); };
            Nap();
        }

        public void KhiHien() { Nap(); }

        static Button Nut(string text, bool chinh, Action a)
        {
            var b = Ui.MakeButton(text, chinh);
            b.Click += (s, e) => a();
            return b;
        }

        static Control Thanh(Button[] nut)
        {
            var p = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(0, 0, 0, 8) };
            foreach (Button b in nut) p.Controls.Add(b);
            return p;
        }

        // ------------------------------------------------------------------ nạp

        void Nap()
        {
            int r0 = gCt.CurrentRow != null ? gCt.CurrentRow.Index : 0;
            gCt.Rows.Clear();
            foreach (ChiTieu c in phien.Dl.ChiTieu)
            {
                int r = gCt.Rows.Add(c.Ma, (c.Cap > 0 ? "    " : "") + c.Ten, c.Dvt, c.LaNhom ? "" : MoTaCoSo(c),
                                     c.LaNhom ? "" : MoTaCong(c), c.LaNhom ? "" : MoTaLuyKe(c),
                                     c.LaNhom ? "" : (c.TangLaTot ? "Tăng" : "Giảm"), c.TheTongQuan ? "✓" : "");
                gCt.Rows[r].Tag = c;
                if (c.LaNhom)
                {
                    gCt.Rows[r].DefaultCellStyle.BackColor = Ui.GroupRow;
                    gCt.Rows[r].DefaultCellStyle.Font = Ui.BaseBold;
                }
                if (c.CachCoSo == CachCoSo.CongThuc && BoTinh.KiemTraCongThuc(phien.Dl, c, c.CongThuc) != null)
                    gCt.Rows[r].Cells[3].Style.ForeColor = Ui.Danger;
            }
            if (gCt.RowCount > 0) gCt.CurrentCell = gCt.Rows[Math.Min(r0, gCt.RowCount - 1)].Cells[0];

            int d0 = gDv.CurrentRow != null ? gDv.CurrentRow.Index : 0;
            gDv.Rows.Clear();
            foreach (DonVi d in phien.Dl.DonVi)
            {
                int r = gDv.Rows.Add(d.Ten, d.TenNgan, d.SoDoiThatThoat > 0 ? "Đội Cấp nước số " + d.SoDoiThatThoat : "(không nối)", d.Ngung ? "Ngừng báo số" : "Đang báo số");
                gDv.Rows[r].Tag = d;
                if (d.Ngung) gDv.Rows[r].DefaultCellStyle.ForeColor = Ui.Muted;
            }
            if (gDv.RowCount > 0) gDv.CurrentCell = gDv.Rows[Math.Min(d0, gDv.RowCount - 1)].Cells[0];
        }

        public static string MoTaCoSo(ChiTieu c)
        {
            switch (c.CachCoSo)
            {
                case CachCoSo.Nhap: return "Nhập hằng tháng";
                case CachCoSo.CongThuc: return "Công thức: " + c.CongThuc;
                default: return "Phần mềm thất thoát: " + LienKetThatThoat.TenNguon(c.Nguon) + (c.NhapThayLienKet ? " (tháng chưa có thì nhập tay)" : "");
            }
        }

        public static string MoTaCong(ChiTieu c)
        {
            switch (c.CachCong)
            {
                case CachCong.CongDonVi: return c.CachCoSo == CachCoSo.ThatThoat ? "Theo phần mềm thất thoát" : "Cộng các đơn vị";
                case CachCong.CongThuc: return c.CachCoSo == CachCoSo.ThatThoat ? "Theo phần mềm thất thoát" : "Tính theo công thức";
                default: return c.CachCoSo == CachCoSo.CongThuc ? "Chỉ cấp công ty" : "Chỉ nhập cấp công ty";
            }
        }

        public static string MoTaLuyKe(ChiTieu c)
        {
            if (c.CachCoSo == CachCoSo.ThatThoat) return "Theo phần mềm thất thoát";
            switch (c.CachLuyKe)
            {
                case CachLuyKe.Cong: return "Cộng các tháng";
                case CachLuyKe.CuoiKy: return "Số tháng cuối kỳ";
                case CachLuyKe.BinhQuan: return "Bình quân các tháng";
                default: return "Tính lại theo công thức";
            }
        }

        ChiTieu ChiTieuChon { get { return gCt.CurrentRow == null ? null : gCt.CurrentRow.Tag as ChiTieu; } }
        DonVi DonViChon { get { return gDv.CurrentRow == null ? null : gDv.CurrentRow.Tag as DonVi; } }

        // ------------------------------------------------------------------ chỉ tiêu

        void ThemChiTieu(bool nhom)
        {
            var c = new ChiTieu { LaNhom = nhom };
            ChiTieu chon = ChiTieuChon;
            if (!SuaForm(c, true)) return;
            c.Id = phien.Dl.CapId();
            int i = chon == null ? phien.Dl.ChiTieu.Count : phien.Dl.ChiTieu.IndexOf(chon) + 1;
            phien.Dl.ChiTieu.Insert(i, c);
            phien.Luu(this);
            Nap();
            gCt.CurrentCell = gCt.Rows[i].Cells[0];
        }

        void SuaChiTieu()
        {
            ChiTieu c = ChiTieuChon;
            if (c == null) return;
            var ban = c.Chep();
            if (!SuaForm(ban, false)) return;
            string maCu = c.Ma;
            int i = phien.Dl.ChiTieu.IndexOf(c);
            phien.Dl.ChiTieu[i] = ban;
            // đổi mã: sửa luôn các công thức đang dùng mã cũ
            if (!string.Equals(maCu, ban.Ma, StringComparison.OrdinalIgnoreCase) && maCu.Length > 0)
                foreach (ChiTieu x in phien.Dl.ChiTieu.Where(x => x.CachCoSo == CachCoSo.CongThuc))
                    x.CongThuc = DoiMa(x.CongThuc, maCu, ban.Ma);
            phien.Luu(this);
            Nap();
        }

        static string DoiMa(string congThuc, string cu, string moi)
        {
            return System.Text.RegularExpressions.Regex.Replace(congThuc ?? "",
                @"(?<![\w.])" + System.Text.RegularExpressions.Regex.Escape(cu) + @"(?![\w.])", moi,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        bool SuaForm(ChiTieu c, bool moi) { return SuaForm(FindForm(), phien, c, moi); }

        /// <summary>Hộp thoại thêm / sửa chỉ tiêu hoặc nhóm (dùng cả ở trang Nhập số liệu).</summary>
        public static bool SuaForm(IWin32Window owner, PhienLam phien, ChiTieu c, bool moi)
        {
            var h = new HopThoai(c.LaNhom ? (moi ? "Thêm nhóm chỉ tiêu" : "Sửa nhóm") : (moi ? "Thêm chỉ tiêu" : "Sửa chỉ tiêu " + c.Ma), 380);
            var ma = h.Them("Mã", HopThoai.O(c.Ma));
            var ten = h.Them("Tên", HopThoai.O(c.Ten));
            if (c.LaNhom)
            {
                h.ThemGhiChu("Dòng nhóm (vd \"A. SẢN XUẤT\") chỉ là tiêu đề, không có số.");
                h.KiemTra = () => ten.Text.Trim().Length == 0 ? "Nhập tên nhóm" : null;
                if (h.ShowDialog(owner) != DialogResult.OK) return false;
                c.Ma = ma.Text.Trim();
                c.Ten = ten.Text.Trim();
                return true;
            }
            var dvt = h.Them("Đơn vị tính", HopThoai.O(c.Dvt));
            var trongDo = h.Them(null, HopThoai.Hop("Dòng \"trong đó\" (in thụt vào, chữ nghiêng)", c.Cap > 0));
            var coSo = h.Them("Có số từ", HopThoai.Chon("Nhập hằng tháng", "Công thức từ chỉ tiêu khác", "Phần mềm thất thoát nước"));
            coSo.SelectedIndex = (int)c.CachCoSo;
            var ct = h.Them("Công thức", HopThoai.O(c.CongThuc));
            h.ThemGhiChu("Dùng mã chỉ tiêu và + − * / ( ), vd  B5 / B3 * 100  hoặc  (A3 + A5) / A1");
            var nguon = h.Them("Lấy số", HopThoai.Chon(Enum.GetValues(typeof(NguonThatThoat)).Cast<NguonThatThoat>().Select(n => (object)LienKetThatThoat.TenNguon(n)).ToArray()));
            nguon.SelectedIndex = (int)c.Nguon;
            var cong = h.Them("Toàn công ty", HopThoai.Chon("Cộng các đơn vị", "Tính lại theo công thức (tỷ lệ, bình quân)", "Chỉ nhập cấp công ty"));
            cong.SelectedIndex = (int)c.CachCong;
            var luyKe = h.Them("Lũy kế / quý / năm", HopThoai.Chon("Cộng các tháng", "Số tháng cuối kỳ", "Bình quân các tháng", "Tính lại theo công thức"));
            luyKe.SelectedIndex = (int)c.CachLuyKe;
            var tot = h.Them("Chiều tốt", HopThoai.Chon("Tăng là tốt", "Giảm là tốt"));
            tot.SelectedIndex = c.TangLaTot ? 0 : 1;
            var soLe = h.Them("Số chữ số lẻ", HopThoai.SoNguyen(0, 6, c.SoLe));
            var chenh = h.Them(null, HopThoai.Hop("So sánh bằng chênh lệch (±) thay vì % (dùng cho tỷ lệ, định mức, giá)", c.SoChenhLech));
            var the = h.Them(null, HopThoai.Hop("Hiện thẻ ở trang Tổng quan", c.TheTongQuan));
            var ghiChu = h.Them("Ghi chú", HopThoai.O(c.GhiChu));

            Action capNhat = () =>
            {
                ct.Enabled = coSo.SelectedIndex == 1;
                nguon.Enabled = coSo.SelectedIndex == 2;
                cong.Enabled = luyKe.Enabled = coSo.SelectedIndex != 2;
            };
            coSo.SelectedIndexChanged += (s, e) =>
            {
                capNhat();
                if (coSo.SelectedIndex == 1 && cong.SelectedIndex == 0) { cong.SelectedIndex = 1; luyKe.SelectedIndex = 3; }
            };
            capNhat();

            h.KiemTra = () =>
            {
                string m = ma.Text.Trim();
                if (m.Length == 0) return "Nhập mã chỉ tiêu (dùng trong công thức), vd B3";
                if (!System.Text.RegularExpressions.Regex.IsMatch(m, @"^[A-Za-zÀ-ỹĐđ][\w.]*$")) return "Mã bắt đầu bằng chữ cái, chỉ gồm chữ, số, dấu chấm (vd A1, B3, A1.2)";
                if (phien.Dl.ChiTieu.Any(x => x.Id != c.Id && !x.LaNhom && string.Equals(x.Ma, m, StringComparison.OrdinalIgnoreCase)))
                    return "Đã có chỉ tiêu mã " + m;
                if (ten.Text.Trim().Length == 0) return "Nhập tên chỉ tiêu";
                if (coSo.SelectedIndex == 1)
                {
                    var thu = c.Chep();
                    thu.Ma = m;
                    return BoTinh.KiemTraCongThuc(phien.Dl, thu, ct.Text);
                }
                if (coSo.SelectedIndex == 0 && luyKe.SelectedIndex == 3) return "Lũy kế \"tính lại theo công thức\" chỉ dùng cho chỉ tiêu có công thức";
                return null;
            };
            if (h.ShowDialog(owner) != DialogResult.OK) return false;
            c.Ma = ma.Text.Trim();
            c.Ten = ten.Text.Trim();
            c.Dvt = dvt.Text.Trim();
            c.Cap = trongDo.Checked ? 1 : 0;
            c.CachCoSo = (CachCoSo)coSo.SelectedIndex;
            c.CongThuc = ct.Text.Trim();
            c.Nguon = (NguonThatThoat)nguon.SelectedIndex;
            c.CachCong = (CachCong)cong.SelectedIndex;
            c.CachLuyKe = (CachLuyKe)luyKe.SelectedIndex;
            if (c.CachCoSo == CachCoSo.ThatThoat)
            {
                bool tyLe = c.Nguon == NguonThatThoat.TyLe;
                c.CachCong = tyLe ? CachCong.CongThuc : CachCong.CongDonVi;
                c.CachLuyKe = tyLe ? CachLuyKe.CongThuc : CachLuyKe.Cong;
            }
            c.TangLaTot = tot.SelectedIndex == 0;
            c.SoLe = (int)soLe.Value;
            c.SoChenhLech = chenh.Checked;
            c.TheTongQuan = the.Checked;
            c.GhiChu = ghiChu.Text.Trim();
            return true;
        }

        void DoiCho(int huong)
        {
            ChiTieu c = ChiTieuChon;
            if (c == null) return;
            var list = phien.Dl.ChiTieu;
            int i = list.IndexOf(c), j = i + huong;
            if (j < 0 || j >= list.Count) return;
            list[i] = list[j];
            list[j] = c;
            phien.Luu(this);
            Nap();
            gCt.CurrentCell = gCt.Rows[j].Cells[0];
        }

        void XoaChiTieu()
        {
            ChiTieu c = ChiTieuChon;
            if (c == null) return;
            var dung = phien.Dl.ChiTieu.Where(x => x.CachCoSo == CachCoSo.CongThuc && x.Id != c.Id && !string.IsNullOrEmpty(c.Ma)
                                                  && DoiMa(x.CongThuc, c.Ma, "\u0001") != x.CongThuc).Select(x => x.Ma).ToList();
            if (dung.Count > 0) { Ui.Error(FindForm(), "Chỉ tiêu " + c.Ma + " đang được dùng trong công thức của: " + string.Join(", ", dung) + ".\nSửa các công thức đó trước."); return; }
            int soO = phien.Dl.SoLieu.Keys.Count(k => k.ChiTieu == c.Id);
            if (!Ui.Confirm(FindForm(), "Xoá " + (c.LaNhom ? "nhóm " : "chỉ tiêu ") + c.TenDayDu + "?" + (soO > 0 ? "\n\nSố liệu đã nhập của chỉ tiêu này (" + soO + " ô) cũng bị xoá." : ""))) return;
            phien.Kho.SaoLuuNgay();
            phien.Dl.ChiTieu.Remove(c);
            foreach (var k in phien.Dl.SoLieu.Keys.Where(k => k.ChiTieu == c.Id).ToList()) phien.Dl.SoLieu.Remove(k);
            foreach (var k in phien.Dl.KeHoach.Keys.Where(k => k.ChiTieu == c.Id).ToList()) phien.Dl.KeHoach.Remove(k);
            foreach (var k in phien.Dl.GhiChu.Keys.Where(k => k.ChiTieu == c.Id).ToList()) phien.Dl.GhiChu.Remove(k);
            phien.Luu(this);
            Nap();
        }

        // ------------------------------------------------------------------ đơn vị

        bool SuaForm(DonVi d, bool moi)
        {
            var h = new HopThoai(moi ? "Thêm đơn vị" : "Sửa đơn vị", 320);
            var ten = h.Them("Tên đơn vị", HopThoai.O(d.Ten));
            var ngan = h.Them("Tên ngắn", HopThoai.O(d.TenNgan));
            h.ThemGhiChu("Tên ngắn dùng làm tiêu đề cột (vd \"Đội 1\"). Để trống thì dùng tên đơn vị.");
            var noi = h.Them("Nối với", HopThoai.Chon(new object[] { "(không nối)" }.Concat(Enumerable.Range(1, 12).Select(i => (object)("Đội Cấp nước số " + i))).ToArray()));
            noi.SelectedIndex = Math.Max(0, Math.Min(12, d.SoDoiThatThoat));
            h.ThemGhiChu("Đơn vị nối với đội của phần mềm thất thoát thì tự có phát ra, chuẩn thu, tỷ lệ thất thoát, khai thác cấp 1.");
            var ngung = h.Them(null, HopThoai.Hop("Ngừng báo số (ẩn khỏi bảng nhập, giữ số cũ)", d.Ngung));
            h.KiemTra = () => ten.Text.Trim().Length == 0 ? "Nhập tên đơn vị" : null;
            if (h.ShowDialog(FindForm()) != DialogResult.OK) return false;
            d.Ten = ten.Text.Trim();
            d.TenNgan = ngan.Text.Trim();
            d.SoDoiThatThoat = noi.SelectedIndex;
            d.Ngung = ngung.Checked;
            return true;
        }

        void ThemDonVi()
        {
            var d = new DonVi();
            if (!SuaForm(d, true)) return;
            d.Id = phien.Dl.CapId();
            phien.Dl.DonVi.Add(d);
            phien.Luu(this);
            Nap();
        }

        void SuaDonVi()
        {
            DonVi d = DonViChon;
            if (d == null || !SuaForm(d, false)) return;
            phien.Luu(this);
            Nap();
        }

        void DoiChoDv(int huong)
        {
            DonVi d = DonViChon;
            if (d == null) return;
            var list = phien.Dl.DonVi;
            int i = list.IndexOf(d), j = i + huong;
            if (j < 0 || j >= list.Count) return;
            list[i] = list[j];
            list[j] = d;
            phien.Luu(this);
            Nap();
            gDv.CurrentCell = gDv.Rows[j].Cells[0];
        }

        void XoaDonVi()
        {
            DonVi d = DonViChon;
            if (d == null) return;
            int soO = phien.Dl.SoLieu.Keys.Count(k => k.DonVi == d.Id) + phien.Dl.KeHoach.Keys.Count(k => k.DonVi == d.Id);
            if (soO > 0)
            {
                Ui.Error(FindForm(), d.Ten + " đã có " + soO + " ô số liệu / kế hoạch. Để giữ số cũ, hãy Sửa… và chọn \"Ngừng báo số\" thay vì xoá.");
                return;
            }
            if (!Ui.Confirm(FindForm(), "Xoá đơn vị " + d.Ten + "?")) return;
            phien.Dl.DonVi.Remove(d);
            phien.Luu(this);
            Nap();
        }
    }
}
