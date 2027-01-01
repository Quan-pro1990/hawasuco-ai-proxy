using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;

namespace ToolkitIT
{
    /// <summary>Thông tin nhận diện máy để chọn nguồn driver phù hợp.</summary>
    public class ThongTinMay
    {
        public string HangMay = "", ModelMay = "", HangMain = "", ModelMain = "", Bios = "", Cpu = "";
        /// <summary>Hãng + model dùng để tìm driver: máy hãng lấy model máy, máy tự ráp lấy model main.</summary>
        public string Hang = "", Model = "";
        public bool MayHang, LaLaptop, CpuIntel, CpuAmd;
        public int ThieuDriver;

        public string MoTa()
        {
            var sb = new StringBuilder();
            sb.Append(MayHang ? (LaLaptop ? "Laptop hãng: " : "Máy bộ hãng: ") : "Main rời (máy tự ráp): ");
            sb.Append((Hang + " " + Model).Trim().Length > 0 ? (Hang + " " + Model).Trim() : "không đọc được tên");
            if (MayHang && (HangMain + ModelMain).Length > 0) sb.Append("\nMainboard: ").Append((HangMain + " " + ModelMain).Trim());
            if (!MayHang && (HangMay + ModelMay).Length > 0) sb.Append("\nHệ thống báo: ").Append((HangMay + " " + ModelMay).Trim());
            if (Cpu.Length > 0) sb.Append("\nCPU: ").Append(Cpu);
            if (Bios.Length > 0) sb.Append("\nBIOS: ").Append(Bios);
            sb.Append("\nThiết bị thiếu driver / báo lỗi: ").Append(ThieuDriver);
            return sb.ToString();
        }
    }

    /// <summary>1 gói driver (tệp .inf) trong kho offline khớp với thiết bị của máy.</summary>
    public class GoiDriver
    {
        public string Inf, Lop = "", PhienBan = "";
        public readonly List<string> ThietBi = new List<string>();
        public bool ChoThieu;   // khớp với thiết bị đang thiếu driver
    }

    /// <summary>Công cụ cập nhật driver chính hãng (chạy dòng lệnh, chỉ driver, không BIOS).</summary>
    public class CongCuHang
    {
        public string Ten, Exe, WingetId, ThamSo, Url;
        public int[] MaKhoiDongLai = new int[0];
        public int[] MaBinhThuong = { 0 };
    }

    /// <summary>Dò tìm và cài driver tự động: kho offline (lọc theo Hardware ID), Windows Update, công cụ hãng.</summary>
    static class DriverTuDong
    {
        /// <summary>Kết quả nhận diện gần nhất (dùng chung giữa các tab).</summary>
        public static ThongTinMay May;

        // ================= Nhận diện máy =================

        static readonly string[] GIA_TRI_RONG =
        {
            "TO BE FILLED BY O.E.M.", "TO BE FILLED BY OEM", "SYSTEM MANUFACTURER", "SYSTEM PRODUCT NAME", "SYSTEM VERSION",
            "DEFAULT STRING", "OEM", "O.E.M.", "NOT APPLICABLE", "NONE", "INVALID", "N/A", "STANDARD", "BASE BOARD PRODUCT NAME",
            "BASE BOARD MANUFACTURER", "TYPE1PRODUCTCONFIGID", "X.X", "UNKNOWN", "CHASSIS MANUFACTURER", "MANUFACTURER"
        };

        static string Sach(string s)
        {
            s = (s ?? "").Trim();
            string u = s.ToUpperInvariant();
            foreach (string g in GIA_TRI_RONG) if (u == g) return "";
            return u.StartsWith("TO BE FILLED") ? "" : s;
        }

