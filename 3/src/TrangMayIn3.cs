using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Windows.Forms;

namespace ToolkitIT
{
    /// <summary>Tab 6: dò máy in (USB / WSD / đã cài / quét mạng SNMP) và cài driver cho các hãng.</summary>
    public class TabDriverMayIn : TrangCuon
    {
        readonly DataGridView luoi;
        readonly CheckBox hQuetMang;
        readonly DoanVan dvChon;
        readonly RadioButton rTuDong, rTep, rWin;
        readonly ComboBox chonWin;
        readonly TextBox oKho, oTen;
        readonly List<MayInTimThay> ds = new List<MayInTimThay>();

        public TabDriverMayIn()
        {
            // ---- dò tìm ----
            TheBo t = TheBo.TuCao();
            Ui.ThemDuoi(t, new TieuDe("Dò tìm máy in", Ic.TimKiem, Tone.Xanh));
            Ui.ThemDuoi(t, new DoanVan("Dò máy in cắm USB (kể cả chưa có driver), máy in Windows thấy qua mạng (WSD), máy in đã cài; " +
                "quét mạng LAN bằng SNMP để đọc đúng hãng / model máy in mạng. Nhận diện: Canon, HP, Epson, Brother, Samsung, Ricoh, Kyocera, " +
                "Fujifilm (Fuji Xerox), Xerox, Konica Minolta, Lexmark, Sharp, Toshiba, Pantum, OKI, Dell, Panasonic."));
            hQuetMang = Ui.Hop("Quét cả mạng LAN tìm máy in mạng (SNMP, khoảng 3 giây)", true);
            Ui.ThemDuoi(t, Ui.Dong(hQuetMang));
            Ui.ThemDuoi(t, Ui.Luoi(4,
                Nut("Dò máy in", Ic.TimKiem, Tone.Xanh, true, DoTim),
                Nut("Thêm máy in theo địa chỉ IP...", Ic.Mang, Tone.Ngoc, false, ThemTheoIp),
                Nut("Printers & scanners", Ic.MayIn, Tone.Xam, false, () => HeThong.Mo("ms-settings:printers")),
                null));
            Ui.ThemDuoi(t, Ui.Khoang(6));
            luoi = Ui.TaoLuoi(false, "Nguồn", "Hãng", "Model", "Địa chỉ / cổng", "Trạng thái");
            luoi.Columns[0].FillWeight = 60;
            luoi.Columns[1].FillWeight = 60;
            luoi.Columns[2].FillWeight = 150;
            luoi.Columns[3].FillWeight = 110;
            luoi.Columns[4].FillWeight = 150;
            luoi.Height = Ui.S(230);
            luoi.SelectionChanged += (s, e) => CapNhatChon();
            Ui.ThemDuoi(t, luoi);
            Them(t);

            // ---- cài driver ----
            TheBo c = TheBo.TuCao();
            Ui.ThemDuoi(c, new TieuDe("Cài driver cho máy in đã chọn", Ic.TaiVe, Tone.Cam));
            dvChon = new DoanVan("Bấm \"Dò máy in\" rồi chọn 1 máy in trong bảng.", Ui.Chu, Ui.Dam);
            Ui.ThemDuoi(c, dvChon);
            TableLayoutPanel bang = Ui.BangNhap();
            rTuDong = Ui.Chon1("Tự động: kho driver máy in → Windows Update", true);
            rTep = Ui.Chon1("Tệp driver tải từ trang hãng (.inf / .zip / .exe)", false);
            rWin = Ui.Chon1("Driver chung của Windows", false);
            Ui.DongNhap(bang, "Nguồn driver", Ui.Dong(rTuDong, rTep, rWin));
            chonWin = Ui.HopChon(DriverMayIn.DRIVER_WINDOWS);
            chonWin.Enabled = false;
            rWin.CheckedChanged += (s, e) => chonWin.Enabled = rWin.Checked;
            Ui.DongNhap(bang, "Driver chung (máy in mạng)", chonWin);
            oKho = Ui.O("Thư mục chứa driver máy in đã giải nén, vd D:\\KhoDriver\\MayIn");
            oKho.Text = ThuMucKho;
            oKho.Leave += (s, e) => CaiDat.Luu("khoMayIn", oKho.Text.Trim());
            var chonKho = NutBo.Phu("Chọn...", Ic.ThuMuc);
            chonKho.AutoSize = true;
            chonKho.Margin = Ui.Pad(6, 2, 0, 2);
            chonKho.Click += (s, e) =>
            {
                string d = Ui.ChonThuMuc(CuaSo, "Chọn thư mục kho driver máy in:", oKho.Text);
                if (d == null) return;
                oKho.Text = d;
                CaiDat.Luu("khoMayIn", d);
            };
            Ui.DongNhap(bang, "Kho driver máy in", Ui.HangNgang(oKho, chonKho));
            oTen = Ui.O("Tên hiện trong Printers & scanners");
            Ui.DongNhap(bang, "Tên máy in", oTen);
            Ui.ThemDuoi(c, bang);
            Ui.ThemDuoi(c, Ui.Khoang(6));
            Ui.ThemDuoi(c, Ui.Luoi(4,
                Nut("Cài driver & thêm máy in", Ic.Chay, Tone.Cam, true, Cai),
                Nut("Trang driver chính hãng (đúng model)", Ic.Link, Tone.Xanh, false, () => { MayInTimThay m = Chon(); if (m != null) HeThong.Mo(DriverMayIn.UrlDriverModel(m)); }),
                Nut("Driver universal của hãng", Ic.Link, Tone.Tim, false, MoUniversal),
                Nut("In trang thử", Ic.TaiLieu, Tone.XanhLa, false, InThu)));
            Ui.ThemDuoi(c, Ui.Khoang(4));
            Ui.ThemDuoi(c, new GhiChu("Máy in cắm USB / WSD: cài driver khớp Hardware ID là Windows tự tạo máy in. Máy in mạng: phần mềm tạo cổng TCP/IP theo IP " +
                "rồi thêm máy in; tên driver lấy đúng từ tệp .inf (nhiều model thì chọn sẵn model giống nhất và hỏi lại). Tệp .exe của hãng được giải nén bằng 7-Zip " +
                "để lấy .inf; bộ cài không giải nén được thì chạy bộ cài của hãng như bình thường. Máy đời cũ chưa có driver Windows 11: thử driver universal của hãng " +
                "hoặc driver chung của Windows (IPP cho máy in đời mới, PCL6 cho máy laser).", Tone.Vang));
            Them(c);

            // ---- tiện ích ----
            TheBo k = TheBo.TuCao();
            Ui.ThemDuoi(k, new TieuDe("Kho driver máy in & tiện ích", Ic.ThuMuc, Tone.Tim));
            Ui.ThemDuoi(k, new DoanVan("Kho driver máy in: 1 thư mục chứa driver đã giải nén (có .inf), xếp tùy ý, vd MayIn\\Canon\\LBP2900, MayIn\\HP\\M404. " +
                "Cách nhanh: trên máy đã cài đúng driver, bấm \"Sao lưu driver máy in vào kho\" — lần sau máy khác dùng lại không cần tải."));
            Ui.ThemDuoi(k, Ui.Luoi(4,
                Nut("Sao lưu driver máy in vào kho", Ic.Luu, Tone.Ngoc, false, SaoLuu),
                Nut("Giải nén bộ cài của hãng (lấy .inf)", Ic.ThuMuc, Tone.Tim, false, GiaiNen),
                Nut("Mở kho", Ic.ThuMuc, Tone.Xam, false, () => { if (Directory.Exists(oKho.Text.Trim())) HeThong.Mo(oKho.Text.Trim()); }),
                Nut("Quản lý / xóa driver máy in", Ic.CaiDat, Tone.Xam, false, () => HeThong.Mo("rundll32.exe", "printui.dll,PrintUIEntry /s /t2"))));
            Them(k);
        }

