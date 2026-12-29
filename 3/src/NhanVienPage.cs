using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace TinhLuong
{
    public class NhanVienPage : Trang
    {
        readonly DataGridView g = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false };
        readonly TextBox tim = Ui.MakeText(220);
        readonly CheckBox caNghi = new CheckBox { Text = "Hiện cả người đã nghỉ", AutoSize = true };
        readonly Label phu;

        public NhanVienPage(MainForm f) : base(f)
        {
            Control dau = Ui.PageHeader("Nhân viên", "", out phu);
            FlowLayoutPanel nut = ThanhNut();
            Nut(nut, "Thêm nhân viên", true, () => Sua(null));
            Nut(nut, "Sửa", false, () => { if (Chon != null) Sua(Chon); });
            Nut(nut, "Xóa", false, Xoa);
            Nut(nut, "Nhập từ Excel", false, Nhap);
            Nut(nut, "Xuất Excel / lấy mẫu", false, () => XuatExcel(() => NhapNhanVien.XuatMau(Dl), "NhanVien"));
            Label nhanTim = Ui.MakeLabel("Tìm:", Ui.Base, Ui.Text);
            nhanTim.Margin = Ui.Pad(8, 8, 4, 0);
            tim.Margin = Ui.Pad(0, 5, 10, 0);
            nut.Controls.Add(nhanTim);
            caNghi.Margin = Ui.Pad(0, 7, 0, 0);
            nut.Controls.Add(tim);
            nut.Controls.Add(caNghi);
            tim.TextChanged += (s, e) => Nap();
            caNghi.CheckedChanged += (s, e) => Nap();

            Ui.StyleGrid(g);
            string[] ten = { "Mã NV", "Họ và tên", "Phòng ban", "Chức vụ", "Loại lao động", "Lương chính", "Phụ cấp chức vụ", "Phụ cấp khác", "Khoán không chịu thuế", "Ăn ca", "Lương đóng BH", "NPT", "Đoàn viên", "BHXH, YT", "BHTN" };
            int[] rong = { 70, 190, 140, 130, 120, 105, 95, 95, 95, 90, 105, 50, 60, 60, 60 };
            for (int i = 0; i < ten.Length; i++) g.Columns.Add(Ui.Col(ten[i], rong[i], i >= 5 && i <= 11));
            for (int i = 12; i < 15; i++) g.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Sua(Chon); };
            Controls.Add(g);
            Controls.Add(nut);
            Controls.Add(dau);
        }

        NhanVien Chon { get { return g.CurrentRow == null ? null : (NhanVien)g.CurrentRow.Tag; } }

        public override void Nap()
        {
            string id = Chon == null ? null : Chon.Id;
            string q = tim.Text.Trim().ToLowerInvariant();
            List<NhanVien> ds = Dl.NhanVien.Where(n => (caNghi.Checked || !n.NgayNghi.HasValue || n.NgayNghi.Value.Date > DateTime.Today)
                && (n.Ma + " " + n.HoTen + " " + n.PhongBan).ToLowerInvariant().Contains(q)).ToList();
            g.Rows.Clear();
            foreach (NhanVien n in ds)
            {
                int i = g.Rows.Add(n.Ma, n.HoTen, n.PhongBan, n.ChucVu, NhapNhanVien.TenLoai[(int)n.Loai], So.Dong(n.Luong), So.DongTrong(n.PhuCapCV), So.DongTrong(n.PhuCapKhac),
                    So.DongTrong(n.KhoanMienThue), So.DongTrong(n.AnCa), n.DongBHXH ? So.Dong(n.LuongBH > 0 ? n.LuongBH : n.Luong + n.PhuCapCV) : "", n.SoNPT, n.DoanVien ? "✓" : "", n.DongBHXH ? "✓" : "", n.DongBHXH && n.DongBHTN ? "✓" : "");
                g.Rows[i].Tag = n;
                if (n.Id == id) g.CurrentCell = g[0, i];
            }
            phu.Text = Dl.NhanVien.Count == 0 ? "Chưa có ai. Bấm \"Thêm nhân viên\", hoặc \"Xuất Excel / lấy mẫu\" để điền danh sách rồi \"Nhập từ Excel\"."
                : ds.Count + " người. Sửa hồ sơ chỉ áp dụng cho bảng lương tạo sau đó; muốn đổi tháng đang làm, bấm \"Cập nhật từ hồ sơ\" ở Bảng lương.";
        }

        void Sua(NhanVien n)
        {
            using (var f = new NhanVienForm(n, Dl))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                int i = Dl.NhanVien.FindIndex(x => x.Id == f.KetQua.Id);
                if (i >= 0) Dl.NhanVien[i] = f.KetQua; else Dl.NhanVien.Add(f.KetQua);
            }
            F.Luu();
            Nap();
        }

        void Xoa()
        {
            NhanVien n = Chon;
            if (n == null) return;
            if (Dl.Bang.Any(b => b.Dong.Any(d => d.Id == n.Id)))
            {
                Ui.Info(this, n.HoTen + " đã có trong bảng lương nên không xóa. Nếu đã nghỉ việc, hãy sửa hồ sơ và nhập Ngày nghỉ việc.");
                return;
            }
            if (!Ui.Confirm(this, "Xóa hồ sơ " + n.HoTen + "?")) return;
            Dl.NhanVien.Remove(n);
            F.Luu();
            Nap();
        }

        void Nhap()
        {
            using (var dlg = new OpenFileDialog { Filter = "Excel (*.xlsx)|*.xlsx" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                NhapNhanVien.KetQuaNhap k;
                try { k = NhapNhanVien.Nhap(Dl, dlg.FileName); }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is InvalidDataException || ex is System.Xml.XmlException || ex is UnauthorizedAccessException)) throw;
                    Ui.Error(this, "Không đọc được tệp:\n" + ex.Message);
                    return;
                }
                if (k.Loi.Count > 0)
                {
                    Ui.Error(this, "Chưa nhập gì. Sửa các lỗi sau trong file rồi nhập lại:\n\n" + string.Join("\n", k.Loi.Take(15)) + (k.Loi.Count > 15 ? "\n... và " + (k.Loi.Count - 15) + " lỗi khác" : ""));
                    return;
                }
                F.Luu();
                Nap();
                Ui.Info(this, "Đã nhập: thêm " + k.Them + " người, cập nhật " + k.CapNhat + " người.");
            }
        }
    }

    class NhanVienForm : Form
    {
        public NhanVien KetQua;
        readonly DuLieu dl;
        readonly TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, Padding = Ui.Pad(16, 14, 16, 4), AutoSize = true };
        readonly List<Func<string>> ghi = new List<Func<string>>();     // trả về lỗi hoặc null
        int o;

        public NhanVienForm(NhanVien n, DuLieu dl)
        {
            this.dl = dl;
            KetQua = n == null ? new NhanVien { Id = Guid.NewGuid().ToString("N") } : n.Chep();
            NhanVien k = KetQua;
            Text = n == null ? "Thêm nhân viên" : "Sửa hồ sơ – " + n.HoTen;
            Font = Ui.Base;
            BackColor = Ui.Surface;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(Ui.S(800), Ui.S(450));

            TextBox ma = Chu("Mã nhân viên *", k.Ma, v => k.Ma = v);
            Chu("Họ và tên *", k.HoTen, v => k.HoTen = v);
            Chu("Phòng ban", k.PhongBan, v => k.PhongBan = v);
            Chu("Chức vụ", k.ChucVu, v => k.ChucVu = v);
            ComboBox loai = Ui.MakeCombo(220);
            loai.Items.AddRange(NhapNhanVien.TenLoai);
            loai.SelectedIndex = (int)k.Loai;
            Them("Loại lao động", loai);
            ghi.Add(() => { k.Loai = (LoaiNV)loai.SelectedIndex; return null; });
            TextBox npt = Chu("Số người phụ thuộc", k.SoNPT.ToString(), v => { });
            ghi.Add(() => { int v; if (!int.TryParse(npt.Text.Trim() == "" ? "0" : npt.Text.Trim(), out v) || v < 0 || v > 30) return "Số người phụ thuộc"; k.SoNPT = v; return null; });
            Tien("Lương chính / tháng", k.Luong, v => k.Luong = v);
            Tien("Phụ cấp chức vụ (đóng BH)", k.PhuCapCV, v => k.PhuCapCV = v);
            Tien("Phụ cấp khác (chịu thuế)", k.PhuCapKhac, v => k.PhuCapKhac = v);
            Tien("Khoán không chịu thuế", k.KhoanMienThue, v => k.KhoanMienThue = v);
            Tien("Tiền ăn ca / tháng", k.AnCa, v => k.AnCa = v);
            Tien("Lương đóng BH (trống = tự tính)", k.LuongBH, v => k.LuongBH = v);
            Chu("Mã số thuế / CCCD", k.MaSoThue, v => k.MaSoThue = v);
            Chu("Số tài khoản", k.SoTaiKhoan, v => k.SoTaiKhoan = v);
            Chu("Ngân hàng", k.NganHang, v => k.NganHang = v);
            Chu("Ghi chú", k.GhiChu, v => k.GhiChu = v);
            Ngay("Ngày vào", k.NgayVao, v => k.NgayVao = v);
            Ngay("Ngày nghỉ việc", k.NgayNghi, v => k.NgayNghi = v);

            var tich = new FlowLayoutPanel { AutoSize = true, Margin = Ui.Pad(0, 10, 0, 0) };
            CheckBox dv = Tich(tich, "Đoàn viên công đoàn", k.DoanVien), xh = Tich(tich, "Đóng BHXH, BHYT", k.DongBHXH), tn = Tich(tich, "Đóng BHTN", k.DongBHTN),
                     ck = Tich(tich, "Vãng lai: có cam kết, chưa khấu trừ thuế", k.CamKet);
            ghi.Add(() => { k.DoanVien = dv.Checked; k.DongBHXH = xh.Checked; k.DongBHTN = tn.Checked; k.CamKet = ck.Checked; return null; });
            Action bat = () => { ck.Enabled = loai.SelectedIndex == (int)LoaiNV.VangLai; tn.Enabled = xh.Checked; };
            xh.CheckedChanged += (s, e) => bat();
            loai.SelectionChangeCommitted += (s, e) =>
            {
                xh.Checked = tn.Checked = dv.Checked = loai.SelectedIndex == 0;   // gợi ý theo loại, vẫn sửa được
                bat();
            };
            bat();
            t.Controls.Add(tich, 0, 99);
            t.SetColumnSpan(tich, 4);

            var nut = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = Ui.Pad(12, 8, 8, 12) };
            Button huy = Ui.MakeButton("Hủy", false), luu = Ui.MakeButton("Lưu", true);
            huy.DialogResult = DialogResult.Cancel;
            luu.Click += (s, e) => Luu();
            nut.Controls.Add(huy);
            nut.Controls.Add(luu);
            Controls.Add(t);
            Controls.Add(nut);
            AcceptButton = luu;
            CancelButton = huy;
            Shown += (s, e) => ma.Focus();
        }

        void Them(string nhan, Control c)
        {
            Label l = Ui.MakeLabel(nhan, Ui.Small, Ui.Muted);
            l.Margin = Ui.Pad(0, 9, 8, 0);
            c.Margin = Ui.Pad(0, 5, 18, 3);
            t.Controls.Add(l, o % 2 * 2, o / 2);
            t.Controls.Add(c, o % 2 * 2 + 1, o / 2);
            o++;
        }

        TextBox Chu(string nhan, string gt, Action<string> dat)
        {
            TextBox b = Ui.MakeText(160);
            b.Text = gt;
            Them(nhan, b);
            b.Width = Ui.S(185);
            ghi.Add(() => { dat(b.Text.Trim()); return null; });
            return b;
        }

        void Tien(string nhan, decimal gt, Action<decimal> dat)
        {
            TextBox b = Ui.MakeText(185);
            b.TextAlign = HorizontalAlignment.Right;
            b.Text = So.DongTrong(gt);
            b.Leave += (s, e) => { decimal v; if (So.TryTien(b.Text, out v)) b.Text = So.DongTrong(v); };
            Them(nhan, b);
            ghi.Add(() => { decimal v; if (!So.TryTien(b.Text, out v)) return nhan; dat(v); return null; });
        }

        void Ngay(string nhan, DateTime? gt, Action<DateTime?> dat)
        {
            DateTimePicker p = Ui.MakeDatePicker(true);
            p.Value = gt ?? DateTime.Today;
            p.Checked = gt.HasValue;
            Them(nhan, p);
            ghi.Add(() => { dat(p.Checked ? p.Value.Date : (DateTime?)null); return null; });
        }

        static CheckBox Tich(Control cha, string chu, bool gt)
        {
            var c = new CheckBox { Text = chu, Checked = gt, AutoSize = true, Margin = Ui.Pad(0, 0, 14, 4) };
            cha.Controls.Add(c);
            return c;
        }

        void Luu()
        {
            List<string> loi = ghi.Select(f => f()).Where(x => x != null).ToList();
            if (loi.Count > 0) { Ui.Error(this, "Giá trị chưa đúng ở: " + string.Join(", ", loi)); return; }
            if (KetQua.Ma == "" || KetQua.HoTen == "") { Ui.Error(this, "Cần nhập mã nhân viên và họ tên."); return; }
            if (dl.NhanVien.Any(x => x.Id != KetQua.Id && string.Equals(x.Ma, KetQua.Ma, StringComparison.OrdinalIgnoreCase))) { Ui.Error(this, "Mã " + KetQua.Ma + " đã dùng cho người khác."); return; }
            if (KetQua.NgayVao.HasValue && KetQua.NgayNghi.HasValue && KetQua.NgayNghi < KetQua.NgayVao) { Ui.Error(this, "Ngày nghỉ việc trước ngày vào."); return; }
            DialogResult = DialogResult.OK;
        }
    }
}
