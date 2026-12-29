using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Windows.Forms;

namespace ToolkitIT
{
    /// <summary>Trang Driver - Thiết bị: tự động dò & cài driver theo dòng máy / main, Windows Update, kho driver offline, thiết bị lỗi.</summary>
    public class TrangDriver : Trang
    {
        readonly ThanhTab tab = new ThanhTab();

        public TrangDriver()
        {
            var thietBi = new TabThietBi();
            tab.Them("Tự động theo dòng máy / main", Ic.Chay, new TabDriverTuDong(() => tab.Chon(3)));
            tab.Them("Windows Update", Ic.TaiVe, new TabDriverWU());
            tab.Them("Kho driver offline", Ic.ThuMuc, new TabKhoDriver());
            tab.Them("Thiết bị - Sao lưu", Ic.ThietBi, thietBi);
            Ui.ThemFill(this, tab);
            tab.DoiTab += (s, e) =>
            {
                var t = tab.TrangDangChon as Trang;
                if (t != null) t.Hien();
            };
        }

        protected override void KhiHienLanDau() { tab.Chon(0); }

        public static NutBo Nut(string ten, string icon, Tone tone, Action lam)
        {
            var b = new NutBo(ten, icon, tone, false);
            b.Click += (s, e) => lam();
            return b;
        }

        public static NutBo Web(string ten, string url)
        {
            NutBo b = NutBo.Phu(ten, Ic.Link);
            b.CanTrai = true;
            b.Click += (s, e) => HeThong.Mo(url);
            return b;
        }