        /// <summary>Tên hãng gọn: "ASUSTeK COMPUTER INC." → "ASUS", "Micro-Star International Co., Ltd." → "MSI"...</summary>
        public static string ChuanHang(string s)
        {
            string u = (s ?? "").ToUpperInvariant();
            if (u.Length == 0) return "";
            if (u.Contains("DELL")) return "Dell";
            if (u == "HP" || u.StartsWith("HP ") || u.Contains("HEWLETT")) return "HP";
            if (u.Contains("LENOVO")) return "Lenovo";
            if (u.Contains("ASUSTEK") || u.StartsWith("ASUS")) return "ASUS";
            if (u.Contains("MICRO-STAR") || u == "MSI" || u.StartsWith("MSI ")) return "MSI";
            if (u.Contains("GIGABYTE")) return "GIGABYTE";
            if (u.Contains("ASROCK")) return "ASRock";
            if (u.Contains("ACER")) return "Acer";
            if (u.Contains("BIOSTAR")) return "BIOSTAR";
            if (u.Contains("INTEL")) return "Intel";
            if (u.Contains("SAMSUNG")) return "Samsung";
            if (u.Contains("MICROSOFT")) return "Microsoft";
            if (u.Contains("TOSHIBA") || u.Contains("DYNABOOK")) return "Dynabook";
            if (u.Contains("HUAWEI")) return "Huawei";
            if (u.Contains("XIAOMI") || u.Contains("TIMI")) return "Xiaomi";
            if (u.Contains("FUJITSU")) return "Fujitsu";
            if (u.Contains("PANASONIC")) return "Panasonic";
            if (u.StartsWith("LG ")) return "LG";
            if (u.Contains("ELITEGROUP") || u.StartsWith("ECS")) return "ECS";
            if (u.Contains("SUPERMICRO") || u.Contains("SUPER MICRO")) return "Supermicro";
            if (u.Contains("COLORFUL")) return "Colorful";
            if (u.Contains("HUANANZHI")) return "Huananzhi";
            return s.Trim();
        }

        /// <summary>Hãng làm máy nguyên chiếc (driver theo model máy, có công cụ cập nhật riêng).</summary>
        static readonly string[] HANG_MAY =
        {
            "Dell", "HP", "Lenovo", "Acer", "Microsoft", "Samsung", "Dynabook", "Huawei", "Xiaomi", "Fujitsu", "Panasonic", "LG"
        };