        static NutBo Nut(string ten, string icon, Tone tone, bool dac, Action lam)
        {
            var b = new NutBo(ten, icon, tone, dac);
            b.Click += (s, e) => lam();
            return b;
        }

        /// <summary>Kho driver máy in: cài đặt riêng, mặc định thư mục MayIn trong kho driver chung.</summary>
        static string ThuMucKho
        {
            get
            {
                string d = CaiDat.Lay("khoMayIn", "");
                if (d.Length > 0) return d;
                string kho = TrangDriver.ThuMucKho;
                return kho.Length > 0 ? Path.Combine(kho, "MayIn") : "";
            }
        }

        protected override void KhiHienLanDau() { DoTim(); }

        // ---------------- dò tìm ----------------

        void DoTim()
        {
            bool quetMang = hQuetMang.Checked;
            List<MayInTimThay> kq = null;
            TacVu.Chay("Dò máy in", log =>
            {
                kq = DriverMayIn.DoTrenMay();
                var daCai = new List<string>();
                foreach (MayInTimThay m in kq) if (m.Nguon == "Đã cài" && m.Ip.Length > 0) daCai.Add(m.Ip);
                if (quetMang) kq.AddRange(DriverMayIn.QuetMang(log, daCai));
                int thieu = 0;
                foreach (MayInTimThay m in kq) if (m.ThieuDriver) thieu++;
                log.Ghi("Tìm thấy " + kq.Count + " máy in" + (thieu > 0 ? ", " + thieu + " máy thiếu driver" : "") + ".");
            }, () =>
            {
                if (kq == null) return;
                ds.Clear();
                ds.AddRange(kq);
                HienDanhSach(null);
            });
        }

