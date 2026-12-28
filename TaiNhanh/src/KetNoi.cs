using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace TaiNhanh
{
    /// <summary>
    /// Kênh nội bộ giữa các tiến trình TaiNhanh. Chỉ nghe ở 127.0.0.1 và đòi mã bí mật nằm trong hồ sơ người dùng,
    /// nên trang web hay tài khoản khác không ra lệnh được.
    /// </summary>
    class KenhNoiBo
    {
        static string Tep { get { return Path.Combine(Kho.ThuMuc, "kenh.txt"); } }
        readonly string ma;
        readonly Func<string, string> xuLy;

        public KenhNoiBo(Func<string, string> xuLyTin)
        {
            xuLy = xuLyTin;
            byte[] b = new byte[32];
            using (var r = new RNGCryptoServiceProvider()) r.GetBytes(b);
            ma = Convert.ToBase64String(b);
            var nghe = new TcpListener(IPAddress.Loopback, 0);
            nghe.Start();
            File.WriteAllText(Tep, ((IPEndPoint)nghe.LocalEndpoint).Port + "\n" + ma);
            new Thread(() =>
            {
                while (true)
                {
                    try { TcpClient c = nghe.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(o => PhucVu(c)); }
                    catch (SocketException) { Thread.Sleep(200); }
                }
            }) { IsBackground = true, Name = "kenh" }.Start();
        }

        void PhucVu(TcpClient c)
        {
            try
            {
                using (c)
                {
                    c.ReceiveTimeout = c.SendTimeout = 5000;
                    using (var s = c.GetStream())
                    {
                        // Kiểm tra mã trước khi đọc nội dung: kẻ lạ không bắt ta nhận dữ liệu lớn được.
                        byte[] m = DocDu(s, ma.Length);
                        int khac = 0;
                        for (int i = 0; i < ma.Length; i++) khac |= m[i] ^ ma[i];
                        if (khac != 0) return;
                        string tin = Encoding.UTF8.GetString(TinTrinhDuyet.Doc(s));
                        TinTrinhDuyet.Ghi(s, Encoding.UTF8.GetBytes(xuLy(tin)));
                    }
                }
            }
            catch (IOException) { }
            catch (SocketException) { }
        }

        internal static byte[] DocDu(Stream s, int n)
        {
            byte[] b = new byte[n];
            for (int i = 0; i < n; )
            {
                int k = s.Read(b, i, n - i);
                if (k <= 0) throw new EndOfStreamException();
                i += k;
            }
            return b;
        }

        /// <summary>Gửi tin tới phần mềm đang chạy; null nếu chưa chạy.</summary>
        public static string Gui(string tin)
        {
            try
            {
                string[] d = File.ReadAllText(Tep).Split('\n');
                using (var c = new TcpClient())
                {
                    c.ReceiveTimeout = c.SendTimeout = 8000;
                    c.Connect(IPAddress.Loopback, int.Parse(d[0]));
                    using (var s = c.GetStream())
                    {
                        byte[] m = Encoding.ASCII.GetBytes(d[1]);
                        s.Write(m, 0, m.Length);
                        TinTrinhDuyet.Ghi(s, Encoding.UTF8.GetBytes(tin));
                        return Encoding.UTF8.GetString(TinTrinhDuyet.Doc(s));
                    }
                }
            }
            catch (IOException) { return null; }
            catch (SocketException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        /// <summary>Gửi tin, tự mở phần mềm (thu nhỏ ở khay) nếu chưa chạy.</summary>
        public static string GuiHoacMo(string tin)
        {
            string kq = Gui(tin);
            if (kq != null) return kq;
            TienTrinh.MoDocLap(System.Reflection.Assembly.GetExecutingAssembly().Location, "--khay");
            for (int i = 0; i < 60 && kq == null; i++) { Thread.Sleep(200); kq = Gui(tin); }
            return kq;
        }
    }

    /// <summary>Khung tin của Native Messaging: 4 byte độ dài + JSON UTF-8.</summary>
    static class TinTrinhDuyet
    {
        public static byte[] Doc(Stream s)
        {
            int n = BitConverter.ToInt32(KenhNoiBo.DocDu(s, 4), 0);
            if (n < 0 || n > 32 * 1024 * 1024) throw new IOException("Tin quá lớn");
            return KenhNoiBo.DocDu(s, n);
        }

        public static void Ghi(Stream s, byte[] b)
        {
            byte[] g = BitConverter.GetBytes(b.Length).Concat(b).ToArray();
            s.Write(g, 0, g.Length);
            s.Flush();
        }

        /// <summary>Trình duyệt chạy TaiNhanh.exe làm cầu nối: đọc stdin, chuyển cho phần mềm chính, trả lời qua stdout.</summary>
        public static void ChayCauNoi()
        {
            Stream vao = Console.OpenStandardInput(), ra = Console.OpenStandardOutput();
            while (true)
            {
                string tin;
                try { tin = Encoding.UTF8.GetString(Doc(vao)); }
                catch (IOException) { return; }
                string kq;
                try
                {
                    var o = Kho.Json().DeserializeObject(tin) as Dictionary<string, object>;
                    object loai = null;
                    if (o != null) o.TryGetValue("loai", out loai);
                    if ("hoi".Equals(loai)) { object ua; o.TryGetValue("userAgent", out ua); DaGan.Ghi(ua as string); }
                    if ("hoi".Equals(loai)) kq = CauHinh(); // không cần mở phần mềm chỉ để hỏi cấu hình
                    else kq = KenhNoiBo.GuiHoacMo(tin) ?? "{\"ok\":false,\"loi\":\"Không mở được TaiNhanh\"}";
                }
                catch (Exception ex) { kq = Kho.Json().Serialize(new { ok = false, loi = ex.Message }); }
                try { Ghi(ra, Encoding.UTF8.GetBytes(kq)); }
                catch (IOException) { return; }
            }
        }

        static string CauHinh()
        {
            CaiDat c = Kho.DocCaiDat();
            char[] tach = { ' ', ',', ';', '\r', '\n', '\t' };
            return Kho.Json().Serialize(new
            {
                ok = true,
                bat = c.BatTrinhDuyet,
                duoi = (c.DuoiBat ?? "").ToLowerInvariant().Split(tach, StringSplitOptions.RemoveEmptyEntries).Select(x => x.TrimStart('.', '*')).ToArray(),
                toiThieu = (long)c.ToiThieuKB * 1024,
                loaiTru = (c.TrangLoaiTru ?? "").ToLowerInvariant().Split(tach, StringSplitOptions.RemoveEmptyEntries)
            });
        }
    }

    /// <summary>Ghi nhận tiện ích ở trình duyệt nào đã nối được, để cửa sổ hướng dẫn báo ngay.</summary>
    static class DaGan
    {
        static string Tep(string ten) { return Path.Combine(Kho.ThuMuc, "dagan-" + ten + ".txt"); }

        public static void Ghi(string userAgent)
        {
            string u = userAgent ?? "";
            if (u == "") return;
            string ten = u.Contains("Edg/") ? "edge" : u.Contains("coc_coc") ? "coccoc" : u.Contains("Firefox/") ? "firefox" : "chrome";
            try { File.WriteAllText(Tep(ten), ""); } catch (IOException) { }
        }

        public static bool TuLuc(string ten, DateTime utc) { return File.Exists(Tep(ten)) && File.GetLastWriteTimeUtc(Tep(ten)) >= utc; }
    }

    static class TienTrinh
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct STARTUPINFO
        {
            public int cb; public string r1, desktop, title;
            public int x, y, xs, ys, xc, yc, fill, flags; public short show, r2; public IntPtr r3, i, o, e;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct PROCESS_INFORMATION { public IntPtr p, t; public int pid, tid; }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool CreateProcess(string app, StringBuilder lenh, IntPtr a, IntPtr b, bool keThua, uint co, IntPtr mt, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);

        /// <summary>Mở tiến trình tách khỏi Job của trình duyệt, để đóng trình duyệt không làm đứt việc tải.</summary>
        public static void MoDocLap(string exe, string thamSo)
        {
            if (!HeThong.LaWindows) { Process.Start(new ProcessStartInfo(exe, thamSo) { UseShellExecute = false }); return; }
            foreach (uint co in new uint[] { 0x01000000 /* CREATE_BREAKAWAY_FROM_JOB */, 0 })
            {
                var si = new STARTUPINFO(); si.cb = Marshal.SizeOf(si);
                PROCESS_INFORMATION pi;
                if (CreateProcess(exe, new StringBuilder("\"" + exe + "\" " + thamSo), IntPtr.Zero, IntPtr.Zero, false, co, IntPtr.Zero, Path.GetDirectoryName(exe), ref si, out pi))
                {
                    CloseHandle(pi.p); CloseHandle(pi.t);
                    return;
                }
            }
            throw new Win32Exception();
        }
    }

    /// <summary>Đăng ký với trình duyệt và Windows, chỉ trong HKCU nên không cần quyền quản trị.</summary>
    static class DangKy
    {
        public const string Ten = "vn.tainhanh.caunoi";
        public const string IdChrome = "oieakoifpeleojmhpjgohdpeknbcgebe"; // suy từ "key" trong manifest của tiện ích
        // Điền sau khi tiện ích được duyệt trên cửa hàng: từ đó trình duyệt tự gắn, người dùng chỉ bấm "Bật tiện ích".
        const string IdCuaHangChrome = "", IdCuaHangEdge = "";
        const string IdFirefox = "tainhanh@tainhanh.vn";
        const string KhoaChay = @"Software\Microsoft\Windows\CurrentVersion\Run";

        static readonly string[] nhomChrome = {
            @"Software\Google\Chrome", @"Software\Chromium", @"Software\Microsoft\Edge", @"Software\BraveSoftware\Brave-Browser",
            @"Software\Vivaldi", @"Software\CocCoc\Browser", @"Software\Opera Software" };
        const string Firefox = @"Software\Mozilla";

        static string Exe { get { return System.Reflection.Assembly.GetExecutingAssembly().Location; } }

        public static void Ghi()
        {
            string c = GhiTep("caunoi-chrome.json", new Dictionary<string, object> { { "allowed_origins", new[] { IdChrome, IdCuaHangChrome, IdCuaHangEdge }.Where(x => x != "").Select(x => "chrome-extension://" + x + "/").ToArray() } });
            string f = GhiTep("caunoi-firefox.json", new Dictionary<string, object> { { "allowed_extensions", new[] { IdFirefox } } });
            if (!HeThong.LaWindows) return;
            foreach (string k in nhomChrome) Dat(k, c);
            Dat(Firefox, f);
            GanTuCuaHang(@"Software\Google\Chrome", IdCuaHangChrome, "https://clients2.google.com/service/update2/crx");
            GanTuCuaHang(@"Software\Microsoft\Edge", IdCuaHangEdge, "https://edge.microsoft.com/extensionwebstorebase/v1/crx");
        }

        static void GanTuCuaHang(string goc, string id, string nguon)
        {
            if (id == "") return;
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(goc + @"\Extensions\" + id)) k.SetValue("update_url", nguon);
        }

        static string GhiTep(string ten, Dictionary<string, object> o)
        {
            o["name"] = Ten; o["description"] = "TaiNhanh"; o["path"] = Exe; o["type"] = "stdio";
            string p = Path.Combine(Kho.ThuMuc, ten);
            File.WriteAllText(p, Kho.Json().Serialize(o), new UTF8Encoding(false));
            return p;
        }

        static void Dat(string goc, string tep)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(goc + @"\NativeMessagingHosts\" + Ten)) k.SetValue("", tep);
        }

        public static void Xoa()
        {
            if (!HeThong.LaWindows) return;
            foreach (string k in nhomChrome.Concat(new[] { Firefox }))
                Registry.CurrentUser.DeleteSubKeyTree(k + @"\NativeMessagingHosts\" + Ten, false);
            if (IdCuaHangChrome != "") Registry.CurrentUser.DeleteSubKeyTree(@"Software\Google\Chrome\Extensions\" + IdCuaHangChrome, false);
            if (IdCuaHangEdge != "") Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Edge\Extensions\" + IdCuaHangEdge, false);
            KhoiDongCungWindows = false;
        }

        public static bool KhoiDongCungWindows
        {
            get
            {
                if (!HeThong.LaWindows) return false;
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KhoaChay)) return k != null && k.GetValue("TaiNhanh") != null;
            }
            set
            {
                if (!HeThong.LaWindows) return;
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(KhoaChay))
                    if (value) k.SetValue("TaiNhanh", "\"" + Exe + "\" --khay");
                    else k.DeleteValue("TaiNhanh", false);
            }
        }
    }
}
