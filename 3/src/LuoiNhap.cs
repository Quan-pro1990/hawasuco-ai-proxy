using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Lưới nhập số: Enter xuống ô nhập kế tiếp (bỏ qua ô tự tính), Delete xoá ô, Ctrl+V dán cả khối từ Excel.
    /// </summary>
    class LuoiNhap : DataGridView
    {
        public Func<int, int, bool> CoTheSua = (r, c) => false;
        /// <summary>Ghi giá trị vào ô (r, c); trả false nếu không nhận. Dùng khi dán / xoá.</summary>
        public Func<int, int, double?, bool> GhiO = (r, c, v) => false;
        /// <summary>Ô chữ (vd ghi chú): ghi chữ dán vào; trả về false nếu ô không phải ô chữ.</summary>
        public Func<int, int, string, bool> GhiChuO = null;
        /// <summary>Gọi sau khi dán / xoá nhiều ô (để lưu một lần).</summary>
        public Action XongNhieuO = () => { };
        public bool GiuO;

        public LuoiNhap()
        {
            Ui.StyleGrid(this);
            SelectionMode = DataGridViewSelectionMode.CellSelect;
            MultiSelect = true;
            EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        }

        protected override void OnCellBeginEdit(DataGridViewCellCancelEventArgs e)
        {
            if (!CoTheSua(e.RowIndex, e.ColumnIndex)) { e.Cancel = true; return; }
            base.OnCellBeginEdit(e);
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Enter && (keyData & (Keys.Control | Keys.Alt)) == 0)
            {
                DiTiep((keyData & Keys.Shift) != 0 ? -1 : 1);
                return true;
            }
            return base.ProcessDialogKey(keyData);
        }

        protected override bool ProcessDataGridViewKey(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Control && !e.Alt)
            {
                DiTiep(e.Shift ? -1 : 1);
                return true;
            }
            if (!IsCurrentCellInEditMode)
            {
                if (e.KeyCode == Keys.Delete) { XoaChon(); return true; }
                if (e.KeyCode == Keys.V && e.Control) { Dan(); return true; }
            }
            return base.ProcessDataGridViewKey(e);
        }

        void DiTiep(int dir)
        {
            if (CurrentCell == null) return;
            int col = CurrentCell.ColumnIndex, row = CurrentCell.RowIndex;
            GiuO = false;
            if (IsCurrentCellInEditMode && !EndEdit()) return;
            if (GiuO || CurrentCell == null || IsCurrentCellInEditMode) return;
            for (int r = row + dir; r >= 0 && r < RowCount; r += dir)
            {
                if (CoTheSua(r, col))
                {
                    try { CurrentCell = Rows[r].Cells[col]; }
                    catch (InvalidOperationException) { }
                    return;
                }
            }
        }

        /// <summary>Đến ô nhập đầu tiên từ dòng [r] trở xuống ở cột [c].</summary>
        public void DenONhap(int r, int c)
        {
            if (!IsHandleCreated) return;
            for (int i = Math.Max(0, r); i < RowCount; i++)
                if (CoTheSua(i, c))
                {
                    try { CurrentCell = Rows[i].Cells[c]; } catch (Exception) { }
                    return;
                }
        }

        void XoaChon()
        {
            bool co = false;
            foreach (DataGridViewCell cell in SelectedCells)
                if (CoTheSua(cell.RowIndex, cell.ColumnIndex) && GhiO(cell.RowIndex, cell.ColumnIndex, null)) co = true;
            if (co) XongNhieuO();
        }

        /// <summary>Dán khối số từ Excel (tab giữa cột, xuống dòng giữa dòng) bắt đầu từ ô đang chọn; bỏ qua ô không nhập được.</summary>
        void Dan()
        {
            if (CurrentCell == null || !Clipboard.ContainsText()) return;
            string text = Clipboard.GetText().Replace("\r\n", "\n").TrimEnd('\n');
            string[] lines = text.Split('\n');
            int r0 = CurrentCell.RowIndex, c0 = CurrentCell.ColumnIndex;
            int nhan = 0, loi = 0;
            int r = r0;
            foreach (string line in lines)
            {
                // bỏ qua dòng không nhập được (dòng nhóm, dòng công thức) để dán 1 cột số liền từ Excel
                while (r < RowCount && !CoTheSuaDong(r, c0, line.Split('\t').Length)) r++;
                if (r >= RowCount) break;
                string[] cells = line.Split('\t');
                for (int j = 0; j < cells.Length; j++)
                {
                    int c = c0 + j;
                    if (c >= ColumnCount) break;
                    if (!CoTheSua(r, c)) continue;
                    if (GhiChuO != null && GhiChuO(r, c, cells[j])) { nhan++; continue; }
                    double? v;
                    if (!So.TryDoc(cells[j], out v)) { loi++; continue; }
                    if (GhiO(r, c, v)) nhan++;
                }
                r++;
            }
            if (nhan > 0) XongNhieuO();
            if (loi > 0) Ui.Error(FindForm(), loi + " ô dán vào không phải là số nên đã bỏ qua.");
        }

        bool CoTheSuaDong(int r, int c0, int n)
        {
            for (int j = 0; j < n && c0 + j < ColumnCount; j++) if (CoTheSua(r, c0 + j)) return true;
            return false;
        }
    }

    /// <summary>Mục trong ô chọn tháng.</summary>
    class MucKy
    {
        public KyBaoCao Ky;
        public MucKy(KyBaoCao k) { Ky = k; }
        public override string ToString() { return Ky.Ten + (Ky.Khoa ? "  (đã khoá)" : ""); }
    }

    class MucChon<T>
    {
        public T GiaTri;
        public string Ten;
        public MucChon(T v, string ten) { GiaTri = v; Ten = ten; }
        public override string ToString() { return Ten; }
    }

    /// <summary>Trang được báo khi hiện ra (để cập nhật số liệu mới nhất).</summary>
    interface ITrang
    {
        void KhiHien();
    }
}