        void HienDanhSach(MayInTimThay chon)
        {
            luoi.Rows.Clear();
            foreach (MayInTimThay m in ds)
            {
                int r = luoi.Rows.Add(m.Nguon, m.Hang, m.Model.Length > 0 ? m.Model : m.TenMayIn, m.DiaChi, m.TrangThai);
                luoi.Rows[r].Tag = m;
                if (m.ThieuDriver) luoi.Rows[r].Cells[4].Style.ForeColor = Ui.Loi;
                else if (m.DriverChung || m.TrangThai == "Chưa cài") luoi.Rows[r].Cells[4].Style.ForeColor = Ui.CanhChu;
                if (m == chon) luoi.CurrentCell = luoi.Rows[r].Cells[0];
            }
            CapNhatChon();
        }

        MayInTimThay Chon()
        {
            var m = luoi.CurrentRow != null ? luoi.CurrentRow.Tag as MayInTimThay : null;
            if (m == null) Ui.BaoTin(CuaSo, "Chọn 1 máy in trong bảng (bấm \"Dò máy in\" trước).");
            return m;
        }

        void CapNhatChon()
        {
            var m = luoi.CurrentRow != null ? luoi.CurrentRow.Tag as MayInTimThay : null;
            if (m == null)
            {
                dvChon.Text = "Bấm \"Dò máy in\" rồi chọn 1 máy in trong bảng.";
                return;
            }
            dvChon.Text = m.Nguon + ": " + (m.TenDayDu.Length > 0 ? m.TenDayDu : m.TenMayIn) + (m.DiaChi.Length > 0 ? "  ·  " + m.DiaChi : "") + "  ·  " + m.TrangThai;
            oTen.Text = m.TenMayIn.Length > 0 ? m.TenMayIn : m.TenDayDu.Length > 0 ? m.TenDayDu : "May in " + m.Ip;
            rWin.Enabled = m.Ip.Length > 0;
            if (!rWin.Enabled && rWin.Checked) rTuDong.Checked = true;
        }

        void ThemTheoIp()
        {
            string[] kq = FormNhap.Hien(CuaSo, "Thêm máy in theo địa chỉ IP",
                "Nhập IP của máy in (xem trên màn hình máy in hoặc in trang cấu hình mạng). Phần mềm hỏi máy in qua SNMP để biết đúng model.",
                "Thêm", TruongNhap.Chu("Địa chỉ IP", "", true));
            if (kq == null) return;
            IPAddress ip;
            if (!IPAddress.TryParse(kq[0], out ip))
            {
                Ui.BaoLoi(CuaSo, "Địa chỉ IP không hợp lệ.");
                return;
            }
            MayInTimThay m = null;
            TacVu.Chay("Hỏi máy in " + ip, log =>
            {
                Dictionary<string, string> tl = Snmp.TimMayIn(new List<IPAddress> { ip }, 2500);
                string ten;
                tl.TryGetValue(ip.ToString(), out ten);
                HangMayIn h = DriverMayIn.NhanHang(ten);
                m = new MayInTimThay { Nguon = "Mạng (IP)", Ip = ip.ToString(), DiaChi = ip.ToString(), Hang = h != null ? h.Ten : "", Model = DriverMayIn.BoHang(ten ?? "", h) };
                m.TrangThai = ten != null ? "Chưa cài" : "Không trả lời SNMP — chọn driver thủ công";
                if (ten != null) log.Tot("Máy in " + ip + ": " + ten);
                else log.Canh("Máy " + ip + " không trả lời SNMP (tắt SNMP hoặc không phải máy in) — vẫn thêm được bằng driver chọn thủ công.");
            }, () =>
            {
                if (m == null) return;
                ds.Add(m);
                HienDanhSach(m);
            });
        }

        // ---------------- cài ----------------

        string TenMayIn(MayInTimThay m)
        {
            string t = oTen.Text.Trim();
            return t.Length > 0 ? t : m.TenDayDu.Length > 0 ? m.TenDayDu : "May in " + m.Ip;
        }

