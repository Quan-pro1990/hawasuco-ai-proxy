using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace TinhLuong
{
    /// <summary>Bảng lương tháng: ô vàng để nhập, ô xám tự tính. Dán được nhiều ô chép từ Excel.</summary>
    public class BangLuongPage : Trang
    {
        class Cot
        {
            public string Ten;
            public int Rong;
            public Func<KetQua, string> Xem;
            public Func<DongLuong, string, bool> Dat;     // null = cột tự tính
            public Func<KetQua, decimal> Tong;            // có thì cộng ở dòng cuối
            public string Nhac;
        }

        static Cot Nhap(string ten, int rong, Func<DongLuong, decimal> lay, Action<DongLuong, decimal> dat, bool tong, string nhac)
        {
            return new Cot
            {
                Ten = ten, Rong = rong, Nhac = nhac, Xem = k => So.DongTrong(lay(k.D)),
                Dat = (d, s) => { decimal v; if (!So.TryTien(s, out v)) return false; dat(d, v); return true; },
                Tong = tong ? (Func<KetQua, decimal>)(k => lay(k.D)) : null
            };
        }

        static Cot Tinh(string ten, int rong, Func<KetQua, decimal> lay)
        {
            return new Cot { Ten = ten, Rong = rong, Xem = k => So.DongTrong(lay(k)), Tong = lay };
        }

        static readonly string[] TenCheDo = { "Tự động", "Có", "Không" };

        static readonly Cot[] CacCot =
        {
            new Cot { Ten = "Mã NV", Rong = 62, Xem = k => k.D.Ma },
            new Cot { Ten = "Họ và tên", Rong = 170, Xem = k => k.D.HoTen },
            new Cot { Ten = "Phòng ban", Rong = 120, Xem = k => k.D.PhongBan },
            new Cot { Ten = "Ngày công", Rong = 60, Xem = k => So.Dong(k.D.NgayCong), Nhac = "Gồm cả ngày phép, lễ hưởng nguyên lương",
                      Dat = (d, s) => { decimal v; if (!So.TryTien(s, out v) || v > 31) return false; d.NgayCong = v; return true; } },
            Nhap("TC ngày thường", 64, d => d.TcThuong, (d, v) => d.TcThuong = v, false, "Giờ làm thêm ngày thường (150%)"),
            Nhap("TC ngày nghỉ", 60, d => d.TcNghi, (d, v) => d.TcNghi = v, false, "Giờ làm thêm ngày nghỉ hằng tuần (200%)"),
            Nhap("TC lễ, tết", 60, d => d.TcLe, (d, v) => d.TcLe = v, false, "Giờ làm thêm ngày lễ, tết (300%, chưa kể lương ngày lễ)"),
            Nhap("TC đêm thường", 64, d => d.TcDemThuong, (d, v) => d.TcDemThuong = v, false, "Giờ làm thêm ban đêm ngày thường (200%)"),
            Nhap("TC đêm nghỉ", 60, d => d.TcDemNghi, (d, v) => d.TcDemNghi = v, false, "Giờ làm thêm ban đêm ngày nghỉ tuần (270%)"),
            Nhap("TC đêm lễ", 60, d => d.TcDemLe, (d, v) => d.TcDemLe = v, false, "Giờ làm thêm ban đêm ngày lễ, tết (390%)"),
            Nhap("Giờ ca đêm", 60, d => d.GioDem, (d, v) => d.GioDem = v, false, "Giờ làm ca đêm trong giờ chuẩn: chỉ tính thêm phần phụ trội 30%"),
            Nhap("Thưởng, khác (chịu thuế)", 104, d => d.Thuong, (d, v) => d.Thuong = v, true, "Thưởng, lương tháng 13, truy lĩnh... tính vào thu nhập chịu thuế"),
            Nhap("Thu nhập không chịu thuế", 104, d => d.MienThueKhac, (d, v) => d.MienThueKhac = v, true, "Các khoản khác không chịu thuế trong tháng"),
            Tinh("Tổng thu nhập", 110, k => k.Tong),
            Tinh("BHXH, YT, TN", 100, k => k.BhNld),
            Tinh("Đoàn phí", 80, k => k.DoanPhi),
            Tinh("Thuế TNCN", 100, k => k.Thue),
            Nhap("Tạm ứng", 100, d => d.TamUng, (d, v) => d.TamUng = v, true, null),
            Nhap("Khấu trừ khác", 96, d => d.KhauTruKhac, (d, v) => d.KhauTruKhac = v, true, null),
            Tinh("THỰC LĨNH", 116, k => k.ThucLinh),
            Nhap("Làm thêm chịu thuế", 100, d => d.TcChiuThue, (d, v) => d.TcChiuThue = v, true, "Tiền của số giờ làm thêm vượt giới hạn luật cho phép: không được miễn thuế"),
            Nhap("Giảm trừ thuế khác", 100, d => d.GiamTruKhac, (d, v) => d.GiamTruKhac = v, true, "Từ thiện, hưu trí tự nguyện... đủ chứng từ, được trừ khi tính thuế"),
            new Cot { Ten = "Đóng BH tháng này", Rong = 86, Xem = k => TenCheDo[(int)k.D.CheDoBH], Nhac = "Tự động: nghỉ không lương từ 14 ngày thì không đóng. Gõ Có / Không để ép.",
                      Dat = (d, s) =>
                      {
                          s = (s ?? "").Trim();
                          int i = s == "" ? 0 : Array.FindIndex(TenCheDo, x => string.Equals(x, s, StringComparison.OrdinalIgnoreCase));
                          if (i < 0) return false;
                          d.CheDoBH = (CheDoBH)i;
                          return true;
                      } },
            new Cot { Ten = "Ghi chú", Rong = 160, Xem = k => k.D.GhiChuThang, Dat = (d, s) => { d.GhiChuThang = (s ?? "").Trim(); return true; } }
        };

        readonly DataGridView g = new DataGridView { Dock = DockStyle.Fill };
        readonly Label phu, tomTat, chiTiet;
        readonly TextBox txtCong = Ui.MakeText(54);
        readonly Button btnChot;
        readonly Button[] nutSua;
        List<KetQua> kq = new List<KetQua>();
        bool dangNap;

        public BangLuongPage(MainForm f) : base(f)
        {
            Control dau = Ui.PageHeader("Bảng lương", "", out phu);
            FlowLayoutPanel nut = ThanhNut();
            Label l = Ui.MakeLabel("Công chuẩn:", Ui.Base, Ui.Text);
            l.Margin = Ui.Pad(0, 8, 4, 0);
            txtCong.Margin = Ui.Pad(0, 5, 14, 0);
            nut.Controls.Add(l);
            nut.Controls.Add(txtCong);
            Button a = Nut(nut, "Thêm người", false, ThemNguoi);
            Button b = Nut(nut, "Bỏ khỏi bảng", false, BoNguoi);
            Button c = Nut(nut, "Cập nhật từ hồ sơ", false, CapNhatHoSo);
            btnChot = Nut(nut, "Chốt tháng", false, Chot);
            Button x = Nut(nut, "Xóa bảng tháng", false, XoaBang);
            Nut(nut, "Xuất Excel", true, () => { if (San()) XuatExcel(() => BaoCaoLuong.BangLuong(Dl, F.BangChon), "BangLuong_" + F.ThangChon); });
            Nut(nut, "In bảng", false, () => { if (San()) InBaoCao.In(this, () => BaoCaoLuong.BangLuong(Dl, F.BangChon), "Bảng lương"); });
            Nut(nut, "In phiếu lương 1 người", false, PhieuMotNguoi);
            Nut(nut, "Phiếu lương tất cả (Excel)", false, () => { if (San() && kq.Count > 0) XuatExcel(() => BaoCaoLuong.PhieuLuong(Dl, F.BangChon, kq), "PhieuLuong_" + F.ThangChon); });
            Nut(nut, "DS chuyển khoản", false, ChuyenKhoan);
            nutSua = new[] { a, b, c, x };

            Ui.StyleGrid(g);
            g.ColumnHeadersHeight = Ui.S(62);
            g.SelectionMode = DataGridViewSelectionMode.CellSelect;
            g.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
            foreach (Cot k in CacCot)
            {
                bool chu = k.Ten == "Mã NV" || k.Ten == "Họ và tên" || k.Ten == "Phòng ban" || k.Ten == "Ghi chú";
                DataGridViewTextBoxColumn col = Ui.Col(k.Ten, k.Rong, !chu);
                col.ToolTipText = k.Nhac ?? "";
                g.Columns.Add(col);
            }
            g.Columns[0].Frozen = g.Columns[1].Frozen = true;
            g.CellEndEdit += (s, e) => SuaO(e.RowIndex, e.ColumnIndex);
            g.CellBeginEdit += (s, e) => { if (!SuaDuoc(e.RowIndex, e.ColumnIndex)) e.Cancel = true; };
            g.CurrentCellChanged += (s, e) => { if (!dangNap) HienChiTiet(); };
            g.KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.V) { Dan(); e.Handled = true; }
                else if (e.KeyCode == Keys.Delete) { XoaO(); e.Handled = true; }
            };

            Panel the = Ui.MakeCard();
            the.Dock = DockStyle.Bottom;
            the.Height = Ui.S(142);
            tomTat = new Label { Dock = DockStyle.Top, Height = Ui.S(26), Font = Ui.BaseBold, ForeColor = Ui.Primary };
            chiTiet = new Label { Dock = DockStyle.Fill, Font = Ui.Small, ForeColor = Ui.Text };
            the.Controls.Add(chiTiet);
            the.Controls.Add(tomTat);

            txtCong.Leave += (s, e) => DoiCong();
            txtCong.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { DoiCong(); e.SuppressKeyPress = true; } };
            Controls.Add(g);
            Controls.Add(the);
            Controls.Add(nut);
            Controls.Add(dau);
        }

        public override bool RoiTrang() { return !g.IsCurrentCellInEditMode || g.EndEdit(); }

        bool San()
        {
            if (F.BangChon == null) { Ui.Info(this, "Chưa có bảng lương. Bấm \"+ Tạo bảng lương tháng\" ở bên trái."); return false; }
            return RoiTrang();
        }

        bool SuaDuoc(int r, int c)
        {
            return F.BangChon != null && !F.BangChon.DaChot && r >= 0 && r < kq.Count && c >= 0 && CacCot[c].Dat != null;
        }

        public override void Nap()
        {
            BangLuongThang b = F.BangChon;
            bool sua = b != null && !b.DaChot;
            foreach (Button n in nutSua) n.Enabled = sua;
            txtCong.Enabled = sua;
            btnChot.Enabled = b != null;
            btnChot.Text = b != null && b.DaChot ? "Mở chốt" : "Chốt tháng";
            txtCong.Text = b == null ? "" : So.Dong(b.CongChuan);
            phu.Text = b == null ? "Chưa có bảng lương. Thêm nhân viên rồi bấm \"+ Tạo bảng lương tháng\"."
                : "Tháng " + Ky.Chu(b.Thang) + (b.DaChot ? " – đã chốt, chỉ xem" : " – ô vàng để nhập, ô xám tự tính; dán được từ Excel; mọi thay đổi tự lưu");
            int r = g.CurrentCell == null ? 0 : g.CurrentCell.RowIndex, c = g.CurrentCell == null ? 3 : g.CurrentCell.ColumnIndex;
            kq = b == null ? new List<KetQua>() : BoTinh.TinhBang(Dl, b);
            dangNap = true;
            int can = kq.Count == 0 ? 0 : kq.Count + 1;
            if (g.Rows.Count != can)
            {
                g.Rows.Clear();
                if (can > 0) g.Rows.Add(can);
            }
            HienSo();
            if (can > 0) g.CurrentCell = g[c, Math.Min(r, kq.Count - 1)];
            dangNap = false;
            HienChiTiet();
        }

        void HienSo()
        {
            bool khoa = F.BangChon != null && F.BangChon.DaChot;
            for (int i = 0; i < kq.Count; i++)
                for (int c = 0; c < CacCot.Length; c++)
                {
                    DataGridViewCell o = g[c, i];
                    o.Value = CacCot[c].Xem(kq[i]);
                    o.Style.BackColor = CacCot[c].Dat != null ? (khoa ? Ui.Surface : Ui.Input) : c > 2 ? Ui.Computed : Ui.Surface;
                    o.Style.ForeColor = c == 1 && kq[i].CanhBao.Count > 0 ? Ui.Danger : Ui.Text;
                    o.ToolTipText = c == 1 ? string.Join("\n", kq[i].CanhBao) : "";
                    if (CacCot[c].Ten == "THỰC LĨNH") o.Style.Font = Ui.BaseBold;
                }
            if (kq.Count == 0) return;
            for (int c = 0; c < CacCot.Length; c++)
            {
                DataGridViewCell o = g[c, kq.Count];
                o.Value = c == 1 ? "CỘNG (" + kq.Count + " người)" : CacCot[c].Tong != null ? So.DongTrong(kq.Sum(CacCot[c].Tong)) : "";
                o.Style.BackColor = Ui.GroupRow;
                o.Style.Font = Ui.BaseBold;
                o.ReadOnly = true;
            }
        }

        void TinhLai()
        {
            F.Luu();
            kq = BoTinh.TinhBang(Dl, F.BangChon);
            HienSo();
            HienChiTiet();
        }

        void SuaO(int r, int c)
        {
            if (!SuaDuoc(r, c)) return;
            string s = Convert.ToString(g[c, r].Value);
            if (s == CacCot[c].Xem(kq[r])) return;
            if (!CacCot[c].Dat(kq[r].D, s))
            {
                g[c, r].Value = CacCot[c].Xem(kq[r]);
                Ui.Error(this, "Giá trị \"" + s + "\" không hợp lệ ở cột " + CacCot[c].Ten + ".");
                return;
            }
            TinhLai();
        }

        void Dan()
        {
            if (g.CurrentCell == null || !Clipboard.ContainsText()) return;
            string[] dong = Clipboard.GetText().Replace("\r", "").TrimEnd('\n').Split('\n');
            int r0 = g.CurrentCell.RowIndex, c0 = g.CurrentCell.ColumnIndex, loi = 0, sua = 0;
            for (int i = 0; i < dong.Length; i++)
            {
                string[] o = dong[i].Split('\t');
                for (int j = 0; j < o.Length && c0 + j < CacCot.Length; j++)
                {
                    if (!SuaDuoc(r0 + i, c0 + j)) continue;
                    if (CacCot[c0 + j].Dat(kq[r0 + i].D, o[j])) sua++; else loi++;
                }
            }
            if (sua > 0) TinhLai();
            if (loi > 0) Ui.Error(this, loi + " ô không đọc được số, giữ nguyên giá trị cũ.");
        }

        void XoaO()
        {
            bool sua = false;
            foreach (DataGridViewCell o in g.SelectedCells)
                if (SuaDuoc(o.RowIndex, o.ColumnIndex)) sua |= CacCot[o.ColumnIndex].Dat(kq[o.RowIndex].D, "");
            if (sua) TinhLai();
        }

        KetQua DangChon { get { return g.CurrentCell != null && g.CurrentCell.RowIndex < kq.Count ? kq[g.CurrentCell.RowIndex] : null; } }

        void HienChiTiet()
        {
            KetQua k = DangChon;
            if (k == null)
            {
                tomTat.Text = kq.Count == 0 ? "" : "Toàn đơn vị";
                chiTiet.Text = kq.Count == 0 ? "" : "Tổng thu nhập " + So.Dong(kq.Sum(x => x.Tong)) + "  •  Doanh nghiệp đóng BH " + So.Dong(kq.Sum(x => x.BhDn))
                    + "  •  Kinh phí công đoàn " + So.Dong(kq.Sum(x => x.KinhPhiCD)) + "  •  Tổng chi phí " + So.Dong(kq.Sum(x => x.ChiPhi));
                return;
            }
            tomTat.Text = k.D.HoTen + " – thực lĩnh " + So.Dong(k.ThucLinh) + " đ";
            var s = new List<string>();
            s.Add("Lương " + So.Dong(k.LuongTG) + "  •  Phụ cấp " + So.Dong(k.PhuCapCV + k.PhuCapKhac + k.Khoan) + "  •  Ăn ca " + So.Dong(k.AnCa)
                + "  •  Làm thêm, đêm " + So.Dong(k.TienTC + k.TienDem) + "  •  Lương đóng BH " + So.Dong(k.NenBH) + "  •  DN đóng BH " + So.Dong(k.BhDn) + ", KPCĐ " + So.Dong(k.KinhPhiCD));
            s.AddRange(BaoCaoLuong.GiaiThichThue(k, Dl.LuatCua(F.BangChon)));
            if (k.CanhBao.Count > 0) s.Add("⚠ " + string.Join(";  ", k.CanhBao));
            chiTiet.Text = string.Join("\n", s);
        }

        void DoiCong()
        {
            BangLuongThang b = F.BangChon;
            if (b == null || b.DaChot || txtCong.Text == So.Dong(b.CongChuan)) return;
            decimal v;
            if (!So.TryTien(txtCong.Text, out v) || v <= 0 || v > 31)
            {
                txtCong.Text = So.Dong(b.CongChuan);
                Ui.Error(this, "Công chuẩn phải từ 1 đến 31.");
                return;
            }
            foreach (DongLuong d in b.Dong.Where(x => x.NgayCong == b.CongChuan)) d.NgayCong = v;   // người đủ công vẫn đủ công
            b.CongChuan = v;
            F.Luu();
            Nap();
        }

        void ThemNguoi()
        {
            if (!San()) return;
            BangLuongThang b = F.BangChon;
            List<NhanVien> con = Dl.NhanVien.Where(n => b.Dong.All(d => d.Id != n.Id)).ToList();
            if (con.Count == 0) { Ui.Info(this, "Mọi người trong hồ sơ đều đã có trong bảng."); return; }
            using (var f = new ChonNguoiForm(con))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                foreach (NhanVien n in f.Chon) b.Dong.Add(Dl.TaoDong(n, b));
            }
            F.Luu();
            Nap();
        }

        void BoNguoi()
        {
            KetQua k = DangChon;
            if (!San() || k == null || !Ui.Confirm(this, "Bỏ " + k.D.HoTen + " khỏi bảng lương tháng " + Ky.Chu(F.ThangChon) + "?\nSố đã nhập của người này trong tháng sẽ mất.")) return;
            F.BangChon.Dong.Remove(k.D);
            F.Luu();
            Nap();
        }

        void CapNhatHoSo()
        {
            if (!San() || !Ui.Confirm(this, "Lấy lại lương, phụ cấp, người phụ thuộc... từ hồ sơ hiện tại cho tháng này?\nNgày công, giờ làm thêm và các khoản đã nhập được giữ nguyên.")) return;
            foreach (DongLuong d in F.BangChon.Dong)
            {
                NhanVien n = Dl.NhanVien.FirstOrDefault(x => x.Id == d.Id);
                if (n != null) d.ChepHoSoTu(n);
            }
            F.Luu();
            Nap();
        }

        void Chot()
        {
            if (!San()) return;
            BangLuongThang b = F.BangChon;
            if (b.DaChot)
            {
                if (!Ui.Confirm(this, "Mở chốt tháng " + Ky.Chu(b.Thang) + " để sửa?\nSố liệu sẽ tính lại theo các mức hiện có trong Cài đặt.")) return;
                b.DaChot = false;
                b.LuatChot = null;
                b.VungChot = 0;
            }
            else
            {
                int nhac = kq.Count(k => k.CanhBao.Count > 0);
                if (!Ui.Confirm(this, (nhac > 0 ? "Còn " + nhac + " người có cảnh báo (tên màu đỏ).\n\n" : "") + "Chốt tháng " + Ky.Chu(b.Thang) + "? Sau khi chốt chỉ xem, không sửa được.")) return;
                b.LuatChot = Dl.LuatCua(b).Chep();
                b.VungChot = Dl.DonVi.Vung;
                b.DaChot = true;
            }
            F.DoiTrangThaiChot();
            Nap();
        }

        void XoaBang()
        {
            if (!San() || !Ui.Confirm(this, "Xóa toàn bộ bảng lương tháng " + Ky.Chu(F.ThangChon) + "?")) return;
            F.XoaBangChon();
            Nap();
        }

        void PhieuMotNguoi()
        {
            if (!San()) return;
            KetQua k = DangChon;
            if (k == null) { Ui.Info(this, "Chọn một người trong bảng trước."); return; }
            InBaoCao.In(this, () => BaoCaoLuong.PhieuLuong(Dl, F.BangChon, new[] { k }), "Phiếu lương " + k.D.HoTen);
        }

        void ChuyenKhoan()
        {
            if (!San()) return;
            List<string> thieu = kq.Where(k => k.ThucLinh > 0 && k.D.SoTaiKhoan == "").Select(k => k.D.HoTen).ToList();
            if (thieu.Count > 0) Ui.Info(this, thieu.Count + " người chưa có số tài khoản nên không vào danh sách:\n" + string.Join(", ", thieu.Take(15)) + (thieu.Count > 15 ? "..." : ""));
            if (thieu.Count < kq.Count) XuatExcel(() => BaoCaoLuong.ChuyenKhoan(Dl, F.BangChon), "ChuyenKhoan_" + F.ThangChon);
        }
    }

    class ChonNguoiForm : Form
    {
        readonly CheckedListBox ds = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, BorderStyle = BorderStyle.None, IntegralHeight = false };
        readonly List<NhanVien> nguon;
        public IEnumerable<NhanVien> Chon { get { return ds.CheckedIndices.Cast<int>().Select(i => nguon[i]); } }

        public ChonNguoiForm(List<NhanVien> nguon)
        {
            this.nguon = nguon;
            Text = "Thêm người vào bảng lương";
            Font = Ui.Base;
            BackColor = Ui.Surface;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = MaximizeBox = MinimizeBox = false;
            ClientSize = new Size(Ui.S(420), Ui.S(420));
            Padding = Ui.Pad(12);
            foreach (NhanVien n in nguon) ds.Items.Add(n.Ma + " – " + n.HoTen + (n.PhongBan == "" ? "" : " (" + n.PhongBan + ")"));
            var nut = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = Ui.Pad(0, 10, 0, 0) };
            Button huy = Ui.MakeButton("Hủy", false), ok = Ui.MakeButton("Thêm", true);
            huy.DialogResult = DialogResult.Cancel;
            ok.DialogResult = DialogResult.OK;
            nut.Controls.Add(huy);
            nut.Controls.Add(ok);
            Controls.Add(ds);
            Controls.Add(nut);
            AcceptButton = ok;
            CancelButton = huy;
        }
    }
}
