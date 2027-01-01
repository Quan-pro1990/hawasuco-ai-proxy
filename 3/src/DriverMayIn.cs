using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace ToolkitIT
{
    /// <summary>1 máy in dò được: cắm USB, Windows thấy qua mạng (WSD), đã cài, hoặc tìm thấy khi quét mạng (SNMP).</summary>
    public class MayInTimThay
    {
        public string Nguon = "", Hang = "", Model = "", DiaChi = "", TrangThai = "", TenMayIn = "", DriverHienTai = "", Ip = "";
        /// <summary>Hardware ID + Compatible ID (máy in là thiết bị PnP: USB / WSD).</summary>
        public readonly List<string> MaThietBi = new List<string>();
        public bool ThieuDriver, DriverChung;
        public bool LaPnp { get { return MaThietBi.Count > 0; } }

        public string TenDayDu { get { return (Hang + " " + Model).Trim(); } }
    }

    /// <summary>1 driver (model) trong tệp .inf máy in.</summary>
    public class MauMayIn
    {
        public string Ten, Inf;
        public readonly List<string> Hwid = new List<string>();
        public int Diem;
    }

    public class HangMayIn
    {
        public string Ten, Vid, Mien, DriverUniversal;
        public string[] TuKhoa;
    }

    /// <summary>Dò máy in và cài driver cho các hãng: kho offline, Windows Update, tệp của hãng, driver chung của Windows.</summary>
    static class DriverMayIn
    {
        static HangMayIn H(string ten, string vid, string mien, string universal, params string[] tuKhoa)
        {
            return new HangMayIn { Ten = ten, Vid = vid, Mien = mien, DriverUniversal = universal, TuKhoa = tuKhoa };
        }

        /// <summary>Hãng máy in: mã USB (VID), trang chủ, driver universal (1 driver cho cả dòng máy của hãng).</summary>
        public static readonly HangMayIn[] HANG =
        {
            H("Canon", "04A9", null, "Canon Generic Plus UFR II", "CANON"),
            H("HP", "03F0", "hp.com", "HP Universal Print Driver", "HEWLETT"),
            H("Epson", "04B8", "epson.com", "EPSON Universal Print Driver", "EPSON"),
            H("Brother", "04F9", "brother.com", "Brother Universal Printer Driver", "BROTHER"),
            H("Samsung", "04E8", "hp.com", "Samsung Universal Print Driver", "SAMSUNG"),
            H("Ricoh", "05CA", "ricoh.com", "RICOH PCL6 Driver for Universal Print", "RICOH", "SAVIN", "LANIER", "GESTETNER"),
            H("Kyocera", "0482", "kyoceradocumentsolutions.com", "Kyocera KX Driver", "KYOCERA"),
            H("Fujifilm", "0550", "fujifilm.com", "FUJIFILM Global Print Driver", "FUJIFILM", "FUJI XEROX", "FUJI_XEROX", "FUJIXEROX"),
            H("Xerox", "0924", "xerox.com", "Xerox Global Print Driver", "XEROX"),
            H("Konica Minolta", "132B", "konicaminolta.com", "KONICA MINOLTA Universal Print Driver", "KONICA", "MINOLTA"),
            H("Lexmark", "043D", "lexmark.com", "Lexmark Universal Print Driver", "LEXMARK"),
            H("Sharp", "04DD", null, "SHARP Universal Print Driver", "SHARP"),
            H("Toshiba", null, "toshibatec.com", "Toshiba Universal Printer 2", "TOSHIBA"),
            H("Pantum", "232B", "pantum.com", null, "PANTUM"),
            H("OKI", "06BC", "oki.com", null),
            H("Dell", "413C", "dell.com", null),
            H("Panasonic", "04DA", null, null, "PANASONIC")
        };

        static readonly Regex TU_HP = new Regex(@"(^|[^A-Z0-9])HP([^A-Z]|$)");
        static readonly Regex TU_OKI = new Regex(@"(^|[^A-Z0-9])OKI([^A-Z]|$)");
        static readonly Regex TU_DELL = new Regex(@"(^|[^A-Z0-9])DELL([^A-Z]|$)");

        /// <summary>Hãng máy in từ tên / mã thiết bị / chuỗi SNMP.</summary>
        public static HangMayIn NhanHang(string chu)
        {
            string u = (chu ?? "").ToUpperInvariant();
            foreach (HangMayIn h in HANG)
                foreach (string k in h.TuKhoa) if (u.Contains(k)) return h;
            if (TU_HP.IsMatch(u)) return TimHang("HP");
            if (TU_OKI.IsMatch(u)) return TimHang("OKI");
            if (TU_DELL.IsMatch(u)) return TimHang("Dell");
            return null;
        }

        public static HangMayIn TimHang(string ten)
        {
            foreach (HangMayIn h in HANG) if (h.Ten == ten) return h;
            return null;
        }

        static HangMayIn HangTheoVid(IEnumerable<string> ma)
        {
            foreach (string id in ma)
            {
                Match m = Regex.Match(id, @"VID_([0-9A-F]{4})", RegexOptions.IgnoreCase);
                if (!m.Success) continue;
                foreach (HangMayIn h in HANG) if (h.Vid != null && string.Equals(h.Vid, m.Groups[1].Value, StringComparison.OrdinalIgnoreCase)) return h;
            }
            return null;
        }

        /// <summary>Bỏ tên hãng ở đầu: "Canon LBP2900" → "LBP2900", "Hewlett-Packard HP LaserJet" → "LaserJet".</summary>
        public static string BoHang(string ten, HangMayIn h)
        {
            string t = (ten ?? "").Trim();
            if (h == null) return t;
            string[] dau = { h.Ten, "Hewlett-Packard", "Hewlett Packard", "HP", "FUJIFILM", "FUJI XEROX", "KONICA MINOLTA", "EPSON", "Canon" };
            bool doi = true;
            while (doi)
            {
                doi = false;
                foreach (string d in dau)
                {
                    if (t.Length > d.Length && t.StartsWith(d, StringComparison.OrdinalIgnoreCase) && !char.IsLetterOrDigit(t[d.Length]) &&
                        (NhanHang(d) == h || d == h.Ten))
                    {
                        t = t.Substring(d.Length).TrimStart(' ', '-', '_');
                        doi = true;
                    }
                }
            }
            return t;
        }

        // ================= Dò máy in =================

        /// <summary>Tên máy in từ mã IEEE-1284 trong Hardware ID: "USBPRINT\CanonLBP2900D5B7" → "Canon LBP2900".</summary>
        public static string TenTuMa(string id)
        {
            int i = id.IndexOf('\\');
            string t = i >= 0 ? id.Substring(i + 1) : id;
            if (t.Length > 6 && Regex.IsMatch(t.Substring(t.Length - 4), "^[0-9A-Fa-f]{4}$")) t = t.Substring(0, t.Length - 4);   // 4 ký tự kiểm tra cuối
            t = t.Replace('_', ' ').Trim();
            HangMayIn h = NhanHang(t);
            if (h != null)
            {
                foreach (string k in new[] { "Hewlett-Packard", h.Ten })
                {
                    if (t.StartsWith(k, StringComparison.OrdinalIgnoreCase) && t.Length > k.Length && t[k.Length] != ' ')
                    {
                        t = t.Substring(0, k.Length) + " " + t.Substring(k.Length);
                        break;
                    }
                }
            }
            return t;
        }

        static readonly string[] TEN_CHUNG = { "USB PRINTING SUPPORT", "UNKNOWN DEVICE", "PRINTER", "USB DEVICE", "" };

        /// <summary>Thiết bị PnP có phải máy in không (USB / WSD / LPT); trả null nếu không phải.</summary>
        public static MayInTimThay PhanLoaiThietBi(string ten, string[] hw, string[] cid, long loi)
        {
            hw = hw ?? new string[0];
            cid = cid ?? new string[0];
            if (loi == 45) return null;   // đang rút ra
            string nguon = null, maChinh = null;
            foreach (string id in hw)
            {
                string u = id.ToUpperInvariant();
                if (u.StartsWith("USBPRINT\\")) { nguon = "USB"; maChinh = id; break; }
                if (u.StartsWith("WSDPRINT\\")) { nguon = "Mạng (WSD)"; maChinh = id; break; }
                if (u.StartsWith("LPTENUM\\") || u.StartsWith("DOT4PRT\\")) { nguon = "LPT"; maChinh = id; break; }
            }
            if (nguon == null && loi != 0)
            {
                foreach (string id in cid)
                    if (id.ToUpperInvariant().StartsWith("USB\\CLASS_07")) { nguon = "USB"; maChinh = hw.Length > 0 ? hw[0] : id; break; }
            }
            if (nguon == null) return null;
            var m = new MayInTimThay { Nguon = nguon, ThieuDriver = loi != 0 && loi != 22 };
            foreach (string id in hw) m.MaThietBi.Add(id.ToUpperInvariant());
            foreach (string id in cid) m.MaThietBi.Add(id.ToUpperInvariant());
            string tenMa = maChinh.ToUpperInvariant().StartsWith("USB\\") ? "" : TenTuMa(maChinh);
            string tenPnp = (ten ?? "").Trim();
            bool tenChung = Array.IndexOf(TEN_CHUNG, tenPnp.ToUpperInvariant()) >= 0 || tenPnp.StartsWith("USB Printing", StringComparison.OrdinalIgnoreCase);
            string tenDung = !tenChung ? tenPnp : tenMa;
            HangMayIn h = NhanHang(tenDung + " " + tenMa) ?? HangTheoVid(m.MaThietBi);
            m.Hang = h != null ? h.Ten : "";
            m.Model = BoHang(tenDung, h);
            m.DiaChi = maChinh;
            m.TrangThai = m.ThieuDriver ? "Thiếu driver" : "Đã có driver";
            return m;
        }

        static readonly string[] DRIVER_CHUNG = { "CLASS DRIVER", "GENERIC", "MICROSOFT IPP", "REMOTE DESKTOP EASY PRINT", "MICROSOFT ENHANCED POINT AND PRINT" };
        static readonly string[] MAY_IN_AO = { "MICROSOFT PRINT TO PDF", "MICROSOFT XPS DOCUMENT WRITER", "ONENOTE", "FAX", "ANYDESK", "PDF", "SEND TO", "SNAGIT", "FOXIT", "CUTEPDF" };

        /// <summary>Máy in cắm vào máy + máy in đã cài (không gồm máy in ảo như Print to PDF).</summary>
        public static List<MayInTimThay> DoTrenMay()
        {
            var kq = new List<MayInTimThay>();
            foreach (ManagementObject o in HeThong.Wmi("SELECT Name, HardwareID, CompatibleID, ConfigManagerErrorCode FROM Win32_PnPEntity"))
            {
                MayInTimThay m = PhanLoaiThietBi(HeThong.S(o, "Name"), o["HardwareID"] as string[], o["CompatibleID"] as string[], HeThong.L(o, "ConfigManagerErrorCode"));
                if (m != null) kq.Add(m);
            }
            var ipCong = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (ManagementObject o in HeThong.Wmi("SELECT Name, HostAddress FROM Win32_TCPIPPrinterPort"))
                ipCong[HeThong.S(o, "Name")] = HeThong.S(o, "HostAddress");
            foreach (ManagementObject o in HeThong.Wmi("SELECT Name, DriverName, PortName FROM Win32_Printer"))
            {
                string ten = HeThong.S(o, "Name"), drv = HeThong.S(o, "DriverName"), cong = HeThong.S(o, "PortName");
                string u = (ten + " " + drv).ToUpperInvariant();
                bool ao = false;
                foreach (string a in MAY_IN_AO) if (u.Contains(a)) ao = true;
                if (ao || cong.StartsWith("PORTPROMPT", StringComparison.OrdinalIgnoreCase) || cong.Equals("nul:", StringComparison.OrdinalIgnoreCase)) continue;
                var m = new MayInTimThay { Nguon = "Đã cài", TenMayIn = ten, DriverHienTai = drv, DiaChi = cong };
                string ip;
                if (ipCong.TryGetValue(cong, out ip)) m.Ip = ip;
                else
                {
                    IPAddress tam;
                    string c = cong.StartsWith("IP_", StringComparison.OrdinalIgnoreCase) ? cong.Substring(3) : cong;
                    if (IPAddress.TryParse(c, out tam)) m.Ip = c;
                }
                if (m.Ip.Length > 0) m.DiaChi = m.Ip;
                foreach (string c in DRIVER_CHUNG) if (drv.ToUpperInvariant().Contains(c)) m.DriverChung = true;
                HangMayIn h = NhanHang(drv + " " + ten);
                m.Hang = h != null ? h.Ten : "";
                m.Model = BoHang(m.DriverChung ? ten : drv, h);
                m.TrangThai = m.DriverChung ? "Đang dùng driver chung của Windows" : "Driver: " + drv;
                kq.Add(m);
            }
            return kq;
        }

        /// <summary>Quét lớp mạng LAN tìm máy in (SNMP). Đánh dấu máy nào đã được cài theo IP.</summary>
        public static List<MayInTimThay> QuetMang(NhatKy log, ICollection<string> ipDaCai)
        {
            string moTa;
            List<IPAddress> dich = Snmp.DiaChiLan(out moTa);
            log.Ghi("Quét máy in trong mạng " + moTa + " (SNMP)...");
            var kq = new List<MayInTimThay>();
            if (dich.Count == 0) return kq;
            foreach (KeyValuePair<string, string> kv in Snmp.TimMayIn(dich, 3000))
            {
                HangMayIn h = NhanHang(kv.Value);
                var m = new MayInTimThay { Nguon = "Mạng (SNMP)", Ip = kv.Key, DiaChi = kv.Key, Hang = h != null ? h.Ten : "", Model = BoHang(kv.Value, h) };
                m.TrangThai = ipDaCai.Contains(kv.Key) ? "Đã cài trên máy này" : "Chưa cài";
                kq.Add(m);
            }
            kq.Sort((a, b) => string.Compare(a.Ip, b.Ip, StringComparison.Ordinal));
            log.Ghi("Mạng LAN: " + kq.Count + " máy in trả lời SNMP.");
            return kq;
        }

        // ================= Đọc tệp INF máy in =================

        static string BoChuThich(string dong)
        {
            bool trongNhay = false;
            for (int i = 0; i < dong.Length; i++)
            {
                if (dong[i] == '"') trongNhay = !trongNhay;
                else if (dong[i] == ';' && !trongNhay) return dong.Substring(0, i);
            }
            return dong;
        }

        static string BoNhay(string s)
        {
            s = s.Trim();
            return s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"' ? s.Substring(1, s.Length - 2) : s;
        }

        /// <summary>Tệp .inf có phải driver máy in không (Class=Printer).</summary>
        public static bool LaInfMayIn(string noiDung)
        {
            return Regex.IsMatch(noiDung, @"^\s*Class\s*=\s*""?Printer""?\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline) ||
                   noiDung.IndexOf("4D36E979-E325-11CE-BFC1-08002BE10318", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string DocTep(string f)
        {
            using (var r = new StreamReader(f, Encoding.Default, true)) return r.ReadToEnd();
        }

        /// <summary>Các driver (tên model + Hardware ID) khai báo trong 1 tệp .inf máy in, theo kiến trúc của máy này.</summary>
        public static List<MauMayIn> DocInf(string tep, string noiDung)
        {
            var kq = new List<MauMayIn>();
            if (!LaInfMayIn(noiDung)) return kq;
            var muc = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            List<string> hienTai = null;
            foreach (string dongGoc in noiDung.Replace("\r\n", "\n").Split('\n'))
            {
                string dong = BoChuThich(dongGoc).Trim();
                if (dong.Length == 0) continue;
                if (dong.StartsWith("[") && dong.EndsWith("]"))
                {
                    string ten = dong.Substring(1, dong.Length - 2).Trim();
                    if (!muc.TryGetValue(ten, out hienTai)) muc[ten] = hienTai = new List<string>();
                    continue;
                }
                if (hienTai != null) hienTai.Add(dong);
            }
            // [Strings] (ưu tiên bản không ngôn ngữ, sau đó Strings.xxxx)
            var chu = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var tenMuc = new List<string>(muc.Keys);
            tenMuc.Sort((a, b) => a.Length.CompareTo(b.Length));
            foreach (string t in tenMuc)
            {
                if (!t.StartsWith("Strings", StringComparison.OrdinalIgnoreCase)) continue;
                foreach (string d in muc[t])
                {
                    int i = d.IndexOf('=');
                    if (i <= 0) continue;
                    string k = d.Substring(0, i).Trim();
                    if (!chu.ContainsKey(k)) chu[k] = BoNhay(d.Substring(i + 1));
                }
            }
            Func<string, string> thay = s =>
            {
                s = BoNhay(s);
                return Regex.Replace(s, "%([^%]+)%", mt => { string v; return chu.TryGetValue(mt.Groups[1].Value, out v) ? v : mt.Value; });
            };
            List<string> hang;
            if (!muc.TryGetValue("Manufacturer", out hang)) return kq;
            bool may64 = Environment.Is64BitOperatingSystem;
            foreach (string d in hang)
            {
                int i = d.IndexOf('=');
                string phai = i >= 0 ? d.Substring(i + 1) : d;
                string[] p = phai.Split(',');
                string goc = p[0].Trim();
                var cacMuc = new List<string>();
                bool coTrangTri = false;
                for (int k = 1; k < p.Length; k++)
                {
                    string tt = p[k].Trim();
                    if (tt.Length == 0) continue;
                    coTrangTri = true;
                    bool hop = may64 ? tt.IndexOf("amd64", StringComparison.OrdinalIgnoreCase) >= 0
                                     : tt.IndexOf("x86", StringComparison.OrdinalIgnoreCase) >= 0 || tt.Equals("NT", StringComparison.OrdinalIgnoreCase);
                    if (hop) cacMuc.Add(goc + "." + tt);
                }
                if (!coTrangTri) cacMuc.Add(goc);
                foreach (string m in cacMuc)
                {
                    List<string> dongModel;
                    if (!muc.TryGetValue(m, out dongModel)) continue;
                    foreach (string dm in dongModel)
                    {
                        int j = dm.IndexOf('=');
                        if (j <= 0) continue;
                        string ten = thay(dm.Substring(0, j)).Trim();
                        if (ten.Length == 0) continue;
                        MauMayIn mau = kq.Find(x => x.Ten.Equals(ten, StringComparison.OrdinalIgnoreCase));
                        if (mau == null) { mau = new MauMayIn { Ten = ten, Inf = tep }; kq.Add(mau); }
                        string[] r = dm.Substring(j + 1).Split(',');
                        for (int k = 1; k < r.Length; k++)
                        {
                            string id = r[k].Trim().ToUpperInvariant();
                            if (id.Length > 0 && !mau.Hwid.Contains(id)) mau.Hwid.Add(id);
                        }
                    }
                }
            }
            return kq;
        }

        /// <summary>Đọc mọi tệp .inf máy in trong thư mục (kể cả thư mục con).</summary>
        public static List<MauMayIn> DocThuMuc(string thuMuc)
        {
            var tep = new List<string>();
            DriverTuDong.TimInf(thuMuc, tep, 0);
            var kq = new List<MauMayIn>();
            foreach (string f in tep)
            {
                if (DriverTuDong.BoQuaTheoKienTruc(f)) continue;
                try
                {
                    if (new FileInfo(f).Length > 16L * 1048576) continue;
                    kq.AddRange(DocInf(f, DocTep(f)));
                }
                catch (Exception) { }
            }
            return kq;
        }

        // ================= So khớp =================

        static readonly string[] TU_BO = { "SERIES", "PRINTER", "PRINT", "MFP", "PCL", "PCL6", "PCL5", "PCL5E", "PCLXL", "PS", "PS3", "UFR", "UFRII", "II", "XPS", "KX", "DRIVER", "CLASS", "V4", "V3", "THE", "FOR", "AND" };

        static List<string> Tu(string s)
        {
            var kq = new List<string>();
            foreach (string t in Regex.Split(HeThong.KhongDau(s ?? "").ToUpperInvariant(), "[^A-Z0-9]+"))
                if (t.Length >= 2 && Array.IndexOf(TU_BO, t) < 0 && kq.IndexOf(t) < 0) kq.Add(t);
            return kq;
        }

        /// <summary>Điểm giống nhau giữa tên model máy in và tên driver (0 = không liên quan).</summary>
        public static int DiemTen(string model, HangMayIn hang, string tenDriver)
        {
            string d = DriverTuDong.ChuanTen(tenDriver);
            int diem = 0, soTu = 0;
            foreach (string t in Tu(BoHang(model, hang)))
            {
                if (hang != null && NhanHang(t) == hang) continue;
                bool coSo = Regex.IsMatch(t, "[0-9]");
                soTu++;
                if (d.Contains(t)) diem += coSo ? 50 : 10;
                else if (coSo)
                {
                    // "M404DN" khớp 1 phần với driver "M404-M405": bỏ chữ cuối, giữ phần mã số
                    Match m = Regex.Match(t, "^[A-Z]*[0-9]+");
                    if (m.Success && m.Value.Length >= 3 && d.Contains(m.Value)) diem += 25;
                }
            }
            if (soTu == 0) return 0;
            if (hang != null && NhanHang(tenDriver) != null && NhanHang(tenDriver) != hang) return 0;   // khác hãng
            return diem;
        }

        /// <summary>Driver khớp máy in: PnP theo Hardware ID (điểm 1000), máy in mạng theo tên model. Sắp xếp điểm cao trước.</summary>
        public static List<MauMayIn> Khop(List<MauMayIn> ds, MayInTimThay m)
        {
            HangMayIn h = TimHang(m.Hang);
            var kq = new List<MauMayIn>();
            foreach (MauMayIn mau in ds)
            {
                int diem = 0;
                foreach (string id in mau.Hwid) if (m.MaThietBi.Contains(id)) { diem = 1000; break; }
                if (diem == 0 && m.Model.Length > 0) diem = DiemTen(m.Model, h, mau.Ten);
                if (diem <= 0) continue;
                mau.Diem = diem;
                kq.Add(mau);
            }
            kq.Sort((a, b) => b.Diem != a.Diem ? b.Diem.CompareTo(a.Diem) : string.Compare(a.Ten, b.Ten, StringComparison.OrdinalIgnoreCase));
            return kq;
        }

        // ================= Giải nén bộ cài của hãng =================

        static string Tim7z()
        {
            foreach (Environment.SpecialFolder f in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
            {
                string p = Path.Combine(Environment.GetFolderPath(f), @"7-Zip\7z.exe");
                if (File.Exists(p)) return p;
            }
            return null;
        }

        static void GiaiNen(NhatKy log, string tep, string dich)
        {
            Directory.CreateDirectory(dich);
            if (tep.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && Tim7z() == null)
            {
                HeThong.ChayPS(log, "Expand-Archive -LiteralPath " + HeThong.Ps(tep) + " -DestinationPath " + HeThong.Ps(dich) + " -Force");
                return;
            }
            string z = Tim7z();
            if (z == null)
            {
                log.Ghi("Chưa có 7-Zip để giải nén bộ cài — cài qua winget...");
                HeThong.Chay(log, Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe"),
                    "install --id 7zip.7zip -e --silent --accept-package-agreements --accept-source-agreements", Encoding.UTF8, true);
                z = Tim7z();
                if (z == null) throw new LoiTacVu("Cần 7-Zip để giải nén bộ cài driver (.exe). Cài 7-Zip ở trang Kho phần mềm rồi thử lại.");
            }
            HeThong.Chay(log, z, "x " + HeThong.Nhay(tep) + " -o" + HeThong.Nhay(dich) + " -y", null, true);
        }

        /// <summary>
        /// Chuẩn bị thư mục chứa .inf từ tệp tải về của hãng: .inf dùng luôn thư mục của nó; .zip / .exe / .7z / .cab thì giải nén
        /// (chưa thấy .inf thì giải nén tiếp các gói lồng bên trong 1 lần).
        /// </summary>
        public static string ChuanBiTep(NhatKy log, string tep)
        {
            if (tep.EndsWith(".inf", StringComparison.OrdinalIgnoreCase)) return Path.GetDirectoryName(tep);
            string dich = Path.Combine(HeThong.ThuMucDuLieu, @"DriverMayIn\" + DriverTuDong.ChuanTen(Path.GetFileNameWithoutExtension(tep)) + "_" + DateTime.Now.ToString("yyyyMMddHHmmss"));
            log.Ghi("Giải nén " + Path.GetFileName(tep) + " → " + dich);
            GiaiNen(log, tep, dich);
            var inf = new List<string>();
            DriverTuDong.TimInf(dich, inf, 0);
            if (inf.Count == 0)
            {
                foreach (string lot in Directory.GetFiles(dich, "*.*", SearchOption.AllDirectories))
                {
                    string d = Path.GetExtension(lot).ToLowerInvariant();
                    if (d != ".exe" && d != ".zip" && d != ".cab" && d != ".7z" && d != ".msi") continue;
                    if (new FileInfo(lot).Length < 200 * 1024) continue;
                    log.Ghi("Giải nén gói lồng: " + Path.GetFileName(lot));
                    try { GiaiNen(log, lot, Path.Combine(dich, "_" + Path.GetFileNameWithoutExtension(lot))); }
                    catch (Exception ex) { log.Canh(ex.Message); }
                }
            }
            return dich;
        }

        // ================= Cài =================

        /// <summary>Máy in cắm USB / WSD: đưa gói vào driver store và cài lên thiết bị khớp Hardware ID (Windows tự tạo máy in).</summary>
        public static void CaiPnp(NhatKy log, IEnumerable<string> inf)
        {
            var daCai = new List<string>();
            foreach (string f in inf)
            {
                if (daCai.Contains(f)) continue;
                daCai.Add(f);
                HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/add-driver " + HeThong.Nhay(f) + " /install");
            }
            HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/scan-devices");
        }

        /// <summary>Cài driver theo tên + tạo (hoặc đổi driver cho) máy in: qua IP (cổng TCP/IP chuẩn, RAW 9100) hoặc máy in đã có.</summary>
        public static void CaiTheoTen(NhatKy log, MauMayIn mau, MayInTimThay m, string tenMayIn)
        {
            if (mau.Inf != null) HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/add-driver " + HeThong.Nhay(mau.Inf));
            if (HeThong.ChayPS(log, ScriptCaiTheoTen(mau.Ten, m, tenMayIn)) != 0) throw new LoiTacVu("Không cài được driver \"" + mau.Ten + "\".");
        }

        public static string ScriptCaiTheoTen(string tenDriver, MayInTimThay m, string tenMayIn)
        {
            return
                "$ErrorActionPreference = 'Stop'\r\n" +
                "$drv = " + HeThong.Ps(tenDriver) + "; $ten = " + HeThong.Ps(tenMayIn) + "; $ip = " + HeThong.Ps(m.Ip) + "; $cu = " + HeThong.Ps(m.TenMayIn) + "\r\n" +
                "if (-not (Get-PrinterDriver -Name $drv -ErrorAction SilentlyContinue)) { Add-PrinterDriver -Name $drv; Write-Output ('Đã cài driver: ' + $drv) }\r\n" +
                "else { Write-Output ('Driver đã có sẵn: ' + $drv) }\r\n" +
                "if ($cu -and (Get-Printer -Name $cu -ErrorAction SilentlyContinue)) {\r\n" +
                "  Set-Printer -Name $cu -DriverName $drv\r\n" +
                "  if ($ten -and $ten -ne $cu) { Rename-Printer -Name $cu -NewName $ten }\r\n" +
                "  Write-Output ('Đã đổi driver cho máy in: ' + $cu)\r\n" +
                "} else {\r\n" +
                "  if (-not $ip) { throw 'Máy in không có địa chỉ IP.' }\r\n" +
                "  $cong = 'IP_' + $ip\r\n" +
                "  if (-not (Get-PrinterPort -Name $cong -ErrorAction SilentlyContinue)) { Add-PrinterPort -Name $cong -PrinterHostAddress $ip; Write-Output ('Đã tạo cổng ' + $cong) }\r\n" +
                "  if (Get-Printer -Name $ten -ErrorAction SilentlyContinue) { Set-Printer -Name $ten -DriverName $drv -PortName $cong }\r\n" +
                "  else { Add-Printer -Name $ten -DriverName $drv -PortName $cong }\r\n" +
                "  Write-Output ('Đã thêm máy in: ' + $ten + '  (' + $ip + ')')\r\n" +
                "}";
        }

        public static readonly string[] DRIVER_WINDOWS =
        {
            "Microsoft IPP Class Driver (máy in đời mới: Mopria / AirPrint / IPP)",
            "Microsoft PCL6 Class Driver (máy laser hỗ trợ PCL6)",
            "Microsoft PS Class Driver (máy hỗ trợ PostScript)"
        };

        /// <summary>Máy in mạng dùng driver chung có sẵn trong Windows (khi hãng không có driver / chưa tải được).</summary>
        public static void CaiDriverWindows(NhatKy log, int loai, MayInTimThay m, string tenMayIn)
        {
            if (m.Ip.Length == 0) throw new LoiTacVu("Driver chung của Windows chỉ dùng cho máy in mạng (có địa chỉ IP).");
            if (loai == 0)
            {
                int ma = HeThong.ChayPS(log, ScriptIpp(m.Ip, tenMayIn));
                if (ma != 0) throw new LoiTacVu("Máy in không nhận IPP (cổng 631). Thử PCL6 / PS hoặc driver của hãng.");
                return;
            }
            var mau = new MauMayIn { Ten = loai == 1 ? "Microsoft PCL6 Class Driver" : "Microsoft PS Class Driver" };
            CaiTheoTen(log, mau, m, tenMayIn);
        }

        public static string ScriptIpp(string ip, string tenMayIn)
        {
            return "$ErrorActionPreference = 'Stop'\r\n" +
                   "$ten = " + HeThong.Ps(tenMayIn) + "; $ip = " + HeThong.Ps(ip) + "\r\n" +
                   "if (Get-Printer -Name $ten -ErrorAction SilentlyContinue) { Remove-Printer -Name $ten }\r\n" +
                   "Add-Printer -Name $ten -IppURL ('http://' + $ip + ':631/ipp/print')\r\n" +
                   "Write-Output ('Đã thêm máy in IPP: ' + $ten)";
        }

        /// <summary>Tìm & cài driver của đúng máy in (theo Hardware ID) trên Windows Update. Trả mã thoát (3010 = cần khởi động lại).</summary>
        public static int CaiQuaWindowsUpdate(NhatKy log, MayInTimThay m)
        {
            var duLieu = new List<string>();
            DriverTuDong.WindowsUpdate(log, false, new string[0], duLieu);
            var id = new List<string>();
            foreach (string d in duLieu)
            {
                string[] p = d.Split('|');
                if (p.Length >= 5 && p[0] == "UPD" && m.MaThietBi.Contains(p[4].ToUpperInvariant())) id.Add(p[1]);
            }
            if (id.Count == 0)
            {
                log.Canh("Windows Update không có driver cho máy in này.");
                return 1;
            }
            log.Ghi("Windows Update có " + id.Count + " driver cho máy in này — cài...");
            int ma = DriverTuDong.WindowsUpdate(log, true, id, null);
            HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/scan-devices");
            return ma;
        }

        // ================= Sao lưu driver máy in vào kho =================

        /// <summary>Chép gói driver của các máy in đang cài (không gồm driver sẵn của Windows) vào kho\Hãng\Tên driver.</summary>
        public static void SaoLuuVaoKho(NhatKy log, string kho)
        {
            var duLieu = new List<string>();
            HeThong.ChayPS(log,
                "Get-PrinterDriver | Where-Object { $_.InfPath } | ForEach-Object { Write-Output ('@@' + $_.Name + '|' + $_.Manufacturer + '|' + $_.InfPath) }", duLieu);
            var daChep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int n = 0;
            foreach (string d in duLieu)
            {
                string[] p = d.Split('|');
                if (p.Length < 3) continue;
                string thuMucGoi = Path.GetDirectoryName(p[2]);
                string tenGoi = Path.GetFileName(thuMucGoi).ToLowerInvariant();
                if (tenGoi.StartsWith("ntprint") || tenGoi.StartsWith("prnms") || !Directory.Exists(thuMucGoi) || !daChep.Add(thuMucGoi)) continue;
                HangMayIn h = NhanHang(p[1] + " " + p[0]);
                string dich = Path.Combine(kho, TenThuMuc(h != null ? h.Ten : p[1]), TenThuMuc(p[0]));
                log.Ghi("Sao lưu driver " + p[0] + " → " + dich);
                HeThong.Chay(log, HeThong.Exe("robocopy.exe"), HeThong.Nhay(thuMucGoi) + " " + HeThong.Nhay(dich) + " /E /R:1 /W:1 /NP /NFL /NDL /NJH /NJS", null, false);
                n++;
            }
            log.Tot("Đã sao lưu " + n + " driver máy in vào " + kho);
        }

        public static string TenThuMuc(string s)
        {
            string t = (s ?? "").Trim();
            foreach (char c in Path.GetInvalidFileNameChars()) t = t.Replace(c, ' ');
            t = t.Trim(' ', '.');
            while (t.Contains("  ")) t = t.Replace("  ", " ");
            return t.Length > 0 ? t : "Khac";
        }

        // ================= Trang hãng =================

        public static string UrlDriverModel(MayInTimThay m)
        {
            HangMayIn h = TimHang(m.Hang);
            string mien = h != null ? h.Mien : null;
            return "https://www.google.com/search?q=" + Uri.EscapeDataString(m.TenDayDu + " driver Windows 11 64-bit" + (mien != null ? " site:" + mien : ""));
        }

        public static string UrlDriverUniversal(MayInTimThay m)
        {
            HangMayIn h = TimHang(m.Hang);
            if (h == null || h.DriverUniversal == null) return null;
            return "https://www.google.com/search?q=" + Uri.EscapeDataString(h.DriverUniversal + " download" + (h.Mien != null ? " site:" + h.Mien : ""));
        }
    }
}