        public static ThongTinMay NhanDien()
        {
            var m = new ThongTinMay();
            foreach (ManagementObject o in HeThong.Wmi("SELECT Manufacturer, Model, PCSystemType FROM Win32_ComputerSystem"))
            {
                m.HangMay = Sach(HeThong.S(o, "Manufacturer"));
                m.ModelMay = Sach(HeThong.S(o, "Model"));
                if (HeThong.L(o, "PCSystemType") == 2) m.LaLaptop = true;
            }
            string tenThanThien = "";
            foreach (ManagementObject o in HeThong.Wmi("SELECT Version FROM Win32_ComputerSystemProduct"))
                tenThanThien = Sach(HeThong.S(o, "Version"));
            foreach (ManagementObject o in HeThong.Wmi("SELECT Manufacturer, Product FROM Win32_BaseBoard"))
            {
                m.HangMain = Sach(HeThong.S(o, "Manufacturer"));
                m.ModelMain = Sach(HeThong.S(o, "Product"));
            }
            foreach (ManagementObject o in HeThong.Wmi("SELECT SMBIOSBIOSVersion FROM Win32_BIOS"))
                m.Bios = HeThong.S(o, "SMBIOSBIOSVersion");
            foreach (ManagementObject o in HeThong.Wmi("SELECT Name, Manufacturer FROM Win32_Processor"))
            {
                m.Cpu = HeThong.S(o, "Name");
                string h = HeThong.S(o, "Manufacturer").ToUpperInvariant();
                m.CpuIntel = h.Contains("INTEL");
                m.CpuAmd = h.Contains("AMD");
            }
            foreach (ManagementObject o in HeThong.Wmi("SELECT ChassisTypes FROM Win32_SystemEnclosure"))
            {
                var kieu = o["ChassisTypes"] as ushort[];
                if (kieu != null) foreach (ushort k in kieu) if (k == 8 || k == 9 || k == 10 || k == 14 || k == 30 || k == 31 || k == 32) m.LaLaptop = true;
            }
            foreach (ManagementObject o in HeThong.Wmi("SELECT ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
            {
                long ma = HeThong.L(o, "ConfigManagerErrorCode");
                if (ma != 22 && ma != 45) m.ThieuDriver++;
            }

            PhanLoai(m, tenThanThien);
            May = m;
            return m;
        }

        /// <summary>Máy hãng (driver theo model máy) hay main rời tự ráp (driver theo model main).</summary>
        public static void PhanLoai(ThongTinMay m, string tenThanThien)
        {
            m.HangMay = Sach(m.HangMay);
            m.ModelMay = Sach(m.ModelMay);
            m.HangMain = Sach(m.HangMain);
            m.ModelMain = Sach(m.ModelMain);
            tenThanThien = Sach(tenThanThien);
            string hangMay = ChuanHang(m.HangMay), hangMain = ChuanHang(m.HangMain);
            // Main rời MSI báo model máy dạng "MS-7D25" (mã main): coi là máy tự ráp
            bool maMainMsi = Regex.IsMatch(m.ModelMay, @"^MS-\d{4}", RegexOptions.IgnoreCase);
            m.MayHang = hangMay.Length > 0 && m.ModelMay.Length > 0 && !maMainMsi &&
                        (m.LaLaptop || Array.IndexOf(HANG_MAY, hangMay) >= 0 || (hangMay == "Intel" && m.ModelMay.ToUpperInvariant().Contains("NUC")));
            if (m.MayHang)
            {
                m.Hang = hangMay;
                // Lenovo: Model là mã máy (20W0...), tên dễ đọc (ThinkPad T14 Gen 2) nằm ở Version
                m.Model = hangMay == "Lenovo" && tenThanThien.Length > 0 ? tenThanThien : m.ModelMay;
            }
            else
            {
                m.Hang = hangMain.Length > 0 ? hangMain : hangMay;
                m.Model = m.ModelMain.Length > 0 ? m.ModelMain : m.ModelMay;
            }
        }

        // ================= Kho driver offline =================

        public static string ChuanTen(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in HeThong.KhongDau(s ?? "").ToUpperInvariant()) if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        static bool LaThuMucChung(string ten)
        {
            string n = ChuanTen(ten);
            return n == "CHUNG" || n == "COMMON" || n == "ALL" || n == "DUNGCHUNG" || n == "GENERIC";
        }

        static string[] ThuMucCon(string d)
        {
            try { return Directory.GetDirectories(d); }
            catch (Exception) { return new string[0]; }
        }

        static int Diem(string ten, string[] mau)
        {
            int tot = 0;
            foreach (string m in mau)
            {
                if (m.Length < 3 || ten.Length < 3) continue;
                if (ten == m) tot = Math.Max(tot, 100);
                else if (ten.Length >= 4 && m.Contains(ten)) tot = Math.Max(tot, 50 + Math.Min(ten.Length, 40));
                else if (m.Length >= 4 && ten.Contains(m)) tot = Math.Max(tot, 40 + Math.Min(m.Length, 40));
            }
            return tot;
        }

        /// <summary>
        /// Thư mục trong kho cần quét: thư mục khớp model (Hãng\Model hoặc Model) + thư mục dùng chung (_Chung).
        /// Không có thư mục khớp model thì quét cả kho (vẫn lọc theo Hardware ID nên không cài nhầm).
        /// </summary>
        public static List<string> ThuMucKhop(string kho, ThongTinMay m, out string moTa)
        {
            var kq = new List<string>();
            var mau = new List<string>();
            foreach (string s in new[] { m.Model, m.ModelMain, m.ModelMay }) { string n = ChuanTen(s); if (n.Length >= 3 && !mau.Contains(n)) mau.Add(n); }
            string hang = ChuanTen(m.Hang);
            string tot = null;
            int diemTot = 0;
            foreach (string d1 in ThuMucCon(kho))
            {
                string n1 = ChuanTen(Path.GetFileName(d1));
                if (LaThuMucChung(n1)) continue;
                int d = Diem(n1, mau.ToArray());
                if (d > diemTot) { diemTot = d; tot = d1; }
                bool laHang = hang.Length >= 2 && (n1 == hang || n1.StartsWith(hang) || ChuanTen(ChuanHang(Path.GetFileName(d1))) == hang);
                foreach (string d2 in ThuMucCon(d1))
                {
                    int dd = Diem(ChuanTen(Path.GetFileName(d2)), mau.ToArray());
                    if (dd > 0 && laHang) dd += 10;
                    if (dd > diemTot) { diemTot = dd; tot = d2; }
                }
            }
            if (tot != null) kq.Add(tot);
            foreach (string d1 in ThuMucCon(kho)) if (LaThuMucChung(Path.GetFileName(d1))) kq.Add(d1);
            if (tot == null)
            {
                kq.Clear();
                kq.Add(kho);
                moTa = "Kho chưa có thư mục cho " + (m.Hang + " " + m.Model).Trim() + " — quét cả kho, chỉ lấy driver khớp Hardware ID của máy này.";
            }
            else
            {
                moTa = "Thư mục khớp với máy: " + tot.Substring(kho.TrimEnd('\\').Length).TrimStart('\\') +
                       (kq.Count > 1 ? " + thư mục dùng chung" : "");
            }
            return kq;
        }

        /// <summary>1 thiết bị trong máy (để so Hardware ID với tệp .inf).</summary>
        public class TB
        {
            public string Ten;
            public bool Thieu;
        }

        /// <summary>Hardware ID / Compatible ID đủ cụ thể (có mã hãng / mã thiết bị) để so với tệp .inf.</summary>
        static bool CuThe(string id)
        {
            return id.Contains("VEN_") || id.Contains("VID_") || id.Contains("DEV_") || id.StartsWith("ACPI\\") ||
                   id.StartsWith("USBPRINT\\") || id.StartsWith("WSDPRINT\\") || id.StartsWith("LPTENUM\\") || id.StartsWith("DOT4PRT\\");
        }

        /// <summary>Bảng mã thiết bị của máy: Hardware ID → thiết bị.</summary>
        public static Dictionary<string, List<TB>> MaThietBi(bool chiThieu)
        {
            var bang = new Dictionary<string, List<TB>>(StringComparer.OrdinalIgnoreCase);
            foreach (ManagementObject o in HeThong.Wmi("SELECT Name, DeviceID, HardwareID, CompatibleID, ConfigManagerErrorCode FROM Win32_PnPEntity"))
            {
                long ma = HeThong.L(o, "ConfigManagerErrorCode");
                bool thieu = ma != 0 && ma != 22 && ma != 45;
                if (chiThieu && !thieu) continue;
                string ten = HeThong.S(o, "Name");
                var tb = new TB { Ten = ten.Length > 0 ? ten : HeThong.S(o, "DeviceID"), Thieu = thieu };
                foreach (string truong in new[] { "HardwareID", "CompatibleID" })
                {
                    var ds = o[truong] as string[];
                    if (ds == null) continue;
                    foreach (string id in ds)
                    {
                        string u = id.ToUpperInvariant();
                        if (!CuThe(u)) continue;
                        List<TB> l;
                        if (!bang.TryGetValue(u, out l)) bang[u] = l = new List<TB>();
                        if (!l.Contains(tb)) l.Add(tb);
                    }
                }
            }
            return bang;
        }

        static readonly Regex MA_INF = new Regex(
            @"(?<![A-Za-z0-9_\\])(?:PCI|USB|HDAUDIO|ACPI|HID|INTELAUDIO|DISPLAY|BTH|BTHENUM|BTHLEDEVICE|SD|SWD|SCSI|SDIO|NVME|UEFI|MEI|IDE|UMB|USBPRINT|WSDPRINT|LPTENUM|DOT4PRT)\\[A-Za-z0-9_&\-\.]+",
            RegexOptions.IgnoreCase);
        static readonly Regex DRIVER_VER = new Regex(@"^\s*DriverVer\s*=\s*([^;\r\n]+)", RegexOptions.IgnoreCase | RegexOptions.Multiline);
        static readonly Regex LOP = new Regex(@"^\s*Class\s*=\s*""?([A-Za-z0-9_]+)", RegexOptions.IgnoreCase | RegexOptions.Multiline);

        public static bool BoQuaTheoKienTruc(string duongDan)
        {
            if (!Environment.Is64BitOperatingSystem) return false;
            foreach (string phan in duongDan.ToUpperInvariant().Split('\\', '/'))
                if (phan == "X86" || phan == "32BIT" || phan == "WIN32" || phan == "I386" || phan == "32") return true;
            return false;
        }

        public static void TimInf(string thuMuc, List<string> kq, int sau)
        {
            if (sau > 12 || kq.Count > 50000) return;
            try
            {
                foreach (string f in Directory.GetFiles(thuMuc))
                    if (f.EndsWith(".inf", StringComparison.OrdinalIgnoreCase)) kq.Add(f);   // cả .INF viết hoa
                foreach (string d in Directory.GetDirectories(thuMuc))
                {
                    try { if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue; }
                    catch (Exception) { continue; }
                    TimInf(d, kq, sau + 1);
                }
            }
            catch (Exception) { }
        }

        /// <summary>Quét các thư mục, trả về tệp .inf khớp Hardware ID của thiết bị trong máy.</summary>
        public static List<GoiDriver> QuetKho(NhatKy log, IList<string> thuMuc, bool chiThieu)
        {
            return QuetKho(log, thuMuc, MaThietBi(chiThieu));
        }

        public static List<GoiDriver> QuetKho(NhatKy log, IList<string> thuMuc, Dictionary<string, List<TB>> bang)
        {
            var tep = new List<string>();
            foreach (string d in thuMuc) TimInf(d, tep, 0);
            log.Ghi("Kho: " + tep.Count + " tệp .inf, so với " + bang.Count + " mã thiết bị của máy...");
            var kq = new List<GoiDriver>();
            var daCo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string f in tep)
            {
                if (!daCo.Add(Path.GetFullPath(f)) || BoQuaTheoKienTruc(f)) continue;
                string noiDung;
                try
                {
                    if (new FileInfo(f).Length > 16L * 1048576) continue;
                    using (var r = new StreamReader(f, Encoding.Default, true)) noiDung = r.ReadToEnd();
                }
                catch (Exception)
                {
                    continue;
                }
                GoiDriver g = null;
                foreach (Match mt in MA_INF.Matches(noiDung))
                {
                    List<TB> ds;
                    if (!bang.TryGetValue(mt.Value.ToUpperInvariant(), out ds)) continue;
                    if (g == null) g = new GoiDriver { Inf = f };
                    foreach (TB t in ds)
                    {
                        if (!g.ThietBi.Contains(t.Ten)) g.ThietBi.Add(t.Ten);
                        if (t.Thieu) g.ChoThieu = true;
                    }
                }
                if (g == null) continue;
                Match v = DRIVER_VER.Match(noiDung);
                if (v.Success) g.PhienBan = v.Groups[1].Value.Trim().Replace(" ", "");
                Match l = LOP.Match(noiDung);
                if (l.Success) g.Lop = l.Groups[1].Value;
                kq.Add(g);
            }
            kq.Sort((a, b) => a.ChoThieu != b.ChoThieu ? (a.ChoThieu ? -1 : 1) : string.Compare(a.Lop, b.Lop, StringComparison.OrdinalIgnoreCase));
            log.Ghi("Tìm thấy " + kq.Count + " gói driver khớp với thiết bị trong máy.");
            return kq;
        }

        /// <summary>Cài từng gói bằng pnputil; Windows tự chọn bản tốt nhất cho mỗi thiết bị. Trả true nếu cần khởi động lại.</summary>
        public static bool CaiGoi(NhatKy log, IList<GoiDriver> goi)
        {
            bool khoiDongLai = false;
            int duoc = 0, loi = 0;
            for (int i = 0; i < goi.Count; i++)
            {
                log.Ghi("(" + (i + 1) + "/" + goi.Count + ") " + goi[i].Inf);
                int ma = HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/add-driver " + HeThong.Nhay(goi[i].Inf) + " /install", null, false);
                if (ma == 0 || ma == 3010) duoc++;
                else loi++;
                if (ma == 3010) khoiDongLai = true;
            }
            log.Ghi("pnputil: " + duoc + " gói cài / cập nhật được" + (loi > 0 ? ", " + loi + " gói không áp dụng được cho máy này (đã có bản tốt hơn hoặc không hợp)" : "") + ".");
            return khoiDongLai;
        }

        // ================= Windows Update =================

        /// <summary>
        /// Tìm (và cài) driver trên Windows Update qua Windows Update Agent API. idChon: null = tất cả.
        /// Dòng dữ liệu trả về (qua "@@"): UPD|id|tên|lớp|hardwareId|ngày|MB. Mã thoát 3010 = cần khởi động lại.
        /// </summary>
        public static int WindowsUpdate(NhatKy log, bool cai, ICollection<string> idChon, List<string> duLieu)
        {
            var sb = new StringBuilder();
            sb.Append("$cai = ").Append(cai ? "$true" : "$false").Append("\r\n");
            sb.Append("$chon = @(");
            if (idChon != null)
            {
                bool dau = true;
                foreach (string id in idChon) { sb.Append(dau ? "" : ",").Append(HeThong.Ps(id)); dau = false; }
            }
            sb.Append(")\r\n$tatCa = ").Append(idChon == null ? "$true" : "$false").Append("\r\n");
            sb.Append(SCRIPT_WU);
            return HeThong.ChayPS(log, sb.ToString(), duLieu ?? new List<string>());
        }

        const string SCRIPT_WU = @"
$ErrorActionPreference = 'Stop'
$ma = 0
$wu = Get-Service wuauserv
$kieuCu = [string]$wu.StartType
if ($kieuCu -eq 'Disabled') {
  Write-Output 'Dịch vụ Windows Update đang bị tắt — bật tạm để tìm driver, xong sẽ tắt lại.'
  Set-Service wuauserv -StartupType Manual
}
try {
  foreach ($d in 'bits','wuauserv') { if ((Get-Service $d).Status -ne 'Running') { Start-Service $d } }
  $s = New-Object -ComObject Microsoft.Update.Session
  $s.ClientApplicationID = 'IT Toolkit'
  $tim = $s.CreateUpdateSearcher()
  $tim.ServerSelection = 2
  $tim.Online = $true
  Write-Output 'Đang tìm driver trên Windows Update (thường 1–5 phút)...'
  $r = $tim.Search(""IsInstalled=0 and Type='Driver' and IsHidden=0"")
  $ds = @()
  foreach ($u in $r.Updates) {
    $id = $u.Identity.UpdateID
    $ngay = ''
    try { $ngay = ([datetime]$u.DriverVerDate).ToString('dd/MM/yyyy') } catch {}
    $mb = [math]::Round($u.MaxDownloadSize / 1MB, 1)
    Write-Output ('@@UPD|' + $id + '|' + ($u.Title -replace '\|', '/') + '|' + $u.DriverClass + '|' + $u.DriverHardwareID + '|' + $ngay + '|' + $mb)
    if ($tatCa -or $chon -contains $id) { $ds += $u }
  }
  Write-Output ('Windows Update có ' + $r.Updates.Count + ' driver cho máy này.')
  if ($cai -and $ds.Count -eq 0) { Write-Output 'Không có driver nào cần cài.' }
  if ($cai -and $ds.Count -gt 0) {
    $tai = New-Object -ComObject Microsoft.Update.UpdateColl
    foreach ($u in $ds) {
      if (-not $u.EulaAccepted) { $u.AcceptEula() }
      Write-Output ('  - ' + $u.Title)
      [void]$tai.Add($u)
    }
    Write-Output ('Đang tải ' + $tai.Count + ' driver...')
    $dl = $s.CreateUpdateDownloader()
    $dl.Updates = $tai
    [void]$dl.Download()
    $cai2 = New-Object -ComObject Microsoft.Update.UpdateColl
    foreach ($u in $ds) { if ($u.IsDownloaded) { [void]$cai2.Add($u) } else { Write-Output ('Không tải được: ' + $u.Title) } }
    if ($cai2.Count -eq 0) {
      Write-Output 'Không tải được driver nào.'
      $ma = 1
    } else {
      Write-Output ('Đang cài ' + $cai2.Count + ' driver...')
      $ins = $s.CreateUpdateInstaller()
      $ins.Updates = $cai2
      $kq = $ins.Install()
      for ($i = 0; $i -lt $cai2.Count; $i++) {
        $m = $kq.GetUpdateResult($i).ResultCode
        $t = switch ($m) { 2 { 'Xong' } 3 { 'Xong (có cảnh báo)' } 4 { 'LỖI' } 5 { 'Bị hủy' } default { 'Mã ' + $m } }
        if ($m -eq 4 -or $m -eq 5) { $ma = 1 }
        Write-Output ('  ' + $t + ': ' + $cai2.Item($i).Title)
      }
      if ($kq.RebootRequired) { Write-Output 'Cần khởi động lại máy để hoàn tất.'; $ma = 3010 }
    }
  }
} catch {
  Write-Output ('Lỗi Windows Update: ' + $_.Exception.Message)
  $ma = 1
} finally {
  if ($kieuCu -eq 'Disabled') {
    Set-Service wuauserv -StartupType Disabled -ErrorAction SilentlyContinue
    Write-Output 'Đã tắt lại dịch vụ Windows Update như trước.'
  }
}
exit $ma";

        // ================= Công cụ chính hãng =================

        static string ThuMucApp { get { return Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath); } }

