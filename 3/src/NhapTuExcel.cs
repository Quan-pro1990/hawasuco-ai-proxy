using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Nhập số từ file Excel bất kỳ: chọn trang, cột tên chỉ tiêu và cột số; phần mềm dò dòng theo tên (hoặc mã) chỉ tiêu,
    /// cho xem trước rồi mới ghi vào tháng / kế hoạch năm của đơn vị đã chọn.
    /// </summary>
    public class NhapTuExcel : Form
    {
        readonly PhienLam phien;
        readonly TextBox txtFile;
        readonly ComboBox cboTrang, cboVao, cboDonVi, cboCotTen, cboCotSo;
        readonly NumericUpDown numNam, numThang;
        readonly DataGridView grid;
        readonly Label lblTomTat;
        List<TT.TrangXls> trang = new List<TT.TrangXls>();
        readonly List<Khop> khop = new List<Khop>();
        bool dangNap;

        class Khop
        {
            public ChiTieu Ct;
            public int Dong;
            public string TenExcel = "";
            public double? So;
            public bool Chon;
        }

        public NhapTuExcel(PhienLam phien)
        {
            this.phien = phien;
            Text = "Nhập số liệu từ file Excel";
            Font = Ui.Base;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(Ui.S(1060), Ui.S(720));
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Ui.Background;
            Padding = Ui.Pad(14);

            var bang = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4 };
            bang.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bang.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(380)));
            bang.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            txtFile = new TextBox { ReadOnly = true, Font = Ui.Base, Dock = DockStyle.Fill };
            var btnFile = Ui.MakeButton("Chọn file…", true);
            btnFile.Click += (s, e) => ChonFile();
            cboTrang = Ui.MakeCombo(300);
            cboVao = Ui.MakeCombo(300);
            cboVao.Items.AddRange(new object[] { "Số liệu tháng", "Kế hoạch năm" });
            cboVao.SelectedIndex = 0;
            numNam = HopThoai.SoNguyen(2000, 2100, phien.KyChon != null ? phien.KyChon.Nam : DateTime.Today.Year);
            numThang = HopThoai.SoNguyen(1, 12, phien.KyChon != null ? phien.KyChon.Thang : DateTime.Today.Month);
            cboDonVi = Ui.MakeCombo(300);
            cboDonVi.Items.Add(new MucChon<int>(0, "Toàn công ty"));
            foreach (DonVi d in phien.Dl.DonVi) cboDonVi.Items.Add(new MucChon<int>(d.Id, d.Ten));
            cboDonVi.SelectedIndex = 0;
            cboCotTen = Ui.MakeCombo(120);
            cboCotSo = Ui.MakeCombo(120);
            for (int c = 1; c <= 40; c++) { cboCotTen.Items.Add(TT.XlsxReader.TenCot(c)); cboCotSo.Items.Add(TT.XlsxReader.TenCot(c)); }

            Dong(bang, "File Excel", txtFile, btnFile);
            Dong(bang, "Trang", cboTrang, null);
            var kyBox = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            kyBox.Controls.Add(Ui.MakeLabel("Năm", Ui.Base, Ui.Text));
            kyBox.Controls.Add(numNam);
            kyBox.Controls.Add(Ui.MakeLabel("  Tháng", Ui.Base, Ui.Text));
            kyBox.Controls.Add(numThang);
            Dong(bang, "Nhập vào", cboVao, kyBox);
            Dong(bang, "Của đơn vị", cboDonVi, null);
            var cotBox = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            cotBox.Controls.Add(cboCotTen);
            cotBox.Controls.Add(Ui.MakeLabel("   Cột số:", Ui.Base, Ui.Text));
            cotBox.Controls.Add(cboCotSo);
            Dong(bang, "Cột tên chỉ tiêu", cotBox, null);

            lblTomTat = Ui.MakeLabel("Chọn file Excel (.xlsx hoặc .xlsb). File .xls cũ: mở bằng Excel rồi \"Lưu thành\" .xlsx trước.", Ui.Small, Ui.Muted);
            lblTomTat.Dock = DockStyle.Top;
            lblTomTat.Padding = Ui.Pad(2, 8, 0, 6);

            grid = new DataGridView { Dock = DockStyle.Fill };
            Ui.StyleGrid(grid);
            var chk = new DataGridViewCheckBoxColumn { HeaderText = "Nhập", Width = Ui.S(56) };
            grid.Columns.Add(chk);
            grid.Columns.Add(Ui.Col("Mã", 56, false));
            grid.Columns.Add(Ui.Col("Chỉ tiêu trong phần mềm", 300, false));
            grid.Columns.Add(Ui.Col("Dòng Excel", 80, true));
            grid.Columns.Add(Ui.Col("Tên trong Excel", 300, false));
            grid.Columns.Add(Ui.Col("Số", 140, true));
            for (int i = 1; i < grid.ColumnCount; i++) grid.Columns[i].ReadOnly = true;
            grid.CellValueChanged += (s, e) => { if (!dangNap && e.ColumnIndex == 0 && e.RowIndex >= 0) khop[e.RowIndex].Chon = (bool)(grid.Rows[e.RowIndex].Cells[0].Value ?? false); };
            grid.CurrentCellDirtyStateChanged += (s, e) => { if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit); };

            var nut = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = Ui.Pad(0, 10, 0, 0) };
            var huy = Ui.MakeButton("Đóng", false);
            huy.DialogResult = DialogResult.Cancel;
            var ok = Ui.MakeButton("Nhập các dòng đã chọn", true);
            ok.Click += (s, e) => GhiVao();
            nut.Controls.Add(huy);
            nut.Controls.Add(ok);
            CancelButton = huy;

            Controls.Add(grid);
            Controls.Add(lblTomTat);
            Controls.Add(nut);
            Controls.Add(bang);

            cboTrang.SelectedIndexChanged += (s, e) => { if (!dangNap) { DoCot(); DoTim(); } };
            cboVao.SelectedIndexChanged += (s, e) => { numThang.Enabled = cboVao.SelectedIndex == 0; DoTim(); };
            cboDonVi.SelectedIndexChanged += (s, e) => DoTim();
            cboCotTen.SelectedIndexChanged += (s, e) => { if (!dangNap) DoTim(); };
            cboCotSo.SelectedIndexChanged += (s, e) => { if (!dangNap) DoTim(); };
        }

        static void Dong(TableLayoutPanel t, string nhan, Control a, Control b)
        {
            int r = t.RowCount++;
            var l = Ui.MakeLabel(nhan, Ui.Base, Ui.Text);
            l.Margin = Ui.Pad(0, 8, 10, 0);
            t.Controls.Add(l, 0, r);
            a.Margin = Ui.Pad(0, 4, 8, 4);
            t.Controls.Add(a, 1, r);
            if (b != null) { b.Margin = Ui.Pad(0, 3, 0, 3); t.Controls.Add(b, 2, r); }
        }

        /// <summary>File đúng mẫu "SO LIEU BAO CAO SXKD": nạp tự động mọi trang tháng. Trả về true nếu đã nạp (đóng cửa sổ).</summary>
        bool NapCaFile(string file)
        {
            var thu = NhapFileSXKD.Nhap(trang, phien.Dl, false);   // chỉ đếm, chưa ghi
            if (!Ui.Confirm(this, "File \"" + System.IO.Path.GetFileName(file) + "\" đúng mẫu báo cáo SXKD của công ty.\n\n"
                + thu.TomTat() + "\n\nNạp toàn bộ vào phần mềm? Số đã có ở các ô này sẽ được thay bằng số trong file.\n(Chọn No để tự chọn từng cột như file Excel thường.)"))
                return false;
            phien.Kho.SaoLuuNgay();
            NhapFileSXKD.Nhap(trang, phien.Dl, true);
            phien.Luu(this);
            Ui.Info(this, "Đã nạp xong. Bản trước khi nạp vẫn còn trong thư mục SaoLuu.");
            DialogResult = DialogResult.OK;
            Close();
            return true;
        }

        void ChonFile()
        {
            using (var dlg = new OpenFileDialog { Filter = "Excel (*.xlsx;*.xlsb;*.xlsm)|*.xlsx;*.xlsb;*.xlsm" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Cursor = Cursors.WaitCursor;
                    trang = XlsbReader.DocExcel(dlg.FileName);
                }
                catch (Exception ex)
                {
                    Ui.Error(this, "Không đọc được file:\n" + ex.Message);
                    return;
                }
                finally { Cursor = Cursors.Default; }
                if (NhapFileSXKD.LaFileSXKD(trang) && NapCaFile(dlg.FileName)) return;
                txtFile.Text = dlg.FileName;
                dangNap = true;
                cboTrang.Items.Clear();
                foreach (var t in trang) cboTrang.Items.Add(t.Ten);
                dangNap = false;
                if (cboTrang.Items.Count > 0) cboTrang.SelectedIndex = 0;
            }
        }

        TT.TrangXls Trang { get { int i = cboTrang.SelectedIndex; return i >= 0 && i < trang.Count ? trang[i] : null; } }

        static string Chuan(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in TT.NhapExcel.BoDau(s ?? "")) if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        static int CotMax(TT.TrangXls t) { return t.O.Keys.Select(k => (int)(k % 100000)).DefaultIfEmpty(1).Max(); }

        /// <summary>Đoán cột tên (cột khớp nhiều tên chỉ tiêu nhất) và cột số (cột bên phải có nhiều số nhất ở các dòng khớp).</summary>
        void DoCot()
        {
            TT.TrangXls t = Trang;
            if (t == null) return;
            var ten = phien.Dl.ChiTieu.Where(c => !c.LaNhom).Select(c => Chuan(c.Ten)).Where(x => x.Length > 3).ToList();
            int max = Math.Min(40, CotMax(t)), cotTen = 2, tot = -1;
            for (int c = 1; c <= max; c++)
            {
                int n = 0;
                for (int r = 1; r <= t.SoDong; r++)
                {
                    string s = Chuan(t.Chu(r, c));
                    if (s.Length > 3 && ten.Any(x => s.Contains(x) || x.Contains(s))) n++;
                }
                if (n > tot) { tot = n; cotTen = c; }
            }
            int cotSo = Math.Min(max, cotTen + 1), nhieu = -1;
            for (int c = cotTen + 1; c <= max; c++)
            {
                int n = 0;
                for (int r = 1; r <= t.SoDong; r++) if (t.So(r, c).HasValue && t.Chu(r, cotTen).Length > 0) n++;
                if (n > nhieu) { nhieu = n; cotSo = c; }
            }
            dangNap = true;
            cboCotTen.SelectedIndex = Math.Min(39, cotTen - 1);
            cboCotSo.SelectedIndex = Math.Min(39, cotSo - 1);
            dangNap = false;
        }

        void DoTim()
        {
            khop.Clear();
            TT.TrangXls t = Trang;
            int cotTen = cboCotTen.SelectedIndex + 1, cotSo = cboCotSo.SelectedIndex + 1;
            int dv = ((MucChon<int>)cboDonVi.SelectedItem).GiaTri;
            bool keHoach = cboVao.SelectedIndex == 1;
            if (t != null && cotTen > 0 && cotSo > 0)
            {
                var daDung = new HashSet<int>();
                foreach (ChiTieu ct in phien.Dl.ChiTieu)
                {
                    if (ct.LaNhom) continue;
                    if (keHoach ? !BoTinh.NhapDuocKeHoach(ct, dv) : !ct.NhapDuoc(dv)) continue;
                    string ten = Chuan(ct.Ten), ma = Chuan(ct.Ma);
                    var k = new Khop { Ct = ct };
                    for (int pass = 0; pass < 3 && k.Dong == 0; pass++)
                        for (int r = 1; r <= t.SoDong; r++)
                        {
                            if (daDung.Contains(r) || t.DongAn.Contains(r)) continue;
                            string s = Chuan(t.Chu(r, cotTen));
                            if (s.Length == 0) continue;
                            bool ok = pass == 0 ? s == ten : pass == 1 ? (ten.Length > 5 && (s.Contains(ten) || (s.Length > 5 && ten.Contains(s)))) : s == ma;
                            if (!ok) continue;
                            k.Dong = r;
                            k.TenExcel = t.Chu(r, cotTen);
                            k.So = t.So(r, cotSo);
                            k.Chon = k.So.HasValue;
                            daDung.Add(r);
                            break;
                        }
                    khop.Add(k);
                }
            }
            dangNap = true;
            grid.Rows.Clear();
            foreach (Khop k in khop)
                grid.Rows.Add(k.Chon, k.Ct.Ma, k.Ct.Ten, k.Dong > 0 ? k.Dong.ToString() : "", k.Dong > 0 ? k.TenExcel : "(không tìm thấy)", BoTinh.HienSo(k.Ct, k.So));
            dangNap = false;
            int thay = khop.Count(k => k.Dong > 0), co = khop.Count(k => k.So.HasValue);
            lblTomTat.Text = t == null ? lblTomTat.Text
                : "Tìm thấy " + thay + "/" + khop.Count + " chỉ tiêu nhập được, " + co + " dòng có số. Bỏ chọn dòng không đúng; chỉ dòng được chọn mới ghi (ghi đè số đang có).";
        }

        void GhiVao()
        {
            var chon = khop.Where(k => k.Chon && k.So.HasValue).ToList();
            if (chon.Count == 0) { Ui.Info(this, "Chưa chọn dòng nào có số."); return; }
            int dv = ((MucChon<int>)cboDonVi.SelectedItem).GiaTri;
            int nam = (int)numNam.Value, thang = (int)numThang.Value;
            bool keHoach = cboVao.SelectedIndex == 1;
            string vao = keHoach ? "kế hoạch năm " + nam : "tháng " + thang + "/" + nam;
            if (!keHoach)
            {
                KyBaoCao k0 = phien.Dl.TimKy(nam, thang);
                if (k0 != null && k0.Khoa) { Ui.Error(this, "Tháng " + thang + "/" + nam + " đã khoá số."); return; }
            }
            if (!Ui.Confirm(this, "Ghi " + chon.Count + " số vào " + vao + " của " + phien.Dl.TenDonVi(dv) + "?")) return;
            phien.Kho.SaoLuuNgay();
            if (keHoach)
                foreach (Khop k in chon) phien.Dl.DatKeHoach(k.Ct.Id, dv, nam, k.So);
            else
            {
                KyBaoCao ky = phien.Dl.TaoKy(nam, thang);
                foreach (Khop k in chon) phien.Dl.Dat(k.Ct.Id, dv, ky.SoThu, k.So);
                phien.ChonKy(ky);
            }
            phien.Luu(null);
            Ui.Info(this, "Đã ghi " + chon.Count + " số vào " + vao + " của " + phien.Dl.TenDonVi(dv) + ".");
        }
    }
}
