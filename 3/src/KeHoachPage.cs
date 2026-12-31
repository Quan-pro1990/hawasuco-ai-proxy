using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Kế hoạch năm giao từng đơn vị và toàn công ty; bên cạnh là thực hiện lũy kế và % hoàn thành.</summary>
    public class KeHoachPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly ComboBox cboNam;
        readonly LuoiNhap grid;
        readonly Label lblGhiChu;
        List<ChiTieu> dong = new List<ChiTieu>();
        List<int> cot = new List<int>();
        int cTh, cHt;
        bool dangNap;

        public KeHoachPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(0, 0, 0, 4) };
            var title = Ui.MakeLabel("Kế hoạch năm", Ui.Title, Ui.Text);
            title.Margin = Ui.Pad(0, 0, 16, 0);
            top.Controls.Add(title);
            cboNam = Ui.MakeCombo(110);
            cboNam.Margin = Ui.Pad(0, 7, 10, 0);
            cboNam.SelectedIndexChanged += (s, e) => { if (!dangNap) NapLuoi(); };
            top.Controls.Add(cboNam);
            var btnThem = Ui.MakeButton("+ Thêm năm", true);
            btnThem.Margin = Ui.Pad(0, 4, 8, 0);
            btnThem.Click += (s, e) => ThemNam();
            top.Controls.Add(btnThem);
            var btnChep = Ui.MakeButton("Chép kế hoạch năm trước", false);
            btnChep.Margin = Ui.Pad(0, 4, 8, 0);
            btnChep.Click += (s, e) => ChepNamTruoc();
            top.Controls.Add(btnChep);
            var btnXuat = Ui.MakeButton("Xuất Excel…", false);
            btnXuat.Margin = Ui.Pad(0, 4, 8, 0);
            btnXuat.Click += (s, e) => { KetThucSua(); if (Nam > 0) XuatExcel.XuatKeHoach(this, phien, Nam); };
            top.Controls.Add(btnXuat);

            lblGhiChu = Ui.MakeLabel("Ô nền vàng nhập kế hoạch cả năm; dán được cả bảng từ Excel (chọn ô đầu rồi Ctrl+V). Ô toàn công ty để trống thì tự cộng các đơn vị (chữ xám). Cột nền xanh: thực hiện lũy kế đến tháng mới nhất.", Ui.Small, Ui.Muted);
            lblGhiChu.Dock = DockStyle.Top;
            lblGhiChu.AutoSize = false;
            lblGhiChu.Height = Ui.S(24);

            grid = new LuoiNhap { Dock = DockStyle.Fill };
            grid.CoTheSua = CoTheSua;
            grid.GhiO = (r, c, v) => { if (!CoTheSua(r, c)) return false; phien.Dl.DatKeHoach(dong[r].Id, cot[c - 3], Nam, v); return true; };
            grid.XongNhieuO = () => { phien.Luu(this); NapGiaTri(); };
            grid.CellParsing += Grid_CellParsing;
            grid.CellFormatting += Grid_CellFormatting;
            grid.DataError += (s, e) => { e.ThrowException = false; };

            Controls.Add(grid);
            Controls.Add(lblGhiChu);
            Controls.Add(top);
            phien.DaDoi += (s, e) => { if (s != this) NapLai(); };
            NapLai();
        }

        public void KhiHien() { phien.CapNhatLienKet(); NapLai(); }

        public void KetThucSua() { if (grid.IsCurrentCellInEditMode) grid.EndEdit(); }

        int Nam { get { var m = cboNam.SelectedItem as MucChon<int>; return m == null ? 0 : m.GiaTri; } }

        void NapLai()
        {
            dangNap = true;
            int nam = Nam;
            cboNam.Items.Clear();
            var cacNam = phien.Dl.CacNam();
            if (cacNam.Count == 0) cacNam.Add(DateTime.Today.Year);
            foreach (int n in cacNam.AsEnumerable().Reverse()) cboNam.Items.Add(new MucChon<int>(n, "Năm " + n));
            if (nam == 0 && phien.KyChon != null) nam = phien.KyChon.Nam;
            cboNam.SelectedIndex = 0;
            for (int i = 0; i < cboNam.Items.Count; i++) if (((MucChon<int>)cboNam.Items[i]).GiaTri == nam) cboNam.SelectedIndex = i;
            dangNap = false;
            NapLuoi();
        }

        void NapLuoi()
        {
            grid.Rows.Clear();
            grid.Columns.Clear();
            dong = phien.Dl.ChiTieu.ToList();
            cot = phien.Dl.DonViDangDung.Select(d => d.Id).ToList();
            cot.Add(DonVi.ToanCongTy);
            var c0 = Ui.Col("Mã", 52, false);
            c0.Frozen = true;
            grid.Columns.Add(c0);
            var c1 = Ui.Col("Chỉ tiêu", 290, false);
            c1.Frozen = true;
            grid.Columns.Add(c1);
            grid.Columns.Add(Ui.Col("ĐVT", 90, false));
            foreach (int dv in cot) grid.Columns.Add(Ui.Col("KH " + phien.Dl.TenDonVi(dv), dv == 0 ? 130 : 115, true));
            KyBaoCao cuoi = phien.Dl.Ky.LastOrDefault(k => k.Nam == Nam);
            cTh = grid.Columns.Add(Ui.Col("Thực hiện\n" + (cuoi == null ? "(chưa có)" : "1-" + cuoi.Thang + "/" + Nam), 130, true));
            cHt = grid.Columns.Add(Ui.Col("% hoàn thành\n(hoặc ±)", 100, true));
            foreach (ChiTieu ct in dong)
            {
                int r = grid.Rows.Add();
                var row = grid.Rows[r];
                row.Cells[0].Value = ct.Ma;
                row.Cells[1].Value = (ct.Cap > 0 ? "    " : "") + ct.Ten;
                row.Cells[2].Value = ct.Dvt;
                if (ct.LaNhom) { row.DefaultCellStyle.BackColor = Ui.GroupRow; row.DefaultCellStyle.Font = Ui.BaseBold; }
            }
            NapGiaTri();
        }

        void NapGiaTri()
        {
            int nam = Nam;
            KyBaoCao cuoi = phien.Dl.Ky.LastOrDefault(k => k.Nam == nam);
            for (int r = 0; r < dong.Count; r++)
            {
                ChiTieu ct = dong[r];
                if (ct.LaNhom) continue;
                var row = grid.Rows[r];
                for (int j = 0; j < cot.Count; j++)
                {
                    double? luu = phien.Dl.LayKeHoach(ct.Id, cot[j], nam);
                    double? v = phien.Bt.KeHoach(ct, cot[j], nam);
                    row.Cells[3 + j].Value = BoTinh.NhapDuocKeHoach(ct, cot[j]) || v.HasValue ? BoTinh.HienSo(ct, v) : "";
                    row.Cells[3 + j].Tag = luu.HasValue;
                }
                if (cuoi != null)
                {
                    double? th = phien.Bt.LuyKe(ct, 0, cuoi.SoThu);
                    double? ht = phien.Bt.HoanThanh(ct, 0, cuoi.SoThu);
                    row.Cells[cTh].Value = BoTinh.HienSo(ct, th);
                    row.Cells[cHt].Value = So.SoSanh(ht, ct.SoChenhLech, ct.SoLe);
                    row.Cells[cHt].Tag = BoTinh.DanhGiaSoSanh(ct, ht);
                }
            }
        }

        bool CoTheSua(int r, int c)
        {
            if (r < 0 || r >= dong.Count || Nam == 0) return false;
            int j = c - 3;
            return j >= 0 && j < cot.Count && BoTinh.NhapDuocKeHoach(dong[r], cot[j]);
        }

        void Grid_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (!CoTheSua(e.RowIndex, e.ColumnIndex)) return;
            ChiTieu ct = dong[e.RowIndex];
            int dv = cot[e.ColumnIndex - 3];
            string text = e.Value == null ? "" : e.Value.ToString();
            double? v;
            if (!So.TryDoc(text, out v))
            {
                grid.GiuO = true;
                Ui.Error(FindForm(), "\"" + text + "\" không phải là số.");
                v = phien.Dl.LayKeHoach(ct.Id, dv, Nam);
            }
            else
            {
                phien.Dl.DatKeHoach(ct.Id, dv, Nam, v);
                phien.Luu(this);
            }
            e.Value = BoTinh.HienSo(ct, v);
            e.ParsingApplied = true;
            BeginInvoke(new Action(NapGiaTri));
        }

        void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dong.Count || dong[e.RowIndex].LaNhom || e.ColumnIndex < 3) return;
            if (e.ColumnIndex == cTh || e.ColumnIndex == cHt)
            {
                e.CellStyle.BackColor = Color.FromArgb(0xE8, 0xF3, 0xEA);
                object tag = grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag;
                if (e.ColumnIndex == cHt && tag is int) e.CellStyle.ForeColor = Ui.MauDanhGia((int)tag);
                return;
            }
            if (CoTheSua(e.RowIndex, e.ColumnIndex))
            {
                e.CellStyle.BackColor = Ui.Input;
                object tag = grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag;
                if (tag is bool && !(bool)tag) e.CellStyle.ForeColor = Ui.Muted;
            }
            else e.CellStyle.BackColor = Ui.Computed;
            if (cot[e.ColumnIndex - 3] == DonVi.ToanCongTy) e.CellStyle.Font = Ui.BaseBold;
        }

        void ThemNam()
        {
            var cacNam = phien.Dl.CacNam();
            int goiY = cacNam.Count == 0 ? DateTime.Today.Year : cacNam.Max() + 1;
            var h = new HopThoai("Thêm năm kế hoạch", 120);
            var n = h.Them("Năm", HopThoai.SoNguyen(2000, 2100, goiY));
            var chep = h.Them(null, HopThoai.Hop("Chép kế hoạch năm trước làm số ban đầu", true));
            if (h.ShowDialog(FindForm()) != DialogResult.OK) return;
            int nam = (int)n.Value;
            if (chep.Checked) Chep(nam - 1, nam);
            phien.Luu(this);
            NapLai();
            ChonNam(nam);
        }

        void ChonNam(int nam)
        {
            bool co = false;
            for (int i = 0; i < cboNam.Items.Count; i++)
                if (((MucChon<int>)cboNam.Items[i]).GiaTri == nam) { cboNam.SelectedIndex = i; co = true; }
            if (!co)
            {
                cboNam.Items.Insert(0, new MucChon<int>(nam, "Năm " + nam));
                cboNam.SelectedIndex = 0;
            }
        }

        int Chep(int tu, int den)
        {
            int n = 0;
            foreach (var kv in phien.Dl.KeHoach.Where(p => p.Key.Ky == tu).ToList())
            {
                if (phien.Dl.LayKeHoach(kv.Key.ChiTieu, kv.Key.DonVi, den).HasValue) continue;
                phien.Dl.DatKeHoach(kv.Key.ChiTieu, kv.Key.DonVi, den, kv.Value);
                n++;
            }
            return n;
        }

        void ChepNamTruoc()
        {
            KetThucSua();
            int nam = Nam;
            if (nam == 0) return;
            if (!phien.Dl.CoKeHoach(nam - 1)) { Ui.Info(FindForm(), "Năm " + (nam - 1) + " chưa có kế hoạch để chép."); return; }
            if (!Ui.Confirm(FindForm(), "Chép kế hoạch năm " + (nam - 1) + " vào các ô còn trống của năm " + nam + "?")) return;
            int n = Chep(nam - 1, nam);
            phien.Luu(this);
            NapGiaTri();
            Ui.Info(FindForm(), "Đã chép " + n + " ô.");
        }
    }
}