        /// <summary>Thư mục kho driver offline (lưu trong cài đặt; mặc định Drivers cạnh ITToolkit.exe hoặc D:\KhoDriver).</summary>
        public static string ThuMucKho
        {
            get
            {
                string d = CaiDat.Lay("khoDriver", "");
                if (d.Length > 0) return d;
                string canh = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "Drivers");
                if (Directory.Exists(canh)) return canh;
                return Directory.Exists(@"D:\KhoDriver") ? @"D:\KhoDriver" : "";
            }
            set { CaiDat.Luu("khoDriver", value ?? ""); }
        }
    }

    /// <summary>Tab 1: nhận diện máy / main rồi tự dò tìm và cài driver từ mọi nguồn.</summary>
    public class TabDriverTuDong : TrangCuon
    {
        readonly DoanVan dvMay, dvKho;
        readonly CheckBox hDiem, hKho, hWU, hHang, hTuCai;
        readonly NutBo nutIntel, nutAmd, nutTrang, nutChay;

        public TabDriverTuDong(Action moThietBi)
        {
            TheBo may = TheBo.TuCao();
            Ui.ThemDuoi(may, new TieuDe("Máy này", Ic.ManHinh, Tone.Xanh));
            dvMay = new DoanVan("Đang nhận diện máy / mainboard...", Ui.Chu, Ui.Base);
            Ui.ThemDuoi(may, dvMay);
            Ui.ThemDuoi(may, Ui.Khoang(6));
            nutTrang = TrangDriver.Nut("Trang driver đúng model (web hãng)", Ic.Link, Tone.Xanh, () =>
            {
                if (DriverTuDong.May != null) HeThong.Mo(DriverTuDong.UrlTrangDriver(DriverTuDong.May));
            });
            nutIntel = TrangDriver.Nut("Intel Driver & Support Assistant", Ic.TaiVe, Tone.Ngoc, CaiIntelDsa);
            nutAmd = TrangDriver.Nut("Driver chipset AMD (trang AMD)", Ic.Link, Tone.Do, () => HeThong.Mo("https://www.amd.com/en/support/download/drivers.html"));
            Ui.ThemDuoi(may, Ui.Luoi(4,
                TrangDriver.Nut("Nhận diện lại", Ic.LamMoi, Tone.Xam, NhanDien),
                nutTrang, nutIntel, nutAmd,
                TrangDriver.Nut("Xem thiết bị còn thiếu driver", Ic.CanhBao, Tone.Cam, moThietBi)));
            Them(may);

            TheBo kh = TheBo.TuCao();
            Ui.ThemDuoi(kh, new TieuDe("Tự động dò tìm & cài driver", Ic.Chay, Tone.Cam));
            Ui.ThemDuoi(kh, new DoanVan("Chạy lần lượt các nguồn đã tích. Driver chỉ được cài khi khớp Hardware ID với thiết bị trong máy, " +
                "Windows tự chọn bản tốt nhất cho từng thiết bị; BIOS / firmware không cập nhật tự động. Nên cắm mạng LAN / Wi-Fi để dùng Windows Update."));
            hDiem = Ui.Hop("Tạo điểm khôi phục trước khi cài (khuyên dùng)", true);
            hKho = Ui.Hop("Kho driver offline của bạn", false);
            dvKho = new DoanVan("", Ui.ChuPhu, Ui.Nho) { Padding = new Padding(Ui.S(22), 0, 0, Ui.S(4)) };
            hWU = Ui.Hop("Windows Update: driver Microsoft phát hành cho máy này (cần Internet)", true);
            hHang = Ui.Hop("Công cụ chính hãng", false);
            hTuCai = Ui.Hop("Chưa có công cụ hãng thì tự cài qua winget", true);
            foreach (CheckBox c in new[] { hDiem, hKho })
                Ui.ThemDuoi(kh, Ui.Dong(c));
            Ui.ThemDuoi(kh, dvKho);
            Ui.ThemDuoi(kh, Ui.Dong(hWU));
            Ui.ThemDuoi(kh, Ui.Dong(hHang, hTuCai));
            Ui.ThemDuoi(kh, Ui.Khoang(8));
            nutChay = new NutBo("Tự động dò tìm & cài driver", Ic.Chay, Tone.Cam, true);
            nutChay.Click += (s, e) => ChayTuDong();
            Ui.ThemDuoi(kh, Ui.Luoi(3, nutChay,
                TrangDriver.Nut("Quét thay đổi phần cứng", Ic.Quet, Tone.Ngoc, () => TacVu.Chay("Quét thay đổi phần cứng", log =>
                    HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/scan-devices"), NhanDien)),
                null));
            Them(kh);

            Them(new GhiChu("Máy bộ / laptop Dell, Lenovo, HP: dùng thêm công cụ cập nhật của hãng (Dell Command | Update, Lenovo System Update, HP Image Assistant). " +
                            "Main rời ASUS / MSI / GIGABYTE / ASRock...: hãng không có công cụ dòng lệnh — dùng kho offline (tạo bằng cách sao lưu driver từ 1 máy " +
                            "cùng main đã cài đủ, ở tab Kho driver offline) + Windows Update, còn thiếu thì mở trang driver đúng model.", Tone.Vang));
        }

        protected override void KhiHienLanDau() { NhanDien(); }

        protected override void KhiHien() { CapNhatKeHoach(); }

        void NhanDien()
        {
            dvMay.Text = "Đang nhận diện máy / mainboard...";
            TacVu.Nen(this, () => DriverTuDong.NhanDien(), m =>
            {
                dvMay.Text = m.MoTa();
                nutIntel.Enabled = m.CpuIntel || !m.CpuAmd;
                nutAmd.Enabled = m.CpuAmd || !m.CpuIntel;
                CapNhatKeHoach();
            });
        }

        void CapNhatKeHoach()
        {
            string kho = TrangDriver.ThuMucKho;
            bool coKho = kho.Length > 0 && Directory.Exists(kho);
            hKho.Enabled = coKho;
            hKho.Checked = coKho;
            hKho.Text = coKho ? "Kho driver offline: " + kho : "Kho driver offline (chưa chọn thư mục — xem tab Kho driver offline)";
            ThongTinMay m = DriverTuDong.May;
            if (coKho && m != null)
            {
                string moTa;
                DriverTuDong.ThuMucKhop(kho, m, out moTa);
                dvKho.Text = moTa;
            }
            else dvKho.Text = "";
            CongCuHang cc = DriverTuDong.CongCuCho(m);
            hHang.Enabled = cc != null;
            hHang.Checked = cc != null;
            hTuCai.Enabled = cc != null && cc.WingetId != null;
            hHang.Text = cc == null
                ? "Công cụ chính hãng (chỉ có cho máy Dell / Lenovo / HP)"
                : "Công cụ chính hãng: " + cc.Ten + (cc.Exe != null ? " (đã có)" : cc.WingetId != null ? " (chưa có, cài được qua winget)" : " (chưa có — tải về Tools\\HPIA)");
        }

        void ChayTuDong()
        {
            var k = new DriverTuDong.KeHoach
            {
                DiemKhoiPhuc = hDiem.Checked,
                Kho = hKho.Checked && hKho.Enabled,
                WindowsUpdate = hWU.Checked,
                CongCuHang = hHang.Checked && hHang.Enabled,
                TuCaiCongCu = hTuCai.Checked,
                ThuMucKho = TrangDriver.ThuMucKho
            };
            if (!k.Kho && !k.WindowsUpdate && !k.CongCuHang)
            {
                Ui.BaoTin(CuaSo, "Tích ít nhất 1 nguồn driver (kho offline, Windows Update hoặc công cụ hãng).");
                return;
            }
            bool khoiDongLai = false;
            TacVu.Chay("Tự động dò tìm & cài driver", log => { khoiDongLai = DriverTuDong.ChayTuDong(log, k); }, () =>
            {
                NhanDien();
                if (khoiDongLai) Ui.HoiKhoiDongLai(CuaSo);
            });
        }

        void CaiIntelDsa()
        {
            if (!Ui.Hoi(CuaSo, "Cài Intel Driver & Support Assistant (công cụ chính hãng Intel, tự dò driver chipset / card mạng / card đồ họa Intel) qua winget?\n" +
                               "Chọn No để mở trang Intel."))
            {
                HeThong.Mo("https://www.intel.com/content/www/us/en/support/detect.html");
                return;
            }
            TacVu.Chay("Cài Intel Driver & Support Assistant", log =>
                HeThong.Chay(log, Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe"),
                    "install --id Intel.IntelDriverAndSupportAssistant -e --silent --accept-package-agreements --accept-source-agreements", System.Text.Encoding.UTF8, true),
                () => HeThong.Mo("https://www.intel.com/content/www/us/en/support/detect.html"));
        }
    }

    /// <summary>Tab 2: tìm và cài driver trên Windows Update (chọn từng driver).</summary>
    public class TabDriverWU : TrangCuon
    {
        readonly DataGridView luoi;
        readonly DoanVan dv;

        public TabDriverWU()
        {
            TheBo t = TheBo.TuCao();
            Ui.ThemDuoi(t, new TieuDe("Driver trên Windows Update", Ic.TaiVe, Tone.XanhLa));
            dv = new DoanVan("Bấm \"Tìm driver\" để hỏi Windows Update những driver dành cho đúng phần cứng máy này (kể cả driver tùy chọn). " +
                             "Dịch vụ Windows Update đang tắt sẽ được bật tạm rồi tắt lại.");
            Ui.ThemDuoi(t, dv);
            luoi = Ui.TaoLuoi(true, "Driver", "Loại", "Hardware ID", "Ngày", "MB");
            luoi.Columns[1].FillWeight = 190;
            luoi.Columns[2].FillWeight = 60;
            luoi.Columns[3].FillWeight = 120;
            luoi.Columns[4].FillWeight = 45;
            luoi.Columns[5].FillWeight = 30;
            luoi.Height = Ui.S(280);
            Ui.ThemDuoi(t, luoi);
            Ui.ThemDuoi(t, Ui.Khoang(8));
            Ui.ThemDuoi(t, Ui.Luoi(4,
                TrangDriver.Nut("Tìm driver", Ic.TimKiem, Tone.Xanh, Tim),
                TrangDriver.Nut("Cài các driver đã tích", Ic.TaiVe, Tone.XanhLa, Cai),
                TrangDriver.Nut("Optional updates (Cài đặt)", Ic.CaiDat, Tone.Xam, () => HeThong.Mo("ms-settings:windowsupdate-optionalupdates")),
                null));
            Them(t);
        }

        void HienKetQua(List<string> duLieu)
        {
            luoi.Rows.Clear();
            foreach (string d in duLieu)
            {
                string[] p = d.Split('|');
                if (p.Length < 7 || p[0] != "UPD") continue;
                int r = luoi.Rows.Add(true, p[2], p[3], p[4], p[5], p[6]);
                luoi.Rows[r].Tag = p[1];
            }
            dv.Text = luoi.Rows.Count == 0 ? "Windows Update không có driver mới nào cho máy này." : "Có " + luoi.Rows.Count + " driver. Bỏ tích driver không muốn cài rồi bấm \"Cài các driver đã tích\".";
            dv.ForeColor = luoi.Rows.Count == 0 ? Ui.Tot : Ui.Chu;
        }

        void Tim()
        {
            dv.Text = "Đang tìm trên Windows Update (1–5 phút)...";
            var duLieu = new List<string>();
            TacVu.Chay("Tìm driver trên Windows Update", log => DriverTuDong.WindowsUpdate(log, false, null, duLieu), () => HienKetQua(duLieu));
        }

        void Cai()
        {
            var id = new List<string>();
            foreach (DataGridViewRow r in luoi.Rows)
                if (r.Cells[0].Value is bool && (bool)r.Cells[0].Value) id.Add((string)r.Tag);
            if (id.Count == 0)
            {
                Ui.BaoTin(CuaSo, "Chưa có driver nào được tích (bấm Tìm driver trước).");
                return;
            }
            int ma = 0;
            var duLieu = new List<string>();
            TacVu.Chay("Cài " + id.Count + " driver từ Windows Update", log => { ma = DriverTuDong.WindowsUpdate(log, true, id, duLieu); }, () =>
            {
                HienKetQua(duLieu);
                if (ma == 3010) Ui.HoiKhoiDongLai(CuaSo);
            });
        }
    }

    /// <summary>Tab 3: kho driver offline theo hãng / model main, lọc theo Hardware ID, sao lưu driver máy vào kho.</summary>
    public class TabKhoDriver : TrangCuon
    {
        readonly TextBox oKho;
        readonly DoanVan dvKhop;
        readonly CheckBox hChiThieu;
        readonly DataGridView luoi;

        public TabKhoDriver()
        {
            TheBo t = TheBo.TuCao();
            Ui.ThemDuoi(t, new TieuDe("Kho driver offline theo dòng máy / main", Ic.ThuMuc, Tone.Tim));
            Ui.ThemDuoi(t, new DoanVan("Kho là 1 thư mục (ổ D, USB, ổ mạng...) xếp theo Hãng\\Model, thêm thư mục _Chung cho driver dùng mọi máy:\n" +
                "    KhoDriver\\_Chung\\    KhoDriver\\ASUS\\PRIME H610M-K D4\\    KhoDriver\\GIGABYTE\\B760M DS3H\\    KhoDriver\\Dell\\Latitude 5420\\\n" +
                "Phần mềm tự chọn thư mục khớp model máy / main, rồi chỉ cài tệp .inf có Hardware ID trùng thiết bị trong máy. " +
                "Cách nhanh nhất để có kho: trên máy đã cài đủ driver, bấm \"Sao lưu driver máy này vào kho\" — lần sau máy cùng main cài lại trong 1 lần, không cần mạng."));
            TableLayoutPanel bang = Ui.BangNhap();
            oKho = Ui.O("vd D:\\KhoDriver hoặc \\\\MAYCHU\\KhoDriver");
            var chon = NutBo.Phu("Chọn...", Ic.ThuMuc);
            chon.AutoSize = true;
            chon.Margin = Ui.Pad(6, 2, 0, 2);
            chon.Click += (s, e) =>
            {
                string d = Ui.ChonThuMuc(CuaSo, "Chọn thư mục kho driver:", oKho.Text);
                if (d == null) return;
                oKho.Text = d;
                LuuKho();
            };
            oKho.Leave += (s, e) => LuuKho();
            Ui.DongNhap(bang, "Thư mục kho", Ui.HangNgang(oKho, chon));
            Ui.ThemDuoi(t, bang);
            dvKhop = new DoanVan("", Ui.ChuChinh, Ui.Dam);
            Ui.ThemDuoi(t, dvKhop);
            hChiThieu = Ui.Hop("Chỉ thiết bị đang thiếu driver (bỏ tích: cập nhật cả thiết bị đang dùng driver chung của Microsoft)", false);
            Ui.ThemDuoi(t, Ui.Dong(hChiThieu));
            Ui.ThemDuoi(t, Ui.Khoang(6));
            Ui.ThemDuoi(t, Ui.Luoi(4,
                TrangDriver.Nut("Quét kho", Ic.TimKiem, Tone.Tim, Quet),
                TrangDriver.Nut("Cài các driver đã tích", Ic.TaiLen, Tone.XanhLa, Cai),
                TrangDriver.Nut("Sao lưu driver máy này vào kho", Ic.Luu, Tone.Ngoc, SaoLuuVaoKho),
                TrangDriver.Nut("Tạo thư mục mẫu", Ic.Them, Tone.Xam, TaoMau),
                TrangDriver.Nut("Mở kho", Ic.ThuMuc, Tone.Xam, () => { if (Directory.Exists(oKho.Text.Trim())) HeThong.Mo(oKho.Text.Trim()); })));
            Ui.ThemDuoi(t, Ui.Khoang(8));
            luoi = Ui.TaoLuoi(true, "Tệp .inf", "Loại", "Phiên bản", "Thiết bị khớp");
            luoi.Columns[1].FillWeight = 170;
            luoi.Columns[2].FillWeight = 55;
            luoi.Columns[3].FillWeight = 70;
            luoi.Columns[4].FillWeight = 170;
            luoi.Height = Ui.S(260);
            Ui.ThemDuoi(t, luoi);
            Them(t);
        }

        protected override void KhiHien()
        {
            oKho.Text = TrangDriver.ThuMucKho;
            CapNhatKhop();
        }

        void LuuKho()
        {
            TrangDriver.ThuMucKho = oKho.Text.Trim();
            CapNhatKhop();
        }

        ThongTinMay May()
        {
            return DriverTuDong.May ?? DriverTuDong.NhanDien();
        }

        void CapNhatKhop()
        {
            string kho = oKho.Text.Trim();
            if (kho.Length == 0 || !Directory.Exists(kho))
            {
                dvKhop.Text = kho.Length == 0 ? "Chưa chọn thư mục kho." : "Không thấy thư mục " + kho;
                return;
            }
            string moTa;
            DriverTuDong.ThuMucKhop(kho, May(), out moTa);
            dvKhop.Text = moTa;
        }

        string Kho()
        {
            string kho = oKho.Text.Trim();
            if (kho.Length > 0 && Directory.Exists(kho)) return kho;
            Ui.BaoTin(CuaSo, "Chọn thư mục kho driver trước.");
            return null;
        }

        void Quet()
        {
            string kho = Kho();
            if (kho == null) return;
            ThongTinMay m = May();
            bool chiThieu = hChiThieu.Checked;
            List<GoiDriver> kq = null;
            TacVu.Chay("Quét kho driver", log =>
            {
                string moTa;
                List<string> thuMuc = DriverTuDong.ThuMucKhop(kho, m, out moTa);
                log.Ghi(moTa);
                kq = DriverTuDong.QuetKho(log, thuMuc, chiThieu);
            }, () =>
            {
                luoi.Rows.Clear();
                if (kq == null) return;
                foreach (GoiDriver g in kq)
                {
                    string ten = g.Inf.StartsWith(kho, StringComparison.OrdinalIgnoreCase) ? g.Inf.Substring(kho.Length).TrimStart('\\') : g.Inf;
                    int r = luoi.Rows.Add(true, ten, g.Lop, g.PhienBan, string.Join("; ", g.ThietBi.ToArray()));
                    luoi.Rows[r].Tag = g;
                    if (g.ChoThieu) luoi.Rows[r].Cells[4].Style.ForeColor = Ui.ChuChinh;
                }
            });
        }

        void Cai()
        {
            var chon = new List<GoiDriver>();
            foreach (DataGridViewRow r in luoi.Rows)
                if (r.Cells[0].Value is bool && (bool)r.Cells[0].Value) chon.Add((GoiDriver)r.Tag);
            if (chon.Count == 0)
            {
                Ui.BaoTin(CuaSo, "Chưa có driver nào được tích (bấm Quét kho trước).");
                return;
            }
            bool khoiDongLai = false;
            TacVu.Chay("Cài " + chon.Count + " driver từ kho", log =>
            {
                khoiDongLai = DriverTuDong.CaiGoi(log, chon);
                HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/scan-devices");
            }, () =>
            {
                if (khoiDongLai) Ui.HoiKhoiDongLai(CuaSo);
            });
        }

        static string TenThuMuc(string s)
        {
            string t = (s ?? "").Trim();
            foreach (char c in Path.GetInvalidFileNameChars()) t = t.Replace(c, ' ');
            t = t.Replace('.', ' ').Trim();
            while (t.Contains("  ")) t = t.Replace("  ", " ");
            return t.Length > 0 ? t : "Khac";
        }

        string ThuMucCuaMay(string kho, ThongTinMay m)
        {
            return Path.Combine(kho, TenThuMuc(m.Hang), TenThuMuc(m.Model));
        }

        void SaoLuuVaoKho()
        {
            string kho = Kho();
            if (kho == null) return;
            ThongTinMay m = May();
            string dich = ThuMucCuaMay(kho, m);
            if (!Ui.Hoi(CuaSo, "Sao lưu toàn bộ driver bên thứ ba của máy này vào:\n" + dich +
                               "\n\nDùng khi máy đã cài đủ, đúng driver — lần sau máy cùng " + (m.MayHang ? "model" : "main") + " cài lại từ kho trong 1 lần.")) return;
            TacVu.Chay("Sao lưu driver vào kho", log =>
            {
                Directory.CreateDirectory(dich);
                int ma = HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/export-driver * " + HeThong.Nhay(dich));
                if (ma != 0) ma = HeThong.Chay(log, HeThong.Exe("dism.exe"), "/online /export-driver /destination:" + HeThong.Nhay(dich));
                if (ma != 0) throw new LoiTacVu("Sao lưu driver lỗi " + ma);
                File.WriteAllText(Path.Combine(dich, "_ThongTinMay.txt"), m.MoTa().Replace("\n", "\r\n") + "\r\n\r\nSao lưu lúc " +
                    DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " từ máy " + Environment.MachineName + " (" + HeThong.TenWindows() + ")\r\n", System.Text.Encoding.UTF8);
                log.Tot("Đã sao lưu vào kho: " + dich);
            }, CapNhatKhop);
        }

        void TaoMau()
        {
            string kho = oKho.Text.Trim();
            if (kho.Length == 0)
            {
                kho = Ui.ChonThuMuc(CuaSo, "Chọn nơi tạo kho driver (thư mục KhoDriver sẽ được tạo bên trong):", null);
                if (kho == null) return;
                kho = Path.Combine(kho, "KhoDriver");
            }
            ThongTinMay m = May();
            try
            {
                Directory.CreateDirectory(Path.Combine(kho, "_Chung"));
                Directory.CreateDirectory(ThuMucCuaMay(kho, m));
                File.WriteAllText(Path.Combine(kho, "DOC_TRUOC.txt"),
                    "KHO DRIVER OFFLINE - IT Toolkit\r\n\r\n" +
                    "_Chung\\          Driver dùng cho mọi máy (Intel chipset / MEI, Realtek LAN / Audio, AMD chipset...)\r\n" +
                    "<Hãng>\\<Model>\\  Driver riêng cho 1 dòng máy / main, vd ASUS\\PRIME H610M-K D4, Dell\\Latitude 5420\r\n\r\n" +
                    "Đặt driver đã GIẢI NÉN (có tệp .inf). Bộ cài .exe không giải nén được thì để riêng, cài tay.\r\n" +
                    "Tên thư mục model nên giống tên phần mềm nhận diện (trang Driver > Tự động theo dòng máy / main).\r\n" +
                    "Nhanh nhất: trên máy đã cài đủ driver bấm \"Sao lưu driver máy này vào kho\".\r\n", System.Text.Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Ui.BaoLoi(CuaSo, ex.Message);
                return;
            }
            oKho.Text = kho;
            LuuKho();
            NhatKy.Chung.Tot("Đã tạo kho mẫu: " + kho + " (thư mục cho máy này: " + ThuMucCuaMay(kho, m) + ")");
            HeThong.Mo(kho);
        }
    }

    /// <summary>Tab 4: thiết bị thiếu driver / lỗi, sao lưu và cài lại driver, trang tải driver chính hãng.</summary>
    public class TabThietBi : TrangCuon
    {
        readonly DataGridView luoi;
        readonly DoanVan tomTat;

        public TabThietBi()
        {
            TheBo loi = TheBo.TuCao();
            Ui.ThemDuoi(loi, new TieuDe("Thiết bị thiếu driver / đang lỗi", Ic.CanhBao, Tone.Do));
            tomTat = new DoanVan("Đang quét thiết bị...");
            Ui.ThemDuoi(loi, tomTat);
            luoi = Ui.TaoLuoi(false, "Thiết bị", "Lỗi", "Hardware ID");
            luoi.Columns[1].FillWeight = 60;
            luoi.Height = Ui.S(220);
            luoi.CellDoubleClick += (s, e) => TimCatalog();
            Ui.ThemDuoi(loi, luoi);
            Ui.ThemDuoi(loi, Ui.Khoang(8));
            Ui.ThemDuoi(loi, Ui.Luoi(4,
                TrangDriver.Nut("Quét lại", Ic.LamMoi, Tone.Xanh, Nap),
                TrangDriver.Nut("Tìm driver trên Microsoft Update Catalog", Ic.TimKiem, Tone.Tim, TimCatalog),
                TrangDriver.Nut("Sao chép Hardware ID", Ic.ChepLai, Tone.Xam, ChepHwid),
                TrangDriver.Nut("Mở Device Manager", Ic.ThietBi, Tone.Xam, () => HeThong.Mo("devmgmt.msc"))));
            Them(loi);

            TheBo sl = TheBo.TuCao();
            Ui.ThemDuoi(sl, new TieuDe("Sao lưu & cài lại driver", Ic.Luu, Tone.Ngoc));
            Ui.ThemDuoi(sl, new DoanVan("Sao lưu toàn bộ driver bên thứ ba (card mạng, âm thanh, máy in...) trước khi cài lại Windows; " +
                "sau khi cài Win chọn thư mục đã sao lưu để cài lại tất cả trong 1 lần. Cũng dùng được với thư mục driver tải từ trang hãng (đã giải nén, có tệp .inf)."));
            Ui.ThemDuoi(sl, Ui.Luoi(4,
                TrangDriver.Nut("Sao lưu driver...", Ic.Luu, Tone.Ngoc, SaoLuu),
                TrangDriver.Nut("Cài driver từ thư mục...", Ic.TaiLen, Tone.Xanh, CaiTuThuMuc),
                TrangDriver.Nut("Liệt kê driver đã cài", Ic.TaiLieu, Tone.Xam, () => TacVu.Chay("Danh sách driver bên thứ ba", log =>
                    HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/enum-drivers"))),
                TrangDriver.Nut("Mở thư mục DriverStore", Ic.ThuMuc, Tone.Xam, () => HeThong.Mo(Path.Combine(HeThong.Sys32, @"DriverStore\FileRepository")))));
            Them(sl);

            TheBo hang = TheBo.TuCao();
            Ui.ThemDuoi(hang, new TieuDe("Trang tải driver chính hãng", Ic.Link, Tone.Xanh));
            Ui.ThemDuoi(hang, Ui.Luoi(4,
                TrangDriver.Web("Intel Driver & Support Assistant", "https://www.intel.com/content/www/us/en/support/detect.html"),
                TrangDriver.Web("AMD Drivers", "https://www.amd.com/en/support/download/drivers.html"),
                TrangDriver.Web("NVIDIA Drivers", "https://www.nvidia.com/Download/index.aspx"),
                TrangDriver.Web("Microsoft Update Catalog", "https://www.catalog.update.microsoft.com/"),
                TrangDriver.Web("Dell Support", "https://www.dell.com/support/home"),
                TrangDriver.Web("HP Support (máy tính, máy in)", "https://support.hp.com/drivers"),
                TrangDriver.Web("Lenovo Support", "https://pcsupport.lenovo.com/"),
                TrangDriver.Web("ASUS Download Center", "https://www.asus.com/support/download-center/"),
                TrangDriver.Web("Acer Support", "https://www.acer.com/support"),
                TrangDriver.Web("MSI Support", "https://www.msi.com/support/download"),
                TrangDriver.Web("Brother Support", "https://support.brother.com/"),
                TrangDriver.Web("Gigabyte Support", "https://www.gigabyte.com/Support")));
            Them(hang);
        }

        protected override void KhiHien() { Nap(); }

        class ThietBi
        {
            public string Ten, Loi, Hwid;
        }

        static string MoTaLoi(long ma)
        {
            switch (ma)
            {
                case 1: return "1 - Cấu hình sai";
                case 10: return "10 - Không khởi động được";
                case 18: return "18 - Cần cài lại driver";
                case 22: return "22 - Đang bị tắt";
                case 24: return "24 - Không có / thiếu driver";
                case 28: return "28 - Chưa cài driver";
                case 31: return "31 - Driver lỗi";
                case 37: return "37 - Driver không chạy";
                case 39: return "39 - Driver hỏng / thiếu";
                case 43: return "43 - Thiết bị báo lỗi";
                case 45: return "45 - Đang không cắm";
                case 52: return "52 - Driver không có chữ ký";
                default: return ma.ToString();
            }
        }

        void Nap()
        {
            tomTat.Text = "Đang quét thiết bị...";
            TacVu.Nen(this, () =>
            {
                var ds = new List<ThietBi>();
                foreach (ManagementObject o in HeThong.Wmi("SELECT Name, ConfigManagerErrorCode, HardwareID, DeviceID FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                {
                    long ma = HeThong.L(o, "ConfigManagerErrorCode");
                    if (ma == 45) continue;   // thiết bị đã rút ra, không phải lỗi
                    var hw = o["HardwareID"] as string[];
                    string ten = HeThong.S(o, "Name");
                    ds.Add(new ThietBi
                    {
                        Ten = ten.Length > 0 ? ten : "(Thiết bị không rõ) " + HeThong.S(o, "DeviceID"),
                        Loi = MoTaLoi(ma),
                        Hwid = hw != null && hw.Length > 0 ? hw[0] : HeThong.S(o, "DeviceID")
                    });
                }
                return ds;
            }, ds =>
            {
                luoi.Rows.Clear();
                foreach (ThietBi t in ds)
                {
                    int r = luoi.Rows.Add(t.Ten, t.Loi, t.Hwid);
                    luoi.Rows[r].Tag = t.Hwid;
                }
                tomTat.Text = ds.Count == 0
                    ? "Tốt: không có thiết bị nào thiếu driver hoặc báo lỗi."
                    : "Có " + ds.Count + " thiết bị cần xử lý. Chọn 1 dòng rồi bấm \"Tìm driver trên Microsoft Update Catalog\" (hoặc nhấp đúp) để tìm theo Hardware ID.";
                tomTat.ForeColor = ds.Count == 0 ? Ui.Tot : Ui.CanhChu;
            });
        }

        string HwidChon()
        {
            if (luoi.CurrentRow == null)
            {
                Ui.BaoTin(CuaSo, "Chọn 1 thiết bị trong bảng.");
                return null;
            }
            return luoi.CurrentRow.Tag as string;
        }

        void TimCatalog()
        {
            string hw = HwidChon();
            if (hw == null) return;
            // rút gọn VEN_xxxx&DEV_xxxx để tìm được nhiều kết quả hơn
            string q = hw;
            int i = q.IndexOf("&SUBSYS", StringComparison.OrdinalIgnoreCase);
            if (i > 0) q = q.Substring(0, i);
            int j = q.IndexOf('\\');
            if (j >= 0) q = q.Substring(j + 1);
            HeThong.Mo("https://www.catalog.update.microsoft.com/Search.aspx?q=" + Uri.EscapeDataString(q));
        }

        void ChepHwid()
        {
            string hw = HwidChon();
            if (hw == null) return;
            try
            {
                Clipboard.SetText(hw);
                NhatKy.Chung.Tot("Đã sao chép: " + hw);
            }
            catch (Exception) { }
        }

        void SaoLuu()
        {
            string goc = Directory.Exists(@"D:\") ? @"D:\" : Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string d = Ui.ChonThuMuc(CuaSo, "Chọn nơi lưu bản sao lưu driver (nên chọn ổ khác ổ C):", goc);
            if (d == null) return;
            string dich = Path.Combine(d, "Driver_" + Environment.MachineName + "_" + DateTime.Now.ToString("yyyy-MM-dd"));
            TacVu.Chay("Sao lưu driver", log =>
            {
                Directory.CreateDirectory(dich);
                int ma = HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/export-driver * " + HeThong.Nhay(dich));
                if (ma != 0)
                {
                    log.Canh("pnputil báo lỗi " + ma + ", thử bằng DISM...");
                    ma = HeThong.Chay(log, HeThong.Exe("dism.exe"), "/online /export-driver /destination:" + HeThong.Nhay(dich));
                    if (ma != 0) throw new LoiTacVu("Sao lưu driver lỗi " + ma);
                }
                log.Tot("Đã sao lưu driver vào: " + dich);
            }, () => HeThong.Mo(dich));
        }

        void CaiTuThuMuc()
        {
            string d = Ui.ChonThuMuc(CuaSo, "Chọn thư mục chứa driver (có tệp .inf, kể cả thư mục con):", null);
            if (d == null) return;
            TacVu.Chay("Cài driver từ thư mục", log =>
                HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/add-driver " + HeThong.Nhay(Path.Combine(d, "*.inf")) + " /subdirs /install"), Nap);
        }
    }
}
