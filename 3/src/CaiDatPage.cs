using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace TinhLuong
{
    public class CaiDatPage : Trang
    {
        /// <summary>{ tên trường của MucLuat, tên hiển thị }; tên trường null = dòng tiêu đề nhóm.</summary>
        static readonly string[,] Dong =
        {
            { null, "LƯƠNG" }, { "LuongCoSo", "Lương cơ sở / mức tham chiếu (đ)" },
            { "Vung1", "Lương tối thiểu vùng I (đ)" }, { "Vung2", "Lương tối thiểu vùng II (đ)" }, { "Vung3", "Lương tối thiểu vùng III (đ)" }, { "Vung4", "Lương tối thiểu vùng IV (đ)" },
            { null, "BẢO HIỂM" }, { "BhxhNld", "Người lao động: BHXH (%)" }, { "BhytNld", "Người lao động: BHYT (%)" }, { "BhtnNld", "Người lao động: BHTN (%)" },
            { "BhxhDn", "Đơn vị: BHXH, gồm TNLĐ-BNN (%)" }, { "BhytDn", "Đơn vị: BHYT (%)" }, { "BhtnDn", "Đơn vị: BHTN (%)" }, { "SoLanTran", "Mức đóng tối đa (số lần)" },
            { null, "CÔNG ĐOÀN" }, { "DoanPhi", "Đoàn phí (% lương đóng BHXH)" }, { "TranDoanPhi", "Đoàn phí tối đa (% lương cơ sở)" }, { "KinhPhiCD", "Kinh phí công đoàn (%)" },
            { "GiuLaiDoanPhi", "Đoàn phí để lại cơ sở (%)" }, { "GiuLaiKinhPhi", "Kinh phí để lại cơ sở (%)" },
            { null, "THUẾ TNCN" }, { "GiamTruBanThan", "Giảm trừ bản thân (đ/tháng)" }, { "GiamTruNPT", "Giảm trừ người phụ thuộc (đ/tháng)" }, { "AnCaMienThue", "Tiền ăn ca miễn thuế tối đa (đ)" },
            { "Bac1", "Bậc 1: đến (đ/tháng)" }, { "Bac2", "Bậc 2: đến (đ/tháng)" }, { "Bac3", "Bậc 3: đến (đ/tháng)" }, { "Bac4", "Bậc 4: đến (đ/tháng)" },
            { "Ts1", "Thuế suất bậc 1 (%)" }, { "Ts2", "Thuế suất bậc 2 (%)" }, { "Ts3", "Thuế suất bậc 3 (%)" }, { "Ts4", "Thuế suất bậc 4 (%)" }, { "Ts5", "Thuế suất bậc 5 (%)" },
            { "NguongVangLai", "Vãng lai: khấu trừ từ (đ/lần)" }, { "ThueVangLai", "Vãng lai: thuế suất (%)" }, { "ThueKhongCuTru", "Không cư trú: thuế suất (%)" },
            { null, "LÀM THÊM, LÀM ĐÊM (% lương giờ)" }, { "HsTcThuong", "Làm thêm ngày thường" }, { "HsTcNghi", "Làm thêm ngày nghỉ tuần" }, { "HsTcLe", "Làm thêm lễ, tết" },
            { "HsTcDemThuong", "Làm thêm đêm ngày thường" }, { "HsTcDemNghi", "Làm thêm đêm ngày nghỉ tuần" }, { "HsTcDemLe", "Làm thêm đêm lễ, tết" }, { "HsDem", "Phụ trội ca đêm" }
        };

        readonly DataGridView g = new DataGridView { Dock = DockStyle.Fill, SelectionMode = DataGridViewSelectionMode.CellSelect };
        readonly FlowLayoutPanel cot = new FlowLayoutPanel { Dock = DockStyle.Left, Width = Ui.S(340), FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = Ui.Pad(0, 0, 14, 0) };
        readonly List<Action> hien = new List<Action>();
        bool dangNap;

        static FieldInfo Truong(int r) { return Dong[r, 0] == null ? null : typeof(MucLuat).GetField(Dong[r, 0]); }

        public CaiDatPage(MainForm f) : base(f)
        {
            Label phu;
            Control dau = Ui.PageHeader("Cài đặt", "Khi nhà nước đổi mức, thêm một mốc áp dụng mới; các tháng trước vẫn tính theo mốc cũ. Tháng đã chốt không bị ảnh hưởng.", out phu);
            FlowLayoutPanel nut = ThanhNut();
            Nut(nut, "Thêm mốc áp dụng", true, ThemMoc);
            Nut(nut, "Xóa mốc đang chọn", false, XoaMoc);
            Nut(nut, "Sao lưu dữ liệu ra tệp", false, SaoLuu);
            Nut(nut, "Phục hồi từ tệp", false, PhucHoi);
            Nut(nut, "Mở thư mục dữ liệu", false, () => Ui.OpenFile(this, F.Kho.ThuMuc));

            OChu("Tên đơn vị", d => d.Ten, (d, v) => d.Ten = v);
            OChu("Địa chỉ", d => d.DiaChi, (d, v) => d.DiaChi = v);
            OChu("Mã số thuế", d => d.MaSoThue, (d, v) => d.MaSoThue = v);
            OChu("Địa danh (ghi ở chỗ ký)", d => d.DiaDanh, (d, v) => d.DiaDanh = v);
            ComboBox vung = Ui.MakeCombo(300);
            vung.Items.AddRange(new object[] { "Vùng I", "Vùng II", "Vùng III", "Vùng IV" });
            Them("Vùng lương tối thiểu", vung);
            vung.SelectedIndexChanged += (s, e) => { if (!dangNap) { Dl.DonVi.Vung = vung.SelectedIndex + 1; F.Luu(); } };
            hien.Add(() => vung.SelectedIndex = Dl.DonVi.Vung - 1);
            var thu7 = new CheckBox { Text = "Thứ bảy là ngày làm việc", AutoSize = true, Margin = Ui.Pad(0, 8, 0, 2) };
            cot.Controls.Add(thu7);
            thu7.CheckedChanged += (s, e) => { if (!dangNap) { Dl.DonVi.LamThu7 = thu7.Checked; F.Luu(); } };
            hien.Add(() => thu7.Checked = Dl.DonVi.LamThu7);
            OSo("Giới hạn làm thêm (giờ/tháng)", d => d.GioTcThang, (d, v) => d.GioTcThang = v);
            OSo("Giới hạn làm thêm (giờ/năm)", d => d.GioTcNam, (d, v) => d.GioTcNam = v);
            OChu("Người lập biểu", d => d.NguoiLap, (d, v) => d.NguoiLap = v);
            OChu("Kế toán trưởng", d => d.KeToanTruong, (d, v) => d.KeToanTruong = v);
            OChu("Giám đốc", d => d.GiamDoc, (d, v) => d.GiamDoc = v);
            OChu("Chủ tịch công đoàn", d => d.ChuTichCD, (d, v) => d.ChuTichCD = v);

            Ui.StyleGrid(g);
            g.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
            g.CellBeginEdit += (s, e) => { if (e.ColumnIndex == 0 || Truong(e.RowIndex) == null) e.Cancel = true; };
            g.CellEndEdit += (s, e) => SuaO(e.RowIndex, e.ColumnIndex);
            Controls.Add(g);
            Controls.Add(cot);
            Controls.Add(nut);
            Controls.Add(dau);
        }

        void Them(string nhan, Control c)
        {
            Label l = Ui.MakeLabel(nhan, Ui.Small, Ui.Muted);
            l.Margin = Ui.Pad(0, 5, 0, 1);
            c.Margin = Ui.Pad(0);
            cot.Controls.Add(l);
            cot.Controls.Add(c);
        }

        void OChu(string nhan, Func<DonVi, string> lay, Action<DonVi, string> dat)
        {
            TextBox b = Ui.MakeText(300);
            Them(nhan, b);
            b.Leave += (s, e) => { if (b.Text.Trim() != lay(Dl.DonVi)) { dat(Dl.DonVi, b.Text.Trim()); F.Luu(); } };
            hien.Add(() => b.Text = lay(Dl.DonVi));
        }

        void OSo(string nhan, Func<DonVi, decimal> lay, Action<DonVi, decimal> dat)
        {
            TextBox b = Ui.MakeText(300);
            Them(nhan, b);
            b.Leave += (s, e) =>
            {
                decimal v;
                if (So.TryTien(b.Text, out v) && v != lay(Dl.DonVi)) { dat(Dl.DonVi, v); F.Luu(); }
                b.Text = So.Dong(lay(Dl.DonVi));
            };
            hien.Add(() => b.Text = So.Dong(lay(Dl.DonVi)));
        }

        public override bool RoiTrang()
        {
            ActiveControl = null;      // ô chữ đang gõ dở được lưu qua sự kiện Leave
            return !g.IsCurrentCellInEditMode || g.EndEdit();
        }

        public override void Nap()
        {
            dangNap = true;
            foreach (Action a in hien) a();
            Dl.Luat.Sort((x, y) => x.TuThang.CompareTo(y.TuThang));
            g.Columns.Clear();
            g.Columns.Add(Ui.Col("Mức áp dụng", 270, false));
            foreach (MucLuat m in Dl.Luat) g.Columns.Add(Ui.Col("Từ " + Ky.Chu(m.TuThang), 120, true));
            g.Columns[0].Frozen = true;
            g.Rows.Add(Dong.GetLength(0));
            for (int r = 0; r < Dong.GetLength(0); r++)
            {
                FieldInfo f = Truong(r);
                g[0, r].Value = Dong[r, 1];
                if (f == null)
                {
                    g.Rows[r].DefaultCellStyle.BackColor = Ui.GroupRow;
                    g.Rows[r].DefaultCellStyle.Font = Ui.BaseBold;
                    continue;
                }
                for (int c = 0; c < Dl.Luat.Count; c++)
                {
                    g[c + 1, r].Value = So.Dong((decimal)f.GetValue(Dl.Luat[c]));
                    g[c + 1, r].Style.BackColor = Ui.Input;
                }
            }
            dangNap = false;
        }

        void SuaO(int r, int c)
        {
            FieldInfo f = Truong(r);
            MucLuat m = Dl.Luat[c - 1];
            decimal cu = (decimal)f.GetValue(m), v;
            string s = Convert.ToString(g[c, r].Value);
            bool ok = So.TryTien(s, out v) && (!Dong[r, 1].EndsWith("(%)") || v <= 100);
            if (ok)
            {
                f.SetValue(m, v);
                if (!(m.Bac1 < m.Bac2 && m.Bac2 < m.Bac3 && m.Bac3 < m.Bac4)) { f.SetValue(m, cu); ok = false; }
            }
            g[c, r].Value = So.Dong((decimal)f.GetValue(m));
            if (!ok) Ui.Error(this, "Giá trị \"" + s + "\" không hợp lệ.");
            else if (v != cu) F.Luu();
        }

        void ThemMoc()
        {
            if (!RoiTrang()) return;
            string s = HoiChu.Hoi(this, "Thêm mốc áp dụng", "Áp dụng từ tháng (vd 07/2027):", "");
            if (s == null) return;
            int t;
            if (!Ky.TryDoc(s, out t)) { Ui.Error(this, "Tháng không đúng. Gõ dạng 07/2027."); return; }
            if (Dl.Luat.Any(x => x.TuThang == t)) { Ui.Error(this, "Đã có mốc này."); return; }
            MucLuat m = (Dl.Luat.LastOrDefault(x => x.TuThang < t) ?? Dl.Luat[0]).Chep();   // chép mốc liền trước rồi sửa chỗ thay đổi
            m.TuThang = t;
            Dl.Luat.Add(m);
            Dl.Luat.Sort((x, y) => x.TuThang.CompareTo(y.TuThang));
            F.Luu();
            Nap();
        }

        void XoaMoc()
        {
            int i = g.CurrentCell == null ? -1 : g.CurrentCell.ColumnIndex - 1;
            if (i < 0) { Ui.Info(this, "Chọn một ô trong cột của mốc cần xóa."); return; }
            MucLuat m = Dl.Luat[i];
            if (Dl.Bang.Any(b => !Dl.Luat.Any(x => x != m && x.TuThang <= b.Thang))) { Ui.Error(this, "Không xóa được: còn bảng lương dùng mốc này."); return; }
            if (Dl.Luat.Count == 1 || !Ui.Confirm(this, "Xóa mốc áp dụng từ " + Ky.Chu(m.TuThang) + "?\nCác tháng chưa chốt dùng mốc này sẽ tính theo mốc liền trước.")) return;
            Dl.Luat.RemoveAt(i);
            F.Luu();
            Nap();
        }

        void SaoLuu()
        {
            if (!RoiTrang()) return;
            using (var d = new SaveFileDialog { Filter = "Dữ liệu lương (*.xml)|*.xml", FileName = "SaoLuuLuong_" + DateTime.Now.ToString("yyyy-MM-dd") + ".xml" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try { KhoDuLieu.GhiFile(d.FileName, Dl); }
                catch (Exception ex) { Ui.Error(this, "Không ghi được tệp:\n" + ex.Message); return; }
                Ui.Info(this, "Đã sao lưu. Tệp chứa thông tin lương của mọi người, hãy cất nơi an toàn.");
            }
        }

        void PhucHoi()
        {
            using (var d = new OpenFileDialog { Filter = "Dữ liệu lương (*.xml)|*.xml" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                DuLieu moi;
                try { moi = KhoDuLieu.DocFile(d.FileName); }
                catch (Exception ex)
                {
                    if (!(ex is InvalidOperationException || ex is IOException || ex is UnauthorizedAccessException)) throw;
                    Ui.Error(this, "Tệp không phải dữ liệu của phần mềm này.");
                    return;
                }
                if (moi.Luat.Count == 0) moi.Luat = MucLuat.MacDinh();
                if (!Ui.Confirm(this, "Thay TOÀN BỘ dữ liệu hiện tại bằng tệp này (" + moi.NhanVien.Count + " nhân viên, " + moi.Bang.Count + " tháng lương)?\nPhần mềm sẽ khởi động lại.")) return;
                F.Kho.DuLieu = moi;
                F.Luu();
            }
            F.KhoiDongLai();
        }
    }
}
