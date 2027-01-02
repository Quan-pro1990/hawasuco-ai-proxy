using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace ToolkitIT
{
    /// <summary>Trang Ghost - Acronis, phần "Bung Windows 1 nút": .gho (Ghost) hoặc .wim / .esd / .iso (DISM).</summary>
    public partial class TrangGhost
    {
        TextBox oBung;
        ComboBox chonBan, chonDich;
        CheckBox hGiuDriver, hTuKhoiDong;
        string tepDaDoc;
        DoanVan dvBung;
        readonly List<PhanVung> dsPhanVung = new List<PhanVung>();

        Control TaoTheBungWindows()
        {
            TheBo t = TheBo.TuCao();
            Ui.ThemDuoi(t, new TieuDe("Bung Windows từ tệp ghost / bộ cài (1 nút)", Ic.KhoiPhuc, Tone.Do));
            Ui.ThemDuoi(t, new DoanVan("Chọn tệp rồi bấm Bung Windows — phần mềm tự làm hết: " +
                ".gho (bản ghost Windows, cần ghost64.exe ở thẻ Công cụ bên dưới); .wim / .esd / .iso (bộ cài Windows gốc hoặc bản ghost dạng WIM) " +
                "bung bằng DISM có sẵn của Windows, không cần Ghost. Bung vào ổ Windows đang chạy: máy khởi động lại vào WinPE, bung, sửa khởi động " +
                "rồi tự vào Windows mới. Bung .wim vào phân vùng khác: làm ngay trong Windows, không khởi động lại (cài Windows song song)."));
            TableLayoutPanel bang = Ui.BangNhap();
            oBung = Ui.O("vd D:\\Ghost\\Win10_64bit.gho, D:\\ISO\\Win11_24H2.iso, D:\\install.wim");
            oBung.Leave += (s, e) => DocTepBung();
            var chon = NutBo.Phu("Chọn...", Ic.ThuMuc);
            chon.AutoSize = true;
            chon.Margin = Ui.Pad(6, 2, 0, 2);
            chon.Click += (s, e) =>
            {
                using (var d = new OpenFileDialog { Filter = "Tệp ghost / bộ cài Windows (*.gho;*.wim;*.esd;*.iso)|*.gho;*.wim;*.esd;*.iso" })
                {
                    if (d.ShowDialog(CuaSo) != DialogResult.OK) return;
                    oBung.Text = d.FileName;
                    DocTepBung();
                }
            };
            Ui.DongNhap(bang, "Tệp ghost / bộ cài", Ui.HangNgang(oBung, chon));
            chonBan = Ui.HopChon();
            chonBan.Enabled = false;
            Ui.DongNhap(bang, "Bản Windows", chonBan);
            chonDich = Ui.HopChon();
            Ui.DongNhap(bang, "Bung vào phân vùng", chonDich);
            Ui.ThemDuoi(t, bang);
            dvBung = new DoanVan("", Ui.ChuPhu, Ui.Nho);
            Ui.ThemDuoi(t, dvBung);
            hGiuDriver = Ui.Hop("Giữ driver của máy này (sao lưu rồi nạp vào Windows mới — nên dùng khi bung bản ghost của máy khác)", true);
            hTuKhoiDong = Ui.Hop("Xong tự khởi động lại vào Windows mới", true);
            Ui.ThemDuoi(t, Ui.Dong(hGiuDriver));
            Ui.ThemDuoi(t, Ui.Dong(hTuKhoiDong));
            Ui.ThemDuoi(t, Ui.Khoang(4));
            Ui.ThemDuoi(t, new GhiChu("TOÀN BỘ dữ liệu trên phân vùng đích bị xóa — Desktop, Documents, Downloads, Zalo... nằm trên ổ C: cần sao lưu trước " +
                "(trang Sao lưu - Phục hồi). Tệp ghost / bộ cài phải nằm ở ổ khác (D:, USB...). Tắt BitLocker trước. Tệp .gho: phần mềm kiểm tra số " +
                "phân vùng bằng diskpart, Ghost hỏi xác nhận lần cuối (xem đúng phân vùng rồi chọn Yes); số không khớp thì mở Ghost kèm hướng dẫn chọn tay. " +
                "Tệp .wim / .esd / .iso: kiểm tra tệp đọc được rồi mới định dạng phân vùng.", Tone.Do));
            Ui.ThemDuoi(t, Ui.Khoang(8));
            Ui.ThemDuoi(t, Ui.Luoi(4,
                Nut("Bung Windows", Ic.Chay, Tone.Do, true, Bung),
                TrangDriver.Web("Tải ISO Windows 11 (Microsoft)", "https://www.microsoft.com/software-download/windows11"),
                TrangDriver.Web("Tải ISO Windows 10 (Microsoft)", "https://www.microsoft.com/software-download/windows10"),
                null));
            return t;
        }

        /// <summary>Danh sách phân vùng đích: phân vùng NTFS có ký tự ổ (bỏ EFI / MSR / Recovery), ổ Windows đang chạy lên đầu.</summary>
        void CapNhatDich(List<PhanVung> ds)
        {
            dsPhanVung.Clear();
            dsPhanVung.AddRange(ds);
            object cu = chonDich.SelectedItem;
            chonDich.Items.Clear();
            var dich = ds.FindAll(v => v.Chu.Length > 0 && v.DinhDang == "NTFS" && !v.LaHeThong && v.Loai != "System" && v.Loai != "Reserved" && v.Loai != "Recovery");
            dich.Sort((a, b) => a.LaWindows != b.LaWindows ? (a.LaWindows ? -1 : 1) : string.Compare(a.Chu, b.Chu, StringComparison.Ordinal));
            foreach (PhanVung v in dich) chonDich.Items.Add(v);
            int i = cu != null ? chonDich.Items.IndexOf(cu) : -1;
            if (chonDich.Items.Count > 0) chonDich.SelectedIndex = i >= 0 ? i : 0;
        }

        void DocTepBung()
        {
            string tep = oBung.Text.Trim();
            if (tep == tepDaDoc) return;
            tepDaDoc = tep;
            chonBan.Items.Clear();
            chonBan.Enabled = false;
            dvBung.Text = "";
            if (tep.Length == 0) return;
            if (!File.Exists(tep))
            {
                dvBung.Text = "Không thấy tệp " + tep;
                return;
            }
            string d = Path.GetExtension(tep).ToLowerInvariant();
            if (d == ".gho")
            {
                chonBan.Items.Add("Phân vùng 1 trong tệp .gho (bản ghost Windows)");
                chonBan.SelectedIndex = 0;
                dvBung.Text = "Tệp Ghost " + HeThong.Gb(new FileInfo(tep).Length) + (Ghost64CoSan() ? "" : " — chưa có ghost64.exe: chọn ở thẻ Công cụ bên dưới.");
                return;
            }
            if (!BungWindows.LaWim(tep))
            {
                dvBung.Text = "Chỉ nhận tệp .gho, .wim, .esd, .iso.";
                return;
            }
            dvBung.Text = "Đang đọc các bản Windows trong tệp...";
            string loi = null;
            TacVu.Nen(this, () => BungWindows.DocBan(tep, out loi), ds =>
            {
                if (tepDaDoc != tep) return;   // đã chọn tệp khác
                foreach (BanWindows b in ds) chonBan.Items.Add(b);
                if (ds.Count == 0)
                {
                    tepDaDoc = null;   // cho phép đọc lại
                    dvBung.Text = "Không đọc được tệp: " + loi;
                    return;
                }
                chonBan.Enabled = true;
                int pro = ds.FindIndex(b => b.Ten.IndexOf(" Pro", StringComparison.OrdinalIgnoreCase) >= 0 && !b.Ten.EndsWith(" N") && b.Ten.IndexOf("Pro N ", StringComparison.Ordinal) < 0);
                chonBan.SelectedIndex = pro >= 0 ? pro : 0;
                dvBung.Text = "Có " + ds.Count + " bản Windows trong tệp — chọn bản cần bung.";
            });
        }

        bool Ghost64CoSan()
        {
            return File.Exists(oGhost.Text.Trim());
        }

        static bool LaAscii(string p)
        {
            foreach (char c in p) if (c > 126 || "%!^&|<>\"".IndexOf(c) >= 0) return false;
            return true;
        }

        /// <summary>Nơi chép install.wim từ ISO: ổ chứa ISO (nếu không phải ổ đích), không thì phân vùng NTFS trống nhiều nhất.</summary>
        PhanVung NoiChepIso(string iso, PhanVung dich)
        {
            string chuIso = iso.Substring(0, 1).ToUpperInvariant();
            PhanVung tot = null;
            foreach (PhanVung v in dsPhanVung)
            {
                if (v.Chu.Length == 0 || v.Chu == dich.Chu || v.DinhDang != "NTFS" || v.ConTrong < 8L * 1073741824) continue;
                if (v.Chu == chuIso) return v;
                if (tot == null || v.ConTrong > tot.ConTrong) tot = v;
            }
            return tot;
        }

        void Bung()
        {
            string tep = oBung.Text.Trim();
            if (!File.Exists(tep))
            {
                Ui.BaoTin(CuaSo, "Chọn tệp ghost / bộ cài Windows trước.");
                return;
            }
            var dich = chonDich.SelectedItem as PhanVung;
            if (dich == null)
            {
                Ui.BaoTin(CuaSo, "Chưa có danh sách phân vùng (bấm Làm mới ở thẻ Phân vùng).");
                return;
            }
            string duoi = Path.GetExtension(tep).ToLowerInvariant();
            bool wim = BungWindows.LaWim(tep), iso = duoi == ".iso";
            if (!wim && duoi != ".gho")
            {
                Ui.BaoTin(CuaSo, "Chỉ nhận tệp .gho, .wim, .esd, .iso.");
                return;
            }
            if (tep.Substring(0, 1).Equals(dich.Chu, StringComparison.OrdinalIgnoreCase))
            {
                Ui.BaoLoi(CuaSo, "Tệp đang nằm trên chính phân vùng " + dich.Chu + ": sẽ bị xóa — chép tệp sang ổ khác (D:, USB...) rồi chọn lại.");
                return;
            }
            BanWindows ban = null;
            string ghost = null;
            if (wim)
            {
                ban = chonBan.SelectedItem as BanWindows;
                if (ban == null)
                {
                    Ui.BaoTin(CuaSo, "Chưa đọc được bản Windows trong tệp (chờ đọc xong hoặc chọn lại tệp).");
                    return;
                }
                if (ban.KichThuoc > 0 && ban.KichThuoc > dich.KichThuoc)
                {
                    Ui.BaoLoi(CuaSo, "Phân vùng " + dich.Chu + ": (" + HeThong.Gb(dich.KichThuoc) + ") nhỏ hơn dung lượng Windows khi bung (" + HeThong.Gb(ban.KichThuoc) + ").");
                    return;
                }
                if (dich.LaWindows && !iso && !LaAscii(tep))
                {
                    Ui.BaoLoi(CuaSo, "Đường dẫn tệp có chữ có dấu / ký tự đặc biệt — WinPE không đọc được. Đổi tên thư mục / tệp (chữ không dấu) rồi chọn lại.");
                    return;
                }
            }
            else
            {
                ghost = Ghost();
                if (ghost == null) return;
                if (!DuongDanHopLe(tep))
                {
                    Ui.BaoLoi(CuaSo, "Đường dẫn tệp .gho phải dạng D:\\Ghost\\Ten.gho — chữ không dấu, không khoảng trắng, không ký tự đặc biệt.");
                    return;
                }
            }
            PhanVung noiIso = null;
            if (iso && dich.LaWindows)
            {
                noiIso = NoiChepIso(tep, dich);
                if (noiIso == null)
                {
                    Ui.BaoLoi(CuaSo, "Cần 1 phân vùng NTFS khác ổ đích, trống ≥ 8 GB, để chép bộ cài từ ISO ra (WinPE không mở được ISO).");
                    return;
                }
            }
            bool trongWindows = wim && !dich.LaWindows;
            string[] xn = FormNhap.Hien(CuaSo, "Xác nhận bung Windows",
                "Bung: " + tep + (ban != null ? "\nBản: " + ban : "") + "\nVào: " + dich + "\n\n" +
                "TOÀN BỘ dữ liệu trên phân vùng " + dich.Chu + ": sẽ bị XÓA." +
                (trongWindows ? "\nBung ngay trong Windows, không khởi động lại; xong có thêm Windows mới trong menu khởi động."
                              : "\nMáy sẽ KHỞI ĐỘNG LẠI vào WinPE ngay sau khi chuẩn bị xong — lưu và đóng mọi tài liệu.") +
                (noiIso != null ? "\nBộ cài trong ISO được chép ra ổ " + noiIso.Chu + ":\\ITTK_Win trước." : "") +
                "\n\nGõ chữ BUNG (in hoa) để tiếp tục.",
                "Bung Windows", TruongNhap.Chu("Gõ BUNG", "", true));
            if (xn == null) return;
            if (xn[0] != "BUNG")
            {
                Ui.BaoTin(CuaSo, "Chưa gõ đúng chữ BUNG — đã hủy.");
                return;
            }
            bool giuDriver = hGiuDriver.Checked, tuKhoiDong = hTuKhoiDong.Checked;
            int index = ban != null ? ban.Index : 1;
            if (trongWindows)
            {
                TacVu.Chay("Bung Windows vào ổ " + dich.Chu + ":", log => BungWindows.BungTrongWindows(log, tep, index, dich, giuDriver), Nap);
                return;
            }
            bool xong = false;
            TacVu.Chay("Chuẩn bị bung Windows", log =>
            {
                string anh = tep;
                if (noiIso != null) anh = BungWindows.ChepTuIso(log, tep, noiIso.Chu);
                var viec = new ViecGhost
                {
                    SaoLuu = false,
                    ApWim = wim,
                    WimIndex = index,
                    Ghost = wim ? null : ghost,
                    PhanVung = dich,
                    TepAnh = anh,
                    PvTrongAnh = 1,
                    TuDong = true,
                    GiuDriver = giuDriver,
                    TuKhoiDongLai = tuKhoiDong,
                    BungWindows = true
                };
                WinPE.ChuanBiGhost(log, viec);
                xong = true;
            }, () =>
            {
                KhiHien();
                if (xong) HeThong.Mo("shutdown.exe", "/r /t 10 /c \"IT Toolkit: khoi dong vao WinPE de bung Windows\"");
            });
        }
    }
}