        static string Tim(params string[] ds)
        {
            foreach (string f in ds) if (File.Exists(f)) return f;
            return null;
        }

        public static CongCuHang CongCuCho(ThongTinMay m)
        {
            if (m == null || !m.MayHang) return null;
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string nk = Path.Combine(HeThong.ThuMucDuLieu, "NhatKy");
            switch (m.Hang)
            {
                case "Dell":
                    return new CongCuHang
                    {
                        Ten = "Dell Command | Update",
                        Exe = Tim(Path.Combine(pf, @"Dell\CommandUpdate\dcu-cli.exe"), Path.Combine(pf86, @"Dell\CommandUpdate\dcu-cli.exe")),
                        WingetId = "Dell.CommandUpdate",
                        ThamSo = "/applyUpdates -updateType=driver -reboot=disable -outputLog=" + HeThong.Nhay(Path.Combine(nk, "Dell_dcu.log")),
                        Url = "https://www.dell.com/support/home",
                        MaBinhThuong = new[] { 0, 1, 5, 500 },
                        MaKhoiDongLai = new[] { 1, 5 }
                    };
                case "Lenovo":
                    return new CongCuHang
                    {
                        Ten = "Lenovo System Update",
                        Exe = Tim(Path.Combine(pf86, @"Lenovo\System Update\tvsu.exe"), Path.Combine(pf, @"Lenovo\System Update\tvsu.exe")),
                        WingetId = "Lenovo.SystemUpdate",
                        ThamSo = "/CM -search A -action INSTALL -packagetypes 2 -includerebootpackages 1,3,4 -noicon -noreboot -nolicense",
                        Url = "https://support.lenovo.com/solutions/ht037099"
                    };
                case "HP":
                    string hpia = Path.Combine(HeThong.ThuMucDuLieu, "HPIA");
                    return new CongCuHang
                    {
                        Ten = "HP Image Assistant",
                        Exe = Tim(Path.Combine(ThuMucApp, @"Tools\HPIA\HPImageAssistant.exe"), @"C:\SWSetup\HPIA\HPImageAssistant.exe",
                                  Path.Combine(pf, @"HP\HPIA\HPImageAssistant.exe")),
                        ThamSo = "/Operation:Analyze /Action:Install /Selection:All /Category:Drivers /Silent /ReportFolder:" + HeThong.Nhay(Path.Combine(hpia, "BaoCao")) +
                                 " /SoftpaqDownloadFolder:" + HeThong.Nhay(Path.Combine(hpia, "Softpaq")),
                        Url = "https://ftp.ext.hp.com/pub/caps-softpaq/cmit/HPIA.html",
                        MaBinhThuong = new[] { 0, 256, 257, 3010 },
                        MaKhoiDongLai = new[] { 3010 }
                    };
            }
            return null;
        }