        void Cai()
        {
            MayInTimThay m = Chon();
            if (m == null) return;
            string ten = TenMayIn(m);
            if (rWin.Checked)
            {
                int loai = chonWin.SelectedIndex;
                TacVu.Chay("Thêm máy in " + ten + " (driver chung của Windows)", log => DriverMayIn.CaiDriverWindows(log, loai, m, ten), DoTim);
                return;
            }
            if (rTep.Checked)
            {
                string tep;
                using (var d = new OpenFileDialog { Filter = "Driver máy in (*.inf;*.zip;*.exe;*.7z;*.cab)|*.inf;*.zip;*.exe;*.7z;*.cab|Tất cả (*.*)|*.*" })
                {
                    if (d.ShowDialog(CuaSo) != DialogResult.OK) return;
                    tep = d.FileName;
                }
                TimRoiCai(m, ten, "Đọc driver từ " + Path.GetFileName(tep), log => DriverMayIn.ChuanBiTep(log, tep), false);
                return;
            }
            string kho = oKho.Text.Trim();
            bool coKho = kho.Length > 0 && Directory.Exists(kho);
            if (!coKho && !m.LaPnp)
            {
                Ui.BaoTin(CuaSo, "Máy in mạng cần driver từ kho hoặc tệp của hãng: chọn thư mục kho driver máy in, hoặc chọn nguồn \"Tệp driver tải từ trang hãng\" / \"Driver chung của Windows\".");
                return;
            }
            TimRoiCai(m, ten, "Tìm driver máy in trong kho", log => coKho ? kho : null, true);
        }

        /// <summary>Đọc driver trong thư mục (nền) → khớp máy in → USB/WSD cài thẳng theo Hardware ID; máy in mạng hỏi chọn driver rồi cài.</summary>
        void TimRoiCai(MayInTimThay m, string ten, string tenTacVu, Func<NhatKy, string> layThuMuc, bool dungWindowsUpdate)
        {
            List<MauMayIn> tatCa = null, khop = null;
            bool daXong = false, canKhoiDongLai = false;
            TacVu.Chay(tenTacVu, log =>
            {
                string thuMuc = layThuMuc(log);
                tatCa = thuMuc != null ? DriverMayIn.DocThuMuc(thuMuc) : new List<MauMayIn>();
                if (thuMuc != null) log.Ghi("Có " + tatCa.Count + " driver máy in trong " + thuMuc + ".");
                khop = DriverMayIn.Khop(tatCa, m);
                if (m.LaPnp)
                {
                    var inf = new List<string>();
                    foreach (MauMayIn x in khop) if (x.Diem >= 1000 && !inf.Contains(x.Inf)) inf.Add(x.Inf);
                    if (inf.Count > 0)
                    {
                        log.Ghi("Driver khớp Hardware ID: " + string.Join(", ", khop.FindAll(x => x.Diem >= 1000).ConvertAll(x => x.Ten).ToArray()));
                        DriverMayIn.CaiPnp(log, inf);
                        daXong = true;
                        return;
                    }
                    if (dungWindowsUpdate)
                    {
                        log.Ghi("Kho không có driver khớp — tìm trên Windows Update...");
                        int ma = DriverMayIn.CaiQuaWindowsUpdate(log, m);
                        if (ma == 0 || ma == 3010)
                        {
                            daXong = true;
                            canKhoiDongLai = ma == 3010;
                            return;
                        }
                    }
                }
            }, () =>
            {
                if (daXong)
                {
                    DoTim();
                    if (canKhoiDongLai) Ui.HoiKhoiDongLai(CuaSo);
                    return;
                }
                if (khop == null) return;   // tác vụ lỗi
                ChonVaCai(m, ten, khop.Count > 0 ? khop : tatCa, khop.Count > 0);
            });
        }

