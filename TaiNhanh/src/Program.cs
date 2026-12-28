using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace TaiNhanh
{
    static class Program
    {
        [STAThread]
        static int Main(string[] a)
        {
            // Chrome truyền "chrome-extension://…", Firefox truyền đường dẫn manifest và mã tiện ích.
            if (a.Any(x => x.StartsWith("chrome-extension://") || x.EndsWith("caunoi-firefox.json", StringComparison.OrdinalIgnoreCase)))
            {
                TinTrinhDuyet.ChayCauNoi();
                return 0;
            }
            if (a.Contains("--dang-ky")) { DangKy.Ghi(); return 0; }
            if (a.Contains("--huy-dang-ky")) { DangKy.Xoa(); return 0; }
            if (a.Contains("--thoat"))
            {
                // Chờ đóng hẳn để bộ cài thay được tệp .exe.
                string kq = KenhNoiBo.Gui("{\"loai\":\"thoat\"}");
                if (kq == null) return 0;
                int pid = Convert.ToInt32(((Dictionary<string, object>)Kho.Json().DeserializeObject(kq))["pid"]);
                try { using (Process p = Process.GetProcessById(pid)) return p.WaitForExit(20000) ? 0 : 1; }
                catch (ArgumentException) { return 0; /* đã đóng */ }
            }

            bool moi;
            using (var mutex = new Mutex(true, "Local\\TaiNhanh-" + Environment.UserName, out moi))
            {
                string url = a.FirstOrDefault(x => x.StartsWith("http://") || x.StartsWith("https://"));
                if (!moi)
                {
                    KenhNoiBo.Gui(a.Contains("--huong-dan") ? "{\"loai\":\"huongdan\"}" : url != null ? Kho.Json().Serialize(new { loai = "tai", url = url }) : "{\"loai\":\"mo\"}");
                    return 0;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (s, e) => GhiLoi(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => GhiLoi(e.ExceptionObject as Exception);
                try { DangKy.Ghi(); } catch (Exception ex) { GhiLoi(ex); }
                var f = new MainForm();
                if (!a.Contains("--khay")) f.Show();
                if (a.Contains("--huong-dan")) new TienIchForm().Show();
                if (url != null) f.MoHopThoaiTai(url);
                Application.Run(); // không gắn với cửa sổ chính: chạy ngầm vẫn phải tải và nhận link
                GC.KeepAlive(mutex);
            }
            return 0;
        }

        static void GhiLoi(Exception ex)
        {
            try { File.AppendAllText(Path.Combine(Kho.ThuMuc, "loi.log"), DateTime.Now + "\r\n" + ex + "\r\n\r\n"); }
            catch (IOException) { }
        }
    }
}