        static string WingetExe
        {
            get
            {
                string p = Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe");
                return File.Exists(p) ? p : "winget.exe";
            }
        }

        /// <summary>Chạy công cụ hãng (cài qua winget nếu chưa có và được phép). Trả true nếu cần khởi động lại.</summary>
        public static bool ChayCongCu(NhatKy log, CongCuHang cc, bool tuCai)
        {
            if (cc.Exe == null && tuCai && cc.WingetId != null)
            {
                log.Ghi("Chưa có " + cc.Ten + " — cài qua winget...");
                HeThong.Chay(log, WingetExe, "install --id " + cc.WingetId + " -e --silent --accept-package-agreements --accept-source-agreements", Encoding.UTF8, true);
                cc = CongCuCho(May) ?? cc;
            }
            if (cc.Exe == null)
            {
                log.Canh("Chưa có " + cc.Ten + " trên máy. Tải tại: " + cc.Url + (cc.Ten.StartsWith("HP") ? " (giải nén vào Tools\\HPIA cạnh ITToolkit.exe)" : ""));
                return false;
            }
            Directory.CreateDirectory(Path.Combine(HeThong.ThuMucDuLieu, "NhatKy"));
            log.Ghi("Chạy " + cc.Ten + " (chỉ driver, không cập nhật BIOS) — có thể mất 10–30 phút...");
            int ma = HeThong.Chay(log, cc.Exe, cc.ThamSo);
            if (Array.IndexOf(cc.MaBinhThuong, ma) < 0) log.Canh(cc.Ten + " kết thúc với mã " + ma + " (xem nhật ký của công cụ).");
            else log.Tot(cc.Ten + " xong (mã " + ma + ").");
            return Array.IndexOf(cc.MaKhoiDongLai, ma) >= 0;
        }