        void ChonVaCai(MayInTimThay m, string ten, List<MauMayIn> dsDriver, bool coKhop)
        {
            if (dsDriver == null || dsDriver.Count == 0)
            {
                Ui.BaoTin(CuaSo, "Không tìm thấy driver phù hợp cho " + (m.TenDayDu.Length > 0 ? m.TenDayDu : "máy in này") + ".\n\n" +
                                 "Bấm \"Trang driver chính hãng\" để tải đúng model (hoặc \"Driver universal của hãng\"), rồi chọn nguồn \"Tệp driver tải từ trang hãng\"." +
                                 (m.Ip.Length > 0 ? "\nMáy in mạng cũng có thể dùng \"Driver chung của Windows\"." : ""));
                return;
            }
            if (m.LaPnp && m.Ip.Length == 0 && m.TenMayIn.Length == 0)
            {
                Ui.BaoTin(CuaSo, "Tệp driver không khai báo máy in này (Hardware ID khác). Thử bản driver khác của hãng, " +
                                 "hoặc Device Manager > chuột phải máy in > Update driver > Browse > chọn thư mục driver.");
                return;
            }
            var nhan = new List<string>();
            var theoNhan = new Dictionary<string, MauMayIn>();
            foreach (MauMayIn x in dsDriver)
            {
                string n = x.Ten + "   [" + Path.GetFileName(x.Inf) + "]";
                if (theoNhan.ContainsKey(n)) continue;
                theoNhan[n] = x;
                nhan.Add(n);
                if (nhan.Count >= 300) break;
            }
            string[] kq = FormNhap.Hien(CuaSo, "Chọn driver cho máy in",
                (m.TenDayDu.Length > 0 ? "Máy in: " + m.TenDayDu + "\n" : "") + (m.Ip.Length > 0 ? "Địa chỉ: " + m.Ip + "\n" : "") +
                (coKhop ? "Model giống nhất được chọn sẵn — kiểm tra lại đúng model máy in."
                        : "Không có driver trùng tên model — chọn thủ công driver đúng dòng máy (hoặc Hủy rồi tải driver từ trang hãng)."),
                "Cài", TruongNhap.Chon("Driver", nhan[0], nhan.ToArray()), TruongNhap.Chu("Tên máy in", ten, true));
            if (kq == null) return;
            MauMayIn mau = theoNhan[kq[0]];
            string tenMoi = kq[1];
            TacVu.Chay("Cài driver " + mau.Ten, log => DriverMayIn.CaiTheoTen(log, mau, m, tenMoi), DoTim);
        }

        void MoUniversal()
        {
            MayInTimThay m = Chon();
            if (m == null) return;
            string url = DriverMayIn.UrlDriverUniversal(m);
            if (url == null)
            {
                Ui.BaoTin(CuaSo, (m.Hang.Length > 0 ? "Hãng " + m.Hang : "Máy in này") + " không có driver universal chung — dùng trang driver đúng model.");
                return;
            }
            HeThong.Mo(url);
        }

        void InThu()
        {
            MayInTimThay m = Chon();
            if (m == null) return;
            if (m.TenMayIn.Length == 0)
            {
                Ui.BaoTin(CuaSo, "Máy in này chưa được cài trên máy — cài driver trước, sau đó bấm \"Dò máy in\" và chọn máy in đã cài.");
                return;
            }
            HeThong.Mo("rundll32.exe", "printui.dll,PrintUIEntry /k /n " + HeThong.Nhay(m.TenMayIn));
        }

        // ---------------- tiện ích ----------------

        void SaoLuu()
        {
            string kho = oKho.Text.Trim();
            if (kho.Length == 0)
            {
                kho = Ui.ChonThuMuc(CuaSo, "Chọn thư mục kho driver máy in:", null);
                if (kho == null) return;
                oKho.Text = kho;
                CaiDat.Luu("khoMayIn", kho);
            }
            string dich = kho;
            TacVu.Chay("Sao lưu driver máy in vào kho", log =>
            {
                Directory.CreateDirectory(dich);
                DriverMayIn.SaoLuuVaoKho(log, dich);
            }, () => HeThong.Mo(dich));
        }

        void GiaiNen()
        {
            string tep;
            using (var d = new OpenFileDialog { Filter = "Bộ cài driver (*.exe;*.zip;*.7z;*.cab)|*.exe;*.zip;*.7z;*.cab" })
            {
                if (d.ShowDialog(CuaSo) != DialogResult.OK) return;
                tep = d.FileName;
            }
            string thuMuc = null;
            TacVu.Chay("Giải nén " + Path.GetFileName(tep), log =>
            {
                thuMuc = DriverMayIn.ChuanBiTep(log, tep);
                List<MauMayIn> mau = DriverMayIn.DocThuMuc(thuMuc);
                if (mau.Count == 0) log.Canh("Không thấy driver máy in (.inf) sau khi giải nén — bộ cài này cần chạy trực tiếp.");
                else log.Tot("Có " + mau.Count + " driver máy in: " + string.Join(", ", mau.ConvertAll(x => x.Ten).GetRange(0, Math.Min(8, mau.Count)).ToArray()) +
                             (mau.Count > 8 ? "..." : "") + ". Chép thư mục này vào kho để dùng lại.");
            }, () => { if (thuMuc != null) HeThong.Mo(thuMuc); });
        }
    }
}
