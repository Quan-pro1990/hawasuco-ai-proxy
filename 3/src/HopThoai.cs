using System;
using System.Drawing;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Hộp thoại đơn giản: các dòng "nhãn — ô nhập", nút Đồng ý / Huỷ.</summary>
    class HopThoai : Form
    {
        readonly TableLayoutPanel bang;
        readonly Button ok;
        public Func<string> KiemTra = () => null;   // trả thông báo lỗi để không đóng hộp thoại

        public HopThoai(string tieuDe, int rong)
        {
            Text = tieuDe;
            Font = Ui.Base;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Ui.Surface;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = Ui.Pad(16, 14, 16, 12);

            var ngoai = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
            bang = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0) };
            bang.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bang.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(rong)));
            ngoai.Controls.Add(bang);

            var nut = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = Ui.Pad(0, 12, 0, 0) };
            var huy = Ui.MakeButton("Huỷ", false);
            huy.DialogResult = DialogResult.Cancel;
            huy.Margin = new Padding(0);
            ok = Ui.MakeButton("Đồng ý", true);
            ok.Click += (s, e) =>
            {
                string loi = KiemTra();
                if (loi != null) { Ui.Error(this, loi); return; }
                DialogResult = DialogResult.OK;
            };
            nut.Controls.Add(huy);
            nut.Controls.Add(ok);
            ngoai.Controls.Add(nut);
            Controls.Add(ngoai);
            AcceptButton = ok;
            CancelButton = huy;
        }

        public T Them<T>(string nhan, T control) where T : Control
        {
            int r = bang.RowCount++;
            bang.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            if (nhan != null)
            {
                var l = Ui.MakeLabel(nhan, Ui.Base, Ui.Text);
                l.Margin = Ui.Pad(0, 7, 12, 4);
                bang.Controls.Add(l, 0, r);
            }
            control.Margin = Ui.Pad(0, 3, 0, 4);
            control.Dock = DockStyle.Fill;
            bang.Controls.Add(control, 1, r);
            if (nhan == null) bang.SetColumnSpan(control, 1);
            return control;
        }

        public Label ThemGhiChu(string text)
        {
            var l = Ui.MakeLabel(text, Ui.Small, Ui.Muted);
            l.MaximumSize = new Size(Ui.S(520), 0);
            l.Margin = Ui.Pad(0, 0, 0, 6);
            int r = bang.RowCount++;
            bang.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bang.Controls.Add(l, 1, r);
            return l;
        }

        public static TextBox O(string giaTri)
        {
            var t = Ui.MakeText(200);
            t.Text = giaTri ?? "";
            return t;
        }

        public static ComboBox Chon(params object[] items)
        {
            var c = Ui.MakeCombo(200);
            c.Items.AddRange(items);
            if (c.Items.Count > 0) c.SelectedIndex = 0;
            return c;
        }

        public static NumericUpDown SoNguyen(int min, int max, int v)
        {
            var n = new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, v)), Font = Ui.Base, Width = Ui.S(90) };
            return n;
        }

        public static CheckBox Hop(string text, bool v)
        {
            return new CheckBox { Text = text, Checked = v, AutoSize = true, Font = Ui.Base };
        }
    }
}