        // ================= Trang hãng =================

        static string Mien(string hang)
        {
            switch (hang)
            {
                case "Dell": return "dell.com";
                case "HP": return "hp.com";
                case "Lenovo": return "lenovo.com";
                case "ASUS": return "asus.com";
                case "MSI": return "msi.com";
                case "GIGABYTE": return "gigabyte.com";
                case "ASRock": return "asrock.com";
                case "Acer": return "acer.com";
                case "BIOSTAR": return "biostar.com.tw";
                case "Intel": return "intel.com";
                case "Samsung": return "samsung.com";
                case "Microsoft": return "microsoft.com";
                case "Dynabook": return "dynabook.com";
                default: return null;
            }
        }

        /// <summary>Tìm trang tải driver đúng model trên trang chủ của hãng.</summary>
        public static string UrlTrangDriver(ThongTinMay m)
        {
            string mien = Mien(m.Hang);
            return "https://www.google.com/search?q=" + Uri.EscapeDataString((m.Hang + " " + m.Model).Trim() + " driver download" + (mien != null ? " site:" + mien : ""));
        }

        // ================= Chạy tự động =================

        public class KeHoach
        {
            public bool DiemKhoiPhuc, Kho, WindowsUpdate, CongCuHang, TuCaiCongCu;
            public string ThuMucKho;
        }

