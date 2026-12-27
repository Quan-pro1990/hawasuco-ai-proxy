using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace TaiNhanh
{
    public enum TrangThai { Cho, DangTai, TamDung, Xong, Loi }

    /// <summary>Một đoạn byte của tệp. Cuoi = KhongRo khi máy chủ không cho biết dung lượng.</summary>
    public class DoanTai
    {
        public const long KhongRo = -2;
        public long Dau { get; set; }
        public long Cuoi { get; set; }
        public long ViTri { get; set; }
        [ScriptIgnore] public bool DangDung;
        /// <summary>Byte cuối mà phản hồi đang mở còn cung cấp được (để nhận lại đoạn đã chẻ).</summary>
        [ScriptIgnore] public long GioiHan;
        [ScriptIgnore] public bool BiNhan;
        [ScriptIgnore] public bool Het { get { return Cuoi != KhongRo && ViTri > Cuoi; } }
    }

    public class MucTai
    {
        public string Id { get; set; }
        public string Url { get; set; }
        public string Referrer { get; set; }
        public string UserAgent { get; set; }
        public string CookieMaHoa { get; set; }
        public string TenTep { get; set; }
        public bool TenCoDinh { get; set; }
        public string ThuMuc { get; set; }
        /// <summary>Người dùng tự chọn thư mục: không tự chuyển theo loại tệp nữa.</summary>
        public bool ThuMucCoDinh { get; set; }
        public string TepTam { get; set; }
        public string Mime { get; set; }
        public long TongCong { get; set; }
        public string ETag { get; set; }
        public string SuaCuoi { get; set; }
        public bool TiepDuoc { get; set; }
        public TrangThai TrangThai { get; set; }
        /// <summary>Video phát theo luồng HLS (.m3u8): tải từng phần rồi ghép lại.</summary>
        public bool LaHls { get; set; }
        public int PhanXong { get; set; }
        public int TongPhan { get; set; }
        public string Loi { get; set; }
        public DateTime NgayThem { get; set; }
        public List<DoanTai> Doan { get; set; }

        [ScriptIgnore] public readonly object Khoa = new object();
        [ScriptIgnore] public TrinhTai Trinh;
        [ScriptIgnore] public double TocDo;
        [ScriptIgnore] public long LanDoTruoc;

        public MucTai()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            TongCong = -1;
            NgayThem = DateTime.UtcNow;
            Doan = new List<DoanTai>();
        }

        [ScriptIgnore]
        public string Cookie
        {
            get { return BaoMat.GiaiMa(CookieMaHoa); }
            set { CookieMaHoa = BaoMat.MaHoa(value); }
        }

        [ScriptIgnore]
        public long DaTai
        {
            get
            {
                if (TrangThai == TrangThai.Xong) return Math.Max(0, TongCong);
                lock (Khoa) return Doan.Sum(d => d.ViTri - d.Dau);
            }
        }

        /// <summary>0..1, hoặc -1 khi chưa biết tổng dung lượng.</summary>
        [ScriptIgnore]
        public double TiLe
        {
            get
            {
                if (TrangThai == TrangThai.Xong) return 1;
                if (LaHls) return TongPhan > 0 ? (double)PhanXong / TongPhan : -1;
                return TongCong > 0 ? (double)DaTai / TongCong : -1;
            }
        }

        [ScriptIgnore]
        public string DuongDan { get { return Path.Combine(ThuMuc ?? "", TenTep ?? ""); } }
    }

    public class CaiDat
    {
        public string ThuMucGoc { get; set; }
        public bool PhanLoaiThuMuc { get; set; }
        public int SoKetNoi { get; set; }
        public int SoTaiDongThoi { get; set; }
        public int GioiHanKBs { get; set; }
        public bool BatTrinhDuyet { get; set; }
        public string DuoiBat { get; set; }
        public int ToiThieuKB { get; set; }
        public string TrangLoaiTru { get; set; }
        public bool HoiTruoc { get; set; }
        public bool TheoDoiClipboard { get; set; }
        public bool ThongBaoXong { get; set; }

        public CaiDat()
        {
            ThuMucGoc = HeThong.ThuMucTaiXuong();
            PhanLoaiThuMuc = true;
            SoKetNoi = 8;
            SoTaiDongThoi = 3;
            BatTrinhDuyet = true;
            DuoiBat = "7z aac apk avi bin bz2 cab csv deb dmg doc docx epub exe flac flv gz img iso jar m4a m4v mkv mov mp3 mp4 mpeg mpg msi msix ogg pdf ppt pptx rar rpm tar tgz ts txz wav webm wma wmv xls xlsx xz zip zst";
            TrangLoaiTru = "";
            HoiTruoc = true;
            ThongBaoXong = true;
        }

        public void ChuanHoa()
        {
            SoKetNoi = Math.Max(1, Math.Min(32, SoKetNoi));
            SoTaiDongThoi = Math.Max(1, Math.Min(20, SoTaiDongThoi));
            GioiHanKBs = Math.Max(0, GioiHanKBs);
            ToiThieuKB = Math.Max(0, ToiThieuKB);
            if (string.IsNullOrWhiteSpace(ThuMucGoc)) ThuMucGoc = HeThong.ThuMucTaiXuong();
        }

        public string ThuMucCho(string tenTep)
        {
            return PhanLoaiThuMuc ? Path.Combine(ThuMucGoc, LoaiTep.ThuMuc(tenTep)) : ThuMucGoc;
        }
    }

    /// <summary>Cookie đăng nhập được mã hoá bằng DPAPI: chỉ tài khoản Windows này đọc được.</summary>
    static class BaoMat
    {
        public static string MaHoa(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            try { return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser)); }
            catch (CryptographicException) { return null; }
        }

        public static string GiaiMa(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser)); }
            catch (Exception) { return null; }
        }
    }

    static class LoaiTep
    {
        public static readonly string[] Ten = { "Video", "Âm thanh", "Hình ảnh", "Tài liệu", "Phần mềm", "Tệp nén", "Khác" };
        static readonly string[] thuMuc = { "Video", "Am thanh", "Hinh anh", "Tai lieu", "Phan mem", "Tep nen", "Khac" };
        static readonly string[] duoi = {
            " avi flv m4v mkv mov mp4 mpeg mpg ts webm wmv 3gp ",
            " aac flac m4a mp3 ogg opus wav wma ",
            " bmp gif jpeg jpg png svg webp tif tiff ico ",
            " csv doc docx epub odt ods pdf ppt pptx rtf txt xls xlsx ",
            " apk appx bat cmd deb dmg exe jar msi msix rpm ",
            " 7z bz2 cab gz iso img rar tar tgz txz xz zip zst " };

        public static int ChiSo(string tenTep)
        {
            string d = Duoi(tenTep);
            if (d != "")
                for (int i = 0; i < duoi.Length; i++)
                    if (duoi[i].Contains(" " + d + " ")) return i;
            return duoi.Length;
        }

        public static string ThuMuc(string tenTep) { return thuMuc[ChiSo(tenTep)]; }

        public static string Duoi(string tenTep)
        {
            int i = (tenTep ?? "").LastIndexOf('.');
            return i < 0 ? "" : tenTep.Substring(i + 1).ToLowerInvariant();
        }
    }

    static class Kho
    {
        static string thuMuc;
        public static string ThuMuc
        {
            get
            {
                if (thuMuc == null)
                {
                    thuMuc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "TaiNhanh");
                    Directory.CreateDirectory(thuMuc);
                }
                return thuMuc;
            }
        }

        public static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024 }; }

        static T Doc<T>(string ten) where T : class, new()
        {
            foreach (string t in new[] { ten, ten + ".bak" })
            {
                string p = Path.Combine(ThuMuc, t);
                try
                {
                    if (!File.Exists(p)) continue;
                    T kq = Json().Deserialize<T>(File.ReadAllText(p, Encoding.UTF8));
                    if (kq != null) return kq;
                }
                catch (Exception) { /* tệp hỏng: thử bản dự phòng */ }
            }
            return new T();
        }

        static void Ghi(string ten, object o)
        {
            string p = Path.Combine(ThuMuc, ten);
            File.WriteAllText(p + ".tmp", Json().Serialize(o), new UTF8Encoding(false));
            if (File.Exists(p)) File.Replace(p + ".tmp", p, p + ".bak");
            else File.Move(p + ".tmp", p);
        }

        public static CaiDat DocCaiDat() { CaiDat c = Doc<CaiDat>("caidat.json"); c.ChuanHoa(); return c; }
        public static void GhiCaiDat(CaiDat c) { Ghi("caidat.json", c); }

        public static List<MucTai> DocDanhSach()
        {
            List<MucTai> ds = Doc<List<MucTai>>("danhsach.json");
            ds.RemoveAll(m => m == null || string.IsNullOrEmpty(m.Url));
            foreach (MucTai m in ds)
            {
                if (m.Doan == null) m.Doan = new List<DoanTai>();
                if (m.TrangThai == TrangThai.DangTai) m.TrangThai = TrangThai.TamDung;
            }
            return ds;
        }

        public static void GhiDanhSach(List<MucTai> ds)
        {
            // Chụp lại từng mục trong khoá để danh sách đoạn không đổi giữa lúc ghi.
            JavaScriptSerializer js = Json();
            var phan = new List<string>();
            foreach (MucTai m in ds) lock (m.Khoa) phan.Add(js.Serialize(m));
            string p = Path.Combine(ThuMuc, "danhsach.json");
            File.WriteAllText(p + ".tmp", "[" + string.Join(",\n", phan) + "]", new UTF8Encoding(false));
            if (File.Exists(p)) File.Replace(p + ".tmp", p, p + ".bak");
            else File.Move(p + ".tmp", p);
        }
    }

    static class HeThong
    {
        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint co, IntPtr token, out IntPtr p);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string ten, uint quyen, uint chiaSe, IntPtr sa, uint tao, uint co, IntPtr mau);

        public static bool LaWindows { get { return Environment.OSVersion.Platform == PlatformID.Win32NT; } }

        public static string ThuMucTaiXuong()
        {
            if (LaWindows)
            {
                try
                {
                    IntPtr p;
                    if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out p) == 0)
                    {
                        string s = Marshal.PtrToStringUni(p);
                        Marshal.FreeCoTaskMem(p);
                        if (!string.IsNullOrEmpty(s)) return s;
                    }
                }
                catch (Exception) { }
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }

        /// <summary>Đánh dấu "tải từ Internet" như trình duyệt, để Windows SmartScreen/Office vẫn bảo vệ người dùng.</summary>
        public static void DanhDauTuInternet(string tep)
        {
            if (!LaWindows) return;
            try
            {
                using (var h = CreateFile(tep + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2, 0x80, IntPtr.Zero))
                {
                    if (h.IsInvalid) return; // ổ FAT/exFAT không hỗ trợ
                    using (var fs = new FileStream(h, FileAccess.Write))
                    {
                        byte[] b = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n");
                        fs.Write(b, 0, b.Length);
                    }
                }
            }
            catch (IOException) { }
        }
    }

    static class DinhDang
    {
        public static string DungLuong(double b)
        {
            if (b < 0) return "?";
            string[] dv = { "B", "KB", "MB", "GB", "TB" };
            int i = 0;
            while (b >= 1024 && i < dv.Length - 1) { b /= 1024; i++; }
            return b.ToString(i == 0 ? "0" : b >= 100 ? "0" : "0.0") + " " + dv[i];
        }

        public static string ThoiGian(double giay)
        {
            if (double.IsNaN(giay) || giay < 0 || giay > 360000) return "";
            TimeSpan t = TimeSpan.FromSeconds(Math.Ceiling(giay));
            if (t.TotalHours >= 1) return (int)t.TotalHours + " giờ " + t.Minutes + " phút";
            if (t.TotalMinutes >= 1) return t.Minutes + " phút " + t.Seconds + " giây";
            return t.Seconds + " giây";
        }
    }
}
