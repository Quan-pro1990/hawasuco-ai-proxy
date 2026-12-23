using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Nhập số liệu tháng theo từng trạm cấp nước (khu vực) cho các chỉ tiêu mà bộ phụ lục tách theo trạm
    /// (PL2a, PL2b, PL3, PL4, PL7). Bố cục giống phụ lục: dòng đội, các dòng trạm, dòng cộng các trạm để đối chiếu.
    /// Số tổng của đội giữ nguyên, không tự đổi khi nhập trạm.
    /// </summary>
    class NhapTramForm : Form
    {
        /// <summary>Nhóm chỉ tiêu theo phụ lục có dòng trạm.</summary>
        public static readonly string[][] Nhom =
        {
            new[] { "Sản lượng, chuẩn thu, doanh thu, lắp đặt mới (PL2a, 2b, 3, 4)", "SX1", "SX2", "KD1", "KD3", "KD5" },
            new[] { "Chăm sóc khách hàng (PL5a, 5b)", "KD11", "KD12", "KD7", "KD9", "KD10", "KD8", "KD6", "KD13", "KD14", "KD15" },
            new[] { "Khách hàng theo đối tượng (PL7)", "KD17", "KD18", "KD19", "KD20", "KD16" },
            new[] { "Hoá chất, điện, định mức (PL8c)", "SX3", "SX4", "SX5", "SX6", "SX8", "SX9", "SX10", "SX11", "SX12" },
        };
        public static string[] MaTheoTram { get { return Nhom.SelectMany(n => n.Skip(1)).Distinct().ToArray(); } }

        class Dong { public int Dv; public int Loai; public string Stt, Ten; }   // Loai: 0 đội, 1 trạm, 2 cộng trạm, 3 toàn công ty

        readonly PhienLam phien;
        readonly KyBaoCao ky;
        readonly LuoiNhap grid;
        readonly Label lblTom;
        readonly List<Dong> dong = new List<Dong>();
        readonly List<ChiTieu> cot = new List<ChiTieu>();
        readonly ComboBox cboNhom;
        const int C0 = 2;

        public static void Mo(IWin32Window owner, PhienLam p)
        {
            if (p.KyChon == null) return;
            if (!p.Dl.KhuVuc.Any(x => !x.Ngung)) { Ui.Info(owner, "Danh mục chưa có trạm cấp nước (khu vực) nào."); return; }
            using (var f = new NhapTramForm(p)) f.ShowDialog(owner);
        }

        NhapTramForm(PhienLam p)
        {
            phien = p;
            ky = p.KyChon;
            Text = "Nhập số liệu theo trạm cấp nước - tháng " + ky.Thang + "/" + ky.Nam;
            Font = Ui.Base;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(Ui.S(1320), Ui.S(820));
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Ui.Background;
            Padding = Ui.Pad(14);
            KeyPreview = true;

            int i = 0;
            foreach (DonVi d in p.Dl.DonViDangDung)
            {
                i++;
                var tram = p.Dl.KhuVucCua(d.Id).Where(x => !x.Ngung).ToList();
                dong.Add(new Dong { Dv = d.Id, Loai = 0, Stt = i.ToString(), Ten = d.Ten.ToUpper() });
                int j = 0;
                foreach (DonVi kv in tram) dong.Add(new Dong { Dv = kv.Id, Loai = 1, Stt = i + "." + (++j), Ten = kv.Ten });
                if (tram.Count > 0) dong.Add(new Dong { Dv = d.Id, Loai = 2, Stt = "", Ten = "Cộng các trạm (đối chiếu)" });
            }
            dong.Add(new Dong { Dv = DonVi.ToanCongTy, Loai = 3, Stt = "", Ten = "TOÀN CÔNG TY" });

            var ghi = Ui.MakeLabel("Nhập số tháng " + ky.Thang + "/" + ky.Nam + " của từng trạm (ô vàng, ô cam là còn trống) cho các chỉ tiêu mà bộ phụ lục tách theo trạm; chọn nhóm chỉ tiêu ở ô trên. Ô xám là chỉ tiêu tự tính (tổng, mức dùng). " +
                "Số của đội giữ nguyên như đã nhập (sửa được ở dòng đội). Dòng \"Cộng các trạm\" chữ đỏ là cộng các trạm khác số đội. Lũy kế của trạm tự cộng các tháng đã nhập. Enter xuống ô kế tiếp, Ctrl+V dán từ Excel, Delete xoá.", Ui.Small, Ui.Muted);
            ghi.Dock = DockStyle.Top;
            ghi.MaximumSize = new Size(Ui.S(1280), 0);
            ghi.Padding = Ui.Pad(0, 0, 0, 8);

            grid = new LuoiNhap { Dock = DockStyle.Fill };
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = Ui.S(78);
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

            var nut = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = Ui.Pad(0, 8, 0, 0) };
            var bMot = Ui.MakeButton("Đội chỉ có 1 trạm: lấy số của đội", false);
            bMot.Click += (s, e) => LayDoiMotTram();
            new ToolTip().SetToolTip(bMot, "Đội chỉ có một trạm (vd Đội 1 - Vị Thanh): ô trạm còn trống thì lấy bằng số của đội");
            var dong2 = Ui.MakeButton("Đóng", true);
            dong2.Click += (s, e) => Close();
            nut.Controls.Add(bMot);
            nut.Controls.Add(new Label { Width = Ui.S(40) });
            nut.Controls.Add(dong2);
            CancelButton = dong2;

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(0, 0, 0, 6) };
            bar.Controls.Add(new Label { Text = "Nhóm chỉ tiêu:", AutoSize = true, Font = Ui.Base, Margin = Ui.Pad(0, 7, 8, 0) });
            cboNhom = Ui.MakeCombo(470);
            foreach (string[] n in Nhom) cboNhom.Items.Add(n[0]);
            cboNhom.Items.Add("Tất cả chỉ tiêu có dòng trạm");
            cboNhom.SelectedIndex = 0;
            cboNhom.SelectedIndexChanged += (s, e) => { if (grid.IsCurrentCellInEditMode) grid.EndEdit(); NapCot(); };
            bar.Controls.Add(cboNhom);

            Controls.Add(grid);
            Controls.Add(lblTom);
            Controls.Add(nut);
            Controls.Add(bar);
            Controls.Add(ghi);
            NapCot();
            Shown += (s, e) => grid.DenONhap(0, C0);
        }

        void NapCot()
        {
            int n = cboNhom.SelectedIndex;
            IEnumerable<string> ma = n >= 0 && n < Nhom.Length ? Nhom[n].Skip(1) : MaTheoTram;
            cot.Clear();
            foreach (string m in ma)
            {
                ChiTieu ct = phien.Dl.TimChiTieu(m);
                if (ct != null && !ct.LaNhom) cot.Add(ct);
            }
            grid.Rows.Clear();
            grid.Columns.Clear();
            var cStt = Ui.Col("TT", 50, false);
            cStt.Frozen = true;
            grid.Columns.Add(cStt);
            var cTen = Ui.Col("Đơn vị / trạm cấp nước", 230, false);
            cTen.Frozen = true;
            grid.Columns.Add(cTen);
            foreach (ChiTieu ct in cot)
                grid.Columns.Add(Ui.Col(ct.Ma + "\n" + ct.Ten + " (" + ct.Dvt + ")", ct.Ma == "KD3" ? 175 : cot.Count > 6 ? 118 : 150, true));
            foreach (DataGridViewColumn c in grid.Columns) { c.SortMode = DataGridViewColumnSortMode.NotSortable; c.HeaderCell.Style.WrapMode = DataGridViewTriState.True; }
            foreach (var d in dong) grid.Rows.Add(d.Stt, d.Loai == 1 ? "      " + d.Ten : d.Ten);
            NapGiaTri();
            if (IsHandleCreated) grid.DenONhap(0, C0);
        }

        bool NhapDuocO(ChiTieu ct, int dv)
        {
            if (!ct.NhapDuoc(dv)) return false;
            return !ct.NhapThayLienKet || !phien.Bt.TuLienKet(ct, dv, ky.SoThu).HasValue;
        }

        bool CoTheSua(int r, int c)
        {
            if (ky.Khoa || r < 0 || r >= dong.Count || c < C0 || c - C0 >= cot.Count) return false;
            var d = dong[r];
            if (d.Loai != 0 && d.Loai != 1) return false;
            return NhapDuocO(cot[c - C0], d.Dv);
        }

        double? CongTram(ChiTieu ct, int doi, out int du, out int tong)
        {
            var tram = phien.Dl.KhuVucCua(doi).Where(x => !x.Ngung).ToList();
            double? s = null;
            du = 0; tong = tram.Count;
            if (ct.CachCong != CachCong.CongDonVi) return null;   // tỷ lệ, mức dùng: không cộng các trạm
            foreach (DonVi kv in tram)
            {
                double? v = phien.Bt.Thang(ct, kv.Id, ky.SoThu);
                if (v.HasValue) { s = (s ?? 0) + v.Value; du++; }
            }
            return s;
        }

        void NapGiaTri()
        {
            int thieu = 0, lech = 0;
            for (int r = 0; r < dong.Count; r++)
            {
                var d = dong[r];
                for (int j = 0; j < cot.Count; j++)
                {
                    ChiTieu ct = cot[j];
                    var cell = grid.Rows[r].Cells[C0 + j];
                    double? v;
                    if (d.Loai == 2)
                    {
                        int du, tong;
                        v = CongTram(ct, d.Dv, out du, out tong);
                        double? doi = phien.Bt.Thang(ct, d.Dv, ky.SoThu);
                        bool khac = v.HasValue && doi.HasValue && du == tong && Math.Abs(v.Value - doi.Value) > 0.5;
                        if (khac) lech++;
                        cell.Tag = khac ? "lech" : null;
                        cell.ToolTipText = v.HasValue && doi.HasValue && Math.Abs(v.Value - doi.Value) > 0.5
                            ? "Cộng " + du + "/" + tong + " trạm = " + BoTinh.HienSo(ct, v) + "; số đội = " + BoTinh.HienSo(ct, doi) + "; chênh " + BoTinh.HienSo(ct, v.Value - doi.Value)
                            : "";
                    }
                    else
                    {
                        v = phien.Bt.Thang(ct, d.Dv, ky.SoThu);
                        cell.Tag = v.HasValue ? (object)v.Value : null;
                        if (d.Loai == 1 && NhapDuocO(ct, d.Dv) && !v.HasValue) thieu++;
                    }
                    bool dangSua = grid.IsCurrentCellInEditMode && grid.CurrentCell != null && grid.CurrentCell.RowIndex == r && grid.CurrentCell.ColumnIndex == C0 + j;
                    cell.Value = dangSua ? (object)So.Nhap(v) : BoTinh.HienSo(ct, v);
                }
            }
            lblTom.Text = "Tháng " + ky.Thang + "/" + ky.Nam + (ky.Khoa ? " đã khoá số, chỉ xem." : ": còn " + thieu + " ô trạm chưa nhập") +
                (lech > 0 ? " · " + lech + " ô \"Cộng các trạm\" khác số đội (chữ đỏ, rê chuột để xem chênh lệch)." : ".");
            grid.Invalidate();
        }

        bool Ghi(int r, int c, double? v)
        {
            if (!CoTheSua(r, c)) return false;
            phien.Dl.Dat(cot[c - C0].Id, dong[r].Dv, ky.SoThu, v);
            return true;
        }

        void Luu() { phien.Luu(this); }

        void Grid_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (!CoTheSua(e.RowIndex, e.ColumnIndex)) return;
            ChiTieu ct = cot[e.ColumnIndex - C0];
            int dv = dong[e.RowIndex].Dv;
            string text = e.Value == null ? "" : e.Value.ToString();
            double? v;
            if (!So.TryDoc(text, out v))
            {
                grid.GiuO = true;
                Ui.Error(this, "\"" + text + "\" không phải là số.");
                e.Value = BoTinh.HienSo(ct, phien.Dl.Lay(ct.Id, dv, ky.SoThu));
                e.ParsingApplied = true;
                return;
            }
            phien.Dl.Dat(ct.Id, dv, ky.SoThu, v);
            Luu();
            e.Value = BoTinh.HienSo(ct, v);
            e.ParsingApplied = true;
        }

        void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dong.Count) return;
            var d = dong[e.RowIndex];
            if (d.Loai == 0 || d.Loai == 3) { e.CellStyle.Font = Ui.BaseBold; e.CellStyle.BackColor = d.Loai == 3 ? Ui.GroupRow : Ui.AreaRow; }
            if (d.Loai == 2) { e.CellStyle.Font = Ui.BaseItalic; e.CellStyle.ForeColor = Ui.Muted; e.CellStyle.BackColor = Ui.Computed; }
            if (e.ColumnIndex < C0) return;
            if (CoTheSua(e.RowIndex, e.ColumnIndex))
                e.CellStyle.BackColor = grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag == null ? Ui.Missing : Ui.Input;
            else if (d.Loai == 1) e.CellStyle.BackColor = Ui.Computed;
            if (d.Loai == 2 && (grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag as string) == "lech") { e.CellStyle.ForeColor = Ui.Danger; e.CellStyle.Font = Ui.BaseBold; }
        }

        void LayDoiMotTram()
        {
            if (grid.IsCurrentCellInEditMode) grid.EndEdit();
            int n = 0;
            foreach (DonVi d in phien.Dl.DonViDangDung)
            {
                var tram = phien.Dl.KhuVucCua(d.Id).Where(x => !x.Ngung).ToList();
                if (tram.Count != 1) continue;
                foreach (ChiTieu ct in cot)
                {
                    if (!NhapDuocO(ct, tram[0].Id) || phien.Bt.Thang(ct, tram[0].Id, ky.SoThu).HasValue) continue;
                    double? v = phien.Bt.Thang(ct, d.Id, ky.SoThu);
                    if (!v.HasValue) continue;
                    phien.Dl.Dat(ct.Id, tram[0].Id, ky.SoThu, v);
                    n++;
                }
            }
            if (n > 0) Luu();
            NapGiaTri();
            Ui.Info(this, n > 0 ? "Đã điền " + n + " ô trạm bằng số của đội (đội chỉ có một trạm)." : "Không có ô trạm trống nào của đội chỉ có một trạm.");
        }
    }
}