        static int DemThieu()
        {
            int n = 0;
            foreach (ManagementObject o in HeThong.Wmi("SELECT ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
            {
                long ma = HeThong.L(o, "ConfigManagerErrorCode");
                if (ma != 22 && ma != 45) n++;
            }
            return n;
        }

        /// <summary>Chạy lần lượt các nguồn driver theo kế hoạch. Trả true nếu cần khởi động lại.</summary>
        public static bool ChayTuDong(NhatKy log, KeHoach k)
        {
            ThongTinMay m = NhanDien();
            log.Ghi(m.MoTa().Replace("\n", " · "));
            int truoc = m.ThieuDriver;
            bool khoiDongLai = false;
            var buoc = new List<string>();
            if (k.DiemKhoiPhuc) buoc.Add("diem");
            if (k.Kho) buoc.Add("kho");
            if (k.WindowsUpdate) buoc.Add("wu");
            if (k.CongCuHang && CongCuCho(m) != null) buoc.Add("hang");
            int so = 0;
            foreach (string b in buoc)
            {
                so++;
                try
                {
                    switch (b)
                    {
                        case "diem":
                            log.TieuDe("Bước " + so + "/" + buoc.Count + ": Tạo điểm khôi phục");
                            if (!TrangSaoLuu.TaoDiemKhoiPhuc(log)) log.Canh("Không tạo được điểm khôi phục — vẫn tiếp tục.");
                            break;
                        case "kho":
                            log.TieuDe("Bước " + so + "/" + buoc.Count + ": Kho driver offline " + k.ThuMucKho);
                            if (string.IsNullOrEmpty(k.ThuMucKho) || !Directory.Exists(k.ThuMucKho)) { log.Canh("Không thấy thư mục kho — bỏ qua."); break; }
                            string moTa;
                            List<string> thuMuc = ThuMucKhop(k.ThuMucKho, m, out moTa);
                            log.Ghi(moTa);
                            List<GoiDriver> goi = QuetKho(log, thuMuc, false);
                            if (goi.Count > 0 && CaiGoi(log, goi)) khoiDongLai = true;
                            break;
                        case "wu":
                            log.TieuDe("Bước " + so + "/" + buoc.Count + ": Windows Update");
                            if (WindowsUpdate(log, true, null, null) == 3010) khoiDongLai = true;
                            break;
                        case "hang":
                            CongCuHang cc = CongCuCho(m);
                            log.TieuDe("Bước " + so + "/" + buoc.Count + ": " + cc.Ten);
                            if (ChayCongCu(log, cc, k.TuCaiCongCu)) khoiDongLai = true;
                            break;
                    }
                }
                catch (Exception ex)
                {
                    log.Loi(HeThong.ThongDiep(ex) + " — chuyển sang bước sau.");
                }
            }
            log.TieuDe("Quét lại phần cứng");
            HeThong.Chay(log, HeThong.Exe("pnputil.exe"), "/scan-devices");
            int sau = DemThieu();
            if (sau == 0) log.Tot("Máy không còn thiết bị nào thiếu driver (trước đó: " + truoc + ").");
            else log.Canh("Còn " + sau + " thiết bị thiếu driver / báo lỗi (trước đó: " + truoc + "). Xem tab Thiết bị - Sao lưu để tìm theo Hardware ID.");
            return khoiDongLai;
        }
    }
}
