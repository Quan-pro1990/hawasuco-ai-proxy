using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace TinhLuong
{
    public enum LoaiBaoCao { CongDoan, BaoHiem, ThueThang, QuyetToan }

    /// <summary>Trang xem bảng công đoàn / bảo hiểm / thuế tháng / quyết toán năm, có xuất Excel và in.</summary>
    public class BaoCaoPage : Trang
    {
        readonly LoaiBaoCao loai;
        readonly DataGridView g = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
        readonly Label phu, tom;
        readonly ComboBox cboNam = Ui.MakeCombo(90);
        bool dangNap;

        static readonly string[] Tua = { "Công đoàn", "Bảo hiểm bắt buộc", "Thuế TNCN tháng", "Quyết toán thuế TNCN năm" };
        static readonly string[] TenTep = { "CongDoan_", "BaoHiem_", "ThueTNCN_", "QuyetToanTNCN_" };
        static readonly string[][] TenCot =
        {
            new[] { "Mã NV", "Họ và tên", "Phòng ban", "Đoàn viên", "Lương đóng BHXH", "Đoàn phí (người lao động)", "Kinh phí CĐ (đơn vị)" },
            new[] { "Mã NV", "Họ và tên", "Lương đóng BHXH, YT", "Lương đóng BHTN", "NLĐ: BHXH", "NLĐ: BHYT", "NLĐ: BHTN", "Cộng NLĐ", "DN: BHXH", "DN: BHYT", "DN: BHTN", "Cộng DN", "Tổng nộp" },
            new[] { "Mã NV", "Họ và tên", "Loại lao động", "Tổng thu nhập", "Không chịu thuế", "Chịu thuế", "Bảo hiểm", "Giảm trừ bản thân", "Giảm trừ NPT", "Giảm trừ khác", "Tính thuế", "Thuế TNCN" },
            new[] { "Mã NV", "Họ và tên", "Số tháng", "Chịu thuế", "Bảo hiểm", "Giảm trừ bản thân", "Giảm trừ NPT", "Giảm trừ khác", "Tính thuế", "Thuế phải nộp", "Đã khấu trừ", "Nộp thêm", "Nộp thừa" }
        };

        public BaoCaoPage(MainForm f, LoaiBaoCao loai) : base(f)
        {
            this.loai = loai;
            Control dau = Ui.PageHeader(Tua[(int)loai], "", out phu);
            FlowLayoutPanel nut = ThanhNut();
            if (loai == LoaiBaoCao.QuyetToan)
            {
                Label l = Ui.MakeLabel("Năm:", Ui.Base, Ui.Text);
                l.Margin = Ui.Pad(0, 8, 4, 0);
                cboNam.Margin = Ui.Pad(0, 5, 14, 0);
                nut.Controls.Add(l);
                nut.Controls.Add(cboNam);
                cboNam.SelectedIndexChanged += (s, e) => { if (!dangNap) Hien(); };
            }
            Nut(nut, "Xuất Excel", true, () => { if (San()) XuatExcel(Tao, TenTep[(int)loai] + KyDangXem); });
            Nut(nut, "In", false, () => { if (San()) InBaoCao.In(this, Tao, Tua[(int)loai]); });

            Ui.StyleGrid(g);
            string[] cot = TenCot[(int)loai];
            for (int i = 0; i < cot.Length; i++)
            {
                bool so = i > 1 && cot[i] != "Phòng ban" && cot[i] != "Loại lao động" && cot[i] != "Đoàn viên";
                g.Columns.Add(Ui.Col(cot[i], i == 0 ? 70 : i == 1 ? 190 : cot[i] == "Số tháng" ? 60 : cot[i] == "Đoàn viên" ? 70 : 118, so));
            }
            g.Columns[1].Frozen = true;

            Panel the = Ui.MakeCard();
            the.Dock = DockStyle.Bottom;
            the.Height = Ui.S(loai == LoaiBaoCao.CongDoan ? 96 : 60);
            tom = new Label { Dock = DockStyle.Fill, ForeColor = Ui.Text };
            the.Controls.Add(tom);
            Controls.Add(g);
            Controls.Add(the);
            Controls.Add(nut);
            Controls.Add(dau);
        }

        int Nam { get { return cboNam.SelectedItem == null ? 0 : (int)cboNam.SelectedItem; } }
        int KyDangXem { get { return loai == LoaiBaoCao.QuyetToan ? Nam : F.ThangChon; } }

        bool San()
        {
            if (F.BangChon != null) return true;
            Ui.Info(this, "Chưa có bảng lương nào.");
            return false;
        }

        XSo Tao()
        {
            return loai == LoaiBaoCao.CongDoan ? BaoCaoLuong.CongDoan(Dl, F.BangChon) : loai == LoaiBaoCao.BaoHiem ? BaoCaoLuong.BaoHiem(Dl, F.BangChon)
                 : loai == LoaiBaoCao.ThueThang ? BaoCaoLuong.ThueThang(Dl, F.BangChon) : BaoCaoLuong.QuyetToanNam(Dl, Nam);
        }

        public override void Nap()
        {
            if (loai == LoaiBaoCao.QuyetToan)
            {
                int cu = Nam;
                dangNap = true;
                cboNam.Items.Clear();
                foreach (int n in Dl.Bang.Select(b => b.Thang / 100).Distinct().OrderByDescending(x => x)) cboNam.Items.Add(n);
                if (cboNam.Items.Contains(cu)) cboNam.SelectedItem = cu;
                else if (cboNam.Items.Contains(F.ThangChon / 100)) cboNam.SelectedItem = F.ThangChon / 100;
                dangNap = false;
            }
            Hien();
        }

        /// <summary>chu: các cột chữ đầu; so: các cột số được cộng ở dòng cuối.</summary>
        void Do<T>(IEnumerable<T> ds, Func<T, object[]> chu, Func<T, decimal[]> so)
        {
            decimal[] tong = null;
            int nChu = 0;
            foreach (T x in ds)
            {
                object[] a = chu(x);
                decimal[] v = so(x);
                nChu = a.Length;
                tong = tong == null ? v : tong.Zip(v, (p, q) => p + q).ToArray();
                g.Rows.Add(a.Concat(v.Select(z => (object)So.DongTrong(z))).ToArray());
            }
            if (tong == null) return;
            var cuoi = new object[nChu];
            cuoi[1] = "CỘNG (" + g.Rows.Count + " người)";
            int r = g.Rows.Add(cuoi.Concat(tong.Select(z => (object)So.DongTrong(z))).ToArray());
            g.Rows[r].DefaultCellStyle.BackColor = Ui.GroupRow;
            g.Rows[r].DefaultCellStyle.Font = Ui.BaseBold;
        }

        void Hien()
        {
            g.Rows.Clear();
            tom.Text = "";
            BangLuongThang b = F.BangChon;
            if (b == null) { phu.Text = "Chưa có bảng lương nào."; return; }
            MucLuat m = Dl.LuatCua(b);
            phu.Text = "Tháng " + Ky.Chu(b.Thang);
            if (loai == LoaiBaoCao.QuyetToan)
            {
                List<DongQuyetToan> ds = BoTinh.QuyetToan(Dl, Nam);
                int n = Dl.Bang.Count(x => x.Thang / 100 == Nam);
                phu.Text = n < 12 ? "TẠM TÍNH: mới có " + n + "/12 tháng, giảm trừ bản thân đã tính đủ 12 tháng" : "Đủ 12 tháng";
                Do(ds, q => new object[] { q.D.Ma, q.D.HoTen, q.SoThang },
                    q => new[] { q.ChiuThue, q.BaoHiem, q.GiamTruBT, q.GiamTruNPT, q.GiamTruKhac, q.TinhThue, q.PhaiNop, q.DaKhauTru, Math.Max(0, q.ChenhLech), Math.Max(0, -q.ChenhLech) });
                tom.Text = "Chỉ gồm người có HĐLĐ từ 3 tháng và thu nhập trả tại đơn vị. Người có thu nhập nơi khác thì tự quyết toán.";
                return;
            }
            List<KetQua> kq = BoTinh.TinhBang(Dl, b);
            if (loai == LoaiBaoCao.CongDoan)
            {
                Do(kq.Where(k => k.D.DoanVien || k.KinhPhiCD > 0), k => new object[] { k.D.Ma, k.D.HoTen, k.D.PhongBan, k.D.DoanVien ? "✓" : "" }, k => new[] { k.NenBH, k.DoanPhi, k.KinhPhiCD });
                BaoCaoLuong.TongCD c = BaoCaoLuong.TinhCD(Dl, b);
                phu.Text += " – " + c.DoanVien + " đoàn viên; đoàn phí " + So.Dong(m.DoanPhi) + "% lương đóng BHXH, tối đa " + So.Dong(BoTinh.Tron(m.LuongCoSo * m.TranDoanPhi / 100)) + " đ; kinh phí " + So.Dong(m.KinhPhiCD) + "% do đơn vị đóng";
                tom.Text = "Đoàn phí " + So.Dong(c.DoanPhi) + ": để lại cơ sở " + So.Dong(m.GiuLaiDoanPhi) + "% = " + So.Dong(c.DoanPhiGiu) + ", nộp cấp trên " + So.Dong(c.DoanPhiNop)
                    + "\nKinh phí công đoàn " + So.Dong(c.KinhPhi) + ": để lại cơ sở " + So.Dong(m.GiuLaiKinhPhi) + "% = " + So.Dong(c.KinhPhiGiu) + ", nộp cấp trên " + So.Dong(c.KinhPhiNop);
            }
            else if (loai == LoaiBaoCao.BaoHiem)
            {
                Do(kq.Where(k => k.CoBH), k => new object[] { k.D.Ma, k.D.HoTen }, k => new[] { k.NenBH, k.NenBHTN, k.Bhxh, k.Bhyt, k.Bhtn, k.BhNld, k.BhxhDn, k.BhytDn, k.BhtnDn, k.BhDn, k.BhNld + k.BhDn });
                tom.Text = "Mức đóng tối đa: BHXH, BHYT trên " + So.Dong(m.SoLanTran * m.LuongCoSo) + " đ; BHTN trên " + So.Dong(m.SoLanTran * m.ToiThieuVung(Dl.VungCua(b))) + " đ.";
            }
            else
            {
                Do(kq, k => new object[] { k.D.Ma, k.D.HoTen, NhapNhanVien.TenLoai[(int)k.D.Loai] },
                    k => new[] { k.Tong, k.MienThue, k.ChiuThue, k.BhNld, k.GiamTruBT, k.GiamTruNPT, k.D.GiamTruKhac, k.TinhThue, k.Thue });
                tom.Text = "Số người bị khấu trừ thuế: " + kq.Count(k => k.Thue > 0) + "  •  Tổng thuế khấu trừ: " + So.Dong(kq.Sum(k => k.Thue)) + " đ";
            }
        }
    }
}
