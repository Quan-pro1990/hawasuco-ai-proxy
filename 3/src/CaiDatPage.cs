using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Cài đặt: tên công ty, người ký, ngưỡng nhắc, nối phần mềm thất thoát, sao lưu, nhập Excel.</summary>
    public class CaiDatPage : UserControl, ITrang
    {
        readonly PhienLam phien;
        readonly TextBox txtCty1, txtCty2, txtDiaDanh, txtFileTT;
        readonly NumericUpDown numNguong;
        readonly TextBox[,] ky = new TextBox[3, 3];
        readonly Label lblLienKet, lblDuLieu;

        public CaiDatPage(PhienLam phien)
        {
            this.phien = phien;
            BackColor = Ui.Background;
            Font = Ui.Base;
            Label sub;
            var header = Ui.PageHeader("Cài đặt", "Thông tin in trên báo cáo, nối phần mềm thất thoát nước, dữ liệu và sao lưu.", out sub);
            var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };

            // ---- thông tin chung
            var t1 = Bang();
            txtCty1 = ODong(t1, "Tên công ty (dòng 1)");
            txtCty2 = ODong(t1, "Tên công ty (dòng 2)");
            txtDiaDanh = ODong(t1, "Địa danh ghi ngày lập");
            numNguong = HopThoai.SoNguyen(1, 1000, 30);
            DongVao(t1, "Nhắc kiểm tra khi tăng / giảm (%)", numNguong);
            string[] vt = { "Ký bên trái", "Ký ở giữa", "Ký bên phải (lập biểu)" };
            for (int i = 0; i < 3; i++)
            {
                ky[i, 0] = ODong(t1, vt[i] + " — dòng 1");
                ky[i, 1] = ODong(t1, "dòng 2");
                ky[i, 2] = ODong(t1, "họ tên");
            }
            var luu = Ui.MakeButton("Lưu thông tin", true);
            luu.Click += (s, e) => LuuThongTin();
            DongVao(t1, "", luu);
            list.Controls.Add(The("Thông tin trên báo cáo", "Người ký mặc định chép vào tháng mới tạo; sửa riêng từng tháng ở \"Thông tin kỳ báo cáo…\".", t1));

            // ---- liên kết thất thoát
            var t2 = Bang();
            txtFileTT = new TextBox { Font = Ui.Base, Dock = DockStyle.Fill };
            Ui.SetCue(txtFileTT, "Để trống: tự tìm thatthoat.xml");
            DongVao(t2, "File thatthoat.xml", txtFileTT);
            var nut = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            var chon = Ui.MakeButton("Chọn file…", false);
            chon.Click += (s, e) => ChonFileTT();
            var tu = Ui.MakeButton("Tự tìm", false);
            tu.Click += (s, e) => { txtFileTT.Text = ""; LuuLienKet(); };
            var ap = Ui.MakeButton("Áp dụng", true);
            ap.Click += (s, e) => LuuLienKet();
            nut.Controls.Add(chon);
            nut.Controls.Add(tu);
            nut.Controls.Add(ap);
            DongVao(t2, "", nut);
            lblLienKet = Ui.MakeLabel("", Ui.Small, Ui.Muted);
            lblLienKet.MaximumSize = new Size(Ui.S(640), 0);
            DongVao(t2, "Đang dùng", lblLienKet);
            list.Controls.Add(The("Nối phần mềm thất thoát nước",
                "Chỉ tiêu \"lấy từ phần mềm thất thoát\" đọc thẳng file dữ liệu của phần mềm đó (chỉ đọc, không sửa). Để trống thì tự tìm: thư mục DuLieu cạnh file BaoCaoSXKD.exe, thư mục ThatThoatNuoc bên cạnh, rồi %AppData%\\ThatThoatNuoc. Cách gọn nhất: chép BaoCaoSXKD.exe vào cùng thư mục với ThatThoatNuoc.exe.", t2));

            // ---- dữ liệu
            var t3 = Bang();
            lblDuLieu = Ui.MakeLabel("", Ui.Small, Ui.Muted);
            lblDuLieu.MaximumSize = new Size(Ui.S(640), 0);
            DongVao(t3, "File dữ liệu", lblDuLieu);
            var nut3 = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            var sl = Ui.MakeButton("Sao lưu ngay", false);
            sl.Click += (s, e) =>
            {
                try { Ui.Info(FindForm(), "Đã sao lưu:\n" + phien.Kho.SaoLuuNgay()); }
                catch (Exception ex) { Ui.Error(FindForm(), ex.Message); }
            };
            var mo = Ui.MakeButton("Mở thư mục dữ liệu", false);
            mo.Click += (s, e) => Ui.OpenFile(FindForm(), phien.Kho.ThuMuc);
            var nx = Ui.MakeButton("Nhập số liệu từ file Excel…", true);
            nx.Click += (s, e) => NhapTuExcel();
            nut3.Controls.Add(nx);
            nut3.Controls.Add(sl);
            nut3.Controls.Add(mo);
            DongVao(t3, "", nut3);
            list.Controls.Add(The("Dữ liệu và sao lưu",
                "Mọi số liệu nằm trong 1 file sxkd.xml; mỗi lần sửa đều tự lưu, giữ bản .bak và mỗi ngày 1 bản trong thư mục SaoLuu (90 ngày).", t3));

            Controls.Add(list);
            Controls.Add(header);
        }

        static TableLayoutPanel Bang()
        {
            var t = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(230)));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(520)));
            return t;
        }

        static void DongVao(TableLayoutPanel t, string nhan, Control c)
        {
            int r = t.RowCount++;
            var l = Ui.MakeLabel(nhan, Ui.Base, Ui.Text);
            l.Margin = Ui.Pad(0, 7, 10, 0);
            t.Controls.Add(l, 0, r);
            c.Margin = Ui.Pad(0, 3, 0, 3);
            t.Controls.Add(c, 1, r);
        }

        static TextBox ODong(TableLayoutPanel t, string nhan)
        {
            var o = new TextBox { Font = Ui.Base, Dock = DockStyle.Fill };
            DongVao(t, nhan, o);
            return o;
        }

        static Control The(string ten, string moTa, Control noiDung)
        {
            var card = Ui.MakeCard();
            card.AutoSize = true;
            card.Width = Ui.S(820);
            card.Margin = Ui.Pad(0, 0, 0, 12);
            var t = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
            t.Controls.Add(Ui.MakeLabel(ten, Ui.Section, Ui.Text));
            var m = Ui.MakeLabel(moTa, Ui.Small, Ui.Muted);
            m.MaximumSize = new Size(Ui.S(780), 0);
            m.Margin = Ui.Pad(0, 2, 0, 8);
            t.Controls.Add(m);
            t.Controls.Add(noiDung);
            card.Controls.Add(t);
            return card;
        }

        public void KhiHien()
        {
            CaiDat cd = phien.Dl.CaiDat;
            txtCty1.Text = cd.TenCongTy1;
            txtCty2.Text = cd.TenCongTy2;
            txtDiaDanh.Text = cd.DiaDanh;
            numNguong.Value = (decimal)Math.Max(1, Math.Min(1000, cd.NguongCanhBao));
            for (int i = 0; i < 3; i++)
            {
                ky[i, 0].Text = cd.KyMacDinh[i].Dong1;
                ky[i, 1].Text = cd.KyMacDinh[i].Dong2;
                ky[i, 2].Text = cd.KyMacDinh[i].Ten;
            }
            txtFileTT.Text = cd.FileThatThoat;
            phien.CapNhatLienKet();
            lblLienKet.Text = phien.LienKet.MoTa();
            lblLienKet.ForeColor = phien.LienKet.CoDuLieu ? Ui.Success : Ui.Warning;
            lblDuLieu.Text = phien.Kho.DuongDan;
        }

        void LuuThongTin()
        {
            CaiDat cd = phien.Dl.CaiDat;
            cd.TenCongTy1 = txtCty1.Text.Trim();
            cd.TenCongTy2 = txtCty2.Text.Trim();
            cd.DiaDanh = txtDiaDanh.Text.Trim();
            cd.NguongCanhBao = (double)numNguong.Value;
            for (int i = 0; i < 3; i++) cd.KyMacDinh[i] = new NguoiKy(ky[i, 0].Text.Trim(), ky[i, 1].Text.Trim(), ky[i, 2].Text.Trim());
            phien.Luu(this);
            Ui.Info(FindForm(), "Đã lưu.");
        }

        void ChonFileTT()
        {
            using (var dlg = new OpenFileDialog { Filter = "Dữ liệu thất thoát nước (thatthoat.xml)|thatthoat.xml|XML (*.xml)|*.xml", Title = "Chọn file dữ liệu của phần mềm thất thoát nước" })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                txtFileTT.Text = dlg.FileName;
                LuuLienKet();
            }
        }

        void LuuLienKet()
        {
            string p = txtFileTT.Text.Trim();
            if (p.Length > 0 && !File.Exists(p)) { Ui.Error(FindForm(), "Không có file:\n" + p); return; }
            phien.Dl.CaiDat.FileThatThoat = p;
            phien.LienKet.NapNeuCan();
            phien.Luu(null);
            KhiHien();
        }

        void NhapTuExcel()
        {
            using (var f = new NhapTuExcel(phien)) f.ShowDialog(FindForm());
        }

        public void MoNhapExcel() { NhapTuExcel(); }
    }
}
